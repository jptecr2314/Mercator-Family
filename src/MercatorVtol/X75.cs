using System;
using System.Linq;
using HarmonyLib;
using Mirage;
using UnityEngine;
using JpT.NuclearOption.Mercator.Assets;
using static JP.MercatorVtol.AcMesh;

namespace JP.MercatorVtol
{
    public sealed class X75 : MonoBehaviour
    {
        public const string Key="JP_X75";
        const int Hash=0x6A75C505;
        internal static AircraftDefinition Definition;
        [SerializeField] internal JetNozzle outlet;
        [SerializeField] Turbofan dorsal;
        internal float Reheat=>outlet && dorsal && dorsal.GetThrust()>0 && dorsal.staticThrust>0
            ? Mathf.Clamp01(outlet.GetTotalThrust()/(dorsal.staticThrust*.5f)):0;

        internal static void Register(Encyclopedia book,AircraftDefinition donor)
        {
            if(Encyclopedia.Lookup.ContainsKey(Key)||book.IndexLookup.OfType<UnitDefinition>().Any(d=>
                d && d.unitPrefab && d.unitPrefab.TryGetComponent<NetworkIdentity>(out var net) && net.PrefabHash==Hash))
                throw new InvalidOperationException("X-75 identity collision");
            var holder=new GameObject(Key+" template");
            holder.SetActive(false);
            DontDestroyOnLoad(holder);
            var def=Instantiate(donor);
            var cfg=Instantiate(donor.aircraftParameters);
            try{
                var obj=Instantiate(donor.unitPrefab,holder.transform,false);
                obj.name=def.name=def.jsonKey=Key;
                def.code="X-75";
                cfg.aircraftName=def.unitName="X-75 Mercator";
                def.value=316;
                def.description="Experimental three-engine transport. Two turbofans sit at the wing roots and a third sits between the fins. Advance the throttle past 90% for progressive dorsal reheat. Use Manage Cargo to load the holds.";
                def.unitPrefab=obj;
                def.aircraftParameters=cfg;
                obj.GetComponent<NetworkIdentity>().PrefabHash=Hash;
                var plane=obj.GetComponent<Aircraft>();
                ((Unit)plane).definition=def;
                MercatorMounts.PrepareTransport(plane.weaponManager);
                obj.AddComponent<X75>().Configure();
                def.mass=obj.GetComponentsInChildren<UnitPart>(true).Sum(p=>p.GetMass());
                var info=donor.aircraftInfo;
                def.aircraftInfo=new AircraftInfo{emptyWeight=def.mass,maxWeight=info.maxWeight,
                    stallSpeed=info.stallSpeed,maxSpeed=info.maxSpeed,maneuverability=info.maneuverability};
                obj.SetActive(true);
                ((INetworkDefinition)def).LookupIndex=book.IndexLookup.Count;
                book.aircraft.Add(def);
                Encyclopedia.Lookup.Add(Key,def);
                book.IndexLookup.Add(def);
                Definition=def;
            }catch{
                book.aircraft.Remove(def);
                book.IndexLookup.Remove(def);
                if(Encyclopedia.Lookup.TryGetValue(Key,out var registered)&&registered==def)Encyclopedia.Lookup.Remove(Key);
                Destroy(holder);Destroy(cfg);Destroy(def);
                throw;
            }
        }

