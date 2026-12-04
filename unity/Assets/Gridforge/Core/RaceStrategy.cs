using System;
namespace Gridforge.Core {
/// <summary>Independent estimated stint cost, not real-world telemetry.</summary>
public static class RaceStrategy {
    public static float StintCost(int tyre,float wear,float laps,float wet,float length){
        float rate=(tyre==0?4.3f:tyre==1?3.1f:tyre==2?2.15f:tyre==3?3.5f:2.7f)*Math.Max(.78f,length/5000);
        laps=Math.Max(0,laps);
        float Integral(float threshold){float a=Math.Max(0,threshold-wear),b=Math.Max(0,threshold-wear+rate*laps);return (b*b-a*a)/(2*rate);}
        float weather=tyre<3?wet*27:tyre==3?Math.Abs(wet-.42f)*10:Math.Abs(wet-.85f)*12;
        return laps*(tyre*.65f+weather)+Integral(55)*.045f+Integral(25)*.22f;
    }
    public static bool UsedAlternative(RaceSim.Car c){for(int i=0;i<c.stints;i++)if(c.stintTyres[i]>=3||c.stintTyres[i]!=c.stintTyres[0])return true;return false;}
    public static int BestAvailable(RaceSim r,RaceSim.Car c,float remaining,bool different=false){
        int best=-1;float score=float.PositiveInfinity;
        for(int tyre=0;tyre<5;tyre++){
            if(c.tyreStock[tyre]<=0||different&&tyre==c.stintTyres[0]||r.wetness<.12f&&tyre>=3||r.wetness>.55f&&tyre<3)continue;
            float cost=StintCost(tyre,100,remaining,r.wetness,r.track.length);
            if(cost<score){score=cost;best=tyre;}
        }
        return best;
    }
    public static float PitGain(RaceSim r,RaceSim.Car c,int tyre,float remaining){
        if(tyre<0)return float.NegativeInfinity;
        float loss=r.pitLoss();
        return StintCost(c.tyre,c.wear,remaining,r.wetness,r.track.length)-StintCost(tyre,100,remaining,r.wetness,r.track.length)-loss-CrashDamage.RepairSeconds(c);
    }
    public static string Engineer(RaceSim r,RaceSim.Car c){
        if(c.punctured)return "Puncture confirmed. Box for fresh tyres.";
        if(r.fuelDelta(c)<-.15f)return "Fuel below target. Lift and coast; use conserve.";
        if(c.frontWingDamage>=.17f&&c.replaceFrontWing)return "Front wing damaged. Replacement is planned at the stop.";
        if(c.wear<25)return "Tyres are at the end of the stint. Prepare to box.";
        if(r.wetness>.28f&&c.tyre<3)return "Crossover reached. Consider intermediates or wets.";
        if(r.wetness<.10f&&c.tyre>=3)return "Track drying. Slicks are becoming the better option.";
        if(c.energy<15&&c.energyMode==2)return "Battery low. Harvest before the next attack.";
        return null;
    }
}
}
