using Gridforge.Core;
using UnityEngine;
using UnityEngine.Rendering;
namespace Gridforge.UnityApp {
public sealed partial class RaceWorld {
    Transform safetyVisual;
    public bool SafetyVehicleVisible=>safetyVisual&&safetyVisual.gameObject.activeSelf;
    public Vector3 SafetyVehiclePosition=>safetyVisual?safetyVisual.position:Vector3.zero;
    readonly Transform[] safetyWheels=new Transform[4];
    readonly Renderer[] safetyBeacons=new Renderer[2];
    Material safetyAmber,safetyDim;
    Transform SafetyPart(string name,PrimitiveType primitive,Vector3 pos,Vector3 size,Material material,Quaternion rotation){
        var go=GameObject.CreatePrimitive(primitive);go.name=name;go.layer=CarLayer;go.transform.SetParent(safetyVisual,false);
        go.transform.localPosition=pos;go.transform.localRotation=rotation;go.transform.localScale=size;
        var collider=go.GetComponent<Collider>();if(collider){if(Application.isPlaying)Destroy(collider);else DestroyImmediate(collider);}
        var render=go.GetComponent<Renderer>();render.sharedMaterial=material;render.shadowCastingMode=ShadowCastingMode.On;return go.transform;
    }
    void CreateSafetyVehicle(){
        var go=new GameObject("Gridforge Safety Vehicle");safetyVisual=go.transform;safetyVisual.SetParent(root,false);
        var body=Mat("Safety vehicle graphite",new Color(.17f,.20f,.22f));var stripe=Mat("Safety vehicle yellow",new Color(.94f,.65f,.06f));
        var glass=Mat("Safety vehicle smoked glazing",new Color(.065f,.12f,.16f));var rubber=Mat("Safety vehicle rubber",new Color(.035f,.039f,.043f));
        var silver=Mat("Safety vehicle brushed trim",new Color(.56f,.59f,.61f));var light=Mat("Safety car light lenses",new Color(.94f,.91f,.72f));
        var red=Mat("Safety car rear marker",new Color(.75f,.055f,.04f));safetyAmber=Mat("Safety car illuminated amber",new Color(1,.63f,.03f));safetyDim=Mat("Safety car dim amber",new Color(.31f,.13f,.015f));
        safetyAmber.EnableKeyword("_EMISSION");safetyAmber.SetColor("_EmissionColor",new Color(1,.39f,.01f)*1.7f);
        Quaternion q=Quaternion.identity;
        SafetyPart("Main body",PrimitiveType.Cube,new Vector3(0,.63f,0),new Vector3(1.91f,.66f,4.55f),body,q);
        SafetyPart("Front splitter",PrimitiveType.Cube,new Vector3(0,.38f,2.12f),new Vector3(1.98f,.14f,.40f),rubber,q);
        SafetyPart("Racing yellow belt",PrimitiveType.Cube,new Vector3(0,.90f,0),new Vector3(1.94f,.13f,4.42f),stripe,q);
        SafetyPart("Bonnet",PrimitiveType.Cube,new Vector3(0,.95f,1.38f),new Vector3(1.78f,.18f,1.32f),body,q);
        SafetyPart("Cabin",PrimitiveType.Cube,new Vector3(0,1.14f,-.30f),new Vector3(1.48f,.62f,1.95f),glass,q);
        SafetyPart("Roof",PrimitiveType.Cube,new Vector3(0,1.47f,-.33f),new Vector3(1.35f,.10f,1.65f),body,q);
        SafetyPart("Rear spoiler",PrimitiveType.Cube,new Vector3(0,1.25f,-2.0f),new Vector3(1.89f,.11f,.29f),stripe,q);
        for(int i=0;i<4;i++){
            float x=i%2==0?-.94f:.94f,z=i<2?1.5f:-1.5f;
            var wheel=new GameObject("Safety vehicle wheel pivot "+i).transform;wheel.SetParent(safetyVisual,false);wheel.localPosition=new Vector3(x,.36f,z);safetyWheels[i]=wheel;
            var tyre=SafetyPart("Round tyre",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.68f,.157f,.68f),rubber,Quaternion.Euler(0,0,90));tyre.SetParent(wheel,false);
            var hub=SafetyPart("Wheel hub",PrimitiveType.Cylinder,new Vector3(i%2==0?-.17f:.17f,0,0),new Vector3(.38f,.035f,.38f),silver,Quaternion.Euler(0,0,90));hub.SetParent(wheel,false);
        }
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            SafetyPart("Headlight",PrimitiveType.Cube,new Vector3(side*.69f,.78f,2.293f),new Vector3(.38f,.12f,.035f),light,q);
            SafetyPart("Tail light",PrimitiveType.Cube,new Vector3(side*.69f,.78f,-2.293f),new Vector3(.38f,.12f,.035f),red,q);
            safetyBeacons[i]=SafetyPart("Amber beacon "+i,PrimitiveType.Cube,new Vector3(side*.44f,1.61f,-.3f),new Vector3(.53f,.13f,.23f),safetyAmber,q).GetComponent<Renderer>();
        }
    }
    void PoseSafetyVehicle(float alpha){
        var s=race.control.Safety;
        if(!s.Visible){if(safetyVisual)safetyVisual.gameObject.SetActive(false);return;}
        if(!safetyVisual)CreateSafetyVehicle();
        safetyVisual.gameObject.SetActive(true);
        float d=Mathf.Lerp(s.PreviousDistance,s.Distance,alpha),lane=Mathf.Lerp(s.PreviousLane,s.Lane,alpha);
        var p=track.lanePoint(d,lane);safetyVisual.position=V(p)+Vector3.up*.035f;
        safetyVisual.rotation=Quaternion.Euler(0,track.yaw(d),0);
        float wheel=Mathf.LerpAngle(s.PreviousWheel,s.Wheel,alpha);for(int i=0;i<4;i++)safetyWheels[i].localRotation=Quaternion.Euler(wheel,0,0);
        bool flash=Mathf.FloorToInt(race.time*5)%2==0;bool lights=s.Phase!=SafetyCarPhase.PitReturn;
        safetyBeacons[0].sharedMaterial=lights&&flash?safetyAmber:safetyDim;safetyBeacons[1].sharedMaterial=lights&&!flash?safetyAmber:safetyDim;
    }
}
}
