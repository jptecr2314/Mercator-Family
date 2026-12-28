using System.Collections.Generic;
using UnityEngine;
using JpT.NuclearOption.Mercator.Assets;

namespace JP.MercatorVtol
{
    // Keep the stock door between windows, including its original UVs, vertex
    // colours and livery. Only replace the MeshFilter on the tanker clone.
    internal static class DirectorInlay
    {
        const float Step=1.055f, Half=.342f, End=.482f;
        struct Point{
            public Vector3 p,normal;
            public Vector4 tangent;
            public Vector2 uv;
            public Color colour;
            public static Point Split(Point a,Point b,float t)=>new Point{
                p=Vector3.Lerp(a.p,b.p,t),normal=Vector3.Lerp(a.normal,b.normal,t).normalized,
                tangent=Vector4.Lerp(a.tangent,b.tangent,t),uv=Vector2.Lerp(a.uv,b.uv,t),
                colour=Color.Lerp(a.colour,b.colour,t)
            };
        }
        static List<Point> HalfPlane(List<Point> ring,int axis,float limit,bool positive){
            var result=new List<Point>(ring.Count+1);
            if(ring.Count==0)return result;
            Point a=ring[ring.Count-1];
            foreach(var b in ring){
                float da=a.p[axis]-limit,db=b.p[axis]-limit;
                if((da<0&&db>0)||(db<0&&da>0))result.Add(Point.Split(a,b,da/(da-db)));
                if(positive?db>=0:db<=0)result.Add(b);
                a=b;
            }
            return result;
        }
        static Mesh Cut(Mesh stock,Vector3 centre,out float skin){
            var mesh=NativeMeshCopy.Read(stock);
            var p=mesh.vertices;var normals=mesh.normals;var tangents=mesh.tangents;var tc=mesh.uv;var colour=mesh.colors;
            var pts=new List<Vector3>(p);var ns=new List<Vector3>(normals);var ts=new List<Vector4>(tangents);
            var uvs=new List<Vector2>(tc);var cols=new List<Color>(colour);
            bool colors=cols.Count==p.Length;
            Point Get(int i)=>new Point{p=p[i]-centre,normal=normals[i],tangent=tangents[i],uv=tc[i],colour=colors?colour[i]:Color.white};
            int count=mesh.subMeshCount;
            var all=new List<int>[count];
            float skinY=0;int samples=0;
            for(int m=0;m<count;m++){
                var dst=all[m]=new List<int>();
                void Keep(List<Point> ring){
                    if(ring.Count<3)return;
                    int start=pts.Count;
                    foreach(var a in ring){
                        pts.Add(a.p+centre);ns.Add(a.normal);ts.Add(a.tangent);uvs.Add(a.uv);
                        if(colors)cols.Add(a.colour);
                    }
                    for(int k=2;k<ring.Count;k++){dst.Add(start);dst.Add(start+k-1);dst.Add(start+k);}
                }
                var t=mesh.GetTriangles(m);
                for(int j=0;j<t.Length;j+=3){
                    var a=Get(t[j]);var b=Get(t[j+1]);var c=Get(t[j+2]);
                    var lo=Vector3.Min(a.p,Vector3.Min(b.p,c.p));var hi=Vector3.Max(a.p,Vector3.Max(b.p,c.p));
                    if(lo.x>=Half||hi.x<=-Half||lo.z>=3*Step+End||hi.z<=-3*Step-End||
                       hi.y>.018f||lo.y<-.018f||Vector3.Cross(b.p-a.p,c.p-a.p).y>=0){
                        dst.Add(t[j]);dst.Add(t[j+1]);dst.Add(t[j+2]);continue;
                    }
                    skinY+=a.p.y+b.p.y+c.p.y;samples+=3;
                    var tri=new List<Point>{a,b,c};
                    Keep(HalfPlane(tri,0,-Half,false));Keep(HalfPlane(tri,0,Half,true));
                    var strip=HalfPlane(HalfPlane(tri,0,-Half,true),0,Half,false);
                    // The narrow strips of original skin are the ribs between lenses.
                    for(int slot=-3;slot<=3&&strip.Count>0;slot++){
                        Keep(HalfPlane(strip,2,slot*Step-End,false));
                        strip=HalfPlane(strip,2,slot*Step+End,true);
                    }
                    Keep(strip);
                }
            }
            if(samples==0){Object.Destroy(mesh);skin=0;return null;}
            skin=skinY/samples;
            mesh.Clear();mesh.name=stock.name+" KC apertures";
            mesh.SetVertices(pts);mesh.SetNormals(ns);mesh.SetTangents(ts);mesh.SetUVs(0,uvs);
            if(colors)mesh.SetColors(cols);
            mesh.subMeshCount=count;
            for(int i=0;i<count;i++)mesh.SetTriangles(all[i],i,false);
            mesh.RecalculateBounds();return mesh;
        }
        internal static Renderer Install(Transform plane,Transform door,int side,Material paint,Material rim,Material legend){
            var centre=door.InverseTransformPoint(plane.TransformPoint(new Vector3(side==0?-.91f:.91f,-2.8355f,7.14f)));
            var filter=door.GetComponent<MeshFilter>();
            var cut=Cut(filter.sharedMesh,centre,out float skin);
            if(cut)filter.sharedMesh=cut;
            // Front lip flush with the skin. Sloped reveal, seal, then the optical face.
            centre.y+=cut?skin:-.031f;
            var pts=new List<Vector3>();var uv=new List<Vector2>();var glass=new List<int>();var border=new List<int>();var letters=new List<int>();var tris=border;
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
                int start=pts.Count;
                foreach(var v in new[]{a,b,c,d}){
                    pts.Add(v);uv.Add(new Vector2(.5f+v.x/(2*Half),.5f-v.z/(Step*8/1.13f)));
                }
                tris.Add(start);tris.Add(start+1);tris.Add(start+2);
                tris.Add(start);tris.Add(start+2);tris.Add(start+3);
            }
            for(int i=-3;i<=3;i++){
                Vector3 V(int k,float inset,float depth){
                    float x=(k==0||k==3?-1:1)*(Half-inset);
                    float z=i*Step+(k<2?-1:1)*(End-inset);
                    return new Vector3(x,depth,z);
                }
                void Rim(float a,float h,float b,float l){
                    for(int k=0;k<4;k++){
                        int j=(k+1)%4;
                        Quad(V(k,a,h),V(j,a,h),V(j,b,l),V(k,b,l));
                    }
                }
                tris=border;
                Rim(-.006f,-.002f,.012f,-.004f);
                Rim(.012f,-.004f,.033f,.014f);
                Rim(.033f,.014f,.048f,.014f);
                Rim(.048f,.014f,.06f,.01f);
                tris=Mathf.Abs(i)==3?letters:glass;
                Quad(V(0,.06f,.01f),V(1,.06f,.01f),V(2,.06f,.01f),V(3,.06f,.01f));
            }
            var mesh=new Mesh{name="KC recessed optics"};
            mesh.SetVertices(pts);mesh.SetUVs(0,uv);mesh.subMeshCount=3;
            mesh.SetTriangles(glass,0);mesh.SetTriangles(border,1);mesh.SetTriangles(letters,2);
            mesh.RecalculateNormals();mesh.RecalculateTangents();
            var t=new GameObject(side==0?"D U":"F A"){layer=door.gameObject.layer}.transform;
            t.SetParent(door,false);t.localPosition=centre;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sharedMaterials=new[]{paint,rim,legend};return r;
        }
    }
}
