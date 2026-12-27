using System;
using System.Collections.Generic;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.Rendering;
namespace Gridforge.UnityApp {
/// <summary>Two real, stationary car rigs in separate presentation bays. A camera
/// renders each bay to the setup card; no placeholder art or simulated race car.</summary>
public sealed class GaragePreview : MonoBehaviour {
    const int Layer=27;
    readonly List<Material> materials=new List<Material>();
    readonly Camera[] cameras=new Camera[2];readonly VehicleRig[] cars=new VehicleRig[2];
    readonly PitMechanicRig[,] mechanics=new PitMechanicRig[2,2];float nextRender;int renderSeat;
    readonly RenderTexture[] textures=new RenderTexture[2];readonly Transform[] bays=new Transform[2];
    public Texture View(int i)=>textures[i];
    Material Mat(string name,Color color,float metallic=0,float smooth=.3f){
        var source=Resources.Load<Material>("Gridforge/RoadMaterial");var m=new Material(source){name=name,color=color};
        m.SetFloat("_Metallic",metallic);m.SetFloat("_Glossiness",smooth);materials.Add(m);return m;
    }
    void Box(Transform root,string name,Vector3 at,Vector3 size,Material mat){
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(root,false);go.transform.localPosition=at;go.transform.localScale=size;go.layer=Layer;go.GetComponent<Renderer>().sharedMaterial=mat;var c=go.GetComponent<Collider>();if(c)DisposeObject(c);
    }
    void Lamp(Transform root,Vector3 p,Vector3 target,float intensity,Color color){
        var node=new GameObject("Garage overhead light");node.transform.SetParent(root,false);node.transform.localPosition=p;node.transform.LookAt(root.TransformPoint(target));var l=node.AddComponent<Light>();l.type=LightType.Spot;l.cullingMask=1<<Layer;l.range=18;l.spotAngle=100;l.intensity=intensity;l.color=color;l.shadows=PlayerPrefs.GetInt("quality",1)==0?LightShadows.None:LightShadows.Soft;l.shadowBias=.025f;l.shadowNormalBias=.12f;
    }
    static void DisposeObject(UnityEngine.Object obj){if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
    public void Build(SeasonRoster roster,Weekend weekend,bool render=true){
        transform.position=new Vector3(180,-160,0);
        for(int i=0;i<2;i++){
            int id=roster.playerSlot(i);var t=roster.slotTeam(id/2);Color col=Color.white;ColorUtility.TryParseHtmlString("#"+t.color,out col);
            Transform b=new GameObject("Pit garage "+roster.slotDriver(id).number).transform;b.SetParent(transform,false);b.localPosition=new Vector3(i*28,0,0);b.gameObject.layer=Layer;bays[i]=b;
            var floor=Mat("Epoxy pit floor",new Color(.23f,.26f,.29f),.22f,.54f);
            var wall=Mat("Garage panels",new Color(.065f,.08f,.106f),.15f,.36f);
            var metal=Mat("Cabinet graphite",new Color(.21f,.24f,.29f),.48f,.42f);
            var bright=Mat("Bay markings",Color.Lerp(col,Color.white,.20f),.1f,.4f);
            var glass=Mat("Engineering display",new Color(.12f,.40f,.57f),.12f,.8f);glass.EnableKeyword("_EMISSION");glass.SetColor("_EmissionColor",new Color(.055f,.24f,.38f));
            var light=Mat("Ceiling strips",new Color(.75f,.83f,.90f));light.EnableKeyword("_EMISSION");light.SetColor("_EmissionColor",new Color(1.8f,2.1f,2.4f));
            Box(b,"Pit bay floor",new Vector3(0,-.10f,0),new Vector3(7,.20f,12),floor);
            Box(b,"Rear garage wall",new Vector3(0,2,-5.6f),new Vector3(7,4,.20f),wall);
            Box(b,"Left partition",new Vector3(-3.55f,2,-.4f),new Vector3(.20f,4,10.4f),wall);
            Box(b,"Right partition",new Vector3(3.55f,2,-.4f),new Vector3(.20f,4,10.4f),wall);
            Box(b,"Team color strip",new Vector3(0,2.9f,-5.47f),new Vector3(6.9f,.17f,.04f),bright);
            Box(b,"Rear engineer desk",new Vector3(0,.75f,-4.65f),new Vector3(5.65f,1.5f,.85f),metal);
            for(int j=0;j<5;j++){
                Box(b,"Monitor "+j,new Vector3(-2.25f+j*1.12f,1.85f,-4.65f),new Vector3(.96f,.58f,.12f),glass);
                Box(b,"Ceiling panel "+j,new Vector3(0,3.85f,-4.4f+j*2.1f),new Vector3(5.9f,.075f,.16f),light);
            }
            for(int j=0;j<2;j++){
                float x=j==0?-1.32f:1.32f;Box(b,"Parking box edge",new Vector3(x,.003f,0),new Vector3(.06f,.006f,6.2f),bright);
                var cart=PitVisualArt.Spawn("pit_equipment",b,j==0?"tyre_trolley":"garage_cart").transform;cart.localPosition=new Vector3(j==0?-2.62f:2.62f,0,-2.65f);cart.localRotation=Quaternion.Euler(0,j==0?22:-15,0);PitVisualArt.Paint(cart,col,Color.white);
                var crew=new PitMechanicRig(b,false);mechanics[i,j]=crew;crew.Paint(col);
                crew.root.localPosition=new Vector3(j==0?-1.9f:1.92f,0,j==0?.9f:-.7f);crew.root.localRotation=Quaternion.Euler(0,j==0?90:-90,0);crew.Pose(j==0?.16f:0,j,Vector3.zero,false);
            }
            Lamp(b,new Vector3(2.5f,3.7f,3),new Vector3(0,.45f,0),3.1f,new Color(.88f,.94f,1));Lamp(b,new Vector3(-2.5f,3.7f,-1),new Vector3(0,.65f,0),2.5f,new Color(1,.92f,.82f));
            var model=ChassisCatalog.ForTeam(t.id);var prefab=Resources.Load<GameObject>("Gridforge/"+model);if(!prefab)throw new InvalidOperationException("Garage rig missing: "+model);
            var rig=new VehicleRig(prefab,b,roster.slotDriver(id).name,model);cars[i]=rig;rig.root.localPosition=new Vector3(0,-rig.groundBind+.014f,0);rig.Paint(col,t.id,roster.slotDriver(id).number);rig.SetAero(0);for(int k=0;k<4;k++)rig.SetWheelPose(k,0,0,0);rig.SetCompound(weekend.drivers[i].compound[0]);
            string driveKey=StudioShowcase.ResolveDriveVehicle(t.id);
            if(!string.IsNullOrEmpty(driveKey)){
                var dp=Resources.Load<GameObject>("Gridforge/"+driveKey);
                if(dp){
                    foreach(var r0 in rig.root.GetComponentsInChildren<Renderer>(true))r0.enabled=false;
                    var body=Instantiate(dp,rig.root);body.name="GarageBody_"+driveKey;
                    body.transform.localPosition=new Vector3(0f,rig.groundBind,0f);body.transform.localRotation=Quaternion.identity;body.transform.localScale=Vector3.one;
                    if(driveKey.StartsWith("f1_")||driveKey=="f2_2024"){
                        var drp=Resources.Load<GameObject>("Gridforge/driver_f1_bell");
                        if(drp){var drv=Instantiate(drp,body.transform);drv.name="GarageCockpitDriver";bool isF2=driveKey=="f2_2024";drv.transform.localPosition=isF2?new Vector3(0f,.14f,.16f):new Vector3(0f,.10f,.08f);drv.transform.localRotation=Quaternion.identity;drv.transform.localScale=Vector3.one*(isF2?.86f:.88f);}
                    }
                    foreach(var r0 in body.GetComponentsInChildren<Renderer>(true)){r0.receiveShadows=false;r0.shadowCastingMode=ShadowCastingMode.Off;}
                }
            }
            foreach(var child in rig.root.GetComponentsInChildren<Transform>(true))child.gameObject.layer=Layer;
            var cam=new GameObject("Driver pit box camera").AddComponent<Camera>();cam.transform.SetParent(b,false);cam.transform.localPosition=new Vector3(3.05f,2.45f,6.75f);cam.transform.LookAt(b.TransformPoint(new Vector3(0,.66f,-.12f)));
            cam.cullingMask=1<<Layer;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.05f,.07f,.09f);cam.fieldOfView=48;cam.nearClipPlane=.18f;cam.farClipPlane=17;cam.allowHDR=false;cam.enabled=false;
            int gq=PlayerPrefs.GetInt("quality",1);var rt=new RenderTexture(gq==0?448:768,gq==0?346:594,24,RenderTextureFormat.ARGB32){name="Live garage driver "+i,antiAliasing=gq==2?2:1};textures[i]=rt;cameras[i]=cam;if(render&&SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null){rt.Create();cam.targetTexture=rt;cam.Render();}
        }
    }
    public void Refresh(int i,int tyre){if(cars[i]!=null&&cars[i].Compound!=tyre){cars[i].SetCompound(tyre);if(textures[i]!=null&&textures[i].IsCreated())cameras[i].Render();}}
    void LateUpdate(){
        if(Time.unscaledTime<nextRender)return;nextRender=Time.unscaledTime+.15f;
        int i=renderSeat++%2;if(cameras[i]==null||textures[i]==null||!textures[i].IsCreated())return;
        for(int j=0;j<2;j++)if(mechanics[i,j]!=null)mechanics[i,j].Pose(j==0?.16f:0,Time.unscaledTime*.5f+j,Vector3.zero,false);
        cameras[i].Render();
    }
    void OnDestroy(){for(int i=0;i<2;i++){if(cameras[i])cameras[i].targetTexture=null;if(textures[i]){textures[i].Release();DisposeObject(textures[i]);}}foreach(var m in materials)if(m)DisposeObject(m);}
}
}
