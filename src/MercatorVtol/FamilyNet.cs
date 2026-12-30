using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using Mirage;
using Mirage.Serialization;
using NuclearOption.Networking;
using NuclearOption.Networking.Authentication;
using UnityEngine;

namespace JP.MercatorVtol
{
    internal enum Op:byte { Hello=1, Welcome, Lift, Vector, Rack, RequestRack, Release, Command, Gauge, Hose, Fuel, Status, Probe, Reply, Battery, Callout, PatrolOrder, PatrolStatus }
    internal struct FamilyFrame
    {
        internal Op op;
        internal uint id,other,seq,bits;
        internal float x,y,z,w;
        internal Vector3 a,b;
        internal byte[] manifest;
        internal static void Write(NetworkWriter writer,FamilyFrame f){
            writer.WriteByte((byte)f.op);
            if(f.op==Op.Hello || f.op==Op.Welcome){writer.WriteBytes(f.manifest,0,32);return;}
            writer.WriteUInt32(f.id);writer.WriteUInt32(f.other);writer.WriteUInt32(f.seq);writer.WriteUInt32(f.bits);
            writer.WriteSingle(f.x);writer.WriteSingle(f.y);writer.WriteSingle(f.z);writer.WriteSingle(f.w);
            writer.WriteSingle(f.a.x);writer.WriteSingle(f.a.y);writer.WriteSingle(f.a.z);
            writer.WriteSingle(f.b.x);writer.WriteSingle(f.b.y);writer.WriteSingle(f.b.z);
        }
        internal static FamilyFrame Read(NetworkReader r){
            if(!r.CanReadBytes(1))return default;
            var f=new FamilyFrame{op=(Op)r.ReadByte()};
            if(f.op==Op.Hello || f.op==Op.Welcome){
                if(!r.CanReadBytes(32))return default;
                f.manifest=new byte[32];r.ReadBytes(f.manifest,0,32);return f;
            }
            if(!r.CanReadBytes(56))return default;
            f.id=r.ReadUInt32();f.other=r.ReadUInt32();f.seq=r.ReadUInt32();f.bits=r.ReadUInt32();
            f.x=r.ReadSingle();f.y=r.ReadSingle();f.z=r.ReadSingle();f.w=r.ReadSingle();
            f.a=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            f.b=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            return f;
        }
        internal bool Valid=>Mathf.Abs(x)<=1000000 && Mathf.Abs(y)<=(op==Op.Lift?5664001f:1000000f) && Mathf.Abs(z)<=1000000 &&
            Mathf.Abs(w)<=1000000 && a.sqrMagnitude<=1e8f && b.sqrMagnitude<=1e8f;
    }

    // Gate only admission to the game, after Mirage's own authenticated event.
    // A mod handshake never substitutes for Steam, password or game validation.
    internal static partial class FamilyNet
    {
        static readonly Dictionary<INetworkPlayer,float> waiting=new Dictionary<INetworkPlayer,float>();
        static readonly HashSet<INetworkPlayer> admitted=new HashSet<INetworkPlayer>();
        static INetworkPlayer pending,remote;
        static float until;
        static MessageHandler serverHandler,clientHandler;
        static ConfigEntry<bool> allow;
        static NetworkManagerNuclearOption Manager=>NetworkManagerNuclearOption.i;
        internal static bool Host=>Manager && Manager.Server!=null && Manager.Server.Active && Manager.Server.Listening;
        internal static bool Client=>remote!=null && remote.IsConnected && remote.IsAuthenticated && Manager && Manager.Client.Player==remote;
        internal static bool Online=>GameManager.gameState==GameState.Multiplayer && allow.Value && (Host||Client);
        internal static bool Flying=>GameManager.gameState==GameState.SinglePlayer||Online;
        internal static bool Authority=>!Online||Host;
        static bool Accepted(INetworkPlayer p)=>p!=null&&p.IsConnected&&p.IsAuthenticated&&admitted.Contains(p);
        static readonly System.Reflection.FieldInfo Observers=AccessTools.Field(typeof(NetworkIdentity),"observers");

