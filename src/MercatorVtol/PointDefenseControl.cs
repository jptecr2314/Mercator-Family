using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using NuclearOption.SavedMission;
using NuclearOption.Networking;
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
                typeof(RemoteAuto),typeof(RemotePilot),typeof(Aim),typeof(ShotOwner),typeof(AssistedBurst),typeof(FireScope),typeof(Interlock),typeof(Feed)})
                h.CreateClassProcessor(patch).Patch();
            // 0.35.4 added per-gun ammunition snapshots. Older builds have no such method.
            syncAmmo=typeof(Unit).GetMethod("SendRpcSyncAmmoCount",new[]{typeof(int)});
            if(syncAmmo!=null)h.Patch(syncAmmo,postfix:new HarmonyMethod(typeof(PointDefense),nameof(AfterAmmoSync)));
        }

        static MethodInfo syncAmmo;
        [ThreadStatic] static bool confirmingAmmo;
        static void AfterAmmoSync(Unit __instance,int __0)
        {
            if(confirmingAmmo||!(__instance is Aircraft plane)||!plane||!plane.isActiveAndEnabled||
               !FamilyNet.Online||!FamilyNet.Host||__0<0||__0>=plane.weaponStations.Count)return;
            var station=plane.weaponStations[__0];
            if(station.Weapons.Count==0||!Ours(station.Weapons[0]))return;
            plane.StartCoroutine(ConfirmAmmo(plane,station,__0));
        }

        // A peer can still have a burst queued when the native stop arrives.
        // Let it drain, then send the final server counts once through the same RPC.
        static System.Collections.IEnumerator ConfirmAmmo(Aircraft plane,WeaponStation station,int index)
        {
            yield return new WaitForSeconds(.55f);
            if(!plane||plane.disabled||!plane.IsServer||!FamilyNet.Online||!FamilyNet.Host||
               index>=plane.weaponStations.Count||plane.weaponStations[index]!=station||
               Time.timeSinceLevelLoad-station.LastFiredTime<.25f||station.Weapons.Count==0||
               !Ours(station.Weapons[0]))yield break;
            foreach(var w in station.Weapons)if(!w)yield break;
            confirmingAmmo=true;
            try{syncAmmo.Invoke(plane,new object[]{index});}
            finally{confirmingAmmo=false;}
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

        // Adapt the Courier/Bastion coverage check to the Mercator. Compare
        // partners only on tied missile priorities, never on a pilot's station.
        static readonly AccessTools.FieldRef<Turret,bool> Manual=AccessTools.FieldRefAccess<Turret,bool>("manual");
        static readonly AccessTools.FieldRef<Turret,bool> Stowed=AccessTools.FieldRefAccess<Turret,bool>("stowed");
        static readonly AccessTools.FieldRef<Turret,bool> Broken=AccessTools.FieldRefAccess<Turret,bool>("disabled");
        static readonly AccessTools.FieldRef<Turret,FiringCone[]> Sectors=AccessTools.FieldRefAccess<Turret,FiringCone[]>("firingCones");
        static int Partners(Aircraft plane,Turret self,Unit candidate)
        {
            int assigned=0;
            foreach(var station in plane.weaponStations){
                if(station.Turrets==null)continue;
                foreach(var other in station.Turrets){
                    if(!other||other==self||other.GetTarget()!=candidate||!other.gameObject.activeInHierarchy||
                       Manual(other)||Stowed(other)||Broken(other))continue;
                    var gun=other.GetWeapon();
                    if(!Ours(gun)||gun.GetAmmoTotal()<=0)continue;
                    var origin=gun.transform.position;
                    var to=candidate.transform.position-origin;
                    if(to.sqrMagnitude>=gun.info.targetRequirements.maxRange*gun.info.targetRequirements.maxRange||
                       !FiringConeChecker.VectorWithinFiringCones(Sectors(other),to,out _))continue;
                    var direction=to.normalized;
                    if(!ServiceClear(plane,origin,direction))continue;
                    if(Physics.Raycast(origin,direction,out var obstacle,55f,~(int)PhysicsLayers.ExclusionZonesMask,
                       QueryTriggerInteraction.Ignore)&&obstacle.collider.GetComponentInParent<Unit>()!=candidate)continue;
                    assigned++;
                }
            }
            return assigned;
        }

        // Preserve native scoring for aircraft and tracking-only contacts.
        [HarmonyPatch(typeof(Turret),"AssessTargetPriority")]
        static class Threats
        {
            static bool Prefix(Turret __instance,Weapon ___aimSafetyWeapon,ref Unit ___target,bool ___manual,FiringCone[] ___firingCones,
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
                // The general combat score can be zero for an incoming missile.
                // Keep the native scan, tracking, station assignment and replication.
                // A warning without a live friendly track is not a firing solution.
                if(__0 is Missile && rank>=3){
                    if(!owner.NetworkHQ.TryGetKnownPosition(__0,out var position) ||
                       owner.NetworkHQ.GetTrackingData(__0.persistentID)==null)return false;
                    var delta=position-__instance.transform.GlobalPosition();
                    if(!FiringConeChecker.VectorWithinFiringCones(___firingCones,delta,out _))return false;
                    if(rank==current&&___target&&owner is Aircraft plane){
                        if(___target==__0)return false;
                        int partners=Partners(plane,__instance,__0);
                        int previous=Partners(plane,__instance,___target);
                        if(partners>previous || (partners==previous&&
                            delta.sqrMagnitude>=(___target.transform.position-from).sqrMagnitude))return false;
                    }
                    if(rank>=current){
                        ___target=__0;
                        __1=float.MaxValue;
                    }
                    return false;
                }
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
            // A tanker with just one station cannot cycle away from CIWS.
            // Follow the local pilot's native turret switch until a designation.
            static void Prefix(Turret __instance,Weapon ___aimSafetyWeapon,bool ___manual,bool ___stowed,
                WeaponStation ___currentWeaponStation)
            {
                if(___stowed||!Ours(___aimSafetyWeapon)||___currentWeaponStation==null||
                   !(__instance.GetAttachedUnit() is Aircraft plane)||!plane.LocalSim||
                   plane.Player==null||plane.weaponStations.Count!=1||!plane.weaponManager)return;
                var hud=SceneSingleton<CombatHUD>.i;
                if(!hud||hud.aircraft!=plane)return;
                var list=plane.weaponManager.GetTargetList();
                bool designated=list!=null&&list.Count>0;
                bool manual=!hud.turretAutoControl||designated;
                if(___manual==manual)return;
                __instance.SetManual(manual);
                if(!designated)__instance.SetTarget(PersistentID.None,___currentWeaponStation.Number);
            }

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
                    if(current&&___potentialTargets.Count==1&&___potentialTargets[0]==current){___potentialTargets.Clear();return;}
                    if(current&&!___potentialTargets.Contains(current))___potentialTargets.Add(current);
                    Choose.Invoke(__instance,new object[]{true});
                }
            }
        }

        // The sole active station is also selected on observers. The game
        // replicates automatic contacts per turret and pilot lists per station.
        // Match that distinction without reading the observer's own HUD.
        sealed class ReplayMode { internal bool Automatic; }
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<WeaponStation,ReplayMode>
            replayModes=new System.Runtime.CompilerServices.ConditionalWeakTable<WeaponStation,ReplayMode>();
        static void RemoteMode(WeaponStation group,bool manual)
        {
            if(group.Turrets==null||group.Turrets.Count<2||group.Weapons.Count==0||
               !Ours(group.Weapons[0]))return;
            var turret=group.Turrets[0];
            if(!turret||!(turret.GetAttachedUnit() is Aircraft plane)||plane.LocalSim||
               plane.Player==null||plane.weaponStations.Count!=1)return;
            // Do not put an observer into autonomous search. Its job is to
            // follow the received contact and reproduce the right shot group.
            replayModes.GetValue(group,_=>new ReplayMode()).Automatic=!manual;
        }
        static bool Directed(Turret turret,bool manual)
        {
            if(!manual)return false;
            var group=turret.GetWeaponStation();
            return group==null||!replayModes.TryGetValue(group,out var mode)||!mode.Automatic;
        }

        [HarmonyPatch(typeof(WeaponStation),nameof(WeaponStation.SetStationTurretTarget))]
        static class RemoteAuto
        {
            static void Prefix(WeaponStation __instance)=>RemoteMode(__instance,false);
        }

        [HarmonyPatch(typeof(WeaponStation),nameof(WeaponStation.SetStationTargets))]
        static class RemotePilot
        {
            static void Prefix(WeaponStation __instance)=>RemoteMode(__instance,true);
        }

        [HarmonyPatch(typeof(Turret),nameof(Turret.SetTarget))]
        static class Aim
        {
            static readonly AccessTools.FieldRef<Gun,Transform[]> Muzzles=AccessTools.FieldRefAccess<Gun,Transform[]>("muzzles");
            static readonly AccessTools.FieldRef<AimSolver,bool> Observe=AccessTools.FieldRefAccess<AimSolver,bool>("correctShots");
            static readonly AccessTools.FieldRef<AimSolver,float> Interval=AccessTools.FieldRefAccess<AimSolver,float>("simulationInterval");
            static readonly AccessTools.FieldRef<AimSolver,Unit> Bound=AccessTools.FieldRefAccess<AimSolver,Unit>("currentTarget");
            static readonly AccessTools.FieldRef<AimSolver,Vector3> Previous=AccessTools.FieldRefAccess<AimSolver,Vector3>("targetVelPrev");
            static readonly AccessTools.FieldRef<AimSolver,Vector3> Smoothing=AccessTools.FieldRefAccess<AimSolver,Vector3>("targetAccelSmoothingVel");
            static void Prefix(Weapon ___aimSafetyWeapon,AimSolver ___aimSolver,out Unit __state)=>
                __state=Ours(___aimSafetyWeapon)&&___aimSolver!=null?Bound(___aimSolver):null;
            static void Postfix(Turret __instance,Weapon ___aimSafetyWeapon,AimSolver ___aimSolver,
                bool ___manual,ref float ___timeOnTarget,Unit __state)
            {
                if(!Ours(___aimSafetyWeapon)||___aimSolver==null)return;
                var gun=(Gun)___aimSafetyWeapon;
                var target=__instance.GetTarget();
                // Native SetTarget starts every solver at the first gun of the station.
                // Aim from the individual barrel. Refresh an assisted shot on each physics tick.
                var tubes=Muzzles(gun);
                Transform muzzle=tubes!=null&&tubes.Length==1&&tubes[0]?tubes[0]:gun.transform;
                ___aimSolver.SetTarget(__instance.GetAttachedUnit(),target,muzzle,gun.info);
                bool assisted=target is Missile&&Directed(__instance,___manual);
                Interval(___aimSolver)=assisted ? 0f : .12f;
                Observe(___aimSolver)=assisted;
                // Do not feed a previous contact's sample into the native solver.
                if(target&&target.rb&&__state!=target){
                    Previous(___aimSolver)=target.rb.linearVelocity;
                    Smoothing(___aimSolver)=Vector3.zero;
                }
                gun.SetTarget(target);
                if(__state!=target){
                    ___timeOnTarget=0;
                    if(!___manual||target)gun.Safety=true;
                }
            }
        }

        // WeaponStation.GetTurret() always returns the first turret, even when
        // another barrel fired. Route the game's feedback to its own sight.
        [HarmonyPatch(typeof(BulletSim),nameof(BulletSim.Create))]
        static class ShotOwner
        {
            static void Prefix(Gun __1,ref Turret __2)
            {
                if(!Ours(__1))return;
                var turret=__1.GetComponentInParent<Turret>();
                if(turret&&turret.GetWeapon()==__1)__2=turret;
            }
        }

        // A designated burst gets a tighter group. Keep the native spread for
        // automatic defense, free aim, and firing before the sight has settled.
        [HarmonyPatch(typeof(BulletSim),nameof(BulletSim.AddBullet))]
        static class AssistedBurst
        {
            static void Prefix(Gun ___gun,Turret ___turret,Unit __8,ref float __2)
            {
                if(!(__8 is Missile)||!Ours(___gun)||!___turret||!Directed(___turret,Manual(___turret))||
                   ___turret.GetTarget()!=__8||!___turret.IsOnTarget())return;
                __2*=.70f;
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
                if(!plane.LocalSim&&!__1){
                    // RemoteFireAuto iterates the entire station. Unassigned mounts
                    // must not replay a burst on behalf of a different turret.
                    var turret=__instance.GetComponentInParent<Turret>();
                    if(turret){
                        __1=turret.GetTarget();
                        if(!__1){
                            var group=turret.GetWeaponStation();
                            if(group!=null&&group.Turrets!=null)
                                foreach(var partner in group.Turrets)if(partner&&partner.GetTarget())return false;
                        }
                    }
                }
                if(active&&(active!=__instance||Rank(__instance,plane,origin,__1)<2))return false;
                if(__1&&__1.NetworkHQ==plane.NetworkHQ)return false;
                if(Vector3.Dot(direction,pitch.parent.parent.up)<-Mathf.Sin(HorizonOverlap*Mathf.Deg2Rad)-.00001f)return false;
                if(!ServiceClear(plane,origin,direction))return false;
                // Match the native collision mask for manually slewed fire as well.
                if(!Physics.Raycast(origin,direction,out var hit,55f,~(int)PhysicsLayers.ExclusionZonesMask,
                    QueryTriggerInteraction.Ignore))return true;
                return __1&&hit.collider.GetComponentInParent<Unit>()==__1;
            }
        }
    }
}
