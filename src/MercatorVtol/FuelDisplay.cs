using HarmonyLib;
using NuclearOption.PhysicalHUD;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Let the game's gauges paint the actual tank sum, including consumption.
    // Only invalidate a local gauge on the first refresh after a KC transfer.
    internal static class FuelDisplay
    {
        static Aircraft pilot;
        static int revision,hud,cockpit,display;
        internal static void Install(Harmony h){
            h.Patch(AccessTools.Method(typeof(FuelGauge),"Refresh"),prefix:new HarmonyMethod(typeof(FuelDisplay),nameof(Hud)));
            h.Patch(AccessTools.Method(typeof(PhysicalFuelGauge),"Refresh"),prefix:new HarmonyMethod(typeof(FuelDisplay),nameof(Cockpit)));
            h.Patch(AccessTools.Method(typeof(PhysicalFuelGauge),"UpdateFuelGauge"),prefix:new HarmonyMethod(typeof(FuelDisplay),nameof(WritePercent)));
        }
        internal static void Changed(Aircraft a){
            int value=Mathf.RoundToInt(a.GetFuelLevel()*100);
            if(pilot==a&&value==percent)return;
            pilot=a;percent=value;revision++;
        }
        static int percent;
        // PhysicalHUD may defer text even after updating the pointer. Request
        // the native forced refresh on changes to the displayed percentage.
        static void WritePercent(Aircraft ___aircraft,ref bool __0){
            if(display==revision||!pilot||___aircraft!=pilot)return;
            display=revision;__0=true;
        }
        static void Hud(Aircraft ___aircraft,ref float ___lastReading){
            if(hud==revision||!pilot||___aircraft!=pilot)return;
            hud=revision;___lastReading=-2;
        }
        static void Cockpit(Aircraft ___aircraft,ref float ___lastReadingTime){
            if(cockpit==revision||!pilot||___aircraft!=pilot)return;
            cockpit=revision;___lastReadingTime=-2;
        }
    }
}