        internal static void Install(Harmony h,ConfigFile config){
            allow=config.Bind("Multiplayer","Matching sessions",true,"Require this Mercator build on the host and all players. Disable the plugin to join unmodded servers.");
            int code=MessagePacker.GetId<FamilyFrame>();
            if(MessagePacker.MessageTypes.TryGetValue(code,out var prior) && prior!=typeof(FamilyFrame))
                throw new InvalidOperationException("Mercator network message ID collision");
            Writer<FamilyFrame>.Write=FamilyFrame.Write;Reader<FamilyFrame>.Read=FamilyFrame.Read;
            if(prior==null)MessagePacker.RegisterMessage<FamilyFrame>();
            var manager=typeof(NetworkManagerNuclearOption);
            var auth=typeof(NetworkAuthenticatorNuclearOption);
            HarmonyMethod Gate(string n)=>new HarmonyMethod(typeof(FamilyNet),n){priority=Priority.First};
            h.Patch(AccessTools.Method(manager,"OnServerAuthenticated"),prefix:Gate(nameof(CheckServer)));
            h.Patch(AccessTools.Method(manager,"OnClientAuthenticated"),prefix:Gate(nameof(CheckClient)));
            h.Patch(AccessTools.Method(manager,"SendLoadMapMessageOne"),prefix:Gate(nameof(ReadyForMap)));
            h.Patch(AccessTools.Method(manager,"SendLoadMapMessageAll"),prefix:Gate(nameof(Broadcast)));
            h.Patch(AccessTools.Method(auth,"OnServerDisconnected"),postfix:Gate(nameof(Left)));
            h.Patch(AccessTools.Method(auth,"OnClientDisconnected"),postfix:Gate(nameof(EndClient)));
            h.Patch(AccessTools.Method(auth,"OnStopServer"),postfix:Gate(nameof(EndHost)));
        }
        static byte[] Signature(){
            if(!Gunship.Definition || !Gunship.JetDefinition || !KC75.Definition || !KC75.TurboDefinition || !C75S.Definition || !Bomber.Definition || !X75.Definition || !Encyclopedia.Lookup.ContainsKey(Mercator.Key))return null;
            var b=new StringBuilder("Mercator/1/");
            b.Append(typeof(Mercator).Assembly.ManifestModule.ModuleVersionId);
            b.Append("|stock=").Append(MercatorStock.Shared);
            foreach(var p in BepInEx.Bootstrap.Chainloader.PluginInfos.OrderBy(x=>x.Key,StringComparer.Ordinal)){
                if(!p.Value.Instance)continue;
                string name=p.Value.Instance.GetType().Assembly.GetName().Name;
                if(name.StartsWith("Kr67",StringComparison.OrdinalIgnoreCase)||name.StartsWith("Krb67",StringComparison.OrdinalIgnoreCase)||
                   p.Key=="fs20vortexfamily" || p.Key=="com.nikkorap.blueprinter")
                    b.Append('|').Append(p.Key).Append(p.Value.Instance.GetType().Assembly.ManifestModule.ModuleVersionId);
            }
            foreach(var k in KC75.Family.OrderBy(s=>s,StringComparer.Ordinal))b.Append('/').Append(k);
            foreach(var item in Encyclopedia.Lookup.OrderBy(pair=>pair.Key,StringComparer.Ordinal)){
                if(!(item.Value is AircraftDefinition d) || !d.unitPrefab)continue;
                b.Append(';').Append(item.Key).Append('=').Append(((INetworkDefinition)d).LookupIndex);
                if(d.unitPrefab.TryGetComponent<NetworkIdentity>(out var identity))b.Append(':').Append(identity.PrefabHash);
            }
            foreach(var m in Encyclopedia.WeaponLookup.OrderBy(p=>p.Key,StringComparer.Ordinal))
                if(m.Key==PointDefense.Key||m.Key==PointDefense.HeavyKey||m.Key.StartsWith("JP_AC75_",StringComparison.Ordinal)||m.Key.StartsWith("JP_B75_",StringComparison.Ordinal))b.Append('/').Append(m.Key).Append(m.Value.ammo);
            using var sha=SHA256.Create();
            return sha.ComputeHash(Encoding.UTF8.GetBytes(b.ToString()));
        }
        static void Register(MessageHandler handler,bool server){
            if((server?serverHandler:clientHandler)==handler)return;
            if(server){handler.RegisterHandler<FamilyFrame>(ReceiveServer,allowUnauthenticated:false);serverHandler=handler;}
            else{handler.RegisterHandler<FamilyFrame>(ReceiveClient,allowUnauthenticated:false);clientHandler=handler;}
        }
        static void Reject(INetworkPlayer p,string why){
            Debug.LogWarning("[Mercator] Connection refused: "+why);
            waiting.Remove(p);admitted.Remove(p);
            if(p==pending)pending=null;
            if(p.IsConnected)p.Disconnect();
        }
        static bool CheckServer(NetworkManagerNuclearOption __instance,INetworkPlayer __0){
            if(__0.IsHost||!__instance.Server.Listening||Accepted(__0))return true;
            if(!__0.IsAuthenticated||!allow.Value){Reject(__0,"matching sessions disabled");return false;}
            Register(__instance.Server.MessageHandler,true);
            if(!waiting.ContainsKey(__0))waiting.Add(__0,Time.realtimeSinceStartup+18);
            return false;
        }
        static bool CheckClient(NetworkManagerNuclearOption __instance,INetworkPlayer __0){
            if(__0.IsHost||__0==remote)return true;
            if(!__0.IsAuthenticated||!allow.Value){Reject(__0,"matching sessions disabled");return false;}
            if(__0==pending)return false;
            Register(__instance.Client.MessageHandler,false);
            var digest=Signature();
            if(digest==null){Reject(__0,"aircraft missing");return false;}
            pending=__0;until=Time.realtimeSinceStartup+18;
            __0.Send(new FamilyFrame{op=Op.Hello,manifest=digest},Channel.Reliable);
            return false;
        }
        static void ReceiveServer(INetworkPlayer p,FamilyFrame f){
            if(!Host||p.IsHost||!p.IsAuthenticated)return;
            if(waiting.ContainsKey(p)){
                var digest=Signature();
                if(f.op!=Op.Hello || digest==null||f.manifest==null||!digest.SequenceEqual(f.manifest)){
                    Reject(p,"different aircraft builds or registry");return;
                }
                waiting.Remove(p);admitted.Add(p);
                p.Send(new FamilyFrame{op=Op.Welcome,manifest=digest},Channel.Reliable);
                Debug.Log("[Mercator] Matching client admitted");
                AccessTools.Method(typeof(NetworkManagerNuclearOption),"OnServerAuthenticated").Invoke(Manager,new object[]{p});
                return;
            }
            if(!Online||!Accepted(p)||!f.Valid || !Manager.Server.World.TryGetIdentity(f.id,out var obj))return;
            var craft=obj.GetComponent<Aircraft>();
            if(!Owns(p,craft))return;
            Intent(craft,f);
        }
        internal static bool Owns(INetworkPlayer p,Aircraft a)=>Accepted(p) && a && !a.LocalSim && !a.disabled && a.Player &&
            a.Player.Owner==p && a.Player.Aircraft==a && a.pilots!=null && a.pilots.Length>0 && a.pilots[0] && !a.pilots[0].dead && !a.pilots[0].ejected;
        static void ReceiveClient(INetworkPlayer p,FamilyFrame f){
            if(!p.IsAuthenticated||Manager.Client.Player!=p)return;
            if(p==pending){
                var digest=Signature();
                if(f.op!=Op.Welcome||digest==null||f.manifest==null||!digest.SequenceEqual(f.manifest)){Reject(p,"server mismatch");return;}
                remote=p;pending=null;Debug.Log("[Mercator] Matching host accepted");
                AccessTools.Method(typeof(NetworkManagerNuclearOption),"OnClientAuthenticated").Invoke(Manager,new object[]{p});
                return;
            }
            if(!Online||p!=remote||!f.Valid||!Manager.Client.World.TryGetIdentity(f.id,out var obj))return;
            var craft=obj.GetComponent<Aircraft>();
            if(craft&&!craft.disabled)Present(craft,f);
        }
        static bool ReadyForMap(INetworkPlayer __0)=>__0.IsHost||!Host||Accepted(__0);
        static bool Broadcast(NetworkManagerNuclearOption __instance){
            if(!Host||waiting.Count==0)return true;
            foreach(var p in __instance.Server.AuthenticatedPlayers)
                if(!p.IsHost && Accepted(p))__instance.SendLoadMapMessageOne(p);
            return false;
        }
        static void Left(INetworkPlayer __0){waiting.Remove(__0);admitted.Remove(__0);}
        static void EndClient(){pending=remote=null;clientHandler=null;ResetState();}
        static void EndHost(){waiting.Clear();admitted.Clear();serverHandler=null;ResetState();}
        internal static void Tick(){
            float now=Time.realtimeSinceStartup;
            if(pending!=null&&now>until)Reject(pending,"no Mercator server response");
            if(waiting.Count!=0)foreach(var p in waiting.Where(e=>now>e.Value).Select(e=>e.Key).ToArray())Reject(p,"no Mercator client response");
            if(Online)SampleState();
        }
        internal static void Send(Aircraft a,FamilyFrame f,bool reliable=false,bool ownerOnly=false){
            if(!Online || !a || !a.Identity || !a.Identity.IsSpawned)return;
            f.id=a.NetId;
            var ch=reliable?Channel.Reliable:Channel.Unreliable;
            if(Host){
                if(ownerOnly){if(a.Player && Owns(a.Player.Owner,a))a.Player.Owner.Send(f,ch);return;}
                foreach(var p in (HashSet<INetworkPlayer>)Observers.GetValue(a.Identity))
                    if(Accepted(p))p.Send(f,ch);
            }else if(Client&&a.LocalSim&&GameManager.IsLocalAircraft(a))Manager.Client.Send(f,ch);
        }
    }
}
