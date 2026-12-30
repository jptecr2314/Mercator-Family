using System;
using System.Linq;
using System.Collections.Generic;
using NuclearOption.SavedMission;
using Mirage;
using UnityEngine;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    // Native aircraft, mounts, targeting, door interlocks and weapons replication.
    // The four original sockets retain their own doors and selectors.
    public static class Bomber
    {
        public const string Key="JP_B75";
        const int Id=0x6A75B501;
        internal static AircraftDefinition Definition;
        const string General="bomb_250_internalx18",Glide="bomb_250_glide_internalx18",
            Heavy="bomb_500_internalx8",Auger="bomb_penetrator1_internalx4",Demo="bomb_demolition_bayx2";
        const string Pab80="bomb_glide1_six_inernal",Cruise="CruiseMissile1_internal",
            AirGround="AGM_heavy_internalx2",Sea="AShM1_internalx2";
        internal static void Register(Encyclopedia book,AircraftDefinition stock)
        {
            if(Encyclopedia.Lookup.ContainsKey(Key)||book.IndexLookup.OfType<UnitDefinition>().Any(d=>d&&d.unitPrefab&&
                d.unitPrefab.TryGetComponent<NetworkIdentity>(out var net)&&net.PrefabHash==Id))
                throw new InvalidOperationException("B-75 registration conflict");
            var holder=new GameObject(Key+" template");
            holder.SetActive(false);
            Object.DontDestroyOnLoad(holder);
            var d=Object.Instantiate(stock);
            var p=Object.Instantiate(stock.aircraftParameters);
            int start=book.IndexLookup.Count;
            var packs=new List<WeaponMount>();
            try{
                var obj=Object.Instantiate(stock.unitPrefab,holder.transform,false);
                obj.name=d.jsonKey=d.name=Key;
                d.code="B-75";
                d.unitName=p.aircraftName="B-75 Bercator";
                d.value=342;
                d.description="The B-75 has four underwing turbofans, a fifth engine between the fins and four independent internal bomb racks. Choose the load behind each door. The rear racks have extra headroom. Watch fuel and takeoff weight with full racks. Use the standard weapon selector and release controls.";
                d.aircraftParameters=p;
                d.unitPrefab=obj;
                obj.GetComponent<NetworkIdentity>().PrefabHash=Id;
                var plane=obj.GetComponent<Aircraft>();
                ((Unit)plane).definition=d;
                Overwing.BuildTail(plane);
                d.mass=obj.GetComponentsInChildren<UnitPart>(true).Sum(part=>part.mass);
                var stats=stock.aircraftInfo;
                d.aircraftInfo=new AircraftInfo{emptyWeight=d.mass,maxWeight=stats.maxWeight,
                    stallSpeed=stats.stallSpeed,maxSpeed=stats.maxSpeed,maneuverability=stats.maneuverability};
                var original=plane.weaponManager.hardpointSets;
                // Keep at least 0.32 m between the lowest mesh and the native socket.
                (string key,string label,int cols,int rows,float pitch,float top,int fwd,int aft)[] types={
                    // donor, label, columns, longitudinal sections, tier pitch, top offset, forward / rear tiers
                    (General,"PAB-250",2,1,.715f,.32f,4,5),
                    (Glide,"PAB-250LR",2,1,.815f,.20f,3,4),
                    ("bomb_500_internalx12","GPO-500",2,1,1.02f,.32f,2,3),
                    (Auger,"GPO-2P Auger",2,1,1.11f,.58f,2,3),
                    (Demo,"Demolition Bomb",1,1,1.30f,1.09f,2,2),
                    ("bomb_125_internalx6","PAB-125",3,2,.278f,0f,10,13)
                };
                WeaponMount Pack(string key,string label,int across,int length,float pitch,float top,int layers,Bounds? measured=null){
                    var originalMount=book.weaponMounts.Single(m=>m&&m.jsonKey==key);
                    int factor=across*length*layers;
                    string id=Key+"_"+key+"_x"+factor;
                    var existing=packs.FirstOrDefault(m=>m.jsonKey==id);
                    if(existing)return existing;
                    if(Encyclopedia.WeaponLookup.ContainsKey(id))throw new InvalidOperationException(id);
                    var m=Object.Instantiate(originalMount);
                    packs.Add(m);
                    m.name=m.jsonKey=id;
                    m.prefab=new GameObject(id);
                    m.prefab.transform.SetParent(holder.transform,false);
                    m.ammo*=factor;
                    m.emptyMass*=factor;
                    // Native initialization can compute mass before counting the
                    // six mounted PAB-80LRs. Use the final count on our clone.
                    m.mass=key==Pab80?m.emptyMass+m.ammo*m.info.massPerRound:originalMount.mass*factor;
                    m.missileBay=true;
                    m.emptyCost*=factor;
                    m.mountName=label+" x"+m.ammo;
                    m.description="Internal rack for "+m.ammo+" "+label+" rounds.";
                    m.sortWeapons=false;
                    float spacing=across==3?.907f:1.22f;
                    float step=key switch{Pab80=>3.86f,Cruise=>4.56f,AirGround=>2.64f,Sea=>4.11f,_=>3.70f};
                    float center=key switch{Cruise=>.01f,AirGround=>-.065f,Sea=>-.01f,_=>length>1?-.20f:0f};
                    float lateral=0f;
                    if(measured is Bounds box){
                        // The donor origin may be on a pylon or a rail. Center the loaded mesh.
                        lateral=-box.center.x;
                        center=-box.center.z;
                        top=box.max.y+.012f;
                        spacing=box.size.x+.045f;
                        step=box.size.z+.055f;
                    }
                    for(int level=0;level<layers;level++)
                    for(int col=0;col<across;col++)
                    for(int row=0;row<length;row++){
                        var stack=Object.Instantiate(originalMount.prefab,m.prefab.transform,false);
                        stack.transform.localPosition=new V(lateral+(col-(across-1)*.5f)*spacing,
                            -top-level*pitch,(row-(length-1)*.5f)*step+center);
                    }
                    // Native stations fire in ascending priority. Clear the lower
                    // rows before releasing stores directly above them.
                    var root=m.prefab.transform;
                    var weapons=root.GetComponentsInChildren<Weapon>(true);
                    if(weapons.Length!=m.ammo)throw new InvalidOperationException("B-75 store count "+id);
                    int priority=0;
                    foreach(var w in weapons.OrderBy(w=>Mathf.RoundToInt(root.InverseTransformPoint(w.transform.position).y*100f))
                        .ThenBy(w=>w.priority).ThenBy(w=>Mathf.Abs(w.transform.position.x)))
                        w.priority=priority++;
                    Guides(root,measured.HasValue?3:across,layers,pitch);
                    return m;
                }
                HardpointSet Bay(string socket,string title,int i){
                    var old=MercatorMounts.Find(original,socket,Demo);
                    var hp=old.hardpoints.Single(h=>h.transform.name==socket);
                    if(!hp.part||hp.bayDoors.Length!=2||hp.bayDoors.Any(b=>!b))
                        throw new InvalidOperationException("B-75 incomplete bay "+socket);
                    bool front=i<2;
                    var group=new HardpointSet{name=title,SymmetryWithPrev=false,precludingHardpointSets=new List<byte>(),
                        dimensions=old.dimensions,massLimit=old.massLimit,weaponOptions=new List<WeaponMount>{null}};
                    group.hardpoints.Add(hp);
                    hp.HardpointIndex=i;
                    foreach(var t in types)
                        group.weaponOptions.Add(Pack(t.key,t.label,t.cols,t.rows,t.pitch,t.top,front?t.fwd:t.aft));
                    group.weaponOptions.Add(Pack(General,"PAB-250",2,1,.715f,.32f,1));
                    group.weaponOptions.Add(Pack(Heavy,"GPO-500",2,1,1.02f,.32f,1));
                    group.weaponOptions.Add(Pack(Demo,"Demolition Bomb",1,1,1.30f,1.09f,1));
                    // Append after the original options, keeping preset and save IDs stable.
                    group.weaponOptions.Add(Pack(Pab80,"PAB-80LR",3,2,.328f,-.02f,front?8:11));
                    group.weaponOptions.Add(Pack(Cruise,"ALM-C450",3,2,.80f,.19f,front?3:4));
                    group.weaponOptions.Add(Pack(AirGround,"AGM-68",2,3,.56f,.11f,front?5:6));
                    group.weaponOptions.Add(Pack(Sea,"AShM-300",1,2,.72f,.06f,front?4:5));
                    hp.transform.position+=obj.transform.up*(front?3.15f:3.89f);
                    Rack(hp.transform);
                    return group;
                }
                var sets=new[]{Bay("weaponBay_FL","Fwd Left Bay",0),Bay("weaponBay_FR","Fwd Right Bay",1),
                    Bay("weaponBay_RL","Aft Left Bay",2),Bay("weaponBay_RR","Aft Right Bay",3)}
                    .Concat(MercatorMounts.External(original)).ToArray();
                // Append only after building all stock racks, in a stable order for saves.
                foreach(var spec in Addons){
                    var donor=book.weaponMounts.FirstOrDefault(m=>m&&m.jsonKey==spec.key);
                    if(!donor)continue;
                    int checkpoint=packs.Count;
                    try{
                        var box=Measure(donor,spec.rounds);
                        float pitch=box.size.y+.05f;
                        // Leave room for the frame guides, the center divider and the door edges.
                        if(!(box.size.x*spec.cols+.045f*(spec.cols-1)<=2.64f &&
                             box.size.z*spec.rows+.055f*(spec.rows-1)<=9.10f &&
                             pitch*spec.front-.038f<=2.83f && pitch*spec.rear-.038f<=3.57f))
                            throw new InvalidOperationException("rack envelope exceeded");
                        WeaponMount Load(int levels)=>Pack(spec.key,spec.name,spec.cols,spec.rows,pitch,0,levels,box);
                        var front=Load(spec.front);
                        var rear=Load(spec.rear);
                        for(int i=0;i<4;i++)sets[i].weaponOptions.Add(i<2?front:rear);
                    }catch(Exception ex){
                        for(int k=packs.Count-1;k>=checkpoint;k--){
                            var bad=packs[k];
                            if(bad.prefab&&bad.prefab.transform.parent==holder.transform)Object.Destroy(bad.prefab);
                            Object.Destroy(bad);
                            packs.RemoveAt(k);
                        }
                        Debug.LogWarning($"B-75 skipped {spec.key}: {ex.Message}");
                    }
                }
                plane.weaponManager.hardpointSets=sets;
                // The order mirrors the menu, excluding the empty entry.
                const int pab=0,glide=1,heavy=2,auger=3,demo=4,small=5,patrol=6,lightHeavy=7;
                const int lightGlide=9,cruise=10,agm=11,naval=12;
                Loadout Fit(params int[] choices){
                    var load=new Loadout();
                    for(int i=0;i<4;i++)load.mounts.Add(new Loadout.Mount(sets[i].weaponOptions[1+choices[i%choices.Length]]));
                    while(load.mounts.Count<sets.Length)load.mounts.Add(Loadout.Mount.Empty);
                    load.DebugCopyRuntimeToInspector();
                    return load;
                }
                StandardLoadout Preset(string name,float fuel,params int[] choices)=>
                    new StandardLoadout{Name=name,loadout=Fit(choices),FuelRatio=fuel};
                p.DefaultFuelLevel=.35f;
                p.DefaultPlayerLoadout=Fit(patrol);
                p.StandardLoadouts=new[]{
                    Preset("Patrol",.35f,patrol),Preset("Mixed",.30f,lightHeavy,lightHeavy,patrol,patrol),
                    Preset("PAB-250",.20f,pab),Preset("Glide",.25f,glide),
                    Preset("Heavy",.25f,heavy),Preset("Auger",.28f,auger),
                    Preset("Demolition",.20f,demo),Preset("Maximum count",.15f,small),
                    Preset("PAB-80LR",.15f,lightGlide),Preset("ALM-C450",.35f,cruise),
                    Preset("AGM-68",.35f,agm),Preset("AShM-300",.35f,naval),
                    Preset("Mixed strike",.35f,lightGlide,cruise,agm,naval)};
                foreach(var m in packs){
                    ((INetworkDefinition)m).LookupIndex=book.IndexLookup.Count;
                    book.IndexLookup.Add(m);
                    book.weaponMounts.Add(m);
                    Encyclopedia.WeaponLookup.Add(m.jsonKey,m);
                }
                obj.SetActive(true);
                ((INetworkDefinition)d).LookupIndex=book.IndexLookup.Count;
                book.aircraft.Add(d);
                Encyclopedia.Lookup.Add(Key,d);
                book.IndexLookup.Add(d);
                Definition=d;
            }catch{
                book.aircraft.Remove(d);
                foreach(var m in packs){
                    if(Encyclopedia.WeaponLookup.TryGetValue(m.jsonKey,out var item)&&item==m)Encyclopedia.WeaponLookup.Remove(m.jsonKey);
                    book.weaponMounts.Remove(m);Object.Destroy(m);
                }
                book.IndexLookup.RemoveRange(start,book.IndexLookup.Count-start);
                if(Encyclopedia.Lookup.TryGetValue(Key,out var entry)&&entry==d)Encyclopedia.Lookup.Remove(Key);
                Object.Destroy(holder);Object.Destroy(p);Object.Destroy(d);throw;
            }
        }
        // Third-party stores are resolved from Blueprinter's live catalog. Never modify
        // or embed a provider's data. Counts are fixed, not rounded from client floats.
        static readonly (string key,string name,int rounds,int cols,int rows,int front,int rear)[] Addons={
            ("Aryx_ClusterBomb1_Single_Internal","CBO-400",1,5,3,5,6),
            ("aryx_glidebomb400_double_internal","PGM-400LR",2,2,3,5,7),
            ("aryx_wep_glidebomb_3000_single_internal","PAB-3000LR",1,2,2,2,3),
            ("Aryx_FastAGM1_Internal_x6","AGM-27 Pyre",6,3,2,9,12),
            ("Aryx_SmallCruiseMissile1_Octo_Internal","AGM-76 Atlatl",8,2,2,7,9),
            ("Aryx_FastAShM1_double_internal","AGM-111",2,1,1,4,6),
            ("Aryx_Hypersonic1_Single_Internal","HSM-750",1,1,1,2,3),
            ("Aryx_Hypersonic1_Nuke_Single_Internal","HSM-N 20kt",1,1,1,2,3),
            ("Aryx_Wep_TuskoN_Tactical_Internal","Tusko-N 1.5kt",1,4,2,4,5),
            ("Aryx_MegatonNuke_Internal_Raised_x1","GSB-N 3Mt",1,2,1,2,2),
            ("stryker_bomb_400_internalx2","SGB-400",2,2,3,6,7),
            ("stryker_LCM1_internalx2","ALCM-75",2,3,3,7,9),
        };
        static Bounds Measure(WeaponMount mount,int rounds){
            if(!mount.prefab||!mount.info||mount.ammo!=rounds||mount.mass<=0||
               mount.prefab.transform.localScale!=V.one)
                throw new InvalidOperationException("unexpected store definition");
            var guns=mount.prefab.GetComponentsInChildren<Weapon>(true);
            if(guns.Length!=rounds||guns.Any(w=>!(w is MountedMissile)))
                throw new InvalidOperationException("unexpected launcher");
            Transform root=mount.prefab.transform;
            Bounds box=default;
            bool first=true;
            foreach(var mesh in root.GetComponentsInChildren<MeshFilter>(true)){
                if(!mesh.sharedMesh)continue;
                Bounds b=mesh.sharedMesh.bounds;
                for(int c=0;c<8;c++){
                    V corner=b.center+V.Scale(b.extents,new V((c&1)==0?-1:1,(c&2)==0?-1:1,(c&4)==0?-1:1));
                    V point=root.InverseTransformPoint(mesh.transform.TransformPoint(corner));
                    if(first){box=new Bounds(point,V.zero);first=false;}
                    else box.Encapsulate(point);
                }
            }
            if(first||box.size.x<=0||box.size.y<=0||box.size.z<=0)
                throw new InvalidOperationException("missing store geometry");
            return box;
        }
        static void Rack(Transform anchor){
            var m=new AcMesh();
            foreach(float z in new[]{-3.18f,0f,3.18f}){
                m.Block(Cast,new V(0,.468f,z),new V(2.72f,.16f,.22f));
                foreach(int side in new[]{-1,1}){
                    float x=1.07f*side;
                    m.Block(Plate,new V(x,.50f,z),new V(.38f,.14f,.53f));
                    m.Block(Barrel,new V(x,.291f,z),new V(.20f,.32f,.184f));
                    m.Block(Alloy,new V(x,.198f,z),new V(.24f,.14f,.211f));
                    m.Block(Ochre,new V(x,.24f,z),new V(.244f,.032f,.215f),.005f);
                }
                m.Block(Cast,new V(0,.135f,z),new V(2.84f,.123f,.18f));
            }
            foreach(float x in new[]{-1.07f,-.32f,.32f,1.07f}){
                m.Block(Plate,new V(x,.063f,0),new V(.106f,.092f,7.35f));
                m.Block(Barrel,new V(x,.015f,0),new V(.153f,.03f,7.35f));
            }
            m.Attach(anchor,"B-75 suspension frame");
        }
        static void Guides(Transform anchor,int columns,int levels,float pitch){
            var m=new AcMesh();
            float edge=columns==3?1.387f:columns==1?1.33f:1.21f;
            float drop=(levels-1)*pitch+.16f;
            foreach(float z in new[]{-3.18f,0f,3.18f})
            foreach(int sign in new[]{-1,1}){
                float x=sign*edge;
                m.Block(Barrel,new V(x,(.14f-drop)*.5f,z),new V(.056f,drop+.14f,.095f),.008f);
                for(int k=0;k<levels;k++){
                    float y=-pitch*k-.055f;
                    m.Block(Alloy,new V(x,y,z),new V(.074f,.085f,.135f),.009f);
                    m.Block(Ochre,new V(x,y,z+.07f),new V(.046f,.031f,.01f),.002f);
                }
            }
            m.Attach(anchor,"Rack guides");
        }
    }
}
