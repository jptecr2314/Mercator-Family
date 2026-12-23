using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace JP.MercatorVtol
{
    // Circumferential UVs. A duplicated seam is welded for normals only.
    internal sealed class AcMesh
    {
        internal const int Skin=0,Alloy=1,Barrel=2,Lip=3,Black=4,Cowl=5,Blade=6,Plate=7,
            Ochre=8,Cast=9,Titanium=10,Inlet=11,Fabric=12,Airframe=13;
        internal const float Tau=Mathf.PI*2;
        static Material[] materials;
        static Texture2D Paint(string tag)
        {
            using var stream=typeof(AcMesh).Assembly.GetManifestResourceStream("AC75."+tag);
            if(stream==null)throw new InvalidOperationException("AC-75 missing "+tag);
            using var bytes=new MemoryStream();
            stream.CopyTo(bytes);
            var t=new Texture2D(2,2,TextureFormat.RGB24,true,false){name="AC-75 "+tag,anisoLevel=4,filterMode=FilterMode.Trilinear};
            if(!ImageConversion.LoadImage(t,bytes.ToArray(),true))throw new InvalidDataException(tag);
            if(tag=="Blade"||tag=="Mantlet")t.wrapModeV=TextureWrapMode.Clamp;
            return t;
        }
        internal static Material[] Coats()
        {
            if(materials!=null && materials[0])return materials;
            var basecoat=Paint("Strut");
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader)throw new InvalidOperationException("URP Lit unavailable");
            Material M(string name,byte r,byte g,byte b,float metal,float gloss,Texture2D tint=null)
            {
                var m=new Material(shader){name="AC-75 "+name,enableInstancing=true};
                m.SetTexture("_BaseMap",tint?tint:basecoat);
                m.SetColor("_BaseColor",new Color32(r,g,b,255));
                m.SetFloat("_Smoothness",gloss);
                m.SetFloat("_Metallic",metal);
                return m;
            }
            return materials=new[]{
                M("satin paint",148,152,156,.19f,.35f),M("brushed aluminum",155,162,165,.63f,.47f),
                M("blued tube",66,73,81,.69f,.43f),M("polished rim",193,194,190,.71f,.57f),
                M("bore",16,19,22,.08f,.21f),M("engine panels",130,134,138,.18f,.36f,Paint("Cowl")),
                M("carbon composite",245,245,245,.21f,.33f,Paint("Blade")),M("service covers",130,134,138,.19f,.35f,Paint("Mantlet")),
                M("safety",238,161,53,.12f,.31f),M("cast steel",91,98,106,.52f,.34f),
                M("tempered sleeve",122,116,108,.65f,.47f),M("gaskets",35,41,46,.1f,.25f),M("coated canvas",80,78,74,.03f,.205f)};
        }
        readonly List<Vector3> verts=new();
        readonly List<Vector2> uv=new();
        readonly List<(int a,int b)> seams=new();
        readonly SortedDictionary<int,List<int>> tris=new();
        internal readonly bool detail;
        readonly bool boom;
        internal AcMesh(bool detail=true,bool boom=false){this.detail=detail;this.boom=boom;}
        static Material BoomCoat(int slot,Material fallback){
            string key=slot switch {
                Plate or Cowl=>"BoomPaint",Barrel or Cast=>"BoomStock",
                Alloy=>"BoomPiston",Ochre=>"BoomMark",Titanium=>"Steel",
                Inlet=>"Seal",Skin=>"BoomIvory",Lip=>"BoomRed",Blade=>"BoomCharcoal",_=>null
            };
            return key==null?fallback:Receiver.BuddyFinish.Get(key);
        }
        int Add(Vector3 p,float u,float v)
        {
            verts.Add(p);uv.Add(new Vector2(u,v));return verts.Count-1;
        }
        List<int> Faces(int m)
        {
            if(!tris.TryGetValue(m,out var f))tris[m]=f=new List<int>();
            return f;
        }
        static void Patch(List<int> f,int a,int b,int c,int d)
        {
            f.Add(a);f.Add(b);f.Add(c);f.Add(a);f.Add(c);f.Add(d);
        }
        internal void Quad(int m,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            float x=(a-b).magnitude*1.4f,y=(b-c).magnitude*1.4f;
            Patch(Faces(m),Add(a,.12f,.2f),Add(b,.12f+x,.2f),Add(c,.12f+x,.2f+y),Add(d,.12f,.2f+y));
        }
        internal void Surface(int m,int cols,int rows,Func<float,int,Vector3> at,Func<float,int,Vector2> map,bool closed=true,bool flip=false)
        {
            int start=verts.Count;
            for(int j=0;j<=rows;j++){
                int s=verts.Count;
                for(int i=0;i<=cols;i++){
                    float u=(float)i/cols;
                    var p=at(u,j);
                    var t=map(u,j);
                    Add(p,t.x,t.y);
                }
                if(closed)seams.Add((s,s+cols));
            }
            var f=Faces(m);
            for(int j=0;j<rows;j++)for(int i=0;i<cols;i++)
            {
                int k=start+j*(cols+1)+i,l=k+cols+1;
                if(flip)Patch(f,k,l,l+1,k+1);
                else Patch(f,k,k+1,l+1,l);
            }
        }
        internal static Vector3 P(float a,float r,float z)=>new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),z);
        internal void Tube(int m,float z,float r,float end,float rim,int count=32,Vector3 origin=default,Vector3 axis=default)
        {
            var rotation=axis==default?Quaternion.identity:Quaternion.FromToRotation(Vector3.forward,axis);
            float width=Mathf.Max(.08f,Mathf.Max(r,rim)*Tau*1.2f);
            float height=Mathf.Max(.015f,(Mathf.Abs(r-rim)+Mathf.Abs(z-end))*1.2f);
            Surface(m,detail?count:Math.Min(16,count),1,
                (u,i)=>origin+rotation*P(u*Tau,i==0?r:rim,i==0?z:end),
                (u,i)=>boom?new Vector2(u,i*Mathf.Max(1,Mathf.Round(height/width))):new Vector2(u*width,z*1.21f+.12f+height*i));
        }
        internal void Turn(int m,int steps,params (float z,float r)[] p)
        {
            // Map wear to the ends of the actual turned surface, including
            // bevels. A flat face must occupy UV space even at constant Z.
            float[] arc=null;
            if(boom){
                arc=new float[p.Length];
                for(int j=1;j<p.Length;j++)arc[j]=arc[j-1]+new Vector2(p[j].z-p[j-1].z,p[j].r-p[j-1].r).magnitude;
            }
            Surface(m,detail?steps:Math.Min(steps,20),p.Length-1,
               (u,i)=>P(u*Tau,p[i].r,p[i].z),
               (u,i)=>boom?new Vector2(u,arc[i]/Mathf.Max(.001f,arc[p.Length-1])):new Vector2(u*Mathf.Max(.16f,p[0].r*Tau),p[i].z+p[i].r*.32f));
        }
        internal void Collar(int mat,float z,float radius,float len,float fillet=.01f,int steps=36)
        {
            var e=Mathf.Min(len*.38f,fillet);
            Tube(mat,z,radius-fillet,z+e,radius,steps);
            Tube(mat,z+e,radius,z+len-e,radius,steps);
            Tube(mat,z+len-e,radius,z+len,radius-fillet,steps);
        }
        internal void Stud(Vector3 pos,float r,Vector3 axis=default,int mat=Alloy)
        {
            if(!detail)return;
            Tube(Inlet,-r*.12f,r*1.18f,0,r*1.18f,10,pos,axis);
            Tube(Inlet,0,r*1.18f,0,.0002f,10,pos,axis);
            Tube(mat,0,r,r*.45f,r*.84f,6,pos,axis);
            Tube(mat,r*.45f,r*.84f,r*.45f,.0002f,6,pos,axis);
        }
        internal void Bolts(float z,float circle,float radius,int n)
        {
            for(int i=0;i<n;i++)Stud(P(Tau*(i+.5f)/n,circle,z),radius);
        }
        // Closed, chamfered rectangular section along the local Z axis.
        internal void Block(int m,Vector3 at,Vector3 size,float cut=.02f,Quaternion rot=default)
        {
            float x=size.x*.5f,y=size.y*.5f,z=size.z*.5f,c=Mathf.Min(cut,Mathf.Min(x,y)*.8f);
            Vector2[] p={new(-x+c,-y),new(x-c,-y),new(x,-y+c),new(x,y-c),new(x-c,y),new(-x+c,y),new(-x,y-c),new(-x,-y+c)};
            if(rot==default)rot=Quaternion.identity;
            Vector3 V(int i,int j)=>at+rot*new Vector3(p[i].x,p[i].y,z*j);
            for(int i=0;i<8;i++){int k=(i+1)%8;Quad(m,V(i,-1),V(k,-1),V(k,1),V(i,1));}
            foreach(int j in new[]{1,-1}){
                Vector3 Q(int i)=>V(j==1?i:7-i,j);
                Quad(m,Q(0),Q(1),Q(4),Q(5)); Quad(m,Q(1),Q(2),Q(3),Q(4));Quad(m,Q(5),Q(6),Q(7),Q(0));
            }
        }
        internal MeshRenderer Attach(Transform parent,string name,Vector3 at=default,PortFit skin=null)
        {
            var obj=new GameObject(name){layer=parent.gameObject.layer};
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition=at;
            var mesh=new Mesh{name=name};
            if(verts.Count>65000)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(verts);
            int paintIndex=-1;
            if(tris.TryGetValue(Airframe,out var painted))
            {
                foreach(int v in painted)uv[v]=skin.Project(verts[v]+at);
            }
            mesh.SetUVs(0,uv);mesh.subMeshCount=tris.Count;
            var mats=new Material[tris.Count];int k=0;
            var catalog=Coats();
            foreach(var pair in tris)
            {
                if(pair.Key==Airframe){paintIndex=k;mats[k]=skin.Paint;}
                else mats[k]=boom?BoomCoat(pair.Key,catalog[pair.Key]):catalog[pair.Key];
                mesh.SetTriangles(pair.Value,k++,false);
            }
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            var normals=mesh.normals;
            foreach(var s in seams)normals[s.a]=normals[s.b]=(normals[s.a]+normals[s.b]).normalized;
            mesh.normals=normals;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            if(boom||paintIndex>=0)mesh.RecalculateTangents();
            var r=obj.AddComponent<MeshRenderer>();r.sharedMaterials=mats;
            if(paintIndex>=0)
            {
                var paint=obj.AddComponent<PortFinish>();
                paint.source=skin.PaintSlot;
                paint.target=paintIndex;
                paint.surface=r;
            }
            return r;
        }
    }
}
