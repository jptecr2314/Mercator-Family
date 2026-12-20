using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NuclearOption.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JP.MercatorVtol
{
    // A single sortie, chosen in the hangar. Never assign the preview choice
    // to an AI transport or inject a weapon into the donor's cargo stations.
    internal static class DorsalMenu
    {
        const string Name="Mercator dorsal transport";
        static readonly string[] Types={"SmallFighter1","Fighter1","JP_FS20_A","JP_FS20_AHS",
            "JP_FS20_CTOL","JP_FS20_CHS","JP_FS20_T","JP_FS20_NA",DorsalRack.Hammerhead};
        static Player pilot;
        static AircraftDefinition pending;
        static float until;

        internal static void Install(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(LoadoutSelector),"AssignAircraft"),
                postfix:new HarmonyMethod(typeof(DorsalMenu),nameof(Show)));
            h.Patch(AccessTools.Method(typeof(LoadoutSelector),"UpdateWeapons"),
                prefix:new HarmonyMethod(typeof(DorsalMenu),nameof(CheckDeck)));
            h.Patch(AccessTools.Method(typeof(AircraftSelectionMenu),"FlyAircraft"),
                prefix:new HarmonyMethod(typeof(DorsalMenu),nameof(Depart)));
            h.Patch(AccessTools.Method(typeof(Player),"SetAircraft"),
                postfix:new HarmonyMethod(typeof(DorsalMenu),nameof(Spawn)));
        }

        // Release the saddles before the game's gross-weight callback runs.
        static void CheckDeck(Aircraft ___aircraft,List<WeaponSelector> ___weaponSelectors,Transform ___backgroundTransform)
        {
            if(!___aircraft || ___aircraft.definition.jsonKey!=Mercator.Key ||
               !___aircraft.TryGetComponent<DorsalRack>(out var rack) || !___backgroundTransform)return;
            var frame=___backgroundTransform.Find(Name);
            if(frame)Reserve(rack,frame.GetComponentInChildren<TMP_Dropdown>(true),___weaponSelectors);
        }

        static void Reserve(DorsalRack rack,TMP_Dropdown option,List<WeaponSelector> selectors)
        {
            if(!option || option.options.Count==0)return;
            bool radar=selectors.Any(s=>s.GetValue()?.jsonKey=="Radar_CJ1");
            if(radar)
            {
                rack.Load(null);
                option.Hide();
                option.SetValueWithoutNotify(0);
            }
            option.options[0].text=radar?"Dorsal   /   AESA radar":"Dorsal   /   None";
            option.interactable=!radar;
            option.RefreshShownValue();
        }

        static void Show(LoadoutSelector __instance, Aircraft ___aircraft, Transform ___backgroundTransform, TMP_Dropdown ___liveryDropdown,List<WeaponSelector> ___weaponSelectors)
        {
            var strip=___backgroundTransform;
            if(!strip)return;
            var old=strip.Find(Name);
            if(old){old.gameObject.SetActive(false);old.name+=" retired";Object.Destroy(old.gameObject);}
            if(GameManager.gameState!=GameState.SinglePlayer || !___aircraft || ___aircraft.definition.jsonKey!=Mercator.Key ||
                !___liveryDropdown || ___aircraft.networked)return;

            var choices=Encyclopedia.i.aircraft.Where(d=>d && d.unitPrefab && d.mass>0 && Types.Contains(d.jsonKey))
                .OrderBy(d=>System.Array.IndexOf(Types,d.jsonKey)).ToList();
            if(choices.Count==0)return;
            var rack=___aircraft.GetComponent<DorsalRack>() ?? ___aircraft.gameObject.AddComponent<DorsalRack>();
            var frame=new GameObject(Name,typeof(RectTransform),typeof(LayoutElement));
            frame.transform.SetParent(strip,false);
            frame.transform.SetAsFirstSibling();
            var le=frame.GetComponent<LayoutElement>();
            le.minWidth=166; le.preferredWidth=205;
            var option=Object.Instantiate(___liveryDropdown,frame.transform,false);
            option.name="Dorsal";
            option.onValueChanged=new TMP_Dropdown.DropdownEvent();
            var rect=(RectTransform)option.transform;
            rect.anchorMin=new Vector2(0,.5f); rect.anchorMax=new Vector2(1,.5f);
            rect.pivot=new Vector2(.5f,.5f);
            rect.anchoredPosition=Vector2.zero; rect.sizeDelta=new Vector2(-8,46);
            option.captionText.enableAutoSizing=true;
            option.captionText.fontSizeMin=12; option.captionText.fontSizeMax=19;
            option.itemText.enableAutoSizing=true;
            option.itemText.fontSizeMin=12; option.itemText.fontSizeMax=18;
            option.ClearOptions();
            var labels=new List<string>{"Dorsal   /   None"};
            labels.AddRange(choices.Select(d=>d.jsonKey==DorsalRack.Hammerhead
                ? $"4× {d.code} Hammerhead  +{DorsalRack.DryMass(d)*.001f:F1} t"
                : $"Dorsal   /   {d.code}   +{d.mass*.001f:F1} t"));
            option.AddOptions(labels);
            option.SetValueWithoutNotify(choices.IndexOf(rack.Payload)+1);
            option.interactable=true;
            option.gameObject.SetActive(true);
            Reserve(rack,option,___weaponSelectors);
            option.onValueChanged.AddListener(i=>{
                if(!rack || !__instance)return;
                rack.Load(i==0?null:choices[i-1]);
                option.SetValueWithoutNotify(choices.IndexOf(rack.Payload)+1);
                __instance.UpdateWeapons(false);
            });
        }

        static void Depart(Aircraft ___previewAircraft,Player ___localPlayer)
        {
            pending=null; pilot=null;
            if(GameManager.gameState!=GameState.SinglePlayer || !___previewAircraft ||
                !___previewAircraft.TryGetComponent<DorsalRack>(out var rack) || !rack.Payload)return;
            pending=rack.Payload; pilot=___localPlayer; until=Time.realtimeSinceStartup+30;
        }

        static void Spawn(Player __instance,Aircraft __0)
        {
            if(!pending || !pilot || __instance!=pilot)return;
            var type=pending;
            pending=null; pilot=null;
            if(!__0 || __0.definition.jsonKey!=Mercator.Key || Time.realtimeSinceStartup>until ||
                GameManager.gameState!=GameState.SinglePlayer)return;
            var rack=__0.gameObject.AddComponent<DorsalRack>();
            rack.Load(type);
        }
    }
}
