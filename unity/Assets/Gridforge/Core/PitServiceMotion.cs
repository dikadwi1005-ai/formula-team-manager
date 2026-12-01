using System;
namespace Gridforge.Core {
/// <summary>Presentation only. Pit duration/compound/repair and race classification
/// remain owned by the simulation. Normalized motion is deterministic at any playback speed.</summary>
public readonly struct PitServicePose {
    public readonly float approach,work,swap,clear,lift;
    public PitServicePose(float a,float w,float s,float c,float l){approach=a;work=w;swap=s;clear=c;lift=l;}
}
public static class PitServiceMotion {
    public static float Progress(float remaining,float total)=>total<=0?0:RaceSim.clamp(1-remaining/total,0,1);
    static float Ease(float a,float b,float t)=>Track.Smooth01((t-a)/(b-a));
    public static PitServicePose At(float progress){
        float p=RaceSim.clamp(progress,0,1);
        float a=Ease(0,.16f,p),c=Ease(.76f,.98f,p);
        return new PitServicePose(a,Ease(.13f,.30f,p)*(1-Ease(.64f,.80f,p)),Ease(.32f,.66f,p),c,a*(1-c));
    }
}
}
