using System.Collections.Generic;
using UnityEngine;

namespace JP.MercatorVtol
{
    internal static partial class KCService
    {
        static Vector3 Flat(Vector3 v)=>Vector3.ProjectOnPlane(v,Vector3.up).normalized;
        // World-space station, independent of floating-origin shifts. A service
        // turn starts tangent to the existing run and keeps its handedness.
        sealed class Station
        {
            const float Radius=10500f;
            readonly Vector2 limits;
            Vector3 center;
            int side;
            float roll;
            public bool Active=>side!=0;
            public Station(){
                var map=UnityEngine.Object.FindFirstObjectByType<MapSettings>();
                if(map&&map.MapSize.x>0&&map.MapSize.y>0)limits=map.MapSize*.5f;
            }
            static Vector3 Position(Aircraft a){
                var p=a.transform.GlobalPosition();
                return new Vector3(p.x,0,p.z);
            }
            float Margin(Vector3 p)=>limits.x<=0?float.PositiveInfinity:
                Mathf.Min(limits.x-Mathf.Abs(p.x),limits.y-Mathf.Abs(p.z));
            public bool NearEdge(Aircraft a){
                var p=Position(a);
                return Margin(p+Flat(a.rb.linearVelocity)*3400)<Radius+2500;
            }
            public bool SafeJoin(Aircraft receiver)=>Margin(Position(receiver))>Radius+3000;
            public void Leave(){side=0;roll=0;}
            public void Begin(Aircraft a){
                if(Active)return;
                var f=Flat(a.rb.linearVelocity);
                if(f.sqrMagnitude<.5f)return;
                var lateral=Vector3.Cross(Vector3.up,f)*Radius;
                // Half of the roll-in distance, including the native pilot's lag.
                var p=Position(a)+f*1350;
                float right=Margin(p+lateral),left=Margin(p-lateral);
                side=right<Radius+2000 && (left>right || (left==right&&Vector3.Dot(p,lateral)>0))?-1:1;
                center=p+lateral*side;
                if(limits.x>0){
                    float x=Mathf.Max(0,limits.x-Radius-1800),z=Mathf.Max(0,limits.y-Radius-1800);
                    center.x=Mathf.Clamp(center.x,-x,x);
                    center.z=Mathf.Clamp(center.z,-z,z);
                }
            }
            public Vector3 Course(Aircraft a,Vector3 f,out float bank){
                var offset=Position(a)-center;
                float radial=offset.magnitude;
                var v=Vector3.ProjectOnPlane(a.rb.linearVelocity,Vector3.up);
                var normal=radial>1?offset/radial:-side*Vector3.Cross(Vector3.up,f);
                float outward=Vector3.Dot(v,normal);
                // Curvature feed-forward plus damping for cross-track error.
                float accel=v.sqrMagnitude/Radius+(radial-Radius)*.00085f+outward*.055f;
                float demand=Mathf.Clamp(Mathf.Atan2(accel,9.81f)*Mathf.Rad2Deg,5,18);
                roll=Mathf.MoveTowards(roll,demand,Time.fixedDeltaTime);
                bank=roll;
                return Quaternion.AngleAxis(side*roll*.15f,Vector3.up)*f;
            }
        }
        sealed class Guide
        {
            float power=.45f;
            Vector3 compensation,previous;
            bool valid;
            readonly HashSet<Rigidbody> bodies=new HashSet<Rigidbody>();
            public void Reset(){power=.45f;valid=false;compensation=Vector3.zero;}
            public void Aim(Aircraft a,Vector3 want,bool close,float bank=55,float matchBank=0,Vector3 feedForward=default,bool contactAssist=false){
                var v=a.rb.linearVelocity;
                var speed=v.magnitude;
                var error=want-v;
                float dv=want.magnitude-speed;
                var direction=want.normalized;
                if(close){
                    bank=Mathf.Clamp(Mathf.Abs(matchBank)*1.14f,3,19);
                    // Lead along the banked wing plane so the turn cue
                    // doesn't become an unintended pitch-up command.
                    direction=Quaternion.AngleAxis(matchBank*.18f,a.transform.up)*direction;
                }
                var goal=a.transform.GlobalPosition()+direction*2500;
                a.autopilot.AutoAim(goal,true,close,false,.65f,bank,false,300,Vector3.zero);
                float dt=Time.fixedDeltaTime;
                power=Mathf.Clamp(power+Mathf.Clamp(dv,-10,10)*dt*.012f,.02f,1);
                var input=a.GetInputs();
                input.throttle=Mathf.Clamp01(power+dv*.085f);
                input.brake=Mathf.Clamp01((-dv-3)*.09f);
                // Limited formation assist. Oppose measured acceleration disturbances;
                // never move a transform, overwrite velocity or skip the latch test.
                if(close&&valid&&Vector3.Dot(v.normalized,direction)>.97f){
                    var accel=(v-previous)/dt;
                    var desired=Vector3.ClampMagnitude(error*3.6f+feedForward,contactAssist?7:5);
                    compensation=Vector3.ClampMagnitude(compensation+(desired-accel)*Mathf.Clamp01(dt*16),contactAssist?14:6);
                    bodies.Clear();
                    bodies.Add(a.rb);
                    foreach(var part in a.GetAllParts())if(part&&part.rb&&!part.IsDetached())bodies.Add(part.rb);
                    foreach(var rb in bodies)if(!rb.isKinematic)rb.AddForce(compensation,ForceMode.Acceleration);
                    power=Mathf.Clamp(power+dt*.04f*Vector3.Dot(compensation,direction),.02f,1);
                }else compensation=Vector3.zero;
                previous=v;valid=true;
            }
        }
    }
}
