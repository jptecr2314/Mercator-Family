using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace JP.MercatorVtol
{
    // One controller per side. Keep the donor's moving Fowler carriage,
    // the full-flying tailplane and the native lift transforms.
    public sealed class SprintWing : MonoBehaviour
    {
        public SprintFcs fcs;
        public AeroPart flap,inner,outer,tail;
        public AeroPart[] panels;
        public Transform mixer;
        public Transform[] spoilers;
        public float side;
        public float FlapAngle {get;private set;}
        public float BrakeAngle {get;private set;}
        float native;

        internal static void Install(Aircraft plane,SprintFcs fcs,Harmony harmony)
        {
            var parts=plane.GetComponentsInChildren<AeroPart>(true);
            foreach(string suffix in new[]{"_L","_R"}){
                AeroPart Part(string n)=>parts.Single(p=>p.name==n+suffix);
                var outboard=Part("wing2");
                var brake=outboard.GetComponent<Airbrake>();
                var wing=outboard.gameObject.AddComponent<SprintWing>();
                wing.fcs=fcs;
                wing.side=suffix=="_L"?-1:1;
                wing.flap=Part("flap");
                wing.outer=outboard;
                wing.inner=Part("wing1");
                wing.tail=Part("elevator");
                var pitch=wing.tail.GetComponent<ControlSurface>();
                var roll=Part("aileron").GetComponent<ControlSurface>();
                var yaw=Part("rudder").GetComponent<ControlSurface>();
                Gunship.Set(pitch,"servoSpeed",68f);
                Gunship.Set(pitch,"rollRange",wing.side*6f);
                Gunship.Set(roll,"servoSpeed",98f);
                Gunship.Set(roll,"rollRange",wing.side*30f);
                Gunship.Set(yaw,"servoSpeed",42f);
                wing.spoilers=(Transform[])AccessTools.Field(typeof(Airbrake),"transforms").GetValue(brake);
                if(wing.spoilers.Length!=2)throw new InvalidOperationException("S wing brake count");
                wing.panels=wing.spoilers.Select(h=>h.name.StartsWith("airbrakeHinge_1")?wing.inner:wing.outer).ToArray();
                var surface=wing.flap.LiftNormal;
                if(!surface || surface.name!="flap"+suffix+"_visible" ||
                    !surface.parent.name.StartsWith("flapHinge") || !wing.tail.LiftNormal.name.StartsWith("elevator"))
                    throw new InvalidOperationException("S hinge contract");
                var hinge=new GameObject("C-75S flaperon"+suffix){layer=surface.gameObject.layer}.transform;
                hinge.SetParent(surface.parent,false);
                // Real hinge is below the skin. Add incidence at the leading
                // edge in the moving carriage, without changing its travel.
                hinge.localPosition=new Vector3(0,1.08f,.12f);
                surface.SetParent(hinge,true);
                wing.mixer=hinge;
            }
            harmony.Patch(AccessTools.Method(typeof(Airbrake),"Update"),
                postfix:new HarmonyMethod(typeof(SprintWing),nameof(BlendSpoilers)));
        }

        // The native update sets the absolute resting angle every frame.
        // Blend only the extra travel, never double-count the airbrake.
        static void BlendSpoilers(Airbrake __instance,float ___openAmount,float ___maxAngle)
        {
            if(!__instance.TryGetComponent<SprintWing>(out var wing))return;
            wing.native=___openAmount*___maxAngle;
            float extra=Mathf.Max(0,wing.BrakeAngle-wing.native);
            if(extra<=0)return;
            foreach(var hinge in wing.spoilers)
                if(hinge)hinge.Rotate(extra,0,0,Space.Self);
        }

        void FixedUpdate()
        {
            if(!fcs || !fcs.plane || !mixer)return;
            var plane=fcs.plane;
            bool connected=outer && inner && !outer.IsDetached() && !inner.IsDetached() && !plane.disabled;
            float scale=connected?fcs.WingAuthority:0;
            var c=plane.GetInputs();
            float input=Mathf.Clamp(side*c.roll,-1,1);
            float down=flap && !flap.IsDetached()?Mathf.Max(0,-input)*scale*12:0;
            FlapAngle=Mathf.MoveTowards(FlapAngle,down,55*Time.fixedDeltaTime);
            mixer.localRotation=Quaternion.Euler(-FlapAngle,0,0);
            float demand=Mathf.InverseLerp(.1f,1,input)*scale*33f;
            BrakeAngle=Mathf.MoveTowards(BrakeAngle,demand,105*Time.fixedDeltaTime);
            float extra=Mathf.Max(0,BrakeAngle-native);
            if(!connected || !plane.LocalSim || (extra<=0 && FlapAngle<=0))return;
            // Each panel changes the lift of the strip of wing ahead of
            // the hinge as well as its own normal force. Use effective
            // in-game AeroPart area, not an aircraft-wide torque multiplier.
            for(int i=0;i<spoilers.Length;i++){
                var hinge=spoilers[i];
                var panel=panels[i];
                if(!hinge || !panel || panel.IsDetached())continue;
                var rb=panel.rb;
                if(!rb || rb.isKinematic)continue;
                var at=hinge.position+hinge.parent.forward*1.3f;
                var wind=rb.GetPointVelocity(at)-plane.GetWindVelocity();
                float v=Vector3.Dot(wind,plane.transform.forward);
                if(!(v>0 && v<600))continue;
                float q=.5f*plane.airDensity*v*v;
                float deployed=Mathf.Sin(extra*Mathf.Deg2Rad);
                float flapLift=flap && !flap.IsDetached()?Mathf.Sin(FlapAngle*Mathf.Deg2Rad):0;
                float strip=panel.WingArea*(panel==inner?.76f:.68f);
                float deltaLift=strip*(4.8f*flapLift-2.16f*deployed);
                float drag=8.5f*.38f*deployed+strip*.65f*flapLift*flapLift;
                rb.AddForceAtPosition((panel.transform.up*deltaLift-wind.normalized*drag)*q,at);
            }
        }
    }
}
