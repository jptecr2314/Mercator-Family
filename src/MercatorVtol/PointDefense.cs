using NuclearOption.SavedMission;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using JpT.NuclearOption.Mercator.Assets;
using Object=UnityEngine.Object;
using static JP.MercatorVtol.Gunship;

namespace JP.MercatorVtol
{
    // Sky Sentry geometry by Jp.T. Only the three moving assemblies and bearing
    // are shared with Courier. The pedestal and installation belong to Mercator.
    internal static partial class PointDefense
    {
        internal const string Key="JP_C75_SKY20";
        internal const string HeavyKey="JP_C75_SKY35";
        // Same overlap at the horizon as the JFD-28 and BG-280. Hull checks still apply.
        const float HorizonOverlap=6f;
        const int Rounds=1500,HeavyRounds=480;
        static WeaponMount heavyMount;
        static WeaponMount mount;

        static void Model(BinaryReader r,Transform pivot,string name)
        {
            var obj=new GameObject(name){layer=pivot.gameObject.layer};
            obj.transform.SetParent(pivot,false);
            int n=r.ReadInt32(),groups=r.ReadInt32();
            var xyz=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];
            Vector3 V()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            for(int i=0;i<n;i++){
                xyz[i]=V();normals[i]=V();uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
            }
            var mesh=new Mesh{name=name,vertices=xyz,normals=normals,uv=uv,subMeshCount=groups};
            var mats=new Material[groups];
            bool shell=name=="Sky Sentry";
            var glass=new List<int>();
            for(int i=0;i<groups;i++){
                var group=r.ReadInt32();
                mats[i]=SkyFinish.Paint();
                var indices=new int[r.ReadInt32()];
                for(int j=0;j<indices.Length;j++)indices[j]=r.ReadUInt16();
                foreach(int k in indices)uv[k]=SkyFinish.Texel(name,group,xyz[k],normals[k]);
                if(shell && group==0){
                    var plate=new List<int>();
                    for(int k=0;k<indices.Length;k+=3){
                        var dst=xyz[indices[k]].y>.27f?glass:plate;
                        dst.Add(indices[k]);dst.Add(indices[k+1]);dst.Add(indices[k+2]);
                    }
                    mesh.SetTriangles(plate,i,false);
                }else mesh.SetTriangles(indices,i,false);
            }
            if(shell){
                mesh.subMeshCount=groups+1;
                mesh.SetTriangles(glass,groups,false);
                Array.Resize(ref mats,groups+1);mats[groups]=SkyFinish.Paint();
                SkySkin.Template=mesh;
                obj.AddComponent<SkySkin>();
                SkyTrim.Detail(obj.transform);
            }
            mesh.uv=uv;mesh.RecalculateBounds();mesh.RecalculateTangents();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterials=mats;
        }

