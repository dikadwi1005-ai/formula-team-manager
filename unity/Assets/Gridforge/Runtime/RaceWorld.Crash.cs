using UnityEngine;
using Gridforge.Core;
using UnityEngine.Rendering;
namespace Gridforge.UnityApp {
public sealed partial class RaceWorld {
    // Small pooled mesh fragments. No per-fragment rigidbody, collision or shadows.
    readonly Transform[] debrisPool=new Transform[48];
    readonly float[] debrisAge=new float[48];
    int[] debrisSerial;int debrisCursor,debrisFrame=-1;
    Material debrisMat;Mesh fragmentMesh;
    void ResetCrashDebris(){
        debrisSerial=null;
        foreach(var p in debrisPool)if(p)p.gameObject.SetActive(false);
    }
    void UpdateCrashDebris(RaceSim.Car c){
        if(debrisSerial==null||debrisSerial.Length!=race.cars.Length)debrisSerial=new int[race.cars.Length];
        if(debrisFrame!=Time.frameCount){
            debrisFrame=Time.frameCount;
            for(int j=0;j<debrisPool.Length;j++)if(debrisPool[j]&&debrisPool[j].gameObject.activeSelf&&race.time-debrisAge[j]>26)debrisPool[j].gameObject.SetActive(false);
        }
        if(c.impactSerial<=debrisSerial[c.id])return;
        debrisSerial[c.id]=c.impactSerial;
        if(!debrisMat){debrisMat=Mat("Carbon fragment",new Color(.055f,.062f,.071f));}
        if(!fragmentMesh){
            fragmentMesh=new Mesh{name="Carbon splinter"};
            fragmentMesh.vertices=new[]{new Vector3(-.18f,0,-.05f),new Vector3(.25f,.025f,-.08f),new Vector3(.10f,.045f,.24f),new Vector3(-.14f,.035f,.11f)};
            fragmentMesh.triangles=new[]{0,2,1,0,3,2,1,2,0,2,3,0};
            fragmentMesh.RecalculateNormals();fragmentMesh.RecalculateBounds();meshes.Add(fragmentMesh);
        }
        for(int k=0;k<c.debrisPieces;k++){
            int i=debrisCursor++%debrisPool.Length;var piece=debrisPool[i];
            if(!piece){
                var go=new GameObject("Pooled carbon debris");piece=go.transform;piece.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh=fragmentMesh;
                var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=debrisMat;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;
                debrisPool[i]=piece;
            }
            float angle=(c.id*53+c.impactSerial*71+k*137)%360*Mathf.Deg2Rad;
            float d=c.damageStation+Mathf.Cos(angle)*(1.4f+k*.55f);
            float lane=c.damageLane+Mathf.Sin(angle)*(1+k*.32f);
            var station=track.SurfacePoint(d,lane);piece.position=V(station)+Vector3.up*.025f;
            piece.rotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
            float size=k==0&&c.frontWingDamage>.65f?2.9f:.55f+(k%4)*.27f;piece.localScale=new Vector3(size,.7f,size*.8f);
            debrisAge[i]=race.time;piece.gameObject.SetActive(true);
        }
    }
}
}
