using UnityEngine;
using HarmonyLib;

namespace JP.MercatorVtol
{
    // Mixer downstream of ControlsFilter. The native flight controller still
    // owns trim, stability assist, pilot bindings and the aerodynamic surfaces.
    public sealed class SprintFcs : MonoBehaviour
    {
        public const float Cone=20f, Rate=100f;
        public float Light {get;private set;}
        public float WingAuthority {get;private set;}
        public float NormalLoad {get;private set;}
        float nextMass;
        static AccessTools.FieldRef<ControlsFilter.FlyByWire,float> Tuning(string name)
            =>AccessTools.FieldRefAccess<ControlsFilter.FlyByWire,float>(name);
        static readonly AccessTools.FieldRef<ControlsFilter.FlyByWire,float> Limit=Tuning("gLimitPositive"),
            Pitch=Tuning("maxPitchAngularVel"), Roll=Tuning("maxRollAngularVel"),
            Tight=Tuning("rollTightness"), P=Tuning("pFactorFast"), D=Tuning("dFactorFast");
        void Schedule()
        {
            if(Time.fixedTime>=nextMass){
                Light=Mathf.InverseLerp(360000f,230000f,plane.GetMass());
                nextMass=Time.fixedTime+.25f;
            }
            float q=plane.speed*Mathf.Sqrt(Mathf.Clamp(plane.airDensity/1.225f,0,1.5f));
            WingAuthority=Mathf.InverseLerp(38,95,q)*Mathf.InverseLerp(320,185,q)
                *Mathf.Lerp(.58f,1,Light)*(plane.gearDeployed?.40f:1);
            NormalLoad=Vector3.Dot(plane.accel+Vector3.up,transform.up);
        }
        void FixedUpdate(){if(plane && plane.rb)Schedule();}
        internal void BeforeFilter()
        {
            var fb=plane.GetControlsFilter()?.GetFlyByWire();
            if(fb==null || !plane.rb)return;
            Schedule();
            float target=Mathf.Lerp(2.25f,3.75f,Light);
            float reserve=Mathf.InverseLerp(target,target-.96f,NormalLoad);
            float pull=plane.GetInputs().pitch<0?reserve:1;
            Limit(fb)=Mathf.Lerp(.6f,target-1,pull);
            Pitch(fb)=Mathf.Lerp(.16f,.27f,Light)*Mathf.Lerp(.3f,1,pull);
            Roll(fb)=Mathf.Lerp(1.85f,2.8f,Light);
            Tight(fb)=2.1f;
            P(fb)=21f;
            D(fb)=6f;
        }
        public Aircraft plane;
        public Vector3 Center {get;private set;}
        public Vector3 Demand {get;private set;}
        public float Authority {get;private set;}
        double sampleTime=double.NegativeInfinity;

        void Sample()
        {
            double now=Time.fixedTimeAsDouble;
            if(sampleTime==now)return;
            sampleTime=now;
            Demand=default;
            Authority=0;
            if(!plane || !plane.rb || !plane.Ignition || plane.disabled || plane.partLookup==null)return;
            Vector3 center=default;
            if(plane.simplePhysics)
                center=plane.rb.worldCenterOfMass-transform.position;
            else
            {
                float mass=0;
                foreach(var part in plane.partLookup)
                {
                    if(!part || !part.rb || part.IsDetached())continue;
                    mass+=part.rb.mass;
                    center+=part.rb.mass*(part.rb.worldCenterOfMass-transform.position);
                }
                if(!(mass>1000 && mass<1e6f))return;
                center/=mass;
            }
            if(!(center.sqrMagnitude<2500))return;
            Center=transform.InverseTransformDirection(center);
            var inputs=plane.GetInputs();
            var axes=new Vector3(inputs.pitch,inputs.yaw,inputs.roll);
            if(!(axes.sqrMagnitude<100) || !(plane.speed>=0 && plane.speed<270))return;
            Demand=axes;
            Authority=Mathf.InverseLerp(35,75,plane.speed)*Mathf.InverseLerp(270,145,plane.speed)*Mathf.Lerp(.68f,1,Light);
        }

        internal Vector2 Mix(Transform pivot)
        {
            Sample();
            if(Authority<=0)return default;
            Vector3 arm=transform.InverseTransformPoint(pivot.position)-Center;
            // In aircraft space +pitch is nose down, +yaw right, +roll
            // right wing down. Fore and aft engines can straddle the CG.
            float z=Mathf.Clamp(arm.z/2.2f,-1,1);
            float x=Mathf.Clamp(arm.x/17.7f,-1,1);
            float lateral=plane.radarAlt>3?16f*z*Demand.y:0;
            float vertical=-18f*z*Demand.x-11f*x*Demand.z;
            // Cancel the roll moment of a lateral force below the CG.
            // For pure yaw, x*Fy - y*Fx vanishes at each live engine.
            if(Mathf.Abs(arm.x)>1f)vertical+=lateral*(arm.y/arm.x);
            // Keep the exhaust stream clear of the wing on upward travel.
            var request=new Vector2(lateral,Mathf.Max(-10f,vertical));
            return Vector2.ClampMagnitude(request,Cone)*Authority;
        }
    }
}
