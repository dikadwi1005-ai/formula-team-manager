using System;
using UnityEngine;
namespace Gridforge.UnityApp {
    public static class RaceNumberPlacement {
        [Serializable] public sealed class Patch {
            public string model;public float x,z,width,length,low,high;
            public int coverage;
            public Vector4 Bounds=>new Vector4(x,z,width,length);
            public Vector4 Height=>new Vector4(low,high,0,0);
        }
        [Serializable] sealed class Database { public Patch[] models; }
        static Database data;
        public static Patch ForModel(string name){
            if(data==null){
                var asset=Resources.Load<TextAsset>("Gridforge/number-placement");
                if(!asset)throw new InvalidOperationException("Fitted number placement asset missing");
                data=JsonUtility.FromJson<Database>(asset.text);
            }
            var p=Array.Find(data.models,m=>m.model==name);
            if(p==null||p.coverage<1000||p.width<=0||p.length<=0)throw new InvalidOperationException("No validated nose patch for "+name);
            return p;
        }
    }
}
