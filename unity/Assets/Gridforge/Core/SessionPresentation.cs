using System;
namespace Gridforge.Core {
/// <summary>Render-only state adapter. The session is authoritative; this never ticks a scored race.</summary>
public sealed class SessionPresentation {
    public readonly RaceSim display;
    public readonly bool[] visible;
    public SessionPresentation(Weekend weekend){
        display=new RaceSim(weekend.track,weekend.laps,1,1,false,2026,weekend.roster);
        visible=new bool[display.cars.Length];
    }
    public void Sync(WeekendFlow.Session session){
        if(session.weekend.track!=display.track||session.cars.Length!=display.cars.Length)throw new ArgumentException("Session presentation mismatch");
        display.aeroSession=session.index;display.presentationTime=session.SimulationTime;display.wetness=session.Wetness;display.trackTemp=session.TrackTemperature;
        for(int i=0;i<visible.Length;i++){
            var source=session.cars[i];var c=display.cars[i];visible[i]=source.OnTrack;
            c.pit=source.OnPitLane?2:0;c.tyre=source.tyre;c.wear=source.wear;c.speed=source.renderSpeed;c.prevSpeed=source.previousRenderSpeed;
            c.prevD=source.previousRenderDistance;c.d=source.renderDistance;
            c.prevLane=source.previousRenderLane;c.lane=source.renderLane;c.laneVelocity=source.renderLaneVelocity;c.prevLaneVelocity=source.previousRenderLaneVelocity;
            c.prevSpin=VehicleMotion.WrapAngle(c.prevD/.367f*VehicleMotion.RadToDeg);c.spin=VehicleMotion.SpinByTravel(c.prevSpin,c.d-c.prevD,.367f);
            c.prevSteer=VehicleMotion.Steering(display.track,c.prevD,c.prevLane,c.prevLaneVelocity/Math.Max(12,c.prevSpeed),3.4f,.74f,0);
            c.steer=VehicleMotion.Steering(display.track,c.d,c.lane,c.laneVelocity/Math.Max(12,c.speed),3.4f,.74f,0);
            c.prevWing=CarVisualRules.EligibleAero(display.track,c.prevD,c.prevSpeed,display.wetness,source.OnPitLane,false)?1:0;c.wing=CarVisualRules.EligibleAero(display.track,c.d,c.speed,display.wetness,source.OnPitLane,false)?1:0;
            // Use the true timed-session lap information, not race grid lap counts.
            c.lap=source.laps;c.last=source.last;c.best=source.best;
        }
    }
    public int VisibleFocus(int desired,int previous=-1){
        if(desired>=0&&desired<visible.Length&&visible[desired])return desired;
        if(previous>=0&&previous<visible.Length&&visible[previous])return previous;
        for(int i=0;i<visible.Length;i++)if(visible[i])return i;
        return -1;
    }
}
}
