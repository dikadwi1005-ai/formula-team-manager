using System;
namespace Gridforge.Core {
/// <summary>Conservative collision reservation in physical track-space. No rigid-body
/// crash simulation: drivers yield before two protected car volumes can intersect.</summary>
public static class TrafficClearance {
    public const float Length=6.2f, Width=2.20f;
    public static float SignedGap(Track track,float a,float b)=>track.wrap(b-a+track.length*.5f)-track.length*.5f;
    public static float Lateral(Track t,float d0,float l0,bool p0,float d1,float l1,bool p1){
        if(p0||p1)return Math.Abs(l0-l1);
        return Math.Abs((l0-t.preferredLane(d0))-(l1-t.preferredLane(d1)));
    }
    public static bool Active(RaceSim.Car c)=>!c.retired&&(c.finish<=0||(c.lap>0&&!c.cooldownDone));
    // Convert the real bumper gap into station units; inside line at a hairpin is much
    // shorter than the centreline. A 9m station gap can be <5m physically.
    public static float StationGap(Track t,float d,float lane){
        var a=t.lanePoint(d-1.0f,lane);var b=t.lanePoint(d+1.0f,lane);
        return Length/RaceSim.clamp(VehicleMotion.HorizontalDistance(a,b)*.5f,.43f,1.25f);
    }
    struct Pose {
        public Point3 p;public float s,c;
        public Pose(Track track,float d,float lane,float velocity,float speed){
            p=track.lanePoint(d,lane);
            float h=VehicleMotion.PathHeading(track,d,lane,RaceSim.clamp(velocity/Math.Max(12,speed),-.30f,.30f),track.HasKerbAtlas&&Math.Abs(lane)<=track.width*.5f)/VehicleMotion.RadToDeg;
            s=(float)Math.Sin(h);c=(float)Math.Cos(h);
        }
    }
    // Conservative convex planform of all five independently measured meshes.
    // It follows the narrower nose and rear endplate tips instead of clipping
    // the empty corners of an axis-aligned rectangle. Units are metres.
    static readonly float[] X={-.68f,.68f,.968f,.968f,.18f,-.18f,-.968f,-.968f};
    static readonly float[] Z={-2.78f,-2.78f,-2.32f,2.43f,2.78f,2.78f,2.43f,-2.32f};
    static void Extent(Pose pose,float u,float v,out float lo,out float hi){
        float lx=pose.c*u-pose.s*v,lz=pose.s*u+pose.c*v;
        lo=float.PositiveInfinity;hi=float.NegativeInfinity;
        for(int i=0;i<X.Length;i++){float t=X[i]*lx+Z[i]*lz;lo=Math.Min(lo,t);hi=Math.Max(hi,t);}
    }
    static float Penetration(Pose a,Pose b,float margin){
        float dx=b.p.x-a.p.x,dz=b.p.z-a.p.z;
        if(dx*dx+dz*dz>(6.1f+margin*2)*(6.1f+margin*2))return -1;
        float depth=float.PositiveInfinity;
        for(int j=0;j<2;j++){
            Pose p=j==0?a:b;
            for(int i=0;i<X.Length;i++){
                int k=(i+1)%X.Length;
                float u=Z[k]-Z[i],v=X[i]-X[k],norm=(float)Math.Sqrt(u*u+v*v);
                u/=norm;v/=norm;
                float wx=u*p.c+v*p.s,wz=-u*p.s+v*p.c;
                Extent(a,wx,wz,out float al,out float ah);Extent(b,wx,wz,out float bl,out float bh);
                float shift=dx*wx+dz*wz;bl+=shift;bh+=shift;
                float overlap=Math.Min(ah-bl,bh-al)+2*margin;
                if(overlap<=0)return overlap;
                depth=Math.Min(depth,overlap);
            }
        }
        return depth;
    }
    static Pose P(Track t,RaceSim.Car a)=>new Pose(t,a.d,a.lane,a.laneVelocity,a.speed);
    static bool Intersects(Track t,RaceSim.Car a,RaceSim.Car b,float margin=0f){
        if(!Active(a)||!Active(b)||Math.Abs(SignedGap(t,a.d,b.d))>18)return false;
        var pa=t.lanePoint(a.d,a.lane);var pb=t.lanePoint(b.d,b.lane);
        float dx=pa.x-pb.x,dz=pa.z-pb.z;if(dx*dx+dz*dz>42)return false;
        return Penetration(P(t,a),P(t,b),margin)>0;
    }
    public static bool BodiesOverlap(Track t,RaceSim.Car a,RaceSim.Car b)=>Intersects(t,a,b);
    static float FollowLane(Track t,RaceSim.Car c,float d,float dt){
        if(c.pit>=2||c.incident!=0)return c.prevLane;
        // Re-evaluate the reference at the reserved station instead of clipping
        // its lateral component a second time. Independent yielding remains bounded.
        float aim=t.ClampLane(d,c.prevLane+t.preferredLane(d)-t.preferredLane(c.prevD));
        return t.AuthoredSurface?aim:c.prevLane+RaceSim.clamp(aim-c.prevLane,-dt*5f,dt*5f);
    }
    static void Set(RaceSim.Car c,float d,float l,float dt){
        c.d=d;c.lane=l;c.speed=Math.Min(c.speed,Math.Max(0,(d-c.prevD)/dt));c.laneVelocity=(l-c.prevLane)/dt;
    }
    static bool Free(Track track,RaceSim.Car[] cars,RaceSim.Car c){
        foreach(var o in cars)if(o!=c&&Intersects(track,c,o,.075f))return false;
        return true;
    }
    static bool Yield(Track track,RaceSim.Car[] cars,RaceSim.Car c,RaceSim.Car rival,float dt){
        if(c.pit>=2)return false;
        float sign=c.prevLane<rival.prevLane?-1:1;
        // A blocked car first frees lateral space, then accelerates through the corner.
        // Prioritise the outside escape corridor and leave the control's committed target there.
        for(int k=0;k<2;k++){
            float side=k==0?sign:-sign, lane=c.prevLane+RaceSim.clamp(track.ClampLane(c.prevD,c.prevLane+side*dt*2.6f)-c.prevLane,-dt*2.6f,dt*2.6f);
            if(Math.Abs(lane-c.prevLane)<.008f)continue;
            float old=c.lane,oldV=c.laneVelocity;
            c.lane=lane;c.laneVelocity=(lane-c.prevLane)/dt;
            if(Free(track,cars,c)){
                c.laneLock=1.6f;c.targetLane=track.ClampLane(c.d,c.lane+side*1.9f);return true;
            }
            c.lane=old;c.laneVelocity=oldV;
        }
        return false;
    }
    public static bool Reserve(Track track,RaceSim.Car[] cars,float dt){
        if(!JavaMath.Finite(dt)||dt<=0)return false;
        bool changed=false;
        for(int pass=0;pass<5;pass++){
            bool any=false;
            for(int i=0;i<cars.Length;i++){var a=cars[i];if(!Active(a))continue;
                for(int j=i+1;j<cars.Length;j++){var b=cars[j];if(!Active(b))continue;
                    float before=SignedGap(track,a.prevD,b.prevD),after=SignedGap(track,a.d,b.d);
                    if(Math.Abs(before)>24&&Math.Abs(after)>18)continue;
                    bool ap=a.pit>=2,bp=b.pit>=2;
                    float priorLat=Lateral(track,a.prevD,a.prevLane,ap,b.prevD,b.prevLane,bp);
                    float newLat=Lateral(track,a.d,a.lane,ap,b.d,b.lane,bp);
                    float minGap=newLat<Width?Math.Max(StationGap(track,a.d,a.lane),StationGap(track,b.d,b.lane)):Length;
                    bool crossing=before*after<=0&&Math.Abs(before-after)<40;
                    // Cancel simultaneous convergence before attempting a hard longitudinal stop.
                    if(newLat<Width&&(crossing||Math.Abs(after)<minGap)&&priorLat>=Width){
                        float oldA=FollowLane(track,a,a.d,dt),oldB=FollowLane(track,b,b.d,dt);
                        if(Lateral(track,a.d,oldA,ap,b.d,oldB,bp)>=Width-.015f){
                            Set(a,a.d,oldA,dt);Set(b,b.d,oldB,dt);a.laneLock=b.laneLock=0;any=true;
                            newLat=Lateral(track,a.d,a.lane,ap,b.d,b.lane,bp);
                        }
                    }
                    var f=before>=0?a:b;var l=before>=0?b:a;
                    if(newLat<Width&&(crossing||Math.Abs(after)<minGap)&&priorLat<Width){
                        float allowed=Math.Max(0,SignedGap(track,f.prevD,l.d)-minGap),travel=f.d-f.prevD;
                        if(travel>allowed+.001f){float d=f.prevD+allowed;Set(f,d,FollowLane(track,f,d,dt),dt);any=true;}
                    }
                    // The physical oriented envelope catches tight turns, angled cars,
                    // pit entry/exit and side-by-side overlaps that station gaps miss.
                    if(!Intersects(track,a,b,.10f))continue;
                    float fd=f.d,fl=f.lane,fs=f.speed,ld=l.d,ll=l.lane,ls=l.speed;
                    Set(f,fd,FollowLane(track,f,fd,dt),dt);
                    if(!Intersects(track,a,b,.10f)){f.laneLock=0;any=true;continue;}
                    Set(f,fd,fl,dt);
                    Set(l,ld,FollowLane(track,l,ld,dt),dt);
                    if(!Intersects(track,a,b,.10f)){l.laneLock=0;any=true;continue;}
                    Set(l,ld,ll,dt);l.speed=ls;
                    // Find the furthest safe position between previous and proposed pose.
                    Set(f,f.prevD,f.prevLane,dt);
                    if(!Intersects(track,a,b,.10f)){
                        float lo=0,hi=1;for(int k=0;k<10;k++){
                            float m=(lo+hi)*.5f;float d=f.prevD+(fd-f.prevD)*m;
                            float lane=f.prevLane+(fl-f.prevLane)*m;
                            f.speed=fs;Set(f,d,lane,dt);
                            if(Intersects(track,a,b,.10f))hi=m;else lo=m;
                        }
                        f.speed=fs;Set(f,f.prevD+(fd-f.prevD)*lo,f.prevLane+(fl-f.prevLane)*lo,dt);any=true;continue;
                    }
                    // If the other driver's sideways motion is the conflict, hold its lane
                    // and keep longitudinal progress. Both can continue on separate lines.
                    Set(l,ld,FollowLane(track,l,ld,dt),dt);
                    if(!Intersects(track,a,b,.10f)){f.laneLock=l.laneLock=0;any=true;continue;}
                    // Last resort: hold the trailing car; seek a safe lateral exit.
                    Set(f,f.prevD,f.prevLane,dt);
                    Set(l,ld,ll,dt);l.speed=ls;
                    // Do not freeze the front car indefinitely if a previously
                    // occupied corner is geometrically impossible to clear this tick.
                    // Let the leading body pull away while the trailing driver yields.
                    f.laneLock=0;
                    if(!Yield(track,cars,f,l,dt))Yield(track,cars,l,f,dt);
                    any=true;
                }
            }
            changed|=any;if(!any)break;
        }
        foreach(var c in cars)if(Active(c))c.laneVelocity=(c.lane-c.prevLane)/dt;
        return changed;
    }
}
}
