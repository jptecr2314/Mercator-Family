using UnityEngine;
using JP.MercatorVtol.Receiver;

namespace JP.MercatorVtol
{
    // One independent reel. The Buddy solver stores offsets relative to the fairlead.
    public sealed partial class KCHose : MonoBehaviour
    {
        public UnitPart owner;
        public Transform outlet,head;
        public float reach;
        public Aircraft target;
        public float retry;
        // Travel belongs to this reel or boom. A reservation can precede the
        // physical capture and must not open a second hose for the same pilot.
        public float Travel {get;private set;}
        internal Aircraft approach;
        internal float trailUntil;
        internal Aircraft Occupant=>target?target:Time.time<trailUntil?approach:null;
        internal void Select(Aircraft receiver){
            approach=receiver;trailUntil=Time.time+.75f;
        }
        internal void ReleaseApproach(){approach=null;trailUntil=0;}
        internal void Drive(KCTransfer unit,bool enabled){
            bool deploy=enabled&&Live&&Occupant;
            if(!deploy&&Travel==0)return;
            Travel=Mathf.MoveTowards(Travel,deploy?1:0,Time.fixedDeltaTime/(deploy?6:4));
            Step(unit,Travel);
            GuideLamps(unit);
        }
        public bool Flowing {get;private set;}
        public float Delivered {get;private set;}
        public bool Live=>(!Boom||Integrity>0)&&owner && owner.rb && !owner.IsDetached() && owner.hitPoints>0;
        public Vector3 ProbeTip=>probe?KCPort.Position(probe):Vector3.zero;
        public bool Extended=>probe && KCPort.Extended(probe);
        internal float SessionKg {get;private set;}
        internal float FlowRate {get;private set;}
        float valveTime;
        float MeterHose(float seconds){
            // Open the valve smoothly after the latch, then reduce pressure
            // near full. The pump still bills only the actual accepted fuel.
            float open=Mathf.SmoothStep(.18f,1f,(valveTime+seconds*.5f)/1.1f);
            valveTime+=seconds;
            float room=Mathf.Min(KCTransfer.FreeSpace(target),FamilyNet.Room(target));
            return 12f*seconds*open*Mathf.SmoothStep(.35f,1f,room/24f);
        }
        internal bool InBasket=>entered;
        internal Vector2 MeasureTip(Aircraft r,Vector3 tip,out float gap,out float closing,out bool fast){
            var axis=head.forward;
            // Match the local director's time base, including on the tactical page.
            var delta=tip-head.position+KCService.InstrumentPhase(r,this);
            gap=-Vector3.Dot(delta,axis);
            var relative=r.rb.GetPointVelocity(tip)-owner.rb.GetPointVelocity(outlet.position);
            closing=Vector3.Dot(relative,axis);
            fast=relative.sqrMagnitude>=9;
            return new Vector2(Vector3.Dot(delta,head.right),Vector3.Dot(delta,head.up));
        }
        Component probe;
        const int N=BuddyCable.N;
        readonly BuddyCable cable=new BuddyCable();
        readonly Transform[] ribs=new Transform[20];
        readonly Vector3[] spokes=new Vector3[20];
        BuddyTube line;
        Transform socket,canopy;
        Renderer band;
        float spread=-1,takeUp,settle,tick;
        bool entered,behind,connected;
        public float PaidLength=>Boom?head.localPosition.magnitude:cable.Length;
        public float Path=>Boom?PaidLength:cable.Path;
        public float Pull=>cable.Pull;
        public Vector3 Offset(int index)=>Boom?(head.position-outlet.position)*(index/(float)N):cable.P[index];
        public int Segments=>N;
        void Spread(float radius){
            if(radius==spread)return;
            spread=radius;
            // The skirt folds, while the hub and the ribs retain their size.
            float r=.501f*radius-.093f;
            float axial=Mathf.Sqrt(.651f*.651f+.408f*.408f-r*r);
            canopy.localScale=new Vector3(radius,radius,axial/.651f);
            for(int i=0;i<ribs.Length;i++)
                ribs[i].localRotation=Quaternion.LookRotation(spokes[i]*r-Vector3.forward*axial,spokes[i]);
        }
        void Prepare(){
            band=head.Find("Universal joint/Contact ring").GetComponent<Renderer>();
            line=new BuddyTube(transform);
            socket=head.Find("Universal joint");
            canopy=head.Find("Canopy");
            int i=0;
            foreach(Transform child in head)if(child.name=="Rib"){
                ribs[i]=child;spokes[i++]=Vector3.ProjectOnPlane(child.localPosition,Vector3.forward).normalized;
            }
        }
        // Hose frame: station 0..7, basket 8, pump 9, lamps 10..15.
        // The host may suspend flow while a seated receiver resynchronizes.
        internal const uint LatchBit=1u<<16;
        float displayLength;
        Vector3 lastTip;
        float phaseWait;
        // The interpolated aircraft and the network gauge can advance on
        // different ticks. Only bridge an abrupt axial step on an existing
        // latch, at low relative speed. Never seat or pump on a predicted tip.
        bool WaitForTip(Aircraft d,ref Vector3 tip,float speed,float dt){
            if(!connected||target.LocalSim||speed>=1.5f){
                phaseWait=0;return false;
            }
            var previous=d.transform.TransformPoint(lastTip);
            var step=tip-previous;
            var axis=d.rb.linearVelocity.normalized;
            // The gauge is relative to the airframe, interpolation to the
            // velocity vector. These axes diverge at nonzero angle of attack.
            float cross=Mathf.Min(Vector3.ProjectOnPlane(step,axis).sqrMagnitude,
                Vector3.ProjectOnPlane(step,d.transform.forward).sqrMagnitude);
            float limit=Mathf.Min(3.5f,d.rb.linearVelocity.magnitude*dt*1.15f);
            if(step.sqrMagnitude>.38f*.38f&&step.sqrMagnitude<=limit*limit&&
               phaseWait+dt<=.2f&&(cross<.18f*.18f||
                   cross<.44f*.44f&&cross<step.sqrMagnitude*.1f&&FamilyNet.NearSeat(d,target,lastTip))){
                phaseWait+=dt;
                tip=previous;
                return true;
            }
            phaseWait=0;return false;
        }
        void PausePump(){
            if(Flowing)band.sharedMaterial=BuddyVisual.Lamp(false);
            Flowing=false;tick=FlowRate=0;
        }
        internal void Display(Aircraft donor,Aircraft partner,FamilyFrame f){
            if(!Live||f.x<=0){Stow();return;}
            Travel=f.x;
            ApplyLamps((byte)((f.bits>>10)&63));
            if(Boom)band=indicator;
            else if(line==null)Prepare();
            if(!head.gameObject.activeSelf)head.gameObject.SetActive(true);
            if(target!=partner){
                if(target)Drop();
                target=partner;
                probe=null;
            }
            if(target&&!probe)probe=KCPort.Find(target);
            if(probe)KCPort.Set(probe,true);
            SessionKg=f.z;Delivered=f.w;entered=(f.bits&256)!=0;
            connected=(f.bits&(LatchBit|512u))!=0 && partner && probe;
            Flowing=connected&&(f.bits&512u)!=0;
            band.sharedMaterial=BuddyVisual.Lamp(Flowing);
            var root=outlet.position;
            var end=connected?ProbeTip:Boom?root+donor.transform.TransformDirection(f.a):donor.transform.TransformPoint(f.a);
            if(Boom){
                PoseBoom(transform.InverseTransformDirection(end-root));
                SetFins(f.b.x,f.b.y);
                return;
            }
            var axis=donor.transform.TransformDirection(f.b);
            head.position=end;
            head.rotation=Quaternion.LookRotation(axis,donor.transform.up);
            socket.rotation=head.rotation;
            Spread(Mathf.Lerp(.265f,1,Mathf.SmoothStep(0,1,f.y/3)));
            displayLength=f.y;
            DrawRemote(root,end,axis,donor.transform.up);
        }
        void DrawRemote(Vector3 root,Vector3 end,Vector3 axis,Vector3 up){
            for(int i=0;i<=N;i++){
                float t=(float)i/N;
                cable.P[i]=(end-root+axis*BuddyCable.Head)*t-Vector3.up*(t*(1-t)*displayLength*.14f);
            }
            line.Draw(root,cable.P,up);
        }
        internal void Offer(Aircraft a){
            if(Boom!=FleetReceiver.Dorsal(a))return;
            probe=KCPort.Open(a);
            if(probe){SessionKg=0;target=a;}
        }
        internal void Drop(){
            if(!ReferenceEquals(target,null)){
                KCPort.Close(target,probe);
                retry=Time.time+1.5f;
            }
            probe=null;target=null;settle=tick=valveTime=FlowRate=0;
            entered=behind=connected=false;phaseWait=0;
            alignmentLoss=resumeTime=0;correctingSkew=false;remoteAdvance=Vector3.zero;
            if(Flowing && band)band.sharedMaterial=BuddyVisual.Lamp(false);
            Flowing=false;
        }
        internal void Stow(){
            Travel=0;ReleaseApproach();Drop();ResetLamps();
            if(Boom)SetLegendLevel(0);
            if(head && head.gameObject.activeSelf)head.gameObject.SetActive(false);
            if(Boom&&spar&&head&&ram){
                flight=default;
                PoseBoom(Rest(0));
                SetFins(0,0);
            }
            line?.Hide();
            cable.Reset();takeUp=0;
        }
        void OnDisable()=>Stow();
        void OnDestroy(){line?.Release();if(contact)Destroy(contact);}

