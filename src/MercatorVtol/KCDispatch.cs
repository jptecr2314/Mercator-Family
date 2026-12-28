using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using NuclearOption.SavedMission;
using NuclearOption.Networking;
using UnityEngine;

namespace JP.MercatorVtol
{
    internal static partial class KCService
    {
        // Callouts use fixed IDs in the existing reliable, owner-only channel.
        static readonly string[] messages={
            "REQUEST ACCEPTED","REQUEST CANCELLED","REQUEST ALREADY ACTIVE","RECEIVER BUSY",
            "GEAR UP / ABOVE 120 M AGL AND 75 M/S","FUEL ABOVE 98.5%","RECEIVER UNAVAILABLE",
            "NO TANKER / AI DISPATCH OFF","NO TANKER / AI LIMIT","NO TANKER / NO SPARE AIRFRAME",
            "NO COMPATIBLE BASE WITHIN 50 KM","LAUNCH DENIED BY BASE","AI LAUNCH TIMED OUT",
            "TANKER NOT READY / TIMEOUT","TANKER OFF STATION","QUEUE EXPIRED","DISCONNECT",
            "OFF STATION","LOST","BREAKAWAY","TRANSFER COMPLETE","UNSTABLE","BREAKAWAY / HOLD LEVEL",
            "PROBE UNAVAILABLE","RESERVE / 52,500 KG","RETRACT GEAR","CLIMB TO 350 M AGL",
            "ACCELERATE ABOVE 60 M/S","CHECK AUXILIARY CELLS","DEPLOYING","ON STATION",
            "HOLD LEVEL / 160 M/S","CLEARED","STOWING","TANKER LAUNCHED","AWAITING AI LAUNCH",
            "TANKER TAXI / CLIMB","TANKER OUT OF RANGE","TANKER UNAVAILABLE","AI LAUNCH COOLDOWN",
            "HOLD 78 M/S","HOLD 95 M/S","HOLD 160 M/S","GEAR UP IF FITTED / ABOVE 120 M AND 65 M/S",
            "WAITING FOR AI SLOT","APPROACH TIMED OUT"
        };
        static Aircraft recipient;
        static float noticeUntil;
        static string notice;
        internal static void ReceiveReply(Aircraft a,uint id){
            if(id>=messages.Length||!LocalPilot(a))return;
            recipient=a;noticeUntil=Time.unscaledTime+8;notice=messages[id];
            Tell(notice);
        }
        internal static void Reply(Aircraft a,string message){
            if(!a||!ActiveWorld)return;
            int id=System.Array.IndexOf(messages,message);
            if(id<0){Debug.LogWarning("[Mercator] Unknown callout "+message);return;}
            if(FamilyNet.RemotePilot(a))FamilyNet.Send(a,new FamilyFrame{op=Op.Callout,bits=(uint)id},true,true);
            else ReceiveReply(a,(uint)id);
        }
        internal static void Dismiss(Aircraft a){if(recipient==a)recipient=null;}
        internal static string Notice(Aircraft a)=>a==recipient&&Time.unscaledTime<noticeUntil?"KC-75   /   "+notice:null;
        static string CheckReceiver(Aircraft a){
            if(!Fit(a))return FlightGate(a);
            if(a.GetFuelLevel()>.985f)return "FUEL ABOVE 98.5%";
            if(KCBridge.Occupied(a)||KCPort.Busy.Contains(a))return "RECEIVER BUSY";
            return null;
        }

