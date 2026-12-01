using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Gridforge.UnityApp {
/// <summary>Original narrow compound bands conforming to actual source tyre sidewalls.
/// One tiny shared mesh per chassis wheel, no overlapping flat decals or textures.</summary>
public static class WheelMarkings {
    [Serializable] sealed class Profile { public string name;public float[] vertices; }
    [Serializable] sealed class Model {public string model;public Profile[] wheels;}
    [Serializable] sealed class Catalogue {public Model[] models;}
    static Catalogue data;
    static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
    static Material material;
    public static MeshRenderer Attach(string model,Transform sourceWheel){
        if(data==null){var asset=Resources.Load<TextAsset>("Gridforge/wheel-markings");if(!asset)throw new InvalidOperationException("Missing wheel compound atlas");data=JsonUtility.FromJson<Catalogue>(asset.text);}
        string key=model+"/"+sourceWheel.name;
        if(!meshes.TryGetValue(key,out var mesh)){
            Model m=Array.Find(data.models,x=>x.model==model);
            Profile p=m==null?null:Array.Find(m.wheels,x=>x.name==sourceWheel.name);
            if(p==null||p.vertices.Length!=96*2*3)throw new InvalidOperationException("Missing fitted wheel "+key);
            int n=p.vertices.Length/3;var v=new Vector3[n];var normals=new Vector3[n];var tri=new int[n*3];
            for(int i=0;i<n;i++){v[i]=new Vector3(p.vertices[i*3],p.vertices[i*3+1],p.vertices[i*3+2]);normals[i]=Vector3.right*Mathf.Sign(v[i].x);}
            for(int i=0;i<n/2;i++){
                int a=i*2,b=(a+2)%n,c=b+1,d=a+1,j=i*6;
                if(Vector3.Dot(Vector3.Cross(v[b]-v[a],v[c]-v[a]),normals[a])<0){tri[j]=a;tri[j+1]=c;tri[j+2]=b;tri[j+3]=a;tri[j+4]=d;tri[j+5]=c;}
                else{tri[j]=a;tri[j+1]=b;tri[j+2]=c;tri[j+3]=a;tri[j+4]=c;tri[j+5]=d;}
            }
            mesh=new Mesh{name=key+" fitted compound band"};mesh.vertices=v;mesh.normals=normals;mesh.triangles=tri;mesh.RecalculateBounds();meshes[key]=mesh;
        }
        if(!material){var source=Resources.Load<Material>("Gridforge/TyreBand");if(!source)throw new InvalidOperationException("Missing tyre band shader material");material=source;}
        var obj=new GameObject("Compound sidewall band");obj.transform.SetParent(sourceWheel,false);obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return r;
    }
}
}
