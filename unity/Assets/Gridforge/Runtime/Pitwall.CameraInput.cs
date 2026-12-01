using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    readonly HashSet<int> cameraFingers=new HashSet<int>();
    readonly List<RaycastResult> cameraHits=new List<RaycastResult>();
    bool orbitMouse;Vector2 orbitMousePosition;
    RaceWorld inputWorld;
    // A gesture is captured only if its first contact was over the unobstructed scene.
    // Never rotate when dragging a strategy/timing/pace control or on a display cutout.
    bool ViewportHit(Vector2 position){
        if(!Screen.safeArea.Contains(position))return false;
        if(EventSystem.current==null)return true;
        cameraHits.Clear();var p=new PointerEventData(EventSystem.current){position=position};EventSystem.current.RaycastAll(p,cameraHits);
        return cameraHits.Count==0;
    }
    void CameraGesture(RaceWorld target){
        if(!target||!target.Ready)return;
        // Select Orbit explicitly; a touch near the timing HUD must not replace the chosen camera.
        if(target.CameraMode!=5){cameraFingers.Clear();orbitMouse=false;return;}
        if(inputWorld!=target){cameraFingers.Clear();orbitMouse=false;inputWorld=target;}
        float scale=600f/Mathf.Max(300,Screen.height);
        if(Input.touchCount>0){
            for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);
                if(t.phase==TouchPhase.Began&&ViewportHit(t.position))cameraFingers.Add(t.fingerId);
                if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)cameraFingers.Remove(t.fingerId);
            }
            Touch a=default,b=default;int n=0;
            for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(!cameraFingers.Contains(t.fingerId))continue;if(n==0)a=t;else if(n==1)b=t;n++;}
            if(n==1&&Input.touchCount==1&&a.phase==TouchPhase.Moved){
                target.AdjustOrbit(a.deltaPosition.x*.24f*scale,-a.deltaPosition.y*.20f*scale,0);UpdateCameraText(target);
            }else if(n==2&&Input.touchCount==2&&a.phase!=TouchPhase.Began&&b.phase!=TouchPhase.Began){
                float old=Vector2.Distance(a.position-a.deltaPosition,b.position-b.deltaPosition),now=Vector2.Distance(a.position,b.position);
                if(old>10&&now>10&&Mathf.Abs(now-old)>.3f){target.AdjustOrbit(0,0,Mathf.Log(old/now));UpdateCameraText(target);}
            }
            return;
        }
        cameraFingers.Clear();
        Vector2 m=Input.mousePosition;
        if(Input.GetMouseButtonDown(0)||Input.GetMouseButtonDown(1)){orbitMouse=ViewportHit(m);orbitMousePosition=m;}
        if(orbitMouse&&(Input.GetMouseButton(0)||Input.GetMouseButton(1))){
            Vector2 delta=m-orbitMousePosition;if(delta.sqrMagnitude>.2f){target.AdjustOrbit(delta.x*.24f*scale,-delta.y*.2f*scale,0);UpdateCameraText(target);}
        }else orbitMouse=false;
        orbitMousePosition=m;
        float scroll=Input.mouseScrollDelta.y;
        if(Mathf.Abs(scroll)>.01f&&ViewportHit(m)){target.AdjustOrbit(0,0,-scroll*.15f);UpdateCameraText(target);}
    }
    void UpdateCameraText(RaceWorld target){
        if(target==sessionWorld&&managedCamera)managedCamera.text=target.CameraName;
        if(target==world&&cameraText)cameraText.text=target.CameraName;
        if(target==hudWorld)ApplyCompactHud();
    }
    void OrbitButtons(RaceWorld target,float x,float y){
        Btn(screen,"ORBIT",x,y,112,46,()=>{target.ResetOrbit();UpdateCameraText(target);});
        Btn(screen,"−",x+119,y,62,46,()=>{target.AdjustOrbit(0,0,.21f);UpdateCameraText(target);});
        Btn(screen,"+",x+188,y,62,46,()=>{target.AdjustOrbit(0,0,-.21f);UpdateCameraText(target);});
    }
}
}
