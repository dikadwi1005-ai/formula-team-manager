using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed class TitleCircuitGraphic:Graphic {
    float[] route;public void Bind(float[] path){route=path;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();if(route==null||route.Length<15)return;int n=route.Length/3;
        float minX=float.MaxValue,minY=float.MaxValue,maxX=float.MinValue,maxY=float.MinValue;
        for(int i=0;i<n;i++){float x=route[i*3],y=route[i*3+1];minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}
        var r=rectTransform.rect;float scale=Mathf.Min((r.width-5)/Mathf.Max(1,maxX-minX),(r.height-5)/Mathf.Max(1,maxY-minY));
        Vector2 Pt(int i)=>new Vector2((route[i*3]-(minX+maxX)*.5f)*scale+r.center.x,(route[i*3+1]-(minY+maxY)*.5f)*scale+r.center.y);
        int stride=Mathf.Max(1,n/140);
        for(int i=0;i<n;i+=stride){var a=Pt(i);var b=Pt((i+stride>=n)?0:i+stride);var normal=new Vector2(-(b-a).y,(b-a).x).normalized*1.2f;int start=vh.currentVertCount;
            foreach(var p in new[]{a-normal,a+normal,b+normal,b-normal}){var v=UIVertex.simpleVert;v.position=p;v.color=color;vh.AddVert(v);}vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);}
    }
}
}
