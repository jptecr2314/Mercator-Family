using System.Linq;
using UnityEngine;

namespace JP.MercatorVtol
{
    public sealed partial class LiftControl
    {
        enum Assist { Off, Hold, Approach, Settle, Parked }
        Assist phase;
        bool feldspar;
        Vector3 anchor, heading;
        float cut, distance, height, checkIn;
        LandingGear[] gear;
        // Datum-relative metres in Free Flight, Ignus. Always verify the actual static surface.
        static readonly Vector3 Pad=new Vector3(-4955.164f,312.333f,3122.972f);
        static readonly Vector3 Inbound=Quaternion.Euler(0,132.06f,0)*Vector3.forward;
        static readonly Vector3 PadHeading=Quaternion.Euler(0,140,0)*Vector3.forward;
        static readonly Vector3[] Feet={
            new Vector3(0,0,17.15f),new Vector3(-4.932f,0,-4.65f),new Vector3(4.932f,0,-4.65f),
            new Vector3(-4.932f,0,-1.49f),new Vector3(4.932f,0,-1.49f)
        };
        static Vector3 Level(Vector3 v)=>new Vector3(v.x,0,v.z);
        Vector3 Here=>transform.position-Datum.originPosition;
        public bool Assisting=>phase!=Assist.Off;
        public bool Parked=>phase==Assist.Parked;
        string AssistLabel=>phase==Assist.Hold?"FCS   AUTO HOVER":Parked?"FCS   LANDED":
            phase==Assist.Settle?"FCS   SETTLING":feldspar?"FCS   FELDSPAR":"FCS   VERTICAL LAND";
        string Guidance=>Parked?"Idle throttle, then exit VTOL":phase==Assist.Hold?$"Hold   {distance:F1} m   /   {Here.y:F1} m ASL":
            $"Offset {distance:F2} m    Height {height:F1} m";
        void CancelAssist(){brakeArmed=false;phase=Assist.Off;feldspar=false;cut=0;}
        void HoldHere()
        {
            CancelAssist();
            anchor=Here;
            heading=Level(transform.forward).normalized;
            phase=Assist.Hold;
            distance=0;
        }

        public string SwitchAssist(bool land)
        {
            if(!Hover || Manual || spool<.98f || !plane.Ignition)return "Select AUTO VTOL and wait for jets";
            if(Parked)return "Idle throttle, then exit VTOL";
            if(phase==Assist.Approach || phase==Assist.Settle){HoldHere();return Mode;}
            if(Assisting && !land){CancelAssist();return Mode;}
            if(Mathf.Abs(plane.GetInputs().throttle-.60f)>.045f)return "Set throttle to 60%";
            if(Level(Velocity).magnitude>4 || Mathf.Abs(Velocity.y)>2 || transform.up.y<.99f)return "Stabilize in hover first";
            if(!land){HoldHere();return Mode;}
            if(plane.gearState!=LandingGear.GearState.LockedExtended)return "Lower landing gear";
            gear=plane.partLookup.Where(p=>p && !p.IsDetached()).SelectMany(p=>p.GetComponentsInChildren<LandingGear>(true)).Distinct().ToArray();
            if(gear.Length!=Feet.Length || gear.Any(g=>!g.isActiveAndEnabled))return "Check landing gear";
            Vector3 pos=Here, dir=Level(transform.forward).normalized, goal=pos;
            bool near=Level(pos-Pad).magnitude<100 && Mathf.Abs(pos.y-Pad.y)<160 && Deck(Pad,true);
            if(near)
            {
                var toPad=Pad-pos;
                if(Vector3.Dot(toPad,Inbound)<4 || Mathf.Abs(Vector3.Dot(toPad,Vector3.Cross(Vector3.up,Inbound)))>22 ||
                    Vector3.Angle(dir,PadHeading)>22)return "Feldspar: approach from NW, HDG 140";
                dir=PadHeading;
                goal=Pad-dir*5.56f;
            }
            else
            {
                if(!Physics.Raycast(transform.position,Vector3.down,out var ground,110,PhysicsLayers.StaticsMask,QueryTriggerInteraction.Ignore))
                    return "No fixed surface below";
                goal.y=ground.point.y-Datum.originPosition.y;
            }
            if(pos.y-goal.y<7 || pos.y-goal.y>105)return "Start 7-105 m above the deck";
            if(!Supported(goal,dir,near))return "Uneven or missing wheel support";
            heading=dir;
            anchor=goal;
            feldspar=near;
            phase=Assist.Approach;
            cut=checkIn=0;
            return Mode;
        }

