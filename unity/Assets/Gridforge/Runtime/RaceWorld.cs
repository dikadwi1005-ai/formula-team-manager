using System;
using System.Collections;
using System.Collections.Generic;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.Rendering;
namespace Gridforge.UnityApp {
public sealed class RaceWorld : MonoBehaviour {
    RaceSim race;Track track;Camera cam;Light sun;Transform root;
    Transform[] cars;Transform[,] wheels;Quaternion[,] wheelBase;Transform[] front,rear;Quaternion[] frontBase,rearBase;
    Material road,grass,white,red,runoff,barrier;readonly List<Mesh> meshes=new List<Mesh>();readonly List<Material> materials=new List<Material>();
    readonly List<Renderer> authoredPavement=new List<Renderer>();MaterialPropertyBlock wetBlock;float lastWet=-1;
    int focus,cameraMode;bool snap=true;
    public int SpawnedCars { get; private set; }
    public bool Ready { get; private set; }
    // Explicitly yield through resource IO and car creation so the loading UI can render.
    // Preloaded assets are used only by the editor smoke gate; runtime uses the same scene construction path.
    public IEnumerator SetupAsync(RaceSim r,Camera camera,Action<string> progress,GameObject circuitPrefab=null,GameObject mediumPrefab=null,GameObject detailPrefab=null){
        progress("Loading circuit assets…");yield return null;
        if(r.track.key=="bahrain"&&!circuitPrefab){
            var req=Resources.LoadAsync<GameObject>("Gridforge/bahrain_dilmun");
            float deadline=Time.realtimeSinceStartup+90f;
            while(!req.isDone){
                if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Bahrain circuit resource load timed out");
                progress("Loading Bahrain model… "+Mathf.RoundToInt(req.progress*100)+"%");yield return null;
            }
            circuitPrefab=req.asset as GameObject;
            if(!circuitPrefab)throw new InvalidOperationException("Authored Bahrain model is missing from APK");
        }
        progress("Loading car models…");yield return null;
        if(!mediumPrefab){
            var req=Resources.LoadAsync<GameObject>("Gridforge/f226_active");float deadline=Time.realtimeSinceStartup+90f;
            while(!req.isDone){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Grid car model load timed out");yield return null;}
            mediumPrefab=req.asset as GameObject;
        }
        if(!detailPrefab){
            var req=Resources.LoadAsync<GameObject>("Gridforge/rb22_active");float deadline=Time.realtimeSinceStartup+90f;
            while(!req.isDone){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Player car model load timed out");yield return null;}
            detailPrefab=req.asset as GameObject;
        }
        if(!mediumPrefab||!detailPrefab)throw new InvalidOperationException("Car model is missing from APK");
        progress("Preparing circuit geometry…");yield return null;
        race=r;track=r.track;cam=camera;focus=r.roster.playerSlot(0);root=new GameObject("Circuit and cars").transform;root.SetParent(transform,false);
        sun=new GameObject("Sun").AddComponent<Light>();sun.transform.SetParent(root,false);sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(42,-38,0);sun.intensity=1.35f;sun.color=new Color(1f,.94f,.84f);sun.shadows=LightShadows.Soft;
        RenderSettings.ambientLight=new Color(.54f,.60f,.67f);RenderSettings.fog=true;RenderSettings.fogColor=new Color(.69f,.76f,.82f);RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=180;RenderSettings.fogEndDistance=900;
        if(track.key=="bahrain"){
            if(!circuitPrefab)throw new InvalidOperationException("Authored Bahrain model is missing");
            var circuit=Instantiate(circuitPrefab,root);circuit.name="Bahrain • authored 3D circuit";wetBlock=new MaterialPropertyBlock();
            foreach(var renderer in circuit.GetComponentsInChildren<Renderer>(true)){
                var mesh=renderer.GetComponent<MeshFilter>();string meshName=mesh&&mesh.sharedMesh?mesh.sharedMesh.name:renderer.name;
                bool pavement=renderer.name.StartsWith("Road_")||renderer.name.StartsWith("Pit_")||meshName.StartsWith("Road_")||meshName.StartsWith("Pit_");
                if(!pavement)foreach(var m in renderer.sharedMaterials)if(m&&(m.name.StartsWith("BahrainRoad_")||m.name.StartsWith("BahrainPit_"))){pavement=true;break;}
                if(pavement){authoredPavement.Add(renderer);renderer.shadowCastingMode=ShadowCastingMode.Off;}
            }
            if(authoredPavement.Count==0)throw new InvalidOperationException("Authored Bahrain pavement not detected");
        }else{
        road=Mat("Asphalt",new Color(.23f,.25f,.27f),"asphalt-color");grass=Mat("Terrain",track.style=="desert"?new Color(.56f,.45f,.30f):new Color(.31f,.44f,.30f),"grass-color");
        white=Mat("White markings",new Color(.86f,.87f,.82f));red=Mat("Kerb red",new Color(.71f,.13f,.13f));barrier=Mat("Barrier",new Color(.48f,.52f,.55f));runoff=Mat("Runoff",new Color(.38f,.39f,.37f));
        BuildTerrain();yield return null;float w=track.width*.5f;Strip("Track asphalt",0,track.length,-w,w,.04f,road,false);yield return null;
        for(int s=-1;s<=1;s+=2){
            Strip("Run-off",0,track.length,s*w,s*(w+3.3f),-.03f,runoff,false);
            Strip("Edge",0,track.length,s*(w-.20f),s*(w-.05f),.065f,white,false);
            Strip("Kerb white",0,track.length,s*w,s*(w+.85f),.095f,white,false);
            Strip("Kerb red",0,track.length,s*w,s*(w+.85f),.101f,red,false,true);
            Strip("Guard rail",0,track.length,s*(w+3.3f),s*(w+3.45f),.55f,barrier,false);yield return null;
        }
        Strip("Pit road",track.pitEntry,track.pitSpan,-3.2f,3.2f,.075f,road,true);
        for(int i=0;i<r.cars.Length;i++){float d=GridGeometry.distance(r.roster.tuning,i),l=GridGeometry.lane(r.roster.tuning,i);Strip("Grid mark",d-2.8f,.26f,l-1.15f,l+1.15f,.09f,white,false);}
        for(int i=0;i<r.roster.teamCount();i++){float d=track.pitEntry+track.PitBox(r.roster.tuning,i,r.roster.teamCount());Strip("Pit box",d-2,.25f,-1.18f,1.18f,.09f,white,true);}
        }
        yield return null;
        InitCars();
        for(int i=0;i<r.cars.Length;i++){
            progress("Preparing starting grid… "+(i+1)+"/"+r.cars.Length);
            SpawnCar(i,r.isPlayer(i)?detailPrefab:mediumPrefab);
            SpawnedCars=i+1;yield return null;
        }
        progress("Preparing broadcast camera…");yield return null;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.62f,.73f,.81f);cam.nearClipPlane=.15f;cam.farClipPlane=1400;cam.fieldOfView=48;UpdateWorld(1);Ready=true;
    }
    Material Mat(string name,Color color,string tex=null){var m=new Material(Resources.Load<Material>("Gridforge/RoadMaterial")){name=name,color=color};if(tex!=null){var t=Resources.Load<Texture2D>("Gridforge/"+tex);if(t)m.mainTexture=t;}m.SetFloat("_Glossiness",.18f);materials.Add(m);return m;}
    static Vector3 V(Point3 p)=>new Vector3(p.x,p.y,p.z);
    void MakeMesh(string name,Vector3[] v,int[] tri,Vector2[] uv,Material mat){
        if(tri.Length==0)return;var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.vertices=v;mesh.triangles=tri;mesh.uv=uv;mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;go.isStatic=true;
    }
    void Strip(string name,float start,float span,float left,float right,float height,Material mat,bool pit,bool alternating=false){
        if(right<left){float t=left;left=right;right=t;}
        int count=Mathf.Max(1,Mathf.CeilToInt(span/(alternating?3f:6f)));var v=new Vector3[(count+1)*2];var uv=new Vector2[v.Length];var tris=new List<int>(count*6);
        for(int i=0;i<=count;i++){float along=i*span/count,d=start+along,offset=pit?track.pitOffset(d):0;v[i*2]=V(track.lanePoint(d,left+offset))+Vector3.up*height;v[i*2+1]=V(track.lanePoint(d,right+offset))+Vector3.up*height;uv[i*2]=new Vector2(0,along*.15f);uv[i*2+1]=new Vector2(1,along*.15f);if(i<count&&(!alternating||i%2==0)){int k=2*i;tris.Add(k);tris.Add(k+2);tris.Add(k+1);tris.Add(k+1);tris.Add(k+2);tris.Add(k+3);}}
        MakeMesh(name,v,tris.ToArray(),uv,mat);
    }
    void BuildTerrain(){
        var t=track.data.terrain;if(t==null||t.nx<2||t.ny<2)throw new InvalidOperationException("Missing terrain");
        byte[] b=Convert.FromBase64String(t.h);var v=new Vector3[t.nx*t.ny];var uv=new Vector2[v.Length];int[] tri=new int[(t.nx-1)*(t.ny-1)*6];int q=0;
        for(int j=0;j<t.ny;j++)for(int i=0;i<t.nx;i++){int idx=j*t.nx+i;int h=(short)(b[idx*2]|b[idx*2+1]<<8);float x=t.x+i*t.step,z=-t.y-j*t.step;v[idx]=new Vector3(x,h*.1f-.45f,z);uv[idx]=new Vector2(x*.06f,z*.06f);if(i<t.nx-1&&j<t.ny-1){int a=idx,c=a+t.nx;tri[q++]=a;tri[q++]=a+1;tri[q++]=c;tri[q++]=a+1;tri[q++]=c+1;tri[q++]=c;}}
        MakeMesh("Geographic elevation terrain",v,tri,uv,grass);
    }
    void InitCars(){
        int n=race.cars.Length;cars=new Transform[n];wheels=new Transform[n,4];wheelBase=new Quaternion[n,4];front=new Transform[n];rear=new Transform[n];frontBase=new Quaternion[n];rearBase=new Quaternion[n];
    }
    void SpawnCar(int i,GameObject prefab){
        var car=Instantiate(prefab,root);car.name=race.driverName(i);cars[i]=car.transform;
        ColorUtility.TryParseHtmlString("#"+race.roster.slotTeam(i/2).color,out var color);var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",color);block.SetColor("_Color",color);
        var renderers=car.GetComponentsInChildren<Renderer>(true);
        if(renderers.Length==0)throw new InvalidOperationException("Car model has no renderers: "+prefab.name);
        foreach(var renderer in renderers){var ms=renderer.sharedMaterials;for(int j=0;j<ms.Length;j++)if(ms[j]&&ms[j].name.IndexOf("paint_primary",StringComparison.OrdinalIgnoreCase)>=0)renderer.SetPropertyBlock(block,j);}
        foreach(var t in car.GetComponentsInChildren<Transform>(true)){
            int k=-1;
            switch(t.name){
                case "wheel_FL":k=0;break;case "wheel_FR":k=1;break;case "wheel_RL":k=2;break;case "wheel_RR":k=3;break;
                case "front_flap":front[i]=t;frontBase[i]=t.localRotation;break;
                case "rear_flap":rear[i]=t;rearBase[i]=t.localRotation;break;
            }
            if(k>=0){wheels[i,k]=t;wheelBase[i,k]=t.localRotation;}
        }
    }
    public void Focus(int car){focus=car;snap=true;}
    public void CycleCamera(){cameraMode=(cameraMode+1)%4;snap=true;}
    static readonly string[] CameraNames={"TRACKSIDE","CHASE","ONBOARD","AERIAL"};public string CameraName=>CameraNames[cameraMode];
    public void UpdateWorld(float alpha){
        if(race==null)return;
        float wet=race.wetness;if(road)road.color=Color.Lerp(new Color(.23f,.25f,.27f),new Color(.12f,.14f,.17f),wet);if(authoredPavement.Count>0&&Mathf.Abs(wet-lastWet)>.012f){lastWet=wet;var tint=Color.Lerp(Color.white,new Color(.58f,.62f,.68f),wet);wetBlock.SetColor("_BaseColor",tint);wetBlock.SetColor("_Color",tint);foreach(var renderer in authoredPavement)renderer.SetPropertyBlock(wetBlock);}sun.intensity=Mathf.Lerp(1.35f,.65f,wet);
        for(int i=0;i<cars.Length;i++){
            var c=race.cars[i];float d=Mathf.Lerp(c.prevD,c.d,alpha),l=Mathf.Lerp(c.prevLane,c.lane,alpha);
            bool smooth=track.racingLine!=null;
            float slope=smooth?Mathf.Lerp(c.prevLaneVelocity,c.laneVelocity,alpha)/Mathf.Max(12,c.speed):0;
            float yaw=track.motionYaw(d,l,slope),spin=smooth?Mathf.LerpAngle(c.prevSpin,c.spin,alpha):c.spin,steer=smooth?Mathf.Lerp(c.prevSteer,c.steer,alpha):c.steer,wing=smooth?Mathf.Lerp(c.prevWing,c.wing,alpha):c.wing;
            // Spin can travel more than one rotation per tick, so interpolate actual travelled distance.
            if(smooth)spin=c.prevSpin+(d-c.prevD)/.34f*57.29578f;
            cars[i].SetPositionAndRotation(V(track.lanePoint(d,l))+Vector3.up*.10f,Quaternion.Euler(0,yaw,0));
            for(int k=0;k<4;k++)if(wheels[i,k])wheels[i,k].localRotation=wheelBase[i,k]*Quaternion.Euler(spin,k<2?steer:0,0);
            if(front[i])front[i].localRotation=frontBase[i]*Quaternion.Euler(-16*wing,0,0);
            if(rear[i])rear[i].localRotation=rearBase[i]*Quaternion.Euler(-31*wing,0,0);
        }
        var a=race.cars[focus];float distance=Mathf.Lerp(a.prevD,a.d,alpha);Vector3 target=cars[focus].position,forward=cars[focus].forward,right=cars[focus].right;
        Vector3 p;switch(cameraMode){case 1:p=target-forward*10+Vector3.up*4;target+=forward*10;break;case 2:p=target+Vector3.up*1.5f-forward*.7f;target+=forward*35;break;case 3:p=target+Vector3.up*42-forward*15;break;default:float anchor=Mathf.Floor(distance/72)*72+35;p=V(track.lanePoint(anchor,track.width*.5f+7))+Vector3.up*5;target+=forward*5;break;}
        cam.transform.position=snap||cameraMode==0?p:Vector3.Lerp(cam.transform.position,p,Mathf.Clamp01(Time.unscaledDeltaTime*12));cam.transform.LookAt(target);snap=false;
    }
    void OnDestroy(){foreach(var m in meshes)Release(m);foreach(var m in materials)Release(m);RenderSettings.fog=false;}
    static void Release(UnityEngine.Object o){if(!o)return;if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}
}
}