        void Configure()
        {
            var fans=GetComponentsInChildren<Turbofan>(true)
                .OrderBy(f=>transform.InverseTransformPoint(f.transform.parent.position).x).ToArray();
            if(fans.Length!=4)throw new InvalidOperationException("X-75 donor engine layout");
            Overwing.CloseLanding(transform);
            // Keep both inner powerplants. Move one outer to the tail and remove the fourth
            // before the prefab is activated or its native part lookup is built.
            var retired=fans[3].transform.parent;
            // These serialized arrays are consumed by Awake, before Aircraft.Initialize.
            // Preserve the donor ordering of the three live sources.
            void Remap(Component user,string field){
                var member=AccessTools.Field(user.GetType(),field);
                var list=(GameObject[])member.GetValue(user);
                member.SetValue(user,list.Where(go=>go && !go.transform.IsChildOf(retired)).ToArray());
            }
            foreach(var supply in GetComponentsInChildren<PowerSupply>(true))Remap(supply,"powerSources");
            foreach(var cockpit in GetComponentsInChildren<Cockpit>(true))Remap(cockpit,"engineSources");
            // Aircraft.UpdateAudio reads the serialized nozzle array outside the cockpit.
            // Keep its native ordering, removing only the discarded pod on this clone.
            var audioOutlets=AccessTools.Field(typeof(Aircraft),"nozzles");
            var aircraft=GetComponent<Aircraft>();
            var live=((JetNozzle[])audioOutlets.GetValue(aircraft))
                .Where(n=>n && !n.transform.IsChildOf(retired)).ToArray();
            if(live.Length!=3)throw new InvalidOperationException("X-75 audio nozzle layout");
            audioOutlets.SetValue(aircraft,live);
            foreach(var wash in GetComponentsInChildren<Downwash>(true)){
                var field=AccessTools.Field(typeof(Downwash),"downwashSources");
                var sources=(Array)field.GetValue(wash);
                var type=sources.GetType().GetElementType();
                var engine=AccessTools.Field(type,"thrustSourceObject");
                var keep=sources.Cast<object>().Where(s=>engine.GetValue(s) is GameObject go && !go.transform.IsChildOf(retired)).ToArray();
                var mapped=Array.CreateInstance(type,keep.Length);
                Array.Copy(keep,mapped,keep.Length);
                field.SetValue(wash,mapped);
            }
            // At low speed the donor's high-lift animation also drives the old engine
            // hardware. Keep the wing devices and their aerodynamic area intact.
            foreach(var device in GetComponentsInChildren<HighLiftDevice>(true)){
                var field=AccessTools.Field(typeof(HighLiftDevice),"movingParts");
                var motion=(Array)field.GetValue(device);
                var type=motion.GetType().GetElementType();
                var target=AccessTools.Field(type,"transform");
                var keep=motion.Cast<object>().Where(m=>target.GetValue(m) is Transform t && t &&
                    !fans.Any(f=>t.IsChildOf(f.transform.parent))).ToArray();
                if(keep.Length==motion.Length)continue;
                var mapped=Array.CreateInstance(type,keep.Length);
                Array.Copy(keep,mapped,keep.Length);
                field.SetValue(device,mapped);
            }
            DestroyImmediate(retired.gameObject);
            Fit(fans[1],-1);
            Fit(fans[2],1);
            Fit(fans[0],0);
            gameObject.AddComponent<X75Controls>().Configure(GetComponent<Aircraft>(),new[]{fans[1],fans[2],fans[0]});
            if(GetComponentsInChildren<Turbofan>(true).Length!=3)throw new InvalidOperationException("X-75 engines");
        }

