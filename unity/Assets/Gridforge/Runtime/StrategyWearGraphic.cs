using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
/// <summary>1:1 F1 Manager 24 Tyre Degradation & Pit Window Strategy Graph rendered directly from real Weekend stint projections.</summary>
public sealed class StrategyWearGraphic : Graphic {
    int totalLaps=12,stops=1;
    int[] compounds={1,2,0,2};
    int[] boxLaps={0,6,12,12};
    float[] endWears={38f,44f,50f,50f};
    int currentLap=-1;

    public void BindWeekend(Weekend w,int seat,int liveLap=-1){
        if(w==null)return;
        var dr=w.drivers[Mathf.Clamp(seat,0,1)];
        totalLaps=Mathf.Max(1,w.laps);
        stops=Mathf.Clamp(dr.stops,0,3);
        compounds=new int[stops+1];
        boxLaps=new int[stops+1];
        endWears=new float[stops+1];
        for(int s=0;s<=stops;s++){
            compounds[s]=dr.compound[s];
            boxLaps[s]=s==0?0:dr.boxLap[s];
            endWears[s]=w.projectedWear(seat,s);
        }
        currentLap=liveLap;
        SetVerticesDirty();
    }

    static Color32 CompoundFill(int comp,byte alpha){
        switch(Mathf.Clamp(comp,0,4)){
            case 0: return new Color32(235,64,68,alpha);   // Soft Red
            case 1: return new Color32(228,192,48,alpha);  // Medium Yellow
            case 2: return new Color32(198,208,220,alpha); // Hard White-Silver
            case 3: return new Color32(62,202,136,alpha);  // Inter Green
            default: return new Color32(68,144,244,alpha); // Wet Blue
        }
    }

    static void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 col){
        int i=vh.currentVertCount;
        vh.AddVert(a,col,Vector2.zero);vh.AddVert(b,col,Vector2.zero);
        vh.AddVert(c,col,Vector2.zero);vh.AddVert(d,col,Vector2.zero);
        vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
    }
    static void Line(VertexHelper vh,Vector2 a,Vector2 b,float thickness,Color32 col){
        Vector2 v=b-a;float len=Mathf.Sqrt(v.x*v.x+v.y*v.y);
        if(len<.001f)return;
        Vector2 n=new Vector2(-v.y/len,v.x/len)*thickness*.5f;
        Quad(vh,a+n,b+n,b-n,a-n,col);
    }

    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();
        var r=rectTransform.rect;
        if(r.width<10||r.height<10)return;

        // 1. Dark graph plot background & subtle grid lines (30%, 60%, 100%)
        float padL=4f,padR=4f,padT=6f,padB=6f;
        float x0=r.xMin+padL,x1=r.xMax-padR,y0=r.yMin+padB,y1=r.yMax-padT;
        float gw=x1-x0,gh=y1-y0;
        Quad(vh,new Vector2(x0,y0),new Vector2(x0,y1),new Vector2(x1,y1),new Vector2(x1,y0),new Color32(18,22,32,235));

        Color32 gridCol=new Color32(58,68,90,90);
        for(int g=1;g<=3;g++){
            float gy=y0+gh*(g*.25f);
            Line(vh,new Vector2(x0,gy),new Vector2(x1,gy),1f,gridCol);
        }
        // Subtle 30% critical wear cliff dashed line
        Line(vh,new Vector2(x0,y0+gh*.30f),new Vector2(x1,y0+gh*.30f),1.2f,new Color32(225,70,60,105));

        // 2. Render each stint's sloped tyre degradation curve (matching F1M24 Image 2 & Image 4!)
        for(int s=0;s<=stops;s++){
            int sLap=s==0?0:boxLaps[s];
            int eLap=s==stops?totalLaps:boxLaps[s+1];
            float f0=Mathf.Clamp01(sLap/(float)totalLaps);
            float f1=Mathf.Clamp01(eLap/(float)totalLaps);
            if(f1<=f0)continue;
            float sx0=x0+gw*f0,sx1=x0+gw*f1;
            float wearEnd=Mathf.Clamp(endWears[s],8f,98f)/100f;
            float topY0=y0+gh*.96f;
            float topY1=y0+gh*wearEnd;

            // Shaded trapezoidal fill under wear curve
            Color32 fill=CompoundFill(compounds[s],82);
            Quad(vh,new Vector2(sx0,y0),new Vector2(sx0,topY0),new Vector2(sx1,topY1),new Vector2(sx1,y0),fill);
            // Crisp top wear curve line
            Line(vh,new Vector2(sx0,topY0),new Vector2(sx1,topY1),2.6f,CompoundFill(compounds[s],245));

            // 3. Cyan Pit Window Highlight Band at every pit stop (exact F1M24 look from Image 4!)
            if(s>0){
                float winW=Mathf.Max(10f,gw*(2.2f/Mathf.Max(6f,totalLaps)));
                float wx0=Mathf.Max(x0,sx0-winW*.5f),wx1=Mathf.Min(x1,sx0+winW*.5f);
                Quad(vh,new Vector2(wx0,y0),new Vector2(wx0,y1),new Vector2(wx1,y1),new Vector2(wx1,y0),new Color32(34,218,238,52));
                Line(vh,new Vector2(sx0,y0),new Vector2(sx0,y1),2.2f,new Color32(38,234,248,235));
            }
        }

        // 4. Optional Live Current Lap marker line (when rendered in-race!)
        if(currentLap>=0&&currentLap<=totalLaps){
            float cx=x0+gw*Mathf.Clamp01(currentLap/(float)totalLaps);
            Line(vh,new Vector2(cx,y0),new Vector2(cx,y1),2.2f,new Color32(255,255,255,235));
        }
    }
}
}
