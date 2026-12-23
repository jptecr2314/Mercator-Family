using System;
using System.Collections.Generic;
using UnityEngine;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol.Receiver
{
    public sealed partial class FleetReceiver
    {
        bool revised;
        readonly List<Mesh> localMeshes=new();
        Transform[] barrels;
        Transform lift;
        List<(Vector3 a,Vector3 b,Vector3 c)> patch;

        Transform Mount(AcMesh mesh,Transform pivot,string name,Vector3 offset=default){
            var r=mesh.Attach(pivot,name,offset);
            localMeshes.Add(r.GetComponent<MeshFilter>().sharedMesh);
            return r.transform;
        }
        void ReleaseFittings(){
            foreach(var mesh in localMeshes)if(mesh)Destroy(mesh);
            localMeshes.Clear();patch=null;barrels=null;lift=null;
        }
        // Only exterior triangles belong on the moving door. Interior stiffeners
        // in the donor's same mesh used to swing outside with the cut patch.
        float SurfaceAt(float x,float y,float fallback){
            float result=float.NegativeInfinity;
            foreach(var (a,b,c) in patch){
                float det=b.x*c.y-b.y*c.x;
                if(Mathf.Abs(det)<1e-10f)continue;
                float u=((x-a.x)*c.y-(y-a.y)*c.x)/det;
                float v=((y-a.y)*b.x-(x-a.x)*b.y)/det;
                if(u>=-.0004f&&v>=-.0004f&&u+v<=1.0004f)
                    result=Mathf.Max(result,a.z+u*b.z+v*c.z);
            }
            return float.IsNegativeInfinity(result)?fallback:result;
        }
        void SelectPanel(List<int>[] faces,Matrix4x4 local){
            var verts=open.vertices;
            patch=new();
            foreach(var list in faces){
                for(int i=0;i<list.Count;i+=3){
                    Vector3 At(int j)=>local.MultiplyPoint3x4(verts[list[i+j]]);
                    var a=At(0);patch.Add((a,At(1)-a,At(2)-a));
                }
            }
            int index=0,kept=0;
            foreach(var list in faces){
                int write=0;
                for(int i=0;i<list.Count;i+=3){
                    var (a,b,c)=patch[index++];
                    var n=Vector3.Cross(b,c);
                    if(Mathf.Abs(n.z)<.48f*n.magnitude)continue;
                    var p=a+(b+c)/3;
                    if(p.z<SurfaceAt(p.x,p.y,p.z)-.004f)continue;
                    for(int k=0;k<3;k++)list[write++]=list[i+k];
                }
                list.RemoveRange(write,list.Count-write);
                kept+=write;
            }
            if(kept==0)throw new InvalidOperationException("Empty exterior panel");
        }
        void BuildFittings(Vector3[] loop,float w,float h,bool compact){
            var rim=new AcMesh(boom:true);
            var liner=new AcMesh(boom:true);
            var z=Vector3.forward;
            // Walk every clipped triangle boundary along the cut. Include
            // intermediate stations so the bezel follows curved panels.
            var contour=new List<Vector3>();
            for(int k=0;k<8;k++){
                var a=loop[k];var d=loop[(k+1)%8]-a;
                var marks=new List<float>{0,.25f,.5f,.75f};
                float len=d.x*d.x+d.y*d.y;
                void Add(Vector3 v){
                    var q=v-a;
                    float t=(q.x*d.x+q.y*d.y)/len;
                    if(t>0&&t<1&&Mathf.Abs(q.x*d.y-q.y*d.x)<.00008f*Mathf.Sqrt(len))marks.Add(t);
                }
                foreach(var (p,b,c) in patch){Add(p);Add(p+b);Add(p+c);}
                marks.Sort();float prev=-1;
                foreach(float t in marks){
                    if(t-prev<.001f||t>.9995f)continue;
                    var v=a+d*t;
                    v.z=SurfaceAt(v.x*.99995f,v.y*.99995f,v.z);
                    contour.Add(v);prev=t;
                }
            }
            Vector3 Inset(Vector3 p,float margin,float dz){
                p.x*=1-margin/w;p.y*=1-margin/h;
                p.z=SurfaceAt(p.x,p.y,p.z)+dz;
                return p;
            }
            var dark=Blade;
            // Narrow outer seal and inward rolled edge. The door's reverse
            // has a separate pressed border and two webs following the skin.
            for(int k=0;k<contour.Count;k++){
                var a=contour[k];var b=contour[(k+1)%contour.Count];
                var ra=Inset(a,-.007f,.003f);var rb=Inset(b,-.007f,.003f);
                var sa=a+z*.004f;var sb=b+z*.004f;
                var u=Inset(a,.009f,-.005f);var v=Inset(b,.009f,-.005f);
                rim.Quad(Inlet,ra,rb,sb,sa);
                rim.Quad(Titanium,sa,sb,v,u);
                var g=Inset(a,.014f,-.017f);var j=Inset(b,.014f,-.017f);
                rim.Quad(Barrel,u,v,j,g);
                if(model.side){
                    var low=new Vector3(g.x,g.y,-.164f);
                    var end=new Vector3(j.x,j.y,-.164f);
                    rim.Quad(Cast,g,j,end,low);
                    rim.Quad(dark,low,end,-.164f*z,-.164f*z);
                }else{
                    // Taper from the polygonal cut to the circular valve seat.
                    Vector3 Basin(Vector3 p,float r,float depth)=>new Vector3(p.x,p.y,0).normalized*r-z*depth;
                    var x=Basin(g,.152f,.038f);var y=Basin(j,.152f,.038f);
                    // The guides follow each facet rather than spanning the recess.
                    var qa=Vector3.Lerp(g,x,.16f);var qb=Vector3.Lerp(j,y,.16f);
                    rim.Quad(Cast,g,j,qb,qa);
                    // Split the actual facets at each change of paint. Decals
                    // above a non-planar quad can flicker or disappear in a bend.
                    float aEdge=Mathf.Abs(g.x)/w,bEdge=Mathf.Abs(j.x)/w;
                    if(Mathf.Min(Mathf.Abs(g.y),Mathf.Abs(j.y))>.19f&&Mathf.Max(aEdge,bEdge)<.73f){
                        float left=.54f-aEdge*.34f,right=.54f-bEdge*.34f;
                        var a1=Vector3.Lerp(g,x,left);var b1=Vector3.Lerp(j,y,right);
                        var a2=Vector3.Lerp(g,x,left+.14f);var b2=Vector3.Lerp(j,y,right+.14f);
                        rim.Quad(Barrel,qa,qb,b1,a1);
                        rim.Quad(Ochre,a1,b1,b2,a2);
                        rim.Quad(Barrel,a2,b2,y,x);
                    }else rim.Quad(Plate,qa,qb,y,x);
                    rim.Quad(Inlet,x,y,Basin(j,.135f,.041f),Basin(g,.135f,.041f));
                }
                var backA=a-.016f*z;var backB=b-.016f*z;
                var ribA=Inset(a,.019f,-.018f);var ribB=Inset(b,.019f,-.018f);
                var innerA=Inset(a,.030f,-.009f);var innerB=Inset(b,.030f,-.009f);
                liner.Quad(Cast,a,backA,backB,b);
                liner.Quad(Plate,backB,backA,ribA,ribB);
                liner.Quad(Barrel,ribB,ribA,innerA,innerB);
            }
            // Reverse the actual exterior triangles, preserving the curvature
            // instead of fanning facets into a single point at the centre.
            foreach(var (a,b,c) in patch){
                var p=a+(b+c)/3;
                if(p.z<SurfaceAt(p.x,p.y,p.z)-.004f)continue;
                var n=Vector3.Cross(b,c);
                if(Mathf.Abs(n.z)<.48f*n.magnitude)continue;
                var v=a-.0105f*z;
                liner.Quad(dark,v,v+(n.z<0?b:c),v+(n.z<0?c:b),v);
            }
            bool side=model.side;
            Vector3 OnDoor(float x,float y)=>new Vector3(x,y,SurfaceAt(x,y,0)-.015f);
            foreach(int sign in new[]{-1,1}){
                float shift=sign*(side?w*.51f:h*.49f);
                var start=OnDoor(side?shift:-w+.026f,side?-h+.024f:shift);
                var end=OnDoor(side?shift:w-.026f,side?h-.024f:shift);
                for(int i=0;i<6;i++){
                    Vector3 At(float t){
                        var p=Vector3.Lerp(start,end,t);return OnDoor(p.x,p.y);
                    }
                    var a=At(i/6f);var b=At((i+1)/6f);
                    var dir=(b-a).normalized;
                    liner.Block(Cast,(a+b)/2,new Vector3(.025f,.013f,(a-b).magnitude+.001f),.004f,Quaternion.LookRotation(dir,-z));
                }
                foreach(var p in new[]{start,end})liner.Stud(p-.007f*z,.005f,-z,Alloy);
            }
            var latch=OnDoor(side?0:w-.042f,side?(hingePoint.y>0?-h+.044f:h-.044f):0);
            var along=side?Quaternion.identity:Quaternion.Euler(0,0,90);
            liner.Block(Barrel,latch,new Vector3(.079f,.034f,.012f),.005f,along);
            liner.Block(Titanium,latch-.008f*z,new Vector3(.038f,.017f,.009f),.003f,along);
            foreach(int sign in new[]{-1,1})liner.Stud(latch+along*Vector3.right*(sign*.03f)-.006f*z,.004f,-z,Alloy);
            float width=(side?w:h)*2-.078f;
            for(int i=0;i<2;i++){
                var pivot=hingePoint-hingeAxis*width*(i==0?.24f:.76f);
                rim.Tube(Barrel,-.042f,.011f,.042f,.011f,14,pivot,hingeAxis);
                liner.Tube(Titanium,-.024f,.014f,.024f,.014f,18,pivot,hingeAxis);
                foreach(int end in new[]{-1,1})rim.Stud(pivot+hingeAxis*(end*.042f),.011f,hingeAxis*end,Alloy);
            }
            Mount(liner,hinge,"Hatch web and hinge plates",-hingePoint);
            if(side)BuildProbe(rim,compact);
            else BuildThroat(rim);
            Mount(rim,frame,"Conformal refuelling bay");
            patch=null;
        }
        static void BuildThroat(AcMesh rim){
            rim.Turn(Cast,48,(-.06f,.141f),(-.033f,.144f),(-.021f,.138f),(-.019f,.11f));
            rim.Turn(Inlet,48,(-.024f,.129f),(-.014f,.132f),(-.008f,.126f),(-.008f,.106f));
            // Mate with the tanker's seal at +12 mm. Only the guide and
            // locking keys surround the nozzle's 106 mm insertion stroke.
            rim.Turn(Alloy,48,(-.014f,.124f),(.006f,.125f),(.012f,.119f),(.012f,.103f),(-.008f,.097f));
            rim.Turn(Barrel,48,(-.008f,.097f),(-.109f,.097f),(-.126f,.082f),(-.126f,0));
            rim.Turn(Titanium,36,(-.126f,.067f),(-.118f,.063f),(-.118f,.047f),(-.124f,.04f));
            rim.Turn(Inlet,32,(-.124f,.04f),(-.124f,0));
            rim.Collar(Titanium,-.007f,.126f,.005f,.001f);
            for(int i=0;i<12;i++){
                float a=(i+.5f)*Tau/12;
                rim.Stud(P(a,.135f,-.02f),.0055f,Vector3.forward,Alloy);
            }
            foreach(int s in new[]{-1,1}){
                rim.Block(Titanium,new Vector3(s*.098f,0,-.053f),new Vector3(.012f,.052f,.034f),.003f);
                for(int k=0;k<2;k++){
                    float angle=s*Tau*.25f+(k==0?-.2f:.2f);
                    rim.Surface(Ochre,6,1,(u,j)=>P(angle+(u-.5f)*.26f,j==0?.143f:.136f,j==0?-.031f:-.019f),
                        (u,j)=>new Vector2(u,j),false);
                }
            }
        }
        void BuildProbe(AcMesh rim,bool compact){
            var z=Vector3.forward;
            var root=new Vector3(.172f,0,0);
            // Fixed equipment stays below the sill. Two longitudinal rails
            // carry the actuator and the circular pedestal is tied to the floor.
            float y=compact?.068f:.092f;
            float rad=compact?.067f:.096f;
            foreach(int sign in new[]{-1,1}){
                var line=new Vector3(-.034f,sign*y,-.138f);
                rim.Block(Barrel,line,new Vector3(compact?.364f:.49f,.033f,.054f),.005f);
                rim.Block(Cast,line+z*.028f,new Vector3(compact?.354f:.48f,.025f,.01f),.003f);
                foreach(float x in new[]{-.126f,0f,.102f})rim.Stud(line+new Vector3(x,0,.034f),.006f,z,Titanium);
                rim.Tube(Titanium,-.138f,.009f,.112f,.009f,16,new Vector3(0,sign*.034f,-.109f),Vector3.right);
            }
            rim.Block(Cast,new Vector3(-.14f,0,-.132f),new Vector3(.111f,y*1.65f,.068f),.012f);
            rim.Block(Inlet,new Vector3(-.14f,0,-.096f),new Vector3(.067f,.056f,.007f),.003f);
            for(int k=-1;k<=1;k++)rim.Block(Titanium,new Vector3(-.14f+k*.019f,0,-.091f),new Vector3(.007f,.041f,.004f),.001f);
            rim.Tube(Plate,-.164f,rad,-.104f,rad,32,root,z);
            rim.Tube(Cast,-.104f,rad,-.096f,rad*.85f,32,root,z);
            rim.Tube(Barrel,-.096f,rad*.85f,-.096f,.051f,32,root,z);
            var piston=new AcMesh(boom:true);
            piston.Tube(Alloy,-.15f,.051f,-.021f,.051f);
            piston.Turn(Cast,32,(-.059f,.05f),(-.054f,.068f),(-.028f,.073f),(-.019f,.057f));
            piston.Collar(Inlet,-.046f,.072f,.014f,.002f);
            lift=Mount(piston,frame,"Sliding saddle");
            tube=new GameObject("Receiver trunnion"){layer=frame.gameObject.layer}.transform;
            tube.SetParent(lift,false);
            var bearing=new AcMesh(boom:true);
            bearing.Turn(Barrel,32,(-.072f,0),(-.062f,.036f),(-.036f,.062f),(0,.072f),(.037f,.062f),(.057f,.052f));
            bearing.Collar(Titanium,.044f,.061f,.017f,.003f);
            Mount(bearing,tube,"Probe bearing");
            // The sliding cylinders alone change length. Rings, bolts, the
            // bearing and the valve use one scale on every receiver.
            barrels=new Transform[5];stages=new Transform[5];
            for(int i=0;i<5;i++){
                float r=.055f-i*.0055f;
                var rod=new AcMesh(boom:true);
                rod.Tube(i==0?Plate:i==1?Cast:Alloy,0,r,1,r,28);
                barrels[i]=Mount(rod,tube,"Sleeve "+(i+1));
                var crimp=new AcMesh(boom:true);
                crimp.Turn(Barrel,24,(-.034f,r),(-.029f,r+.004f),(-.012f,r+.004f),(-.006f,r),(-.006f,r-.006f));
                crimp.Collar(i==0?Ochre:Titanium,-.026f,r+.005f,.008f,.001f,24);
                crimp.Turn(Inlet,24,(-.009f,r-.002f),(-.004f,r-.001f),(0,r-.006f));
                stages[i]=Mount(crimp,tube,"Guide "+(i+1));
            }
            var valve=new AcMesh(boom:true);
            valve.Turn(Cast,28,(-.014f,.0275f),(.223f,.0275f),(.27f,.03f),(.318f,.03f),(.332f,.037f),(.353f,.037f));
            valve.Collar(Titanium,.25f,.031f,.028f,.003f);
            valve.Collar(Blade,.306f,.032f,.014f,.003f);
            valve.Collar(Ochre,.281f,.031f,.012f,.002f);
            valve.Turn(Alloy,32,(.343f,.038f),(.354f,.042f),(.376f,.043f),(.391f,.038f),(.402f,.029f),(.402f,.018f));
            valve.Turn(Inlet,24,(.402f,.018f),(.395f,.018f),(.395f,0));
            tip=Mount(valve,tube,"Receiver coupling");
        }
        void PoseProbe(float t){
            float swing=Mathf.SmoothStep(0,1,(t-.35f)/.21f);
            // Keep the folded bearing behind the lid until it clears the sill.
            lift.gameObject.SetActive(Door>.16f);
            lift.localPosition=new Vector3(.172f,0,Mathf.Lerp(-.09f,.046f,swing));
            tube.localRotation=Quaternion.Slerp(Quaternion.Euler(0,-90,0),
                Quaternion.Inverse(frame.rotation)*plane.transform.rotation*ProbeRotation(plane),swing);
            float run=1.992f*model.span-.402f;
            float length=0;
            for(int i=0;i<5;i++){
                float step=Mathf.SmoothStep(0,1,(Extension-i*.085f)/.66f);
                float stop=length+Mathf.Lerp(.006f,run*.2f,step);
                float start=i==0?.047f:length-.014f;
                bool visible=stop>start+.012f;
                if(barrels[i].gameObject.activeSelf!=visible)barrels[i].gameObject.SetActive(visible);
                if(stages[i].gameObject.activeSelf!=(step>.1f))stages[i].gameObject.SetActive(step>.1f);
                barrels[i].localPosition=Vector3.forward*start;
                barrels[i].localScale=new Vector3(1,1,Mathf.Max(.001f,stop-start));
                stages[i].localPosition=Vector3.forward*stop;
                length=stop;
            }
            tip.localPosition=Vector3.forward*length;
        }
    }
}
