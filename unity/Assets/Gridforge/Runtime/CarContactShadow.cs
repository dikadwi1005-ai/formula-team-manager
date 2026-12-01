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
    void OnDestroy(){if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}}
}
}
