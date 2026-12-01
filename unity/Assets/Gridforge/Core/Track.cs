using System;
using System.Collections.Generic;
using System.Linq;
namespace Gridforge.Core {
[Serializable] public sealed class VenueData {public string key,name,location,country,style;public float length,width;public int laps;public bool survey;public float[] path,banks,pit,pitBoxes;public TerrainData terrain;}
[Serializable] public sealed class TerrainData {public float x,y,step;public int nx,ny;public string h;}
[Serializable] public sealed class CalendarData {public VenueData[] venues;}
public struct Point3 {public float x,y,z;public Point3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}}
public sealed class Track {
    public readonly string key,name,location,country,style;public readonly float length,width,pitEntry,pitExit,pitSpan,pitSide;public readonly int laps,n;public readonly bool surveyed;
    public readonly Point3[] path;public readonly float[] bank,speedProfile,curvature;public readonly VenueData data;public readonly RacingLine racingLine;
    public Track(string key,VenueData v,RacingLineTuning lineTuning=null){
        data=v;this.key=key;name=v.name;location=v.location;country=v.country;style=v.style;length=v.length;width=v.width;laps=v.laps;surveyed=v.survey;
        n=v.path.Length/3;if(n<5||v.banks.Length!=n||length<=0||width<=0||v.pit.Length<3)throw new ArgumentException("Venue data");
        path=new Point3[n];for(int i=0;i<n;i++)path[i]=new Point3(v.path[3*i],v.path[3*i+2],-v.path[3*i+1]);bank=v.banks;pitSide=v.pit[0];pitEntry=v.pit[1];pitExit=v.pit[2];pitSpan=wrap(pitExit-pitEntry);
        speedProfile=new float[n];curvature=new float[n];float ds=length/n;
        for(int i=0;i<n;i++){var a=path[(i+n-2)%n];var b=path[i];var c=path[(i+2)%n];float ax=b.x-a.x,az=b.z-a.z,bx=c.x-b.x,bz=c.z-b.z;curvature[i]=(float)Math.Atan2(ax*bz-az*bx,ax*bx+az*bz)/(2*ds);speedProfile[i]=Math.Min(94f,(float)Math.Sqrt(24f/Math.Max(.0025f,Math.Abs(curvature[i]))));}
        for(int q=0;q<2;q++)for(int i=n-1;i>=0;i--)speedProfile[i]=Math.Min(speedProfile[i],(float)Math.Sqrt(speedProfile[(i+1)%n]*speedProfile[(i+1)%n]+30f*ds));
        if(key=="bahrain"&&lineTuning!=null)racingLine=new RacingLine(this,lineTuning);
    }
    public float wrap(float d){float r=d%length;return r<0?r+length:r;}
    private float index(float d)=>wrap(d)/length*n;
    public Point3 point(float d){if(racingLine!=null)return racingLine.Point(d);float f=index(d);int i=Math.Min(n-1,(int)f);float u=f-i;var a=path[i];var b=path[(i+1)%n];return new Point3(a.x+(b.x-a.x)*u,a.y+(b.y-a.y)*u,a.z+(b.z-a.z)*u);}
    public float yaw(float d){if(racingLine!=null)return racingLine.Yaw(d);int i=Math.Min(n-1,(int)index(d));var a=path[(i+n-1)%n];var b=path[(i+2)%n];return (float)Math.Atan2(b.x-a.x,b.z-a.z)*57.2957795f;}
    public Point3 lanePoint(float d,float lane){if(racingLine!=null)return racingLine.LanePoint(d,lane);var p=point(d);float angle=yaw(d)*.0174532925f;float b=bank[Math.Min(n-1,(int)index(d))];return new Point3(p.x+(float)Math.Cos(angle)*lane,p.y+(float)Math.Tan(b*.0174532925f)*lane,p.z-(float)Math.Sin(angle)*lane);}
    public float speed(float d)=>racingLine!=null?racingLine.Speed(d):speedProfile[Math.Min(n-1,(int)index(d))];
    public float routeCurvature(float d)=>racingLine!=null?racingLine.Curvature(d):curvature[Math.Min(n-1,(int)index(d))];
    public float preferredLane(float d)=>racingLine!=null?racingLine.PreferredLane(d):RaceSim.clamp(routeCurvature(d)*145,-2.5f,2.5f);
    public float motionYaw(float d,float lane,float slope)=>racingLine!=null?racingLine.MotionYaw(d,lane,slope):yaw(d);
    public bool straight(float d)=>speed(d)>78&&speed(d+65)>78&&Math.Abs(routeCurvature(d))<.0038f;
    public float PitBox(GridTuning tuning,int team,int count){if(data.pitBoxes==null||data.pitBoxes.Length!=2)return GridGeometry.pitBox(tuning,pitSpan,team,count);float first=data.pitBoxes[0],last=data.pitBoxes[1],d=first+(last-first)*team/Math.Max(1,count-1);if(first<0||last>=pitSpan||last<=first||team<0||team>=count)throw new ArgumentException("Authored pit box geometry");return d;}
    public float pitOffset(float d){float p=wrap(d-pitEntry);if(p>pitSpan)return 0;float f=Math.Min(1,Math.Min(p/75,(pitSpan-p)/75));return pitSide*(width*.5f+4.3f)*Math.Max(0,f);}
}
}
