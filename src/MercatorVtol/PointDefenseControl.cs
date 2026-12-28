using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using NuclearOption.SavedMission;
using UnityEngine;

namespace JP.MercatorVtol
{
    public sealed class PropellerGuard:MonoBehaviour
    {
        public Propfan[] discs;
    }

    internal static partial class PointDefense
    {
        internal static void Install(Harmony h)
        {
            foreach(var patch in new[]{typeof(OldKit),typeof(Threats),typeof(WarningCue),
                typeof(Aim),typeof(FireScope),typeof(Interlock),typeof(Feed)})
                h.CreateClassProcessor(patch).Patch();
        }

        [HarmonyPatch(typeof(SavedLoadout),nameof(SavedLoadout.CreateLoadout),new[]{typeof(WeaponManager)})]
        static class OldKit
        {
            static void Postfix(WeaponManager __0,Loadout __result)
            {
                var sets=__0?__0.hardpointSets:null;
                if(!mount||sets==null||__result==null||sets.Length!=__result.mounts.Count+3||
                   !sets[sets.Length-1].weaponOptions.Contains(mount))return;
                // Preserve the saved mass, including deliberately empty stations.
                for(int i=0;i<3;i++)__result.mounts.Add(Loadout.Mount.Empty);
                __result.DebugCopyRuntimeToInspector();
            }
        }

        static bool Ours(Weapon w)=>w && ((mount && w.info==mount.info)||(heavyMount && w.info==heavyMount.info));
        static int Rank(Weapon weapon,Unit owner,Vector3 from,Unit target)
        {
            if(!owner||!target||target.disabled||!target.NetworkHQ||target.NetworkHQ==owner.NetworkHQ)return 0;
            float distance=(target.transform.position-from).sqrMagnitude;
            float limit=weapon.info.targetRequirements.maxRange;
            if(distance>=limit*limit)return 0;
            if(target is Missile missile){
                if(missile.targetID==owner.persistentID)return 4;
                return (target.transform.position-owner.transform.position).sqrMagnitude<=1500f*1500f?3:1;
            }
            return target is Aircraft?2:0;
        }

        // Native scoring decides within the same priority. Never erase a valid
        // choice when a higher-priority candidate fails the game's checks.
        [HarmonyPatch(typeof(Turret),"AssessTargetPriority")]
        static class Threats
        {
            static bool Prefix(Turret __instance,Weapon ___aimSafetyWeapon,Unit ___target,bool ___manual,
                Unit __0,ref float __1,out float __state)
            {
                __state=-1;
                if(___manual||!Ours(___aimSafetyWeapon))return true;
                var owner=__instance.GetAttachedUnit();
                var from=__instance.transform.position;
                int rank=Rank(___aimSafetyWeapon,owner,from,__0);
                if(rank==0||___aimSafetyWeapon.GetAmmoTotal()<=0)return false;
                int current=Rank(___aimSafetyWeapon,owner,from,___target);
                if(rank<current)return false;
                if(rank>current){__state=__1;__1=0;}
                return true;
            }
            static void Postfix(ref float __1,float __state,Weapon ___aimSafetyWeapon)
            {
                if(__state>0&&__1==0&&Ours(___aimSafetyWeapon))__1=__state;
            }
        }

        [HarmonyPatch(typeof(Turret),"DatalinkTargetSearch")]
        static class WarningCue
        {
            static readonly MethodInfo Choose=AccessTools.Method(typeof(Turret),"ChooseTarget");
            static void Postfix(Turret __instance,Weapon ___aimSafetyWeapon,bool ___manual,bool ___stowed,
                List<Unit> ___potentialTargets,FiringCone[] ___firingCones)
            {
                if(___manual||___stowed||!Ours(___aimSafetyWeapon)||___potentialTargets==null||
                   ___aimSafetyWeapon.GetAmmoTotal()<=0||!(__instance.GetAttachedUnit() is Aircraft plane))return;
                var warning=plane.GetMissileWarningSystem();
                if(warning==null||warning.knownMissiles==null)return;
                var from=__instance.transform.position;
                bool added=false;
                foreach(var threat in warning.knownMissiles){
                    if(Rank(___aimSafetyWeapon,plane,from,threat)<3||___potentialTargets.Contains(threat)||
                       plane.NetworkHQ.GetTrackingData(threat.persistentID)==null||
                       !FiringConeChecker.VectorWithinFiringCones(___firingCones,threat.transform.position-from,out _))continue;
                    ___potentialTargets.Add(threat);added=true;
                }
                if(added){
                    var current=__instance.GetTarget();
                    if(current&&!___potentialTargets.Contains(current))___potentialTargets.Add(current);
                    Choose.Invoke(__instance,new object[]{true});
                }
            }
        }

        [HarmonyPatch(typeof(Turret),nameof(Turret.SetTarget))]
        static class Aim
        {
            static readonly AccessTools.FieldRef<AimSolver,Unit> Bound=AccessTools.FieldRefAccess<AimSolver,Unit>("currentTarget");
            static void Prefix(Weapon ___aimSafetyWeapon,AimSolver ___aimSolver,out Unit __state)=>
                __state=Ours(___aimSafetyWeapon)&&___aimSolver!=null?Bound(___aimSolver):null;
            static void Postfix(Turret __instance,Weapon ___aimSafetyWeapon,AimSolver ___aimSolver,
                bool ___manual,ref float ___timeOnTarget,Unit __state)
            {
                if(!Ours(___aimSafetyWeapon)||___aimSolver==null)return;
                var gun=(Gun)___aimSafetyWeapon;
                var target=__instance.GetTarget();
                ___aimSolver.SetTarget(__instance.GetAttachedUnit(),target,gun.transform,gun.info);
                gun.SetTarget(target);
                if(!___manual&&__state!=target){___timeOnTarget=0;gun.Safety=true;}
            }
        }

