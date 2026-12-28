using System.IO;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Atlas coordinates are in texels from the upper left of tools/sky_finish.py.
    // All stations share the maps. Local axes follow each moving assembly.
    internal static class SkyFinish
    {
        static Material paint;
        internal static Texture2D Map(string file,bool linear,bool readable=false)
        {
            using var s=typeof(SkyFinish).Assembly.GetManifestResourceStream(file);
            using var bytes=new MemoryStream();
            s.CopyTo(bytes);
            var t=new Texture2D(2,2,TextureFormat.RGBA32,true,linear){
                name=file,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=8
            };
            if(!ImageConversion.LoadImage(t,bytes.ToArray(),!readable))throw new InvalidDataException(file);
            return t;
        }

        internal static Material Paint()
        {
            if(paint)return paint;
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){
                name="Sky Sentry • maritime grey",enableInstancing=true
            };
            m.SetTexture("_BaseMap",Map("SkyPaint.png",false));
            m.SetTexture("_BumpMap",Map("SkyNormal.png",true));
            var mask=Map("SkyMask.png",true);
            m.SetTexture("_MetallicGlossMap",mask);m.SetTexture("_OcclusionMap",mask);
            m.SetFloat("_BumpScale",.74f);m.SetFloat("_Metallic",1);m.SetFloat("_Smoothness",1);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");m.EnableKeyword("_OCCLUSIONMAP");m.EnableKeyword("_NORMALMAP");
            return paint=m;
        }

        static Vector2 At(float x,float y)=>new Vector2(x/1024f,1-y/1024f);
        static Vector2 Ring(Vector3 p,float radius)
        {
            float k=radius/Mathf.Max(.001f,Mathf.Sqrt(p.x*p.x+p.z*p.z));
            return At(669+k*p.x,867-k*p.z);
        }
        internal static void Flange(Mesh mesh)
        {
            var v=mesh.vertices;var uv=new Vector2[v.Length];
            for(int i=0;i<v.Length;i++){
                var p=v[i];
                float r=Mathf.Sqrt(p.x*p.x+p.z*p.z);
                uv[i]=Ring(p,98+Mathf.Clamp(250*(r-.488f)-95*(p.y-.009f),0,32));
            }
            mesh.uv=uv;mesh.RecalculateTangents();
        }
        internal static Vector2 Texel(string part,int group,Vector3 p,Vector3 n)
        {
            if(part=="Sky Sentry"){
                if((group==9 && p.y>0) || (group==0 && p.y>.27f)){
                    if(n.z>.35f || group==0)
                        return At(720+520*(p.x-.2615f),153-520*(.6f*(p.y-.31f)-.8f*p.z));
                    if(Mathf.Abs(n.x)>.7f)return At(717+442*(p.z+.11f),220-245*(p.y-.32f));
                    return At(715+480*(p.x-.2615f),267-400*p.z);
                }
                if(group==9)return Ring(p,54+130*(p.y+.365f)+38*(Mathf.Sqrt(p.x*p.x+p.z*p.z)-.42f));
                if(group==4)return At(289+425*p.x,403+425*p.z);
                if(Mathf.Abs(n.x)>.68f){
                    if(Mathf.Abs(p.x)<.26f)return At(631+190*p.z,203+125*p.y);
                    return At(407+(n.x>0?455:-455)*p.z,587-460*p.y);
                }
                if(Mathf.Abs(n.z)>.68f)return At(255+370*p.x,868-370*p.y);
                if(n.y<0)return At(255+300*p.x,868-105*p.z);
                return At(289+425*p.x,403+Mathf.Min(48,425*p.z));
            }
            if(part=="Bearing")return Ring(p,80+180*p.y+45*(Mathf.Sqrt(p.x*p.x+p.z*p.z)-.46f));
            if(part=="Mantlet")return At(917+422*p.x,117+400*p.z-52*p.y);
            if(group==4)return At(568+p.x*75,91+p.y*75);
            return At(916+550*p.x+44*p.y,252+485*p.z+14*p.y);
        }
    }
}
