using UnityEngine;
using JP.MercatorVtol.Receiver;

namespace JP.MercatorVtol
{
    // One independent reel. The Buddy solver stores offsets relative to the fairlead.
    public sealed class KCHose : MonoBehaviour
    {
        public UnitPart owner;
        public Transform outlet,head;
        public float reach;
        public Aircraft target;
        public float retry;
        public bool Flowing {get;private set;}
        public float Delivered {get;private set;}
        public bool Live=>owner && owner.rb && !owner.IsDetached() && owner.hitPoints>0;
        public Vector3 ProbeTip=>probe?KCPort.Position(probe):Vector3.zero;
        public bool Extended=>probe && KCPort.Extended(probe);
        internal float SessionKg {get;private set;}
        internal bool InBasket=>entered;
        internal Vector2 MeasureTip(Aircraft r,Vector3 tip,out float gap,out float closing,out bool fast){
            var axis=head.forward;
            var delta=tip-head.position;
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
        public float PaidLength=>cable.Length;
        public float Path=>cable.Path;
        public float Pull=>cable.Pull;
        public Vector3 Offset(int index)=>cable.P[index];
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
        internal void Offer(Aircraft a){
            probe=KCPort.Open(a);
            if(probe){SessionKg=0;target=a;}
        }
        internal void Drop(){
            if(!ReferenceEquals(target,null)){
                KCPort.Close(target,probe);
                retry=Time.time+1.5f;
            }
            probe=null;target=null;settle=tick=0;
            entered=behind=connected=false;
            if(Flowing && band)band.sharedMaterial=BuddyVisual.Lamp(false);
            Flowing=false;
        }
        internal void Stow(){
            Drop();
            if(head && head.gameObject.activeSelf)head.gameObject.SetActive(false);
            line?.Hide();
            cable.Reset();takeUp=0;
        }
        void OnDisable()=>Stow();
        void OnDestroy()=>line?.Release();

        internal void Step(KCTransfer system,float travel){
            if(!Live || travel<=0){Stow();return;}
            if(line==null)Prepare();
            if(!head.gameObject.activeSelf)head.gameObject.SetActive(true);
            if(!target || travel<1 || !system.Eligible(target) || !KCPort.Intact(probe))Drop();
            float dt=Time.fixedDeltaTime;
            var donor=system.plane;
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
            if(target){
                var tip=ProbeTip;
                var delta=tip-end;
                float depth=Vector3.Dot(delta,forward);
                float radial=(delta-forward*depth).magnitude;
                float speed=(target.rb.GetPointVelocity(tip)-velocity).magnitude;
                bool aligned=Vector3.Dot(KCPort.Direction(probe),forward)>.73f;
                aim=tip-origin+forward*BuddyCable.Head;
                if(delta.sqrMagnitude>22*22 || (!connected && depth>.65f))Drop();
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
                    settle=seated?settle+dt:0;
                    if(settle>=.1f)connected=true;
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
                target.rb.AddForceAtPosition(Vector3.ClampMagnitude(residual,320f),ProbeTip);
                tick+=dt;
                if(tick>=.1f){
                    float sent=system.Pump(target,tick*12);
                    tick=0;
                    if(sent<=0)Drop();
                    else{
                        Delivered+=sent;SessionKg+=sent;
                        if(!Flowing)band.sharedMaterial=BuddyVisual.Lamp(true);
                        Flowing=true;
                    }
                }
            }
            donor.rb.AddForceAtPosition(cable.Reaction,origin);
            forward=cable.Forward;
            Spread(Mathf.Lerp(.265f,1,Mathf.SmoothStep(0,1,length/3)));
            head.position=connected?ProbeTip:origin+cable.P[N]-forward*BuddyCable.Head;
            if(connected)cable.P[N]=head.position-origin+forward*BuddyCable.Head;
            head.rotation=Quaternion.LookRotation(forward,axis.up);
            var direction=connected||guide?KCPort.Direction(probe):forward;
            socket.rotation=Quaternion.RotateTowards(socket.rotation,Quaternion.LookRotation(direction,head.up),dt*210);
            line.Draw(origin,cable.P,axis.up);
        }
    }
}
