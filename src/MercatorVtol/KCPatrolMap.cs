using System;
using UnityEngine;

namespace JP.MercatorVtol {
    internal static partial class KCService {
        static FactionHQ mapHQ;
        static bool panel,picking,prop,marked,dirty,confirm;
        static int turn=1;
        static Vector3 mark;
        static float mapHintUntil;
        static float retryAt,height=3000,km=10,pace=160,feedbackUntil,blockedUntil;
        static string feedback;
        static readonly Color dark=new Color(.063f,.086f,.082f,.96f),header=new Color(.16f,.196f,.185f),
            keyFill=new Color(.133f,.166f,.156f),keyEdge=new Color(.35f,.414f,.39f),
            activeFill=new Color(.122f,.238f,.169f),hoverFill=new Color(.23f,.327f,.26f),
            well=new Color(.038f,.056f,.05f),rule=new Color(.225f,.28f,.26f),
            white=new Color(.97f,.985f,.95f),ink=new Color(.825f,.88f,.845f),
            inactive=new Color(.42f,.485f,.46f),dim=new Color(.674f,.74f,.705f),
            green=new Color(.55f,.955f,.642f),cyan=new Color(.39f,.89f,.88f),gold=new Color(1,.77f,.38f);
        static PatrolCanvas chart;
        static Vector2 origin,mouse;
        static bool click;
        static float Scale=>Mathf.Clamp(Mathf.Min(Screen.height/800f,Screen.width/1380f),.78f,1.32f);
        static Rect PanelRect{
            get {
                if(!panel)return default;
                return new Rect(TankerMfd.Anchor(Scale,300),Screen.height/Scale*.5f-206,300,
                    433);
            }
        }
        static bool MapOpen=>ActiveWorld && DynamicMap.i && DynamicMap.mapMaximized;
        static bool MapInputAllowed(){
            if(!MapOpen||!mapHQ)return true;
            var pos=Input.mousePosition;
            return !TankerMfd.KeyBounds().Contains(new Vector2(pos.x,Screen.height-pos.y))&&
                !PanelRect.Contains(new Vector2(pos.x,Screen.height-pos.y)/Scale)&&
                !(picking&&(Input.GetMouseButton(0)||Input.GetMouseButton(1)))&&Time.unscaledTime>blockedUntil;
        }
        static void Feedback(string msg){feedback=msg;feedbackUntil=Time.unscaledTime+6;}
        static void SelectModel(bool turbo){
            prop=turbo;
            var f=CurrentReport();
            marked=(f.bits>>4)!=0;
            if(marked){mark=new Vector3(f.x,0,f.z);height=f.y;km=f.w/1000;pace=f.a.x;turn=(f.bits&2)!=0?-1:1;}
            else{height=3000;km=10;pace=160;turn=1;}
            picking=dirty=confirm=false;
            feedbackUntil=0;
        }
        internal static void PatrolInput(){
            FactionHQ hq=null;
            if(ActiveWorld)GameManager.GetLocalHQ(out hq);
            if(mapHQ!=hq || !hq && panel){
                mapHQ=hq;mapHintUntil=0;retryAt=0;blockedUntil=0;
                panel=marked=dirty=picking=confirm=false;
                reportTimes[0]=reportTimes[1]=0;
            }
            if(!MapOpen){picking=panel=confirm=false;return;}
            if(!mapHQ||!picking||!TankerMfd.Open)return;
            if(Input.GetMouseButtonDown(1)||Input.GetKeyDown(KeyCode.Escape)){
                picking=false;blockedUntil=Time.unscaledTime+.15f;return;
            }
            if(Input.GetMouseButtonDown(0)&&!PanelRect.Contains(new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y)/Scale)
                &&DynamicMap.i.TryGetCursorCoordinates(out var spot)){
                mark=spot.AsVector3();mark.y=0;
                dirty=marked=true;picking=confirm=false;blockedUntil=Time.unscaledTime+.15f;feedbackUntil=0;
            }
        }
        static void SendOrder(bool back){
            confirm=picking=false;
            if(FamilyNet.Authority){
                string result=Order(mapHQ,prop,new Vector3(mark.x,height,mark.z),km*1000,pace,turn,back);
                Feedback(result);
                if(result=="LAUNCH ACCEPTED"||result=="ORBIT UPDATED"||result=="WAITING FOR AI SLOT"||back)dirty=false;
                return;
            }
            if(!GameManager.GetLocalAircraft(out Aircraft a)||!LocalPilot(a)){Feedback("ENTER AN AIRCRAFT FIRST");return;}
            if(Time.time<retryAt){Feedback("WAIT A MOMENT AND RETRY");return;}
            retryAt=Time.time+1.1f;
            FamilyNet.Send(a,new FamilyFrame{op=Op.PatrolOrder,bits=(prop?1u:0)|(turn<0?2u:0)|(back?4u:0),
                x=mark.x,y=height,z=mark.z,w=km*1000,a=new Vector3(pace,0,0)},true);
            Feedback("AWAITING HOST");
        }
        static void Box(Rect r,Color c){
            r.position+=origin;
            chart.Quad(r,c);
        }
        const TextAnchor Mid=TextAnchor.MiddleCenter,Right=TextAnchor.MiddleRight;
        static void TextAt(Rect r,string s,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool instrument=false){
            r.position+=origin;
            chart.Label(r,s,size,color,align,instrument);
        }
        static void Stroke(float x,float y,float u,float v,Color color,float width=1.5f){
            chart.Stroke(origin+new Vector2(x,y),origin+new Vector2(u,v),color,width);
        }
        static void Border(Rect r,Color color,float w=1){
            Box(new Rect(r.x,r.y,r.width,w),color);Box(new Rect(r.x,r.yMax-w,r.width,w),color);
            Box(new Rect(r.x,r.y,w,r.height),color);Box(new Rect(r.xMax-w,r.y,w,r.height),color);
        }
        static bool Hit(Rect r,bool enabled=true){
            if(!enabled||!click||!r.Contains(mouse-origin))return false;
            click=false;blockedUntil=Time.unscaledTime+.12f;return true;
        }
        static bool Key(Rect r,string s,bool selected=false,bool enabled=true){
            bool hover=enabled&&r.Contains(mouse-origin);
            Box(r,!enabled?dark:hover?hoverFill:selected?activeFill:keyFill);
            Border(r,!enabled?rule:hover?white:selected?green:keyEdge,selected?1.5f:1);
            TextAt(r,s,16,!enabled?inactive:hover?white:selected?green:ink,Mid);
            return Hit(r,enabled);
        }
        static bool Nudge(float x,int y,int sign,bool enabled){
            var r=new Rect(x,y,38,33);
            bool hot=enabled&&r.Contains(mouse-origin);
            if(hot)Box(r,hoverFill);
            var c=enabled?(hot?white:green):inactive;
            float tip=x+19+sign*3;
            Stroke(tip-sign*6,y+10,tip,y+16,c,2);
            Stroke(tip,y+16,tip-sign*6,y+22,c,2);
            return Hit(r,enabled);
        }
        static void Adjust(int y,string label,ref float value,int min,int max,int step,string unit){
            TextAt(new Rect(15,y,116,33),label,16,ink);
            Box(new Rect(133,y+2,151,29),well);
            bool down=Nudge(133,y,-1,value>min);
            bool up=Nudge(246,y,1,value<max);
            if(down||up){value=Mathf.Clamp(value+(up?step:-step),min,max);dirty=true;confirm=false;feedbackUntil=0;}
            TextAt(new Rect(166,y,85,33),unit=="m/s"?RefuelSpeed.Air(value):$"{value:0} {unit}",16,white,Mid,true);
        }
        static string PhaseName(Phase p)=>p switch {
            Phase.Waiting=>"Queued",Phase.None=>"Off station",Phase.Hangar=>"In hangar",Phase.Departure=>"Departing",
            Phase.Transit=>"En route",Phase.Orbit=>"On station",Phase.Serving=>"Refuelling",
            Phase.Defending=>"Evading",Phase.Regroup=>"Regrouping",Phase.Recall=>"Returning",
            Phase.Reserve=>"RTB - fuel",Phase.Damage=>"RTB - damage",_=>"Landing"
        };
        static void Airframe(float x,float y,Color c){
            Stroke(x,y-11,x,y+10,c,3);
            for(int i=-1;i<=1;i+=2){
                Stroke(x,y-4,x+i*12,y+1,c,3);
                Stroke(x+i*6,y-4,x+i*6,y+1,c,2);
                Stroke(x,y+6,x+i*5,y+9,c,2);
            }
        }

