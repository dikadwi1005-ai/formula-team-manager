using System;
using System.Collections.Generic;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
/// <summary>Preserves imported mesh bind poses. Independent kingpin, hub roll and suspension
/// pivots eliminate compound animation in arbitrary imported mesh coordinates.</summary>
public sealed class VehicleRig {
    public readonly Transform root;
    public readonly GameObject SourcePrefab;
    public sealed class Wheel {
        public Transform steer,spin,mesh;public MeshRenderer compoundBand,interTread,wetTread,sidewall;public Vector3 bindPosition;public float radius,angle,nominalRadius,outerSign;public int rubberSlot;public Matrix4x4 rubberToWheel;
    }
    public readonly Wheel[] wheels=new Wheel[4];int compound=-1;readonly MaterialPropertyBlock printBlock=new MaterialPropertyBlock();float printBlur=-1;
    public Transform front,rear,rearSecondary,rearAssembly,secondaryFlipAssembly;readonly ArticulationProfile profile;Vector3 cockpitAxis;
    string teamId="",aeroVenue="";int aeroSession=-1;public VehicleLights lights;public bool InvertedAero=>CarVisualRules.Rotating(teamId,aeroVenue,aeroSession)&&Mathf.Abs(profile.flipAngle)>90;public float RearAngle=>InvertedAero?profile.flipAngle:profile.rearAngle;
    public void SetAeroPackage(string venue,int session){aeroVenue=venue;aeroSession=session;}
    readonly List<(Renderer renderer,int slot)> mirrors=new List<(Renderer,int)>();readonly MaterialPropertyBlock mirrorBlock=new MaterialPropertyBlock();
    public int MirrorCount=>mirrors.Count;
    public readonly float wheelbase,halfTrack,groundBind,bodyLength,bodyWidth,rearAxleZ;
    public VehicleRig(GameObject prefab,Transform parent,string name,string modelKey){
        helmetModel=modelKey;profile=ArticulationProfile.ForModel(modelKey);SourcePrefab=prefab;root=new GameObject(name).transform;
        root.position=Vector3.zero;root.rotation=Quaternion.identity;root.localScale=Vector3.one;
        var imported=UnityEngine.Object.Instantiate(prefab,root);imported.name="Preserved source model";
        var nodes=imported.GetComponentsInChildren<Transform>(true);
        Transform fl=null,fr=null,rl=null,rr=null;
        foreach(var n in nodes){if(n.name=="wheel_FL")fl=n;else if(n.name=="wheel_FR")fr=n;else if(n.name=="wheel_RL")rl=n;else if(n.name=="wheel_RR")rr=n;}
        if(fl&&fr&&rl&&rr){
            float frontZ=(root.InverseTransformPoint(fl.position).z+root.InverseTransformPoint(fr.position).z)*.5f;
            float rearZ=(root.InverseTransformPoint(rl.position).z+root.InverseTransformPoint(rr.position).z)*.5f;
            // Both source model families have the same metric frame before wheel pivots are built.
            if(frontZ<rearZ)imported.transform.localRotation=Quaternion.Euler(0,180,0)*imported.transform.localRotation;
            float wb=Mathf.Abs(frontZ-rearZ);
            if(wb>1.7f&&wb<5f&&Mathf.Abs(wb-3.38f)>.005f)imported.transform.localScale*=3.38f/wb;
            Bounds bounds=CombinedBounds(imported);
            if(bounds.size.x>.5f&&bounds.size.x<3.5f&&Mathf.Abs(bounds.size.x-1.90f)>.005f){
                Vector3 scale=imported.transform.localScale;scale.x*=1.90f/bounds.size.x;imported.transform.localScale=scale;
            }
            bounds=CombinedBounds(imported);
            Vector3 mid=root.InverseTransformPoint(bounds.center);imported.transform.localPosition-=new Vector3(mid.x,0,mid.z);
        }
        Bounds extent=CombinedBounds(imported);bodyLength=extent.size.z;bodyWidth=extent.size.x;
        foreach(var n in nodes){
            int k=Array.IndexOf(new[]{"wheel_FL","wheel_FR","wheel_RL","wheel_RR"},n.name);
            if(k>=0){
                if(wheels[k]!=null)throw new InvalidOperationException("Duplicate wheel "+n.name);
                // Mesh bounds in world space while the rig is still at its authored bind pose.
                var rs=n.GetComponentsInChildren<Renderer>(true);
                if(rs.Length==0)throw new InvalidOperationException("Wheel geometry missing "+n.name);
                Bounds bounds=rs[0].bounds;for(int z=1;z<rs.Length;z++)bounds.Encapsulate(rs[z].bounds);
                Vector3 hub=root.InverseTransformPoint(n.position);
                // Y/Z extents are the radial dimensions; use the actual tyre, not guessed .34m size.
                string tyreModel=ChassisCatalog.MarkingModel(modelKey);
                float radius=WheelMarkings.Radius(tyreModel,n.name)*Mathf.Abs(n.lossyScale.y);
                if(radius<.15f||radius>.8f)throw new InvalidOperationException("Wheel radius invalid "+n.name+" "+radius);
                var steer=new GameObject(n.name+" steering").transform;steer.SetParent(root,false);steer.localPosition=hub;
                var spin=new GameObject(n.name+" rolling").transform;spin.SetParent(steer,false);
                n.SetParent(spin,true);n.localPosition=Vector3.zero;
                // Keep the roll plane circular even if the source importer rescales axes.
                var scale=n.localScale;float radial=(Mathf.Abs(scale.y)+Mathf.Abs(scale.z))*.5f;
                n.localScale=new Vector3(scale.x,radial*Mathf.Sign(scale.y),radial*Mathf.Sign(scale.z));
                radius=WheelMarkings.Radius(tyreModel,n.name)*radial;
                var print=WheelMarkings.BindRubber(n);
                var sidewall=print.renderer;
                float sign=Mathf.Sign(n.InverseTransformDirection(root.right*Mathf.Sign(hub.x)).x);
                wheels[k]=new Wheel{steer=steer,spin=spin,mesh=n,bindPosition=hub,radius=radius,nominalRadius=WheelMarkings.Radius(tyreModel,n.name),outerSign=sign,rubberSlot=print.slot,rubberToWheel=n.worldToLocalMatrix*sidewall.localToWorldMatrix,compoundBand=sidewall,sidewall=sidewall,interTread=WheelMarkings.AttachTread(tyreModel,n,false),wetTread=WheelMarkings.AttachTread(tyreModel,n,true)};
            }else if(n.name=="cockpit_wheel"){CockpitWheel=n;}
            else if(n.name=="front_flap"){front=n;}
            else if(n.name=="rear_flap"){rear=n;}else if(n.name=="rear_secondary"){rearSecondary=n;}
        }
        for(int k=0;k<4;k++)if(wheels[k]==null)throw new InvalidOperationException("Missing independent wheel "+k+" on "+prefab.name);
        float f=(wheels[0].bindPosition.z+wheels[1].bindPosition.z)*.5f,r=(wheels[2].bindPosition.z+wheels[3].bindPosition.z)*.5f;
        rearAxleZ=r;wheelbase=Mathf.Abs(f-r);halfTrack=Mathf.Abs(wheels[0].bindPosition.x-wheels[1].bindPosition.x)*.5f;
        groundBind=0;for(int k=0;k<4;k++)groundBind+=(wheels[k].bindPosition.y-wheels[k].radius)*.25f;
        if(wheelbase<3.25f||wheelbase>3.47f||halfTrack<.4f||halfTrack>1.2f||bodyLength<4.5f||bodyLength>6.2f||bodyWidth<1.7f||bodyWidth>2.1f)throw new InvalidOperationException("Car axle geometry invalid: "+prefab.name);
        if(!front||!rear||!rearSecondary)throw new InvalidOperationException("Three movable aero panels missing: "+modelKey);
        // Bind each actual panel at its measured, fixed axis. The alternate
        // inversion axes are independent parents, all neutral meshes unchanged.
        front=Hinge(front,profile.frontPivot,root,"Front flap shaft");
        rearAssembly=Hinge(rear,profile.flipPivot,root,"Upper inversion shaft");
        rear=Hinge(rear,profile.rearPivot,rearAssembly,"Upper conventional shaft");
        secondaryFlipAssembly=Hinge(rearSecondary,profile.flipSecondaryPivot,root,"Middle inversion shaft");
        rearSecondary=Hinge(rearSecondary,profile.secondaryPivot,secondaryFlipAssembly,"Middle conventional shaft");
        if(!CockpitWheel)throw new InvalidOperationException("Cockpit steering mesh missing "+modelKey);
        cockpitAxis=root.InverseTransformDirection(CockpitWheel.TransformDirection(ArticulationProfile.V(profile.cockpitAxis))).normalized;
        CockpitWheel=Hinge(CockpitWheel,profile.cockpitPivot,root,"Cockpit steering shaft");
        // No LOD-based chassis part removal or dynamic renderer occlusion decisions.
        foreach(var lod in imported.GetComponentsInChildren<LODGroup>(true))lod.ForceLOD(0);
        var glass=Resources.Load<Material>("Gridforge/MirrorGlass");
        foreach(var r0 in root.GetComponentsInChildren<Renderer>(true)){
            r0.allowOcclusionWhenDynamic=false;r0.receiveShadows=false;
            var ms=r0.sharedMaterials;bool changed=false;
            for(int j=0;j<ms.Length;j++)if(ms[j]&&ms[j].name.IndexOf("mirror",StringComparison.OrdinalIgnoreCase)>=0&&glass){ms[j]=glass;mirrors.Add((r0,j));changed=true;}
            if(changed)r0.sharedMaterials=ms;
        }
        lights=new VehicleLights(root);
        SetCompound(1);
        if(parent)root.SetParent(parent,false);
    }
    static Transform Hinge(Transform geometry,float[] pivot,Transform parent,string name){
        Vector3 position=geometry.TransformPoint(ArticulationProfile.V(pivot));
        var shaft=new GameObject(name).transform;shaft.SetParent(parent,false);shaft.position=position;
        geometry.SetParent(shaft,true);return shaft;
    }
    static Bounds CombinedBounds(GameObject obj){
        var rs=obj.GetComponentsInChildren<Renderer>(true);
        if(rs.Length==0)throw new InvalidOperationException("Source car has no render geometry");
        Bounds b=rs[0].bounds;for(int i=1;i<rs.Length;i++)b.Encapsulate(rs[i].bounds);return b;
    }
    static Color Hex(string code){ColorUtility.TryParseHtmlString("#"+code,out var c);return c;}
    public int LiverySurfaceCount {get;private set;}
    public Transform DriverHelmet {get;private set;}
    string helmetModel;public Transform CockpitWheel {get;private set;}
    bool IsStaticBody(Transform t){
        while(t&&t!=root){if(t.name=="body")return true;t=t.parent;}
        return false;
    }
    public void Paint(Color color,string teamId="",int number=0){
        this.teamId=teamId;
        // Separate the authored primary/secondary/accent surfaces; no default blue wings left on every team.
        Color primary=color,secondary=Hex("20262E"),accent=Color.Lerp(color,Color.white,.22f);
        switch(teamId){
            case "team-mclaren":primary=Hex("FF8000");secondary=Hex("12151B");accent=Hex("00C8E6");break;
            case "team-ferrari":primary=Hex("E8002D");secondary=Hex("14171C");accent=Hex("FFF200");break;
            case "team-red-bull-racing":primary=Hex("0F1E3F");secondary=Hex("121A2E");accent=Hex("F7C600");break;
            case "team-mercedes":primary=Hex("C4CCD2");secondary=Hex("12171D");accent=Hex("00D2BE");break;
            case "team-aston-martin":primary=Hex("006B54");secondary=Hex("101D1A");accent=Hex("CEDC00");break;
            case "team-alpine":primary=Hex("0066CC");secondary=Hex("141B2B");accent=Hex("F363B9");break;
            case "team-racing-bulls":primary=Hex("F2F4F8");secondary=Hex("1B3898");accent=Hex("E31C25");break;
            case "team-haas":primary=Hex("F0F1F3");secondary=Hex("16181D");accent=Hex("E6002B");break;
            case "team-williams":primary=Hex("005AFF");secondary=Hex("0E192E");accent=Hex("38C6F4");break;
            case "team-audi":primary=Hex("C8CDD4");secondary=Hex("17191E");accent=Hex("FF2A1F");break;
            case "team-cadillac":primary=Hex("16181E");secondary=Hex("D9DCE2");accent=Hex("D4AF37");break;
        }
        ApplyPaint(primary,secondary,accent,teamId,number);
    }
    public void PaintCustom(Color primary,Color secondary,Color accent,int number=1,string layoutTeamId=""){
        this.teamId=layoutTeamId??"";
        ApplyPaint(primary,secondary,accent,this.teamId,number);
    }
    void ApplyPaint(Color primary,Color secondary,Color accent,string teamId,int number){
        var block=new MaterialPropertyBlock();
        var livery=Resources.Load<Material>("Gridforge/LiveryPaint");
        if(!livery)throw new InvalidOperationException("Original livery coat material missing");
        var layout=LiveryDesign.ForTeam(teamId);
        var placement=RaceNumberPlacement.ForModel(helmetModel);
        LiverySurfaceCount=0;
        foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)){
            var ms=renderer.sharedMaterials;
            bool fixedBody=IsStaticBody(renderer.transform),changed=false;
            if(fixedBody)for(int j=0;j<ms.Length;j++)if(ms[j]&&ms[j].name.IndexOf("paint_primary",StringComparison.OrdinalIgnoreCase)>=0){ms[j]=livery;changed=true;}
            if(changed)renderer.sharedMaterials=ms;
            for(int j=0;j<ms.Length;j++)if(ms[j]){
                string name=ms[j].name;Color c;
                bool primarySurface=name.IndexOf("paint_primary",StringComparison.OrdinalIgnoreCase)>=0||ms[j]==livery;
                if(primarySurface)c=primary;
                else if(name.IndexOf("paint_secondary",StringComparison.OrdinalIgnoreCase)>=0)c=secondary;
                else if(name.IndexOf("paint_accent",StringComparison.OrdinalIgnoreCase)>=0)c=accent;
                else if(name.IndexOf("wheel_metal",StringComparison.OrdinalIgnoreCase)>=0)c=RimColor(teamId);
                else continue;
                block.Clear();block.SetColor("_BaseColor",c);block.SetColor("_Color",c);block.SetColor("baseColorFactor",c);
                if(ms[j]==livery&&fixedBody){
                    LiverySurfaceCount++;
                    block.SetMatrix("_PaintToCar",root.worldToLocalMatrix*renderer.localToWorldMatrix);
                    block.SetVector("_CarShape",new Vector4(bodyWidth*.5f,bodyLength*.5f,groundBind,0));
                    block.SetVector("_PaintLayout",new Vector4(layout.Edge,layout.Sweep,layout.Curve,layout.Stripe));
                    block.SetVector("_PaintExtra",new Vector4(layout.Spine,layout.Tail,layout.NoseBand,layout.SideSlash));
                    block.SetColor("_SecondaryColor",secondary);block.SetColor("_AccentColor",accent);
                    // Pick against the actual centre paint, not merely the team base.
                    float centerValue=layout.Spine>0?Mathf.Max(primary.grayscale,accent.grayscale):primary.grayscale;
                    block.SetColor("_NumberColor",centerValue>.43f?Hex("111820"):Hex("F2F3F4"));
                    block.SetFloat("_RaceNumber",Mathf.Clamp(number,0,99));
                    block.SetVector("_NumberTop",placement.Bounds);block.SetVector("_NumberHeight",placement.Height);
                }
                renderer.SetPropertyBlock(block,j);
            }
        }
        if(LiverySurfaceCount==0)throw new InvalidOperationException("Static chassis paint surface not found");
        if(!DriverHelmet){
            DriverHelmet=PitVisualArt.Spawn("driver_helmet",root).transform;
            DriverHelmet.localPosition=PitVisualArt.HelmetAnchor(helmetModel,groundBind);
        }
        var helmetColor=number%2==0?Color.Lerp(primary,Color.white,.27f):primary;
        PitVisualArt.Paint(DriverHelmet,helmetColor,PitVisualArt.Accent(primary,number));
    }
    public void SetDriverLook(float steering,float load){if(CockpitWheel)CockpitWheel.localRotation=Quaternion.AngleAxis(Mathf.Clamp(-steering*2.4f,-80,80),cockpitAxis);if(DriverHelmet)DriverHelmet.localRotation=Quaternion.Euler(Mathf.Clamp(load,-1,1)*4,Mathf.Clamp(steering*.38f,-12,12),Mathf.Clamp(-steering*.12f,-4,4));}
    static Color RimColor(string id){
        // High-contrast forged BBS/OZ magnesium alloy finishes matching real F1 team wheels.
        switch(id){
            case "team-ferrari":return Hex("CFAF62");
            case "team-mercedes":return Hex("D0DAE4");
            case "team-red-bull-racing":return Hex("707E94");
            case "team-mclaren":return Hex("848D98");
            case "team-audi":return Hex("C8CFD8");
            case "team-haas":return Hex("B4BCC6");
            case "team-cadillac":return Hex("D8BC68");
            case "team-williams":return Hex("A0B2CA");
            case "team-alpine":return Hex("9EB2CC");
            case "team-racing-bulls":return Hex("F0F3F8");
            case "team-aston-martin":return Hex("7C8C84");
            default:return Hex("BAC2CC");
        }
    }
    public void SetMirror(Texture texture,Vector3 forward,Vector3 right){
        mirrorBlock.Clear();mirrorBlock.SetFloat("_LiveWeight",texture?1:0);if(texture)mirrorBlock.SetTexture("_LiveReflection",texture);
        mirrorBlock.SetVector("_RearForward",forward);mirrorBlock.SetVector("_RearRight",right);
        foreach(var m in mirrors)m.renderer.SetPropertyBlock(mirrorBlock,m.slot);
    }
    public void SetCompound(int tyre){
        tyre=Mathf.Clamp(tyre,0,4);if(compound==tyre)return;compound=tyre;
        foreach(var w in wheels){w.interTread.enabled=tyre==3;w.wetTread.enabled=tyre==4;}
        printBlur=-1;SetPrintExposure(0);
    }
    public void SetPrintExposure(float speed){
        float blur=Track.Smooth01((speed-9)/29f);if(Mathf.Abs(blur-printBlur)<.015f)return;printBlur=blur;
        printBlock.Clear();printBlock.SetColor("_Color",Hex(RaceSim.TYRE_COLORS[Mathf.Clamp(compound,0,4)]));printBlock.SetFloat("_Blur",blur);
        foreach(var w in wheels)if(w.sidewall){
            printBlock.SetMatrix("_WheelLocal",w.rubberToWheel);
            printBlock.SetFloat("_Radius",w.nominalRadius);
            printBlock.SetFloat("_OuterSign",w.outerSign);
            w.sidewall.SetPropertyBlock(printBlock,w.rubberSlot);
        }
    }
    public int Compound=>compound;
    public void SetWheelPose(int k,float steerDegrees,float rollingDegrees,float suspension){
        var w=wheels[k];w.steer.localPosition=w.bindPosition+Vector3.up*Mathf.Clamp(suspension,-.075f,.075f);
        w.steer.localRotation=Quaternion.AngleAxis(k<2?Mathf.Clamp(steerDegrees,-32,32):0,Vector3.up);
        w.spin.localRotation=Quaternion.AngleAxis(VehicleMotion.WrapAngle(rollingDegrees),Vector3.right);
    }
    float displayedBody=-1,displayedSide; readonly List<(MeshFilter filter,Mesh source,Mesh clone,Vector3[] bind)> deform=new List<(MeshFilter,Mesh,Mesh,Vector3[])>();
    public void SetDamage(float frontDamage,float rearDamage,float side,bool repaired,float bodyDamage=0){
        front.gameObject.SetActive(frontDamage<.86f);
        if(frontDamage>0)front.localRotation*=Quaternion.Euler(12*frontDamage,6*side*frontDamage,side*18*frontDamage);
        if(rearDamage>0)rearAssembly.localRotation*=Quaternion.Euler(-9*rearDamage,side*12*rearDamage,side*14*rearDamage);
        if(Mathf.Abs(displayedBody-bodyDamage)<.005f&&displayedSide==side)return;
        displayedBody=bodyDamage;displayedSide=side;
        if(bodyDamage<=0){foreach(var item in deform){item.filter.sharedMesh=item.source;ReleaseDamageMesh(item.clone);}deform.Clear();return;}
        if(deform.Count==0){
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true)){
                var mesh=filter.sharedMesh;if(!IsStaticBody(filter.transform)||!mesh||!mesh.isReadable)continue;
                var copy=UnityEngine.Object.Instantiate(mesh);copy.name=mesh.name+" localized impact";
                deform.Add((filter,mesh,copy,mesh.vertices));filter.sharedMesh=copy;
            }
        }
        foreach(var item in deform){
            var vertices=(Vector3[])item.bind.Clone();var map=root.worldToLocalMatrix*item.filter.transform.localToWorldMatrix;var inv=map.inverse;
            for(int i=0;i<vertices.Length;i++){
                var v=map.MultiplyPoint3x4(vertices[i]);
                float sideWeight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.78f,v.x*side));
                float endWeight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(bodyLength*.17f,bodyLength*.49f,Mathf.Abs(v.z)));
                float weight=sideWeight*endWeight*bodyDamage;
                v.x-=side*.13f*weight;v.y-=.055f*weight;v.z-=Mathf.Sign(v.z)*.08f*weight;
                vertices[i]=inv.MultiplyPoint3x4(v);
            }
            item.clone.vertices=vertices;item.clone.RecalculateBounds();
        }
    }
    static void ReleaseDamageMesh(Mesh m){if(!m)return;if(Application.isPlaying)UnityEngine.Object.Destroy(m);else UnityEngine.Object.DestroyImmediate(m);}
    public void DisposeDamage(){foreach(var item in deform){if(item.filter)item.filter.sharedMesh=item.source;if(item.clone)ReleaseDamageMesh(item.clone);}deform.Clear();}
    public void SetAero(float wing){
        bool flip=InvertedAero;int phase=flip?profile.flipPhase:profile.rearPhase;
        float upper=CarVisualRules.WingPhase(wing,phase,true),middle=CarVisualRules.WingPhase(wing,phase,false);
        front.localRotation=Quaternion.AngleAxis(profile.frontAngle*CarVisualRules.AeroProgress(wing),Vector3.right);
        rearAssembly.localRotation=flip?Quaternion.AngleAxis(profile.flipAngle*upper,Vector3.right):Quaternion.identity;
        rear.localRotation=flip?Quaternion.identity:Quaternion.AngleAxis(profile.rearAngle*upper,Vector3.right);
        secondaryFlipAssembly.localRotation=flip?Quaternion.AngleAxis(profile.flipSecondaryAngle*middle,Vector3.right):Quaternion.identity;
        rearSecondary.localRotation=flip?Quaternion.identity:Quaternion.AngleAxis(profile.secondaryAngle*middle,Vector3.right);
    }
}
}
