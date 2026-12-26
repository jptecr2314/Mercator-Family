using System;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace JP.MercatorVtol
{
    // No hard dependency. Inspect the active family assembly only after BepInEx
    // has loaded its plugins. A legacy standalone store may also provide a probe.
    internal static class KCBridge
    {
        static Type Loaded(string name) => AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(a=>a.GetName().Name==name)?.GetType("Vortex.Buddy.BuddyReceiver");
        internal static readonly Type Receiver=Loaded("VortexConventional")??Loaded("FS20Buddy");
        static readonly Type Ops=Receiver?.Assembly.GetType("Vortex.Buddy.BuddyOps");
        static readonly Type ActionType=Receiver?.Assembly.GetType("Vortex.Buddy.Command");
        static MethodInfo assigned,pod;
        static Func<Aircraft,string> buddyReadout;
        internal static string HudText(Aircraft a){
            if(!Integrated||!KCPort.Existing(a)||KCService.Reserved(a)||KCService.AutoOption(a)==Command.TakeControl)return KCService.Readout(a);
            return buddyReadout(a);
        }
        // Older Vortex versions paint a separate screen overlay. Leave all
        // input, readout and wheel actions intact and replace only that painter.
        static bool PaintBuddy()=>!RefuelHud.Active;
        static FieldInfo offering;
        static PropertyInfo commanded;
        static System.Collections.IDictionary waiting,stack,hold;
        static HashSet<Aircraft> callers;
        static ConfigEntry<bool> receive;
        internal static bool Integrated {get;private set;}
        internal static bool Receive=>receive==null||receive.Value;
        internal static void Install(Harmony harmony){
            if(Ops==null||ActionType==null)return;
            const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
            MethodInfo Get(string name)=>Ops.GetMethod(name,flags);
            object Field(string name)=>Ops.GetField(name,flags)?.GetValue(null);
            assigned=Get("Assigned");pod=Get("Pod");
            if(assigned==null||pod==null||Get("Options")==null||Get("Perform")==null||
               Get("Readout")==null||Get("Candidate")==null||Get("Request")==null)return;
            waiting=Field("waiting") as System.Collections.IDictionary;
            stack=Field("stack") as System.Collections.IDictionary;
            hold=Field("hold") as System.Collections.IDictionary;
            callers=Field("callers") as HashSet<Aircraft>;
            receive=Field("receive") as ConfigEntry<bool>;
            offering=AccessTools.Field(pod.ReturnType,"Offering");
            commanded=AccessTools.Property(pod.ReturnType,"Commanded");
            if(waiting==null||stack==null||hold==null||callers==null||receive==null)return;
            HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(KCBridge),name);
            harmony.Patch(Get("Perform"),prefix:Hook(nameof(Perform)));
            // Buddy also calls Request when cancelling. Route once, at Perform,
            // where the pilot's command still distinguishes request from cancel.
            harmony.Patch(Get("Readout"),postfix:Hook(nameof(Readout)));
            harmony.Patch(Get("Candidate"),prefix:Hook(nameof(Candidate)));
            var options=AccessTools.Method(typeof(KCBridge),nameof(Options)).MakeGenericMethod(ActionType);
            harmony.Patch(Get("Options"),postfix:new HarmonyMethod(options));
            buddyReadout=(Func<Aircraft,string>)Delegate.CreateDelegate(typeof(Func<Aircraft,string>),Get("Readout"));
            var wheel=Receiver.Assembly.GetType("Vortex.Buddy.BuddyWheel");
            var paint=wheel==null?null:AccessTools.DeclaredMethod(wheel,"LateUpdate");
            if(paint!=null&&AccessTools.Field(wheel,"display")!=null)
                harmony.Patch(paint,prefix:Hook(nameof(PaintBuddy)));
            Integrated=true;
            Debug.Log("[Mercator] Vortex REFUEL integration active.");
        }
        internal static bool Occupied(Aircraft a){
            if(!Integrated||!KCPort.Existing(a))return false;
            if(callers.Contains(a)||(bool)assigned.Invoke(null,new object[]{a}))return true;
            var store=pod.Invoke(null,new object[]{a}) as Component;
            if(!store)return false;
            return !KCService.Human(a) || offering?.GetValue(store) is true || commanded?.GetValue(store) is true;
        }
        internal static bool Cooling(Aircraft a)=>Integrated&&hold.Contains(a)&&(float)hold[a]>Time.time;
        internal static void Take(Aircraft a){
            if(!Integrated)return;
            waiting.Remove(a);stack.Remove(a);
        }
        internal static void Release(Aircraft a,float until){
            if(Integrated&&a)hold[a]=until;
        }
        static bool Candidate(Aircraft __0,ref bool __result){
            if(!KCService.ActiveWorld||!KCService.Reserved(__0))return true;
            __result=false;return false;
        }
        static bool Perform(object[] __args){
            var a=(Aircraft)__args[0];
            if(!KCService.LocalPilot(a)&&!FamilyNet.RemotePilot(a))return true;
            string cmd=__args[1].ToString();
            if(cmd=="Request")return !KCService.Reserved(a)&&!KCService.TryRequest(a);
            if(!KCService.Reserved(a)){
                if(cmd=="Cancel"||cmd=="Disconnect"||cmd=="Retract")KCService.Dismiss(a);
                return true;
            }
            if(Enum.TryParse(cmd,out Command value))KCService.Execute(a,value,null);
            return false;
        }
        static void Readout(Aircraft __0,ref string __result){
            if(!KCService.LocalPilot(__0))return;
            if(KCService.Reserved(__0))__result=KCService.Readout(__0);
            else if(callers.Contains(__0)&&__result?.Contains("STANDBY FOR TANKER")==true)
                __result=(KCService.Notice(__0)??"NO KC-75 ASSIGNED")+"\nBUDDY SEARCH / MONITOR FUEL";
            else if(KCService.Notice(__0) is string msg&&string.IsNullOrEmpty(__result))__result=msg;
            else if(string.IsNullOrEmpty(__result)&&!Occupied(__0))__result=KCService.JoinHint(__0);
        }
        static void Options<T>(Aircraft __0,ref IEnumerable<T> __result) where T:struct {
            if((!KCService.LocalPilot(__0)&&!FamilyNet.RemotePilot(__0))||!KCService.Reserved(__0))return;
            __result=KCService.Options(__0).Where(c=>c<=Command.Back).Select(c=>(T)Enum.Parse(typeof(T),c.ToString())).ToArray();
        }
    }
}
