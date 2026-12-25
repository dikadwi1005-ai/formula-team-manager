using System;
using System.Collections.Generic;
using System.Linq;
namespace Gridforge.Core {
[Serializable] public sealed class VenueData {public string key,name,location,country,style;public float length,width;public int laps;public bool survey;public float[] path,banks,pit,pitBoxes,grid,pitDrive,pitLimiter,floodlights,kerbLeft,kerbRight,barrierLeft,barrierRight;public float surfaceMinLane,surfaceLaneStep;public int surfaceLaneCount;public string surfaceHeights;public TerrainData terrain;}
[Serializable] public sealed class TerrainData {public float x,y,step;public int nx,ny;public string h;}
[Serializable] public sealed class CalendarData {public VenueData[] venues;}
public struct Point3 {public float x,y,z;public Point3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}}
public sealed class Track {
    public readonly string key,name,location,country,style;public readonly float length,width,pitEntry,pitExit,pitSpan,pitSide;public readonly int laps,n;public readonly bool surveyed;
    public readonly float pitLimitStart,pitLimitEnd; readonly float[] pitTimes; readonly float pitStep;
    public float PitLimiterLength=>pitLimitEnd-pitLimitStart;
    public readonly Point3[] path;public readonly float[] bank,speedProfile,curvature;public readonly VenueData data;public readonly RacingLine racingLine;readonly short[] surface;public bool AuthoredSurface=>surface!=null;
    public bool HasKerbAtlas=>data.kerbLeft!=null&&data.kerbRight!=null&&data.kerbLeft.Length==n&&data.kerbRight.Length==n;
    // Taper at longitudinal ends of a real kerb. Remaining two tyres stay on asphalt.
    readonly float[] smoothLeft,smoothRight;
    static float[] SmoothKerbs(float[] source){var result=new float[source.Length];int n=source.Length;for(int i=0;i<n;i++){float sum=0;for(int k=-5;k<=5;k++)if(source[(i+k+n)%n]>=7.4f)sum+=6-Math.Abs(k);result[i]=sum/36f;}return result;}
    public float KerbAllowance(float d,float side){
        if(!HasKerbAtlas)return 0;var a=side<0?smoothLeft:smoothRight;
        float f=index(d);int i=Math.Min(n-1,(int)f);return VehicleMotion.Lerp(a[i],a[(i+1)%n],f-i);
    }
    public float LaneLimit(float d,float side)=>racingLine!=null?racingLine.Bound(d,side):width*.5f-1.3f;
    public float ClampLane(float d,float lane)=>RaceSim.clamp(lane,-LaneLimit(d,-1),LaneLimit(d,1));
    public float PreferredSlope(float d){const float a=4;return (preferredLane(d+a)-preferredLane(d-a))/(2*a);}
    public Track(string key,VenueData v,RacingLineTuning lineTuning=null){
        if(v==null||v.path==null||v.path.Length%3!=0||v.banks==null||v.pit==null||
           !JavaMath.Finite(v.length)||!JavaMath.Finite(v.width)||v.laps<=0||
           v.path.Any(x=>!JavaMath.Finite(x))||v.banks.Any(x=>!JavaMath.Finite(x))||v.pit.Any(x=>!JavaMath.Finite(x)))throw new ArgumentException("Invalid venue coordinates");
        data=v;this.key=key;name=v.name;location=v.location;country=v.country;style=v.style;length=v.length;width=v.width;laps=v.laps;surveyed=v.survey;
        n=v.path.Length/3;if(n<5||v.banks.Length!=n||length<=0||width<=0||v.pit.Length<3)throw new ArgumentException("Venue data");
        if(HasKerbAtlas){smoothLeft=SmoothKerbs(v.kerbLeft);smoothRight=SmoothKerbs(v.kerbRight);}
        bool authoredBahrain=v.surfaceLaneCount>0||key=="bahrain";
        bool flipGeoNorth=!authoredBahrain&&v.terrain!=null;
        float zSign=flipGeoNorth?1f:-1f;
        path=new Point3[n];for(int i=0;i<n;i++)path[i]=new Point3(v.path[3*i],v.path[3*i+2],zSign*v.path[3*i+1]);
        bank=v.banks;pitSide=flipGeoNorth?-v.pit[0]:v.pit[0];pitEntry=v.pit[1];pitExit=v.pit[2];pitSpan=wrap(pitExit-pitEntry);
        pitLimitStart=v.pitLimiter!=null&&v.pitLimiter.Length==2?v.pitLimiter[0]:0;
        pitLimitEnd=v.pitLimiter!=null&&v.pitLimiter.Length==2?v.pitLimiter[1]:pitSpan;
        if(!JavaMath.Finite(pitLimitStart)||!JavaMath.Finite(pitLimitEnd)||pitLimitStart<0||pitLimitEnd>pitSpan||pitLimitEnd<=pitLimitStart)throw new ArgumentException("Invalid pit speed gates");
        int segments=Math.Max(1,(int)Math.Ceiling(pitSpan));pitStep=pitSpan/segments;pitTimes=new float[segments+1];
        for(int i=0;i<segments;i++)pitTimes[i+1]=pitTimes[i]+pitStep/PitSpeedAtOffset((i+.5f)*pitStep);
        if(v.surfaceLaneCount>0&&!string.IsNullOrEmpty(v.surfaceHeights)){
            var bytes=Convert.FromBase64String(v.surfaceHeights);
            if(v.surfaceLaneCount<2||!JavaMath.Finite(v.surfaceMinLane)||!JavaMath.Finite(v.surfaceLaneStep)||v.surfaceLaneStep<=0||bytes.LongLength!=(long)n*v.surfaceLaneCount*2)throw new ArgumentException("Invalid authored surface atlas");
            surface=new short[n*v.surfaceLaneCount];for(int i=0;i<surface.Length;i++)surface[i]=(short)(bytes[i*2]|bytes[i*2+1]<<8);
        }
        speedProfile=new float[n];curvature=new float[n];float ds=length/n;
        for(int i=0;i<n;i++){var a=path[(i+n-2)%n];var b=path[i];var c=path[(i+2)%n];float ax=b.x-a.x,az=b.z-a.z,bx=c.x-b.x,bz=c.z-b.z;curvature[i]=(float)Math.Atan2(ax*bz-az*bx,ax*bx+az*bz)/(2*ds);speedProfile[i]=Math.Min(94f,(float)Math.Sqrt(24f/Math.Max(.0025f,Math.Abs(curvature[i]))));}
        for(int q=0;q<2;q++)for(int i=n-1;i>=0;i--)speedProfile[i]=Math.Min(speedProfile[i],(float)Math.Sqrt(speedProfile[(i+1)%n]*speedProfile[(i+1)%n]+30f*ds));
        if(lineTuning!=null&&TrackRaceProfile.ExpandedVenues.Contains(key))racingLine=new RacingLine(this,key=="bahrain"?lineTuning:lineTuning.ForVenue(width));
    }
    public float wrap(float d){float r=d%length;return r<0?r+length:r;}
    private float index(float d)=>wrap(d)/length*n;
    public Point3 point(float d){if(racingLine!=null)return racingLine.Point(d);float f=index(d);int i=Math.Min(n-1,(int)f);float u=f-i;var a=path[i];var b=path[(i+1)%n];return new Point3(a.x+(b.x-a.x)*u,a.y+(b.y-a.y)*u,a.z+(b.z-a.z)*u);}
    public float yaw(float d){if(racingLine!=null)return racingLine.Yaw(d);int i=Math.Min(n-1,(int)index(d));var a=path[(i+n-1)%n];var b=path[(i+2)%n];return (float)Math.Atan2(b.x-a.x,b.z-a.z)*57.2957795f;}
    public void HorizontalFrame(float d,out Point3 p,out float rx,out float rz){
        if(racingLine!=null){racingLine.HorizontalFrame(d,out p,out rx,out rz);return;}
        p=point(d);float a=yaw(d)*.0174532925f;rx=(float)Math.Cos(a);rz=-(float)Math.Sin(a);
    }
    public Point3 lanePoint(float d,float lane){if(racingLine!=null)return racingLine.LanePoint(d,lane);var p=point(d);float angle=yaw(d)*.0174532925f;float b=bank[Math.Min(n-1,(int)index(d))];return new Point3(p.x+(float)Math.Cos(angle)*lane,p.y+(float)Math.Tan(b*.0174532925f)*lane,p.z-(float)Math.Sin(angle)*lane);}
    public float speed(float d)=>racingLine!=null?racingLine.Speed(d):speedProfile[Math.Min(n-1,(int)index(d))];
    public float routeCurvature(float d)=>racingLine!=null?racingLine.Curvature(d):curvature[Math.Min(n-1,(int)index(d))];
    public float preferredLane(float d)=>racingLine!=null?racingLine.PreferredLane(d):RaceSim.clamp(routeCurvature(d)*145,-2.5f,2.5f);
    public float motionYaw(float d,float lane,float slope)=>racingLine!=null?racingLine.MotionYaw(d,lane,slope):yaw(d);
    // Match the procedural venue guard rail exactly; leave authored mesh collision
    // unclaimed until a road-to-wall geometry atlas exists.
    public bool GuardRailPresent(float d,int side){
        if(side==0)return false;
        if(AuthoredSurface)return GuardRailContactLaneAt(d,side)>0;
        if(side!=pitSide)return true;
        float start=pitExit+45,span=wrap(pitEntry-45-start);
        return wrap(d-start)<span;
    }
    public float GuardRailContactLane=>width*.5f+3.3f-TrafficClearance.Width*.5f;
    public float GuardRailContactLaneAt(float d,int side){
        if(!AuthoredSurface)return GuardRailContactLane;
        var arr=side<0?data.barrierLeft:data.barrierRight;
        if(arr==null||arr.Length!=n)return 0;
        float f=index(d);int i=Math.Min(n-1,(int)f),j=(i+1)%n;
        if(arr[i]<=0||arr[j]<=0)return 0;
        float distance=VehicleMotion.Lerp(arr[i],arr[j],f-i);
        return Math.Max(0,distance-TrafficClearance.Width*.5f);
    }
    public bool straight(float d)=>speed(d)>78&&speed(d+65)>78&&Math.Abs(routeCurvature(d))<.0038f;
    // Original geometry-derived straight zones. These are not imported FIA
    // timing-loop coordinates or copied Season Update zone data.
    float[] aeroEntry,aeroExit;float aeroStep;
    void BuildAeroZones(){
        int count=Math.Max(16,(int)Math.Ceiling(length/2f));aeroStep=length/count;
        bool[] safe=new bool[count];for(int i=0;i<count;i++)safe[i]=straight(i*aeroStep);
        aeroEntry=new float[count];aeroExit=new float[count];int run=0;
        for(int i=0;i<count*2;i++){int j=i%count;run=safe[j]?Math.Min(count,run+1):0;if(i>=count)aeroEntry[j]=Math.Max(0,run-1)*aeroStep;}
        run=0;for(int i=count*2-1;i>=0;i--){int j=i%count;run=safe[j]?Math.Min(count,run+1):0;if(i<count)aeroExit[j]=Math.Max(0,run-1)*aeroStep;}
    }
    public float AeroEnvelope(float d,float speed){
        if(key=="monaco"||!straight(d))return 0;
        if(aeroEntry==null)BuildAeroZones();
        float f=wrap(d)/aeroStep;int i=Math.Min(aeroEntry.Length-1,(int)f),j=(i+1)%aeroEntry.Length;float u=f-i;
        float entry=VehicleMotion.Lerp(aeroEntry[i],aeroEntry[j],u),exit=VehicleMotion.Lerp(aeroExit[i],aeroExit[j],u);
        // Both flaps must return to Corner Mode before reaching the braking
        // zone. The base safe interval already checks 65m ahead.
        float begin=Smooth01(entry/Math.Max(12,speed*.27f)),end=Smooth01((exit-3)/Math.Max(12,speed*.36f));
        return Math.Min(begin,end);
    }

