using System;
namespace Gridforge.Core {
public readonly struct TeamRaceProfile {
    public readonly float aero,drag,power,reliability;
    TeamRaceProfile(float a,float d,float p,float r){aero=a;drag=d;power=p;reliability=r;}
    public static TeamRaceProfile For(int id){
        // Deliberately modest, independent fictional tuning by stable source index.
        int k=(id%12+12)%12;
        return new TeamRaceProfile(((k*7+3)%13-6)*.0020f,((k*5+6)%11-5)*.0016f,((k*11+2)%13-6)*.0014f,.92f+((k*3)%7)*.025f);
    }
    public float SpeedFactor(float bend,float lapVariation,float development){
        bend=RaceSim.clamp(bend,0,1);
        return 1+aero*bend+(power-drag)*(1-bend)+lapVariation+development;
    }
    public static float LapVariation(long seed,int driver,int lap,float skill){
        unchecked {
            uint n=(uint)seed^(uint)(driver*1836311903)^(uint)(lap*805459861);
            n^=n>>16;n*=0x7feb352d;n^=n>>15;n*=0x846ca68b;n^=n>>16;
            return ((n&65535)/32767.5f-1)*(.0022f+Math.Max(0,1-skill)*.009f);
        }
    }
    public static float RivalGain(int team,int level){
        return Math.Max(0,level)*(.00115f+(team%4)*.00012f);
    }
    public static bool UpgradeDue(int team,int round,int rank,int field){
        // Slower teams prioritise catching up, with staggered engineering cycles.
        int cadence=rank>field*2/3?2:3;
        return round>=2&&(round+team)%cadence==0;
    }
}
}
