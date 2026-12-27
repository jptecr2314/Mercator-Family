using UnityEngine;

namespace JP.MercatorVtol
{
    internal static partial class KCService
    {
        // Flight assistance belongs to the local pilot. The existing radio, queue,
        // tanker clearance, contact solver and fuel authority remain in charge.
        static ContactPilot contact;
        internal static bool ContactOn(Aircraft a)=>AutoOn(a);
        internal static bool Guiding(Aircraft a,Aircraft tanker)=>AutoOn(a)&&contact.active&&contact.lead==tanker;
        static bool AutoOn(Aircraft a)=>contact!=null&&a&&contact.receiver==a;
        internal static Command AutoOption(Aircraft a)=>AutoOn(a)?Command.TakeControl:Command.AutoContact;
        // The player mapper also runs between physics steps. Keep the indicated
        // throttle in sync without changing bindings or the manual lever memory.
        internal static void AutoThrottle(Pilot pilot,ControlInputs inputs){
            if(contact!=null&&contact.active&&pilot!=null&&pilot.aircraft==contact.receiver&&pilot==Seat(contact.receiver))
                inputs.throttle=contact.throttle;
        }
        static void ArmAuto(Aircraft a){
            if(AutoOn(a))return;
            if(!Fit(a)){Tell(FlightGate(a));return;}
            if(!a.LocalSim||!a.autopilot||!a.Ignition||a.IsAutoHoverEnabled()){
                Tell("AUTO UNAVAILABLE / CHECK PILOT AND HOVER");return;
            }
            if(!Reserved(a)){
                if(CheckReceiver(a) is string reason){Tell(reason);return;}
                if(!TryRequest(a)){if(FamilyNet.Client)Tell("NO KC-75 AVAILABLE");return;}
            }
            contact=new ContactPilot(a);
            Tell("AUTO ARMED / JOIN BEHIND WITHIN 300 M");
        }
        static void ReleaseAuto(Aircraft a){
            if(!AutoOn(a))return;
            contact=null;
            if(LocalPilot(a))Tell("AUTO OFF / YOUR CONTROLS");
        }
        static void WatchAuto(){
            if(contact==null)return;
            var a=contact.receiver;
            if(!a||!LocalPilot(a)){contact=null;return;}
            if(!contact.Valid())ReleaseAuto(a);
        }
        // Native AutoAim calls FilterInputs itself. Allow that inner call only
        // once and never suppress the player's filter when the assist is idle.
        static bool AutoInput(Aircraft __instance){
            var p=contact;
            if(p==null||p.steering||p.receiver!=__instance)return true;
            if(!LocalPilot(__instance)||!p.Valid()){ReleaseAuto(__instance);return true;}
            p.steering=true;
            try{
                if(!p.Fly())return true;
                p.throttle=__instance.GetInputs().throttle;
                return false;
            }
            finally{p.steering=false;}
        }