    public float PitSpeedAtOffset(float offset){
        if(offset<pitLimitStart)return Math.Min(48f,(float)Math.Sqrt(22.22f*22.22f+2*12f*(pitLimitStart-offset)));
        if(offset>pitLimitEnd)return Math.Min(52f,(float)Math.Sqrt(22.22f*22.22f+2*7f*(offset-pitLimitEnd)));
        return 22.22f;
    }
    public float PitApproachSpeed(float distance){
        float remaining=wrap(pitEntry-distance);
        if(pitLimitStart<=0||remaining>240)return float.PositiveInfinity;
        float entrySpeed=PitSpeedAtOffset(0);
        return (float)Math.Sqrt(entrySpeed*entrySpeed+2*12f*remaining);
    }
    float PitTimeAt(float offset){
        float f=RaceSim.clamp(offset/pitStep,0,pitTimes.Length-1);
        int i=Math.Min(pitTimes.Length-2,(int)f);
        return pitTimes[i]+(pitTimes[i+1]-pitTimes[i])*(f-i);
    }
    public float PitTransitSeconds(float from,float to)=>Math.Max(0,PitTimeAt(to)-PitTimeAt(from));
    public float PitOffsetAtFraction(float from,float to,float fraction){
        float time=PitTimeAt(from)+PitTransitSeconds(from,to)*RaceSim.clamp(fraction,0,1);
        int lo=0,hi=pitTimes.Length-1;
        while(hi-lo>1){int mid=(lo+hi)/2;if(pitTimes[mid]<=time)lo=mid;else hi=mid;}
        return RaceSim.clamp((lo+(time-pitTimes[lo])/Math.Max(.00001f,pitTimes[hi]-pitTimes[lo]))*pitStep,from,to);
    }
    public float PitBox(GridTuning tuning,int team,int count){if(data.pitBoxes==null||data.pitBoxes.Length!=2)return GridGeometry.pitBox(tuning,pitSpan,team,count);float first=data.pitBoxes[0],last=data.pitBoxes[1],d=first+(last-first)*team/Math.Max(1,(data.pitDrive!=null?12:count)-1);if(first<0||last>=pitSpan||last<=first||team<0||team>=count)throw new ArgumentException("Authored pit box geometry");return d;}
    public float GridDistance(GridTuning tuning,int slot)=>data.grid!=null&&data.grid.Length==4?data.grid[0]-slot*data.grid[1]:GridGeometry.distance(tuning,slot);
    public float GridLane(GridTuning tuning,int slot)=>data.grid!=null&&data.grid.Length==4?data.grid[2]*data.grid[3]*(slot%2==0?1:-1):GridGeometry.lane(tuning,slot);
    public float GridSpacing(GridTuning tuning)=>data.grid!=null&&data.grid.Length==4?data.grid[1]:tuning.gridSpacing;
    public static float Smooth01(float a){a=RaceSim.clamp(a,0,1);return a*a*(3-2*a);}
    public float pitOffset(float d){
        float p=wrap(d-pitEntry);if(p>pitSpan)return 0;
        if(data.pitDrive!=null&&data.pitDrive.Length==5)return pitSide*data.pitDrive[0]*Math.Min(Smooth01(p/data.pitDrive[1]),Smooth01((pitSpan-p)/data.pitDrive[2]));
        float f=Math.Min(1,Math.Min(p/75,(pitSpan-p)/75));return pitSide*(width*.5f+4.3f)*Math.Max(0,f);
    }
    public float PitServiceLane(float d,float box){
        float lane=pitOffset(d);if(data.pitDrive==null||data.pitDrive.Length!=5)return lane;
        float delta=wrap(d-pitEntry)-box;float blend=1-Smooth01(Math.Abs(delta)/data.pitDrive[4]);
        return lane+(pitSide*data.pitDrive[3]-lane)*blend;
    }
    public Point3 SurfacePoint(float d,float lane){
        var p=lanePoint(d,lane);
        if(surface==null)return p;
        float f=index(d),q=(lane-data.surfaceMinLane)/data.surfaceLaneStep;
        int i=Math.Min(n-1,(int)f),j=(int)Math.Floor(q),count=data.surfaceLaneCount;
        if(j<0||j>=count-1)return p;
        int i2=(i+1)%n;float u=f-i,v=q-j;
        short a=surface[i*count+j],b=surface[i2*count+j],c=surface[i*count+j+1],e=surface[i2*count+j+1];
        // Do not blend a missing/off-road sample into the height. Renormalize valid weights.
        float h=0,w=0;void Add(short z,float weight){if(z==32767)return;h+=z*weight;w+=weight;}
        Add(a,(1-u)*(1-v));Add(b,u*(1-v));Add(c,(1-u)*v);Add(e,u*v);
        if(w>.01f)p.y=h/w*.001f;return p;
    }
}
}
