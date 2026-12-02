using System;
using System.Collections.Generic;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
public sealed partial class RaceWorld {
    [Serializable] sealed class SceneryData{public int version,generatedTrees;public string key;public float[] buildings,trees,water,stands,services;}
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
            int n=7;float[] r={.48f,1f,.77f,.31f},y={-.43f,-.04f,.45f,.90f};
            for(int layer=0;layer<r.Length-1;layer++)for(int i=0;i<n;i++){
                float a=2*Mathf.PI*i/n,b=2*Mathf.PI*(i+1)/n;
                Vector3 P(int j,float t)=>p+new Vector3(Mathf.Cos(t)*radius*r[j],height*y[j],Mathf.Sin(t)*radius*r[j]);
                Face(P(layer,a),P(layer+1,a),P(layer+1,b),P(layer,b));
            }
            for(int i=0;i<n;i++){float a=2*Mathf.PI*i/n,b=2*Mathf.PI*(i+1)/n;var v=p+new Vector3(Mathf.Cos(a)*radius*r[3],height*y[3],Mathf.Sin(a)*radius*r[3]);var w=p+new Vector3(Mathf.Cos(b)*radius*r[3],height*y[3],Mathf.Sin(b)*radius*r[3]);Face(v,p+Vector3.up*height,w,w);}
        }
        public void Water(float x,float y,float z,float side){float h=side*.5f;Face(new Vector3(x-h,y,z-h),new Vector3(x-h,y,z+h),new Vector3(x+h,y,z+h),new Vector3(x+h,y,z-h));}
        public void Emit(RaceWorld w,string name,Material material,bool shadows=true){
            if(verts.Count==0)return;
            w.MakeMesh(name,verts.ToArray(),tri.ToArray(),uv.ToArray(),material);
            if(!shadows)w.root.GetChild(w.root.childCount-1).GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    sealed class VenueTiles {
        readonly Dictionary<long,VenueMesh> tiles=new Dictionary<long,VenueMesh>();
        VenueMesh At(Vector3 p){
            int x=Mathf.FloorToInt(p.x/420f),z=Mathf.FloorToInt(p.z/420f);long k=((long)x<<32)|(uint)z;
            if(!tiles.TryGetValue(k,out var m)){m=new VenueMesh();tiles.Add(k,m);}return m;
        }
        public void Box(Vector3 p,Vector3 size,float yaw=0)=>At(p).Box(p,size,yaw);
        public void Canopy(Vector3 p,float r,float h)=>At(p).Canopy(p,r,h);
        public void Water(float x,float y,float z,float side)=>At(new Vector3(x,y,z)).Water(x,y,z,side);
        public void Emit(RaceWorld w,string name,Material mat,bool shadows=true){
            foreach(var q in tiles)q.Value.Emit(w,name+" "+q.Key,mat,shadows);
        }
    }
    public int GeographicGrandstands {get;private set;}
    public int GeographicServiceStructures {get;private set;}
    void CameraObstacle(Vector3 center,Vector3 size,float yaw){
        var obj=new GameObject("Camera obstruction proxy");obj.transform.SetParent(root,false);obj.layer=CameraObstacleLayer;
        obj.transform.position=center;obj.transform.rotation=Quaternion.Euler(0,yaw,0);var box=obj.AddComponent<BoxCollider>();box.size=size;
    }
    void BuildRunoffSurfaces(int side,float half){
        var sandy=Mat("Sand runoff",new Color(.67f,.53f,.34f));var gravel=Mat("Gravel runoff",new Color(.49f,.48f,.40f));var turf=Mat("Artificial turf",new Color(.17f,.36f,.32f));var grassMargin=Mat("Grass runoff",new Color(.26f,.39f,.23f));
        float start=0;ContactSurface old=SoundPackRouting.Surface(track,0,side*(half+1.35f),0);
        Material M(ContactSurface a)=>a==ContactSurface.Gravel?gravel:a==ContactSurface.Sand?sandy:a==ContactSurface.ArtificialTurf?turf:grassMargin;
        for(float d=30;d<track.length;d+=30){
            var material=SoundPackRouting.Surface(track,d,side*(half+1.35f),0);
            if(material==old)continue;
            Strip("Physical runoff "+old,start,d-start,side*(half+.12f),side*(half+3.25f),.008f,M(old),false);
            start=d;old=material;
        }
        if(track.length-start>0)Strip("Physical runoff "+old,start,track.length-start,side*(half+.12f),side*(half+3.25f),.008f,M(old),false);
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
        var data=JsonUtility.FromJson<SceneryData>(asset.text);if(data==null||data.version!=2||data.key!=track.key)throw new InvalidOperationException("Invalid venue scenery");
        var walls=new VenueTiles();var roofs=new VenueTiles();var foliage=new VenueTiles();var trunks=new VenueTiles();var water=new VenueTiles();var circuit=new VenueTiles();var glass=new VenueTiles();
        var buildingMaterial=Mat("Geographic building walls",new Color(.68f,.66f,.59f));var roofMaterial=Mat("Roof and concrete",new Color(.35f,.37f,.40f));
        var foliageMaterial=Mat("Leaf canopy",track.style=="forest"?new Color(.17f,.32f,.18f):new Color(.28f,.39f,.24f));var trunkMaterial=Mat("Tree trunk",new Color(.30f,.23f,.16f));
        var glassMaterial=Mat("Garage glazing",new Color(.25f,.37f,.45f));var waterMaterial=Mat("Water surface",new Color(.19f,.35f,.46f));waterMaterial.SetFloat("_Glossiness",.62f);
        int proxies=0;var b=data.buildings??Array.Empty<float>();
        for(int i=0;i+7<b.Length;i+=8){
            var p=new Vector3(b[i],b[i+1],b[i+2]);var size=new Vector3(b[i+5],b[i+4],b[i+3]);float yaw=b[i+6];
            if(size.y>4.5f&&proxies++<120)CameraObstacle(p+Vector3.up*size.y*.5f,size,yaw);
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
        // Original tiered stands, canopy, seating, access stair blocks and marshal units.
        var concrete=new VenueTiles();var seats1=new VenueTiles();var seats2=new VenueTiles();var fencing=new VenueTiles();var signal=new VenueTiles();
        var conc=Mat("Grandstand concrete",new Color(.47f,.49f,.52f));var seating=Mat("Spectator seat rows",new Color(.13f,.28f,.43f));
        var shade=Mat("Alternating spectator rows",new Color(.73f,.26f,.12f));var fenceMat=Mat("Trackside fence steel",new Color(.32f,.38f,.42f));
        var marshal=Mat("Marshal roof panels",new Color(.91f,.57f,.09f));
        var stands=data.stands??Array.Empty<float>();GeographicGrandstands=stands.Length/8;
        for(int i=0;i+7<stands.Length;i+=8){
            Vector3 p=new Vector3(stands[i],stands[i+1],stands[i+2]);float depth=stands[i+3],length=stands[i+4],h=stands[i+5],yaw=stands[i+6],side=stands[i+7];
            Quaternion rot=Quaternion.Euler(0,yaw,0);Vector3 At(float x,float y,float z)=>p+rot*new Vector3(x,y,z);
            int rows=Mathf.Clamp(Mathf.RoundToInt(depth/.92f),6,16);float step=depth/rows,rise=(h-1.1f)/rows;
            concrete.Box(At(0,.42f,0),new Vector3(depth,.84f,length),yaw);
            for(int j=0;j<rows;j++){
                float x=side*(-depth*.5f+step*(j+.5f)),height=.84f+rise*(j+1);
                concrete.Box(At(x,height*.5f,0),new Vector3(step,height,length),yaw);
                var batch=j%4==0?seats2:seats1;
                batch.Box(At(x,height+.17f,0),new Vector3(step*.54f,.34f,length-1.1f),yaw);
            }
            for(int j=0;j<4;j++){
                float z=(j-1.5f)*length/3;concrete.Box(At(side*(depth*.5f-.55f),h*.53f,z),new Vector3(.23f,h*1.06f,.23f),yaw);
            }
            roofs.Box(At(side*depth*.18f,h+.57f,0),new Vector3(depth*.78f,.22f,length+1.3f),yaw);
            CameraObstacle(At(0,h*.45f,0),new Vector3(depth,h*.9f,length),yaw);
        }
        var services=data.services??Array.Empty<float>();GeographicServiceStructures=services.Length/8;
        for(int i=0;i+7<services.Length;i+=8){
            Vector3 p=new Vector3(services[i],services[i+1],services[i+2]);float dx=services[i+3],dz=services[i+4],h=services[i+5],yaw=services[i+6];
            circuit.Box(p+Vector3.up*h*.5f,new Vector3(dx,h,dz),yaw);
            signal.Box(p+Vector3.up*(h+.08f),new Vector3(dx+.5f,.18f,dz+.5f),yaw);
            var forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            glass.Box(p+Vector3.up*(h*.64f)+forward*(dz*.5f+.015f),new Vector3(dx*.78f,.66f,.07f),yaw);
            CameraObstacle(p+Vector3.up*h*.5f,new Vector3(dx,h,dz),yaw);
        }
        // Lightweight posts only; the existing guardrail strips provide the longitudinal rail.
        for(float d=0;d<track.length;d+=15.0f)for(int side=-1;side<=1;side+=2){
            if(side==track.pitSide&&track.wrap(d-track.pitEntry+40)<track.pitSpan+80)continue;
            var p=V(track.lanePoint(d,side*(track.width*.5f+4.15f)));
            fencing.Box(p+Vector3.up*.94f,new Vector3(.105f,1.88f,.105f),track.yaw(d));
        }
        concrete.Emit(this,"Grandstand tier structures",conc);seats1.Emit(this,"Grandstand seat rows",seating,false);seats2.Emit(this,"Grandstand accent rows",shade,false);
        fencing.Emit(this,"Track fence posts",fenceMat,false);signal.Emit(this,"Marshal and service roofs",marshal,false);
        walls.Emit(this,"Geographic structure walls",buildingMaterial);roofs.Emit(this,"Geographic roofs",roofMaterial);
        glass.Emit(this,"Building glazing and pit bay doors",glassMaterial);circuit.Emit(this,"Pit buildings and braking marker posts",buildingMaterial);
        trunks.Emit(this,"Venue tree trunks",trunkMaterial,false);foliage.Emit(this,"Venue tree canopy",foliageMaterial,false);water.Emit(this,"Geographic water polygons",waterMaterial,false);
    }
}
}