        static readonly HarmonyLib.AccessTools.FieldRef<DynamicMap,UnityEngine.UI.Image> Background=
            HarmonyLib.AccessTools.FieldRefAccess<DynamicMap,UnityEngine.UI.Image>("mapBackground");
        static readonly Vector3[] corners=new Vector3[4];
        static Rect viewport,liveTag;
        static string liveName;
        static void Segment(Vector2 a,Vector2 b,Color c,float width=2){
            Vector2 v=b-a;
            float enter=0,leave=1;
            bool Within(float start,float delta,float min,float max){
                if(Mathf.Abs(delta)<.0001f)return start>=min&&start<=max;
                float l=(min-start)/delta,h=(max-start)/delta;
                enter=Mathf.Max(enter,Mathf.Min(l,h));leave=Mathf.Min(leave,Mathf.Max(l,h));
                return enter<leave;
            }
            if(Within(a.x,v.x,viewport.xMin,viewport.xMax)&&Within(a.y,v.y,viewport.yMin,viewport.yMax))
                chart.Stroke(a+v*enter,a+v*leave,c,width);
        }
        static void Ring(Vector3 center,float radius,Color color,FamilyFrame report,bool preview){
            var map=DynamicMap.i;
            if(!map.iconLayer)return;
            var layer=map.iconLayer.transform;
            var canvas=layer.GetComponentInParent<Canvas>();
            if(!canvas)return;
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var background=Background(map);
            if(!background)return;
            background.rectTransform.GetWorldCorners(corners);
            var low=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);
            var high=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
            viewport=Rect.MinMaxRect((low.x+2)/Scale,(Screen.height-high.y+2)/Scale,(high.x-2)/Scale,(Screen.height-low.y-2)/Scale);
            Vector2 At(Vector3 v){
                var screen=RectTransformUtility.WorldToScreenPoint(camera,layer.TransformPoint(new Vector3(v.x,v.z,0)*map.mapDisplayFactor));
                return new Vector2(screen.x,Screen.height-screen.y)/Scale;
            }
            var o=At(center);
            float r=(At(center+Vector3.right*radius)-o).magnitude;
            if(r<2||r>5000)return;
            int steps=Mathf.Clamp(Mathf.RoundToInt(r*.48f),36,256);
            steps=(steps+3)/4*4;
            for(int i=0;i<steps;i++){
                float a=i*2*Mathf.PI/steps,b=(i+(preview?.57f:1.003f))*2*Mathf.PI/steps;
                Segment(o+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,o+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*r,color,1.65f);
                if(r>46&&i%(steps/2)==steps/4){
                    var normal=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    var tip=o+normal*r;
                    var tail=tip-new Vector2(-normal.y,normal.x)*10*(preview?turn:(report.bits&2)!=0?-1:1);
                    Segment(tip,tail+normal*4.5f,color,2.5f);
                    Segment(tip,tail-normal*4.5f,color,2.5f);
                }
            }
            if(!preview&&report.other==1){
                var pos=At(report.b*100);
                Segment(pos,o,new Color(color.r,color.g,color.b,.56f),1);
                if(viewport.Contains(pos))Box(new Rect(pos.x-4,pos.y-4,8,8),color);
            }
            Segment(o-Vector2.right*8,o+Vector2.right*8,color);
            Segment(o-Vector2.up*8,o+Vector2.up*8,color);
            var tag=new Rect(o.x-61,o.y+(preview?-34:11),122,23);
            if(preview&&tag.Overlaps(liveTag))tag.y=liveTag.yMin-29;
            if(tag.Overlaps(PanelRect)||!viewport.Contains(tag.min)||!viewport.Contains(tag.max))return;
            string label=(preview?"SET":prop?"KC-75T":"KC-75")+$"  {radius/1000:0} km";
            if(!preview){liveTag=tag;liveName=label;return;}
            Box(tag,new Color(0,0,0,.69f));TextAt(tag,label,15,color,TextAnchor.MiddleCenter,true);
        }
        // Point to the actual free MFD slot, including right-side layouts.
        static string FuelHint(){
            if(Time.unscaledTime>mapAt&&GameManager.playerInput!=null){
                mapAt=Time.unscaledTime+1;
                radial=LiftControl.Mapping(GameManager.playerInput,"Radial Menu");
            }
            return radial=="Radial Menu"?"Radial Menu  >  hold REFUEL 0.4 s":$"Radial [{radial}]  >  hold REFUEL 0.4 s";
        }
        static bool ShowHint(){
            var key=TankerMfd.KeyBounds();
            if(key.width<1||key.height<1)return false;
            if(mapHintUntil==0)mapHintUntil=Time.unscaledTime+8;
            float scale=Scale;
            var cursor=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
            if(Time.unscaledTime>mapHintUntil&&!key.Contains(cursor))return false;
            float w=264,h=52;
            float x=TankerMfd.Anchor(scale,w);
            float y=Mathf.Clamp(key.center.y/scale-h*.5f,3,Screen.height/scale-h-3);
            if(!chart)chart=PatrolCanvas.Create();
            if(!chart.gameObject.activeSelf)chart.gameObject.SetActive(true);
            chart.Begin(scale);
            origin=Vector2.zero;
            Box(new Rect(x,y,w,h),dark);
            Border(new Rect(x,y,w,h),keyEdge);
            TextAt(new Rect(x+10,y+3,w-20,22),"TNK   Tanker orbit",16,green);
            TextAt(new Rect(x+10,y+25,w-20,22),FuelHint(),15,ink);
            chart.Flush();
            return true;
        }
        internal static void PatrolPanel(){
            if(!MapOpen||!mapHQ||!TankerMfd.Open){
                picking=panel=confirm=false;
                if(MapOpen&&mapHQ&&ShowHint())return;
                if(chart && chart.gameObject.activeSelf)chart.gameObject.SetActive(false);
                return;
            }
            if(!panel){SelectModel(prop);panel=true;mapHintUntil=-1;}
            if(!chart)chart=PatrolCanvas.Create();
            if(!chart.gameObject.activeSelf)chart.gameObject.SetActive(true);
            mouse=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y)/Scale;
            click=Input.GetMouseButtonDown(0) && Time.unscaledTime>blockedUntil;
            origin=Vector2.zero;
            chart.Begin(Scale);
            try{
                var rect=PanelRect;
                var report=CurrentReport();
                var phase=(Phase)(report.bits>>4);
                bool waiting=phase==Phase.Waiting;
                bool exists=phase!=Phase.None,back=(report.bits&4)!=0;
                if(exists&&!dirty&&!picking){
                    marked=true;mark=new Vector3(report.x,0,report.z);height=report.y;km=report.w/1000;pace=report.a.x;turn=(report.bits&2)!=0?-1:1;
                }
                liveTag=default;liveName=null;
                if(exists)Ring(new Vector3(report.x,0,report.z),report.w,cyan,report,false);
                if(picking&&DynamicMap.i.TryGetCursorCoordinates(out var cursor))Ring(cursor.AsVector3(),km*1000,gold,report,true);
                else if(marked&&dirty)Ring(mark,km*1000,gold,report,true);
                if(liveName!=null){
                    Box(liveTag,new Color(0,0,0,.69f));TextAt(liveTag,liveName,15,cyan,TextAnchor.MiddleCenter,true);
                }
                origin=rect.position;
                try{
                    Box(new Rect(0,0,300,rect.height),dark);
                    Border(new Rect(0,0,300,rect.height),keyEdge);
                    Box(new Rect(1,1,298,38),header);
                    Airframe(26,20,ink);
                    TextAt(new Rect(48,0,204,39),"Tanker orbit",21,white);
                    var close=new Rect(258,2,40,36);
                    if(close.Contains(mouse-origin))Box(close,hoverFill);
                    Stroke(273,15,283,25,ink,2);Stroke(283,15,273,25,ink,2);
                    if(Hit(close)){TankerMfd.Close();panel=picking=false;return;}
                    bool jet=Key(new Rect(14,49,133,33),"KC-75  Jet",!prop);
                    bool turboprop=Key(new Rect(153,49,133,33),"KC-75T  Prop",prop);
                    if((jet&&prop)||(turboprop&&!prop))SelectModel(turboprop);
                    bool msg=Time.unscaledTime<feedbackUntil;
                    var stateColor=waiting||back||phase==Phase.Defending?gold:exists?green:dim;
                    TextAt(new Rect(15,88,120,24),PhaseName(phase),16,stateColor);
                    if(report.other!=0){
                        TextAt(new Rect(125,88,159,24),$"Fuel  {report.a.y:0.0} t",15,ink,Right,true);
                        TextAt(new Rect(15,112,271,22),$"ALT {report.b.y*100:0} m   SPD {RefuelSpeed.Air(report.a.z)}",15,dim,TextAnchor.MiddleLeft,true);
                    }else{
                        TextAt(new Rect(15,112,270,22),waiting?"Waiting for a free AI slot":exists?"Awaiting departure":"Select a point on the map",15,dim);
                    }
                    Box(new Rect(14,143,272,1),rule);
                    Adjust(151,"Altitude ASL",ref height,1500,8500,500,"m");
                    Adjust(187,"Radius",ref km,6,24,1,"km");
                    Adjust(223,"Speed",ref pace,120,prop?180:215,5,"m/s");
                    TextAt(new Rect(15,261,109,31),"Turn",16,ink);
                    bool toLeft=Key(new Rect(133,262,73,30),"Left",turn<0);
                    bool toRight=Key(new Rect(211,262,73,30),"Right",turn>0);
                    if((toLeft&&turn>0)||(toRight&&turn<0)){
                        turn=-turn;dirty=true;confirm=false;feedbackUntil=0;
                    }
                    Box(new Rect(14,303,272,1),rule);
                    if(Key(new Rect(14,315,129,34),picking?"Cancel":marked?"Move centre":"Pick centre",picking,!back)){
                        picking=!picking;confirm=false;feedbackUntil=0;
                    }
                    if(marked&&!picking){
                        TextAt(new Rect(145,309,139,23),$"{Mathf.Abs(mark.x)/1000:0.0} km {(mark.x<0?"W":"E")}",15,dim,Right,true);
                        TextAt(new Rect(145,330,139,23),$"{Mathf.Abs(mark.z)/1000:0.0} km {(mark.z<0?"S":"N")}",15,dim,Right,true);
                    }else TextAt(new Rect(145,315,139,34),picking?"Click on map":"No centre set",15,picking?gold:dim,Right);
                    bool ready=marked&&!picking&&!back&&(!exists||dirty);
                    if(Key(new Rect(14,362,160,36),exists?"Apply changes":"Request tanker",ready,ready))SendOrder(false);
                    if(Key(new Rect(181,362,105,36),confirm?"Confirm":waiting?"Cancel":"Return",confirm,exists&&!back)){
                        if(confirm)SendOrder(true);else{confirm=true;feedbackUntil=0;}
                    }
                    if(!msg&&!confirm&&!exists)TextAt(new Rect(6,400,288,26),FuelHint(),14,dim,Mid);
                    if(msg||confirm)TextAt(new Rect(6,401,288,28),confirm?(waiting?"Cancel queued tanker?":"Return to base?"):feedback,14,gold,Mid);

                }finally{origin=Vector2.zero;}
            }finally{chart.Flush();}
        }
    }
}
