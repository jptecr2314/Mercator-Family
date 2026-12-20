using UnityEngine;

namespace JP.MercatorVtol
{
    public sealed partial class LiftControl
    {
        const string FlightAction="Flight Assist", BrakeAction="Brake";
        bool captureOnStable,brakeArmed;
        float nextBindingRead;
        string hoverKey=FlightAction,brakeKey=BrakeAction;

        internal bool PilotInControl=>plane && plane.LocalSim && GameManager.IsLocalAircraft(plane) &&
            GameManager.gameState==GameState.SinglePlayer && Time.timeScale>0 && GameManager.flightControlsEnabled;
        bool Descending=>phase==Assist.Approach || phase==Assist.Settle;
        string AssistHint=>Parked?$"Idle, hold {hoverKey} to exit":Descending?$"Hold {hoverKey} to abort to hover":
            phase==Assist.Hold?$"Hold {brakeKey} to land    Hold {hoverKey} to exit":$"Hold {hoverKey} to exit VTOL";

        static string Mapping(Rewired.Player player,string action)
        {
            var key=player.controllers.maps.GetFirstElementMapWithAction(Rewired.ControllerType.Keyboard,action,true);
            return key==null || key.keyCode==KeyCode.None || (int)key.modifierKeyFlags!=0 ? action : key.keyCode.ToString();
        }

        void RefreshBindings()
        {
            if(Time.unscaledTime<nextBindingRead || GameManager.playerInput==null)return;
            nextBindingRead=Time.unscaledTime+1;
            hoverKey=Mapping(GameManager.playerInput,FlightAction);
            brakeKey=Mapping(GameManager.playerInput,BrakeAction);
        }

        static void Report(string text)=>SceneSingleton<AircraftActionsReport>.i?.ReportText("C-75V  "+text,4);

        void TakeManual()
        {
            captureOnStable=false;
            CancelAssist();
            overrideAuto=true;
            // Start at the thrust already delivered, including the actuator's
            // filtered output, so switching control does not zero lift for a frame.
            float dry=JetBank.Total*Rating*Mathf.Clamp(plane.airDensity/1.225f,.1f,1f);
            manualOutput=Lever=reheat>0 ? 1 : Mathf.Clamp(Lift/dry,0,.999f);
        }

        internal void ReadTap(Rewired.Player player)
        {
            if(player==null || !player.GetButtonUp(FlightAction) || transition)return;
            if(Parked){Report("Idle, then hold Flight Assist to exit");return;}
            if(Descending){HoldHere();Report(Mode);return;}
            if(!Manual)
            {
                if(plane.speed>=115){Report("Manual lift below 115 m/s");return;}
                TakeManual();
            }
            else if(Hover)
            {
                if(plane.radarAlt>1 && plane.GetInputs().throttle<.46f){Report("Set 60% before Auto Hover");return;}
                ToggleHover();
                return;
            }
            else
            {
                if(Lever>0){Report("Reduce lift or hold Flight Assist");return;}
                overrideAuto=false;
            }
            Report(Mode);
        }

        internal void ToggleHover()
        {
            brakeArmed=false;
            if(Descending){HoldHere();Report(Mode);return;}
            if(Parked && plane.GetInputs().throttle>.08f){Report("Idle throttle before exit");return;}
            if(Hover && !Manual){Select(false);Report(Mode);return;}
            if(Manual && plane.radarAlt>1 && plane.GetInputs().throttle<.46f)
            {Report("Set 60% before Auto Hover");return;}
            if(!Select(true)){Report("Slow below 145 m/s to deploy");return;}
            captureOnStable=true;
            Report("AUTO VTOL   60% for Auto Hover");
        }

        // Arm only on a fresh brake press in established hover. Braking during
        // taxi, takeoff or deceleration cannot silently start an approach.
        void ReadBrake(Rewired.Player player)
        {
            if(player==null || phase!=Assist.Hold || plane.gearState!=LandingGear.GearState.LockedExtended ||
                plane.radarAlt<1 || !player.GetButton(BrakeAction)){brakeArmed=false;return;}
            if(player.GetButtonDown(BrakeAction))brakeArmed=true;
            if(!brakeArmed || !player.GetButtonTimedPressDown(BrakeAction,Mathf.Max(.6f,PlayerSettings.pressDelay)))return;
            brakeArmed=false;
            Report(SwitchAssist(true));
        }
    }
}
