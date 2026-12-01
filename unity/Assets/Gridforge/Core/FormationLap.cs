using System;
namespace Gridforge.Core {
/// <summary>Order-preserving preparation lap, separate from the scored race clock and counters.</summary>
public sealed class FormationLap {
    readonly RaceSim race;
    readonly float[] gridDistance,gridLane;
    public float Progress {get;private set;}
    public float Elapsed {get;private set;}
    public bool Complete {get;private set;}
    float velocity;
    public FormationLap(RaceSim race){
        this.race=race;
        gridDistance=new float[race.order.Length];gridLane=new float[race.order.Length];
        for(int p=0;p<race.order.Length;p++){var c=race.cars[race.order[p]];gridDistance[p]=c.d;gridLane[p]=c.lane;}
        race.radio="Formation lap — maintain grid order";
    }
    public void Advance(float dt){
        if(Complete||dt<=0)return;
        var t=race.track;Elapsed+=dt;
        float remaining=t.length-Progress;
        float desired=Math.Min(41,Math.Min(t.speed(Progress)*.68f,(float)Math.Sqrt(5.4f*Math.Max(0,remaining))));
        velocity=Math.Max(0,velocity+RaceSim.clamp(desired-velocity,-3.8f*dt,2.4f*dt));
        Progress=Math.Min(t.length,Progress+Math.Max(.35f,velocity)*dt);
        float fraction=Progress/t.length;float envelope=(float)Math.Sin(Math.PI*fraction);envelope*=envelope;
        // Wider single-file gaps in the body of the lap, two-column positions restored on the grid.
        float spread=1+2.4f*envelope;
        for(int p=0;p<race.order.Length;p++){
            var c=race.cars[race.order[p]];
            c.prevD=c.d;c.prevLane=c.lane;c.prevSpeed=c.speed;c.prevLaneVelocity=c.laneVelocity;c.prevSpin=c.spin;c.prevSteer=c.steer;c.prevWing=c.wing;
            c.d=Progress+gridDistance[p]*spread;
            float straightness=RaceSim.clamp(1-Math.Abs(t.routeCurvature(c.d))/.006f,0,1);
            float weave=.68f*envelope*straightness*(float)Math.Sin(c.d*.045f+p*.28f);
            c.lane=RaceSim.clamp(gridLane[p]*(1-envelope)+t.preferredLane(c.d)*envelope+weave,-t.width*.5f+1.3f,t.width*.5f-1.3f);
            c.speed=Math.Max(0,(c.d-c.prevD)/dt);c.laneVelocity=(c.lane-c.prevLane)/dt;
            c.spin=VehicleMotion.SpinByTravel(c.spin,c.d-c.prevD,.367f);
            c.steer=VehicleMotion.Steering(t,c.d,c.lane,c.laneVelocity/Math.Max(12,c.speed),3.4f,.74f,0);
            c.wing=0;c.boost=false;c.battle=false;
            c.temp=83+10*envelope;
        }
        if(Progress>=t.length-.01f){
            Complete=true;Progress=t.length;
            // Return the unwrapped positions to their exact race-grid coordinates without counting a scored lap.
            for(int p=0;p<race.order.Length;p++){
                var c=race.cars[race.order[p]];c.d=c.prevD=gridDistance[p];c.lane=c.prevLane=gridLane[p];
                c.speed=c.prevSpeed=c.laneVelocity=c.prevLaneVelocity=c.steer=c.prevSteer=0;c.temp=86;c.prevSpin=c.spin;
            }
            race.radio="Formation complete — grid ready";
        }
    }
}
}