        internal void Step(KCTransfer system,float travel){
            if(!Live || travel<=0){Stow();return;}
            if(!Boom&&line==null)Prepare();
            if(!head.gameObject.activeSelf)head.gameObject.SetActive(true);
            if(!target || travel<1 || !system.Eligible(target) || !KCPort.Intact(probe))Drop();
            float dt=Time.fixedDeltaTime;
            var donor=system.plane;
            if(Boom){StepBoom(system,travel);return;}
            var origin=outlet.position;
            var axis=donor.transform;
            var velocity=donor.rb.GetPointVelocity(origin);
            var wind=donor.GetWindVelocity();
            var airflow=velocity-wind;
            var forward=cable.Length>0?cable.Forward:axis.forward;
            var drop=Vector3.ProjectOnPlane(-axis.up,airflow.normalized);
            // Downwash follows the lifting plane. No clock-driven basket motion.
            var wake=drop*Mathf.Min(8,770/Mathf.Max(airflow.magnitude,60));
            var end=origin+cable.P[N]-forward*BuddyCable.Head;
            Vector3 bow=Vector3.zero,aim=Vector3.zero;
            bool resync=false;
            if(target){
                var tip=FamilyNet.ContactTip(donor,target,ProbeTip);
                float speed=(target.rb.GetPointVelocity(ProbeTip)-velocity).magnitude;
                resync=WaitForTip(donor,ref tip,speed,dt);
                if(!resync)lastTip=axis.InverseTransformPoint(tip);
                var delta=tip-end;
                float depth=Vector3.Dot(delta,forward);
                float radial=(delta-forward*depth).magnitude;
                bool aligned=Vector3.Dot(KCPort.Direction(probe),forward)>.73f;
                aim=tip-origin+forward*BuddyCable.Head;
                bool approaching=depth<0 && depth>=-65 && radial<=10;
                if((delta.sqrMagnitude>22*22 && !approaching) || (!connected && depth>.65f))Drop();
                else if(!connected){
                    var offset=end-(tip-target.transform.forward*2-target.transform.right*.6f);
                    var sideways=Vector3.ProjectOnPlane(offset,airflow.normalized);
                    bow=sideways.normalized*(Mathf.Clamp01(1-offset.magnitude/6)*Mathf.Min(3,airflow.magnitude*.016f));
                    bool ready=Extended && aligned && speed<3;
                    if(!ready || depth<-.85f || depth>.16f || radial>.44f)entered=false;
                    if(!ready || depth>.16f)behind=false;
                    if(ready && depth<-.56f)behind=true;
                    if(behind && ready && depth>=-.78f && depth<=-.21f && radial<.38f)entered=true;
                    // The basket narrows from its rim toward the latch. A tip that
                    // missed the opening cannot attach from the side or the front.
                    if(entered && radial>.115f+.55f*Mathf.Clamp(-depth,0,.56f))entered=false;
                    bool seated=entered && radial<.065f && depth>=-.075f && depth<=.115f;
                    settle=seated&&!FamilyNet.WaitingForTrim(donor,target)?settle+dt:0;
                    if(settle>=.1f)connected=true;
                }
                // A remote sample can advance several physics steps at once.
                // Only absorb axial steps on an existing, slow, in-stroke latch.
                // Let the reel catch up without crediting fuel across a gap.
                if(connected&&!target.LocalSim&&speed<1.5f&&radial<.20f&&Mathf.Abs(depth)<1.25f&&
                   aim.magnitude<=reach+.32f&&aim.magnitude>=reach-4.2f){
                    var excess=forward*(depth-Mathf.Clamp(depth,-4f*dt,3f*dt));
                    aim-=excess;delta-=excess;
                    resync|=excess.sqrMagnitude>.10f*.10f;
                }
                if(connected && (!Extended || !aligned || speed>5 || aim.magnitude>reach+.32f ||
                   aim.magnitude<reach-4.2f || Vector3.Dot(aim.normalized,-airflow.normalized)<.88f ||
                   delta.magnitude>Mathf.Max(.38f,dt*6f+.12f)))Drop();
            }
            // Tension take-up is speed-limited. Pulling out faster than the
            // drum can pay out releases the lock before the line can stretch.
            float desired=connected?Mathf.Clamp(reach-aim.magnitude-.014f,-.34f,4):0;
            takeUp=Mathf.MoveTowards(takeUp,desired,dt*(desired>takeUp?3.4f:4.5f));
            float length=travel*(reach-takeUp);
            if(connected && (aim.magnitude>length+.095f || length-aim.magnitude>1.1f))Drop();
            bool guide=entered && !connected;
            if(guide){
                var correction=Vector3.ProjectOnPlane(aim-cable.P[N],forward);
                aim=cable.P[N]+correction;
            }
            cable.Advance(dt,length,velocity,wind,donor.airDensity,wake,bow,aim,guide,connected);
            if(connected){
                var tangent=(cable.P[N-1]-cable.P[N]).normalized;
                var residual=cable.Pull*(tangent-airflow.normalized);
                if(target.LocalSim)target.rb.AddForceAtPosition(Vector3.ClampMagnitude(residual,320f),ProbeTip);
                if(resync)PausePump();
                else tick+=dt;
                if(tick>=.1f){
                    float sent=system.Pump(target,MeterHose(tick));
                    FlowRate=sent/tick;
                    tick=0;
                    if(sent<=0)Drop();
                    else{
                        Delivered+=sent;SessionKg+=sent;
                        if(!Flowing)band.sharedMaterial=BuddyVisual.Lamp(true);
                        Flowing=true;
                    }
                }
            }
            if(donor.LocalSim)donor.rb.AddForceAtPosition(cable.Reaction,origin);
            forward=cable.Forward;
            Spread(Mathf.Lerp(.265f,1,Mathf.SmoothStep(0,1,length/3)));
            head.position=connected&&target.LocalSim?ProbeTip:origin+cable.P[N]-forward*BuddyCable.Head;
            if(connected && target.LocalSim)cable.P[N]=head.position-origin+forward*BuddyCable.Head;
            head.rotation=Quaternion.LookRotation(forward,axis.up);
            var direction=connected||guide?KCPort.Direction(probe):forward;
            socket.rotation=Quaternion.RotateTowards(socket.rotation,Quaternion.LookRotation(direction,head.up),dt*210);
            line.Draw(origin,cable.P,axis.up);
        }
    }
}
