using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    internal static class Artillery
    {
        internal static void Housing(Transform root,Turret turret,Gun gun,int mm,PortFit fit,bool rail,bool nuclear)
        {
            // Retain the game's aiming, firing and recoil components, replacing the
            // helicopter belly, flex pod or VTOL cabin geometry with a side socket.
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))r.enabled=false;
            // The side cannon donor includes a cabin rack outside our fuselage.
            // A visibility refresh can re-enable the renderer. Unlink only the
            // cloned rack's mesh, keeping the donor asset and Gun state intact.
            var rack=root.Find("ammoRack");
            if(rack && rack.TryGetComponent<MeshFilter>(out var rackMesh))
                rackMesh.sharedMesh=null;
            var g=gun.transform;
            var yaw=turret.transform;
            if(g.parent!=yaw)throw new InvalidOperationException("Unknown gun hierarchy: "+mm);
            yaw.localPosition=g.localPosition=Vector3.zero;
            yaw.localRotation=g.localRotation=Quaternion.identity;
            Transform sliding=(Transform)AccessTools.Field(typeof(Gun),"recoilTransform").GetValue(gun);
            if(!sliding || sliding.parent!=g)throw new InvalidOperationException("Unknown recoil carriage: "+mm);
            sliding.localPosition=Vector3.zero;
            sliding.localScale=Vector3.one;
            bool rotary=mm==20||mm==30;
            if(rotary)
            {
                Gunship.Set(gun,"spinTransform",sliding);
                Gunship.Set(gun,"spinRate",mm==20?1520f:1080f);
            }
            // Firing socket and all muzzle effects move with a reciprocating tube.
            // A rotary fires from one fixed position on its bolt circle.
            var kit=GunHardware.Fit(g,sliding,mm,rail,fit);
            Vector3 exit=kit.Exit;
            float length=exit.z;
            var muzzle=((Transform[])AccessTools.Field(typeof(Gun),"muzzles").GetValue(gun)).Single();
            muzzle.SetParent(rotary?g:sliding,false);
            muzzle.localPosition=exit;
            foreach(Transform fx in muzzle)if(fx.name.StartsWith("muzzle"))fx.localPosition=Vector3.zero;
            foreach(string name in new[]{"sparks","muzzleFlash","muzzleSmoke"})
            {
                var p=sliding.Find(name)??g.Find(name);
                if(p){p.SetParent(muzzle,false);p.localPosition=Vector3.zero;}
            }
            var seat=fit.Seat;
            float radius=fit.Radius*1.19f;
            float bore=mm switch{20=>.187f,25=>.114f,30=>.158f,35=>.192f,57=>.232f,76=>.232f,120=>.221f,_=>.26f};
            float face=mm switch{20=>.345f,25=>.246f,30=>.294f,35=>.272f,57=>.283f,76=>.283f,120=>.308f,_=>.355f};
            var lod=root.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.035f,Build(true)),new LOD(.003f,Build(false))});
            lod.localReferencePoint=Vector3.forward*(length*.3f);lod.size=length+1;
            Renderer[] Build(bool detail)
            {
                var support=new AcMesh(detail);
                var joint=new AcMesh(detail);

                Foot(support,seat,radius);
                Receiver(joint,bore,face,mm,rail,nuclear);

                string tag=detail?"":" LOD";
                return new Renderer[]{
                    support.Attach(root,"AC75 port saddle"+tag,skin:fit),
                    Boot(root,g,radius,bore,face,detail),
                    joint.Attach(g,"AC75 ball mount"+tag,skin:fit)}.Concat(kit.Visible).ToArray();
            }
        }
        // The panel stays on the aircraft, the receiver moves in two axes,
        // and a flexible weather boot closes the space between the two.
        static Vector3 Rim(float u,float r)
        {
            float a=u*Tau;
            return new Vector3(r*Mathf.Cos(a),r*1.06f*Mathf.Sin(a)-r*.185f,
                .252f+.019f*Mathf.Sin(a));
        }
        static void Foot(AcMesh m,Vector3[] seat,float r)
        {
            float Angle(int i){
                var p=seat[i];
                return Mathf.Atan2((p.y+.185f*r)/1.06f,p.x)/Tau;
            }
            Vector3 Point(int j,int row){
                var edge=seat[j];
                var v=seat[(j+1)%48]-seat[(j+47)%48];
                var n=new Vector3(v.y,-v.x,0).normalized;
                var u=Angle(j);
                var d=P(u*Tau,1,0);
                var lip=Rim(u,r);
                var f=Vector3.forward;
                switch(row){
                    case 0:return edge+n*.017f-f*.010f;
                    case 1:return edge+n*.009f+f*.004f;
                    case 2:return edge-n*.006f+f*.004f;
                    case 3:return Vector3.Lerp(edge,lip,.68f)+f*.003f;
                    case 4:return lip+d*.029f-f*.011f;
                    case 5:return lip+d*.021f+f*.006f;
                    case 6:return lip+d*.018f+f*.011f;
                    case 7:return lip-d*.015f+f*.011f;
                    case 8:return lip-d*.018f+f*.005f;
                    default:return lip-d*.021f-f*.027f;
                }
            }
            void Band(int mat,int a,int b)=>m.Surface(mat,48,b-a,
                (u,i)=>Point(Mathf.RoundToInt(u*48)%48,i+a),(u,i)=>new Vector2(u*3,(i+a)*.064f));
            Band(Inlet,0,1);Band(Airframe,1,5);Band(Cast,5,8);Band(Inlet,8,9);
            if(m.detail)for(int i=0;i<36;i++){
                float u=i/36f;
                m.Stud(Rim(u,r)+Vector3.forward*.012f,.008f,Vector3.forward,Alloy);
            }
        }

        static Renderer Boot(Transform parent,Transform aim,float r,float bore,float z,bool detail)
        {
            int steps=detail?96:48,rows=detail?14:7,n=(steps+1)*(rows+1);
            var xyz=new Vector3[n];var uv=new Vector2[n];var weights=new BoneWeight[n];
            var triangles=new int[steps*rows*6];
            for(int j=0;j<=rows;j++)for(int i=0;i<=steps;i++){
                int k=j*(steps+1)+i;
                float t=(float)j/rows,u=(float)i/steps,a=Tau*u;
                float bend=Mathf.Sin(t*Mathf.PI);
                float ripple=.50f*Mathf.Sin(a*7+2.8f*t)+.31f*Mathf.Cos(a*12-3*t)+.19f*Mathf.Sin(a*19+t*4);
                float fold=r*(.059f+.152f*ripple)*bend;
                var edge=Rim(u,r)-P(a,.009f,.001f);
                var inner=P(a,bore-.005f,z-.016f);
                xyz[k]=Vector3.Lerp(edge,inner,t)+Vector3.forward*fold+P(a,fold*.18f,0);
                uv[k]=new Vector2(u*3,t*.59f);
                float w=Mathf.SmoothStep(0,1,t);
                weights[k]=new BoneWeight{boneIndex0=0,boneIndex1=1,weight0=1-w,weight1=w};
                if(i==steps || j==rows)continue;
                int b=(j*steps+i)*6;
                triangles[b]=k;triangles[b+1]=k+1;triangles[b+2]=k+steps+2;
                triangles[b+3]=k;triangles[b+4]=k+steps+2;triangles[b+5]=k+steps+1;
            }
            var mesh=new Mesh{name="AC75 weather boot",vertices=xyz,uv=uv,triangles=triangles};
            mesh.RecalculateNormals();
            var normals=mesh.normals;
            for(int j=0;j<=rows;j++){
                int a=j*(steps+1);
                normals[a]=normals[a+steps]=(normals[a]+normals[a+steps]).normalized;
            }
            mesh.normals=normals;mesh.RecalculateTangents();
            mesh.bindposes=new[]{Matrix4x4.identity,aim.worldToLocalMatrix*parent.localToWorldMatrix};
            mesh.boneWeights=weights;
            var obj=new GameObject(detail?"AC75 weather boot":"AC75 weather boot LOD"){layer=parent.gameObject.layer};
            obj.transform.SetParent(parent,false);
            var cover=obj.AddComponent<SkinnedMeshRenderer>();
            cover.bones=new[]{parent,aim};cover.rootBone=parent;cover.sharedMesh=mesh;
            cover.localBounds=new Bounds(Vector3.zero,Vector3.one*1.9f);
            cover.sharedMaterial=Coats()[Fabric];
            return cover;
        }

        static void Receiver(AcMesh m,float b,float face,int mm,bool rail,bool nuclear)
        {
            m.Turn(Barrel,40,(face-.16f,b-.019f),(face-.072f,b-.002f),(face-.024f,b-.002f),
                (face-.021f,b+.009f),(face,b+.009f),(face+.006f,b-.006f),(face+.006f,b*.60f));
            m.Tube(Inlet,face+.004f,b*.62f,face+.004f,.002f);
            if(m.detail)for(int i=0;i<12;i++)
                m.Stud(P((i+.5f)*Tau/12,b-.015f,face+.007f),.008f,Vector3.forward,Cast);
            if(mm==25||mm==30||mm==20){
                float radius=mm==25?.059f:mm==30?.111f:.121f;
                m.Turn(Cast,28,(face,radius+.014f),(.434f,radius+.013f),(.47f,radius),(.47f,radius*.54f));
            }
            if(mm>=120 && !rail){
                float s=mm==155?1:.827f;
                // Short trunnion cheeks run into the installed HLT cradle.
                for(int k=-1;k<=1;k+=2){
                    var p=new Vector3(.158f*k,.014f,0)*s;
                    m.Tube(Barrel,face-.03f,.049f*s,.633f*s,.049f*s,20,p);
                    m.Tube(Cast,.633f*s,.049f*s,.646f*s,.032f*s,20,p);
                    m.Tube(Titanium,.646f*s,.03f*s,.82f*s,.03f*s,20,p);
                    var block=new Vector3(.161f*k,.014f,.784f)*s;
                    m.Block(Airframe,block,new Vector3(.085f,.145f,.175f)*s,.016f);
                    m.Stud(block+Vector3.right*(.044f*k*s),.031f*s,k*Vector3.right,Barrel);
                }
                if(nuclear)m.Collar(Ochre,face-.012f,b+.013f,.028f,.002f);
            }
            if(rail){
                for(int k=-1;k<=1;k+=2){
                    var cheek=new Vector3(.161f*k,-.038f,.518f);
                    m.Block(Airframe,cheek,new Vector3(.061f,.189f,.44f),.019f);
                    m.Stud(cheek+Vector3.right*(k*.031f),.033f,k*Vector3.right,Cast);
                    m.Stud(cheek+Vector3.right*(k*.035f),.018f,k*Vector3.right,Barrel);
                }
            }
        }
    }
}
