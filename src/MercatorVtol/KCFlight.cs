using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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
                if(!Receiver(a)||!Fit(a)||!EligibleBot(a)||a.GetFuelLevel()<=.16f||a.GetFuelLevel()>.38f||
                    hold.ContainsKey(a)||Reserved(a)||KCPort.Busy.Contains(a)||KCBridge.Cooling(a)||KCBridge.Occupied(a))continue;
                Choose(a)?.Enqueue(a);
            }
        }
        internal static void Update(){
            if(!ActiveWorld){
                foreach(var j in flights)j.End();
                flights.Clear();hold.Clear();exits.Clear();next=0;return;
            }
            if(Time.timeScale<=0||Time.time<next)return;
            next=Time.time+.25f;
            for(int i=flights.Count-1;i>=0;i--){
                var j=flights[i];
                if(j.unit&&j.unit.isActiveAndEnabled&&Live(j.d))continue;
                j.End();flights.RemoveAt(i);
            }
            foreach(var a in UnitRegistry.allAircraft){
                if(!a||!a.definition||a.definition.jsonKey!=KC75.Key||!Live(a))continue;
                var u=a.GetComponent<KCTransfer>();
                if(u&&u.isActiveAndEnabled&&Donor(u)==null)flights.Add(new Flight(u));
            }
            foreach(var a in hold.Keys.Where(a=>!a||Time.time>=hold[a]).ToArray())hold.Remove(a);
            foreach(var a in exits.Keys.Where(a=>!Bot(a)||!Air(a)||Danger(a)||Time.time>=exits[a].until).ToArray())exits.Remove(a);
            if(flights.Count==0)return;
            UpdateQueues();
            foreach(var j in flights)j.Tick();
        }
        static bool NativeMode(Aircraft ___aircraft){
            if(!ActiveWorld||(flights.Count==0&&exits.Count==0)||!Bot(___aircraft)||Danger(___aircraft))return true;
            var j=Job(___aircraft);
            return !exits.ContainsKey(___aircraft)&&(j==null||!j.Active);
        }
        static bool Steer(Pilot __0){
            if(!ActiveWorld||__0==null||(flights.Count==0&&exits.Count==0))return true;
            var a=__0.aircraft;
            if(!Air(a)||Seat(a)!=__0||!Bot(a)||Danger(a))return true;
            if(exits.TryGetValue(a,out var exit)){exit.guide.Aim(a,exit.vector,false);return false;}
            var j=Job(a);
            if(j==null||!j.Active||!j.unit||!Air(j.d))return true;
            if(j.queue.TryGetValue(a,out var order)){order.Fly(a,j.d);return false;}
            return !j.Fly(a);
        }
        sealed class Flight
        {
            internal readonly KCTransfer unit;
            internal readonly Aircraft d;
            internal readonly KCHose hose;
            internal readonly Dictionary<Aircraft,Holding> queue=new Dictionary<Aircraft,Holding>();
            internal Aircraft r;
            internal bool clear,trailing;
            internal bool Available=>unit&&unit.isActiveAndEnabled&&unit.Available&&!unit.Paused&&
                d.radarAlt>350&&hose&&hose.Live&&!Danger(d)&&Time.time>=unit.suspendUntil&&
                (Human(d)?unit.Offering&&LocalPilot(d):Bot(d));
            internal bool Active=>r||queue.Count>0;
            internal bool Steady=>Air(d)&&Mathf.Abs(d.transform.right.y)<(station.Active?.39f:.14f)&&
                Mathf.Abs(Vector3.Dot(d.rb.angularVelocity,d.transform.forward))<.12f&&
                Mathf.Abs(d.rb.linearVelocity.y)<7&&d.rb.linearVelocity.magnitude>113&&d.rb.linearVelocity.magnitude<212;
            readonly Station station=new Station();
            readonly Guide lead=new Guide(),wing=new Guide();
            Vector3 track,exitOffset,trim;
            float altitude,assigned,lostAt,nextSlot;
            bool wet,final,joining,lastHuman;
            Component probe;

            internal Flight(KCTransfer u){unit=u;d=u.plane;hose=u.arms[4];lastHuman=Human(d);}
            internal void Enqueue(Aircraft a){
                if(queue.ContainsKey(a))return;
                int slot=0;
                while(queue.Values.Any(x=>x.slot==slot))slot++;
                KCBridge.Take(a);
                queue.Add(a,new Holding{slot=slot});
                if(!r&&queue.Count==1){
                    track=Flat(d.rb.linearVelocity);
                    altitude=Mathf.Clamp(d.transform.GlobalPosition().y,2100,5000);
                    lead.Reset();station.Leave();
                }
            }
            internal void End(){
                if(!ReferenceEquals(r,null))Clear("OFF STATION");
                foreach(var a in queue.Keys)if(a){
                    if(ActiveWorld)Pause(a,10);
                    KCPort.Set(KCPort.Fitted(a),false);
                }
                queue.Clear();station.Leave();trailing=false;
            }
            internal void Clear(string reason){
                if(hose&&hose.target&&hose.target==r)hose.Drop();
                KCPort.Set(probe?probe:KCPort.Fitted(r),false);
                if(r){
                    if(ActiveWorld)Pause(r,wet?90:25);
                    if(LocalPilot(d)||LocalPilot(r))Tell(reason);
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
                (Human(a)?LocalPilot(a):AI&&Bot(a)&&a.GetFuelLevel()>.13f);
            float PriorityOf(Aircraft a)=>a.GetFuelLevel()-(Human(a)?.16f:0f)
                -Mathf.Min(.25f,(Time.time-queue[a].entered)*.0015f)
                +Mathf.Min(.04f,Vector3.Distance(d.transform.position,a.transform.position)*.00001f);
            internal void Tick(){
                if(Human(d)!=lastHuman){
                    End();lastHuman=Human(d);
                    unit.Paused=unit.Manual=unit.Offering=unit.Commanded=false;return;
                }
                if(!Available){if(Active||!ReferenceEquals(r,null))End();return;}
                float now=Time.time;
                foreach(var a in queue.Keys.Where(a=>!Suitable(a)||now-queue[a].entered>300||KCBridge.Occupied(a)).ToArray()){
                    queue.Remove(a);
                    if(a){KCPort.Set(KCPort.Fitted(a),false);Pause(a,25);}
                }
                if(!r&&!ReferenceEquals(r,null))Clear("LOST");
                if(!r&&now>=nextSlot&&!hose.target&&queue.Count!=0){
                    r=queue.Keys.OrderBy(PriorityOf).First();
                    queue.Remove(r);assigned=now;clear=!unit.Manual;
                    if(!lastHuman&&station.SafeJoin(r)&&(r.transform.position-d.transform.position).sqrMagnitude>6000*6000){
                        station.Leave();joining=true;
                        altitude=Mathf.Clamp(r.transform.GlobalPosition().y,2100,5000);
                    }
                    Debug.Log("[Mercator] assigned "+r.definition.code+" to KC-75 centre");
                }
                if(!r)return;
                if(!Suitable(r)||(!wet&&now-assigned>280)||now-assigned>570||KCBridge.Occupied(r)){Clear("BREAKAWAY");return;}
                float distance=Vector3.Distance(r.transform.position,d.transform.position);
                if(joining){
                    var delta=r.transform.position-d.transform.position;
                    var direction=Flat(r.rb.linearVelocity);
                    if(distance>5500)track=Flat(delta+direction*1800+Vector3.Cross(Vector3.up,direction)*1200);
                    else {track=direction;joining=false;}
                }
                if(!lastHuman&&!station.Active){
                    bool edge=station.NearEdge(d);
                    if(joining&&edge&&!station.SafeJoin(r))joining=false;
                    if(!joining&&(hose.Flowing||edge||now-assigned>65))station.Begin(d);
                }
                if(hose.target==r&&hose.Flowing)wet=true;
                if(r.GetFuelLevel()>=(Human(r)?.998f:.82f)||(wet&&!hose.Flowing)){Clear(hose.Flowing?"TRANSFER COMPLETE":"DISCONNECT");return;}
                if(!Steady&&distance<1500&&(lastHuman||distance<200)){
                    if(lostAt==0)lostAt=now;
                    if(now-lostAt>35){Clear("UNSTABLE");return;}
                }else lostAt=0;
                if(distance<90&&!Steady){Clear("BREAKAWAY / HOLD LEVEL");return;}
                if(!unit.Manual&&distance<1100&&Steady)trailing=true;
                if(!unit.Manual&&!Steady&&distance>110&&!wet)trailing=false;
                if(distance<145&&Deploy(unit)&&clear){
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
                    var climb=Mathf.Clamp((altitude-d.transform.GlobalPosition().y)*.16f,-12,25);
                    if(d.radarAlt<650)climb=30;
                    float bank=55;
                    var course=station.Active?station.Course(d,f,out bank):track;
                    lead.Aim(d,course*(joining?210:160)+Vector3.up*climb,false,bank);
                    return true;
                }
                if(!r||!Air(d)||Danger(d)||!hose.isActiveAndEnabled||(lastHuman&&!unit.Offering))return false;
                var right=Vector3.Cross(Vector3.up,f);
                var dif=origin-r.transform.position;
                float range=dif.magnitude;
                float behind=Vector3.Dot(dif,f);
                var err=dif-f*110+right*1.5f-Vector3.up*6;
                if(behind<23&&range>100)err-=right*90;
                if(!Deploy(unit)&&!unit.Manual&&!final)err-=f*135;
                if(!final&&clear&&Deploy(unit)&&unit.Travel==1&&KCPort.Intact(probe)&&KCPort.Extended(probe)&&behind>36&&err.magnitude<64&&
                    (r.rb.linearVelocity-v).magnitude<12)final=true;
                if(final&&(!clear||!KCPort.Intact(probe)||!Deploy(unit)||range>170))final=false;
                Vector3 want;
                if(final){
                    var axis=hose.head.forward;
                    var tip=KCPort.Position(probe);
                    var gap=hose.head.position-tip;
                    float axial=Vector3.Dot(gap,axis);
                    var cross=gap-axis*axial;
                    if(hose.Flowing){
                        if(exitOffset==Vector3.zero)exitOffset=d.transform.InverseTransformDirection(hose.head.position-origin);
                        // Keep the centre reel near mid-stroke through a turn. The outer
                        // 32 cm are breakaway margin, not a position target.
                        gap=d.transform.TransformDirection(exitOffset+Vector3.forward*2.05f)+origin-tip;
                        if(station.Active)trim=Vector3.MoveTowards(trim,Vector3.zero,Time.fixedDeltaTime*.35f);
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
                if(closeFormation&&station.Active){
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
