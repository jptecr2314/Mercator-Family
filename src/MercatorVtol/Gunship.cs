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
        const string Label="AC-75 Mercator";
        const int PlaneId=0x6A75AC01, ShellId=0x6A75AC02;
        internal static AircraftDefinition Definition;
        internal static void Set(object obj,string member,object value)
            =>AccessTools.Field(obj.GetType(),member).SetValue(obj,value);

        public static void Register(Encyclopedia book,AircraftDefinition donor)
        {
            if(Encyclopedia.Lookup.ContainsKey(Key))throw new InvalidOperationException("AC-75 conflict");
            if(book.IndexLookup.OfType<UnitDefinition>().Any(d=>d && d.unitPrefab &&
                d.unitPrefab.TryGetComponent<NetworkIdentity>(out var id) && (id.PrefabHash==PlaneId || (id.PrefabHash>=ShellId && id.PrefabHash<=0x6A75AC04))))
                throw new InvalidOperationException("AC-75 network identity conflict");
            var storage=new GameObject(Key+" templates");
            storage.SetActive(false);
            Object.DontDestroyOnLoad(storage);
            var mounts=new List<WeaponMount>();
            var start=book.IndexLookup.Count;
            var copy=Object.Instantiate(donor);
            var shells=new List<MissileDefinition>();
            try
            {
                var obj=Object.Instantiate(donor.unitPrefab,storage.transform,false);
                obj.name=Key;
                obj.GetComponent<NetworkIdentity>().PrefabHash=PlaneId;
                var plane=obj.GetComponent<Aircraft>();
                var p=Object.Instantiate(donor.aircraftParameters);
                copy.name=copy.jsonKey=Key;
                copy.unitName=p.aircraftName=Label;
                copy.code="AC-75";
                copy.value=352;
                copy.description="The AC-75 is a six-propfan gunship built for sustained fire support. Three stations on the left side can carry an autocannon, a medium cannon and a 120 mm howitzer, 155 mm railgun or 155 mm artillery piece. "+
                    "Orbit to the left and use the EO/IR tracker to keep targets below the port wing.";
                copy.aircraftParameters=p;
                copy.unitPrefab=obj;
                ((Unit)plane).definition=copy;
                p.verticalLanding=false;
                p.DefaultFuelLevel=.38f;
                var flares=obj.GetComponentInChildren<FlareEjector>(true);
                Set(flares,"ammo",180);
                Propfan.Build(plane);
                NoseOptics.Build(plane);

                // All new stores have their own lookup entries. Only read the stock catalog.
                var native=plane.weaponManager.hardpointSets;
                var weapons=book.weaponMounts.ToDictionary(m=>m.jsonKey);
                var forwardBay=MercatorMounts.Find(native,"weaponBay_FR","Capacitor_20MJ_CJ1");
                var gx=forwardBay.weaponOptions.First(m=>m && m.jsonKey=="Capacitor_20MJ_CJ1");
                var shell=book.missiles.Single(d=>d && d.name=="Shell_127mm_guided");
                var projectile=HowitzerRound(shell,storage.transform);
                shells.Add(projectile);
                var round=book.missiles.Single(d=>d && d.name=="Shell_155mm_guided");
                var tactical=book.missiles.Single(d=>d && d.name=="NuclearBomb1");
                var artillery=Battery.Shell(round,shell,storage.transform,null);
                shells.Add(artillery);
                var special=Battery.Shell(round,shell,storage.transform,tactical);
                shells.Add(special);
                using var noseFit=new PortFit(obj.transform,"roof_F/cheek_L",new Vector3(-3.9651f,-.6566f,10.4777f),8.79,.365f,.497,-.718,.438,front:true);
                using var midFit=new PortFit(obj.transform,"wingroot_L",new Vector3(-4.5792f,1.012f,-.0986f),.2925,.412f,.565,-.751,.476,middle:true);
                using var aftFit=new PortFit(obj.transform,"wingroot_L/tailboom1_L",new Vector3(-4.6087f,.0559f,-11.45f),-8.205,.466f,.646,-.839,.512);
                WeaponMount Store(string code,string donorKey,int caliber)
                {
                    var m=SideMount(weapons[donorKey],code,caliber,storage.transform,
                        code=="AFT155N"?special:code=="AFT155"?artillery:projectile,
                        caliber>=120?aftFit:caliber>=57?midFit:noseFit);
                    if(Encyclopedia.WeaponLookup.ContainsKey(m.jsonKey))throw new InvalidOperationException(m.jsonKey);
                    mounts.Add(m);
                    return m;
                }
                var small=Store("AUTO20","turret_20mm_rotary",20);
                var twin=Store("AUTO25","Gunpod_25mm_flex",25);
                var rotary=Store("AUTO30","turret_30mm_rotary",30);
                var single=Store("AUTO35","Gunpod_25mm_flex",35);
                var medium=Store("MID57","57mmSideMount",57);
                var heavy=Store("MID76","76mmSideMount",76);
                var aft=Store("AFT120","76mmSideMount",120);
                var rail=Store("RAIL155","76mmSideMount",155);
                var field=Store("AFT155","76mmSideMount",155);
                var tac=Store("AFT155N","76mmSideMount",155);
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
                // Eliminate the original cargo / drop bay exclusion rules only on this clone.
                var power=new HardpointSet{name="Gun Bay / Power",precludingHardpointSets=new List<byte>(),
                    weaponOptions=new List<WeaponMount>{null,gx},hardpoints=new List<Hardpoint>{
                        forwardBay.hardpoints.First(h=>h.transform && h.transform.name=="weaponBay_FR")}};
                var fw=Bay("Gun Bay / Fwd",noseFit,0,small,twin,rotary,single);
                var mid=Bay("Gun Bay / Mid",midFit,1,medium,heavy);
                var rear=Bay("Gun Bay / Aft",aftFit,2,aft,rail,field,tac);
                var sets=new[]{fw,mid,rear,power}.Concat(MercatorMounts.External(native)).ToArray();
                plane.weaponManager.hardpointSets=sets;
                obj.AddComponent<GunBaySupply>();
                obj.AddComponent<FlightPanel>();
                // The C-75 cockpit uses a single collective indicator for the bay.
                foreach(var group in new[]{fw,mid,rear})group.hardpoints[0].HardpointIndex=0;
                Loadout Package(WeaponMount forward,WeaponMount centre,WeaponMount tail=null)
                {
                    var load=new Loadout();
                    foreach(var m in new[]{forward,centre,tail??aft,gx,null,null,null})load.mounts.Add(new Loadout.Mount(m));
                    load.DebugCopyRuntimeToInspector();
                    return load;
                }
                p.DefaultPlayerLoadout=Package(rotary,medium);
                p.StandardLoadouts=new[]{
                    new StandardLoadout{Name="Gunship",loadout=Package(rotary,medium),FuelRatio=.38f},
                    new StandardLoadout{Name="Heavy",loadout=Package(small,heavy),FuelRatio=.38f},
                    new StandardLoadout{Name="Railgun",loadout=Package(rotary,medium,rail),FuelRatio=.35f},
                    new StandardLoadout{Name="Artillery",loadout=Package(twin,heavy,field),FuelRatio=.35f}};
                obj.SetActive(true);
                copy.mass=obj.GetComponentsInChildren<UnitPart>(true).Sum(part=>part.mass);
                var stats=donor.aircraftInfo;
                copy.aircraftInfo=new AircraftInfo{emptyWeight=copy.mass,maxWeight=stats.maxWeight,
                    stallSpeed=stats.stallSpeed,maxSpeed=222,maneuverability=stats.maneuverability};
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
                Encyclopedia.Lookup.Add(Key,copy);
                Definition=copy;
                Debug.Log($"Registered {Label} dry {copy.mass:F0} kg, {mounts.Count} gun options");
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

        // Variant-only guided HE shell, using the game's guided shell flight model.
        static MissileDefinition HowitzerRound(MissileDefinition donor,Transform parent)
        {
            var d=Object.Instantiate(donor);
            d.name=d.jsonKey=Key+"_HE120";
            d.unitName="120 mm guided HE";
            d.code="HE120";
            d.mass=23f;
            d.unitPrefab=Object.Instantiate(donor.unitPrefab,parent,false);
            d.unitPrefab.name=d.jsonKey;
            d.unitPrefab.GetComponent<NetworkIdentity>().PrefabHash=ShellId;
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
            // The legacy 57 and 30 templates are not standalone choices in Cold Front.
            // Enable only the new AC-75 stores. Preserve mission and HQ availability checks.
            Set(m,"disabled",false);
            m.prefab=Object.Instantiate(donor.prefab,parent,false);
            m.prefab.name=m.jsonKey;
            var gun=m.prefab.GetComponentInChildren<Gun>(true);
            var turret=m.prefab.GetComponentInChildren<Turret>(true);
            bool big=mm>=57, howitzer=mm==120;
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
            info.weaponName=mm+" mm "+(howitzer?"Howitzer":mm==76?"Guided Cannon":mm==57?"Cannon":(mm==25||mm==35)?"Autocannon":"Rotary");
            info.shortName=mm+" mm";
            int count=large?(nuclear?6:rail?24:30):mm switch{20=>1500,25=>1000,30=>900,35=>360,57=>180,76=>100,_=>40};
            int mag=large?1:mm switch{57=>10,76=>10,120=>1,_=>count};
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
            Set(gun,"reloadTime",large?info.fireInterval:howitzer?5f:mm==76?4f:3.6f);
            Set(turret,"traverseRange",26f);
            Set(turret,"minElevation",-52f);
            float stop=mm<=35?20:mm<120?16:12;
            Set(turret,"maxElevation",-stop);
            gun.gameObject.AddComponent<PortStop>().minimum=stop;
            // Fixed to the mount, independent of traverse and elevation.
            var arc=new GameObject("Port field of fire").transform;
            arc.SetParent(m.prefab.transform,false);
            // The middle station sits almost inline with the inboard nacelle.
            // Leave room for the entire rotor swept disk on all three engines.
            bool underWing=mm==57 || mm==76;
            arc.localRotation=Quaternion.Euler(underWing?34:mm<=35?36:32,0,0);
            var cone=new FiringCone();
            Set(cone,"transform",arc);
            Set(cone,"coneAngle",underWing?18f:mm<=35?16f:20f);
            Set(turret,"firingCones",new[]{cone});
            Set(turret,"aimSafetyWeapon",gun);
            foreach(var station in (WeaponStation[])AccessTools.Field(typeof(Turret),"weaponStations").GetValue(turret))
                station.WeaponInfo=info;
            m.mountName=info.weaponName+"  ("+count+")";
            m.description=info.description;
            m.ammo=count;
            m.emptyMass=large?(rail?6300f:5100f):howitzer?3750f:big?1600f:550f;
            m.mass=m.emptyMass+count*info.massPerRound;
            m.GearSafety=m.GroundSafety=true;
            Artillery.Housing(m.prefab.transform,turret,gun,mm,fit,rail,nuclear);
            gun.transform.localRotation=Quaternion.Euler(stop+5f,0,0);
            m.prefab.SetActive(true);
            return m;
        }
    }
}
