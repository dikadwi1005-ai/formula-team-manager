using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.Rendering;
namespace Gridforge.UnityApp {
/// <summary>Original generated metric meshes; reusable shared materials, no physics
/// colliders, no skinned mesh CPU work. Named articulated joints drive actual geometry.</summary>
public static class PitVisualArt {
    public static GameObject Prefab(string key){
        var p=Resources.Load<GameObject>("Gridforge/"+key);
        if(!p)throw new InvalidOperationException("Original pit art missing: "+key);
        return p;
    }
    public static Transform Find(Transform root,string name){
        foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;
        throw new InvalidOperationException("Missing pit art pivot "+name);
    }
    public static GameObject Spawn(string key,Transform parent,string part=null){
        var p=Prefab(key);if(part!=null)p=Find(p.transform,part).gameObject;
        var go=UnityEngine.Object.Instantiate(p,parent,false);
        go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;go.transform.localScale=Vector3.one;
        foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=parent.gameObject.layer;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true)){r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.allowOcclusionWhenDynamic=false;}
        return go;
    }
    public static Color Accent(Color baseColor,int number){
        // Driver-specific original helmet pattern; not an official paint reproduction.
        float hue,sat,val;Color.RGBToHSV(baseColor,out hue,out sat,out val);
        return Color.HSVToRGB(Mathf.Repeat(hue+.17f+.11f*(number%5),1),.62f,.95f);
    }
    public static void Paint(Transform root,Color primary,Color accent){
        var block=new MaterialPropertyBlock();
        foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i];if(!m)continue;
                Color c;if(m.name.StartsWith("team_shell",StringComparison.OrdinalIgnoreCase)||m.name.StartsWith("team_suit",StringComparison.OrdinalIgnoreCase))c=primary;
                else if(m.name.StartsWith("team_accent",StringComparison.OrdinalIgnoreCase))c=accent;
                else continue;
                block.Clear();block.SetColor("_Color",c);block.SetColor("_BaseColor",c);block.SetColor("baseColorFactor",c);r.SetPropertyBlock(block,i);
            }
        }
    }
    public static Vector3 HelmetAnchor(string model,float ground){
        // Cockpit seating region measured on the five existing licensed source
        // chassis. Derivatives retain the base cockpit and wheelbase.
        switch(ChassisCatalog.MarkingModel(model)){
            case "mcl40_active":return new Vector3(0,ground+.755f,-.13f);
            case "sf26_active":return new Vector3(0,ground+.79f,-.08f);
            case "w17_active":return new Vector3(0,ground+.73f,-.13f);
            case "rb22_active":return new Vector3(0,ground+.75f,-.07f);
            default:return new Vector3(0,ground+.76f,-.12f);
        }
    }
}
public sealed class PitMechanicRig {
    public readonly Transform root,hips,head,upperL,upperR,elbowL,elbowR,thighL,thighR,shinL,shinR;
    public Transform Gun {get;private set;}
    public PitMechanicRig(Transform parent,bool armed,string assetKey="pit_mechanic"){
        string key=Resources.Load<GameObject>("Gridforge/"+assetKey)?assetKey:"pit_mechanic";
        root=PitVisualArt.Spawn(key,parent).transform;
        hips=PitVisualArt.Find(root,"hips");head=PitVisualArt.Find(root,"crew_head");
        upperL=PitVisualArt.Find(root,"upper_L");upperR=PitVisualArt.Find(root,"upper_R");
        elbowL=PitVisualArt.Find(root,"elbow_L");elbowR=PitVisualArt.Find(root,"elbow_R");
        thighL=PitVisualArt.Find(root,"thigh_L");thighR=PitVisualArt.Find(root,"thigh_R");
        shinL=PitVisualArt.Find(root,"shin_L");shinR=PitVisualArt.Find(root,"shin_R");
        if(armed){Gun=PitVisualArt.Spawn("pit_equipment",elbowR,"wheel_gun").transform;Gun.localPosition=new Vector3(0,-.25f,.045f);}
    }
    public void Paint(Color color)=>PitVisualArt.Paint(root,color,Color.Lerp(color,Color.white,.60f));
    public void Pose(float work,float phase,Vector3 target,bool tool){
        float crouch=Mathf.Clamp01(work);
        hips.localPosition=new Vector3(0,.866f-.27f*crouch,0);
        hips.localRotation=Quaternion.Euler(8*crouch,0,0);
        thighL.localRotation=Quaternion.Euler(-52*crouch,0,-8*crouch);thighR.localRotation=Quaternion.Euler(-63*crouch,0,8*crouch);
        shinL.localRotation=Quaternion.Euler(96*crouch,0,0);shinR.localRotation=Quaternion.Euler(111*crouch,0,0);
        float idle=(float)Math.Sin(phase*2.2f);
        upperL.localRotation=Quaternion.Euler(-48*crouch+idle*3,0,12+9*crouch);
        upperR.localRotation=Quaternion.Euler(-61*crouch-idle*3,0,-12-9*crouch);
        elbowL.localRotation=Quaternion.Euler(-43*crouch,0,0);
        elbowR.localRotation=Quaternion.Euler(-34*crouch,0,0);
        head.localRotation=Quaternion.Euler(8*crouch,-6+idle*5,0);
        if(Gun){Gun.gameObject.SetActive(tool);if(tool&&(target-Gun.position).sqrMagnitude>.001f)Gun.rotation=Quaternion.LookRotation(target-Gun.position,root.up);}
    }
}
/// <summary>One pooled service squad for the viewed pit stop. Aligns to the
/// actual stopped chassis, never a guessed track station or wheel position.</summary>
public sealed class PitServiceVisual {
    readonly Transform root;
    readonly PitMechanicRig[] mechanics=new PitMechanicRig[4];
    readonly Transform[] spares=new Transform[4],jacks=new Transform[2],handles=new Transform[2];
    int driver=-1;Color tint;readonly PitMechanicRig[] wingCrew=new PitMechanicRig[2];readonly Transform spareWing;
    public bool Active=>root.gameObject.activeSelf;
    public int CrewCount=>mechanics.Length;
    public PitServiceVisual(Transform parent){
        root=new GameObject("Original animated pit service squad").transform;root.SetParent(parent,false);
        for(int i=0;i<4;i++){mechanics[i]=new PitMechanicRig(root,true);spares[i]=PitVisualArt.Spawn("pit_equipment",root,"service_tyre").transform;}
        for(int i=0;i<2;i++){jacks[i]=PitVisualArt.Spawn("pit_equipment",root,"service_jack").transform;handles[i]=PitVisualArt.Find(jacks[i],"jack_handle");}
        for(int k=0;k<2;k++)wingCrew[k]=new PitMechanicRig(root,false);
        spareWing=new GameObject("Replacement front wing").transform;spareWing.SetParent(root,false);
        // A replica of the functional wing silhouette, not a separate tyre asset.
        for(int k=0;k<3;k++){
            var blade=GameObject.CreatePrimitive(PrimitiveType.Cube);blade.name="Replacement wing element";blade.transform.SetParent(spareWing,false);
            blade.transform.localPosition=new Vector3(0,k*.055f,k*.055f);blade.transform.localScale=new Vector3(1.83f-k*.09f,.045f,.26f);var collider=blade.GetComponent<Collider>();if(collider){if(Application.isPlaying)UnityEngine.Object.Destroy(collider);else UnityEngine.Object.DestroyImmediate(collider);}
            var renderer=blade.GetComponent<MeshRenderer>();renderer.sharedMaterial=Resources.Load<Material>("Gridforge/RoadMaterial");var block=new MaterialPropertyBlock();block.SetColor("_Color",new Color(.055f,.06f,.07f));block.SetColor("_BaseColor",new Color(.055f,.06f,.07f));renderer.SetPropertyBlock(block);
        }
        root.gameObject.SetActive(false);
    }
    public void Hide(){if(root.gameObject.activeSelf)root.gameObject.SetActive(false);driver=-1;}
    public void Update(RaceSim race,int focus,VehicleRig[] rigs,float alpha){
        if(focus<0||focus>=rigs.Length){Hide();return;}
        var c=race.cars[focus];var rig=rigs[focus];
        if(c.pit!=3||c.pitDuration<=0||!rig.root.gameObject.activeSelf||Mathf.Abs(c.lane-race.track.PitServiceLane(c.d,race.track.PitBox(race.roster.tuning,focus/2,race.roster.teamCount())))>.55f){Hide();return;}
        if(driver!=focus){driver=focus;ColorUtility.TryParseHtmlString("#"+race.roster.slotTeam(focus/2).color,out tint);foreach(var m in mechanics)m.Paint(tint);foreach(var m in wingCrew)m.Paint(tint);}
        root.gameObject.SetActive(true);root.SetPositionAndRotation(rig.root.position,Quaternion.Euler(0,rig.root.eulerAngles.y,0));
        float p=PitServiceMotion.Progress(c.stopTime,c.pitDuration);
        bool repair=CrashDamage.NeedsWing(c);float tyreProgress=repair?Mathf.Clamp01(p/.44f):p;var s=PitServiceMotion.At(tyreProgress);
        float wingProgress=repair?Mathf.InverseLerp(.37f,.90f,p):0;
        for(int k=0;k<2;k++){
            var m=wingCrew[k];m.root.gameObject.SetActive(repair);
            if(repair){float sign=k==0?-1:1;float reach=Track.Smooth01(wingProgress);
                m.root.localPosition=new Vector3(sign*Mathf.Lerp(1.65f,.69f,reach),rig.groundBind,rig.bodyLength*.5f+.55f);
                m.root.localRotation=Quaternion.Euler(0,sign*-113,0);
                m.Pose(Mathf.Sin(Mathf.PI*wingProgress),p*6,rig.root.position+rig.root.forward*2.4f,false);
            }
        }
        spareWing.gameObject.SetActive(repair&&p<.89f);
        if(repair){spareWing.localPosition=new Vector3(Mathf.Lerp(1.4f,0,wingProgress),rig.groundBind+Mathf.Lerp(.86f,.21f,wingProgress),rig.bodyLength*.5f-.21f+Mathf.Lerp(.7f,0,wingProgress));spareWing.localRotation=Quaternion.Euler(0,Mathf.Lerp(65,0,wingProgress),0);}
        for(int k=0;k<4;k++){
            var w=rig.wheels[k];Vector3 hub=root.InverseTransformPoint(w.steer.position);float side=Mathf.Sign(hub.x);
            float reach=Mathf.Lerp(1.42f,.77f,s.approach*(1-s.clear));
            var m=mechanics[k];m.root.localPosition=new Vector3(hub.x+side*reach,rig.groundBind,hub.z+(k%2==0?.05f:-.05f));
            m.root.localRotation=Quaternion.Euler(0,-side*90,0);
            m.Pose(s.lift,p*7+k,w.steer.position,s.work>.06f);
            var tyre=spares[k];tyre.gameObject.SetActive(s.swap<.91f);
            tyre.localPosition=new Vector3(hub.x+side*Mathf.Lerp(1.08f,.32f,s.swap),rig.groundBind+w.radius,hub.z-.46f*(1-s.swap));
            tyre.localRotation=Quaternion.Euler(0,15*side*(1-s.swap),0);
        }
        for(int k=0;k<2;k++){
            float sign=k==0?1:-1;
            jacks[k].localPosition=new Vector3(0,rig.groundBind,sign*(rig.bodyLength*.5f+.24f+.52f*(1-s.approach+s.clear)));
            jacks[k].localRotation=Quaternion.Euler(0,k==0?180:0,0);
            handles[k].localRotation=Quaternion.Euler(-19*s.lift,0,0);
        }
    }
}
}
