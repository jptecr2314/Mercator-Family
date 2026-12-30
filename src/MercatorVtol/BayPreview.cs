using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
namespace JP.MercatorVtol
{
    // A loaded module owns one real weapon, its own safety gate and its own lift.
    public sealed class LowerBattery : MonoBehaviour
    {
        public bool fore;
        public Transform frame,head,basePoint,slide;
        public Gun gun;
        public Turret turret;
        public Transform muzzle;
        Aircraft air;
        UnitPart roof;
        BayDoor[] gates;
        readonly List<Mesh> owned=new List<Mesh>();
        readonly List<Piece> parts=new List<Piece>();
        float motion,kick;
        bool holding,ready;
        int ammo;
        CapsuleCollider casing;
        public float Position=>motion;
        public bool Damaged=>!roof || roof.IsDetached() || roof.hitPoints<=30;
        public bool Clear=>ready && motion>=1 && !Damaged && air && !air.disabled &&
            air.gearState==LandingGear.GearState.LockedRetracted && air.radarAlt>30 &&
            gates.All(g=>g&&g.IsOpen()) &&
            V.Dot(-frame.right,transform.forward)>.08f && V.Dot(frame.up,transform.forward)<-.085f;
        internal string State=>!ready?"BAY OFFLINE":Damaged?"MOUNT DAMAGED":motion<1?"BAY STOWED":"BAY LIMIT";
        internal static HardpointSet[] Build(Transform body,Transform storage,Dictionary<string,WeaponMount> catalog,List<WeaponMount> mounts){
            var f=Create(catalog["turret_30mm_rotary"],true,body,storage);
            var r=Create(catalog["57mmSideMount"],false,body,storage);
            mounts.Add(f.weaponOptions[1]);mounts.Add(r.weaponOptions[1]);
            return new[]{f,r};
        }
        static HardpointSet Create(WeaponMount donor,bool front,Transform body,Transform storage){
            var m=Instantiate(donor);
            string mm=front?"30":"57";
            m.name=m.jsonKey=Gunship.Key+"_LOWER"+mm;
            m.ammo=front?9000:720;
            m.emptyMass=front?1550f:2550f;
            m.GearSafety=m.GroundSafety=true;
            m.mountName=mm+" mm retractable  ("+m.ammo+")";
            m.description="Ventral turret. Retract gear and climb above 55 m AGL. Fires to port below the wing.";
            m.prefab=Instantiate(donor.prefab,storage,false);
            m.prefab.name=m.name;
            var root=m.prefab.transform;
            var t=root.GetComponentInChildren<Turret>(true);
            var g=t.GetComponentInChildren<Gun>(true);
            var unit=g.gameObject.AddComponent<LowerBattery>();
            unit.fore=front;unit.frame=root;unit.turret=t;unit.head=t.transform;unit.gun=g;
            unit.muzzle=((Transform[])AccessTools.Field(typeof(Gun),"muzzles").GetValue(g)).Single();
            unit.slide=unit.muzzle.parent;
            m.info=g.info=Instantiate(g.info);
            m.mass=m.emptyMass+m.ammo*g.info.massPerRound;
            Gunship.Set(g,"startLoaded",true);
            Gunship.Set(g,"magazineCapacity",m.ammo/6);
            Gunship.Set(g,"magazines",5);
            // Keep the native muzzle and recoil hierarchy. Move the particle
            // emitters with the new exit, without shifting their children twice.
            float reach=front?2.45f:4.72f;
            float extra=reach-unit.muzzle.localPosition.z;
            foreach(Transform child in unit.slide)
                if(child==unit.muzzle || child.name=="sparks" || child.name=="muzzleSmoke")
                    child.localPosition+=V.forward*extra;
            var flash=g.transform.Find("muzzleFlash");
            if(flash)flash.localPosition+=V.forward*extra;
            g.info.name=m.jsonKey+"_Info";
            g.info.shortName=mm+" V";
            g.info.weaponName=mm+" mm ventral";
            foreach(var ws in (WeaponStation[])AccessTools.Field(typeof(Turret),"weaponStations").GetValue(t))ws.WeaponInfo=m.info;
            var holder=t.transform.parent;
            var bearing=new GameObject("Port bearing").transform;
            bearing.SetParent(root,false);bearing.localRotation=Q.Euler(0,-90,0);
            unit.basePoint=bearing;
            t.transform.SetParent(bearing,false);t.transform.localPosition=V.zero;t.transform.localRotation=Q.identity;
            if(holder!=root)holder.gameObject.SetActive(false);
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))r.enabled=false;
            g.transform.localPosition=front?new V(0,-1.046f,-.65f):new V(0,-.955f,-1.17f);
            g.transform.localRotation=Q.identity;
            bearing.localPosition=front?new V(0,1.4969f,.6885f):new V(0,1.705f,-.03655f);
            Gunship.Set(t,"minElevation",-64f);Gunship.Set(t,"maxElevation",-6f);
            Gunship.Set(t,"traverseRange",front?67f:65f);
            Gunship.Set(t,"traverseRate",front?54f:42f);Gunship.Set(t,"elevationRate",front?44f:34f);
            var cones=new FiringCone[2];
            for(int i=0;i<2;i++){
                var dir=new GameObject("Lower arc "+i).transform;dir.SetParent(bearing,false);
                dir.localRotation=Q.Euler(i==0?35:90,0,0);
                cones[i]=new FiringCone();Gunship.Set(cones[i],"transform",dir);
                Gunship.Set(cones[i],"coneAngle",i==0?69f:84f);
            }
            Gunship.Set(t,"firingCones",cones);
            Gunship.Set(t,"aimSafetyWeapon",g);
            Gunship.Set(m,"disabled",false);
            m.prefab.SetActive(true);
            return Station(body,front,m);
        }
        internal static HardpointSet[] Reuse(Transform body,Dictionary<string,WeaponMount> catalog)
            =>new[]{Station(body,true,catalog[Gunship.Key+"_LOWER30"]),Station(body,false,catalog[Gunship.Key+"_LOWER57"])};
        static HardpointSet Station(Transform body,bool front,WeaponMount m){
            var support=(front?body.Find("roof_F"):body).GetComponent<AeroPart>();
            var anchor=new GameObject(front?"Lower / Fwd":"Lower / Aft").transform;
            anchor.SetParent(support.transform,false);
            anchor.position=body.TransformPoint(new V(1.5625f,-2.493f,front?7.125f:-2.563f));
            anchor.rotation=body.rotation;
            var hp=new Hardpoint{transform=anchor,part=support,bayDoors=Array.Empty<BayDoor>(),HardpointIndex=0,
                BuiltInWeapons=Array.Empty<Weapon>(),BuiltInTurrets=Array.Empty<Turret>()};
            var set=new HardpointSet{name=anchor.name,precludingHardpointSets=new List<byte>()};
            set.weaponOptions.Add(null);set.weaponOptions.Add(m);set.hardpoints.Add(hp);
            return set;
        }
        struct Piece {
            internal Transform node;
            internal V origin,hinge,axis;
            internal Q rotation;
            internal float stroke;
            internal bool fixedHead,pitch,barrel;
            internal void Set(float lift,float turn,float az,float el,float recoil){
                V p=origin;Q r=rotation;
                if(!fixedHead && turn>0){
                    if(pitch){
                        if(barrel)p-=V.forward*recoil;
                        var tilt=Q.AngleAxis(turn*el,V.right);
                        p=hinge+tilt*(p-hinge);r=tilt*r;
                    }
                    var yaw=Q.AngleAxis(turn*az,V.up);
                    p=axis+yaw*(p-axis);r=yaw*r;
                }
                node.localPosition=p-V.up*(stroke*lift);
                node.localRotation=r;
            }
        }
        void Start(){
            if(!frame || !gun)return;
            roof=frame.GetComponentInParent<UnitPart>();
            air=turret.GetAttachedUnit() as Aircraft;
            if(!air && roof)air=roof.parentUnit as Aircraft;
            if(!air || !Gunship.Is(air.definition) || !roof)return;
            try{
                var names=fore?new[]{"weaponDoorHinge_FR","weaponDoorHinge_FRR"}:new[]{"weaponDoorHinge_RR","weaponDoorHinge_RRR"};
                gates=air.GetComponentsInChildren<BayDoor>(true).Concat(air.partLookup.Where(x=>x).SelectMany(x=>x.GetComponentsInChildren<BayDoor>(true)))
                    .Where(x=>x&&names.Contains(x.name)).Distinct().ToArray();
                if(gates.Length!=2)throw new InvalidOperationException("Door pair");
                AddModule(fore?"30":"57");
                casing=head.gameObject.AddComponent<CapsuleCollider>();
                casing.direction=1;casing.radius=fore?.50f:.63f;casing.height=1.36f;casing.center=V.down*.64f;casing.enabled=false;
                ammo=gun.GetAmmoTotal();ready=true;
            }catch(Exception ex){Debug.LogWarning("[AC-75] Lower mount locked: "+ex.Message);}
        }
        void AddModule(string key){
            bool fore=key=="30";
            var group=new GameObject("AC75 bay "+key).transform;
            group.SetParent(frame,false);
            owned.Add(BayHardware.Build(group,key));
            var nodes=LowerArt.Attach(group,fore);
            V center=basePoint.localPosition;
            V axle=center+gun.transform.localPosition;
            int count=fore?4:6;
            foreach(var t in nodes){
                if(t.name.Contains("___fixed___"))continue;
                string n=t.name;
                bool lift=n.Contains("_CylLift_");
                int step=count;
                for(int j=1;j<=count;j++)
                    if(n.Contains("_Stage_0"+j+"_")||n.Contains("_Seal_0"+j+"_"))step=j;
                parts.Add(new Piece{node=t,origin=t.localPosition,rotation=t.localRotation,
                    axis=center,hinge=axle,fixedHead=lift,pitch=n.Contains("PitchRotor")||n.IndexOf("barrel",StringComparison.OrdinalIgnoreCase)>=0||n.Contains("_Muzzle_"),
                    stroke=(fore?3.170f:3.439f)*step/count,barrel=n.IndexOf("barrel",StringComparison.OrdinalIgnoreCase)>=0||n.Contains("_Muzzle_")});
            }
        }
        void Release(){
            if(!holding)return;
            foreach(var gate in gates)if(gate)gate.OpenDoor(0);
            holding=false;
        }
        void LateUpdate(){
            if(!ready || Time.deltaTime<=0)return;
            if(!air||!roof||gates.Any(g=>!g)){Release();ready=false;return;}
            bool deploy=!air.disabled && !Damaged && air.gearState==LandingGear.GearState.LockedRetracted &&
                air.radarAlt>(motion>0?30:55);
            if(!deploy && motion==0){Release();return;}
            foreach(var gate in gates)gate.OpenDoor(.5f);
            holding=true;
            motion=gates.All(g=>g.IsOpen())?Mathf.MoveTowards(motion,deploy?1:0,Time.deltaTime/(deploy?3.5f:1.8f)):0;
            float lift=Mathf.SmoothStep(0,1,motion/.65f),turn=Mathf.SmoothStep(0,1,(motion-.65f)/.35f);
            casing.enabled=motion>=1 && !Damaged;
            var a=basePoint.localPosition;a.y=(fore?1.4969f:1.705f)-lift*(fore?3.170f:3.439f);basePoint.localPosition=a;
            V dir=frame.InverseTransformDirection(transform.forward);
            float az=-90+Mathf.DeltaAngle(-90,Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg);
            float el=-Mathf.Asin(Mathf.Clamp(dir.y,-1,1))*Mathf.Rad2Deg;
            int current=gun.GetAmmoTotal();
            if(current<ammo)kick=fore?.042f:.185f;
            ammo=current;
            float recoil=Mathf.Max(kick,slide?-slide.localPosition.z:0);
            foreach(var p in parts)p.Set(lift,turn,az,el,recoil);
            kick=Mathf.MoveTowards(kick,0,Time.deltaTime*(fore?.75f:1.2f));
            if(motion==0&&!deploy)Release();
        }
        void OnDisable(){Release();}
        void OnDestroy(){Release();foreach(var m in owned)if(m)Destroy(m);}
    }
}
