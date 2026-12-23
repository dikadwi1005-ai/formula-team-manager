using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed class TitleCircuitGraphic : Graphic {
    float[] route;
    Vector2[] trackPts,optimalPts,pitPts,brakingPts;
    bool[] drsMask;
    bool detailedMode;
    float minX,maxX,minZ,maxZ;

    public void Bind(float[] path){
        detailedMode=false;route=path;trackPts=optimalPts=pitPts=brakingPts=null;drsMask=null;
        SetVerticesDirty();
    }

    public void BindTrack(Track track){
        if(track==null){Bind(null);return;}
        detailedMode=true;route=null;
        const int samples=260;
        trackPts=new Vector2[samples+1];
        optimalPts=new Vector2[samples+1];
        drsMask=new bool[samples+1];
        minX=minZ=float.PositiveInfinity;maxX=maxZ=float.NegativeInfinity;

        float[] spd=new float[samples];
        for(int i=0;i<=samples;i++){
            float d=track.length*i/samples;
            var p=track.point(d);
            trackPts[i]=new Vector2(p.x,p.z);
            var opt=track.lanePoint(d,track.preferredLane(d)*2.6f);
            optimalPts[i]=new Vector2(opt.x,opt.z);
            drsMask[i]=track.key!="monaco"&&track.straight(d);
            if(i<samples)spd[i]=track.speed(d);
            minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);
            minZ=Mathf.Min(minZ,p.z);maxZ=Mathf.Max(maxZ,p.z);
        }

        // Detect up to 12 major heavy-braking corner apexes from local speed minima
        var brakes=new System.Collections.Generic.List<Vector2>();
        int lastIdx=-20;
        for(int i=0;i<samples;i++){
            float s=spd[i];
            if(s<50f&&s<=spd[(i+samples-2)%samples]&&s<=spd[(i+2)%samples]&&s<=spd[(i+samples-5)%samples]&&s<=spd[(i+5)%samples]){
                if(i-lastIdx>=12){
                    brakes.Add(trackPts[i]);
                    lastIdx=i;
                }
            }
        }
        brakingPts=brakes.ToArray();

        pitPts=new Vector2[49];
        for(int i=0;i<pitPts.Length;i++){
            float d=track.pitEntry+track.pitSpan*i/(pitPts.Length-1);
            var p=track.lanePoint(d,track.pitOffset(d));
            pitPts[i]=new Vector2(p.x,p.z);
            minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);
            minZ=Mathf.Min(minZ,p.z);maxZ=Mathf.Max(maxZ,p.z);
        }
        SetVerticesDirty();
    }

    static void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 col){
        int start=vh.currentVertCount;
        vh.AddVert(a,col,Vector2.zero);vh.AddVert(b,col,Vector2.zero);
        vh.AddVert(c,col,Vector2.zero);vh.AddVert(d,col,Vector2.zero);
        vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
    }
    static void Seg(VertexHelper vh,Vector2 a,Vector2 b,float width,Color32 col){
        Vector2 v=b-a;float len=Mathf.Sqrt(v.x*v.x+v.y*v.y);
        if(len<.001f)return;
        Vector2 n=new Vector2(-v.y/len,v.x/len)*width*.5f;
        Quad(vh,a+n,b+n,b-n,a-n,col);
    }
    static void Diamond(VertexHelper vh,Vector2 p,float r,Color32 col){
        Quad(vh,p+new Vector2(0,r),p+new Vector2(r,0),p+new Vector2(0,-r),p+new Vector2(-r,0),col);
    }

    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();
        var r=rectTransform.rect;
        if(detailedMode&&trackPts!=null&&trackPts.Length>4){
            float pad=24f;
            float scale=Mathf.Min((r.width-pad*2)/Mathf.Max(1f,maxX-minX),(r.height-pad*2)/Mathf.Max(1f,maxZ-minZ));
            Vector2 Proj(Vector2 p)=>r.center+new Vector2(p.x-(minX+maxX)*.5f,p.y-(minZ+maxZ)*.5f)*Mathf.Max(.001f,scale);

            // 1. Track outer border & dark carbon asphalt ribbon
            Color32 borderCol=new Color32(82,102,134,255);
            Color32 roadCol=new Color32(34,44,64,255);
            for(int i=1;i<trackPts.Length;i++)Seg(vh,Proj(trackPts[i-1]),Proj(trackPts[i]),14f,borderCol);
            for(int i=1;i<trackPts.Length;i++)Seg(vh,Proj(trackPts[i-1]),Proj(trackPts[i]),10f,roadCol);

            // 2. Pit lane ribbon (Amber gold)
            if(pitPts!=null){
                Color32 pitCol=new Color32(248,185,46,235);
                for(int i=1;i<pitPts.Length;i++)Seg(vh,Proj(pitPts[i-1]),Proj(pitPts[i]),4.2f,pitCol);
            }

            // 3. Optimal racing line (Telemetry Cyan-Teal)
            Color32 optCol=new Color32(20,229,190,235);
            for(int i=1;i<optimalPts.Length;i++)Seg(vh,Proj(optimalPts[i-1]),Proj(optimalPts[i]),3.2f,optCol);

            // 4. DRS / Overtake zones (Vivid Neon Green overlay on straight overtake zones)
            Color32 drsGlow=new Color32(42,245,120,120);
            Color32 drsCore=new Color32(42,245,120,255);
            for(int i=1;i<trackPts.Length;i++){
                if(drsMask[i-1]&&drsMask[i]){
                    Vector2 a=Proj(trackPts[i-1]),b=Proj(trackPts[i]);
                    Seg(vh,a,b,11.5f,drsGlow);
                    Seg(vh,a,b,5.0f,drsCore);
                }
            }

            // 5. Sector dividers (S1/S2/S3 markers)
            int s2=trackPts.Length/3,s3=(trackPts.Length*2)/3;
            Diamond(vh,Proj(trackPts[s2]),6.5f,new Color32(56,162,255,255));
            Diamond(vh,Proj(trackPts[s3]),6.5f,new Color32(248,185,46,255));

            // 6. Heavy braking corner apex markers (F1 Crimson)
            if(brakingPts!=null){
                Color32 brakeOuter=new Color32(255,255,255,220);
                Color32 brakeInner=new Color32(235,34,28,255);
                for(int i=0;i<brakingPts.Length;i++){
                    Vector2 bp=Proj(brakingPts[i]);
                    Diamond(vh,bp,6.2f,brakeOuter);
                    Diamond(vh,bp,4.4f,brakeInner);
                }
            }

            // 7. Start / Finish checkered gate marker
            Vector2 sf=Proj(trackPts[0]),sfNext=Proj(trackPts[1]);
            Vector2 dir=(sfNext-sf);float dl=Mathf.Sqrt(dir.x*dir.x+dir.y*dir.y);
            if(dl>.001f){
                Vector2 perp=new Vector2(-dir.y/dl,dir.x/dl)*11f;
                Seg(vh,sf-perp,sf+perp,5.5f,new Color32(255,255,255,255));
                Diamond(vh,sf,5.5f,new Color32(225,6,0,255));
            }
            return;
        }

        if(route==null||route.Length<15)return;
        int n=route.Length/3;
        float rMinX=float.MaxValue,rMinY=float.MaxValue,rMaxX=float.MinValue,rMaxY=float.MinValue;
        for(int i=0;i<n;i++){float x=route[i*3],y=route[i*3+1];rMinX=Mathf.Min(rMinX,x);rMaxX=Mathf.Max(rMaxX,x);rMinY=Mathf.Min(rMinY,y);rMaxY=Mathf.Max(rMaxY,y);}
        float sc=Mathf.Min((r.width-5)/Mathf.Max(1,rMaxX-rMinX),(r.height-5)/Mathf.Max(1,rMaxY-rMinY));
        Vector2 Pt(int i)=>new Vector2((route[i*3]-(rMinX+rMaxX)*.5f)*sc+r.center.x,(route[i*3+1]-(rMinY+rMaxY)*.5f)*sc+r.center.y);
        int stride=Mathf.Max(1,n/140);
        for(int i=0;i<n;i+=stride){
            var a=Pt(i);var b=Pt((i+stride>=n)?0:i+stride);
            Seg(vh,a,b,2.4f,color);
        }
    }
}
}
