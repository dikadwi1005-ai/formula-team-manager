using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
/// <summary>Original vector marks; independent of platform font glyph availability.</summary>
public sealed class MenuIconGraphic : Graphic {
    public string Kind="arrow";
    Vector2 P(float x,float y){
        var r=rectTransform.rect;
        float aspect=Kind=="brand"?1.57f:1f;
        float w=r.width,h=r.height;
        if(h>0.01f&&w/h>aspect)w=h*aspect;
        else if(w>0.01f)h=w/aspect;
        return new Vector2(r.center.x+(x-.5f)*w,r.center.y+(.5f-y)*h);
    }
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
            Poly(vh,new Color(.76f,.80f,.86f),V(.30f,.10f),V(.56f,.10f),V(.26f,.90f),V(0,.90f));
            Poly(vh,new Color(.882f,.024f,.000f),V(.67f,.10f),V(.96f,.10f),V(.66f,.90f),V(.37f,.90f));break;
        case "career":
            Poly(vh,new Color(.86f,.89f,.94f),V(.02f,.18f),V(.45f,.30f),V(.50f,.44f),V(.20f,.39f));
            Poly(vh,new Color(.86f,.89f,.94f),V(.98f,.18f),V(.55f,.30f),V(.50f,.44f),V(.80f,.39f));
            Poly(vh,new Color(.86f,.89f,.94f),V(.22f,.45f),V(.48f,.62f),V(.48f,.88f));
            Poly(vh,new Color(.882f,.024f,.000f),V(.78f,.45f),V(.52f,.62f),V(.52f,.88f));break;
        case "folder":Path(vh,V(.10f,.25f),V(.42f,.25f),V(.50f,.34f),V(.90f,.34f),V(.90f,.78f),V(.10f,.78f),V(.10f,.25f));break;
        case "plus":Line(vh,.5f,.08f,.5f,.92f);Line(vh,.08f,.5f,.92f,.5f);break;
        case "arrow":Path(vh,V(.33f,.23f),V(.62f,.50f),V(.33f,.77f));break;
        case "wrench":Path(vh,V(.76f,.12f),V(.58f,.29f),V(.60f,.43f),V(.74f,.49f),V(.91f,.32f),V(.89f,.52f),V(.72f,.63f),V(.56f,.62f),V(.27f,.90f),V(.10f,.72f),V(.40f,.43f),V(.39f,.27f),V(.54f,.12f),V(.76f,.12f));break;
        case "flag":Line(vh,.16f,.86f,.31f,.12f);Path(vh,V(.31f,.12f),V(.92f,.23f),V(.81f,.72f),V(.21f,.60f));for(int j=0;j<3;j++)for(int i=0;i<4;i++)if((i+j)%2==0){float x=.31f+i*.149f-j*.034f,y=.12f+j*.16f+i*.028f;Poly(vh,color,V(x,y),V(x+.149f,y+.028f),V(x+.115f,y+.19f),V(x-.034f,y+.16f));}break;
        case "info":Circle(vh,.5f,.5f,.40f);Line(vh,.5f,.43f,.5f,.74f);Circle(vh,.5f,.30f,.025f);break;
        case "people":Circle(vh,.37f,.32f,.13f);Circle(vh,.70f,.38f,.10f);Path(vh,V(.08f,.79f),V(.14f,.61f),V(.35f,.53f),V(.56f,.61f),V(.62f,.79f));Path(vh,V(.65f,.57f),V(.82f,.65f),V(.91f,.80f));break;
        case "user":Circle(vh,.50f,.31f,.16f);Path(vh,V(.18f,.84f),V(.24f,.62f),V(.50f,.54f),V(.76f,.62f),V(.82f,.84f));break;
        case "shield":Path(vh,V(.50f,.10f),V(.84f,.24f),V(.80f,.58f),V(.50f,.88f),V(.20f,.58f),V(.16f,.24f),V(.50f,.10f));Path(vh,V(.35f,.48f),V(.46f,.60f),V(.68f,.36f));break;
        case "bolt":Poly(vh,color,V(.56f,.10f),V(.24f,.54f),V(.48f,.54f),V(.40f,.90f),V(.76f,.44f),V(.52f,.44f));break;
        case "pause":Poly(vh,color,V(.24f,.18f),V(.42f,.18f),V(.42f,.82f),V(.24f,.82f));Poly(vh,color,V(.58f,.18f),V(.76f,.18f),V(.76f,.82f),V(.58f,.82f));break;
        case "gear":Circle(vh,.5f,.5f,.27f);Circle(vh,.5f,.5f,.10f);for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Line(vh,.5f+.27f*Mathf.Cos(a),.5f+.27f*Mathf.Sin(a),.5f+.41f*Mathf.Cos(a),.5f+.41f*Mathf.Sin(a),.09f);}break;
        case "home":Path(vh,V(.12f,.48f),V(.50f,.14f),V(.88f,.48f));Path(vh,V(.24f,.44f),V(.24f,.86f),V(.76f,.86f),V(.76f,.44f));Line(vh,.43f,.86f,.43f,.60f);Line(vh,.43f,.60f,.57f,.60f);Line(vh,.57f,.60f,.57f,.86f);break;
        case "calendar":Path(vh,V(.14f,.24f),V(.86f,.24f),V(.86f,.86f),V(.14f,.86f),V(.14f,.24f));Line(vh,.14f,.42f,.86f,.42f);Line(vh,.32f,.14f,.32f,.30f);Line(vh,.68f,.14f,.68f,.30f);Line(vh,.30f,.58f,.42f,.58f,.09f);Line(vh,.58f,.58f,.70f,.58f,.09f);Line(vh,.30f,.72f,.42f,.72f,.09f);break;
        case "trophy":Path(vh,V(.28f,.16f),V(.72f,.16f),V(.66f,.52f),V(.50f,.62f),V(.34f,.52f),V(.28f,.16f));Path(vh,V(.28f,.24f),V(.14f,.28f),V(.18f,.46f),V(.32f,.46f));Path(vh,V(.72f,.24f),V(.86f,.28f),V(.82f,.46f),V(.68f,.46f));Line(vh,.50f,.62f,.50f,.82f,.07f);Line(vh,.30f,.84f,.70f,.84f,.08f);break;
        case "chart":Line(vh,.14f,.84f,.86f,.84f);Line(vh,.26f,.84f,.26f,.58f,.12f);Line(vh,.50f,.84f,.50f,.38f,.12f);Line(vh,.74f,.84f,.74f,.20f,.12f);break;
        case "play":Poly(vh,color,V(.26f,.16f),V(.84f,.50f),V(.26f,.84f));break;
        case "mail":Path(vh,V(.12f,.24f),V(.88f,.24f),V(.88f,.78f),V(.12f,.78f),V(.12f,.24f));Path(vh,V(.14f,.28f),V(.50f,.56f),V(.86f,.28f));break;
        case "helmet":Path(vh,V(.18f,.68f),V(.20f,.38f),V(.38f,.20f),V(.68f,.22f),V(.84f,.44f),V(.84f,.72f),V(.18f,.72f));Poly(vh,color,V(.48f,.36f),V(.82f,.42f),V(.82f,.56f),V(.48f,.54f));break;
        case "fuel":Path(vh,V(.22f,.18f),V(.62f,.18f),V(.62f,.84f),V(.22f,.84f),V(.22f,.18f));Line(vh,.30f,.34f,.54f,.34f,.07f);Path(vh,V(.62f,.32f),V(.78f,.32f),V(.78f,.66f),V(.70f,.72f));break;
        case "tyre":Circle(vh,.5f,.5f,.38f);Circle(vh,.5f,.5f,.16f);break;
        case "camera":Path(vh,V(.12f,.30f),V(.66f,.30f),V(.66f,.72f),V(.12f,.72f),V(.12f,.30f));Poly(vh,color,V(.68f,.44f),V(.88f,.30f),V(.88f,.72f),V(.68f,.58f));break;
        case "map":Path(vh,V(.18f,.76f),V(.26f,.26f),V(.58f,.22f),V(.82f,.42f),V(.72f,.78f),V(.44f,.66f),V(.18f,.76f));break;
        case "lock":Path(vh,V(.24f,.46f),V(.76f,.46f),V(.76f,.84f),V(.24f,.84f),V(.24f,.46f));Path(vh,V(.34f,.46f),V(.34f,.26f),V(.50f,.18f),V(.66f,.26f),V(.66f,.46f));break;
        case "sliders":Line(vh,.14f,.28f,.86f,.28f,.06f);Line(vh,.14f,.50f,.86f,.50f,.06f);Line(vh,.14f,.72f,.86f,.72f,.06f);Circle(vh,.34f,.28f,.08f);Circle(vh,.66f,.50f,.08f);Circle(vh,.44f,.72f,.08f);break;
        case "engine":Path(vh,V(.16f,.34f),V(.74f,.34f),V(.84f,.46f),V(.84f,.74f),V(.24f,.74f),V(.16f,.62f),V(.16f,.34f));Line(vh,.32f,.22f,.58f,.22f,.07f);Line(vh,.45f,.22f,.45f,.34f,.07f);break;
        case "bars":Line(vh,.24f,.80f,.24f,.44f,.12f);Line(vh,.50f,.80f,.50f,.22f,.12f);Line(vh,.76f,.80f,.76f,.54f,.12f);break;
        case "car":Path(vh,V(.42f,.12f),V(.58f,.12f),V(.64f,.38f),V(.72f,.72f),V(.58f,.86f),V(.42f,.86f),V(.28f,.72f),V(.36f,.38f),V(.42f,.12f));Line(vh,.20f,.26f,.80f,.26f,.08f);Line(vh,.22f,.78f,.78f,.78f,.08f);break;
        case "radio":Poly(vh,color,V(.14f,.38f),V(.36f,.38f),V(.56f,.20f),V(.56f,.80f),V(.36f,.62f),V(.14f,.62f));Line(vh,.68f,.34f,.68f,.66f,.07f);Line(vh,.84f,.22f,.84f,.78f,.07f);break;
        case "sun":Circle(vh,.5f,.5f,.22f);for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Line(vh,.5f+.28f*Mathf.Cos(a),.5f+.28f*Mathf.Sin(a),.5f+.43f*Mathf.Cos(a),.5f+.43f*Mathf.Sin(a),.07f);}break;
        case "drop":Poly(vh,color,V(.50f,.12f),V(.76f,.58f),V(.68f,.82f),V(.50f,.88f),V(.32f,.82f),V(.24f,.58f));break;
        case "road":Poly(vh,color,V(.34f,.16f),V(.66f,.16f),V(.86f,.84f),V(.14f,.84f));break;
        case "grip":Line(vh,.26f,.18f,.26f,.82f,.08f);Line(vh,.50f,.18f,.50f,.82f,.08f);Line(vh,.74f,.18f,.74f,.82f,.08f);break;
        }
    }
}
}
