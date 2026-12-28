using UnityEngine;

namespace JP.MercatorVtol
{
    public sealed partial class KCHose
    {
        // The prefab references are remapped by Unity for each tanker.
        [SerializeField] internal Renderer directorLeft,directorRight,foreMark,aftMark;
        internal byte LampCode { get; private set; }
        bool finalGate;
        Aircraft guided;
        float standOff=Overflight;
        // A separate circuit keeps the legends readable before the first cue
        // and between receivers. Never change the shared prefab material.
        MaterialPropertyBlock backlight;
        float legendLevel;
        static readonly int emissionId=Shader.PropertyToID("_EmissionColor");
        void SetLegendLevel(float value){
            if(Mathf.Approximately(legendLevel,value))return;
            legendLevel=value;
            if(backlight==null)backlight=new MaterialPropertyBlock();
            backlight.SetColor(emissionId,new Color(1f,.84f,.66f)*value);
            if(directorLeft)directorLeft.SetPropertyBlock(backlight,2);
            if(directorRight)directorRight.SetPropertyBlock(backlight,2);
        }
        void UpdateLegends(){
            if(Travel<=0||!Live){SetLegendLevel(0);return;}
            var sun=RenderSettings.sun;
            float elevation=sun&&sun.isActiveAndEnabled ? -sun.transform.forward.y :
                LevelInfo.i!=null ? Mathf.Sin((LevelInfo.i.timeOfDay-6f)*Mathf.PI/12f) : 0;
            float day=Mathf.InverseLerp(-.09f,.22f,elevation);
            float targetLevel=Mathf.SmoothStep(1.2f,.12f,day);
            SetLegendLevel(Mathf.MoveTowards(legendLevel,targetLevel,Time.deltaTime*4));
        }
        void ResetLamps(){
            guided=null;finalGate=false;standOff=Overflight;
            ApplyLamps(0);
        }
        void ApplyLamps(byte code){
            if(code==LampCode)return;
            if(Boom&&(code==0||LampCode==0)){
                var paint=DirectorPanel.Mark(code!=0);
                if(foreMark)foreMark.sharedMaterial=paint;
                if(aftMark)aftMark.sharedMaterial=paint;
            }
            LampCode=code;
            if(directorLeft)directorLeft.sharedMaterial=DirectorPanel.Coat(Boom?0:2,code&7);
            if(directorRight)directorRight.sharedMaterial=DirectorPanel.Coat(1,code>>3);
        }
        // Two 3-bit fields in Op.Hose, following the original slot and flow bits.
        // Compute only on the authority. Remote aircraft never drive a second solution.
        void GuideLamps(KCTransfer unit){
            if(!Live||Travel<1||!Occupant){ResetLamps();return;}
            if(!Boom){
                ApplyLamps((byte)(Flowing?6:2));
                return;
            }
            if(!target||!probe||!Extended){ResetLamps();return;}
            if(guided!=target){ResetLamps();guided=target;}
            // Measure from the nominal station. The coupled nozzle follows the door
            // and would read zero even at either end of the telescope.
            Vector3 d=transform.InverseTransformDirection(BoomStation-(ProbeTip+remoteAdvance));
            if(!HoldingContact){
                float miss=d.x*d.x+d.z*d.z;
                float rate=(target.rb.linearVelocity-unit.plane.rb.linearVelocity).sqrMagnitude;
                if(miss<.36f*.36f&&rate<2.8f*2.8f)finalGate=true;
                if(miss>1.3f*1.3f)finalGate=false;
                standOff=Mathf.MoveTowards(standOff,finalGate?0:Overflight,Time.fixedDeltaTime*(finalGate?.72f:2.5f));
                d.y-=standOff;
            }else standOff=0;
            // Top means down on the left, forward on the right.
            int height=DirectorPanel.Cue(-d.y,.34f,1.25f,Flowing,LampCode&7);
            int length=DirectorPanel.Cue(d.z,.5f,1.7f,Flowing,LampCode>>3);
            ApplyLamps((byte)(height|(length<<3)));
        }
    }

