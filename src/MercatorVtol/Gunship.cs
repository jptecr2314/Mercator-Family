using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Mirage;
using NuclearOption.SavedMission;
using UnityEngine;
using Object=UnityEngine.Object;

namespace JP.MercatorVtol
{
    // Independent conventional airframe, sharing the family selector only.
    public static class Gunship
    {
        public const string Key="JP_AC75";
        internal const float Traverse=50f, Depression=52f, Centre=9f, HalfAngle=53f;
        // Aircraft-relative. The aft mount looks under the outer wing at beam.
        internal static float Elevation(bool aft)=>aft?3.5f:8f;
        // A second, inclined hemisphere limits only the wing-facing edge.
        // With level barrels keep the nose gun ahead of the inner propeller and
        // the tail gun behind the outer exhaust. More travel opens below the wing.
        internal static Quaternion WingLimit(bool aft)
            =>aft?Quaternion.Euler(30,-77,0):Quaternion.Euler(17,66,0);
        const string Label="AC-75 Mercator";
        const int PlaneId=0x6A75AC01, ShellId=0x6A75AC02;
        public const string JetKey="JP_AC75J";
        const int JetPlaneId=0x6A75AC06;
        internal static AircraftDefinition Definition,JetDefinition;
        internal static bool Is(UnitDefinition def)=>def && (def==Definition || def==JetDefinition);
        internal static bool IsKey(string key)=>key==Key || key==JetKey;
        internal static void Set(object obj,string member,object value)
            =>AccessTools.Field(obj.GetType(),member).SetValue(obj,value);

