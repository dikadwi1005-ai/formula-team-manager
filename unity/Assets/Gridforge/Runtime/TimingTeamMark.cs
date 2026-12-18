using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
/// <summary>Original geometric team identifiers, not official or game logo assets.</summary>
public sealed class TimingTeamMark : Graphic {
    int kind;
    public void SetIdentity(int team,Color tint){if(kind!=team){kind=team;SetVerticesDirty();}if(color!=tint)color=tint;}
    Vector2 P(float x,float y){
        var r=rectTransform.rect;
        float aspect=1.15f,w=r.width,h=r.height;
        if(h>0.01f&&w/h>aspect)w=h*aspect;
        else if(w>0.01f)h=w/aspect;
        return new Vector2(r.center.x+(x-.5f)*w,r.center.y+(y-.5f)*h);
    }
    void Shape(VertexHelper vh,Color tint,params Vector2[] points){
        int first=vh.currentVertCount;foreach(var p in points){var v=UIVertex.simpleVert;v.position=P(p.x,p.y);v.color=tint;vh.AddVert(v);}
        for(int i=1;i<points.Length-1;i++)vh.AddTriangle(first,first+i,first+i+1);
    }
    static Vector2 V(float x,float y)=>new Vector2(x,y);
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();var tint=color;var light=Color.Lerp(tint,Color.white,.52f);var dark=Color.Lerp(tint,new Color(.10f,.12f,.15f),.46f);
        // Twelve distinguishable compact abstract shapes. Identity is also
        // encoded by team tint and driver code; none use official trademarks.
        switch(kind%6){
        case 0:Shape(vh,tint,V(.04f,.18f),V(.42f,.84f),V(.94f,.84f),V(.57f,.18f));Shape(vh,light,V(.03f,.18f),V(.18f,.18f),V(.56f,.84f),V(.42f,.84f));break;
        case 1:Shape(vh,tint,V(.12f,.83f),V(.88f,.83f),V(.83f,.25f),V(.5f,.04f),V(.17f,.25f));Shape(vh,light,V(.29f,.70f),V(.50f,.43f),V(.71f,.70f));break;
        case 2:Shape(vh,dark,V(.02f,.28f),V(.20f,.72f),V(.51f,.48f),V(.46f,.09f));Shape(vh,tint,V(.98f,.28f),V(.80f,.72f),V(.49f,.48f),V(.54f,.09f));Shape(vh,light,V(.42f,.5f),V(.50f,.8f),V(.58f,.5f),V(.5f,.2f));break;
        case 3:Shape(vh,tint,V(.50f,.06f),V(.08f,.5f),V(.5f,.94f),V(.92f,.5f));Shape(vh,dark,V(.5f,.29f),V(.29f,.5f),V(.5f,.71f),V(.71f,.5f));break;
        case 4:Shape(vh,tint,V(.04f,.27f),V(.20f,.74f),V(.64f,.88f),V(.95f,.61f),V(.60f,.36f));Shape(vh,light,V(.32f,.35f),V(.63f,.48f),V(.81f,.8f),V(.49f,.65f));break;
        default:Shape(vh,tint,V(.07f,.16f),V(.07f,.77f),V(.68f,.88f),V(.95f,.51f),V(.65f,.14f));Shape(vh,dark,V(.29f,.36f),V(.29f,.66f),V(.66f,.63f),V(.76f,.50f),V(.62f,.36f));break;
        }
        // A source-index motif remains stable even when the selected team is remapped.
        if(kind>=6){Shape(vh,light,V(.06f,.04f),V(.94f,.04f),V(.94f,.13f),V(.06f,.13f));}
        int motif=kind+1;for(int bit=0;bit<4;bit++)if((motif&(1<<bit))!=0){float x=.09f+bit*.23f;Shape(vh,light,V(x,.89f),V(x+.13f,.89f),V(x+.13f,.98f),V(x,.98f));}
    }
}
}
