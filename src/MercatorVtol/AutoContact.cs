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
        internal static string ReceiverMode(Aircraft a)=>AutoOn(a)?contact.Mode:"RX";
        internal static string TrimCue(Aircraft a)=>AutoOn(a)?contact.Trim:null;
        internal static bool WaitingForTrim(Aircraft a,Aircraft tanker)=>
            Guiding(a,tanker)&&contact.Waiting;
        internal static Vector3 InstrumentPhase(Aircraft a,KCHose arm)=>
            AutoOn(a)&&contact.station==arm&&!arm.HoldingContact&&contact.lead?
                FamilyNet.PilotPhase(contact.lead,a):Vector3.zero;

        // Keep the native lever integrator at the power actually being flown.
        // A held trim key must be released before it can command full throttle.
        static Aircraft pickup;
        static float heldAxis,heldPower;
        static float Axis()=>Mathf.Clamp(GameManager.playerInput?.GetAxisRaw("Throttle")??0,-1,1);
        internal static void AutoThrottle(Pilot pilot,ControlInputs inputs,ref float memory,bool collective){
            if((contact==null&&!pickup)||pilot==null||!pilot.aircraft||pilot!=Seat(pilot.aircraft))return;
            var a=pilot.aircraft;
            bool inverted=collective&&PlayerSettings.invertCollective;
            if(AutoOn(a)&&contact.active){
                contact.Sample(Axis(),inverted);
                inputs.throttle=contact.throttle;
            }else if(pickup&&a==pickup){
                float raw=Axis();
                if(Mathf.Abs(raw-heldAxis)>.035f){
                    pickup=null;
                    // A new absolute-axis sample can jump straight to its stop.
                    inputs.throttle=Mathf.MoveTowards(heldPower,inputs.throttle,Time.deltaTime);
                }else{
                    inputs.throttle=heldPower;
                    if(Mathf.Abs(raw)<=.035f)pickup=null;
                }
            }else return;
            float lever=inverted?1-inputs.throttle:inputs.throttle;
            memory=PlayerSettings.throttleUseNegative?2*lever-1:lever;
        }
        static void ArmAuto(Aircraft a,bool semi){
            if(AutoOn(a))return;
            if(!Fit(a)){Tell(FlightGate(a));return;}
            if(!a.LocalSim||!a.autopilot||!a.Ignition||a.IsAutoHoverEnabled()){
                Tell("AUTO UNAVAILABLE / CHECK PILOT AND HOVER");return;
            }
            if(!Reserved(a)){
                if(CheckReceiver(a) is string reason){Tell(reason);return;}
                if(!TryRequest(a)){if(FamilyNet.Client)Tell("NO KC-75 AVAILABLE");return;}
            }
            contact=new ContactPilot(a,semi);
            Tell(contact.Mode+" ARMED / JOIN BEHIND WITHIN 300 M");
        }
        static void ReleaseAuto(Aircraft a){
            if(!AutoOn(a))return;
            string mode=contact.Mode;
            if(contact.active&&LocalPilot(a)){
                if(FamilyNet.Client&&contact.station&&contact.station.HoldingContact&&contact.station.target==a)
                    FamilyNet.Track(a).handoverArm=contact.station;
                heldAxis=Axis();heldPower=contact.throttle;
                pickup=a;
            }
            contact=null;
            if(LocalPilot(a))Tell(mode+" OFF / YOUR CONTROLS");
        }
        static void WatchAuto(){
            if(pickup&&!LocalPilot(pickup))pickup=null;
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
            internal KCHose station;
            Vector3 hold,centreBias;
            float lastRange,requestedRate,rateBias;
            bool trackingRate;
            float BasketRate(float range,float rate,bool close){
                // In an orbit the two wing stations travel at different speeds.
                // Learn the difference from progress along the basket axis.
                // Compare against the commanded rate before compensation so a
                // stationary error cannot wind up the correction without limit.
                if(!close){
                    trackingRate=false;rateBias=0;
                    return rate;
                }
                float dt=Time.fixedDeltaTime;
                if(trackingRate){
                    float missed=requestedRate*dt-(lastRange-range);
                    if(Mathf.Abs(missed)<.35f)
                        rateBias=Mathf.Clamp(rateBias+.65f*missed,-.95f,.95f);
                }
                trackingRate=true;lastRange=range;requestedRate=rate;
                return rate+rateBias;
            }
            float started;
            bool final,wet,confirmed;
            float below=KCHose.Overflight;
            readonly bool semi;
            internal string Mode=>semi?"SEMI":"AUTO";
            internal string Trim {get;private set;}
            float trim,neutral,standOff=1.2f;
            bool axisMoved;
            bool ready;
            internal bool Waiting=>semi&&!wet&&(!ready||standOff>0);
            internal ContactPilot(Aircraft a,bool semi){
                receiver=a;confirmed=Reserved(a);this.semi=semi;
                neutral=Axis();
            }
            internal void Sample(float raw,bool inverted){
                if(!semi)return;
                trim=0;
                // Reacquiring the basket must not make a held forward command
                // the new neutral. No trim is applied outside the final.
                if(!ready){if(!axisMoved)neutral=raw;return;}
                if(wet||Time.timeScale<=0||RadialMenuMain.IsInUse()||
                   GameManager.playerInput?.GetButton("Axis Modifier")==true)return;
                // Keyboard / relative axis springs to zero. A physical lever
                // trims about its own position on entry to the final approach.
                if(!axisMoved){
                    if(Mathf.Abs(raw-neutral)<=.04f)return;
                    // At a stop, first pull the lever back into travel to
                    // establish a usable centre without a reversed command.
                    if(Mathf.Abs(neutral)>.95f&&Mathf.Sign(raw)==Mathf.Sign(neutral)){
                        if(Mathf.Abs(raw)>.8f)return;
                        neutral=raw;
                    }else if(Mathf.Abs(neutral)>.95f)neutral=0;
                    axisMoved=true;
                }
                float delta=raw-neutral;
                if(Mathf.Abs(delta)>.04f)trim=Mathf.Clamp(delta*3,-1,1)*(inverted?-1:1);
            }
            float Adjust(float axial,float radial,float relative,bool boom){
                if(ready&&(axial>6||axial<-.25f||relative>3.5f)){ready=false;return 1.2f;}
                if(!ready&&axial<4&&axial>-.16f&&radial<.28f&&relative<2.8f){
                    ready=true;
                    standOff=1.2f;
                }
                if(!ready)return 1.2f;
                bool safe=radial<(boom?.25f:.16f)&&relative<2.8f;
                if(!safe&&radial>.35f){ready=false;standOff=1.2f;return standOff;}
                float limit=boom?0:-.035f;
                float command=safe?trim:Mathf.Min(0,trim);
                standOff=Mathf.Clamp(standOff-command*.65f*Time.fixedDeltaTime,limit,3);
                Trim=!safe?"ALIGN":command<0?"BACK":standOff<=limit?"HOLD":command>0?"CLOSING":"THR + / -";
                return standOff;
            }
            internal bool Valid(){
                var a=receiver;
                if(!a.LocalSim||!a.autopilot||!a.Ignition||!Receiver(a)||!Fit(a)||a.IsAutoHoverEnabled())return false;
                if(Reserved(a)){confirmed=true;return true;}
                return !confirmed&&FamilyNet.Client&&Time.time-armedAt<4;
            }
            internal string Status(){
                string phase=wet?(station&&station.Flowing?"CONNECTED":"HOLD"):final||ready?"FINAL":"ALIGN";
                string detail=wet&&station?$"+{station.SessionKg:0} KG   {receiver.GetFuelLevel()*100:0.0}%":"REFUEL / TAKE CONTROL";
                return $"{Mode}   /   {phase}\n{Trim??detail}";
            }
            bool Stop(){ReleaseAuto(receiver);return false;}
            internal bool Fly(){
                var a=receiver;
                cue=Trim=null;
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
                    pickup=null;
                    Tell(Mode+" CONTACT / REFUEL TO TAKE CONTROL");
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
                float manualStand=0;
                if(semi&&!wet&&!h.HoldingContact){
                    var offset=target-tip;
                    float along=Vector3.Dot(offset,axis);
                    float radial=h.Boom?Mathf.Abs(Vector3.Dot(offset,d.transform.right)):Vector3.ProjectOnPlane(offset,axis).magnitude;
                    manualStand=Adjust(along,radial,dv.magnitude,h.Boom);
                }
                if(h.Boom&&!wet&&!h.HoldingContact){
                    // Keep the receiver below the extended nozzle while its nose
                    // and canopy pass underneath. Close vertically only after
                    // the door itself is underneath the stationary service point.
                    var offset=target-tip;
                    var horizontal=Vector3.ProjectOnPlane(offset,d.transform.up);
                    if(!final&&(!semi||manualStand<=0)&&horizontal.sqrMagnitude<.36f*.36f&&dv.sqrMagnitude<2.8f*2.8f)
                        final=true;
                    if(horizontal.sqrMagnitude>1.3f*1.3f||semi&&manualStand>.35f)final=false;
                    below=Mathf.MoveTowards(below,final?0:KCHose.Overflight,
                        Time.fixedDeltaTime*(final?.72f:2.5f));
                    target-=d.transform.up*below;
                }
                if(h.HoldingContact&&h.target==a&&!wet){
                    wet=true;
                    trackingRate=false; // hold uses a new axial origin
                    // The boom may reach the door while we are still below its
                    // idle point. Hold that actual seat. Only a hose needs slack.
                    hold=d.transform.InverseTransformPoint(h.Boom?tip:tip+axis*1.55f);
                }
                if(wet)target=d.transform.TransformPoint(hold);
                var gap=target-tip;
                float axial=Vector3.Dot(gap,axis);
                var cross=gap-axis*axial;
                if(!wet&&!h.Boom){
                    if(semi)final=ready;
                    else if(!final&&cross.magnitude<.11f&&axial>=.62f&&axial<5&&dv.magnitude<2.8f)
                        final=true;
                    if(axial<-.16f||cross.magnitude>.35f)final=false;
                }
                // Acquire the centreline aft of the basket, then pass through
                // the rim from behind. The boom flies to the door on its own.
                float stand=Mathf.Clamp(1.2f+cross.magnitude*.7f,1.2f,25);
                if(h.Boom)stand=Mathf.Clamp((cross.magnitude-.6f)*2,0,20);
                else if(final)stand=-.035f;
                if(semi&&!wet&&!h.HoldingContact){
                    if(h.Boom)stand=Mathf.Max(stand,manualStand);
                    else if(ready)stand=manualStand;
                }
                if(wet)stand=0;
                float speed=Mathf.Clamp((axial-stand)*.9f,-3,Mathf.Clamp(axial*.23f,.42f,9));
                speed=BasketRate(axial,speed,FamilyNet.Client&&!h.Boom&&
                    axial>-.4f&&axial<6&&cross.sqrMagnitude<.6f*.6f&&dv.sqrMagnitude<9);
                var delta=Vector3.ClampMagnitude(cross*1.6f,5)+axis*speed;
                // A turning remote tanker can leave a small steady cross-track
                // error. Trim only perpendicular to the hose, never through
                // the rim. Lose the bias on a wave-off or a successful latch.
                if(!wet&&!h.Boom&&FamilyNet.Client&&axial>-.16f&&axial<4&&
                   cross.sqrMagnitude<.35f*.35f&&dv.sqrMagnitude<2.8f*2.8f){
                    centreBias=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(centreBias,axis)+
                        cross*(.85f*Time.fixedDeltaTime),.45f);
                    delta+=centreBias;
                }else centreBias=Vector3.zero;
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
