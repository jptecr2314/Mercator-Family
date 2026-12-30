using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Player-only orbit assist. The native controls filter, flight model,
    // turret solver and trigger stay in charge. No velocity or pose changes.
    public sealed class FlightPanel : MonoBehaviour
    {
        Aircraft plane;
        Unit target;
        GlobalPosition datum;
        float radius,speed,trim,power,grace,offset;
        static readonly AccessTools.FieldRef<Turret,Vector3> Aim=AccessTools.FieldRefAccess<Turret,Vector3>("aimVector");
        public bool Orbiting=>target && !target.disabled;
        void Awake(){plane=GetComponent<Aircraft>();}
        void OnDisable(){target=null;}
        void Say(string s)=>SceneSingleton<AircraftActionsReport>.i?.ReportText((plane.definition==Gunship.JetDefinition?"AC-75J  ":"AC-75  ")+s,3);
        bool Eligible()=>plane && plane.LocalSim && !plane.disabled && plane.Ignition && plane.rb &&
            plane.radarAlt>200 && plane.speed>85 && plane.gearState==LandingGear.GearState.LockedRetracted &&
            KCService.LocalPilot(plane) && !KCService.ContactOn(plane);
        public void ToggleOrbit(){
            if(target){Cancel();return;}
            if(!Eligible()){Say("Gear up, above 200 m AGL, check speed");return;}
            var manager=plane.weaponManager;
            var list=manager.GetTargetList();
            var pin=manager.currentWeaponStation?.GetStationTarget();
            if(!pin || !list.Contains(pin))pin=list.FirstOrDefault();
            if(!pin || pin.disabled || pin is Aircraft || pin.NetworkHQ==plane.NetworkHQ){Say("Designate a hostile surface target");return;}
            var v=plane.transform.position-pin.transform.position;
            var flat=Vector3.ProjectOnPlane(v,Vector3.up);
            if(flat.magnitude<1000 || flat.magnitude>9000 || v.y<550 ||
               Vector3.Dot(flat.normalized,plane.transform.right)<.45f){Say("Target left, 1-9 km, height 550 m+");return;}
            target=pin;
            datum=plane.transform.GlobalPosition();
            radius=flat.magnitude;
            // Reserve a little bank margin for the aft gun and lead.
            bool ventral=manager.currentWeaponStation?.WeaponInfo?.name?.StartsWith("JP_AC75_LOWER")==true;
            float level=Mathf.Atan2(v.y,radius)*Mathf.Rad2Deg;
            float cap=Mathf.Sqrt(9.81f*radius*Mathf.Tan(Mathf.Clamp(level-(ventral?14f:5f),5,39)*Mathf.Deg2Rad));
            speed=Mathf.Clamp(Mathf.Min(plane.speed,cap),94,165);
            trim=-.18f;power=.38f;offset=0;grace=Time.time+.6f;
            Say($"Left orbit  {radius*.001f:0.0} km  {RefuelSpeed.Air(speed)}");
        }
        void Cancel(){
            target=null;
            if(plane && GameManager.IsLocalAircraft(plane))Say("Orbit off / your controls");
        }
        internal void Fly(){
            if(ReferenceEquals(target,null) || Time.timeScale<=0)return;
            if(!target || target.disabled || !Eligible() || !plane.weaponManager.GetTargetList().Contains(target) ||
                target.NetworkHQ==plane.NetworkHQ){Cancel();return;}
            var c=plane.GetInputs();
            if(Time.time>grace && !RadialMenuMain.IsInUse() &&
               (Mathf.Abs(c.roll)>.58f||Mathf.Abs(c.pitch)>.58f||Mathf.Abs(c.yaw)>.58f||
                GameManager.playerInput?.GetButton("Brake")==true)){Cancel();return;}
            var tr=plane.transform;
            var v=plane.rb.linearVelocity;
            var outward=Vector3.ProjectOnPlane(tr.position-target.transform.position,Vector3.up);
            var tv=target is GroundVehicle vehicle && vehicle.rb?Vector3.ClampMagnitude(vehicle.rb.linearVelocity,35):Vector3.zero;
            float r=outward.magnitude,dr=Vector3.Dot(outward.normalized,v-tv);
            if(r<400 || Mathf.Abs(r-radius)>radius*.7f || tr.up.y<.42f){Cancel();return;}
            float bank=Mathf.Atan2(tr.right.y,tr.up.y)*Mathf.Rad2Deg;
            float demand=Mathf.Atan2(v.sqrMagnitude,radius*9.81f)*Mathf.Rad2Deg;
            // Do not bank the target through the floor while catching a moving
            // centre. Allow shallow lead corrections as the target crosses.
            bool belly=plane.weaponManager.currentWeaponStation?.WeaponInfo?.name?.StartsWith("JP_AC75_LOWER")==true;
            float sight=Mathf.Atan2(tr.position.y-target.transform.position.y,r)*Mathf.Rad2Deg;
            float ceiling=Mathf.Clamp(sight-(belly?13f:3f),18,48);
            if(demand<ceiling && Mathf.Abs(r-radius)<180)
                offset=Mathf.Clamp(offset+(r-radius)*.00085f*Time.fixedDeltaTime,-4,4);
            float adjust=Mathf.Clamp((r-radius)*.034f+dr*.56f+offset,-18,18);
            float h=tr.position.y-datum.ToLocalPosition().y;
            float climb=v.y+Mathf.Clamp(h*.09f,-7,7);
            float dv=speed-v.magnitude;
            trim=Mathf.Clamp(trim+Mathf.Clamp(climb,-4,4)*Time.fixedDeltaTime*.0045f,-.33f,.05f);
            power=Mathf.Clamp(power+Mathf.Clamp(dv,-8,8)*Time.fixedDeltaTime*.009f,.14f,.95f);
            c.roll=Mathf.Clamp((bank-Mathf.Clamp(demand+adjust,-5,ceiling))*.042f,-.52f,.52f);
            c.pitch=Mathf.Clamp(climb*.063f+tr.forward.y*.32f+trim,-.52f,.45f);
            c.throttle=Mathf.Clamp01(power+dv*.076f);
            c.brake=Mathf.Clamp01((-dv-8)*.048f);
            c.yaw=0;
        }
        internal string Cue(){
            var st=plane.weaponManager?.currentWeaponStation;
            string orbit=Orbiting?$"ORB {radius*.001f:0.0}KM {RefuelSpeed.Air(speed)}":null;
            if(st==null||!st.HasTurret()||st.Weapons.Count!=1||!(st.Weapons[0] is Gun gun)||!gun||!gun.info)return orbit;
            var tur=gun.GetComponentInParent<Turret>();
            if(!tur)return orbit;
            var port=gun.GetComponent<PortStop>();
            var lower=gun.GetComponent<LowerBattery>();
            if(!port && !lower)return orbit;
            string station=port?(port.aft?"AFT":"FWD"):(lower.fore?"V-FWD":"V-AFT");
            var track=tur.GetTarget();
            string text=null;
            if(st.Ammo<=0)text="EMPTY";
            else if(lower&&!lower.Clear)text=lower.State;
            else if(st.Reloading || gun.GetReloadProgress()>0)text=gun.info.name==Battery.Rail?"CHARGING":"RELOAD";
            else if(!track || track.disabled)text=gun.info.name==Battery.Nuclear?"MANUAL / DESIGNATE":"DESIGNATE";
            else{
                // Beyond two kilometres the five-second rotary rounds can
                // expire in flight even when the solver reports alignment.
                bool rotary=gun.info.name=="JP_AC75_AUTO30_Info"||gun.info.name=="JP_AC75_LOWER30_Info";
                var aim=Aim(tur);
                if(rotary && (track.transform.position-gun.transform.position).sqrMagnitude>2000f*2000f)
                    text="LONG / CLOSE IN";
                else if(aim.sqrMagnitude<1e-8f)text="ACQUIRING";
                else if(lower && Vector3.Dot(aim.normalized,lower.frame.up)>-.1045f)text="EASE BANK";
                else if(port){
                    text=port.Check(aim) switch{
                        PortStop.Limit.Forward=>"TOO FAR FWD",
                        PortStop.Limit.Behind=>"TOO FAR AFT",
                        PortStop.Limit.High=>"EASE BANK",
                        PortStop.Limit.Low=>"BANK LEFT",
                        PortStop.Limit.Wing=>port.aft?"WING / AIM AFT":"WING / AIM FWD",
                        PortStop.Limit.Corner=>"MOVE ABEAM",
                        PortStop.Limit.Missing=>"CHECK MOUNT",
                        _ when !port.Clear=>"BLOCKED",
                        _=>null
                    };
                }
                if(text==null){
                    float err=tur.GetAimError();
                    text=err>=1?$"TRACK {err:0.0}°":gun.Safety||st.SafetyIsOn(plane)?"SAFE":
                        !st.Ready()?"WAIT":gun.info.name==Battery.Nuclear?"MANUAL / NUC":"ALIGNED";
                }
            }
            return station+" "+gun.info.shortName+" "+st.Ammo+"\n"+text+(orbit!=null?"\n"+orbit:"");
        }
    }
}
