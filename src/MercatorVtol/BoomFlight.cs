using UnityEngine;

namespace JP.MercatorVtol
{
    // Two-axis, counterbalanced boom in the tanker's mounting frame. All angles
    // are radians. The free pivot carries no roll DOF. The airframe supplies the
    // flow, and only the boom integrates the moments of its ruddervators.
    internal struct BoomFlight
    {
        internal float port,starboard;
        Vector3 omega,previousAim,aimRate;
        const float CantX=.841f,CantY=.541f;
        // Area and quarter-chord centroid of one swept panel with root relief.
        const float Area=3.26f,SpanCentre=1.287f,Lever=8.455f;
        const float Slope=3.25f,ProfileDrag=.019f,ServoRate=1.9f,Stop=1.04f;
        internal static Vector3 Span(int s)=>new Vector3(s*CantX,CantY,0).normalized;
        internal static Vector3 Normal(int s)=>new Vector3(-s*CantY,CantX,0).normalized;

        // Each panel sees a different velocity as the aircraft and spar rotate.
        // Resolve flow in its section plane, omitting the spanwise component.
        struct Panel
        {
            readonly Vector3 cp,flow,liftAxis;
            readonly float qArea,beta;
            internal Panel(int side,Vector3 air,Vector3 spin,float density){
                cp=Span(side)*SpanCentre+Vector3.forward*Lever;
                Vector3 v=air-Vector3.Cross(spin,cp),normal=Normal(side);
                float cross=Vector3.Dot(v,normal);
                float speed2=v.z*v.z+cross*cross;
                qArea=.5f*density*speed2*Area;
                beta=Mathf.Atan2(cross,v.z);
                flow=(Vector3.forward*v.z+normal*cross).normalized;
                liftAxis=(normal*v.z-Vector3.forward*cross).normalized;
            }
            internal Vector3 TrimDrag=>Vector3.Cross(cp,flow)*(qArea*ProfileDrag);
            internal Vector3 Moment(float demand,float travel,float dt,ref float angle){
                // Partial gain scheduling keeps the same operator usable across
                // altitudes while retaining pressure-dependent control authority.
                float scheduled=.55f*Area*12500f+.45f*qArea;
                float incidence=Mathf.Clamp(demand/(Lever*Slope*scheduled),-.235f,.235f);
                float trim=Mathf.Clamp(beta-incidence,-Stop,Stop);
                angle=Mathf.MoveTowards(angle,trim*Mathf.SmoothStep(0,1,travel),dt*ServoRate);
                float alpha=beta-angle;
                float lift=Mathf.Clamp(Slope*alpha,-.93f,.93f)*Mathf.Clamp01((1.45f-Mathf.Abs(alpha))/.98f);
                float drag=ProfileDrag+.11f*lift*lift+1.05f*Mathf.Sin(alpha)*Mathf.Sin(alpha);
                return Vector3.Cross(cp,(liftAxis*lift+flow*drag)*qArea);
            }
        }

        internal void Reseat(Vector3 aim){
            // Discard the spurious angular rate, retaining actual fin deflections.
            omega=aimRate=Vector3.zero;
            previousAim=aim.normalized;
        }

        internal Vector3 Step(Vector3 point,Vector3 aim,Vector3 air,Vector3 spin,float density,
                              float travel,bool tracking,float dt){
            // Invalid physics samples must never poison the next frame.
            if(!(air.sqrMagnitude<600*600 && spin.sqrMagnitude<100 && density>=0 && density<3 &&
                 dt>0 && dt<=.25f && point.sqrMagnitude>1 && aim.sqrMagnitude>1)){
                omega=previousAim=aimRate=Vector3.zero;
                return point;
            }
            var goal=aim.normalized;
            if(tracking && previousAim.sqrMagnitude>.5f){
                var rate=Vector3.Cross(previousAim,goal)/dt;
                aimRate=Vector3.Lerp(aimRate,Vector3.ClampMagnitude(rate,.26f),1-Mathf.Exp(-dt*18));
            }else aimRate=Vector3.zero;
            previousAim=tracking?goal:Vector3.zero;
            var axis=point.normalized;
            float length=Mathf.MoveTowards(point.magnitude,aim.magnitude,3.4f*dt);
            bool free=travel>=1;
            if(!free){
                omega=Vector3.zero;
                axis=Vector3.RotateTowards(axis,goal,dt*.51f,0);
            }
            // Larger extensions move the telescoping tube's mass outboard.
            float inertia=22400f+68f*(length-5)*(length-5);
            int steps=free?Mathf.CeilToInt(dt*100):1;
            float h=dt/steps;
            for(int i=0;i<steps;i++){
                var basis=Quaternion.LookRotation(axis,Vector3.up);
                var inverse=Quaternion.Inverse(basis);
                var flow=inverse*air;
                var rotation=inverse*(spin+omega);
                var left=new Panel(1,flow,rotation,density);
                var right=new Panel(-1,flow,rotation,density);
                // The director mixes common and differential incidence. The
                // commanded torque is never added directly to the joint.
                var request=Vector3.Cross(axis,goal)*95f+(aimRate-omega)*17f;
                var demand=inverse*Vector3.ClampMagnitude(request,3.7f)*inertia-left.TrimDrag-right.TrimDrag;
                float common=-demand.x/(2*CantX),differential=demand.y/(2*CantY);
                var moment=left.Moment(common-differential,travel,h,ref port)
                          +right.Moment(common+differential,travel,h,ref starboard);
                if(!free)break;
                moment.z=0;
                omega=Vector3.ClampMagnitude(omega+(basis*moment/inertia-omega*1.3f)*h,.51f);
                axis=(axis+Vector3.Cross(omega,axis)*h).normalized;
                // Mechanical stops beyond the 19–46 degree contact window.
                float lateral=Mathf.Clamp(axis.x,-.275f,.275f);
                float pitch=Mathf.Clamp(Mathf.Atan2(-axis.y,-axis.z),.26f,.88f);
                float radial=Mathf.Sqrt(1-lateral*lateral);
                var limited=new Vector3(lateral,-Mathf.Sin(pitch)*radial,-Mathf.Cos(pitch)*radial);
                if((limited-axis).sqrMagnitude>1e-10f)omega=Vector3.zero;
                axis=limited;
            }
            return axis*length;
        }
    }
}
