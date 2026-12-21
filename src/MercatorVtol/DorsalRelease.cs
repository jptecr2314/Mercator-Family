using NuclearOption.Networking;
using NuclearOption.SavedMission;
using UnityEngine;

namespace JP.MercatorVtol
{
    public sealed partial class DorsalRack
    {
        public int Remaining {get;private set;}
        float hold,readyAt,noticeUntil;
        string notice;
        bool latched;
        Transform separating;
        LiftControl lift;
        public string Cue=>Time.time<noticeUntil?notice:
            Remaining==0&&Payload?$"{Payload.code}   /   Transport only":
            separating?"Q-4D   /   Separating":
            Time.time<readyAt?$"Q-4D   ×{Remaining}   /   Wait {Mathf.CeilToInt(readyAt-Time.time)} s":
            latched?"Release Alt + O to reset":
            $"Q-4D ×{Remaining}   Hold Alt + O  0.5 s   {(plane.IsLanded()?"Unload":"Launch")}";
        void Update()
        {
            if(Remaining==0)return;
            if(!lift)lift=GetComponent<LiftControl>();
            if(!lift || !lift.PilotInControl || plane.disabled){hold=0;return;}
            bool down=(Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt)) && Input.GetKey(KeyCode.O);
            ReadRelease(down,Mathf.Min(.1f,Time.unscaledDeltaTime));
        }
        internal void ReadRelease(bool down,float dt)
        {
            if(!down){latched=false;hold=0;return;}
            if(latched || (hold+=dt)<.5f)return;
            latched=true;
            if(separating)return;
            if(FamilyNet.Client){FamilyNet.Send(plane,new FamilyFrame{op=Op.Release},true);return;}
            Announce(ReleaseOne());
        }
        void Announce(string message)
        {
            notice=message;
            noticeUntil=Time.time+2;
            if(FamilyNet.RemotePilot(plane)){FamilyNet.RackReply(plane,message);return;}
            SceneSingleton<AircraftActionsReport>.i?.ReportText("C-75V   "+notice,3);
        }