        static WeaponMount Build(Transform storage,bool heavy)
        {
            string key=heavy?HeavyKey:Key;
            int rounds=heavy?HeavyRounds:Rounds;
            string title=heavy?"Sky Sentry 35 mm":"Sky Sentry 20 mm";
            var donor=Encyclopedia.WeaponLookup["turret_20mm_rotary"];
            var native=Battery.Native(heavy?"Gun35mm_Autocannon":"Gun20mm_CIWS");
            var m=Object.Instantiate(donor);
            m.jsonKey=m.name=key;
            Set(m,"disabled",false);Set(m,"colorable",false);
            m.prefab=Object.Instantiate(donor.prefab,storage,false);
            m.prefab.name=key;
            var frame=m.prefab.transform;
            frame.localPosition=Vector3.zero;
            var turret=frame.GetComponentInChildren<Turret>(true);
            var gun=frame.GetComponentInChildren<Gun>(true);
            foreach(var renderer in frame.GetComponentsInChildren<MeshRenderer>(true))renderer.enabled=false;
            var yaw=turret.transform;var pitch=gun.transform;
            var rotor=pitch.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="barrel");
            var muzzle=pitch.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="muzzle");
            rotor.SetParent(pitch,false);muzzle.SetParent(pitch,false);
            Set(gun,"muzzles",new[]{muzzle});
            yaw.localPosition=Vector3.up*.439501f; pitch.localPosition=Vector3.forward*.340234f;
            muzzle.localPosition=Vector3.forward*(heavy?HeavyMuzzle:1.46f);rotor.localPosition=Vector3.zero;
            frame.localRotation=yaw.localRotation=pitch.localRotation=rotor.localRotation=Quaternion.identity;
            using(var r=new BinaryReader(typeof(PointDefense).Assembly.GetManifestResourceStream("Sky20.bin"))){
                Model(r,frame,"Bearing");Model(r,yaw,"Sky Sentry");Model(r,pitch,"Mantlet");
                if(!heavy)Model(r,rotor,"Rotor");
            }
            var collar=new AcMesh();
            collar.Tube(AcMesh.Skin,-.10f,.55f,-.04f,.52f,axis:Vector3.up);
            collar.Tube(AcMesh.Alloy,-.04f,.52f,.015f,.487f,axis:Vector3.up);
            collar.Attach(frame,"Shoulder socket").gameObject.AddComponent<SkyCollar>();
            var info=gun.info=m.info=Object.Instantiate(native.info);
            info.name=key+"_Info";info.weaponName=title;info.shortName=heavy?"CIWS 35":"CIWS";
            info.useWeaponDoors=false;
            info.effectiveness.antiSurface=0f;
            info.description=heavy
                ?"Two single-barrel 35 mm autocannons with 480 rounds each. Incoming missiles take priority over aircraft."
                :"Twin automatic 20 mm mounts. Incoming missiles have priority over hostile aircraft.";
            Battery.Copy(native,gun,"proximityTimer","fireRate","bulletSpread","bulletSelfDestruct","tracerColor","tracerRatio","tracerSize",
                "impactEffectGround","impactEffectArmor","impactEffectConcrete","impactEffectWater","selfDestructEffect",
                "fireSounds","fireStart","fireSustained","fireEnd","pitch","pitchVariation","modifyPitch","startPitchMultiplier","pitchClimbRate","volume");
            Set(gun,"guidedProjectile",null);Set(gun,"startLoaded",true);
            Set(gun,"magazineCapacity",rounds);Set(gun,"magazines",0);Set(gun,"ammo",rounds);
            if(heavy)Fit35(gun,native,pitch,rotor,muzzle);
            else {Set(gun,"spinTransform",rotor);Set(gun,"spinRate",4500f);}
            var axis=AccessTools.Field(typeof(Turret),"alignmentType");
            axis.SetValue(turret,Enum.ToObject(axis.FieldType,0)); // local Y traverse
            Set(turret,"elevationTransform",pitch);
            Set(turret,"firesWithoutAiming",false);
            var mode=AccessTools.Field(typeof(Turret),"targetAcquisitionMode");
            mode.SetValue(turret,Enum.ToObject(mode.FieldType,3));
            // Use the game's own aim solver without the donor turret's sweeping burst.
            var solver=(AimSolver)AccessTools.Field(typeof(Turret),"aimSolver").GetValue(turret);
            Set(solver,"rakeAmount",0f);
            Set(solver,"simulationInterval",.12f);
            Set(turret,"targetAssessmentInterval",.15f);Set(turret,"onlyDefensive",false);
            Set(turret,"traverseRate",105f);Set(turret,"traverseRange",360f);
            Set(turret,"elevationRate",85f);Set(turret,"minElevation",-HorizonOverlap);Set(turret,"maxElevation",87f);
            var arc=new GameObject("Outboard sector").transform;
            arc.SetParent(frame,false);arc.localRotation=Quaternion.LookRotation(Vector3.up,Vector3.forward);
            var cone=new FiringCone();
            Set(cone,"transform",arc);Set(cone,"coneAngle",90f+HorizonOverlap);
            Set(turret,"firingCones",new[]{cone});Set(turret,"aimSafetyWeapon",gun);
            foreach(var station in (WeaponStation[])AccessTools.Field(typeof(Turret),"weaponStations").GetValue(turret))
                station.WeaponInfo=info;
            m.mountName="2x "+title;m.description=info.description;
            m.ammo=rounds;m.emptyMass=460f;m.mass=m.emptyMass+rounds*info.massPerRound;
            m.GearSafety=m.GroundSafety=true;
            m.prefab.SetActive(true);
            return m;
        }

        static float Surface(Vector3[] v,int[] tri,float y,float z,float sign,float limit=float.PositiveInfinity)
        {
            float best=float.NegativeInfinity;
            for(int i=0;i<tri.Length;i+=3){
                var a=v[tri[i]];var b=v[tri[i+1]];var c=v[tri[i+2]];
                if((y<a.y&&y<b.y&&y<c.y)||(y>a.y&&y>b.y&&y>c.y)||
                   (z<a.z&&z<b.z&&z<c.z)||(z>a.z&&z>b.z&&z>c.z))continue;
                b-=a;c-=a;
                float det=b.y*c.z-b.z*c.y;
                if(Mathf.Abs(det)<1e-8f)continue;
                float u=((y-a.y)*c.z-(z-a.z)*c.y)/det;
                float w=((z-a.z)*b.y-(y-a.y)*b.z)/det;
                if(u<-.00001f||w<-.00001f||u+w>1.00001f)continue;
                float t=sign*(a.x+u*b.x+w*c.x);
                if(Mathf.Abs(t)<limit)best=Mathf.Max(best,t);
            }
            return best;
        }

        // Intersect the outside skin and allow for raised vertices around the rim.
        // Fit in aircraft coordinates so mirrored parts use identical stations.
        static Hardpoint Socket(Aircraft plane,int side,int zone)
        {
            bool lateral=zone==1,forward=side<0;
            string suffix=lateral?(forward?"L":"R"):(forward?"F":"A");
            string name=lateral?"cheek_"+suffix:zone==0?(forward?"roof_F":"tail"):(forward?"floor_FF":"floor");
            var part=plane.GetComponentsInChildren<UnitPart>(true).Single(p=>p.name==name);
            var root=plane.transform;
            // Dorsal pair clears the radar. Ventral bearings sit on fixed
            // crossmembers between the wheel well, doors and rear ramp.
            float cy=lateral?-2.27f:0f;
            float cz=lateral?10.35f:zone==0?(forward?12.55f:-13.2f):(forward?13.08f:-8.13f);
            float normal=lateral?side:zone==0?1:-1;
            var mesh=NativeMeshCopy.Read(part.GetComponent<MeshFilter>().sharedMesh);
            var v=mesh.vertices;var tri=mesh.triangles;var skinUV=mesh.uv;Object.Destroy(mesh);
            for(int i=0;i<v.Length;i++){
                var point=root.InverseTransformPoint(part.transform.TransformPoint(v[i]));
                v[i]=lateral?point:new Vector3(point.y,point.x,point.z);
            }
            if(zone==0 && forward)SkySkin.Map(v,tri,skinUV);
            // Sample the complete footprint, not just one face or its centre.
            // In this frame X is outward depth and YZ spans the skin.
            float centre=Surface(v,tri,cy,cz,normal);
            if(!(centre>2f&&centre<(lateral?7f:4f)))throw new InvalidDataException("CIWS surface "+name);
            var basePoint=lateral?new Vector3(side*centre,cy,cz):new Vector3(0,normal*centre,cz);
            const float radius=.48f;
            const int samples=32;
            var gradient=Vector2.zero;
            for(int i=0;i<samples;i++){
                float a=AcMesh.Tau*i/samples;
                var offset=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                float height=Surface(v,tri,cy+offset.x,cz+offset.y,normal);
                if(!float.IsInfinity(height))gradient+=offset*(height-centre);
            }
            gradient*=2f/(samples*radius*radius);
            var up=(lateral?new Vector3(normal,-gradient.x,-gradient.y):
                new Vector3(-gradient.x,normal,-gradient.y)).normalized;
            var rest=lateral||forward?Vector3.forward:Vector3.back;
            var basis=Quaternion.LookRotation(Vector3.ProjectOnPlane(rest,up),up);
            var inverse=Quaternion.Inverse(basis);
            for(int i=0;i<v.Length;i++){
                var point=inverse*((lateral?v[i]:new Vector3(v[i].y,v[i].x,v[i].z))-basePoint);
                v[i]=new Vector3(point.y,point.x,point.z);
            }
            // Determine the fairing edge in the actual bearing plane. The
            // upper race stays circular while the lower lip follows the skin.
            const int steps=48;
            var lip=new float[steps];
            float depth=.077f;
            foreach(float r in new[]{.32f,.49f,.55f,.76f,.93f,1.07f}){
                for(int i=0;i<steps;i++){
                    float a=AcMesh.Tau*i/steps;
                    float h=Surface(v,tri,r*Mathf.Cos(a),-r*Mathf.Sin(a),1f,.7f);
                    if(r==.55f)lip[i]=float.IsInfinity(h)?-.22f:h;
                    depth=Mathf.Max(depth,h+(r<=.55f?.053f:-.04f));
                }
            }
            if(depth>.30f)throw new InvalidDataException("CIWS clearance "+name+" "+depth);
            // The ventral fairing stays outside the stock floor. Its lip is the
            // datum for the nested guide and the translating weapon bearing.
            if(zone==2)depth=Mathf.Max(depth,VentralCradle.Housing);
            var anchor=new GameObject("Sky20 "+zone+suffix).transform;
            anchor.SetParent(part.transform,false);
            anchor.position=root.TransformPoint(basePoint+(depth+(zone==2?VentralCradle.Projection:0f))*up);
            anchor.rotation=root.rotation*basis;
            var flange=new AcMesh();
            flange.Surface(AcMesh.Skin,steps,3,(u,row)=>{
                int k=Mathf.RoundToInt(u*steps)%steps;
                float y=lip[k]-depth;
                float r=row==0?.55f:row==1?.55f:row==2?.532f:.516f;
                float height=row==0?y-.025f:row==1?y+.004f:row==2?-.049f:-.033f;
                return new Vector3(r*Mathf.Cos(u*AcMesh.Tau),height,-r*Mathf.Sin(u*AcMesh.Tau));
            },(u,row)=>new Vector2(3.4f*u,row*.052f));
            if(zone==2){
                // Fixed guide bore 510 mm radius. Leave room for the 503 mm sleeve.
                flange.Tube(AcMesh.Cast,-.033f,.516f,-.009f,.519f,steps,axis:Vector3.up);
                flange.Tube(AcMesh.Alloy,-.009f,.519f,0f,.515f,steps,axis:Vector3.up);
                flange.Tube(AcMesh.Alloy,0f,.515f,0f,.510f,steps,axis:Vector3.up);
                flange.Tube(AcMesh.Cast,0f,.510f,-.118f,.510f,steps,axis:Vector3.up);
            }else{
                flange.Tube(AcMesh.Cast,-.036f,.517f,-.021f,.515f,steps,axis:Vector3.up);
                flange.Tube(AcMesh.Alloy,-.021f,.515f,.009f,.488f,steps,axis:Vector3.up);
            }
            var temp=flange.Attach(anchor,"Sky seat template");
            var seat=anchor.gameObject.AddComponent<SkySeat>();
            seat.donor=SkySkin.Source(plane);
            seat.ring=temp.GetComponent<MeshFilter>().sharedMesh;
            SkyFinish.Flange(seat.ring);
            seat.coats=Enumerable.Repeat(SkyFinish.Paint(),seat.ring.subMeshCount).ToArray();
            Object.DestroyImmediate(temp.gameObject);
            if(zone==2){
                var guide=new AcMesh();
                void Wall(float a,float ra,float b,float rb)=>
                    guide.Tube(AcMesh.Alloy,a,ra,b,rb,steps,axis:Vector3.up);
                Wall(-.114f,.503f,-.012f,.503f);
                Wall(-.012f,.503f,-.008f,.501f);
                Wall(-.008f,.501f,-.004f,.503f);
                Wall(-.004f,.503f,0f,.501f);
                Wall(0f,.501f,0f,.496f);
                Wall(0f,.496f,-.114f,.496f);
                var sleeve=guide.Attach(anchor,"Guide template");
                seat.sleeve=sleeve.GetComponent<MeshFilter>().sharedMesh;
                SkyFinish.Flange(seat.sleeve);
                Object.DestroyImmediate(sleeve.gameObject);
                var cradle=anchor.gameObject.AddComponent<VentralCradle>();
                cradle.plane=plane;
                cradle.deployed=anchor.localPosition;
            }
            var hp=new Hardpoint{part=part,transform=anchor,HardpointIndex=-1,bayDoors=Array.Empty<BayDoor>(),
                BuiltInWeapons=Array.Empty<Weapon>(),BuiltInTurrets=Array.Empty<Turret>()};
            var pylons=AccessTools.Field(typeof(Hardpoint),"pylonOptions");
            pylons.SetValue(hp,Array.CreateInstance(pylons.FieldType.GetElementType(),0));
            return hp;
        }

        internal static Loadout.Mount Dispatch(HardpointSet set)=>
            mount&&set.weaponOptions!=null&&set.weaponOptions.Contains(mount)?new Loadout.Mount(mount):Loadout.Mount.Empty;

        internal static void Register(Encyclopedia book)
        {
            if(Encyclopedia.WeaponLookup.ContainsKey(Key))return;
            var holder=new GameObject("Mercator defensive stores");holder.SetActive(false);
            Object.DontDestroyOnLoad(holder);
            var m=Build(holder.transform,false);
            var h=Build(holder.transform,true);
            var installs=new List<Action>();
            foreach(var d in new[]{Gunship.Definition,Bomber.Definition,KC75.Definition,KC75.TurboDefinition,Gunship.JetDefinition}){
                if(!d)continue;
                var plane=d.unitPrefab.GetComponent<Aircraft>();
                var p=d.aircraftParameters;
                var sets=plane.weaponManager.hardpointSets.ToList();
                int start=sets.Count;
                foreach(string label in new[]{"CIWS Dorsal","CIWS Side","CIWS Ventral"}){
                    var pair=new HardpointSet{name=label,precludingHardpointSets=new List<byte>(),
                        dimensions=new Vector3(1.5f,1.2f,2.8f),massLimit=2500f,weaponOptions=new List<WeaponMount>{null,m,h}};
                    int zone=sets.Count-start;
                    // Only the B-75 has a tail intake. The forward mount keeps its
                    // existing loadout index and supports both Sky Sentry types.
                    pair.hardpoints.Add(Socket(plane,-1,zone));
                    if(zone!=0 || d!=Bomber.Definition)pair.hardpoints.Add(Socket(plane,1,zone));
                    sets.Add(pair);
                }
                installs.Add(()=>{
                    var fans=plane.GetComponentsInChildren<Propfan>(true);
                    if(fans.Length!=0)plane.gameObject.AddComponent<PropellerGuard>().discs=fans;
                    plane.weaponManager.hardpointSets=sets.ToArray();
                    void Arm(Loadout load){
                        if(load==null||load.mounts.Count!=start)return;
                        for(int i=start;i<sets.Count;i++)load.mounts.Add(new Loadout.Mount(m));
                        load.DebugCopyRuntimeToInspector();
                    }
                    Arm(p.DefaultPlayerLoadout);
                    foreach(var preset in p.StandardLoadouts)Arm(preset.loadout);
                });
            }
            ((INetworkDefinition)m).LookupIndex=book.IndexLookup.Count;
            book.IndexLookup.Add(m);book.weaponMounts.Add(m);Encyclopedia.WeaponLookup.Add(Key,m);
            ((INetworkDefinition)h).LookupIndex=book.IndexLookup.Count;
            book.IndexLookup.Add(h);book.weaponMounts.Add(h);Encyclopedia.WeaponLookup.Add(HeavyKey,h);
            mount=m;heavyMount=h;
            foreach(var install in installs)install();
        }
    }

    // Geometry is shared by aircraft clones. An empty slot renders no collar.
    public sealed class SkySeat:MonoBehaviour
    {
        public Mesh ring,sleeve;
        public MeshRenderer donor;
        public Material[] coats;
    }
    public sealed class SkyCollar:MonoBehaviour
    {
        Transform sleeve;
        internal void Position(float travel){
            // Both meshes belong to the equipped store. Cancel the weapon's
            // translation on the fixed ring and take half the stroke on the guide.
            transform.localPosition=Vector3.up*(travel-VentralCradle.Projection);
            sleeve.localPosition=Vector3.up*(.098f-travel*.5f);
        }
        void OnEnable(){
            var seat=GetComponentInParent<SkySeat>(true);
            if(!seat||!seat.ring)return;
            GetComponent<MeshFilter>().sharedMesh=seat.ring;
            GetComponent<MeshRenderer>().sharedMaterials=seat.coats;
            if(!seat.sleeve)return;
            if(!sleeve){
                sleeve=new GameObject("Telescopic guide"){layer=gameObject.layer}.transform;
                sleeve.SetParent(transform,false);
                sleeve.gameObject.AddComponent<MeshFilter>().sharedMesh=seat.sleeve;
                sleeve.gameObject.AddComponent<MeshRenderer>().sharedMaterial=seat.coats[0];
            }
            Position(seat.GetComponent<VentralCradle>().Travel);
        }
    }

    // Keep the lower pair close to the skin while taxiing or rotating.
    public sealed class VentralCradle:MonoBehaviour
    {
        public Aircraft plane;
        // Bearing remains 26 mm outside the skin at full compression.
        public const float Stroke=.20f;
        internal const float Housing=.135f,Projection=.026f+Stroke-Housing;
        public Vector3 deployed;
        SkyCollar collar;
        internal float Travel=>recess;
        float recess;
        Turret turret;
        bool stowed;
        bool Park=>plane.gearState!=LandingGear.GearState.LockedRetracted || plane.radarAlt<(stowed?45:25);
        internal bool Clear=>plane&&!Park&&!stowed&&recess<=.001f;
        void LateUpdate()
        {
            if(!plane||!plane.rb||Time.deltaTime<=0)return;
            if(!turret||!collar){
                if(transform.childCount==0)return;
                turret=GetComponentInChildren<Turret>();
                collar=GetComponentInChildren<SkyCollar>();
                if(!turret||!collar)return;
                stowed=false;
            }
            bool low=Park;
            recess=Mathf.MoveTowards(recess,low?Stroke:0,Time.deltaTime*.25f);
            bool lockGun=low||recess>.001f;
            if(stowed!=lockGun){stowed=lockGun;turret.SetStowed(stowed);}
            transform.localPosition=deployed-transform.localRotation*Vector3.up*recess;
            collar.Position(recess);
        }
    }
}
