using System;
using System.Linq;
using BepInEx;
using HarmonyLib;
using Mirage;
using UnityEngine;

[assembly:System.Reflection.AssemblyVersion("0.1.6")]
[assembly:System.Reflection.AssemblyFileVersion("0.1.6")]
[assembly:System.Reflection.AssemblyInformationalVersion("0.1.6")]

namespace JP.MercatorVtol
{
    [BepInPlugin(Id, "Mercator Family", "0.1.6")]
    [BepInDependency("com.nikkorap.blueprinter")]
    public sealed class Mercator : BaseUnityPlugin
    {
        const string Id="jp.nuclearoption.mercatorvtol";
        public const string Key="JP_C75V";
        const string Label="C-75V Mercator";
        const int Hash=0x6A75C501;
        const float KitMass=15000f;
        static Mercator instance;
        static AircraftDefinition donor, variant;

        // The stock Manage Cargo button is a child of the dropdown, over its
        // caption. Share the existing field without resizing any station.
        static void SpaceCargoButton(Aircraft ___aircraft, UnityEngine.UI.Button ___cargoButton,
            TMPro.TMP_Dropdown ___dropdown)
        {
            if (!___aircraft || !___aircraft.definition || !___cargoButton || !___dropdown || !___dropdown.captionText) return;
            var key=___aircraft.definition.jsonKey;
            if (key!=Key && key!=C75S.Key && key!=X75.Key) return;

            const float split=.46f;
            var caption=___dropdown.captionText.rectTransform;
            if (!___cargoButton.gameObject.activeSelf)
            {
                if (caption.anchorMin.x==split) caption.anchorMin=Vector2.zero;
                return;
            }

            var button=(RectTransform)___cargoButton.transform;
            button.anchorMax=new Vector2(split,1);
            button.offsetMax=new Vector2(-2,-2);
            var label=button.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (label)
            {
                label.textWrappingMode=TMPro.TextWrappingModes.NoWrap;
                label.enableAutoSizing=true;
                label.fontSizeMin=12;
                label.fontSizeMax=18;
            }
            caption.anchorMin=new Vector2(split,0);
            ___dropdown.captionText.enableAutoSizing=true;
            ___dropdown.captionText.fontSizeMin=12;
        }

        void Awake()
        {
            instance=this;
            var harmony=new Harmony(Id);
            PointDefense.Install(harmony);
            FamilyNet.Install(harmony,Config);
            MercatorStock.Install(Config,Logger);
            KCService.InstallAutoDispatch(harmony);
            X75Controls.Install(harmony);
            harmony.Patch(AccessTools.Method(typeof(UnitPart),"Repair"),
                postfix:new HarmonyMethod(typeof(KCHose),nameof(KCHose.Repaired)));
            MercatorFamilyMenu.Install(harmony,Config);
            harmony.Patch(AccessTools.Method(typeof(WeaponSelector),nameof(WeaponSelector.ShowCargoButton)),
                postfix:new HarmonyMethod(typeof(Mercator),nameof(SpaceCargoButton)));
            harmony.Patch(AccessTools.Method(typeof(Aircraft),nameof(Aircraft.SetGear),new[]{typeof(bool)}),
                prefix:new HarmonyMethod(typeof(Mercator),nameof(KeepGearOnLowGoAround)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(AutopilotPlane),nameof(AutopilotPlane.AutoAim),
                new[]{typeof(GlobalPosition),typeof(bool),typeof(bool),typeof(bool),typeof(float),typeof(float),typeof(bool),typeof(float),typeof(Vector3)}),
                prefix:new HarmonyMethod(typeof(Mercator),nameof(MercatorGuidance)));
            Battery.Install(harmony);
            var apply=AccessTools.Method(AccessTools.TypeByName("Blueprinter.PatchRunner"),"ApplyAllOps");
            harmony.Patch(AccessTools.Method(typeof(PilotPlayerState),"PlayerThrottleAxis1Controls"),
                prefix:new HarmonyMethod(typeof(Mercator),nameof(KeepReverse)),
                postfix:new HarmonyMethod(typeof(Mercator),nameof(RestoreReverse)));
            harmony.Patch(AccessTools.Method(typeof(Aircraft),nameof(Aircraft.TogglePitchLimiter)),
                postfix:new HarmonyMethod(typeof(Mercator),nameof(NativeTap)));
            harmony.Patch(AccessTools.Method(typeof(ControlsFilter),nameof(ControlsFilter.ToggleAutoHover)),
                prefix:new HarmonyMethod(typeof(Mercator),nameof(NativeHover)));
            harmony.Patch(apply,postfix:new HarmonyMethod(typeof(Mercator),nameof(Register)){priority=Priority.Last});
            harmony.Patch(AccessTools.Method(typeof(Hangar),nameof(Hangar.GetAvailableAircraft)),
                postfix:new HarmonyMethod(typeof(Mercator),nameof(OfferVariants)));
            harmony.Patch(AccessTools.Method(typeof(Hangar),nameof(Hangar.CanSpawnAircraft)),
                postfix:new HarmonyMethod(typeof(Mercator),nameof(AllowVariant)));
            harmony.Patch(AccessTools.Method(typeof(UnitDefinition),nameof(UnitDefinition.NotAllowed)),
                postfix:new HarmonyMethod(typeof(Mercator),nameof(RestrictInventory)));
            harmony.Patch(AccessTools.Method(typeof(Aircraft),"FilterInputs"),prefix:new HarmonyMethod(typeof(Mercator),nameof(ReadStick)));
        }

