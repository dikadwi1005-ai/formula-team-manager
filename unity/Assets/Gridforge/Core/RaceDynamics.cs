using System;
namespace Gridforge.Core {
public enum DirtyAirLevel { Low, Medium, High }
public enum MechanicalLevel { Low, Medium, High, VeryHigh }
public enum FaultSystem { Engine, ERS, Gearbox }
public sealed class MechanicalFault {
    public readonly string name;public readonly FaultSystem system;public readonly float speedLoss,energyLoss,serviceTime;public readonly bool terminal;
    public MechanicalFault(string name,FaultSystem system,float speedLoss,float energyLoss,float serviceTime,bool terminal=false){
        this.name=name;this.system=system;this.speedLoss=speedLoss;this.energyLoss=energyLoss;this.serviceTime=serviceTime;this.terminal=terminal;
    }
}
public sealed class RaceDynamics {
    public DirtyAirLevel DirtyAir=DirtyAirLevel.Medium;
    public MechanicalLevel Mechanical=MechanicalLevel.Medium;
    public readonly TrackRaceProfile Profile;
    readonly JavaRandom faults;
    public float Rubber {get;private set;}
    public static readonly int[] SeasonRetirementTargets={12,15,18,23};
    // Independent diagnostic states; not the mod's proprietary tables.
    public static readonly MechanicalFault[] Faults={
        new MechanicalFault("Fuel pressure loss",FaultSystem.Engine,.06f,0,4),
        new MechanicalFault("Ignition misfire",FaultSystem.Engine,.08f,0,5),
        new MechanicalFault("Turbo boost leak",FaultSystem.Engine,.10f,0,7),
        new MechanicalFault("Coolant temperature warning",FaultSystem.Engine,.04f,0,4),
        new MechanicalFault("Oil pressure warning",FaultSystem.Engine,.08f,0,5),
        new MechanicalFault("Throttle actuator",FaultSystem.Engine,.09f,0,6),
        new MechanicalFault("Injector imbalance",FaultSystem.Engine,.07f,0,5),
        new MechanicalFault("Turbo shaft failure",FaultSystem.Engine,.30f,0,0,true),
        new MechanicalFault("Critical oil pressure",FaultSystem.Engine,.30f,0,0,true),
        new MechanicalFault("Cylinder failure",FaultSystem.Engine,.30f,0,0,true),
        new MechanicalFault("Coolant leak",FaultSystem.Engine,.30f,0,0,true),
        new MechanicalFault("Battery derating",FaultSystem.ERS,.02f,.34f,5),
        new MechanicalFault("Inverter cooling warning",FaultSystem.ERS,.03f,.32f,6),
        new MechanicalFault("Energy sensor failure",FaultSystem.ERS,.01f,.24f,4),
        new MechanicalFault("Limited regeneration",FaultSystem.ERS,.02f,.43f,5),
        new MechanicalFault("Deployment interruption",FaultSystem.ERS,.03f,.50f,5),
        new MechanicalFault("Insulation warning",FaultSystem.ERS,.02f,.30f,6),
        new MechanicalFault("Battery balancing",FaultSystem.ERS,.01f,.25f,4),
        new MechanicalFault("Battery isolation failure",FaultSystem.ERS,.20f,1,0,true),
        new MechanicalFault("Inverter failure",FaultSystem.ERS,.18f,1,0,true),
        new MechanicalFault("High voltage shutdown",FaultSystem.ERS,.22f,1,0,true),
        new MechanicalFault("Motor generator failure",FaultSystem.ERS,.20f,1,0,true),
        new MechanicalFault("Slow gear selection",FaultSystem.Gearbox,.04f,0,4),
        new MechanicalFault("Shift pressure drop",FaultSystem.Gearbox,.05f,0,5),
        new MechanicalFault("Gear position sensor",FaultSystem.Gearbox,.05f,0,4),
        new MechanicalFault("Clutch slip",FaultSystem.Gearbox,.06f,0,5),
        new MechanicalFault("Gearbox overheating",FaultSystem.Gearbox,.05f,0,6),
        new MechanicalFault("Seventh gear unavailable",FaultSystem.Gearbox,.07f,0,5),
        new MechanicalFault("Hydraulic actuator warning",FaultSystem.Gearbox,.06f,0,6),
        new MechanicalFault("Gearbox seizure",FaultSystem.Gearbox,.25f,0,0,true),
        new MechanicalFault("Clutch failure",FaultSystem.Gearbox,.25f,0,0,true),
        new MechanicalFault("Gear train failure",FaultSystem.Gearbox,.25f,0,0,true),
        new MechanicalFault("Hydraulic pressure failure",FaultSystem.Gearbox,.25f,0,0,true)
    };
    public RaceDynamics(Track t,long seed){Profile=TrackRaceProfile.For(t.key);faults=new JavaRandom(seed^0x326779adL);}
    public static MechanicalFault Fault(int code)=>code<=0||code>Faults.Length?null:Faults[code-1];
    public static float Wake(float seconds,float lateral,float corner,DirtyAirLevel preset){
        float scale=preset==DirtyAirLevel.Low?.62f:preset==DirtyAirLevel.High?1.38f:1;
        float follow=RaceSim.clamp((1.65f-seconds)/1.5f,0,1)*RaceSim.clamp(1-Math.Abs(lateral)/4.3f,0,1);
        return scale*follow*RaceSim.clamp(corner,0,1);
    }
    public static bool BlueFlag(float trailingProgress,float approachingProgress,float rearGap,float length){
        return length>0&&approachingProgress-trailingProgress>length*.70f&&rearGap>=0&&rearGap<72;
    }
    public static bool Impeding(float gap,float lateral,float flyingSpeed,float slowSpeed){
        return gap>0&&gap<34&&Math.Abs(lateral)<2.25f&&flyingSpeed>slowSpeed+5;
    }
    public static bool TyreFailure(float wear,float flatSpot,float damage){
        return wear<=3.5f||(wear<14&&flatSpot>.80f)||(wear<21&&damage>.38f);
    }
    public float Grip(RaceSim.Car c,float wetness){
        float surface=1+Rubber*.022f*(1-wetness);
        float defect=1-c.graining*.045f-c.blistering*.065f-c.flatSpot*.035f;
        return RaceSim.clamp(surface*defect,.82f,1.04f);
    }
    public void AdvanceSurface(float dt,int running,float wetness){
        Rubber=RaceSim.clamp(Rubber+dt*(running*.000020f*(1-wetness)-wetness*.00026f),0,1);
    }
    public void UpdateTyres(RaceSim.Car c,float dt,float distanceFraction,float wetness,float wake,float trackTemp){
        float heat=c.temp+Math.Max(0,wake)*6;
        float warm=c.tyre<3?Math.Max(0,89-heat):0;
        float hot=Math.Max(0,heat-103);
        c.graining=RaceSim.clamp(c.graining+distanceFraction*(warm*.020f+wetness*(c.tyre<3?.26f:0)-Math.Max(0,92-warm)*.0018f),0,1);
        c.blistering=RaceSim.clamp(c.blistering+distanceFraction*(hot*.020f-.016f),0,1);
        c.flatSpot=RaceSim.clamp(c.flatSpot+dt*c.lockup*.022f,0,1);
        c.wear=Math.Max(0,c.wear-distanceFraction*(c.graining*.60f+c.blistering*.78f+c.flatSpot*.31f));
        if(c.pit==0)c.temp=RaceSim.clamp(c.temp+dt*wake*.24f,50,125);
    }
    public float WearScale=>Profile.abrasion;
    public float FaultChance(float condition,int pace,float cooling,int laps,int cars){
        float baseline=SeasonRetirementTargets[(int)Mechanical]/(24f*Math.Max(22,cars)*56f)/(12f/33f);
        float stress=1+Math.Max(0,100-condition)*.014f+Math.Max(0,pace-2)*.18f;
        return RaceSim.clamp(baseline*stress*Profile.mechanicalStress/(1+Math.Max(0,cooling)*.14f),0,.035f);
    }
    public float PitError(float crewFactor){
        float chance=RaceSim.clamp(.022f+Math.Max(0,crewFactor-1)*.080f,.012f,.10f);
        return faults.nextFloat()<chance?.65f+faults.nextFloat()*2.6f:0;
    }
    public int RollFault(RaceSim.Car c,int laps,int cars){
        if(c.fault!=0||c.pit!=0||c.lap<3||c.lap>=laps-1)return 0;
        if(faults.nextFloat()>=FaultChance(c.condition,c.pace,c.coolingBonus,laps,cars)/Math.Max(.85f,c.teamProfile.reliability))return 0;
        return Math.Min(Faults.Length,1+(int)(faults.nextFloat()*Faults.Length));
    }
}
public sealed class TrackRaceProfile {
    public readonly float abrasion,mechanicalStress,drainage,cornerSensitivity;
    public TrackRaceProfile(float wear,float stress,float drain,float sensitivity){abrasion=wear;mechanicalStress=stress;drainage=drain;cornerSensitivity=sensitivity;}
    public static readonly string[] ExpandedVenues={"melbourne","bahrain","catalunya","hungaroring","jeddah","monaco","monza","shanghai","silverstone","suzuka"};
    public static TrackRaceProfile For(string key){
        switch(key){
            case "melbourne":return new TrackRaceProfile(.97f,1.02f,1.05f,.96f);
            case "bahrain":return new TrackRaceProfile(1.16f,1.08f,.87f,1.02f);
            case "catalunya":return new TrackRaceProfile(1.13f,1.04f,1.02f,1.12f);
            case "hungaroring":return new TrackRaceProfile(1.05f,.99f,.91f,1.08f);
            case "jeddah":return new TrackRaceProfile(.86f,1.08f,1.04f,1.06f);
            case "monaco":return new TrackRaceProfile(.75f,.94f,.83f,.85f);
            case "monza":return new TrackRaceProfile(.87f,1.17f,1.04f,.88f);
            case "shanghai":return new TrackRaceProfile(1.09f,1.03f,.96f,1.06f);
            case "silverstone":return new TrackRaceProfile(1.15f,1.05f,1.11f,1.16f);
            case "suzuka":return new TrackRaceProfile(1.15f,1.06f,1.09f,1.14f);
            default:return new TrackRaceProfile(1,1,1,1);
        }
    }
}
}
