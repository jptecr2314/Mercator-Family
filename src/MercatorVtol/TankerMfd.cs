using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JP.MercatorVtol
{
    // Register a page in the game's own MFD. Never replace a populated slot.
    internal static class TankerMfd
    {
        static readonly AccessTools.FieldRef<VirtualMFD,List<Button>> LeftButtons=AccessTools.FieldRefAccess<VirtualMFD,List<Button>>("leftButtons");
        static readonly AccessTools.FieldRef<VirtualMFD,List<Button>> RightButtons=AccessTools.FieldRefAccess<VirtualMFD,List<Button>>("rightButtons");
        static readonly AccessTools.FieldRef<VirtualMFD,List<MFDScreen>> LeftPages=AccessTools.FieldRefAccess<VirtualMFD,List<MFDScreen>>("leftScreens");
        static readonly AccessTools.FieldRef<VirtualMFD,List<MFDScreen>> RightPages=AccessTools.FieldRefAccess<VirtualMFD,List<MFDScreen>>("rightScreens");
        static readonly Vector3[] edges=new Vector3[4];
        static MFDScreen page;
        static Button key;
        static bool left;
        internal static bool Open=>page&&page.isActive&&page.displayPanel.activeInHierarchy&&page.virtualMFD;
        internal static void Install(Harmony harmony){
            harmony.Patch(AccessTools.Method(typeof(VirtualMFD),"SetupButtons"),
                prefix:new HarmonyMethod(typeof(TankerMfd),nameof(Attach)){priority=Priority.Last});
            harmony.Patch(AccessTools.Method(typeof(VirtualMFD),"VirtualMFD_onMapMinimized"),
                prefix:new HarmonyMethod(typeof(TankerMfd),nameof(Minimize)));
        }
        static void Attach(VirtualMFD __instance){
            if(page&&page.virtualMFD==__instance)return;
            if(!Bind(__instance,true,LeftButtons(__instance),LeftPages(__instance)))
                Bind(__instance,false,RightButtons(__instance),RightPages(__instance));
        }
        static bool Bind(VirtualMFD owner,bool side,List<Button> buttons,List<MFDScreen> pages){
            if(buttons==null||pages==null)return false;
            for(int i=0;i<buttons.Count;i++){
                var b=buttons[i];
                if(!b||i<pages.Count&&pages[i])continue;
                var label=b.GetComponentInChildren<TextMeshProUGUI>(true);
                if(!label)continue;
                string name=label.text?.Trim();
                if(!string.IsNullOrEmpty(name)&&name!="-"&&name!="–")continue;

                var highlight=b.transform.Find("Highlight")?.GetComponent<Image>();
                if(!highlight||b.onClick.GetPersistentEventCount()!=1)continue;
                var holder=new GameObject("TNK",typeof(RectTransform));
                holder.transform.SetParent(owner.transform,false);
                var screen=holder.AddComponent<MFDScreen>();
                screen.shortName="TNK";screen.virtualMFD=owner;screen.label=label;screen.aircraftOnly=false;
                screen.displayPanel=new GameObject("Tanker orbit",typeof(RectTransform));
                screen.displayPanel.transform.SetParent(holder.transform,false);
                screen.displayPanel.SetActive(false);
                screen.highlight=highlight;
                screen.highlight.enabled=false;
                while(pages.Count<=i)pages.Add(null);
                pages[i]=screen;
                left=side;page=screen;key=b;
                b.enabled=true;b.interactable=true;
                return true;
            }
            return false;
        }
        static void Minimize(VirtualMFD __instance){
            if(page&&page.virtualMFD==__instance&&page.isActive)Close();
        }
        internal static void Close(){
            if(!page||!page.isActive||!key||!page.virtualMFD)return;
            if(left)page.virtualMFD.PressLeftButton(key);
            else page.virtualMFD.PressRightButton(key);
        }
        internal static Rect KeyBounds(){
            if(!key)return default;
            ((RectTransform)key.transform).GetWorldCorners(edges);
            var canvas=key.GetComponentInParent<Canvas>()?.rootCanvas;
            var cam=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            var a=RectTransformUtility.WorldToScreenPoint(cam,edges[0]);
            var b=RectTransformUtility.WorldToScreenPoint(cam,edges[2]);
            return Rect.MinMaxRect(a.x,Screen.height-b.y,b.x,Screen.height-a.y);
        }
        internal static float Anchor(float scale,float width){
            var k=KeyBounds();
            // Use the outer MFD bay where there is room. On narrow displays
            // unfold towards the map, keeping the physical soft keys accessible.
            float outer=left?k.xMin/scale-width-8:k.xMax/scale+8;
            if(outer>=3&&outer+width<=Screen.width/scale-3)return outer;
            return left?k.xMax/scale+8:k.xMin/scale-width-8;
        }
    }
}
