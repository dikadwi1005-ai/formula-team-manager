using System;
namespace Gridforge.Core {
[Serializable] public sealed class BahrainWeatherLook {
    public float sunIntensity,fogStart,fogEnd;
    public float[] sunColor,sky,horizon,ground,zenith;
    public void Validate(){
        BahrainLook.Range(sunIntensity,0,3,"sun intensity");
        BahrainLook.Range(fogStart,20,1000,"fog start");
        BahrainLook.Range(fogEnd,fogStart+100,5000,"fog end");
        foreach(var rgb in new[]{sunColor,sky,horizon,ground,zenith})BahrainLook.Rgb(rgb);
    }
}
[Serializable] public sealed class BahrainCameraLook {
    public float anchorSpacing,anchorAhead,tracksideOffset,tracksideHeight,tracksideLookAhead,tracksideFov;
    public float chaseDistance,chaseHeight,chaseLookAhead,chaseFov;
    public float onboardHeight,onboardBack,onboardLookAhead,onboardFov;
    public float aerialHeight,aerialBack,aerialFov,smoothing;
    public void Validate(){
        BahrainLook.Range(anchorSpacing,30,200,"camera spacing");BahrainLook.Range(anchorAhead,0,anchorSpacing,"camera ahead");
        BahrainLook.Range(tracksideOffset,8,40,"trackside offset");BahrainLook.Range(tracksideHeight,4,40,"trackside height");
        BahrainLook.Range(tracksideLookAhead,0,45,"trackside look");BahrainLook.Range(chaseDistance,5,30,"chase distance");
        BahrainLook.Range(chaseHeight,2,15,"chase height");BahrainLook.Range(chaseLookAhead,0,45,"chase look");
        BahrainLook.Range(onboardHeight,.7f,3,"onboard height");BahrainLook.Range(onboardBack,0,2,"onboard back");
        BahrainLook.Range(onboardLookAhead,10,80,"onboard look");BahrainLook.Range(aerialHeight,25,120,"aerial height");
        BahrainLook.Range(aerialBack,5,80,"aerial back");BahrainLook.Range(smoothing,1,30,"camera smoothing");
        foreach(float f in new[]{tracksideFov,chaseFov,onboardFov,aerialFov})BahrainLook.Range(f,25,85,"field of view");
    }
    public float Anchor(float distance)=>(float)Math.Floor(distance/anchorSpacing)*anchorSpacing+anchorAhead;
}
[Serializable] public sealed class BahrainLook {
    public BahrainWeatherLook dry,wet;
    public BahrainCameraLook camera;
    public float[] wetPavement;
    public float dryRoughness,wetRoughness,sunPitch,sunYaw,weatherStep,asphaltNormalStrength;
    public int asphaltNormalSize;
    public static float Blend(float a,float b,float wetness)=>a+(b-a)*Math.Max(0f,Math.Min(1f,wetness));
    public float Roughness(float weather)=>Blend(dryRoughness,wetRoughness,weather);
    internal static void Range(float v,float lo,float hi,string label){
        if(float.IsNaN(v)||float.IsInfinity(v)||v<lo||v>hi)throw new ArgumentException("Bahrain look: invalid "+label);
    }
    internal static void Rgb(float[] c){
        if(c==null||c.Length!=3)throw new ArgumentException("Bahrain look: invalid RGB");
        foreach(float v in c)Range(v,0,1,"RGB channel");
    }
    public void Validate(){
        if(dry==null||wet==null||camera==null)throw new ArgumentException("Bahrain look: missing profile");
        dry.Validate();wet.Validate();camera.Validate();Rgb(wetPavement);
        Range(asphaltNormalStrength,.05f,1,"asphalt normal strength");if(asphaltNormalSize<128||asphaltNormalSize>1024||(asphaltNormalSize&(asphaltNormalSize-1))!=0)throw new ArgumentException("Bahrain look: invalid normal map size");
        Range(dryRoughness,.5f,1,"dry roughness");Range(wetRoughness,.05f,dryRoughness,"wet roughness");
        Range(sunPitch,10,80,"sun pitch");Range(sunYaw,-360,360,"sun yaw");Range(weatherStep,.005f,.1f,"weather step");
        if(wet.fogEnd>=dry.fogEnd||wet.sunIntensity>=dry.sunIntensity)throw new ArgumentException("Bahrain look: wet weather must lower light and visibility");
    }
}
}
