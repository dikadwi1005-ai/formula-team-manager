using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
/// <summary>Original vector marks; independent of platform font glyph availability.</summary>
public sealed class MenuIconGraphic : Graphic {
    public string Kind="arrow";
    Vector2 P(float x,float y){var r=rectTransform.rect;return new Vector2(r.xMin+x*r.width,r.yMax-y*r.height);}
    void Poly(VertexHelper vh,Color c,params Vector2[] points){
        int start=vh.currentVertCount;foreach(var p in points){var v=UIVertex.simpleVert;v.position=P(p.x,p.y);v.color=c;vh.AddVert(v);}
        for(int i=1;i<points.Length-1;i++)vh.AddTriangle(start,start+i,start+i+1);
    }
    Vector2 V(float x,float y)=>new Vector2(x,y);
    void Line(VertexHelper vh,float x,float y,float x2,float y2,float thickness=.055f){
        var a=V(x,y);var b=V(x2,y2);var n=new Vector2(-(b-a).y,(b-a).x).normalized*thickness*.5f;
        Poly(vh,color,a+n,b+n,b-n,a-n);
    }
    void Path(VertexHelper vh,params Vector2[] points){for(int i=1;i<points.Length;i++)Line(vh,points[i-1].x,points[i-1].y,points[i].x,points[i].y);}
    void Circle(VertexHelper vh,float cx,float cy,float r){for(int i=0;i<32;i++){float a=i*Mathf.PI*2/32,b=(i+1)*Mathf.PI*2/32;Line(vh,cx+r*Mathf.Cos(a),cy+r*Mathf.Sin(a),cx+r*Mathf.Cos(b),cy+r*Mathf.Sin(b),.045f);}}
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();switch(Kind){
        case "brand":
            Poly(vh,new Color(.70f,.74f,.81f),V(.30f,.10f),V(.56f,.10f),V(.26f,.90f),V(0,.90f));
            Poly(vh,new Color(.92f,.10f,.16f),V(.67f,.10f),V(.96f,.10f),V(.66f,.90f),V(.37f,.90f));break;
        case "career":
            Poly(vh,new Color(.86f,.89f,.94f),V(.02f,.18f),V(.45f,.30f),V(.50f,.44f),V(.20f,.39f));
            Poly(vh,new Color(.86f,.89f,.94f),V(.98f,.18f),V(.55f,.30f),V(.50f,.44f),V(.80f,.39f));
            Poly(vh,new Color(.86f,.89f,.94f),V(.22f,.45f),V(.48f,.62f),V(.48f,.88f));
            Poly(vh,new Color(.91f,.10f,.15f),V(.78f,.45f),V(.52f,.62f),V(.52f,.88f));break;
        case "folder":Path(vh,V(.10f,.25f),V(.42f,.25f),V(.50f,.34f),V(.90f,.34f),V(.90f,.78f),V(.10f,.78f),V(.10f,.25f));break;
        case "plus":Line(vh,.5f,.08f,.5f,.92f);Line(vh,.08f,.5f,.92f,.5f);break;
        case "arrow":Path(vh,V(.33f,.23f),V(.62f,.50f),V(.33f,.77f));break;
        case "wrench":Path(vh,V(.76f,.12f),V(.58f,.29f),V(.60f,.43f),V(.74f,.49f),V(.91f,.32f),V(.89f,.52f),V(.72f,.63f),V(.56f,.62f),V(.27f,.90f),V(.10f,.72f),V(.40f,.43f),V(.39f,.27f),V(.54f,.12f),V(.76f,.12f));break;
        case "flag":Line(vh,.16f,.86f,.31f,.12f);Path(vh,V(.31f,.12f),V(.92f,.23f),V(.81f,.72f),V(.21f,.60f));for(int j=0;j<3;j++)for(int i=0;i<4;i++)if((i+j)%2==0){float x=.31f+i*.149f-j*.034f,y=.12f+j*.16f+i*.028f;Poly(vh,color,V(x,y),V(x+.149f,y+.028f),V(x+.115f,y+.19f),V(x-.034f,y+.16f));}break;
        case "info":Circle(vh,.5f,.5f,.40f);Line(vh,.5f,.43f,.5f,.74f);Circle(vh,.5f,.30f,.025f);break;
        case "people":Circle(vh,.37f,.32f,.13f);Circle(vh,.70f,.38f,.10f);Path(vh,V(.08f,.79f),V(.14f,.61f),V(.35f,.53f),V(.56f,.61f),V(.62f,.79f));Path(vh,V(.65f,.57f),V(.82f,.65f),V(.91f,.80f));break;
        case "gear":Circle(vh,.5f,.5f,.27f);Circle(vh,.5f,.5f,.10f);for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Line(vh,.5f+.27f*Mathf.Cos(a),.5f+.27f*Mathf.Sin(a),.5f+.41f*Mathf.Cos(a),.5f+.41f*Mathf.Sin(a),.09f);}break;
        }
    }
}
}