    internal static class DirectorPanel
    {
        // 0 dark, 1/2 lower, 3 centred dry, 4/5 upper, 6 centred wet.
        internal static int Cue(float delta,float centre,float outer,bool flow,int previous){
            float off=Mathf.Abs(delta);
            if(previous==3||previous==6)centre+=.08f;
            if(previous==1||previous==5)outer-=.12f;
            if(off<=centre)return flow?6:3;
            return delta>0?(off>=outer?5:4):(off>=outer?1:2);
        }
        static readonly Material[,] bank=new Material[3,7];
        static Material stripe,litStripe;
        static readonly Material[] legends=new Material[2];
        static readonly Material[] rims=new Material[2];
        internal static Material Mark(bool active)=>active?litStripe:stripe;
        internal static Material Coat(int side,int state)=>bank[side,state<7?state:0];
        static Material Finish(string label,Texture2D paint,Texture2D lamps,Color color,Color emission){
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=label};
            m.SetColor("_BaseColor",color);
            if(paint)m.SetTexture("_BaseMap",paint);
            m.SetFloat("_Smoothness",.32f);
            if(emission.maxColorComponent>0){
                m.EnableKeyword("_EMISSION");
                if(lamps)m.SetTexture("_EmissionMap",lamps);
                m.SetColor("_EmissionColor",emission);
            }
            return m;
        }
        static Texture2D Map(string name,int width,int height,Color32[] pixels,bool linear=false){
            var t=new Texture2D(width,height,TextureFormat.RGBA32,true,linear){
                name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=8
            };
            t.SetPixels32(pixels);t.Apply(true,true);return t;
        }
        static bool Glyph(int row,float x,float y){
            // Block stencil D, U, F, A. y increases from the foot to the cap.
            x=Mathf.Abs(x)>1?2:x;
            if(x>1||Mathf.Abs(y)>1)return false;
            float a=Mathf.Abs(x),b=Mathf.Abs(y);
            switch(row){
                case 0:return x<-.58f||((x>.52f||b>.72f)&&x+b<1.64f);
                case 1:return (a>.59f||y<-.72f)&&a-y<1.73f;
                case 2:return x<-.58f||y>.71f||(Mathf.Abs(y)<.15f&&x<.68f);
                default:float w=.68f-.32f*y;return a<=w&&(a>=w-.39f||Mathf.Abs(y+.25f)<.14f||y>.77f);
            }
        }
        static void PaintRow(int side){
            const int W=128,H=1024;
            var face=new Color32[W*H];
            var surface=new Color32[W*H];var relief=new Color32[W*H];
            var mask=new byte[face.Length];
            var strength=new byte[face.Length];
            var rng=new System.Random(750);
            for(int n=0;n<face.Length;n++){
                float x=(n%W+.5f)/64-1,y=(n/W+.5f)/H*8-4;
                float u=Mathf.Abs(x),v=Mathf.Abs(y);
                int noise=rng.Next(-5,6);
                int cell=Mathf.Clamp(Mathf.RoundToInt(y/1.13f),-3,3);
                float dy=y-cell*1.13f;
                float edge=Mathf.Min((1-u)*.342f,.482f-Mathf.Abs(dy)*.934f);
                int c=20+noise/2;
                int r=c,g=c+4,b=c+6;
                byte smooth=128,metal=10;
                int slope=0;
                if(edge<.032f){
                    c=(edge<.012f?78:49)+noise*2+(rng.Next(35)==0?29:0);
                    r=c;g=c+4;b=c+6;metal=138;smooth=(byte)(100+noise*5);
                }else if(edge<.055f){r=g=b=10+noise;metal=0;smooth=57;}
                else{
                    // Flush black-chrome retaining screws in the corners of the mask.
                    float bolt=Mathf.Pow(u-.703f,2)+Mathf.Pow((Mathf.Abs(dy)-.39f)*2.73f,2);
                    if(bolt<.0032f){
                        r=g=b=bolt>.0021f?7:Mathf.Abs(u-.703f)<.012f?19:88+noise;
                        metal=172;smooth=97;
                    }else if(Mathf.Abs(cell)==3){
                        r=38+noise;g=43+noise;b=46+noise;
                        if(Glyph(2*side+(y>0?0:1),x/.56f,dy/.351f)){
                            r=205+noise;g=212+noise;b=211+noise;mask[n]=7;
                        }
                        smooth=81;
                    }else{
                        bool lens=cell==0 ? u<.643f&&Mathf.Abs(dy)<.26f :
                            side==0 ? u<.67f*(.37f+Mathf.Sign(cell)*dy)/.74f&&Mathf.Abs(dy)<.37f :
                            u<.39f&&Mathf.Abs(dy)<.356f;
                        if(lens){
                            float wave=Mathf.Cos(n/W*1.0472f);
                            int ridge=(int)(wave*6)+noise;
                            slope=(int)(Mathf.Sin(n/W*1.0472f)*16);
                            mask[n]=(byte)(cell+3);strength[n]=(byte)(210+ridge*3);
                            r=(cell==0?16:52)+ridge;g=(Mathf.Abs(cell)==2?18:39)+ridge;
                            b=(cell==0?37:17)+ridge;
                            smooth=(byte)(196+noise*3);metal=0;
                        }
                    }
                }
                face[n]=new Color32((byte)r,(byte)g,(byte)b,255);
                surface[n]=new Color32(metal,0,0,smooth);
                relief[n]=new Color32(255,(byte)(128+slope+noise/3),255,(byte)(128+noise/3));
            }
            var gloss=Map("Weathered metal and glass",W,H,surface,true);
            var normal=Map("Lens flutes",W,H,relief,true);
            string id=side==0?"PDL DU":"PDL FA";
            var paint=Map(id,W,H,face);
            var stencil=new Color32[face.Length];
            for(int n=0;n<mask.Length;n++)if(mask[n]==7)stencil[n]=new Color32(255,255,255,255);
            var legend=legends[side]=Finish(id+" legends",paint,Map(id+" stencil",W,H,stencil),Color.white,Color.white);
            legend.SetColor("_EmissionColor",Color.black);
            legend.SetFloat("_Smoothness",.4f);
            var lit=new Color32[face.Length];
            for(int i=0;i<=6;i++){
                Color light=i switch{
                    0=>Color.black,1 or 5=>new Color(4,.025f,.004f),2 or 4=>new Color(3.8f,1.24f,.012f),
                    3=>new Color(1.6f,1.9f,2),_=>new Color(.012f,3.7f,.19f)};
                int cell=i==6?3:i;
                var tint=(Color32)(light*.25f).gamma;
                if(i!=0)for(int n=0;n<lit.Length;n++){
                    int power=strength[n];
                    lit[n]=mask[n]!=cell?default:new Color32((byte)(tint.r*power/255),(byte)(tint.g*power/255),(byte)(tint.b*power/255),255);
                }
                bank[side,i]=Finish(id+" "+i,paint,i==0?null:Map(id+i,W,H,lit),Color.white,i==0?Color.black:Color.white*4);
                // Use the same emitted-light shader variant as the hose lamps.
                // The game strips the combined metallic + normal + emission pass.
                bank[side,i].SetFloat("_Smoothness",.51f);
            }
            var m=rims[side]=Finish(id+" bezel",paint,null,Color.white,Color.black);
            m.SetTexture("_MetallicGlossMap",gloss);m.SetFloat("_Smoothness",.89f);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",.8f);m.EnableKeyword("_NORMALMAP");
        }
        static void Prepare(){
            if(stripe&&bank[0,0]&&bank[1,0])return;
            PaintRow(0);PaintRow(1);
            // Eight sealed sectors around the fairlead. The dark separators
            // and radial flutes remain visible with the station energised.
            var cells=new Color32[1024*32];
            var diffuser=new Color32[cells.Length];
            for(int n=0;n<cells.Length;n++){
                int x=n%128,y=n/1024;
                float edge=Mathf.Min(y,31-y);
                float wave=.87f+.13f*Mathf.Cos(x*.785398f);
                float power=x<5||x>=123?0:Mathf.SmoothStep(0,1,edge/11)*wave;
                byte bright=(byte)(power*244);
                byte shade=(byte)(17+power*56);
                cells[n]=new Color32(bright,bright,bright,255);
                diffuser[n]=new Color32(shade,(byte)(shade+4),(byte)(shade+6),255);
            }
            var glow=Map("Reel sectors",1024,32,cells);
            var shell=Map("Reel diffuser",1024,32,diffuser);
            bank[2,0]=Finish("Reel standby",shell,null,Color.white,Color.black);
            bank[2,2]=Finish("Reel ready",shell,glow,Color.white,new Color(4.1f,1.01f,.008f));
            bank[2,6]=Finish("Reel flow",shell,glow,Color.white,new Color(.016f,4.1f,.24f));
            foreach(int i in new[]{0,2,6})bank[2,i].SetFloat("_Smoothness",.56f);
            var p=new Color32[64*1024];
            var rng=new System.Random(75);
            for(int i=0;i<p.Length;i++){
                int edge=Mathf.Min(i%64,63-i%64);
                int fade=rng.Next(0,23)+(edge<3?rng.Next(10,82):0)+(rng.Next(60)==0?43:0);
                p[i]=new Color32((byte)(207-fade),(byte)(147-fade/2),(byte)(39+fade/5),255);
            }
            var gold=Map("Keel paint",64,1024,p);
            stripe=Finish("KC alignment stripe",gold,null,Color.white,Color.black);
            litStripe=Finish("KC alignment reference",gold,gold,Color.white,new Color(.22f,.17f,.09f));
        }
        static Renderer Face(Transform parent,Transform plane,string name,Vector3 centre,float width,float length,Material paint){
            var t=new GameObject(name){layer=parent.gameObject.layer}.transform;
            t.SetParent(parent,false);
            t.localPosition=parent.InverseTransformPoint(plane.TransformPoint(centre));
            t.rotation=plane.rotation;
            float w=width*.5f,l=length*.5f;
            var mesh=new Mesh{name=name};
            mesh.vertices=new[]{new Vector3(-w,0,l),new Vector3(w,0,l),new Vector3(w,0,-l),new Vector3(-w,0,-l)};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            mesh.triangles=new[]{0,2,1,2,0,3};mesh.RecalculateNormals();mesh.RecalculateTangents();
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sharedMaterial=paint;return r;
        }
        internal static void Fit(Transform plane,KCHose[] arms){
            Prepare();
            var front=plane.Find("roof_F/floor_F");
            var rear=plane.Find("floor");
            var left=front.Find("weaponDoorMount_FL/weaponDoorHinge_FL/weaponDoor_FL");
            var right=front.Find("weaponDoorMount_FR/weaponDoorHinge_FR/weaponDoor_FR");
            arms[4].directorLeft=DirectorInlay.Install(plane,left,0,bank[0,0],rims[0],legends[0]);
            arms[4].directorRight=DirectorInlay.Install(plane,right,1,bank[1,0],rims[1],legends[1]);
            arms[4].foreMark=Face(front,plane,"Keel forward",new Vector3(0,-2.845f,7.12f),.135f,9.08f,stripe);
            arms[4].aftMark=Face(rear,plane,"Keel aft",new Vector3(0,-2.845f,-2.56f),.135f,9.06f,stripe);
            stripe.SetFloat("_Smoothness",.12f);
            litStripe.SetFloat("_Smoothness",.12f);
            for(int i=0;i<4;i++){
                var bezel=new AcMesh();
                bezel.Turn(AcMesh.Black,64,(-.255f,.218f),(-.279f,.223f),(-.285f,.24f),(-.285f,.285f),(-.276f,.296f),(-.185f,.307f));
                bezel.Attach(arms[i].transform,"Signal bezel");
                var lamp=new AcMesh();
                lamp.Surface(AcMesh.Black,64,6,(u,j)=>{
                    float v=j/6f;
                    return AcMesh.P(u*AcMesh.Tau,.233f+.053f*v,-.284f-.008f*Mathf.Sin(Mathf.PI*v));
                },(u,j)=>new Vector2(u,j/6f));
                var r=lamp.Attach(arms[i].transform,"Station ready and flow");
                r.sharedMaterial=bank[2,0];
                arms[i].directorLeft=r;
            }
        }
    }
}
