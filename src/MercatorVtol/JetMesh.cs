using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JP.MercatorVtol
{
    // Original pack geometry built once on the inactive template. One mesh per moving group.
    internal sealed class JetMesh
    {
        internal const int Skin=0, Panel=1, Edge=2, Well=3, Steel=4, Stripe=5, Ceramic=6, Nickel=7, Hot=8;
        static Material[] palette;
        static Texture2D coat;
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> uv=new();


        // A tile spans 1.9 m. Darken lap joints and fade the rivet trails into the adjacent paint.
        static Texture2D Finish()
        {
            const int n=256;
            var map=new Texture2D(n,n,TextureFormat.RGBA32,true,false){
                name="C75V weathered alloy",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            var pixels=new Color32[n*n];
            var random=new System.Random(7575);
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float grain=(float)random.NextDouble()-.5f;
                float stain=Mathf.PerlinNoise(x*.045f,y*.003f)+Mathf.PerlinNoise(x*.011f,y*.013f);
                int d=Math.Min(Math.Min(x,n-1-x),Math.Min(y,n-1-y));
                float value=238+grain*10-12*stain-24*Mathf.Exp(-d*.195f);
                if(x==0 || y==0)value-=63;
                if(x==2 || y==2)value+=24;
                if((Math.Abs(x-7)<2 && Math.Abs(y%24-10)<2) ||
                    (Math.Abs(y-7)<2 && Math.Abs(x%24-10)<2)) value-=47;
                byte tone=(byte)Mathf.Clamp(value,0,255);
                pixels[y*n+x]=new Color32(tone,tone,tone,255);
            }
            map.SetPixels32(pixels);
            map.Apply(true,true);
            return map;
        }
        readonly List<int>[] faces={new(),new(),new(),new(),new(),new(),new(),new(),new()};

        static Material Paint(string name,Color32 color,float metal,float smooth)
        {
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            if(!lit)throw new InvalidOperationException("URP Lit unavailable");
            var m=new Material(lit){name="C75V "+name,enableInstancing=true};
            m.SetColor("_BaseColor",color);
            m.SetFloat("_Metallic",metal);
            m.SetFloat("_Smoothness",smooth);
            return m;
        }
        public Transform Attach(Transform parent,string label,Vector3 pos)
        {
            if(palette==null || !palette[0])palette=new[]{
                Paint("upper skin",new Color32(122,125,128,255),.18f,.29f),
                Paint("service panels",new Color32(100,104,110,255),.22f,.32f),
                Paint("machined lip",new Color32(134,137,139,255),.5f,.45f),
                Paint("duct liner",new Color32(26,29,33,255),.08f,.24f),
                Paint("turbine",new Color32(83,80,79,255),.52f,.38f),
                Paint("warning",new Color32(205,137,41,255),.1f,.32f),
                Paint("heat shield",new Color32(58,56,58,255),.57f,.28f),
                Paint("petal seam",new Color32(154,146,136,255),.65f,.39f),
                Paint("hot core",new Color32(40,33,31,255),.24f,.19f)};
            if(!coat)
            {
                Texture2D texture=coat=Finish();
                palette[Hot].EnableKeyword("_EMISSION");
                palette[Skin].SetTexture("_BaseMap",texture);
                palette[Panel].SetTexture("_BaseMap",texture);
            }
            var obj=new GameObject(label){layer=parent.gameObject.layer};
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition=pos;
            var mesh=new Mesh{name=label};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);
            var used=new List<Material>();
            for(int i=0;i<faces.Length;i++) if(faces[i].Count!=0) used.Add(palette[i]);
            mesh.subMeshCount=used.Count;
            int k=0;
            for(int i=0;i<faces.Length;i++) if(faces[i].Count!=0) mesh.SetTriangles(faces[i],k++);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=used.ToArray();
            renderer.shadowCastingMode=ShadowCastingMode.On;
            return obj.transform;
        }
        public void Quad(int mat,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int n=vertices.Count;
            var normal=Vector3.Cross(b-a,c-a).normalized;
            void Push(Vector3 pt)
            {

                vertices.Add(pt);
                if(Mathf.Abs(normal.y)>.65f)uv.Add(new Vector2(pt.x+.95f,pt.z+.95f)/1.90f);
                else if(Mathf.Abs(normal.x)>.66f)uv.Add(new Vector2(pt.y+.29f,pt.z+.95f)/1.90f);
                else uv.Add(new Vector2(pt.x+.95f,pt.y+.29f)/1.90f);
            }
            Push(a);Push(b);Push(c);Push(d);
            var f=faces[mat];
            f.Add(n);f.Add(n+1);f.Add(n+2);
            f.Add(n);f.Add(n+2);f.Add(n+3);
        }
        static Vector3 At(float angle,float r,float y,float z)
            => new Vector3(r*Mathf.Cos(angle),y,z+r*Mathf.Sin(angle));

        // Axis is +Y. Trace the external profile upward, then inward and down the bore.
        public void Ring(float z,float r,float y,float rr,float yy,int material,int repeat=0)
        {
            const int sides=32;
            for(int i=0;i<sides;i++)
            {
                float a=i*2*Mathf.PI/sides,b=(i+1)*2*Mathf.PI/sides;
                Quad(repeat>0 && i%repeat==1?Panel:material,At(a,r,y,z),At(a,rr,yy,z),At(b,rr,yy,z),At(b,r,y,z));
            }
        }
        public void Blades()
        {
            for(int i=0;i<22;i++)
            {
                float a=i*2*Mathf.PI/22;
                Quad(i%3==0?Steel:Edge,At(a,.28f,-.025f,0),At(a+.27f,.31f,.028f,0),
                    At(a+.60f,1.156f,.078f,0),At(a+.36f,1.16f,-.035f,0));
            }
            Ring(0,.36f,-.095f,.35f,.04f,Steel);
            Ring(0,.35f,.04f,.25f,.13f,Edge);
            Ring(0,.25f,.13f,.08f,.225f,Panel);
            Ring(0,.08f,.225f,0,.24f,Steel);
        }
        // Local +Y is the normal of the skin at the intake. The skirt sinks
        // under the surrounding skin, leaving the native root contour intact.
        public void Inlet()
        {
            Ring(0,.606f,-.038f,.591f,.026f,Skin);
            Ring(0,.591f,.026f,.552f,.064f,Skin);
            Ring(0,.552f,.064f,.526f,.081f,Panel);
            Ring(0,.526f,.081f,.513f,.095f,Edge);
            Ring(0,.513f,.095f,.492f,.093f,Edge);
            Ring(0,.492f,.093f,.462f,.069f,Steel);
            Ring(0,.462f,.069f,.457f,.023f,Well);
            Ring(0,.457f,.023f,0,.023f,Well);
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8;
                Quad(i==0 || i==8?Stripe:Steel,At(a,.562f,.060f,0),At(a+.032f,.562f,.060f,0),
                     At(a+.032f,.578f,.045f,0),At(a,.578f,.045f,0));
            }
        }

        // Follow the local skin at the rim, blend into a level socket underneath.
        public void Socket(Vector3 fit,int side)
        {
            Vector3 SkinPoint(float theta,float radius,float depth)
            {
                var v=At(theta,radius,depth,0);
                v.y+=fit.x*side*v.x+fit.y*v.z;
                return v;
            }
            for(int i=0;i<48;i++)
            {
                float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;
                Quad(Skin,SkinPoint(a,.452f,-.041f),SkinPoint(a,.472f,.037f),
                    SkinPoint(b,.472f,.037f),SkinPoint(b,.452f,-.041f));
                Quad(Panel,At(a,.417f,-.141f,0),SkinPoint(a,.452f,-.041f),
                    SkinPoint(b,.452f,-.041f),At(b,.417f,-.141f,0));
                Quad(i%4==1?Steel:Edge,At(a,.410f,-.155f,0),At(a,.417f,-.141f,0),
                    At(b,.417f,-.141f,0),At(b,.410f,-.155f,0));
            }
            Ring(0,.365f,-.155f,.410f,-.155f,Ceramic);
            Ring(0,.347f,-.088f,.365f,-.155f,Well);
        }

        // Ball joint and sixteen faceted overlapping petals. The throat,
        // heat shield and exhaust axis all articulate around the same point.
        public void Nozzle()
        {
            Ring(0,.353f,-.067f,.355f,.035f,Ceramic);
            Ring(0,.355f,.035f,.310f,.122f,Steel);
            Ring(0,.346f,-.095f,.353f,-.067f,Steel);
            Ring(0,.300f,-.224f,.346f,-.095f,Well);
            Ring(0,.260f,-.216f,.300f,-.224f,Ceramic);
            Ring(0,.231f,-.107f,.260f,-.216f,Well,2);
            Ring(0,.275f,-.027f,.231f,-.107f,Ceramic);
            Ring(0,.235f,-.025f,.275f,-.027f,Well);
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8,b=a+Mathf.PI/8;
                var p=At(a+.024f,.361f,-.068f,0);
                var q=At(b-.024f,.361f,-.068f,0);
                var r=At(b-.012f,.305f,-.238f,0);
                var t=At(a+.012f,.305f,-.238f,0);
                Quad(i%2==0?Steel:Ceramic,t,p,q,r);
                Quad(Nickel,At(a+.012f,.287f,-.238f,0),t,r,At(b-.012f,.287f,-.238f,0));
                Quad(Edge,At(a-.014f,.310f,-.217f,0),At(a-.02f,.36f,-.074f,0),
                     At(a+.02f,.36f,-.074f,0),At(a+.014f,.310f,-.217f,0));
                Quad(Well,At(a+.012f,.287f,-.238f,0),At(b-.012f,.287f,-.238f,0),
                    At(b,.273f,-.212f,0),At(a,.273f,-.212f,0));
            }
            Ring(0,.355f,-.074f,.364f,-.066f,Nickel);
            Ring(0,.364f,-.066f,.362f,-.046f,Steel);
            Ring(0,0,-.020f,.235f,-.025f,Well);
            Ring(0,.047f,-.087f,.123f,-.026f,Steel);
            Ring(0,0,-.087f,.047f,-.087f,Well);
            // Last submesh receives only this engine's heat through a property block.
            Ring(0,.134f,-.034f,.161f,-.034f,Hot);
            Ring(0,.191f,-.035f,.218f,-.035f,Hot);
            Ring(0,.228f,-.109f,.243f,-.117f,Hot);
        }

        // Twelve overlapping sectors withdraw under the lip. One private
        // aperture mesh is shared across the motors in a live bank.
        const int Segments=48;
        public void Iris()
        {
            for(int i=0;i<Segments;i++)
            {
                float a=i*2*Mathf.PI/Segments,b=(i+1)*2*Mathf.PI/Segments;
                Quad(i%4==0?Panel:Skin,At(a,.002f,.074f,0),At(b,.002f,.074f,0),
                    At(b+.34f,.474f,.074f,0),At(a+.34f,.474f,.074f,0));
            }
        }
        public static void Aperture(Mesh mesh,Vector3[] points,float open)
        {
            for(int i=0;i<Segments;i++)
            {
                float a=i*2*Mathf.PI/Segments,b=(i+1)*2*Mathf.PI/Segments;
                float r=.002f+.471f*open;
                points[4*i]=At(a+.34f*open,r,.074f,0);
                points[4*i+1]=At(b+.34f*open,r,.074f,0);
            }
            mesh.vertices=points;
        }
    }
}
