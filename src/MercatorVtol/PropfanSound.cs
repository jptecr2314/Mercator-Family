using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Use the aircraft's registered 3D sources, mixer, cockpit switch and Doppler.
    // No new voices. Only the two propfan clones call Install, before spawning.
    public sealed class PropfanSound : MonoBehaviour
    {
        static Dictionary<string,AudioClip> bank;
        [SerializeField] Turbofan[] engines;
        [SerializeField] AudioSource[] rows,cores;
        [SerializeField] AudioSource farFront,farBack;
        [SerializeField] AudioClip inside;
        AudioClip[] active;

        static void Load()
        {
            if(bank!=null && bank["Rotor"])return;
            var clips=new Dictionary<string,AudioClip>();
            using(var r=new BinaryReader(typeof(PropfanSound).Assembly.GetManifestResourceStream("Propfan.pcm"))){
                int rate=r.ReadInt32(),size=r.ReadInt32();
                var data=new float[size];
                for(int k=0;k<6;k++){
                    string name=r.ReadString();
                    for(int i=0;i<size;i++)data[i]=r.ReadInt16()/32768f;
                    var clip=AudioClip.Create("Mercator 10+10 "+name,size,1,rate,false);
                    if(!clip.SetData(data,0))throw new InvalidOperationException("Could not load "+name);
                    clips.Add(name,clip);
                }
            }
            bank=clips;
        }
        static AudioSource Assign(Component owner,string field,string sound)
        {
            var src=(AudioSource)AccessTools.Field(owner.GetType(),field).GetValue(owner);
            src.clip=bank[sound];
            src.loop=true;
            return src;
        }
        internal static void Install(Aircraft a)
        {
            Load();
            var mix=a.gameObject.AddComponent<PropfanSound>();
            mix.engines=a.GetComponentsInChildren<Turbofan>(true);
            mix.rows=new AudioSource[mix.engines.Length];
            mix.cores=new AudioSource[mix.engines.Length];
            mix.inside=bank["Cabin"];
            for(int i=0;i<mix.engines.Length;i++){
                var engine=mix.engines[i];
                Gunship.Set(engine,"interiorSpoolSound",mix.inside);
                Gunship.Set(engine,"exteriorSpoolSound",bank["Rotor"]);
                Gunship.Set(engine,"turbineAudioBasePitch",.3f);
                Gunship.Set(engine,"turbineAudioPitchRange",.7f);
                mix.rows[i]=Assign(engine,"turbineSpoolAudio","Rotor");
                mix.cores[i]=Assign(engine,"turbineIntakeAudio","Core");
            }
            Gunship.Set(a,"turbineAirInteriorSound",bank["Hull"]);
            Gunship.Set(a,"turbineAirExteriorSound",bank["Wash"]);
            Assign(a,"turbineAirAudio","Wash");
            Assign(a,"intakeAirAudio","Wash");
            Assign(a,"exhaustAirMinAudio","Core");
            Assign(a,"exhaustAirMaxAudio","Wash");
            mix.farFront=Assign(a,"intakeAirDistantAudio","Far");
            mix.farBack=Assign(a,"exhaustAirDistantAudio","Far");
        }

        void LateUpdate()
        {
            if(engines==null)return;
            if(active==null)active=new AudioClip[engines.Length];
            float sum=0;
            int count=0;
            for(int i=0;i<engines.Length;i++){
                var engine=engines[i];var row=rows[i];var core=cores[i];
                float rpm=engine && engine.isActiveAndEnabled ? Mathf.Abs(engine.GetRPM()) : 0;
                float ratio=Mathf.Clamp01(rpm/3000f);
                if(ratio>.001f){sum+=ratio;count++;}
                if(!row || !core)continue;
                bool audible=row.isActiveAndEnabled && ratio>.001f;
                if(!audible){
                    if(active[i] || row.enabled){row.volume=0;core.volume=0;}
                    active[i]=null;
                    continue;
                }
                // Offset the broadband content without cancelling the blade tone.
                // The game's cockpit switch restarts each source at a random phase.
                if(row.clip && active[i]!=row.clip){
                    row.timeSamples=(i*15750)%row.clip.samples;
                    if(core.isActiveAndEnabled)core.timeSamples=(i*22433)%core.clip.samples;
                    active[i]=row.clip;
                }
                bool cockpit=row.clip==inside;
                float start=Mathf.SmoothStep(0,1,Mathf.Clamp01(ratio*9));
                row.pitch=Mathf.Max(.025f,ratio);
                row.volume=start*(.095f+.26f*ratio)*(cockpit?.78f:1);
                core.pitch=.33f+.67f*ratio;
                core.volume=cockpit?0:Mathf.Min(1,ratio*20)*(.125f+.085f*ratio);
            }
            // Native distance fading stays in charge. Suppress the stock speed-only
            // fly-by when all shafts have wound down.
            float mean=count==0?0:sum/count;
            if(farFront && farBack){
                farFront.pitch=farBack.pitch=Mathf.Max(.025f,mean);
                if(count==0)farFront.volume=farBack.volume=0;
            }
        }
    }
}