        // A parked aircraft needs room for its gear and its unfolded wings.
        // Try alternating pads aft of the ramp. Reject slopes, ledges and traffic.
        bool Park(out Vector3 pos,out Quaternion rotation)
        {
            pos=default;
            rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward,Vector3.up));
            for(int i=0;i<6;i++){
                var pad=transform.position+rotation*new Vector3((i%2==0?-10:10),0,-34-(i/2)*15);
                if(!Physics.Raycast(pad+Vector3.up*4,Vector3.down,out var hit,13,PhysicsLayers.StaticsMask) ||
                    hit.normal.y<.995f)continue;
                bool flat=true;
                for(int j=0;j<4;j++){
                    var corner=hit.point+rotation*new Vector3(j%2==0?-6:6,2,j<2?-5:5);
                    if(!Physics.Raycast(corner,Vector3.down,out var edge,4,PhysicsLayers.StaticsMask) ||
                        Mathf.Abs(hit.point.y-edge.point.y)>.45f){flat=false;break;}
                }
                if(!flat || Physics.CheckBox(hit.point+Vector3.up*2.65f,new Vector3(7,2,5.6f),rotation,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                pos=hit.point+Vector3.up*(Payload.spawnOffset.y+.10f);
                return true;
            }
            return false;
        }

        System.Collections.IEnumerator LiftOff(Transform slot,Vector3 end)
        {
            separating=slot;
            var from=slot.localPosition;
            // Clear the adjacent folded wing vertically before moving outboard.
            for(float t=0;t<1;t+=Time.deltaTime/.85f){
                if(!slot || !Mount || slot.parent!=Mount){separating=null;yield break;}
                float vertical=Mathf.SmoothStep(0,1,t);
                float lateral=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,1,t));
                slot.localPosition=from+new Vector3(end.x*lateral,end.y*vertical,0);
                yield return null;
            }
            separating=null;
            if(!slot || !Mount || slot.parent!=Mount)yield break;
            slot.localPosition=from;
            // Recheck attitude, fuel, ownership and traffic after the animation.
            if(FamilyNet.Authority)Announce(ReleaseOne(true));
        }

        internal bool Separating=>separating;
        internal void ServerRelease(){
            if(!separating && FamilyNet.RemotePilot(plane))Announce(ReleaseOne());
        }
        internal void Mirror(int remaining,bool moving){
            if(!Mount||Remaining<remaining || Payload.jsonKey!=Hammerhead)return;
            while(Remaining>remaining)RemoveFront();
            if(moving && !separating && Remaining>0){
                var index=4-Remaining;
                StartCoroutine(LiftOff(Mount.GetChild(index),new Vector3(index%2==0?-4:4,15,0)));
            }
        }
        void RemoveFront(){
            int index=4-Remaining;
            if(Remaining==1)Load(null);
            else{
                Mount.GetChild(index).gameObject.SetActive(false);
                Remaining--;
                if(FamilyNet.Online && !plane.LocalSim){kg=Remaining*Payload.mass;return;}
                roof.rb.centerOfMass=originalCenter;
                roof.ModifyMass(-Payload.mass);
                kg=Remaining*Payload.mass;
                station=Mount.localPosition;
                for(int j=index+1;j<4;j++)station+=Mount.GetChild(j).localPosition/Remaining;
                Recenter();
            }
        }
        string ReleaseOne(bool commit=false)
        {
            if(!lift)lift=GetComponent<LiftControl>();
            if(Remaining<=0 || !Mount || !Payload || Payload.jsonKey!=Hammerhead || !lift ||
                (!lift.PilotInControl && !FamilyNet.RemotePilot(plane)) || !roof || !roof.rb || plane.disabled || (plane.simplePhysics && plane.LocalSim) ||
                !plane.NetworkHQ || roof.IsDetached() || roof.hitPoints<=0)return "Rack unavailable";
            if(Time.time<readyAt)return "Wait for separation";
            bool parked=plane.IsLanded();
            int index=4-Remaining;
            Vector3 pos,velocity=Vector3.zero;
            Quaternion rotation;
            if(commit && parked)return "Launch cancelled";
            if(parked){
                if(plane.rb.linearVelocity.sqrMagnitude>1 || plane.gearState!=LandingGear.GearState.LockedExtended)
                    return "Stop with landing gear down";
                if(!Park(out pos,out rotation))return "Clear space behind ramp";
            }else{
                if(plane.gearState!=LandingGear.GearState.LockedRetracted)return "Retract landing gear";
                if(plane.radarAlt<150 || Vector3.Dot(plane.rb.linearVelocity,transform.forward)<95)
                    return "Need 150 m AGL and 95 m/s";
                if(transform.up.y<.96f || Mathf.Abs(plane.rb.linearVelocity.y)>12)return "Level off to launch";
                if(plane.GetFuelQuantity()<400 || FamilyNet.AvailableFuel(plane)<400)return "Insufficient transfer fuel";
                // Bring the folded aircraft above the fin before the live wings open.
                float side=index%2==0?-1:1;
                var slot=Mount.GetChild(index);
                var end=new Vector3(side*4,15,0);
                pos=slot.position+transform.TransformDirection(end);
                rotation=transform.rotation;
                velocity=plane.rb.linearVelocity+transform.up*6+transform.right*(side*6)+transform.forward*8;
                if(Physics.CheckBox(pos,new Vector3(7,3,6),rotation,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))return "Airspace above rack occupied";
                if(!commit){StartCoroutine(LiftOff(slot,end));return "Separating Q-4D";}
            }
            var spawner=FindAnyObjectByType<Spawner>();
            if(!spawner)return "Spawner unavailable";
            var load=new Loadout();
            foreach(var set in Payload.unitPrefab.GetComponent<Aircraft>().weaponManager.hardpointSets)
                load.mounts.Add(Loadout.Mount.Empty);
            var craft=spawner.SpawnAircraft(null,Payload.unitPrefab,load,parked?0:.4f,default(LiveryKey),
                pos.ToGlobalPosition(),rotation,velocity,null,plane.NetworkHQ,"Hammerhead "+(index+1),1,.5f);
            if(!craft)return "Release unavailable";
            // Commit once. A second input cannot create a second copy of the same slot.
            readyAt=Time.time+(parked?1:3);
            RemoveFront();
            craft.SetGear(parked);
            craft.SetGear(parked?LandingGear.GearState.LockedExtended:LandingGear.GearState.LockedRetracted);
            if(craft.Ignition==parked)craft.NetworkIgnition=!parked;
            if(!parked){plane.UseFuel(craft.GetFuelQuantity());FamilyNet.Account(plane,-craft.GetFuelQuantity());}
            return (parked?"Unloaded":"Launched")+" Q-4D   /   "+Remaining+" left";
        }
    }
}
