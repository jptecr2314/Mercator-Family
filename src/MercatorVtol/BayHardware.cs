using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// AC-75 roof supports. Local Y starts at the deck and Z points forward.
internal sealed class BayHardware
{
    readonly List<V> vert=new(), normal=new();
    readonly List<Vector2> tex=new();
    readonly List<int>[] tri={new(),new(),new()};
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    static Material[] materials;
    static Material[] Finish(){
        if(materials!=null && materials[0])return materials;
        var tex=new Texture2D(2,2,TextureFormat.RGB24,true,false){name="AC75 Equipment",filterMode=FilterMode.Trilinear,anisoLevel=8};
        using var stream=typeof(BayHardware).Assembly.GetManifestResourceStream("DeckFinish.png");
        var data=new byte[stream.Length]; int offset=0;
        while(offset<data.Length){int n=stream.Read(data,offset,data.Length-offset);if(n==0)throw new System.IO.EndOfStreamException();offset+=n;}
        if(!ImageConversion.LoadImage(tex,data,true))throw new InvalidOperationException("atlas");
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        Material Surface(string name,float metal,float gloss){
            var m=new Material(shader){name=name,enableInstancing=true};
            m.SetTexture("_BaseMap",tex);m.SetColor("_BaseColor",Color.white);
            m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",gloss);
            return m;
        }
        return materials=new[]{Surface("AC-75 / enamel",.095f,.268f),Surface("AC-75 / metal",.56f,.47f),Surface("AC-75 / rubber",.02f,.19f)};
    }
    static int Slot(int a)=>a==3?1:a==4?2:0;
    void Add(V p,V n,int a,float u,float v){
        vert.Add(p);normal.Add(n);
        tex.Add(new Vector2((a%4+(4+u*504)/512f)*.25f,1f-(a/4+(4+(1-v)*248)/256f)*.125f));
    }
    void Quad(V a,V b,V c,V d,int paint){
        // Unity treats very short cross-products as zero. Normalize the
        // edge directions first, then reject any genuinely collapsed surface.
        V cross=V.Cross((b-a).normalized,(c-a).normalized);
        if(cross.sqrMagnitude<1e-10f)throw new InvalidOperationException("Degenerate face "+a.ToString("F6"));
        V n=cross.normalized;int i=vert.Count;
        Add(a,n,paint,0,0);Add(b,n,paint,0,1);Add(c,n,paint,1,1);Add(d,n,paint,1,0);
        tri[Slot(paint)].AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
    }
    // Chamfered extrusions with a light-catching bevel and a separate reveal.
    void Plate(V o,V r,V u,float w,float h,float depth,int paint,int edge=2,float cut=.022f,float bevel=.006f){
        var n=V.Cross(u,r);
        float a=w*.5f,b=h*.5f,t=Mathf.Min(cut,Mathf.Min(a,b)*.78f),e=Mathf.Min(bevel,Mathf.Min(depth*.55f,t*.6f));
        V[] ring(float inset,float dist){
            var center=o+n*dist;float l=a-inset,m=b-inset,c=t-inset*.55f;
            return new[]{center+(-l+c)*r-m*u,center-l*r+(-m+c)*u,center-l*r+(m-c)*u,center+(-l+c)*r+m*u,
                center+(l-c)*r+m*u,center+l*r+(m-c)*u,center+l*r+(-m+c)*u,center+(l-c)*r-m*u};
        }
        var bottom=ring(0,0);var rim=ring(0,depth-e);var top=ring(e,depth);
        void cap(V[] corners,bool front){
            int i=vert.Count;var idx=tri[Slot(front?paint:edge)];
            foreach(var v in corners)Add(v,front?n:-n,front?paint:edge,.5f+V.Dot(v-o,r)/w,.5f+V.Dot(v-o,u)/h);
            for(int j=1;j<7;j++){idx.Add(i);idx.Add(i+(front?j:j+1));idx.Add(i+(front?j+1:j));}
        }
        cap(top,true);cap(bottom,false);
        for(int j=0;j<8;j++){
            int k=(j+1)%8;
            Quad(bottom[j],bottom[k],rim[k],rim[j],edge);
            if(e>.0001f)Quad(rim[j],rim[k],top[k],top[j],paint>7?1:paint);
        }
    }
    void Box(float x,float y,float z,float w,float h,float l,int mat){
        Plate(new V(x,y-h*.5f,z),X,Z,w,l,h,mat,mat,Mathf.Min(.022f,h*.28f));
    }
    void Beam(V a,V b,V outwards,float w,float thick,int mat,int edge=2){
        V axis=(b-a).normalized;
        // The diagonal brace is swept in two axes. Form an orthonormal
        // section so bevel thickness and cap normals are independent of sweep.
        V up=V.Cross(axis,outwards).normalized;
        outwards=V.Cross(up,axis).normalized;
        Plate(.5f*(a+b)-outwards*thick*.5f,axis,up,(b-a).magnitude,w,thick,mat,edge,.008f,.004f);
    }
    void Tube(V a,V b,float rad,int paint,int sides=10){
        var dir=(b-a).normalized;
        V u=V.Cross(dir,Mathf.Abs(dir.y)>.93f?Z:Y).normalized,v=V.Cross(dir,u);
        V P(int i){float t=2*Mathf.PI*i/sides;return rad*(u*Mathf.Cos(t)+v*Mathf.Sin(t));}
        int st=vert.Count;
        for(int i=0;i<sides;i++)Add(b+P(i),dir,paint,.5f+.47f*V.Dot(P(i),u)/rad,.5f+.47f*V.Dot(P(i),v)/rad);
        for(int j=1;j<sides-1;j++)tri[Slot(paint)].AddRange(new[]{st,st+j,st+j+1});
        for(int j=0;j<sides;j++){var p=P(j);var q=P(j+1);Quad(a+p,a+q,b+q,b+p,paint);}
    }
    void Grip(V p,V r,V n,float len,int mat=3){
        V a=p-len*.5f*r,b=p+len*.5f*r;
        foreach(var end in new[]{a,b}){Tube(end,end+n*.025f,.031f,4);Tube(end,end+n*.076f,.017f,mat);}
        Tube(a+n*.065f-r*.013f,b+n*.065f+r*.013f,.016f,mat);
    }
    // Lower runners, cross ties, landing shoes and visible over-centre locks.
    void Skid(float W,float L,int ties){
        float hx=W*.5f,hz=L*.5f;
        for(int i=0;i<=ties;i++){
            float z=Mathf.Lerp(-hz+.16f,hz-.16f,(float)i/ties);
            // Lower frame is open between the rails for the retractable turret.
            foreach(int k in new[]{-1,1}){
                float x=k*(hx-.094f);
                Box(x,.021f,z,.162f,.042f,.294f,4);
                Box(x,.054f,z,.16f,.041f,.274f,3);
                Box(x+k*.11f,.132f,z,.095f,.14f,.205f,2);
                Box(x+k*.139f,.129f,z,.073f,.084f,.122f,5);
                Tube(new V(x+k*.17f,.13f,z),new V(x+k*.19f,.13f,z),.024f,3,6);
            }
        }
        foreach(int k in new[]{-1,1}){
            float x=k*(hx-.091f);
            Box(x,.120f,0,.17f,.106f,L+.022f,2);
            Box(x,.18f,0,.19f,.031f,L+.03f,3);
        }
    }
    void Enclosure(float W,float L,float H,int label,int panels,int omitEnd=0){
        float z0=L*.5f,x0=W*.5f,baseY=.192f,capY=H-.09f;
        float height=capY-baseY,centre=baseY+.5f*height;
        Skid(W,L,panels);
        foreach(int k in new[]{-1,1}){
            var n=k*X;var r=k*Z;
            V P(float s,float v,float ext=0)=>n*(x0+ext)+Y*v+r*s;
            Plate(P(0,centre,-.045f),r,Y,L-.09f,height,.05f,4,2,.07f);
            Box(k*(x0-.03f),capY-.016f,0,.157f,.145f,L,1);
            Box(k*(x0-.012f),baseY+.016f,0,.15f,.087f,L,7);
            float pitch=(L-.24f)/panels;
            for(int i=0;i<panels;i++){
                var mid=-z0+.12f+(i+.5f)*pitch;
                float h=height-.195f,w=pitch-.09f;
                float cy=centre-.012f;
                Plate(P(mid,cy,.001f),r,Y,w,h,.035f,i%2==0?1:0,7,.082f);
                Plate(P(mid,cy,.035f),r,Y,w-.115f,h-.12f,.012f,7,2,.077f);
                bool service=i==0 || (i==panels-1 && panels>4);
                if(service){
                    Plate(P(mid,cy,.047f),r,Y,w-.14f,h-.147f,.017f,1,2,.068f);
                    Plate(P(mid,cy+h*.236f,.064f),r,Y,w*.80f,h*.29f,.018f,10,2);
                    Plate(P(mid,cy-.077f,.064f),r,Y,w*.71f,.22f,.015f,28,2);
                    Grip(P(mid,cy-h*.275f,.063f),r,n,w*.26f);
                    foreach(int sign in new[]{-1,1})Plate(P(mid+sign*w*.425f,cy-h*.18f,.063f),r,Y,.044f,.31f,.027f,3,2,.009f);
                }else{
                    Plate(P(mid,cy,.042f),r,Y,w-.139f,h-.144f,.018f,i%2==1?1:0,2,.065f);
                    for(int f=0;f<3;f++){
                        float x=mid+(f-1)*w*.227f;
                        var y=cy-h*.13f;
                        Plate(P(x,y,.059f),r,Y,w*.115f,h*.455f,.015f,2,2,.063f);
                        Plate(P(x,y+.014f,.074f),r,Y,w*.083f,h*.416f,.012f,1,3,.04f);
                    }
                    int mark=i==1?label:i%3==2?8:25;
                    Plate(P(mid,cy+.24f*h,.058f),r,Y,w*.62f,.193f*h,.007f,mark,1);
                    if(i==1)Plate(P(mid,cy-h*.394f,.059f),r,Y,w*.23f,.022f,.004f,2,2,.006f);
                }
                foreach(int l in new[]{-1,1}){
                    var origin=P(mid+l*w*.38f,cy-h*.414f,.045f);
                    Plate(origin,r,Y,.065f,.096f,.027f,2,7,.01f);
                    Tube(origin+n*.026f,origin+n*.044f,.019f,3,6);
                }
            }
            for(int j=0;j<=panels;j++){
                float s=-z0+.12f+j*pitch;
                Plate(P(s,centre,.002f),r,Y,.081f,height,.093f,1,7,.015f);
                foreach(float y in new[]{baseY+.12f,capY-.16f}){
                    Plate(P(s,y,.091f),r,Y,.122f,.172f,.018f,2,2);
                    Tube(P(s,y,.108f),P(s,y,.124f),.026f,3,6);
                }
            }
        }
        // Sealed crown, exposed lift sockets and bolted service hatches.
        Box(0,capY+.007f,0,W-.04f,.05f,L-.035f,2);
        for(int j=0;j<panels;j++){
            float pitch=(L-.14f)/panels,z=-z0+.07f+pitch*(j+.5f);
            Plate(new V(0,capY+.031f,z),X,Z,W-.22f,pitch-.032f,.034f,j%3==1?9:8,2,.093f);
            foreach(int k in new[]{-1,1})Box((x0-.32f)*k,capY+.074f,z,.080f,.024f,pitch-.255f,1);
        }
        foreach(int k in new[]{-1,1}){
            if(k==omitEnd)continue;
            V n=Z*k,r=X*(-k);
            V P(float s,float y,float dz=0)=>n*(z0+dz)+s*r+y*Y;
            Plate(P(0,centre,-.05f),r,Y,W-.04f,height,.073f,7,2,.08f);
            Plate(P(0,centre,.023f),r,Y,W-.23f,height-.17f,.036f,1,4,.133f);
            float span=W-.47f,bh=height*.66f,cy=centre-.103f;
            Plate(P(0,cy,.057f),r,Y,span+.073f,bh+.09f,.025f,4,2,.089f);
            Plate(P(0,cy,.080f),r,Y,span,bh,.017f,0,7,.076f);
            foreach(int sign in new[]{-1,1}){
                var a=P(sign*(span*.5f-.083f),cy-bh*.5f+.055f,.12f);
                var b=P(sign*(span*.5f-.083f),cy+bh*.5f-.055f,.12f);
                Beam(a,P(sign*.24f,cy-.03f,.12f),n,.112f,.049f,1);
                Beam(b,P(sign*.24f,cy+.03f,.12f),n,.112f,.049f,1);
                float x=sign*(x0-.095f);
                Plate(P(x,centre),r,Y,.18f,height,.115f,2,7,.028f);
                Tube(P(x,baseY+.245f,.125f),P(x,capY-.224f,.125f),.024f,3);
                foreach(var yf in new[]{baseY+.26f,capY-.26f,centre}){
                    Plate(P(x,yf,.107f),r,Y,.147f,.178f,.057f,3,7,.02f);
                    Plate(P(x,yf,.164f),r,Y,.075f,.088f,.014f,4,2,.01f);
                }
                foreach(var yf in new[]{baseY+.077f,capY-.04f}){
                    Plate(P(x,yf,.078f),r,Y,.254f,.19f,.052f,1,2);
                    Plate(P(x,yf,.129f),r,Y,.131f,.077f,.006f,4,2,.035f);
                }
                Grip(P(sign*span*.33f,cy,.098f),Y,n,.25f);
                Plate(P(sign*span*.373f,capY-.178f,.058f),r,Y,.414f,.161f,.015f,10);
            }
            Plate(P(0,cy,.092f),r,Y,.69f,.399f,.053f,1,2,.054f);
            Plate(P(0,cy,.144f),r,Y,.639f,.354f,.007f,label,1,.041f);
            Plate(P(0,capY-.19f,.058f),r,Y,.367f,.141f,.005f,13,1);
            Plate(P(0,baseY+.106f,.062f),r,Y,.36f,.122f,.03f,20);
            foreach(int dir in new[]{-1,1}){
                float x=dir*(x0-.365f);
                Plate(P(x,baseY-.019f,.04f),r,Y,.27f,.062f,.014f,2,1);
                Plate(P(x,cy-.367f,.096f),r,Y,.15f,.099f,.013f,23);
            }
        }
    }
    // The two stacks sit in separate cells. Load pads and guides land in the
    // small gaps between rows; diagonal braces are on the outboard faces.
    void Carrier(){
        float w=2.16f,l=8.622f,top=2.366f;
        Skid(w,l,4);
        foreach(int k in new[]{-1,1}){
            var n=k*X;var r=k*Z;
            V P(float s,float v,float ext=0)=>n*(w*.5f+ext)+Y*v+r*s;
            foreach(float z in new[]{-4.254f,0,4.254f}){
                Box(k*1.025f,top*.5f,z,.134f,top,.103f,1);
                Plate(P(z,top*.5f),r,Y,.102f,top-.34f,.024f,2);
                Plate(P(z,.345f,.021f),r,Y,.16f,.228f,.023f,5);
            }
            for(int layer=0;layer<4;layer++){
                float y=.214f+.53f*layer;
                Box(k*.983f,y+.045f,0,.091f,.091f,l-.06f,2);
                Box(k*.998f,y+.088f,0,.101f,.021f,l-.065f,3);
                foreach(float z in new[]{-3.4f,-1f,1f,3.4f}){
                    Box(0,y-.009f,z,1.926f,.018f,.146f,3);
                    foreach(float x in new[]{-.7125f,-.2375f,.2375f,.7125f})
                      Box(x,y-.0035f,z,.106f,.007f,.136f,4);
                }
            }
            foreach(float mid in new[]{-2.134f,2.134f}){
                foreach(int s in new[]{-1,1}){
                    float x=mid+s*1.26f;
                    Plate(P(x,1.254f,-.093f),r,Y,.114f,2.15f,.105f,1,7);
                    Plate(P(x,1.258f,.008f),r,Y,.071f,1.751f,.019f,2);
                    for(int j=0;j<4;j++) Tube(P(x,.3f+j*.53f,.02f),P(x,.3f+j*.53f,.049f),.027f,3,6);
                    Beam(P(mid+s*.035f,.31f,.031f),P(x,2.22f,.031f),n,.085f,.056f,1,7);
                }
                Plate(P(mid,.348f),r,Y,.34f,.166f,.07f,2);
                Plate(P(mid,.35f,.07f),r,Y,.213f,.088f,.015f,5);
                Plate(P(mid,2.086f),r,Y,.52f,.254f,.044f,19);
            }
            Box(k*1.026f,top,0,.146f,.097f,l,1);
            foreach(float z in new[]{-4.252f,0,4.252f})Box(0,1.282f,z,.096f,2.159f,.076f,2);
            Plate(new V(0,top,k*4.241f),-k*X,Y,w+.036f,.175f,.107f,1,7);
            Plate(new V(0,top,k*4.341f),-k*X,Y,.668f,.154f,.026f,13);
            foreach(int s in new[]{-1,1}){
                float x=.91f*s;
                Plate(new V(x,top,k*4.346f),-k*X,Y,.238f,.119f,.018f,5);
                for(int j=0;j<4;j++){
                    float cy=.214f+.53f*j+.25f;
                    Tube(new V(.04f*s,cy,k*4.215f),new V(s*1.02f,cy,k*4.215f),.023f,3);
                    Plate(new V(.473f*s,cy,k*4.22f),-k*X,Y,.141f,.077f,.033f,5);
                }
            }
        }
        foreach(float z in new[]{-4.253f,-3.32f,-.95f,0,.95f,3.32f,4.253f})Box(0,top,z,2.10f,.104f,.103f,1);
    }
    // Low over the stowed barrel, full height only over the front carriage.
    // Both housings share one open passage at the shoulder.
    void LongCase(){
        const float len=12.4452f, transition=-1.93f, width=2.36f;
        void Section(float a,float b,float height,int panels,int open){
            int start=vert.Count;
            Enclosure(width,b-a,height,18,panels,open);
            for(int i=start;i<vert.Count;i++)vert[i]+=Z*((a+b)*.5f);
        }
        Section(-len*.5f,transition-.02f,2.145f,3,1);
        Section(transition+.02f,len*.5f,2.90f,6,-1);
        foreach(int side in new[]{-1,1}){
            Box(side*(width*.5f-.018f),1.117f,transition,.14f,1.99f,.134f,2);
            Box(side*(width*.5f-.018f),2.47f,transition,.138f,.79f,.12f,3);
        }
        Box(0,2.071f,transition,width,.10f,.15f,2);
        Plate(new V(0,2.486f,transition+.056f),X,Y,width-.11f,.786f,.159f,1,2,.05f);
        Plate(new V(0,2.487f,transition-.102f),X,Y,1.20f,.451f,.045f,10);
        foreach(int side in new[]{-1,1})Plate(new V(.89f*side,2.49f,transition-.102f),X,Y,.121f,.47f,.025f,5);
    }
    // Coordinates relative to the pallet, in metres. Each mounting bridge is
    // fixed to the overhead frame. Two bushed lower pins connect to the rim.
    void RoofLink(string key) {
        float half=key=="30"?1.10f:key=="57"?1.24f:key=="155"?1.18f:1.08f;
        float rail=half-.105f;
        float cap=key=="30"?2.285f:key=="57"?2.395f:key=="155"?2.90f:2.415f;
        void Frame(float z,float absRoof,float crown,float slope=0f) {
            float roof=absRoof+2.493f;
            float beam=roof-.167f;
            // Pads follow the angle of the forward liner. Seat the top flanges
            // just in the inner lining, never through the outer roof.
            V along=new V(0,slope,1).normalized;
            float inner=.743f;
            foreach(int k in new[]{-1,1}){
                V seat=new V(k*inner,roof-.032f,z);
                Beam(seat-along*.305f,seat+along*.305f,X*k,.109f,.362f,2,1);
                Beam(seat-along*.239f-Y*.051f,seat+along*.239f-Y*.051f,X*k,.084f,.237f,1,2);
                foreach(int j in new[]{-1,1}) {
                    var pin=seat+along*(j*.206f)-Y*.063f;
                    Tube(pin,pin-Y*.057f,.034f,3,6);
                }
            }
            Box(0,beam,z,2f*inner+.385f,.138f,.177f,1);
            Box(0,beam-.068f,z,2f*inner+.411f,.027f,.221f,2);
            Box(0,beam+.061f,z,2f*inner+.405f,.033f,.226f,2);
            Box(0,crown+.022f,z,half*2f+.051f,.097f,.181f,2);
            Box(0,crown+.071f,z,half*2f+.022f,.026f,.189f,1);
            foreach(int k in new[]{-1,1}){
                V lo=new V(rail*k,crown+.16f,z),hi=new V(inner*k,beam-.138f,z);
                V dir=(hi-lo).normalized;
                var len=(hi-lo).magnitude;
                foreach(var p in new[]{lo,hi}){
                    var sign=p.y<beam-.24f?1f:-1f;
                    Box(p.x,p.y-.055f*sign,p.z,.228f,.125f,.199f,1);
                    foreach(int f in new[]{-1,1}){
                        V u=Z*f;
                        Plate(p+u*.061f,X*(-f),Y,.161f,.19f,.034f,2,7,.046f);
                        Tube(p+u*.088f,p+u*.109f,.056f,4,12);
                        Tube(p+u*.108f,p+u*.123f,.042f,3,6);
                    }
                }
                Tube(lo,hi,.058f,3,12);
                Tube(lo,lo+dir*(len*.54f),.077f,2,12);
                Tube(lo+dir*(len*.47f),lo+dir*(len*.54f),.085f,4);
                Tube(lo+dir*(len*.48f),lo+dir*(len*.5f),.086f,5);
                Tube(hi-dir*(len*.28f),hi,.076f,1,12);
                Tube(hi-dir*(len*.295f),hi-dir*(len*.262f),.081f,7);
                Beam(hi-dir*.017f,new V(k*.32f,beam-.034f,z),Z,.083f,.106f,1);
                // Anti-sway braces terminate on the top frame, clear of the doors.
                float dz=z<0?.49f:-.49f;
                Box(rail*k,crown-.013f,z+dz*.5f,.179f,.089f,.738f,2);
                V shoulder=new V(rail*k,crown+.045f,z+dz);
                V clamp=lo+dir*(len*.387f);
                Beam(shoulder,clamp,X*k,.062f,.069f,2,1);
                Box(shoulder.x,shoulder.y,shoulder.z,.168f,.132f,.178f,1);
                Tube(shoulder,shoulder+X*k*.106f,.031f,3,6);
            }
        }
        // Keep both lower clevises aft of the central cockpit mesh.
        if(key=="57"){Frame(-2.76f,2.002f,cap);Frame(1.20f,2.002f,cap);}
        else if(key=="30"){Frame(-1.89f,1.525f,cap,-.36f);Frame(2.28f,1.257f,cap);}
        else if(key=="gbm"){Frame(-3.32f,2.002f,cap);Frame(-.95f,2.002f,cap);Frame(.95f,2.002f,cap);}
        else if(key=="155"){
            Frame(-5.93f,2.002f,2.145f);
            Frame(-1.45f,1.998f,cap);
            Frame(4.37f,1.257f,cap);
            Frame(5.91f,1.257f,cap);
        }
    }
    public static Mesh Build(Transform root,string key){
        var a=new BayHardware();
        switch(key){
         case "57": a.Enclosure(2.48f,7.2533f,2.395f,16,5);break;
         case "30": a.Enclosure(2.20f,5.1535f,2.285f,17,4);break;
         case "155": a.LongCase();break;
         case "gbm":a.Carrier();break;
         default:throw new ArgumentException(key);
        }
        a.RoofLink(key);
        var mesh=new Mesh{name="AC-75 bay "+key,indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(a.vert);mesh.SetNormals(a.normal);mesh.SetUVs(0,a.tex);
        mesh.subMeshCount=3;
        for(int i=0;i<3;i++)mesh.SetTriangles(a.tri[i],i,false);
        mesh.RecalculateBounds();
        root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        root.gameObject.AddComponent<MeshRenderer>().sharedMaterials=Finish();
        return mesh;
    }
}
