using UnityEngine;
using JP.MercatorVtol.Receiver;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    // Station 5 retains the service and replication slot but has no cable,
    // fairlead or basket. The nozzle is constrained to the axis of the spar.
    public sealed partial class KCHose
    {
        public bool Boom;
        public Transform spar,ram;
        // Serialized so spawned tankers reference the hinges on their own clone.
        [SerializeField] Transform portFin,starboardFin;
        BoomFlight flight;
        internal Vector3 FinAngles=>new Vector3(flight.port,flight.starboard,0);
        void SetFins(float port,float starboard){
            portFin.localRotation=Quaternion.AngleAxis(-port*Mathf.Rad2Deg,BoomFlight.Span(1));
            starboardFin.localRotation=Quaternion.AngleAxis(starboard*Mathf.Rad2Deg,BoomFlight.Span(-1));
        }
        public Renderer indicator;
        const float StowedLength=11.65f, WorkingLength=16.5f;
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
            var shoe=new AcMesh();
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
            var beam=new AcMesh();
            beam.Turn(Plate,40,(-.22f,.13f),(0,.29f),(.59f,.313f),(.84f,.262f),(4.32f,.212f),(7.66f,.189f),(8.04f,.225f),(8.8f,.222f),(9.75f,.178f),(10.65f,.164f),(10.79f,.128f));
            beam.Turn(Barrel,40,(10.78f,.131f),(10.91f,.129f),(10.94f,.117f),(10.94f,.090f));
            foreach(float z in new[]{.63f,.78f,2.3f,4.31f,6.4f,7.94f,8.88f,10.58f}){
                float r=z<1?.317f:z<3?.251f:z<5?.219f:z<7?.211f:z<10?.23f:.171f;
                beam.Collar(Cast,z,r,.037f,.005f);
            }
            beam.Collar(Ochre,10.42f,.173f,.16f);
            foreach(int s in new[]{-1,1}){
                var outboard=BoomFlight.Span(s);
                var normal=BoomFlight.Normal(s);
                var panel=new AcMesh();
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
                Strip(Cast,0,.88f,0,2);
                Strip(Plate,0,.88f,2,24);
                Strip(Cast,0,.88f,24,25);
                Strip(Cowl,0,.88f,25,32);
                Strip(Ochre,.88f,.94f,0,32);
                Strip(Barrel,.94f,1,0,32);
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
            var slider=new AcMesh();
            slider.Turn(Alloy,36,(-9.74f,.095f),(-.59f,.095f),(-.555f,.112f));
            for(int j=1;j<=9;j++)slider.Collar(j%3==0?Ochre:Cast,-j,.097f,.084f,.002f);
            slider.Turn(Barrel,32,(-.58f,.112f),(-.43f,.118f),(-.35f,.102f),(-.19f,.099f),(-.13f,.071f));
            slider.Turn(Titanium,32,(-.146f,.069f),(-.021f,.069f),(.04f,.049f),(.04f,0));
            slider.Attach(ram,"Sliding tube and nozzle");
            var light=new AcMesh();
            light.Collar(Ochre,-.339f,.106f,.062f);
            band=indicator=light.Attach(ram,"Contact ring");
            band.sharedMaterial=BuddyVisual.Lamp(false);
            PoseBoom(Rest(0));
        }
        void PoseBoom(Vector3 point){
            if(point.sqrMagnitude<1)point=Rest(0);
            spar.localRotation=Quaternion.LookRotation(point,Vector3.up);
            ram.localPosition=Vector3.forward*Mathf.Clamp(point.magnitude,StowedLength,reach);
            head.localPosition=spar.localRotation*ram.localPosition;
            band=indicator;
        }
        // Network snapshots can arrive between physics and interpolation.
        // Seat the rigid tube against the rendered port for each client frame.
        void LateUpdate(){
            if(!Boom||!Flowing||!FamilyNet.Client||!target||!probe||!Extended||!Live)return;
            var point=transform.InverseTransformPoint(ProbeTip);
            if(point.z< -6&&point.y<0)PoseBoom(point);
        }
        float alignmentLoss;
        Vector3 lastSeat;
        bool correctingSkew;
        internal bool HoldingContact=>Flowing||(Boom&&connected);
        void StepBoom(KCTransfer system,float travel){
            float dt=Time.fixedDeltaTime;
            if(!target||travel<1||!system.Eligible(target)||!KCPort.Intact(probe))Drop();
            Vector3 idle=Rest(travel),aim=idle;
            bool track=false,slowRemote=false;
            if(target){
                var world=ProbeTip+FamilyNet.Lag(system.plane,target);
                var relative=transform.InverseTransformPoint(world);
                var length=relative.magnitude;
                float speed=(target.rb.GetPointVelocity(ProbeTip)-owner.rb.GetPointVelocity(outlet.position)).magnitude;
                slowRemote=!target.LocalSim && speed<1.5f;
                float pitch=Mathf.Atan2(-relative.y,-relative.z)*Mathf.Rad2Deg;
                var axis=KCPort.Direction(probe);
                bool aligned=Vector3.Dot(target.transform.up,transform.up)>.92f &&
                    Vector3.Dot(axis,-transform.TransformDirection(relative.normalized))>.31f;
                track=Extended&&aligned&&length>=12&&length<=reach&&pitch>=19&&pitch<=46&&
                    Mathf.Abs(relative.x)<=.23f*length&&speed<(connected?5:3);
                if(track)aim=relative;
                if(length>34||relative.z>-6||Mathf.Abs(relative.x)>13||(connected&&!track)){Drop();track=false;aim=idle;}
            }
            // The hydraulic drive handles deployment and the telescope. Once out,
            // the operator can steer only through the two aerodynamic surfaces.
            var flow=transform.InverseTransformDirection(system.plane.GetWindVelocity()-owner.rb.GetPointVelocity(outlet.position));
            var spin=transform.InverseTransformDirection(owner.rb.angularVelocity);
            var point=flight.Step(head.localPosition,aim,flow,spin,system.plane.airDensity,travel,track,dt);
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
                if(Flowing)band.sharedMaterial=BuddyVisual.Lamp(false);
                Flowing=false;tick=0;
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
            tick+=dt;
            if(tick<.1f)return;
            float sent=system.Pump(target,24f*tick);
            tick=0;
            if(sent<=0){Drop();return;}
            if(!Flowing)band.sharedMaterial=BuddyVisual.Lamp(true);
            Flowing=true;Delivered+=sent;SessionKg+=sent;
        }
    }
}
