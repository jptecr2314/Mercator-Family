using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace JP.MercatorVtol.Receiver
{
    internal sealed class BuddyPortWell
    {
        // The cheek selection volume is an authored attachment constraint.
        // Derive its boundary from the installed triangles. Merge UV seams
        // and count distinct neighbours so reversed windings do not double it.
        const int EdgeCount=13;
        static bool Outline(Vector3[] vertices,List<int> patch,Vector3[] ordered)
        {
            var points=new List<Vector3>();
            var sides=new Dictionary<(int,int),int>();
            int Point(int vertex)
            {
                var p=vertices[vertex];
                for(int i=0;i<points.Count;i++)
                    if((p-points[i]).sqrMagnitude<1e-8f)return i;
                points.Add(p);
                return points.Count-1;
            }
            void Side(int a,int b,int other)
            {
                var key=a<b?(a,b):(b,a);
                if(!sides.TryGetValue(key,out int prior))sides.Add(key,other);
                else if(prior!=other)sides[key]=-1;
            }
            for(int i=0;i<patch.Count;i+=3){
                int a=Point(patch[i]),b=Point(patch[i+1]),c=Point(patch[i+2]);
                if(a==b||a==c||b==c)return false;
                Side(a,b,c); Side(b,c,a); Side(c,a,b);
            }
            var links=new Dictionary<int,List<int>>();
            void Link(int a,int b)
            {
                if(!links.TryGetValue(a,out var list))links[a]=list=new List<int>(2);
                list.Add(b);
            }
            foreach(var e in sides){
                if(e.Value<0)continue;
                var (a,b)=e.Key;
                Link(a,b);Link(b,a);
            }
            if(links.Count!=ordered.Length)return false;
            float top=float.NegativeInfinity;
            foreach(var entry in links){
                if(entry.Value.Count!=2)return false;
                top=Mathf.Max(top,points[entry.Key].y);
            }
            // Start at the aft end of the upper hinge and follow it forward.
            int start=-1;
            foreach(var id in links.Keys)
                if(top-points[id].y<.01f && (start<0||points[id].z<points[start].z))start=id;
            if(start<0)return false;
            ordered[0]=points[start];
            var adjacent=links[start];
            int prev=start, next=points[adjacent[0]].z>points[adjacent[1]].z?adjacent[0]:adjacent[1];
            for(int i=1;i<ordered.Length;i++){
                if(next==start)return false;
                ordered[i]=points[next];
                int here=next;
                next=links[here][0]==prev?links[here][1]:links[here][0];
                prev=here;
            }
            return next==start && top-ordered[3].y<.01f && ordered[3].z-ordered[0].z>.35f;
        }
        readonly List<MeshFilter> filters=new List<MeshFilter>();
        readonly List<Mesh> original=new List<Mesh>(),cut=new List<Mesh>();
        GameObject liner,door;
        Mesh tub,skin,frame;
        Vector3 axis,pivot;
        public Vector3 Origin {get;private set;}
        static bool Inside(Vector3 v)=>v.x>.399f && v.x<.75f && v.y>-.19f && v.y<.159f &&
            v.z>5.52f && v.z<6.18f && !(v.z>6.1f && v.y<-.12f) &&
            Mathf.Abs(v.x-.565f+.60f*v.y+.28f*(v.z-5.85f))<.04f;

        static Mesh Read(Mesh source){
            if(source.isReadable)return Object.Instantiate(source);

            return JpT.NuclearOption.Mercator.Assets.NativeMeshCopy.Read(source);
        }
        bool Cut(MeshFilter f,bool primary,Vector3[] edge){
            if(!f || !f.sharedMesh)return false;
            var copy=Read(f.sharedMesh);
            if(!copy)return false;
            var v=copy.vertices;
            var t=copy.GetTriangles(0);
            var keep=new List<int>(t.Length);
            var patch=new List<int>(69);
            for(int i=0;i<t.Length;i+=3){
                var set=Inside(v[t[i]]-Origin)&&Inside(v[t[i+1]]-Origin)&&Inside(v[t[i+2]]-Origin)?patch:keep;
                set.Add(t[i]);set.Add(t[i+1]);set.Add(t[i+2]);
            }
            // The single-seater skin includes a second winding.
            if(patch.Count!=69 && patch.Count!=138){
                Debug.LogWarning("[Buddy] Unexpected right cheek: "+f.name+" faces "+patch.Count/3+" origin "+Origin);
                Object.Destroy(copy);return false;
            }
            var boundary=primary?edge:new Vector3[EdgeCount];
            if(!Outline(v,patch,boundary)){Object.Destroy(copy);return false;}
            if(!primary)for(int k=0;k<edge.Length;k++){
                if((edge[k]-boundary[k]).sqrMagnitude>=.000003f){Object.Destroy(copy);return false;}
            }
            if(primary){
                var uv=copy.uv;var normals=copy.normals;var tangents=copy.tangents;var colors=copy.colors32;
                skin=new Mesh{name="Starboard probe door",vertices=patch.ConvertAll(j=>v[j]).ToArray()};
                if(uv.Length==v.Length)skin.uv=patch.ConvertAll(j=>uv[j]).ToArray();
                if(normals.Length==v.Length)skin.normals=patch.ConvertAll(j=>normals[j]).ToArray();
                if(tangents.Length==v.Length)skin.tangents=patch.ConvertAll(j=>tangents[j]).ToArray();
                if(colors.Length==v.Length)skin.colors32=patch.ConvertAll(j=>colors[j]).ToArray();
                for(int k=0;k<patch.Count;k++)patch[k]=k;
                skin.SetTriangles(patch,0,true);
            }
            copy.SetTriangles(keep,0,false);
            copy.name=f.sharedMesh.name+" | starboard aperture";
            filters.Add(f);original.Add(f.sharedMesh);cut.Add(copy);
            return true;
        }
        static GameObject Part(Transform parent,Mesh mesh,Material[] mats){
            var piece=new GameObject(mesh.name);
            piece.layer=parent.gameObject.layer;
            piece.transform.SetParent(parent,false);
            piece.AddComponent<MeshFilter>().sharedMesh=mesh;
            piece.AddComponent<MeshRenderer>().sharedMaterials=mats;
            return piece;
        }
        internal static BuddyPortWell Build(Transform cockpit,bool tandem){
            var well=new BuddyPortWell{Origin=new Vector3(0,-.051269f,(tandem?1.60f:0)-4.633428f)};
            var edge=new Vector3[EdgeCount];
            var main=cockpit.GetComponent<MeshFilter>();
            if(!well.Cut(main,true,edge)){well.Release();return null;}
            if(tandem)foreach(var f in cockpit.GetComponentsInChildren<MeshFilter>(true)){
                if(f.name=="FS-20E mesh /liftFan/cockpit LOD1" || f.name=="FS-20E mesh /liftFan/cockpit LOD2")
                    well.Cut(f,false,edge);
            }
            well.pivot=edge[0];well.axis=(edge[3]-edge[0]).normalized;
            well.tub=well.MakeTub(edge,false);
            well.frame=well.MakeTub(edge,true);
            well.liner=Part(cockpit,well.tub,BuddyFinish.Walls);
            well.door=Part(cockpit,well.skin,new[]{main.GetComponent<MeshRenderer>().sharedMaterial});
            Part(well.door.transform,well.frame,BuddyFinish.Cover);
            BuddyVisual.Hinges(well.door.transform,well.pivot,well.axis);
            well.liner.SetActive(false);well.door.SetActive(false);
            return well;
        }
        Mesh MakeTub(Vector3[] edge,bool cover){
            var verts=new List<Vector3>();
            var tex=new List<Vector2>();
            var center=Origin+new Vector3(.575f,-.015f,5.815f);
            static Vector2 Atlas(float x,float y)=>new Vector2(x/2048f,1-y/2048f);
            Vector2 Flat(Vector3 p){
                var d=p-center;
                // Inboard face uses the triangular structural sheet. Under it
                // the fixed tray uses a section of the native plumbing run.
                return cover?Atlas(372+d.z*1040,950-d.y*1180):Atlas(610+d.z*1490,1688-d.y*1260);
            }
            var tris=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            void Face(int id,Vector3 a,Vector3 b,Vector3 c,Vector3 toward,Vector2 ua,Vector2 ub,Vector2 uc){
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),toward)<0){var tmp=b;b=c;c=tmp;var swap=ub;ub=uc;uc=swap;}
                int n=verts.Count;verts.Add(a);verts.Add(b);verts.Add(c);tex.Add(ua);tex.Add(ub);tex.Add(uc);
                tris[id].Add(n);tris[id].Add(n+1);tris[id].Add(n+2);
            }
            var bottom=new Vector3[edge.Length];
            for(int i=0;i<edge.Length;i++){
                var d=edge[i]-center;
                // The structural frame crosses the very front of the port.
                // Taper the liner into that frame instead of exposing the nose.
                float depth=Mathf.Lerp(.157f,.066f,Mathf.SmoothStep(0,1,(d.z-.18f)/.15f));
                float z=d.z*.88f, y=d.y*.83f;
                bottom[i]=cover?Vector3.Lerp(edge[i],center,.044f)-new Vector3(.014f,.008f,.004f):
                    center+new Vector3(-depth-.27f*z-.60f*y,y,z);
            }
            var length=new float[edge.Length+1];
            for(int k=0;k<edge.Length;k++)length[k+1]=length[k]+Vector3.Distance(edge[k],edge[(k+1)%edge.Length]);
            void Strip(Vector3[] a,Vector3[] b,int mat){
                float y0=mat==1&&!cover?11:434;
                float y1=mat==1&&!cover?114:474;
                for(int i=0;i<a.Length;i++){
                    int j=(i+1)%a.Length;
                    var inward=center-(a[i]+a[j])*.5f;
                    if(cover)inward=a==edge?-inward:new Vector3(-1,-.60f,-.28f);
                    float l=48+1940*length[i]/length[edge.Length],r=48+1940*length[i+1]/length[edge.Length];
                    Face(mat,a[i],a[j],b[j],inward,Atlas(l,y0),Atlas(r,y0),Atlas(r,y1));
                    Face(mat,a[i],b[j],b[i],inward,Atlas(l,y0),Atlas(r,y1),Atlas(l,y1));
                }
            }
            // Pressed inner frame and a recessed central web on the hatch.
            if(cover){
                var rimA=new Vector3[edge.Length];var rimB=new Vector3[edge.Length];
                var mid=center-new Vector3(.033f,.012f,.003f);
                for(int k=0;k<edge.Length;k++){
                    rimA[k]=Vector3.Lerp(bottom[k],mid,.13f);
                    rimB[k]=Vector3.Lerp(bottom[k],mid,.21f)+new Vector3(.008f,.003f,0);
                }
                Strip(edge,bottom,0);Strip(bottom,rimA,1);Strip(rimA,rimB,0);
                bottom=rimB;
            }
            var last=edge;
            foreach(float step in cover?new float[0]:new[]{.07f,.105f,.81f,.86f,1f}){
                var next=new Vector3[edge.Length];
                for(int i=0;i<edge.Length;i++)next[i]=Vector3.Lerp(edge[i],bottom[i],step);
                Strip(last,next,step<.1f?0:step<.11f?3:step<.82f?1:step<.9f?0:1);
                last=next;
            }
            // Share normals across the tapered bed but keep the folded edge sharp.
            var hub=center+Vector3.left*(cover?.024f:.157f);
            int fan=verts.Count;
            verts.Add(hub);tex.Add(Flat(hub));
            foreach(var p in bottom){verts.Add(p);tex.Add(Flat(p));}
            for(int i=0;i<bottom.Length;i++){
                int j=(i+1)%bottom.Length;
                bool flip=(Vector3.Cross(bottom[i]-hub,bottom[j]-hub).x<0)!=cover;
                tris[2].Add(fan);
                tris[2].Add(fan+1+(flip?j:i));
                tris[2].Add(fan+1+(flip?i:j));
            }
            var mesh=new Mesh{name=cover?"Door liner":"Buddy recessed port",vertices=verts.ToArray(),uv=tex.ToArray(),subMeshCount=4};
            for(int i=0;i<4;i++)mesh.SetTriangles(tris[i],i,false);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
        internal void Pose(float open){
            if(!liner || !door)return;
            bool on=open>0;
            if(liner.activeSelf!=on){
                for(int i=0;i<filters.Count;i++){
                    var f=filters[i];
                    if(f && f.sharedMesh==(on?original[i]:cut[i]))f.sharedMesh=on?cut[i]:original[i];
                }
                if(on)door.GetComponent<MeshRenderer>().sharedMaterial=filters[0].GetComponent<MeshRenderer>().sharedMaterial;
                liner.SetActive(on);door.SetActive(on);
            }
            if(!on)return;
            var q=Quaternion.AngleAxis(open*96f,axis);
            door.transform.localPosition=pivot-q*pivot;
            door.transform.localRotation=q;
        }
        internal void Release(){
            Pose(0);
            foreach(var mesh in cut)Object.Destroy(mesh);
            if(tub)Object.Destroy(tub);
            if(skin)Object.Destroy(skin);
            if(frame)Object.Destroy(frame);
            if(door)Object.Destroy(door);
            if(liner)Object.Destroy(liner);
        }
    }
}
