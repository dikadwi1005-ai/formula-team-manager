using System;
namespace Gridforge.Core {
/// <summary>Playback RPM and supplier routing, not OEM ECU telemetry.</summary>
public static class EngineTone {
    public static int Family(string team){
        switch(team){case "team-ferrari":case "team-haas":case "team-cadillac":return 1;
        case "team-red-bull-racing":case "team-racing-bulls":return 2;
        case "team-aston-martin":return 3;
        case "team-audi":return 4;
        default:return 0;}
    }
    static readonly float[] SpeedCeiling={24,36,47,58,69,79,88,98};
    public static int Gear(float speed){for(int i=0;i<SpeedCeiling.Length;i++)if(speed<SpeedCeiling[i])return i+1;return 8;}
    // Shift threshold includes a deadband to avoid repeated up/down shifts at
    // every 20Hz simulation sample near a gear boundary.
    public static int GearWithHysteresis(float speed,int previous){
        int g=Math.Max(1,Math.Min(8,previous));
        while(g<8&&speed>SpeedCeiling[g-1]+.65f)g++;
        while(g>1&&speed<SpeedCeiling[g-2]-1.7f)g--;
        return g;
    }
    public static float Rpm(float speed,int gear){
        gear=Math.Max(1,Math.Min(8,gear));float max=SpeedCeiling[gear-1];
        return RaceSim.clamp(Math.Max(4200,11500*speed/max),4200,11900);
    }
    public static float LaunchRpm(int id,float elapsed){
        // Different throttle settling/rev behavior per grid car; not an OEM sample.
        float phase=elapsed*(2.6f+(id%5)*.18f)+id*.89f;
        return 9350+(float)Math.Sin(phase)*570+(float)Math.Sin(phase*2.14f)*190;
    }
    // slight speed reduction on the wider line while side-by-side, based on
    // the actual relative turn radius rather than forcing a car onto the apex.
    public static float CornerSpeedScale(float signedCurvature,float lane,float referenceLane){
        float factor=1-signedCurvature*(lane-referenceLane);
        return RaceSim.clamp((float)Math.Sqrt(Math.Max(.75f,factor)),.93f,1.025f);
    }
}
}
