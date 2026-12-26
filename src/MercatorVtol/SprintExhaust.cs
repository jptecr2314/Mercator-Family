using System;
using UnityEngine;
using JpT.NuclearOption.Mercator.Assets;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    public sealed class SprintExhaust : MonoBehaviour
    {
        public JetNozzle nozzle;
        public MeshFilter outlet;
        public float rating;
        public SprintFcs fcs;
        public Transform pivot,flame,glow;
        public Transform[] hazeOutlets;
        public Turbofan core;
        bool steering;
        public bool Online=>steering && core && core.GetThrust()>0;
        public Vector2 Deflection {get;private set;}
        const float Hinge=-3.29f;
        internal const float NozzleScale=1.12f;
        public float Reheat=>nozzle && rating>0?Mathf.Clamp01(nozzle.GetTotalThrust()/rating):0;
        static Material pylonPaint;

        // Engine space. The fan, moving sleeve, damage shape and exhaust
        // share the same mount. Leave the wing's structural lug in place.
        internal const float Drop=.99f, Advance=.30f, Width=.825f;
        static void Mount(Transform pod,float x)
        {
            // The donor mirrors the right intake shell but reuses the
            // left fan offset. Centre the rotor inside its own intake.
            var hub=pod.Find("fan_hub");
            hub.localPosition=new Vector3(x,-.134f,hub.localPosition.z);
            pod.localPosition+=new Vector3(0,-Drop,Advance);
            pod.localScale=new Vector3(Width,Width,1);
            // Closed chordwise sections. The cap laps the original upper
            // shoe on the wing. The flared foot follows the nacelle crown.
            (float z,float bottom,float top,float half)[] rows={
                (-5.46f,2.23f,2.29f,.018f),(-4.94f,1.96f,2.43f,.10f),
                (-4.36f,1.63f,2.57f,.19f),(-3.89f,1.34f,2.63f,.265f),
                (-3.53f,1.12f,2.69f,.314f),(-3.21f,.88f,2.72f,.347f),
                (-2.92f,.77f,2.75f,.364f),(-2.55f,.76f,2.78f,.38f),
                (-1.90f,.80f,3.20f,.397f),(-1.49f,.86f,3.285f,.430f),
                (-1.33f,.88f,3.323f,.455f),(-1.20f,.92f,3.294f,.426f),
                (-1.07f,.95f,3.21f,.398f),(-.74f,1.01f,2.89f,.367f),
                (-.20f,1.06f,2.36f,.324f),(.32f,1.08f,1.95f,.286f),
                (.90f,1.09f,1.61f,.251f),
                (1.36f,1.10f,1.42f,.176f),(1.69f,1.12f,1.24f,.07f)};
            (float w,float h)[] section={
                (0,0),(1.35f,0),(1.35f,.073f),(1.14f,.119f),(1.02f,.191f),
                (.97f,.37f),(.93f,.76f),(.89f,.89f),(.74f,.958f),(.50f,.99f),(0,1)};
            Vector3 At(int i,int j){
                var r=rows[j];var v=section[i<=10?i:20-i];
                float foot=Mathf.InverseLerp(-3.85f,-2.65f,r.z);
                float w=v.w>1?Mathf.Lerp(1,v.w,foot):v.w;
                return new Vector3(x+(i<=10?1:-1)*r.half*w,Mathf.Lerp(r.bottom,r.top,v.h),r.z);
            }
            var fairing=new AcMesh();
            fairing.Surface(Cowl,20,rows.Length-1,(u,j)=>At(Mathf.RoundToInt(20*u),j),
                (u,j)=>{
                    var p=At(Mathf.RoundToInt(20*u),j);
                    return new Vector2(p.z*.131f+.66f,(p.y+.24f*Mathf.Abs(p.x-x))*.36f+.01f);
                });
            for(int j=0;j<rows.Length;j+=rows.Length-1)
                for(int i=0;i<10;i++){
                    int k=j==0?20-i:i,step=j==0?-1:1;
                    fairing.Quad(Cowl,At(k,j),At(k+step,j),At(20-k-step,j),At(20-k,j));
                }
            var strut=fairing.Attach(pod,"C-75S swept pylon");
            if(!pylonPaint){
                pylonPaint=new Material(strut.sharedMaterial){name="C-75S pylon skin"};
                pylonPaint.SetColor("_BaseColor",new Color32(110,115,121,255));
            }
            strut.sharedMaterial=pylonPaint;
        }

        internal static SprintExhaust Build(Transform pod,JetNozzle outlet,float x,float rating,JetNozzle reference)
        {
            Mount(pod,x);
            // Stow the old plug under the shroud on the private copy only.
            var filter=pod.GetComponent<MeshFilter>();
            var mesh=NativeMeshCopy.Read(filter.sharedMesh);
            mesh.name=filter.sharedMesh.name+" C-75S";
            var vertices=mesh.vertices;
            int changed=0;
            for(int i=0;i<vertices.Length;i++)
            {
                var p=vertices[i];
                if(p.z>=-1.64f)continue;
                p.z=-1.62f+.17f*(p.z+1.62f);
                vertices[i]=p;
                changed++;
            }
            if(changed==0)throw new InvalidOperationException("Unknown Mercator engine plug");
            mesh.vertices=vertices;
            mesh.RecalculateBounds();
            filter.sharedMesh=mesh;

            // A concentric, mixed-flow tail. The moving reverser and
            // stationary shroud overlap radially like a telescoping sleeve.
            var axis=new Vector3(x,-.134f,0);
            var duct=new AcMesh();
            (float z,float r)[] profile={
                (-3.03f,1.006f),(-2.83f,1.048f),(-2.57f,1.089f),
                (-2.30f,1.115f),(-2.02f,1.120f),(-1.59f,1.120f)};
            duct.Surface(Cowl,48,profile.Length-1,(u,j)=>axis+P(u*Tau,profile[j].r,profile[j].z),
                (u,j)=>new Vector2(u,profile[j].z*.47f+1.53f));
            void Ring(int mat,float a,float r,float b,float s)=>duct.Tube(mat,a,r,b,s,48,axis);
            Ring(Cast,-3.08f,1.009f,-3.03f,1.006f);
            Ring(Inlet,-3.115f,1.002f,-3.08f,1.009f);
            // Recess the FS-12 outlet in a fixed, thin-lipped nacelle.
            // Keep the inner diameter clear of the inlet rim at full travel.
            Ring(Cowl,-3.48f,.997f,-3.115f,1.002f);
            Ring(Cast,-3.54f,.991f,-3.48f,.997f);
            Ring(Barrel,-3.55f,.979f,-3.54f,.991f);
            Ring(Inlet,-3.55f,.961f,-3.55f,.979f);
            Ring(Inlet,-2.93f,.961f,-3.55f,.961f);
            Ring(Black,-2.93f,.961f,-2.93f,.002f);
            duct.Attach(pod,"C-75S transition collar");
            var drive=pod.gameObject.AddComponent<SprintExhaust>();
            drive.nozzle=outlet;
            drive.rating=rating;
            // Keep physics at the original force point. Neutralize the pod's
            // nonuniform scale before turning the visible outlet in two axes.
            Transform Child(Transform parent,string name){
                var child=new GameObject(name){layer=parent.gameObject.layer}.transform;
                child.SetParent(parent,false);
                return child;
            }
            drive.pivot=Child(pod,"C-75S thrust pivot");
            drive.pivot.localPosition=axis+Vector3.forward*Hinge;
            var seat=Child(pod,"C-75S nozzle mount");
            seat.localPosition=drive.pivot.localPosition;
            seat.localScale=new Vector3(1/Width,1/Width,1);
            Transform head=Child(seat,"C-75S FS-12 nozzle");
            head.localScale=Vector3.one*NozzleScale;
            var donor=reference.GetComponent<MeshFilter>();
            var surface=reference.GetComponent<MeshRenderer>();
            if(!donor || !donor.sharedMesh || !surface)throw new InvalidOperationException("FS-12 nozzle unavailable");
            drive.outlet=head.gameObject.AddComponent<MeshFilter>();
            drive.outlet.sharedMesh=donor.sharedMesh;
            head.gameObject.AddComponent<MeshRenderer>().sharedMaterials=surface.sharedMaterials;
            drive.hazeOutlets=Array.ConvertAll(outlet.GetComponentsInChildren<ParticleSystem>(true),p=>p.transform);
            drive.Align();
            return drive;
        }

        void Align()
        {
            var head=outlet.transform;
            head.localRotation=pivot.localRotation;
            foreach(var haze in hazeOutlets)
                if(haze)haze.position=head.TransformPoint(Vector3.back*.82f);
        }

        internal void Steer(bool blocked)
        {
            if(fcs && fcs.plane && !fcs.plane.LocalSim && FamilyNet.Online)return;
            steering=!blocked && pivot && fcs;
            if(!pivot)return;
            var requested=!blocked && fcs?fcs.Mix(pivot):Vector2.zero;
            Deflection=blocked?Vector2.zero:Vector2.MoveTowards(Deflection,requested,SprintFcs.Rate*Time.fixedDeltaTime);
            Pose(Deflection);
        }
        internal void Pose(Vector2 angle){
            if(!pivot)return;
            Deflection=Vector2.ClampMagnitude(angle,SprintFcs.Cone);
            Vector3 axis=new Vector3(-Deflection.y,Deflection.x,0);
            pivot.localRotation=axis.sqrMagnitude>1e-8f?Quaternion.AngleAxis(axis.magnitude,axis.normalized):Quaternion.identity;
            Align();
        }
    }
}
