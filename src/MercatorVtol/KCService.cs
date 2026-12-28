using System;
using System.Linq;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using JP.MercatorVtol.Receiver;
using UnityEngine;

namespace JP.MercatorVtol
{
    internal enum Command { Refuel, Request, Cancel, Extend, Retract, Disconnect, Offer, StandDown, Deploy, Reel, Clear, Breakaway, Back, AutoContact, TakeControl, Orbit, SemiAutoContact }
    internal static partial class KCService
    {
        static readonly List<Flight> flights=new List<Flight>();
        static readonly Dictionary<Aircraft,float> hold=new Dictionary<Aircraft,float>();
        static readonly Dictionary<Aircraft,Departure> exits=new Dictionary<Aircraft,Departure>();
        static readonly AccessTools.FieldRef<AIPilotCombatModes,List<Missile>> Alerts=AccessTools.FieldRefAccess<AIPilotCombatModes,List<Missile>>("missileAlerts");
        static ConfigEntry<bool> receive;
        static ConfigEntry<int> timeout;
        internal static int RequestTime(int normal)=>timeout?.Value>0?timeout.Value:normal;
        internal static float AssistTime(Aircraft a)=>FamilyNet.Client?FamilyNet.Track(a).assistTime:RequestTime(105);
        static float next;
        const float DirectorRange=400f;
        internal static bool ActiveWorld=>FamilyNet.Flying;
        internal static bool Supported(Aircraft a)=>KCPort.Supports(a);
        internal static bool Receiver(Aircraft a)=>Supported(a)&&(!KC75.IsTanker(a.definition)||
            a.TryGetComponent<KCTransfer>(out var kc)&&kc.Paused&&kc.Travel<=0);
        static bool Live(Aircraft a)=>a&&(a.LocalSim||FamilyNet.Online)&&!a.disabled&&a.NetworkHQ&&a.rb&&a.cockpit&&!a.cockpit.IsDetached();
        static Pilot Seat(Aircraft a)=>a&&a.pilots!=null&&a.pilots.Length>0?a.pilots[0]:null;
        internal static bool Human(Aircraft a)=>a&&(a.Player!=null||GameManager.IsLocalAircraft(a)||Seat(a)?.playerControlled==true);
        internal static bool LocalPilot(Aircraft a)=>ActiveWorld&&Supported(a)&&Live(a)&&GameManager.IsLocalAircraft(a)&&Seat(a) is Pilot p&&!p.dead&&!p.ejected&&(p.playerControlled||p.currentState is PilotPlayerState);
        internal static bool OwnWheel(Aircraft a)=>LocalPilot(a)&&(!KCBridge.Integrated||!KCPort.Existing(a));
        static bool Bot(Aircraft a){
            if(!a||!a.LocalSim)return false;
            var p=Seat(a);
            return Live(a)&&!Human(a)&&p!=null&&!p.dead&&!p.ejected&&p.AICombatState!=null&&p.currentState==p.AICombatState&&a.autopilot;
        }
        static bool Danger(Aircraft a)=>Bot(a)&&Alerts(Seat(a).AICombatState)?.Count>0;
        static bool Air(Aircraft a)=>Live(a)&&KCTransfer.Air(a);
        // Speed references for the tanker. Manual receivers keep their own throttle.
        internal static int ServiceSpeed(Aircraft a)=>a&&a.definition?a.definition.jsonKey switch {
            "AttackHelo1" or "UtilityHelo1" or FleetReceiver.Knockout=>78,
            "COIN" or "QuadVTOL1" or FleetReceiver.Cavalier=>95,
            _=>160
        }:160;
        internal static string SpeedCue(Aircraft a)=>ServiceSpeed(a) switch {
            78=>"HOLD 78 M/S",95=>"HOLD 95 M/S",_=>"HOLD 160 M/S"
        };
        internal static bool InBand(Aircraft tanker,Aircraft receiver){
            float speed=tanker.rb.linearVelocity.magnitude;
            return ServiceSpeed(receiver) switch {
                78=>speed>65&&speed<96,
                95=>speed>75&&speed<120,
                _=>speed>113&&speed<220
            };
        }
        static string FlightGate(Aircraft a)=>ServiceSpeed(a)==78?"GEAR UP IF FITTED / ABOVE 120 M AND 65 M/S":"GEAR UP / ABOVE 120 M AGL AND 75 M/S";
        static bool Fit(Aircraft a)=>Air(a)&&a.radarAlt>120&&a.rb.linearVelocity.sqrMagnitude>(ServiceSpeed(a)==78?65*65:75*75);
        static bool EligibleBot(Aircraft a)=>Bot(a)&&!Danger(a)&&!Seat(a).flightInfo.EnemyContact;
        static bool AI=>receive.Value&&KCBridge.Receive;
        internal static void Install(Harmony harmony,ConfigFile cfg){
            timeout=cfg.Bind("KC-75","Refuel request timeout (seconds)",0,new ConfigDescription(
                "Host or solo. Seconds per waiting, queue and approach phase, including Auto Contact. 0 keeps the original timers. Does not extend a live transfer or override safety checks.",
                new AcceptableValueRange<int>(0,1800)));
            receive=cfg.Bind("KC-75","AI receivers",true,"Allow unengaged AI fighters to request KC-75 fuel in single-player or on the host.");
            dispatch=cfg.Bind("KC-75","AI dispatch",true,"Let player requests use a normal AI launch slot when no nearby KC-75 is available.");
            harmony.Patch(AccessTools.Method(typeof(FactionHQ),"DeployAIAircraft"),prefix:new HarmonyMethod(typeof(KCService),nameof(Dispatch)));
            KCBridge.Install(harmony);
            KCWheel.Install(harmony);
            harmony.Patch(AccessTools.Method(typeof(Aircraft),"FilterInputs"),prefix:
                new HarmonyMethod(typeof(KCService),nameof(AutoInput)){priority=Priority.First});
            FuelDisplay.Install(harmony);
            RefuelHud.Install(harmony);
            KCScope.Install(harmony);
            TankerMfd.Install(harmony);
            harmony.Patch(AccessTools.Method(typeof(DynamicMap),"MapControls"),prefix:new HarmonyMethod(typeof(KCService),nameof(MapInputAllowed)));
            harmony.Patch(AccessTools.Method(typeof(Spawner),nameof(Spawner.SpawnAircraft)),postfix:new HarmonyMethod(typeof(KCService),nameof(Launched)));
            harmony.Patch(AccessTools.Method(typeof(AIPilotCombatModes),"ChooseCombatMode"),prefix:new HarmonyMethod(typeof(KCService),nameof(NativeMode)));
            harmony.Patch(AccessTools.Method(typeof(AIPilotCombatModes),"FixedUpdateState"),prefix:new HarmonyMethod(typeof(KCService),nameof(Steer)){priority=Priority.First+10});
        }
        static void Tell(string msg){if(AircraftActionsReport.i)AircraftActionsReport.i.ReportText("KC-75 / "+RefuelSpeed.Message(msg),3);}
        static Flight Job(Aircraft a){
            if(a)foreach(var j in flights){
                if(j.r==a||j.queue.ContainsKey(a))return j;
                foreach(var slot in j.extra)if(slot.r==a)return slot;
                if(j.d==a&&!Receiver(a))return j;
            }
            return null;
        }
        static Flight Donor(KCTransfer u)=>flights.FirstOrDefault(j=>j.unit==u);
        static KCHose Physical(Aircraft a,out KCTransfer unit){
            unit=null;
            if(a && FamilyNet.Client){
                foreach(var t in UnitRegistry.allAircraft){
                    if(!t || !t.TryGetComponent<KCTransfer>(out var u) || u.arms==null)continue;
                    foreach(var h in u.arms)if(h&&h.target==a){unit=u;return h;}
                }
            }
            if(a)foreach(var j in flights){
                if(!j.unit||!j.d)continue;
                foreach(var h in j.unit.arms)if(h&&h.target==a){unit=j.unit;return h;}
            }
            return null;
        }
        internal static bool Reserved(Aircraft a)=>a&&ActiveWorld&&(FamilyNet.Client?FamilyNet.Busy(a):requests.ContainsKey(a)||Job(a)!=null||exits.ContainsKey(a)||KCPort.Busy.Contains(a)&&Physical(a,out _));
        internal static bool CanApproach(KCTransfer unit,Aircraft a){
            if(requests.ContainsKey(a)||hold.TryGetValue(a,out float until)&&Time.time<until||exits.ContainsKey(a))return false;
            var j=Job(a);
            if(j!=null)return j.unit==unit&&j.r==a&&j.clear;
            return !unit.Manual&&!KCBridge.Occupied(a);
        }
        internal static string Join(Aircraft a){
            var j=Job(a);
            int i=FamilyNet.Client?FamilyNet.Track(a).armIndex:j?.Index??0;
            return i switch {4=>"JOIN BOOM",3=>"JOIN RIGHT OUTER",2=>"JOIN RIGHT INNER",1=>"JOIN LEFT OUTER",_=>"JOIN LEFT INNER"};
        }
        internal static bool CanUse(KCTransfer unit,KCHose h,Aircraft a){
            var j=Donor(unit);
            if(h.Boom!=JP.MercatorVtol.Receiver.FleetReceiver.Dorsal(a))return false;
            if(!KCPort.Existing(a)){
                if(JP.MercatorVtol.Receiver.FleetReceiver.Wide(a)&&unit.arms.Any(x=>x&&x.Occupant&&x.Occupant!=a))return false;
            }
            if(unit.arms.Any(x=>x&&x.Occupant&&x.Occupant!=a&&JP.MercatorVtol.Receiver.FleetReceiver.Wide(x.Occupant)))return false;
            if(j==null)return true;
            if(!j.Allows(h,a))return false;
            foreach(var slot in j.extra)if(!slot.Allows(h,a))return false;
            return true;
        }
        internal static bool Cleared(KCTransfer unit,Aircraft a){
            if(FamilyNet.Client){
                var owner=GameManager.IsLocalAircraft(unit.plane)?unit.plane:a;
                var l=FamilyNet.Track(owner);
                if(FamilyNet.Busy(owner)&&l.assignment==(owner==a?unit.plane:a))return l.clear;
            }
            return Job(a) is Flight j?j.unit==unit&&j.r==a&&j.clear:!unit.Manual;
        }
        internal static void Direct(KCTransfer u){
            var leader=Donor(u);
            DirectOne(u,leader);
            if(leader!=null)foreach(var slot in leader.extra)DirectOne(u,slot);
        }
        static void DirectOne(KCTransfer u,Flight j){
            if(j==null||!j.r||!j.hose||!j.hose.Live||!(u.Manual?u.Commanded:j.trailing)||!CanUse(u,j.hose,j.r))return;
            foreach(var h in u.arms)if(h&&h!=j.hose&&h.approach==j.r)h.ReleaseApproach();
            j.hose.Select(j.r);
        }
        internal static bool Deploy(KCTransfer u,KCHose h)=>h&&h.Live&&
            (u.Manual?u.Commanded:h.Travel>0||Donor(u) is Flight j&&j.Trailing(h));
        static void Pause(Aircraft a,float duration){
            if(!a)return;
            hold[a]=Time.time+duration;KCBridge.Release(a,hold[a]);
        }
        static void Cancel(Aircraft a){
            requests.Remove(a);
            var j=Job(a);
            if(j!=null){
                if(j.r==a){j.Clear("DISCONNECT");return;}
                j.queue.Remove(a);
            }
            var h=Physical(a,out _);if(h)h.Drop();
            KCPort.Set(KCPort.Fitted(a),false);
            Pause(a,20);Reply(a,"REQUEST CANCELLED");
        }
        // Tanker preference is independent of the receiver's port and service speed.
        // The Brawler, for example, uses the boom at 160 m/s on either model.
        static AircraftDefinition PreferredTanker(Aircraft receiver)=>receiver.definition.jsonKey switch {
            "AttackHelo1" or "UtilityHelo1" or "COIN" or "CAS1" or "QuadVTOL1" or "trainer" or "VTOLTrainer1"
                or FleetReceiver.Knockout or FleetReceiver.Cavalier=>KC75.TurboDefinition,
            _=>KC75.Definition
        };
        static Flight Choose(Aircraft a){
            Flight pick=null;
            var preferred=PreferredTanker(a);
            bool boom=FleetReceiver.Dorsal(a);
            float best=float.PositiveInfinity;
            foreach(var j in flights){
                if(a==j.d||!j.Available||a.NetworkHQ!=j.d.NetworkHQ)continue;
                if(!j.HasStation(boom))continue;
                float range=Vector3.Distance(a.transform.position,j.d.transform.position);
                if(range>=50000)continue;
                float score=range+(j.queue.Count+j.Count)*4200;
                if(pick!=null && pick.d.definition!=j.d.definition){
                    if(j.d.definition!=preferred)continue;
                }else if(score>=best)continue;
                pick=j;best=score;
            }
            return pick;
        }
        internal static bool TryRequest(Aircraft a){
            if(!ActiveWorld||!Receiver(a))return false;
            if(FamilyNet.Client){
                if(!LocalPilot(a)||!UnitRegistry.allAircraft.Any(t=>t&&t!=a&&KC75.IsTanker(t.definition)&&t.NetworkHQ==a.NetworkHQ&&!t.disabled))return false;
                FamilyNet.Radio(a,Command.Request,null);return true;
            }
            if(Reserved(a)){Cancel(a);return true;}
            if(CheckReceiver(a) is string reason){Reply(a,reason);return false;}
            var j=Choose(a);if(j==null)return AskHQ(a);
            hold.Remove(a);
            j.Enqueue(a);
            Reply(a,"REQUEST ACCEPTED");return true;
        }
        internal static Aircraft Client(Aircraft a)=>FamilyNet.Client?FamilyNet.Track(a).assignment:Job(a)?.Focus.r;
        internal static IEnumerable<Command> Options(Aircraft a){
            var j=Job(a);
            if(Receiver(a)){
                bool busy=Reserved(a);
                var h=Physical(a,out _);
                yield return busy?(h&&h.HoldingContact?Command.Disconnect:Command.Cancel):Command.Request;
                yield return AutoOption(a);
                if(!AutoOn(a))yield return Command.SemiAutoContact;
                if(KC75.IsTanker(a.definition)&&!busy&&!KCPort.Requested(KCPort.Fitted(a)))yield return Command.Offer;
                if(!h||!h.HoldingContact)yield return KCPort.Requested(KCPort.Fitted(a))?Command.Retract:Command.Extend;
            }else if(a&&a.TryGetComponent<KCTransfer>(out var unit)){
                yield return unit.Offering?Command.StandDown:Command.Offer;
                if(!unit.Offering&&!unit.Paused)yield return Command.StandDown;
                yield return unit.Commanded?Command.Reel:Command.Deploy;
                if(Client(a)){
                    if(unit.Commanded&&!(FamilyNet.Client?FamilyNet.Track(a).clear:j.Focus.clear))yield return Command.Clear;
                    yield return Command.Breakaway;
                }
            }
            yield return Command.Back;
        }
        internal static void Execute(Aircraft a,Command cmd,Aircraft assigned){
            if(Time.timeScale<=0 || !(LocalPilot(a)||FamilyNet.RemotePilot(a)))return;
            if(cmd==Command.AutoContact||cmd==Command.SemiAutoContact||cmd==Command.TakeControl){
                if(LocalPilot(a)&&Receiver(a)){
                    if(cmd==Command.TakeControl)ReleaseAuto(a);
                    else ArmAuto(a,cmd==Command.SemiAutoContact);
                }
                return;
            }
            if(cmd==Command.Cancel||cmd==Command.Retract||cmd==Command.Disconnect||cmd==Command.Offer)
                ReleaseAuto(a);
            if(FamilyNet.Client){FamilyNet.Radio(a,cmd,assigned);return;}
            if(Receiver(a)&&cmd!=Command.Offer){
                if(cmd==Command.Request){if(!Reserved(a))TryRequest(a);else Reply(a,"REQUEST ALREADY ACTIVE");}
                else if(cmd==Command.Cancel||cmd==Command.Disconnect||cmd==Command.Retract)Cancel(a);
                else if(cmd==Command.Extend){
                    if(!Fit(a)){Reply(a,FlightGate(a));return;}
                    var port=KCPort.Find(a);
                    if(!KCPort.Intact(port)){Reply(a,"RECEIVER UNAVAILABLE");return;}
                    KCPort.Set(port,true);
                }
                return;
            }
            var u=a.GetComponent<KCTransfer>();if(!u)return;
            var leader=Donor(u);
            var j=leader?.Focus;
            if(cmd==Command.Offer||cmd==Command.Deploy){
                var reason=ServiceGate(u,a);
                if(reason!=null){Reply(a,reason);return;}
                u.Paused=false;u.Manual=u.Offering=true;
                if(cmd==Command.Deploy||u.arms.Any(h=>h.target))u.Commanded=true;
                Reply(a,u.Commanded?(j!=null&&j.r?"DEPLOYING":"AWAITING RECEIVER"):"ON STATION");return;
            }
            if(cmd==Command.Clear){
                if(j==null||!assigned||j.r!=assigned||!u.Commanded||!j.hose||!j.hose.Live||j.hose.Travel<1||!j.Steady){Reply(a,SpeedCue(assigned));return;}
                j.clear=true;Reply(a,"CLEARED");return;
            }
            if(cmd==Command.Breakaway&&(j==null||!assigned||j.r!=assigned))return;
            if(cmd!=Command.StandDown&&cmd!=Command.Reel&&cmd!=Command.Breakaway)return;
            if(cmd==Command.StandDown){u.Paused=true;u.Offering=false;leader?.End();}
            else if(cmd==Command.Breakaway){
                j.Clear("BREAKAWAY");
                if(leader.Serving)return;
            }else leader?.ClearAll("BREAKAWAY");
            u.Manual=true;u.ResetHoses();Reply(a,u.Paused?"OFF STATION":"STOWING");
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
            if(!arm && FamilyNet.Client && FamilyNet.Busy(a)){
                var l=FamilyNet.Track(a);
                if(l.queued||!l.assignment)return false;
                if(tanker)r=l.assignment;
                else unit=l.assignment.GetComponent<KCTransfer>();
                if(unit&&unit.arms!=null&&unit.arms.Length>4)arm=unit.arms[l.armIndex];
            }
            if(!arm){
                var j=Job(a);
                if(tanker)j=j?.Focus;
                if(j==null||!j.r||(!tanker&&j.r!=a))return false;
                unit=j.unit;arm=j.hose;r=j.r;
            }
            return unit&&arm&&arm.Live&&Air(r)&&Air(unit.plane)&&(unit.transform.position-r.transform.position).sqrMagnitude<DirectorRange*DirectorRange;
        }
        static float mapAt,scanAt,hintUntil;
        static Aircraft hinted;
        static string radial="Radial Menu";
        internal static string JoinHint(Aircraft a){
            if(!Fit(a)||a.GetFuelLevel()>.985f)return null;
            if(hinted!=a && Time.unscaledTime>=scanAt){
                scanAt=Time.unscaledTime+1;
                foreach(var tanker in UnitRegistry.allAircraft){
                    if(!tanker||tanker==a||tanker.NetworkHQ!=a.NetworkHQ||!tanker.definition||
                        !KC75.IsTanker(tanker.definition)||!tanker.TryGetComponent<KCTransfer>(out var u)||
                        u.Paused||tanker.radarAlt<=350||!Air(tanker)||
                        (tanker.transform.position-a.transform.position).sqrMagnitude>=50000f*50000f)continue;
                    if(FamilyNet.Authority ? Donor(u)?.Available!=true : Human(tanker)&&!u.Offering)continue;
                    hinted=a;hintUntil=Time.unscaledTime+9;break;
                }
            }
            return hinted==a&&Time.unscaledTime<hintUntil?$"KC-75   /   REQUEST REFUELING\n{radial}   HOLD REFUEL   0.4 S":null;
        }
        static string ServiceGate(KCTransfer u,Aircraft a){
            if(FamilyNet.AvailableFuel(a)<=52501)return "RESERVE / 52,500 KG";
            if((a.gearDeployed&&a.definition.jsonKey!="AttackHelo1") || a.IsLanded())return "RETRACT GEAR";
            if(a.radarAlt<350)return "CLIMB TO 350 M AGL";
            if(!a.rb || a.rb.linearVelocity.sqrMagnitude<=3600)return "ACCELERATE ABOVE 60 M/S";
            if(!u.Available)return "CHECK AUXILIARY CELLS";
            if(Time.time<u.suspendUntil)return "DEPLOYING";
            return null;
        }
        internal static string Readout(Aircraft a){
            if(!LocalPilot(a))return null;
            if(!AutoOn(a))return ManualReadout(a);
            if(contact.active)return contact.Status();
            if(contact.cue!=null)return contact.Mode+" ARMED   /   KC-75\n"+contact.cue;
            return contact.Mode+" ARMED   /   "+(ManualReadout(a)??"WAIT FOR KC-75");
        }
        static string ManualReadout(Aircraft a){
            if(Time.unscaledTime>mapAt && GameManager.playerInput!=null){
                mapAt=Time.unscaledTime+1;
                radial=LiftControl.Mapping(GameManager.playerInput,"Radial Menu");
            }
            var j=Job(a);
            if(j!=null&&j.d==a)j=j.Focus;
            if(FamilyNet.Client && FamilyNet.StatusText(a) is string statusText)return statusText;
            if(!Receiver(a)){
                var u=a.GetComponent<KCTransfer>();
                if(!u)return null;
                if(!u.Paused&&!u.arms[4].Live&&!u.arms.Any(h=>h&&h.Flowing)&&!(j!=null&&j.r))return "KC-75   /   BOOM INOP\nWING HOSES ONLY";
                if(u.Paused || (!u.Commanded && u.Travel<=0 && (j==null||!j.r))){
                    string step=ServiceGate(u,a)??(u.Manual&&!u.Paused?"DEPLOY STATION":"AVAILABLE FOR REFUELING");
                    return $"KC-75   /   {step}\n{radial}   HOLD REFUEL   0.4 S";
                }
                int active=u.arms.Count(h=>h&&h.Flowing);
                string status=u.Commanded&&u.Travel==0?"AWAITING RECEIVER":active>0?$"FLOW {active}/5   {u.Delivered:0} KG":u.Travel>=1?"READY":u.Commanded||!u.Manual?$"DEPLOY {u.Travel*100:0}%":"STOWING";
                string cue=j!=null&&j.r?j.r.definition.code+"   "+(u.Manual&&!u.Commanded?"DEPLOY STATION":!j.clear?(j.hose.Travel<1?"DEPLOYING":!j.Steady?SpeedCue(j.r):"CLEAR VIA REFUEL"):$"{Vector3.Distance(a.transform.position,j.r.transform.position):0} M"):"HOLD 160 M/S";
                return $"KC-75   /   {status}\n{cue}   FUEL {a.GetFuelLevel()*100:0}%";
            }
            if(requests.TryGetValue(a,out var call))return Progress(call.launched,call.until-Time.time,call.waiting);
            if(j!=null&&j.queue.ContainsKey(a))return "REFUEL   /   KC-75\nHOLD FOR SEQUENCE";
            if(Instruments(a,out var u2,out var h,out _,out _)&&h.target==a){
                float bank=-Mathf.Asin(Mathf.Clamp(u2.transform.right.y,-1,1))*Mathf.Rad2Deg;
                if(h.Flowing)return $"CONNECTED   +{h.SessionKg:0} KG   {a.GetFuelLevel()*100:0.0}%\n"+(Mathf.Abs(bank)<2?"MATCH SPEED":$"BANK {(bank<0?"L":"R")} {Mathf.Abs(bank):0}°");
                if(h.Extended){
                    var off=h.MeasureTip(a,h.ProbeTip,out float gap,out float rate,out bool fast);
                    return (h.Boom?"DOOR":"TIP")+$"   X {off.x:+0.0;-0.0;0}   Y {off.y:+0.0;-0.0;0}   GAP {gap:0.0} M\n"+(!h.Boom&&gap<-.16?"FALL BACK":fast?"MATCH SPEED":"CLOSURE")+$" {RefuelSpeed.Relative(rate)}";
                }
            }
            if(j!=null&&j.r==a&&j.d){
                var delta=j.d.transform.position-a.transform.position;
                int bearing=Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,360))%360;
                return $"KC-75   BRG {bearing:000}   {delta.magnitude/1000:0.0} KM\n{j.d.transform.GlobalPosition().y:0} M   {RefuelSpeed.Air(j.d.rb.linearVelocity.magnitude)}   "+(j.clear?Join(a):"STANDBY");
            }
            if(Notice(a) is string msg)return msg;
            return KCPort.Requested(KCPort.Fitted(a))?(JP.MercatorVtol.Receiver.FleetReceiver.Dorsal(a)?"REFUEL   /   DOOR OPEN":"REFUEL   /   PROBE EXTENDED"):JoinHint(a);
        }
    }
}
