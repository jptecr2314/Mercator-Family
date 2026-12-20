using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    internal static class Artillery
    {
        internal static float Length(int mm)=>mm switch{120=>3.36f,76=>2.70f,57=>2.45f,30=>1.96f,25=>1.76f,_=>1.83f};
        internal static void Housing(Transform root,Turret turret,Gun gun,int mm,PortFit fit)
        {
            // Retain the game's aiming, firing and recoil components, replacing the
            // helicopter belly, flex pod or VTOL cabin geometry with a side socket.
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))r.enabled=false;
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
            float length=Length(mm);
            Vector3 exit=new Vector3(mm==25?-.061f:0,mm==20?.088f:mm==30?.094f:0,length+.005f);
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
            float radius=fit.Radius;
            var lod=root.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.035f,Build(true)),new LOD(.003f,Build(false))});
            lod.localReferencePoint=Vector3.forward*(length*.3f);lod.size=length+1;
            Renderer[] Build(bool detail)
            {
                var support=new AcMesh(detail);
                var joint=new AcMesh(detail);
                var tubes=new AcMesh(detail);
                Foot(support,seat,fit.Line,radius);
                Gimbal(joint,radius,mm);
                if(mm>=57)Cannon(joint,tubes,mm,length);
                else Auto(joint,tubes,mm,length);
                string tag=detail?"":" LOD";
                return new Renderer[]{
                    support.Attach(root,"AC75 port saddle"+tag),
                    joint.Attach(g,"AC75 ball mount"+tag),
                    tubes.Attach(sliding,"AC75 barrel assembly"+tag)};
            }
        }
        // A narrow seal laps the cut edge. Only the folded reveal and the
        // shadowed cradle occupy the opening. The painted panel is the airframe.
        static void Foot(AcMesh m,Vector3[] seat,Vector3[] line,float r)
        {
            Vector3 Edge(Vector3[] loop,float u,int band,float spread,float depth)
            {
                int n=loop.Length,j=Mathf.RoundToInt(u*n)%n;
                var p=loop[j];
                Vector3 v=loop[(j+1)%n]-loop[(j+n-1)%n];
                Vector3 normal=new Vector3(v.y,-v.x,0).normalized;
                return p+(normal*spread+Vector3.forward*depth)*band;
            }
            if(m.detail)
            {
                // Flush removable access panel outline, following the paint.
                m.Surface(Cast,line.Length,1,(u,i)=>Edge(line,u,i,-.009f,0)+Vector3.forward*.004f,
                    (u,i)=>new Vector2(u*6,i*.01f));
                for(int j=0;j<line.Length;j++)
                {
                    if(j%12<4 || j%3!=1)continue;
                    var p=Edge(line,(float)j/line.Length,1,-.034f,.006f);
                    m.Stud(p,.010f,Vector3.forward,Cast);
                }
            }
            Vector3 V(float u,int i)
            {
                var p=seat[Mathf.RoundToInt(u*seat.Length)%seat.Length];
                switch(i){
                    case 0:return Edge(seat,u,1,.026f,-.008f);
                    case 1:return Edge(seat,u,1,.022f,.007f);
                    case 2:return Edge(seat,u,1,.011f,.009f);
                    case 3:return Edge(seat,u,1,-.004f,.002f);
                    case 4:return Edge(seat,u,1,-.017f,-.015f);
                    case 5:return Edge(seat,u,1,-.024f,-.042f);
                    case 6:return new Vector3(p.x*.94f,p.y*.95f,.054f);
                    case 7:return new Vector3(p.x*.918f,p.y*.936f,.032f);
                }
                // Inner bellows close the gap behind the bearing. Keep the
                // bottom of the seal below the collar at full depression.
                var outer=new Vector3(p.x*.918f,p.y*.936f,0);
                var inner=outer.normalized*(r*.957f);
                switch(i){
                    case 8:return Vector3.Lerp(outer,inner,.28f)+Vector3.forward*.032f;
                    case 9:return Vector3.Lerp(outer,inner,.42f)+Vector3.forward*.046f;
                    case 10:return Vector3.Lerp(outer,inner,.51f)+Vector3.forward*.032f;
                    case 11:return Vector3.Lerp(outer,inner,.68f)+Vector3.forward*.032f;
                    case 12:return Vector3.Lerp(outer,inner,.79f)+Vector3.forward*.047f;
                    default:return inner+Vector3.forward*.038f;
                }
            }
            void Rows(int mat,int start,int last)
            {
                m.Surface(mat,seat.Length,last-start,(u,i)=>V(u,start+i),
                    (u,i)=>new Vector2(u*4,(i+start)*.076f));
            }
            Rows(Inlet,0,1);Rows(Cast,1,2);Rows(Skin,2,5);
            Rows(Cast,5,6);Rows(Inlet,6,7);Rows(Black,7,8);
            Rows(Inlet,8,10);Rows(Black,10,11);Rows(Barrel,11,13);
        }
        static void Gimbal(AcMesh m,float r,int mm)
        {
            // A spherical seat keeps the sealing radius constant through traverse
            // and elevation. The visible ball extends past the most oblique pose.
            m.Surface(Cast,m.detail?56:24,m.detail?22:11,(u,i)=>{
                float a=Mathf.Lerp(-1.545f,1.53f,(float)i/(m.detail?22:11));
                return P(Tau*u,Mathf.Cos(a)*r,Mathf.Sin(a)*r);
            },(u,i)=>new Vector2(u,(float)i/(m.detail?22:11)));
            m.Tube(Barrel,.536f*r,.856f*r,.613f*r,.856f*r,48);
            m.Tube(Alloy,.613f*r,.856f*r,.66f*r,.815f*r,48);
            m.Tube(Skin,.66f*r,.815f*r,.87f*r,.76f*r,48);
            m.Tube(Alloy,.87f*r,.76f*r,.925f*r,.719f*r,48);
            m.Tube(Cast,.925f*r,.719f*r,.925f*r,.38f*r,48);
            m.Bolts(.926f*r,.654f*r,.04f*r,12);
            if(m.detail)for(int s=-1;s<=1;s+=2){
                var d=new Vector3(s*.882948f,0,.469472f);
                m.Tube(Barrel,.933f*r,.309f*r,.984f*r,.309f*r,28,default,d);
                m.Tube(Alloy,.984f*r,.309f*r,1.035f*r,.276f*r,28,default,d);
                m.Tube(Cast,1.035f*r,.276f*r,1.035f*r,.002f,28,default,d);
                m.Tube(Titanium,1.034f*r,.144f*r,1.055f*r,.126f*r,18,default,d);
                m.Tube(Barrel,1.055f*r,.126f*r,1.055f*r,.002f,18,default,d);
                var q=Quaternion.FromToRotation(Vector3.forward,d);
                for(int j=0;j<8;j++)m.Stud(q*P(Tau*j/8,.215f*r,1.034f*r),.018f*r,d);
            }
        }

        static void Auto(AcMesh joint,AcMesh tubes,int mm,float end)
        {
            bool twin=mm==25;
            int n=mm==20?6:twin?2:3;
            float pitch=mm==20?.088f:twin?.061f:.094f;
            float tube=mm==20?.026f:twin?.039f:.036f;
            float bore=mm/2000f;
            float ring=pitch+tube+.022f;
            joint.Turn(Barrel,40,(.32f,.236f),(.458f,.222f),(.566f,.193f),(.603f,.193f));
            joint.Tube(Alloy,.603f,.193f,.603f,.132f);
            joint.Tube(Inlet,.6f,.165f,.621f,.138f);
            joint.Tube(Black,.621f,.138f,.621f,.001f);
            joint.Collar(Cast,.495f,.218f,.047f,.011f);
            if(twin){
                joint.Block(Cast,new Vector3(0,0,.679f),new Vector3(.303f,.221f,.239f),.042f);
                joint.Block(Inlet,new Vector3(0,0,.804f),new Vector3(.266f,.164f,.029f),.034f);
                for(int i=0;i<4;i++)
                    tubes.Block(Barrel,new Vector3(0,0,.87f+i*.148f),new Vector3(.238f,.112f,.04f),.028f);
            }else{
                tubes.Tube(Cast,.6f,.138f,.75f,ring);
                tubes.Tube(Inlet,.75f,ring,.75f,.001f);
                tubes.Tube(Titanium,.742f,.034f,end-.2f,.032f,12);
                foreach(float z in new[]{.845f,1.192f,end-.294f}){
                    tubes.Collar(Barrel,z,ring,.074f,.009f);
                    tubes.Tube(Cast,z,.004f,z,ring-.009f);
                    tubes.Tube(Titanium,z+.074f,ring-.009f,z+.074f,.004f);
                }
                tubes.Collar(Barrel,end-.198f,ring+.006f,.148f,.014f);
                tubes.Tube(Cast,end-.198f,.002f,end-.198f,ring-.008f);
                tubes.Tube(Alloy,end-.05f,ring-.008f,end-.05f,.001f);
                tubes.Bolts(end-.049f,.043f,.009f,3);
            }
            for(int j=0;j<n;j++){
                var off=P(j*Tau/n+(twin?0:Mathf.PI/2),pitch,0);
                tubes.Tube(Barrel,.61f,tube,end,tube,18,off);
                tubes.Tube(Cast,end-.084f,tube*1.16f,end-.008f,tube*1.16f,18,off);
                tubes.Tube(Alloy,end-.008f,tube*1.16f,end,tube,18,off);
                tubes.Tube(Titanium,end,tube,end,bore,18,off);
                tubes.Tube(Black,end,bore,end-.1f,bore,18,off);
                tubes.Tube(Black,end-.1f,bore,end-.1f,.0001f,18,off);
            }
        }
        static void Cannon(AcMesh joint,AcMesh moving,int mm,float end)
        {
            bool heavy=mm==120;
            float r=heavy?.286f:mm==76?.227f:.206f;
            float sleeve=heavy?.152f:mm==76?.113f:.098f;
            float tube=heavy?.114f:mm==76?.085f:.068f;
            float bore=mm/2000f;
            float stop=heavy?1.146f:mm==76?.973f:.915f;
            // Fixed cradle. The recuperators are fixed at the rear, their rods
            // travel with the yoke on the sliding barrel.
            joint.Tube(Barrel,.389f,r,.61f,r,40);
            joint.Turn(Cast,40,(.59f,r),(.673f,r*.93f),(stop-.096f,r*.855f),(stop,r*.855f));
            joint.Collar(Alloy,stop-.077f,r*.886f,.077f,.014f);
            joint.Tube(Titanium,stop,r*.85f,stop,sleeve+.008f);
            joint.Tube(Black,stop,sleeve+.008f,stop-.25f,sleeve+.008f);
            float yoke=stop+.47f;
            for(int side=-1;side<=1;side+=2)
            {
                float rod=heavy?.061f:.044f;
                var off=new Vector3(side*r*.75f,r*.64f,0);
                joint.Tube(Barrel,.434f,rod,.59f,rod*1.35f,20,off);
                joint.Tube(Cast,.59f,rod*1.35f,stop-.094f,rod*1.17f,20,off);
                joint.Tube(Titanium,stop-.094f,rod*1.19f,stop,rod*1.19f,20,off);
                joint.Tube(Inlet,stop,rod*1.19f,stop,rod*.63f,20,off);
                moving.Tube(Lip,stop-.046f,rod*.63f,yoke,rod*.63f,16,off);
                moving.Tube(Barrel,yoke-.036f,rod*1.06f,yoke+.05f,rod*1.06f,16,off);
                moving.Tube(Titanium,yoke+.05f,rod*1.06f,yoke+.052f,.001f,16,off);
                moving.Stud(off+Vector3.forward*(yoke+.053f),rod*.55f);
                moving.Block(Cast,off*.69f+Vector3.forward*yoke,new Vector3(r*.7f,rod*1.43f,.061f),.022f,
                    Quaternion.Euler(0,0,side*40.5f));
                if(heavy){
                    var lower=new Vector3(side*.134f,-.163f,0);
                    joint.Tube(Barrel,.495f,.076f,1.017f,.067f,16,lower);
                    joint.Tube(Cast,1.017f,.067f,1.025f,.001f,16,lower);
                }
            }
            moving.Tube(Barrel,.67f,sleeve,yoke+.043f,sleeve,36);
            moving.Collar(Alloy,yoke-.055f,sleeve+.016f,.112f,.017f);
            moving.Tube(Cast,yoke+.056f,sleeve,yoke+.187f,tube+.008f);
            float muzzle=heavy?end-.551f:mm==76?end-.307f:end-.219f;
            moving.Tube(Barrel,yoke+.187f,tube+.008f,muzzle,tube,40);
            moving.Collar(Titanium,yoke+.191f,tube+.016f,.047f,.009f);
            if(heavy)
            {
                moving.Collar(Cast,2.042f,tube+.030f,.19f,.028f);
                moving.Collar(Barrel,2.076f,tube+.036f,.031f,.01f);
                moving.Collar(Barrel,2.156f,tube+.036f,.031f,.01f);
            }
            Brake(moving,mm,muzzle,end,tube,bore);
        }
        static void Brake(AcMesh m,int mm,float start,float end,float tube,float bore)
        {
            float radius=mm==120?.178f:mm==76?.128f:.095f;
            int vents=mm==120?2:1;
            float lead=start+.066f,spacing=(end-.073f-lead)/vents;
            m.Tube(Titanium,start,tube,lead,radius,36);
            m.Tube(Barrel,lead,radius,lead,bore,36);
            m.Tube(Black,lead,bore,start-.42f,bore,36);
            m.Tube(Black,start-.42f,bore,start-.42f,.0001f,36);
            for(int i=0;i<vents;i++)
            {
                float begin=lead+i*spacing,back=begin+spacing-(i+1==vents?0:.052f);
                float front=i+1==vents?end:back+.052f;
                // Open side ports. Bridge the baffles only above and below the bore.
                for(int k=0;k<2;k++)
                {
                    float first=.745f+k*Mathf.PI,last=Mathf.PI-.745f+k*Mathf.PI;
                    float inside=radius*.755f;
                    m.Surface(Cast,12,1,(u,j)=>P(Mathf.Lerp(first,last,u),radius,j==0?begin:back),
                        (u,j)=>new Vector2(u*.25f,j*.19f),false);
                    m.Surface(Inlet,12,1,(u,j)=>P(Mathf.Lerp(first,last,u),inside,j==0?back:begin),
                        (u,j)=>new Vector2(u*.25f,j*.19f),false);
                    m.Quad(Barrel,P(first,inside,begin),P(first,radius,begin),P(first,radius,back),P(first,inside,back));
                    m.Quad(Barrel,P(last,radius,begin),P(last,inside,begin),P(last,inside,back),P(last,radius,back));
                }
                m.Tube(Barrel,back,bore,back,radius,36);
                m.Tube(Cast,back,radius,front-.009f,radius,36);
                m.Tube(Titanium,front-.009f,radius,front,radius-.009f,36);
                m.Tube(Barrel,front,radius-.009f,front,bore+.014f,36);
                m.Tube(Alloy,front,bore+.014f,front-.006f,bore,36);
                m.Tube(Black,front-.006f,bore,back,bore,36);
            }
        }
    }
}
