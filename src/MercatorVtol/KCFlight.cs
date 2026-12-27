using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using JP.MercatorVtol.Receiver;

namespace JP.MercatorVtol
{
    internal static partial class KCService
    {
        sealed class Departure {
            internal Vector3 vector;
            internal float until;
            internal Guide guide=new Guide();
        }
        sealed class Holding {
            internal readonly Guide guide=new Guide();
            internal readonly float entered=Time.time;
            internal int slot;
            internal void Fly(Aircraft a,Aircraft tanker){
                var v=tanker.rb.linearVelocity;
                var f=Flat(v);
                var offset=Vector3.Cross(Vector3.up,f)*(185+slot*100)-f*(390+slot*160)+Vector3.up*(60+slot*65);
                var error=tanker.transform.position+offset-a.transform.position;
                var command=v+Vector3.ClampMagnitude(error*.18f,85);
                command.y=Mathf.Clamp(command.y,-26,26);
                guide.Aim(a,command,false);
            }
        }
        static void UpdateQueues(){
            if(!AI)return;
            foreach(var a in UnitRegistry.allAircraft){
                if(!Receiver(a)||!KCPort.Existing(a)||!Fit(a)||!EligibleBot(a)||a.GetFuelLevel()<=.16f||a.GetFuelLevel()>.38f||
                    hold.ContainsKey(a)||Reserved(a)||KCPort.Busy.Contains(a)||KCBridge.Cooling(a)||KCBridge.Occupied(a))continue;
                Choose(a)?.Enqueue(a);
            }
        }
        internal static void Update(){
            WatchAuto();
            if(!ActiveWorld||!FamilyNet.Authority){
                foreach(var j in flights)j.End();
                requests.Clear();departures.Clear();stations.Clear();flights.Clear();hold.Clear();exits.Clear();next=0;return;
            }
            if(Time.timeScale<=0||Time.time<next)return;
            next=Time.time+.25f;
            for(int i=flights.Count-1;i>=0;i--){
                var j=flights[i];
                if(j.unit&&j.unit.isActiveAndEnabled&&Live(j.d))continue;
                j.End();flights.RemoveAt(i);
            }
            foreach(var a in UnitRegistry.allAircraft){
                if(!a||!a.definition||!KC75.IsTanker(a.definition)||!Live(a))continue;
                var u=a.GetComponent<KCTransfer>();
                if(u&&u.isActiveAndEnabled&&Donor(u)==null)flights.Add(new Flight(u));
            }
            foreach(var a in hold.Keys.Where(a=>!a||Time.time>=hold[a]).ToArray())hold.Remove(a);
            foreach(var a in exits.Keys.Where(a=>!Bot(a)||!Air(a)||Danger(a)||Time.time>=exits[a].until).ToArray())exits.Remove(a);
            for(int i=stations.Count-1;i>=0;i--)if(!stations[i].Step())stations.RemoveAt(i);
            TickCalls();
            if(flights.Count==0)return;
            UpdateQueues();
            foreach(var j in flights)j.Tick();
        }
        static bool NativeMode(Aircraft ___aircraft){
            if(!ActiveWorld||(flights.Count==0&&exits.Count==0)||!Bot(___aircraft)||Danger(___aircraft))return true;
            var j=Job(___aircraft);
            var plan=FindPlan(___aircraft);
            if(plan!=null && !plan.returning)return false;
            return !exits.ContainsKey(___aircraft)&&(j==null||!j.Active);
        }
        static bool Steer(Pilot __0){
            if(!ActiveWorld||__0==null||(flights.Count==0&&exits.Count==0))return true;
            var a=__0.aircraft;
            if(!Air(a)||Seat(a)!=__0||!Bot(a)||Danger(a))return true;
            if(exits.TryGetValue(a,out var exit)){exit.guide.Aim(a,exit.vector,false);return false;}
            var j=Job(a);
            var plan=FindPlan(a);
            if(plan!=null&&!plan.returning&&j!=null)return !j.Fly(a);
            if(j==null||!j.Active||!j.unit||!Air(j.d))return true;
            if(j.queue.TryGetValue(a,out var order)){order.Fly(a,j.d);return false;}
            return !j.Fly(a);
        }
        sealed class Flight
        {
            internal readonly KCTransfer unit;
            internal readonly Aircraft d;
            internal KCHose hose;
            internal readonly Dictionary<Aircraft,Holding> queue=new Dictionary<Aircraft,Holding>();
            internal Aircraft r;
            internal bool clear,trailing;
            internal bool Available=>unit&&unit.isActiveAndEnabled&&unit.Available&&!unit.Paused&&FindPlan(d)?.returning!=true&&
                d.radarAlt>350&&(r? hose&&hose.Live:unit.arms.Any(h=>h&&h.Live))&&!Danger(d)&&Time.time>=unit.suspendUntil&&
                (Human(d)?unit.Offering&&(LocalPilot(d)||FamilyNet.RemotePilot(d)):Bot(d));
            // An unarmed KC-75 otherwise spends 15 s without a target and the
            // native combat pilot starts landing before anyone can call it.
            bool patrolling,climbing;
            internal bool Active=>climbing||patrolling||Serving||queue.Count>0;
            bool Circling=>station.Active||FindPlan(d)!=null;
            internal bool Steady=>Air(d)&&Mathf.Abs(d.transform.right.y)<(Circling?.39f:.14f)&&
                Mathf.Abs(Vector3.Dot(d.rb.angularVelocity,d.transform.forward))<.12f&&
                Mathf.Abs(d.rb.linearVelocity.y)<7&&InBand(d,r);
            readonly Station station;
            readonly Guide lead=new Guide(),wing=new Guide();
            Vector3 track,exitOffset,trim;
            float altitude,assigned,lostAt,nextSlot;
            bool wet,final,joining,lastHuman;
            Component probe;

