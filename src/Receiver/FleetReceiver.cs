using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using JpT.NuclearOption.Mercator.Assets;
using static JP.MercatorVtol.AcMesh;
using Object=UnityEngine.Object;

namespace JP.MercatorVtol.Receiver
{
    // Coordinates below are search stations, not sockets. Derive the seat
    // and its cover from the installed airframe's exterior triangles.
    public sealed partial class FleetReceiver:MonoBehaviour
    {
        readonly struct Profile {
            public readonly string mesh;
            public readonly float station,height,span;
            public readonly bool side;
            public Profile(float z,string filter="nose",float y=0,float scale=1,bool probe=false){
                station=z;mesh=filter;height=y;span=scale;side=probe;
            }
        }
        static readonly Dictionary<string,Profile> models=new(){
            ["COIN"]=new(4.16f,"nose",-.67f,.88f,true),["UCAV1"]=new(3.12f),
            ["trainer"]=new(5.94f,"nose",-.30f,1.08f,true),
            ["VTOLTrainer1"]=new(5.89f,"nose",-.26f,1.04f,true),
            ["CAS1"]=new(7.83f),["Fighter1"]=new(3.65f,"fuselage"),
            ["Multirole1"]=new(8.97f,"nose",.04f,1.36f,true),
            ["EW1"]=new(7.32f,"cheek_R",.60f,1.93f,true),["Darkreach"]=new(13.26f),
            ["FastBomber1"]=new(11.22f),["UFO"]=new(5.15f,"cockpit_F"),
            ["UtilityHelo1"]=new(5.98f,"nose",-1.35f,3.28f,true),
            ["AttackHelo1"]=new(5.21f,"nose",-.63f,2.68f,true),
            ["QuadVTOL1"]=new(14.90f,"nose",-3.27f,1.34f,true),
            ["JP_MV52T_Monarch"]=new(13.68f,"cockpit|skin",-2.14f,1.78f,true),
            ["JP_FS32SV"]=new(9.53f,"FS32SV_Nariz__Fuselagem"),
            ["CargoJet1"]=new(23.13f),["JP_C75V"]=new(23.13f),["JP_C75S"]=new(23.13f),["JP_X75"]=new(23.13f),
            [KC75.Key]=new(23.13f),[KC75.TurboKey]=new(23.13f),["JP_AC75"]=new(23.13f),["JP_AC75J"]=new(23.13f),[Bomber.Key]=new(23.13f),
            ["jp_superheavy_ground_test"]=new(25.18f,"Crown"),
            ["JP_AAC29"]=new(25.18f,"Crown"),["jp_bg280_bomber"]=new(25.18f,"Crown")
        };
        // Optional companion for aircraft by Aryx (github.com/Aryx3D).
        // Resolve the installed definition only. Do not register or patch prefabs.
        internal const string Knockout="Aryx_LightHelicopter1", Cavalier="Aryx_PropAttacker1";
        const string Eclipse="Aryx_Interceptor1";
        static readonly Dictionary<string,(string code,Profile profile)> aryx=new(){
            ["Aryx_CargoPlane1"]=("MC-260",new(6.52f,"Aryx_Cargo1_Fuselage_Neck")),
            ["Aryx_F16M_KingViper"]=("F-16M",new(1.56f,"Aryx_F16M_Fuselage_Cockpit")),
            ["Aryx_F22E_StrikeRaptor"]=("F-22E",new(1.84f,"Aryx_KingRaptor_Fore")),
            [Eclipse]=("FS-41",new(7.68f,"Aryx_Interceptor1_Cockpit",-.065f,1.60f,true)),
            ["Aryx_LightFighter1"]=("F-99",new(5.61f,"Aryx_LightFighter1_Cockpit",-.11f,1.45f,true)),
            [Knockout]=("RAH-72",new(5.08f,"Aryx_LightHeli1_Fuselage_Nose",-.29f,1.97f,true)),
            [Cavalier]=("OA-27",new(-3.02f,"Aryx_PropAttacker1_Boom_Upper"))
        };
        // An optional A-10 may expose a different catalogue key. Only opt in
        // for its explicit aircraft code and an identifiable exterior nose.
        static bool Warthog(Aircraft a)=>a.definition.code is "A-10" or "A-10A" or "A-10C" or "A-10E";
        internal static bool Supports(Aircraft a)=>ProfileFor(a,out _);
        static bool ProfileFor(Aircraft a,out Profile p){
            if(models.TryGetValue(a.definition.jsonKey,out p))return true;
            if(aryx.TryGetValue(a.definition.jsonKey,out var entry)){
                if(a.definition.code!=entry.code||Encyclopedia.Lookup==null||
                    !Encyclopedia.Lookup.TryGetValue(a.definition.jsonKey,out var registered)||registered!=a.definition)return false;
                p=entry.profile;
                return true;
            }
            if(!Warthog(a))return false;
            p=new Profile(7.15f,"Thunderbolt");return true;
        }
        internal static bool Dorsal(Aircraft a)=>a&&a.definition&&!KCPort.Existing(a)&&ProfileFor(a,out var p)&&!p.side;
        static bool Helicopter(Aircraft a)=>a.definition.jsonKey is "UtilityHelo1" or "AttackHelo1" or Knockout;
        internal static bool Wide(Aircraft a)=>a&&a.definition&&ProfileFor(a,out var p)&&
            (p.station>=11||Helicopter(a)||a.definition.jsonKey is "EW1" or "UFO" or "Aryx_CargoPlane1");
        static Quaternion ProbeRotation(Aircraft a)=>a.definition.jsonKey==Eclipse
            ?Quaternion.Euler(-9,15,0)
            :Helicopter(a)?Quaternion.Euler(-2,8,0):Quaternion.Euler(-7,19,0);
        internal static Vector3 Estimate(Aircraft a){
            var port=KCPort.Fitted(a);
            if(port&&KCPort.Extended(port))return a.transform.InverseTransformPoint(KCPort.Position(port));
            if(!KCPort.Existing(a)&&ProfileFor(a,out var p))
                return p.side?new Vector3(.8f,p.height,p.station-.17f)+ProbeRotation(a)*Vector3.forward*(1.992f*p.span):new Vector3(0,p.mesh=="Crown"?11:0,p.station);
            return new Vector3(a.definition.jsonKey.StartsWith("JP_KR")||a.definition.jsonKey=="Multirole1"?-1.6f:1.5f,0,7.4f);
        }

