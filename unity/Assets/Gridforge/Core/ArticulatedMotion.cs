using System;
namespace Gridforge.Core {
/// <summary>One planar rigid-body pose and steering rack. Road sampling sets
/// direction; actual centre displacement and applied yaw determine wheel travel.
/// No independent rolling centre, no time-based rotation while standing.</summary>
public readonly struct ArticulatedMotion {
    public readonly float yaw,curvature,travel,yawDelta;
    public ArticulatedMotion(float yaw,float curvature,float travel,float yawDelta){
        this.yaw=yaw;this.curvature=curvature;this.travel=travel;this.yawDelta=yawDelta;
    }
    static float Radians(float a)=>a/VehicleMotion.RadToDeg;
    static float Sin(float a)=>(float)Math.Sin(a);
    static float Cos(float a)=>(float)Math.Cos(a);
    public static Point3 Hub(Point3 center,float heading,float x,float z){
        float a=Radians(heading);return new Point3(center.x+x*Cos(a)+z*Sin(a),center.y,center.z-x*Sin(a)+z*Cos(a));
    }
    static float ArcCorrection(float radians){
        float a=Math.Abs(radians);return a<.0001f?1:Math.Min(1.58f,a/(2*Sin(a*.5f)));
    }
    public static ArticulatedMotion Advance(float priorYaw,float priorCurvature,float targetYaw,float plannedCurvature,
        Point3 previous,Point3 current,float stationTravel,float speed,float rearAxle,float wheelbase,float halfTrack,bool fresh){
        plannedCurvature=VehicleMotion.BoundRackCurvature(plannedCurvature,wheelbase,halfTrack,speed);
        if(fresh)return new ArticulatedMotion(VehicleMotion.WrapAngle(targetYaw),speed>.15f?plannedCurvature:0,0,0);
        if(stationTravel<=.00001f)return new ArticulatedMotion(priorYaw,priorCurvature,0,0);
        float center=RaceSim.clamp(VehicleMotion.HorizontalDistance(previous,current),stationTravel*.08f,stationTravel*1.75f);
        float bound=Math.Abs(VehicleMotion.BoundRackCurvature(1,wheelbase,halfTrack,speed));
        // A stopped car cannot rotate on the spot. Limit direction change by
        // actual distance travelled and mechanical steering lock, not frame time.
        float maxYaw=center*bound*VehicleMotion.RadToDeg;
        float delta=RaceSim.clamp(VehicleMotion.SignedAngle(targetYaw-priorYaw),-maxYaw,maxYaw);
        float heading=VehicleMotion.WrapAngle(priorYaw+delta),radians=Radians(delta);
        Point3 rearBefore=Hub(previous,priorYaw,0,rearAxle),rearAfter=Hub(current,heading,0,rearAxle);
        float middle=Radians(priorYaw+delta*.5f);
        float rearForward=(rearAfter.x-rearBefore.x)*Sin(middle)+(rearAfter.z-rearBefore.z)*Cos(middle);
        rearForward=RaceSim.clamp(rearForward*ArcCorrection(radians),stationTravel*.08f,stationTravel*1.75f);
        float measured=radians/Math.Max(.00001f,rearForward);
        // At extremely small sub-frame distances, use the analytic road derivative
        // to avoid float quantization. At ordinary motion, follow the applied yaw.
        float weight=Track.Smooth01(center/.055f);
        float k=VehicleMotion.Lerp(plannedCurvature,measured,weight);
        if(Math.Abs(measured)>.0006f&&measured*k<0)k=measured;
        k=VehicleMotion.BoundRackCurvature(k,wheelbase,halfTrack,speed);
        return new ArticulatedMotion(heading,k,center,radians);
    }
    public float Steer(float wheelbase,float halfTrack,float side)=>VehicleMotion.Ackermann(curvature,wheelbase,halfTrack,side);
    public static float WheelTravel(Point3 previous,Point3 current,float oldYaw,float newYaw,float oldSteer,float newSteer,float x,float z,float stationTravel){
        if(stationTravel<=.00001f)return 0;
        Point3 a=Hub(previous,oldYaw,x,z),b=Hub(current,newYaw,x,z);
        float delta=VehicleMotion.SignedAngle(newYaw-oldYaw),heading=Radians(oldYaw+delta*.5f+(oldSteer+newSteer)*.5f);
        // The distance along the actual tyre's rolling direction, not the
        // lateral scrub. Arc correction removes chord bias through tight bends.
        float forward=(b.x-a.x)*Sin(heading)+(b.z-a.z)*Cos(heading);
        return RaceSim.clamp(forward*ArcCorrection(Radians(delta)),0,stationTravel*1.75f);
    }
}
}