        void Fit(Turbofan fan,int side)
        {
            bool top=side==0;
            var body=transform;
            var root=body.Find(top?"tail":side<0?"wingroot_L":"wingroot_R");
            var pod=fan.transform.parent;
            var owner=root.GetComponent<AeroPart>();
            var part=pod.GetComponent<AeroPart>();
            if(!part||!owner||part.Joints.Length!=1)throw new InvalidOperationException("X-75 mount "+pod.name);
            var hidden=pod.GetComponentsInChildren<MeshRenderer>(true);
            float length=top?9.2f:12.48f;
            float radius=top?1.53f:1.52f;
            float mid=length*.5f;
            var nose=top?new Vector3(0,4.445f,-10.92f):new Vector3(side*6.91f,-.25f,3.92f);
            pod.SetParent(root,false);
            pod.SetPositionAndRotation(body.TransformPoint(nose-Vector3.forward*mid),body.rotation);
            var joint=part.Joints[0];
            joint.connectedPart=owner;
            joint.tensor=null;
            joint.anchor=new GameObject("X75 mount "+side).transform;
            joint.anchor.SetParent(root,false);
            joint.anchor.position=pod.TransformPoint(top?new Vector3(0,-1.57f,0):new Vector3(-side*.46f,.71f,0));
            // Match total dry power and maximum dry flow of the C-75.
            fan.staticThrust*=4f/3f;
            var fuel=AccessTools.Field(typeof(Turbofan),"fuelConsumptionMax");
            fuel.SetValue(fan,(float)fuel.GetValue(fan)*4f/3f);
            Gunship.Set(fan,"throttleRemap",new Vector2(0,C75S.MaxDry));
            var jet=pod.GetComponentsInChildren<JetNozzle>(true).Single();
            jet.transform.localPosition=new Vector3(0,0,-mid-(top?.98f:.61f));
            if(top){
                dorsal=fan;
                outlet=jet;
                var stages=AccessTools.Field(typeof(JetNozzle),"afterburners");
                var reference=Encyclopedia.Lookup["Fighter1"].unitPrefab.GetComponentsInChildren<JetNozzle>(true)
                    .Single(n=>n.name=="nozzle" && n.GetComponent<MeshFilter>() && ((Array)stages.GetValue(n)).Length>0);
                var fx=new GameObject("X-75 fixed burner").transform;
                fx.SetParent(pod,false);
                fx.localPosition=Vector3.back*mid;
                fx.localScale=Vector3.one*1.58f;
                C75S.InstallStage(fan,jet,reference,fx,fx);
            }else{
                SeatInlet(root,side);
            }

            var casing=Shell(pod,side,radius,length);
            var deck=root.GetComponent<MeshRenderer>();
            casing.sharedMaterial=deck.sharedMaterial;
            var blades=new AcMesh();
            Overwing.JetRotor(blades,side==0?1:side);
            var rotor=blades.Attach(pod,"X75 bypass fan",Vector3.forward*(mid-2.34f));
            rotor.transform.localScale=new Vector3(1.11f,1.11f,1);
            var lining=Hardware(pod,radius,length,top);
            Overwing.TrackPod(fan,deck,casing,rotor.transform,side==0?1:side,hidden);
            var lod=casing.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.022f,new Renderer[]{casing,lining,rotor}),new LOD(.001f,new Renderer[]{casing,lining})});
            lod.size=length+1;
            var hull=new AcMesh(false);
            hull.Turn(Skin,14,(-mid-.55f,.89f),(-mid,1.12f),(-mid*.4f,1.51f),(mid*.62f,1.62f),(mid,1.46f));
            var proxy=hull.Attach(pod,"X75 nacelle collider");
            var shape=proxy.GetComponent<MeshFilter>().sharedMesh;
            if(!top){
                // This is a semi-buried nacelle. Exclude the adjacent landing gear fairing,
                // flap and tail boom from its convex damage hull.
                var v=shape.vertices;
                for(int i=0;i<v.Length;i++){
                    var p=v[i];
                    float inset=p.z<-4.25f?-.20f:-.93f;
                    p.x=side*Mathf.Clamp(p.x*side,inset,1.45f);
                    p.y=Mathf.Min(p.y,p.z<-1?.73f:1.04f);
                    if(p.y<-.63f)p.x=side*Mathf.Max(p.x*side,-.52f);
                    v[i]=p;
                }
                shape.vertices=v;
                shape.RecalculateBounds();
            }
            pod.GetComponent<MeshCollider>().sharedMesh=shape;
            DestroyImmediate(proxy.gameObject);
        }

        static void SeatInlet(Transform root,int side)
        {
            var mf=root.GetComponent<MeshFilter>();
            var m=NativeMeshCopy.Read(mf.sharedMesh);
            var v=m.vertices;
            var frame=root.parent.worldToLocalMatrix*root.localToWorldMatrix;
            var inv=frame.inverse;
            for(int i=0;i<v.Length;i++){
                var p=frame.MultiplyPoint3x4(v[i]);
                var delta=new Vector3(p.x-side*6.91f,p.y+.25f,0);
                float clearance=Mathf.Max(0,1.495f-delta.magnitude);
                if(clearance>0)v[i]=inv.MultiplyPoint3x4(p+delta.normalized*clearance*
                    Mathf.Clamp01((9-p.z)/3)*Mathf.Clamp01((p.z+5)/3));
            }
            m.vertices=v;m.RecalculateBounds();m.RecalculateTangents();mf.sharedMesh=m;
        }

        // Stations from the approved straight-axis study. Only the hidden side of
        // each housing widens to meet its parent. All lip and nozzle rings are coaxial.
        static MeshRenderer Shell(Transform pod,int side,float r,float length)
        {
            var sections=side==0?new Vector4[]{
                new(.095f,.982f,0,0),new(.24f,1.003f,0,0),new(.66f,1.027f,.12f,0),new(1.49f,1.045f,.7f,0),
                new(2.95f,1.035f,1.18f,0),new(.56f*length,1.009f,1.34f,0),new(.72f*length,.962f,1.48f,0),
                new(.86f*length,.879f,1.26f,0),new(.97f*length,.77f,.13f,0),new(length,.746f,0,0)
            }:new Vector4[]{
                new(.095f,.982f,0,0),new(.26f,1.002f,0,0),new(.84f,1.035f,.25f,.29f),new(1.95f,1.059f,.61f,.84f),
                new(.38f*length,1.062f,.72f,1.08f),new(.64f*length,1.012f,.58f,.91f),new(.82f*length,.894f,.29f,.64f),
                new(.955f*length,.76f,.03f,.13f),new(length,.728f,0,0)
            };
            int rows=4*(sections.Length-1);
            var stations=new Vector4[rows+1];
            for(int j=0;j<rows;j++){
                int i=j/4;
                float t=j%4*.25f;
                var a=sections[Math.Max(0,i-1)];var b=sections[i];var c=sections[i+1];var d=sections[Math.Min(sections.Length-1,i+2)];
                stations[j]=b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
            }
            stations[rows]=sections[sections.Length-1];
            var shell=new AcMesh();
            shell.Surface(Skin,64,rows,(u,j)=>{
                var s=stations[j];
                float ca=Mathf.Cos(u*Tau),sa=Mathf.Sin(u*Tau),x=s.y*ca,y=s.y*sa;
                if(side==0){
                    float b=Mathf.Max(0,-sa);
                    x*=1+s.z*b*b*b*.84f;
                    y-=.34f*s.z*b*b;
                    float foot=Mathf.Clamp01((-y-.49f)/.63f);
                    x+=(float)Math.Tanh(5*ca)*.39f*foot*foot*Mathf.Min(1,s.z);
                }else{
                    float inward=Mathf.Max(0,-side*ca);
                    x-=side*s.w*inward*inward;
                    y+=s.z*Mathf.Pow(Mathf.Max(0,sa),3);
                }
                return new Vector3(x*r,y*r,length*.5f-s.x);
            },(u,j)=>new Vector2((392+stations[j].x*6.8f)/740,1-(623+(1-Mathf.Sin(u*Tau))*r*8.65f)/740),true,true);
            var cover=shell.Attach(pod,"X75 nacelle");
            cover.GetComponent<MeshFilter>().sharedMesh.RecalculateTangents();
            return cover;
        }

        static MeshRenderer Hardware(Transform pod,float r,float length,bool top)
        {
            float front=length*.5f,back=-front,f=(top?.746f:.728f)*r,exit=back-(top?.98f:.61f);
            var m=new AcMesh();
            m.Turn(Alloy,64,(front-.095f,r*.982f),(front-.04f,r*.971f),(front,r*.93f),(front-.014f,r*.905f),(front-.055f,r*.887f),(front-.13f,r*.873f));
            m.Turn(Cast,64,(front-.13f,r*.873f),(front-.26f,r*.858f),(front-.58f,r*.843f),(front-.98f,r*.839f));
            m.Turn(Inlet,64,(front-.98f,r*.839f),(front-1.33f,r*.824f),(front-1.46f,r*.807f),(front-1.47f,.001f));
            m.Turn(Barrel,64,(exit,f*.854f),(exit,f*.9f),(back-.32f,f*.979f),(back-.2f,f*.981f),(back-.12f,f),(back,f));
            m.Turn(Inlet,64,(back+.72f,.001f),(back+.71f,f*.684f),(back+.31f,f*.788f),(back-.24f,f*.8f),(exit,f*.854f));
            if(top){
                for(int i=0;i<16;i++){
                    float a=Tau*i/16;
                    m.Surface(i%2==0?Cast:Barrel,4,1,(u,j)=>P(a+(u-.5f)*.375f,
                        f*(j==0?.907f:.981f),j==0?exit:back-.32f),(u,j)=>new Vector2(u,j));
                }
            }else m.Turn(Cast,48,(exit+.07f,.001f),(exit+.12f,.12f),(back-.27f,.28f),(back+.11f,.45f),(back+.72f,.5f));
            return m.Attach(pod,"X75 inlet and exhaust");
        }
    }
}