        Aircraft plane;
        UnitPart part;
        Profile model;
        MeshFilter skin;
        Mesh closed,open,lid,derived;
        float nextFit;
        Renderer panel,leaf;
        Renderer[] attached;
        Transform frame,hinge,tube,seat,tip;
        Transform[] stages;
        Material paint;
        MaterialPropertyBlock block;
        Vector3 origin,hingeAxis,hingePoint;
        float travel,signature;
        public bool Requested {get;set;}
        public float Door {get;private set;}
        public float Extension {get;private set;}
        public bool Ready=>isActiveAndEnabled&&frame&&plane&&plane.cockpit&&!plane.disabled&&plane.cockpit.hitPoints>0&&!plane.cockpit.IsDetached()&&part&&part.hitPoints>0&&!part.IsDetached()&&skin&&OwnSkin;
        bool VariableDetail=>model.mesh=="Crown"||model.mesh=="cockpit|skin";
        bool OwnSkin=>skin.sharedMesh==open||skin.sharedMesh==closed||derived&&skin.sharedMesh==derived;
        public Vector3 Tip=>model.side?tip.TransformPoint(Vector3.forward*.402f):frame.TransformPoint(0,0,.018f);
        public Vector3 ProbeAxis=>model.side?tip.forward:frame.forward;
        public static FleetReceiver Find(Aircraft a){
            if(!a||!a.cockpit||!a.definition||KCPort.Existing(a)||!FamilyNet.Flying||!ProfileFor(a,out var p))return null;
            var port=a.cockpit.GetComponent<FleetReceiver>();
            if(!port){
                port=a.cockpit.gameObject.AddComponent<FleetReceiver>();
                try{port.Install(a,p);}
                catch(Exception e){
                    Debug.LogWarning("[Mercator] Refuel port unavailable on "+a.definition.jsonKey+": "+e.Message);
                    port.ReleaseGeometry();
                    if(port.VariableDetail&&port.skin&&port.part&&port.panel)port.nextFit=Time.time+1;
                    else port.enabled=false;
                }
            }
            if(port.enabled&&port.VariableDetail)port.RefreshSkin();
            return port.Ready?port:null;
        }
        void Install(Aircraft a,Profile p){
            plane=a;model=p;
            bool Nose(MeshFilter f){
                var id=(f.name+" "+f.sharedMesh.name).ToLowerInvariant();
                if(!id.Contains("nose")&&!id.Contains("fuselage")&&!id.Contains("body"))return false;
                if(id.Contains("glass")||id.Contains("lod1")||id.Contains("lod2")||id.Contains("gear")||id.Contains("wheel")||id.Contains("interior")||id.Contains("collision"))return false;
                if(!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||!r.sharedMaterial)return false;
                var b=f.sharedMesh.bounds;
                var size=b.size;
                return size.magnitude>1&&f.sharedMesh.vertexCount>50;
            }
            var candidates=a.partLookup.Where(x=>x).SelectMany(x=>x.GetComponentsInChildren<MeshFilter>(true)).Distinct().Where(f=>f&&f.sharedMesh&&
                (p.mesh=="Thunderbolt"?Nose(f):p.mesh=="Crown"?f.GetComponentInParent<UnitPart>(true)?.name=="NATIVE_Shell_Nose_Crown"&&
                 f.GetComponent<Renderer>()?.sharedMaterial?.name.StartsWith("Owned livery")==true:f.name==p.mesh&&(p.mesh!="cockpit|skin"||f.GetComponent<Renderer>()?.sharedMaterial?.name.StartsWith("MV-52T native cell")==true)));
            skin=candidates.OrderByDescending(f=>f.gameObject.activeInHierarchy)
                .ThenByDescending(f=>p.mesh=="Thunderbolt"&&f.name.IndexOf("nose",StringComparison.OrdinalIgnoreCase)>=0)
                .ThenByDescending(f=>f.sharedMesh.vertexCount).FirstOrDefault();
            if(!skin)throw new Exception("No "+p.mesh);
            part=skin.GetComponentInParent<UnitPart>(true);
            if(!part)throw new Exception("Missing owner");
            panel=skin.GetComponent<Renderer>();
            closed=skin.sharedMesh;
            var source=closed.isReadable?Object.Instantiate(closed):NativeMeshCopy.Read(closed);
            try{Fit(source);}finally{Destroy(source);}
            Pose(0);
        }
        void Fit(Mesh mesh){
            bool side=model.side;
            var toPlane=plane.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;
            // A spawned nose and main rigidbody can be one physics tick apart.
            // Fit on the matching native mesh in its rest pose, then mount on
            // the live part so a transient offset cannot displace the aperture.
            if(!VariableDetail&&plane.definition.unitPrefab&&model.mesh!="Thunderbolt"){
                var root=plane.definition.unitPrefab.transform;
                var rest=root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f=>
                    f.name==skin.name&&f.sharedMesh==closed&&f.GetComponentInParent<UnitPart>(true)?.name==part.name);
                if(rest)toPlane=root.worldToLocalMatrix*rest.transform.localToWorldMatrix;
            }
            var n=side?Vector3.right:Vector3.up;
            var v=side?Vector3.up:Vector3.back;
            var rotation=Quaternion.LookRotation(n,v);
            var center=new Vector3(0,model.height,model.station);
            var coords=mesh.vertices;
            if(model.mesh=="Thunderbolt"){
                float front=coords.Select(c=>toPlane.MultiplyPoint3x4(c)).Where(c=>Mathf.Abs(c.x)<.48f).Max(c=>c.z);
                if(front<4||front>16)throw new Exception("Invalid nose extent");
                center.z=front-1.05f;
            }
            for(int j=0;j<coords.Length;j++)coords[j]=Quaternion.Inverse(rotation)*(toPlane.MultiplyPoint3x4(coords[j])-center);
            var indexes=mesh.triangles;
            float Depth(float x,float y){
                float z=float.NegativeInfinity;
                for(int j=0;j<indexes.Length;j+=3){
                    var a=coords[indexes[j]];var b=coords[indexes[j+1]]-a;var c=coords[indexes[j+2]]-a;
                    float det=b.x*c.y-b.y*c.x;
                    if(Mathf.Abs(det)<1e-9f)continue;
                    float m=((x-a.x)*c.y-(y-a.y)*c.x)/det,t=((y-a.y)*b.x-(x-a.x)*b.y)/det;
                    if(m>=-.0001f&&t>=-.0001f&&m+t<=1.0001f)z=Mathf.Max(z,a.z+m*b.z+t*c.z);
                }
                return z;
            }
            // Fit a local tangent plane on the curved fairing before cutting.
            // Steep noses otherwise leave a gap on the aft edge of the door.
            bool compact=plane.definition.jsonKey is "AttackHelo1" or "COIN" or "VTOLTrainer1" or Knockout or "Aryx_LightFighter1";
            float w=side?(compact?.253f:.319f):.182f,h=side?(compact?.109f:.135f):.239f;
            // Fit between the Eclipse cheek seams without cutting the windshield frame.
            if(plane.definition.jsonKey==Eclipse){w=.284f;h=.116f;}
            var loop=new Vector3[8];
            bool found=false;
            var original=(Vector3[])coords.Clone();
            var basis=rotation;
            var offsets=new[]{0f,-.08f,.08f,-.16f,.16f,-.24f,.24f,-.32f,.32f,-.48f,.48f,-.62f,.62f};
            foreach(float lift in side?new[]{0f,-.08f,.08f,-.16f,.16f}:new[]{0f}){
                foreach(float shift in offsets){
                    Array.Copy(original,coords,coords.Length);
                    float dx=side?-shift:0,dy=side?lift:-shift;
                    float z0=Depth(dx,dy);if(float.IsInfinity(z0))continue;
                    float ax=(Depth(dx+.102f,dy)-Depth(dx-.102f,dy))/.204f;
                    float ay=(Depth(dx,dy+.114f)-Depth(dx,dy-.114f))/.228f;
                    if(!(ax*ax+ay*ay<1.48f))continue;
                    var tilt=Quaternion.LookRotation(new Vector3(-ax,-ay,1),Vector3.up);
                    var inv=Quaternion.Inverse(tilt);
                    var seatLocal=new Vector3(dx,dy,z0);
                    for(int j=0;j<coords.Length;j++)coords[j]=inv*(original[j]-seatLocal);
                    for(int k=0;k<8;k++){
                        float x=w-((k==0||k==3||k==4||k==7)?.039f:0),y=h-((k==1||k==2||k==5||k==6)?.039f:0);
                        if(k>=4)x=-x;if(k<2||k>=6)y=-y;
                        loop[k]=new Vector3(x,y,Depth(x,y));
                    }
                    if(loop.Any(q=>Mathf.Abs(q.z)>.125f))continue;
                    origin=center+basis*seatLocal;rotation=basis*tilt;found=true;break;
                }
                if(found)break;
            }
            if(!found)throw new Exception("No uninterrupted skin near "+center);
            var lids=new List<int>[mesh.subMeshCount];
            open=PortBody.Cut(mesh,Matrix4x4.TRS(origin,rotation,Vector3.one).inverse*toPlane,loop,"Receiver",lids);
            if(!lids.Any(l=>l.Count>0))throw new Exception("No hatch triangles");
            // Multirole1 retains its original installation. FS-20 uses BuddyReceiver.
            revised=plane.definition.jsonKey!="Multirole1" && !plane.definition.jsonKey.StartsWith("JP_KR",StringComparison.Ordinal);
            if(revised)SelectPanel(lids,Matrix4x4.TRS(origin,rotation,Vector3.one).inverse*toPlane);
            lid=Object.Instantiate(open);lid.name="Refuelling door";
            for(int i=0;i<lids.Length;i++)lid.SetTriangles(lids[i],i,false);
            lid.RecalculateBounds();
            frame=new GameObject("Refuelling well"){layer=skin.gameObject.layer}.transform;
            frame.SetParent(part.transform,false);
            var world=skin.transform.localToWorldMatrix*toPlane.inverse;
            frame.SetPositionAndRotation(world.MultiplyPoint3x4(origin),Quaternion.LookRotation(
                world.MultiplyVector(rotation*Vector3.forward),world.MultiplyVector(rotation*Vector3.up)));
            hinge=new GameObject("Refuelling hatch"){layer=skin.gameObject.layer}.transform;
            hinge.SetParent(frame,false);
            hingePoint=side?loop[4]:loop[6];
            hingeAxis=side?(loop[4]-loop[3]).normalized:(loop[6]-loop[5]).normalized;
            if(revised&&side&&Vector3.Dot(frame.forward,plane.transform.up)<-.48f){
                // On a down-facing cheek, the probe passes the upper edge.
                hingePoint=loop[0];hingeAxis=(loop[0]-loop[7]).normalized;
            }
            hinge.localPosition=hingePoint;
            var door=new GameObject("Original painted panel"){layer=frame.gameObject.layer};
            door.transform.SetParent(skin.transform,false);door.transform.SetParent(hinge,true);
            door.AddComponent<MeshFilter>().sharedMesh=lid;
            leaf=door.AddComponent<MeshRenderer>();leaf.sharedMaterials=panel.sharedMaterials;
            paint=panel.sharedMaterial;
            if(revised){
                BuildFittings(loop,w,h,compact);
                if(model.mesh=="cockpit|skin")attached=frame.GetComponentsInChildren<Renderer>(true);
                return;
            }
            // Match the inner face to the skin and close each edge. Put the
            // bearing on the actual hinge line rather than below the airframe.
            var lining=new AcMesh();
            Vector3 Back(Vector3 a)=>a-Vector3.forward*.019f;
            for(int k=0;k<8;k++){
                var a=loop[k];var b=loop[(k+1)%8];
                var ac=Back(a);var bc=Back(b);
                lining.Quad(Cast,a,ac,bc,b);
                var innerA=ac*.78f-Vector3.forward*.014f;
                var innerB=bc*.78f-Vector3.forward*.014f;
                lining.Quad(Plate,bc,ac,innerA,innerB);
                lining.Quad(Barrel,innerB,innerA,Vector3.back*.028f,Vector3.back*.028f);
            }
            float span=(hingePoint-(side?loop[3]:loop[5])).magnitude;
            for(int k=0;k<5;k++)
                lining.Tube((k&1)==0?Cast:Alloy,-span*(k+1)/5f,.014f,-span*k/5f+.0005f,.014f,16,hingePoint,hingeAxis);
            lining.Attach(hinge,"Hatch liner",-hingePoint);
            var rim=new AcMesh(boom:!side);
            for(int k=0;k<8;k++){
                var a=loop[k];var b=loop[(k+1)%8];
                Vector3 Low(Vector3 q)=>new Vector3(q.x,q.y,-.182f);
                Vector3 Lip(Vector3 q)=>new Vector3(q.x*1.027f,q.y*1.035f,q.z+.005f);
                rim.Quad(Barrel,Lip(a),Lip(b),b+Vector3.forward*.003f,a+Vector3.forward*.003f);
                rim.Quad(Cast,a,b,Low(b),Low(a));
                rim.Quad(Inlet,Low(a),Low(b),new Vector3(0,0,-.182f),new Vector3(0,0,-.182f));
            }
            if(side){
                seat=BuddyVisual.Seat(frame);tube=BuddyVisual.Probe(frame);
                stages=new Transform[5];tip=tube;
                for(int i=0;i<5;i++){tip=tip.Find("Stage "+(i+1));stages[i]=tip;}
                tube.localScale=new Vector3(1,1,model.span);
            }else{
                rim.Turn(Cast,36,(-.179f,.151f),(-.042f,.151f),(-.011f,.133f),(-.011f,.103f),(-.09f,.103f));
                // Landing face 12 mm above the skin, concentric with the
                // swivel seal. Leave the full bore clear for the inserted tip.
                rim.Turn(Alloy,40,(-.011f,.128f),(.007f,.127f),(.012f,.122f),(.012f,.103f),(-.011f,.103f));
                rim.Turn(Barrel,40,(-.09f,.103f),(-.128f,.103f),(-.15f,.071f),(-.15f,0));
                rim.Collar(Ochre,-.033f,.146f,.01f,.002f);
                for(int i=0;i<10;i++)rim.Stud(P(i*Tau/10,.137f,-.018f),.008f,Vector3.forward,Alloy);
                for(int sign=-1;sign<=1;sign+=2)
                    rim.Block(Titanium,new Vector3(sign*.112f,0,-.042f),new Vector3(.04f,.066f,.049f),.006f);
            }
            rim.Attach(frame,"Receiver liner");
            if(model.mesh=="cockpit|skin")attached=frame.GetComponentsInChildren<Renderer>(true);
        }
        void Pose(float t){
            Door=Mathf.SmoothStep(0,1,t/(model.side?.35f:1f));
            Extension=model.side?Mathf.Clamp01((t-.56f)/.44f):Door;
            if(skin&&OwnSkin)skin.sharedMesh=t<=0?closed:derived?derived:open;
            hinge.gameObject.SetActive(t>0);
            hinge.localRotation=Quaternion.AngleAxis(108*Door,hingeAxis);
            frame.gameObject.SetActive(t>0);
            if(model.side&&revised)PoseProbe(t);
            else if(model.side){
                float swing=Mathf.SmoothStep(0,1,(t-.35f)/.21f);
                seat.gameObject.SetActive(Door>.04f);tube.gameObject.SetActive(Door>.86f);
                seat.localPosition=new Vector3(.172f,0,-.094f);
                tube.localPosition=new Vector3(.172f,0,Mathf.Lerp(-.061f,.046f,swing));
                tube.localRotation=Quaternion.Slerp(Quaternion.Euler(0,-90,0),Quaternion.Inverse(frame.rotation)*plane.transform.rotation*ProbeRotation(plane),swing);
                float span=Mathf.Lerp(1,model.span,Extension);
                tube.localScale=new Vector3(1,1,span);
                seat.Find("Hydraulic collar").localScale=new Vector3(1,1,Mathf.Lerp(1,4.4f,swing));
                for(int i=0;i<5;i++)stages[i].localPosition=Vector3.forward*(.006f+.312f*Mathf.SmoothStep(0,1,(Extension-i*.085f)/.66f));
            }
            float value=.00016f*Door+(model.side?.00034f*Extension:0);
            if(plane&&value!=signature)plane.ModifyRCS(value-signature);
            signature=value;
        }
        void RefreshSkin(){
            // Courier and Monarch exchange the nose when the camera changes LOD.
            // The Courier windscreen can also augment our already-open skin.
            // Respect both substitutions and never restore an obsolete LOD.
            if(skin&&skin.sharedMesh&&(!frame||!OwnSkin)){
                if(travel>0&&open&&skin.sharedMesh.name.StartsWith(open.name+" (windscreen)",StringComparison.Ordinal))
                    derived=skin.sharedMesh;
                else if(Time.time>=nextFit&&part&&!part.IsDetached()){
                    nextFit=Time.time+.25f;
                    ReleaseGeometry();
                    try{
                        closed=skin.sharedMesh;
                        var copy=closed.isReadable?Object.Instantiate(closed):NativeMeshCopy.Read(closed);
                        try{Fit(copy);}finally{Destroy(copy);}
                        Pose(travel);
                    }catch(Exception e){
                        // A distant proxy may contain no continuous crown. Retry
                        // on the next join instead of disabling the airframe.
                        nextFit=Time.time+1;
                        Requested=false;Door=Extension=travel=0;
                        if(plane&&signature!=0)plane.ModifyRCS(-signature);
                        signature=0;
                        ReleaseGeometry();
                        Debug.LogWarning("[Mercator] Fuel door LOD: "+e.Message);
                    }
                }else return;
            }
        }
        void Update(){
            if(VariableDetail&&(Requested||travel>0))RefreshSkin();
            if(!frame)return;
            if(!Ready||(plane.gearDeployed&&plane.definition.jsonKey!="AttackHelo1"))Requested=false;
            float next=Mathf.MoveTowards(travel,Requested?1:0,Time.deltaTime/(model.side?2.2f:1.12f));
            if(next!=travel){travel=next;Pose(travel);}
            if(travel>0&&panel){
                // Monarch hides donor parts after spawn, including late fittings
                // absent from its own part list. Match the visible skin and
                // never change any of the donor or cockpit renderers.
                if(attached!=null)foreach(var r in attached)
                    if(r&&r.forceRenderingOff!=panel.forceRenderingOff)r.forceRenderingOff=panel.forceRenderingOff;
                if(panel.sharedMaterial!=paint){leaf.sharedMaterials=panel.sharedMaterials;paint=panel.sharedMaterial;}
                if(panel.HasPropertyBlock()){block??=new MaterialPropertyBlock();panel.GetPropertyBlock(block);leaf.SetPropertyBlock(block);}
            }
        }
        void OnDisable(){Requested=false;travel=0;if(frame&&hinge)Pose(0);}
        void ReleaseGeometry(){
            if(frame)frame.gameObject.SetActive(false);
            ReleaseFittings();
            if(frame){foreach(var f in frame.GetComponentsInChildren<MeshFilter>(true))if(f.name=="Receiver liner"||f.name=="Hatch liner")Destroy(f.sharedMesh);Destroy(frame.gameObject);}
            if(open)Destroy(open);if(lid)Destroy(lid);
            attached=null;frame=hinge=null;open=lid=derived=null;
        }
        void OnDestroy(){
            if(skin&&closed&&OwnSkin)skin.sharedMesh=closed;
            ReleaseGeometry();
        }
    }
}
