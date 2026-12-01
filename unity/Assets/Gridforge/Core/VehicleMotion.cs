using System;
namespace Gridforge.Core {
/// <summary>Continuous render sampling, independent of the simulation clock and visual engine.</summary>
public static class VehicleMotion {
    public const float RadToDeg=57.295779513f;
    public static float Lerp(float a,float b,float t)=>a+(b-a)*RaceSim.clamp(t,0,1);
    public static float WrapAngle(float angle){angle%=360;return angle<0?angle+360:angle;}
    public static float SignedAngle(float angle){angle=WrapAngle(angle);return angle>180?angle-360:angle;}
    // monotone cubic Hermite: do not backtrack or overshoot the simulation endpoints.
    public static float Interpolate(float a,float b,float velocityA,float velocityB,float duration,float alpha){
        if(duration<=0)return b;
        float t=RaceSim.clamp(alpha,0,1),delta=b-a;
        if(Math.Abs(delta)<.00001f)return a;
        float m0=RaceSim.clamp(velocityA*duration/delta,0,3),m1=RaceSim.clamp(velocityB*duration/delta,0,3);
        float sum=m0*m0+m1*m1;if(sum>9){float f=3/(float)Math.Sqrt(sum);m0*=f;m1*=f;}
        float t2=t*t,t3=t2*t;
        return a+delta*RaceSim.clamp((-2*t3+3*t2)+(t3-2*t2+t)*m0+(t3-t2)*m1,0,1);
    }
    // The analytic derivative of the exact monotone curve used for render position.
    // Unlike alpha-window secants, this does not change baseline at tick boundaries.
    public static float InterpolateRate(float a,float b,float velocityA,float velocityB,float duration,float alpha){
        if(duration<=0)return 0;
        float t=RaceSim.clamp(alpha,0,1),delta=b-a;
        if(Math.Abs(delta)<.00001f)return 0;
        float m0=RaceSim.clamp(velocityA*duration/delta,0,3),m1=RaceSim.clamp(velocityB*duration/delta,0,3);
        float sum=m0*m0+m1*m1;if(sum>9){float f=3/(float)Math.Sqrt(sum);m0*=f;m1*=f;}
        return delta/duration*((-6*t*t+6*t)+(3*t*t-4*t+1)*m0+(3*t*t-2*t)*m1);
    }
    public static float ContinuousLaneSlope(Track track,float d,float d0,float d1,float l0,float l1,float v0,float v1,float s0,float s1,float duration,float alpha,float referenceWeight){
        float speed=InterpolateRate(d0,d1,s0,s1,duration,alpha);
        if(Math.Abs(speed)<.8f)return 0;
        float direct=InterpolateRate(l0,l1,v0,v1,duration,alpha);
        if(referenceWeight<=0)return RaceSim.clamp(direct/speed,-.38f,.38f);
        float ref0=track.preferredLane(d0),ref1=track.preferredLane(d1);
        float residual=InterpolateRate(l0-ref0,l1-ref1,v0-track.PreferredSlope(d0)*(d1-d0)/duration,v1-track.PreferredSlope(d1)*(d1-d0)/duration,duration,alpha);
        return RaceSim.clamp(Lerp(direct/speed,residual/speed+track.PreferredSlope(d),referenceWeight),-.38f,.38f);
    }
    // Both wheel hubs share the same rigid rack: angular rotation derives from
    // interpolated distance and the same path curvature, never contact-height noise.
    public static float RollingDistance(float stationTravel,float pathTravel,float yawRadians,float lateral,float longitudinal){
        if(stationTravel<=.00001f)return 0;
        // Reject one-frame lateral/atlas spikes without discarding actual arc length.
        float center=RaceSim.clamp(pathTravel,stationTravel*.85f,stationTravel*1.16f);
        return RigidWheelTravel(center,yawRadians,lateral,longitudinal);
    }
    public static float HorizontalDistance(Point3 a,Point3 b){float x=b.x-a.x,z=b.z-a.z;return (float)Math.Sqrt(x*x+z*z);}
    public static float Travel(Point3 a,Point3 b){float x=b.x-a.x,y=b.y-a.y,z=b.z-a.z;return (float)Math.Sqrt(x*x+y*y+z*z);}
    public static float Heading(Point3 a,Point3 b)=>(float)Math.Atan2(b.x-a.x,b.z-a.z)*RadToDeg;
    // The source curvature uses x-z cross product: right turns are negative.
    // Derive steer instead from actual heading change in the car's forward coordinate system.
    public static float Steering(Track track,float d,float lane,float laneSlope,float wheelbase,float halfTrack,float side){
        const float span=5.5f;
        laneSlope=RaceSim.clamp(laneSlope,-.18f,.18f);
        var a=track.lanePoint(d-span,lane-laneSlope*span);
        var b=track.lanePoint(d,lane);
        var c=track.lanePoint(d+span,lane+laneSlope*span);
        float h=SignedAngle(Heading(b,c)-Heading(a,b))/RadToDeg;
        float signedCurvature=h/Math.Max(.2f,(HorizontalDistance(a,b)+HorizontalDistance(b,c))*.5f);
        return Ackermann(signedCurvature,wheelbase,halfTrack,side);
    }
    // Interpolate deviation from the winding trajectory, not the absolute offset. This
    // follows the apex even when scoring advances a full second between FP/Q snapshots.
    public static float RenderLane(Track track,float d,float d0,float d1,float l0,float l1,float v0,float v1,float duration,float alpha,bool followReference){
        if(!followReference)return Interpolate(l0,l1,v0,v1,duration,alpha);
        float r0=l0-track.preferredLane(d0),r1=l1-track.preferredLane(d1);
        float residual=Interpolate(r0,r1,v0-track.PreferredSlope(d0)*(d1-d0)/duration,v1-track.PreferredSlope(d1)*(d1-d0)/duration,duration,alpha);
        return track.ClampLane(d,track.preferredLane(d)+residual);
    }
    // Predict the same continuous trajectory on both sides of the sample. The derivative
    // includes curvature of the race line itself, and not just the centreline.
    public static Point3 PathPoint(Track track,float d,float lane,float slope,float delta,bool followReference){
        float l=lane+slope*delta;
        if(followReference)l+=track.preferredLane(d+delta)-track.preferredLane(d)-track.PreferredSlope(d)*delta;
        return track.lanePoint(d+delta,l);
    }
    public static float PathHeading(Track track,float d,float lane,float slope,bool followReference){
        return Heading(PathPoint(track,d,lane,slope,-2.5f,followReference),PathPoint(track,d,lane,slope,2.5f,followReference));
    }
    public static float PathSteering(Track track,float d,float lane,float slope,float wheelbase,float halfTrack,float side,bool followReference){
        const float span=5f;
        var a=PathPoint(track,d,lane,slope,-span,followReference);
        var b=track.lanePoint(d,lane);
        var c=PathPoint(track,d,lane,slope,span,followReference);
        float h=SignedAngle(Heading(b,c)-Heading(a,b))/RadToDeg;
        return Ackermann(h/Math.Max(.2f,(HorizontalDistance(a,b)+HorizontalDistance(b,c))*.5f),wheelbase,halfTrack,side);
    }
    // Stable finite path derivative uses a physical baseline independent of snapshot alpha.
    public static float StableSlope(float d0,float d1,float laneRate0,float laneRate1,float speed0,float speed1,float alpha,float fallback){
        float speed=Lerp(speed0,speed1,alpha),rate=Lerp(laneRate0,laneRate1,alpha);
        if(speed<2f||d1-d0<.001f)return RaceSim.clamp(fallback,-.30f,.30f);
        return RaceSim.clamp(rate/Math.Max(2,speed),-.30f,.30f);
    }
    public static float Follow(float previous,float target,float dt,float response,float maxRate){
        float delta=(target-previous)*(1-(float)Math.Exp(-Math.Max(0,dt)*response));
        return previous+RaceSim.clamp(delta,-maxRate*dt,maxRate*dt);
    }
    // One centre curvature drives both front wheels; preserve Ackermann relation and
    // use a wider physical baseline at high speed to suppress sample-grid chatter.
    public static float VisualCurvature(Track track,float d,float lane,float slope,float speed,bool followReference){
        float span=RaceSim.clamp(4.5f+speed*.055f,5,9);
        var a=PathPoint(track,d,lane,slope,-span,followReference);var b=track.lanePoint(d,lane);var c=PathPoint(track,d,lane,slope,span,followReference);
        return SignedAngle(Heading(b,c)-Heading(a,b))/RadToDeg/Math.Max(.2f,(HorizontalDistance(a,b)+HorizontalDistance(b,c))*.5f);
    }
    // The inner upright must never exceed the physical steering lock.
    // Use one curvature bound for both uprights (rather than separately clipping toes).
    public static float BoundRackCurvature(float curvature,float wheelbase,float halfTrack,float speed){
        float limit=32-20*Track.Smooth01((speed-8)/65f);
        float tangent=(float)Math.Tan(limit/RadToDeg);
        float bound=tangent/Math.Max(.1f,wheelbase+halfTrack*tangent);
        return RaceSim.clamp(curvature,-bound,bound);
    }
    public static float Ackermann(float signedCurvature,float wheelbase,float halfTrack,float side){
        // Positive curvature turns right, so the +X tyre is the inside tyre.
        float denom=Math.Max(.45f,1-signedCurvature*side*halfTrack);
        return RaceSim.clamp((float)Math.Atan(wheelbase*signedCurvature/denom)*RadToDeg,-32,32);
    }
    // Geometric incremental travel of a rigid wheel mounted on a turning chassis.
    // No road height or independent contact normal can move its rolling centre.
    public static float RigidWheelTravel(float centerTravel,float yawRadians,float lateral,float longitudinal){
        if(centerTravel<=.00001f)return 0;
        float forward=centerTravel-yawRadians*lateral,side=yawRadians*longitudinal;
        return (float)Math.Sqrt(forward*forward+side*side);
    }
    public static float UprightTravel(float residual,bool kerb)=>kerb?RaceSim.clamp(residual,-.012f,.012f):0;
    public static float SpinByTravel(float previous,float travel,float radius)=>
        WrapAngle(previous+Math.Max(0,travel)/Math.Max(.1f,radius)*RadToDeg);
}
}
