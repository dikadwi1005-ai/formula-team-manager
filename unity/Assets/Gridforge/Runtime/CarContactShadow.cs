using Gridforge.Core;
using UnityEngine;
using UnityEngine.Rendering;
namespace Gridforge.UnityApp {
/// <summary>Projected contact patches follow each sampled kerb/road surface.
/// Not a detached flat plane or a new physics collider.</summary>
public sealed class CarContactShadow : MonoBehaviour {
    Mesh mesh;readonly Vector3[] vertices=new Vector3[45];static readonly int[] triangles=BuildIndices();static readonly Vector2[] uvs=BuildUvs();static readonly Color[] colors=BuildColors();
    static int[] BuildIndices(){var idx=new int[5*24];int w=0;for(int p=0;p<5;p++)for(int y=0;y<2;y++)for(int x=0;x<2;x++){int a=p*9+y*3+x;idx[w++]=a;idx[w++]=a+3;idx[w++]=a+1;idx[w++]=a+1;idx[w++]=a+3;idx[w++]=a+4;}return idx;}
    static Vector2[] BuildUvs(){var u=new Vector2[45];for(int p=0;p<5;p++)for(int z=0;z<3;z++)for(int x=0;x<3;x++)u[p*9+z*3+x]=new Vector2(x*.5f,z*.5f);return u;}
    static Color[] BuildColors(){var c=new Color[45];for(int i=0;i<c.Length;i++)c[i]=new Color(0,0,0,i<9?.68f:.86f);return c;}
    public void Build(Material mat){mesh=new Mesh{name="Surface contact patches"};mesh.MarkDynamic();mesh.vertices=vertices;mesh.uv=uvs;mesh.colors=colors;mesh.triangles=triangles;
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
    }
    public void Place(Track t,float d,float lane,float heading,VehicleRig rig){
        float angle=heading*Mathf.Deg2Rad,cs=Mathf.Cos(angle),sn=Mathf.Sin(angle);
        for(int p=0;p<5;p++){
            Vector3 c=p==0?new Vector3(0,0,-.1f):rig.wheels[p-1].bindPosition;
            float halfW=p==0?.96f:.26f,halfL=p==0?2.57f:.50f;
            for(int iz=0;iz<3;iz++)for(int ix=0;ix<3;ix++){
                float x=c.x+(ix-1)*halfW,z=c.z+(iz-1)*halfL;
                var q=t.SurfacePoint(d+z*cs-x*sn,lane+x*cs+z*sn);vertices[p*9+iz*3+ix]=new Vector3(q.x,q.y+(t.AuthoredSurface?.014f:.055f),q.z);
            }
        }
        mesh.vertices=vertices;mesh.RecalculateBounds();
    }
    // Use the same four physical contact samples as the chassis. The old 45
    // full road queries per visible car on every render produced CPU spikes.
    public void PlaceRigid(VehicleRig rig,Vector3[] contact,bool authored){
        float fx=(rig.wheels[0].bindPosition.x+rig.wheels[1].bindPosition.x)*.5f;
        float fz=(rig.wheels[0].bindPosition.z+rig.wheels[1].bindPosition.z)*.5f;
        float rz=(rig.wheels[2].bindPosition.z+rig.wheels[3].bindPosition.z)*.5f;
        float x0=rig.wheels[0].bindPosition.x,x1=rig.wheels[1].bindPosition.x;
        for(int p=0;p<5;p++){
            Vector3 c=p==0?new Vector3(fx,0,-.1f):rig.wheels[p-1].bindPosition;
            float halfW=p==0?.94f:.25f,halfL=p==0?2.45f:.47f;
            for(int iz=0;iz<3;iz++)for(int ix=0;ix<3;ix++){
                float x=c.x+(ix-1)*halfW,z=c.z+(iz-1)*halfL;
                float u=Mathf.Clamp01((x-x0)/(x1-x0)),v=Mathf.Clamp01((z-rz)/(fz-rz));
                float y=Mathf.Lerp(Mathf.Lerp(contact[2].y,contact[3].y,u),Mathf.Lerp(contact[0].y,contact[1].y,u),v);
                var pos=rig.root.TransformPoint(new Vector3(x,0,z));pos.y=y+(authored?.026f:.055f);
                vertices[p*9+iz*3+ix]=pos;
            }
        }
        mesh.vertices=vertices;mesh.RecalculateBounds();
    }
    void OnDestroy(){if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}}
}
}
