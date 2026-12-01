using System;
using UnityEngine;
namespace Gridforge.UnityApp {
    [Serializable] public sealed class ArticulationProfile {
        public string model;
        public float[] frontPivot,rearPivot,secondaryPivot,flipPivot,flipSecondaryPivot,cockpitPivot,cockpitAxis;
        public float frontAngle,rearAngle,secondaryAngle,flipAngle,flipSecondaryAngle;
        public int rearPhase,flipPhase;
        public float frontNewOverlapMm,rearNewOverlapMm,flipNewOverlapMm;
        [Serializable] sealed class Database { public ArticulationProfile[] models; }
        static Database data;
        // The glTF importer mirrors X; all fitted hinge/shaft positions and
        // directions lie in the Y/Z symmetry plane.
        public static Vector3 V(float[] p){
            if(p==null||p.Length!=3)throw new InvalidOperationException("Missing measured hinge coordinate");
            return new Vector3(-p[0],p[1],p[2]);
        }
        public static ArticulationProfile ForModel(string name){
            if(data==null){
                var asset=Resources.Load<TextAsset>("Gridforge/articulation");
                if(!asset)throw new InvalidOperationException("Measured articulation asset missing");
                data=JsonUtility.FromJson<Database>(asset.text);
            }
            var p=Array.Find(data.models,m=>m.model==name);
            if(p==null||Mathf.Abs(p.frontAngle)<2||Mathf.Abs(p.rearAngle)<8||
               Mathf.Abs(V(p.cockpitAxis).magnitude-1)>.01f||p.frontNewOverlapMm>4||p.rearNewOverlapMm>4||p.flipNewOverlapMm>4)
                throw new InvalidOperationException("Invalid measured articulation for "+name);
            return p;
        }
    }
}