        static bool Deck(Vector3 point,bool tower)
        {
            return Physics.Raycast(point+Datum.originPosition+Vector3.up*4,Vector3.down,out var hit,5,PhysicsLayers.StaticsMask,QueryTriggerInteraction.Ignore)
                && Mathf.Abs(hit.distance-4)<.15f && hit.normal.y>.998f && (!tower || hit.collider.name=="highrise_unique7");
        }
        static bool Supported(Vector3 goal,Vector3 dir,bool tower)
        {
            var rot=Quaternion.LookRotation(dir);
            foreach(var foot in Feet)if(!Deck(goal+rot*foot,tower))return false;
            return true;
        }

        static float Fine(float v)=>Mathf.Sign(v)*Mathf.InverseLerp(.095f,1,Mathf.Abs(v));
        void Guide(Quaternion flat,float dt,float throttle,ref Vector3 axes,ref float pitch,ref float climb,ref Vector3 target,ref float support)
        {
            if(!Hover || Manual || !plane.Ignition || plane.GetFuelQuantity()<=0){CancelAssist();return;}
            if(Parked){support=0;axes=Vector3.zero;pitch=climb=0;return;}
            bool landing=phase!=Assist.Hold;
            if(throttle>.77f || throttle<.46f){CancelAssist();return;}
            if(landing && (axes.sqrMagnitude>.09f || Mathf.Abs(throttle-.60f)>.075f ||
               plane.gearState!=LandingGear.GearState.LockedExtended || gear.Any(g=>!g || !g.isActiveAndEnabled)))
            {
                HoldHere();
                landing=false;
            }
            Vector3 pos=Here;
            float maxSpeed=5.8f;
            if(landing && (checkIn-=dt)<=0)
            {
                checkIn=.20f;
                if(!Supported(anchor,heading,feldspar))
                {
                    HoldHere();
                    landing=false;
                }
            }
            if(!landing)
            {
                // Stick walks the reference, release to hold. Limit lead on saturated jets.
                heading=Quaternion.AngleAxis(Fine(axes.y)*12*dt,Vector3.up)*heading;
                anchor+=flat*new Vector3(Fine(axes.z),0,Fine(axes.x))*dt*2.4f;
                anchor.y+=Mathf.Sign(throttle-.60f)*Mathf.InverseLerp(.035f,.14f,Mathf.Abs(throttle-.60f))*dt*1.8f;
                anchor=pos+Vector3.ClampMagnitude(anchor-pos,5);
                climb=Mathf.Clamp((anchor.y-pos.y)*.66f,-1.9f,1.9f);
            }
            float yaw=Vector3.SignedAngle(flat*Vector3.forward,heading,Vector3.up);
            axes=new Vector3(0,Mathf.Clamp(yaw*.085f,-1,1),0);
            pitch=0;
            var delta=Level(anchor-pos);
            distance=delta.magnitude;
            height=pos.y-anchor.y-plane.definition.spawnOffset.y;
            if(landing)
            {
                float speed=Level(Velocity).magnitude;
                bool centered=distance<.16f && speed<.12f && Mathf.Abs(yaw)<1.2f;
                // Avoid braking horizontally and flaring at the same time with a full hold.
                // Keep five metres of gear clearance until the position loop settles.
                float floor=centered || phase==Assist.Settle ? -1f : 5f;
                climb=Mathf.Clamp((floor-height)*.52f,-Mathf.Clamp(.32f+height*.18f,.32f,3.6f),1.4f);
                if(height<2.5f) pitch=.014f*Mathf.InverseLerp(2.5f,.7f,height);
                int onDeck=0;
                foreach(var g in gear)if(g.WeightOnWheel(.005f))onDeck++;
                if(height<.45f && onDeck>=2 && distance<.27f)phase=Assist.Settle;
                if(phase==Assist.Settle)
                {
                    if(height>.55f || distance>.32f || onDeck==0){HoldHere();climb=0;return;}
                    // Three struts load first. The second main pair settles as the jets unload.
                    cut=Mathf.Min(onDeck>=3?1:.40f,cut+dt*.65f);
                    support=1-cut;
                    if(cut>=1)phase=Assist.Parked;
                }
            }
            target=Quaternion.Inverse(flat)*Vector3.ClampMagnitude(delta*.48f,Mathf.Min(maxSpeed,Mathf.Sqrt(2.4f*distance)));
        }
    }
}
