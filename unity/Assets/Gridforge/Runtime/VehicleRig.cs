using System;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
/// <summary>Preserves imported mesh bind poses. Independent kingpin, hub roll and suspension
/// pivots eliminate compound animation in arbitrary imported mesh coordinates.</summary>
public sealed class VehicleRig {
    public readonly Transform root;
    public sealed class Wheel {
        public Transform steer,spin,mesh;public Vector3 bindPosition;public float radius,angle;
    }
    public readonly Wheel[] wheels=new Wheel[4];
    public Transform front,rear;Quaternion frontBase,rearBase;
    public readonly float wheelbase,halfTrack,groundBind;
    public VehicleRig(GameObject prefab,Transform parent,string name){
        root=new GameObject(name).transform;root.SetParent(parent,false);
        var imported=UnityEngine.Object.Instantiate(prefab,root);imported.name="Preserved source model";
        var nodes=imported.GetComponentsInChildren<Transform>(true);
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
                float radius=Mathf.Max(bounds.extents.y,bounds.extents.z);
                if(radius<.15f||radius>.8f)throw new InvalidOperationException("Wheel radius invalid "+n.name+" "+radius);
                var steer=new GameObject(n.name+" steering").transform;steer.SetParent(root,false);steer.localPosition=hub;
                var spin=new GameObject(n.name+" rolling").transform;spin.SetParent(steer,false);
                n.SetParent(spin,true);
                wheels[k]=new Wheel{steer=steer,spin=spin,mesh=n,bindPosition=hub,radius=radius};
            }else if(n.name=="front_flap"){front=n;frontBase=n.localRotation;}
            else if(n.name=="rear_flap"){rear=n;rearBase=n.localRotation;}
        }
        for(int k=0;k<4;k++)if(wheels[k]==null)throw new InvalidOperationException("Missing independent wheel "+k+" on "+prefab.name);
        float f=(wheels[0].bindPosition.z+wheels[1].bindPosition.z)*.5f,r=(wheels[2].bindPosition.z+wheels[3].bindPosition.z)*.5f;
        wheelbase=Mathf.Abs(f-r);halfTrack=Mathf.Abs(wheels[0].bindPosition.x-wheels[1].bindPosition.x)*.5f;
        groundBind=0;for(int k=0;k<4;k++)groundBind+=(wheels[k].bindPosition.y-wheels[k].radius)*.25f;
        if(wheelbase<1.8f||wheelbase>4.5f||halfTrack<.4f||halfTrack>1.2f)throw new InvalidOperationException("Car axle geometry invalid: "+prefab.name);
    }
    static Color Hex(string code){ColorUtility.TryParseHtmlString("#"+code,out var c);return c;}
    public void Paint(Color color,string teamId=""){
        // Separate the authored primary/secondary/accent surfaces; no default blue wings left on every team.
        Color primary=color,secondary=Hex("20262E"),accent=Color.Lerp(color,Color.white,.22f);
        switch(teamId){
            case "team-mclaren":primary=Hex("EC790C");secondary=Hex("161C24");accent=Hex("F2B24A");break;
            case "team-ferrari":primary=Hex("D31524");secondary=Hex("171B20");accent=Hex("F3F0EA");break;
            case "team-red-bull-racing":primary=Hex("132241");secondary=Hex("172237");accent=Hex("E69C2C");break;
            case "team-mercedes":primary=Hex("9AA5AC");secondary=Hex("182129");accent=Hex("22C7B5");break;
            case "team-aston-martin":primary=Hex("086B57");secondary=Hex("172925");accent=Hex("CADB34");break;
            case "team-alpine":primary=Hex("2464AD");secondary=Hex("1B2540");accent=Hex("E696C9");break;
            case "team-racing-bulls":primary=Hex("E6E8EE");secondary=Hex("253D88");accent=Hex("648BDD");break;
            case "team-haas":primary=Hex("E5E5E3");secondary=Hex("191C22");accent=Hex("D13C41");break;
            case "team-williams":primary=Hex("184E9B");secondary=Hex("152B55");accent=Hex("65B7E8");break;
            case "team-audi":primary=Hex("B4B9C0");secondary=Hex("24262B");accent=Hex("EB4B3A");break;
            case "team-cadillac":primary=Hex("292C31");secondary=Hex("E0DDD1");accent=Hex("B6A16B");break;
        }
        var block=new MaterialPropertyBlock();
        foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)){
            var ms=renderer.sharedMaterials;
            for(int j=0;j<ms.Length;j++)if(ms[j]){
                string name=ms[j].name;Color c;
                if(name.IndexOf("paint_primary",StringComparison.OrdinalIgnoreCase)>=0)c=primary;
                else if(name.IndexOf("paint_secondary",StringComparison.OrdinalIgnoreCase)>=0)c=secondary;
                else if(name.IndexOf("paint_accent",StringComparison.OrdinalIgnoreCase)>=0)c=accent;
                else continue;
                block.Clear();block.SetColor("_BaseColor",c);block.SetColor("_Color",c);block.SetColor("baseColorFactor",c);renderer.SetPropertyBlock(block,j);
            }
        }
    }
    public void SetWheelPose(int k,float steerDegrees,float rollingDegrees,float suspension){
        var w=wheels[k];w.steer.localPosition=w.bindPosition+Vector3.up*Mathf.Clamp(suspension,-.075f,.075f);
        w.steer.localRotation=Quaternion.AngleAxis(k<2?steerDegrees:0,Vector3.up);
        w.spin.localRotation=Quaternion.AngleAxis(rollingDegrees,Vector3.right);
    }
    public void SetAero(float wing){
        if(front)front.localRotation=frontBase*Quaternion.AngleAxis(-16*wing,Vector3.right);
        if(rear)rear.localRotation=rearBase*Quaternion.AngleAxis(-31*wing,Vector3.right);
    }
}
}