        void Start()=>KCService.Install(new Harmony(Id),Config);
        void Update(){FamilyNet.Tick(); KCService.Update();KCService.PatrolInput();}
        void LateUpdate(){KCService.PatrolPanel();}

        // A late native go-around can request gear retraction after the mains
        // have touched. Leave the wheels locked until the pilot climbs clear.
        static bool KeepGearOnLowGoAround(Aircraft __instance,bool __0)
        {
            if(__0 || __instance.gearState!=LandingGear.GearState.LockedExtended
                || __instance.radarAlt>=12f || !__instance.definition)return true;
            var d=__instance.definition;
            if(d!=variant && !Gunship.Is(d) && d!=C75S.Definition && d!=Bomber.Definition && d!=X75.Definition && !KC75.IsTanker(d))return true;
            var pilots=__instance.pilots;
            if(pilots==null || pilots.Length==0 || pilots[0]==null || pilots[0].playerControlled)return true;
            return !(pilots[0].currentState is AIPilotLandingState);
        }

        // AutoAim treats a selected gun as a fixed forward gun.
        // On a side-firing AC-75 that steers the airframe by the turret axis.
        // Ask the native pilot to follow flight velocity for this call only.
        // Bind by position against the explicit overload in Awake. Compatibility
        // layers can rename the destination parameter before Harmony sees it.
        static void MercatorGuidance(AutopilotPlane __instance,ref GlobalPosition __0,ref bool __1,
            bool __2,bool __3)
        {
            if(!Gunship.Definition && !variant)return;
            ref GlobalPosition toDestination=ref __0;
            ref bool aimVelocity=ref __1;
            bool ignoreCollisions=__2,runwayAlign=__3;
            var air=__instance.aircraft;
            if(!air || !air.definition || (!Gunship.Is(air.definition) && air.definition!=variant) || air.pilots==null || air.pilots.Length==0)return;
            var pilot=air.pilots[0];
            if(pilot==null || pilot.playerControlled || pilot.currentState==null)return;
            if(!aimVelocity)
            {
                if(!Gunship.Is(air.definition))return;
                var station=air.weaponManager?.currentWeaponStation;
                if(station==null || !station.HasTurret() || station.WeaponInfo?.gun!=true)return;
                aimVelocity=true;
                return;
            }
            // The heavy variants can bounce on the mains while still in
            // Stabilized_Approach. Blend out the accumulated flare as they
            // settle. Keep runway alignment, throttle and braking native.
            if(!runwayAlign || !ignoreCollisions || !(pilot.currentState is AIPilotLandingState)
                || air.gearState!=LandingGear.GearState.LockedExtended || air.speed<35f)return;
            float h=air.radarAlt;
            if(h<=.2f || h>=14f)return;
            Vector3 delta=toDestination-air.GlobalPosition();
            if(Vector3.Dot(delta,air.transform.forward)<25f)return;
            float distance=Vector3.ProjectOnPlane(delta,Vector3.up).magnitude;
            float desired=-1.25f-.26f*h;
            float target=desired+.65f*(desired-air.rb.linearVelocity.y);
            float slope=Mathf.Clamp(target/air.speed,-.055f,.028f);
            float weight=Mathf.InverseLerp(14f,3f,h);
            toDestination+=Vector3.up*((slope*distance-delta.y)*weight);
        }

        // The donor has no switchable pitch limiter. Ignore initialization calls
        // and leave every aircraft with a native limiter to the game.
        static void NativeTap(Aircraft __instance)
        {
            if(variant && __instance.definition==variant && __instance.TryGetComponent<LiftControl>(out var lift)
                && lift.PilotInControl && !__instance.GetControlsFilter().HasFlightAssist())
                lift.ReadTap(GameManager.playerInput);
        }

