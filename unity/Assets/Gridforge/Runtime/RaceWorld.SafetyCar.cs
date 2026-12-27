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
    void SafetyHull(string name,float[] sections,Material material){
        int n=sections.Length/4;var v=new Vector3[n*8];var tri=new System.Collections.Generic.List<int>();
        for(int i=0;i<n;i++){
            float z=sections[i*4],w=sections[i*4+1],lo=sections[i*4+2],hi=sections[i*4+3],bev=Mathf.Min(.13f,(hi-lo)*.26f);
            Vector3 Pt(float x,float y)=>new Vector3(x,y,z);
            int k=i*8;v[k]=Pt(-w*.74f,lo);v[k+1]=Pt(w*.74f,lo);v[k+2]=Pt(w,lo+bev);v[k+3]=Pt(w,hi-bev);
            v[k+4]=Pt(w*.74f,hi);v[k+5]=Pt(-w*.74f,hi);v[k+6]=Pt(-w,hi-bev);v[k+7]=Pt(-w,lo+bev);
            if(i+1<n)for(int j=0;j<8;j++){int a=k+j,b=k+(j+1)%8,c=b+8,d=a+8;tri.Add(a);tri.Add(b);tri.Add(c);tri.Add(a);tri.Add(c);tri.Add(d);}
        }
        for(int j=1;j<7;j++){tri.Add(0);tri.Add(j+1);tri.Add(j);int last=(n-1)*8;tri.Add(last);tri.Add(last+j);tri.Add(last+j+1);}
        var mesh=new Mesh{name=name,vertices=v,triangles=tri.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
        var go=new GameObject(name);go.layer=CarLayer;go.transform.SetParent(safetyVisual,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
    }
    void SafetyBelt(float[] sections,Material material){
        for(int side=-1;side<=1;side+=2){
            int n=sections.Length/4;var v=new Vector3[n*2];var tri=new System.Collections.Generic.List<int>();
            for(int i=0;i<n;i++){
                float z=sections[i*4],w=sections[i*4+1]+.009f,hi=sections[i*4+3],lo=sections[i*4+2];
                float top=Mathf.Max(lo+.17f,hi-.15f);v[i*2]=new Vector3(side*w,top-.09f,z);v[i*2+1]=new Vector3(side*w,top-.01f,z);
                if(i>0){int a=i*2-2,b=a+1,c=a+2,d=a+3;if(side>0){tri.Add(a);tri.Add(b);tri.Add(c);tri.Add(b);tri.Add(d);tri.Add(c);}else{tri.Add(a);tri.Add(c);tri.Add(b);tri.Add(b);tri.Add(c);tri.Add(d);}}
            }
            var mesh=new Mesh{name="Reflective side belt",vertices=v,triangles=tri.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            var go=new GameObject(mesh.name);go.layer=CarLayer;go.transform.SetParent(safetyVisual,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
    }
    void CreateSafetyVehicle(){
        var go=new GameObject("Gridforge Safety Vehicle");safetyVisual=go.transform;safetyVisual.SetParent(root,false);
        safetyAmber=Mat("Safety car illuminated amber",new Color(1,.63f,.03f));safetyDim=Mat("Safety car dim amber",new Color(.31f,.13f,.015f));
        safetyAmber.EnableKeyword("_EMISSION");safetyAmber.SetColor("_EmissionColor",new Color(1,.39f,.01f)*1.7f);
        Quaternion q=Quaternion.identity;
        var amgPrefab=Resources.Load<GameObject>("Gridforge/safety_car_amg");
        if(amgPrefab){
            var inst=Instantiate(amgPrefab,safetyVisual);
            inst.name="AMG GT R Safety Car";
            inst.transform.localPosition=Vector3.zero;
            inst.transform.localRotation=Quaternion.identity;
            inst.transform.localScale=Vector3.one;
            bool hasBounds=false;Bounds b=default;
            foreach(var t in inst.GetComponentsInChildren<Transform>(true)){
                t.gameObject.layer=CarLayer;
                if(t.name=="drive_wheel_FL")safetyWheels[0]=t;
                else if(t.name=="drive_wheel_FR")safetyWheels[1]=t;
                else if(t.name=="drive_wheel_RL")safetyWheels[2]=t;
                else if(t.name=="drive_wheel_RR")safetyWheels[3]=t;
            }
            foreach(var r in inst.GetComponentsInChildren<Renderer>(true)){
                r.shadowCastingMode=ShadowCastingMode.On;
                if(!hasBounds){b=r.bounds;hasBounds=true;}else b.Encapsulate(r.bounds);
            }
            if(hasBounds){
                var centerLocal=safetyVisual.InverseTransformPoint(b.center);
                var minLocal=safetyVisual.InverseTransformPoint(b.min);
                inst.transform.localPosition=new Vector3(-centerLocal.x,-minLocal.y,-centerLocal.z);
            }
            for(int i=0;i<2;i++){
                float side=i==0?-1:1;
                safetyBeacons[i]=SafetyPart("Amber beacon "+i,PrimitiveType.Cube,new Vector3(side*.30f,1.42f,-.12f),new Vector3(.38f,.095f,.18f),safetyAmber,q).GetComponent<Renderer>();
            }
            return;
        }
        var body=Mat("Safety vehicle graphite",new Color(.17f,.20f,.22f));var stripe=Mat("Safety vehicle yellow",new Color(.94f,.65f,.06f));
        var glass=Mat("Safety vehicle smoked glazing",new Color(.065f,.12f,.16f));var rubber=Mat("Safety vehicle rubber",new Color(.035f,.039f,.043f));
        var silver=Mat("Safety vehicle brushed trim",new Color(.56f,.59f,.61f));var light=Mat("Safety car light lenses",new Color(.94f,.91f,.72f));
        var red=Mat("Safety car rear marker",new Color(.75f,.055f,.04f));
        SafetyHull("Sculpted safety coupe shell",SafetyCarShape.Body,body);
        SafetyHull("Raked panoramic glazing",SafetyCarShape.Cabin,glass);
        SafetyHull("Profiled metal roof",SafetyCarShape.Roof,body);
        SafetyBelt(SafetyCarShape.Body,stripe);
        SafetyPart("Front splitter",PrimitiveType.Cube,new Vector3(0,.34f,2.09f),new Vector3(1.65f,.105f,.48f),rubber,q);
        SafetyPart("Lower cooling intake",PrimitiveType.Cube,new Vector3(0,.54f,2.254f),new Vector3(1.10f,.16f,.06f),rubber,q);
        SafetyPart("Rear diffuser",PrimitiveType.Cube,new Vector3(0,.37f,-2.14f),new Vector3(1.58f,.15f,.24f),rubber,q);
        SafetyPart("Rear deck spoiler",PrimitiveType.Cube,new Vector3(0,1.09f,-1.97f),new Vector3(1.73f,.08f,.25f),stripe,Quaternion.Euler(-9,0,0));
        for(int k=0;k<2;k++){
            float side=k==0?-1:1;
            SafetyPart("Wing mirror",PrimitiveType.Cube,new Vector3(side*.90f,1.04f,.53f),new Vector3(.24f,.10f,.18f),body,Quaternion.Euler(0,side*12,0));
            SafetyPart("Sill",PrimitiveType.Cube,new Vector3(side*.90f,.32f,-.05f),new Vector3(.15f,.12f,2.04f),rubber,q);
            SafetyPart("Spoiler mount",PrimitiveType.Cube,new Vector3(side*.53f,.99f,-1.97f),new Vector3(.08f,.21f,.10f),body,q);
        }
        for(int i=0;i<4;i++){
            float x=i%2==0?-.925f:.925f,z=i<2?1.43f:-1.43f;
            var wheel=new GameObject("Safety vehicle wheel pivot "+i).transform;wheel.SetParent(safetyVisual,false);wheel.localPosition=new Vector3(x,.36f,z);safetyWheels[i]=wheel;
            var tyre=SafetyPart("Round tyre",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.69f,.162f,.69f),rubber,Quaternion.Euler(0,0,90));tyre.SetParent(wheel,false);
            float sign=i%2==0?-1:1;
            var hub=SafetyPart("Dark wheel disc",PrimitiveType.Cylinder,new Vector3(sign*.169f,0,0),new Vector3(.45f,.025f,.45f),body,Quaternion.Euler(0,0,90));hub.SetParent(wheel,false);
            for(int k=0;k<5;k++){float a=k*Mathf.PI*2/5;var spoke=SafetyPart("Alloy spoke",PrimitiveType.Cube,new Vector3(sign*.192f,Mathf.Cos(a)*.105f,Mathf.Sin(a)*.105f),new Vector3(.027f,.20f,.045f),silver,Quaternion.Euler(k*72,0,0));spoke.SetParent(wheel,false);}
            var hubcap=SafetyPart("Hub cap",PrimitiveType.Cylinder,new Vector3(sign*.203f,0,0),new Vector3(.13f,.025f,.13f),silver,Quaternion.Euler(0,0,90));hubcap.SetParent(wheel,false);
        }
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            SafetyPart("Headlight",PrimitiveType.Cube,new Vector3(side*.60f,.73f,2.207f),new Vector3(.41f,.09f,.055f),light,Quaternion.Euler(0,-side*18,0));
            SafetyPart("Tail light",PrimitiveType.Cube,new Vector3(side*.60f,.82f,-2.222f),new Vector3(.42f,.08f,.045f),red,Quaternion.Euler(0,side*13,0));
            safetyBeacons[i]=SafetyPart("Amber beacon "+i,PrimitiveType.Cube,new Vector3(side*.36f,1.59f,-.25f),new Vector3(.50f,.115f,.22f),safetyAmber,q).GetComponent<Renderer>();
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
        float wheel=Mathf.LerpAngle(s.PreviousWheel,s.Wheel,alpha);for(int i=0;i<4;i++)if(safetyWheels[i])safetyWheels[i].localRotation=Quaternion.Euler(wheel,0,0);
        bool flash=Mathf.FloorToInt(race.time*5)%2==0;bool lights=s.Phase!=SafetyCarPhase.PitReturn;
        if(safetyBeacons[0])safetyBeacons[0].sharedMaterial=lights&&flash?safetyAmber:safetyDim;
        if(safetyBeacons[1])safetyBeacons[1].sharedMaterial=lights&&!flash?safetyAmber:safetyDim;
    }
}
}
