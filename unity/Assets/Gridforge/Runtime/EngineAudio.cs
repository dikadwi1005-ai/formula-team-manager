using System;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
/// <summary>Recorded F1 track audio as continuous RPM-controlled, crossfaded loops.
/// Source cars/suppliers are unidentified 2024 recordings. Per-supplier shaping
/// is a playback approximation, not genuine five-supplier 2026 capture.</summary>
public sealed class EngineAudio : MonoBehaviour {
    const int Rate=44100,MaxVoices=24;
    static readonly float[] ReferenceRpm={7200,9400,11500};
    static readonly float[] Tone={.11f,.07f,.19f,.15f,.13f};
    static readonly float[] Trim={1f,.96f,1.045f,1.018f,.983f};
    sealed class Voice {
        public volatile float targetRpm=4200,targetLoad=.15f,targetGain,targetPan,targetGear=1;
        public volatile int family;
        public float rpm=4200,load=.15f,gain,pan,gear=1,shift=1,lowpass;
        public readonly double[] phase=new double[3];
    }
    AudioSource source,effects,crowd;AudioClip clip,passA,passB,tyre,wheelgun;readonly Voice[] voices=new Voice[MaxVoices];
    readonly float[][] bank=new float[3][];
    bool launch;float nextPass,nextGun,nextSkid;int passVariant;
    static AudioClip Required(string name){
        var clip=Resources.Load<AudioClip>("Gridforge/Audio/"+name);
        if(!clip)throw new InvalidOperationException("Missing licensed race audio "+name);
        return clip;
    }
    public void Build(){
        for(int j=0;j<bank.Length;j++){
            var loop=Required(new[]{"engine_low","engine_mid","engine_high"}[j]);
            if(loop.channels!=1||loop.frequency!=Rate)throw new InvalidOperationException("Invalid recorded engine loop "+loop.name);
            bank[j]=new float[loop.samples];if(!loop.GetData(bank[j],0))throw new InvalidOperationException("Cannot read recorded PCM loop "+loop.name);
        }
        for(int j=0;j<MaxVoices;j++){
            voices[j]=new Voice();
            for(int k=0;k<3;k++)voices[j].phase[k]=(j*137+k*881)%bank[k].Length;
        }
        source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.spatialBlend=0;source.volume=.85f;
        effects=gameObject.AddComponent<AudioSource>();effects.playOnAwake=false;effects.spatialBlend=0;effects.volume=.72f;
        crowd=gameObject.AddComponent<AudioSource>();crowd.playOnAwake=false;crowd.spatialBlend=0;crowd.loop=true;crowd.volume=0;
        crowd.clip=Required("grandstand");crowd.Play();
        passA=Required("f1_pass_a");passB=Required("f1_pass_b");tyre=Required("tyre_lock");wheelgun=Required("wheelgun");
        clip=AudioClip.Create("Recorded F1 RPM mixer",Rate*2,2,Rate,true,Fill);source.clip=clip;source.Play();
    }
    public void SetLaunch(bool value){launch=value;}
    public void Silence(){for(int j=0;j<voices.Length;j++)if(voices[j]!=null)voices[j].targetGain=0;if(crowd)crowd.volume=0;if(effects&&effects.isPlaying)effects.Stop();}
    public void SetAmbience(bool exterior,bool grid,float timeScale){
        if(!crowd)return;
        float target=timeScale<=0?0:grid?.13f:exterior?.047f:.012f;
        crowd.volume=Mathf.MoveTowards(crowd.volume,target,Time.unscaledDeltaTime*.42f);
    }
    public void TrackPass(float proximity,float speed){
        if(!effects||launch||proximity>26||speed<32||Time.unscaledTime<nextPass)return;
        var one=(passVariant++&1)==0?passA:passB;nextPass=Time.unscaledTime+one.length*.75f;
        effects.PlayOneShot(one,.16f);
    }
    public void PitGun(float proximity){
        if(!effects||proximity>36||Time.unscaledTime<nextGun)return;
        nextGun=Time.unscaledTime+.85f;effects.PlayOneShot(wheelgun,.58f*Mathf.Clamp01(1-proximity/44f));
    }
    public void TyreLock(float proximity){
        if(!effects||proximity>38||Time.unscaledTime<nextSkid)return;
        nextSkid=Time.unscaledTime+2.5f;effects.PlayOneShot(tyre,.19f*Mathf.Clamp01(1-proximity/50f));
    }
    // Main thread supplies targets; streaming callback does not call Unity APIs.
    public void SetCar(int index,string team,float speed,float previous,float dt,float distance,float pan,float radial,bool focused,bool running,bool allowed,float timeScale){
        if(index<0||index>=MaxVoices||voices[index]==null)return;
        var v=voices[index];v.family=EngineTone.Family(team);int gear=EngineTone.Gear(speed);
        float rev=launch&&speed<2?EngineTone.LaunchRpm(index,Time.unscaledTime):EngineTone.Rpm(speed,gear);
        float doppler=focused?1:Mathf.Clamp(343f/(343f+radial),.80f,1.22f);
        v.targetRpm=Mathf.Clamp(rev*doppler,3400,14800);v.targetGear=gear;
        v.targetLoad=launch?.91f:Mathf.Clamp01(.52f+(speed-previous)/Mathf.Max(.01f,dt)*.07f);
        v.targetPan=focused?0:Mathf.Clamp(pan,-.9f,.9f);
        float attenuation=Mathf.Pow(Mathf.Clamp01(1-distance/170f),1.65f);
        v.targetGain=running&&allowed&&timeScale>0?attenuation*(focused?.78f:.22f)*Mathf.Lerp(.68f,1,speed/78f):0;
        if(launch&&running&&allowed&&timeScale>0)v.targetGain=attenuation*(focused?.90f:.27f);
    }
    public void MuteCar(int index){if(index>=0&&index<voices.Length&&voices[index]!=null)voices[index].targetGain=0;}
    static float Sample(float[] table,double p){int a=(int)p;float t=(float)(p-a);return table[a]+(table[(a+1)%table.Length]-table[a])*t;}
    void Fill(float[] data){
        Array.Clear(data,0,data.Length);
        for(int j=0;j<voices.Length;j++){
            var v=voices[j];if(v==null)continue;
            float wanted=v.targetGain;if(wanted<.0001f&&v.gain<.0001f){v.gain=0;continue;}
            int f=Math.Max(0,Math.Min(4,v.family));
            float g=v.targetGear;if(g!=v.gear){v.gear=g;v.shift=.48f;}
            for(int i=0;i<data.Length-1;i+=2){
                v.rpm+=(v.targetRpm-v.rpm)*.00095f;v.load+=(v.targetLoad-v.load)*.0022f;v.gain+=(wanted-v.gain)*.0018f;v.pan+=(v.targetPan-v.pan)*.0018f;v.shift+=(1-v.shift)*.00063f;
                float band=Math.Max(0,Math.Min(2,(v.rpm-7200)/2150));
                int low=Math.Min(1,(int)band),hi=low+1;float t=band-low;
                for(int k=0;k<3;k++){v.phase[k]+=Math.Max(.38,Math.Min(2.4,v.rpm/ReferenceRpm[k]*Trim[f]));if(v.phase[k]>=bank[k].Length)v.phase[k]-=bank[k].Length;}
                float wave=Sample(bank[low],v.phase[low])*(float)Math.Cos(t*Math.PI*.5)+Sample(bank[hi],v.phase[hi])*(float)Math.Sin(t*Math.PI*.5);
                v.lowpass+=(wave-v.lowpass)*(Tone[f]+v.load*.11f);
                wave=(wave*(.50f+.36f*v.load)+v.lowpass*(.50f-.36f*v.load))*v.gain*v.shift*(.43f+.57f*v.load);
                data[i]+=wave*(1-v.pan*.55f);data[i+1]+=wave*(1+v.pan*.55f);
            }
        }
        for(int i=0;i<data.Length;i++)data[i]=data[i]/(1+Math.Abs(data[i])*.42f);
    }
    void OnDestroy(){if(source){source.Stop();source.clip=null;}if(crowd)crowd.Stop();if(effects)effects.Stop();if(clip)Destroy(clip);}
}
}