        // The native player state already distinguishes Flight Assist taps from
        // timed presses. Only the latter reach ToggleAutoHover.
        static bool NativeHover(Aircraft ___aircraft)
        {
            if(!variant || !___aircraft || ___aircraft.definition!=variant ||
                !___aircraft.TryGetComponent<LiftControl>(out var lift) || !lift.PilotInControl)return true;
            lift.ToggleHover();
            return false;
        }

        // Preserve the existing forward/reverse lever around the native input
        // mapper only during this airframe's Alt + arrow chord.
        static void KeepReverse(Pilot ___pilot,ControlInputs ___controlInputs,ref float? __state)
        {
            __state=null;
            if(!variant || ___pilot==null || !___pilot.aircraft || ___pilot.aircraft.definition!=variant ||
                !___pilot.aircraft.TryGetComponent<LiftControl>(out var lift) || !lift.ReserveArrows())return;
            __state=___controlInputs.customAxis1;
        }

        static void RestoreReverse(Pilot ___pilot,ControlInputs ___controlInputs,float? __state,ref float ___simulatedThrottle,bool ___collective)
        {
            KCService.AutoThrottle(___pilot,___controlInputs,ref ___simulatedThrottle,___collective);
            if(__state.HasValue)___controlInputs.customAxis1=__state.Value;
        }

        // A gunship with a side station selected aims by velocity. Once
        // braking, limit only excess nose-up input if the wheels rebound.
        // The game still owns suspension, damage, brakes and surface rates.
        static void LimitRolloutPitch(Aircraft air)
        {
            var pilots=air.pilots;
            if(pilots==null || pilots.Length==0 || pilots[0]==null || pilots[0].playerControlled
                || !(pilots[0].currentState is AIPilotLandingState)
                || air.gearState!=LandingGear.GearState.LockedExtended || air.speed<25f || air.radarAlt>10f)return;
            var controls=air.GetInputs();
            if(controls.brake<=0f)return;
            float nose=air.cockpit.xform.forward.y;
            float rate=Vector3.Dot(air.rb.angularVelocity,air.transform.right);
            float limit=-.12f+3.2f*(nose-.022f)-1.7f*rate+.04f*air.rb.linearVelocity.y;
            controls.pitch=Mathf.Max(controls.pitch,Mathf.Clamp(limit,-.35f,.22f));
        }

        static void ReadStick(Aircraft __instance)
        {
            if(Gunship.Definition && Gunship.Is(((Unit)__instance).definition)){
                LimitRolloutPitch(__instance);
                if(__instance.TryGetComponent<FlightPanel>(out var panel))panel.Fly();
            }
            if(variant && ((Unit)__instance).definition==variant && __instance.TryGetComponent<LiftControl>(out var lift))
                lift.ReadPilot(__instance.GetInputs());
            if(C75S.Definition && ((Unit)__instance).definition==C75S.Definition && __instance.TryGetComponent<SprintFcs>(out var fcs))
                fcs.BeforeFilter();
        }

        // Keep the native hangar list intact. Evaluate the current session on
        // each query, including the local client and the authoritative server.
        internal static bool LocalSession => FamilyNet.Flying ||
            GameManager.gameState==GameState.Editor;

        static bool Family(UnitDefinition d) => d && (d==variant || Gunship.Is(d) ||
            d==C75S.Definition || d==Bomber.Definition || d==X75.Definition || KC75.IsTanker(d));

        static void OfferVariants(ref AircraftDefinition[] __result)
        {
            if(!LocalSession || !variant || __result==null || !__result.Contains(donor))return;
            var list=__result;
            var extra=new[]{variant,Gunship.Definition,C75S.Definition,KC75.Definition,KC75.TurboDefinition,Bomber.Definition,Gunship.JetDefinition,X75.Definition}
                .Where(d=>d && !list.Contains(d)).ToArray();
            if(extra.Length>0)__result=list.Concat(extra).ToArray();
        }

        static void AllowVariant(Hangar __instance,AircraftDefinition __0,ref bool __result)
        {
            if(Family(__0))
                __result=LocalSession && donor && __instance.CanSpawnAircraft(donor);
        }

        static void RestrictInventory(UnitDefinition __instance,ref bool __result)
        {
            if(!LocalSession && Family(__instance) && GameManager.gameState!=GameState.Encyclopedia)
                __result=true;
        }

