using UnityEngine;
using System;
using System.Collections.Generic;
using JpT.NuclearOption.Mercator.Assets;
using System.Linq;
using static JP.MercatorVtol.AcMesh;
namespace JP.MercatorVtol {
internal sealed class Overwing : MonoBehaviour {
    [SerializeField] Turbofan fan;
    [SerializeField] Transform hub;
    [SerializeField] MeshRenderer[] stock;
    [SerializeField] int sign;
    [SerializeField] MeshRenderer deck,cover;
    MaterialPropertyBlock paint;
    float nextPaint;
    void OnEnable(){
        nextPaint=0;
        if(stock==null)return;
        foreach(var r in stock)if(r)r.forceRenderingOff=true;
    }
    void LateUpdate(){
        if(deck && cover && Time.time>=nextPaint){
            nextPaint=Time.time+1f;
            if(cover.sharedMaterial!=deck.sharedMaterial)cover.sharedMaterial=deck.sharedMaterial;
            paint??=new MaterialPropertyBlock();
            deck.GetPropertyBlock(paint);
            if(paint.isEmpty)deck.GetPropertyBlock(paint,0);
            cover.SetPropertyBlock(paint.isEmpty?null:paint);
        }
        if(fan&&hub)hub.Rotate(0,0,sign*fan.GetRPM()*6f*Time.deltaTime,Space.Self);
    }
    // Size the center nacelle independently of the AeroPart and its joint.
    // Native thrust, fuel and engine damage settings stay on the donor.
    const float CenterDiameterScale=1.82f, CenterLengthScale=1.56f;
    internal static void TrackPod(Turbofan fan,MeshRenderer deck,MeshRenderer shell,Transform rotor,int sign,MeshRenderer[] hidden){
        var unit=fan.transform.parent.gameObject.AddComponent<Overwing>();
        unit.stock=hidden;
        foreach(var r in hidden){r.enabled=false;r.forceRenderingOff=true;}
        unit.deck=deck;
        unit.cover=shell;
        unit.fan=fan;
        unit.hub=rotor;
        unit.sign=sign;
    }
    internal static void BuildWings(Aircraft plane){
        var body=plane.transform;
        var donors=body.GetComponentsInChildren<Turbofan>(true);
        if(donors.Length!=4)throw new InvalidOperationException("AC-75J donor engines");
        CloseLanding(body);
        // Clone the two unmodified outboard units before fitting the four
        // donors. The new pair follows the sweep with equal lateral spacing.
        foreach(int side in new[]{-1,1}){
            string tag=side<0?"L":"R";
            int number=side<0?5:6;
            var wing=body.Find($"wingroot_{tag}/wing1_{tag}/wing2_{tag}");
            var donor=donors.Single(e=>e.transform.parent.parent==wing);
            var pod=Instantiate(donor.transform.parent,wing,false);
            pod.name="engine"+number;
            var fan=pod.GetComponentInChildren<Turbofan>(true);
            fan.name="turbofan"+number;
            Fit(body,fan,false,side);
        }
        foreach(var engine in donors)Fit(body,engine,false);
    }
    internal static void BuildTail(Aircraft plane){
        var body=plane.transform;
        var donors=body.GetComponentsInChildren<Turbofan>(true);
        if(donors.Length!=4)throw new InvalidOperationException("B-75 donor engines");
        var center=Instantiate(donors[0].transform.parent,body.Find("tail"),false);
        center.name="B75 center engine";
        Fit(body,center.GetComponentInChildren<Turbofan>(true),true);
    }
    static void Fit(Transform body,Turbofan engine,bool aft,int outerSide=0){
        var pod=engine.transform.parent;
        string label=aft?"B75":"AC75J";
        var pos=body.InverseTransformPoint(pod.position);
        bool inner=Mathf.Abs(pos.x)<15;
        bool outer=outerSide!=0;
        int side=outer?outerSide:(pos.x<0?-1:1);
        float radial=aft?CenterDiameterScale:1f;
        float axial=aft?CenterLengthScale:1f;
        var at=aft?new Vector3(0,6.47f,-18.55f):
            outer?new Vector3(side*23.12f,4.37f,-5.63f):
            new Vector3(pos.x,4.37f,pos.z-(inner?2.14f:2.21f));
        pod.SetPositionAndRotation(body.TransformPoint(at),body.rotation);
        // A cloned outboard engine still references the donor wing anchor.
        // Put each native joint at the root of its own pylon before Awake.
        var owner=pod.parent.GetComponent<AeroPart>();
        var part=pod.GetComponent<AeroPart>();
        if(!owner || !part || part.Joints.Length!=1)throw new InvalidOperationException(label+" engine attachment "+pod.name);
        var link=part.Joints[0];
        link.connectedPart=owner;
        link.tensor=null;
        if(aft || outer || !link.anchor){
            link.anchor=new GameObject(pod.name+"_anchor").transform;
            link.anchor.SetParent(owner.transform,false);
        }
        link.anchor.position=pod.TransformPoint(aft?new Vector3(0,-3.75f,0):new Vector3(0,-2.31f,outer?-2.45f:-1.95f));
        if(aft)engine.name="turbofan5";
        var system=pod.gameObject.AddComponent<Overwing>();
        system.stock=pod.GetComponentsInChildren<MeshRenderer>(true);
        foreach(var r in system.stock){r.enabled=false;r.forceRenderingOff=true;}
        system.fan=engine;
        system.sign=side;
        foreach(Transform p in pod)if(p.GetComponent<JetNozzle>())p.localPosition=new Vector3(0,0,-3.59f*axial);
        var shell=new AcMesh();Casing(shell);
        var spinner=new AcMesh();JetRotor(spinner,side);
        var casing=shell.Attach(pod,label+" nacelle");
        var moving=spinner.Attach(pod,label+" bypass fan");
        var mount=aft?Spine(system,pod.parent):WingFoot(pod,side,outer);
        if(aft){
            casing.transform.localScale=moving.transform.localScale=new Vector3(radial,radial,axial);
        }
        system.hub=moving.transform;
        // The native AeroPart, nozzle and reverser move as a unit. Retain the
        // original collider component and damage owner, replacing only its hull.
        var collision=pod.GetComponent<MeshCollider>();
        if(!collision)throw new InvalidOperationException(label+" engine collider");
        var hull=new AcMesh(false);
        hull.Turn(Skin,12,(-3.63f*axial,.50f*radial),(-2.38f*axial,1.18f*radial),
            (-.72f*axial,1.50f*radial),(.77f*axial,1.55f*radial),(2.14f*axial,1.34f*radial));
        var proxy=hull.Attach(pod,label+" collision hull");
        collision.sharedMesh=proxy.GetComponent<MeshFilter>().sharedMesh;
        DestroyImmediate(proxy.gameObject);
        var lod=casing.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(.026f,new Renderer[]{casing,moving,mount}),new LOD(.001f,new Renderer[]{casing,mount})});
        lod.size=6.5f*axial;
    }
    // Project the fairing onto the actual tail deck, including the donor UVs.
    // Both ends and shoulders run tangent to the skin. The narrow overlap
    // below the surface keeps motion of the engine joint from opening a seam.
    static MeshRenderer Spine(Overwing system,Transform tail){
        var pod=system.transform;
        var skin=NativeMeshCopy.Read(tail.GetComponent<MeshFilter>().sharedMesh);
        var v=skin.vertices;var normals=skin.normals;var tex=skin.uv;var indices=skin.GetTriangles(0);
        Destroy(skin);
        var toPod=pod.worldToLocalMatrix*tail.localToWorldMatrix;
        for(int i=0;i<v.Length;i++)v[i]=toPod.MultiplyPoint3x4(v[i]);
        var faces=new List<int>();
        for(int i=0;i<indices.Length;i+=3){
            var a=v[indices[i]];var b=v[indices[i+1]];var c=v[indices[i+2]];
            if(Mathf.Max(a.y,b.y,c.y)<-4.8f || Vector3.Cross(b-a,c-a).y<=1e-8f)continue;
            faces.Add(i);
        }
        float Deck(float x,float z,out Vector2 uv,out Vector3 normal){
            float y=float.NegativeInfinity;
            uv=default;normal=Vector3.up;
            foreach(int i in faces){
                int ia=indices[i],ib=indices[i+1],ic=indices[i+2];
                var a=v[ia];var b=v[ib];var c=v[ic];
                if((z<a.z&&z<b.z&&z<c.z)||(z>a.z&&z>b.z&&z>c.z))continue;
                b-=a;c-=a;
                float det=b.x*c.z-b.z*c.x;
                float t=((x-a.x)*c.z-(z-a.z)*c.x)/det;
                float s=((z-a.z)*b.x-(x-a.x)*b.z)/det;
                if(t<-.0001f||s<-.0001f||s+t>1.0001f)continue;
                float h=a.y+t*b.y+s*c.y;
                if(h<=y)continue;
                y=h;uv=tex[ia]*(1f-s-t)+tex[ib]*t+tex[ic]*s;
                if(normals.Length==v.Length)
                    normal=toPod.MultiplyVector(normals[ia]*(1f-s-t)+normals[ib]*t+normals[ic]*s).normalized;
            }
            return y;
        }
        const int ribs=88,span=48;
        var points=new Vector3[ribs+1,span+1];
        var uvMap=new Vector2[ribs+1,span+1];
        var edgeNormals=new Vector3[(ribs+1)*(span+1)];
        var blend=new float[edgeNormals.Length];
        for(int j=0;j<=ribs;j++){
            float z=Mathf.Lerp(-2.42f,7.82f,(float)j/ribs);
            float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-2.42f,-1.32f,z));
            float fade=Mathf.SmoothStep(1,0,Mathf.InverseLerp(2.34f,7.82f,z));
            float width=Mathf.Lerp(.95f,2.22f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-2.42f,.25f,z)));
            width*=.6f+.4f*fade;
            float crown=Mathf.Lerp(-2.35f,-2.48f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-1f,2f,z)));
            for(int i=0;i<=span;i++){
                float u=2f*i/span-1f;
                float x=u*width;
                int k=j*(span+1)+i;
                float h=Deck(x,z,out var uv,out edgeNormals[k]);
                if(float.IsInfinity(h))throw new InvalidOperationException("B-75 tail deck "+x+" "+z);
                float arc=1f-u*u;
                float lift=rise*fade*arc*arc;
                points[j,i]=new Vector3(x,Mathf.Lerp(h-.018f,crown,lift),z);
                blend[k]=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.035f,.235f,lift));
                uvMap[j,i]=uv;
            }
        }
        var fairing=new AcMesh();
        fairing.Surface(Skin,span,ribs,(u,j)=>points[j,Mathf.RoundToInt(u*span)],
            (u,j)=>uvMap[j,Mathf.RoundToInt(u*span)],false,true);
        var mount=fairing.Attach(pod,"B75 dorsal spine");
        // Match the native shading at the intersection, even over flat skins
        // with artist-authored normals. Preserve the crown's actual curvature.
        var mesh=mount.GetComponent<MeshFilter>().sharedMesh;
        var n=mesh.normals;
        for(int i=0;i<n.Length;i++)n[i]=Vector3.Lerp(edgeNormals[i],n[i],blend[i]).normalized;
        mesh.normals=n;
        mesh.RecalculateTangents();
        system.deck=tail.GetComponent<MeshRenderer>();
        system.cover=mount;
        mount.sharedMaterial=system.deck.sharedMaterial;
        return mount;
    }
    // Upper and lower profiles have independent sweep. The flared lower
    // edge enters the fixed wing skin behind the moving leading edge.
    static MeshRenderer WingFoot(Transform pod,int side,bool outer){
        var m=new AcMesh();
        (float z,float baseZ,float bottom,float top,float radius)[] frames=
            new (float,float,float,float,float)[]{
             (-4.14f,-4.22f,-2.27f,-2f,.02f),(-3.58f,-3.75f,-2.32f,-1.88f,.30f),
             (-2.97f,-3.21f,-2.35f,-1.70f,.44f),(-2.36f,-2.68f,-2.39f,-1.04f,.55f),
             (-1.65f,-2.21f,-2.42f,-1.01f,.65f),(-.7f,-1.7f,-2.52f,-1.10f,.68f),
             (.17f,-1.36f,-2.56f,-1.24f,.57f),(.83f,-1.04f,-2.59f,-1.29f,.44f),
             (1.22f,-.94f,-2.58f,-1.33f,.25f),(1.44f,-.87f,-2.54f,-1.42f,.02f)};
        float Round(float x)=>Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.60f);
        Vector3 Vertex(float u,int j){
            var p=frames[j];float a=u*Tau;
            float t=.5f+.5f*Round(Mathf.Sin(a));
            float x=p.radius*Round(Mathf.Cos(a))*(1-.29f*Mathf.Sin(t*Mathf.PI));
            float z=Mathf.Lerp(p.baseZ,p.z,t);
            z-=side*x*.67f*(1-t);
            // The last pair sits behind the continuous second slat.
            // Move the lower leading edge aft without changing the crown.
            if(outer)z-=.94f*(1-t*t)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-3.3f,-1.32f,p.baseZ));
            return new Vector3(x,Mathf.Lerp(p.bottom,p.top,t),z);
        }
        m.Surface(Skin,40,frames.Length-1,Vertex,(u,j)=>new Vector2(2*u,frames[j].z*.44f));
        foreach(int i in new[]{0,frames.Length-1})
            m.Surface(Skin,40,1,(u,j)=>Vector3.Lerp(Vertex(u,i),(Vertex(0,i)+Vertex(.5f,i))*.5f,i==0?1-j:j),(u,j)=>new Vector2(u,j));
        return m.Attach(pod,"AC75J wing fairing");
    }
    static void Casing(AcMesh m){
        (float z,float r)[] q={(-2.365f,1.184f),(-2.29f,1.207f),(-2.03f,1.284f),(-1.63f,1.385f),(-1.14f,1.458f),
          (-.72f,1.502f),(.01f,1.538f),(.75f,1.546f),(1.41f,1.517f),(1.78f,1.485f),(2.008f,1.44f)};
        m.Surface(Cowl,72,q.Length-1,(u,i)=>P(Tau*(u-.25f),q[i].r,q[i].z),
            (u,j)=>new Vector2(u,(q[j].z+2.365f)/4.47f));
        m.Turn(Alloy,72,(2.008f,1.44f),(2.083f,1.416f),(2.149f,1.364f),(2.18f,1.309f),(2.18f,1.274f));
        m.Turn(Lip,72,(2.18f,1.274f),(2.148f,1.221f),(2.057f,1.184f),(1.89f,1.152f));
        m.Turn(Cast,72,(1.89f,1.152f),(1.76f,1.144f),(1.22f,1.142f));
        m.Turn(Inlet,72,(1.22f,1.142f),(.79f,1.137f),(.74f,1.11f));
        m.Tube(Black,.74f,1.11f,.74f,.001f,72);
        m.Collar(Cast,-1.655f,1.391f,.042f,.006f,72);
        m.Collar(Alloy,-2.38f,1.2f,.059f,.009f,72);
        m.Turn(Titanium,72,(-2.433f,1.127f),(-2.418f,1.164f),(-2.36f,1.187f));
        m.Turn(Inlet,72,(-1.79f,1.069f),(-2.398f,1.099f),(-2.433f,1.127f));
        m.Tube(Black,-1.79f,.66f,-1.79f,1.07f,72);
        m.Turn(Cast,56,(-3.07f,.681f),(-2.78f,.782f),(-2.33f,.849f),(-1.74f,.861f));
        m.Collar(Titanium,-2.788f,.795f,.072f,.009f,56);
        m.Turn(Titanium,56,(-3.59f,.537f),(-3.55f,.589f),(-3.07f,.688f));
        m.Turn(Barrel,56,(-3.59f,.484f),(-3.594f,.524f),(-3.59f,.537f));
        m.Turn(Inlet,56,(-2.97f,.42f),(-3.59f,.484f));
        m.Tube(Black,-2.97f,.001f,-2.97f,.424f,48);
        m.Turn(Barrel,48,(-3.68f,.056f),(-3.65f,.104f),(-3.30f,.24f),(-2.95f,.248f));
        m.Tube(Black,-3.68f,0,-3.68f,.056f);
        for(int i=0;i<18;i++){
            var r=Quaternion.Euler(0,0,i*20);
            m.Block(i%3==0?Cast:Barrel,r*new Vector3(.647f,0,-3.266f),new Vector3(.024f,.019f,.392f),.005f,r*Quaternion.Euler(0,-11.1f,0));
        }
        for(int k=-1;k<=1;k+=2){
           for(int i=0;i<6;i++){
              float d=(i-2.5f)*.09f;
              var r=Quaternion.Euler(0,0,Mathf.Rad2Deg*d*.66f*k);
              m.Block(Inlet,r*new Vector3(k*1.525f,0,-.225f),new Vector3(.028f,.052f,.295f),.008f,r);
              m.Block(Alloy,r*new Vector3(k*1.546f,.025f,-.236f),new Vector3(.028f,.015f,.278f),.005f,r);
           }
           if(k==1)for(int i=0;i<20;i++){
             float ang=Tau*i/20;
             m.Stud(P(ang,1.450f,1.993f),.012f,P(ang,1,0),Cast);
           }
        }
    }
    internal static void JetRotor(AcMesh m,int side){
        // Swept wide-chord fan blades with a dark backing stator.
        for(int i=0;i<26;i++){
            float t=Tau*i/26;
            m.Surface(Barrel,10,8,(u,j)=>{
                float k=j/8f;
                float a=Tau*u;
                float z=1.126f-.16f*k+Mathf.Cos(a)*(.075f+.045f*k);
                float angle=t+side*(.095f*k*k+Mathf.Cos(a)*(.202f-.124f*k)+Mathf.Sin(a)*.014f);
                return P(angle,.271f+.859f*k,z);
            },(u,j)=>new Vector2(u,j*.18f),true,side==1);
        }
        m.Turn(Cast,52,(.745f,.305f),(1.174f,.326f),(1.205f,.315f));
        m.Turn(Barrel,52,(1.205f,.315f),(1.29f,.293f),(1.432f,.182f),(1.518f,.072f),(1.54f,.003f));
        m.Collar(Alloy,1.181f,.328f,.026f,.005f,52);
        m.Stud(new Vector3(0,0,1.532f),.027f,Vector3.forward,Lip);
    }
    internal static void CloseLanding(Transform body){
        // Excise both embedded underwing mounts on each private wing copy.
        // Restore the uninterrupted swept section between the adjacent ribs.
        foreach(var mf in body.GetComponentsInChildren<MeshFilter>(true)){
            var src=mf.sharedMesh;if(!src)continue;
            var n=src.name;
            bool slat=n.StartsWith("cargoJet1_slat1_")||n.StartsWith("cargoJet1_slat2_");
            if(!(slat||n.StartsWith("cargoJet1_wing1_")||n.StartsWith("cargoJet1_wing2_"))||n.Contains("colmesh"))continue;
            bool inner=n.StartsWith("cargoJet1_wing1_")||n.StartsWith("cargoJet1_slat1_");
            src=NativeMeshCopy.Read(src);
            int side=n.Contains("_L")?-1:1;
            var toBody=Matrix4x4.Translate(inner?new Vector3(side*12.96f,1.93f,-2.85f):new Vector3(side*20.28f,1.99f,-7.06f));
            var fromBody=toBody.inverse;
            float x0=inner?12.203f:17.655f,z0=inner?3.97f:.31f;
            var v=src.vertices;
            if(slat){
                // Continue the existing textured moving surface across the old
                // mount gap. Retain the end ribs and a narrow separation line.
                for(int i=0;i<v.Length;i++){
                    float x=side*toBody.MultiplyPoint3x4(v[i]).x;
                    float blend=Mathf.InverseLerp(inner?17.29f:25.76f,inner?12.71f:18.18f,x);
                    float shift=blend*(inner?.84f:.862f);
                    v[i]+=new Vector3(-side*shift,-shift*(inner?.005f:.002f),shift*(inner?.674f:.72f));
                }
                src.vertices=v;src.RecalculateBounds();mf.sharedMesh=src;
                continue;
            }
            var cut=new bool[v.Length];
            for(int i=0;i<v.Length;i++){
                var p=toBody.MultiplyPoint3x4(v[i]);float dx=side*p.x-x0;
                float q=p.z-z0+.666f*dx;
                if(Mathf.Abs(dx)>.36f)continue;
                cut[i]=q> -7.05f;
                if(q< -5.85f && q> -7.22f && p.y<(inner?1.41f:1.506f)){
                    p.y=inner?1.432f:1.539f;
                    v[i]=fromBody.MultiplyPoint3x4(p);
                }
            }
            int removed=0;
            src.vertices=v;
            for(int sub=0;sub<src.subMeshCount;sub++){
                var tri=src.GetTriangles(sub);var keep=new List<int>(tri.Length);
                for(int i=0;i<tri.Length;i+=3){
                    if(cut[tri[i]]&&cut[tri[i+1]]&&cut[tri[i+2]]){removed++;continue;}
                    keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);
                }
                src.SetTriangles(keep,sub,false);
            }
            if(removed<1000)throw new InvalidOperationException("Unexpected wing "+n+" "+removed);
            src.RecalculateBounds();mf.sharedMesh=src;
            var c=new AcMesh(true);
            // Bottom to nose to upper surface, measured in the swept frame.
            (float z,float a,float b)[] edge={
                (-7.16f,1.463f,1.553f),(-6.84f,1.418f,1.527f),(-6.14f,1.410f,1.518f),
                (-5.25f,1.405f,1.519f),(-4.41f,1.431f,1.529f),(-3.70f,1.478f,1.548f),
                (-3.16f,1.502f,1.564f),(-2.91f,1.562f,1.605f),(-2.812f,1.638f,1.668f),
                (-2.803f,1.682f,1.706f),(-2.827f,1.733f,1.753f),(-2.943f,1.827f,1.841f),
                (-3.138f,1.922f,1.938f),(-3.417f,2.012f,2.047f),(-3.76f,2.099f,2.130f),
                (-4.09f,2.146f,2.185f),(-4.5f,2.210f,2.245f),(-5.68f,2.272f,2.285f),
                (-6.23f,2.298f,2.257f),(-6.83f,2.275f,2.241f),(-7.16f,2.18f,2.137f)};
            c.Surface(Skin,8,edge.Length-1,(u,j)=>{
                float dx=(u-.5f)*.78f;
                var k=edge[j];float y=(inner?k.a:k.b)+dx*.018f;
                return fromBody.MultiplyPoint3x4(new Vector3(side*x0+dx,y,z0+k.z-.666f*side*dx));
            },(u,j)=>new Vector2(u*.41f,j*.137f),false);
            // Sample the adjacent airfoil UVs on the live paint, on either
            // side of the repair. Preserve upper/lower UV islands.
            var skin=c.Attach(mf.transform,"Continuous leading edge");
            var patch=skin.GetComponent<MeshFilter>().sharedMesh;
            var tex=src.uv;var tri0=src.GetTriangles(0);
            Vector2 SurfaceUV(float dx, float q, float y){
                float best=float.MaxValue;Vector2 result=default;
                void Cross(int a,int b){
                    var p=toBody.MultiplyPoint3x4(v[a]);var r=toBody.MultiplyPoint3x4(v[b]);
                    float u=side*p.x-x0,w=side*r.x-x0;
                    if((u>dx)==(w>dx))return;
                    float t=(dx-u)/(w-u);
                    var m=Vector3.Lerp(p,r,t);
                    float dq=m.z-z0+.666f*dx-q,dy=m.y-y;
                    float cost=dq*dq+dy*dy*3;
                    if(cost>=best)return;
                    result=Vector2.Lerp(tex[a],tex[b],t);best=cost;
                }
                for(int i=0;i<tri0.Length;i+=3){
                    Cross(tri0[i],tri0[i+1]);Cross(tri0[i+1],tri0[i+2]);Cross(tri0[i+2],tri0[i]);
                }
                return result;
            }
            var st=patch.uv;
            for(int j=0;j<edge.Length;j++){
                float y=inner?edge[j].a:edge[j].b;
                var l=SurfaceUV(-.51f,edge[j].z,y);var r=SurfaceUV(.51f,edge[j].z,y);
                if((r-l).sqrMagnitude>.0025f)l=r-new Vector2(.006f,.012f);
                for(int i=0;i<=8;i++)st[j*9+i]=Vector2.Lerp(l,r,.5f+side*(i/8f-.5f)*.765f);
            }
            patch.uv=st;patch.RecalculateTangents();
            skin.sharedMaterial=mf.GetComponent<MeshRenderer>().sharedMaterial;
        }
    }
}
}
