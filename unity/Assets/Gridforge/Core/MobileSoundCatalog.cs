using System;
using System.Collections.Generic;
using System.Linq;
namespace Gridforge.Core {
[Serializable] public sealed class MobileSoundSample {
    public string profile,view,category,name,path,sha256,sourcePath,sourceSha256,sourceCategory,sourceView;
    public int bytes,channels,anchor;
    public float seconds,rpm,periodHz,sourceOffset,estimatedRpm;public bool rpmCalibrated;
}
[Serializable] public sealed class MobileSoundCatalog {
    public const int ExpectedSamples=89;
    public int version,sampleRate;public MobileSoundSample[] samples;
    Dictionary<(string,string,string),MobileSoundSample> index;
    public void Validate(){
        if(version!=2||sampleRate!=24000||samples==null||samples.Length!=ExpectedSamples)throw new ArgumentException("Invalid mobile sound index");
        var lookup=new Dictionary<(string,string,string),MobileSoundSample>();
        var paths=new HashSet<string>(StringComparer.Ordinal);
        foreach(var s in samples){
            if(s==null||string.IsNullOrEmpty(s.path)||s.path.StartsWith("/",StringComparison.Ordinal)||s.path.Contains(":")||s.path.Contains("..")||s.path.Contains("\\")||!s.path.EndsWith(".wav",StringComparison.Ordinal)||s.path.Split('/').Length!=2||
                s.channels!=1||s.bytes<44||s.bytes>76844||!JavaMath.Finite(s.seconds)||!JavaMath.Finite(s.rpm)||s.seconds<=0||s.seconds>1.6f||!Hash(s.sha256)||!Hash(s.sourceSha256))throw new ArgumentException("Invalid mobile recording");
            if(!paths.Add(s.path)||lookup.ContainsKey((s.profile,s.view,s.category)))throw new ArgumentException("Duplicate mobile recording");
            lookup.Add((s.profile,s.view,s.category),s);
        }
        foreach(string profile in SoundPackCatalog.Profiles)foreach(string view in new[]{"internal","external"})foreach(string cat in new[]{"idle","low","mid","high","coast"}){
            if(!lookup.TryGetValue((profile,view,cat),out var s)||s.anchor<=0||s.rpm<2600||s.rpm>15000||s.seconds>.85f)throw new ArgumentException("Missing measured engine loop "+profile+"/"+view+"/"+cat);
        }
        foreach(string cat in new[]{"bodywork","puncture","skid_ext","skid_int","tyre_rolling","flat_tyre","gear_grind","backfire_int","backfire_ext"})if(!lookup.ContainsKey(("shared","both",cat)))throw new ArgumentException("Missing recorded event "+cat);
        index=lookup;
    }
    static bool Hash(string value)=>value!=null&&value.Length==64&&value.All(c=>c>='0'&&c<='9'||c>='a'&&c<='f');
    public MobileSoundSample Engine(string profile,string category,bool external)=>index.TryGetValue((profile,external?"external":"internal",category),out var s)?s:null;
    public MobileSoundSample Effect(string category)=>index.TryGetValue(("shared","both",category),out var s)?s:null;
}
public static class MobileEngineMix {
    public const int Cars=3,MaxCache=24,MaxQueue=6;
    public static string Anchor(float rpm,float speed,bool launch,bool coast,string prior){
        if(speed<1.8f&&!launch)return "idle";
        if(coast&&speed>14&&!launch)return "coast";
        if(prior=="idle"&&rpm<5650)return "idle";
        if(prior=="low"&&rpm>=5000&&rpm<8100)return "low";
        if(prior=="mid"&&rpm>=7200&&rpm<10400)return "mid";
        if(prior=="high"&&rpm>=9500)return "high";
        return rpm<5350?"idle":rpm<7700?"low":rpm<10000?"mid":"high";
    }
    public static float Gain(float distance,bool focused,bool onboard){
        float attenuation=1f/(1f+(distance/26f)*(distance/26f));
        if(focused&&onboard)return .64f;
        return (focused?.64f:.095f)*attenuation;
    }
    public static float Pitch(float rpm,float measured,float doppler)=>RaceSim.clamp(rpm/Math.Max(1,measured),.72f,1.38f)*RaceSim.clamp(doppler,.91f,1.09f);
}
}
