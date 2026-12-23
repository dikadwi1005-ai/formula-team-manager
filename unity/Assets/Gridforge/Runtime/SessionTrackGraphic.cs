using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
/// <summary>Live 2D overview of the actual venue geometry, including real DRS/overtake straight zones and all 24 cars.</summary>
public sealed class SessionTrackGraphic : Graphic {
    WeekendFlow.Session session;RaceSim race;Vector2[] route,pitRoute;bool[] drsMask;Color32[] raceTeamColors; float minX,maxX,minZ,maxZ;
    public void Bind(WeekendFlow.Session s){
        session=s;race=null;CacheTeamColors(s.weekend.roster);BuildRoute(s.weekend.track);
    }
    public void BindRace(RaceSim sim){
        race=sim;session=null;CacheTeamColors(sim.roster);
        BuildRoute(sim.track);
    }
    void CacheTeamColors(SeasonRoster roster){
        raceTeamColors=new Color32[roster.teamCount()];
        for(int i=0;i<raceTeamColors.Length;i++){if(!ColorUtility.TryParseHtmlString("#"+roster.slotTeam(i).color,out var c))c=Color.gray;raceTeamColors[i]=c;}
    }
    void BuildRoute(Track track){
        route=new Vector2[257];drsMask=new bool[257];pitRoute=new Vector2[65];minX=minZ=float.PositiveInfinity;maxX=maxZ=float.NegativeInfinity;
        for(int i=0;i<route.Length;i++){
            float d=track.length*i/(route.Length-1);
            var p=track.point(d);route[i]=new Vector2(p.x,p.z);
            drsMask[i]=track.key!="monaco"&&track.straight(d);
            minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);minZ=Mathf.Min(minZ,p.z);maxZ=Mathf.Max(maxZ,p.z);
        }
        for(int i=0;i<pitRoute.Length;i++){
            float d=track.pitEntry+track.pitSpan*i/(pitRoute.Length-1);var p=track.lanePoint(d,track.pitOffset(d));pitRoute[i]=new Vector2(p.x,p.z);
            minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);minZ=Mathf.Min(minZ,p.z);maxZ=Mathf.Max(maxZ,p.z);
        }
        SetVerticesDirty();
    }
    Vector2 Project(Vector2 p){
        var r=rectTransform.rect;float k=Mathf.Min((r.width-28)/Mathf.Max(1,maxX-minX),(r.height-28)/Mathf.Max(1,maxZ-minZ));
        return r.center+new Vector2(p.x-(minX+maxX)*.5f,p.y-(minZ+maxZ)*.5f)*Mathf.Max(.001f,k);
    }
    void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 color){
        int i=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);vh.AddVert(c,color,Vector2.zero);vh.AddVert(d,color,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
    }
    void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color32 color){Vector2 d=b-a;if(d.x*d.x+d.y*d.y<1e-6f)return;Vector2 v=d.normalized;Vector2 n=new Vector2(-v.y,v.x)*width*.5f;Quad(vh,a+n,b+n,b-n,a-n,color);}
    // Smooth 12-segment anti-aliased style circle for 1:1 F1 Manager 24 car markers (replaces sharp diamonds!)
    void Circle(VertexHelper vh,Vector2 center,float radius,Color32 color,int segs=12){
        int cIdx=vh.currentVertCount;
        vh.AddVert(center,color,Vector2.zero);
        for(int s=0;s<=segs;s++){
            float ang=s*(Mathf.PI*2f/segs);
            vh.AddVert(center+new Vector2(Mathf.Cos(ang),Mathf.Sin(ang))*radius,color,Vector2.zero);
        }
        for(int s=0;s<segs;s++)vh.AddTriangle(cIdx,cIdx+1+s,cIdx+2+s);
    }
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();if((session==null&&race==null)||route==null)return;
        // 1:1 F1M24 floating map: crisp white outer casing + dark charcoal road + vivid green DRS zone
        var outerCol=new Color32(224,230,240,255);
        var roadCol=new Color32(46,52,66,255);
        var drsCol=new Color32(46,232,110,250);
        for(int i=1;i<route.Length;i++)Line(vh,Project(route[i-1]),Project(route[i]),11f,outerCol);
        for(int i=1;i<route.Length;i++)Line(vh,Project(route[i-1]),Project(route[i]),6.5f,roadCol);
        if(drsMask!=null){
            for(int i=1;i<route.Length;i++)if(drsMask[i-1]&&drsMask[i])Line(vh,Project(route[i-1]),Project(route[i]),4.2f,drsCol);
        }
        if(pitRoute!=null)for(int i=1;i<pitRoute.Length;i++)Line(vh,Project(pitRoute[i-1]),Project(pitRoute[i]),2.8f,new Color32(198,206,220,210));
        // Start/Finish perpendicular marker line
        if(route.Length>2){
            Vector2 s0=Project(route[0]),s1=Project(route[1]);
            Vector2 dir=(s1-s0).normalized;
            Vector2 perp=new Vector2(-dir.y,dir.x);
            Line(vh,s0-perp*7.5f,s0+perp*7.5f,3.2f,new Color32(255,255,255,255));
        }
        if(race!=null){
            // Draw AI cars first, then player cars on top so player markers are always crisp and visible
            for(int pass=0;pass<2;pass++){
                for(int i=0;i<race.cars.Length;i++){
                    var c=race.cars[i];if(c.cooldownDone)continue;
                    bool player=race.isPlayer(i);
                    if((pass==0&&player)||(pass==1&&!player))continue;
                    var p=race.track.lanePoint(c.redPresentation?c.redD:c.d,c.redPresentation?c.redLane:c.lane);
                    var pos=Project(new Vector2(p.x,p.z));
                    if(player){
                        Circle(vh,pos,10.5f,new Color32(255,255,255,255),16);
                        Circle(vh,pos,8.2f,raceTeamColors[i/2],16);
                    }else{
                        Circle(vh,pos,5.2f,new Color32(20,24,34,220),12);
                        Circle(vh,pos,4.0f,raceTeamColors[i/2],12);
                    }
                }
            }
            if(race.control.Safety.Visible){
                var s=race.control.Safety;var p=race.track.lanePoint(s.Distance,s.Lane);
                var q=Project(new Vector2(p.x,p.z));
                Circle(vh,q,8.5f,new Color32(255,255,255,255),14);
                Circle(vh,q,6.2f,new Color32(255,180,30,255),14);
            }
            return;
        }
        for(int pass=0;pass<2;pass++){
            foreach(var c in session.cars){
                if(!c.OnTrack)continue;
                if((pass==0&&c.player)||(pass==1&&!c.player))continue;
                var p=session.weekend.track.lanePoint(c.renderDistance,c.renderLane);
                var q=Project(new Vector2(p.x,p.z));
                Color32 col=raceTeamColors[c.id/2];
                if(c.player){
                    Circle(vh,q,10.0f,new Color32(255,255,255,255),16);
                    Circle(vh,q,7.8f,col,16);
                }else{
                    Circle(vh,q,5.0f,new Color32(20,24,34,220),12);
                    Circle(vh,q,3.8f,col,12);
                }
            }
        }
    }
}
}
