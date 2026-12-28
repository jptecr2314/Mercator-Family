using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using NuclearOption.Networking;
using NuclearOption.SavedMission;
using UnityEngine;

namespace JP.MercatorVtol
{
    internal static partial class KCService
    {
        enum Phase { None, Hangar, Departure, Transit, Orbit, Serving, Defending, Regroup, Recall, Reserve, Damage, Landing, Waiting }
        sealed class Plan {
            internal Aircraft requester;
            internal bool remote;
            internal FactionHQ hq;
            internal AircraftDefinition model;
            internal Aircraft tanker,escort;
            internal Loadout ticket;
            internal Vector3 center;
            internal float radius,speed,deadline,recover,returnAt;
            internal int turn;
            internal Phase state;
            internal bool returning,airborne;
            internal Turbofan[] engines;
            internal UnitPart[] structure;
            internal float[] strength;
            internal void Set(Vector3 point,float rad,float velocity,int sign){
                center=point;radius=rad;speed=velocity;turn=sign;
            }
            internal void Stop(Phase why){
                if(returning)return;
                if(tanker)Debug.Log($"[Mercator] {model.code} {hq.name} orbit {state} -> {why}, AGL {tanker.radarAlt:F0} m, fuel {tanker.GetFuelQuantity():F0} kg, pilot {Seat(tanker)?.currentState}");
                returning=true;state=why;
                if(tanker && tanker.TryGetComponent<KCTransfer>(out var u)){
                    Donor(u)?.End();u.ResetHoses();
                }
            }
            internal void Bind(Aircraft a){
                tanker=a;ticket=null;if(!returning)state=Phase.Departure;
                engines=a.partLookup.Where(x=>x).SelectMany(x=>x.GetComponentsInChildren<Turbofan>(true)).Distinct().ToArray();
                structure=a.partLookup.Where(p=>p && p.hitPoints>0 &&
                    (p==a.cockpit||p.name.StartsWith("wing",StringComparison.OrdinalIgnoreCase)||
                    p.name.StartsWith("floor",StringComparison.OrdinalIgnoreCase)||p.name.StartsWith("fuselage",StringComparison.OrdinalIgnoreCase))).ToArray();
                strength=structure.Select(p=>p.hitPoints).ToArray();
            }
            bool Hurt(){
                for(int i=0;i<structure.Length;i++){
                    var part=structure[i];
                    if(!part||part.IsDetached()||part.hitPoints<strength[i]*.65f)return true;
                }
                foreach(var e in engines)if(!e||Health(e)<.7f)return true;
                return false;
            }
            internal bool Step(){
                var a=tanker;
                if(state==Phase.Waiting)return hq && model && dispatch.Value && (!remote || (requester && requester.NetworkHQ==hq && FamilyNet.RemotePilot(requester)));
                if(ticket!=null)return Time.time<deadline && hq;
                if(!a||a.disabled||Human(a)||a.NetworkHQ!=hq)return false;
                var pilot=Seat(a);
                if(pilot==null||pilot.dead||pilot.ejected)return false;
                var u=a.GetComponent<KCTransfer>();
                if(!u)return false;
                if(Air(a))airborne=true;
                if(airborne&&a.IsLanded())return false;
                if(!returning && airborne){
                    if(Hurt())Stop(Phase.Damage);
                    else if(FamilyNet.AvailableFuel(a)<=52501||!u.CellsReady)Stop(Phase.Reserve);
                }
                if(Danger(a)){
                    if(state!=Phase.Defending&&!returning){
                        Donor(u)?.End();u.ResetHoses();state=Phase.Defending;
                    }
                    recover=Time.time+18;
                    u.suspendUntil=Time.time+5;
                    return true;
                }
                if(returning){
                    u.suspendUntil=Time.time+2;
                    if(Bot(a)&&Air(a)&&Time.time>returnAt&&pilot.AILandingState!=null){
                        returnAt=Time.time+8;
                        pilot.SwitchStateNew(pilot.AILandingState);
                    }
                    return true;
                }
                if(pilot.currentState is AIPilotLandingState){Stop(Phase.Landing);return true;}
                if(!Bot(a)||!Air(a)){state=Phase.Departure;return true;}
                if(recover>Time.time){
                    if(state!=Phase.Regroup){
                        escort=UnitRegistry.allAircraft.Where(x=>x && x!=a && !x.disabled && x.NetworkHQ==hq && Air(x) &&
                            x.weaponStations!=null && x.weaponStations.Any(w=>w!=null&&w.WeaponActive&&w.WeaponInfo!=null&&w.WeaponInfo.jammer))
                            .OrderBy(x=>(x.transform.position-a.transform.position).sqrMagnitude).FirstOrDefault();
                    }
                    state=Phase.Regroup;
                    u.suspendUntil=Time.time+1;
                    return true;
                }
                escort=null;
                var job=Donor(u);
                float error=Mathf.Abs(Offset().magnitude-radius);
                state=job!=null && job.Serving?Phase.Serving:
                    error<Mathf.Max(550,radius*.09f)&&Mathf.Abs(a.transform.GlobalPosition().y-center.y)<220?Phase.Orbit:Phase.Transit;
                return true;
            }
            Vector3 Offset(){
                var v=tanker.transform.GlobalPosition().AsVector3()-center;v.y=0;return v;
            }
            internal void Fly(Guide lead,Aircraft receiver){
                var a=tanker;var v=a.rb.linearVelocity;
                var offset=Offset();float range=offset.magnitude;
                var radial=range>2?offset/range:Flat(v);
                var tangent=Vector3.Cross(Vector3.up,radial)*turn;
                float error=range-radius;
                // Preserve the TNK order. Only slow receivers require a separate speed band.
                float cruise=receiver && ServiceSpeed(receiver)<160?ServiceSpeed(receiver):speed;
                float bank=receiver?19:Mathf.Clamp(4+Mathf.Atan(cruise*cruise/(9.81f*radius))*Mathf.Rad2Deg,26,43);
                float look=Mathf.Max(1450,cruise*17);
                // A continuous vector field captures the circle from either side.
                float correction=Mathf.Clamp((error+Vector3.Dot(v,radial)*5)/look,-3,5);
                var course=(tangent-correction*radial).normalized;
                if(state==Phase.Regroup){
                    cruise=Mathf.Max(speed,165);
                    course=Flat(v);
                    if(escort && !escort.disabled && escort.NetworkHQ==hq && Air(escort)){
                        var delta=escort.transform.position-a.transform.position;
                        if(delta.sqrMagnitude>2500*2500)course=Flat(delta);
                    }
                }
                float dy=center.y-a.transform.GlobalPosition().y;
                float climb=Mathf.Clamp(dy*.05f-v.y*.26f,-12,Mathf.Clamp((v.magnitude-85)*.53f,3,22));
                if(receiver)climb=Mathf.Clamp(climb,-3,3);
                if(a.radarAlt<650)climb=Mathf.Max(climb,Mathf.Clamp((v.magnitude-75)*.55f,4,25));
                if(v.magnitude<100&&!receiver){course=Flat(v);bank=10;}
                lead.Aim(a,course*cruise+Vector3.up*climb,false,bank);
            }
        }
        static readonly AccessTools.FieldRef<Turbofan,float> Health=AccessTools.FieldRefAccess<Turbofan,float>("condition");
        static readonly List<Plan> stations=new List<Plan>();
        static Plan FindPlan(Aircraft a){
            foreach(var p in stations)if(p.tanker==a)return p;
            return null;
        }
        static void Launched(Aircraft __result,Loadout __2,Hangar __8,FactionHQ __9){
            if(!__result||!__8||__2==null)return;
            foreach(var p in stations)if(ReferenceEquals(p.ticket,__2)&&p.hq==__9&&__result.definition==p.model){
                p.Bind(__result);return;
            }
        }
        static string Order(FactionHQ hq,bool turbo,Vector3 center,float radius,float speed,int turn,bool recall){
            if(!hq||!ActiveWorld||!FamilyNet.Authority)return "HOST UNAVAILABLE";
            var model=turbo?KC75.TurboDefinition:KC75.Definition;
            if(!model)return "MODEL UNAVAILABLE";
            var old=stations.FirstOrDefault(p=>p.hq==hq&&p.model==model);
            if(old!=null&&old.returning)return "ALREADY RETURNING";
            if(recall){
                if(old==null)return "NO ACTIVE ORBIT";
                if(old.state==Phase.Waiting){stations.Remove(old);return "REQUEST CANCELLED";}
                old.Stop(Phase.Recall);return "RETURN REQUESTED";
            }
            if(!(center.y>=1500&&center.y<=8500&&radius>=6000&&radius<=24000&&speed>=120&&speed<=(turbo?180:215)
                &&(turn==1||turn==-1)))return "CHECK FLIGHT PROFILE";
            var map=UnityEngine.Object.FindFirstObjectByType<MapSettings>();
            if(!map||!(Mathf.Abs(center.x)+radius+1800<map.MapSize.x*.5f&&Mathf.Abs(center.z)+radius+1800<map.MapSize.y*.5f))return "MOVE ORBIT INSIDE MAP";
            if(old!=null){
                old.Set(center,radius,speed,turn);
                return "ORBIT UPDATED";
            }
            if(!dispatch.Value)return "AI DISPATCH OFF";
            int friends=hq.factionPlayers.Count;
            float limit=SlotLimit(hq);
            if(limit<=0)return "NO FREE AI SLOT";
            if(hq.GetUnitSupply(model)<=hq.reserveAirframes+friends*hq.extraReservesPerPlayer)return "NO SPARE AIRFRAME";
            if(!hq.GetAirbases().Any(x=>x&&x.CurrentHQ==hq&&x.CanSpawnAircraft(model)))return "NO AVAILABLE AIRBASE";
            var plan=new Plan{hq=hq,model=model,state=Phase.Waiting};
            plan.Set(center,radius,speed,turn);
            stations.Add(plan);
            if(Full(hq,limit)||stations.Any(p=>p!=plan&&p.hq==hq&&p.state==Phase.Waiting))return "WAITING FOR AI SLOT";
            return LaunchPlan(plan);
        }
        // One order per model. Claim a normal deployment only when a slot opens.
        static bool LaunchWaiting(FactionHQ hq){
            var p=stations.FirstOrDefault(x=>x.hq==hq&&x.state==Phase.Waiting);
            if(p==null||!p.Step()||Full(hq,SlotLimit(hq)))return false;
            if(hq.GetUnitSupply(p.model)<=hq.reserveAirframes+hq.factionPlayers.Count*hq.extraReservesPerPlayer){
                stations.Remove(p);return false;
            }
            return LaunchPlan(p)=="LAUNCH ACCEPTED";
        }
        static string LaunchPlan(Plan plan){
            var hq=plan.hq;var model=plan.model;var center=plan.center;
            var ticket=new Loadout();
            foreach(var set in model.unitPrefab.GetComponent<Aircraft>().weaponManager.hardpointSets)ticket.mounts.Add(PointDefense.Dispatch(set));
            plan.ticket=ticket;plan.deadline=Time.time+90;plan.state=Phase.Hangar;
            bool launched=false;
            try{
                foreach(var field in hq.GetAirbases().Where(x=>x&&x.CurrentHQ==hq&&x.CanSpawnAircraft(model))
                    .OrderBy(x=>(x.transform.GlobalPosition().AsVector3()-center).sqrMagnitude)){
                    var paint=new LiveryKey(model.aircraftParameters.GetRandomLiveryForFaction(hq.faction));
                    if(!field.TrySpawnAircraft(null,model,paint,ticket,null,model.aircraftParameters.DefaultFuelLevel).Allowed)continue;
                    launched=true;
                    Debug.Log("[Mercator] orbit "+model.code+" via "+field.name);
                    return "LAUNCH ACCEPTED";
                }
            }finally{if(!launched)stations.Remove(plan);}
            return "NO AVAILABLE AIRBASE";
        }
    }
}
