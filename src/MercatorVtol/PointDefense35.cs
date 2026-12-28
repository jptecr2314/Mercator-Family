using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using static JP.MercatorVtol.Gunship;

namespace JP.MercatorVtol
{
    internal static partial class PointDefense
    {
        // Courier 35 mm cradle profile, narrowed at the root to clear the
        // original Sky Sentry elevation socket. Only the inner tube recoils.
        const float HeavyMuzzle=1.66f;
        static void Fit35(Gun gun,Gun native,Transform pitch,Transform slide,Transform muzzle)
        {
            gun.info.effectiveness.antiMissile=.65f;
            gun.info.boresight=false;
            Set(gun,"proximityTimer",true);
            Set(gun,"spinTransform",null);
            Set(gun,"spinRate",0f);
            Set(gun,"recoilTransform",slide);
            Set(gun,"recoilTravel",.10f);
            Set(gun,"recoilRate",30f);
            Set(gun,"recoilReturnRate",10f);
            Set(gun,"velocityInherit",null);
            Set(gun,"reloadTime",2f);
            Battery.Copy(native,gun,"recoilImpulse");
            slide.name="35 mm slide";
            var flash=(ParticleSystem[])AccessTools.Field(typeof(Gun),"muzzleParticles").GetValue(native);
            if(flash!=null && flash.Length!=0){
                var copies=new Dictionary<Transform,Transform>();
                var sources=flash.Where(f=>f).Select(f=>f.transform).Distinct().ToArray();
                foreach(var src in sources.Where(s=>!sources.Any(o=>s!=o&&s.IsChildOf(o)))){
                    var clone=Object.Instantiate(src.gameObject,muzzle,false).transform;
                    clone.name=src.name;
                    copies.Add(src,clone);
                }
                ParticleSystem Resolve(Transform t){
                    var src=copies.Keys.First(k=>t==k||t.IsChildOf(k));
                    var node=copies[src];
                    var path=new Stack<int>();
                    for(;t!=src;t=t.parent)path.Push(t.GetSiblingIndex());
                    while(path.Count>0)node=node.GetChild(path.Pop());
                    return node.GetComponent<ParticleSystem>();
                }
                Set(gun,"muzzleParticles",sources.Select(Resolve).ToArray());
            }
            var shroud=new AcMesh();
            var section=new[]{new Vector2(-.55f,-1),new Vector2(.55f,-1),Vector2.right,
                new Vector2(.55f,1),new Vector2(-.55f,1),Vector2.left};
            var profile=new (float z,float x,float y)[]{
                (.19f,.135f,.102f),(.29f,.135f,.102f),(.303f,.141f,.108f),
                (.34f,.141f,.108f),(.354f,.134f,.102f),(1.37f,.068f,.052f),
                (1.405f,.068f,.052f),(1.42f,.065f,.050f),(1.42f,.042f,.038f),
                (1.30f,.042f,.038f)
            };
            for(int side=0;side<6;side++){
                var a=section[side];var b=section[(side+1)%6];
                shroud.Surface(AcMesh.Plate,1,profile.Length-1,(u,j)=>{
                    var xy=Vector2.Lerp(a,b,u);var r=profile[j];
                    return new Vector3(r.x*xy.x,r.y*xy.y,r.z);
                },(u,j)=>new Vector2((32+(side+u)*74)/1024f,
                    1-(496+350*(profile[j].z-.19f)+(j>=8?7:0))/1024f),false);
            }
            var cover=shroud.Attach(pitch,"35 mm jacket");
            cover.sharedMaterial=SkyFinish.Paint();
            cover.GetComponent<MeshFilter>().sharedMesh.RecalculateTangents();
            var tube=new AcMesh();
            tube.Turn(AcMesh.Barrel,32,(1.30f,.032f),(1.548f,.032f),(1.56f,.0464f),
                (1.634f,.0464f),(1.64f,.044f),(1.646f,.044f),(1.65f,.0464f),
                (HeavyMuzzle,.045f),(HeavyMuzzle,.0175f),(1.32f,.0175f),(1.32f,.001f));
            var barrel=tube.Attach(slide,"35 mm barrel");
            var mesh=barrel.GetComponent<MeshFilter>().sharedMesh;
            var points=mesh.vertices;var uv=mesh.uv;
            for(int i=0;i<points.Length;i++){
                var q=points[i];
                uv[i]=q.x*q.x+q.y*q.y<.00034f
                    ?new Vector2((568+450*q.x)/1024f,1-(91+450*q.y)/1024f)
                    :new Vector2((916+1200*q.x+105*q.y)/1024f,1-(780+496*(q.z-1.30f)+30*q.y)/1024f);
            }
            mesh.uv=uv;mesh.RecalculateTangents();
            barrel.sharedMaterial=SkyFinish.Paint();
        }
    }
}
