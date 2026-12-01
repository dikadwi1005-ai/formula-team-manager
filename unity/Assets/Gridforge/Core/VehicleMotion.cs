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
    public static float Ackermann(float signedCurvature,float wheelbase,float halfTrack,float side){
        // Positive curvature turns right, so the +X tyre is the inside tyre.
        float denom=Math.Max(.45f,1-signedCurvature*side*halfTrack);
        return RaceSim.clamp((float)Math.Atan(wheelbase*signedCurvature/denom)*RadToDeg,-32,32);
    }
    public static float SpinByTravel(float previous,float travel,float radius)=>
        WrapAngle(previous+Math.Max(0,travel)/Math.Max(.1f,radius)*RadToDeg);
}
}
