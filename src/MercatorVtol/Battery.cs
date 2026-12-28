using System;
using System.Linq;
using HarmonyLib;
using Mirage;
using NuclearOption.SavedMission;
using UnityEngine;
using Object=UnityEngine.Object;

namespace JP.MercatorVtol
{
    // All references point at the installed game's audio, gun and effect assets.
    // A live station owns its AudioSources. Never change the donor prefab.
    internal static class Battery
    {
        public const string Nuclear="JP_AC75_AFT155N_Info", He="JP_AC75_AFT155_Info", Rail="JP_AC75_RAIL155_Info";
        static readonly AccessTools.FieldRef<Turret,bool> Manual=AccessTools.FieldRefAccess<Turret,bool>("manual");

        internal static void Install(Harmony harmony)
        {
            Stock.Install(harmony);
            harmony.CreateClassProcessor(typeof(RequireLock)).Patch();
            harmony.CreateClassProcessor(typeof(ManualTarget)).Patch();
            harmony.CreateClassProcessor(typeof(OldGunBay)).Patch();
        }
        static WeaponInfo guided,tacticalInfo;
        static bool Local(Turret t,WeaponStation s)
        {
            var aircraft=t?t.GetAttachedUnit() as Aircraft:null;
            return aircraft && aircraft.definition==Gunship.Definition && aircraft.LocalSim
                && FamilyNet.Flying && GameManager.IsLocalAircraft(aircraft)
                && s!=null && aircraft.weaponManager.currentWeaponStation==s && Manual(t);
        }
        [HarmonyPatch(typeof(Gun),nameof(Gun.Fire),new[]{typeof(Unit),typeof(Unit),typeof(Vector3),typeof(WeaponStation),typeof(GlobalPosition)})]
        static class RequireLock
        {
            static bool Prefix(Gun __instance,Unit __0,Unit __1,WeaponStation __3)
            {
                // The native controller constrains its requested direction. Guard
                // the current bore as well during slewing or an interrupted stow.
                if(__0 is Aircraft air && air.definition==Gunship.Definition &&
                   __instance.TryGetComponent<PortStop>(out var stop) && !stop.Clear)return false;
                if(__0 is Aircraft a && a.definition==Gunship.Definition &&
                   __instance.TryGetComponent<LowerBattery>(out var battery) && !battery.Clear)return false;
                var info=__instance.info;
                if(!info || (info!=guided && info!=tacticalInfo))return true;
                if(!__1 || __1.disabled)return false;
                if(info.nuclear && !Local(__instance.GetComponentInParent<Turret>(),__3))return false;
                __instance.SetTarget(__1);
                return true;
            }
        }
        [HarmonyPatch(typeof(Turret),"AssessTargetPriority")]
        static class ManualTarget
        {
            static bool Prefix(Turret __instance)
            {
                if(!(__instance.GetAttachedUnit() is Aircraft a) || a.definition!=Gunship.Definition)return true;
                var g=__instance.GetWeapon() as Gun;
                return !g || !g.info || g.info.name!=Nuclear || Manual(__instance);
            }
        }
        // Seven-slot saves had Fwd, Mid, Aft, Power and three external stations.
        // Six-slot saves omitted Mid. Both layouts end with JATO, JAL and radar.
        // Reuse the native decoder on a new list so the stored mission stays intact.
        [HarmonyPatch(typeof(SavedLoadout),nameof(SavedLoadout.CreateLoadout),new[]{typeof(WeaponManager)})]
        static class OldGunBay
        {
            static bool Prefix(SavedLoadout __instance,WeaponManager __0,ref Loadout __result)
            {
                var slots=__instance.Selected;
                var sets=__0?__0.hardpointSets:null;
                if(slots==null || slots.Count<5 || slots.Count>7 || sets==null || (sets.Length!=5&&sets.Length!=7&&sets.Length!=10) ||
                   sets[0]?.name!="Gun Bay / Fwd" || sets[1]?.name!="Gun Bay / Aft" ||
                   !Gunship.Definition || __0.GetComponentInParent<Aircraft>(true)?.definition!=Gunship.Definition)return true;
                string Key(int i)=>(slots[i] as SavedWeaponMount)?.Key??"";
                // The two new slots follow all three external stations. Recognise
                // old seven-slot missions by their keys, even with empty guns.
                bool old7=slots.Count==7 && (Key(1).StartsWith("JP_AC75_MID") ||
                    Key(2).StartsWith("JP_AC75_") || Key(3)=="Capacitor_20MJ_CJ1" ||
                    (Key(5)!="" && !Key(5).StartsWith("JP_AC75_LOWER")) ||
                    (Key(6)!="" && !Key(6).StartsWith("JP_AC75_LOWER")) ||
                    sets[2].weaponOptions.Any(w=>w&&w.jsonKey==Key(4)));
                if(!old7 && slots.Count==sets.Length)return true;
                var fixedSlots=slots.ToList();
                if(old7){fixedSlots.RemoveAt(3);fixedSlots.RemoveAt(1);}
                if(fixedSlots.Count==6)fixedSlots.RemoveAt(2);
                while(fixedSlots.Count<sets.Length)fixedSlots.Add(SavedMount.Empty);
                var updated=new SavedLoadout{Selected=fixedSlots.Take(sets.Length).ToList()};
                __result=updated.CreateLoadout(__0);
                return false;
            }
        }
        internal static Gun Native(string info)
        {
            var g=Resources.FindObjectsOfTypeAll<Gun>().FirstOrDefault(o=>o && o.info && o.info.name==info && !o.gameObject.scene.IsValid());
            return g?g:Resources.FindObjectsOfTypeAll<Gun>().First(o=>o && o.info && o.info.name==info);
        }
        internal static void Copy(Gun src,Gun dst,params string[] names)
        {
            foreach(string name in names)Gunship.Set(dst,name,AccessTools.Field(typeof(Gun),name).GetValue(src));
        }
        internal static void Sound(Gun gun,int mm)
        {
            if(mm>=120)return;
            string model=mm==35?"Gun35mm_Autocannon":mm==30?"Gun30mm_Rotary":mm==25?"Gun25mm_Autocannon":"Gun20mm_Rotary";
            var donor=Native(model);
            var speakers=gun.GetComponents<AudioSource>();
            if(speakers.Length==1)
            {
                var a=speakers[0];
                var b=gun.gameObject.AddComponent<AudioSource>();
                b.playOnAwake=false;b.loop=true;
                b.outputAudioMixerGroup=a.outputAudioMixerGroup;
                b.priority=a.priority;b.spatialBlend=a.spatialBlend;b.dopplerLevel=a.dopplerLevel;
                b.minDistance=a.minDistance;b.maxDistance=a.maxDistance;b.rolloffMode=a.rolloffMode;
                if(a.rolloffMode==AudioRolloffMode.Custom)b.SetCustomCurve(AudioSourceCurveType.CustomRolloff,a.GetCustomCurve(AudioSourceCurveType.CustomRolloff));
                b.spread=a.spread;b.reverbZoneMix=a.reverbZoneMix;
            }
            Copy(donor,gun,"fireSounds","fireStart","fireSustained","fireEnd","pitch","pitchVariation","modifyPitch","startPitchMultiplier","pitchClimbRate","volume");
            if(mm==30)
            {
                // Use the installed rotary pod's complete burst and timing. The
                // airframe still owns its port turret, muzzle, round and sight.
                Copy(donor,gun,"fireRate","spinRate");
                float rpm=(float)AccessTools.Field(typeof(Gun),"fireRate").GetValue(donor);
                float volume=(float)AccessTools.Field(typeof(Gun),"volume").GetValue(donor);
                Gunship.Set(gun,"volume",volume*.60f);
                gun.info.fireInterval=60f/rpm;
                gun.info.description=$"Port rotary cannon. {rpm:0} rounds per minute. Fire in short bursts.";
            }
            if(mm==35)
            {
                Copy(donor,gun,"fireRate","bulletSpread","bulletSelfDestruct","tracerColor","tracerRatio","tracerSize",
                    "impactEffectGround","impactEffectArmor","impactEffectConcrete","impactEffectWater","selfDestructEffect");
                Gunship.Set(gun,"guidedProjectile",null);
            }
            if(mm==25)Gunship.Set(gun,"modifyPitch",false);
        }

