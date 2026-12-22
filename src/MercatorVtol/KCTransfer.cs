using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using JP.MercatorVtol.Receiver;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Registered Buddy/Ifrit adapters take precedence. Never ask their
    // aircraft-specific cheek cutter to operate on unrelated airframes.
    internal static class KCPort
    {
        internal static readonly Type External=KCBridge.Receiver;
        static readonly Type Port=External??typeof(Receiver.BuddyReceiver);
        static readonly MethodInfo FindPort=AccessTools.Method(Port,"Find");
        static readonly PropertyInfo Request=Port.GetProperty("Requested"), Tip=Port.GetProperty("Tip"), Axis=Port.GetProperty("ProbeAxis"),
            Extension=Port.GetProperty("Extension"),Ready=Port.GetProperty("Ready");
        static HashSet<Aircraft> Claims(){
            if(External!=null){
                var hose=External.Assembly.GetType("Vortex.Buddy.BuddyHose");
                if(hose!=null && AccessTools.Field(hose,"Busy")?.GetValue(null) is HashSet<Aircraft> shared)return shared;
            }
            return new HashSet<Aircraft>();
        }
        internal static readonly HashSet<Aircraft> Busy=Claims();
        internal static bool Existing(Aircraft a)=>a&&a.definition&&KC75.Family.Contains(a.definition.jsonKey);
        internal static bool Supports(Aircraft a)=>a&&a.definition&&(Existing(a)||FleetReceiver.Supports(a));
        internal static Component Fitted(Aircraft a)=>a&&a.cockpit?a.cockpit.GetComponent(Existing(a)?Port:typeof(FleetReceiver)):null;
        internal static Component Find(Aircraft a)=>Existing(a)?FindPort.Invoke(null,new object[]{a}) as Component:FleetReceiver.Find(a);
        internal static bool Requested(Component p)=>p&&(p is FleetReceiver f?f.Requested:(bool)Request.GetValue(p));
        internal static void Set(Component p,bool value){if(p is FleetReceiver f)f.Requested=value;else if(p)Request.SetValue(p,value);}
        internal static Component Open(Aircraft a){
            if(Busy.Contains(a))return null;
            var p=Find(a);
            if(!p || !Intact(p))return null;
            Set(p,true);
            Busy.Add(a);
            return p;
        }
        internal static void Close(Aircraft a,Component p){
            Set(p,false);
            Busy.Remove(a);
        }
        internal static Vector3 Position(Component p)=>p is FleetReceiver f?f.Tip:(Vector3)Tip.GetValue(p);
        internal static Vector3 Direction(Component p)=>p is FleetReceiver f?f.ProbeAxis:Axis==null?p.transform.forward:(Vector3)Axis.GetValue(p);
        internal static bool Extended(Component p)=>(p is FleetReceiver f?f.Extension:(float)Extension.GetValue(p))>=.999f;
        internal static bool Intact(Component p)=>p && (p is FleetReceiver f?f.Ready:(bool)Ready.GetValue(p));
    }

    public sealed class KCTransfer : MonoBehaviour
    {
        public Aircraft plane;
        public FuelTank[] cells;
        public KCHose[] arms;
        public float Travel {get;private set;}
        public float Delivered {get;private set;}
        float search,stay;
        internal bool Available=>Air(plane) && FamilyNet.AvailableFuel(plane)>52501 && Supply();
        internal bool Manual,Offering,Commanded,Paused;
        internal float suspendUntil;
        internal void ResetHoses(){
            stay=0;Commanded=false;suspendUntil=Time.time+4.25f;
            foreach(var h in arms)if(h)h.Drop();
        }
        static readonly AccessTools.FieldRef<FuelTank,UnitPart> Part=AccessTools.FieldRefAccess<FuelTank,UnitPart>("part");
        static readonly AccessTools.FieldRef<FuelTank,float> Leak=AccessTools.FieldRefAccess<FuelTank,float>("leakRate");
        internal static bool Air(Aircraft a)=>a && a.rb && !a.disabled && (a.LocalSim||FamilyNet.Online) && (!a.gearDeployed||a.definition.jsonKey=="AttackHelo1") &&
            a.radarAlt>60 && a.rb.linearVelocity.sqrMagnitude>3600 && !a.IsLanded();
        internal bool Eligible(Aircraft a)=>a!=plane && Air(a) && a.NetworkHQ && a.NetworkHQ==plane.NetworkHQ &&
            KCService.Receiver(a) && a.GetFuelLevel()<.99998f &&
            Vector3.Dot(a.transform.forward,transform.forward)>.945f && (a.rb.linearVelocity-plane.rb.linearVelocity).sqrMagnitude<225;
        static bool Valid(FuelTank tank)=>tank && Part(tank) && Part(tank).rb && !Part(tank).IsDetached() && Leak(tank)<=0;
        internal bool CellsReady=>Supply();
        FuelTank Supply(){
            FuelTank best=null;
            foreach(var cell in cells)if(Valid(cell) && cell.fuelMass>1 && (!best||cell.fuelMass>best.fuelMass))best=cell;
            return best;
        }
        internal void Display(float travel,float total,uint flags){
            Travel=travel;Delivered=total;Manual=(flags&1)!=0;Paused=(flags&2)!=0;
            Commanded=(flags&4)!=0;Offering=(flags&8)!=0;
        }
        internal void Debit(float amount){
            var source=Supply();
            if(source)source.UseFuel(Mathf.Max(0,Mathf.Min(amount,source.fuelMass,plane.GetFuelQuantity()-52500)));
        }
        internal static float Credit(Aircraft to,float demand){
            // Distribute by free capacity. A sequential fill could leave one
            // Vortex wing full while its opposite number was still near empty.
            if(!(demand>0))return 0;
            var tanks=to.GetFuelTanks();
            float room=0,sent=0;
            foreach(var t in tanks)if(Valid(t))room+=Mathf.Max(0,t.FuelCapacity-t.fuelMass);
            foreach(var t in tanks){
                if(!Valid(t) || t.FuelCapacity<=0)continue;
                float old=t.fuelMass;
                float space=t.FuelCapacity-old;
                if(space<=0||room<=0)continue;
                float amount=Mathf.Min(space,(demand-sent)*Mathf.Min(1,space/room));
                room-=space;
                if(amount>0 && t.Refuel(Mathf.Clamp01((old+amount)/t.FuelCapacity)))sent+=t.fuelMass-old;
                if(sent>=demand)break;
            }
            if(sent>0&&to.LocalSim&&GameManager.IsLocalAircraft(to))FuelDisplay.Changed(to);
            return sent;
        }
        internal float Pump(Aircraft to,float demand){
            var source=Supply();
            if(!FamilyNet.Authority || !source || !Eligible(to))return 0;
            float remain=Mathf.Min(source.fuelMass,FamilyNet.AvailableFuel(plane)-52500f);
            float sent=Credit(to,Mathf.Min(Mathf.Min(remain,demand),FamilyNet.Room(to)));
            if(sent>0){
                source.UseFuel(sent);Delivered+=sent;
                FamilyNet.Account(plane,-sent);FamilyNet.Account(to,sent);
            }
            return sent;
        }
        void FindTraffic(){
            foreach(var a in UnitRegistry.allAircraft){
                if(!a || a==plane || !KCService.Receiver(a))continue;
                var position=a.transform.position+FamilyNet.Lag(plane,a);
                var offset=transform.InverseTransformPoint(position);
                if(!KCService.CanApproach(this,a) || offset.z> -15 || offset.z< -145 || Mathf.Abs(offset.x)>60 || Mathf.Abs(offset.y)>32 || !Eligible(a))continue;
                stay=Time.time+2;
                if(Travel<1 || KCPort.Busy.Contains(a))continue;
                KCHose best=null;
                var point=position+a.transform.TransformDirection(FleetReceiver.Estimate(a));
                float min=float.PositiveInfinity;
                foreach(var arm in arms){
                    if(!arm || !arm.Live || arm.target || arm.retry>Time.time || !KCService.CanUse(this,arm,a))continue;
                    var gap=arm.head.position-point;
                    float score=gap.sqrMagnitude;
                    // Keep the normal capture volume. A probe on a stable
                    // approach can also start opening farther aft of a basket.
                    if(score>=18f*18f){
                        if(arm.Boom)continue;
                        float aft=Vector3.Dot(gap,arm.head.forward);
                        float lateral=(gap-arm.head.forward*aft).sqrMagnitude;
                        if(aft<=0 || aft>60 || lateral>8*8)continue;
                        score+=lateral*16;
                    }
                    if(score<min){best=arm;min=score;}
                }
                if(best)best.Offer(a);
            }
        }
        void FixedUpdate(){
            if(!plane || !FamilyNet.Flying)return;
            if(!FamilyNet.Authority){
                if(Time.time-FamilyNet.Track(plane).serviceAt>1.2f && Travel>0){
                    Travel=0;foreach(var arm in arms)if(arm)arm.Stow();
                }
                return;
            }
            bool available=Available && !Paused && Time.time>=suspendUntil;
            // Travel is actuator position, not a reason to renew deployment.
            // A real approach, assignment or manual command keeps it extended.
            if(available && !Manual && KCService.AutoTrail(this))stay=Mathf.Max(stay,Time.time+.6f);
            if(available && Time.time>=search){search=Time.time+.25f;FindTraffic();}
            bool deploy=available && (Manual?Commanded:Time.time<stay);
            if(!deploy && Travel==0)return;
            Travel=Mathf.MoveTowards(Travel,deploy?1:0,Time.fixedDeltaTime/(deploy?6:4));
            foreach(var arm in arms)if(arm)arm.Step(this,Travel);
        }
        void OnDisable(){
            if(arms!=null)foreach(var arm in arms)if(arm){arm.Stow();}
            stay=Travel=0;Manual=Offering=Commanded=Paused=false;suspendUntil=0;
        }
    }
}
