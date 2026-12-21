using System.Collections.Generic;
using UnityEngine;
using static JP.MercatorVtol.JetMesh;

namespace JP.MercatorVtol
{
    // Dry airframe on the two raised shoulders of cargoJet1_roof_R.
    // Carried aircraft use visual references only until an explicit release.
    public sealed partial class DorsalRack : MonoBehaviour
    {
        public AircraftDefinition Payload {get;private set;}
        public Transform Mount {get;private set;}
        public Bounds Envelope {get;private set;}
        Aircraft plane;
        AeroPart roof;
        Mesh support;
        Vector3 originalCenter, station;
        float kg;
        internal const string Hammerhead="UCAV1";
        const float Offset=1.80f, HalfPitch=4.85f, DeckY=4.32f, DeckZ=-.80f;
        internal static float DryMass(AircraftDefinition type)=>type.mass*(type.jsonKey==Hammerhead?4:1);

        void Awake()
        {
            plane=GetComponent<Aircraft>();
            roof=GetComponent<AeroPart>();
            plane.onSetPhysicsLod+=Recenter;
        }
        void OnDestroy()
        {
            if(plane)plane.onSetPhysicsLod-=Recenter;
            if(support)Destroy(support);
        }

        public void Load(AircraftDefinition type)
        {
            if(!plane || !roof || !roof.rb || plane.definition.jsonKey!=Mercator.Key ||
                !FamilyNet.Flying || type==Payload)return;
            if(Mount)
            {
                Mount.gameObject.SetActive(false);
                Destroy(Mount.gameObject);
                Destroy(support);
                if(!FamilyNet.Online || plane.LocalSim || !plane.Identity.IsSpawned){roof.ModifyMass(-kg);roof.rb.centerOfMass=originalCenter;}
                Remaining=0; Payload=null; Mount=null; kg=0; Envelope=default;
            }
            if(!type)return;
            bool revoker=type.jsonKey=="Fighter1";
            bool quad=type.jsonKey==Hammerhead;
            var go=new GameObject("Dorsal "+type.code){layer=gameObject.layer};
            go.SetActive(false);
            go.transform.SetParent(transform,false);
            go.transform.localPosition=quad?new Vector3(0,DeckY,DeckZ):
                new Vector3(0,revoker?4.97f:5.2f,revoker?-2.48f:-.94f);
            var box=quad?FourFolded(type.unitPrefab.transform,go.transform):Fit(type.unitPrefab.transform,go.transform);
            // Avoid covering the upper intakes if an optional variant changes size.
            if(box.size.z<9 || Mathf.Max(-box.min.x,box.max.x)>JetBank.X-.65f || box.min.y<3.62f)
            {
                Debug.LogWarning($"C-75V: {type.code} exceeds dorsal envelope {box.min:F2} {box.max:F2}");
                Destroy(go); return;
            }
            Envelope=box;
            Mount=go.transform;
            support=Cradle(Mount,revoker,quad);
            Payload=type; Remaining=quad?4:0;
            kg=DryMass(type);
            station=Mount.localPosition+(quad?Vector3.zero:new Vector3(0,-.28f,revoker?1.5f:0));
            originalCenter=roof.rb.centerOfMass;
            if(!FamilyNet.Online || plane.LocalSim || !plane.Identity.IsSpawned){roof.ModifyMass(kg);Recenter();}
            go.SetActive(true);
        }

        // The native part merger owns simplified physics. On re-entering
        // articulated physics the root body has just reset its centre.
        void Recenter()
        {
            if((FamilyNet.Online && !plane.LocalSim && plane.Identity.IsSpawned) || kg<=0 || plane.simplePhysics || !roof.rb)return;
            originalCenter=roof.rb.centerOfMass;
            roof.rb.centerOfMass=Vector3.Lerp(originalCenter,station,kg/roof.rb.mass);
        }

        // The Q-4D prefab is parked with both wing tips raised. Measure one
        // unscaled visual in its own frame before populating the four bays.
        static Bounds FourFolded(Transform src,Transform mount)
        {
            var first=new GameObject("Q-4D").transform;
            first.gameObject.layer=mount.gameObject.layer;
            first.SetParent(mount,false);
            var local=Fit(src,first);
            if(local.size.z<8.9f || local.size.y<2 || local.size.x<2.8f ||
                Mathf.Max(-local.min.x,local.max.x)>Offset-.08f ||
                Mathf.Max(-local.min.z,local.max.z)>HalfPitch-.1f ||
                DeckY+local.min.y<3.70f)
            {
                Debug.LogWarning($"C-75V: folded Q-4D envelope {local.min:F3} {local.max:F3}");
                return default;
            }
            var total=new Bounds(mount.localPosition,Vector3.zero);
            for(int i=0;i<4;i++)
            {
                var slot=i==0?first:Instantiate(first,mount,false);
                slot.name="Q-4D "+(i+1);
                slot.localPosition=new Vector3(i%2==0?-Offset:Offset,0,i<2?HalfPitch:-HalfPitch);
                total.Encapsulate(new Bounds(mount.localPosition+slot.localPosition+local.center,local.size));
            }
            return total;
        }

