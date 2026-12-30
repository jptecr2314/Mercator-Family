using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using NuclearOption.Networking;

namespace JP.MercatorVtol
{
    // The native per-definition counts remain the sole saved and replicated data.
    internal static class MercatorStock
    {
        internal static readonly string[] Keys = { "CargoJet1", Mercator.Key, Gunship.Key, C75S.Key, KC75.Key, KC75.TurboKey, Bomber.Key, Gunship.JetKey, X75.Key };
        internal static bool Shared { get; private set; }
        internal static bool Enabled => Shared && Mercator.LocalSession;
        static bool Family(UnitDefinition d) => d is AircraftDefinition && d && Array.IndexOf(Keys,d.jsonKey)>=0;
        static bool Uses(AircraftDefinition d) => Enabled && Family(d);

        internal static void Install(ConfigFile config,ManualLogSource log)
        {
            bool share=config.Bind("Inventory","Shared airframe stock",true,
                "Pool faction C-75, C-75V, AC-75, AC-75J, C-75S, X-75, B-75, KC-75 and KC-75T stock. Purchases and reservations stay model-specific. Match this setting on all peers and restart.").Value;
            var h=new Harmony("jp.nuclearoption.mercatorvtol.stock");
            HarmonyMethod Patch(string name)=>new HarmonyMethod(typeof(MercatorStock),name);
            try{
                h.Patch(AccessTools.Method(typeof(Player),"CreditAirframe"),prefix:Patch(nameof(OwnedDebit)));
                if(share){
                    h.Patch(AccessTools.Method(typeof(FactionHQ),"GetUnitSupply"),prefix:Patch(nameof(Read)));
                    h.Patch(AccessTools.Method(typeof(FactionHQ),"ModifyUnitSupply"),prefix:Patch(nameof(Debit)));
                    var direct=Patch(nameof(DirectReads));
                    direct.priority=Priority.First;
                    direct.before=new[]{"fs20vortexfamily.stock"};
                    foreach(var name in new[]{"RequestReservedAirframe","DeployAIAircraft"})
                        h.Patch(AccessTools.Method(typeof(FactionHQ),name),transpiler:direct);
                    Shared=true;
                }
                log.LogInfo("Mercator shared faction stock: "+Shared);
            }catch(Exception error){
                h.UnpatchSelf();
                log.LogError("Mercator inventory hooks unavailable. Using native inventory. "+error);
            }
        }

        static int Count(FactionHQ hq)
        {
            long total=0;
            foreach(var cell in hq.AircraftSupply)
                if(Family(cell.Key))total+=Math.Max(0,cell.Value.Count);
            return (int)Math.Min(int.MaxValue,total);
        }
        static bool Read(FactionHQ __instance,UnitDefinition __0,ref int __result)
        {
            if(!Enabled||!Family(__0))return true;
            __result=Count(__instance);
            return false;
        }
        static bool Debit(FactionHQ __instance,UnitDefinition __0,int __1)
        {
            if(__1>=0||!Enabled||!Family(__0)||!__instance.IsServer)return true;
            var map=__instance.AircraftSupply;
            long remaining=-(long)__1;
            // Snapshot and validate before the first write. Take stock C-75s first.
            var cells=map.Where(p=>Family(p.Key)&&p.Value.Count>0)
                .OrderBy(p=>Array.IndexOf(Keys,p.Key.jsonKey)).ToArray();
            if(cells.Sum(p=>(long)p.Value.Count)<remaining)
                throw new InvalidOperationException("Insufficient Mercator faction stock.");
            foreach(var cell in cells){
                int take=(int)Math.Min(remaining,cell.Value.Count);
                map[cell.Key]=new FactionHQ.RuntimeSupply(cell.Value.Count-take);
                remaining-=take;
                if(remaining==0)break;
            }
            return false;
        }

        // As in Vortex, remove purchased aircraft before reservations and only
        // for the exact model. Native flight and recovery retain the reserve flag.
        static bool OwnedDebit(Player __instance,AircraftDefinition __0,int __1)
        {
            if(__1>=0||!Mercator.LocalSession||!Family(__0)||!__instance.IsServer)return true;
            var owned=__instance.OwnedAirframes;
            var indices=new List<int>();
            for(int pass=0;pass<2;pass++)
                for(int i=owned.Count-1;i>=0 && indices.Count<-(long)__1;i--)
                    if(owned[i].Definition==__0 && owned[i].Reserved==(pass==1))indices.Add(i);
            if(indices.Count<-(long)__1)throw new InvalidOperationException("Insufficient owned Mercator airframes.");
            indices.Sort();
            for(int i=indices.Count-1;i>=0;i--)owned.RemoveAt(indices[i]);
            return false;
        }

        static bool Available(FactionHQ hq,AircraftDefinition model)=>hq.GetUnitSupply(model)>0;
        static FactionHQ.RuntimeSupply Get(FactionHQ hq,AircraftDefinition model)=>new FactionHQ.RuntimeSupply(hq.GetUnitSupply(model));
        static bool Try(FactionHQ hq,AircraftDefinition model,out FactionHQ.RuntimeSupply stock){
            stock=Get(hq,model);
            return stock.Count>0;
        }

        // Reservation and AI read AircraftSupply directly. Branch around each
        // dictionary lookup only for this family. Keep the original calls intact
        // so other families can still patch them regardless of plugin load order.
        static IEnumerable<CodeInstruction> DirectReads(IEnumerable<CodeInstruction> instructions,ILGenerator generator,MethodBase __originalMethod)
        {
            var code=instructions.ToList();
            var field=AccessTools.Field(typeof(FactionHQ),"AircraftSupply");
            bool ai=__originalMethod.Name=="DeployAIAircraft";
            int changed=0;
            for(int i=0;i<code.Count;i++){
                if(!code[i].LoadsField(field))continue;
                int end=i+(ai?3:2);
                var method=code[end].operand as MethodInfo;
                string expected=ai?"TryGetValue":changed==0?"ContainsKey":"get_Item";
                if(method?.Name!=expected || !(ai?code[i+1].IsLdloc():code[i+1].IsLdarg(2)) ||
                    (ai && code[i+2].opcode!=OpCodes.Ldloca_S && code[i+2].opcode!=OpCodes.Ldloca))
                    throw new InvalidOperationException("Unexpected Mercator inventory read in "+__originalMethod.Name);
                var native=generator.DefineLabel();
                var done=generator.DefineLabel();
                var key=code[i+1].Clone();
                key.labels.AddRange(code[i].labels);
                code[i].labels.Clear();
                code[i].labels.Add(native);
                code[end+1].labels.Add(done);
                var branch=new List<CodeInstruction>{
                    key,CodeInstruction.Call(typeof(MercatorStock),nameof(Uses)),
                    new CodeInstruction(OpCodes.Brfalse_S,native),code[i+1].Clone()
                };
                if(ai)branch.Add(code[i+2].Clone());
                branch.Add(CodeInstruction.Call(typeof(MercatorStock),ai?nameof(Try):changed==0?nameof(Available):nameof(Get)));
                branch.Add(new CodeInstruction(OpCodes.Br_S,done));
                code.InsertRange(i,branch);
                i=end+branch.Count;
                changed++;
            }
            if(changed!=(ai?1:2))throw new InvalidOperationException("Missing Mercator inventory lookup in "+__originalMethod.Name);
            return code;
        }
    }
}
