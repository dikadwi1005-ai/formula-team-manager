using System;
namespace Gridforge.Core {
public enum SafetyCarPhase { None, PitExit, Gathering, Pacing, InThisLap, PitReturn, Restart }
/// <summary>Independent, distance-based safety vehicle and rolling restart. No artificial repositioning of race cars.</summary>
public sealed class SafetyCarProcedure {
    public SafetyCarPhase Phase {get;private set;}
    public bool Active=>Phase!=SafetyCarPhase.None;
    public bool Visible=>Active&&Phase!=SafetyCarPhase.Restart;
    public bool OnRacingSurface=>Active&&Phase!=SafetyCarPhase.PitExit&&Phase!=SafetyCarPhase.PitReturn&&Phase!=SafetyCarPhase.Restart;
    public float Distance {get;private set;}public float PreviousDistance {get;private set;}
    public float Lane {get;private set;}public float PreviousLane {get;private set;}
    public float Speed {get;private set;}public float Wheel {get;private set;}public float PreviousWheel {get;private set;}
    public float Elapsed {get;private set;}
    float exitAt,paceAt,paceTime,returnAt,restartAt;
    public int Leader(RaceSim r){
        int leader=-1;float best=float.NegativeInfinity;
        foreach(var c in r.cars)if(c.finish<=0&&c.pit<2&&c.d>best){best=c.d;leader=c.id;}
        return leader;
    }
    public void Start(RaceSim r,bool restart=false){
        int i=Leader(r);if(i<0)return;
        var t=r.track;float lead=r.cars[i].d;
        float ahead=t.wrap(t.pitExit-lead);
        // Deployment from the pit exit; if the leader is already passing that exit,
        // join ahead of the leader instead of crossing the live field.
        if(ahead>=75&&!restart){
            exitAt=lead+ahead;Distance=exitAt-24;Lane=t.pitOffset(Distance);Phase=SafetyCarPhase.PitExit;
        }else{
            Distance=lead+55;Lane=t.preferredLane(Distance);Phase=SafetyCarPhase.Gathering;
        }
        PreviousDistance=Distance;PreviousLane=Lane;Speed=18;Wheel=PreviousWheel=0;Elapsed=0;paceAt=paceTime=returnAt=restartAt=0;
    }
    public void Cancel(){Phase=SafetyCarPhase.None;Speed=0;}
    static float Move(float v,float target,float delta)=>v+RaceSim.clamp(target-v,-delta,delta);
    public bool Tick(RaceSim r,float dt){
        if(!Active)return true;
        int id=Leader(r);if(id<0){Cancel();return true;}
        var t=r.track;var lead=r.cars[id];float gap=Distance-lead.d;
        PreviousDistance=Distance;PreviousLane=Lane;PreviousWheel=Wheel;Elapsed+=dt;
        if(Phase==SafetyCarPhase.Restart){
            if(lead.d>=restartAt){Cancel();return true;}
            return false;
        }
        float target=Phase==SafetyCarPhase.PitReturn?19:Phase==SafetyCarPhase.PitExit?20:gap>160?5:gap>75?16:25;
        if(OnRacingSurface)target=Math.Min(target,Math.Max(12,t.speed(Distance)*.65f));
        Speed=Move(Speed,target,dt*3.8f);
        Distance+=Speed*dt;Wheel=VehicleMotion.SpinByTravel(Wheel,Distance-PreviousDistance,.34f);
        bool pit=Phase==SafetyCarPhase.PitExit||Phase==SafetyCarPhase.PitReturn;
        Lane=Move(Lane,pit?t.pitOffset(Distance):t.preferredLane(Distance),dt*3);
        if(Phase==SafetyCarPhase.PitExit&&Distance>=exitAt){Phase=SafetyCarPhase.Gathering;r.control.log(r,-1,"SC JOIN","Safety car joins the circuit");}
        if(Phase==SafetyCarPhase.Gathering&&gap<75&&Elapsed>8){
            Phase=SafetyCarPhase.Pacing;paceAt=Distance;paceTime=Elapsed;r.control.log(r,-1,"SC TRAIN","Safety car has picked up the leader");
        }
        if(Phase==SafetyCarPhase.Pacing&&Elapsed-paceTime>=32&&Distance-paceAt>=t.length*.34f){
            Phase=SafetyCarPhase.InThisLap;
            returnAt=Distance+t.wrap(t.pitEntry-Distance);
            if(returnAt-Distance<60)returnAt+=t.length;
            r.control.log(r,-1,"SC IN","Safety car in this lap — maintain order");
        }
        if(Phase==SafetyCarPhase.InThisLap&&Distance>=returnAt){
            Phase=SafetyCarPhase.PitReturn;restartAt=(float)(Math.Floor(lead.d/t.length)+1)*t.length;
            r.control.log(r,-1,"RESTART","Safety car enters pit lane — rolling restart at the line");
        }
        if(Phase==SafetyCarPhase.PitReturn&&Distance-returnAt>=Math.Min(t.pitSpan*.75f,145)){
            Phase=SafetyCarPhase.Restart;Speed=0;
        }
        if((Phase==SafetyCarPhase.Restart||Phase==SafetyCarPhase.PitReturn)&&lead.d>=restartAt){Cancel();return true;}
        return false;
    }
    public float HeadwayLimit(RaceSim r,RaceSim.Car c,float ordinary){
        if(!OnRacingSurface||c.pit>=2||c.finish>0)return ordinary;
        float gap=Distance-c.d;
        if(gap<0||gap>100)return ordinary;
        // Brake before the safety vehicle. Keep a larger buffer than normal race traffic.
        return Math.Min(ordinary,Math.Max(0,Speed+(gap-18)*.58f));
    }
    public float AdvanceLimit(RaceSim.Car c,float travel){
        if(!OnRacingSurface||c.pit>=2||c.finish>0)return travel;
        float gap=Distance-c.d;
        return gap<0||gap>100?travel:Math.Min(travel,Math.Max(0,gap-12));
    }
    public string Label=>Phase==SafetyCarPhase.PitExit?"SC DEPLOYING":Phase==SafetyCarPhase.Gathering?"SC — GATHER FIELD":Phase==SafetyCarPhase.Pacing?"SAFETY CAR":Phase==SafetyCarPhase.InThisLap?"SC IN THIS LAP":Phase==SafetyCarPhase.PitReturn||Phase==SafetyCarPhase.Restart?"ROLLING RESTART":"GREEN FLAG";
}
}
