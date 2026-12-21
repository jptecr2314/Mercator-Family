using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    // Visuals only. Never parent a second Gun, Turret, collider or UnitPart to a mount.
    internal sealed class GunHardware
    {
        internal readonly List<Renderer> Visible=new List<Renderer>();
        internal Vector3 Exit;
        static Vector3 Uniform(float size)=>Vector3.one*size;

        void Place(Transform parent,Mesh mesh,Material[] mats,Vector3 at,Vector3 scale,bool moving,float height=0)
        {
            var obj=new GameObject(moving?"AC75 barrel assembly":"AC75 cradle"){layer=parent.gameObject.layer};
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition=at;
            obj.transform.localScale=scale;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=mats;
            Visible.Add(renderer);
            if(moving)Exit=at+Vector3.Scale(scale,new Vector3(0,height,mesh.bounds.max.z))+Vector3.forward*.005f;
        }
        void Stock(Transform donor,string key,Transform parent,Vector3 at,Vector3 scale,bool moving=true,float height=0)
        {
            var source=donor.GetComponentsInChildren<MeshFilter>(true).First(f=>f.sharedMesh && f.sharedMesh.name==key);
            Place(parent,source.sharedMesh,source.GetComponent<MeshRenderer>().sharedMaterials,at,scale,moving,height);
        }

        internal static GunHardware Fit(Transform g,Transform slide,int mm,bool rail,PortFit fit)
        {
            var kit=new GunHardware();
            var z=Vector3.forward;
            switch(mm)
            {
                case 20:
                    kit.Stock(g,"COIN_turret_20mm_barrel",g,z*.255f,Uniform(.65f),false);
                    kit.Stock(g,"COIN_turret_20mm_barrel_spin",slide,z*.557f,Uniform(1),true,.047f);
                    break;
                case 25:
                    kit.Stock(g,"gunpod_25mmFlex_barrel",slide,z*.21f,Uniform(1));
                    break;
                case 30:
                    kit.Stock(Battery.Native("Gun30mm_Rotary_Turret").transform,"attackhelo1_gun",slide,z*.196f,Uniform(1.12f),true,.043f);
                    break;
                case 35:
                    kit.Madgms(slide,fit);
                    break;
                case 57:
                case 76:
                    kit.Stock(g,"QuadVTOL1_cannon_barrel",g,z*.054f,new Vector3(.53f,.53f,.77f),false);
                    kit.Stock(g,"QuadVTOL1_cannon_barrel_recoil",slide,Vector3.zero,
                        mm==57?new Vector3(.75f,.75f,1.25f):Vector3.one);
                    break;
                case 155 when rail:
                    // The naval carriage has its bore 0.51 m above the elevation axis.
                    kit.Stock(Battery.Native("Railgun1").transform,"destroyer1_railgun_barrel",slide,
                        new Vector3(0,-.51f*.354f,0),new Vector3(.404f,.354f,.510f),true,.51f);
                    kit.Steel();
                    break;
                case 120:
                case 155:
                    var field=Battery.Native("Gun155mm_Guided").transform;
                    var size=mm==120?.43f:.52f;
                    kit.Stock(field,"HLT_MArt_cradle",g,Vector3.zero,Uniform(size),false);
                    kit.Steel();
                    kit.Stock(field,"HLT_MArt_barrel",slide,Vector3.zero,Uniform(size));
                    kit.Steel();
                    break;
                default:throw new InvalidOperationException("Unknown AC-75 mount "+mm);
            }
            return kit;
        }

        void Steel()
        {
            var renderer=Visible.Last();
            renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>Coats()[Barrel]).ToArray();
        }
        // Only the seven authored elevation parts from AFV8 MADGMS, in pitch space.
        // Neither the vehicle's native hull nor its turret traverse is embedded.
        void Madgms(Transform slide,PortFit fit)
        {
            using var stream=typeof(GunHardware).Assembly.GetManifestResourceStream("AC75.Madgms35");
            using var reader=new StreamReader(stream);
            var parts=JArray.Parse(reader.ReadToEnd());
            var positions=new List<Vector3>();
            var normals=new List<Vector3>();
            var uv=new List<Vector2>();
            var materials=new List<Material>();
            var groups=new List<int[]>();
            var catalog=AcMesh.Coats();
            int casing=-1;
            foreach(var p in parts)
            {
                var vertices=p["vertices"].ToObject<float[]>();
                var directions=p["normals"].ToObject<float[]>();
                var coords=p["uv"].ToObject<float[]>();
                int offset=positions.Count;
                groups.Add(p["triangles"].ToObject<int[]>().Select(v=>v+offset).ToArray());
                int mat=(string)p["material"] switch{
                    "steel"=>AcMesh.Barrel,"dark"=>AcMesh.Black,"liner"=>AcMesh.Inlet,_=>AcMesh.Cast};
                bool shell=(string)p["material"]=="native" && (string)p["name"]!=null && ((string)p["name"]).StartsWith("Ber",StringComparison.Ordinal);
                if(shell)casing=materials.Count;
                materials.Add(shell?fit.Paint:catalog[mat]);
                for(int i=0,j=0;i<vertices.Length;i+=3,j+=2)
                {
                    positions.Add(new Vector3(vertices[i],vertices[i+1],vertices[i+2]));
                    normals.Add(new Vector3(directions[i],directions[i+1],directions[i+2]));
                    uv.Add(shell?fit.Project(positions[positions.Count-1]+Vector3.forward*.32f):new Vector2(coords[j],coords[j+1]));
                }
            }
            var mesh=new Mesh{name="MADGMS JFD-28 35 mm"};
            mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            mesh.subMeshCount=groups.Count;
            for(int i=0;i<groups.Count;i++)mesh.SetTriangles(groups[i],i,false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Place(slide,mesh,materials.ToArray(),Vector3.forward*.32f,Vector3.one,true);
            if(casing>=0){
                var item=Visible.Last().gameObject.AddComponent<PortFinish>();
                item.surface=Visible.Last();item.source=fit.PaintSlot;item.target=casing;
            }
        }
    }
}
