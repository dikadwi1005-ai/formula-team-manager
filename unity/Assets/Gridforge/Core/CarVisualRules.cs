using System;
namespace Gridforge.Core {
/// <summary>Reference-inspired visual behavior, not FIA ECU software or homologation telemetry.</summary>
public static class CarVisualRules {
    // Package selection uses the venue identity, not the legacy career order.
    // -1 is race/formation. 0..2 are FP1..FP3. 3..5 are qualifying.
    // Unverified venues conservatively keep conventional aero where appropriate.
    public static float RearAngle(string team,string venue,int session=-1){
        if(team=="team-ferrari"){
            // Bahrain FP1 is a test-inspired sandbox option in our fictional Bahrain
            // race weekend; Shanghai FP1 and Miami race reflect documented use.
            if((venue=="bahrain"||venue=="shanghai")&&session==0)return 180;
            switch(venue){
                case "miami":case "imola":case "monaco":case "catalunya":case "montreal":case "red-bull-ring":
                case "silverstone":case "spa":case "hungaroring":case "zandvoort":case "monza":case "baku":
                case "singapore":case "cota":case "mexico":case "interlagos":case "las-vegas":case "lusail":case "yas-marina":return 180;
            }
        }
        if(team=="team-red-bull-racing"){
            switch(venue){
                case "miami":case "imola":case "monaco":case "catalunya":case "montreal":case "red-bull-ring":case "silverstone":return -180;
            }
        }
        if(team=="team-mclaren"){
            if(venue=="hungaroring"&&session==0)return -166;
            if(venue=="monza"||venue=="baku")return -166;
        }
        return -32;
    }
    public static bool Rotating(string team,string venue,int session=-1)=>Math.Abs(RearAngle(team,venue,session))>90;
    public static float AeroProgress(float wing)=>Track.Smooth01(RaceSim.clamp(wing,0,1));
    public static float AeroDemand(Track track,float d,float speed,float wet,bool pit,bool restricted){
        if(pit||restricted||wet>=.6f||speed<=31)return 0;
        return track.AeroEnvelope(d,speed)*Track.Smooth01((speed-31)/9f);
    }
    public static bool EligibleAero(Track track,float d,float speed,float wet,bool pit,bool restricted)=>
        AeroDemand(track,d,speed,wet,pit,restricted)>.75f;
    public static float AdvanceAero(float current,float demand,float dt){
        float rate=demand<current?5.0f:3.6f;
        return RaceSim.clamp(current+RaceSim.clamp(demand-current,-rate*dt,rate*dt),0,1);
    }
    // Each path is a reversible function of one demand, with a bounded phase
    // offset selected by actual cross-section clearance. No wing translation.
    public static float WingPhase(float demand,int mode,bool upper){
        float t=RaceSim.clamp(demand,0,1);
        switch(mode){
            case 1:return Track.Smooth01(upper?t*1.23f:(t-.13f)/.87f);
            case 2:return Track.Smooth01(upper?(t-.13f)/.87f:t*1.23f);
            case 3:return Track.Smooth01(upper?t*1.4f:(t-.27f)/.73f);
            case 4:return Track.Smooth01(upper?(t-.27f)/.73f:t*1.4f);
            case 5:return Track.Smooth01(upper?t*1.65f:(t-.39f)/.61f);
            case 6:return Track.Smooth01(upper?(t-.39f)/.61f:t*1.65f);
            default:return Track.Smooth01(t);
        }
    }
    public struct LampSignal { public float rear,amber;public LampSignal(float r,float a){rear=r;amber=a;} }
    public static LampSignal Lights(int compound,float speed,float previousSpeed,float dt,float clock,bool onCourse,bool raceUnderway,bool startFailure,bool incident,bool restricted,bool harvesting){
        // Approximate safety cues, not unpublished supplier firmware. Wet rear lights never go dark.
        bool wet=compound>=3;
        float wave=clock*3.8f-(float)Math.Floor(clock*3.8f);
        bool flash=wave<.48f;
        bool sudden=dt>0&&(previousSpeed-speed)/dt>8.5f&&speed>12;
        bool hazard=onCourse&&(incident||startFailure||(raceUnderway&&speed<20f/3.6f));
        float rear=wet?.76f:0;
        if(onCourse&&(restricted||hazard||sudden||harvesting))rear=Math.Max(rear,flash?1f:wet?.58f:0);
        return new LampSignal(rear,hazard?(flash?1f:.04f):0);
    }
}
/// <summary>Device-independent orbit gesture and bounded camera settings.</summary>
public sealed class OrbitView {
    public float yaw=155,pitch=17,distance=11;
    public void Reset(float carHeading=0){yaw=VehicleMotion.WrapAngle(155+carHeading);pitch=22;distance=11;}
    public void Rotate(float horizontal,float vertical){yaw=VehicleMotion.WrapAngle(yaw+horizontal);pitch=RaceSim.clamp(pitch+vertical,7,78);}
    public void Zoom(float logarithmic){distance=RaceSim.clamp(distance*(float)Math.Exp(logarithmic),6.1f,48);}
    public Point3 Offset(){float y=yaw/VehicleMotion.RadToDeg,p=pitch/VehicleMotion.RadToDeg;float h=distance*(float)Math.Cos(p);return new Point3((float)Math.Sin(y)*h,distance*(float)Math.Sin(p),(float)Math.Cos(y)*h);}
}
}

