using UnityEngine;

namespace JP.MercatorVtol
{
    // Local flight instruments. Read only the active mounts, never the preview or the donor.
    public sealed class FlightPanel : MonoBehaviour
    {
        Aircraft plane;
        float refresh;
        string title,hint;
        bool caution;
        static readonly Color Cool=new Color(.49f,.92f,.79f), Warm=new Color(1,.66f,.25f);
        static readonly Color Background=new Color(.025f,.08f,.105f,.78f);
        void Awake(){plane=GetComponent<Aircraft>();}
        void Sample()
        {
            title=null;
            caution=false;
            if(plane.definition!=Gunship.Definition || !plane.weaponManager)return;
            var st=plane.weaponManager.currentWeaponStation;
            if(st==null || !st.HasTurret() || st.Weapons.Count!=1 || !(st.Weapons[0] is Gun gun) || !gun || !gun.info)return;
            var id=gun.info.name;
            bool nuclear=id==Battery.Nuclear, guided=nuclear || id==Battery.He;
            string bay=id.Contains("AFT")||id==Battery.Rail?"AFT":"FWD";
            title=$"PORT   {bay}     {gun.info.shortName}    /    {st.Ammo}";
            caution=nuclear || st.Ammo<=0;
            var target=st.GetStationTarget();
            if(st.Ammo<=0)hint="EMPTY   /   Return for service";
            else if(st.Reloading || gun.GetReloadProgress()>0)hint=id==Battery.Rail?"Recharging":"Reloading";
            else if(guided && (!target||target.disabled))hint=nuclear?"MANUAL   /   Designate target":"Designate a target on the left";
            else if(target){
                var v=transform.InverseTransformDirection(target.transform.position-gun.transform.position);
                float down=Mathf.Atan2(-v.y,new Vector2(v.x,v.z).magnitude)*Mathf.Rad2Deg;
                float az=Mathf.Atan2(v.z,-v.x)*Mathf.Rad2Deg;
                var axis=Quaternion.Euler(Gunship.Centre,-90,0)*Vector3.forward;
                var edge=Quaternion.Euler(0,-90,0)*Gunship.WingLimit(bay=="AFT")*Vector3.forward;
                hint=Mathf.Abs(az)>Gunship.Traverse?"Bring target abeam to the left":
                    down<-.01f?"Target above firing arc":down>Gunship.Depression+.01f?"Target below firing arc":
                    Vector3.Dot(edge,v)<0?"Wing limit    /    Adjust orbit":
                    Vector3.Angle(axis,v)>Gunship.HalfAngle?"Outside port firing cone":
                    nuclear?"MANUAL   /   Tactical round":$"In sector    {v.magnitude:0} m";
            }else hint=$"Left side    0–{Gunship.Depression:0}° down";
        }
        static void Bar(float x,float y,float w,float h,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        }
        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint || !plane || !plane.LocalSim || plane.disabled ||
                !FamilyNet.Flying || !GameManager.flightControlsEnabled ||
                !GameManager.IsLocalAircraft(plane))return;
            if(Time.unscaledTime>=refresh){refresh=Time.unscaledTime+.1f;Sample();}
            if(title==null)return;
            var old=GUI.color;
            float y=Screen.height*.29f;
            Bar(12,y,236,55,Background);
            Bar(12,y,3,55,caution?Warm:Cool);
            GUI.color=caution?Warm:Cool;
            GUI.Label(new Rect(25,y+4,218,23),title);
            GUI.color=Color.white;
            GUI.Label(new Rect(25,y+26,220,23),hint);
            GUI.color=old;
        }
    }
}
