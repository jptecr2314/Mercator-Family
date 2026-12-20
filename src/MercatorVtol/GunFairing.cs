using UnityEngine;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    public sealed class NoseOptics : MonoBehaviour
    {
        public Transform sight, ball;
        public static void Build(Aircraft plane)
        {
            var cam=plane.targetCam;
            var rig=cam.gameObject.AddComponent<NoseOptics>();
            var t=cam.transform;
            var shell=new AcMesh();
            // Blend the sloping chin into a horizontal pan bearing, clear of the nose contour.
            (float drop,float radius,float length)[] path={
                (.54f,.73f,.88f),(.855f,.705f,.845f),(1.055f,.668f,.753f),
                (1.192f,.638f,.667f),(1.246f,.601f,.603f)};
            shell.Surface(Plate,48,4,(u,i)=>{
                float a=Tau*(u-.25f);var p=path[i];
                return new Vector3(Mathf.Cos(a)*p.radius,Mathf.Sin(a)*p.length,p.drop);
            },(u,i)=>new Vector2(u,i*.25f));
            shell.Tube(Inlet,1.246f,.601f,1.27f,.594f,48);
            shell.Tube(Alloy,1.27f,.594f,1.308f,.575f,48);
            shell.Tube(Black,1.308f,.575f,1.309f,.001f,48);
            var collar=shell.Attach(t,"EO-IR chin mount",new Vector3(0,0,-.566f)).transform;
            collar.localRotation=Quaternion.Euler(90,0,0);
            var glass=new AcMesh();
            glass.Surface(Cast,48,23,(u,i)=>{
                float a=Mathf.Lerp(-1.57f,.994f,i/23f);
                return P(u*Tau,.583f*Mathf.Cos(a),.583f*Mathf.Sin(a));
            },(u,i)=>new Vector2(u*2,i/23f));
            glass.Collar(Barrel,-.029f,.594f,.058f,.013f,48);
            glass.Tube(Alloy,.483f,.33f,.514f,.313f,48);
            glass.Tube(Inlet,.514f,.313f,.514f,.001f,48);
            glass.Bolts(.514f,.29f,.0125f,12);
            var lenses=new AcMesh();
            foreach(var p in new[]{(-.10f,0f,.149f),(.147f,.08f,.086f),(.139f,-.107f,.067f)})
            {
                var c=new Vector3(p.Item1,p.Item2,0);
                float r=p.Item3;
                glass.Tube(Titanium,.51f,r,.548f,r,32,c);
                glass.Tube(Lip,.548f,r,.558f,r*.906f,32,c);
                glass.Tube(Barrel,.558f,r*.906f,.558f,r*.78f,32,c);
                glass.Tube(Black,.558f,r*.78f,.539f,r*.78f,32,c);
                lenses.Tube(Black,.539f,r*.78f,.554f,.0001f,32,c);
            }
            rig.ball=glass.Attach(t,"EO-IR tracking head",new Vector3(0,-1.508f,-.566f)).transform;
            var lens=lenses.Attach(rig.ball,"Optical windows");
            var coating=new Material(lens.sharedMaterial){name="AC-75 optical coating"};
            coating.SetColor("_BaseColor",new Color32(23,87,96,255));
            coating.SetFloat("_Smoothness",.91f);
            coating.SetFloat("_Metallic",.33f);
            lens.sharedMaterial=coating;
            rig.sight=t.Find("targetCamPoint");
            rig.LateUpdate();
            // Native forward camera supplies target tracking, optical zoom and IR.
            if(plane.EOTS)
            {
                var range=HarmonyLib.AccessTools.Field(typeof(TargetDetector),"visualRange");
                range.SetValue(plane.EOTS,(float)range.GetValue(plane.EOTS)*1.3f);
            }
        }
        void LateUpdate()
        {
            if(!ball || !sight)return;
            ball.rotation=sight.rotation;
            sight.position=ball.position+sight.forward*.62f;
        }
    }
}
