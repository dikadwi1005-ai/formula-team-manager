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
    // The actual outer-facing rubber triangles, translated outward by just
    // 1.2mm. The shader calculates polar coordinates from the local geometry;
    // no interpolated ring crosses inside a curved tyre or slips at a UV seam.
    public static MeshRenderer AttachSidewall(string model,Transform sourceWheel){
        var p=Get(model,sourceWheel.name);string key=model+"/"+sourceWheel.name+"/surface";
        if(p.sidewall==null||p.sidewall.Length<2000||p.sidewall.Length%9!=0)throw new InvalidOperationException("Missing actual rubber sidewall "+key);
        if(!meshes.TryGetValue(key,out var mesh)){
            int n=p.sidewall.Length/3;var vertices=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var triangles=new int[n];
            for(int i=0;i<n;i++){
                vertices[i]=new Vector3(p.sidewall[i*3],p.sidewall[i*3+1],p.sidewall[i*3+2]);
                uv[i]=new Vector2(vertices[i].y/p.radius,vertices[i].z/p.radius);
                normals[i]=Vector3.right*Mathf.Sign(vertices[i].x);triangles[i]=i;
            }
            mesh=new Mesh{name=key};mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateBounds();meshes[key]=mesh;
        }
        if(!sidewallMaterial){sidewallMaterial=Resources.Load<Material>("Gridforge/TyreSidewall");if(!sidewallMaterial)throw new InvalidOperationException("Tyre print material missing");}
        var obj=new GameObject("Rubber-surface compound ring and lettering");obj.transform.SetParent(sourceWheel,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=sidewallMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return renderer;
    }
}
}
