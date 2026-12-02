using System;
namespace Gridforge.Core {
/// <summary>Unscored pit return and restart choreography. Classification and fuel
/// are frozen while the physical presentation follows the pit road.</summary>
public sealed class RedFlagProcedure {
    public enum Stage { Inactive, ReturnToPit, PitHold, GridApproach, GridHold, RollingRelease }
    public Stage Phase {get;private set;}
    public bool Active=>Phase!=Stage.Inactive;
    public float Remaining {get;private set;}
    float[] targets,entries,exits; int[] slots; int[] scoredLaps;
    bool dry;
    const float HoldSeconds=35,GridSeconds=5;
    static float Move(float a,float b,float step)=>a+RaceSim.clamp(b-a,-step,step);
    public string Label=>Phase==Stage.ReturnToPit?"RED FLAG — RETURN TO PIT":Phase==Stage.PitHold?"RED FLAG — PIT QUEUE":Phase==Stage.GridApproach?"RESTART — FORM GRID":Phase==Stage.GridHold?"RESTART — GRID HOLD":"RESTART — ROLLING RELEASE";
    public void Start(RaceSim r){
        targets=new float[r.cars.Length];entries=new float[r.cars.Length];exits=new float[r.cars.Length];slots=new int[r.cars.Length];scoredLaps=new int[r.cars.Length];Array.Fill(slots,-1);
        int slot=0;
        float head=Math.Min(r.track.pitSpan-20,Math.Max(r.track.pitSpan*.76f,r.track.pitLimitEnd-12));
        const float spacing=7.3f; // short pit lanes queue back onto the entry approach
        foreach(int id in r.order){
            var c=r.cars[id];if(c.finish>0)continue;
            slots[id]=slot;scoredLaps[id]=c.lap;
            float offset=head-slot*spacing;
            float entry=c.d+r.track.wrap(r.track.pitEntry-c.d);
            if(c.pit>=2){float offsetNow=r.track.wrap(c.d-r.track.pitEntry);if(offsetNow<r.track.pitSpan&&offsetNow<=offset)entry=c.d-offsetNow;}
            if(entry+offset<c.d)entry+=r.track.length;
            entries[id]=entry;exits[id]=entry+r.track.pitSpan;targets[id]=entry+offset;
            c.redD=c.prevRedD=c.d;c.redLane=c.prevRedLane=c.lane;c.redSpeed=Math.Min(22,c.speed);c.prevRedSpeed=c.redSpeed;c.redPresentation=true;
            slot++;
        }
        Phase=Stage.ReturnToPit;Remaining=0;
    }
    bool MoveField(RaceSim r,float dt,bool grid,bool rolling){
        bool all=true;
        foreach(int id in r.order){
            var c=r.cars[id];if(slots[id]<0)continue;
            c.prevRedD=c.redD;c.prevRedLane=c.redLane;c.prevRedSpeed=c.redSpeed;
            float remaining=Math.Max(0,targets[id]-c.redD);
            var t=r.track;float station=t.wrap(c.redD-t.pitEntry);bool inPit=c.redD>=entries[id]&&c.redD<exits[id];
            float maxSpeed=inPit?Math.Min(22,t.PitSpeedAtOffset(station)):Math.Min(32,t.speed(c.redD)*.66f);
            float speed=Math.Min(maxSpeed,(float)Math.Sqrt(2*5*remaining));
            // Queue cannot drive through an already stopped car or a slower predecessor.
            foreach(var other in r.cars){
                if(other==c||!other.redPresentation||slots[other.id]>=slots[id])continue;
                float gap=TrafficClearance.SignedGap(t,c.redD,other.redD);
                if(gap>0&&gap<Math.Min(32,remaining+6.7f)&&Math.Abs(c.redLane-other.redLane)<2.15f)speed=Math.Min(speed,(float)Math.Sqrt(2*5*Math.Max(0,gap-6.5f)));
            }
            c.redSpeed=Move(c.redSpeed,speed,dt*6);
            c.redD+=Math.Min(remaining,c.redSpeed*dt);
            float aim=c.redD>=entries[id]&&c.redD<exits[id]?t.pitOffset(c.redD):t.preferredLane(c.redD);
            if(grid&&!inPit&&remaining<65)aim=VehicleMotion.Lerp(aim,t.GridLane(r.roster.tuning,slots[id]),Track.Smooth01(1-remaining/65));
            if(rolling&&!inPit)aim=t.preferredLane(c.redD);
            c.redLane=Move(c.redLane,aim,dt*3.5f);
            if(remaining<=.035f){c.redD=targets[id];c.redSpeed=0;}else all=false;
            if(Math.Abs(c.redLane-aim)>.04f)all=false;
        }
        return all;
    }
    void SetReleaseTargets(RaceSim r,bool standing){
        foreach(var c in r.cars){if(slots[c.id]<0)continue;
            float station=standing?r.track.GridDistance(r.roster.tuning,slots[c.id]):r.track.pitExit+75-slots[c.id]*7.3f;
            // Wet rolling line must clear the pit exit for the whole field.
            if(!standing)station+=r.cars.Length*7.3f;
            targets[c.id]=c.redD+r.track.wrap(station-c.redD);
            if(targets[c.id]<exits[c.id]+10)targets[c.id]+=r.track.length;
        }
    }
    void Rebase(RaceSim r,bool standing){
        foreach(var c in r.cars){if(slots[c.id]<0)continue;
            float station=standing?r.track.GridDistance(r.roster.tuning,slots[c.id]):r.track.wrap(c.redD);
            // Keep completed laps, reset the interrupted partial lap at the restart.
            c.d=c.prevD=scoredLaps[c.id]*r.track.length+station;
            c.lane=c.prevLane=c.redLane;c.speed=c.prevSpeed=0;c.laneVelocity=c.prevLaneVelocity=0;
            c.pit=0;c.stopTime=0;c.incident=0;c.hazardUntil=0;c.incidentYaw=c.prevIncidentYaw=0;c.lockup=c.prevLockup=0;
            c.lapStart=c.sectorStart=r.time;c.restartGridCrossing=standing;c.invalidRestartLap=!standing;c.sector=standing?0:Math.Min(2,(int)(r.track.wrap(c.d)/r.track.length*3));
            c.redPresentation=false;c.followReference=false;c.laneLock=0;c.targetLane=c.lane;
        }
        r.transponders.Reset();Phase=Stage.Inactive;Remaining=0;
    }
    /// <returns>0 holding, 1 standing restart, 2 rolling restart.</returns>
    public int Tick(RaceSim r,float dt){
        switch(Phase){
            case Stage.ReturnToPit:
                if(MoveField(r,dt,false,false)){Phase=Stage.PitHold;Remaining=HoldSeconds;r.control.log(r,-1,"SUSPENDED","Field parked in pit lane; classification frozen");}break;
            case Stage.PitHold:
                Remaining=Math.Max(0,Remaining-dt);
                if(Remaining<=0){dry=r.wetness<.56f;SetReleaseTargets(r,dry);Phase=dry?Stage.GridApproach:Stage.RollingRelease;r.control.log(r,-1,"RESTART PROCEDURE",dry?"Dry restart: proceed to grid":"Wet restart: release behind safety car");}break;
            case Stage.GridApproach:
                if(MoveField(r,dt,true,false)){Phase=Stage.GridHold;Remaining=GridSeconds;r.control.log(r,-1,"GRID","Restart grid formed");}break;
            case Stage.GridHold:
                Remaining=Math.Max(0,Remaining-dt);if(Remaining<=0){Rebase(r,true);return 1;}break;
            case Stage.RollingRelease:
                if(MoveField(r,dt,false,true)){Rebase(r,false);return 2;}break;
        }
        return 0;
    }
}
}
