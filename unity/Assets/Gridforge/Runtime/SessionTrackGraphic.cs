using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
/// <summary>Live 2D overview of the actual venue geometry, not a fabricated illustration.</summary>
public sealed class SessionTrackGraphic : Graphic {
    WeekendFlow.Session session; Vector2[] route; float minX,maxX,minZ,maxZ;
    public void Bind(WeekendFlow.Session s){
        session=s;var track=s.weekend.track;route=new Vector2[257];minX=minZ=float.PositiveInfinity;maxX=maxZ=float.NegativeInfinity;
        for(int i=0;i<route.Length;i++){
            var p=track.point(track.length*i/(route.Length-1));route[i]=new Vector2(p.x,p.z);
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
        vh.Clear();if(session==null||route==null)return;
        for(int i=1;i<route.Length;i++)Line(vh,Project(route[i-1]),Project(route[i]),6,new Color32(124,147,161,255));
        Dot(vh,Project(route[0]),5,new Color32(255,255,255,255));
        foreach(var c in session.cars){
            if(!c.OnTrack)continue;var p=session.weekend.track.point(c.distance);var q=Project(new Vector2(p.x,p.z));
            Color col;if(!ColorUtility.TryParseHtmlString("#"+session.weekend.roster.slotTeam(c.id/2).color,out col))col=Color.gray;
            if(c.player)Dot(vh,q,8,Color.white);Dot(vh,q,c.player?6:4,col);
        }
    }
}
}
