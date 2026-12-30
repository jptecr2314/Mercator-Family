using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NuclearOption.Networking;
using UnityEngine;

namespace JP.MercatorVtol
{
    internal static partial class KCService
    {
        // TNK and radio requests already run in Dispatch's prefix. Only change
        // the native HQ lottery, never the hangar, stock, editor or player list.
        internal static void InstallAutoDispatch(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(FactionHQ),"DeployAIAircraft"),
                transpiler:new HarmonyMethod(typeof(KCService),nameof(DeploymentRoster)){priority=Priority.Last});
            harmony.Patch(AccessTools.Method(typeof(Airbase),"TrySpawnAircraft"),
                postfix:new HarmonyMethod(typeof(KCService),nameof(WatchTankerLaunch)));
        }

        static IEnumerable<CodeInstruction> DeploymentRoster(IEnumerable<CodeInstruction> instructions)
        {
            var code=instructions.ToList();
            var field=AccessTools.Field(typeof(Encyclopedia),"aircraft");
            if(field==null || field.FieldType!=typeof(List<AircraftDefinition>) ||
               code.Count(i=>i.LoadsField(field))!=1){
                Debug.LogWarning("[Mercator] Unrecognized AI deployment roster. Leaving native selection unchanged.");
                return code;
            }
            int index=code.FindIndex(i=>i.LoadsField(field));
            code.Insert(index+1,new CodeInstruction(OpCodes.Ldarg_0));
            code.Insert(index+2,CodeInstruction.Call(typeof(KCService),nameof(ForDeployment)));
            return code;
        }

        // Carrier-style hangars can accept an aircraft before it exists in the
        // registry. Cover that gap and avoid immediate replacement after a loss.
        sealed class SupportLaunch { internal float until; }
        static readonly ConditionalWeakTable<FactionHQ,SupportLaunch> supportLaunches=new();
        static void WatchTankerLaunch(Airbase __instance,Player __0,AircraftDefinition __1,Airbase.TrySpawnResult __result)
        {
            if(!__result.Allowed||__0||!KC75.IsTanker(__1)||!__instance.CurrentHQ||!ActiveWorld||!FamilyNet.Authority)return;
            supportLaunches.GetValue(__instance.CurrentHQ,_=>new SupportLaunch()).until=Time.time+180f;
        }

        static List<AircraftDefinition> ForDeployment(List<AircraftDefinition> roster,FactionHQ hq)
        {
            if(!hq||!ActiveWorld||!FamilyNet.Authority||!roster.Exists(d=>KC75.IsTanker(d)))return roster;
            return SupportRoster(roster,AutomaticTanker(hq));
        }

        static List<AircraftDefinition> SupportRoster(List<AircraftDefinition> roster,AircraftDefinition choice)
        {
            // The game shuffles in place. Hand it a private list, with at most
            // one ticket for support and the original odds among other types.
            var result=new List<AircraftDefinition>(roster.Count);
            foreach(var d in roster){
                if(!KC75.IsTanker(d))result.Add(d);
                else if(d==choice){result.Add(d);choice=null;}
            }
            return result;
        }

        static bool NeedsSupport(float fuel,float leastFuel)=>fuel>.16f&&fuel<=.25f&&fuel<leastFuel;

        static AircraftDefinition AutomaticTanker(FactionHQ hq)
        {
            if(dispatch==null||receive==null||!dispatch.Value||!AI||
               (supportLaunches.TryGetValue(hq,out var launch)&&Time.time<launch.until)||
               stations.Any(p=>p.hq==hq)||requests.Values.Any(c=>c.hq==hq)||
               (departures.TryGetValue(hq,out float until)&&Time.time<until))return null;
            Aircraft receiver=null;
            float leastFuel=1;
            foreach(var a in UnitRegistry.allAircraft){
                if(!a||a.disabled||a.NetworkHQ!=hq)continue;
                if(KC75.IsTanker(a.definition))return null;
                // Match the automatic receiver queue. Only launch for actual
                // low fuel, not every fighter departing on a 30% loadout.
                if(!Receiver(a)||!KCPort.Existing(a)||!Fit(a)||!EligibleBot(a))continue;
                float fuel=a.GetFuelLevel();
                if(!NeedsSupport(fuel,leastFuel)||hold.ContainsKey(a)||Reserved(a)||
                    KCPort.Busy.Contains(a)||KCBridge.Cooling(a)||KCBridge.Occupied(a))continue;
                leastFuel=fuel;
                receiver=a;
            }
            if(!receiver||LaunchCheck(receiver,out _,out var model)!=null)return null;
            return model;
        }
    }
}
