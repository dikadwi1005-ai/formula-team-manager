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
        display.wetness=session.Wetness;display.trackTemp=session.TrackTemperature;
        for(int i=0;i<visible.Length;i++){
            var source=session.cars[i];var c=display.cars[i];visible[i]=source.OnTrack;
            c.tyre=source.tyre;c.wear=source.wear;c.speed=source.renderSpeed;
            c.prevD=source.previousRenderDistance;c.d=source.renderDistance;
            c.prevLane=source.previousRenderLane;c.lane=source.renderLane;c.laneVelocity=c.lane-c.prevLane;c.prevLaneVelocity=c.laneVelocity;
            c.prevSpin=(c.prevD/.34f*57.29578f)%360;c.spin=(c.d/.34f*57.29578f)%360;
            c.prevSteer=RaceSim.clamp(display.track.routeCurvature(c.prevD)*245,-25,25);
            c.steer=RaceSim.clamp(display.track.routeCurvature(c.d)*245+c.laneVelocity*.8f,-25,25);
            c.prevWing=!source.OnPitLane&&display.track.straight(c.prevD)?1:0;c.wing=!source.OnPitLane&&display.track.straight(c.d)?1:0;
            // Use the true timed-session lap information, not race grid lap counts.
            c.lap=source.laps;c.last=source.last;c.best=source.best;
        }
    }
    public int VisibleFocus(int desired){
        if(desired>=0&&desired<visible.Length&&visible[desired])return desired;
        for(int i=0;i<visible.Length;i++)if(visible[i])return i;
        return -1;
    }
}
}
