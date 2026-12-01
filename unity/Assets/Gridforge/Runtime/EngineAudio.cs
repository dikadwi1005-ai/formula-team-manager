using System;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
public sealed class EngineAudio : MonoBehaviour {
    AudioSource source;AudioClip clip;volatile float targetRpm=4200,targetLoad=.15f,targetGain;volatile int family;
    double phase,turboPhase;float rpm=4200,load=.1f,gain=0;uint noise=0xA72431;
    const int Rate=44100;
    public void Build(){source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.spatialBlend=0;source.volume=.42f;
        clip=AudioClip.Create("Independent six-cylinder hybrid model",Rate*2,1,Rate,true,Fill);source.clip=clip;source.Play();}
    public void Set(string team,float speed,float previous,float dt,float distance,bool running,bool allowed){
        family=EngineTone.Family(team);targetRpm=EngineTone.Rpm(speed,EngineTone.Gear(speed));targetLoad=Mathf.Clamp01(.52f+(speed-previous)/Mathf.Max(.01f,dt)*.055f);
        targetGain=running&&allowed?Mathf.Clamp01(1-distance/175f)*Mathf.Lerp(.25f,1,speed/83f):0;
    }
    void Fill(float[] data){
        // Three combustion pulses per crank revolution; extra harmonic content
        // and turbo whine vary with the five supplier-inspired profiles.
        int f=family;double overtone= f==1?.52:f==2?.31:f==3?.45:f==4?.36:.39;
        double bite=f==1?.26:f==2?.36:f==3?.19:f==4?.28:.23;
        double whine=f==1?.045:f==2?.064:f==3?.068:f==4?.055:.05;
        for(int i=0;i<data.Length;i++){
            rpm+=(targetRpm-rpm)*.0012f;load+=(targetLoad-load)*.002f;gain+=(targetGain-gain)*.002f;
            phase+=Math.PI*2*rpm/60*3/Rate;if(phase>=Math.PI*2)phase-=Math.PI*2;
            turboPhase+=Math.PI*2*(350+rpm*.09)/Rate;if(turboPhase>=Math.PI*2)turboPhase-=Math.PI*2;
            noise^=noise<<13;noise^=noise>>17;noise^=noise<<5;double n=(noise&65535)/32768.0-1;
            double wave=Math.Sin(phase)*.49+Math.Sin(phase*2+.35)*overtone+Math.Sin(phase*3-.2)*bite+Math.Sin(turboPhase)*whine+Math.Sin(phase*5)*.045+n*.036;
            data[i]=(float)Math.Tanh(wave*1.2)*gain*(.45f+.55f*load)*.52f;
        }
    }
    void OnDestroy(){if(source){source.Stop();source.clip=null;}if(clip)Destroy(clip);}
}
}
