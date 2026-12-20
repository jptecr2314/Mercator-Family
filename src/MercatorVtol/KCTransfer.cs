using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Use the installed Buddy receiver when available. The private copy only
    // builds the starboard probe on a compatible Vortex approaching a KC-75.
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
        internal static Component Fitted(Aircraft a)=>a&&a.cockpit?a.cockpit.GetComponent(Port):null;
        internal static Component Find(Aircraft a)=>FindPort.Invoke(null,new object[]{a}) as Component;
        internal static bool Requested(Component p)=>p&&(bool)Request.GetValue(p);
        internal static void Set(Component p,bool value){if(p)Request.SetValue(p,value);}
        internal static Component Open(Aircraft a){
            if(Busy.Contains(a))return null;
            var p=FindPort.Invoke(null,new object[]{a}) as Component;
            if(!p || !Intact(p))return null;
            Request.SetValue(p,true);
            Busy.Add(a);
            return p;
        }
        internal static void Close(Aircraft a,Component p){
            if(p)Request.SetValue(p,false);
            Busy.Remove(a);
        }
        internal static Vector3 Position(Component p)=>(Vector3)Tip.GetValue(p);
        internal static Vector3 Direction(Component p)=>Axis==null?p.transform.forward:(Vector3)Axis.GetValue(p);
        internal static bool Extended(Component p)=>(float)Extension.GetValue(p)>=.999f;
        internal static bool Intact(Component p)=>p && (bool)Ready.GetValue(p);
    }

    public sealed class KCTransfer : MonoBehaviour
    {
        public Aircraft plane;
        public FuelTank[] cells;
        public KCHose[] arms;
        public float Travel {get;private set;}
        public float Delivered {get;private set;}
        float search,stay;
        internal bool Available=>Air(plane) && plane.GetFuelQuantity()>52501 && Supply();
        internal bool Manual,Offering,Commanded,Paused;
        internal float suspendUntil;
        internal void ResetHoses(){
            stay=0;Commanded=false;suspendUntil=Time.time+4.25f;
            foreach(var h in arms)if(h)h.Drop();
        }
        static readonly AccessTools.FieldRef<FuelTank,UnitPart> Part=AccessTools.FieldRefAccess<FuelTank,UnitPart>("part");
        static readonly AccessTools.FieldRef<FuelTank,float> Leak=AccessTools.FieldRefAccess<FuelTank,float>("leakRate");
        internal static bool Air(Aircraft a)=>a && a.rb && !a.disabled && a.LocalSim && !a.gearDeployed &&
            a.radarAlt>60 && a.rb.linearVelocity.sqrMagnitude>3600 && !a.IsLanded();
        internal bool Eligible(Aircraft a)=>a!=plane && Air(a) && a.NetworkHQ && a.NetworkHQ==plane.NetworkHQ &&
            a.definition && KC75.Family.Contains(a.definition.jsonKey) && a.GetFuelLevel()<.99998f &&
            Vector3.Dot(a.transform.forward,transform.forward)>.945f && (a.rb.linearVelocity-plane.rb.linearVelocity).sqrMagnitude<225;
        static bool Valid(FuelTank tank)=>tank && Part(tank) && Part(tank).rb && !Part(tank).IsDetached() && Leak(tank)<=0;
        FuelTank Supply(){
            FuelTank best=null;
            foreach(var cell in cells)if(Valid(cell) && cell.fuelMass>1 && (!best||cell.fuelMass>best.fuelMass))best=cell;
            return best;
        }
        internal float Pump(Aircraft to,float demand){
            var source=Supply();
            if(!source || !Eligible(to))return 0;
            float remain=Mathf.Min(source.fuelMass,plane.GetFuelQuantity()-52500f);
            float sent=0;
            foreach(var t in to.GetFuelTanks()){
                if(!Valid(t) || t.FuelCapacity<=0)continue;
                float old=t.fuelMass;
                float amount=Mathf.Min(Mathf.Min(demand,remain)-sent,t.FuelCapacity-old);
                if(amount>.001f && t.Refuel(Mathf.Clamp01((old+amount)/t.FuelCapacity)))sent+=t.fuelMass-old;
                if(sent>=demand-.001f)break;
            }
            if(sent>0){source.UseFuel(sent);Delivered+=sent;}
            return sent;
        }
        void FindTraffic(){
            foreach(var a in UnitRegistry.allAircraft){
                if(!a || a==plane || !a.definition || !KC75.Family.Contains(a.definition.jsonKey))continue;
                var offset=transform.InverseTransformPoint(a.transform.position);
                if(!KCService.CanApproach(this,a) || offset.z> -15 || offset.z< -145 || Mathf.Abs(offset.x)>60 || Mathf.Abs(offset.y)>32 || !Eligible(a))continue;
                stay=Time.time+2;
                if(Travel<1 || KCPort.Busy.Contains(a))continue;
                KCHose best=null;
                float min=18f*18f;
                foreach(var arm in arms){
                    if(!arm || !arm.Live || arm.target || arm.retry>Time.time || !KCService.CanUse(this,arm,a))continue;
                    var gap=arm.head.position-(a.transform.position+a.transform.forward*7+a.transform.right*1.5f);
                    float score=gap.sqrMagnitude;
                    if(score<min){best=arm;min=score;}
                }
                if(best)best.Offer(a);
            }
        }
        void FixedUpdate(){
            if(!plane || GameManager.gameState!=GameState.SinglePlayer)return;
            bool available=Available && !Paused && Time.time>=suspendUntil;
            if(available && KCService.Deploy(this))stay=Time.time+.6f;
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