        static Bounds Fit(Transform src,Transform dest)
        {
            var skip=new HashSet<Renderer>();
            foreach(var group in src.GetComponentsInChildren<LODGroup>(true))
            {
                var levels=group.GetLODs();
                for(int j=1;j<levels.Length;j++)skip.UnionWith(levels[j].renderers);
                if(levels.Length>0)skip.ExceptWith(levels[0].renderers);
            }
            var box=new Bounds(dest.localPosition,Vector3.zero);
            var inv=src.worldToLocalMatrix;
            foreach(var r in src.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!r.enabled || skip.Contains(r) || !Airframe(r,src) ||
                    !r.TryGetComponent<MeshFilter>(out var mf) || !mf.sharedMesh)continue;
                var mesh=mf.sharedMesh;
                var m=inv*r.transform.localToWorldMatrix;
                var part=new GameObject(r.name){layer=dest.gameObject.layer};
                part.transform.SetParent(dest,false);
                part.transform.localPosition=m.GetColumn(3);
                part.transform.localRotation=m.rotation;
                part.transform.localScale=m.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh=mesh;
                var mr=part.AddComponent<MeshRenderer>();
                mr.sharedMaterials=r.sharedMaterials;
                var b=mesh.bounds;
                for(int j=0;j<8;j++)
                {
                    var s=new Vector3((j&1)==0?-1:1,(j&2)==0?-1:1,(j&4)==0?-1:1);
                    box.Encapsulate(dest.localPosition+m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,s)));
                }
            }
            return box;
        }

        static bool Airframe(Renderer r,Transform root)
        {
            for(var t=r.transform;t && t!=root;t=t.parent)
            {
                string n=t.name.ToLowerInvariant();
                if(!t.gameObject.activeSelf || n.StartsWith("gear_") || n.StartsWith("gearhinge") ||
                    n.Contains("wheel") || n.Contains("chock") || n.Contains("gearlight") || n.Contains("pilot") ||
                    n.Contains("sprung") || n.Contains("bumpstop") || n.Contains("debug"))return false;
            }
            foreach(var mat in r.sharedMaterials)
            {
                if(!mat)continue;
                string n=mat.name.ToLowerInvariant();
                if(n=="lod" || n.Contains("afterburner") || n.Contains("glow") || n.Contains("debug"))return false;
            }
            return true;
        }

        static Mesh Cradle(Transform mount,bool revoker,bool quad)
        {
            var frame=new JetMesh();
            // Tapered transverse beams and two pairs of cushioned shoes.
            void Beam(int material,float z,float x,float y,float width,float y2,float x2,float width2,float depth)
            {
                float d=depth*.5f;
                var a=new Vector3(x-width*.5f,y,z-d);var b=new Vector3(x+width*.5f,y,z-d);
                var c=new Vector3(x2+width2*.5f,y2,z-d);var e=new Vector3(x2-width2*.5f,y2,z-d);
                var f=Vector3.forward*depth;
                frame.Quad(material,a,e,c,b); frame.Quad(material,a+f,b+f,c+f,e+f);
                frame.Quad(material,a,b,b+f,a+f); frame.Quad(material,e,e+f,c+f,c);
                frame.Quad(material,a,a+f,e+f,e); frame.Quad(material,b,c,c+f,b+f);
            }
            if(quad)
            {
                // Two independent saddles under each fuselage. The forward
                // roof falls away towards the nose, so each foot has its own datum.
                foreach(int row in new[]{-1,1})
                foreach(int end in new[]{-1,1})
                foreach(int side in new[]{-1,1})
                {
                    float z=DeckZ+row*HalfPitch+end*1.30f;
                    float x=side*Offset;
                    Beam(Steel,z,x,3.48f,1.62f,3.56f,x,1.62f,.32f);
                    Beam(Panel,z,x,3.56f,1.60f,3.64f,x,1.42f,.30f);
                    foreach(int edge in new[]{-1,1})
                    {
                        float foot=x+side*edge*.62f;
                        float surface=row<0?(end<0?3.05f:3.08f):
                            (end<0?3.04f:2.92f)-edge*.06f;
                        Beam(Ceramic,z,foot,surface-.09f,.42f,surface+.045f,foot,.38f,.63f);
                        Beam(Skin,z,foot,surface+.035f,.36f,3.49f,foot,.24f,.43f);
                        Beam(Edge,z,foot,3.41f,.29f,3.48f,foot,.29f,.47f);
                        Beam(Stripe,z,foot,3.45f,.30f,3.47f,foot,.30f,.48f);
                        Beam(Steel,z,foot,3.64f,.30f,3.71f,foot,.23f,.31f);
                        Beam(Well,z,foot,3.71f,.23f,3.725f,foot,.20f,.36f);
                        Beam(Well,z,foot+side*edge*.055f,3.725f,.15f,3.794f,foot+side*edge*.10f,.11f,.33f);
                    }
                }
                return frame.Attach(mount,"Q-4D transport saddles",-mount.localPosition).GetComponent<MeshFilter>().sharedMesh;
            }
            foreach(float z in new[]{-2.52f,.68f})
            {
                Beam(Ceramic,z,0,3.51f,4.6f,3.64f,0,4.6f,.42f);
                Beam(Panel,z,0,3.64f,4.5f,3.74f,0,3.7f,.32f);
                foreach(int side in new[]{-1,1})
                {
                    float x=side*2.23f;
                    Beam(Steel,z,x,3.43f,.32f,3.62f,x,.38f,.64f);
                    Beam(Edge,z,x,3.62f,.38f,3.69f,x,.26f,.55f);
                    Beam(Stripe,z,x,3.69f,.16f,3.70f,x,.16f,.54f);
                    float pad=side*(revoker?.43f:.35f);
                    float h=revoker?4.04f:3.88f;
                    Beam(Edge,z,side*.67f,3.73f,.72f,h-.07f,pad,.46f,.44f);
                    Beam(Well,z,pad,h-.07f,.50f,h+.06f,pad,.48f,.55f);
                    Beam(Steel,z,side*1.93f,3.17f,.16f,side*1.49f,3.54f,.24f,.23f);
                }
            }
            return frame.Attach(mount,"Mercator transport saddles",-mount.localPosition).GetComponent<MeshFilter>().sharedMesh;
        }
    }
}