        sealed class ContactPilot
        {
            internal readonly Aircraft receiver;
            internal Aircraft lead;
            internal bool active,steering;
            internal string cue;
            internal float throttle;
            readonly Guide guide=new Guide();
            readonly float armedAt=Time.time;
            KCHose station;
            Vector3 hold;
            float started;
            bool final,wet,confirmed;
            float below=KCHose.Overflight;
            internal ContactPilot(Aircraft a){receiver=a;confirmed=Reserved(a);}
            internal bool Valid(){
                var a=receiver;
                if(!a.LocalSim||!a.autopilot||!a.Ignition||!Receiver(a)||!Fit(a)||a.IsAutoHoverEnabled())return false;
                if(Reserved(a)){confirmed=true;return true;}
                return !confirmed&&FamilyNet.Client&&Time.time-armedAt<4;
            }
            internal string Status(){
                string phase=wet?"CONNECTED":final?"FINAL":"ALIGN";
                string detail=wet&&station?$"+{station.SessionKg:0} KG   {receiver.GetFuelLevel()*100:0.0}%":"REFUEL / TAKE CONTROL";
                return $"AUTO   /   {phase}\n{detail}";
            }
            bool Stop(){ReleaseAuto(receiver);return false;}
            internal bool Fly(){
                var a=receiver;
                cue=null;
                if(!Instruments(a,out var u,out var h,out _,out var tanker)||tanker||
                    !Cleared(u,a)||u.Paused||!h.head||!h.outlet||h.target&&h.target!=a)
                    return active?Stop():false;
                var d=u.plane;
                var p=KCPort.Fitted(a);
                if(!d||!Air(d)||d.NetworkHQ!=a.NetworkHQ)
                    return active?Stop():false;

                var input=a.GetInputs();
                var trail=d.transform.InverseTransformPoint(a.transform.position);
                var dv=a.rb.linearVelocity-d.rb.linearVelocity;
                bool manual=!RadialMenuMain.IsInUse()&&
                    (Mathf.Abs(input.pitch)>.55f||Mathf.Abs(input.roll)>.55f||Mathf.Abs(input.yaw)>.55f||
                     GameManager.playerInput?.GetButton("Brake")==true);
                if(!active){
                    if(trail.z> -25||Mathf.Abs(trail.x)>65||Mathf.Abs(trail.y)>45||trail.sqrMagnitude>300*300)
                        cue="JOIN 100-200 M BEHIND";
                    else if(Vector3.Dot(a.transform.forward,d.transform.forward)<.96f)cue="MATCH HEADING";
                    else if(dv.sqrMagnitude>12*12)cue="MATCH SPEED";
                    else if(Mathf.Abs(d.transform.right.y)>.38f||!InBand(d,a))cue="WAIT FOR STEADY TANKER";
                    else if(manual)cue="CENTRE CONTROLS / RELEASE BRAKE";
                    if(cue!=null)return false;
                    active=true;started=Time.time;station=h;lead=d;
                    Tell("AUTO CONTACT / REFUEL TO TAKE CONTROL");
                }
                if(manual||station!=h||trail.z> -16||dv.magnitude>17||Mathf.Abs(d.transform.right.y)>.44f||
                   (!wet&&Time.time-started>AssistTime(a))||wet&&(!h.HoldingContact||h.target!=a))return Stop();

                if(p&&!KCPort.Intact(p))return Stop();
                if(!p||!KCPort.Extended(p)||h.Travel<1){
                    if(wet||final||Time.time-started>15)return Stop();
                    // Match velocity while both mechanisms extend. Never chase
                    // a head that is still inside the fairing.
                    float side=h.Boom?0:d.transform.InverseTransformPoint(h.outlet.position).x;
                    // Keep the two approaches on each wing staggered in trail.
                    float trailDistance=h.Boom?110:82+h.reach;
                    var staging=d.transform.TransformPoint(new Vector3(side,-10,-trailDistance));
                    guide.Aim(a,d.rb.linearVelocity+Vector3.ClampMagnitude((staging-a.transform.position)*.32f,5),true,contactAssist:true);
                    return true;
                }
                var tip=KCPort.Position(p)+FamilyNet.PilotPhase(d,a);
                var axis=h.Boom?d.transform.forward:h.head.forward;
                var target=h.Boom?h.BoomStation:h.head.position;
                if(h.Boom&&!wet&&!h.HoldingContact){
                    // Keep the receiver below the extended nozzle while its nose
                    // and canopy pass underneath. Close vertically only after
                    // the door itself is underneath the stationary service point.
                    var offset=target-tip;
                    var horizontal=Vector3.ProjectOnPlane(offset,d.transform.up);
                    if(!final&&horizontal.sqrMagnitude<.36f*.36f&&dv.sqrMagnitude<2.8f*2.8f)
                        final=true;
                    if(horizontal.sqrMagnitude>1.3f*1.3f)final=false;
                    below=Mathf.MoveTowards(below,final?0:KCHose.Overflight,
                        Time.fixedDeltaTime*(final?.72f:2.5f));
                    target-=d.transform.up*below;
                }
                if(h.Flowing&&h.target==a&&!wet){
                    wet=true;
                    // Stop chasing the hose once its head starts following our probe.
                    hold=d.transform.InverseTransformPoint(tip+axis*1.55f);
                }
                if(wet&&!h.Boom)target=d.transform.TransformPoint(hold);
                var gap=target-tip;
                float axial=Vector3.Dot(gap,axis);
                var cross=gap-axis*axial;
                if(!wet&&!h.Boom){
                    if(!final&&cross.magnitude<.11f&&axial>=.62f&&axial<5&&dv.magnitude<2.8f)
                        final=true;
                    if(axial<-.16f||cross.magnitude>.35f)final=false;
                }
                // Acquire the centreline aft of the basket, then pass through
                // the rim from behind. The boom flies to the door on its own.
                float stand=Mathf.Clamp(1.2f+cross.magnitude*.7f,1.2f,25);
                if(h.Boom)stand=Mathf.Clamp((cross.magnitude-.6f)*2,0,20);
                else if(final)stand=-.035f;
                if(wet)stand=0;
                float speed=Mathf.Clamp((axial-stand)*.9f,-3,Mathf.Clamp(axial*.23f,.42f,9));
                var delta=Vector3.ClampMagnitude(cross*1.6f,5)+axis*speed;
                var v=d.rb.linearVelocity;
                var turn=Vector3.up*d.rb.angularVelocity.y;
                float bank=-Mathf.Asin(Mathf.Clamp(d.transform.right.y,-1,1))*Mathf.Rad2Deg;
                // Use velocities at the joint, not the two centres of mass.
                var want=d.rb.GetPointVelocity(target)-(a.rb.GetPointVelocity(tip)-a.rb.linearVelocity)+delta;
                guide.Aim(a,want,true,matchBank:bank,feedForward:Vector3.Cross(turn,v),contactAssist:true);
                return true;
            }
        }
    }
}
