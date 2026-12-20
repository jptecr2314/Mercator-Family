using UnityEngine;
using HarmonyLib;

namespace JP.MercatorVtol
{
    public sealed class JetBank : MonoBehaviour
    {
        public AeroPart owner;
        public int side;
        public Transform[] exhausts, rotors, pivots;
        public MeshFilter[] shutters;
        public MeshRenderer[] flames, outlets;
        public int heatIndex;
        Mesh iris;
        Vector3[] points;
        MaterialPropertyBlock properties;
        float lastOpen;
        public ParticleSystem[] haze;
        static ParticleSystem Heat(Transform nozzle,ParticleSystemRenderer source)
        {
            var go=new GameObject("Hot exhaust"){layer=source.gameObject.layer};
            go.transform.SetParent(nozzle,false);
            go.transform.localRotation=Quaternion.Euler(90,0,0);
            go.transform.localPosition=Vector3.down*.07f;
            var jet=go.AddComponent<ParticleSystem>();
            var main=jet.main;
            main.playOnAwake=false;
            main.maxParticles=22;
            main.startLifetime=.24f;
            main.startSize=.82f;
            main.startSpeed=18;
            main.startColor=new Color(1,1,1,.17f);
            main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var shape=jet.shape;
            shape.shapeType=ParticleSystemShapeType.Cone;
            shape.radius=.24f;
            shape.angle=5;
            var emission=jet.emission;
            emission.rateOverTime=48;
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=source.sharedMaterial;
            renderer.renderMode=ParticleSystemRenderMode.Billboard;
            return jet;
        }
        // Local fits to CargoJet1 wingroot_R/L in Cold Front 0.35.
        // Each triple is outward slope, longitudinal slope and height (m).
        static readonly Vector3[] Upper={
            new(-.0896f,-.0304f,2.3779f),new(-.0599f,.0399f,2.3592f),
            new(-.0568f,.0398f,2.3164f),new(-.0535f,.0396f,2.2737f),
            new(-.0232f,.0885f,2.2214f),new(.0193f,.1309f,2.0883f)};
        static readonly Vector3[] Lower={
            new(.0609f,-.0112f,1.2728f),new(.0439f,-.0383f,1.3025f),
            new(.0404f,-.0383f,1.3438f),new(.0422f,-.0760f,1.3913f),
            new(.0349f,-.1133f,1.5079f),new(-.0200f,-.1665f,1.6472f)};
        public const int Count=6, Total=2*Count;
        public const float X=7.68f, Z=-2.10f, Pitch=1.075f;
        // Second moment of equally spaced stations about the middle of the bank.
        public const float MeanSquare=(Count*Count-1)*Pitch*Pitch/12f;
        public static float Station(int j)=>Pitch*((Count-1)*.5f-j);

        static Renderer NativeBurner()
        {
            var model=Encyclopedia.Lookup["Fighter1"].unitPrefab;
            foreach(var jet in model.GetComponentsInChildren<JetNozzle>(true))
            foreach(var ab in (System.Array)AccessTools.Field(typeof(JetNozzle),"afterburners").GetValue(jet))
            {
                var flame=(Renderer)AccessTools.Field(ab.GetType(),"flameRenderer").GetValue(ab);
                if(flame && flame.sharedMaterial && flame.sharedMaterial.HasProperty("_Brightness") &&
                    flame.GetComponent<MeshFilter>()) return flame;
            }
            throw new System.InvalidOperationException("Missing Cold Front afterburner renderer");
        }

        internal static MeshRenderer Burner(Transform mount,Renderer reference)
        {
            // Reference the installed shader and flame mesh. No stock engine or
            // thrust generator is transplanted. Never mutate a donor material.
            var go=new GameObject("Lift reheat"){layer=reference.gameObject.layer};
            go.transform.SetParent(mount,false);
            var mesh=reference.GetComponent<MeshFilter>().sharedMesh;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();
            r.enabled=false;
            r.sharedMaterial=reference.sharedMaterial;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
            return r;
        }

