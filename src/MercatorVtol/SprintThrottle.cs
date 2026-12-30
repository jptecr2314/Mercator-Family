using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Keep the transport HUD. Only its throttle gauge borrows the Ifrit's
    // calibrated scale. The lever and the four engines never see display inputs.
    public sealed class SprintThrottle : MonoBehaviour
    {
        static readonly FieldInfo Pivot=AccessTools.Field(typeof(ThrottleGauge),"throttleBoundaryPivot");
        static readonly FieldInfo LegacyRegion=AccessTools.Field(typeof(ThrottleGauge),"currentRegion");
        readonly ControlInputs display=new ControlInputs();
        Aircraft plane;
        Component gauge;
        SprintExhaust[] drives;
        Transform divider;
        Array originalRegions;
        bool original;

        // The cargo HUD has a single line. The Ifrit has two short ticks,
        // a different pivot radius and the fill behind the ticks.
        static readonly AccessTools.FieldRef<PhysicalThrottleGauge,Transform> PhysicalPivot=AccessTools.FieldRefAccess<PhysicalThrottleGauge,Transform>("throttleBoundaryPivot");
        static readonly AccessTools.FieldRef<PhysicalThrottleGauge,MeshRenderer> Boundary=AccessTools.FieldRefAccess<PhysicalThrottleGauge,MeshRenderer>("throttleBoundaryRenderer");
        static readonly AccessTools.FieldRef<PhysicalThrottleGauge,MeshRenderer[]> Ticks=AccessTools.FieldRefAccess<PhysicalThrottleGauge,MeshRenderer[]>("detents");
        static readonly AccessTools.FieldRef<PhysicalThrottleGauge,MeshRenderer> Bar=AccessTools.FieldRefAccess<PhysicalThrottleGauge,MeshRenderer>("throttleBarRenderer");
        Transform stockPivot;
        MeshRenderer stockLine,primary;
        MeshRenderer[] stockTicks,marks;
        Vector3 stockBar;
        bool pivotActive;

        void BindDivider(PhysicalThrottleGauge target,PhysicalThrottleGauge donor)
        {
            stockPivot=PhysicalPivot(target);
            stockLine=Boundary(target);
            stockTicks=Ticks(target);
            stockBar=Bar(target).transform.localPosition;
            pivotActive=stockPivot.gameObject.activeSelf;
            if(!divider){
                divider=Instantiate(PhysicalPivot(donor),stockPivot.parent,false);
                var children=divider.GetComponentsInChildren<MeshRenderer>(true);
                marks=Ticks(donor).Select(t=>children.Single(x=>x.name==t.name)).ToArray();
                primary=marks.Single(x=>x.name==Boundary(donor).name);
            }
            stockPivot.gameObject.SetActive(false);
            PhysicalPivot(target)=divider;
            Boundary(target)=primary;
            Ticks(target)=marks;
            Bar(target).transform.localPosition=Bar(donor).transform.localPosition;
            divider.gameObject.SetActive(true);
        }

        void RestoreDivider(PhysicalThrottleGauge target)
        {
            divider.gameObject.SetActive(false);
            PhysicalPivot(target)=stockPivot;
            Boundary(target)=stockLine;
            Ticks(target)=stockTicks;
            Bar(target).transform.localPosition=stockBar;
            stockPivot.gameObject.SetActive(pivotActive);
        }


        internal static void Install(Harmony harmony)
        {
            var bind=new HarmonyMethod(typeof(SprintThrottle),nameof(Bind));
            var ready=new HarmonyMethod(typeof(SprintThrottle),nameof(Ready));
            harmony.Patch(AccessTools.Method(typeof(ThrottleGauge),"Initialize"),prefix:bind,postfix:ready);
            harmony.Patch(AccessTools.Method(typeof(PhysicalThrottleGauge),"Initialize"),prefix:bind,postfix:ready);
            harmony.Patch(AccessTools.Method(typeof(ThrottleGauge),"Show"),postfix:new HarmonyMethod(typeof(SprintThrottle),nameof(Visibility)));
        }

        static void Visibility(ThrottleGauge __instance,bool __0,Transform ___throttleBoundaryPivot)
        {
            if(___throttleBoundaryPivot && __instance.TryGetComponent<SprintThrottle>(out var c) && c.gauge==__instance)
                ___throttleBoundaryPivot.gameObject.SetActive(__0);
        }

        static void Bind(Component __instance,Aircraft __0,ref bool ___afterburner)
        {
            __instance.TryGetComponent<SprintThrottle>(out var c);
            var regions=AccessTools.Field(__instance.GetType(),"throttleRegions");
            if(c && c.gauge==__instance){
                ___afterburner=c.original;
                regions.SetValue(__instance,c.originalRegions);
                if(__instance is ThrottleGauge){
                    LegacyRegion.SetValue(__instance,null);
                    if(c.divider){
                        c.divider.gameObject.SetActive(false);
                        Pivot.SetValue(__instance,null);
                    }
                }
                if(__instance is PhysicalThrottleGauge target)c.RestoreDivider(target);
                c.enabled=false;
                c.gauge=null;
                c.plane=null;
                c.drives=null;
            }
            if(!__0 || !__0.definition || (__0.definition!=C75S.Definition && __0.definition!=X75.Definition))return;
            var donor=((AircraftDefinition)Encyclopedia.Lookup["Multirole1"]).aircraftParameters;
            var physical=donor.physicalHUDExtras.GetComponentInChildren<PhysicalThrottleGauge>(true);
            var scale=(PhysicalThrottleGauge.ThrottleRegion[])AccessTools.Field(typeof(PhysicalThrottleGauge),"throttleRegions").GetValue(physical);
            if(scale==null || scale.Length!=4)return;
            if(!c)c=__instance.gameObject.AddComponent<SprintThrottle>();

            c.original=___afterburner;
            c.originalRegions=(Array)regions.GetValue(__instance);
            c.gauge=__instance;
            c.plane=__0;
            c.enabled=true;
            ___afterburner=true;
            if(__instance is ThrottleGauge){
                var legacy=donor.HUDExtras.GetComponentInChildren<ThrottleGauge>(true);
                // Legacy regions cache percent. Instantiate private copies so the
                // live gauge cannot write into the donor or another aircraft.
                var source=(Array)regions.GetValue(legacy);
                var local=(Array)source.Clone();
                for(int i=0;i<source.Length;i++){
                    var item=source.GetValue(i);
                    local.SetValue(JsonUtility.FromJson(JsonUtility.ToJson(item),item.GetType()),i);
                }
                regions.SetValue(__instance,local);
                if(!(Transform)Pivot.GetValue(__instance)){
                    if(!c.divider){
                        var pivot=(Transform)Pivot.GetValue(legacy);
                        var parent=__instance.transform.Find(pivot.parent.name);
                        c.divider=Instantiate(pivot,parent?parent:__instance.transform,false);
                    }
                    Pivot.SetValue(__instance,c.divider);
                }
            }else{
                c.BindDivider((PhysicalThrottleGauge)__instance,physical);
                regions.SetValue(__instance,scale.Clone());
            }
        }

        static void Ready(Component __instance,ref ControlInputs ___inputs)
        {
            if(!__instance.TryGetComponent<SprintThrottle>(out var c) || c.gauge!=__instance)return;
            c.Update();
            ___inputs=c.display;
            if(__instance is PhysicalThrottleGauge)
                AccessTools.Method(typeof(PhysicalThrottleGauge),"UpdateThrottleDisplay").Invoke(__instance,new object[]{true});
        }

        float Reheat()
        {
            if(plane.disabled || !plane.Ignition)return 0f;
            if(plane.definition==X75.Definition)return plane.GetComponent<X75>().Reheat;
            if(drives==null){
                if(plane.partLookup==null || plane.partLookup.Count==0)return 0f;
                drives=plane.partLookup.Where(p=>p).SelectMany(p=>p.GetComponents<SprintExhaust>()).ToArray();
            }
            float amount=0;
            foreach(var e in drives)
                if(e && e.nozzle && e.Online)amount=Mathf.Max(amount,e.Reheat);
            return amount;
        }

        void Update()
        {
            if(!plane || !gauge)return;
            float lever=Mathf.Clamp01(plane.GetInputs().throttle);
            // Same lever position as the engine and both native HUD layouts.
            // While reheat is inhibited, keep the indication on the dry side.
            display.throttle=lever>C75S.ReheatStart && Reheat()<=.0001f
                ? (C75S.MaxDry+C75S.ReheatStart)*.5f : lever;
        }
    }
}