        public static void Register(Encyclopedia book,AircraftDefinition donor,bool jet=false)
        {
            var model=jet?JetKey:Key;
            int hash=jet?JetPlaneId:PlaneId;
            var label=jet?"AC-75J Mercator":Label;
            if(jet&&!Definition)throw new InvalidOperationException("AC-75 stores missing");
            if(Encyclopedia.Lookup.ContainsKey(model))throw new InvalidOperationException("AC-75 conflict");
            if(book.IndexLookup.OfType<UnitDefinition>().Any(d=>d && d.unitPrefab &&
                d.unitPrefab.TryGetComponent<NetworkIdentity>(out var id) && (id.PrefabHash==hash || (!jet && id.PrefabHash>=ShellId && id.PrefabHash<=0x6A75AC05))))
                throw new InvalidOperationException("AC-75 network identity conflict");
            var storage=new GameObject(model+" templates");
            storage.SetActive(false);
            Object.DontDestroyOnLoad(storage);
            var mounts=new List<WeaponMount>();
            var start=book.IndexLookup.Count;
            var copy=Object.Instantiate(donor);
            var shells=new List<MissileDefinition>();
            try
            {
                var obj=Object.Instantiate(donor.unitPrefab,storage.transform,false);
                obj.name=model;
                obj.GetComponent<NetworkIdentity>().PrefabHash=hash;
                var plane=obj.GetComponent<Aircraft>();
                var p=Object.Instantiate(donor.aircraftParameters);
                copy.name=copy.jsonKey=model;
                copy.unitName=p.aircraftName=label;
                copy.code=jet?"AC-75J":"AC-75";
                copy.value=352;
                copy.description=(jet?"The AC-75J carries six overwing turbofans. ":"The AC-75 is a six-propfan gunship built for sustained fire support. ")+"Choose an autocannon or a 120 mm howitzer forward and a 120 mm howitzer, 155 mm railgun or 155 mm artillery piece aft. "+
                    "Full battery adds two retractable ventral turrets. Bank left and keep the target abeam or below the left wing. Use the EO/IR tracker to follow it through the turn.";
                copy.aircraftParameters=p;
                copy.unitPrefab=obj;
                ((Unit)plane).definition=copy;
                p.verticalLanding=false;
                p.DefaultFuelLevel=.38f;
                var flares=obj.GetComponentInChildren<FlareEjector>(true);
                Set(flares,"ammo",180);
                if(jet) Overwing.BuildWings(plane); else Propfan.Build(plane);
                TuneSurfaces(plane);
                NoseOptics.Build(plane);

                // All new stores have their own lookup entries. Only read the stock catalog.
                var native=plane.weaponManager.hardpointSets;
                var weapons=book.weaponMounts.ToDictionary(m=>m.jsonKey);
                MissileDefinition projectile=null,artillery=null,special=null,noseShell=null;
                if(!jet)
                {
                    var shell=book.missiles.Single(d=>d && d.name=="Shell_127mm_guided");
                    projectile=HowitzerRound(shell,storage.transform);
                    shells.Add(projectile);
                    var round=book.missiles.Single(d=>d && d.name=="Shell_155mm_guided");
                    var tactical=book.missiles.Single(d=>d && d.name=="NuclearBomb1");
                    artillery=Battery.Shell(round,shell,storage.transform,null);
                    shells.Add(artillery);
                    special=Battery.Shell(round,shell,storage.transform,tactical);
                    shells.Add(special);
                    // Two 120s can be fitted together. Keep their projectile metadata
                    // separate so the second mount cannot replace the first station's info.
                    noseShell=HowitzerRound(shell,storage.transform,true);
                    shells.Add(noseShell);
                }
                using var noseFit=new PortFit(obj.transform,"roof_F/cheek_L",new Vector3(-3.9651f,-.6566f,10.4777f),13.2,.400f,.525,-.731,.46,front:true);
                using var aftFit=new PortFit(obj.transform,"wingroot_L/tailboom1_L",new Vector3(-4.6087f,.0559f,-11.45f),-12.55,.466f,.646,-.839,.512);
                WeaponMount Store(string code,string donorKey,int caliber)
                {
                    if(jet)return weapons[Key+"_"+code];
                    var m=SideMount(weapons[donorKey],code,caliber,storage.transform,
                        code=="AFT155N"?special:code=="AFT155"?artillery:code=="FWD120"?noseShell:projectile,
                        code.StartsWith("AFT",StringComparison.Ordinal)||code=="RAIL155"?aftFit:noseFit);
                    if(Encyclopedia.WeaponLookup.ContainsKey(m.jsonKey))throw new InvalidOperationException(m.jsonKey);
                    mounts.Add(m);
                    return m;
                }
                var small=Store("AUTO20","turret_20mm_rotary",20);
                var twin=Store("AUTO25","Gunpod_25mm_flex",25);
                var rotary=Store("AUTO30","turret_30mm_rotary",30);
                var single=Store("AUTO35","Gunpod_25mm_flex",35);
                var aft=Store("AFT120","76mmSideMount",120);
                var rail=Store("RAIL155","76mmSideMount",155);
                var field=Store("AFT155","76mmSideMount",155);
                var tac=Store("AFT155N","76mmSideMount",155);
                var front=Store("FWD120","76mmSideMount",120);
                HardpointSet Bay(string name,PortFit fit,int slot,params WeaponMount[] options)
                {
                    var part=fit.Part;
                    var point=new GameObject(name){layer=part.gameObject.layer}.transform;
                    point.SetParent(part.transform,false);
                    point.position=obj.transform.TransformPoint(fit.Pivot);
                    point.rotation=obj.transform.rotation*Quaternion.Euler(0,-90,0);
                    var hp=new Hardpoint{transform=point,part=part,bayDoors=Array.Empty<BayDoor>(),
                        BuiltInWeapons=Array.Empty<Weapon>(),BuiltInTurrets=Array.Empty<Turret>()};
                    var set=new HardpointSet{name=name,precludingHardpointSets=new List<byte>()};
                    set.weaponOptions.Add(null);
                    set.weaponOptions.AddRange(options);
                    set.hardpoints.Add(hp);
                    PortBody.Install(plane,fit,point,slot);
                    return set;
                }
                var fw=Bay("Gun Bay / Fwd",noseFit,0,small,twin,rotary,single,front);
                var rear=Bay("Gun Bay / Aft",aftFit,1,aft,rail,field,tac);
                var sets=new[]{fw,rear}.Concat(MercatorMounts.External(native)).ToArray();
                var lower=jet?LowerBattery.Reuse(obj.transform,weapons):LowerBattery.Build(obj.transform,storage.transform,weapons,mounts);
                sets=sets.Concat(lower).ToArray();
                plane.weaponManager.hardpointSets=sets;
                obj.AddComponent<GunBaySupply>();
                obj.AddComponent<FlightPanel>();
                // The C-75 cockpit uses a single collective indicator for the bay.
                foreach(var group in new[]{fw,rear})group.hardpoints[0].HardpointIndex=0;
                Loadout Package(WeaponMount forward,WeaponMount tail=null,bool both=false)
                {
                    var load=new Loadout();
                    load.mounts.Add(new Loadout.Mount(forward));
                    load.mounts.Add(new Loadout.Mount(tail??aft));
                    while(load.mounts.Count<sets.Length)load.mounts.Add(Loadout.Mount.Empty);
                    if(both)for(int i=5;i<7;i++)load.mounts[i]=new Loadout.Mount(sets[i].weaponOptions[1]);
                    load.DebugCopyRuntimeToInspector();
                    return load;
                }
                p.DefaultPlayerLoadout=Package(rotary);
                p.StandardLoadouts=new[]{
                    new StandardLoadout{Name="Gunship",loadout=Package(rotary),FuelRatio=.38f},
                    new StandardLoadout{Name="Heavy",loadout=Package(single),FuelRatio=.38f},
                    new StandardLoadout{Name="Railgun",loadout=Package(rotary,rail),FuelRatio=.35f},
                    new StandardLoadout{Name="Artillery",loadout=Package(twin,field),FuelRatio=.35f},
                    new StandardLoadout{Name="Twin 120",loadout=Package(front,aft),FuelRatio=.35f},
                    new StandardLoadout{Name="Full battery",loadout=Package(rotary,aft,true),FuelRatio=.33f}};
                obj.SetActive(true);
                copy.mass=obj.GetComponentsInChildren<UnitPart>(true).Sum(part=>part.mass);
                var stats=donor.aircraftInfo;
                copy.aircraftInfo=new AircraftInfo{emptyWeight=copy.mass,maxWeight=stats.maxWeight,
                    stallSpeed=stats.stallSpeed,maxSpeed=jet?stats.maxSpeed:222,maneuverability=stats.maneuverability};
                foreach(var m in mounts)
                {
                    ((INetworkDefinition)m).LookupIndex=book.IndexLookup.Count;
                    book.IndexLookup.Add(m);
                    book.weaponMounts.Add(m);
                    Encyclopedia.WeaponLookup.Add(m.jsonKey,m);
                }
                foreach(var shot in shells)
                {
                    ((INetworkDefinition)shot).LookupIndex=book.IndexLookup.Count;
                    book.IndexLookup.Add(shot);
                    book.missiles.Add(shot);
                    Encyclopedia.Lookup.Add(shot.jsonKey,shot);
                }
                ((INetworkDefinition)copy).LookupIndex=book.IndexLookup.Count;
                book.IndexLookup.Add(copy);
                book.aircraft.Add(copy);
                Encyclopedia.Lookup.Add(model,copy);
                if(jet)JetDefinition=copy;else Definition=copy;
                Debug.Log($"Registered {label} dry {copy.mass:F0} kg");
            }
            catch
            {
                foreach(var m in mounts)
                {
                    if(Encyclopedia.WeaponLookup.TryGetValue(m.jsonKey,out var found) && found==m)Encyclopedia.WeaponLookup.Remove(m.jsonKey);
                    book.weaponMounts.Remove(m);
                    Object.Destroy(m);
                }
                foreach(var projectile in shells)
                {
                    if(Encyclopedia.Lookup.TryGetValue(projectile.jsonKey,out var found) && found==projectile)Encyclopedia.Lookup.Remove(projectile.jsonKey);
                    book.missiles.Remove(projectile);
                    Object.Destroy(projectile);
                }
                book.aircraft.Remove(copy);
                book.IndexLookup.RemoveRange(start,book.IndexLookup.Count-start);
                if(copy.aircraftParameters!=donor.aircraftParameters)Object.Destroy(copy.aircraftParameters);
                Object.Destroy(copy);Object.Destroy(storage);
                throw;
            }
        }

