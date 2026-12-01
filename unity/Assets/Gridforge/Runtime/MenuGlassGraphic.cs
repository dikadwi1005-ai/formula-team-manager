using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
/// <summary>Each control samples the same live background in scene coordinates, with a frosted surface.</summary>
public sealed class MenuGlassGraphic : Graphic {
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();var r=rectTransform.rect;
        Vector2 UV(Vector2 p){var px=RectTransformUtility.WorldToScreenPoint(null,rectTransform.TransformPoint(p));return new Vector2(px.x/Mathf.Max(1,Screen.width),px.y/Mathf.Max(1,Screen.height));}
        var a=new Vector2(r.xMin,r.yMin);var b=new Vector2(r.xMin,r.yMax);var c=new Vector2(r.xMax,r.yMax);var d=new Vector2(r.xMax,r.yMin);
        Add(vh,a,UV(a),new Vector2(0,0));Add(vh,b,UV(b),new Vector2(0,1));Add(vh,c,UV(c),new Vector2(1,1));Add(vh,d,UV(d),new Vector2(1,0));
        vh.AddTriangle(0,1,2);vh.AddTriangle(2,3,0);
    }
    void Add(VertexHelper vh,Vector2 p,Vector2 uv,Vector2 local){var v=UIVertex.simpleVert;v.position=p;v.color=color;v.uv0=uv;v.uv1=local;v.uv2=rectTransform.rect.size;vh.AddVert(v);}
}
}
