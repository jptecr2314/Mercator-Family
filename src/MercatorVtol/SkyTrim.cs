using System.Collections.Generic;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Small parts share a single mesh under the traverse, independent of pitch.
    internal static class SkyTrim
    {
        internal static void Detail(Transform root)
        {
            var obj=new GameObject("Service covers and cooling vanes"){layer=root.gameObject.layer};
            obj.transform.SetParent(root,false);
            var points=new List<Vector3>();
            var uv=new List<Vector2>();
            var tris=new List<int>();
            Vector3 up=Vector3.up;
            const int edge=1,steel=2,paint=3;
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int finish,Vector3 face)
            {
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),face)<0)(b,d)=(d,b);
                int j=points.Count;
                points.Add(a);points.Add(b);points.Add(c);points.Add(d);
                float u=(24+finish*92)/1024f;
                uv.Add(new Vector2(u,.977f));uv.Add(new Vector2(u+.055f,.977f));
                uv.Add(new Vector2(u+.055f,.933f));uv.Add(new Vector2(u,.933f));
                tris.Add(j);tris.Add(j+1);tris.Add(j+2);tris.Add(j);tris.Add(j+2);tris.Add(j+3);
            }
            void Line(Vector3 a,Vector3 b,Vector3 n,float width,int finish)
            {
                var s=Vector3.Cross(n,b-a).normalized*(width*.5f);
                Quad(a-s,b-s,b+s,a+s,finish,n);
            }
            void Fastener(Vector3 p,Vector3 n,Vector3 axis)
            {
                Vector3 l=axis*.007f,r=Vector3.Cross(n,axis)*.007f;
                var c=p+n*.001f;
                Quad(c-l-r,c+l-r,c+l+r,c-l+r,edge,n);
                c+=n*.0008f;
                Quad(c-l*.76f,c+r*.76f,c+l*.76f,c-r*.76f,steel,n);
            }
            // Head-on the cooler shows individual slats. At a shallow angle the
            // trailing lip masks the aperture instead of a baked black rectangle.
            Vector3 Deck(float x,float z,float y=.257f)=>new Vector3(x,y,z);
            for(int i=0;i<14;i++){
                float z=-.644f+i*.0455f;
                var a=Deck(-.431f,z,.256f);var b=Deck(-.126f,z,.256f);
                var rise=new Vector3(0,.012f,.034f);
                Quad(a,b,b+rise,a+rise,steel,up);
                Line(a+rise,b+rise,up,.004f,paint);
                Quad(a+rise,b+rise,b+rise-up*.011f,a+rise-up*.011f,edge,Vector3.forward);
            }
            foreach(float x in new[]{-.445f,-.112f}){
                Line(Deck(x,-.682f),Deck(x,.022f),up,.021f,paint);
                foreach(float z in new[]{-.666f,-.331f,.005f})Fastener(Deck(x,z),up,Vector3.forward);
            }
            foreach(float z in new[]{-.669f,.008f})
                Line(Deck(-.435f,z),Deck(-.123f,z),up,.026f,paint);
            var mesh=new Mesh{name="Sky Sentry fittings"};
            mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=SkyFinish.Paint();
        }
    }
}
