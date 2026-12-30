using System;
using HarmonyLib;
using UnityEngine;
using FBW = ControlsFilter.FlyByWire;

namespace JP.MercatorVtol
{
    // One mixer per X-75. All forces still come from the game's engines and
    // control surfaces. The stock FBW owns rate feedback, trim and its limits.
    public sealed class X75Controls : MonoBehaviour
    {
        [SerializeField] Aircraft plane;
        [SerializeField] Turbofan[] engines;
        [SerializeField] AeroPart[] pods;
        [SerializeField] AeroPart[] tail;
        [SerializeField] AeroPart[] fins;
        Vector3 center;
        float mass, nextSample, pitchBias, yawBias, blend;
        bool simple;
        Vector4 original;
        static AccessTools.FieldRef<FBW,float> Param(string field)=>AccessTools.FieldRefAccess<FBW,float>(field);
        static readonly AccessTools.FieldRef<FBW,float> G=Param("gLimitPositive"), Roll=Param("maxRollAngularVel"),
            Tight=Param("rollTightness"), Yaw=Param("yawTightness"), Lock=Param("lockFactor");

        internal static void Install(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(FBW),"Filter"),
                prefix:new HarmonyMethod(typeof(X75Controls),nameof(Before)),
                postfix:new HarmonyMethod(typeof(X75Controls),nameof(After)));
        }

        internal void Configure(Aircraft a,Turbofan[] fans)
        {
            plane=a;
            engines=fans;
            pods=Array.ConvertAll(fans,f=>f.transform.parent.GetComponent<AeroPart>());
            var controls=a.GetComponent<ControlsFilter>()??a.GetComponentInChildren<ControlsFilter>(true);
            if(!controls)throw new InvalidOperationException("X-75 controls");
            Gunship.Set(controls,"flightAssistName","X-75 Flight Assist");
            Gunship.Set(controls,"flightAssistDefault",true);
            // OnStartClient toggles the serialized flag once on every spawn.
            // Do not re-enable it later if the pilot turns assist off.
            a.flightAssist=false;
            tail=new AeroPart[2];fins=new AeroPart[2];
            foreach(var s in a.GetComponentsInChildren<ControlSurface>(true)){
                var side=s.name.EndsWith("_L",StringComparison.Ordinal)?0:1;
                if(s.name=="elevator_L"||s.name=="elevator_R"){
                    tail[side]=s.GetComponent<AeroPart>();
                    Gunship.Set(s,"servoSpeed",32f);
                }else if(s.name=="rudder_L"||s.name=="rudder_R"){
                    fins[side]=s.GetComponent<AeroPart>();
                    Gunship.Set(s,"servoSpeed",29f);
                }else if(s.name=="aileron_L"||s.name=="aileron_R")Gunship.Set(s,"servoSpeed",31f);
            }
        }

        // Use the actual attached rigidbodies. The simple physics body already
        // contains the merged mass, so never count its parts a second time.
        bool Balance()
        {
            if(simple==plane.simplePhysics && mass>0 && Time.fixedTime<nextSample)return true;
            simple=plane.simplePhysics;
            var origin=transform.position;
            float kg=0;
            Vector3 sum=default;
            if(simple){
                kg=plane.rb.mass;
                sum=(plane.rb.worldCenterOfMass-origin)*kg;
            }else{
                if(plane.partLookup==null)return false;
                foreach(var p in plane.partLookup){
                    if(!p||p.IsDetached()||!p.rb)continue;
                    kg+=p.rb.mass;
                    sum+=(p.rb.worldCenterOfMass-origin)*p.rb.mass;
                }
            }
            if(!(kg>1000&&kg<1e6f&&sum.sqrMagnitude<kg*kg*2500))return false;
            mass=kg;
            center=transform.InverseTransformDirection(sum/kg);
            nextSample=Time.fixedTime+.18f;
            return true;
        }

        static void Before(FBW __instance,Aircraft __0,ControlInputs __1,Vector3 __2,bool __3,out X75Controls __state)
        {
            __state=null;
            if(!X75.Definition||!__0||__0.definition!=X75.Definition||!__0.LocalSim||
                !__0.TryGetComponent<X75Controls>(out var fcs))return;
            if(!__3||!__0.rb||__0.disabled||Lock(__instance)<.99f||!fcs.Balance()){
                fcs.ResetBias();
                return;
            }
            if(fcs.Schedule(__instance,__1,__2))__state=fcs;
        }

        void ResetBias(){pitchBias=yawBias=blend=0;mass=0;}
        void OnDisable()=>ResetBias();

        float AreaLever(AeroPart[] surfaces)
        {
            float capacity=0;
            foreach(var s in surfaces)
                if(s&&!s.IsDetached())capacity+=s.WingArea*Mathf.Max(0,center.z-transform.InverseTransformPoint(s.transform.position).z);
            return capacity;
        }

        bool Schedule(FBW fb,ControlInputs c,Vector3 rates)
        {
            var air=transform.InverseTransformDirection(plane.rb.linearVelocity-plane.GetWindVelocity());
            float v=air.z;
            float q=.5f*plane.airDensity*v*v;
            if(!(v>15&&q>0&&q<300000&&rates.sqrMagnitude<100)){ResetBias();return false;}
            float heavy=Mathf.InverseLerp(180000,370000,mass);
            float speed=Mathf.Sqrt(q/0.6125f);
            float flying=Mathf.InverseLerp(38,78,speed);
            float fast=Mathf.InverseLerp(125,235,speed);
            float approach=plane.gearDeployed?Mathf.InverseLerp(145,90,speed):0;
            float arm=Mathf.Clamp((center.z+22.27f)/19.56f,.86f,1.14f);
            // Keep native pitch integration and yaw damping. Reduce roll sensitivity
            // as weight, pressure and gear deployment increase.
            original=new Vector4(G(fb),Roll(fb),Tight(fb),Yaw(fb));
            G(fb)=Mathf.Lerp(2.65f,2.14f,heavy)*arm*Mathf.Lerp(1,.94f,approach);
            Roll(fb)=Mathf.Lerp(9.2f,7.2f,heavy)*Mathf.Lerp(1,.79f,fast);
            Tight(fb)=Mathf.Lerp(.49f,.57f,heavy);
            Yaw(fb)=Mathf.Lerp(3.3f,4.1f,heavy);
            c.roll*=Mathf.Lerp(1,.82f,approach);
            // Positive local x rate lowers the nose. Fade only further pull
            // near the lift limit, never oppose recovery or erase trim.
            float alpha=Mathf.Atan2(-air.y,v)*Mathf.Rad2Deg;
            float normal=Vector3.Dot(plane.accel+Vector3.up,transform.up);
            if(c.pitch<0){
                float unloading=Mathf.Max(Mathf.InverseLerp(8,12,alpha-rates.x*12),
                    Mathf.InverseLerp(G(fb)-.25f,G(fb)+.35f,normal));
                c.pitch*=Mathf.Lerp(1,.12f,unloading*flying);
                if(approach>0 && plane.radarAlt<4){
                    float deck=Mathf.Asin(Mathf.Clamp(transform.forward.y,-1,1))*Mathf.Rad2Deg-rates.x*17;
                    c.pitch*=Mathf.Lerp(1,.1f,Mathf.InverseLerp(7,10,deck)*approach);
                }
            }

            // Use measured thrust including spool, combustion and engine loss.
            // A high thrust line pitches down. Loss of the left engine yaws left.
            float pitchMoment=0,yawMoment=0;
            for(int i=0;i<engines.Length;i++){
                var e=engines[i];
                if(!e||!pods[i]||pods[i].IsDetached())continue;
                float thrust=e.GetThrust();
                if(!(thrust>0&&thrust<1e6f))continue;
                var p=transform.InverseTransformPoint(e.transform.position);
                pitchMoment+=(p.y-center.y)*thrust;
                yawMoment-=(p.x-center.x)*thrust;
            }
            float pitchArm=AreaLever(tail),yawArm=AreaLever(fins);
            float pressure=Mathf.Max(q,3400);
            float pitch=pitchArm>0?-pitchMoment/(pressure*pitchArm*1.36f):0;
            float yaw=yawArm>0?-yawMoment/(pressure*yawArm*2.25f):0;
            float beta=Mathf.Atan2(air.x,v);
            float dt=Time.fixedDeltaTime;
            blend=Mathf.MoveTowards(blend,1,dt*2);
            pitchBias=Mathf.MoveTowards(pitchBias,Mathf.Clamp(pitch,-.16f,.16f)*flying*blend,.34f*dt);
            yawBias=Mathf.MoveTowards(yawBias,Mathf.Clamp(yaw+beta*1.4f,-.32f,.32f)*flying*blend,.52f*dt);
            return true;
        }

        static void After(FBW __instance,ControlInputs __1,X75Controls __state)
        {
            if(!__state)return;
            var saved=__state.original;
            G(__instance)=saved.x;
            Roll(__instance)=saved.y;
            Tight(__instance)=saved.z;
            Yaw(__instance)=saved.w;
            __1.pitch=Mathf.Clamp(__1.pitch+__state.pitchBias,-1,1);
            __1.yaw=Mathf.Clamp(__1.yaw+__state.yawBias,-1,1);
        }
    }
}
