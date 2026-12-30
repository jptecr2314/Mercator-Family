using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Mirage;
using UnityEngine;
using Object=UnityEngine.Object;

namespace JP.MercatorVtol
{
    // Conventional transport. Keep the donor's four turbofans, fuel tanks,
    // thrust ratings, reversers, damage owners and cargo hardpoints.
    public static class C75S
    {
        public const string Key="JP_C75S";
        const int Id=0x6A75C502;
        internal static AircraftDefinition Definition;
        internal const float MaxDry=.88f, ReheatStart=.90f;
        static readonly FieldInfo Stages=AccessTools.Field(typeof(JetNozzle),"afterburners");
        static readonly FieldInfo Outlets=AccessTools.Field(typeof(Turbofan),"nozzles");
        static readonly FieldInfo Amount=AccessTools.Field(Stages.FieldType.GetElementType(),"afterburnerAmount");

        internal static void Register(Encyclopedia book,AircraftDefinition stock,Harmony harmony)
        {
            if(Encyclopedia.Lookup.ContainsKey(Key) || book.IndexLookup.OfType<UnitDefinition>().Any(d=>
                d && d.unitPrefab && d.unitPrefab.TryGetComponent<NetworkIdentity>(out var net) && net.PrefabHash==Id))
                throw new InvalidOperationException("C-75S registration conflict");
            var holder=new GameObject(Key+" template");
            holder.SetActive(false);
            Object.DontDestroyOnLoad(holder);
            var variant=Object.Instantiate(stock);
            var parameters=Object.Instantiate(stock.aircraftParameters);
            try
            {
                var obj=Object.Instantiate(stock.unitPrefab,holder.transform,false);
                obj.name=variant.name=variant.jsonKey=Key;
                variant.code="C-75S";
                parameters.aircraftName=variant.unitName="C-75S Mercator";
                variant.value=328;
                variant.description="The C-75S retains the Mercator's cargo bays for rapid deliveries between airfields. Its flight control system steers four thrust-vectoring nozzles independently to assist pitch, roll and yaw. "+
                    "Use MIL for full dry power. Above 90% lever travel, reheat increases progressively to full throttle.";
                variant.aircraftParameters=parameters;
                variant.unitPrefab=obj;
                obj.GetComponent<NetworkIdentity>().PrefabHash=Id;
                var plane=obj.GetComponent<Aircraft>();
                MercatorMounts.PrepareTransport(plane.weaponManager);
                ((Unit)plane).definition=variant;
                var fans=obj.GetComponentsInChildren<Turbofan>(true);
                if(fans.Length!=4)throw new InvalidOperationException("C-75S engine count");
                var reference=Encyclopedia.Lookup["Fighter1"].unitPrefab.GetComponentsInChildren<JetNozzle>(true)
                    .Single(n=>n.name=="nozzle" && n.GetComponent<MeshFilter>() && ((Array)Stages.GetValue(n)).Length>0);
                var fcs=obj.AddComponent<SprintFcs>();
                SprintThrottle.Install(harmony);
                fcs.plane=plane;
                SprintWing.Install(fcs.plane,fcs,harmony);
                foreach(var fan in fans)Install(fan,reference,fcs);
                harmony.Patch(AccessTools.Method(typeof(JetNozzle),nameof(JetNozzle.Thrust)),
                    prefix:new HarmonyMethod(typeof(C75S),nameof(Interlock)));
                obj.SetActive(true);
                ((INetworkDefinition)variant).LookupIndex=book.IndexLookup.Count;
                book.aircraft.Add(variant);
                Encyclopedia.Lookup.Add(Key,variant);
                book.IndexLookup.Add(variant);
                Definition=variant;
            }
            catch
            {
                book.aircraft.Remove(variant);
                book.IndexLookup.Remove(variant);
                if(Encyclopedia.Lookup.TryGetValue(Key,out var d) && d==variant)Encyclopedia.Lookup.Remove(Key);
                Object.Destroy(holder);
                Object.Destroy(parameters);
                Object.Destroy(variant);
                throw;
            }
        }

        // A reversing Turbofan reports 1 - reverser travel as rpmRatio.
        // Require actual dry power too, including during engine failure.
        static void Interlock(JetNozzle __instance,Aircraft ___aircraft,float rpmRatio,float thrustRatio,
            float thrustAmount,ref bool allowAfterburner)
        {
            if(!___aircraft || !___aircraft.definition)return;
            if(___aircraft.definition==X75.Definition){
                var x=___aircraft.GetComponent<X75>();
                if(x && x.outlet==__instance && (!___aircraft.Ignition || thrustAmount<=0 || rpmRatio<.999f || thrustRatio<.85f)){
                    allowAfterburner=false;
                    Amount.SetValue(((Array)Stages.GetValue(__instance)).GetValue(0),0f);
                }
                return;
            }
            if(___aircraft.definition!=Definition)return;
            bool blocked=!___aircraft.Ignition || thrustAmount<=0 || rpmRatio<.999f || ___aircraft.GetInputs().customAxis1<=.5f;
            // Run before the game's single AddForceAtPosition, dry or wet.
            if(__instance.transform.parent && __instance.transform.parent.TryGetComponent<SprintExhaust>(out var drive))
                drive.Steer(blocked);
            if(blocked)
            {
                allowAfterburner=false;
                if(__instance.GetTotalThrust()>0)Amount.SetValue(((Array)Stages.GetValue(__instance)).GetValue(0),0f);
            }
            else if(thrustRatio<.85f)allowAfterburner=false;
        }