        // WeaponStation.Fire visits every barrel with the same WeaponInfo.
        [ThreadStatic] static Weapon active;
        [HarmonyPatch(typeof(Turret),"FixedUpdate")]
        static class FireScope
        {
            static void Prefix(Weapon ___aimSafetyWeapon,bool ___manual,out Weapon __state)
            {
                __state=active;
                active=!___manual&&Ours(___aimSafetyWeapon)?___aimSafetyWeapon:null;
            }
            static void Finalizer(Weapon __state)=>active=__state;
        }

        // The native first reload of an empty gun fills the ready belt even
        // when only part of the requested ammunition was delivered.
        [HarmonyPatch(typeof(Gun),nameof(Gun.Rearm))]
        static class Feed
        {
            static void Postfix(Gun __instance,ref int ___bulletsLoaded)
            {
                if(Ours(__instance))___bulletsLoaded=Mathf.Clamp(__instance.GetAmmoTotal(),0,__instance.info==heavyMount.info?HeavyRounds:Rounds);
            }
        }

        // Ray versus capsule, measured from the gun instead of the aircraft centre.
        static bool Across(Vector3 origin,Vector3 direction,Vector3 start,Vector3 end,float radius)
        {
            var a=start-origin;var span=end-start;
            var lateral=Vector3.ProjectOnPlane(span,direction);
            float t=Mathf.Clamp01(-Vector3.Dot(a,lateral)/Mathf.Max(1e-8f,lateral.sqrMagnitude));
            var near=a+t*span;
            float along=Vector3.Dot(direction,near);
            if(along>=0)return (near-direction*along).sqrMagnitude<radius*radius;
            // A parallel segment can start behind the muzzle and finish ahead.
            float u=Mathf.Clamp01(-Vector3.Dot(a,span)/Mathf.Max(1e-8f,span.sqrMagnitude));
            return (a+u*span).sqrMagnitude<radius*radius;
        }

        static bool ServiceClear(Aircraft plane,Vector3 origin,Vector3 direction)
        {
            // Invisible rotating discs have no useful blade-by-blade collision mask.
            if(plane.TryGetComponent<PropellerGuard>(out var guard)&&guard.discs!=null)
                foreach(var fan in guard.discs){
                    if(!fan)continue;
                    var pod=fan.transform;
                    if(Across(origin,direction,pod.TransformPoint(new Vector3(0,-.157f,2.445f)),
                        pod.TransformPoint(new Vector3(0,-.157f,2.965f)),2.6f))return false;
                }
            if(!plane.TryGetComponent<KCTransfer>(out var system)||system.arms==null)return true;
            foreach(var arm in system.arms){
                if(!arm)continue;
                if(arm.head&&arm.outlet&&(arm.Boom||arm.Travel>0)){
                    var start=arm.outlet.position;var last=start;
                    if(!arm.Boom){
                        for(int i=1;i<=Receiver.BuddyCable.N;i++){
                            var next=start+arm.Offset(i);
                            if(Across(origin,direction,last,next,.55f))return false;
                            last=next;
                        }
                    }
                    if(Across(origin,direction,last,arm.head.position,arm.Boom?1.25f:1f))return false;
                }
                var receiver=arm.Occupant;
                if(receiver&&Across(origin,direction,receiver.transform.position,receiver.transform.position,
                    Mathf.Max(8f,receiver.maxRadius+1f)))return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(Gun),nameof(Gun.Fire),new[]{typeof(Unit),typeof(Unit),typeof(Vector3),typeof(WeaponStation),typeof(GlobalPosition)})]
        static class Interlock
        {
            static bool Prefix(Gun __instance,Unit __0,Unit __1)
            {
                if(!Ours(__instance))return true;
                if(!(__0 is Aircraft plane)||__instance.Safety||__instance.GetAmmoTotal()<=0)return false;
                var pitch=__instance.transform;
                var origin=pitch.position;var direction=pitch.forward;
                var anchor=pitch.parent.parent.parent;
                if(anchor&&anchor.TryGetComponent<VentralCradle>(out var cradle)&&!cradle.Clear)return false;
                if(active&&(active!=__instance||Rank(__instance,plane,origin,__1)<2))return false;
                if(__1&&__1.NetworkHQ==plane.NetworkHQ)return false;
                if(Vector3.Dot(direction,pitch.parent.parent.up)<.00872f)return false;
                if(!ServiceClear(plane,origin,direction))return false;
                // Match the native collision mask for manually slewed fire as well.
                if(!Physics.Raycast(origin,direction,out var hit,55f,~(int)PhysicsLayers.ExclusionZonesMask,
                    QueryTriggerInteraction.Ignore))return true;
                return __1&&hit.collider.GetComponentInParent<Unit>()==__1;
            }
        }
    }
}
