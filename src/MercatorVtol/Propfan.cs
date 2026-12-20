using System;
using System.Linq;
using UnityEngine;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    public sealed class Propfan : MonoBehaviour
    {
        public Turbofan core;
        public Transform rotor;
        public MeshRenderer[] retired;
        void OnEnable()
        {
            // forceRenderingOff is not serialized by Unity. Apply to each spawned instance.
            if(retired!=null)foreach(var r in retired)if(r)r.forceRenderingOff=true;
        }
        public int direction;
        public const float Radius=2.52f;
        public const float TakeoffRating=176000f;
        const float Axis=-.157f;
        const float RotorZ=2.77f;
        public static void Build(Aircraft plane)
        {
            var root=plane.transform;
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
                moving.localPosition=new Vector3(0,Axis,RotorZ);
                moving.gameObject.layer=pod.gameObject.layer;
                system.rotor=moving;
                moving.localRotation=Quaternion.Euler(0,0,ordinal++*17);
                var detailed=Visuals(pod,moving,outer,system.direction,true);
                var distant=Visuals(pod,moving,outer,system.direction,false);
                var lod=detailed[0].gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.058f,detailed),new LOD(.0025f,distant)});
                lod.localReferencePoint=Vector3.zero;
                lod.size=7.3f;
                foreach(Transform p in pod)if(p.name.StartsWith("nozzle",StringComparison.Ordinal))
                    p.localPosition=new Vector3(0,-.462f,-3.64f);
            }
            if(ordinal!=6)throw new InvalidOperationException("Unexpected Mercator engine count");
        }

        static Renderer[] Visuals(Transform pod,Transform moving,bool outer,int side,bool high)
        {
            var shell=new AcMesh(high);
            var prop=new AcMesh(high);
            Nacelle(shell,outer);
            if(!outer)Shoulder(shell,side);
            Spinner(prop,side);
            string suffix=high?"":" LOD";
            return new Renderer[]{
                shell.Attach(pod,"AC75 nacelle"+suffix),
                prop.Attach(moving,"AC75 scimitar rotor"+suffix)};
        }
        // The rear centerline drops below the integral wing strut. The shoulder
        // of the inboard nacelles seats around that strut, the new pair have their own.
        static void Nacelle(AcMesh m,bool outer)
        {
            (float z,float y,float r,float h)[] sections={
                (-2.84f,-.422f,.751f,.76f),(-2.72f,-.41f,.80f,.806f),(-2.38f,-.36f,.94f,.945f),
                (-1.91f,-.28f,1.089f,1.08f),(-1.36f,-.208f,1.18f,1.17f),
                (-.74f,-.162f,1.239f,1.224f),(.22f,Axis,1.242f,1.235f),
                (1.04f,Axis,1.207f,1.184f),(1.57f,Axis,1.132f,1.134f),
                (1.876f,Axis,1.068f,1.068f),(2.065f,Axis,1.016f,1.016f)};
            int sides=m.detail?56:20;
            m.Surface(Cowl,sides,sections.Length-1,(u,i)=>{
                var p=sections[i];float a=(u-.25f)*Tau;
                return new Vector3(p.r*Mathf.Cos(a),p.y+p.h*Mathf.Sin(a),p.z);
            },(u,i)=>new Vector2(u,(sections[i].z+3.70f)/6.4f));
            var center=Vector3.up*Axis;
            void Front(int mat,float z0,float r0,float z1,float r1)=>m.Tube(mat,z0,r0,z1,r1,sides,center);
            Front(Inlet,2.064f,1.016f,2.083f,1.013f);
            Front(Alloy,2.083f,1.013f,2.174f,.978f);
            Front(Lip,2.174f,.978f,2.201f,.936f);
            Front(Alloy,2.201f,.936f,2.177f,.892f);
            Front(Cast,2.177f,.892f,2.083f,.864f);
            Front(Inlet,2.083f,.864f,1.495f,.79f);
            Front(Black,1.495f,.79f,1.495f,.001f);
            Front(Cast,1.495f,.614f,1.84f,.529f);
            Front(Barrel,1.84f,.529f,2.17f,.492f);
            Front(Alloy,2.17f,.492f,2.34f,.489f);
            Front(Inlet,2.34f,.489f,2.418f,.455f);
            Front(Cast,2.418f,.455f,2.418f,.318f);
            Front(Barrel,2.418f,.318f,2.553f,.318f);
            Front(Black,2.553f,.318f,2.553f,.001f);
            // Annular inlet with guide vanes and four deeper shaft supports.
            if(m.detail)for(int j=0;j<32;j++){
                float a=Tau*j/32;
                var q=Quaternion.AngleAxis(a*Mathf.Rad2Deg,Vector3.forward);
                bool support=j%8==0;
                m.Block(support?Alloy:Cast,center+P(a,.671f,support?1.931f:1.626f),
                    new Vector3(support?.40f:.30f,support?.064f:.027f,support?.24f:.153f),.011f,
                    q*Quaternion.Euler(support?0:21,0,0));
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
            m.Turn(Barrel,44,(-.306f,.421f),(-.264f,.48f),(-.193f,.498f),(.152f,.498f));
            m.Tube(Black,-.306f,.329f,-.306f,.422f);
            m.Tube(Inlet,-.19f,.329f,-.306f,.329f);
            m.Tube(Black,-.19f,.001f,-.19f,.329f);
            m.Collar(Alloy,-.238f,.508f,.041f,.01f,44);
            m.Collar(Lip,.137f,.516f,.048f,.014f,44);
            m.Turn(Skin,48,(.185f,.502f),(.235f,.498f),(.36f,.479f),(.5f,.437f),(.61f,.384f));
            m.Tube(Ochre,.61f,.384f,.653f,.356f,48);
            m.Turn(Barrel,48,(.653f,.356f),(.741f,.287f),(.80f,.218f),(.845f,.146f),(.873f,.076f),(.881f,.004f));
            m.Tube(Alloy,.88f,.022f,.884f,.001f,24);
            // Closed airfoil sections with a twisted leading edge, a reinforced root
            // and individually curved tips. Rotation is mirrored across the fuselage.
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
                    m.Stud(frame*new Vector3(.473f,0,.359f),.013f,frame*Vector3.right,Lip);
                }
                m.Surface(Blade,m.detail?12:6,blade.Length-1,(u,i)=>{
                    var b=blade[i];
                    float a=u*Tau,c=Mathf.Cos(a),w=c*b.width*.5f;
                    float thick=.009f+(2.394f-b.r)*.014f;
                    float h=Mathf.Sin(a)*thick*(1+.36f*c*side)+.015f*(1-c*c);
                    float twist=side*b.twist*Mathf.Deg2Rad;
                    return frame*new Vector3(b.r,side*b.sweep+w*Mathf.Cos(twist)-h*Mathf.Sin(twist),
                        b.drop+w*Mathf.Sin(twist)+h*Mathf.Cos(twist));
                },(u,i)=>new Vector2(.5f-.5f*side*Mathf.Cos(u*Tau),(blade[i].r-.592f)/1.802f));
            }
        }

        void LateUpdate()
        {
            if(core && rotor)rotor.Rotate(0,0,direction*core.GetRPM()*.247f*6*Time.deltaTime,Space.Self);
        }
    }
}
