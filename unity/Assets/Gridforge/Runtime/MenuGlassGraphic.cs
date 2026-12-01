using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
/// <summary>Each control samples the same live background in scene coordinates, with a frosted surface.</summary>
public sealed class MenuGlassGraphic : Graphic {
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();var r=rectTransform.rect;var a=rectTransform.anchorMin;var b=rectTransform.anchorMax;
        Add(vh,new Vector2(r.xMin,r.yMin),new Vector2(a.x,a.y),new Vector2(0,0));
        Add(vh,new Vector2(r.xMin,r.yMax),new Vector2(a.x,b.y),new Vector2(0,1));
        Add(vh,new Vector2(r.xMax,r.yMax),new Vector2(b.x,b.y),new Vector2(1,1));
        Add(vh,new Vector2(r.xMax,r.yMin),new Vector2(b.x,a.y),new Vector2(1,0));
        vh.AddTriangle(0,1,2);vh.AddTriangle(2,3,0);
    }
    void Add(VertexHelper vh,Vector2 p,Vector2 uv,Vector2 local){var v=UIVertex.simpleVert;v.position=p;v.color=color;v.uv0=uv;v.uv1=local;v.uv2=rectTransform.rect.size;vh.AddVert(v);}
}
}
