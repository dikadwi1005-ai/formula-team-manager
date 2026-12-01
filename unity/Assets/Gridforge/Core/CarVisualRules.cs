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
    public static bool EligibleAero(Track track,float d,float speed,float wet,bool pit,bool restricted){
        // Close in advance of the braking zone, not halfway through the corner.
        return !pit&&!restricted&&wet<.6f&&speed>31&&track.straight(d)&&track.straight(d+Math.Max(8,speed*.36f));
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

