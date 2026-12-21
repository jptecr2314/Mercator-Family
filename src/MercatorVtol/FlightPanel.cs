using System;
using System.Linq;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Local flight instruments. Read only the active mounts, never the preview or the donor.
    public sealed class FlightPanel : MonoBehaviour
    {
        Aircraft plane;
        SprintExhaust[] drives;
        float refresh;
        string title,hint;
        bool caution;
        static readonly Color Cool=new Color(.49f,.92f,.79f), Warm=new Color(1,.66f,.25f);
        static readonly Color Background=new Color(.025f,.08f,.105f,.78f), Line=new Color(.35f,.51f,.54f);
        void Awake(){plane=GetComponent<Aircraft>();}
        void Sample()
        {
            title=null;
            caution=false;
            if(plane.definition==C75S.Definition){
                // In articulated flight the four engine parts have separate rigidbodies
                // and are no longer descendants of the aircraft's root transform.
                if(drives==null || drives.Length!=4){
                    if(plane.partLookup==null || plane.partLookup.Count==0)return;
                    drives=plane.partLookup.Where(p=>p).SelectMany(p=>p.GetComponents<SprintExhaust>()).ToArray();
                    if(drives.Length!=4)return;
                    float X(SprintExhaust e)=>transform.InverseTransformPoint(e.transform.position).x;
                    Array.Sort(drives,(a,b)=>X(a).CompareTo(X(b)));
                }
                int hot=0,live=0;
                foreach(var e in drives)if(e && e.nozzle && e.Online){
                    live++;
                    if(e.Reheat>.01f)hot++;
                }
                caution=live<4;
                title=$"TVC   {live}/4        A/B   {hot}/4";
                return;
            }
            if(plane.definition!=Gunship.Definition || !plane.weaponManager)return;
            var st=plane.weaponManager.currentWeaponStation;
            if(st==null || !st.HasTurret() || st.Weapons.Count!=1 || !(st.Weapons[0] is Gun gun) || !gun || !gun.info)return;
            var id=gun.info.name;
            bool nuclear=id==Battery.Nuclear, guided=nuclear || id==Battery.He;
            string bay=id.Contains("AFT")||id==Battery.Rail?"AFT":id.Contains("MID")?"MID":"FWD";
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
                float min=bay=="MID"?16:bay=="FWD"?20:12;
                float centre=(min+52)*.5f;
                var axis=Quaternion.Euler(centre,-90,0)*Vector3.forward;
                hint=Mathf.Abs(az)>26?"Bring target abeam to the left":
                    down<min?"Target above firing arc":down>52?"Target below firing arc":
                    Vector3.Angle(axis,v)>52-centre?"Outside port firing cone":
                    nuclear?"MANUAL   /   Tactical round":$"In sector    {v.magnitude:0} m";
            }else hint=bay=="MID"?"Left side    16–52° down":bay=="FWD"?"Left side    20–52° down":"Left side    12–52° down";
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
            Bar(12,y,236,drives!=null?79:55,Background);
            Bar(12,y,3,drives!=null?79:55,caution?Warm:Cool);
            GUI.color=caution?Warm:Cool;
            GUI.Label(new Rect(25,y+4,218,23),title);
            GUI.color=Color.white;
            if(drives==null)GUI.Label(new Rect(25,y+26,220,23),hint);
            else for(int i=0;i<Mathf.Min(4,drives.Length);i++){
                var e=drives[i];
                float cx=46+56*i,cy=y+50;
                if(!e || !e.Online){Bar(cx-8,cy,16,2,Warm);continue;}
                Bar(cx-18,cy,37,1,Line);
                Bar(cx,cy-18,1,37,Line);
                var pos=e.Deflection*(18f/SprintFcs.Cone);
                Bar(cx+pos.x-2,cy-pos.y-2,5,5,e.Reheat>.01f?Warm:Cool);
            }
            GUI.color=old;
        }
    }
}
