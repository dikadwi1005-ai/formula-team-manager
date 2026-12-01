using System;
namespace Gridforge.Core {
/// <summary>Independent staggered rollout and individual approach to each marked grid slot.</summary>
public sealed class FormationLap {
    readonly RaceSim race;
    readonly float[] gridDistance,gridLane,velocity;
    public float Progress {get;private set;}
    public float Elapsed {get;private set;}
    public bool Complete {get;private set;}
    public const float ReleaseDelay=.15f;
    public string Stage => Complete?"GRID READY":Progress<110?"FIELD RELEASE":Progress<race.track.length-190?"TYRE WARM-UP":"REFORMING GRID";
    public int CarsSettled {get {int n=0;for(int p=0;p<race.order.Length;p++){var c=race.cars[race.order[p]];if(Complete||c.d>=gridDistance[p]+race.track.length-.025f)n++;}return n;}}
    public static bool DepartureRev(float elapsed,int gridRank,float speed)=>elapsed>0&&speed<2.8f&&elapsed>=gridRank*ReleaseDelay-.38f&&elapsed<=gridRank*ReleaseDelay+.55f;
    public string DriverStatus(int rank){
        if(rank<0||rank>=race.order.Length)return "—";
        if(Complete)return "GRID";
        var c=race.cars[race.order[rank]];float travel=c.d-gridDistance[rank];
        if(travel>=race.track.length-.03f)return "GRID";
        if(travel<.1f)return "WAIT";
        return travel>race.track.length-190?"RETURN":travel<110?"ROLL":"WARM";
    }
    public void Skip(){if(!Complete)Finish();}
    public FormationLap(RaceSim race){
        this.race=race;int n=race.order.Length;
        gridDistance=new float[n];gridLane=new float[n];velocity=new float[n];
        for(int p=0;p<n;p++){var c=race.cars[race.order[p]];gridDistance[p]=c.d;gridLane[p]=c.lane;}
        race.radio="Formation lap — maintain grid order";
    }
    public static float WarmingLane(Track t,float distance,float traveled,int slot,float speed){
        // Two short opportunities on suitable straights; different drivers have different timing.
        // No continuous synchronized fishtail, no weaving through braking zones or near the grid.
        float phase=traveled/t.length;float first=.19f+(slot%5)*.013f,second=.62f+(slot%4)*.015f;
        float Window(float at){float x=(phase-at)/.04f;return Math.Abs(x)>=1?0:(float)Math.Pow(Math.Cos(x*Math.PI*.5),2);}
        float envelope=Math.Max(Window(first),Window(second));
        if(slot%4==3)return 0;
        float straight=Track.Smooth01(1-Math.Abs(t.routeCurvature(distance))/.0035f);
        float pace=Track.Smooth01((speed-12)/10)*Track.Smooth01((42-speed)/10);
        return 1.05f*envelope*straight*pace*(float)Math.Sin(traveled*.052f+slot*.91f);
    }
    public void Advance(float dt){
        if(Complete||dt<=0)return;
        var t=race.track;Elapsed+=dt;bool all=true;
        for(int p=0;p<race.order.Length;p++){
            var c=race.cars[race.order[p]];
            c.prevD=c.d;c.prevLane=c.lane;c.prevSpeed=c.speed;c.prevLaneVelocity=c.laneVelocity;c.prevSpin=c.spin;c.prevSteer=c.steer;c.prevWing=c.wing;
            float traveled=c.d-gridDistance[p],remaining=Math.Max(0,t.length-traveled);
            float desire=Math.Min(47,Math.Min(t.speed(c.d+14)*.70f,(float)Math.Sqrt(2*3.6f*remaining)));
            float transition=Track.Smooth01(traveled/105)*Track.Smooth01(remaining/190);
            float gapTarget=t.GridSpacing(race.roster.tuning)+16*transition;
            if(p>0){
                var ahead=race.cars[race.order[p-1]];
                float gap=ahead.d-c.d;
                desire=Math.Min(desire,Math.Max(0,ahead.speed+(gap-gapTarget)*.62f));
                // A stopped leader must not pin followers short of their exact slots.
                if(remaining<190)desire=Math.Min(47,Math.Min((float)Math.Sqrt(2*3.6f*remaining),Math.Max(0,ahead.speed+(gap-t.GridSpacing(race.roster.tuning))*.9f)));
            }
            if(Elapsed<p*ReleaseDelay)desire=0;
            velocity[p]=Math.Max(0,velocity[p]+RaceSim.clamp(desire-velocity[p],-4.5f*dt,2.8f*dt));
            float advance=Math.Min(remaining,velocity[p]*dt);
            if(p>0)advance=Math.Min(advance,Math.Max(0,race.cars[race.order[p-1]].d-c.d-t.GridSpacing(race.roster.tuning)));
            if(remaining<.025f&&Elapsed>30)advance=remaining;
            c.d+=advance;remaining=Math.Max(0,gridDistance[p]+t.length-c.d);
            float laneBlend=Track.Smooth01((c.d-gridDistance[p])/110)*Track.Smooth01(remaining/180);
            float weave=WarmingLane(t,c.d,c.d-gridDistance[p],p,velocity[p]);
            float target=gridLane[p]*(1-laneBlend)+(t.preferredLane(c.d)+weave)*laneBlend;
            target=RaceSim.clamp(target,-t.width*.5f+1.3f,t.width*.5f-1.3f);
            c.lane+=RaceSim.clamp(target-c.lane,-1.95f*dt,1.95f*dt);
            c.speed=advance/dt;c.laneVelocity=(c.lane-c.prevLane)/dt;
            if(remaining<.025f){c.d=gridDistance[p]+t.length;c.speed=velocity[p]=0;c.lane=gridLane[p];c.laneVelocity=0;}
            else all=false;
            c.spin=VehicleMotion.SpinByTravel(c.spin,advance,.367f);
            c.steer=VehicleMotion.Steering(t,c.d,c.lane,c.laneVelocity/Math.Max(12,c.speed),3.4f,.74f,0);
            c.wing=0;c.boost=false;c.battle=false;c.temp=83+7*laneBlend;
        }
        Progress=Math.Min(t.length,Math.Max(0,race.cars[race.order[0]].d-gridDistance[0]));
        if(!all)return;
        Finish();
    }
    void Finish(){
        var t=race.track;
        Complete=true;Progress=t.length;
        for(int p=0;p<race.order.Length;p++){
            var c=race.cars[race.order[p]];c.d=c.prevD=gridDistance[p];c.lane=c.prevLane=gridLane[p];
            c.speed=c.prevSpeed=c.laneVelocity=c.prevLaneVelocity=c.steer=c.prevSteer=0;c.temp=86;c.prevSpin=c.spin;
        }
        race.radio="Formation complete — grid ready";
    }
}
}
