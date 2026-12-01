using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Gridforge.Core;
using UnityEditor;
using UnityEngine;
namespace Gridforge.Editor {
public static class BahrainModelCheck {
    public static void Validate(string resourceRoot) {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(resourceRoot+"/bahrain_dilmun.glb");
        if(!prefab)throw new InvalidOperationException("Bahrain glTF import failed");
        var venue=JsonUtility.FromJson<VenueData>(File.ReadAllText(resourceRoot+"/Tracks/bahrain.json"));
        var tuning=JsonUtility.FromJson<GridTuning>(File.ReadAllText(resourceRoot+"/grid-tuning.json"));
        var track=new Track("bahrain",venue,tuning.bahrainLine);
        float winding=0;for(int i=0;i<track.n;i++){var a=track.path[i];var b=track.path[(i+1)%track.n];winding+=a.x*b.z-a.z*b.x;}
        if(winding>=0||track.pitSide!=1||track.path.Max(p=>p.y)-track.path.Min(p=>p.y)<12)throw new InvalidOperationException("Bahrain incorrect handedness, pit side or DEM relief");
        var t0=track.point(380);var t1=track.point(400);var t2=track.point(500);var t3=track.point(520);
        if((t1.x-t0.x)*(t3.z-t2.z)-(t1.z-t0.z)*(t3.x-t2.x)>=0)throw new InvalidOperationException("Bahrain T1 must turn right");
        var obj=UnityEngine.Object.Instantiate(prefab);
        try{
            var filters=obj.GetComponentsInChildren<MeshFilter>(true);
            var road=new List<MeshCollider>();
            var pit=new List<MeshCollider>();
            var structures=new List<MeshCollider>();
            var renderers=obj.GetComponentsInChildren<MeshRenderer>(true);
            var mats=renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.name).ToArray();
            if(!mats.Any(n=>n.Contains("BahrainArch_Floodlight"))||!mats.Any(n=>n.Contains("BahrainArch_GarageNumbers"))||!mats.Any(n=>n.Contains("BahrainArch_TowerGlazing")))throw new InvalidOperationException("Reference architecture materials absent");
            if(!filters.Any(f=>f.name.StartsWith("Architecture_PitComplex"))||!filters.Any(f=>f.name.StartsWith("Architecture_SakhirTower"))||!filters.Any(f=>f.name.StartsWith("Architecture_Desert")&&f.sharedMesh&&f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)))throw new InvalidOperationException("Bahrain architecture/landscape import missing");
            foreach(var filter in filters){
                if(!filter.sharedMesh)continue;
                var r=filter.GetComponent<MeshRenderer>();if(!r)continue;
                string n=filter.gameObject.name,m=filter.sharedMesh.name;
                bool main=n.StartsWith("Road_")||m.StartsWith("Road_")||r.sharedMaterials.Any(x=>x&&x.name.StartsWith("BahrainRoad_"));
                bool side=n.StartsWith("Pit_")||m.StartsWith("Pit_")||r.sharedMaterials.Any(x=>x&&x.name.StartsWith("BahrainPit_"));
                if(!main&&!side){if(n.StartsWith("Architecture_")&&!n.StartsWith("Architecture_Desert")){var structure=filter.gameObject.AddComponent<MeshCollider>();structure.sharedMesh=filter.sharedMesh;structures.Add(structure);}continue;}
                var col=filter.gameObject.AddComponent<MeshCollider>();col.sharedMesh=filter.sharedMesh;
                if(main)road.Add(col);if(side)pit.Add(col);
            }
            if(!track.AuthoredSurface||!track.HasKerbAtlas||track.data.grid==null||track.data.grid.Length!=4||!filters.Any(f=>f.name.Contains("GridPaint_24"))||!filters.Any(f=>f.name.Contains("PitBoxPaint_12")))throw new InvalidOperationException("Geometry matched grid or surface atlas missing");
            if(road.Count==0||pit.Count==0||filters.Length<60)throw new InvalidOperationException("Incomplete authored circuit import");
            int normalMeshes=filters.Count(f=>f.sharedMesh&&f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent)&&(f.name.StartsWith("Road_")||f.sharedMesh.name.StartsWith("Road_")));
            if(!filters.Any(f=>f.name.StartsWith("Road_")&&f.sharedMesh&&f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)))throw new InvalidOperationException("Bahrain baked pavement lighting missing");
            if(!filters.Any(f=>f.name.StartsWith("Architecture_Auxiliary_")))throw new InvalidOperationException("Mapped auxiliary structures missing");
            if(!filters.Any(f=>f.name.StartsWith("Architecture_Access_")&&f.sharedMesh&&f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))||!mats.Any(n=>n.Contains("BahrainArch_ServiceAsphalt")))throw new InvalidOperationException("Mapped service road meshes or material missing");
            if(!filters.Any(f=>f.name.StartsWith("Architecture_PitWall_Fence"))||!filters.Any(f=>f.name.StartsWith("Architecture_ParkingPaint"))||!filters.Any(f=>f.name.StartsWith("Architecture_ParkingApron")))throw new InvalidOperationException("Bahrain pit catch fence or parking detail missing");
            if(normalMeshes==0)throw new InvalidOperationException("Bahrain asphalt tangent basis missing after Unity import");
            Debug.Log("PASS Bahrain authored road tangent basis: "+normalMeshes+" meshes");
            Physics.SyncTransforms();
            int count=0,miss=0;float worst=0;
            bool Hit(Point3 p,IEnumerable<MeshCollider> colliders){
                var ray=new Ray(new Vector3(p.x,p.y+8,p.z),Vector3.down);
                foreach(var col in colliders)if(col.Raycast(ray,out var hit,16)){worst=Mathf.Max(worst,Mathf.Abs(hit.point.y-p.y));if(Mathf.Abs(hit.point.y-p.y)<.65f)return true;}
                return false;
            }
            bool Blocked(Point3 p){var ray=new Ray(new Vector3(p.x,p.y+2.3f,p.z),Vector3.down);foreach(var col in structures)if(col.Raycast(ray,out _,2.3f))return true;return false;}
            int obstructions=0;
            float[] lanes={0f,-track.racingLine.laneLimit,track.racingLine.laneLimit};
            for(float d=0;d<track.length;d+=4){
                foreach(float lane in lanes){
                    count++;if(Blocked(track.lanePoint(d,lane)))obstructions++;if(!Hit(track.SurfacePoint(d,lane),road)){miss++;if(miss<6)Debug.LogError("Bahrain road mismatch at "+d+"m lane "+lane);}
                }
            }
            if(miss!=0)throw new InvalidOperationException("Bahrain road mesh: "+miss+"/"+count+" samples failed; worst height "+worst);
            int pc=0,pm=0;
            var paved=road.Concat(pit).ToArray();
            for(float d=0;d<track.pitSpan;d+=4){
                float along=track.pitEntry+d;pc++;if(Blocked(track.lanePoint(along,track.pitOffset(along))))obstructions++;if(!Hit(track.SurfacePoint(along,track.pitOffset(along)),paved)){pm++;if(pm<6)Debug.LogError("Bahrain pit mismatch "+along);}
            }
            for(int i=0;i<12;i++){
                float box=track.PitBox(tuning,i,12),d=track.pitEntry+box;
                var p=track.SurfacePoint(d,track.PitServiceLane(d,box));if(Blocked(p)||!Hit(p,paved))throw new InvalidOperationException("Pit service marker off real pavement "+i);
            }
            if(pm!=0)throw new InvalidOperationException("Bahrain pit mesh: "+pm+"/"+pc+" samples failed");
            if(obstructions!=0)throw new InvalidOperationException("Bahrain architecture encroaches on "+obstructions+" car-path samples");
            Debug.Log("PASS Bahrain reference architecture and grounded terrain import; "+structures.Count+" architecture colliders, zero sampled car-path obstructions");
            Debug.Log("PASS Bahrain imported authored GLB: "+filters.Length+" meshes, "+count+" road and "+pc+" pit samples, worst height error "+worst+"m");
        }finally{UnityEngine.Object.DestroyImmediate(obj);}
    }
}
}