        internal static MissileDefinition Shell(MissileDefinition donor,MissileDefinition aircraftModel,Transform parent,MissileDefinition tactical)
        {
            bool n=tactical!=null;
            var def=Object.Instantiate(donor);
            def.jsonKey=def.name=n?"JP_AC75_Shell155N":"JP_AC75_Shell155";
            def.unitName=n?"155 mm tactical shell":"155 mm guided shell";
            def.code=n?"155N":"155HE";
            // Match the optical shell used by the existing port howitzer. The ground artillery
            // seeker follows a ground-launched trajectory even from a moving gunship.
            def.unitPrefab=Object.Instantiate(aircraftModel.unitPrefab,parent,false);
            def.unitPrefab.name=def.jsonKey;
            def.unitPrefab.GetComponent<NetworkIdentity>().PrefabHash=n?0x6A75AC04:0x6A75AC03;
            var body=def.unitPrefab.GetComponent<Missile>();
            body.definition=def;
            body.unitName=def.unitName;
            {
                var effect=(n?tactical:donor).unitPrefab.GetComponent<Missile>();
                foreach(string f in new[]{"blastYield","nearbyDetonationClip"})
                    Gunship.Set(body,f,AccessTools.Field(typeof(Missile),f).GetValue(effect));
                // The shell retains its native seeker and physics. Copy only the
                // game's effects into the independent warhead on the new prefab.
                var wh=AccessTools.Field(typeof(Missile),"warhead");
                var from=wh.GetValue(effect);var own=wh.GetValue(body);
                foreach(string f in new[]{"airEffect","armorEffect","terrainEffect","waterSurfaceEffect","underwaterEffect"})
                    Gunship.Set(own,f,AccessTools.Field(from.GetType(),f).GetValue(from));
                wh.SetValue(body,own);
            }
            def.unitPrefab.SetActive(true);
            return def;
        }

