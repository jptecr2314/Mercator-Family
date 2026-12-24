using UnityEngine;

namespace JP.MercatorVtol
{
    // Built on the live aircraft, after the native part table has been assigned.
    // The boom has its own condition but no additional UnitPart or network ID.
    public sealed class BoomCell : MonoBehaviour, IDamageable
    {
        internal KCHose arm;
        IDamageable Mount=>arm&&arm.owner?arm.owner:null;
        public Unit GetUnit()=>Mount?.GetUnit();
        public float GetMass()=>460f;
        public Transform GetTransform()=>transform;
        public ArmorProperties GetArmorProperties()=>Mount?.GetArmorProperties()??default;
        public void TakeDamage(float pierce,float blast,float affected,float fire,float impact,PersistentID source){
            ApplyDamage(pierce,blast*Mathf.Clamp01(affected),fire,impact);
        }
        public void ApplyDamage(float pierce,float blast,float fire,float impact){
            if(!arm)return;
            arm.Hit(Mathf.Max(0,pierce)+Mathf.Max(0,fire)+Mathf.Max(0,impact));
            arm.Blast(blast);
        }
        public void TakeShockwave(Vector3 origin,float overpressure,float power){
            if(arm)arm.Blast(overpressure/Mathf.Max(.01f,GetArmorProperties().blastTolerance));
        }
        public void Break(Vector3 velocity,Vector3 relativePos){if(arm)arm.Hit(100);}
    }

    // Unity reports collisions to the rigidbody that owns the compound shape.
    public sealed class BoomContact : MonoBehaviour
    {
        internal KCHose arm;
        void OnCollisionEnter(Collision collision){
            if(!arm||!arm.Live||!FamilyNet.Authority)return;
            float speed=0;
            for(int i=0;i<collision.contactCount;i++){
                var c=collision.GetContact(i);
                if(!c.thisCollider||!c.thisCollider.TryGetComponent<BoomCell>(out var cell)||cell.arm!=arm)continue;
                var part=c.otherCollider?c.otherCollider.GetComponentInParent<UnitPart>():null;
                if(part&&part.parentUnit==arm.owner.parentUnit&&!part.IsDetached())continue;
                speed=Mathf.Max(speed,Mathf.Abs(Vector3.Dot(c.normal,collision.relativeVelocity)));
            }
            // Harmless brushing is allowed. Only normal velocity loads the spar.
            if(speed>2)arm.Hit((speed-2)*10);
        }
    }

