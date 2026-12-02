using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using Gridforge.Core;

namespace Gridforge.UnityApp {
public sealed class EngineAudio : MonoBehaviour {
    const int MaxVoices=24,CacheLimit=48;
    sealed class Voice {
        public AudioSource a,b,fx,aux,surface;public string key="",profile="";public int gear=1,sequence,active;
        public float gain,pan,rate=1,surfaceGain,surfacePitch=1,lastEvent,lastAux,loadSince,fxUntil,auxUntil,lastDamage=-10;public bool audible,external,started;
        public AudioSource Current=>active==0?a:b;
        public AudioSource Other=>active==0?b:a;
    }
    sealed class Entry{public AudioClip clip;public float used;public bool loading,failed;}
    readonly Voice[] voices=new Voice[MaxVoices];
    readonly Dictionary<string,Entry> cache=new Dictionary<string,Entry>();
    SoundPackCatalog catalog;string root;bool launch,ready;AudioSource environment,crowd,wheelgun;float lastGun=-10;
    float nextAmbience;
    AudioSource Source(string label,bool loop){
        var node=new GameObject(label);node.transform.SetParent(transform,false);
        var a=node.AddComponent<AudioSource>();a.loop=loop;a.playOnAwake=false;a.spatialBlend=0;a.volume=0;a.dopplerLevel=0;return a;
    }
    public void Build(){
        crowd=Source("Recorded spectator field ambience",true);crowd.clip=Resources.Load<AudioClip>("Gridforge/Audio/grandstand");
        wheelgun=Source("Recorded impact wrench",false);wheelgun.clip=Resources.Load<AudioClip>("Gridforge/Audio/wheelgun");
        // No fallback oscillator, pitch table or synthetic engine. Missing pack is silent.
        if(!SoundPackInstall.Ready)return;
        try{catalog=SoundPackInstall.Catalog();root=SoundPackInstall.Root;ready=true;}
        catch(Exception ex){Debug.LogWarning("Sound pack not ready: "+ex.Message);return;}
        environment=Source("Track atmosphere",true);
    }
    Voice GetVoice(int i){
        if(voices[i]!=null)return voices[i];
        return voices[i]=new Voice{a=Source("Recorded engine "+i+" A",true),b=Source("Recorded engine "+i+" B",true),fx=Source("Recorded event "+i,false),aux=Source("Recorded mechanical "+i,false),surface=Source("Recorded surface rolling "+i,true)};
    }
    AudioClip Request(SoundSample sample){
        if(sample==null||!ready)return null;
        if(!cache.TryGetValue(sample.path,out var e)){
            e=new Entry{loading=true,used=Time.unscaledTime};cache.Add(sample.path,e);StartCoroutine(Load(sample,e));
        }
        e.used=Time.unscaledTime;return e.clip;
    }
    IEnumerator Load(SoundSample sample,Entry e){
        var file=Path.Combine(root,sample.path);
        using(var req=UnityWebRequestMultimedia.GetAudioClip(new Uri(file).AbsoluteUri,AudioType.OGGVORBIS)){
            var handler=(DownloadHandlerAudioClip)req.downloadHandler;handler.compressed=true;
            yield return req.SendWebRequest();
            if(req.result==UnityWebRequest.Result.Success){e.clip=DownloadHandlerAudioClip.GetContent(req);if(e.clip)e.clip.name=sample.path;}
            else {e.failed=true;Debug.LogWarning("Sound pack decode failed: "+sample.path);}
        }
        e.loading=false;Trim();
    }
    void Trim(){
        if(cache.Count<=CacheLimit)return;
        var usingClips=new HashSet<AudioClip>();
        foreach(var v in voices)if(v!=null)foreach(var a in new[]{v.a,v.b,v.fx,v.aux,v.surface})if(a.clip)usingClips.Add(a.clip);
        if(environment&&environment.clip)usingClips.Add(environment.clip);
        foreach(var key in cache.Where(k=>!k.Value.loading&&!usingClips.Contains(k.Value.clip)).OrderBy(k=>k.Value.used).Select(k=>k.Key).ToArray()){
            if(cache.Count<=CacheLimit)break;var e=cache[key];if(e.clip)Destroy(e.clip);cache.Remove(key);
        }
    }
    SoundSample Select(string profile,string category,bool external,int i){
        var sample=catalog.Choose(profile,category,external,i);
        if(sample!=null)return sample;
        if(category=="idle"||category=="low"||category=="mid"||category=="high"||category=="power"||category=="coast")
            return catalog.Choose(profile,"power",external,i)??catalog.Choose(profile,"mid",external,i)??catalog.Choose(profile,"low",external,i);
        return null;
    }
    public void SetLaunch(bool value){launch=value;}
    public void Silence(){
        foreach(var v in voices)if(v!=null){v.audible=false;v.gain=0;v.surfaceGain=0;foreach(var a in new[]{v.a,v.b,v.fx,v.aux,v.surface}){a.volume=0;a.Stop();}v.key="";}
        if(environment){environment.volume=0;environment.Stop();}
        if(crowd){crowd.volume=0;crowd.Stop();}if(wheelgun){wheelgun.volume=0;wheelgun.Stop();}
    }
    public void SetAmbience(bool exterior,bool grid,float timeScale){
        // Wind/rolling recordings are only available where their source definition fits.
        if(crowd&&crowd.clip){
            float target=exterior&&timeScale>0?(grid?.085f:.105f):0;
            if(target>0&&!crowd.isPlaying)crowd.Play();
            crowd.volume=Mathf.MoveTowards(crowd.volume,target,Time.unscaledDeltaTime*.25f);
            if(target==0&&crowd.volume<.001f)crowd.Stop();
        }
        if(!ready||!environment)return;
        if(timeScale<=0||!exterior){environment.volume=0;return;}
        if(!environment.clip&&Time.unscaledTime>=nextAmbience){
            nextAmbience=Time.unscaledTime+.4f;var clip=Request(Select("merc","wind",true,0));
            if(clip){environment.clip=clip;environment.Play();}
        }else if(environment.clip&&!environment.isPlaying)environment.Play();
        environment.volume=Mathf.MoveTowards(environment.volume,grid?.012f:.035f,Time.unscaledDeltaTime*.12f);
    }
    void OneShot(Voice v,string category,float distance,float gain,bool secondary=false){
        if(!ready||v==null||string.IsNullOrEmpty(v.profile)||distance>75)return;
        var selected=Select(v.profile,category,v.external,v.sequence++);
        if(selected==null)return;
        var c=Request(selected);if(!c){StartCoroutine(QueuedEvent(v,selected,distance,gain,secondary,category));return;}
        PlayEvent(v,c,distance,gain,secondary,category);
    }
    IEnumerator QueuedEvent(Voice v,SoundSample sample,float distance,float gain,bool secondary,string category){
        float deadline=Time.unscaledTime+.75f;
        while(v.audible&&Time.unscaledTime<deadline){var c=Request(sample);if(c){PlayEvent(v,c,distance,gain,secondary,category);yield break;}yield return null;}
    }
    void PlayEvent(Voice v,AudioClip c,float distance,float gain,bool secondary,string category){
        var source=secondary?v.aux:v.fx;
        source.Stop();source.clip=c;source.pitch=1;source.panStereo=v.pan;
        source.volume=gain/(1+distance*.065f);source.loop=false;source.Play();
        float duration=category=="upshift"||category=="downshift"?Mathf.Min(.65f,c.length):Mathf.Min(3f,c.length);if(secondary)v.auxUntil=Time.unscaledTime+duration;else v.fxUntil=Time.unscaledTime+duration;
    }
    public void Event(int index,string category,float proximity){
        if(!ready||index<0||index>=voices.Length)return;
        var v=voices[index];if(v==null||Time.unscaledTime-v.lastEvent<.35f)return;
        v.lastEvent=Time.unscaledTime;OneShot(v,category,proximity,.65f);
    }
    
