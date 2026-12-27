using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
namespace JP.MercatorVtol
{
    // Same in-game exchange as the Bastion. Only the Mercator station qualifies.
    internal static class Stock
        {
            internal const string Info = Battery.Nuclear;
            internal const int ShellsPerWarhead = 6;
            internal const int FullTacticalLoad = 3 * ShellsPerWarhead;
            private static readonly AccessTools.FieldRef<WeaponManager, Aircraft> Owner = AccessTools.FieldRefAccess<WeaponManager, Aircraft>("aircraft");
            [ThreadStatic] private static int shellChecks;
            [ThreadStatic] private static int rearming;
            [ThreadStatic] private static bool returning;

            private static bool Is155n(WeaponInfo info) => info != null && info.nuclear && info.name == Info;
            private static int Up(int shells) => (shells + ShellsPerWarhead - 1) / ShellsPerWarhead;
            private static int Scaled(int warheads) => warheads <= 0 || warheads >= int.MaxValue / ShellsPerWarhead ? warheads : warheads * ShellsPerWarhead;
            // true when there is a nuclear weapon and every nuclear weapon is the 155N
            private static bool OnlyShells(System.Collections.Generic.IEnumerable<WeaponInfo> infos)
            {
                bool any = false;
                foreach (var i in infos) { if (i == null || !i.nuclear) continue; if (i.name != Info) return false; any = true; }
                return any;
            }

            internal static void Install(Harmony harmony)
            {
                foreach (var t in new[] { typeof(CurrentWarheads), typeof(Returning), typeof(LoadoutWarheads), typeof(MountCheck), typeof(HqCheck),
                                          typeof(Rearm), typeof(AirbaseWarheads), typeof(AiWarheads), typeof(RearmRemove) })
                    harmony.CreateClassProcessor(t).Patch();
            }

            [HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.GetCurrentWarheads))]
            private static class CurrentWarheads
            {
                private static void Postfix(WeaponManager __instance, ref int __result)
                {
                    var stations = Owner(__instance)?.weaponStations;
                    if (stations == null || Owner(__instance).definition!=Gunship.Definition) return;
                    foreach (var s in stations)
                        if (s != null && Is155n(s.WeaponInfo) && s.Ammo > 0)
                            __result += (returning ? s.Ammo / ShellsPerWarhead : Up(s.Ammo)) - s.Ammo;
                }
            }

            [HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.ReturnWeapons))]
            private static class Returning
            {
                private static void Prefix() => returning = true;
                private static void Finalizer() => returning = false;
            }

            [HarmonyPatch(typeof(WeaponChecker), nameof(WeaponChecker.GetLoadoutFullWarheads))]
            private static class LoadoutWarheads
            {
                private static void Postfix(WeaponManager __0, ref int __result)
                {
                    if (!__0 || Owner(__0)?.definition!=Gunship.Definition)return;
                    var loaded = __0.GetCurrentLoadout();
                    if (loaded==null || !loaded.mounts.Any(p=>p.WeaponMount && Is155n(p.WeaponMount.info)))return;
                    var weapons = loaded.mounts;
                    if (weapons == null || __0.hardpointSets == null) return;
                    for (int i = 0; i < weapons.Count && i < __0.hardpointSets.Length; i++)
                    {
                        var m = weapons[i].WeaponMount;
                        if (m == null || !Is155n(m.info)) continue;
                        int shells = __0.hardpointSets[i].hardpoints.Count * m.ammo;
                        __result += Up(shells) - shells;
                    }
                }
            }

            [HarmonyPatch(typeof(WeaponChecker), nameof(WeaponChecker.MountAllowedNuclear))]
            private static class MountCheck
            {
                private static void Prefix(WeaponMount __0, out bool __state) { __state = __0 != null && Is155n(__0.info); if (__state) shellChecks++; }
                private static void Finalizer(bool __state) { if (__state) shellChecks--; }
            }

            [HarmonyPatch(typeof(global::NuclearOption.SavedMission.Loadout), nameof(global::NuclearOption.SavedMission.Loadout.AllowedByHQ))]
            private static class HqCheck
            {
                private static void Prefix(global::NuclearOption.SavedMission.Loadout __instance, out bool __state)
                {
                    __state = __instance?.mounts != null && OnlyShells(__instance.mounts.Where(p=>p.WeaponMount).Select(p=>p.WeaponMount.info));
                    if (__state) shellChecks++;
                }
                private static void Finalizer(bool __state) { if (__state) shellChecks--; }
            }

            [HarmonyPatch(typeof(Rearmer), nameof(Rearmer.ProcessRearmRequest))]
            private static class Rearm
            {
                private static void Prefix(Unit __0, out bool __state)
                {
                    __state = __0?.weaponStations != null && OnlyShells(__0.weaponStations.Where(s => s != null).Select(s => s.WeaponInfo));
                    if (__state) { shellChecks++; rearming++; }
                }
                private static void Finalizer(bool __state) { if (__state) { shellChecks--; rearming--; } }
            }

            [HarmonyPatch(typeof(Airbase), nameof(Airbase.GetWarheads))]
            private static class AirbaseWarheads
            {
                private static void Postfix(ref int __result) { if (shellChecks > 0) __result = Scaled(__result); }
            }

            [HarmonyPatch(typeof(FactionHQ), nameof(FactionHQ.GetWarheadAvailableForAI))]
            private static class AiWarheads
            {
                private static void Postfix(ref int __result) { if (shellChecks > 0) __result = Scaled(__result); }
            }

            // the rearmer removes one warhead per round loaded; here one per 6 shells (rounded up)
            [HarmonyPatch(typeof(Airbase), nameof(Airbase.RemoveWarheads))]
            private static class RearmRemove
            {
                private static void Prefix(ref int __0) { if (rearming > 0 && __0 > 0) __0 = Up(__0); }
            }
        }
}
