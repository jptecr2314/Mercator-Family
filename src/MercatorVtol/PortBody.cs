using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JP.MercatorVtol
{
    // One mesh pair per station, shared across AC-75s. The donor, its collider,
    // the other variants and any wreck mesh swapped in by the game stay intact.
    public sealed class PortBody : MonoBehaviour
    {
        public Mesh solid, open;
        public MeshFilter panel;
        public Aircraft plane;
        public int slot;

        internal static void Install(Aircraft aircraft,PortFit fit,Transform point,int index)
        {
            var f=fit.Part.GetComponent<MeshFilter>();
            var cut=Cut(fit.Skin,point.worldToLocalMatrix*f.transform.localToWorldMatrix,fit.Seat,f.sharedMesh.name);
            var state=fit.Part.gameObject.AddComponent<PortBody>();
            state.plane=aircraft;
            state.panel=f;
            state.slot=index;
            state.solid=f.sharedMesh;
            state.open=cut;
        }

        void LateUpdate()
        {
            if(!plane || !panel || plane.weaponManager==null)return;
            var sets=plane.weaponManager.hardpointSets;
            if(sets==null || slot>=sets.Length || sets[slot].hardpoints.Count==0)return;
            var current=panel.sharedMesh;
            if(current!=solid && current!=open)return;
            var want=sets[slot].hardpoints[0].GetSpawnedPrefab()?open:solid;
            if(current!=want)panel.sharedMesh=want;
        }

        // Split only triangles around the port. For each oriented edge of the
        // convex opening keep the exterior polygon, pass its interior on, and
        // discard only the common interior. Preserve mirroring, UVs and shading.
        static Mesh Cut(Mesh src,Matrix4x4 toGun,Vector3[] outline,string name)
        {
            var xyz=new List<Vector3>(src.vertices);
            var local=xyz.ConvertAll(toGun.MultiplyPoint3x4);
            var normals=new List<Vector3>(src.normals);
            var tangents=new List<Vector4>(src.tangents);
            var colors=new List<Color32>(src.colors32);
            var uv=new List<Vector4>[8];
            for(int i=0;i<8;i++)src.GetUVs(i,uv[i]=new List<Vector4>());
            int Cross(int a,int b,float t)
            {
                if(t<=0)return a;
                if(t>=1)return b;
                int id=xyz.Count;
                xyz.Add(Vector3.Lerp(xyz[a],xyz[b],t));
                local.Add(Vector3.Lerp(local[a],local[b],t));
                if(normals.Count>0)normals.Add(Vector3.Lerp(normals[a],normals[b],t).normalized);
                if(tangents.Count>0)tangents.Add(Vector4.Lerp(tangents[a],tangents[b],t));
                if(colors.Count>0)colors.Add(Color32.Lerp(colors[a],colors[b],t));
                foreach(var channel in uv)if(channel.Count>0)channel.Add(Vector4.Lerp(channel[a],channel[b],t));
                return id;
            }
            var bounds=new Bounds(outline[0],Vector3.zero);
            foreach(var p in outline)bounds.Encapsulate(p);
            bounds.Expand(new Vector3(.001f,.001f,.68f));
            var faces=new List<int>[src.subMeshCount];
            int removed=0;
            var poly=new List<int>(32);
            var inside=new List<int>(32);
            var outside=new List<int>(32);
            for(int s=0;s<faces.Length;s++)
            {
                var indices=src.GetTriangles(s);
                var output=faces[s]=new List<int>(indices.Length+512);
                for(int k=0;k<indices.Length;k+=3)
                {
                    int a=indices[k],b=indices[k+1],c=indices[k+2];
                    var box=new Bounds(local[a],Vector3.zero);
                    box.Encapsulate(local[b]);box.Encapsulate(local[c]);
                    if(!bounds.Intersects(box))
                    {
                        output.Add(a);output.Add(b);output.Add(c);
                        continue;
                    }
                    poly.Clear();poly.Add(a);poly.Add(b);poly.Add(c);
                    for(int i=0;i<outline.Length && poly.Count>=3;i++)
                    {
                        var p=outline[i];
                        var d=outline[(i+1)%outline.Length]-p;
                        float Side(int j)=>d.x*(local[j].y-p.y)-d.y*(local[j].x-p.x);
                        inside.Clear();outside.Clear();
                        int prev=poly[poly.Count-1];
                        float before=Side(prev);
                        foreach(int j in poly)
                        {
                            float after=Side(j);
                            if((before<0)!=(after<0)){
                                int id=Cross(prev,j,before/(before-after));
                                inside.Add(id);outside.Add(id);
                            }
                            (after<0?outside:inside).Add(j);
                            before=after;prev=j;
                        }
                        for(int j=2;j<outside.Count;j++)
                        {
                            int x=outside[0],y=outside[j-1],z=outside[j];
                            if(x==y||y==z||z==x)continue;
                            output.Add(x);output.Add(y);output.Add(z);
                        }
                        (inside,poly)=(poly,inside);
                    }
                    if(poly.Count>=3)removed++;
                }
            }
            if(removed==0)throw new InvalidOperationException("No skin at "+name);
            var mesh=new Mesh{name=name+" AC75 open",indexFormat=xyz.Count>=65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(xyz);
            if(normals.Count>0)mesh.SetNormals(normals);
            if(tangents.Count>0)mesh.SetTangents(tangents);
            if(colors.Count>0)mesh.SetColors(colors);
            for(int i=0;i<8;i++)if(uv[i].Count>0)mesh.SetUVs(i,uv[i]);
            mesh.subMeshCount=faces.Length;
            for(int i=0;i<faces.Length;i++)mesh.SetTriangles(faces[i],i,false);
            mesh.bounds=src.bounds;
            return mesh;
        }
    }
}
