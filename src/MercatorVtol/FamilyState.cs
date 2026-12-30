using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Mirage;
using UnityEngine;

namespace JP.MercatorVtol
{
    internal static partial class FamilyNet
    {
        internal sealed class Link
        {
            internal float born=Time.time,command,visual,rackAt,packetAt;
            internal uint serial,lastPose,lastRack,lastFuel,lastStatus;
            internal uint[] hoseSeq;
            internal bool picked,requested;
            internal INetworkPlayer controller;
            internal SprintExhaust[] engines;
            internal float batteryAt;
            internal float orbitAt,orbitOrderAt;
            internal float gauge,accounted,applied,gaugeAt=-10,spacing,stamp,serviceAt;
            internal Aircraft lead,assignment,sampledTanker;
            internal KCHose handoverArm;
            internal Vector3 separation,relativeSpeed;
            internal float sampledAt;
            internal uint lastGauge;
            internal Vector3 reportedTip;
            internal bool tipValid,waitForTrim;
            internal int selection,armIndex;
            internal float assistTime=105;
            internal bool reserved,queued,clear,probe,awaiting,launched,waitingSlot;
            internal float deadline;
        }
        static ConditionalWeakTable<Aircraft,Link> links=new ConditionalWeakTable<Aircraft,Link>();
        internal static Link Track(Aircraft a)=>links.GetOrCreateValue(a);
        static float sampleAt;
        static void ResetState(){links=new ConditionalWeakTable<Aircraft,Link>();sampleAt=0;}
        internal static bool RemotePilot(Aircraft a)=>Online && Host && a && a.Player && Owns(a.Player.Owner,a);
        static Aircraft Resolve(uint id){
            if(id==0||!Manager)return null;
            var world=Host?Manager.Server.World:Manager.Client.World;
            return world.TryGetIdentity(id,out var obj)?obj.GetComponent<Aircraft>():null;
        }
        static SprintExhaust[] Engines(Aircraft a,Link l){
            if(l.engines==null||l.engines.Length!=4)
                l.engines=a.partLookup.Where(p=>p).SelectMany(p=>p.GetComponents<SprintExhaust>()).ToArray();
            return l.engines;
        }
        static Vector2 Angle(SprintExhaust e)=>e?e.Deflection:Vector2.zero;
        static void SampleState(){
            if(Time.time<sampleAt||Time.timeScale<=0||UnitRegistry.allAircraft==null)return;
            sampleAt=Time.time+.08f;
            foreach(var a in UnitRegistry.allAircraft){
                if(!a||!a.definition||a.disabled||!a.Identity||!a.Identity.IsSpawned||!a.rb)continue;
                var key=a.definition.jsonKey;
                if(RemotePilot(a))KCService.SharePatrol(a,Track(a));
                if(KCService.Supported(a))ServiceSample(a,Track(a));
                if(Gunship.IsKey(key)){
                    if(a.LocalSim)SampleBattery(a,Track(a));
                    continue;
                }
                if(key!=Mercator.Key && key!=C75S.Key && !KCService.Supported(a))continue;
                var l=Track(a);
                if(key==Mercator.Key||key==C75S.Key){
                    if(key==Mercator.Key){UpdateRack(a,l);}
                    if(!a.LocalSim){
                        if(l.visual>0 && Time.time>l.visual+.9f){
                            l.visual=0;
                            if(key==Mercator.Key)a.GetComponent<LiftControl>()?.Mirror(0,0,0,Vector3.up);
                            else foreach(var e in Engines(a,l))if(e)e.Pose(Vector2.zero);
                        }
                        continue;
                    }
                    if(key==Mercator.Key){
                        var lift=a.GetComponent<LiftControl>();
                        if(!lift||lift.banks==null)continue;
                        var v=Vector3.up;
                        foreach(var bank in lift.banks)if(bank&&bank.pivots!=null&&bank.pivots.Length>0&&bank.pivots[0]){
                            v=a.transform.InverseTransformDirection(bank.pivots[0].up);break;
                        }
                        if(v.y<.7f)v=Vector3.up;
                        Send(a,new FamilyFrame{op=Op.Lift,x=lift.Opening,y=lift.Lift,z=lift.Reheat,a=v,seq=++l.serial});
                    }else{
                        var e=Engines(a,l);if(e.Length!=4)continue;
                        var p=Angle(e[0]);var q=Angle(e[1]);
                        Send(a,new FamilyFrame{op=Op.Vector,x=p.x,y=p.y,z=q.x,w=q.y,a=Angle(e[2]),b=Angle(e[3]),seq=++l.serial});
                    }
                }
            }
        }
        // Native remote automatic fire can finish one tick early or late.
        // Only align the remote station counters. Never write rounds to a gun,
        // issue a fire event, alter a local magazine or change airbase stocks.
        static void SampleBattery(Aircraft a,Link l){
            if(Time.time<l.batteryAt||a.weaponStations==null)return;
            l.batteryAt=Time.time+.35f;
            var f=new FamilyFrame{op=Op.Battery,seq=++l.serial};
            foreach(var station in a.weaponStations){
                if(station==null||!station.HasTurret())continue;
                if(f.bits==0)f.x=station.Ammo;
                else if(f.bits==1)f.y=station.Ammo;
                else return;
                f.bits++;
            }
            if(f.bits>0)Send(a,f);
        }
        static bool BatteryView(Aircraft a,FamilyFrame f){
            if(!Gunship.IsKey(a.definition.jsonKey)||a.weaponStations==null||f.bits<1||f.bits>2)return false;
            int i=0;
            foreach(var station in a.weaponStations){
                if(station==null||!station.HasTurret())continue;
                float value=i==0?f.x:f.y;
                if(value<0||value>station.FullAmmo||value!=(int)value)return false;
                i++;
            }
            if(i!=f.bits)return false;
            i=0;
            foreach(var station in a.weaponStations){
                if(station==null||!station.HasTurret())continue;
                int n=(int)(i==0?f.x:f.y);
                // Bound the adjustment against the actual remote copies, not
                // against the previous report (no accumulating corrections).
                int rounds=0;
                foreach(var weapon in station.Weapons)if(weapon)rounds+=weapon.ammo;
                if(station.FullAmmo>=100 && Math.Abs(rounds-n)<=6)station.Ammo=n;
                i++;
            }
            return true;
        }
        static bool Pose(Aircraft a,Link l,FamilyFrame f){
            if(a.LocalSim||f.seq<=l.lastPose)return false;
            if(f.op==Op.Lift && a.definition.jsonKey==Mercator.Key && f.x>=0&&f.x<=1&&f.y>=0&&f.y<=5664001&&f.z>=0&&f.z<=1&&f.a.y>.65f&&f.a.sqrMagnitude<1.1f)
                a.GetComponent<LiftControl>().Mirror(f.x,f.y,f.z,f.a);
            else if(f.op==Op.Vector&&a.definition.jsonKey==C75S.Key){
                var e=Engines(a,l);if(e.Length!=4)return false;
                for(int i=0;i<4;i++)if(e[i])e[i].Pose(i==0?new Vector2(f.x,f.y):i==1?new Vector2(f.z,f.w):i==2?(Vector2)f.a:(Vector2)f.b);
            }else if(f.op!=Op.Battery || !BatteryView(a,f))return false;
            l.lastPose=f.seq;l.visual=Time.time;return true;
        }
        internal static void ChooseRack(Aircraft a,AircraftDefinition type){
            int code=Array.IndexOf(DorsalMenu.Types,type.jsonKey)+1;
            if(code<=0)return;
            var l=Track(a);l.selection=code;l.requested=true;
        }
        static void FitRack(Aircraft a,Link l,uint code){
            if(l.picked||Time.time>l.born+12 || !a.Player || a.Player.Aircraft!=a || a.definition.jsonKey!=Mercator.Key ||
               code==0 || code>DorsalMenu.Types.Length || a.GetComponent<DorsalRack>() || a.loadout==null ||
               a.loadout.mounts.Any(m=>m.WeaponMount && m.WeaponMount.jsonKey=="Radar_CJ1"))return;
            var key=DorsalMenu.Types[code-1];
            if(!Encyclopedia.Lookup.TryGetValue(key,out var def)||!(def is AircraftDefinition type))return;
            l.picked=true;l.rackAt=0;
            a.gameObject.AddComponent<DorsalRack>().Load(type);
        }
        static void UpdateRack(Aircraft a,Link l){
            if(l.requested && a.LocalSim && a.Player && a.Player.Aircraft==a){
                if(Host)FitRack(a,l,(uint)l.selection);
                else Send(a,new FamilyFrame{op=Op.RequestRack,bits=(uint)l.selection},true);
                l.requested=false;
            }
            if(!Host||Time.time<l.rackAt || !a.TryGetComponent<DorsalRack>(out var rack))return;
            uint type=rack.Payload?(uint)(Array.IndexOf(DorsalMenu.Types,rack.Payload.jsonKey)+1):0;
            uint flags=type|((uint)rack.Remaining<<8)|(rack.Separating?65536u:0);
            bool changed=l.lastRack!=flags;
            Send(a,new FamilyFrame{op=Op.Rack,seq=++l.serial,bits=flags},changed);
            l.lastRack=flags;l.rackAt=Time.time+.16f;
        }
        static readonly string[] notices={"Rack unavailable","Wait for separation","Stop with landing gear down","Clear space behind ramp","Retract landing gear","Need 150 m AGL and 95 m/s","Level off to launch","Insufficient transfer fuel","Airspace above rack occupied","Separating Q-4D","Launch cancelled","Release unavailable"};
        internal static void RackReply(Aircraft a,string message){
            int index=Array.IndexOf(notices,message);
            Send(a,new FamilyFrame{op=Op.Reply,bits=index<0?99u:(uint)index},true,true);
        }
        static void Intent(Aircraft a,FamilyFrame f){
            var l=Track(a);
            if(l.controller!=a.Player.Owner){
                l.controller=a.Player.Owner;l.lastPose=l.lastGauge=0;l.tipValid=l.waitForTrim=false;l.gaugeAt=-10;l.accounted=0;l.applied=0;
            }
            if(f.op==Op.Lift||f.op==Op.Vector||f.op==Op.Battery){
                if(Time.time<l.packetAt)return;
                l.packetAt=Time.time+.03f;
                if(Pose(a,l,f)){f.seq=++l.serial;Send(a,f);}
                return;
            }
            if(f.op==Op.Gauge){Gauge(a,l,f);return;}
            if(Time.time<l.command)return;
            l.command=Time.time+.12f;
            if(f.op==Op.PatrolOrder&&Time.time>=l.orbitOrderAt){
                l.orbitOrderAt=Time.time+1;
                KCService.RemotePatrol(a,f);
                return;
            }
            if(f.op==Op.RequestRack)FitRack(a,l,f.bits);
            if(f.op==Op.Release&&a.definition.jsonKey==Mercator.Key)a.GetComponent<DorsalRack>()?.ServerRelease();
            if(f.op==Op.Command && KCService.Supported(a))Serve(a,f);
        }
        static void Present(Aircraft a,FamilyFrame f){
            var l=Track(a);
            if(f.op==Op.Lift||f.op==Op.Vector||f.op==Op.Battery){Pose(a,l,f);return;}
            if(f.op==Op.Callout){KCService.ReceiveReply(a,f.bits);return;}
            if(f.op==Op.PatrolStatus&&GameManager.IsLocalAircraft(a)){KCService.ReadPatrol(a,f);return;}
            if(f.op==Op.Reply && a.LocalSim && GameManager.IsLocalAircraft(a)){
                SceneSingleton<AircraftActionsReport>.i?.ReportText("C-75V   "+(f.bits<notices.Length?notices[f.bits]:"Q-4D released"),3);
                return;
            }
            if(f.op==Op.Rack && a.definition.jsonKey==Mercator.Key && f.seq>l.lastRack){
                l.lastRack=f.seq;
                int type=(int)(f.bits&255),n=(int)((f.bits>>8)&255);
                var rack=a.GetComponent<DorsalRack>();
                if(type==0){if(rack)rack.Load(null);return;}
                if(type>DorsalMenu.Types.Length||n>4||!Encyclopedia.Lookup.TryGetValue(DorsalMenu.Types[type-1],out var def))return;
                if(!rack)rack=a.gameObject.AddComponent<DorsalRack>();
                rack.Load((AircraftDefinition)def);rack.Mirror(n,(f.bits&65536)!=0);
                return;
            }
            ServiceView(a,l,f);
        }
    }
}
