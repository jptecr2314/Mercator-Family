using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    public sealed class Propfan : MonoBehaviour
    {
        public Turbofan core;
        public Transform rotor;
        public Transform rearRotor;
        public MeshRenderer[] retired;
        [SerializeField] MeshRenderer[] solid, motion;
        [SerializeField] MeshFilter[] discs;
        [SerializeField] Mesh[] speeds,rearSpeeds;
        [SerializeField] float ratedRpm;
        int stage=-1;
        void OnEnable()
        {
            // forceRenderingOff is not serialized by Unity. Apply to each spawned instance.
            if(retired!=null)foreach(var r in retired)if(r)r.forceRenderingOff=true;
            stage=-1;
            ShowStage(0);
        }
        public int direction;
        public const float Radius=2.52f;
        public const float TakeoffRating=176000f;
        const float Axis=-.157f;
        const float RotorZ=2.445f;
        const float RowSpacing=.52f;
        static (Renderer art,Mesh[] levels) DiscSource(int index){
            try{
                var fan=Encyclopedia.Lookup["CAS1"].unitPrefab.GetComponentInChildren<global::PropFan>(true);
                var rows=(Array)AccessTools.Field(typeof(global::PropFan),"props").GetValue(fan);
                if(rows.Length<=index)return default;
                var row=rows.GetValue(index);
                var art=(Renderer)AccessTools.Field(row.GetType(),"diskRenderer").GetValue(row);
                var levels=(Mesh[])AccessTools.Field(row.GetType(),"diskMeshes").GetValue(row);
                if(art && art.sharedMaterial && levels.Length>=2 && levels[0] && levels[1] &&
                   levels[0].bounds.extents.x>.1f)return (art,levels);
            }catch(Exception ex){Debug.LogWarning("[Mercator] Propfan discs unavailable: "+ex.Message);}
            return default;
        }

        public static void Build(Aircraft plane)
        {
            var root=plane.transform;
            var front=DiscSource(0);
            var rear=DiscSource(1);
            var maxRpm=AccessTools.Field(typeof(Turbofan),"maxRPM");
            foreach(int side in new[]{-1,1})
            {
                string tag=side<0?"L":"R";
                var wing=root.Find($"wingroot_{tag}/wing1_{tag}/wing2_{tag}");
                var orig=wing.Find(side<0?"engine1":"engine4");
                var outer=Instantiate(orig,wing,false);
                outer.name="AC75 outer "+tag;
                outer.position=root.TransformPoint(new Vector3(side*23.16f,.36f,-3.86f));
            }
            int ordinal=0;
            foreach(var engine in root.GetComponentsInChildren<Turbofan>(true))
            {
                var pod=engine.transform.parent;
                var location=root.InverseTransformPoint(pod.position);
                var system=pod.gameObject.AddComponent<Propfan>();
                system.direction=location.x<0?1:-1;
                system.core=engine;
                engine.staticThrust=TakeoffRating;
                Gunship.Set(engine,"fuelConsumptionMin",.071f);
                Gunship.Set(engine,"fuelConsumptionMax",.458f);
                Gunship.Set(engine,"speedThrust",new AnimationCurve(
                    new Keyframe(0,1,0,0),new Keyframe(85,.945f,-.0015f,-.0015f),new Keyframe(160,.735f,-.003f,-.003f),
                    new Keyframe(220,.40f,-.006f,-.006f),new Keyframe(260,.05f,0,0)));
                // Keep part identity, collisions, fan RPM, damage and native exhaust FX.
                // Cloned outer parts have no airframe LOD registration. Retire all legacy
                // visuals including the coarse proxy even when Unity refreshes that LOD.
                system.retired=pod.GetComponentsInChildren<MeshRenderer>(true);
                foreach(var r in system.retired){ r.enabled=false;r.forceRenderingOff=true; }
                bool outer=Mathf.Abs(location.x)>20;
                var moving=new GameObject("AC75 prop shaft").transform;
                moving.SetParent(pod,false);
                moving.localPosition=new Vector3(0,Axis,RotorZ+RowSpacing);
                moving.gameObject.layer=pod.gameObject.layer;
                system.rotor=moving;
                moving.localRotation=Quaternion.Euler(0,0,ordinal++*17);
                var aft=system.rearRotor=new GameObject("AC75 rear shaft").transform;
                aft.SetParent(pod,false);
                aft.gameObject.layer=pod.gameObject.layer;
                aft.localPosition=new Vector3(0,Axis,RotorZ);
                aft.localRotation=moving.localRotation*Quaternion.Euler(0,0,18);
                var detailed=Visuals(pod,moving,aft,outer,system.direction,true);
                var distant=Visuals(pod,moving,aft,outer,system.direction,false);
                if(front.art && rear.art && maxRpm?.GetValue(engine) is float rated && rated>0){
                    system.ratedRpm=rated;
                    system.speeds=front.levels;
                    system.rearSpeeds=rear.levels;
                    // Front high/low, then rear high/low.
                    system.solid=new[]{(MeshRenderer)detailed[2],(MeshRenderer)distant[2],
                        (MeshRenderer)detailed[4],(MeshRenderer)distant[4]};
                    system.motion=new MeshRenderer[4];
                    system.discs=new MeshFilter[4];
                    for(int i=0;i<4;i++){
                        var source=i<2?front:rear;
                        var go=new GameObject("AC75 rotor motion "+i){layer=moving.gameObject.layer};
                        go.transform.SetParent(i<2?moving:aft,false);
                        float scale=2.46f/source.levels[0].bounds.extents.x;
                        go.transform.localScale=new Vector3((i<2?-1:1)*system.direction*scale,scale,-scale);
                        system.discs[i]=go.AddComponent<MeshFilter>();
                        var art=system.motion[i]=go.AddComponent<MeshRenderer>();
                        art.sharedMaterial=source.art.sharedMaterial;
                        art.shadowCastingMode=source.art.shadowCastingMode;
                        art.receiveShadows=source.art.receiveShadows;
                        art.renderingLayerMask=system.solid[i].renderingLayerMask;
                        art.enabled=false;
                    }
                    detailed=detailed.Append(system.motion[0]).Append(system.motion[2]).ToArray();
                    distant=distant.Append(system.motion[1]).Append(system.motion[3]).ToArray();
                }
                var lod=detailed[0].gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.058f,detailed),new LOD(.0025f,distant)});
                lod.localReferencePoint=Vector3.zero;
                lod.size=7.3f;
                foreach(Transform p in pod)if(p.name.StartsWith("nozzle",StringComparison.Ordinal))
                    p.localPosition=new Vector3(0,-.462f,-3.64f);
            }
            if(ordinal!=6)throw new InvalidOperationException("Unexpected Mercator engine count");
            PropfanSound.Install(plane);
        }

        static Renderer[] Visuals(Transform pod,Transform moving,Transform aft,bool outer,int side,bool high)
        {
            var shell=new AcMesh(high);
            var prop=new AcMesh(high);
            Nacelle(shell,outer);
            if(!outer)Shoulder(shell,side);
            Spinner(prop,side);
            var blades=new AcMesh(high);
            Blades(blades,side);
            var sleeve=new AcMesh(high);
            var back=new AcMesh(high);
            Blades(back,-side);
            // Rear drum and recessed coupling under the front spinner skirt.
            sleeve.Turn(Inlet,60,(-.16f,.001f),(-.16f,.451f),(-.20f,.451f),(-.20f,.506f));
            sleeve.Turn(Alloy,60,(-.20f,.506f),(-.188f,.518f),(-.166f,.518f));
            sleeve.Turn(Barrel,60,(-.166f,.518f),(.154f,.518f),(.21f,.51f),(RowSpacing-.229f,.51f));
            sleeve.Turn(Cast,60,(RowSpacing-.229f,.51f),(RowSpacing-.212f,.494f),(RowSpacing-.212f,.438f));
            sleeve.Turn(Inlet,60,(RowSpacing-.212f,.438f),(RowSpacing-.174f,.438f),(RowSpacing-.174f,.001f));
            string suffix=high?"":" LOD";
            return new Renderer[]{
                shell.Attach(pod,"AC75 nacelle"+suffix),
                prop.Attach(moving,"AC75 spinner"+suffix),
                blades.Attach(moving,"AC75 front blades"+suffix),
                sleeve.Attach(aft,"AC75 rear hub"+suffix),
                back.Attach(aft,"AC75 rear blades"+suffix)};
        }
        // The rear centerline drops below the integral wing strut. The shoulder
        // of the inboard nacelles seats around that strut, the new pair have their own.
        static void Nacelle(AcMesh m,bool outer)
        {
            (float z,float y,float r,float h)[] sections={
                (-2.84f,-.422f,.751f,.76f),(-2.72f,-.41f,.80f,.806f),(-2.38f,-.36f,.94f,.945f),
                (-1.91f,-.28f,1.089f,1.08f),(-1.36f,-.208f,1.18f,1.17f),
                (-.74f,-.162f,1.239f,1.224f),(.22f,Axis,1.242f,1.235f),
                (.72f,Axis,1.172f,1.168f),(1.09f,Axis,1.045f,1.044f),
                (1.40f,Axis,.882f,.884f),(1.69f,Axis,.729f,.73f),
                (1.895f,Axis,.65f,.65f),(2.016f,Axis,.612f,.612f)};
            int sides=m.detail?56:16;
            m.Surface(Cowl,sides,sections.Length-1,(u,i)=>{
                var p=sections[i];float a=(u-.25f)*Tau;
                return new Vector3(p.r*Mathf.Cos(a),p.y+p.h*Mathf.Sin(a),p.z);
            },(u,i)=>new Vector2(u,(sections[i].z+3.70f)/6.4f));
            var center=Vector3.up*Axis;
            void Front(int mat,float z0,float r0,float z1,float r1)=>m.Tube(mat,z0,r0,z1,r1,sides,center);
            // Closed reduction case. The prop shafts are carried by a narrow
            // bearing collar, with the air path in the chin below the gearbox.
            Front(Cast,2.016f,.612f,2.035f,.606f);
            Front(Skin,2.035f,.606f,2.11f,.581f);
            Front(Alloy,2.11f,.581f,2.121f,.571f);
            Front(Barrel,2.121f,.571f,RotorZ-.236f,.519f);
            Front(Cast,RotorZ-.236f,.519f,RotorZ-.212f,.506f);
            Front(Inlet,RotorZ-.212f,.506f,RotorZ-.212f,.438f);
            Front(Inlet,RotorZ-.212f,.438f,RotorZ-.174f,.438f);
            Front(Black,RotorZ-.174f,.438f,RotorZ-.174f,.001f);
            if(m.detail)for(int i=0;i<12;i++){
                var radial=P(Tau*i/12,1,0);
                m.Stud(center+radial*.594f+Vector3.forward*2.08f,.013f,radial+Vector3.forward*.3f,Cast);
            }
            // Rounded rectangular intake. The back of the duct intersects the
            // cowl well aft of the lip; the visible throat has its own inner wall.
            (float z,float y,float x,float h)[] duct={
                (.18f,-1.04f,.53f,.308f),(.62f,-1.051f,.575f,.35f),
                (1.07f,-1.024f,.55f,.364f),(1.46f,-1.004f,.48f,.334f),
                (1.77f,-.998f,.422f,.291f),(1.93f,-1.001f,.396f,.261f),
                (1.996f,-1.002f,.386f,.246f),(2.024f,-1.003f,.372f,.233f),
                (2.031f,-1.003f,.354f,.216f),(2.017f,-1.003f,.336f,.198f),
                (1.974f,-1.003f,.325f,.19f),(1.796f,-1.003f,.304f,.173f),
                (1.788f,-1.003f,0,0)};
            void Duct(int mat,int start,int end){
                float Shape(float v)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),.65f);
                m.Surface(mat,m.detail?40:16,end-start,(u,j)=>{
                    var d=duct[start+j];
                    return new Vector3(d.x*Shape(Mathf.Cos(Tau*u)),d.y+d.h*Shape(Mathf.Sin(Tau*u)),d.z);
                },(u,j)=>new Vector2(u,(duct[start+j].z+3.7f)/6.4f));
            }
            Duct(Cowl,0,5);Duct(Skin,5,6);Duct(Alloy,6,7);Duct(Lip,7,9);
            Duct(Cast,9,10);Duct(Inlet,10,11);Duct(Black,11,12);
            if(m.detail){
                m.Block(Cast,new Vector3(0,-1.003f,1.886f),new Vector3(.028f,.389f,.147f),.006f,Quaternion.identity);
                for(int i=-2;i<=2;i++)m.Block(Inlet,new Vector3(0,-1.003f+i*.056f,1.832f),
                    new Vector3(.618f-.031f*i*i,.012f,.028f),.003f,Quaternion.identity);
            }
            // Double wall and recessed exhaust. Its bore stays below the stock wing fairing.
            Vector3 aft=Vector3.down*.462f;
            void Exit(int mat,float z0,float r0,float z1,float r1)=>m.Tube(mat,z0,r0,z1,r1,sides,aft);
            m.Surface(Cast,sides,1,(u,i)=>i==0?aft+P(Tau*u,.698f,-3.02f):
                new Vector3(.751f*Mathf.Cos(Tau*u),-.422f+.76f*Mathf.Sin(Tau*u),-2.84f),(u,i)=>new Vector2(u*3f,.26f*i));
            Exit(Barrel,-3.06f,.684f,-3.02f,.698f);
            Exit(Titanium,-3.38f,.635f,-3.06f,.684f);
            Exit(Alloy,-3.43f,.626f,-3.38f,.635f);
            Exit(Barrel,-3.43f,.583f,-3.43f,.626f);
            Exit(Inlet,-2.69f,.50f,-3.43f,.583f);
            Exit(Black,-2.69f,.002f,-2.69f,.50f);
            Exit(Titanium,-3.56f,.084f,-3.28f,.205f);
            Exit(Barrel,-3.28f,.205f,-2.685f,.29f);
            Exit(Black,-3.56f,.001f,-3.56f,.084f);
            if(m.detail)for(int i=0;i<18;i++){
                float a=Tau*i/18;
                m.Block(i%3==0?Barrel:Cast,aft+P(a,.658f,-3.226f),new Vector3(.017f,.017f,.33f),.003f,
                    Quaternion.Euler(0,0,i*20)*Quaternion.Euler(0,8.5f,0));
                m.Stud(aft+P(a,.645f,-3.421f),.012f,Vector3.back);
            }
            Pylon(m,outer);
        }
        // The original wing includes an open D-section saddle designed for a
        // taller nacelle. Lap that rim and fair it forward into the new cowling.
        static void Shoulder(AcMesh m,int side)
        {
            (float x,float y)[] rim={
                (.39f,.88f),(.369f,1.115f),(.336f,1.186f),(.286f,1.228f),(.253f,1.276f),
                (.237f,1.37f),(.235f,1.46f),(.231f,1.553f),(.202f,1.64f),(.122f,1.709f),(.056f,1.729f),(0f,1.737f)};
            (float z,float scale,float height)[] sections={
                (-1.087f,.942f,.954f),(-1.04f,.99f,1f),(-1.014f,1f,1f),(-.987f,1f,1f),
                (-.795f,1f,.971f),(-.512f,.976f,.885f),(-.21f,.924f,.729f),
                (.094f,.882f,.535f),(.43f,.78f,.324f),(.701f,.61f,.143f),(.93f,.362f,.033f),
                (1.08f,.11f,-.06f)};
            Vector3 At(float u,int j){
                int col=Mathf.RoundToInt(u*22);
                var p=rim[11-Math.Abs(col-11)];
                var s=sections[j];
                return new Vector3(-side*.018f+(col<=11?1:-1)*p.x*s.scale,.966f+(p.y-.966f)*s.height,s.z);
            }
            void Part(int id,int a,int b)=>m.Surface(id,22,b-a,(u,i)=>At(u,i+a),
                (u,i)=>new Vector2(u*1.05f,sections[i+a].z*.6f),false);
            Part(Skin,0,2);Part(Cast,2,3);Part(Skin,3,sections.Length-1);
            foreach(int s in new[]{-1,1})
            {
                int where=s==1?6:16;
                var axis=Vector3.right*s;
                for(int j=4;j<8;j++)m.Stud(At(where/22f,j),.018f,axis,Cast);
            }
        }
        static void Pylon(AcMesh m,bool outer)
        {
            // Horizontal profiles, ordered from rear to front. Outboard contact
            // patch spans the lower skin behind the swept leading edge.
            (float z,float low,float high,float width)[] profile=outer?
                new[]{(-4.48f,1.247f,1.39f,.035f),(-3.92f,.967f,1.41f,.112f),(-3.38f,.48f,1.43f,.19f),
                    (-3.01f,.16f,1.43f,.253f),(-2.75f,.19f,1.414f,.294f),(-2.44f,.32f,1.305f,.321f),
                    (-1.68f,.68f,1.247f,.344f),(-.82f,.91f,1.168f,.318f),(-.32f,1.0f,1.09f,.21f)}:
                new[]{(-3.0f,.163f,.692f,.162f),(-2.77f,.20f,.896f,.191f),(-2.11f,.47f,1.025f,.264f),
                    (-1.56f,.69f,1.166f,.318f),(-1.04f,.88f,1.175f,.32f),
                    (-.79f,.92f,1.143f,.284f),(-.41f,.94f,1.066f,.14f)};
            m.Surface(outer?Plate:Skin,m.detail?20:10,profile.Length-1,(u,i)=>{
                var section=profile[i];float a=Tau*u;
                float S(float value)=>Mathf.Sign(value)*Mathf.Pow(Mathf.Abs(value),.54f);
                return new Vector3(section.width*S(Mathf.Cos(a)),
                    Mathf.Lerp(section.low,section.high,.5f+.5f*S(Mathf.Sin(a))),section.z);
            },(u,i)=>outer?new Vector2(u+.25f,(profile[i].z+4.48f)/4.16f):new Vector2(u*1.8f,profile[i].z*.59f));
            foreach(int id in new[]{0,profile.Length-1}){
                var p=profile[id];
                m.Surface(Skin,m.detail?20:10,1,(u,i)=>{
                    float S(float x)=>Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.54f);
                    float a=Tau*u,k=id==0?i:1-i;
                    return new Vector3(p.width*k*S(Mathf.Cos(a)),
                        Mathf.Lerp(p.low,p.high,.5f+.5f*k*S(Mathf.Sin(a))),p.z);
                },(u,i)=>new Vector2(u,i));
            }
            if(!m.detail)return;
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<5;i++){
                    float y=-.27f+i*.092f;
                    float x=1.226f-.022f*(y+.2f)*(y+.2f);
                    var q=Quaternion.Euler(0,-s*5.1f,0)*Quaternion.Euler(0,0,s*(y-Axis)*45);
                    m.Block(Inlet,new Vector3(s*x,y,-.804f),new Vector3(.032f,.056f,.232f),.01f,q);
                    m.Block(Alloy,new Vector3(s*(x+.018f),y+.018f,-.8f),new Vector3(.039f,.019f,.213f),.006f,q);
                }
            }
        }
        static void Spinner(AcMesh m,int side)
        {
            int n=m.detail?60:30;
            m.Turn(Inlet,n,(-.16f,.001f),(-.16f,.451f),(-.20f,.451f),(-.20f,.506f));
            m.Turn(Alloy,n,(-.20f,.506f),(-.188f,.518f),(-.166f,.518f));
            (float z,float r)[] cap={(-.166f,.518f),(-.07f,.517f),(.035f,.510f),(.14f,.492f),
                (.235f,.462f),(.326f,.421f),(.412f,.368f),(.491f,.305f),(.56f,.236f),
                (.614f,.166f),(.652f,.1f),(.668f,.05f),(.673f,.001f)};
            int cols=m.detail?60:20;
            m.Surface(Barrel,cols,cap.Length-1,
                (u,j)=>P(u*Tau+side*Mathf.Max(0,j-3)*.13f,cap[j].r,cap[j].z),
                (u,j)=>new Vector2(u*Tau*cap[0].r,cap[j].z+cap[j].r*.32f));
        }
        static void Blades(AcMesh m,int side)
        {
            // Closed airfoil sections with a twisted leading edge, a reinforced root
            // and swept scimitar tips. Rotation is mirrored across the fuselage.
            (float r,float width,float sweep,float twist,float drop)[] blade={
                (.592f,.135f,0,44,0),(.70f,.182f,.01f,43,0),(.807f,.254f,.025f,42,.004f),
                (.925f,.326f,.052f,39,.012f),(1.09f,.397f,.074f,36,.022f),(1.285f,.438f,.085f,33,.025f),
                (1.51f,.458f,.063f,29,.021f),(1.71f,.45f,.012f,26,.011f),(1.89f,.428f,-.077f,23,-.003f),
                (2.06f,.37f,-.195f,20,-.021f),(2.196f,.309f,-.312f,18,-.043f),
                (2.312f,.235f,-.435f,16,-.068f),(2.366f,.175f,-.505f,15,-.085f),
                (2.388f,.133f,-.533f,14,-.098f),(2.394f,.002f,-.557f,14,-.105f)};
            for(int j=0;j<10;j++)
            {
                var frame=Quaternion.Euler(0,0,j*36);
                var axis=frame*Vector3.right;
                m.Tube(Alloy,.46f,.141f,.551f,.146f,16,default,axis);
                m.Tube(Cast,.551f,.146f,.624f,.107f,16,default,axis);
                m.Tube(Inlet,.624f,.107f,.627f,.001f,16,default,axis);
                if(m.detail){
                    m.Tube(Titanium,.507f,.15f,.53f,.15f,16,default,axis);
                    m.Stud(frame*new Vector3(.554f,0,.142f),.023f);
                }
                m.Surface(Blade,m.detail?12:6,blade.Length-1,(u,i)=>{
                    var b=blade[i];
                    float a=u*Tau,c=Mathf.Cos(a),w=c*b.width*.5f;
                    float thick=.009f+(blade[blade.Length-1].r-b.r)*.014f;
                    float h=Mathf.Sin(a)*thick*(1+.36f*c*side)+.015f*(1-c*c);
                    float twist=side*b.twist*Mathf.Deg2Rad;
                    return frame*new Vector3(b.r,side*b.sweep+w*Mathf.Cos(twist)-h*Mathf.Sin(twist),
                        b.drop+w*Mathf.Sin(twist)+h*Mathf.Cos(twist));
                },(u,i)=>new Vector2(.5f-.5f*side*Mathf.Cos(u*Tau),(blade[i].r-.592f)/(blade[blade.Length-1].r-.592f)));
            }
        }

        void ShowStage(int next)
        {
            if(stage==next || solid==null || solid.Length!=4)return;
            stage=next;
            for(int i=0;i<solid.Length;i++){
                if(!solid[i] || !motion[i] || !discs[i])continue;
                if(next!=0)discs[i].sharedMesh=(i<2?speeds:rearSpeeds)[next-1];
                solid[i].enabled=next==0;
                motion[i].enabled=next!=0;
            }
        }
        void LateUpdate()
        {
            if(!rotor)return;
            if(!core){ShowStage(0);return;}
            if(Time.timeScale<=0)return;
            float rpm=core.GetRPM();
            float angle=direction*rpm*.247f*6*Time.deltaTime;
            rotor.Rotate(0,0,angle,Space.Self);
            if(rearRotor)rearRotor.Rotate(0,0,-angle,Space.Self);
            if(ratedRpm<=0)return;
            float ratio=Mathf.Abs(rpm)/ratedRpm;
            ShowStage(ratio*Time.timeScale<=.1f?0:ratio>.55f?2:1);
        }
    }
}
