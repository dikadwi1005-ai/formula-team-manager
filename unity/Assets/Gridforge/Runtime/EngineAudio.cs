using System;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
/// <summary>Recorded PCM bank with independent supplier playback families,
/// continuous phase/RPM, gain-limited spatial mix and shift hysteresis.
/// Generic 2024 source cars, not identified as actual 2026 power units.</summary>
public sealed class EngineAudio : MonoBehaviour {
    const int Rate=44100,MaxVoices=24,Bands=3;
    static readonly float[] ReferenceRpm={6000,8500,11000};
    public static readonly string[] Families={"mercedes","ferrari","rbpt_ford","honda","audi"};
    public static readonly string[] Layers={"low","mid","high"};
    sealed class Voice {
        public volatile float targetRpm=4200,targetLoad=.2f,targetGain,targetPan,targetGear=1,targetExterior;
        public volatile int family;
        public int requestedGear=1;public float rpm=4200,load=.2f,gain,pan,gear=1,shift=1,lowpass,exterior;
        public readonly double[] phase=new double[Bands];
    }
    AudioSource source,effects,crowd;AudioClip clip,tyre,wheelgun;
    readonly Voice[] voices=new Voice[MaxVoices];readonly float[][][] bank=new float[5][][];
    bool launch;float nextGun,nextSkid;
    static AudioClip Required(string name){
        var result=Resources.Load<AudioClip>("Gridforge/Audio/"+name);
        if(!result)throw new InvalidOperationException("Missing licensed race audio "+name);
        return result;
    }
    public void Build(){
        for(int f=0;f<Families.Length;f++){
            bank[f]=new float[Bands][];
            for(int k=0;k<Bands;k++){
                var loop=Required(Families[f]+"_"+Layers[k]);
                if(loop.channels!=1||loop.frequency!=Rate||loop.samples<Rate*.40f)throw new InvalidOperationException("Invalid recorded power-unit loop "+loop.name);
                bank[f][k]=new float[loop.samples];
                if(!loop.GetData(bank[f][k],0))throw new InvalidOperationException("Cannot read recorded power-unit PCM "+loop.name);
            }
        }
        for(int j=0;j<MaxVoices;j++){voices[j]=new Voice();for(int k=0;k<Bands;k++)voices[j].phase[k]=(j*1739+k*811)%bank[0][k].Length;}
        source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.spatialBlend=0;source.volume=.92f;source.priority=32;
        effects=gameObject.AddComponent<AudioSource>();effects.playOnAwake=false;effects.spatialBlend=0;effects.volume=.55f;
        crowd=gameObject.AddComponent<AudioSource>();crowd.playOnAwake=false;crowd.spatialBlend=0;crowd.loop=true;crowd.volume=0;crowd.clip=Required("grandstand");crowd.Play();
        tyre=Required("tyre_lock");wheelgun=Required("wheelgun");
        clip=AudioClip.Create("Recorded five-family power-unit mixer",Rate*2,2,Rate,true,Fill);source.clip=clip;source.Play();
    }
    public void SetLaunch(bool value){launch=value;}
    public void Silence(){foreach(var v in voices)if(v!=null)v.targetGain=0;if(crowd)crowd.volume=0;if(effects&&effects.isPlaying)effects.Stop();}
    public void SetAmbience(bool exterior,bool grid,float timeScale){
        if(!crowd)return;float target=timeScale<=0?0:grid?.08f:exterior?.035f:.008f;
        crowd.volume=Mathf.MoveTowards(crowd.volume,target,Time.unscaledDeltaTime*.38f);
    }
    public void PitGun(float proximity){
        if(!effects||proximity>36||Time.unscaledTime<nextGun)return;
        nextGun=Time.unscaledTime+.85f;effects.PlayOneShot(wheelgun,.45f*Mathf.Clamp01(1-proximity/44f));
    }
    public void TyreLock(float proximity){
        if(!effects||proximity>38||Time.unscaledTime<nextSkid)return;
        nextSkid=Time.unscaledTime+2.5f;effects.PlayOneShot(tyre,.14f*Mathf.Clamp01(1-proximity/50f));
    }
    // Only stationary exterior cameras apply full Doppler. Follow/onboard uses relative motion.
    public void SetCar(int index,string team,float speed,float previous,float dt,float distance,float pan,float radial,bool focused,bool onboard,bool stationary,bool running,bool allowed,float timeScale,bool formationRev=false){
        if(index<0||index>=MaxVoices||voices[index]==null)return;
        var v=voices[index];v.family=EngineTone.Family(team);
        int gear=EngineTone.GearWithHysteresis(speed,v.requestedGear);v.requestedGear=gear;
        float rev=launch&&speed<2?EngineTone.LaunchRpm(index,Time.unscaledTime):formationRev?EngineTone.LaunchRpm(index,Time.unscaledTime)*.74f:EngineTone.Rpm(speed,gear);
        float doppler=stationary?Mathf.Clamp(343f/(343f+radial),.84f,1.18f):1;
        v.targetRpm=Mathf.Clamp(rev*doppler,3600,13800);v.targetGear=gear;
        v.targetLoad=launch?.86f:formationRev?.70f:Mathf.Clamp01(.52f+(speed-previous)/Mathf.Max(.04f,dt)*.055f);
        v.targetExterior=onboard&&focused?0:1;
        v.targetPan=onboard&&focused?0:Mathf.Clamp(pan,-.82f,.82f);
        float attenuation=onboard&&focused?1:1/(1+Mathf.Pow(distance/30f,1.65f));
        float gain=focused?.92f:.30f; // bank RMS normalized; nearest three background voices only
        if(!onboard&&!stationary&&focused)gain=.83f;
        v.targetGain=running&&allowed&&timeScale>0?attenuation*gain*Mathf.Lerp(.65f,1,Mathf.Clamp01(speed/58f)):0;
        if(launch&&running&&allowed&&timeScale>0)v.targetGain=attenuation*(focused?.95f:.26f);
    }
    public void MuteCar(int index){if(index>=0&&index<voices.Length&&voices[index]!=null)voices[index].targetGain=0;}
    static float Sample(float[] table,double p){int a=(int)p;float t=(float)(p-a);return table[a]+(table[(a+1)%table.Length]-table[a])*t;}
    void Fill(float[] data){
        Array.Clear(data,0,data.Length);
        foreach(var v in voices){
            if(v==null)continue;
            float wanted=v.targetGain;if(wanted<.0001f&&v.gain<.0001f){v.gain=0;continue;}
            int f=Math.Max(0,Math.Min(4,v.family));var loops=bank[f];
            if(loops==null)continue;
            for(int k=0;k<Bands;k++)v.phase[k]%=loops[k].Length;
            float g=v.targetGear;if(g!=v.gear){v.gear=g;v.shift=.58f;}
            // Targets read once per PCM callback. No per-sample Unity calls, allocations or trigonometry.
            float rpm=v.targetRpm,load=v.targetLoad,pan=v.targetPan,exterior=v.targetExterior;
            for(int i=0;i<data.Length-1;i+=2){
                v.rpm+=(rpm-v.rpm)*.00046f;v.load+=(load-v.load)*.001f;v.gain+=(wanted-v.gain)*.0009f;
                v.pan+=(pan-v.pan)*.001f;v.shift+=(1-v.shift)*.00023f;v.exterior+=(exterior-v.exterior)*.001f;
                float band=Math.Max(0,Math.Min(2,(v.rpm-6000)/2500));int low=Math.Min(1,(int)band),hi=low+1;float t=band-low;
                t=t*t*(3-2*t);
                for(int k=0;k<Bands;k++){v.phase[k]+=Math.Max(.45,Math.Min(2.3,v.rpm/ReferenceRpm[k]));if(v.phase[k]>=loops[k].Length)v.phase[k]-=loops[k].Length;}
                // Constant-power blend without two costly trig calls per sample.
                float blend=1+.40f*t*(1-t)*4;
                float wave=(Sample(loops[low],v.phase[low])*(1-t)+Sample(loops[hi],v.phase[hi])*t)*blend;
                v.lowpass+=(wave-v.lowpass)*(.28f+.18f*v.load);
                wave=(wave*(.72f-.24f*v.exterior)+v.lowpass*(.28f+.24f*v.exterior))*v.gain*v.shift*(.56f+.44f*v.load);
                data[i]+=wave*(1-v.pan*.58f);data[i+1]+=wave*(1+v.pan*.58f);
            }
        }
        for(int i=0;i<data.Length;i++)data[i]=data[i]/(1+Math.Abs(data[i])*.60f);
    }
    void OnDestroy(){if(source){source.Stop();source.clip=null;}if(crowd)crowd.Stop();if(effects)effects.Stop();if(clip)Destroy(clip);}
}
}
