using System;
using System.Linq;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace JP.MercatorVtol
{
    internal enum Command { Refuel, Request, Cancel, Extend, Retract, Disconnect, Offer, StandDown, Deploy, Reel, Clear, Breakaway, Back }
    internal static partial class KCService
    {
        static readonly List<Flight> flights=new List<Flight>();
        static readonly Dictionary<Aircraft,float> hold=new Dictionary<Aircraft,float>();
        static readonly Dictionary<Aircraft,Departure> exits=new Dictionary<Aircraft,Departure>();
        static readonly AccessTools.FieldRef<AIPilotCombatModes,List<Missile>> Alerts=AccessTools.FieldRefAccess<AIPilotCombatModes,List<Missile>>("missileAlerts");
        static ConfigEntry<bool> receive;
        static float next;
        internal static bool ActiveWorld=>GameManager.gameState==GameState.SinglePlayer;
        internal static bool Supported(Aircraft a)=>a&&a.definition&&(a.definition.jsonKey==KC75.Key||KC75.Family.Contains(a.definition.jsonKey));
        static bool Receiver(Aircraft a)=>a&&a.definition&&KC75.Family.Contains(a.definition.jsonKey);
        static bool Live(Aircraft a)=>a&&a.LocalSim&&!a.disabled&&a.NetworkHQ&&a.rb&&a.cockpit&&!a.cockpit.IsDetached();
        static Pilot Seat(Aircraft a)=>a&&a.pilots!=null&&a.pilots.Length>0?a.pilots[0]:null;
        internal static bool Human(Aircraft a)=>a&&(a.Player!=null||GameManager.IsLocalAircraft(a)||Seat(a)?.playerControlled==true);
        internal static bool LocalPilot(Aircraft a)=>ActiveWorld&&Supported(a)&&Live(a)&&GameManager.IsLocalAircraft(a)&&Seat(a) is Pilot p&&!p.dead&&!p.ejected&&(p.playerControlled||p.currentState is PilotPlayerState);
        internal static bool OwnWheel(Aircraft a)=>LocalPilot(a)&&(!KCBridge.Integrated||!Receiver(a));
        static bool Bot(Aircraft a){
            var p=Seat(a);
            return Live(a)&&!Human(a)&&p!=null&&!p.dead&&!p.ejected&&p.AICombatState!=null&&p.currentState==p.AICombatState&&a.autopilot;
        }
        static bool Danger(Aircraft a)=>Bot(a)&&Alerts(Seat(a).AICombatState)?.Count>0;
        static bool Air(Aircraft a)=>Live(a)&&KCTransfer.Air(a);
        static bool Fit(Aircraft a)=>Air(a)&&a.radarAlt>120&&a.rb.linearVelocity.sqrMagnitude>75*75;
        static bool EligibleBot(Aircraft a)=>Bot(a)&&!Danger(a)&&!Seat(a).flightInfo.EnemyContact;
        static bool AI=>receive.Value&&KCBridge.Receive;
        internal static void Install(Harmony harmony,ConfigFile cfg){
            receive=cfg.Bind("KC-75","AI receivers",true,"Allow unengaged AI fighters to request KC-75 fuel in single-player.");
            KCBridge.Install(harmony);
            KCWheel.Install(harmony);
            KCScope.Install(harmony);
            harmony.Patch(AccessTools.Method(typeof(AIPilotCombatModes),"ChooseCombatMode"),prefix:new HarmonyMethod(typeof(KCService),nameof(NativeMode)));
            harmony.Patch(AccessTools.Method(typeof(AIPilotCombatModes),"FixedUpdateState"),prefix:new HarmonyMethod(typeof(KCService),nameof(Steer)){priority=Priority.First+10});
        }
        static void Tell(string msg){if(AircraftActionsReport.i)AircraftActionsReport.i.ReportText("KC-75 / "+msg,3);}
        static Flight Job(Aircraft a)=>a?flights.FirstOrDefault(j=>j.d==a||j.r==a||j.queue.ContainsKey(a)):null;
        static Flight Donor(KCTransfer u)=>flights.FirstOrDefault(j=>j.unit==u);
        static KCHose Physical(Aircraft a,out KCTransfer unit){
            unit=null;
            if(a)foreach(var j in flights){
                if(!j.unit||!j.d)continue;
                foreach(var h in j.unit.arms)if(h&&h.target==a){unit=j.unit;return h;}
            }
            return null;
        }
        internal static bool Reserved(Aircraft a)=>a&&ActiveWorld&&(Job(a)!=null||exits.ContainsKey(a)||KCPort.Busy.Contains(a)&&Physical(a,out _));
        internal static bool CanApproach(KCTransfer unit,Aircraft a){
            if(hold.TryGetValue(a,out float until)&&Time.time<until||exits.ContainsKey(a))return false;
            var j=Job(a);
            if(j!=null)return j.unit==unit&&j.r==a&&j.clear;
            return !unit.Manual&&!KCBridge.Occupied(a);
        }
        internal static bool CanUse(KCTransfer unit,KCHose h,Aircraft a){
            var j=Donor(unit);
            if(j==null||!j.r)return true;
            return (a==j.r)==(h==j.hose);
        }
        internal static bool Cleared(KCTransfer unit,Aircraft a)=>Donor(unit) is Flight j&&j.r==a?j.clear:!unit.Manual;
        internal static bool Deploy(KCTransfer u)=>u.Manual?u.Commanded:u.Travel>0||Donor(u)?.trailing==true;
        static void Pause(Aircraft a,float duration){
            if(!a)return;
            hold[a]=Time.time+duration;KCBridge.Release(a,hold[a]);
        }
        static void Cancel(Aircraft a){
            var j=Job(a);
            if(j!=null){
                if(j.r==a){j.Clear("DISCONNECT");return;}
                j.queue.Remove(a);
            }
            var h=Physical(a,out _);if(h)h.Drop();
            KCPort.Set(KCPort.Fitted(a),false);
            Pause(a,20);Tell("REQUEST CANCELLED");
        }
        static Flight Choose(Aircraft a){
            Flight pick=null;
            float best=float.PositiveInfinity;
            foreach(var j in flights){
                if(!j.Available||a.NetworkHQ!=j.d.NetworkHQ)continue;
                float range=Vector3.Distance(a.transform.position,j.d.transform.position);
                if(range>=50000)continue;
                float score=range+(j.queue.Count+(j.r?1:0))*4200;
                if(score<best){pick=j;best=score;}
            }
            return pick;
        }
        internal static bool TryRequest(Aircraft a){
            if(!ActiveWorld||!Receiver(a))return false;
            if(Reserved(a)){Cancel(a);return true;}
            if(!Fit(a)||a.GetFuelLevel()>.985f||KCBridge.Occupied(a)||KCPort.Busy.Contains(a))return false;
            var j=Choose(a);if(j==null)return false;
            hold.Remove(a);
            j.Enqueue(a);
            Tell("REQUEST ACCEPTED");return true;
        }
        internal static Aircraft Client(Aircraft a)=>Job(a)?.r;
        internal static IEnumerable<Command> Options(Aircraft a){
            var j=Job(a);
            if(Receiver(a)){
                bool busy=Reserved(a);
                var h=Physical(a,out _);
                yield return busy?(h&&h.Flowing?Command.Disconnect:Command.Cancel):Command.Request;
                if(!h||!h.Flowing)yield return KCPort.Requested(KCPort.Fitted(a))?Command.Retract:Command.Extend;
            }else if(a&&a.TryGetComponent<KCTransfer>(out var unit)){
                yield return unit.Offering?Command.StandDown:Command.Offer;
                yield return unit.Commanded?Command.Reel:Command.Deploy;
                if(j!=null&&j.r){
                    if(unit.Commanded&&!j.clear)yield return Command.Clear;
                    yield return Command.Breakaway;
                }
            }
            yield return Command.Back;
        }
        internal static void Execute(Aircraft a,Command cmd,Aircraft assigned){
            if(!LocalPilot(a)||Time.timeScale<=0)return;
            if(Receiver(a)){
                if(cmd==Command.Request){if(!Reserved(a)&&!TryRequest(a))Tell("CHECK FLIGHT / NO AVAILABLE KC-75");}
                else if(cmd==Command.Cancel||cmd==Command.Disconnect||cmd==Command.Retract)Cancel(a);
                else if(cmd==Command.Extend&&Fit(a))KCPort.Set(KCPort.Find(a),true);
                return;
            }
            var u=a.GetComponent<KCTransfer>();if(!u)return;
            var j=Donor(u);
            if(cmd==Command.Offer||cmd==Command.Deploy){
                if(!u.Available||a.radarAlt<350||Time.time<u.suspendUntil){Tell("CHECK ALTITUDE / GEAR / RESERVE");return;}
                u.Paused=false;u.Manual=u.Offering=true;
                if(cmd==Command.Deploy||u.arms.Any(h=>h.target))u.Commanded=true;
                Tell(u.Commanded?"TRAILING HOSES":"ON STATION");return;
            }
            if(cmd==Command.Clear){
                if(j==null||!assigned||j.r!=assigned||!u.Commanded||u.Travel<1||!j.Steady){Tell("HOLD LEVEL / 160 M/S");return;}
                j.clear=true;Tell(assigned.definition.code+" CLEARED");return;
            }
            if(cmd==Command.Breakaway&&(j==null||!assigned||j.r!=assigned))return;
            if(cmd!=Command.StandDown&&cmd!=Command.Reel&&cmd!=Command.Breakaway)return;
            if(cmd==Command.StandDown){u.Paused=true;u.Offering=false;j?.End();}
            else j?.Clear("BREAKAWAY");
            u.Manual=true;u.ResetHoses();Tell(u.Paused?"OFF STATION":"REELING IN");
        }
        internal static bool Instruments(Aircraft a,out KCTransfer unit,out KCHose arm,out Aircraft r,out bool tanker){
            unit=null;arm=null;r=null;tanker=!Receiver(a);
            if(!LocalPilot(a)||!Air(a))return false;
            if(tanker){
                unit=a.GetComponent<KCTransfer>();
                if(!unit)return false;
                arm=unit.arms.FirstOrDefault(x=>x&&x.target&&!x.Flowing)??unit.arms.FirstOrDefault(x=>x&&x.target);
                if(arm)r=arm.target;
            }else{arm=Physical(a,out unit);r=a;}
            if(!arm){
                var j=Job(a);if(j==null||!j.r||(!tanker&&j.r!=a))return false;
                unit=j.unit;arm=j.hose;r=j.r;
            }
            return unit&&arm&&arm.Live&&Air(r)&&Air(unit.plane)&&(unit.transform.position-r.transform.position).sqrMagnitude<400*400;
        }
        internal static string Readout(Aircraft a){
            if(!LocalPilot(a))return null;
            var j=Job(a);
            if(!Receiver(a)){
                var u=a.GetComponent<KCTransfer>();
                if(!u||u.Paused||(!u.Manual&&u.Travel<=0&&(j==null||!j.r)))return null;
                int active=u.arms.Count(h=>h.Flowing);
                string status=active>0?$"FLOW {active}/5   {u.Delivered:0} KG":u.Travel>=1?"READY":u.Commanded?"DEPLOYING":"STOWED";
                string cue=j!=null&&j.r?j.r.definition.code+"   "+(u.Manual&&!u.Commanded?"DEPLOY HOSES":!j.clear?"CLEAR VIA REFUEL":$"{Vector3.Distance(a.transform.position,j.r.transform.position):0} M"):"HOLD 160 M/S";
                return $"KC-75   /   {status}\n{cue}   FUEL {a.GetFuelLevel()*100:0}%";
            }
            if(j!=null&&j.queue.ContainsKey(a))return "REFUEL   /   KC-75\nHOLD FOR SEQUENCE";
            if(Instruments(a,out var u2,out var h,out _,out _)&&h.target==a){
                float bank=-Mathf.Asin(Mathf.Clamp(u2.transform.right.y,-1,1))*Mathf.Rad2Deg;
                if(h.Flowing)return $"CONNECTED   +{h.SessionKg:0} KG   {a.GetFuelLevel()*100:0.0}%\n"+(Mathf.Abs(bank)<2?"MATCH SPEED":$"BANK {(bank<0?"L":"R")} {Mathf.Abs(bank):0}°");
                if(h.Extended){
                    var off=h.MeasureTip(a,h.ProbeTip,out float gap,out float rate,out bool fast);
                    return $"TIP   X {off.x:+0.0;-0.0;0}   Y {off.y:+0.0;-0.0;0}   GAP {gap:0.0} M\n"+(gap<-.16?"FALL BACK":fast?"MATCH SPEED":"CLOSURE")+$" {rate:+0.0;-0.0;0} M/S";
                }
            }
            if(j!=null&&j.r==a&&j.d){
                var delta=j.d.transform.position-a.transform.position;
                int bearing=Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,360))%360;
                return $"KC-75   BRG {bearing:000}   {delta.magnitude/1000:0.0} KM\n{j.d.transform.GlobalPosition().y:0} M   {j.d.rb.linearVelocity.magnitude:0} M/S   "+(j.clear?"JOIN CENTRE":"STANDBY");
            }
            return KCPort.Requested(KCPort.Fitted(a))?"REFUEL   /   PROBE EXTENDED":null;
        }
    }
}