        internal static void Heavy(Gun gun,Gun native,WeaponInfo info,MissileDefinition round,bool rail,bool nuclear)
        {
            if(nuclear)tacticalInfo=info;else if(!rail)guided=info;
            info.nuclear=nuclear;
            info.strategic=false;
            info.weaponName=rail?"155 mm Railgun":nuclear?"155 mm Nuclear Artillery":"155 mm Guided Artillery";
            info.shortName=rail?"155 RAIL":nuclear?"155 NUC":"155 HE";
            info.description=rail?"Direct fire. Aim below the left wing. Wait for recharge before firing again.":
                nuclear?$"Tactical nuclear ammunition. Manual fire only. Designate a target. Requires mission authorization. A full load of {Stock.FullTacticalLoad} rounds costs {Stock.FullTacticalLoad/Stock.ShellsPerWarhead} warheads.":
                "Guided high explosive. Designate a target below the port wing before firing.";
            Copy(native,gun,"fireSounds","fireStart","fireSustained","fireEnd","pitch","volume","pitchVariation","bulletSpread","bulletSelfDestruct","tracerColor","tracerRatio","tracerSize","impactEffectGround","impactEffectArmor","impactEffectConcrete","impactEffectWater","selfDestructEffect");
            Gunship.Set(gun,"guidedProjectile",rail?null:round);
            float delay=rail?7:nuclear?12:6;
            Gunship.Set(gun,"fireRate",60f/delay);
            info.fireInterval=delay;
            if(!rail){
                info.SetMassPerRound(round.mass);
                Gunship.Set(round.unitPrefab.GetComponent<Missile>(),"info",info);
            }
        }
    }
    public sealed class PortStop : MonoBehaviour
    {
        public Transform arc,wing;
        public bool aft;
        internal enum Limit { Inside, Missing, Forward, Behind, High, Low, Wing, Corner }
        // Use the instantiated mount frame for both the actual bore and the
        // selected target. Its axes follow the panel, not the moving barrel.
        internal Limit Check(Vector3 world)
        {
            if(!arc || !arc.parent || !wing || world.sqrMagnitude<1e-8f)return Limit.Missing;
            Vector3 dir=world.normalized;
            Vector3 local=arc.parent.InverseTransformDirection(dir);
            float yaw=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
            float up=Mathf.Asin(Mathf.Clamp(local.y,-1f,1f))*Mathf.Rad2Deg;
            const float epsilon=.001f;
            if(yaw>Gunship.Traverse+epsilon)return Limit.Forward;
            if(yaw<-Gunship.Traverse-epsilon)return Limit.Behind;
            if(up>Gunship.Elevation(aft)+epsilon)return Limit.High;
            if(up<-Gunship.Depression-epsilon)return Limit.Low;
            if(Vector3.Dot(wing.forward,dir)<-1e-5f)return Limit.Wing;
            if(Vector3.Angle(arc.forward,dir)>Gunship.HalfAngle+epsilon)return Limit.Corner;
            return Limit.Inside;
        }
        public bool Clear=>Check(transform.forward)==Limit.Inside;
    }
}
