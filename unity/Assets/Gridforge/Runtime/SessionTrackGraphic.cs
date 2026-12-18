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
    void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color32 color){Vector2 v=(b-a).normalized;Vector2 n=new Vector2(-v.y,v.x)*width*.5f;Quad(vh,a+n,b+n,b-n,a-n,color);}
    void Dot(VertexHelper vh,Vector2 p,float size,Color32 color){Vector2 a=new Vector2(size,0),b=new Vector2(0,size);Quad(vh,p+b,p+a,p-b,p-a,color);}
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();if((session==null&&race==null)||route==null)return;
        for(int i=1;i<route.Length;i++)Line(vh,Project(route[i-1]),Project(route[i]),8,new Color32(72,90,118,255));
        for(int i=1;i<route.Length;i++)Line(vh,Project(route[i-1]),Project(route[i]),5,new Color32(36,46,66,255));
        if(drsMask!=null){
            for(int i=1;i<route.Length;i++)if(drsMask[i-1]&&drsMask[i])Line(vh,Project(route[i-1]),Project(route[i]),3.5f,new Color32(42,240,120,235));
        }
        if(pitRoute!=null)for(int i=1;i<pitRoute.Length;i++)Line(vh,Project(pitRoute[i-1]),Project(pitRoute[i]),3,new Color32(248,185,46,225));
        Dot(vh,Project(route[0]),6,new Color32(255,255,255,255));
        Dot(vh,Project(route[0]),3.5f,new Color32(225,6,0,255));
        if(race!=null){
            for(int i=0;i<race.cars.Length;i++){
                var c=race.cars[i];if(c.cooldownDone)continue;
                var p=race.track.lanePoint(c.redPresentation?c.redD:c.d,c.redPresentation?c.redLane:c.lane);var pos=Project(new Vector2(p.x,p.z));
                bool player=race.isPlayer(i);if(player)Dot(vh,pos,8,Color.white);
                Dot(vh,pos,player?5.5f:4,raceTeamColors[i/2]);
            }
            if(race.control.Safety.Visible){
                var s=race.control.Safety;var p=race.track.lanePoint(s.Distance,s.Lane);
                var q=Project(new Vector2(p.x,p.z));Dot(vh,q,8,Color.white);Dot(vh,q,6,new Color32(255,180,30,255));
            }
            return;
        }
        foreach(var c in session.cars){
            if(!c.OnTrack)continue;var p=session.weekend.track.lanePoint(c.renderDistance,c.renderLane);var q=Project(new Vector2(p.x,p.z));
            Color col=raceTeamColors[c.id/2];
            if(c.player)Dot(vh,q,8,Color.white);Dot(vh,q,c.player?6:4,col);
        }
    }
}
}
