using System;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Keep the flight model, service gates and radio identifiers in SI.
    // Only the receiving player's instruments know their preferred units.
    internal static class RefuelSpeed
    {
        internal static string Air(float mps)=>UnitConverter.SpeedReading(mps);
        internal static string Relative(float mps){
            bool metric=PlayerSettings.unitSystem==0;
            float value=mps*(metric?3.6f:1.94384f);
            return value.ToString("+0.0;-0.0;0.0")+(metric?"km/h":"kt");
        }

        // Radio messages and older optional Buddy builds supply preformatted
        // text. Match a speed token only. Never reinterpret a fuel flow (KG/S).
        static readonly System.Text.RegularExpressions.Regex token=new(
            @"(?<![\w.,])([+-]?[0-9]+(?:[.,][0-9]+)?) [Mm]/[Ss]\b");
        internal static string Message(string value){
            if(string.IsNullOrEmpty(value)||value.IndexOf("m/s",StringComparison.OrdinalIgnoreCase)<0)return value;
            return token.Replace(value,m=>{
                string number=m.Groups[1].Value.Replace(',','.');
                if(!float.TryParse(number,System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,out float mps))return m.Value;
                return number.IndexOf('.')>=0||number[0]=='+'||number[0]=='-'?Relative(mps):Air(mps);
            });
        }
    }

    [DefaultExecutionOrder(9800)]
    public sealed class RefuelHud : MonoBehaviour
    {
        public static bool Active { get; private set; }
        static readonly string[] Stations={"L IN","L OUT","R IN","R OUT","BOOM"};
        Aircraft plane;
        TMP_Text source,readout;
        float refresh;
        KCHose measured;
        Aircraft partner;
        Vector2 correction;

        internal static void Install(Harmony h){
            h.Patch(AccessTools.Method(typeof(FuelGauge),"Initialize"),postfix:new HarmonyMethod(typeof(RefuelHud),nameof(Legacy)));
            h.Patch(AccessTools.Method(typeof(PhysicalFuelGauge),"Initialize"),postfix:new HarmonyMethod(typeof(RefuelHud),nameof(Physical)));
            Active=true;
        }
        static void Legacy(FuelGauge __instance,Aircraft __0,TextMeshProUGUI ___fuelLabel)=>Bind(__instance,__0,___fuelLabel);
        static void Physical(PhysicalFuelGauge __instance,Aircraft __0,TextMeshPro ___fuelLabel)=>Bind(__instance,__0,___fuelLabel);
        static void Bind(Component gauge,Aircraft a,TMP_Text label){
            var hud=gauge.GetComponent<RefuelHud>();
            if(!hud)hud=gauge.gameObject.AddComponent<RefuelHud>();
            hud.Hide();hud.plane=a;hud.source=label;
        }

        void Hide(){
            if(readout)readout.gameObject.SetActive(false);
            measured=null;partner=null;refresh=0;
        }
        void OnDisable()=>Hide();
        void OnDestroy(){if(readout)Destroy(readout.gameObject);}

        // Direction is the correction requested from the pilot, not the sign
        // of the receiver's measured displacement on the separate radar page.
        static string Move(float error,string negative,string positive){
            if(Mathf.Abs(error)<.045f)return "";
            return (error<0?negative:positive)+" "+Mathf.Abs(error).ToString(Mathf.Abs(error)<1?"0.00":"0.0");
        }
        string Guidance(){
            if(!KCService.Instruments(plane,out var unit,out var arm,out var receiver,out bool tanker)
              ||arm.target!=receiver||!arm.head||!arm.Extended||!KCService.Cleared(unit,receiver)){
                measured=null;
                return KCBridge.HudText(plane);
            }
            int index=Array.IndexOf(unit.arms,arm);
            if(index<0||index>=Stations.Length)return KCBridge.HudText(plane);
            string role=tanker?"TX":KCService.ReceiverMode(plane);
            var error=arm.MeasureTip(receiver,arm.ProbeTip,out float gap,out float closing,out bool fast);
            if(measured!=arm||partner!=receiver){
                measured=arm;partner=receiver;correction=-error;
            }
            string station=role+"  "+Stations[index];
            if(arm.HoldingContact&&!arm.Flowing)return $"{station}  HOLD\n+{arm.SessionKg:0} KG";
            if(arm.Flowing){
                // A pump slice has its own simulated duration. HUD frame timing
                // and network snapshots cannot provide an instantaneous rate.
                string flow=!FamilyNet.Client&&arm.FlowRate>0?$"{arm.FlowRate:0.0} KG/S":"FLOW";
                string detail=tanker?$"{unit.Delivered:0} KG TOTAL":$"{KCTransfer.FreeSpace(receiver):0} KG TO FULL";
                return $"{station}  {flow}\n+{arm.SessionKg:0} KG   {detail}";
            }
            if(tanker)return KCService.Readout(plane);
            correction=Vector2.Lerp(correction,-error,.6f);
            string lateral=Move(correction.x,"LEFT","RIGHT"),vertical=Move(correction.y,"DOWN","UP");
            string aim=(lateral+"  "+vertical).Trim();
            bool overshot=!arm.Boom&&gap<-.16f;
            string cue=KCService.TrimCue(plane)??(overshot?"FALL BACK":fast?"MATCH SPEED":aim.Length!=0?aim:arm.Boom||arm.InBasket?"HOLD STEADY":"CLOSE SLOWLY");
            string separator=station.Length+cue.Length>22?"\n":"  ";
            return $"{station}{separator}{cue}\nGAP {gap:0.0} M  {RefuelSpeed.Relative(closing)}";
        }

        // Keep the station and navigation on separate lines. The radial menu
        // and tactical page keep their full names and numeric readouts.
        static string Compact(string text){
            text=RefuelSpeed.Message(text).Replace("   /   ","  ").Replace("JOIN LEFT INNER","L IN")
                .Replace("JOIN RIGHT INNER","R IN").Replace("JOIN LEFT OUTER","L OUT")
                .Replace("JOIN RIGHT OUTER","R OUT").Replace("JOIN BOOM","BOOM")
                .Replace("   ","  ");
            int bearing=text.IndexOf("  BRG ",StringComparison.Ordinal);
            if(bearing>0&&text.IndexOf('\n')>bearing)
                text=text.Substring(0,bearing).TrimEnd()+"\n"+text.Substring(bearing).TrimStart();
            return text;
        }

        void Draw(string text){
            bool screen=source is TextMeshProUGUI;
            if(!readout){
                var obj=new GameObject("AAR Guidance",typeof(RectTransform));
                obj.layer=source.gameObject.layer;
                obj.transform.SetParent(source.transform.parent,false);
                readout=screen?(TMP_Text)obj.AddComponent<TextMeshProUGUI>():obj.AddComponent<TextMeshPro>();
                readout.raycastTarget=false;
                readout.richText=false;
                readout.alignment=TextAlignmentOptions.TopLeft;
                readout.textWrappingMode=TextWrappingModes.Normal;
                readout.overflowMode=TextOverflowModes.Overflow;
                readout.enableAutoSizing=true;
            }
            if(readout.font!=source.font)readout.font=source.font;
            if(readout.fontSharedMaterial!=source.fontSharedMaterial)readout.fontSharedMaterial=source.fontSharedMaterial;
            readout.fontStyle=source.fontStyle;
            var basis=source.rectTransform;
            var box=readout.rectTransform;
            float em=source.fontSize*(screen?1f:.1f);
            box.localRotation=basis.localRotation;
            box.localScale=basis.localScale;
            box.pivot=new Vector2(0,1);
            // The endurance timer, range, stores and countermeasures occupy
            // the entire area below FUEL. Reflect the label about the gauge's
            // centre, then reserve three lines clear of the full-scale pointer.
            // End the text by the arc instead of extending inwards over the
            // rotating pitch ladder. Both HUDs use the label's own text units.
            box.sizeDelta=new Vector2(em*12.2f,em*3.35f);
            Vector3 offset=basis.localRotation*Vector3.Scale(basis.localScale,new Vector3(-em*10.9f,em*3.7f,0));
            Vector3 anchor=basis.localPosition;
            anchor.y=-anchor.y;
            box.localPosition=anchor+offset;
            readout.fontSizeMin=.72f*source.fontSize;
            readout.fontSizeMax=.94f*source.fontSize;
            readout.color=source.color;
            readout.text=Compact(text);
            if(!readout.gameObject.activeSelf)readout.gameObject.SetActive(true);
        }
        void LateUpdate(){
            if(!source||!source.isActiveAndEnabled||!plane||Time.timeScale<=0){
                if(readout&&readout.gameObject.activeSelf)Hide();
                return;
            }
            if(readout&&readout.gameObject.activeSelf)readout.color=source.color;
            if(Time.time<refresh)return;
            refresh=Time.time+.08f;
            string text=KCService.LocalPilot(plane)?Guidance():null;
            if(string.IsNullOrWhiteSpace(text) && plane.definition==Gunship.Definition &&
                GameManager.IsLocalAircraft(plane) && plane.TryGetComponent<FlightPanel>(out var panel))
                text=panel.Cue();
            if(string.IsNullOrWhiteSpace(text)){
                if(readout&&readout.gameObject.activeSelf)Hide();
                return;
            }
            Draw(text);
        }
    }
}
