using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gridforge.Core;
using UnityEngine.Rendering;
namespace Gridforge.UnityApp {
/// <summary>Low-cost live, looping title film using the actual packaged licensed car model.
/// No static concept art is baked into the menu and no commercial video is copied.</summary>
public sealed class MenuCinematic : MonoBehaviour {
    const int Layer=30;
    public RenderTexture SceneTexture {get;private set;}
    public Texture CreateTeamTile {get;private set;}
    public Texture QuickRaceTile {get;private set;}
    public bool Ready {get;private set;}
    Camera camera;
    Transform stage,hero;VehicleRig titleRig;RenderTexture studioTexture;Texture2D heroPhoto;Material composite;
    readonly List<Material> mats=new List<Material>();
    readonly List<Light> lamps=new List<Light>();
    float clock;
    Color selected;string selectedTeamId;
    Action<string> progress;
    // Four original camera tracks. The car stays in the right half behind the fixed UI.
    static readonly Vector3[] Starts={new Vector3(3.6f,1.4f,5.7f),new Vector3(3.5f,.85f,2.2f),new Vector3(-3.8f,1.9f,-3.8f),new Vector3(2.9f,2.5f,1.2f)};
    static readonly Vector3[] Ends={new Vector3(2.2f,1.2f,5.2f),new Vector3(3.1f,.9f,-.7f),new Vector3(-2.7f,1.6f,-5.2f),new Vector3(2.2f,1.8f,-1.7f)};
    static readonly Vector3[] Targets={new Vector3(0,.65f,.30f),new Vector3(0,.65f,.5f),new Vector3(0,.75f,-.3f),new Vector3(0,.78f,-.35f)};
    public void Begin(int quality,Color teamColor,float aspect,Action<string> progress,string teamId){
        selected=teamColor;selectedTeamId=teamId;this.progress=progress;
        int width=1920;
        SceneTexture=new RenderTexture(width,Mathf.Max(320,Mathf.RoundToInt(width/Mathf.Clamp(aspect,1.4f,2.5f))),24,RenderTextureFormat.ARGB32){name="Title live cinema",antiAliasing=1};
        SceneTexture.Create();
        studioTexture=new RenderTexture(SceneTexture.width,SceneTexture.height,24,RenderTextureFormat.ARGB32){name="Live studio scene",antiAliasing=1};studioTexture.Create();
        heroPhoto=Resources.Load<Texture2D>("Gridforge/title-garage-069");
        CreateTeamTile=Resources.Load<Texture2D>("Gridforge/title-team-069");QuickRaceTile=Resources.Load<Texture2D>("Gridforge/title-race-069");
        var comp=Resources.Load<Material>("Gridforge/TitleFilmComposite");
        if(heroPhoto&&comp){composite=new Material(comp);composite.SetTexture("_StudioTex",studioTexture);Graphics.Blit(heroPhoto,SceneTexture);}
        else throw new InvalidOperationException("Title artwork or compositor missing");
        stage=new GameObject("Title film stage").transform;stage.SetParent(transform,false);stage.position=new Vector3(8000,0,8000);
        var cameraObject=new GameObject("Title film camera");cameraObject.transform.SetParent(stage,false);
        camera=cameraObject.AddComponent<Camera>();camera.cullingMask=1<<Layer;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.045f,.06f);camera.nearClipPlane=.08f;camera.farClipPlane=80;camera.targetTexture=studioTexture;camera.allowHDR=false;camera.enabled=true;
        BuildGarage();Pose(0);StartCoroutine(LoadCar());
    }
    public static int ShotCount=>Starts.Length;
    public static void Shot(int shot,float t,out Vector3 pos,out Vector3 target,out float fov){
        shot=Mathf.Clamp(shot,0,Starts.Length-1);float ease=t*t*(3-2*t);
        pos=Vector3.Lerp(Starts[shot],Ends[shot],ease);target=Targets[shot];fov=shot==0?43:shot==1?48:shot==2?43:46;
    }
    Material Mat(string name,Color color,float metallic=0,float smooth=.25f){
        var source=Resources.Load<Material>("Gridforge/RoadMaterial");var shader=source?source.shader:Shader.Find("Standard");if(!shader)throw new InvalidOperationException("Title stage shader unavailable");
        var m=new Material(shader){name=name,color=color};if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metallic);if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",smooth);mats.Add(m);return m;
    }
    GameObject Box(string name,Vector3 pos,Vector3 size,Material mat){
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(stage,false);go.transform.localPosition=pos;go.transform.localScale=size;go.layer=Layer;
        go.GetComponent<Renderer>().sharedMaterial=mat;var c=go.GetComponent<Collider>();if(c)Destroy(c);return go;
    }
    void Lamp(string name,Vector3 pos,Vector3 aim,float power,Color color,float range,float angle){
        var go=new GameObject(name);go.transform.SetParent(stage,false);go.transform.localPosition=pos;go.transform.LookAt(stage.TransformPoint(aim));
        var l=go.AddComponent<Light>();l.type=LightType.Spot;l.color=color;l.intensity=power;l.range=range;l.spotAngle=angle;l.cullingMask=1<<Layer;l.shadows=LightShadows.None;lamps.Add(l);
    }
    void BuildGarage(){
        var floor=Mat("Polished pit floor",new Color(.22f,.24f,.27f),.32f,.62f);
        var wall=Mat("Charcoal garage",new Color(.07f,.085f,.11f),.15f,.3f);
        var rail=Mat("Brushed steel",new Color(.25f,.29f,.34f),.65f,.45f);
        var panel=Mat("Red tool cabinets",new Color(.30f,.025f,.035f),.23f,.4f);
        var light=Mat("LED diffuser",new Color(.85f,.89f,.96f),0,.3f);
        if(light.HasProperty("_EmissionColor")){light.EnableKeyword("_EMISSION");light.SetColor("_EmissionColor",new Color(2.5f,2.8f,3.1f));}
        Box("Garage floor",new Vector3(0,-.13f,0),new Vector3(24,.26f,27),floor);
        Box("Rear wall",new Vector3(0,3.2f,-8),new Vector3(24,6.4f,.22f),wall);
        Box("Side wall",new Vector3(-8,3.2f,0),new Vector3(.24f,6.4f,17),wall);
        Box("Garage roof",new Vector3(0,6.3f,0),new Vector3(18,.18f,17),wall);
        for(int i=0;i<5;i++){float z=-6+i*3;Box("Ceiling strip "+i,new Vector3(0,6.15f,z),new Vector3(12,.08f,.22f),light);Box("Steel gantry "+i,new Vector3(-7.75f,3,z),new Vector3(.30f,6,.32f),rail);}
        for(int i=0;i<4;i++){Box("Tool cabinet "+i,new Vector3(-6.6f,.7f,-5.8f+i*2.6f),new Vector3(.9f,1.4f,1.8f),panel);Box("Tool surface "+i,new Vector3(-6.6f,1.46f,-5.8f+i*2.6f),new Vector3(1.0f,.10f,1.9f),rail);}
        Lamp("Key studio strip",new Vector3(2,5.8f,4),new Vector3(0,.5f,0),4.0f,new Color(.88f,.93f,1),17,89);
        Lamp("Soft fill",new Vector3(-4,5,1),new Vector3(0,.4f,0),3.5f,new Color(.75f,.85f,1),15,90);
        Lamp("Warm rim",new Vector3(2.5f,4.7f,-5),new Vector3(0,.6f,0),4.2f,new Color(1,.73f,.63f),15,75);
        // One light explicitly isolated from race geometry.
        var ambient=new GameObject("Title overhead fill");ambient.transform.SetParent(stage,false);ambient.transform.rotation=Quaternion.Euler(65,25,0);var dl=ambient.AddComponent<Light>();dl.type=LightType.Directional;dl.intensity=.65f;dl.color=new Color(.8f,.87f,1);dl.cullingMask=1<<Layer;dl.shadows=LightShadows.None;lamps.Add(dl);
    }
    IEnumerator LoadCar(){
        var req=Resources.LoadAsync<GameObject>("Gridforge/"+ChassisCatalog.ForTeam(selectedTeamId));float timeout=Time.realtimeSinceStartup+30;
        while(!req.isDone&&Time.realtimeSinceStartup<timeout)yield return null;
        var prefab=req.isDone?req.asset as GameObject:null;
        if(!prefab){progress?.Invoke("Cinematic car asset unavailable");yield break;}
        titleRig=new VehicleRig(prefab,stage,"Selected team cinematic car",ChassisCatalog.ForTeam(selectedTeamId));hero=titleRig.root;
        hero.localPosition=new Vector3(0,-titleRig.groundBind+.012f,0);
        foreach(var t in hero.GetComponentsInChildren<Transform>(true))t.gameObject.layer=Layer;
        titleRig.Paint(selected,selectedTeamId);
        Pose(clock);Ready=true;progress?.Invoke("");
    }
    void LateUpdate(){
        if(camera==null)return;clock+=Math.Min(Time.unscaledDeltaTime,.1f);Pose(clock);
        if(!heroPhoto||!composite||!SceneTexture)return;
        // Keep the approved full-bleed garage composition as the primary shot. Alternate
        // with real moving model shots, fading instead of abrupt cuts. This is not actor video.
        float cycle=clock%32;float blend=0;
        if(Ready&&cycle>=20&&cycle<=30)blend=Mathf.Min(Mathf.Clamp01((cycle-20)/1.4f),Mathf.Clamp01((30-cycle)/1.4f));
        float phase=.5f-.5f*Mathf.Cos(clock*.20f);float zoom=1.015f+.034f*phase;
        float width=1/zoom,height=width;
        float photoAspect=(float)heroPhoto.width/heroPhoto.height,targetAspect=(float)SceneTexture.width/SceneTexture.height;
        if(targetAspect>photoAspect)height*=photoAspect/targetAspect;else width*=targetAspect/photoAspect;
        float x=(1-width)*(.36f+.25f*phase),y=(1-height)*.5f;
        composite.SetVector("_Crop",new Vector4(width,height,x,y));composite.SetFloat("_Mix",blend);
        Graphics.Blit(heroPhoto,SceneTexture,composite);
    }
    void Pose(float time){
        const float duration=7.5f;int shot=(int)(time/duration)%Starts.Length;float local=(time%duration)/duration;
        Shot(shot,local,out var position,out var target,out var fov);
        if(hero){
            float roll=shot==0?0:shot==1?.16f*Mathf.Sin(local*Mathf.PI):shot==2?.55f*Mathf.Sin(local*Mathf.PI):0;
            hero.localPosition=new Vector3(0,-titleRig.groundBind+.012f,roll);for(int k=0;k<4;k++)titleRig.SetWheelPose(k,0,roll/titleRig.wheels[k].radius*VehicleMotion.RadToDeg,0);
        }
        camera.transform.position=stage.TransformPoint(position);
        var direction=(target-position).normalized;var right=Vector3.Cross(Vector3.up,direction).normalized;
        // Offset optical centre left so the actual vehicle is visible on the right of the glass controls.
        camera.transform.LookAt(stage.TransformPoint(target-right*1.65f));camera.fieldOfView=fov;
    }
    void OnDisable(){if(camera){camera.enabled=false;camera.targetTexture=null;}}
    void OnDestroy(){if(camera)camera.targetTexture=null;if(SceneTexture){SceneTexture.Release();Destroy(SceneTexture);}if(studioTexture){studioTexture.Release();Destroy(studioTexture);}if(composite)Destroy(composite);foreach(var m in mats)if(m)Destroy(m);}
}
}
