using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Gridforge.UnityApp {
/// <summary>Original narrow compound bands conforming to actual source tyre sidewalls.
/// One tiny shared mesh per chassis wheel, no overlapping flat decals or textures.</summary>
public static class WheelMarkings {
    [Serializable] sealed class Profile { public string name;public float[] vertices,inter,wet,sidewall;public float radius; }
    [Serializable] sealed class Model {public string model;public Profile[] wheels;}
    [Serializable] sealed class Catalogue {public Model[] models;}
    static Catalogue data;
    static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
    static Material material,sidewallMaterial;
    static Profile Get(string model,string wheel){
        if(data==null){var asset=Resources.Load<TextAsset>("Gridforge/wheel-markings");if(!asset)throw new InvalidOperationException("Missing wheel compound atlas");data=JsonUtility.FromJson<Catalogue>(asset.text);}
        var m=Array.Find(data.models,x=>x.model==model);return m==null?null:Array.Find(m.wheels,x=>x.name==wheel);
    }
    public static float Radius(string model,string wheel)=>Get(model,wheel).radius;
    public static MeshRenderer AttachTread(string model,Transform wheel,bool wet){
        var p=Get(model,wheel.name);var points=wet?p.wet:p.inter;string key=model+"/"+wheel.name+(wet?"/wet":"/inter");
        if(points==null||points.Length<36)throw new InvalidOperationException("Missing fitted compound groove "+key);
        if(!meshes.TryGetValue(key,out var mesh)){
            int n=points.Length/3;var v=new Vector3[n];var normals=new Vector3[n];var t=new int[n];
            for(int i=0;i<n;i++){v[i]=new Vector3(points[i*3],points[i*3+1],points[i*3+2]);normals[i]=new Vector3(0,v[i].y,v[i].z).normalized;t[i]=i;}
            mesh=new Mesh{name=key};mesh.vertices=v;mesh.normals=normals;mesh.triangles=t;mesh.RecalculateBounds();meshes[key]=mesh;
        }
        if(!material)material=Resources.Load<Material>("Gridforge/TyreBand");
        var obj=new GameObject(wet?"Full wet groove channels":"Intermediate groove channels");obj.transform.SetParent(wheel,false);obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        var block=new MaterialPropertyBlock();block.SetColor("_Color",new Color(.009f,.011f,.014f));r.SetPropertyBlock(block);r.enabled=false;return r;
    }
    // Print on the original opaque rubber submesh, not another geometry layer.
    public static (MeshRenderer renderer,int slot) BindRubber(Transform sourceWheel){
        if(!sidewallMaterial){sidewallMaterial=Resources.Load<Material>("Gridforge/TyreSidewall");if(!sidewallMaterial)throw new InvalidOperationException("Tyre print material missing");}
        foreach(var r in sourceWheel.GetComponentsInChildren<MeshRenderer>(true)){
            var materials=r.sharedMaterials;
            for(int i=0;i<materials.Length;i++)if(materials[i]&&materials[i].name.IndexOf("rubber",StringComparison.OrdinalIgnoreCase)>=0){
                materials[i]=sidewallMaterial;r.sharedMaterials=materials;return (r,i);
            }
        }
        throw new InvalidOperationException("No actual rubber material on "+sourceWheel.name);
    }
}
}
