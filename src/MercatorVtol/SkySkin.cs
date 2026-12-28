using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Project a continuous patch across the forward roof triangles. The
    // aircraft's actual shader, normal, wear, gloss and livery remain together.
    public sealed class SkySkin : MonoBehaviour
    {
        internal static Mesh Template;
        static Mesh mapped;
        static Vector2 sampleCentre,sampleSpan;
        static readonly Dictionary<Texture,Texture2D> paints=new();
        static Texture2D normal,metal;
        static Color32[] weather;
        static bool disabled;
        static readonly int liveryID=Shader.PropertyToID("_Livery");
        MeshRenderer donor,body;
        Material last;
        MaterialPropertyBlock block;
        float next;
        Texture active;

        internal static MeshRenderer Source(Aircraft aircraft)
        {
            return aircraft.GetComponentsInChildren<MeshRenderer>(true)
                .FirstOrDefault(r=>r.name=="roof_F" && r.sharedMaterial && r.sharedMaterial.HasProperty("_Livery"));
        }

        internal static void Map(Vector3[] p,int[] ids,Vector2[] uv)
        {
            if(mapped || uv.Length!=p.Length)return;
            // Roof vertices are in (height, lateral, longitudinal) metres.
            bool Sample(float x,float z,out Vector2 hit){
                float high=2;hit=default;
                for(int j=0;j<ids.Length;j+=3){
                    int a=ids[j],b=ids[j+1],c=ids[j+2];
                    var v=p[a];var e=p[b]-v;var f=p[c]-v;
                    float det=e.y*f.z-e.z*f.y;
                    if(Mathf.Abs(det)<.000001f)continue;
                    float u=((x-v.y)*f.z-(z-v.z)*f.y)/det;
                    float w=((z-v.z)*e.y-(x-v.y)*e.z)/det;
                    if(u<-.00001f||w<-.00001f||w+u>1.00001f)continue;
                    float h=v.x+u*e.x+w*f.x;
                    if(h<=high||h>=4)continue;
                    high=h;hit=uv[a]+u*(uv[b]-uv[a])+w*(uv[c]-uv[a]);
                }
                return high>2;
            }
            // Reject islands that would drag an unrelated panel over a bevel.
            foreach(float z in new[]{12.55f,11.38f,10.2f,13.75f,9.15f})
            foreach(float x in new[]{1.1f,-1.1f,0f}){
                if(!Sample(x,z,out var centre)||!Sample(x+.66f,z,out var across)||
                    !Sample(x,z+.92f,out var along))continue;
                across=(across-centre)/.66f;along=(along-centre)/.92f;
                if(Mathf.Min(across.magnitude,along.magnitude)<.006f ||
                   Mathf.Abs(Vector2.Dot(across.normalized,along.normalized))>.25f)continue;
                bool ok=true;
                for(int i=-2;i<=2&&ok;i++)for(int j=-2;j<=2;j++){
                    float a=i*.33f,b=j*.46f;
                    if(!Sample(x+a,z+b,out var hit) ||
                      (hit-centre-a*across-b*along).magnitude>.002f){ok=false;break;}
                }
                if(!ok)continue;
                var mesh=Instantiate(Template);
                mesh.name="Sky Sentry • Mercator skin";
                var v=mesh.vertices;var n=mesh.normals;var map=mesh.uv;
                foreach(int k in mesh.GetTriangles(0)){
                    var q=v[k];var normal=n[k];
                    float x0,y0;
                    if(Mathf.Abs(normal.x)>.68f && Mathf.Abs(q.x)<.26f){
                        x0=550+424*q.z;y0=827+420*q.y;
                    }else if(Mathf.Abs(normal.x)>.68f){
                        x0=748+Mathf.Sign(normal.x)*285*q.z;
                        y0=(normal.x>0?112:327)-303*q.y;
                    }else if(Mathf.Abs(normal.z)>.68f){
                        x0=745+365*q.x;y0=544-370*q.y;
                    }else if(normal.y<0){
                        x0=241+285*q.x;y0=790+226*q.z;
                    }else{
                        x0=242+330*q.x;y0=318-330*q.z;
                    }
                    map[k]=new Vector2(x0/1024,1-y0/1024);
                }
                sampleCentre=centre;
                sampleSpan=Vector2.one*(.84f*Mathf.Min(across.magnitude,along.magnitude));
                mesh.uv=map;mesh.RecalculateTangents();
                mapped=mesh;
                return;
            }
            Debug.LogWarning("[Mercator] No continuous roof paint at the Sky Sentry station");
        }

        // Read a small, continuous region of the installed aircraft paint once
        // per livery. Preserve the donor maps and share the finished overlays.
        static Color32[] SamplePaint(Texture source,bool linear)
        {
            const int w=96;
            var buffer=RenderTexture.GetTemporary(w,w,0,RenderTextureFormat.ARGB32,
                    linear?RenderTextureReadWrite.Linear:RenderTextureReadWrite.sRGB);
            var old=RenderTexture.active;bool srgb=GL.sRGBWrite;
            var patch=new Texture2D(w,w,TextureFormat.RGBA32,false,linear);
            try{
                GL.sRGBWrite=!linear&&QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(source,buffer,sampleSpan,sampleCentre-sampleSpan*.5f);
                RenderTexture.active=buffer;
                patch.ReadPixels(new Rect(0,0,w,w),0,0,false);
                return patch.GetPixels32();
            }finally{
                RenderTexture.active=old;GL.sRGBWrite=srgb;
                RenderTexture.ReleaseTemporary(buffer);Destroy(patch);
            }
        }
        static Texture2D Finish(Color32[] pixels,string label,bool linear)
        {
            var map=new Texture2D(1024,1024,TextureFormat.RGBA32,true,linear){
                name="Sky Sentry "+label,filterMode=FilterMode.Trilinear,
                anisoLevel=8,wrapMode=TextureWrapMode.Clamp
            };
            map.SetPixels32(pixels);map.Apply(true,true);
            return map;
        }
        static byte Byte(int v)=>(byte)(v<0?0:v>255?255:v);
        static Texture2D Transfer(Texture source,bool steel=false)
        {
            if(!steel && paints.TryGetValue(source,out var old)&&old)return old;
            if(weather==null){
                var asset=SkyFinish.Map("SkyWeather.png",true,true);
                weather=asset.GetPixels32();Destroy(asset);
            }
            var region=SamplePaint(source,steel);
            var result=new Color32[weather.Length];
            if(!normal){
                for(int i=0;i<weather.Length;i++){
                    var w=weather[i];result[i]=new Color32(w.g,w.b,255,255);
                }
                normal=Finish(result,"panel relief",true);
            }
            for(int y=0,i=0;y<1024;y++){
                int v=(y*191/1024);if(v>=96)v=191-v;
                for(int x=0;x<1024;x++,i++){
                    int u=x*191/1024;if(u>=96)u=191-u;
                    var c=region[v*96+u];var mask=weather[i];
                    if(steel){
                        c.a=Byte(c.a+mask.a-125);
                        c.r=Byte(c.r+Mathf.Max(0,mask.a-140));
                    }else{
                        int gain=mask.r;
                        c.r=Byte((c.r*gain+64)>>7);
                        c.g=Byte((c.g*gain+64)>>7);
                        c.b=Byte((c.b*gain+64)>>7);
                    }
                    result[i]=c;
                }
            }
            if(steel)return Finish(result,"sheen",true);
            return paints[source]=Finish(result,source.name,false);
        }

        void OnEnable(){
            var seat=GetComponentInParent<SkySeat>(true);
            if(!seat || !seat.donor || !mapped || disabled || SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
            donor=seat.donor;body=GetComponent<MeshRenderer>();
            next=0;Refresh();
        }
        void LateUpdate(){
            if(donor && Time.time>=next && !disabled)Refresh();
        }
        void Refresh(){
            next=Time.time+.5f;
            var m=donor.sharedMaterial;
            if(!m||!body)return;
            block??=new MaterialPropertyBlock();
            donor.GetPropertyBlock(block,0);
            if(block.isEmpty)donor.GetPropertyBlock(block);
            var livery=block.GetTexture(liveryID)??m.GetTexture(liveryID);
            if(m==last && active==livery)return;
            Texture SourceMap(string key)=>block.GetTexture(key)??m.GetTexture(key);
            var basis=SourceMap("_Basecolor");
            livery??=basis;
            if(!basis || !livery || !SourceMap("_Metallic"))return;
            try{
                if(m!=last || active!=livery){
                    var neutral=Transfer(basis);
                    var live=Transfer(livery);
                    if(!metal)metal=Transfer(SourceMap("_Metallic"),true);
                    block.SetTexture("_Basecolor",neutral);
                    block.SetTexture("_Livery",live);
                    block.SetTexture("_Metallic",metal);
                    block.SetTexture("_Normal",normal);
                    block.SetTexture("_AO",Texture2D.whiteTexture);
                    block.SetTexture("_BasecolorDmg",neutral);
                    block.SetTexture("_NormalDmg",normal);
                    GetComponent<MeshFilter>().sharedMesh=mapped;
                    var a=body.sharedMaterials;
                    a[0]=m;body.sharedMaterials=a;
                    body.SetPropertyBlock(block,0);
                    last=m;active=livery;
                }
            }catch(System.Exception e){
                disabled=true;
                Debug.LogWarning("[Mercator] Sky Sentry paint unavailable "+e.Message);
            }
        }
    }
}