        static AudioSource Sound(Transform parent,AudioSource sample)
        {
            var a=parent.gameObject.AddComponent<AudioSource>();
            a.enabled=false;
            a.clip=sample.clip;
            a.outputAudioMixerGroup=sample.outputAudioMixerGroup;
            a.spatialBlend=sample.spatialBlend;
            a.pitch=sample.pitch;
            a.dopplerLevel=sample.dopplerLevel;
            a.minDistance=sample.minDistance;
            a.maxDistance=sample.maxDistance;
            a.rolloffMode=sample.rolloffMode;
            if(a.rolloffMode==AudioRolloffMode.Custom)
                a.SetCustomCurve(AudioSourceCurveType.CustomRolloff,sample.GetCustomCurve(AudioSourceCurveType.CustomRolloff));
            a.volume=0;
            a.loop=a.playOnAwake=true;
            return a;
        }

        static void Install(Turbofan fan,JetNozzle reference,SprintFcs fcs)
        {
            // Revoker lever schedule. Turbofan clamps dry RPM at MaxDry and
            // passes the unmodified lever to JetNozzle for proportional reheat.
            Gunship.Set(fan,"throttleRemap",new Vector2(0f,MaxDry));
            var nozzle=((JetNozzle[])Outlets.GetValue(fan)).Single();
            if(((Array)Stages.GetValue(nozzle)).Length!=0)throw new InvalidOperationException("Unexpected stock reheat");
            var engine=nozzle.transform.parent;
            if(!engine || !engine.name.StartsWith("engine"))throw new InvalidOperationException("C-75 nozzle owner");
            // The core is offset towards the fuselage on both sides.
            float x=engine.name=="engine1" || engine.name=="engine2"?.0203f:-.0203f;
            var drive=SprintExhaust.Build(engine,nozzle,x,fan.staticThrust*.50f,reference);
            drive.fcs=fcs;
            drive.core=fan;
            InstallStage(fan,nozzle,reference,drive.outlet.transform,drive.pivot,drive);
        }

        internal static void InstallStage(Turbofan fan,JetNozzle nozzle,JetNozzle reference,Transform fx,Transform axis,SprintExhaust drive=null)
        {
            var sample=((Array)Stages.GetValue(reference)).GetValue(0);
            var type=sample.GetType();
            var stage=Activator.CreateInstance(type,true);
            T Read<T>(string k)=>(T)AccessTools.Field(type,k).GetValue(sample);
            void Set(string k,object value)=>Gunship.Set(stage,k,value);
            // Share the installed meshes only. Game code animates per-pod
            // renderer instances, with no extra engine or mutable donor state.
            MeshRenderer Effect(string field,string name)
            {
                var original=Read<Renderer>(field);
                if(!original || original.transform.parent!=reference.transform)
                    throw new InvalidOperationException("Unexpected FS-12 effect attachment");
                var renderer=JetBank.Burner(fx,original);
                renderer.name=name;
                renderer.transform.localPosition=original.transform.localPosition;
                renderer.transform.localRotation=original.transform.localRotation;
                renderer.transform.localScale=original.transform.localScale;
                renderer.enabled=original.enabled;
                return renderer;
            }
            var flame=Effect("flameRenderer",drive?"C-75S flame":"X-75 flame");
            flame.enabled=false;
            var glow=Effect("nozzleGlowRenderer",drive?"C-75S liner":"X-75 liner");
            if(drive){drive.flame=flame.transform;drive.glow=glow.transform;}
            Gunship.Set(nozzle,"thrustTransform",axis);
            Set("flameRenderer",flame);
            Set("nozzleGlowRenderer",glow);
            Set("thrustDirection",axis);
            Set("source",Sound(fx,Read<AudioSource>("source")));
            Set("distantSource",Sound(fx,Read<AudioSource>("distantSource")));
            Set("interiorSound",Read<AudioClip>("interiorSound"));
            Set("exteriorSound",Read<AudioClip>("exteriorSound"));
            Set("afterburnerVolume",Read<float>("afterburnerVolume")*.5f);
            Set("nozzleGlowBrightness",Read<float>("nozzleGlowBrightness"));
            Set("flameBrightness",Read<float>("flameBrightness"));
            foreach(var key in new[]{"temperature","IRIntensity"})
                Set(key,Read<float>(key));
            Set("smoothing",7f);
            Set("throttleStart",ReheatStart);
            Set("throttleEnd",1f);
            Set("thrust",fan.staticThrust*.50f);
            Set("fuelConsumption",(float)AccessTools.Field(typeof(Turbofan),"fuelConsumptionMax").GetValue(fan)*2f);
            var stages=Array.CreateInstance(type,1);
            stages.SetValue(stage,0);
            Stages.SetValue(nozzle,stages);
        }
    }
}
