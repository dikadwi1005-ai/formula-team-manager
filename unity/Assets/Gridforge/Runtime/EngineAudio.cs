using System;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
/// <summary>Five independent V6 power-unit profiles with continuous RPM, load,
/// launch revs, gear transients and distance/doppler. Optional licensed sample loops
/// only when supplied with verified supplier identity (see audio asset notes).</summary>
public sealed class EngineAudio : MonoBehaviour {
    const int Rate=44100,MaxVoices=24,TableLength=2048;
    static readonly float[] Whines={.050f,.045f,.064f,.068f,.055f};
    sealed class Voice {
        public volatile float targetRpm=4200,targetLoad=.15f,targetGain,targetPan,targetGear=1;
        public volatile int family;
        public float rpm=4200,load=.15f,gain,pan,gear=1,shift=1,noiseLow;public double phase,turboPhase;public uint noise;
    }
    AudioSource source;AudioClip clip;readonly Voice[] voices=new Voice[MaxVoices];
    readonly float[][] tables=new float[5][];readonly float[] sinTable=new float[TableLength];
    bool launch;
    public void Build(){
        for(int j=0;j<TableLength;j++)sinTable[j]=(float)Math.Sin(j*Math.PI*2/TableLength);
        for(int f=0;f<5;f++){
            tables[f]=new float[TableLength];double a=new[]{.39,.52,.31,.45,.36}[f],b=new[]{.23,.26,.36,.19,.28}[f];
            for(int j=0;j<TableLength;j++){double p=j*Math.PI*2/TableLength;tables[f][j]=(float)Math.Tanh((Math.Sin(p)*.49+Math.Sin(2*p+.35)*a+Math.Sin(3*p-.2)*b+Math.Sin(5*p)*.045)*1.2);}
        }
        for(int j=0;j<MaxVoices;j++)voices[j]=new Voice{noise=(uint)(0xA72431+j*1793),phase=(j*137)%TableLength};
        source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.spatialBlend=0;source.volume=.76f;
        clip=AudioClip.Create("Independent multi-car V6 hybrid model",Rate*2,2,Rate,true,Fill);source.clip=clip;source.Play();
    }
    public void SetLaunch(bool value){launch=value;}
    public void Silence(){for(int j=0;j<voices.Length;j++)if(voices[j]!=null)voices[j].targetGain=0;}
    // Main thread sets only small numeric values; audio thread never invokes Unity APIs.
    public void SetCar(int index,string team,float speed,float previous,float dt,float distance,float pan,float radial,bool focused,bool running,bool allowed,float timeScale){
        if(index<0||index>=MaxVoices||voices[index]==null)return;
        var v=voices[index];v.family=EngineTone.Family(team);int gear=EngineTone.Gear(speed);
        float rev=launch&&speed<2?EngineTone.LaunchRpm(index,Time.unscaledTime):EngineTone.Rpm(speed,gear);
        float doppler=focused?1:Mathf.Clamp(343f/(343f+radial),.80f,1.22f);
        v.targetRpm=Mathf.Clamp(rev*doppler,3200,15100);v.targetGear=gear;
        v.targetLoad=launch?.90f:Mathf.Clamp01(.47f+(speed-previous)/Mathf.Max(.01f,dt)*.065f);
        v.targetPan=focused?0:Mathf.Clamp(pan,-.9f,.9f);
        float attenuation=Mathf.Pow(Mathf.Clamp01(1-distance/160f),2);
        v.targetGain=running&&allowed&&timeScale>0?attenuation*(focused?.72f:.16f)*Mathf.Lerp(.58f,1,speed/78f):0;
        if(launch&&running&&allowed)v.targetGain=attenuation*(focused?.85f:.23f);
    }
    public void MuteCar(int index){if(index>=0&&index<voices.Length&&voices[index]!=null)voices[index].targetGain=0;}
    static float Sample(float[] table,double position){int a=(int)position;float t=(float)(position-a);return table[a]+(table[(a+1)&(TableLength-1)]-table[a])*t;}
    void Fill(float[] data){
        Array.Clear(data,0,data.Length);
        // Stable physical identity per car. At most five voices plus short outgoing fades.
        for(int j=0;j<voices.Length;j++){
            var v=voices[j];if(v==null)continue;
            float wanted=v.targetGain;if(wanted<.0001f&&v.gain<.0001f){v.gain=0;continue;}
            int f=Math.Max(0,Math.Min(4,v.family));float whine=Whines[f];
            float g=v.targetGear;if(g!=v.gear){v.gear=g;v.shift=.34f;}
            for(int i=0;i<data.Length-1;i+=2){
                v.rpm+=(v.targetRpm-v.rpm)*.0015f;v.load+=(v.targetLoad-v.load)*.003f;v.gain+=(wanted-v.gain)*.0023f;v.pan+=(v.targetPan-v.pan)*.002f;v.shift+=(1-v.shift)*.00065f;
                float pulse=v.rpm/60*3;
                v.phase+=pulse*TableLength/Rate;if(v.phase>=TableLength)v.phase-=TableLength;
                v.turboPhase+=(310+v.rpm*.092)*TableLength/Rate;if(v.turboPhase>=TableLength)v.turboPhase-=TableLength;
                v.noise^=v.noise<<13;v.noise^=v.noise>>17;v.noise^=v.noise<<5;float n=(v.noise&65535)/32768f-1;
                v.noiseLow+=(n-v.noiseLow)*.12f;
                float wave=Sample(tables[f],v.phase)+Sample(sinTable,v.turboPhase)*whine*v.load+v.noiseLow*(.08f+.07f*v.load);
                wave*=v.gain*v.shift*(.42f+.58f*v.load)*.64f;
                data[i]+=wave*(1-v.pan*.55f);data[i+1]+=wave*(1+v.pan*.55f);
            }
        }
        for(int i=0;i<data.Length;i++)data[i]=data[i]/(1+Math.Abs(data[i])*.33f);
    }
    void OnDestroy(){if(source){source.Stop();source.clip=null;}if(clip)Destroy(clip);}
}
}
