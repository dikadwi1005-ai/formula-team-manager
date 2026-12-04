using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using Gridforge.Core;
namespace Gridforge.UnityApp {
/// <summary>Bounded PCM playback of measured, cropped source recordings. No long sweeps or synthesized engine layers.</summary>
public sealed class EngineAudio : MonoBehaviour {
    sealed class Voice {
        public AudioSource a,b;public MobileSoundSample sa,sb;
        public int id=-1,gear=1,active,warmIndex;public bool touched,wanted,audible,external,focused;
        public string profile="",category="";public float gain,pan,rpm=4200,doppler=1,accel,nextSwitch,nextWarm,lastDamage=-10;
        public AudioSource Current=>active==0?a:b;
        public AudioSource Other=>active==0?b:a;
        public MobileSoundSample CurrentSample=>active==0?sa:sb;
    }
    sealed class Entry{public MobileSoundSample sample;public AudioClip clip;public float used;public bool failed,loading;}
    readonly Voice[] voices=new Voice[MobileEngineMix.Cars];
    readonly Dictionary<string,Entry> cache=new Dictionary<string,Entry>(MobileEngineMix.MaxCache+MobileEngineMix.MaxQueue);
    readonly List<Entry> queue=new List<Entry>(MobileEngineMix.MaxQueue);
    MobileSoundCatalog catalog;string root;bool ready,silent=true,launch;Coroutine loader;
    AudioSource crowd,wheelgun,fx;float lastGun=-10,nextTrim,lastFx=-10,fxUntil;
    int pendingFxId=-1;MobileSoundSample pendingFx;float pendingGain,pendingPan,pendingUntil;
    AudioSource Source(string label,bool loop){
        var node=new GameObject(label);node.transform.SetParent(transform,false);
        var a=node.AddComponent<AudioSource>();a.loop=loop;a.playOnAwake=false;a.spatialBlend=0;a.volume=0;a.dopplerLevel=0;return a;
    }
    public void Build(){
        crowd=Source("Recorded spectator field ambience",true);crowd.clip=Resources.Load<AudioClip>("Gridforge/Audio/grandstand");
        wheelgun=Source("Recorded impact wrench",false);wheelgun.clip=Resources.Load<AudioClip>("Gridforge/Audio/wheelgun");
        fx=Source("Single recorded event",false);
        if(!SoundPackInstall.Ready)return;
        try{catalog=SoundPackInstall.Catalog();root=SoundPackInstall.Root;ready=true;}
        catch(Exception ex){Debug.LogWarning("Mobile sound pack unavailable: "+ex.Message);return;}
        for(int i=0;i<voices.Length;i++)voices[i]=new Voice{a=Source("Mobile engine "+i+" A",true),b=Source("Mobile engine "+i+" B",true)};
    }
    Voice Find(int id){foreach(var v in voices)if(v!=null&&v.id==id)return v;return null;}
    void ResetVoice(Voice v){
        v.a.Stop();v.b.Stop();v.a.clip=v.b.clip=null;v.sa=v.sb=null;v.a.volume=v.b.volume=0;v.id=-1;v.gear=1;v.active=0;v.touched=v.wanted=v.audible=false;v.category="";v.profile="";v.accel=0;v.nextSwitch=0;v.nextWarm=0;v.warmIndex=0;v.lastDamage=-10;
    }
    public void BeginFrame(int[] selected){silent=false;if(!ready)return;foreach(var v in voices){v.touched=false;v.wanted=v.id>=0&&Array.IndexOf(selected,v.id)>=0;}}
    public void EndFrame(){if(!ready)return;foreach(var v in voices)if(!v.touched){v.audible=false;v.gain=0;}}
    Voice GetVoice(int id){
        var current=Find(id);if(current!=null)return current;
        Voice choice=null;
        foreach(var v in voices)if(!v.touched&&!v.wanted&&(choice==null||v.id<0||!v.audible&&choice.audible))choice=v;
        if(choice==null)return null;
        ResetVoice(choice);choice.id=id;choice.wanted=true;return choice;
    }
    AudioClip Request(MobileSoundSample sample,bool priority=false){
        if(sample==null||!ready)return null;
        if(cache.TryGetValue(sample.path,out var entry)){entry.used=Time.unscaledTime;return entry.clip;}
        if(queue.Count>=MobileEngineMix.MaxQueue){
            if(!priority)return null;
            var discard=queue[queue.Count-1];queue.RemoveAt(queue.Count-1);cache.Remove(discard.sample.path);
        }
        Trim();
        // At most a bounded number of decoded/in-flight clips.
        if(cache.Count>=MobileEngineMix.MaxCache+MobileEngineMix.MaxQueue+1)return null;
        var e=new Entry{sample=sample,used=Time.unscaledTime};cache.Add(sample.path,e);
        if(priority)queue.Insert(0,e);else queue.Add(e);
        if(loader==null)loader=StartCoroutine(Drain());
        return null;
    }
    IEnumerator Drain(){
        while(queue.Count>0){
            var e=queue[0];queue.RemoveAt(0);e.loading=true;
            using(var req=UnityWebRequestMultimedia.GetAudioClip(new Uri(Path.Combine(root,e.sample.path)).AbsoluteUri,AudioType.WAV)){
                req.timeout=10;
                ((DownloadHandlerAudioClip)req.downloadHandler).compressed=false;
                yield return req.SendWebRequest();
                if(req.result==UnityWebRequest.Result.Success){e.clip=DownloadHandlerAudioClip.GetContent(req);if(e.clip)e.clip.name=e.sample.path;else e.failed=true;}
                else e.failed=true;
            }
            e.loading=false;Trim();
            // Even a fast file read may not start another decode in the same frame.
            yield return null;
        }
        loader=null;
    }
    bool InUse(AudioClip clip){if(!clip)return false;if(fx&&fx.clip==clip)return true;foreach(var v in voices)if(v!=null&&(v.a.clip==clip||v.b.clip==clip))return true;return false;}
    void Trim(){
        while(cache.Count>=MobileEngineMix.MaxCache){
            string oldest=null;float time=float.PositiveInfinity;
            foreach(var kv in cache){var e=kv.Value;if(e.loading||queue.Contains(e)||InUse(e.clip)||e.used>=time)continue;oldest=kv.Key;time=e.used;}
            if(oldest==null)break;
            var entry=cache[oldest];if(entry.clip)Destroy(entry.clip);cache.Remove(oldest);
        }
    }
    public void SetLaunch(bool value){launch=value;}
    public void Silence(){
        if(silent)return;silent=true;pendingFx=null;pendingFxId=-1;
        foreach(var v in voices)if(v!=null)ResetVoice(v);
        if(crowd)crowd.Stop();if(fx){fx.Stop();fx.clip=null;}if(wheelgun)wheelgun.Stop();
        foreach(var e in queue)cache.Remove(e.sample.path);queue.Clear();
    }
    public void SetAmbience(bool exterior,bool grid,float scale){
        if(!crowd||!crowd.clip)return;float target=exterior&&scale>0&&scale<=2?.035f:0;
        if(target>0&&!crowd.isPlaying)crowd.Play();
        crowd.volume=Mathf.MoveTowards(crowd.volume,target,Time.unscaledDeltaTime*.16f);if(target==0&&crowd.volume<.001f)crowd.Stop();
    }
    void OneShot(Voice v,string kind,float distance,float gain){
        if(!ready||v==null||!v.audible||distance>38||Time.unscaledTime-lastFx<.42f)return;
        var sample=catalog.Effect(kind);if(sample==null)return;
        float now=Time.unscaledTime;
        // Events never interrupt a currently playing stronger effect or stack on one another.
        if(fx.isPlaying&&now<fxUntil)return;
        lastFx=now;var c=Request(sample,v.focused);float level=gain/(1+distance*.07f);
        if(c)PlayFx(c,level,v.pan);
        else {pendingFx=sample;pendingFxId=v.id;pendingGain=level;pendingPan=v.pan;pendingUntil=now+.30f;}
    }
    void PlayFx(AudioClip clip,float gain,float pan){
        fx.Stop();fx.clip=clip;fx.pitch=1;fx.panStereo=pan;fx.volume=Mathf.Min(.26f,gain);fx.Play();fxUntil=Time.unscaledTime+clip.length;
    }
    public void Event(int index,string category,float proximity){OneShot(Find(index),category,proximity,.25f);}
    public void DamageEvent(int index,string category,float proximity,bool repeating=false){
        var v=Find(index);if(v==null||!v.focused||Time.unscaledTime-v.lastDamage<(repeating?4f:.6f))return;
        v.lastDamage=Time.unscaledTime;OneShot(v,category,proximity,repeating?.13f:.26f);
    }
    public void PitGun(float proximity){
        if(!wheelgun||!wheelgun.clip||proximity>38||Time.unscaledTime-lastGun<.75f)return;
        lastGun=Time.unscaledTime;wheelgun.volume=.16f/(1+proximity*.07f);wheelgun.pitch=1;wheelgun.Play();
    }
    // No artificial surface layer: the same recording previously masqueraded as gravel, grass and kerb.
    public void SetSurface(int index,ContactSurface surface,float speed,float proximity){}
    static readonly string[] WarmBands={"low","mid","high","coast","idle"};
    public void SetCar(int index,string team,float speed,float previous,float dt,float distance,float pan,float radial,bool focused,bool onboard,bool stationary,bool running,bool allowed,float timeScale,bool formationRev=false,bool limiter=false){
        if(!ready||!running||!allowed||timeScale<=0||timeScale>2||(!focused&&distance>95)){MuteCar(index);return;}
        var v=GetVoice(index);if(v==null)return;
        v.touched=true;v.audible=true;v.focused=focused;
        string profile=SoundPackRouting.Profile(team);bool exterior=!(onboard&&focused);
        float now=Time.unscaledTime,acc=(speed-previous)/Mathf.Max(.05f,dt);
        v.accel=Mathf.Lerp(v.accel,acc,.32f);
        int gear=EngineTone.GearWithHysteresis(speed,v.gear);
        float rpm=launch||formationRev?EngineTone.LaunchRpm(index,now):EngineTone.Rpm(speed,gear);
        if(limiter)rpm=Mathf.Min(7600,rpm);
        bool coast=v.accel< -3.8f||(v.category=="coast"&&v.accel< -1.2f);
        string category=MobileEngineMix.Anchor(rpm,speed,launch||formationRev,coast,v.category);
        v.rpm=rpm;v.pan=exterior?Mathf.Clamp(pan,-.75f,.75f):0;
        v.doppler=stationary?Mathf.Clamp(343f/(343f+radial),.91f,1.09f):1;
        v.gain=MobileEngineMix.Gain(distance,focused,onboard);
        // RPM decreases at real upshifts; no multi-second sweep played over that change.
        if(focused&&gear<v.gear&&v.accel< -3.5f)OneShot(v,exterior?"backfire_ext":"backfire_int",distance,.11f);
        v.gear=gear;v.profile=profile;v.external=exterior;
        var sample=catalog.Engine(profile,category,exterior);
        if(sample!=null&&(v.CurrentSample!=sample)&&now>=v.nextSwitch){
            var clip=Request(sample,focused);
            if(clip){
                var next=v.Other;next.Stop();next.clip=clip;next.time=0;next.loop=true;next.panStereo=v.pan;next.volume=0;
                next.pitch=MobileEngineMix.Pitch(rpm,sample.rpm,v.doppler);next.Play();
                if(v.active==0)v.sb=sample;else v.sa=sample;
                v.active^=1;v.category=category;v.nextSwitch=now+.28f;
            }
        }
        // Stagger only five short focus-view anchors, never load banks of long clips.
        if(focused&&v.CurrentSample!=null&&now>=v.nextWarm&&queue.Count==0&&loader==null&&cache.Count<MobileEngineMix.MaxCache){
            v.nextWarm=now+.5f;
            var warm=catalog.Engine(profile,WarmBands[v.warmIndex++%WarmBands.Length],exterior);
            Request(warm);
        }
    }
    public void MuteCar(int index){var v=Find(index);if(v!=null){v.audible=false;v.gain=0;}}
    void Update(){
        if(!ready)return;float dt=Time.unscaledDeltaTime;
        foreach(var v in voices){
            var a=v.Current;var b=v.Other;
            a.volume=Mathf.MoveTowards(a.volume,v.audible?v.gain:0,dt*3.2f);
            b.volume=Mathf.MoveTowards(b.volume,0,dt*3.2f);
            if(v.CurrentSample!=null)a.pitch=Mathf.Lerp(a.pitch,MobileEngineMix.Pitch(v.rpm,v.CurrentSample.rpm,v.doppler),1-Mathf.Exp(-dt*16f));
            var fading=v.active==0?v.sb:v.sa;
            if(fading!=null)b.pitch=Mathf.Lerp(b.pitch,MobileEngineMix.Pitch(v.rpm,fading.rpm,v.doppler),1-Mathf.Exp(-dt*16f));
            // Keep the two-loop crossfade inside the voice's gain budget.
            float total=a.volume+b.volume;
            if(total>v.gain&&v.audible){float scale=v.gain/total;a.volume*=scale;b.volume*=scale;}
            a.panStereo=v.pan;b.panStereo=v.pan;
            if(b.clip&&b.volume<=.001f){b.Stop();b.clip=null;if(v.active==0)v.sb=null;else v.sa=null;}
            if(!v.audible&&a.volume<=.001f&&v.id>=0)ResetVoice(v);
        }
        if(pendingFx!=null){
            var v=Find(pendingFxId);
            if(Time.unscaledTime>pendingUntil||v==null||!v.audible)pendingFx=null;
            else if(cache.TryGetValue(pendingFx.path,out var e)&&e.clip){if(!fx.isPlaying)PlayFx(e.clip,pendingGain,pendingPan);pendingFx=null;}
        }
        if(fx&&!fx.isPlaying&&fx.clip)fx.clip=null;
        if(Time.unscaledTime>=nextTrim){nextTrim=Time.unscaledTime+2;Trim();}
    }
    void OnApplicationPause(bool paused){if(paused)Silence();}
    void OnDisable(){Silence();}
    void OnDestroy(){StopAllCoroutines();foreach(var e in cache.Values)if(e.clip)Destroy(e.clip);cache.Clear();queue.Clear();}
}
}
