using System;
namespace Gridforge.Core {
[Serializable] public sealed class RacingLineTuning {
    public float sampleMeters, maxOffset, carHalfWidth, edgeMargin, gradientStep, regularization;
    public float lateralAcceleration, straightSpeed, braking, acceleration, minCurvature,downforceCoefficient,kerbAllowance;
    public float laneRate, laneAcceleration, laneResponse, passSeparation, passMinSpeed, passHorizon, clearanceFront, clearanceRear, carGap, laneClearance, maxHeadingSlope;
    public int optimizerIterations, optimizerRadius, smoothPasses, curvatureRadius;
    public RacingLineTuning ForVenue(float width){
        var result=(RacingLineTuning)MemberwiseClone();
        result.maxOffset=Math.Min(result.maxOffset,width*.5f-carHalfWidth-edgeMargin);
        result.kerbAllowance=0;return result;
    }
}
// Periodic trajectory in metres. Construction only: no allocation during the race.
// Race distance remains the nominal centreline distance used for timing and pit gates.
public sealed class RacingLine {
    readonly Point3[] center, normal;
    readonly bool authoredNormals;
    readonly float[] offset, cap, bend, banks,leftBound,rightBound;
    readonly float length, step;
    public readonly float laneLimit;
    public readonly RacingLineTuning tuning;
    public readonly float centerCurvatureEnergy, lineCurvatureEnergy, measuredCenterLength, measuredLineLength;
    public int Count=>center.Length;
    public float Step=>step;
    static float Clamp(float v,float lo,float hi)=>Math.Max(lo,Math.Min(hi,v));
    static int Wrap(int i,int n){int j=i%n;return j<0?j+n:j;}
    static float Cat(float a,float b,float c,float d,float t)=>b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*b-3*c+d-a)));
    static float Derivative(float a,float b,float c,float d,float t)=>.5f*(c-a+t*(2*(2*a-5*b+4*c-d)+3*t*(3*b-3*c+d-a)));
    static Point3 Cat(Point3 a,Point3 b,Point3 c,Point3 d,float t)=>new Point3(Cat(a.x,b.x,c.x,d.x,t),Cat(a.y,b.y,c.y,d.y,t),Cat(a.z,b.z,c.z,d.z,t));
    static float Distance(Point3 a,Point3 b){float x=b.x-a.x,z=b.z-a.z;return (float)Math.Sqrt(x*x+z*z);}
    static Point3 Add(Point3 p,Point3 n,float y)=>new Point3(p.x+n.x*y,p.y+n.y*y,p.z+n.z*y);
    static float Curvature(Point3[] points,int i,int r){
        int n=points.Length;var a=points[Wrap(i-r,n)];var b=points[i];var c=points[(i+r)%n];
        float ax=b.x-a.x,az=b.z-a.z,bx=c.x-b.x,bz=c.z-b.z;
        return 2*(float)Math.Atan2(ax*bz-az*bx,ax*bx+az*bz)/Math.Max(.01f,Distance(a,b)+Distance(b,c));
    }
    static float Energy(Point3[] points,int r){float total=0;for(int i=0;i<points.Length;i++){float k=Curvature(points,i,r);total+=k*k;}return total;}
    static float Length(Point3[] points){float sum=0;for(int i=0;i<points.Length;i++)sum+=Distance(points[i],points[(i+1)%points.Length]);return sum;}
    public RacingLine(Track track,RacingLineTuning t){
        tuning=t??throw new ArgumentNullException(nameof(t));length=track.length;
        laneLimit=track.width*.5f-t.carHalfWidth-t.edgeMargin;
        if(t.sampleMeters<=0||t.sampleMeters>6||t.maxOffset<=0||laneLimit<=0||t.maxOffset>laneLimit||t.downforceCoefficient<0||t.kerbAllowance<0||t.kerbAllowance>1.2f||
           t.gradientStep<=0||t.gradientStep>.0625f||t.regularization<0||t.optimizerIterations<1||t.optimizerIterations>1600||
           t.optimizerRadius<1||t.curvatureRadius<1||t.smoothPasses<0||t.lateralAcceleration<=0||t.straightSpeed<=0||
           t.braking<=0||t.acceleration<=0||t.minCurvature<=0||t.laneRate<=0||t.laneAcceleration<=0||t.laneResponse<=0||
           t.passSeparation<=t.laneClearance||t.passMinSpeed<=0||t.passHorizon<=0||t.clearanceFront<=0||t.clearanceRear<=0||
           t.carGap<=0||t.laneClearance<=0||t.maxHeadingSlope<=0)throw new ArgumentException("Racing line tuning");
        int count=(int)Math.Ceiling(length/t.sampleMeters);step=length/count;
        authoredNormals=track.AuthoredSurface&&count==track.n;
        if(count<=Math.Max(t.optimizerRadius,t.curvatureRadius)*2)throw new ArgumentException("Racing line sample count");
        center=new Point3[count];normal=new Point3[count];offset=new float[count];cap=new float[count];bend=new float[count];banks=new float[count];leftBound=new float[count];rightBound=new float[count];
        // Densify the source with a periodic cubic, then resample by accumulated horizontal arc length.
        // The nominal lap length is preserved; the measured path length is recorded separately.
        int denseCount=Math.Max(track.n*3,count);var dense=new Point3[denseCount+1];var arc=new float[denseCount+1];
        int n=track.n;
        for(int j=0;j<=denseCount;j++){
            float f=(float)j/denseCount*n;int i=(int)f;float u=f-i;
            dense[j]=Cat(track.path[Wrap(i-1,n)],track.path[i%n],track.path[(i+1)%n],track.path[(i+2)%n],u);
            if(j>0)arc[j]=arc[j-1]+Distance(dense[j-1],dense[j]);
        }
        measuredCenterLength=arc[denseCount];if(measuredCenterLength<=0)throw new ArgumentException("Degenerate path");
        int cursor=0;
        for(int i=0;i<count;i++){
            // Authored height tiles share the exact nominal station grid; never reparameterize it.
            if(track.AuthoredSurface&&count==track.n){center[i]=track.path[i];banks[i]=track.bank[i];continue;}
            float d=measuredCenterLength*i/count;
            while(cursor+1<denseCount&&arc[cursor+1]<d)cursor++;
            float u=(d-arc[cursor])/Math.Max(.0001f,arc[cursor+1]-arc[cursor]);var a=dense[cursor];var b=dense[cursor+1];
            center[i]=new Point3(a.x+(b.x-a.x)*u,a.y+(b.y-a.y)*u,a.z+(b.z-a.z)*u);
            float raw=(cursor+u)*n/denseCount;int k=(int)raw;float f=raw-k;
            banks[i]=track.bank[k%n]+(track.bank[(k+1)%n]-track.bank[k%n])*f;
        }
        for(int i=0;i<count;i++){
            var a=center[Wrap(i-1,count)];var b=center[(i+1)%count];float x=b.x-a.x,z=b.z-a.z,d=Math.Max(.0001f,Distance(a,b));
            normal[i]=new Point3(z/d,(float)Math.Tan(banks[i]*.0174532925f),-x/d);
            float limit=Math.Min(t.maxOffset,laneLimit);
            // Unauthored road ribbons cannot use a lane wider than the local turn radius.
            if(!track.AuthoredSurface){float k=Curvature(center,i,Math.Min(4,t.curvatureRadius));limit=Math.Min(limit,.68f/Math.Max(.005f,Math.Abs(k)));}
            leftBound[i]=limit+t.kerbAllowance*track.KerbAllowance(i*step,-1);
            rightBound[i]=limit+t.kerbAllowance*track.KerbAllowance(i*step,1);
        }
        // Projected descent on periodic second differences + offset regularization.
        // This searches for gentle entry/apex/exit transitions in the existing corridor.
        var route=new Point3[count];var q=new Point3[count];var work=new float[count];int r=t.optimizerRadius;
        for(int j=0;j<t.optimizerIterations;j++){
            for(int i=0;i<count;i++)route[i]=Add(center[i],normal[i],offset[i]);
            for(int i=0;i<count;i++){var a=route[Wrap(i-r,count)];var b=route[i];var c=route[(i+r)%count];q[i]=new Point3(a.x+c.x-2*b.x,0,a.z+c.z-2*b.z);}
            for(int i=0;i<count;i++){
                var a=q[Wrap(i-r,count)];var b=q[i];var c=q[(i+r)%count];var v=normal[i];
                float grad=(a.x+c.x-2*b.x)*v.x+(a.z+c.z-2*b.z)*v.z+t.regularization*offset[i];
                work[i]=Clamp(offset[i]-t.gradientStep*grad,-leftBound[i],rightBound[i]);
            }
            Array.Copy(work,offset,count);
        }
        for(int j=0;j<t.smoothPasses;j++){
            for(int i=0;i<count;i++)work[i]=Clamp((offset[Wrap(i-2,count)]+2*offset[Wrap(i-1,count)]+3*offset[i]+2*offset[(i+1)%count]+offset[(i+2)%count])/9,-leftBound[i],rightBound[i]);
            Array.Copy(work,offset,count);
        }
        centerCurvatureEnergy=Energy(center,t.curvatureRadius);
        // Do not accept a candidate that increases the total sampled curvature energy.
        for(int i=0;i<count;i++)route[i]=Add(center[i],normal[i],offset[i]);
        for(int attempt=0;attempt<12&&Energy(route,t.curvatureRadius)>centerCurvatureEnergy;attempt++){
            for(int i=0;i<count;i++){offset[i]*=.5f;route[i]=Add(center[i],normal[i],offset[i]);}
        }
        if(Energy(route,t.curvatureRadius)>centerCurvatureEnergy){Array.Clear(offset,0,count);Array.Copy(center,route,count);}
        lineCurvatureEnergy=Energy(route,t.curvatureRadius);measuredLineLength=Length(route);
        for(int i=0;i<count;i++){
            bend[i]=Curvature(route,i,t.curvatureRadius);
            // Speed is derived from the actual racing trajectory, not the centre line.
            // Aero load grows with speed squared; the straight cap still limits top speed.
            float k=Math.Abs(bend[i]);
            cap[i]=Math.Min(t.straightSpeed,(float)Math.Sqrt(t.lateralAcceleration/Math.Max(t.minCurvature,k-t.downforceCoefficient)));
        }
        for(int j=0;j<4;j++){
            for(int i=count-1;i>=0;i--){float v=cap[(i+1)%count];cap[i]=Math.Min(cap[i],(float)Math.Sqrt(v*v+2*t.braking*step));}
            for(int i=0;i<count;i++){float v=cap[Wrap(i-1,count)];cap[i]=Math.Min(cap[i],(float)Math.Sqrt(v*v+2*t.acceleration*step));}
        }
    }
    float Index(float d){float s=d%length;if(s<0)s+=length;float i=s/step;return i>=center.Length?0:i;}
    float Sample(float[] arr,float d){float f=Index(d);int i=(int)f;return arr[i]+(arr[(i+1)%arr.Length]-arr[i])*(f-i);}
    public float Bound(float d,float side)=>Sample(side<0?leftBound:rightBound,d);
    public float PreferredLane(float d){
        float f=Index(d);int i=(int)f,n=offset.Length;
        return Clamp(Cat(offset[Wrap(i-1,n)],offset[i],offset[(i+1)%n],offset[(i+2)%n],f-i),-Bound(d,-1),Bound(d,1));
    }
    public float Speed(float d)=>Sample(cap,d);
    public float Curvature(float d)=>Sample(bend,d);
    public Point3 Point(float d){float f=Index(d);int i=(int)f,n=center.Length;return Cat(center[Wrap(i-1,n)],center[i],center[(i+1)%n],center[(i+2)%n],f-i);}
    Point3 Tangent(float d){
        float f=Index(d);int i=(int)f,n=center.Length;float u=f-i;var a=center[Wrap(i-1,n)];var b=center[i];var c=center[(i+1)%n];var e=center[(i+2)%n];
        return new Point3(Derivative(a.x,b.x,c.x,e.x,u),Derivative(a.y,b.y,c.y,e.y,u),Derivative(a.z,b.z,c.z,e.z,u));
    }
    // On the authored atlas, source normals at every 2m knot are also the
    // normals used to generate the lane/height samples. Interpolate these
    // normals, not the noisy derivative of the centre spline between knots.
    // A raw derivative made offset curves locally reverse at T1 and T10.
    void HorizontalRight(float d,out float rx,out float rz){
        if(authoredNormals){
            float f=Index(d);int i=(int)f,n=normal.Length;
            var v=Cat(normal[Wrap(i-1,n)],normal[i],normal[(i+1)%n],normal[(i+2)%n],f-i);
            float m=Math.Max(.0001f,(float)Math.Sqrt(v.x*v.x+v.z*v.z));rx=v.x/m;rz=v.z/m;return;
        }
        var t=Tangent(d);float len=Math.Max(.0001f,(float)Math.Sqrt(t.x*t.x+t.z*t.z));rx=t.z/len;rz=-t.x/len;
    }
    public float Yaw(float d){HorizontalRight(d,out float rx,out float rz);return (float)Math.Atan2(-rz,rx)*57.2957795f;}
    public void HorizontalFrame(float d,out Point3 p,out float rx,out float rz){p=Point(d);HorizontalRight(d,out rx,out rz);}
    public Point3 LanePoint(float d,float lane){
        HorizontalFrame(d,out var p,out float rx,out float rz);float b=Sample(banks,d)*.0174532925f;
        return new Point3(p.x+rx*lane,p.y+(float)Math.Tan(b)*lane,p.z+rz*lane);
    }
    public float MotionYaw(float d,float lane,float slope){
        float u=Clamp(slope,-tuning.maxHeadingSlope,tuning.maxHeadingSlope);
        var a=LanePoint(d-step,lane-u*step);var b=LanePoint(d+step,lane+u*step);
        return (float)Math.Atan2(b.x-a.x,b.z-a.z)*57.2957795f;
    }
}
}