        // Faster roll entry and, especially, earlier unloading on release.
        // Only edit the clone's moving surfaces. The game still computes hinge
        // forces, airspeed effects, control filtering and damage.
        static void TuneSurfaces(Aircraft plane)
        {
            var parts=plane.GetComponentsInChildren<ControlSurface>(true);
            foreach(string side in new[]{"_L","_R"})
            {
                var aileron=parts.Single(s=>s.name=="aileron"+side);
                var tail=parts.Single(s=>s.name=="elevator"+side);
                var rudder=parts.Single(s=>s.name=="rudder"+side);
                float sign=side=="_L"?-1f:1f;
                Set(aileron,"servoSpeed",56f);
                Set(aileron,"rollRange",sign*28f);
                Set(tail,"servoSpeed",37f);
                Set(tail,"rollRange",sign*3.5f);
                Set(rudder,"servoSpeed",30f);
            }
        }

        // Variant-only guided HE shell, using the game's guided shell flight model.
        static MissileDefinition HowitzerRound(MissileDefinition donor,Transform parent,bool forward=false)
        {
            var d=Object.Instantiate(donor);
            d.name=d.jsonKey=Key+(forward?"_HE120_FWD":"_HE120");
            d.unitName="120 mm guided HE";
            d.code=forward?"HE120F":"HE120";
            d.mass=23f;
            d.unitPrefab=Object.Instantiate(donor.unitPrefab,parent,false);
            d.unitPrefab.name=d.jsonKey;
            d.unitPrefab.GetComponent<NetworkIdentity>().PrefabHash=forward?0x6A75AC05:ShellId;
            var shell=d.unitPrefab.GetComponent<Missile>();
            shell.definition=d;
            shell.unitName=d.unitName;
            var blast=AccessTools.Field(typeof(Missile),"blastYield");
            blast.SetValue(shell,.88f*(float)blast.GetValue(shell));
            d.unitPrefab.SetActive(true);
            return d;
        }

