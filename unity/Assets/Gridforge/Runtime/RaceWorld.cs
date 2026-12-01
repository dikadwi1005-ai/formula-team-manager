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
    struct PavementSlot { public Renderer renderer;public int slot,colorId;public int? roughnessId;public Color sourceColor;public bool inverseRoughness; }
    readonly List<PavementSlot> authoredPavement=new List<PavementSlot>();
    BahrainLook bahrainLook;Material skyMaterial;Skybox skybox;MaterialPropertyBlock wetBlock;float lastWet=-1;
    public bool BahrainVisualActive=>bahrainLook!=null&&skyMaterial;
    public int AuthoredPavementSlots=>authoredPavement.Count;
    int focus,cameraMode;bool snap=true,daylight;
    public int SpawnedCars { get; private set; }
    public int VisibleCars { get { int n=0;if(cars!=null)foreach(var c in cars)if(c&&c.gameObject.activeSelf)n++;return n; } }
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
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.54f,.60f,.67f);RenderSettings.fog=true;RenderSettings.fogColor=new Color(.69f,.76f,.82f);RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=180;RenderSettings.fogEndDistance=900;
        if(track.key=="bahrain"){
            if(!circuitPrefab)throw new InvalidOperationException("Authored Bahrain model is missing");
            var profile=Resources.Load<TextAsset>("Gridforge/bahrain-look");
            var skyAsset=Resources.Load<Material>("Gridforge/BahrainSky");
            if(!profile||!skyAsset)throw new InvalidOperationException("Bahrain visual profile or sky shader missing");
            bahrainLook=JsonUtility.FromJson<BahrainLook>(profile.text);bahrainLook.Validate();
            skyMaterial=new Material(skyAsset);materials.Add(skyMaterial);
            skybox=cam.GetComponent<Skybox>();if(!skybox)skybox=cam.gameObject.AddComponent<Skybox>();
            skybox.material=skyMaterial;skybox.enabled=true;
            sun.transform.rotation=Quaternion.Euler(bahrainLook.sunPitch,bahrainLook.sunYaw,0);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            var circuit=Instantiate(circuitPrefab,root);circuit.name="Bahrain • authored 3D circuit";wetBlock=new MaterialPropertyBlock();
            foreach(var renderer in circuit.GetComponentsInChildren<Renderer>(true)){
                var mesh=renderer.GetComponent<MeshFilter>();string meshName=mesh&&mesh.sharedMesh?mesh.sharedMesh.name:renderer.name;
                bool pavement=renderer.name.StartsWith("Road_")||renderer.name.StartsWith("Pit_")||meshName.StartsWith("Road_")||meshName.StartsWith("Pit_");
                var shared=renderer.sharedMaterials;
                for(int j=0;j<shared.Length;j++){
                    var m=shared[j];if(!m)continue;
                    if(!pavement&&!m.name.StartsWith("BahrainRoad_")&&!m.name.StartsWith("BahrainPit_")&&!m.name.StartsWith("BahrainArch_ServiceAsphalt"))continue;
                    int? colorId=FirstProperty(m,"_BaseColor","_Color","baseColorFactor");
                    int? roughnessId=FirstProperty(m,"_Roughness","roughnessFactor");
                    bool inverse=false;
                    if(!roughnessId.HasValue){roughnessId=FirstProperty(m,"_Smoothness","_Glossiness");inverse=true;}
                    if(!colorId.HasValue)throw new InvalidOperationException("Bahrain pavement material has no base color: "+m.name);
                    authoredPavement.Add(new PavementSlot{renderer=renderer,slot=j,colorId=colorId.Value,sourceColor=m.GetColor(colorId.Value),roughnessId=roughnessId,inverseRoughness=inverse});
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                }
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
        cam.clearFlags=bahrainLook!=null?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.62f,.73f,.81f);cam.nearClipPlane=.15f;cam.farClipPlane=1400;cam.fieldOfView=48;UpdateWorld(1);Ready=true;
    }
    static int? FirstProperty(Material m,params string[] names){foreach(string name in names)if(m.HasProperty(name))return Shader.PropertyToID(name);return null;}
    static Color Rgb(float[] c)=>new Color(c[0],c[1],c[2],1);
    static Color Blend(float[] a,float[] b,float w)=>Color.Lerp(Rgb(a),Rgb(b),w);
    public void SetDaylight(bool day){
        if(daylight==day)return;daylight=day;lastWet=-1;
    }
    public void SetCarVisible(int id,bool visible){if(cars!=null&&id>=0&&id<cars.Length&&cars[id]&&cars[id].gameObject.activeSelf!=visible)cars[id].gameObject.SetActive(visible);}
    public void BindSimulation(RaceSim replacement){
        if(!Ready||replacement.track!=track||replacement.cars.Length!=cars.Length||replacement.roster!=race.roster)throw new InvalidOperationException("Cannot reuse incompatible world");
        race=replacement;focus=replacement.roster.playerSlot(0);snap=true;SetDaylight(false);
        for(int i=0;i<cars.Length;i++)SetCarVisible(i,true);
        UpdateWorld(1);
    }
    void ApplyBahrainWeather(float wet){
        if(lastWet>=0&&Mathf.Abs(wet-lastWet)<bahrainLook.weatherStep&&wet!=0&&wet!=1)return;
        if(wet==lastWet)return;
        lastWet=wet;
        var a=bahrainLook.dry;var b=bahrainLook.wet;
        sun.color=Blend(a.sunColor,b.sunColor,wet);sun.intensity=BahrainLook.Blend(a.sunIntensity,b.sunIntensity,wet);
        RenderSettings.ambientSkyColor=Blend(a.sky,b.sky,wet);
        RenderSettings.ambientEquatorColor=Blend(a.horizon,b.horizon,wet);
        RenderSettings.ambientGroundColor=Blend(a.ground,b.ground,wet);
        RenderSettings.fogColor=Blend(a.horizon,b.horizon,wet);
        RenderSettings.fogStartDistance=BahrainLook.Blend(a.fogStart,b.fogStart,wet);
        RenderSettings.fogEndDistance=BahrainLook.Blend(a.fogEnd,b.fogEnd,wet);
        cam.backgroundColor=RenderSettings.fogColor;
        skyMaterial.SetColor("_Horizon",RenderSettings.fogColor);
        skyMaterial.SetColor("_Zenith",Blend(a.zenith,b.zenith,wet));
        skyMaterial.SetColor("_Ground",RenderSettings.ambientGroundColor);
        if(daylight){
            sun.transform.rotation=Quaternion.Euler(48,-38,0);sun.intensity=Mathf.Lerp(1.45f,.8f,wet);sun.color=new Color(1,.94f,.83f);
            RenderSettings.ambientSkyColor=Color.Lerp(new Color(.55f,.66f,.78f),new Color(.45f,.47f,.52f),wet);
            RenderSettings.ambientEquatorColor=new Color(.55f,.48f,.39f);RenderSettings.ambientGroundColor=new Color(.35f,.28f,.2f);
            RenderSettings.fogColor=Color.Lerp(new Color(.75f,.78f,.82f),new Color(.47f,.51f,.57f),wet);
            RenderSettings.fogStartDistance=350;RenderSettings.fogEndDistance=1400;
            skyMaterial.SetColor("_Horizon",RenderSettings.fogColor);skyMaterial.SetColor("_Zenith",new Color(.30f,.53f,.79f));skyMaterial.SetColor("_Ground",RenderSettings.ambientGroundColor);
        }else sun.transform.rotation=Quaternion.Euler(bahrainLook.sunPitch,bahrainLook.sunYaw,0);
        var tint=Color.Lerp(Color.white,Rgb(bahrainLook.wetPavement),wet);
        float roughness=bahrainLook.Roughness(wet);
        foreach(var slot in authoredPavement){
            wetBlock.Clear();wetBlock.SetColor(slot.colorId,slot.sourceColor*tint);
            if(slot.roughnessId.HasValue)wetBlock.SetFloat(slot.roughnessId.Value,slot.inverseRoughness?1-roughness:roughness);
            slot.renderer.SetPropertyBlock(wetBlock,slot.slot);
        }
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
    public void Focus(int car){if(focus!=car){focus=car;snap=true;}}
    public void CycleCamera(){cameraMode=(cameraMode+1)%4;snap=true;}
    static readonly string[] CameraNames={"TRACKSIDE","CHASE","ONBOARD","AERIAL"};public string CameraName=>CameraNames[cameraMode];
    public void UpdateWorld(float alpha){
        if(race==null)return;
        float wet=race.wetness;if(road)road.color=Color.Lerp(new Color(.23f,.25f,.27f),new Color(.12f,.14f,.17f),wet);if(bahrainLook!=null)ApplyBahrainWeather(wet);else sun.intensity=Mathf.Lerp(1.35f,.65f,wet);
        for(int i=0;i<cars.Length;i++){
            var c=race.cars[i];if(!cars[i].gameObject.activeSelf)continue;float d=Mathf.Lerp(c.prevD,c.d,alpha),l=Mathf.Lerp(c.prevLane,c.lane,alpha);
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
        if(focus<0||focus>=cars.Length){
            var p0=track.lanePoint(track.pitExit-85,track.width*.5f+10);var p1=track.point(track.pitExit+30);
            cam.transform.position=V(p0)+Vector3.up*11;cam.transform.LookAt(V(p1)+Vector3.up*1.2f);cam.fieldOfView=53;snap=true;return;
        }
        var a=race.cars[focus];float distance=Mathf.Lerp(a.prevD,a.d,alpha);Vector3 target=cars[focus].position,forward=cars[focus].forward,right=cars[focus].right;
        Vector3 p;
        if(bahrainLook!=null){
            var c=bahrainLook.camera;
            switch(cameraMode){
                case 1:p=target-forward*c.chaseDistance+Vector3.up*c.chaseHeight;target+=forward*c.chaseLookAhead;cam.fieldOfView=c.chaseFov;break;
                case 2:p=target+Vector3.up*c.onboardHeight-forward*c.onboardBack;target+=forward*c.onboardLookAhead;cam.fieldOfView=c.onboardFov;break;
                case 3:p=target+Vector3.up*c.aerialHeight-forward*c.aerialBack;cam.fieldOfView=c.aerialFov;break;
                default:p=V(track.lanePoint(c.Anchor(distance),-(track.width*.5f+c.tracksideOffset)))+Vector3.up*c.tracksideHeight;target+=forward*c.tracksideLookAhead;cam.fieldOfView=c.tracksideFov;break;
            }
        }else switch(cameraMode){case 1:p=target-forward*10+Vector3.up*4;target+=forward*10;break;case 2:p=target+Vector3.up*1.5f-forward*.7f;target+=forward*35;break;case 3:p=target+Vector3.up*42-forward*15;break;default:float anchor=Mathf.Floor(distance/72)*72+35;p=V(track.lanePoint(anchor,track.width*.5f+7))+Vector3.up*5;target+=forward*5;break;}
        float smoothing=bahrainLook!=null?bahrainLook.camera.smoothing:12;
        cam.transform.position=snap||cameraMode==0?p:Vector3.Lerp(cam.transform.position,p,bahrainLook!=null?1-Mathf.Exp(-Mathf.Max(0,Time.unscaledDeltaTime)*smoothing):Mathf.Clamp01(Time.unscaledDeltaTime*12));cam.transform.LookAt(target);snap=false;
    }
    void OnDestroy(){if(skybox&&skybox.material==skyMaterial){skybox.material=null;skybox.enabled=false;}foreach(var m in meshes)Release(m);foreach(var m in materials)Release(m);RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.fog=false;}
    static void Release(UnityEngine.Object o){if(!o)return;if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}
}
}
