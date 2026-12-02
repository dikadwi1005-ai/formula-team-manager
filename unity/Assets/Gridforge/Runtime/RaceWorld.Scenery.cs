using System;
using System.Collections.Generic;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
public sealed partial class RaceWorld {
    [Serializable] sealed class SceneryData{public int version,generatedTrees;public string key;public float[] buildings,trees,water;}
    sealed class VenueMesh {
        readonly List<Vector3> verts=new List<Vector3>();readonly List<int> tri=new List<int>();readonly List<Vector2> uv=new List<Vector2>();
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            int i=verts.Count;verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);
            tri.Add(i);tri.Add(i+1);tri.Add(i+2);tri.Add(i);tri.Add(i+2);tri.Add(i+3);
        }
        public void Box(Vector3 center,Vector3 size,float yaw=0){
            var rotation=Quaternion.Euler(0,yaw,0);Vector3 P(float x,float y,float z)=>center+rotation*Vector3.Scale(new Vector3(x,y,z),size*.5f);
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,-1,1);var d=P(-1,-1,1);var e=P(-1,1,-1);var f=P(1,1,-1);var g=P(1,1,1);var h=P(-1,1,1);
            Face(e,h,g,f);Face(a,e,f,b);Face(b,f,g,c);Face(c,g,h,d);Face(d,h,e,a);Face(a,b,c,d);
        }
        public void Canopy(Vector3 p,float radius,float height){
            int n=8;for(int i=0;i<n;i++){
                float a=2*Mathf.PI*i/n,b=2*Mathf.PI*(i+1)/n;
                Vector3 v=p+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius),w=p+new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius);
                Vector3 top=p+Vector3.up*height,bot=p-Vector3.up*height*.4f;
                Face(v,top,w,w);Face(w,bot,v,v);
            }
        }
        public void Water(float x,float y,float z,float side){float h=side*.5f;Face(new Vector3(x-h,y,z-h),new Vector3(x-h,y,z+h),new Vector3(x+h,y,z+h),new Vector3(x+h,y,z-h));}
        public void Emit(RaceWorld w,string name,Material material){if(verts.Count>0)w.MakeMesh(name,verts.ToArray(),tri.ToArray(),uv.ToArray(),material);}
    }
    void BuildCornerKerbs(int side,float half){
        const float sample=8;int n=Mathf.CeilToInt(track.length/sample);
        float start=-1;
        for(int i=0;i<=n;i++){
            float d=Mathf.Min(track.length,i*sample);
            bool corner=i<n&&Mathf.Abs(track.routeCurvature(d))>.0065f;
            if(corner&&start<0)start=d;
            if(!corner&&start>=0){float span=d-start;if(span>=8){Strip("Corner kerb base",start,span,side*half,side*(half+.8f),.095f,white,false);Strip("Corner kerb stripe",start,span,side*half,side*(half+.8f),.101f,red,false,true);}start=-1;}
        }
    }
    void BuildGeographicScenery(){
        var asset=Resources.Load<TextAsset>("Gridforge/Scenery/"+track.key);
        if(!asset)return;
        var data=JsonUtility.FromJson<SceneryData>(asset.text);if(data==null||data.version!=1||data.key!=track.key)throw new InvalidOperationException("Invalid venue scenery");
        var walls=new VenueMesh();var roofs=new VenueMesh();var foliage=new VenueMesh();var trunks=new VenueMesh();var water=new VenueMesh();var circuit=new VenueMesh();var glass=new VenueMesh();
        var buildingMaterial=Mat("Geographic building walls",new Color(.68f,.66f,.59f));var roofMaterial=Mat("Roof and concrete",new Color(.35f,.37f,.40f));
        var foliageMaterial=Mat("Leaf canopy",track.style=="forest"?new Color(.17f,.32f,.18f):new Color(.28f,.39f,.24f));var trunkMaterial=Mat("Tree trunk",new Color(.30f,.23f,.16f));
        var glassMaterial=Mat("Garage glazing",new Color(.25f,.37f,.45f));var waterMaterial=Mat("Water surface",new Color(.19f,.35f,.46f));waterMaterial.SetFloat("_Glossiness",.62f);
        var b=data.buildings??Array.Empty<float>();
        for(int i=0;i+7<b.Length;i+=8){
            var p=new Vector3(b[i],b[i+1],b[i+2]);var size=new Vector3(b[i+5],b[i+4],b[i+3]);float yaw=b[i+6];
            walls.Box(p+Vector3.up*size.y*.5f,size,yaw);roofs.Box(p+Vector3.up*(size.y+.12f),new Vector3(size.x+.1f,.24f,size.z+.1f),yaw);
            if(size.y>10f&&size.x>4f)for(float floor=3.1f;floor<size.y-1f;floor+=3.4f){
                // Thin horizontal glazing bands, separate from structural exterior.
                glass.Box(p+Vector3.up*floor,new Vector3(size.x+.025f,.65f,size.z+.025f),yaw);
            }
        }
        var t=data.trees??Array.Empty<float>();
        for(int i=0;i+3<t.Length;i+=4){
            var p=new Vector3(t[i],t[i+1],t[i+2]);float variation=1+Mathf.Abs(Mathf.Sin(i*7.312f))*.55f;
            trunks.Box(p+Vector3.up*1.1f*variation,new Vector3(.26f,2.2f,.26f)*variation);
            foliage.Canopy(p+Vector3.up*3.4f*variation,1.9f*variation,2.9f*variation);
        }
        var a=data.water??Array.Empty<float>();for(int i=0;i+3<a.Length;i+=4)water.Water(a[i],a[i+1],a[i+2],a[i+3]);
        // Original race infrastructure aligned to the existing pit box positions.
        float pitSide=track.pitSide;
        for(int i=0;i<race.roster.teamCount();i++){
            float d=track.pitEntry+track.PitBox(race.roster.tuning,i,race.roster.teamCount()),lane=track.pitOffset(d)+pitSide*7.9f;
            Vector3 pos=V(track.lanePoint(d,lane));float yaw=track.yaw(d);
            circuit.Box(pos+Vector3.up*2.4f,new Vector3(8,4.8f,5.1f),yaw);
            roofs.Box(pos+Vector3.up*5,new Vector3(8.8f,.40f,5.6f),yaw);
            var door=V(track.lanePoint(d,lane-pitSide*4.06f));glass.Box(door+Vector3.up*1.67f,new Vector3(.15f,3.2f,3.65f),yaw);
        }
        // Braking-distance marker posts from the actual safe speed envelope.
        for(float d=60;d<track.length;d+=10)if(track.speed(d)>track.speed(d+65)+14&&track.speed(d-10)<=track.speed(d)+2){
            float side=track.routeCurvature(d+50)>0?-1:1;
            Vector3 p=V(track.lanePoint(d,side*(track.width*.5f+2.4f)));
            circuit.Box(p+Vector3.up*.65f,new Vector3(.13f,1.3f,.13f),track.yaw(d));
            glass.Box(p+Vector3.up*1.4f,new Vector3(.85f,.42f,.13f),track.yaw(d));d+=65;
        }
        walls.Emit(this,"Geographic structure walls",buildingMaterial);roofs.Emit(this,"Geographic roofs",roofMaterial);
        glass.Emit(this,"Building glazing and pit bay doors",glassMaterial);circuit.Emit(this,"Pit buildings and braking marker posts",buildingMaterial);
        trunks.Emit(this,"Venue tree trunks",trunkMaterial);foliage.Emit(this,"Venue tree canopy",foliageMaterial);water.Emit(this,"Geographic water polygons",waterMaterial);
    }
}
}
