using System;
using System.Linq;
using UnityEngine;

namespace JP.MercatorVtol
{
    internal static partial class KCService
    {
        internal static float Remaining(Aircraft a)=>requests.TryGetValue(a,out var c)?Mathf.Max(0,c.until-Time.time):0;
        internal static Aircraft Assignment(Aircraft a,out uint flags){
            var j=Job(a);
            if(j!=null&&j.d==a)j=j.Focus;
            flags=(Reserved(a)?16u:0)|(j!=null&&j.clear?32u:0)|(j!=null&&j.queue.ContainsKey(a)?64u:0);
            if(j!=null&&j.r&&(j.r==a||j.d==a))flags|=(uint)j.Index<<11;
            if(requests.TryGetValue(a,out var c))flags|=c.launched?512u:c.waiting?1280u:256u;
            return j==null?null:j.d==a?j.r:j.d;
        }
    }

    internal static partial class FamilyNet
    {
        internal static bool Busy(Aircraft a){
            var l=Track(a);
            return l.reserved && Time.time-l.serviceAt<1.5f;
        }
        internal static void Radio(Aircraft a,Command cmd,Aircraft assigned){
            Send(a,new FamilyFrame{op=Op.Command,bits=(uint)cmd,other=assigned?assigned.NetId:0},true);
        }
        static void Serve(Aircraft a,FamilyFrame f){
            if(f.bits==0||f.bits>=(uint)Command.Back)return;
            var cmd=(Command)f.bits;
            if(!KCService.Options(a).Contains(cmd)){
                if(cmd==Command.Request)KCService.Reply(a,"REQUEST ALREADY ACTIVE");
                return;
            }
            var assigned=Resolve(f.other);
            if((cmd==Command.Clear||cmd==Command.Breakaway) && (!assigned||assigned!=KCService.Client(a)))return;
            KCService.Execute(a,cmd,assigned);
        }
        internal static string StatusText(Aircraft a){
            var l=Track(a);
            if(Time.time-l.serviceAt>1.4f)return null;
            if(l.awaiting)return KCService.Progress(l.launched,l.deadline-Time.time,l.waitingSlot);
            if(l.queued)return "REFUEL   /   KC-75\nHOLD FOR SEQUENCE";
            var peer=l.assignment;
            if(!peer)return null;
            if(!KCService.Receiver(a)&&a.TryGetComponent<KCTransfer>(out var u)){
                if(u.arms.Any(h=>h&&h.Flowing))return null;
                return "KC-75   /   "+peer.definition.code+"\n"+(!u.Commanded?"DEPLOY STATION":u.arms[l.armIndex].Travel<1?"DEPLOYING":!KCService.InBand(a,peer)?KCService.SpeedCue(peer):!l.clear?"CLEAR VIA REFUEL":"CLEARED FOR CONTACT");
            }
            if(!peer.TryGetComponent<KCTransfer>(out var donor)||donor.arms.Any(h=>h&&h.target==a))return null;
            var d=peer.transform.position-a.transform.position;
            int bearing=Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,360))%360;
            return $"KC-75   BRG {bearing:000}   {d.magnitude/1000:0.0} KM\n{peer.transform.GlobalPosition().y:0} M   {RefuelSpeed.Air(peer.rb.linearVelocity.magnitude)}   "+(l.clear?KCService.Join(a):"STANDBY");
        }
        // The server alone evaluates contact and meters fuel. A gauge is only a
        // ceiling on what can be paid or received, never a transfer request.
        static bool Fresh(Aircraft a,Link l)=>RemotePilot(a)&&l.controller==a.Player.Owner&&Time.unscaledTime-l.gaugeAt<1.5f;
        static float Capacity(Aircraft a)=>a.GetFuelTanks().Where(t=>t).Sum(t=>t.FuelCapacity);
        internal static float AvailableFuel(Aircraft a){
            float fuel=a.GetFuelQuantity();
            if(!Online||!Host||a.LocalSim)return fuel;
            var l=Track(a);
            return Fresh(a,l)?Mathf.Min(l.gauge,fuel):0;
        }
        internal static float Room(Aircraft a){
            if(!Online||a.LocalSim)return float.MaxValue;
            var l=Track(a);
            return Fresh(a,l)?Mathf.Max(0,Capacity(a)-l.gauge-.02f):0;
        }
        internal static void Account(Aircraft a,float delta){
            if(!Online||!Host||a.LocalSim||!RemotePilot(a))return;
            var l=Track(a);l.gauge+=delta;l.accounted+=delta;
            Send(a,new FamilyFrame{op=Op.Fuel,x=delta,seq=++l.serial},true,true);
        }
        static void Gauge(Aircraft a,Link l,FamilyFrame f){
            if(!KCService.Supported(a)&&a.definition.jsonKey!=Mercator.Key)return;
            if(f.seq<=l.lastGauge || Time.unscaledTime-l.gaugeAt<.035f || f.x<0 || f.x>Capacity(a)+1 || Mathf.Abs(f.y)>Mathf.Abs(l.accounted)+.1f)return;
            l.lastGauge=f.seq;l.gauge=f.x+l.accounted-f.y;l.gaugeAt=Time.unscaledTime;
            l.lead=Resolve(f.other);l.spacing=f.z;l.stamp=Time.time;
            if(l.lead && (!KC75.IsTanker(l.lead.definition) || l.lead.NetworkHQ!=a.NetworkHQ))l.lead=null;
            l.tipValid=l.lead&&(f.bits==1||f.bits==3)&&f.a.sqrMagnitude<145*145;
            l.waitForTrim=l.tipValid&&f.bits==3;
            l.reportedTip=f.a;
        }
        // Bit 1 can only delay a new latch on this receiver's own station.
        // Clearance, physical contact and pumping still belong to the host.
        internal static bool WaitingForTrim(Aircraft tanker,Aircraft a){
            if(a.LocalSim)return KCService.WaitingForTrim(a,tanker);
            if(!Host||!Online)return false;
            var l=Track(a);
            return l.waitForTrim&&l.lead==tanker&&Fresh(a,l);
        }
        // Different native transform clocks put a guest several metres aft.
        // This offset is for the contact solver only, never a Rigidbody correction.
        internal static Vector3 Lag(Aircraft tanker,Aircraft receiver){
            if(!Online || receiver.LocalSim)return Vector3.zero;
            var l=Track(receiver);
            if(l.lead!=tanker||!Fresh(receiver,l)||Time.time-l.stamp>.4f)return Vector3.zero;
            var axis=tanker.rb.linearVelocity.normalized;
            float separation=Vector3.Dot(receiver.transform.position-tanker.transform.position,axis);
            float error=l.spacing-separation+Vector3.Dot(receiver.rb.linearVelocity-tanker.rb.linearVelocity,axis)*(Time.time-l.stamp);
            return Mathf.Abs(error)<=Mathf.Min(44,tanker.rb.linearVelocity.magnitude*.275f)?axis*error:Vector3.zero;
        }
        // A longitudinal jump can invalidate the entire tip correction,
        // including its small lateral component. An independent fresh gauge
        // can confirm that the old seat is still nearby during a pump pause.
        internal static bool NearSeat(Aircraft tanker,Aircraft receiver,Vector3 seat){
            var l=Track(receiver);
            return l.tipValid&&l.lead==tanker&&Fresh(receiver,l)&&Time.time-l.stamp<=.16f&&
                (l.reportedTip-seat).sqrMagnitude<.14f*.14f;
        }
        internal static Vector3 ContactTip(Aircraft tanker,Aircraft receiver,Vector3 tip){
            if(!Online||receiver.LocalSim)return tip;
            var l=Track(receiver);
            var estimated=tip+Lag(tanker,receiver);
            // Limit the remaining error from roll/interpolation to less than a
            // basket radius. Never accept contact, fuel or an aircraft pose by RPC.
            if(!l.tipValid||l.lead!=tanker||!Fresh(receiver,l)||Time.time-l.stamp>.24f)return estimated;
            var measured=tanker.transform.TransformPoint(l.reportedTip);
            var delta=measured-estimated;
            if(delta.sqrMagnitude>.44f*.44f)return estimated;
            return measured;
        }
        // The native remote tanker is interpolated on a different clock to
        // the local pilot. Use one longitudinal reference for both the client's
        // director and the gauge. Never write the prediction to either aircraft.
        static Vector3 Phase(Aircraft d,Aircraft a,Link l,bool sample){
            var delta=a.transform.position-d.transform.position;
            var dv=a.rb.linearVelocity-d.rb.linearVelocity;
            float dt=Time.fixedTime-l.sampledAt;
            var axis=d.rb.linearVelocity.normalized;
            float correction=0;
            if(l.sampledTanker==d&&dt>=0&&dt<.25f&&dv.sqrMagnitude<225){
                var predicted=l.separation+(l.relativeSpeed+dv)*(.5f*dt);
                float residual=Vector3.Dot(predicted-delta,axis);
                // Bound compensation continuously. Crossing the cap must not
                // cause a jump from two physics ticks to zero on the next frame.
                float limit=Mathf.Min(6,d.rb.linearVelocity.magnitude*Time.fixedDeltaTime*2.1f);
                float rate=dv.sqrMagnitude<9?.18f:2f;
                correction=Mathf.Clamp(residual,-limit,limit);
                if(sample)correction=Mathf.MoveTowards(correction,0,dt*rate);
            }
            if(sample){
                l.separation=delta+axis*correction;l.sampledAt=Time.fixedTime;
                l.relativeSpeed=dv;l.sampledTanker=d;
            }
            return axis*correction;
        }
        static bool SameLatch(Link l,Aircraft d,Aircraft a)=>l.sampledTanker==d&&l.handoverArm&&
            l.handoverArm.target==a&&l.handoverArm.HoldingContact;
        internal static Vector3 PilotPhase(Aircraft d,Aircraft a){
            if(!Client||!a.LocalSim)return Vector3.zero;
            var l=Track(a);
            return KCService.Guiding(a,d)||SameLatch(l,d,a)?Phase(d,a,l,false):Vector3.zero;
        }
        static void ReportGauge(Aircraft a,Link l){
            if(!Client||!a.LocalSim||!GameManager.IsLocalAircraft(a))return;
            Aircraft closest=null;float best=200*200;
            if(KCService.Receiver(a)){
                foreach(var d in UnitRegistry.allAircraft){
                    if(!d||d==a||d.disabled||!d.definition||!KC75.IsTanker(d.definition)||a.NetworkHQ!=d.NetworkHQ)continue;
                    float distance=(a.transform.position-d.transform.position).sqrMagnitude;
                    if(distance<best){best=distance;closest=d;}
                }
            }
            // Take Control releases flight inputs immediately. Keep the same
            // network clock until this seat unlocks, or the gauge can report
            // a jump of several metres without either aircraft moving.
            bool guided=closest&&KCService.Guiding(a,closest);
            bool handover=!guided&&closest&&SameLatch(l,closest,a);
            if(!handover)l.handoverArm=null;
            if(!guided&&!handover)l.sampledTanker=null;
            var advance=guided||handover?Phase(closest,a,l,true):Vector3.zero;
            var port=closest?KCPort.Fitted(a):null;
            bool extended=port&&KCPort.Intact(port)&&KCPort.Extended(port);
            Send(a,new FamilyFrame{op=Op.Gauge,seq=++l.serial,other=closest?closest.NetId:0,x=a.GetFuelQuantity(),y=l.applied,
                bits=!extended?0u:guided&&KCService.WaitingForTrim(a,closest)?3u:1u,a=extended?closest.transform.InverseTransformPoint(KCPort.Position(port)+advance):Vector3.zero,
                z=closest?Vector3.Dot(a.transform.position-closest.transform.position+advance,closest.rb.linearVelocity.normalized):0});
        }
        static void ServiceSample(Aircraft a,Link l){
            if(Client){
                ReportGauge(a,l);
                if(l.probe && Time.time-l.serviceAt>1.5f){
                    l.probe=false;KCPort.Set(KCPort.Fitted(a),false);
                }
                return;
            }
            bool tanker=a.TryGetComponent<KCTransfer>(out var unit);
            var partner=KCService.Assignment(a,out var flags);
            if(tanker){
                if(unit.arms==null)return;
                flags|=(unit.Manual?1u:0)|(unit.Paused?2u:0)|(unit.Commanded?4u:0)|(unit.Offering?8u:0);
                if(unit.Travel>0){
                    for(int i=0;i<unit.arms.Length;i++){
                        var arm=unit.arms[i];
                        if(!arm||!arm.head||!arm.outlet)continue;
                        // Wing flex differs between native local and remote physics.
                        // Send basket and probe in the same tanker frame. A boom
                        // remains relative to its rigid pivot.
                        var v=arm.Boom?a.transform.InverseTransformDirection(arm.head.position-arm.outlet.position):
                            a.transform.InverseTransformPoint(arm.head.position);
                        Send(a,new FamilyFrame{op=Op.Hose,bits=(uint)i|(arm.InBasket?256u:0)|(arm.Flowing?512u:0)|((uint)arm.LampCode<<10)|
                            (arm.HoldingContact?KCHose.LatchBit:0),
                            seq=++l.serial,other=arm.target?arm.target.NetId:0,x=arm.Live?arm.Travel:0,y=arm.PaidLength,z=arm.SessionKg,
                            w=arm.Delivered,a=v,b=arm.Boom?arm.FinAngles:a.transform.InverseTransformDirection(arm.head.forward)});
                    }
                }
            }
            if(!tanker||unit.Paused){
                var port=KCPort.Fitted(a);
                bool requested=KCPort.Requested(port);
                if(!tanker && !requested && !l.probe && !partner && !l.reserved && !a.Player)return;
                if(requested)flags|=128;
                l.probe=requested;l.reserved=(flags&16)!=0;
            }
            // Assignment is private to the pilot. Observers only need equipment pose.
            // Send health even when all equipment is stowed, including to late joiners.
            uint health=tanker?(uint)Mathf.CeilToInt(unit.arms[4].Integrity)<<16:0;
            var status=new FamilyFrame{op=Op.Status,bits=(flags&143u)|health,seq=++l.serial,x=tanker?unit.Travel:0,y=tanker?unit.Delivered:0};
            Send(a,status);
            if(RemotePilot(a)){
                status.z=KCService.RequestTime(105);status.w=KCService.Remaining(a);status.op=Op.Probe;status.bits=flags|health;status.other=partner?partner.NetId:0;
                Send(a,status,false,true);
            }
        }
        static void ServiceView(Aircraft a,Link l,FamilyFrame f){
            if(f.op==Op.Fuel){
                if(!a.LocalSim||!GameManager.IsLocalAircraft(a)||f.seq<=l.lastFuel)return;
                l.lastFuel=f.seq;
                if(f.x>0 && f.x<=12 && KCPort.Supports(a))KCTransfer.Credit(a,f.x);
                else if(f.x<0 && f.x>=-12 && a.TryGetComponent<KCTransfer>(out var source))source.Debit(-f.x);
                else if(a.definition.jsonKey==Mercator.Key && f.x<0 && f.x>=-500) a.UseFuel(-f.x);
                else return;
                l.applied+=f.x;return;
            }
            if(!KCService.Supported(a))return;
            bool tanker=a.TryGetComponent<KCTransfer>(out var u);
            if(f.op==Op.Hose && tanker && u.arms!=null){
                int n=(int)(f.bits&255);if(n>=u.arms.Length||!u.arms[n])return;
                if(l.hoseSeq==null||l.hoseSeq.Length!=u.arms.Length)l.hoseSeq=new uint[u.arms.Length];
                if(f.seq<=l.hoseSeq[n] || (u.Travel<=0 && f.seq<=l.lastStatus))return;
                l.hoseSeq[n]=f.seq;
                u.arms[n].Display(a,Resolve(f.other),f);return;
            }
            if(f.op!=Op.Status && f.op!=Op.Probe)return;
            bool owner=a.LocalSim&&GameManager.IsLocalAircraft(a);
            if((f.op==Op.Probe)!=owner || f.seq<=l.lastStatus)return;
            l.lastStatus=f.seq;l.serviceAt=Time.time;
            l.armIndex=Math.Min(4,(int)((f.bits>>11)&7));l.assistTime=Mathf.Clamp(f.z,1,1800);
            l.waitingSlot=(f.bits&1024)!=0;l.awaiting=(f.bits&768)!=0;l.launched=(f.bits&512)!=0;l.deadline=Time.time+f.w;
            l.assignment=Resolve(f.other);l.reserved=(f.bits&16)!=0;l.clear=(f.bits&32)!=0;l.queued=(f.bits&64)!=0;
            if(tanker){
                if(u.Travel>0 && f.x<=0)foreach(var h in u.arms)if(h)h.Stow();
                u.arms[4].Condition(Mathf.Min(100,(f.bits>>16)&127u));
                u.Display(f.x,f.y,f.bits);
            }
            if(!tanker||u.Paused||l.probe){
                bool extend=(f.bits&128)!=0;
                if(extend||l.probe)KCPort.Set(extend?KCPort.Find(a):KCPort.Fitted(a),extend);
                l.probe=extend;
            }
        }
    }
}
