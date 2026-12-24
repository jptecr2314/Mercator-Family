using UnityEngine;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    internal static class KCHardware
    {
        // Each native bay gets two baffled cells, a common header and isolated drain.
        internal static void Reservoir(Transform mount,Transform aircraft,float z)
        {
            var tank=new AcMesh();
            foreach(int side in new[]{-1,1}){
                var axis=new Vector3(1.55f*side,0,0);
                void Ring(int m,float a,float r,float b,float s)=>tank.Tube(m,a,r,b,s,28,axis);
                Ring(Cast,-4.24f,.005f,-4.16f,.57f);
                Ring(Plate,-4.16f,.57f,-3.91f,.78f);
                Ring(Cowl,-3.91f,.78f,3.91f,.78f);
                Ring(Plate,3.91f,.78f,4.16f,.57f);
                Ring(Cast,4.16f,.57f,4.24f,.005f);
                foreach(float band in new[]{-3.67f,-1.84f,0,1.84f,3.67f}){
                    Ring(Barrel,band-.081f,.785f,band+.081f,.785f);
                    tank.Block(Cast,axis+new Vector3(0,-.78f,band),new Vector3(1.39f,.24f,.24f));
                    tank.Block(Alloy,axis+new Vector3(0,-.88f,band),new Vector3(1.7f,.12f,.38f));
                    SaddleBeam(tank,side,band);
                }
                Ring(Ochre,-3.53f,.786f,-3.41f,.786f);
                tank.Tube(Barrel,-4.33f,.138f,-4.16f,.138f,24,axis);
                tank.Tube(Alloy,0,.088f,1.56f,.088f,20,axis+Vector3.back*4.31f,Vector3.left*side);
                tank.Stud(axis+Vector3.back*4.34f,.105f,Vector3.back,Ochre);
            }
            tank.Tube(Cast,-4.31f,.1f,4.31f,.1f);
            tank.Attach(mount,"KC-75 paired fuel cells",mount.InverseTransformPoint(aircraft.TransformPoint(new Vector3(0,-1.56f,z))));
        }
        // The cargo floor inserts disappear with the cargo loadout. Bridge the
        // fixed keel and sill at each saddle, clear of the moving belly doors.
        static void SaddleBeam(AcMesh tank,int side,float z)
        {
            const float keel=.073f, sill=3.126f, width=sill-keel;
            Vector3 At(float x,float y)=>new Vector3(side*x,y,z);
            float mid=(keel+sill)*.5f;
            tank.Block(Plate,At(mid,-.956f),new Vector3(width,.036f,.42f),.007f);
            tank.Block(Cast,At(mid,-1.018f),new Vector3(width,.094f,.17f),.008f);
            tank.Block(Plate,At(mid,-1.078f),new Vector3(width,.032f,.31f),.006f);
            foreach(float end in new[]{keel+.047f,sill-.047f})
                tank.Block(Barrel,At(end,-1.018f),new Vector3(.094f,.098f,.30f),.008f);
            foreach(float lug in new[]{.79f,2.31f})
            {
                tank.Block(Cast,At(lug,-1.018f),new Vector3(.056f,.098f,.29f),.008f);
                tank.Stud(At(lug,-.818f),.039f,Vector3.up,Barrel);
            }
        }
        static Transform Joint(Transform parent,string name){
            var t=new GameObject(name){layer=parent.gameObject.layer}.transform;
            t.SetParent(parent,false);return t;
        }
        internal static KCHose Build(Transform plane,Transform mount,UnitPart owner,Vector3 at,int index)
        {
            var origin=Joint(mount,"KC-75 station "+(index+1));
            origin.localPosition=mount.InverseTransformPoint(plane.TransformPoint(at));
            origin.rotation=plane.rotation;
            var unit=origin.gameObject.AddComponent<KCHose>();
            unit.owner=owner;
            if(index==4){unit.BuildBoom();unit.MapPaint(plane);return unit;}
            // Starboard probes put the nose to port of each hose. On both wings
            // the port reel leads, so the longer hose trails clear to starboard.
            // Compensate for the 3.4 m sweep between the two fairleads.
            unit.reach=index switch {0=>39,1=>15,2=>18,3=>36,_=>26};
            var basePod=new AcMesh();
            // Turn winds the outside from aft to forward. Start the rear face
            // at the hose axis and work out to the shell so it faces aft.
            const int sides=32;
            const float exitZ=-.24f;
            basePod.Turn(Black,sides,(exitZ,0),(exitZ,.036f),(exitZ-.008f,.043f));
            basePod.Turn(Inlet,sides,(-.248f,.043f),(-.253f,.052f),(-.253f,.068f),(-.243f,.076f),
                (-.228f,.083f),(-.226f,.097f),(-.235f,.105f),(-.26f,.116f));
            basePod.Turn(Alloy,sides,(-.26f,.116f),(-.282f,.127f),(-.29f,.136f),(-.29f,.148f),
                (-.284f,.156f),(-.259f,.168f),(-.256f,.174f));
            basePod.Turn(Inlet,sides,(-.256f,.174f),(-.256f,.18f),(-.27f,.184f));
            basePod.Turn(Barrel,sides,(-.27f,.184f),(-.275f,.19f),(-.275f,.216f),
                (-.269f,.224f),(-.23f,.24f));
            for(int i=0;i<8;i++)
                basePod.Stud(P(Tau*(i+.5f)/8,.203f,-.275f),.008f,Vector3.back,Titanium);

            (float z,float r)[] shell={(-.23f,.24f),(-.14f,.36f),(.08f,.387f),(.4f,.41f),
                (1.92f,.39f),(2.52f,.33f),(2.9f,.21f),(3.05f,.08f),(3.09f,0)};
            basePod.Turn(Cowl,sides,shell);
            // Keep the same angular divisions as the pod. Seat both edges
            // below the skin and follow its taper across each raised band.
            void Band(int mat,int section,float start,float end,float lift){
                var a=shell[section];var b=shell[section+1];
                float R(float z)=>Mathf.Lerp(a.r,b.r,(z-a.z)/(b.z-a.z));
                basePod.Turn(mat,sides,(start,R(start)-.002f),(start+.003f,R(start+.003f)+lift),
                    (end-.003f,R(end-.003f)+lift),(end,R(end)-.002f));
            }
            Band(Barrel,2,.14f,.175f,.004f);
            Band(Barrel,3,.46f,.495f,.004f);
            Band(Barrel,3,1.88f,1.915f,.004f);
            Band(Barrel,4,2.24f,2.275f,.004f);
            Band(Ochre,3,.51f,.584f,.002f);
            Band(Ochre,0,-.176f,-.144f,.003f);
            // Swept shoe enters the fixed wing skin forward of the aileron hinge.
            // Loft into a broad fillet at both skins. Keep the front of the shoe
            // behind the leading edge, even on the shorter outboard chord.
            void Shoe(int material,params (float y,float width,float centreZ,float chord)[] sections){
                basePod.Surface(material,28,sections.Length-1,(u,k)=>{
                    var s=sections[k];
                    float a=u*Tau;
                    return new Vector3(s.width*Mathf.Cos(a)*(1-.24f*Mathf.Sin(a)),s.y,s.centreZ-s.chord*Mathf.Sin(a));
                },(u,k)=>new Vector2(2*u,sections[k].y));
            }
                Shoe(Plate,(.18f,.32f,1.36f,1.28f),(.39f,.25f,1.31f,1.18f),(.53f,.18f,1.24f,.96f),
                    (.98f,.15f,.82f,.73f),(1.1f,.165f,.72f,.67f),(1.2f,.235f,.65f,.74f),(1.39f,.3f,.61f,.77f));
                Shoe(Barrel,(.425f,.234f,1.3f,1.14f),(.453f,.224f,1.29f,1.12f));
            foreach(int i in new[]{-1,1}){
                for(int j=0;j<6;j++)basePod.Block(Inlet,new Vector3(i*.392f,-.06f,1.05f+j*.108f),new Vector3(.026f,.15f,.04f),.005f);
            }
            var fairing=basePod.Attach(origin,"KC-75 hose reel").transform;
            unit.outlet=Joint(fairing,"Fairlead");
            unit.outlet.localPosition=Vector3.forward*exitZ;
            unit.head=Receiver.BuddyVisual.Basket(origin);
            unit.head.name="Drogue";
            return unit;
        }
    }
}
