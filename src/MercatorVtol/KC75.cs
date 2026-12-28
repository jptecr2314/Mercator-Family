using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using Mirage;
using NuclearOption.SavedMission;
using UnityEngine;
using Object=UnityEngine.Object;

namespace JP.MercatorVtol
{
    public static class KC75
    {
        public const string Key="JP_KC75";
        public const string TurboKey="JP_KC75T";
        internal static AircraftDefinition TurboDefinition;
        internal static bool IsTanker(UnitDefinition d)=>d&&(d==Definition||d==TurboDefinition);
        public const float Extra=42000f;
        internal static AircraftDefinition Definition;
        internal static readonly HashSet<string> Family=new(){
            "SmallFighter1","JP_FS20_A","JP_FS20_AHS","JP_FS20_CTOL","JP_FS20_CHS","JP_FS20_T",
            "JP_FS20_NA","JP_FS20_E","JP_FS20_EX","JP_EF20_G","JP_FQ20_A"};
        internal static void Register(Encyclopedia book,AircraftDefinition stock,bool turbo=false)
        {
            int id=turbo?0x6A75C504:0x6A75C503;
            string key=turbo?TurboKey:Key;
            if(Encyclopedia.Lookup.ContainsKey(key)||book.IndexLookup.OfType<UnitDefinition>().Any(d=>
                d && d.unitPrefab && d.unitPrefab.TryGetComponent<NetworkIdentity>(out var net) && net.PrefabHash==id))
                throw new InvalidOperationException(key+" registration conflict");
            var holder=new GameObject(key+" template");
            holder.SetActive(false);
            Object.DontDestroyOnLoad(holder);
            var copy=Object.Instantiate(stock);
            var p=Object.Instantiate(stock.aircraftParameters);
            try{
                var obj=Object.Instantiate(stock.unitPrefab,holder.transform,false);
                obj.name=copy.name=copy.jsonKey=key;
                obj.GetComponent<NetworkIdentity>().PrefabHash=id;
                var plane=obj.GetComponent<Aircraft>();
                ((Unit)plane).definition=copy;
                copy.unitPrefab=obj;
                copy.aircraftParameters=p;
                copy.code=turbo?"KC-75T":"KC-75";
                copy.unitName=p.aircraftName=turbo?"KC-75T Mercator (Turboprop)":"KC-75 Mercator (Jet)";
                copy.value=307;
                if(turbo)Propfan.Build(plane);
                copy.description=(turbo?"Six AC-75 propfans power this tanker. ":"Four jets favour fast rendezvous. ")+
                    "Two internal tanks carry 42 tonnes of extra fuel. Use the four wing hoses for probes or the telescoping centre boom for dorsal fuel doors. Heavy receivers need clear wings. "+
                    $"For AI support, expand the map and select TNK. For a manual takeoff, start at 55% fuel. Hold REFUEL for 0.4 s in the radial menu to offer service. Fly level above 500 m with gear up. Aim for {RefuelSpeed.Air(78)} for Ibis, Chicane or RAH-72, {RefuelSpeed.Air(95)} for Cricket, Tarantula or OA-27, {RefuelSpeed.Air(160)} otherwise. Green rings indicate fuel flow.";
                p.DefaultFuelLevel=.55f;
                var old=plane.weaponManager.hardpointSets;
                var sets=MercatorMounts.External(old);
                plane.weaponManager.hardpointSets=sets;
                Loadout Empty(){
                    var load=new Loadout();
                    foreach(var group in sets)load.mounts.Add(Loadout.Mount.Empty);
                    load.DebugCopyRuntimeToInspector();
                    return load;
                }
                p.DefaultPlayerLoadout=Empty();
                p.StandardLoadouts=new[]{new StandardLoadout{Name="Tanker",FuelRatio=p.DefaultFuelLevel,loadout=Empty()}};
                Receiver.BuddyFinish.Prepare(Encyclopedia.Lookup["SmallFighter1"].unitPrefab.transform);
                Receiver.BuddyVisual.Fit(holder.transform,true);
                var system=obj.AddComponent<KCTransfer>();
                system.plane=plane;
                var sample=obj.GetComponentsInChildren<FuelTank>(true).First();
                var parts=obj.GetComponentsInChildren<UnitPart>(true);
                system.cells=new FuelTank[2];
                for(int i=0;i<2;i++){
                    var floor=parts.Single(t=>t.name==(i==0?"floor":"floor_F"));
                    if(floor.GetComponent<FuelTank>())throw new InvalidOperationException("KC-75 duplicate tank");
                    var cell=system.cells[i]=floor.gameObject.AddComponent<FuelTank>();
                    foreach(var f in AccessTools.GetDeclaredFields(typeof(FuelTank)))
                        if(!f.IsStatic && f.IsDefined(typeof(SerializeField),true))f.SetValue(cell,f.GetValue(sample));
                    Gunship.Set(cell,"part",floor);
                    Gunship.Set(cell,"connectedTanks",Array.Empty<FuelTank>());
                    Gunship.Set(cell,"fuelCapacity",Extra*.5f);
                    floor.mass+=1260;
                    KCHardware.Reservoir(floor.transform,plane.transform,i==0?-2.56f:7.1f);
                }
                system.arms=new KCHose[5];
                for(int i=0;i<5;i++){
                    int side=i<2?-1:1;
                    bool centre=i==4,outer=i%2==1;
                    var mount=centre?obj.transform.Find("floor/ramp"):parts.Single(t=>t.name=="wing3_"+(side<0?"L":"R")).transform;
                    var owner=mount.GetComponentInParent<UnitPart>(true);
                    owner.mass+=centre?460:280;
                    var anchor=centre?new Vector3(0,-1.75f,-15.55f):new Vector3(side*(outer?31.55f:26.05f),.48f,outer?-13.45f:-10.05f);
                    system.arms[i]=KCHardware.Build(plane.transform,mount,owner,anchor,i);
                }
                DirectorPanel.Fit(plane.transform,system.arms);
                obj.SetActive(true);
                copy.mass=parts.Sum(x=>x.mass);
                var info=stock.aircraftInfo;
                copy.aircraftInfo=new AircraftInfo{emptyWeight=copy.mass,maxWeight=info.maxWeight,stallSpeed=info.stallSpeed,
                    maxSpeed=turbo?222f:info.maxSpeed,maneuverability=info.maneuverability};
                ((INetworkDefinition)copy).LookupIndex=book.IndexLookup.Count;
                book.aircraft.Add(copy);
                Encyclopedia.Lookup.Add(key,copy);
                book.IndexLookup.Add(copy);
                if(turbo)TurboDefinition=copy;else Definition=copy;
            }catch{
                book.aircraft.Remove(copy);book.IndexLookup.Remove(copy);
                if(Encyclopedia.Lookup.TryGetValue(key,out var item)&&item==copy)Encyclopedia.Lookup.Remove(key);
                Object.Destroy(holder);Object.Destroy(copy);Object.Destroy(p);throw;
            }
        }
    }
}