            // One aircraft flies the orbit. Each granted station owns its own
            // clearance, pilot, approach clock, contact state and breakaway.
            internal readonly List<Flight> extra=new List<Flight>(3);
            internal int Index=>Array.IndexOf(unit.arms,hose);
            internal int Count=>(r?1:0)+extra.Count(s=>s.r);
            internal bool Serving=>r||extra.Any(s=>s.r);
            internal Flight Focus {
                get {
                    if(r&&!clear)return this;
                    foreach(var s in extra)if(s.r&&!s.clear)return s;
                    if(!r)foreach(var s in extra)if(s.r)return s;
                    return this;
                }
            }
            internal bool Trailing(KCHose h){
                if(h==hose&&trailing)return true;
                foreach(var s in extra)if(s.hose==h&&s.trailing)return true;
                return false;
            }
            internal bool Allows(KCHose h,Aircraft a)=>!r||(a==r?h==hose:
                h!=hose&&!FleetReceiver.Wide(r)&&!FleetReceiver.Wide(a)&&ServiceSpeed(r)==ServiceSpeed(a));
            internal bool HasStation(bool boom)=>unit.arms.Any(h=>h&&h.Live&&h.Boom==boom);
            internal Flight(KCTransfer u):this(u,new Station()){}
            Flight(KCTransfer u,Station trackStation){
                unit=u;d=u.plane;hose=u.arms[4];lastHuman=Human(d);station=trackStation;
            }
            static readonly int[] order={0,2,3,1,4};
            void Assign(float now,Plan plan){
                if(queue.Count==0||now<nextSlot)return;
                foreach(var next in queue.Keys.OrderBy(PriorityOf).ToArray()){
                    if(!HasStation(FleetReceiver.Dorsal(next))){
                        queue.Remove(next);Pause(next,10);Reply(next,"STATION INOP");continue;
                    }
                    // Only the lead slot may steer the tanker to a rendezvous.
                    // Keep a single AI approach lane. Players can fly the staggered reels.
                    if(Serving&&(!Human(next)||joining||!Human(Focus.r)))continue;
                    KCHose port=null;
                    foreach(int i in order){
                        var h=unit.arms[i];
                        if(!h||!h.Live||now<h.retry||h.Occupant&&h.Occupant!=next||!CanUse(unit,h,next))continue;
                        port=h;break;
                    }
                    if(!port)continue;
                    var slot=this;
                    if(r){
                        slot=extra.FirstOrDefault(s=>!s.r&&now>=s.nextSlot);
                        if(slot==null){
                            if(extra.Count>=4)continue;
                            slot=new Flight(unit,station);
                            extra.Add(slot);
                        }
                    }
                    bool first=!Serving;
                    slot.lastHuman=lastHuman;slot.hose=port;slot.r=next;
                    queue.Remove(next);slot.assigned=now;slot.clear=!unit.Manual;
                    if(first&&plan==null&&!lastHuman&&station.SafeJoin(next)&&(next.transform.position-d.transform.position).sqrMagnitude>6000*6000){
                        station.Leave();joining=true;
                        altitude=Mathf.Clamp(next.transform.GlobalPosition().y,2100,5000);
                    }
                    Debug.Log("[Mercator] assigned "+next.definition.code+" to KC-75 station "+slot.Index);
                }
            }
            internal void Enqueue(Aircraft a){
                if(queue.ContainsKey(a))return;
                int slot=0;
                while(queue.Values.Any(x=>x.slot==slot))slot++;
                KCBridge.Take(a);
                queue.Add(a,new Holding{slot=slot});
                if(!Serving&&queue.Count==1){
                    patrolling=false;
                    track=Flat(d.rb.linearVelocity);
                    altitude=Mathf.Clamp(d.transform.GlobalPosition().y,2100,5000);
                    lead.Reset();station.Leave();
                }
            }
            internal void ClearAll(string reason){
                if(!ReferenceEquals(r,null))Clear(reason);
                foreach(var s in extra)if(!ReferenceEquals(s.r,null))s.Clear(reason);
            }
            internal void End(){
                ClearAll("OFF STATION");
                foreach(var a in queue.Keys)if(a){
                    if(ActiveWorld){Pause(a,10);Reply(a,"TANKER OFF STATION");}
                    KCPort.Set(KCPort.Fitted(a),false);
                }
                queue.Clear();station.Leave();climbing=trailing=patrolling=false;
            }
            internal void Clear(string reason){
                if(hose&&hose.approach==r)hose.ReleaseApproach();
                if(hose&&hose.target&&hose.target==r)hose.Drop();
                KCPort.Set(probe?probe:KCPort.Fitted(r),false);
                if(r){
                    if(ActiveWorld)Pause(r,wet?90:25);
                    Reply(d,reason);Reply(r,reason);
                    if(ActiveWorld&&Bot(r)&&Air(r)&&!Danger(r)&&Air(d)&&
                       (r.transform.position-d.transform.position).sqrMagnitude<180*180){
                        var f=Flat(d.rb.linearVelocity);
                        // Move down and aft first, clear of the four wing hoses.
                        exits[r]=new Departure{vector=f*Mathf.Max(110,d.rb.linearVelocity.magnitude-18)-Vector3.up*9,until=Time.time+9};
                    }
                    Debug.Log("[Mercator] "+reason+" "+r.definition.code);
                }
                probe=null;r=null;trim=exitOffset=Vector3.zero;
                wet=final=joining=trailing=clear=false;lostAt=0;nextSlot=Time.time+10;wing.Reset();
            }
            bool Suitable(Aircraft a)=>Fit(a)&&a.NetworkHQ==d.NetworkHQ&&!Danger(a)&&
                (Human(a)?LocalPilot(a)||FamilyNet.RemotePilot(a):AI&&Bot(a)&&a.GetFuelLevel()>.13f);
            float PriorityOf(Aircraft a)=>a.GetFuelLevel()-(Human(a)?.16f:0f)
                -Mathf.Min(.25f,(Time.time-queue[a].entered)*.0015f)
                +Mathf.Min(.04f,Vector3.Distance(d.transform.position,a.transform.position)*.00001f);
            internal void Tick(){
                if(Human(d)!=lastHuman){
                    End();lastHuman=Human(d);
                    unit.Paused=unit.Manual=unit.Offering=unit.Commanded=false;return;
                }
                // After native takeoff, the unarmed combat pilot can start RTB
                // before reaching the 350 m service gate. Climb without accepting contacts.
                var plan=FindPlan(d);
                if(plan!=null&&plan.returning){if(Active)End();return;}
                if(!lastHuman&&!Serving&&queue.Count==0&&!patrolling&&Bot(d)&&!Danger(d)&&
                   d.radarAlt<=350&&unit.Available&&!unit.Paused&&Time.time>=unit.suspendUntil){
                    if(!climbing){track=Flat(d.rb.linearVelocity);lead.Reset();climbing=true;}
                    return;
                }
                climbing=false;
                CheckSlot();
                if(!Available){if(Active||!ReferenceEquals(r,null))End();return;}
                float now=Time.time;
                foreach(var a in queue.Keys.Where(a=>!Suitable(a)||now-queue[a].entered>RequestTime(300)||KCBridge.Occupied(a)).ToArray()){
                    queue.Remove(a);
                    if(a){KCPort.Set(KCPort.Fitted(a),false);Pause(a,25);Reply(a,"QUEUE EXPIRED");}
                }
                foreach(var s in extra)s.CheckSlot();
                Assign(now,plan);
                foreach(var s in extra)if(s.r)s.Contact(now,false);
                if(!r){
                    if(Serving)return;
                    // Only take over a live, available AI in its combat state.
                    // Taxi, takeoff, landing, threats and reserve remain native.
                    if(!lastHuman && queue.Count==0 && !patrolling && plan==null){
                        track=Flat(d.rb.linearVelocity);
                        if(track.sqrMagnitude<.5f)return;
                        altitude=Mathf.Clamp(d.transform.GlobalPosition().y,2100,5000);
                        lead.Reset();
                        station.Begin(d);
                        patrolling=station.Active;
                    }
                    return;
                }
                Contact(now,true);
            }
            void CheckSlot(){
                if(!r&&!ReferenceEquals(r,null))Clear("LOST");
                else if(r&&(!hose||!hose.Live))Clear(hose&&hose.Boom?"BOOM INOP":"HOSE INOP");
            }
            void Contact(float now,bool leader){
                if(hose.target==r&&hose.Flowing)wet=true;
                if(!wet&&now-assigned>RequestTime(280)){Clear("APPROACH TIMED OUT");return;}
                if(!Suitable(r)||now-assigned>Mathf.Max(570,RequestTime(280)+290)||KCBridge.Occupied(r)){Clear("BREAKAWAY");return;}
                float distance=Vector3.Distance(r.transform.position,d.transform.position);
                if(joining){
                    var delta=r.transform.position-d.transform.position;
                    var direction=Flat(r.rb.linearVelocity);
                    if(distance>5500)track=Flat(delta+direction*1800+Vector3.Cross(Vector3.up,direction)*1200);
                    else {track=direction;joining=false;}
                }
                if(leader&&!lastHuman&&!Circling){
                    bool edge=station.NearEdge(d);
                    if(joining&&edge&&!station.SafeJoin(r))joining=false;
                    if(!joining&&(hose.Flowing||edge||now-assigned>65))station.Begin(d);
                }
                if(r.GetFuelLevel()>=(Human(r)?.998f:.82f)||(wet&&!hose.HoldingContact)){Clear(hose.Flowing?"TRANSFER COMPLETE":"DISCONNECT");return;}
                if(!Steady&&distance<1500&&(lastHuman||distance<200)){
                    if(lostAt==0)lostAt=now;
                    if(now-lostAt>35){Clear("UNSTABLE");return;}
                }else lostAt=0;
                if(distance<90&&!Steady){Clear("BREAKAWAY / HOLD LEVEL");return;}
                if(!unit.Manual&&distance<1100&&Steady)trailing=true;
                if(!unit.Manual&&!Steady&&distance>110&&!wet)trailing=false;
                // Start extension as the receiver enters the director's range.
                // The physical contact checks still run at the basket or boom.
                if(distance<DirectorRange&&Deploy(unit,hose)&&clear){
                    probe=KCPort.Find(r);
                    if(!KCPort.Intact(probe)){Clear("PROBE UNAVAILABLE");return;}
                    KCPort.Set(probe,true);
                }
            }
            internal bool Fly(Aircraft a){
                var origin=d.transform.position;
                var v=d.rb.linearVelocity;
                var f=Flat(v);
                if(a==d){
                    if(lastHuman)return false;
                    var plan=FindPlan(d);
                    if(plan!=null&&!plan.returning){plan.Fly(lead,Focus.r);return true;}
                    if(climbing){
                        float rise=Mathf.Clamp((v.magnitude-80)*.65f,5,26);
                        lead.Aim(d,track*160+Vector3.up*rise,false,15);
                        return true;
                    }
                    var climb=Mathf.Clamp((altitude-d.transform.GlobalPosition().y)*.16f,-12,25);
                    if(d.radarAlt<650)climb=30;
                    float bank=55;
                    var course=station.Active?station.Course(d,f,out bank):track;
                    int cruise=ServiceSpeed(Focus.r);
                    // Slow before rendezvous. Limit roll and climb demand on the slow leg.
                    if(cruise<160&&!joining){
                        bank=Mathf.Min(bank,12);
                        // The heavy aircraft lags a pitch change at low speed. The fast-leg
                        // altitude gain induces a growing climb/descent cycle here.
                        climb=d.radarAlt<650?15:Mathf.Clamp((altitude-d.transform.GlobalPosition().y)*.0375f,-3,3);
                    }
                    lead.Aim(d,course*(joining?210:cruise)+Vector3.up*climb,false,bank);
                    return true;
                }
                if(!r||!Air(d)||Danger(d)||!hose.isActiveAndEnabled||(lastHuman&&!unit.Offering))return false;
                var right=Vector3.Cross(Vector3.up,f);
                var dif=origin-r.transform.position;
                float range=dif.magnitude;
                float behind=Vector3.Dot(dif,f);
                var err=dif-f*110+right*1.5f-Vector3.up*6;
                if(behind<23&&range>100)err-=right*90;
                if(!Deploy(unit,hose)&&!unit.Manual&&!final)err-=f*135;
                if(!final&&clear&&Deploy(unit,hose)&&hose.Travel==1&&KCPort.Intact(probe)&&KCPort.Extended(probe)&&behind>36&&err.magnitude<64&&
                    (r.rb.linearVelocity-v).magnitude<12)final=true;
                if(final&&(!clear||!KCPort.Intact(probe)||!Deploy(unit,hose)||range>170))final=false;
                Vector3 want;
                if(final){
                    var axis=hose.head.forward;
                    var tip=KCPort.Position(probe);
                    var gap=hose.head.position-tip;
                    float axial=Vector3.Dot(gap,axis);
                    var cross=gap-axis*axial;
                    if(hose.Flowing){
                        if(exitOffset==Vector3.zero)exitOffset=d.transform.InverseTransformDirection(hose.head.position-origin);
                        // Keep the wing reel near mid-stroke through a turn. The outer
                        // 32 cm are breakaway margin, not a position target.
                        gap=d.transform.TransformDirection(exitOffset+Vector3.forward*2.05f)+origin-tip;
                        if(Circling)trim=Vector3.MoveTowards(trim,Vector3.zero,Time.fixedDeltaTime*.35f);
                        want=v+Vector3.ClampMagnitude(gap*1.35f,2.25f)+Vector3.ProjectOnPlane(trim,axis);
                    }else{
                        float close=Mathf.Clamp((axial+.045f)*.76f,-2,Mathf.Clamp(axial*.22f,.38f,8));
                        if(cross.magnitude>.125f&&axial<2)close=Mathf.Clamp(axial-1.25f,-1,.3f);
                        if(axial<6&&cross.magnitude<2){
                            var aimError=cross+axis*Mathf.Clamp(axial-(cross.magnitude>.125f?1.25f:-.035f),-.3f,.3f);
                            trim=Vector3.ClampMagnitude(trim+aimError*Time.fixedDeltaTime*.6f,1.9f);
                        }
                        if(axial<-.15f)close=-1.1f;
                        want=v+Vector3.ClampMagnitude(cross*1.35f,5)+axis*close+trim;
                    }
                }else{
                    var delta=Vector3.ClampMagnitude(err*.16f,Mathf.Min(125,8+Mathf.Sqrt(err.magnitude*4)));
                    want=v+delta;
                    if(range>1400&&behind<100)want=Vector3.ClampMagnitude(dif.normalized*205+v*.35f,280);
                    want.y=Mathf.Clamp(want.y,-45,45);
                }
                bool closeFormation=range<360&&behind>15;
                float matchBank=0;
                var centripetal=Vector3.zero;
                if(closeFormation&&Circling){
                    // A station aft of the tanker has a different velocity
                    // in a turn. Match it even before the probe is seated.
                    var omega=Vector3.up*d.rb.angularVelocity.y;
                    want+=Vector3.Cross(omega,-dif);
                    centripetal=Vector3.Cross(omega,v);
                    matchBank=-Mathf.Asin(Mathf.Clamp(d.transform.right.y,-1,1))*Mathf.Rad2Deg;
                }
                wing.Aim(a,want,closeFormation,matchBank:matchBank,feedForward:centripetal);
                return true;
            }
        }
    }
}
