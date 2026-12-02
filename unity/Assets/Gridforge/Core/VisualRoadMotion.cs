using System;
namespace Gridforge.Core {
/// <summary>Render-only periodic road frame. A metre-spaced, low-pass centre
/// and lateral axis remove the discontinuous curvature of the survey knots.
/// Scoring, contact detection, pit and grid positions are not changed.</summary>
public sealed class VisualRoadMotion {
    readonly Track track;readonly Point3[] centers,rights,preferred;readonly float step;
    public VisualRoadMotion(Track track){
        this.track=track;int n=Math.Max(32,(int)Math.Ceiling(track.length));step=track.length/n;
        var c=new Point3[n];var r=new Point3[n];var line=new Point3[n];centers=new Point3[n];rights=new Point3[n];preferred=new Point3[n];
        for(int i=0;i<n;i++){
            c[i]=track.lanePoint(i*step,0);var p=track.lanePoint(i*step,1);
            r[i]=new Point3(p.x-c[i].x,0,p.z-c[i].z);line[i]=new Point3(track.preferredLane(i*step),0,0);
        }
        // Fixed physical (roughly 9 metre) binomial kernel, same at each frame rate.
        for(int i=0;i<n;i++){centers[i]=Smooth(c,i);rights[i]=Smooth(r,i);preferred[i]=Smooth(line,i);}
    }
    static readonly int[] weights={1,8,28,56,70,56,28,8,1};
    static Point3 Smooth(Point3[] a,int index){
        float x=0,y=0,z=0;
        for(int i=-4;i<=4;i++){var p=a[(index+i+a.Length)%a.Length];float w=weights[i+4]/256f;x+=p.x*w;y+=p.y*w;z+=p.z*w;}
        return new Point3(x,y,z);
    }
    static float Cat(float a,float b,float c,float d,float t)=>b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
    Point3 Sample(Point3[] a,float d){
        float f=track.wrap(d)/step;int n=a.Length,i=(int)f;if(i>=n){i=0;f=0;}
        float u=f-i;var p=a[(i+n-1)%n];var q=a[i];var r=a[(i+1)%n];var s=a[(i+2)%n];
        return new Point3(Cat(p.x,q.x,r.x,s.x,u),Cat(p.y,q.y,r.y,s.y,u),Cat(p.z,q.z,r.z,s.z,u));
    }
    public Point3 Point(float d,float lane){
        var p=Sample(centers,d);var right=Sample(rights,d);
        float m=Math.Max(.0001f,(float)Math.Sqrt(right.x*right.x+right.z*right.z));
        return new Point3(p.x+right.x/m*lane,p.y,p.z+right.z/m*lane);
    }
    public Point3 Position(float d,float lane,float speed,Point3 actual){
        // Preserve exact marked grid/pit box placement and never cut more than
        // 8 cm from the verified geometry, including kerbs.
        var p=Point(d,lane);float dx=p.x-actual.x,dz=p.z-actual.z;
        float len=(float)Math.Sqrt(dx*dx+dz*dz),g=Track.Smooth01(speed/6f)*.08f/(float)Math.Sqrt(.0064f+len*len);
        return new Point3(actual.x+g*dx,actual.y,actual.z+g*dz);
    }
    float Preferred(float d)=>Sample(preferred,d).x;
    float PreferredSlope(float d)=>(Preferred(d+1)-Preferred(d-1))*.5f;
    Point3 Along(float d,float lane,float slope,float delta,float referenceWeight){
        float l=lane+slope*delta;
        if(referenceWeight>0)l+=referenceWeight*(Preferred(d+delta)-Preferred(d)-PreferredSlope(d)*delta);
        // Orientation must always use the smooth frame. Sampling the clamped
        // raw position here reintroduced the survey-knot steps into yaw/steering.
        return Point(d+delta,l);
    }
    // Keep derivative continuous across simulation snapshots, including very
    // slow corners. Use smoothed reference geometry plus actual lateral velocity.
    public float LaneSlope(float d,float d0,float d1,float laneRate0,float laneRate1,float speed0,float speed1,float alpha,float weight){
        float speed=VehicleMotion.Lerp(speed0,speed1,alpha);
        if(speed<.8f)return 0;
        float direct=VehicleMotion.Lerp(laneRate0,laneRate1,alpha)/speed;
        float residual=VehicleMotion.Lerp(laneRate0-speed0*track.PreferredSlope(d0),laneRate1-speed1*track.PreferredSlope(d1),alpha)/speed;
        return RaceSim.clamp(VehicleMotion.Lerp(direct,PreferredSlope(d)+residual,weight),-.38f,.38f);
    }
    public float Heading(float d,float lane,float slope,float speed,float referenceWeight)=>AxleHeading(d,lane,slope,speed,referenceWeight,0);
    float AxisHeading(float d,float lane,float slope,float offset,float span,float referenceWeight)=>
        VehicleMotion.Heading(Along(d,lane,slope,offset-span,referenceWeight),Along(d,lane,slope,offset+span,referenceWeight));
    static float HeadingSpan(float speed)=>RaceSim.clamp(3.0f+speed*.069f,3.5f,8.8f);
    public float AxleHeading(float d,float lane,float slope,float speed,float referenceWeight,float axleZ)=>
        AxisHeading(d,lane,slope,axleZ,HeadingSpan(speed),referenceWeight);
    public float Curvature(float d,float lane,float slope,float speed,float referenceWeight)=>AxleCurvature(d,lane,slope,speed,referenceWeight,0);
    public float AxleCurvature(float d,float lane,float slope,float speed,float referenceWeight,float axleZ){
        // Same heading function as the chassis, with a short symmetric
        // derivative at the rear axle. No independently chosen steering path.
        float span=HeadingSpan(speed),h=RaceSim.clamp(1.9f+speed*.027f,2.1f,4.2f);
        float a=AxisHeading(d,lane,slope,axleZ-h,span,referenceWeight),b=AxisHeading(d,lane,slope,axleZ+h,span,referenceWeight);
        float travel=VehicleMotion.HorizontalDistance(Along(d,lane,slope,axleZ-h,referenceWeight),Along(d,lane,slope,axleZ+h,referenceWeight));
        return VehicleMotion.SignedAngle(b-a)/VehicleMotion.RadToDeg/Math.Max(.2f,travel);
    }
    // Solve only the longitudinal residual; lateral distance is an exact
    // projection on the road normal, even at the inside radius of a hairpin.
    float Residual(float x,float z,float d,out float lane){
        track.HorizontalFrame(d,out var p,out float rx,out float rz);
        float dx=x-p.x,dz=z-p.z;lane=dx*rx+dz*rz;return -dx*rz+dz*rx;
    }
    public void GroundCoordinates(float targetX,float targetZ,ref float d,ref float lane){
        float seed=d,best=d,error=Residual(targetX,targetZ,d,out lane),bestError=Math.Abs(error),bestLane=lane;
        for(int i=0;i<5&&bestError>.002f;i++){
            float derivative=(Residual(targetX,targetZ,d+.10f,out _)-Residual(targetX,targetZ,d-.10f,out _))/.20f;
            if(Math.Abs(derivative)<.025f)break;
            float next=RaceSim.clamp(d-RaceSim.clamp(error/derivative,-1.6f,1.6f),seed-5,seed+5);
            float e=Residual(targetX,targetZ,next,out float l);
            if(Math.Abs(e)>=Math.Abs(error))break;
            d=best=next;error=e;bestError=Math.Abs(e);bestLane=l;
        }
        // A normal can become nearly tangent to the target near the inside
        // of a tight turn. Bracket locally rather than invert a singular matrix.
        if(bestError>.008f){
            float last=seed-5,previous=Residual(targetX,targetZ,last,out float ll);
            if(Math.Abs(previous)<bestError){best=last;bestError=Math.Abs(previous);bestLane=ll;}
            for(int i=1;i<=40;i++){
                float at=seed-5+i*.25f,e=Residual(targetX,targetZ,at,out float l);
                if(Math.Abs(e)<bestError){best=at;bestError=Math.Abs(e);bestLane=l;}
                if(e*previous<0){float lo=last,hi=at,f=previous;for(int k=0;k<13;k++){float mid=(lo+hi)*.5f,m=Residual(targetX,targetZ,mid,out float ml);if(Math.Abs(m)<bestError){best=mid;bestError=Math.Abs(m);bestLane=ml;}if(m*f>0){lo=mid;f=m;}else hi=mid;}}
                if(bestError<.002f)break;last=at;previous=e;
            }
        }
        d=best;lane=bestLane;
    }
    public static float SteeringWeight(Track t,float lane)=>t.HasKerbAtlas?1-Track.Smooth01((Math.Abs(lane)-t.width*.5f)/3.5f):0;
    public static float SuspensionTarget(float residual,bool kerb){
        // Single rigid upright with tyre compliance; prevent tiny atlas-height
        // changes from making an independent front wheel bounce 5-7 cm.
        float dead=.004f,bound=kerb?.035f:.018f;
        return RaceSim.clamp(Math.Sign(residual)*Math.Max(0,Math.Abs(residual)-dead),-bound,bound);
    }
}
/// <summary>Critically damped continuous state with explicit acceleration
/// and rate bounds. Integrate fixed substeps even when render frames vary.</summary>
public struct MotionSpring {
    public float Value {get;private set;}
    public float Rate {get;private set;}
    public bool Ready {get;private set;}
    public void Reset(float value){Value=value;Rate=0;Ready=true;}
    public float Step(float target,float dt,float frequency,float maxRate,float maxAcceleration,bool angle=false){
        if(!Ready){Reset(target);return Value;}
        if(dt<=0)return Value;
        int n=Math.Max(1,(int)Math.Ceiling(Math.Min(.5f,dt)*120));float h=Math.Min(.5f,dt)/n;
        for(int i=0;i<n;i++){
            float error=angle?VehicleMotion.SignedAngle(target-Value):target-Value;
            // Acceleration of a critically damped second-order system.
            float acceleration=RaceSim.clamp(frequency*frequency*error-2*frequency*Rate,-maxAcceleration,maxAcceleration);
            float rate=RaceSim.clamp(Rate+acceleration*h,-maxRate,maxRate);
            Value+=(Rate+rate)*.5f*h;Rate=rate;
        }
        if(angle)Value=VehicleMotion.WrapAngle(Value);
        return Value;
    }
}
}