        public static JetBank Build(Transform plane,AeroPart root,int side)
        {
            var obj=new GameObject("C-75V lift jets "+(side<0?"L":"R")){layer=root.gameObject.layer};
            obj.transform.SetParent(root.transform,false);
            obj.transform.SetPositionAndRotation(plane.TransformPoint(side*X,0,Z),plane.rotation);
            var bank=obj.AddComponent<JetBank>();
            bank.owner=root;
            bank.side=side;
            bank.exhausts=new Transform[Count];
            bank.shutters=new MeshFilter[Count];
            bank.rotors=new Transform[Count];
            bank.pivots=new Transform[Count];
            bank.outlets=new MeshRenderer[Count];
            bank.haze=new ParticleSystem[Count];
            bank.flames=new MeshRenderer[Count];
            var heat=plane.GetComponentInChildren<JetNozzle>(true).GetComponentInChildren<ParticleSystemRenderer>(true);
            var reference=NativeBurner();
            Quaternion Slope(Vector3 v)=>Quaternion.FromToRotation(Vector3.up,new Vector3(-v.x*side,1,-v.y).normalized);
            for(int j=0;j<Count;j++)
            {
                float z=Station(j);
                var inlet=new JetMesh();
                inlet.Inlet();
                var top=inlet.Attach(obj.transform,"Lift intake "+(j+1),new Vector3(0,Upper[j].z,z));
                top.localRotation=Slope(Upper[j]);
                top.localScale=new Vector3(.80f,1,.80f);
                var turbine=new JetMesh();
                turbine.Blades();
                bank.rotors[j]=turbine.Attach(top,"Compressor",new Vector3(0,.041f,0));
                bank.rotors[j].localScale=new Vector3(.375f,.12f,.375f);
                var shutter=new JetMesh();
                shutter.Iris();
                bank.shutters[j]=shutter.Attach(top,"Flush iris",Vector3.zero).GetComponent<MeshFilter>();

                var basePoint=new Vector3(0,Lower[j].z,z);
                var socket=new JetMesh();
                socket.Socket(Lower[j],side);
                socket.Attach(obj.transform,"Recessed mount "+(j+1),basePoint);
                var nozzle=new JetMesh();
                nozzle.Nozzle();
                var pivot=bank.pivots[j]=nozzle.Attach(obj.transform,"Petal nozzle "+(j+1),basePoint+Vector3.down*.145f);
                bank.outlets[j]=pivot.GetComponent<MeshRenderer>();
                bank.heatIndex=pivot.GetComponent<MeshFilter>().sharedMesh.subMeshCount-1;
                var exit=new GameObject("Jet axis"){layer=obj.layer};
                exit.transform.SetParent(pivot,false);
                exit.transform.localPosition=Vector3.down*.238f;
                bank.exhausts[j]=exit.transform;
                if(heat)bank.haze[j]=Heat(exit.transform,heat);
                bank.flames[j]=Burner(exit.transform,reference);
            }
            // The jets fit the native root. Keep its original colliders and damage ownership.
            return bank;
        }

        public void SetEngine(int i,float power,Vector3 direction,float reheat=0)
        {
            if(!rotors[i] || !pivots[i])return;
            rotors[i].Rotate(0,side*power*Time.fixedDeltaTime*4650,0,Space.Self);
            var aim=Quaternion.FromToRotation(Vector3.up,transform.InverseTransformDirection(direction));
            pivots[i].localRotation=aim;
            bool show=power>.025f && owner && !owner.IsDetached();
            properties??=new MaterialPropertyBlock();
            properties.Clear();
            float glow=show?power*(.5f+reheat*3.2f):0;
            properties.SetColor("_EmissionColor",new Color(glow,glow*.255f,glow*.038f,1));
            outlets[i].SetPropertyBlock(properties,heatIndex);
            var flame=flames[i];
            if(flame)
            {
                flame.enabled=show && reheat>0;
                if(flame.enabled)
                {
                    properties.Clear();
                    properties.SetFloat("_Brightness",reheat*68f*Mathf.Clamp01(power*1.5f));
                    properties.SetFloat("_Temperature",0);
                    flame.SetPropertyBlock(properties);
                    var mesh=flame.GetComponent<MeshFilter>().sharedMesh;
                    float pulse=1+.06f*Mathf.Sin(Time.time*47f+2.4f*i+side);
                    float length=(1.0f+1.26f*power)*pulse*reheat/mesh.bounds.size.z;
                    float width=.578f/mesh.bounds.size.x;
                    flame.transform.localScale=new Vector3(width,width,length);
                    flame.transform.localRotation=Quaternion.Euler(-90,0,0);
                    flame.transform.localPosition=Vector3.up*(-mesh.bounds.max.z*length+.015f);
                }
            }
            var heat=haze[i];
            if(!heat)return;
            if(show)
            {
                heat.transform.localRotation=Quaternion.Euler(90,0,0);
                var main=heat.main;
                main.startSpeed=10+power*18;
                main.startColor=new Color(1,1,1,.20f*power);
                if(!heat.isPlaying)heat.Play();
            }
            else if(heat.isPlaying)heat.Stop();
        }

        public void SetPose(float opening)
        {
            if(opening==lastOpen)return;
            lastOpen=opening;
            if(!iris)
            {
                iris=Instantiate(shutters[0].sharedMesh);
                iris.MarkDynamic();
                points=iris.vertices;
                foreach(var shutter in shutters)shutter.sharedMesh=iris;
            }
            JetMesh.Aperture(iris,points,Mathf.SmoothStep(0,1,opening));
            foreach(var shutter in shutters)shutter.gameObject.SetActive(opening<1);
        }
        void OnDestroy(){ if(iris) Destroy(iris); }
    }
}
