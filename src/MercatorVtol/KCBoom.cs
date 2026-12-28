using UnityEngine;
using JP.MercatorVtol.Receiver;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    // Station 5 retains the service and replication slot but has no cable,
    // fairlead or basket. Only the terminal coupling swivels on the rigid spar.
    public sealed partial class KCHose
    {
        public bool Boom;
        public Transform spar,ram;
        // Serialized so spawned tankers reference the hinges on their own clone.
        [SerializeField] Transform portFin,starboardFin;
        [SerializeField] Transform coupling,slide;
        // Distance from the spherical bearing to the director reference, 18 mm
        // above the skin. The seal lands on the raised lip of the receptacle.
        const float Neck=.22f;
        BoomFlight flight;
        internal Vector3 FinAngles=>new Vector3(flight.port,flight.starboard,0);
        void SetFins(float port,float starboard){
            portFin.localRotation=Quaternion.AngleAxis(-port*Mathf.Rad2Deg,BoomFlight.Span(1));
            starboardFin.localRotation=Quaternion.AngleAxis(starboard*Mathf.Rad2Deg,BoomFlight.Span(-1));
        }
        public Renderer indicator;
        const float StowedLength=11.65f, WorkingLength=16.5f;
        internal const float Overflight=2.6f;
        internal Vector3 BoomStation=>transform.TransformPoint(Rest(1));
        static Vector3 Rest(float t){
            float angle=Mathf.Lerp(-9,32,Mathf.SmoothStep(0,1,t))*Mathf.Deg2Rad;
            float length=Mathf.Lerp(StowedLength,WorkingLength,Mathf.SmoothStep(0,1,(t-.27f)/.73f));
            return new Vector3(0,-Mathf.Sin(angle),-Mathf.Cos(angle))*length;
        }
        internal void BuildBoom(){
            Boom=true;reach=20.5f;outlet=transform;
            Transform Joint(Transform parent,string name){
                var t=new GameObject(name){layer=gameObject.layer}.transform;
                t.SetParent(parent,false);return t;
            }
            spar=Joint(transform,"Boom trunnion");
            ram=Joint(spar,"Telescoping section");
            head=Joint(transform,"Boom director");
            var shoe=new AcMesh(boom:true);
            var rings=new[]{(-.16f,.31f,.22f,.62f),(.18f,.46f,.42f,1.02f),(.49f,.5f,.66f,1.38f),(.71f,.66f,.81f,1.61f),(1.16f,.73f,.92f,1.76f)};
            shoe.Surface(Plate,32,rings.Length-1,(u,k)=>{
                var (y,w,z,r)=rings[k];float a=u*Tau;
                return new Vector3(w*Mathf.Cos(a)*(1-.3f*Mathf.Sin(a)),y,z-r*Mathf.Sin(a));
            },(u,k)=>new Vector2(u,rings[k].Item1));
            shoe.Tube(Cast,-.49f,.32f,.49f,.32f,36,Vector3.zero,Vector3.right);
            foreach(int s in new[]{-1,1}){
                var outward=Vector3.right*s;
                shoe.Stud(outward*.485f,.246f,outward,Plate);
                shoe.Stud(outward*.515f,.114f,outward,Alloy);
            }
            shoe.Attach(transform,"Boom saddle");
            var beam=new AcMesh(boom:true);
            // Rounded fairing over the drive. The cross-section stays inside
            // the existing bearing clearance through the ruddervator sweep.
            var form=new[]{(-.22f,.13f,.13f),(0f,.29f,.29f),(.59f,.313f,.326f),
                (1.08f,.232f,.298f),(4.32f,.19f,.248f),(6.3f,.18f,.214f),
                (7.8f,.22f,.233f),(8.9f,.224f,.232f),(9.6f,.313f,.335f),
                (10.21f,.306f,.323f),(10.66f,.25f,.258f),(10.79f,.208f,.223f)};
            Vector3 Hull(float u,int k){
                var (z,w,h)=form[k];float a=u*Tau;
                return new Vector3(w*Mathf.Cos(a),h*Mathf.Sin(a),z);
            }
            beam.Surface(Plate,40,form.Length-1,Hull,(u,k)=>new Vector2(u,form[k].Item1*.63f));
            foreach(int i in new[]{2,4,5,7,9,10}){
                var (z,w,h)=form[i];
                beam.Surface(Cast,40,1,(u,k)=>Hull(u,i)+P(Tau*u,.006f,(k-.5f)*.018f),(u,k)=>new Vector2(u,k));
            }
            // Recessed wiper and a dark reveal inside the lip of the housing.
            beam.Surface(Barrel,40,1,(u,k)=>k==0?Hull(u,form.Length-1):P(Tau*u,.19f,10.813f),(u,k)=>new Vector2(u,k));
            beam.Turn(Inlet,40,(10.813f,.19f),(10.825f,.179f),(10.76f,.166f),(10.76f,.11f),(10.89f,.108f),(10.89f,.099f));
            for(int side=-1;side<=1;side+=2){
                var n=Vector3.right*side;
                beam.Block(Cast,n*.31f+Vector3.forward*9.86f,new Vector3(.019f,.175f,.57f),.008f);
                beam.Block(Plate,n*.318f+Vector3.forward*9.86f,new Vector3(.012f,.148f,.53f),.004f);
                foreach(float z in new[]{9.64f,10.08f})
                    foreach(float y in new[]{-.05f,.05f})beam.Stud(n*.324f+new Vector3(0,y,z),.012f,n,Barrel);
                for(int j=0;j<4;j++)beam.Block(Blade,n*.319f+Vector3.forward*(9.756f+.066f*j),new Vector3(.016f,.079f,.031f),.003f);
            }
            foreach(int s in new[]{-1,1}){
                var outboard=BoomFlight.Span(s);
                var normal=BoomFlight.Normal(s);
                var panel=new AcMesh(boom:true);
                var pivot=Vector3.forward*8.25f;
                // The root rotates clear of the spar on a short transverse bearing.
                beam.Tube(Cast,.135f,.143f,.26f,.129f,32,pivot,outboard);
                beam.Tube(Barrel,.26f,.129f,.26f,.091f,32,pivot,outboard);
                beam.Tube(Alloy,.26f,.091f,.305f,.091f,32,pivot,outboard);
                beam.Tube(Alloy,.305f,.091f,.305f,.001f,32,pivot,outboard);
                Vector3 Point(float span,float chord,float sign){
                    // Relieve the inboard corners so neither rotating panel can
                    // cross the centre plane, even at opposite actuator stops.
                    float clearance=.33f+3.75f*span;
                    float leading=Mathf.Max(6.89f+span*2.38f-pivot.z,-clearance);
                    float trailing=Mathf.Min(9.51f+span*.59f-pivot.z,clearance);
                    float thick=.064f*(1-.56f*span)*Mathf.Sin(Mathf.PI*Mathf.Pow(chord,.67f));
                    return outboard*(.283f+span*2.17f)+normal*sign*thick+
                        Vector3.forward*Mathf.Lerp(leading,trailing,chord);
                }
                void Strip(int material,float a,float b,int first,int last){
                    float Chord(float u)=>Mathf.Lerp(first,last,u)/32f;
                    int rows=a==0?16:1;
                    float SpanAt(int k)=>Mathf.Lerp(a,b,(float)k/rows);
                    foreach(float sign in new[]{-1f,1f}){
                        panel.Surface(material,last-first,rows,(u,k)=>Point(SpanAt(k),Chord(u),sign),
                            (u,k)=>new Vector2(.1f+.8f*Chord(u),.1f+.8f*SpanAt(k)),false,sign*s<0);
                    }
                }
                Strip(Cast,0,.95f,0,2);
                Strip(Plate,0,.95f,2,24);
                Strip(Barrel,0,.95f,24,25);
                Strip(Cowl,0,.95f,25,32);
                Strip(Barrel,.95f,1,0,32);
                // Draw the underside markings as strokes on the curved skin,
                // left to right from the receiver looking up toward the tanker.
                Vector3 Ink(Vector2 p){
                    float span=.55f-s*(p.x-1.7f)*.158f;
                    float clearance=.33f+3.75f*span;
                    float leading=Mathf.Max(6.89f+span*2.38f-pivot.z,-clearance);
                    float trailing=Mathf.Min(9.51f+span*.59f-pivot.z,clearance);
                    float chord=.46f-(p.y-.5f)*.361f/(trailing-leading);
                    return Point(span,chord,-1)-normal*.002f;
                }
                void Stroke(float x,float y,float xx,float yy){
                    var start=new Vector2(x,y);var end=new Vector2(xx,yy);
                    var edge=Vector2.Perpendicular((end-start).normalized)*.071f;
                    int count=Mathf.CeilToInt((end-start).magnitude*6);
                    for(int j=0;j<count;j++){
                        var a=Vector2.Lerp(start,end,j/(float)count);
                        var b=Vector2.Lerp(start,end,(j+1f)/count);
                        panel.Quad(Blade,Ink(a-edge),Ink(b-edge),Ink(b+edge),Ink(a+edge));
                    }
                }
                Stroke(0,-.07f,0,1.07f);Stroke(.017f,.6f,.6f,-.02f);Stroke(.245f,.36f,.63f,1.03f);
                Stroke(.90f,.10f,.90f,.90f);Stroke(.86f,.132f,1.032f,-.025f);Stroke(.86f,.868f,1.032f,1.025f);
                Stroke(.99f,0,1.49f,0);Stroke(.99f,1,1.49f,1);
                Stroke(1.94f,0,2.61f,0);Stroke(2.59f,-.023f,2.11f,1.034f);
                Stroke(2.82f,0,3.44f,0);Stroke(2.89f,.05f,2.89f,.52f);
                Stroke(2.85f,.45f,3.33f,.45f);Stroke(3.29f,.424f,3.47f,.59f);
                Stroke(3.44f,.55f,3.44f,.9f);Stroke(3.47f,.867f,3.31f,1.026f);
                Stroke(2.82f,1,3.36f,1);
                for(int j=0;j<32;j++){
                    float u=j/32f,v=(j+1)/32f;
                    void Cap(float span,float face){
                        panel.Quad(Cast,Point(span,u,face),Point(span,v,face),Point(span,v,-face),Point(span,u,-face));
                    }
                    Cap(0,-s);Cap(1,s);
                }
                var fin=panel.Attach(spar,s>0?"Port ruddervator":"Starboard ruddervator",pivot).transform;
                if(s>0)portFin=fin;else starboardFin=fin;
            }
            beam.Attach(spar,"Flying boom and ruddervators");
            var slider=new AcMesh(boom:true);
            // Keep both end fittings and the witness bands at their original
            // scale. Only the exposed, straight length changes in a network view.
            slider.Tube(Alloy,-9.74f,.095f,-.53f,.095f,36);
            slide=slider.Attach(ram,"Sliding tube").transform;
            var socket=new AcMesh(boom:true);
            // Axial high-visibility strips and half-metre graduations stay
            // anchored to the end fitting even during network correction.
            void Stripe(int mat,float a,float width,float z,float end,float r){
                socket.Surface(mat,6,1,(u,k)=>P(a+width*(u-.5f),r,k==0?z:end),
                    (u,k)=>new Vector2(u,k*Mathf.Max(1,(end-z)*2)),false);
            }
            for(int s=-1;s<=1;s+=2){
                float a=s==1?-.31f:Mathf.PI+.31f;
                Stripe(Blade,a,.95f,-9.73f,-.54f,.096f);
                Stripe(Lip,a,.61f,-9.73f,-8.07f,.097f);
                Stripe(Ochre,a,.61f,-8.07f,-2.2f,.097f);
                Stripe(Lip,a,.61f,-2.2f,-.54f,.097f);
            }
            Stripe(Blade,-Tau*.25f,1.04f,-9.73f,-.54f,.096f);
            for(int j=2;j<=19;j++)
                Stripe(Skin,-Tau*.25f,j%2==0?.82f:.39f,-j*.5f,-j*.5f+.101f,.097f);
            // Fair cap, rubber convolutions, enamel and the recessed ball.
            socket.Turn(Cast,36,(-.553f,.095f),(-.515f,.109f),(-.49f,.113f),(-.21f,.113f));
            socket.Turn(Skin,40,(-.498f,.111f),(-.481f,.124f),(-.412f,.128f),(-.27f,.128f),(-.25f,.119f),(-.25f,.105f));
            socket.Collar(Barrel,-.26f,.124f,.016f,.002f);
            socket.Turn(Inlet,36,(-.255f,.113f),(-.15f,.113f),(-.11f,.093f));
            for(int j=0;j<7;j++)socket.Collar(Inlet,-.244f+j*.0125f,.121f,.011f,.006f);
            socket.Turn(Skin,40,(-.16f,.112f),(-.15f,.124f),(-.109f,.124f),(-.089f,.105f),(-.061f,.089f),(-.057f,.066f));
            socket.Turn(Barrel,40,(-.076f,.066f),(-.054f,.084f),(-.03f,.095f),(0,.10f),(.03f,.095f),(.054f,.084f),(.074f,.066f),(.084f,.035f));
            socket.Collar(Lip,-.143f,.125f,.023f,.001f);
            socket.Turn(Inlet,40,(-.079f,.101f),(-.061f,.096f),(-.057f,.084f),(-.056f,.077f));
            socket.Collar(Titanium,-.091f,.108f,.012f,.002f);
            socket.Collar(Cast,-.015f,.102f,.026f,.003f);
            foreach(int s in new[]{-1,1}){
                var outward=Vector3.right*s;
                socket.Tube(Barrel,.098f,.021f,.102f,.021f,24,Vector3.zero,outward);
                socket.Tube(Titanium,.102f,.021f,.103f,.011f,24,Vector3.zero,outward);
                socket.Tube(Inlet,.103f,.011f,.103f,.0002f,6,Vector3.zero,outward);
            }
            var light=new AcMesh();
            for(int s=-1;s<=1;s+=2){
                var side=Vector3.right*s;
                socket.Block(Barrel,side*.128f-Vector3.forward*.384f,new Vector3(.011f,.038f,.128f),.005f);
                light.Block(Ochre,side*.134f-Vector3.forward*.384f,new Vector3(.007f,.021f,.091f),.002f);
                foreach(float z in new[]{-.46f,-.295f,-.113f})
                    socket.Stud(side*.124f+Vector3.forward*z,.0065f,side,Barrel);
            }
            // Electrical conduit lies along the fixed shell, clear of the joint.
            var elbow=new Vector3(0,.166f,-.207f);
            var entry=new Vector3(0,.113f,-.445f);
            var exit=new Vector3(0,.11f,-.138f);
            Vector3 Wire(float u)=>Vector3.Lerp(Vector3.Lerp(entry,elbow,u),Vector3.Lerp(elbow,exit,u),u);
            for(int i=0;i<12;i++){
                var a=Wire(i/12f);var d=Wire((i+1)/12f)-a;
                socket.Tube(i==0||i==11?Titanium:Barrel,-.001f,.0075f,d.magnitude+.001f,.0075f,10,a,d.normalized);
            }
            socket.Block(Cast,new Vector3(0,.128f,-.422f),new Vector3(.055f,.029f,.084f),.007f);
            socket.Block(Skin,new Vector3(0,.116f,-.127f),new Vector3(.038f,.042f,.045f),.007f);
            socket.Attach(ram,"Shock absorber and swivel housing");
            coupling=Joint(ram,"Swivel nozzle");
            var nozzle=new AcMesh(boom:true);
            nozzle.Turn(Skin,40,(.058f,.074f),(.066f,.098f),(.093f,.106f),(.114f,.105f),(.117f,.084f));
            nozzle.Collar(Barrel,.061f,.099f,.01f,.002f);
            nozzle.Collar(Titanium,.072f,.105f,.012f,.002f);
            nozzle.Turn(Barrel,40,(.106f,.092f),(.144f,.093f),(.176f,.102f),(.205f,.104f),(.221f,.11f));
            nozzle.Collar(Titanium,.111f,.102f,.01f,.002f);
            // Opposed keepers flank the valve body and stop before the lip.
            foreach(int s in new[]{-1,1}){
                var side=Vector3.right*s;
                nozzle.Block(Inlet,side*.099f+Vector3.forward*.164f,new Vector3(.018f,.048f,.09f),.007f);
                nozzle.Block(Cast,side*.107f+Vector3.forward*.158f,new Vector3(.014f,.029f,.084f),.004f);
                foreach(float z in new[]{.13f,.188f})nozzle.Stud(side*.114f+Vector3.forward*z,.008f,side,Titanium);
                nozzle.Block(Titanium,side*.099f+Vector3.forward*.206f,new Vector3(.028f,.057f,.017f),.006f);
            }
            nozzle.Turn(Black,40,(.208f,.111f),(.221f,.114f),(.226f,.111f),(.226f,.087f));
            // Keep the guide lands inside the existing 87 mm clearance radius.
            nozzle.Turn(Cast,40,(.218f,.084f),(.241f,.084f),(.247f,.077f),(.319f,.077f),(.341f,.069f),(.344f,.053f),(.285f,.053f));
            for(int j=0;j<4;j++){
                var profile=new[]{(.23f,.081f),(.245f,.087f),(.306f,.087f),(.334f,.075f),(.334f,.067f)};
                Vector3 Land(float u,int k)=>P(Tau*(j+.5f)/4+(u-.5f)*1.12f,profile[k].Item2,profile[k].Item1);
                nozzle.Surface(Titanium,10,4,Land,(u,k)=>new Vector2(u,k*.25f),false);
                foreach(int face in new[]{0,1}){
                    nozzle.Surface(Barrel,1,4,(u,k)=>{
                        var v=Land(face,k);
                        float r=Mathf.Lerp(.069f,profile[k].Item2,u);
                        return new Vector3(v.x*r/profile[k].Item2,v.y*r/profile[k].Item2,v.z);
                    },(u,k)=>new Vector2(u,k*.25f),false,face==1);
                }
            }
            nozzle.Turn(Inlet,36,(.285f,.053f),(.285f,0));
            nozzle.Turn(Cast,32,(.284f,.051f),(.326f,.045f),(.333f,.038f),(.333f,.009f));
            nozzle.Turn(Black,16,(.333f,.009f),(.333f,0));
            nozzle.Attach(coupling,"Nozzle, keepers and valve");
            band=indicator=light.Attach(ram,"Contact windows");
            band.sharedMaterial=BuddyVisual.Lamp(false);
            PoseBoom(Rest(0));
        }
        void PoseBoom(Vector3 point){
            if(point.sqrMagnitude<1)point=Rest(0);
            // The director remains in simulation space. Rendering a delayed
            // aircraft must never extend reach or feed back into the fin solver.
            head.localPosition=point.normalized*Mathf.Clamp(point.magnitude,StowedLength,reach);
            band=indicator;
            PresentBoom();
        }
        // Only the host has a compensated position for a remote receiver.
        Vector3 remoteAdvance;
        bool PresentBoom(){
            bool seated=false;
            var point=head.localPosition;
            var axis=point.normalized;
            if(target&&probe&&Extended&&Live&&KCPort.Intact(probe)){
                var port=transform.InverseTransformPoint(ProbeTip);
                var normal=transform.InverseTransformDirection(KCPort.Direction(probe));
                bool latched=connected&&alignmentLoss==0;
                // Follow the rendered receiver on both peers, including a host
                // whose authoritative position includes a longitudinal lag term.
                float displayLimit=reach+.3f+(FamilyNet.Client&&!target.LocalSim?44f:remoteAdvance.magnitude);
                if(latched&&port.z< -6&&port.y<0&&port.sqrMagnitude>StowedLength*StowedLength&&
                    port.sqrMagnitude<displayLimit*displayLimit){
                    // Keep client range cues in sync between host packets.
                    if(FamilyNet.Client)head.localPosition=Vector3.ClampMagnitude(port,reach);
                    seated=true;
                    point=port;
                    axis=-normal;
                }else if(!latched&&Vector3.Dot(axis,-normal)>.3f){
                    // Blend out the same compensation used for acquisition
                    // before closing the collar, so it cannot pop at latch.
                    var offset=transform.InverseTransformDirection(remoteAdvance);
                    float miss=(point-port-offset).magnitude;
                    point-=offset*Mathf.SmoothStep(0,1,(6f-miss)/5f);
                    float gap=(point-port).magnitude;
                    float blend=Mathf.SmoothStep(0,1,(1.5f-gap)/1.35f);
                    axis=Vector3.Slerp(axis,-normal,blend);
                    // Keep the projecting spigot above the lip until centred.
                    point+=normal*(blend*Mathf.SmoothStep(0,.135f,(gap-.024f)/.16f));
                }
            }
            var pivot=point-axis*Neck;
            spar.localRotation=Quaternion.LookRotation(pivot,Vector3.up);
            float stroke=pivot.magnitude;
            ram.localPosition=Vector3.forward*stroke;
            ResizeTube();
            coupling.localRotation=Quaternion.FromToRotation(Vector3.forward,Quaternion.Inverse(spar.localRotation)*axis);
            float scale=Mathf.Max(1,(stroke-10.72f-.53f)/9.21f);
            slide.localScale=new Vector3(1,1,scale);
            slide.localPosition=Vector3.forward*(.53f*(scale-1));
            return seated;
        }
        void LateUpdate(){
            if(!Boom){
                // Presentation between snapshots follows the actual local tip.
                // Never move an aircraft, or feed this back into host physics.
                if(FamilyNet.Client&&connected&&target&&probe&&head&&line!=null&&Extended){
                    head.position=ProbeTip;
                    DrawRemote(outlet.position,ProbeTip,head.forward,transform.up);
                }
                return;
            }
            UpdatePaint();
            UpdateLegends();
            if(!target||!probe||!Live)return;
            if(Time.timeScale==0 && GameManager.gameState==GameState.SinglePlayer){
                // The menu keeps rendering interpolated parts while physics is
                // stopped. Leave the compound colliders at their last pose.
                if(connected&&Flowing)resumeTime=.15f;
                return;
            }
            // Interpolated geometry can miss the collar between two good
            // packets. Rendering may change the lamp, never release the pilot
            // or change the station state received from the host.
            bool shown=PresentBoom();
            if(FamilyNet.Client&&target.LocalSim&&Extended&&Flowing)
                indicator.sharedMaterial=BuddyVisual.Lamp(shown);
        }
        float alignmentLoss,resumeTime;
        Vector3 lastSeat;
        bool correctingSkew;
        internal bool HoldingContact=>connected;
        void StepBoom(KCTransfer system,float travel){
            float dt=Time.fixedDeltaTime;
            if(!target||travel<1||!system.Eligible(target)||!KCPort.Intact(probe))Drop();
            Vector3 idle=Rest(travel),aim=idle;
            bool track=false,slowRemote=false;
            if(target){
                remoteAdvance=FamilyNet.Lag(system.plane,target);
                var world=ProbeTip+remoteAdvance;
                var relative=transform.InverseTransformPoint(world);
                var length=relative.magnitude;
                float speed=(target.rb.GetPointVelocity(ProbeTip)-owner.rb.GetPointVelocity(outlet.position)).magnitude;
                slowRemote=!target.LocalSim && speed<1.5f;
                float pitch=Mathf.Atan2(-relative.y,-relative.z)*Mathf.Rad2Deg;
                var axis=KCPort.Direction(probe);
                bool aligned=Vector3.Dot(target.transform.up,transform.up)>.92f &&
                    Vector3.Dot(axis,-transform.TransformDirection(relative.normalized))>.31f;
                track=Extended&&aligned&&length>=12&&length<=reach&&pitch>=19&&pitch<=46&&
                    Mathf.Abs(relative.x)<=.23f*length&&speed<(connected?5:3)&&
                    (connected||!FamilyNet.WaitingForTrim(system.plane,target));
                if(track)aim=relative;
                if(length>34||relative.z>-6||Mathf.Abs(relative.x)>13||(connected&&!track)){Drop();track=false;aim=idle;}
                else if(!connected){
                    // The idle nozzle otherwise sweeps the canopy before a dorsal
                    // port arrives. Work in the receiver's frame even for a
                    // manual join. Keep steering with the normal fin solver.
                    var up=transform.InverseTransformDirection(target.transform.up);
                    var miss=Vector3.ProjectOnPlane(head.localPosition-relative,up).magnitude;
                    float clearance=track?Overflight*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,1.2f,miss)):Overflight;
                    float raise=clearance-Vector3.Dot(aim-relative,up);
                    if(raise>.001f){
                        aim+=up*Mathf.Min(raise,Mathf.Max(0,-aim.y-4.1f));
                        // A raised staging point must never satisfy the latch.
                        track=false;
                    }
                }
            }
            // The hydraulic drive handles deployment and the telescope. Once out,
            // the operator can steer only through the two aerodynamic surfaces.
            var flow=transform.InverseTransformDirection(system.plane.GetWindVelocity()-owner.rb.GetPointVelocity(outlet.position));
            var spin=transform.InverseTransformDirection(owner.rb.angularVelocity);
            var point=flight.Step(head.localPosition,aim,flow,spin,system.plane.airDensity,travel,track,dt);
            if(resumeTime>0){
                // A frozen part can return a few decimetres out of phase with
                // its aircraft for the first physics samples. Rebase only an
                // existing, valid seat, never a new approach or a breakaway.
                if(!track||!connected||!Flowing||GameManager.gameState!=GameState.SinglePlayer||
                   (aim-lastSeat).sqrMagnitude>.7f*.7f)resumeTime=0;
                else{
                    resumeTime=Mathf.Max(0,resumeTime-dt);
                    if((point-aim).sqrMagnitude>.06f*.06f){
                        flight.Reseat(aim);
                        point=aim;
                    }
                }
            }
            PoseBoom(point);
            SetFins(flight.port,flight.starboard);
            float error=(head.localPosition-aim).magnitude;
            entered=track&&error<.24f;
            if(connected&&error>(alignmentLoss>0?.075f:.27f)){
                // A longitudinal snapshot jump can exceed one telescope step.
                // Keep the slot briefly, with a dark contact light and no fuel.
                // The normal envelope and withdrawal checks above always win.
                var delta=aim-lastSeat;
                if(alignmentLoss==0)correctingSkew=slowRemote&&Mathf.Abs(delta.z)>.25f;
                correctingSkew&=slowRemote && delta.x*delta.x+delta.y*delta.y<.25f*.25f;
                PausePump();
                alignmentLoss+=dt;
                // At 160 m/s a one-step timing error is 2.67 m at 60 Hz.
                // Allow a short resync only for slow, axial, in-envelope network jumps.
                float limit=correctingSkew?2.25f:1.25f;
                if(correctingSkew&&alignmentLoss<=.12f)
                    limit=Mathf.Clamp(system.plane.rb.linearVelocity.magnitude/30f,2.25f,5.5f);
                if(target.LocalSim||error>limit||alignmentLoss>(correctingSkew?.75f:.2f))Drop();
                return;
            }
            alignmentLoss=0;
            settle=track&&error<.075f?settle+dt:0;
            if(settle>=.22f)connected=true;
            if(!connected)return;
            lastSeat=aim;
            if(!PresentBoom()){Drop();return;}
            tick+=dt;
            if(tick<.1f)return;
            float sent=system.Pump(target,(Integrity<=50?12f:24f)*tick);
            FlowRate=sent/tick;
            tick=0;
            if(sent<=0){Drop();return;}
            if(!Flowing)band.sharedMaterial=BuddyVisual.Lamp(true);
            Flowing=true;Delivered+=sent;SessionKg+=sent;
        }
    }
}