        sealed class Call {
            internal FactionHQ hq;
            internal float until,checkAt;
            internal bool launched,waiting,takeoffSeen;
        }
        static readonly Dictionary<Aircraft,Call> requests=new Dictionary<Aircraft,Call>();
        static readonly Dictionary<FactionHQ,float> departures=new Dictionary<FactionHQ,float>();
        static readonly AccessTools.FieldRef<FactionHQ,List<Aircraft>> ActiveAI=AccessTools.FieldRefAccess<FactionHQ,List<Aircraft>>("activeAIAircraft");
        static ConfigEntry<bool> dispatch;
        static float SlotLimit(FactionHQ hq){
            int foes=FactionRegistry.GetAllHQs().Where(x=>x&&x!=hq).Sum(x=>x.GetPlayers(false).Count);
            return hq.AIAircraftLimit+foes*hq.addAIPerEnemyPlayer-hq.factionPlayers.Count*hq.reduceAIPerFriendlyPlayer;
        }
        static bool Full(FactionHQ hq,float limit)=>ActiveAI(hq).Count+stations.Count(p=>p.hq==hq&&p.ticket!=null)>=limit;
        static bool Nearby(Aircraft a,Component other)=>(a.transform.position-other.transform.position).sqrMagnitude<50000f*50000f;
        static string LaunchCheck(Aircraft a,out Airbase[] bases,out AircraftDefinition chosen,AircraftDefinition rejected=null){
            chosen=null;
            bases=null;
            if(!dispatch.Value)return "NO TANKER / AI DISPATCH OFF";
            var hq=a.NetworkHQ;
            int friends=hq.factionPlayers.Count;
            float limit=SlotLimit(hq);
            if(limit<=0)return "NO TANKER / AI LIMIT";
            var first=PreferredTanker(a);
            var alternate=first==KC75.Definition?KC75.TurboDefinition:KC75.Definition;
            foreach(var def in new[]{first,alternate}){
                if(!def||def==rejected||hq.GetUnitSupply(def)<=hq.reserveAirframes+friends*hq.extraReservesPerPlayer)continue;
                bases=hq.GetAirbases().Where(x=>x&&x.CurrentHQ==hq&&Nearby(a,x)&&x.CanSpawnAircraft(def))
                    .OrderBy(x=>(x.transform.position-a.transform.position).sqrMagnitude).ToArray();
                if(bases.Length==0)continue;
                chosen=def;
                return Full(hq,limit)?"WAITING FOR AI SLOT":null;
            }
            return bases==null?"NO TANKER / NO SPARE AIRFRAME":"NO COMPATIBLE BASE WITHIN 50 KM";
        }
        static bool Departing(Flight j,FactionHQ hq){
            if(!j.d||j.d.NetworkHQ!=hq||FindPlan(j.d)?.returning==true||Human(j.d)||!Live(j.d)||!j.unit||j.unit.Paused||j.d.radarAlt>350)return false;
            var state=Seat(j.d)?.currentState;
            return state is AIPilotTaxiState||state is AIPilotTakeoffState||Bot(j.d)&&!Danger(j.d);
        }
        static bool AskHQ(Aircraft a){
            if(!LocalPilot(a)&&!FamilyNet.RemotePilot(a))return false;
            bool recent=departures.TryGetValue(a.NetworkHQ,out float until)&&Time.time<until;
            bool outbound=flights.Any(j=>Departing(j,a.NetworkHQ)&&Nearby(a,j.d));
            if(recent&&!outbound){
                Reply(a,"AI LAUNCH COOLDOWN");return false;
            }
            if(!recent)until=Time.time+180;
            var refusal=outbound?null:LaunchCheck(a,out _,out _);
            bool waiting=refusal=="WAITING FOR AI SLOT";
            if(refusal!=null&&!waiting){Reply(a,refusal);return false;}
            KCBridge.Take(a);
            requests[a]=new Call{hq=a.NetworkHQ,launched=outbound,waiting=waiting,until=outbound&&RequestTime(0)==0?until:Time.time+RequestTime(waiting||outbound?180:30)};
            Reply(a,waiting?refusal:outbound?"TANKER TAXI / CLIMB":"AWAITING AI LAUNCH");
            return true;
        }
        static bool ValidCaller(Aircraft a,Call c)=>a&&Live(a)&&a.NetworkHQ==c.hq&&(LocalPilot(a)||FamilyNet.RemotePilot(a));
        static void TickCalls(){
            if(requests.Count==0)return;
            foreach(var entry in requests.ToArray()){
                var a=entry.Key;var c=entry.Value;
                if(!ValidCaller(a,c)){requests.Remove(a);continue;}
                string reason=CheckReceiver(a);
                if(reason==null&&Choose(a) is Flight j){
                    requests.Remove(a);hold.Remove(a);j.Enqueue(a);Reply(a,"REQUEST ACCEPTED");continue;
                }
                if(reason==null&&c.launched&&Time.time>=c.checkAt){
                    bool outbound=false;
                    foreach(var flight in flights){
                        if(!Departing(flight,c.hq))continue;
                        outbound=true;
                        // A long taxi can leave only seconds to clear the 350 m
                        // service gate. Grant climb time once, never on a taxi hold.
                        if(!c.takeoffSeen&&Nearby(a,flight.d)&&
                           (Seat(flight.d)?.currentState is AIPilotTakeoffState||Air(flight.d))){
                            c.takeoffSeen=true;
                            if(RequestTime(0)==0)c.until=Mathf.Max(c.until,Time.time+90f);
                        }
                        if(c.takeoffSeen)break;
                    }
                    if(!outbound)reason=flights.Any(j=>j.Available&&j.d.NetworkHQ==c.hq)?"TANKER OUT OF RANGE":"TANKER UNAVAILABLE";
                }
                if(reason==null&&Time.time<c.until)continue;
                requests.Remove(a);
                Reply(a,reason??(c.launched?"TANKER NOT READY / TIMEOUT":"AI LAUNCH TIMED OUT"));
            }
        }
        // Only substitute a normal mission AI deployment. Re-check stock and slots at the actual tick.
        static bool Dispatch(FactionHQ __instance){
            var hq=__instance;
            if(!hq||(requests.Count==0&&stations.Count==0)||!ActiveWorld||!FamilyNet.Authority||Time.timeScale<=0)return true;
            if(stations.Count>0&&LaunchWaiting(hq))return false;
            if(requests.Count==0)return true;
            var group=requests.Where(e=>e.Value.hq==hq&&!e.Value.launched&&Time.time<e.Value.until&&
                ValidCaller(e.Key,e.Value)&&CheckReceiver(e.Key)==null&&Choose(e.Key)==null)
                .OrderBy(e=>e.Value.until).ToArray();
            if(group.Length==0)return true;
            var first=group[0].Key;
            if(flights.Any(j=>Departing(j,hq)&&Nearby(first,j.d))){
                foreach(var e in group){e.Value.launched=true;e.Value.until=Time.time+RequestTime(180);e.Value.checkAt=Time.time+5;}
                return true;
            }
            var reason=LaunchCheck(first,out var bases,out var def);
            if(reason=="WAITING FOR AI SLOT"){
                foreach(var e in group)if(!e.Value.waiting){e.Value.waiting=true;e.Value.until=Time.time+RequestTime(180);}
                return true;
            }
            while(reason==null){
                var kit=new Loadout();
                foreach(var set in def.unitPrefab.GetComponent<Aircraft>().weaponManager.hardpointSets)kit.mounts.Add(PointDefense.Dispatch(set));
                foreach(var field in bases){
                    var paint=new LiveryKey(def.aircraftParameters.GetRandomLiveryForFaction(hq.faction));
                    if(!field.TrySpawnAircraft(null,def,paint,kit,null,def.aircraftParameters.DefaultFuelLevel).Allowed)continue;
                    departures[hq]=Time.time+180;
                    foreach(var e in group){
                        e.Value.launched=true;e.Value.until=Time.time+RequestTime(180);e.Value.checkAt=Time.time+5;
                        Reply(e.Key,"TANKER LAUNCHED");
                    }
                    Debug.Log("[Mercator] "+def.code+" requested at "+field.name);
                    return false;
                }
                if(def!=PreferredTanker(first))break;
                // A compatible base can still refuse the actual spawn. Try the
                // other type once, subject to the same slot and stock checks.
                var refused=def;
                if(LaunchCheck(first,out bases,out def,refused)!=null)break;
            }
            requests.Remove(first);
            Reply(first,reason??"LAUNCH DENIED BY BASE");
            return true;
        }
        internal static string Progress(bool launched,float seconds,bool waiting=false)=>"KC-75   /   "+(launched?"TAXI / CLIMB":waiting?"WAITING FOR AI SLOT":"AWAITING AI LAUNCH")+
            "\nTIMEOUT IN "+Mathf.Max(0,Mathf.CeilToInt(seconds))+" S";
    }
}