    public void PitGun(float proximity){
        if(!wheelgun||!wheelgun.clip||proximity>65||Time.unscaledTime-lastGun<.55f)return;
        lastGun=Time.unscaledTime;wheelgun.volume=.7f/(1+proximity*.065f);wheelgun.pitch=1;wheelgun.Play();
    }
    public void SetSurface(int index,ContactSurface surface,float speed,float proximity){
        if(!ready||index<0||index>=voices.Length)return;var v=voices[index];if(v==null)return;
        v.surfaceGain=v.audible?SoundPackRouting.SurfaceGain(surface,speed)/(1+proximity*.045f):0;
        v.surfacePitch=Mathf.Clamp(.75f+speed/105,.75f,1.35f);
        if(v.surfaceGain>0&&!v.surface.isPlaying){
            var clip=Request(Select(v.profile,"tyre_rolling",v.external,index));
            if(clip){v.surface.clip=clip;v.surface.loop=true;v.surface.Play();}
        }
    }
    public void DamageEvent(int index,string category,float proximity,bool repeating=false){
        if(!ready||index<0||index>=voices.Length)return;
        var v=voices[index];if(v==null||!v.audible||Time.unscaledTime-v.lastDamage<(repeating?3.8f:.28f))return;
        v.lastDamage=Time.unscaledTime;OneShot(v,category,proximity,repeating?.36f:.82f,true);
    }
    public void SetCar(int index,string team,float speed,float previous,float dt,float distance,float pan,float radial,bool focused,bool onboard,bool stationary,bool running,bool allowed,float timeScale,bool formationRev=false,bool limiter=false){
        if(!ready||index<0||index>=MaxVoices)return;
        var v=GetVoice(index);v.profile=SoundPackRouting.Profile(team);v.external=!(onboard&&focused);
        v.audible=running&&allowed&&timeScale>0;if(!v.audible){MuteCar(index);return;}
        float acceleration=(speed-previous)/Mathf.Max(.04f,dt);
        int gear=EngineTone.GearWithHysteresis(speed,v.gear);
        string category=limiter?(speed<2?"idle":"low"):SoundPackRouting.EngineCategory(speed,acceleration,gear,launch||formationRev);
        float now=Time.unscaledTime;
        // Shift samples are actual recordings; do not try to layer a full RPM sweep over a loop.
        if(gear!=v.gear&&now-v.lastEvent>.6f){
            v.lastEvent=now;
            OneShot(v,gear>v.gear?"upshift":"downshift",distance,.46f);
            if(gear<v.gear)OneShot(v,v.external?"backfire_ext":"backfire_int",distance,.40f,true);
        }
        if(!v.started){v.started=true;if(speed<1.2f)OneShot(v,"start",distance,.45f,true);}
        v.gear=gear;v.pan=v.external?Mathf.Clamp(pan,-.82f,.82f):0;
        float att=focused&&onboard?1:1/(1+Mathf.Pow(distance/31f,1.6f));
        v.gain=att*(focused?.85f:.29f);
        float doppler=stationary?Mathf.Clamp(343/(343+radial),.86f,1.16f):1;
        // Only pitch the playback slightly for load/relative motion; the OGG files are untouched.
        v.rate=Mathf.Clamp(.89f+(EngineTone.Rpm(speed,gear)-4200)/16000f,.86f,1.34f)*doppler;
        string key=v.profile+":"+category+":"+v.external;
        if(key!=v.key&&now>=v.loadSince){
            var choice=Select(v.profile,category,v.external,index+v.sequence);
            var loop=Request(choice);
            if(loop){
                var next=v.Other;next.Stop();next.clip=loop;next.time=0;next.loop=true;next.pitch=v.rate;next.panStereo=v.pan;next.volume=0;next.Play();
                v.active^=1;v.key=key;v.loadSince=now+.30f;
                // Warm the corresponding event clips for asynchronous local decode.
                foreach(var name in new[]{"upshift","downshift","skid_ext","skid_int",v.external?"backfire_ext":"backfire_int","bodywork","puncture","flat_tyre","tyre_rolling","turbo","transmission","gear_grind","traction_control","wind"})
                    Request(Select(v.profile,name,v.external,index));
            }
        }
        if(now-v.lastAux>7f&&speed>12){
            v.lastAux=now;
            OneShot(v,acceleration>2?"turbo":v.external?"tyre_rolling":"transmission",distance,.10f,true);
        }
    }
    public void MuteCar(int i){if(i>=0&&i<voices.Length&&voices[i]!=null){voices[i].audible=false;voices[i].gain=0;voices[i].surfaceGain=0;}}
    void Update(){
        if(!ready)return;float dt=Time.unscaledDeltaTime;
        foreach(var v in voices)if(v!=null){
            var a=v.Current;var b=v.Other;
            a.volume=Mathf.MoveTowards(a.volume,v.audible?v.gain:0,dt*5);b.volume=Mathf.MoveTowards(b.volume,0,dt*5);
            a.pitch=Mathf.MoveTowards(a.pitch,v.rate,dt*2);a.panStereo=v.pan;b.panStereo=v.pan;
            if(b.volume<=.001f){b.Stop();b.clip=null;}
            if(!v.audible&&a.volume<=.001f){a.Stop();a.clip=null;v.key="";}
            v.surface.volume=Mathf.MoveTowards(v.surface.volume,v.audible?v.surfaceGain:0,dt*2.2f);
            v.surface.pitch=Mathf.MoveTowards(v.surface.pitch,v.surfacePitch,dt*2);v.surface.panStereo=v.pan;
            if(v.surface.volume<.001f&&v.surfaceGain<=0){v.surface.Stop();v.surface.clip=null;}
            if(!v.audible){v.fx.Stop();v.aux.Stop();v.surfaceGain=0;}
            if(Time.unscaledTime>v.fxUntil)v.fx.Stop();if(Time.unscaledTime>v.auxUntil)v.aux.Stop();
            if(!v.fx.isPlaying)v.fx.clip=null;if(!v.aux.isPlaying)v.aux.clip=null;
        }
        if(Time.frameCount%120==0)Trim();
    }
    void OnDestroy(){foreach(var e in cache.Values)if(e.clip)Destroy(e.clip);cache.Clear();}
}
}