    public sealed partial class KCHose
    {
        public float Integrity {get;private set;}=100;
        CapsuleCollider telescope;
        BoomContact contact;
        Rigidbody mounted;
        bool simple;
        float blastTick=-1,peakBlast;
        internal void Blast(float amount){
            // A single pressure pulse can overlap several of our cells.
            if(blastTick!=Time.fixedTime){blastTick=Time.fixedTime;peakBlast=0;}
            if(amount>peakBlast){Hit(amount-peakBlast);peakBlast=amount;}
        }
        internal void Hit(float amount){
            if(!Boom||!Live||!FamilyNet.Authority||!(amount>0)||float.IsInfinity(amount))return;
            Condition(Mathf.Max(0,Integrity-amount));
        }
        internal void Condition(float value){
            bool broken=value<=0;
            if(broken!=(Integrity<=0)){
                if(broken){
                    if(Travel>0&&spar.gameObject.activeInHierarchy&&owner&&owner.rb)Shed();
                    Stow();
                }
                spar.gameObject.SetActive(!broken);
                if(!broken)mounted=null;
            }
            Integrity=value;
        }
        void Shed(){
            var piece=Instantiate(spar.gameObject,spar.position,spar.rotation);
            piece.name="KC-75 separated boom";
            foreach(var cell in piece.GetComponentsInChildren<BoomCell>(true)){
                cell.arm=null;Destroy(cell);
            }
            var body=piece.AddComponent<Rigidbody>();
            body.mass=390;
            body.linearVelocity=owner.rb.GetPointVelocity(body.worldCenterOfMass);
            body.angularVelocity=owner.rb.angularVelocity;
            // Clear the torn bearing before enabling wreckage contact.
            body.detectCollisions=false;
            var debris=piece.AddComponent<LooseBoom>();
            debris.body=body;
            Destroy(piece,12);
        }
        internal static void Repaired(UnitPart __instance){
            if(!__instance.parentUnit||!__instance.parentUnit.TryGetComponent<KCTransfer>(out var kc)||
                kc.arms==null||kc.arms.Length<5)return;
            var h=kc.arms[4];
            if(h&&h.owner==__instance&&FamilyNet.Authority)h.Condition(100);
        }
        internal void Structure(Aircraft aircraft){
            if(!Boom||!owner||!owner.rb||!spar||!Live)return;
            if(!telescope){
                GameObject Cell(Transform root,string label){
                    var o=new GameObject(label){layer=owner.gameObject.layer};
                    o.transform.SetParent(root,false);
                    o.AddComponent<BoomCell>().arm=this;
                    return o;
                }
                CapsuleCollider Tube(Transform root,string label,float z,float length,float radius){
                    var tube=Cell(root,label).AddComponent<CapsuleCollider>();
                    tube.direction=2;tube.center=Vector3.forward*z;tube.radius=radius;tube.height=length;
                    return tube;
                }
                Tube(spar,"Spar",5.42f,10.68f,.213f);
                Tube(spar,"Wiper housing",10.02f,1.46f,.294f);
                telescope=Tube(ram,"Piston",-.55f,.2f,.093f);
                for(int s=-1;s<=1;s+=2){
                    var fin=s>0?portFin:starboardFin;
                    for(int i=0;i<4;i++){
                        float t=(i+.5f)/4f;
                        var panel=Cell(fin,"Ruddervator cell").AddComponent<BoxCollider>();
                        panel.transform.localRotation=Quaternion.LookRotation(Vector3.forward,BoomFlight.Normal(s));
                        panel.transform.localPosition=BoomFlight.Span(s)*(.283f+t*2.17f)+Vector3.forward*(-.05f+1.485f*t);
                        panel.size=new Vector3(.54f,.09f,Mathf.Min(.66f+7.5f*t,2.62f-1.79f*t)-.18f);
                    }
                }
                ResizeTube();
            }
            if(mounted==owner.rb&&simple==aircraft.simplePhysics)return;
            mounted=owner.rb;simple=aircraft.simplePhysics;
            if(!contact||contact.gameObject!=mounted.gameObject){
                if(contact)Destroy(contact);
                contact=mounted.gameObject.AddComponent<BoomContact>();contact.arm=this;
            }
            // Filter only pairs on the intact host. A shed copy has fresh pairs.
            var cells=spar.GetComponentsInChildren<Collider>(true);
            foreach(var part in aircraft.partLookup){
                if(!part||part.IsDetached())continue;
                foreach(var other in part.GetComponentsInChildren<Collider>(true)){
                    if(!other||other.isTrigger||other.transform.IsChildOf(spar))continue;
                    foreach(var cell in cells)Physics.IgnoreCollision(cell,other,true);
                }
            }
        }
        void ResizeTube(){
            if(!telescope)return;
            // Keep the swivel and final seal compliant for normal docking.
            float length=ram.localPosition.z-10.7f-.47f;
            telescope.enabled=length>.19f;
            if(telescope.enabled){
                telescope.height=length;
                telescope.center=Vector3.back*(length*.5f+.47f);
            }
        }
    }
    public sealed class LooseBoom : MonoBehaviour
    {
        internal Rigidbody body;
        void Start()=>Invoke(nameof(Free),.55f);
        void Free(){if(body)body.detectCollisions=true;}
    }
}