        static WeaponMount SideMount(WeaponMount donor,string suffix,int mm,Transform parent,MissileDefinition round,PortFit fit)
        {
            var m=Object.Instantiate(donor);
            m.jsonKey=m.name=Key+"_"+suffix;
            // The legacy 30 mm template is unavailable as a standalone choice in Cold Front.
            // Enable only the new AC-75 stores. Preserve mission and HQ availability checks.
            Set(m,"disabled",false);
            m.prefab=Object.Instantiate(donor.prefab,parent,false);
            m.prefab.name=m.jsonKey;
            var gun=m.prefab.GetComponentInChildren<Gun>(true);
            var turret=m.prefab.GetComponentInChildren<Turret>(true);
            bool big=mm>=120, howitzer=mm==120;
            if(big)
            {
                var offset=turret.transform.parent;
                offset.localRotation=Quaternion.identity;
                offset.localPosition=Vector3.zero;
            }
            bool large=mm==155, rail=suffix=="RAIL155", nuclear=suffix=="AFT155N";
            var native=large?Battery.Native(rail?"Railgun1":"Gun155mm_Guided"):null;
            var info=Object.Instantiate(mm==35?Battery.Native("Gun35mm_Autocannon").info:large?native.info:gun.info);
            gun.info=m.info=info;
            info.name=m.jsonKey+"_Info";
            info.weaponName=mm+" mm "+(howitzer?"Howitzer":(mm==25||mm==35)?"Autocannon":"Rotary");
            info.shortName=suffix=="FWD120"?"120 mm F":mm+" mm";
            // Use the space freed by the centre battery for conventional rounds.
            // The tactical load draws three batches. All artillery loaders are single-shot.
            int count=mm switch{20=>4500,25=>3000,30=>2700,35=>1080,120=>120,
                155=>nuclear?Stock.FullTacticalLoad:rail?72:90,_=>throw new ArgumentOutOfRangeException(nameof(mm))};
            int mag=big?1:count;
            if(howitzer)
            {
                Set(gun,"guidedProjectile",round);
                Set(gun,"fireRate",12f);
                info.fireInterval=4.9f;
                info.SetMassPerRound(round.mass);
                info.muzzleVelocity=590f;
                info.maxSpeed=590f;
                info.description="Single-round autoloader. Guided high explosive shells.";
                Set(round.unitPrefab.GetComponent<Missile>(),"info",info);
            }
            if(large)Battery.Heavy(gun,native,info,round,rail,nuclear);
            Battery.Sound(gun,mm);
            Set(gun,"startLoaded",true);
            Set(gun,"magazineCapacity",mag);
            Set(gun,"magazines",count/mag-1);
            Set(gun,"reloadTime",large?info.fireInterval:howitzer?5f:3.6f);
            Set(turret,"traverseRange",Traverse);
            Set(turret,"traverseRate",mm switch{20=>65f,25=>60f,30=>54f,35=>48f,120=>29f,_=>rail?21f:24f});
            Set(turret,"elevationRate",mm switch{20=>52f,25=>48f,30=>44f,35=>39f,120=>25f,_=>rail?18f:21f});
            Set(turret,"minElevation",-Depression);
            bool aft=suffix.StartsWith("AFT",StringComparison.Ordinal)||rail;
            Set(turret,"maxElevation",Elevation(aft));
            var arc=new GameObject("Port field of fire").transform;
            arc.SetParent(m.prefab.transform,false);
            arc.localRotation=Quaternion.Euler(Centre,0,0);
            var cone=new FiringCone();
            Set(cone,"transform",arc);
            Set(cone,"coneAngle",HalfAngle);
            var edge=new GameObject("Port wing clearance").transform;
            edge.SetParent(m.prefab.transform,false);
            edge.localRotation=WingLimit(aft);
            var wing=new FiringCone();
            Set(wing,"transform",edge);
            Set(wing,"coneAngle",90f);
            Set(turret,"firingCones",new[]{cone,wing});
            var stop=gun.gameObject.AddComponent<PortStop>();
            stop.arc=arc;
            stop.wing=edge;
            stop.aft=aft;
            Set(turret,"aimSafetyWeapon",gun);
            foreach(var station in (WeaponStation[])AccessTools.Field(typeof(Turret),"weaponStations").GetValue(turret))
                station.WeaponInfo=info;
            m.mountName=info.weaponName+"  ("+count+")";
            m.description=info.description;
            m.ammo=count;
            m.emptyMass=large?(rail?6300f:5100f):howitzer?3750f:550f;
            m.mass=m.emptyMass+count*info.massPerRound;
            m.GearSafety=m.GroundSafety=true;
            Artillery.Housing(m.prefab.transform,turret,gun,mm,fit,rail,nuclear);
            gun.transform.localRotation=Quaternion.identity;
            m.prefab.SetActive(true);
            return m;
        }
    }
}
