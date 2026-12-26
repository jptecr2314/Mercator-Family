using System;
using System.Linq;
using UnityEngine;
using JpT.NuclearOption.Mercator.Assets;

namespace JP.MercatorVtol
{
    public sealed partial class KCHose
    {
        [SerializeField] Renderer paintSource;
        [SerializeField] PortFinish[] painted;
        MaterialPropertyBlock colour;
        float refresh;
        // Use one continuous patch of the donor skin, not the whole atlas:
        // the latter would stretch windows, decals and seams along the spar.
        internal void MapPaint(Transform plane){
            var skins=plane.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r=>r.sharedMaterial&&r.sharedMaterial.HasProperty("_Livery")&&
                    r.TryGetComponent<MeshFilter>(out var f)&&f.sharedMesh)
                .OrderByDescending(r=>r.name.StartsWith("fuselage",StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(r=>r.name.StartsWith("wing",StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(r=>r.GetComponent<MeshFilter>().sharedMesh.bounds.size.sqrMagnitude);
            Vector2 a=default,b=default,c=default;
            foreach(var body in skins){
                var skin=body.GetComponent<MeshFilter>().sharedMesh;
                if(skin.vertexCount<30)continue;
                Mesh copy=null;
                try{
                    copy=NativeMeshCopy.Read(skin);
                    var uv=copy.uv;
                    if(uv.Length!=copy.vertexCount)continue;
                    var tri=copy.GetTriangles(0);
                    var v=copy.vertices;
                    float best=0;
                    for(int i=0;i<tri.Length;i+=3){
                        int j=tri[i],k=tri[i+1],l=tri[i+2];
                        var x=uv[k]-uv[j];var y=uv[l]-uv[j];
                        float area=Mathf.Abs(x.x*y.y-x.y*y.x);
                        if(area<.00001f||area>.04f)continue;
                        float score=area*Vector3.Cross(v[k]-v[j],v[l]-v[j]).magnitude;
                        if(score<=best)continue;
                        a=uv[j];b=uv[k];c=uv[l];best=score;
                    }
                    if(best>0){paintSource=body;break;}
                }finally{if(copy)Destroy(copy);}
            }
            if(!paintSource){Debug.LogWarning("[Mercator] Missing livery surface for boom");return;}
            var bindings=new System.Collections.Generic.List<PortFinish>();
            foreach(var panel in GetComponentsInChildren<MeshRenderer>(true)){
                var mesh=panel.GetComponent<MeshFilter>().sharedMesh;
                var mats=panel.sharedMaterials;
                var uv=mesh.uv;var v=mesh.vertices;var bounds=mesh.bounds;
                bool mapped=false;
                for(int n=0;n<mats.Length;n++){
                    if(mats[n]!=Receiver.BuddyFinish.Get("BoomPaint"))continue;
                    foreach(int ix in mesh.GetTriangles(n)){
                        var p=v[ix];
                        float u=Mathf.InverseLerp(bounds.min.x,bounds.max.x,p.x);
                        float t=Mathf.InverseLerp(bounds.min.z,bounds.max.z,p.z);
                        uv[ix]=a+(b-a)*(.06f+.40f*u)+(c-a)*(.06f+.40f*t);
                    }
                    var slot=panel.gameObject.AddComponent<PortFinish>();
                    slot.surface=panel;slot.target=n;
                    bindings.Add(slot);mapped=true;
                }
                if(mapped){mesh.uv=uv;mesh.RecalculateTangents();}
            }
            painted=bindings.ToArray();
        }
        void UpdatePaint(){
            if(!paintSource||painted==null||Time.time<refresh)return;
            refresh=Time.time+.5f;
            var skin=paintSource.sharedMaterial;
            if(!skin)return;
            colour??=new MaterialPropertyBlock();
            paintSource.GetPropertyBlock(colour,0);
            if(colour.isEmpty)paintSource.GetPropertyBlock(colour);
            foreach(var slot in painted)if(slot)slot.Apply(skin,colour.isEmpty?null:colour);
        }
    }
}
