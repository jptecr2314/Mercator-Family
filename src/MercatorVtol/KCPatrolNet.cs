using System;
using System.Linq;
using UnityEngine;

namespace JP.MercatorVtol {
    internal static partial class KCService {
        static readonly string[] results={"","LAUNCH ACCEPTED","ORBIT UPDATED","RETURN REQUESTED","CHECK FLIGHT PROFILE",
            "MOVE ORBIT INSIDE MAP","NO SPARE AIRFRAME","NO FREE AI SLOT","NO AVAILABLE AIRBASE","AI DISPATCH OFF",
            "ALREADY RETURNING","NO ACTIVE ORBIT","ORBIT OWNED BY ANOTHER PILOT","MODEL UNAVAILABLE","HOST UNAVAILABLE","WAITING FOR AI SLOT","REQUEST CANCELLED"};
        static Plan Lookup(FactionHQ hq,bool turbo)=>stations.FirstOrDefault(p=>p.hq==hq&&p.model==(turbo?KC75.TurboDefinition:KC75.Definition));
        static FamilyFrame Snapshot(FactionHQ hq,bool turbo){
            var p=Lookup(hq,turbo);
            var f=new FamilyFrame{op=Op.PatrolStatus,bits=turbo?1u:0u};
            if(p==null)return f;
            var a=p.tanker;
            f.bits|=(uint)p.state<<4 | (p.turn<0?2u:0) | (p.returning?4u:0);
            f.x=p.center.x;f.y=p.center.y;f.z=p.center.z;f.w=p.radius;
            f.a=new Vector3(p.speed,a?a.GetFuelQuantity()/1000:0,a?a.speed:0);
            if(a){
                var pos=a.transform.GlobalPosition().AsVector3();
                f.b=pos*.01f;
                f.other=1;
            }
            return f;
        }
        internal static void SharePatrol(Aircraft a,FamilyNet.Link l){
            if(Time.time<l.orbitAt||!a.NetworkHQ)return;
            l.orbitAt=Time.time+1;
            FamilyNet.Send(a,Snapshot(a.NetworkHQ,false),false,true);
            FamilyNet.Send(a,Snapshot(a.NetworkHQ,true),false,true);
        }
        internal static void RemotePatrol(Aircraft a,FamilyFrame f){
            if(!FamilyNet.RemotePilot(a)||!a.NetworkHQ||f.bits>7||!ActiveWorld)return;
            bool turbo=(f.bits&1)!=0;
            var p=Lookup(a.NetworkHQ,turbo);
            string result;
            if(p!=null&&(!p.remote||(p.requester!=a&&FamilyNet.RemotePilot(p.requester))))
                result="ORBIT OWNED BY ANOTHER PILOT";
            else {
                result=Order(a.NetworkHQ,turbo,new Vector3(f.x,f.y,f.z),f.w,f.a.x,(f.bits&2)!=0?-1:1,(f.bits&4)!=0);
                if(result=="LAUNCH ACCEPTED"||result=="ORBIT UPDATED"||result=="WAITING FOR AI SLOT"){
                    var owner=Lookup(a.NetworkHQ,turbo);owner.remote=true;owner.requester=a;
                }
            }
            var reply=Snapshot(a.NetworkHQ,turbo);
            reply.seq=(uint)Math.Max(0,Array.IndexOf(results,result));
            FamilyNet.Send(a,reply,true,true);
        }
        static readonly FamilyFrame[] reports=new FamilyFrame[2];
        static readonly float[] reportTimes=new float[2];
        internal static void ReadPatrol(Aircraft a,FamilyFrame f){
            if(!a.NetworkHQ||a.NetworkHQ!=mapHQ)return;
            int i=(int)(f.bits&1);
            reports[i]=f;reportTimes[i]=Time.time+4;
            if(f.seq>0&&f.seq<results.Length&&prop==(i==1)){
                if(f.seq<=3||results[f.seq]=="WAITING FOR AI SLOT"||results[f.seq]=="REQUEST CANCELLED")dirty=false;
                Feedback(results[f.seq]);
            }
        }
        static FamilyFrame CurrentReport(){
            if(FamilyNet.Authority)return Snapshot(mapHQ,prop);
            int i=prop?1:0;
            return reportTimes[i]>Time.time?reports[i]:default;
        }
    }
}
