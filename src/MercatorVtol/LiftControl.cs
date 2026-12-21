using UnityEngine;

namespace JP.MercatorVtol
{
    [DefaultExecutionOrder(-90)]
    public sealed partial class LiftControl : MonoBehaviour
    {
        public Turbofan[] cruise;
        public JetBank[] banks;
        // Experimental static rating in N per dedicated lift engine.
        const float Rating=400000f, WetRating=472000f;
        const float LeverRate=.25f;
        bool reserved,overrideAuto;
        float reheat,manualOutput;
        public float Lever {get;private set;}
        public float Reheat=>reheat;
        public bool Manual=>Lever>0 || overrideAuto;
        public bool ArrowsReserved=>reserved;
        public bool ReserveArrows()=>Latch(Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt),
            Input.GetKey(KeyCode.UpArrow),Input.GetKey(KeyCode.DownArrow));
        internal bool Latch(bool alt,bool up,bool down)
        {
            reserved=(up || down) && (alt || reserved);
            return reserved;
        }
        // Releasing Alt first must not pass a held arrow to the reversers.
        public void Adjust(bool alt,bool up,bool down,float seconds)
        {
            if(!Latch(alt,up,down) || !alt || up==down || seconds<=0 || transition || (up && plane.speed>=115f))return;
            if(Hover && !overrideAuto)TakeManual();
            Lever=Mathf.Clamp01(Lever+(up?1:-1)*LeverRate*seconds);
        }
        Aircraft plane;
        Vector3 stick, rates;
        float pilotTime=-1f, spool, trim, cruisePower=1, fuelDue, fuelClock;
        bool transition;
        public bool Hover {get;private set;}
        public float Opening {get;private set;}
        public float Lift {get;private set;}
        public float Mass {get;private set;}
        public Vector3 Velocity {get;private set;}
        public Vector3 Center {get;private set;}
        public int LiveJets {get;private set;}
        public string Mode => Assisting ? AssistLabel : transition?"TRANSITION":overrideAuto?(Hover?"MANUAL VTOL":"MANUAL LIFT"):Hover?"AUTO VTOL":Manual?"LIFT ASSIST":"CRUISE";
        public void ReadPilot(ControlInputs c)
        {
            stick=new Vector3(c.pitch,c.yaw,c.roll);
            pilotTime=Time.fixedTime;
        }
        void Awake(){plane=GetComponent<Aircraft>();}
        void Update()
        {
            if(!PilotInControl){brakeArmed=false;return;}
            Adjust(Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt),
                   Input.GetKey(KeyCode.UpArrow),Input.GetKey(KeyCode.DownArrow),Mathf.Min(.12f,Time.unscaledDeltaTime));
            ReadBrake(GameManager.playerInput);
        }
        public bool Select(bool vertical)
        {
            if(vertical && plane.speed>145f) return false;
            if(vertical==Hover && !overrideAuto) return true;
            captureOnStable=false;
            CancelAssist();
            overrideAuto=false;Lever=0;manualOutput=0;
            Hover=vertical;
            transition=!vertical && plane.radarAlt>1f && Opening>.5f;
            return true;
        }
        void OnGUI()
        {
            if(!plane || !plane.LocalSim || !GameManager.IsLocalAircraft(plane) || !FamilyNet.Flying) return;
            RefreshBindings();
            bool loaded=TryGetComponent<DorsalRack>(out var rack) && rack.Payload;
            var rect=new Rect(12,Screen.height*.29f,264,(Hover && !Manual?98:75)+(loaded?22:0));
            GUI.Box(rect,Mode+(reheat>0?"   A/B":""));
            bool auto=Hover && !overrideAuto;
            float shown=Mathf.Clamp01(auto ? plane.GetInputs().throttle : transition ? Lift/(JetBank.Total*Rating) : Lever);
            int percent=shown>=1?100:Mathf.Min(99,Mathf.RoundToInt(shown*100));
            GUI.Label(new Rect(rect.x+10,rect.y+19,249,22),
                $"{(auto?"THR":"LIFT")}   {percent}%     {Lift/1000:F0} kN     {Velocity.y:+0.0;-0.0;0.0} m/s");
            Color old=GUI.color;
            GUI.color=new Color(.16f,.20f,.22f,.9f);
            GUI.DrawTexture(new Rect(rect.x+10,rect.y+42,244,5),Texture2D.whiteTexture);
            GUI.color=reheat>0?new Color(1,.58f,.22f):new Color(.49f,.92f,.79f);
            GUI.DrawTexture(new Rect(rect.x+10,rect.y+42,244*shown,5),Texture2D.whiteTexture);
            GUI.color=old;
            GUI.Label(new Rect(rect.x+10,rect.y+49,248,22),Assisting?Guidance:transition?"Accelerate to 115 m/s":
                auto?"Throttle 60% to hover":overrideAuto?$"Alt + Up/Down    Hold {hoverKey}  Auto":
                plane.speed>=115f?"Lift assist below 115 m/s":$"Tap {hoverKey}  Manual    Hold {hoverKey}  VTOL");
            if(loaded)GUI.Label(new Rect(rect.x+10,rect.yMax-25,248,22),rack.Cue);
            if(auto)GUI.Label(new Rect(rect.x+10,rect.y+71,248,22),AssistHint);
        }
        bool Sample()
        {
            var body=plane.rb;
            if(!body || body.isKinematic || plane.partLookup==null) return false;
            Vector3 moment=default, momentum=default, spin=default;
            float m=0;
            if(plane.simplePhysics)
            {
                m=body.mass;
                moment=m*(body.worldCenterOfMass-transform.position);
                momentum=m*body.linearVelocity;
                spin=m*body.angularVelocity;
            }
            else foreach(var part in plane.partLookup)
            {
                if(!part || !part.rb || part.IsDetached()) continue;
                float kg=part.rb.mass;
                m+=kg;
                moment+=(part.rb.worldCenterOfMass-transform.position)*kg;
                momentum+=part.rb.linearVelocity*kg;
                spin+=part.rb.angularVelocity*kg;
            }
            if(!(m>1000 && m<1e6f) || !(moment.sqrMagnitude<1e16f && momentum.sqrMagnitude<1e19f && spin.sqrMagnitude<1e16f)) return false;
            Center=transform.InverseTransformDirection(moment/m);
            Velocity=momentum/m;
            rates=Vector3.Lerp(rates,transform.InverseTransformDirection(spin/m),Time.fixedDeltaTime*14f);
            Mass=m;
            return true;
        }

        internal void Mirror(float open,float force,float hot,Vector3 direction){
            if(!plane||plane.LocalSim||banks==null)return;
            Opening=Mathf.Clamp01(open); Lift=Mathf.Clamp(force,0,JetBank.Total*WetRating);
            reheat=Mathf.Clamp01(hot);
            var dir=transform.TransformDirection(direction.normalized);
            foreach(var bank in banks)if(bank && bank.owner && !bank.owner.IsDetached()){
                bank.SetPose(Opening);
                for(int i=0;i<JetBank.Count;i++)bank.SetEngine(i,Lift/(JetBank.Total*WetRating),dir,reheat);
            }
        }
        void FixedUpdate()
        {
            if(!plane || !plane.LocalSim || !FamilyNet.Flying || !Sample()) return;
            float dt=Time.fixedDeltaTime;
            var inputs=plane.GetInputs();
            float throttle=Mathf.Clamp01(inputs.throttle);
            var axes=Time.fixedTime-pilotTime<.12f ? stick : new Vector3(inputs.pitch,inputs.yaw,inputs.roll);
            float speed=Vector3.Dot(transform.forward,Velocity);
            if(transition && (speed>115f || plane.radarAlt<.4f && speed<5)) transition=false;
            if(speed>115f && !Hover){Lever=0;overrideAuto=false;}
            if(!plane.Ignition || !plane.cockpit || plane.cockpit.IsDetached())
            {
                Lever=0;
                overrideAuto=false;
            }
            manualOutput=Mathf.MoveTowards(manualOutput,Lever,1.5f*dt);
            bool manual=Manual || manualOutput>0;
            bool active=Hover || transition || manual;
            float forwardRequest=Hover?0:manual?Mathf.InverseLerp(.025f,.12f,throttle):1;
            cruisePower=Mathf.MoveTowards(cruisePower,forwardRequest,dt*1.2f);
            foreach(var engine in cruise) if(engine) engine.SetParasiticLoss(engine.staticThrust*1.6f*(1-cruisePower));
            float goal=active?1:0;
            bool closing=Opening>0 && !active;
            Opening=Mathf.MoveTowards(Opening,goal,dt*.63f);
            bool ignition=plane.Ignition && plane.cockpit && !plane.cockpit.IsDetached() && plane.GetFuelQuantity()>0;
            spool=Mathf.MoveTowards(spool,ignition && active && Opening>.35f ? 1 : 0,dt*.52f);
            bool full=manual ? Lever>=1f : Hover && throttle>=1f;
            bool burn=full && ignition && Opening>=.999f && spool>=.98f && (Hover || speed<80);
            reheat=burn?Mathf.MoveTowards(reheat,1f,dt*4):0;
            Lift=0;
            LiveJets=0;
            if(!active && Opening==0){ if(closing)foreach(var pack in banks)if(pack)pack.SetPose(0); trim=0; spool=0; return; }

            // Differential thrust about the current centre of mass. Positive pitch is nose down.
            float forwardTilt=transform.forward.y;
            float bank=transform.right.y;
            var flat=Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized+Vector3.forward*.00001f);
            Vector3 drift=Quaternion.Inverse(flat)*Velocity;
            float slow=Mathf.InverseLerp(95,25,speed);
            float desiredPitch=Hover || manual ? -.115f*axes.x : Mathf.Lerp(.085f,.012f,slow);
            float climb=transition ? 0 : (throttle-.60f)*14+reheat*3.5f;
            if(Mathf.Abs(climb)<.35f) climb=0;
            var assistDrift=Vector3.zero;
            float support=1;
            if(captureOnStable && !Assisting && Hover && !manual && ignition && spool>=.98f &&
                plane.radarAlt>1 && Mathf.Abs(throttle-.60f)<.035f && axes.sqrMagnitude<.02f &&
                Level(Velocity).sqrMagnitude<16 && Mathf.Abs(Velocity.y)<2 && transform.up.y>.99f)
                HoldHere();
            if(Assisting)Guide(flat,dt,throttle,ref axes,ref desiredPitch,ref climb,ref assistDrift,ref support);
            float pitchRate=(forwardTilt-desiredPitch)*1.35f;
            float rollRate=(-bank-.135f*axes.z)*1.45f;
            float pitchCmd=Mathf.Clamp((pitchRate-rates.x)*2.1f,-.30f,.30f);
            float rollCmd=Mathf.Clamp((rollRate-rates.z)*2.2f,-.28f,.28f);
            float yawCmd=Mathf.Clamp((axes.y*.16f-rates.y)*2f,-.16f,.16f);
            float xOffset=Center.x+rollCmd*11f;
            float zOffset=Center.z-JetBank.Z-pitchCmd*11f;
            float err=climb-Velocity.y;
            float fade=Hover?1f:Mathf.InverseLerp(115,80,speed);
            float authority=Mathf.InverseLerp(.08f,.46f,throttle)*fade;
            if(!manual && (Assisting ? support>=1 : plane.radarAlt>1) && spool>.95f) trim=Mathf.Clamp(trim+err*dt*.37f,-9.8f,2.2f);
            else trim=0;
            float collective=Mathf.Clamp((9.81f+trim+1.18f*err)/Mathf.Max(.8f,transform.up.y),0,15)*authority;
            float pressure=Mathf.Clamp(plane.airDensity/1.225f,.1f,1f);
            float maxThrust=Mathf.Lerp(Rating,WetRating,reheat);
            float limit=ignition ? maxThrust*pressure*spool*Mathf.InverseLerp(.7f,1,Opening) : 0;
            float request=!active ? 0 : manual ? manualOutput*limit*fade : Mass*collective*support/JetBank.Total;
            bool hold=Hover || manual && throttle<.025f;
            float longitudinal=hold ? Mathf.Clamp(-drift.z*.11f,-.30f,.16f)*(1-Mathf.Abs(axes.x)) : 0;
            float lateral=Mathf.Clamp(-drift.x*.12f,-.18f,.18f)*(1-Mathf.Abs(axes.z));
            if(Assisting)
            {
                longitudinal=Mathf.Clamp((assistDrift.z-drift.z)*.155f+forwardTilt,-.28f,.19f);
                lateral=Mathf.Clamp((assistDrift.x-drift.x)*.155f+bank,-.18f,.18f);
            }
            foreach(var pack in banks)
            {
                if(!pack || !pack.owner || !pack.owner.rb)continue;
                if(pack.owner.IsDetached())
                {
                    for(int j=0;j<JetBank.Count;j++)pack.SetEngine(j,0,transform.up);
                    continue;
                }
                float side=pack.side;
                float dz=longitudinal-side*yawCmd;
                Vector3 dir=(transform.up+transform.forward*dz+transform.right*lateral).normalized;
                float delivered=0;
                float health=Mathf.Clamp01(pack.owner.hitPoints/65f);
                for(int j=0;j<JetBank.Count;j++)
                {
                    Transform port=pack.exhausts[j];
                    if(!port) continue;
                    float station=JetBank.Station(j);
                    float share=1+side*xOffset/JetBank.X+station*zOffset/JetBank.MeanSquare;
                    float thrust=Mathf.Clamp(request*share,0,limit*health);
                    pack.SetEngine(j,thrust/WetRating,dir,reheat);
                    if(thrust>0)
                    {
                        pack.owner.rb.AddForceAtPosition(dir*thrust,port.position);
                        delivered+=thrust;
                        LiveJets++;
                    }
                }
                Lift+=delivered;
                pack.SetPose(Opening);
            }
            fuelDue+=Lift*dt*Mathf.Lerp(.000018f,.000033f,reheat);
            fuelClock+=dt;
            if(fuelClock>.25f){ if(fuelDue>0) plane.UseFuel(fuelDue); fuelDue=fuelClock=0; }
        }
    }
}
