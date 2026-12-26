using System;
using System.Collections;
using System.Collections.Generic;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.Rendering;
namespace Gridforge.UnityApp {
public sealed partial class RaceWorld : MonoBehaviour {
    RaceSim race;Track track;Camera cam;Light sun,carFill;Transform root;
    Transform[] cars;VehicleRig[] rigs;Point3[] lastVisualPosition;float[] visualRack;float[] lastVisualDistance;bool[] hasVisualPosition;readonly Vector3[] contacts=new Vector3[4];readonly float[] contactStations=new float[4],contactLanes=new float[4];float[] visualYaw,visualPitch,visualRoll,visualHeave,visualSlope,visualReference;VisualRoadMotion visualRoad;MotionSpring[] pitchMotion,rollMotion,heaveMotion,slopeMotion;MotionSpring[,] suspensionMotion;int lastPoseFrame=-1;Camera rearMirrorCamera;RenderTexture rearMirrorTexture;int mirrorFocus=-1;float nextMirror;float[,] visualSuspension;int shotIndex=int.MinValue;Vector3 shotPosition;float shotAge,visibilityCheck;
    Material road,grass,white,red,runoff,barrier;readonly List<Mesh> meshes=new List<Mesh>();readonly List<Material> materials=new List<Material>();
    struct PavementSlot { public Renderer renderer;public int slot,colorId;public int? roughnessId;public Color sourceColor;public bool inverseRoughness; }
    readonly List<PavementSlot> authoredPavement=new List<PavementSlot>();readonly List<Light> floodlights=new List<Light>();const int CarLayer=28;
    BahrainLook bahrainLook;Material skyMaterial;Skybox skybox;MaterialPropertyBlock wetBlock;float lastWet=-1;
    public bool BahrainVisualActive=>bahrainLook!=null&&skyMaterial;
    public int AuthoredPavementSlots=>authoredPavement.Count;
    readonly CameraCalibrationStore cameraCalibration=new CameraCalibrationStore();
    public string FocusedTeam=>race==null||focus<0||focus>=race.cars.Length?null:race.roster.slotTeam(focus/2).id;
    public string FocusedTeamName=>race==null||focus<0||focus>=race.cars.Length?"":race.roster.slotTeam(focus/2).name;
    public CameraCalibration GetCameraCalibration(string team,int mode)=>cameraCalibration.Get(team,mode);
    public void PreviewCamera(string team,int mode,CameraCalibration c){cameraCalibration.Preview(team,mode,c);if(team==FocusedTeam&&mode==CameraMode)snap=true;}
    public void SaveCameraCalibration(string team,int mode)=>cameraCalibration.Save(team,mode);
    readonly OrbitView orbit=new OrbitView();const int CameraObstacleLayer=29;
    PitServiceVisual pitService;EngineAudio engineAudio;bool launchAudio;int[] previousAudioPit,previousAudioFault;bool[] previousPuncture;float[] previousHazard,previousStopTime;int focus,cameraMode;bool snap=true,daylight;float snapshotDuration=.05f;
    public int SpawnedCars { get; private set; }
    public int VisibleCars { get { int n=0;if(cars!=null)foreach(var c in cars)if(c&&c.gameObject.activeSelf)n++;return n; } }
    public bool Ready { get; private set; }
    public VehicleRig Rig(int index)=>rigs[index];
    // Explicitly yield through resource IO and car creation so the loading UI can render.
    // Preloaded assets are used only by the editor smoke gate; runtime uses the same scene construction path.
    public IEnumerator SetupAsync(RaceSim r,Camera camera,Action<string> progress,GameObject circuitPrefab=null,Dictionary<string,GameObject> chassisPrefabs=null){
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
        // Required chassis, keyed by geometry rather than selected team or grid slot.
        if(chassisPrefabs==null){
            chassisPrefabs=new Dictionary<string,GameObject>();
            foreach(string name in ChassisCatalog.Required){
                var req=Resources.LoadAsync<GameObject>("Gridforge/"+name);
                float deadline=Time.realtimeSinceStartup+90f;
                while(!req.isDone){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Chassis load timed out: "+name);yield return null;}
                chassisPrefabs.Add(name,req.asset as GameObject);
            }
        }
        foreach(string name in ChassisCatalog.Required)if(!chassisPrefabs.TryGetValue(name,out var model)||!model)
            throw new InvalidOperationException("Required independent chassis missing: "+name);
        progress("Preparing circuit geometry…");yield return null;
        race=r;track=r.track;cam=camera;focus=r.roster.playerSlot(0);root=new GameObject("Circuit and cars").transform;root.SetParent(transform,false);
        sun=new GameObject("Sun").AddComponent<Light>();sun.transform.SetParent(root,false);sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(42,-38,0);sun.intensity=1.35f;sun.color=new Color(1f,.94f,.84f);sun.shadows=LightShadows.Soft;sun.shadowBias=.025f;sun.shadowNormalBias=.075f;sun.shadowStrength=.76f;sun.renderMode=LightRenderMode.ForcePixel;
        carFill=new GameObject("Stable car-only circuit bounce").AddComponent<Light>();carFill.transform.SetParent(root,false);carFill.type=LightType.Directional;carFill.transform.rotation=Quaternion.Euler(34,148,0);carFill.color=new Color(.81f,.89f,1);carFill.intensity=.24f;carFill.shadows=LightShadows.None;carFill.cullingMask=1<<CarLayer;carFill.renderMode=LightRenderMode.ForceVertex;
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
                if(meshName.StartsWith("GridPaint_")||meshName.StartsWith("PitBoxPaint_")||meshName.StartsWith("PitExitPaint_")){
                    renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;
                }
                bool pavement=renderer.name.StartsWith("Road_")||renderer.name.StartsWith("Pit_")||meshName.StartsWith("Road_")||meshName.StartsWith("Pit_");
                if(mesh&&mesh.sharedMesh&&CameraObstruction(meshName,renderer)){
                    renderer.gameObject.layer=CameraObstacleLayer;var obstacle=renderer.gameObject.AddComponent<MeshCollider>();obstacle.sharedMesh=mesh.sharedMesh;
                }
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
                    renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;
                }
            }
            if(!track.AuthoredSurface)throw new InvalidOperationException("Authored driving surface atlas missing");
            BuildFloodlights();
            if(authoredPavement.Count==0)throw new InvalidOperationException("Authored Bahrain pavement not detected");
        }else if(track.key=="red-bull-ring"&&Resources.Load<GameObject>("Gridforge/red_bull_ring_2025") is GameObject rbrPrefab){
            var rbrObj=Instantiate(rbrPrefab,root);
            rbrObj.name="Red Bull Ring 2025 • authored 3D circuit";
            rbrObj.transform.localPosition=Vector3.zero;
            rbrObj.transform.localRotation=Quaternion.identity;
            rbrObj.transform.localScale=Vector3.one;
            foreach(var mr in rbrObj.GetComponentsInChildren<Renderer>(true)){
                mr.shadowCastingMode=ShadowCastingMode.Off;
                mr.receiveShadows=true;
            }
            sun.transform.rotation=Quaternion.Euler(44,-32,0);
            sun.intensity=1.42f;
            RenderSettings.ambientLight=new Color(.56f,.62f,.68f);
            RenderSettings.fogStartDistance=950f;
            RenderSettings.fogEndDistance=4200f;
            yield return null;
        }else{
        road=Mat("Asphalt",new Color(.23f,.25f,.27f),"asphalt-color");grass=Mat("Terrain",track.style=="desert"?new Color(.56f,.45f,.30f):new Color(.31f,.44f,.30f),"grass-color");
        white=Mat("White markings",new Color(.86f,.87f,.82f));red=Mat("Kerb red",new Color(.71f,.13f,.13f));barrier=Mat("Barrier",new Color(.48f,.52f,.55f));runoff=Mat("Runoff",new Color(.38f,.39f,.37f));
        BuildTerrain();yield return null;float w=track.width*.5f;Strip("Track asphalt",0,track.length,-w,w,.04f,road,false);yield return null;
        for(int s=-1;s<=1;s+=2){
            BuildRunoffSurfaces(s,w);
            Strip("Edge",0,track.length,s*(w-.20f),s*(w-.05f),.065f,white,false);
            BuildCornerKerbs(s,w);
            if(s==track.pitSide){float start=track.pitExit+45,span=track.wrap(track.pitEntry-45-start);if(span>0)GuardRail(start,span,s);}
            else GuardRail(0,track.length,s);yield return null;
        }
        Strip("Pit road",track.pitEntry,track.pitSpan,-3.2f,3.2f,.075f,road,true);
        Strip("Pit entry boundary",track.pitEntry,Math.Min(90,track.pitSpan*.25f),-3.1f,-2.96f,.093f,white,true);
        float exitMark=Math.Min(125,track.pitSpan*.35f);
        Strip("Pit exit blend line",track.pitEntry+track.pitSpan-exitMark,exitMark,2.96f,3.10f,.093f,white,true);
        for(int i=0;i<r.cars.Length;i++){float d=track.GridDistance(r.roster.tuning,i),l=track.GridLane(r.roster.tuning,i);Strip("Grid mark",d-2.8f,.26f,l-1.15f,l+1.15f,.09f,white,false);}
        for(int i=0;i<r.roster.teamCount();i++){float d=track.pitEntry+track.PitBox(r.roster.tuning,i,r.roster.teamCount());Strip("Pit box",d-2,.25f,-1.18f,1.18f,.09f,white,true);}
        BuildGeographicScenery();
        }
        yield return null;
        InitCars();
        for(int i=0;i<r.cars.Length;i++){
            progress("Preparing starting grid… "+(i+1)+"/"+r.cars.Length);
            SpawnCar(i,chassisPrefabs[ChassisCatalog.ForTeam(r.roster.slotTeam(i/2).id)]);
            SpawnedCars=i+1;yield return null;
        }
        progress("Preparing original pit crew and equipment…");yield return null;pitService=new PitServiceVisual(root);
        progress("Preparing broadcast camera…");yield return null;
        if(Application.isPlaying){engineAudio=gameObject.AddComponent<EngineAudio>();engineAudio.Build();}
        Physics.SyncTransforms();cam.clearFlags=bahrainLook!=null?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.62f,.73f,.81f);cam.nearClipPlane=.65f;cam.farClipPlane=track.key=="red-bull-ring"?4500f:1800f;cam.useOcclusionCulling=false;cam.layerCullDistances=new float[32];cam.fieldOfView=48;UpdateWorld(1);Ready=true;
    }
    static int? FirstProperty(Material m,params string[] names){foreach(string name in names)if(m.HasProperty(name))return Shader.PropertyToID(name);return null;}
    static Color Rgb(float[] c)=>new Color(c[0],c[1],c[2],1);
    static Color Blend(float[] a,float[] b,float w)=>Color.Lerp(Rgb(a),Rgb(b),w);
    public void SetSnapshotDuration(float seconds){snapshotDuration=Mathf.Max(.01f,seconds);}
    public void SetDaylight(bool day){
        if(daylight==day)return;daylight=day;lastWet=-1;foreach(var l in floodlights)l.enabled=!day;foreach(var l in carFloods)if(l)l.enabled=false;
    }
    public void SetCarVisible(int id,bool visible){if(cars!=null&&id>=0&&id<cars.Length&&cars[id]&&cars[id].gameObject.activeSelf!=visible){cars[id].gameObject.SetActive(visible);hasVisualPosition[id]=false;}}
    public void BindSimulation(RaceSim replacement,float snapshotSeconds=.05f){
        if(!Ready||replacement.track!=track||replacement.cars.Length!=cars.Length||replacement.roster!=race.roster)throw new InvalidOperationException("Cannot reuse incompatible world");
        if(engineAudio)engineAudio.Silence();nextAudioUpdate=0;
        ResetCrashDebris();race=replacement;previousAudioPit=null;previousHazard=null;previousAudioFault=null;previousPuncture=null;previousStopTime=null;snapshotDuration=snapshotSeconds;focus=replacement.roster.playerSlot(0);snap=true;shotIndex=int.MinValue;SetDaylight(false);Array.Clear(hasVisualPosition,0,hasVisualPosition.Length);
        for(int i=0;i<cars.Length;i++)SetCarVisible(i,true);
        UpdateWorld(1);
    }
    readonly Light[] carFloods=new Light[2];float nextLightCull;
    ParticleSystem lockSmoke;Texture2D smokeTexture;float[] nextSmoke;
    void EmitLockup(VehicleRig rig,float strength,int id){
        if(nextSmoke==null||nextSmoke.Length!=cars.Length)nextSmoke=new float[cars.Length];
        if(Time.unscaledTime<nextSmoke[id])return;nextSmoke[id]=Time.unscaledTime+.085f;
        if(!lockSmoke){
            var source=Resources.Load<Material>("Gridforge/IncidentSmoke");if(!source)return;
            smokeTexture=new Texture2D(32,32,TextureFormat.RGBA32,false);
            var colors=new Color32[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float f=1-Mathf.Clamp01(new Vector2((x-15.5f)/15.5f,(y-15.5f)/15.5f).magnitude);colors[y*32+x]=new Color32(255,255,255,(byte)(f*f*205));}smokeTexture.SetPixels32(colors);smokeTexture.Apply();
            var mat=new Material(source);mat.mainTexture=smokeTexture;materials.Add(mat);
            lockSmoke=new GameObject("Shared braking smoke pool").AddComponent<ParticleSystem>();lockSmoke.transform.SetParent(root,false);lockSmoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=lockSmoke.main;main.loop=true;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=144;main.startLifetime=.65f;main.startSize=.34f;main.startSpeed=0;main.gravityModifier=-.11f;var em=lockSmoke.emission;em.enabled=false;
            var size=lockSmoke.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1.8f,AnimationCurve.Linear(0,.5f,1,1.1f));
            var col=lockSmoke.colorOverLifetime;col.enabled=true;var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.gray,1)},new[]{new GradientAlphaKey(.4f,0),new GradientAlphaKey(0,1)});col.color=g;
            var r=lockSmoke.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;lockSmoke.Play();
        }
        for(int k=0;k<2;k++){var w=rig.wheels[k];var e=new ParticleSystem.EmitParams();e.position=rig.root.TransformPoint(w.bindPosition-Vector3.up*w.radius*.78f);e.velocity=-rig.root.forward*1.5f+Vector3.up*.5f;e.startSize=.26f+strength*.18f;e.startLifetime=.65f;lockSmoke.Emit(e,1);}
    }
    void TracksideCarLight(){
        bool show=!daylight&&floodlights.Count>0&&cam;
        if(Time.unscaledTime<nextLightCull&&!snap)return;nextLightCull=Time.unscaledTime+.18f;
        int max=1;float first=float.MaxValue,second=float.MaxValue;Light a=null,b=null;
        foreach(var l in floodlights){
            float d=(l.transform.position-cam.transform.position).sqrMagnitude;
            l.enabled=show&&d<(l.enabled?195*195:165*165);if(!show)continue;
            if(d<first){second=first;b=a;first=d;a=l;}else if(d<second){second=d;b=l;}
        }
        for(int i=0;i<carFloods.Length;i++){
            var dst=carFloods[i];if(!dst)continue;var src=i==0?a:b;
            dst.enabled=show&&i<max&&src&&(src.transform.position-cam.transform.position).sqrMagnitude<150*150;
            if(dst.enabled){dst.transform.SetPositionAndRotation(src.transform.position,src.transform.rotation);}
        }
    }
    void BuildFloodlights(){
        var xyz=track.data.floodlights;if(xyz==null||xyz.Length%3!=0)return;
        for(int i=0;i<xyz.Length;i+=3){
            Vector3 p=new Vector3(xyz[i],xyz[i+1],xyz[i+2]);float best=float.MaxValue;Point3 target=track.path[0];
            foreach(var q in track.path){float x=q.x-p.x,z=q.z-p.z;float dist=x*x+z*z;if(dist<best){best=dist;target=q;}}
            if(best>135*135)continue;
            var go=new GameObject("Authored floodlight "+i/3);go.transform.SetParent(root,false);go.transform.position=p;
            go.transform.LookAt(V(target));var l=go.AddComponent<Light>();l.type=LightType.Spot;l.spotAngle=104;l.range=95;l.intensity=2.8f;l.color=new Color(.88f,.94f,1);
            l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForceVertex;l.cullingMask=~(1<<CarLayer);l.enabled=!daylight;floodlights.Add(l);
        }
        for(int i=0;i<carFloods.Length;i++){
            var l=new GameObject("Car-only local venue flood "+i).AddComponent<Light>();l.transform.SetParent(root,false);
            l.type=LightType.Spot;l.range=95;l.spotAngle=104;l.intensity=1.35f;l.color=new Color(.88f,.94f,1);
            l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForcePixel;l.cullingMask=1<<CarLayer;l.enabled=false;carFloods[i]=l;
        }
    }
    void ApplyBahrainWeather(float wet){
        if(lastWet>=0&&Mathf.Abs(wet-lastWet)<bahrainLook.weatherStep&&wet!=0&&wet!=1)return;
        if(wet==lastWet)return;
        lastWet=wet;if(carFill)carFill.intensity=daylight?Mathf.Lerp(.21f,.13f,wet):Mathf.Lerp(.53f,.36f,wet);
        var a=bahrainLook.dry;var b=bahrainLook.wet;
        sun.color=Blend(a.sunColor,b.sunColor,wet);sun.intensity=BahrainLook.Blend(a.sunIntensity,b.sunIntensity,wet);
        RenderSettings.ambientSkyColor=Blend(a.sky,b.sky,wet);
        RenderSettings.ambientEquatorColor=Blend(a.horizon,b.horizon,wet);
        RenderSettings.ambientGroundColor=Blend(a.ground,b.ground,wet);
        RenderSettings.fogColor=Blend(a.horizon,b.horizon,wet);
        RenderSettings.fogStartDistance=BahrainLook.Blend(a.fogStart,b.fogStart,wet);
        RenderSettings.fogEndDistance=BahrainLook.Blend(a.fogEnd,b.fogEnd,wet);
        cam.backgroundColor=RenderSettings.fogColor;
        skyMaterial.SetFloat("_Night",daylight?0:1);skyMaterial.SetFloat("_Wet",wet);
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
    void GuardRail(float start,float span,int side){
        int n=Mathf.Max(1,Mathf.CeilToInt(span/4f));var v=new Vector3[(n+1)*4];var uv=new Vector2[v.Length];var tris=new List<int>(n*18);
        for(int i=0;i<=n;i++){
            float d=start+span*i/n,o=side*(track.width*.5f+3.3f);
            Vector3 near=V(track.lanePoint(d,o)),far=V(track.lanePoint(d,o+side*.15f));int q=i*4;
            v[q]=near+Vector3.up*.10f;v[q+1]=near+Vector3.up*.82f;v[q+2]=far+Vector3.up*.82f;v[q+3]=far+Vector3.up*.10f;
            for(int j=0;j<4;j++)uv[q+j]=new Vector2(i*.38f,j*.33f);
            if(i==n)continue;
            for(int j=0;j<3;j++){int a=q+j,b=a+1,c=a+4,e=b+4;if(side>0){tris.Add(a);tris.Add(b);tris.Add(c);tris.Add(b);tris.Add(e);tris.Add(c);}else{tris.Add(a);tris.Add(c);tris.Add(b);tris.Add(b);tris.Add(c);tris.Add(e);}}
        }
        MakeMesh("Continuous vertical safety rail",v,tris.ToArray(),uv,barrier);
    }
    void BuildTerrain(){
        var t=track.data.terrain;if(t==null||t.nx<2||t.ny<2)throw new InvalidOperationException("Missing terrain");
        bool authoredBahrain=track.AuthoredSurface||track.key=="bahrain";
        float zSign=authoredBahrain?-1f:1f;
        byte[] b=Convert.FromBase64String(t.h);var v=new Vector3[t.nx*t.ny];var uv=new Vector2[v.Length];int[] tri=new int[(t.nx-1)*(t.ny-1)*6];int q=0;
        for(int j=0;j<t.ny;j++)for(int i=0;i<t.nx;i++){int idx=j*t.nx+i;int h=(short)(b[idx*2]|b[idx*2+1]<<8);float x=t.x+i*t.step,z=zSign*(t.y+j*t.step);v[idx]=new Vector3(x,h*.1f-.45f,z);uv[idx]=new Vector2(x*.06f,z*.06f);if(i<t.nx-1&&j<t.ny-1){int a=idx,c=a+t.nx;if(authoredBahrain){tri[q++]=a;tri[q++]=a+1;tri[q++]=c;tri[q++]=a+1;tri[q++]=c+1;tri[q++]=c;}else{tri[q++]=a;tri[q++]=c;tri[q++]=a+1;tri[q++]=a+1;tri[q++]=c;tri[q++]=c+1;}}}
        MakeMesh("Geographic elevation terrain",v,tri,uv,grass);
    }
    void InitCars(){
        int n=race.cars.Length;cars=new Transform[n];rigs=new VehicleRig[n];driveWheels=new Transform[n,4];hasCustomBody=new bool[n];lastVisualPosition=new Point3[n];lastVisualDistance=new float[n];hasVisualPosition=new bool[n];visualYaw=new float[n];visualPitch=new float[n];visualRoll=new float[n];visualHeave=new float[n];visualSlope=new float[n];visualReference=new float[n];visualRoad=new VisualRoadMotion(track);visualRack=new float[n];pitchMotion=new MotionSpring[n];rollMotion=new MotionSpring[n];heaveMotion=new MotionSpring[n];slopeMotion=new MotionSpring[n];suspensionMotion=new MotionSpring[n,4];visualSuspension=new float[n,4];
    }
    Transform[,] driveWheels;
    bool[] hasCustomBody;
    static readonly Dictionary<string,GameObject> customBodyPrefabs=new Dictionary<string,GameObject>();
    static string ResolveCustomBodyKey(string tid){
        if(string.IsNullOrEmpty(tid))return null;
        if(tid=="team-mercedes")return "f1_w17_drive";
        if(tid=="team-cadillac")return "f1_cadillac_drive";
        if(tid=="team-aston-martin")return "f1_amr26_drive";
        if(tid=="team-audi")return "f1_r26_drive";
        if(tid=="team-mclaren")return "f1_mcl40_drive";
        if(tid=="team-red-bull")return "f1_rb22_drive";
        if(tid.StartsWith("f2-"))return "f2_2024";
        if(tid.StartsWith("wec-gt3-")){
            if(tid.Contains("mclarren"))return "wec_720s_gt3";
            if(tid.Contains("ferrari"))return "wec_296_gt3";
            if(tid.Contains("porsche"))return "wec_911_gt3";
            if(tid.Contains("bmw"))return "wec_m4_gt3";
            return "safety_car_amg";
        }
        if(tid.StartsWith("wec-")){
            if(tid.Contains("bmw")||tid.Contains("porscha")||tid.Contains("cadilac")||tid.Contains("alpyne"))return "wec_bmw_lmdh";
            return "wec_sc63_lmdh";
        }
        return null;
    }
    static GameObject LoadCustomBody(string key){
        if(string.IsNullOrEmpty(key))return null;
        if(customBodyPrefabs.TryGetValue(key,out var cached)&&cached)return cached;
        var p=Resources.Load<GameObject>("Gridforge/"+key);
        if(p)customBodyPrefabs[key]=p;
        return p;
    }
    void SpawnCar(int i,GameObject prefab){
        string tid=race.roster.slotTeam(i/2).id;
        var rig=new VehicleRig(prefab,root,race.driverName(i),ChassisCatalog.ForTeam(tid));rigs[i]=rig;cars[i]=rig.root;foreach(var t in rig.root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=CarLayer;
        ColorUtility.TryParseHtmlString("#"+race.roster.slotTeam(i/2).color,out var color);
        rig.Paint(color,tid,race.roster.slotDriver(i).number);
        rig.SetCompound(race.cars[i].tyre);
        foreach(var renderer in rig.root.GetComponentsInChildren<Renderer>(true))renderer.receiveShadows=false;
        string bodyKey=ResolveCustomBodyKey(tid);
        if(!string.IsNullOrEmpty(bodyKey)){
            var bodyPrefab=LoadCustomBody(bodyKey);
            if(bodyPrefab){
                hasCustomBody[i]=true;
                // Hide base F1 open-wheel visuals while retaining VehicleRig suspension/ground probes & audio
                foreach(var r0 in rig.root.GetComponentsInChildren<Renderer>(true))r0.enabled=false;
                var body=Instantiate(bodyPrefab,rig.root);
                body.name="Body_"+bodyKey;
                body.transform.localPosition=new Vector3(0f,rig.groundBind,0f);
                body.transform.localRotation=Quaternion.identity;
                body.transform.localScale=Vector3.one;
                bool isAmg=bodyKey=="safety_car_amg";
                bool preNormalized=!isAmg&&bodyKey!="wec_hypercar";
                bool hasB=false;Bounds b=default;
                foreach(var t in body.GetComponentsInChildren<Transform>(true)){
                    t.gameObject.layer=CarLayer;
                    string tn=t.name??"";
                    if(tn=="drive_wheel_FL")driveWheels[i,0]=t;
                    else if(tn=="drive_wheel_FR")driveWheels[i,1]=t;
                    else if(tn=="drive_wheel_RL")driveWheels[i,2]=t;
                    else if(tn=="drive_wheel_RR")driveWheels[i,3]=t;
                }
                foreach(var r0 in body.GetComponentsInChildren<Renderer>(true)){
                    string rn=(r0.gameObject.name??"").ToLowerInvariant();
                    if(isAmg&&(rn.Contains("beacon")||rn.Contains("lightbar")||rn.Contains("roof_light")||rn.Contains("siren"))){
                        r0.gameObject.SetActive(false);continue;
                    }
                    r0.receiveShadows=false;
                    r0.shadowCastingMode=ShadowCastingMode.On;
                    if(!preNormalized){
                        if(!hasB){b=r0.bounds;hasB=true;}else b.Encapsulate(r0.bounds);
                    }
                }
                if(!preNormalized&&hasB){
                    float maxLen=Math.Max(b.size.x,b.size.z);
                    if(maxLen>.001f&&(maxLen<3.6f||maxLen>5.9f)){
                        body.transform.localScale=Vector3.one*(4.72f/maxLen);
                        hasB=false;
                        foreach(var r0 in body.GetComponentsInChildren<Renderer>(true)){
                            if(!r0.gameObject.activeInHierarchy)continue;
                            if(!hasB){b=r0.bounds;hasB=true;}else b.Encapsulate(r0.bounds);
                        }
                    }
                    var centerLocal=rig.root.InverseTransformPoint(b.center);
                    var minLocal=rig.root.InverseTransformPoint(b.min);
                    body.transform.localPosition=new Vector3(-centerLocal.x,rig.groundBind-minLocal.y,-centerLocal.z);
                }
                // Mount real 3D Bell HP77 F1 Driver inside open-cockpit Drive F1 & F2 cars
                if(bodyKey.StartsWith("f1_")||bodyKey=="f2_2024"){
                    var drvPrefab=LoadCustomBody("driver_f1_bell");
                    if(drvPrefab){
                        var drv=Instantiate(drvPrefab,body.transform);
                        drv.name="CockpitDriver_BellHP77";
                        bool isF2=bodyKey=="f2_2024";
                        drv.transform.localPosition=isF2?new Vector3(0f,.14f,.16f):new Vector3(0f,.10f,.08f);
                        drv.transform.localRotation=Quaternion.identity;
                        drv.transform.localScale=Vector3.one*(isF2?.86f:.88f);
                        foreach(var dt in drv.GetComponentsInChildren<Transform>(true))dt.gameObject.layer=CarLayer;
                        foreach(var dr in drv.GetComponentsInChildren<Renderer>(true)){dr.receiveShadows=false;dr.shadowCastingMode=ShadowCastingMode.On;}
                    }
                }
                // Only tint procedural/AMG models; preserve authentic PBR liveries on Drive models
                if(bodyKey=="wec_hypercar"||isAmg){
                    var mpb=new MaterialPropertyBlock();
                    Color sec=new Color(.08f,.10f,.14f,1f),acc=Color.Lerp(color,Color.white,.30f);
                    foreach(var r0 in body.GetComponentsInChildren<Renderer>(true)){
                        var mats=r0.sharedMaterials;if(mats==null)continue;
                        for(int mIdx=0;mIdx<mats.Length;mIdx++){
                            var m=mats[mIdx];if(!m)continue;
                            string mn=(m.name??"").ToLowerInvariant();
                            Color? tint=null;
                            if(mn.Contains("paint_primary")||mn.Contains("_ext")||mn.Contains("body"))tint=color;
                            else if(mn.Contains("paint_secondary"))tint=sec;
                            else if(mn.Contains("paint_accent"))tint=acc;
                            else if(mn.Contains("wheel_metal"))tint=Color.Lerp(new Color(.82f,.84f,.88f,1f),acc,.22f);
                            if(!tint.HasValue)continue;
                            r0.GetPropertyBlock(mpb,mIdx);
                            mpb.SetColor("_Color",tint.Value);
                            mpb.SetColor("_BaseColor",tint.Value);
                            r0.SetPropertyBlock(mpb,mIdx);
                        }
                    }
                }
            }
        }
    }
    Point3 PosePoint(float d,float lane){var p=track.SurfacePoint(d,lane);if(!track.AuthoredSurface)p.y+=.04f;return p;}
    void PoseCar(int id,float alpha,float dt){
        var c=race.cars[id];var rig=rigs[id];
        float from=c.redPresentation?c.prevRedD:c.prevD,to=c.redPresentation?c.redD:c.d;
        float fromLane=c.redPresentation?c.prevRedLane:c.prevLane,toLane=c.redPresentation?c.redLane:c.lane;
        float fromSpeed=c.redPresentation?c.prevRedSpeed:c.prevSpeed,toSpeed=c.redPresentation?c.redSpeed:c.speed;
        float DistanceAt(float a)=>VehicleMotion.Interpolate(from,to,fromSpeed,toSpeed,snapshotDuration,a);
        float targetWeight=!c.redPresentation&&track.racingLine!=null&&c.followReference&&c.pit<2?VisualRoadMotion.SteeringWeight(track,VehicleMotion.Lerp(c.prevLane,c.lane,alpha)):0;
        visualReference[id]=hasVisualPosition[id]?Mathf.Lerp(visualReference[id],targetWeight,1-Mathf.Exp(-dt*12)):targetWeight;
        float weight=visualReference[id];
        float LaneAt(float a,float station){
            if(c.redPresentation)return VehicleMotion.Lerp(fromLane,toLane,a);
            float direct=VehicleMotion.RenderLane(track,station,c.prevD,c.d,c.prevLane,c.lane,c.prevLaneVelocity,c.laneVelocity,snapshotDuration,a,false);
            if(weight<=0||c.pit>=2)return direct;
            float reference=VehicleMotion.RenderLane(track,station,c.prevD,c.d,c.prevLane,c.lane,c.prevLaneVelocity,c.laneVelocity,snapshotDuration,a,true);
            return Mathf.Lerp(direct,reference,weight);
        }
        float d=DistanceAt(alpha),lane=LaneAt(alpha,d);
        float displaySpeed=VehicleMotion.Lerp(fromSpeed,toSpeed,alpha);
        if(c.pit>=2)weight=0;
        float slopeTarget=c.redPresentation?(toLane-fromLane)/Math.Max(.4f,to-from):visualRoad.LaneSlope(d,c.prevD,c.d,c.prevLaneVelocity,c.laneVelocity,c.prevSpeed,c.speed,alpha,weight);
        bool fresh=!hasVisualPosition[id]||d<lastVisualDistance[id]-.25f;
        float stationTravel=fresh?0:Math.Max(0,d-lastVisualDistance[id]);
        if(fresh)slopeMotion[id].Reset(slopeTarget);
        visualSlope[id]=slopeMotion[id].Step(slopeTarget,dt,24f,1.2f,8f);
        float slope=visualSlope[id],referenceWeight=weight;
        float yaw=visualRoad.AxleHeading(d,lane,slope,displaySpeed,referenceWeight,rig.rearAxleZ);
        float plannedCurvature=visualRoad.AxleCurvature(d,lane,slope,displaySpeed,referenceWeight,rig.rearAxleZ);
        var centre=PosePoint(d,lane);var origin=V(visualRoad.Position(d,lane,displaySpeed,centre));
        var planar=new Point3(origin.x,origin.y,origin.z);
        if(stationTravel>Mathf.Max(80,displaySpeed*dt*2.5f)){fresh=true;stationTravel=0;}
        float priorYaw=visualYaw[id],priorRack=visualRack[id];
        Point3 priorOrigin=lastVisualPosition[id];
        var motion=ArticulatedMotion.Advance(priorYaw,priorRack,yaw,plannedCurvature,priorOrigin,planar,
            stationTravel,displaySpeed,rig.rearAxleZ,rig.wheelbase,rig.halfTrack,fresh);
        visualYaw[id]=motion.yaw;visualRack[id]=motion.curvature;
        float headingDelta=VehicleMotion.SignedAngle(visualYaw[id]-visualRoad.Heading(d,0,0,0,0))*Mathf.Deg2Rad;
        float cos=Mathf.Cos(headingDelta),sin=Mathf.Sin(headingDelta);
        // Distant cars keep their full geometry and animation; only the road
        // inverse/kerb supersampling changes. Focus and camera-near cars get all probes.
        bool detail=id==focus||snap||!cam||(origin-cam.transform.position).sqrMagnitude<120*120||
            (focus>=0&&focus<cars.Length&&cars[focus]&&(origin-cars[focus].position).sqrMagnitude<65*65);
        for(int k=0;k<4;k++){
            var w=rig.wheels[k];float x=w.bindPosition.x,z=w.bindPosition.z;
            float station=d+z*cos-x*sin,offset=lane+x*cos+z*sin;
            var hub=ArticulatedMotion.Hub(planar,visualYaw[id],x,z);
            if(detail)visualRoad.GroundCoordinates(hub.x,hub.z,ref station,ref offset);
            contactStations[k]=station;contactLanes[k]=offset;
            var p=PosePoint(station,offset);
            if(detail)p.y=(PosePoint(station-.65f,offset).y+2*p.y+PosePoint(station+.65f,offset).y)*.25f;
            contacts[k]=V(p);
        }
        var front=(contacts[0]+contacts[1])*.5f;var rear=(contacts[2]+contacts[3])*.5f;
        int right=rig.wheels[0].bindPosition.x>rig.wheels[1].bindPosition.x?0:1;
        float rightHeight=(contacts[right].y+contacts[right+2].y)*.5f,leftHeight=(contacts[1-right].y+contacts[3-right].y)*.5f;
        float pitch=Mathf.Clamp(Mathf.Atan2(front.y-rear.y,rig.wheelbase)*Mathf.Rad2Deg,-10f,10f);
        float bank=Mathf.Clamp(Mathf.Atan2(rightHeight-leftHeight,2*rig.halfTrack)*Mathf.Rad2Deg,-7f,7f);
        // Treat tyre contact as a sprung chassis, not four hard snapping height probes.
        if(fresh){pitchMotion[id].Reset(pitch);rollMotion[id].Reset(bank);}
        visualPitch[id]=pitchMotion[id].Step(pitch,dt,14f,18f,100f);
        visualRoll[id]=rollMotion[id].Step(bank,dt,12f,12f,65f);
        float incidentYaw=c.redPresentation?0:VehicleMotion.Lerp(c.prevIncidentYaw,c.incidentYaw,alpha);
        float lockup=VehicleMotion.Lerp(c.prevLockup,c.lockup,alpha);
        Quaternion attitude=Quaternion.Euler(0,visualYaw[id]+incidentYaw,0)*Quaternion.Euler(-visualPitch[id],0,visualRoll[id]);
        float meanY=0,meanZ=0;for(int k=0;k<4;k++){meanY+=contacts[k].y*.25f;meanZ+=rig.wheels[k].bindPosition.z*.25f;}
        var centerAtAxles=attitude*new Vector3(0,rig.groundBind,meanZ);
        float heave=meanY-centerAtAxles.y+.026f;
        // Filter small suspension displacement, not actual climb of the whole circuit.
        float baseline=(PosePoint(d-1,lane).y+2*centre.y+PosePoint(d+1,lane).y)*.25f;
        if(fresh)heaveMotion[id].Reset(heave-baseline);
        visualHeave[id]=baseline+heaveMotion[id].Step(heave-baseline,dt,16f,.42f,3.5f);
        origin.y=visualHeave[id];

        // Never flip the assembled chassis to an unreliable cross-product normal.
        rig.root.SetPositionAndRotation(origin,attitude);
        lastVisualPosition[id]=new Point3(origin.x,origin.y,origin.z);lastVisualDistance[id]=d;hasVisualPosition[id]=true;
        if(!hasCustomBody[id]){rig.SetCompound(c.tyre);rig.SetPrintExposure(displaySpeed);}
        float centerSteer=motion.Steer(rig.wheelbase,rig.halfTrack,0);
        for(int k=0;k<4;k++){
            var w=rig.wheels[k];float side=Mathf.Sign(w.bindPosition.x);
            float steer=k<2?motion.Steer(rig.wheelbase,rig.halfTrack,side):0;
            float previousSteer=k<2?VehicleMotion.Ackermann(priorRack,rig.wheelbase,rig.halfTrack,side):0;
            float traveled=fresh?0:ArticulatedMotion.WheelTravel(priorOrigin,planar,priorYaw,motion.yaw,previousSteer,steer,w.bindPosition.x,w.bindPosition.z,stationTravel);
            w.angle=VehicleMotion.SpinByTravel(w.angle,traveled*(k<2?1-lockup:1),w.radius);
            var hub=rig.root.TransformPoint(w.bindPosition);float suspension=contacts[k].y+w.radius-hub.y+.026f;
            // Only real, individually resolved kerb contacts can move an upright.
            float kerbWeight=detail&&c.pit<2?Track.Smooth01((Mathf.Abs(contactLanes[k])-track.width*.5f+.25f)/.40f)*track.KerbAllowance(contactStations[k],contactLanes[k]):0;
            float travel=VehicleMotion.UprightTravel(suspension,true)*kerbWeight;
            if(fresh)suspensionMotion[id,k].Reset(travel);
            visualSuspension[id,k]=suspensionMotion[id,k].Step(travel,dt,11f,.065f,.6f);
            rig.SetWheelPose(k,steer,w.angle,visualSuspension[id,k]);
            if(driveWheels!=null&&driveWheels[id,k])
                driveWheels[id,k].localRotation=Quaternion.AngleAxis(steer,Vector3.up)*Quaternion.AngleAxis(w.angle,Vector3.right);
        }
        float wing=VehicleMotion.Lerp(c.prevWing,c.wing,alpha);
        float safeWing=CarVisualRules.AeroDemand(track,d,displaySpeed,race.wetness,c.pit>=2,race.control.restricted(race,c));
        // Timed sessions have wider scoring intervals; evaluate the continuous
        // spatial envelope at the rendered station, not binary snap endpoints.
        if(race.aeroSession>=0)wing=safeWing;
        else wing=Mathf.Min(wing,safeWing);
        rig.SetAeroPackage(track.key,race.aeroSession);rig.SetAero(wing);rig.SetDamage(c.frontWingDamage,c.rearWingDamage,c.damageSide,c.wingReplaced,c.bodyDamage);UpdateCrashDebris(c);
        // Cockpit hands/driver and both front uprights now take the SAME rack angle.
        if(lockup>.3f&&detail&&displaySpeed>6)EmitLockup(rig,Mathf.Clamp01(lockup),id);
        rig.SetDriverLook(centerSteer,Mathf.Clamp((c.prevSpeed-c.speed)*.2f,-1,1));
        bool activeRace=race.time>0;float clock=activeRace?Mathf.Max(0,race.time-snapshotDuration+alpha*snapshotDuration):race.presentationTime;
        var signal=CarVisualRules.Lights(c.tyre,displaySpeed,c.prevSpeed,snapshotDuration,clock,c.pit<2,activeRace&&race.time>3,activeRace&&race.time>1&&race.time<4&&displaySpeed<3,c.hazardUntil>race.time,race.control.restricted(race,c),activeRace&&c.energyMode==0&&c.speed>27);
        rig.lights.Set(signal.rear,signal.amber);
    }
    public void Focus(int car){if(cars==null||car<0||car>=cars.Length)return;if(focus!=car){focus=car;snap=true;shotIndex=int.MinValue;nextAudioUpdate=0;}}
    public void CycleCamera()=>SelectCamera((cameraMode+1)%CameraNames.Length);
    public void ResetOrbit(){cameraMode=5;orbit.Reset(cars!=null&&focus>=0&&focus<cars.Length?cars[focus].eulerAngles.y:0);snap=true;}
    public void AdjustOrbit(float yaw,float pitch,float zoom){if(cameraMode!=5){cameraMode=5;orbit.Reset(cars!=null&&focus>=0&&focus<cars.Length?cars[focus].eulerAngles.y:0);snap=true;}orbit.Rotate(yaw,pitch);orbit.Zoom(zoom);}
    static readonly string[] CameraNames={"TRACKSIDE","CHASE","ONBOARD","AERIAL","REAR WING","FREE ORBIT","REAR-FACING ONBOARD","FRONT TRACKING","LEFT NOSE","RIGHT NOSE","HELMET CAM"};public string CameraName=>CameraNames[cameraMode];public int CameraMode=>cameraMode;public int FocusCar=>focus;
    public void SelectCamera(int mode){mode=Mathf.Clamp(mode,0,CameraNames.Length-1);if(mode!=cameraMode){cameraMode=mode;snap=true;shotIndex=int.MinValue;if(mode==5)orbit.Reset(cars!=null&&focus>=0&&focus<cars.Length?cars[focus].eulerAngles.y:0);}}
    bool presentationQueued;float queuedAlpha,queuedScale;
    public void FreezePresentation(){presentationQueued=false;if(engineAudio)engineAudio.Silence();}
    public void QueuePresentation(float alpha,float timeScale){queuedAlpha=alpha;queuedScale=timeScale;presentationQueued=true;}
    public void CancelQueuedPresentation()=>presentationQueued=false;
    void LateUpdate(){if(presentationQueued){presentationQueued=false;UpdateWorld(queuedAlpha,queuedScale);if(bahrainLook!=null)TracksideCarLight();}}
    public void UpdateWorld(float alpha,float timeScale=1){
        if(race==null)return;
        float dtMotion=Mathf.Clamp(Time.unscaledDeltaTime,0,.12f)*Mathf.Clamp(timeScale,0,16);
        if(Application.isPlaying){if(lastPoseFrame==Time.frameCount)dtMotion=0;lastPoseFrame=Time.frameCount;}
        float wet=race.wetness;if(road)road.color=Color.Lerp(new Color(.23f,.25f,.27f),new Color(.12f,.14f,.17f),wet);if(bahrainLook!=null)ApplyBahrainWeather(wet);else sun.intensity=Mathf.Lerp(1.35f,.65f,wet);
        PoseSafetyVehicle(alpha);
        for(int i=0;i<cars.Length;i++){if(race.cars[i].cooldownDone&&cars[i].gameObject.activeSelf)SetCarVisible(i,false);if(cars[i].gameObject.activeSelf)PoseCar(i,alpha,dtMotion);}
        if(pitService!=null)pitService.Update(race,focus,rigs,alpha);
        if(focus<0||focus>=cars.Length||!cars[focus].gameObject.activeSelf){
            var p0=track.lanePoint(track.pitExit-85,track.width*.5f+10);var p1=track.point(track.pitExit+30);
            cam.transform.position=V(p0)+Vector3.up*11;cam.transform.LookAt(V(p1)+Vector3.up*1.2f);cam.fieldOfView=53;snap=true;if(engineAudio)engineAudio.Silence();return;
        }
        cam.nearClipPlane=BroadcastHudLayout.IsOnboard(cameraMode)?.12f:.85f;cam.farClipPlane=1800;
        Vector3 target=cars[focus].position,forward=cars[focus].forward,right=cars[focus].right;
        Vector3 p;float dt=Mathf.Max(.001f,Time.unscaledDeltaTime);shotAge+=dt;
        bool cut=snap;
        bool onboard=BroadcastHudLayout.IsOnboard(cameraMode);
        CameraCalibration calibration=onboard?cameraCalibration.Get(FocusedTeam,cameraMode):CameraCalibration.Default;
        var profile=TeamCameraProfile.For(race.roster.slotTeam(focus/2).id);
        if(cameraMode==0&&pitService!=null&&pitService.Active){
            p=target+right*(-track.pitSide)*7.6f+forward*2.1f+Vector3.up*3.1f;
            target+=Vector3.up*.64f;p=SafeCameraPosition(p,target);cam.fieldOfView=49;cut=true;
        }else if(onboard){
            // Exact local mounting points; stabilise only optical attitude, not position.
            var car=cars[focus];float baseHeight=bahrainLook!=null?Mathf.Max(bahrainLook.camera.onboardHeight,1.42f):1.5f;
            float baseBack=bahrainLook!=null?bahrainLook.camera.onboardBack:.7f;
            float baseFov=bahrainLook!=null?bahrainLook.camera.onboardFov:62;
            bool reverse=cameraMode==6,nose=cameraMode==8||cameraMode==9;
            float side=nose?(cameraMode==8?-profile.noseWidth:profile.noseWidth):profile.side;
            p=cameraMode==10?rigs[focus].DriverHelmet.TransformPoint(new Vector3(0,.025f,.215f)):car.TransformPoint(reverse?new Vector3(profile.side,profile.rearHeight,-profile.rearBack):
                nose?new Vector3(side,profile.noseHeight,profile.noseForward):new Vector3(side,baseHeight+profile.height,-baseBack-profile.back));
            p+=car.TransformVector(new Vector3(calibration.side,calibration.height,calibration.forward));
            // Optional measured suspension deflection, not a fabricated vibrating camera.
            float ride=(visualSuspension[focus,0]+visualSuspension[focus,1]-visualSuspension[focus,2]-visualSuspension[focus,3])*.25f;
            p+=car.up*Mathf.Clamp(ride*calibration.shake,-.035f,.035f);
            var flat=Vector3.ProjectOnPlane(forward,Vector3.up);
            if(flat.sqrMagnitude<.01f)flat=forward;
            var optical=Vector3.Slerp(forward,flat.normalized,profile.horizon*calibration.stabilization*calibration.pitchDamp);
            if(reverse)optical=-optical;
            target=p+optical*32+Vector3.up*(cameraMode==10?-.80f:reverse?.20f:nose?-1.15f:-2.50f);
            cam.fieldOfView=calibration.Lens(profile.Lens(cameraMode==10?74:reverse?75:nose?68:baseFov));
        }else if(bahrainLook!=null){
            var c=bahrainLook.camera;
            switch(cameraMode){
                
                case 7:p=target+forward*8.4f+Vector3.up*1.85f;target+=Vector3.up*.72f;cam.fieldOfView=52;break;
                case 5:p=target+V(orbit.Offset());target+=Vector3.up*.69f;cam.fieldOfView=49;break;
                case 1:p=target-forward*c.chaseDistance+Vector3.up*c.chaseHeight;target+=forward*c.chaseLookAhead+Vector3.up*.65f;cam.fieldOfView=c.chaseFov;break;
                // Low car-relative view, framed on the rear wing and both rear tyres.
                case 4:p=target-forward*7.8f+Vector3.up*1.72f;target+=forward*.2f+Vector3.up*.75f;cam.fieldOfView=49;break;
                
                case 3:p=target+Vector3.up*c.aerialHeight+new Vector3(0,0,-c.aerialBack);cam.fieldOfView=c.aerialFov;break;
                default:
                    float d=track.wrap(lastVisualDistance[focus]);int segment=(int)Mathf.Floor(d/220f);
                    visibilityCheck-=dt;
                    bool blocked=visibilityCheck<=0&&!ClearShot(shotPosition,target+Vector3.up*.85f);
                    if(visibilityCheck<=0)visibilityCheck=.12f;
                    if(shotIndex==int.MinValue||blocked||(segment!=shotIndex&&shotAge>=2.35f)||Vector3.Distance(shotPosition,target)>210){
                        shotIndex=segment;shotAge=0;
                        shotPosition=ChooseBroadcastShot(d,target);cut=true;
                    }
                    p=shotPosition;target+=Vector3.up*.65f+forward*.8f;
                    float telephoto=Mathf.Clamp(2*Mathf.Atan(12f/Mathf.Max(12,Vector3.Distance(p,target)))*Mathf.Rad2Deg,18,54);
                    cam.fieldOfView=cut?telephoto:Mathf.Lerp(cam.fieldOfView,telephoto,1-Mathf.Exp(-dt*7));break;
            }
        }else switch(cameraMode){case 7:p=target+forward*8.4f+Vector3.up*1.85f;target+=Vector3.up*.72f;cam.fieldOfView=52;break;case 5:p=target+V(orbit.Offset());target+=Vector3.up*.69f;cam.fieldOfView=49;break;case 1:p=target-forward*10+Vector3.up*3.4f;target+=forward*2+Vector3.up*.65f;cam.fieldOfView=49;break;case 4:p=target-forward*7.8f+Vector3.up*1.72f;target+=forward*.2f+Vector3.up*.75f;cam.fieldOfView=49;break;case 3:p=target+Vector3.up*42-forward*15;cam.fieldOfView=52;break;default:
                float station=track.wrap(lastVisualDistance[focus]);int segment=(int)Mathf.Floor(station/220f);
                visibilityCheck-=dt;bool blocked=visibilityCheck<=0&&!ClearShot(shotPosition,target+Vector3.up*.85f);
                if(visibilityCheck<=0)visibilityCheck=.12f;
                if(shotIndex==int.MinValue||blocked||(segment!=shotIndex&&shotAge>=2.35f)||Vector3.Distance(shotPosition,target)>210){
                    shotIndex=segment;shotAge=0;shotPosition=ChooseBroadcastShot(station,target);cut=true;
                }
                p=shotPosition;target+=Vector3.up*.65f+forward*.8f;
                float fov=Mathf.Clamp(2*Mathf.Atan(12f/Mathf.Max(12,Vector3.Distance(p,target)))*Mathf.Rad2Deg,18,54);
                cam.fieldOfView=cut?fov:Mathf.Lerp(cam.fieldOfView,fov,1-Mathf.Exp(-dt*7));break;}
        if(cameraMode!=0&&!onboard&&cameraMode!=3)p=SafeCameraPosition(p,target);
        // Attached views must follow the exact car-local boom every frame.
        // World-position interpolation accumulates metres of lag at high speed.
        cam.transform.position=p;
        var direction=target-p;
        if(direction.sqrMagnitude>.01f){
            var aim=Quaternion.LookRotation(direction,onboard?Vector3.Slerp(cars[focus].up,Vector3.up,profile.horizon*calibration.stabilization):Vector3.up);
            if(onboard){
                aim*=Quaternion.Euler(calibration.pitch,calibration.yaw,calibration.roll);
                // Default remains immediate; optional short optical filtering never
                // interpolates the mount position and never drags the camera away.
                if(cut||calibration.yawDamp<.001f)cam.transform.rotation=aim;
                else{
                    float residual=Mathf.DeltaAngle(aim.eulerAngles.y,cam.transform.eulerAngles.y)*Mathf.Exp(-dt*Mathf.Lerp(35,14,calibration.yawDamp));
                    cam.transform.rotation=Quaternion.AngleAxis(residual,Vector3.up)*aim;
                }
            }else cam.transform.rotation=cut||cameraMode!=0?aim:Quaternion.Slerp(cam.transform.rotation,aim,1-Mathf.Exp(-dt*28f));
        }
        UpdateEngineAudio(timeScale);
        UpdateMirror(dt);snap=false;
    }
    readonly int[] audioNearest={-1,-1,-1};readonly float[] audioDistances=new float[3],audioScores=new float[3];float nextAudioUpdate;
    public void SetLaunchAudio(bool value){launchAudio=value;if(engineAudio)engineAudio.SetLaunch(value);}
    void UpdateEngineAudio(float timeScale){
        if(!engineAudio)return;
        bool enabled=PlayerPrefs.GetInt("engineAudio",1)==1;
        if(!enabled||timeScale<=0||timeScale>2){engineAudio.Silence();return;}
        if(Time.unscaledTime<nextAudioUpdate)return;nextAudioUpdate=Time.unscaledTime+1f/18f;
        if(previousAudioPit==null||previousAudioPit.Length!=cars.Length){previousAudioPit=new int[cars.Length];previousHazard=new float[cars.Length];previousAudioFault=new int[cars.Length];previousPuncture=new bool[cars.Length];previousStopTime=new float[cars.Length];}
        engineAudio.SetAmbience(cameraMode==0||cameraMode==3,launchAudio,timeScale);
        int lastNear1=audioNearest[1],lastNear2=audioNearest[2];
        for(int j=0;j<audioNearest.Length;j++){audioNearest[j]=-1;audioDistances[j]=audioScores[j]=float.PositiveInfinity;}
        audioNearest[0]=focus;audioDistances[0]=Vector3.Distance(cam.transform.position,cars[focus].position);
        for(int i=0;i<cars.Length;i++){
            if(i==focus||!cars[i].gameObject.activeSelf)continue;
            float d=Vector3.Distance(cam.transform.position,cars[i].position);if(d>95)continue;
            float score=d*((i==lastNear1||i==lastNear2)?.83f:1f);
            for(int j=1;j<audioNearest.Length;j++)if(score<audioScores[j]){for(int k=audioNearest.Length-1;k>j;k--){audioNearest[k]=audioNearest[k-1];audioDistances[k]=audioDistances[k-1];audioScores[k]=audioScores[k-1];}audioNearest[j]=i;audioDistances[j]=d;audioScores[j]=score;break;}
        }
        engineAudio.BeginFrame(audioNearest);
        // Do not layer a second pre-recorded pass-by over the moving spatial engines.
        for(int j=0;j<cars.Length;j++){
            int i=(focus+j)%cars.Length;var state=race.cars[i];float proximity=Vector3.Distance(cam.transform.position,cars[i].position);
            if(state.pit==3&&(previousAudioPit[i]!=3||previousStopTime[i]>state.pitDuration*.48f&&state.stopTime<=state.pitDuration*.48f))engineAudio.PitGun(proximity);
            previousStopTime[i]=state.stopTime;
            int ix=Array.IndexOf(audioNearest,i);if(ix<0){engineAudio.MuteCar(i);previousAudioPit[i]=state.pit;previousHazard[i]=state.hazardUntil;previousAudioFault[i]=state.fault;previousPuncture[i]=state.punctured;continue;}
            var r=race.cars[i];Vector3 delta=cars[i].position-cam.transform.position;
            Vector3 listenerVelocity=cameraMode==0?Vector3.zero:cars[focus].forward*race.cars[focus].speed;
            float radial=delta.sqrMagnitude>1?Vector3.Dot(cars[i].forward*r.speed-listenerVelocity,delta.normalized):0;
            float pan=delta.sqrMagnitude>1?Vector3.Dot(cam.transform.right,delta.normalized):0;
            bool formationRev=race.time==0&&FormationLap.DepartureRev(race.presentationTime,race.rank(i)-1,r.speed);
            engineAudio.SetCar(i,race.roster.slotTeam(i/2).id,r.redPresentation?r.redSpeed:r.speed,r.redPresentation?r.prevRedSpeed:r.prevSpeed,snapshotDuration,audioDistances[ix],pan,radial,i==focus,BroadcastHudLayout.IsOnboard(cameraMode),cameraMode==0,cars[i].gameObject.activeSelf&&!r.retired,enabled,timeScale,formationRev,r.pit>=2);
            if(state.pit==4&&previousAudioPit[i]==3)engineAudio.Event(i,"tyre_rolling",proximity);
            if(state.hazardUntil>race.time&&state.hazardUntil>previousHazard[i])engineAudio.Event(i,(state.incident==4||state.wallImpact)?"bodywork":(i==focus&&BroadcastHudLayout.IsOnboard(cameraMode)?"skid_int":"skid_ext"),proximity);
            if(state.punctured&&!previousPuncture[i])engineAudio.DamageEvent(i,"puncture",proximity);
            else if(state.punctured&&state.speed>3)engineAudio.DamageEvent(i,"flat_tyre",proximity,true);
            var fault=RaceDynamics.Fault(state.fault);
            if(state.fault!=previousAudioFault[i]&&fault!=null&&fault.system==FaultSystem.Gearbox)engineAudio.DamageEvent(i,"gear_grind",proximity);
            previousAudioPit[i]=state.pit;previousHazard[i]=state.hazardUntil;previousAudioFault[i]=state.fault;previousPuncture[i]=state.punctured;
        }
        engineAudio.EndFrame();
    }
    void UpdateMirror(float dt){
        if(!Application.isPlaying||focus<0||focus>=rigs.Length)return;
        bool closeView=cameraMode==2||cameraMode==6;
        if(!closeView||PlayerPrefs.GetInt("quality",1)==0){
            if(mirrorFocus>=0){rigs[mirrorFocus].SetMirror(null,Vector3.back,Vector3.right);mirrorFocus=-1;}
            return;
        }
        if(mirrorFocus!=focus){if(mirrorFocus>=0)rigs[mirrorFocus].SetMirror(null,Vector3.back,Vector3.right);mirrorFocus=focus;nextMirror=0;}
        nextMirror-=dt;if(nextMirror>0)return;nextMirror=.25f;
        if(!rearMirrorCamera){
            var o=new GameObject("Selected driver's rear reflection camera");o.transform.SetParent(root,false);
            rearMirrorCamera=o.AddComponent<Camera>();rearMirrorCamera.enabled=false;rearMirrorCamera.nearClipPlane=.30f;rearMirrorCamera.farClipPlane=65;rearMirrorCamera.cullingMask=1<<CarLayer;rearMirrorCamera.useOcclusionCulling=false;rearMirrorCamera.allowMSAA=false;rearMirrorCamera.depthTextureMode=DepthTextureMode.None;rearMirrorCamera.fieldOfView=68;rearMirrorCamera.clearFlags=CameraClearFlags.SolidColor;rearMirrorCamera.allowHDR=false;
            rearMirrorTexture=new RenderTexture(128,64,16,RenderTextureFormat.ARGB32){name="Rear mirror reflection",antiAliasing=1};rearMirrorTexture.Create();rearMirrorCamera.targetTexture=rearMirrorTexture;
        }
        if(!rearMirrorTexture.IsCreated())rearMirrorTexture.Create();
        var focal=cars[focus];bool traffic=false;
        for(int i=0;i<cars.Length;i++)if(i!=focus&&cars[i].gameObject.activeSelf){
            var rel=cars[i].position-focal.position;if(rel.sqrMagnitude<65*65&&Vector3.Dot(rel,focal.forward)<0){traffic=true;break;}
        }
        if(!traffic){rigs[focus].SetMirror(null,Vector3.back,Vector3.right);return;}
        rearMirrorCamera.backgroundColor=cam.backgroundColor;
        rearMirrorCamera.transform.position=focal.position-focal.forward*2.75f+Vector3.up*1.02f;rearMirrorCamera.transform.rotation=Quaternion.LookRotation(-focal.forward,Vector3.up);
        // Do not sample a render target while writing to it. Temporarily clear live mirror binding.
        rigs[focus].SetMirror(null,Vector3.back,Vector3.right);
        rearMirrorCamera.Render();rigs[focus].SetMirror(rearMirrorTexture,-focal.forward,rearMirrorCamera.transform.right);
    }
    static bool CameraObstruction(string meshName,Renderer renderer){
        if(meshName.StartsWith("Architecture_PitComplex")||meshName.StartsWith("Architecture_PitWall")||meshName.StartsWith("Architecture_SakhirTower")||meshName.StartsWith("Architecture_Grandstand")||meshName.StartsWith("Architecture_Auxiliary")||meshName.StartsWith("Architecture_EventPost"))return true;
        foreach(var m in renderer.sharedMaterials)if(m){
            string n=m.name.ToLowerInvariant();
            if(n.Contains("bannertex")||n.Contains("tr-barrier")||n.Contains("pylon")||n.Contains("brushedmetal")||n.Contains("publicogradas")||n.Contains("bahrain_turn"))return true;
        }
        return false;
    }
    bool ClearShot(Vector3 p,Vector3 target){
        return !Physics.CheckSphere(p,.35f,1<<CameraObstacleLayer,QueryTriggerInteraction.Ignore)&&
            !Physics.Linecast(p,target,1<<CameraObstacleLayer,QueryTriggerInteraction.Ignore);
    }
    Vector3 ChooseBroadcastShot(float d,Vector3 target){
        Vector3 aim=target+Vector3.up*.85f;
        Vector3 best=target+Vector3.up*22+Vector3.right*10;float bestScore=float.PositiveInfinity;
        foreach(float ahead in new[]{45f,85f,15f,120f,-20f})
        foreach(float side in new[]{-1f,1f})
        foreach(float height in new[]{5.5f,10f,16f,23f}){
            float station=d+ahead;var p=V(track.SurfacePoint(station,side*(track.width*.5f+12)));
            p.y=Mathf.Max(p.y,V(track.SurfacePoint(station,0)).y)+height;
            float distance=Vector3.Distance(p,aim);
            if(distance<21||distance>165||!ClearShot(p,aim))continue;
            var next=V(track.SurfacePoint(d+22,track.preferredLane(d+22)))+Vector3.up*.85f;
            float score=Mathf.Abs(distance-65)*.35f+height*.8f+(ClearShot(p,next)?0:35);
            if(score<bestScore){bestScore=score;best=p;}
        }
        return best;
    }
    Vector3 SafeCameraPosition(Vector3 desired,Vector3 aim){
        if(cars==null||focus<0||focus>=cars.Length)return desired;
        var center=cars[focus].position+Vector3.up*.8f;
        var delta=desired-center;float length=delta.magnitude;if(length<.01f)return center+Vector3.up*7;
        if(length<5.8f)desired=center+delta.normalized*5.8f;
        delta=desired-center;length=delta.magnitude;
        // Obstruction ray: if a pit/stand/fence blocks the car-relative path, lift the shot rather than enter the chassis.
        if(Physics.SphereCast(center,.24f,delta.normalized,out var hit,length,1<<CameraObstacleLayer,QueryTriggerInteraction.Ignore)){
            if(hit.distance>5.9f)desired=center+delta.normalized*(hit.distance-.35f);
            else{
                // Keep a similar boom radius; lift along the same azimuth.
                Vector3 horizontal=new Vector3(delta.x,0,delta.z).normalized;
                for(int i=1;i<=6;i++){
                    float angle=(18+i*10)*Mathf.Deg2Rad;
                    var candidate=center+length*(horizontal*Mathf.Cos(angle)+Vector3.up*Mathf.Sin(angle));
                    if(ClearShot(candidate,center)){desired=candidate;break;}
                    if(i==6)desired=center+Vector3.up*length;
                }
            }
        }
        // Keep exterior cameras away from other car volumes as well, including a second car passing close behind.
        for(int i=0;i<cars.Length;i++){
            if(i==focus||!cars[i].gameObject.activeSelf)continue;
            Vector3 local=cars[i].InverseTransformPoint(desired);
            if(Mathf.Abs(local.x)<1.4f&&Mathf.Abs(local.z)<3.4f&&local.y<1.7f&&local.y>-.3f)
                desired.y=Mathf.Max(desired.y,cars[i].position.y+2.1f);
        }
        return desired;
    }
    public void Opening(float phase){
        if(race==null||cars==null)return;
        phase=Mathf.Clamp01(phase);float d=-180+(track.length*.36f+180)*Track.Smooth01(phase);
        var midpoint=Vector3.Lerp(V(track.point(0)),V(track.point(track.length*.5f)),.5f);
        if(phase<.55f){
            float t=phase/.55f;float angle=Mathf.Lerp(-36,42,t)*Mathf.Deg2Rad;
            cam.transform.position=midpoint+new Vector3(Mathf.Sin(angle)*850,Mathf.Lerp(700,420,t),Mathf.Cos(angle)*850);
            cam.transform.LookAt(midpoint);cam.fieldOfView=54;cam.nearClipPlane=.8f;cam.farClipPlane=3200;
        }else{
            float t=Track.Smooth01((phase-.55f)/.45f);var p=V(track.point(Mathf.Lerp(d,-40,t)));
            var target=V(track.point(Mathf.Lerp(d+80,-45,t)));
            cam.transform.position=Vector3.Lerp(p+Vector3.up*95,V(track.lanePoint(-28,-15))+Vector3.up*14,t);
            cam.transform.LookAt(Vector3.Lerp(target,V(track.point(-65))+Vector3.up*1.5f,t));cam.fieldOfView=Mathf.Lerp(58,42,t);
        }
        snap=true;shotIndex=int.MinValue;
    }
    void OnDestroy(){if(rigs!=null)foreach(var rig in rigs)if(rig!=null)rig.DisposeDamage();if(smokeTexture)Destroy(smokeTexture);if(rearMirrorCamera)rearMirrorCamera.targetTexture=null;if(rearMirrorTexture){rearMirrorTexture.Release();Destroy(rearMirrorTexture);}if(skybox&&skybox.material==skyMaterial){skybox.material=null;skybox.enabled=false;}foreach(var m in meshes)Release(m);foreach(var m in materials)Release(m);RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.fog=false;}
    static void Release(UnityEngine.Object o){if(!o)return;if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}
}
}