        static void Register(Encyclopedia __0)
        {
            var book=__0;
            if(!book || Encyclopedia.Lookup==null || book.IndexLookup==null || Encyclopedia.Lookup.ContainsKey(Key)) return;
            GameObject holder=null;
            AircraftParameters parameters=null;
            AircraftDefinition copy=null;
            try
            {
                donor=book.aircraft.Single(d=>d && d.jsonKey=="CargoJet1");
                if(book.IndexLookup.OfType<UnitDefinition>().Any(d=>d && d.unitPrefab &&
                    d.unitPrefab.TryGetComponent<NetworkIdentity>(out var id) && id.PrefabHash==Hash))
                    throw new InvalidOperationException("C-75V identity collision");
                holder=new GameObject(Key+" template");
                holder.SetActive(false);
                DontDestroyOnLoad(holder);
                var prefab=Instantiate(donor.unitPrefab,holder.transform,false);
                prefab.name=Key;
                var plane=prefab.GetComponent<Aircraft>();
                MercatorMounts.PrepareTransport(plane.weaponManager);
                prefab.GetComponent<NetworkIdentity>().PrefabHash=Hash;
                parameters=Instantiate(donor.aircraftParameters);
                parameters.aircraftName=Label;
                // Keep the donor's runway profile. Native vertical approaches assume
                // the AI can engage lift. Only the player commands LiftControl.
                parameters.DefaultFuelLevel=.35f;
                copy=Instantiate(donor);
                copy.name=copy.jsonKey=Key;
                copy.unitName=Label;
                copy.code="C-75V";
                copy.value=374;
                copy.description="C-75V with 12 lift jets. Clear the hangar before lift-off. Hold Flight Assist for VTOL or tap for manual lift. Use Alt + Up/Down to adjust lift power. Stabilize at 60% for Auto Hover.";
                copy.aircraftParameters=parameters;
                copy.unitPrefab=prefab;
                ((Unit)plane).definition=copy;
                var fans=prefab.GetComponentsInChildren<Turbofan>(true);
                if(fans.Length!=4) throw new InvalidOperationException("Unexpected cruise engine layout");
                var lift=prefab.AddComponent<LiftControl>();
                lift.cruise=fans;
                lift.banks=new JetBank[2];
                for(int side=0;side<2;side++)
                {
                    var root=prefab.transform.Find(side==0?"wingroot_L":"wingroot_R").GetComponent<AeroPart>();
                    root.mass+=KitMass*.5f;
                    lift.banks[side]=JetBank.Build(plane.transform,root,side==0?-1:1);
                }
                prefab.SetActive(true);
                copy.mass=prefab.GetComponentsInChildren<UnitPart>(true).Sum(p=>p.GetMass());
                var stock=donor.aircraftInfo;
                copy.aircraftInfo=new AircraftInfo{emptyWeight=copy.mass,maxWeight=stock.maxWeight,
                    stallSpeed=stock.stallSpeed,maxSpeed=stock.maxSpeed,maneuverability=stock.maneuverability};
                ((INetworkDefinition)copy).LookupIndex=book.IndexLookup.Count;
                book.aircraft.Add(copy);
                Encyclopedia.Lookup.Add(Key,copy);
                book.IndexLookup.Add(copy);
                variant=copy;
                try { Gunship.Register(book,donor); }
                catch(Exception error){instance.Logger.LogError(error);}
                try { C75S.Register(book,donor,new Harmony(Id)); }
                catch(Exception error){instance.Logger.LogError(error);}
                try { KC75.Register(book,donor); }
                catch(Exception error){instance.Logger.LogError(error);}
                try { KC75.Register(book,donor,turbo:true); }
                catch(Exception error){instance.Logger.LogError(error);}
                try { Bomber.Register(book,donor); }
                catch(Exception error){instance.Logger.LogError(error);}
                try { Gunship.Register(book,donor,jet:true); }
                catch(Exception error){instance.Logger.LogError(error);}
                try { PointDefense.Register(book); }
                catch(Exception error){instance.Logger.LogError(error);}
                try { X75.Register(book,donor); }
                catch(Exception error){instance.Logger.LogError(error);}
                instance.Logger.LogInfo($"Registered {Label}, {JetBank.Total} lift jets, dry parts {copy.mass:F0} kg.");
            }
            catch(Exception ex)
            {
                if(copy)
                {
                    book.aircraft.Remove(copy);
                    if(Encyclopedia.Lookup.TryGetValue(Key,out var found) && found==copy) Encyclopedia.Lookup.Remove(Key);
                    book.IndexLookup.Remove(copy);
                    Destroy(copy);
                }
                if(parameters) Destroy(parameters);
                if(holder) Destroy(holder);
                instance.Logger.LogError(ex);
            }
        }
    }
}
