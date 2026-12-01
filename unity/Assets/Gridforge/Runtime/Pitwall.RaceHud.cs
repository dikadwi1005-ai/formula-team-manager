using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    GameObject raceTowerRoot,sessionTowerRoot,compactMapRoot,hudPopup;
    GameObject[] managementPanels=new GameObject[2];
    Button[] managementTabs=new Button[2];
    Text compactSpeedText,compactCameraText,compactHudText;
    bool overlayVisible=true,onboardHudOverride;int managementSeat=-1;float radioUntil;string lastHudRadio="";
    RaceWorld hudWorld;
    static readonly string[] compactCameraNames={"TV","CHASE","ONBOARD","HELI","REAR WING","ORBIT","REAR VIEW","FRONT"};
    void ResetCompactHud(RaceWorld target){
        hudWorld=target;overlayVisible=true;onboardHudOverride=false;managementSeat=-1;hudPopup=null;compactMapRoot=null;
        raceTowerRoot=sessionTowerRoot=null;managementPanels=new GameObject[2];managementTabs=new Button[2];
        compactSpeedText=compactCameraText=compactHudText=null;
    }
    Button HudButton(Transform p,string value,float x,float y,float w,float h,Action action,bool selected=false,int textSize=18){
        var b=Btn(p,value,x,y,w,h,action,selected);
        var im=b.GetComponent<Image>();im.color=selected?new Color(.20f,.53f,.51f,.95f):new Color(.045f,.055f,.07f,.86f);
        var t=ButtonText(b);t.fontSize=textSize;t.color=White;if(menuBold)t.font=menuBold;return b;
    }
    void CloseHudPopup(){if(hudPopup){hudPopup.SetActive(false);Destroy(hudPopup);}hudPopup=null;}
    RectTransform HudPopup(string name,float x,float y,float w,float h){
        CloseHudPopup();var panel=Block(screen,x,y,w,h,new Color(.025f,.031f,.042f,.97f));hudPopup=panel.gameObject;panel.SetAsLastSibling();return panel;
    }
    void CompactControls(RaceWorld target,Func<int> rate,Action<int> setRate,int[] rates,bool allowQuit){
        // Only four small controls, in the corner. All choices open on demand.
        compactSpeedText=ButtonText(HudButton(screen,"1×",1212,12,93,44,()=>{
            if(hudPopup&&hudPopup.name=="Speed options"){CloseHudPopup();return;}
            var p=HudPopup("Speed options",1182,62,151,51*rates.Length+8);p.name="Speed options";
            for(int i=0;i<rates.Length;i++){int r=rates[i];float y=(i*51+4)*H/(51*rates.Length+8);
                HudButton(p,r==0?"PAUSE":r+"×",40,y,1520,47*H/(51*rates.Length+8),()=>{setRate(r);CloseHudPopup();RefreshCompactControls(rate());},r==rate());
            }
        }));
        compactCameraText=ButtonText(HudButton(screen,"TV",1312,12,134,44,()=>{
            if(hudPopup&&hudPopup.name=="Camera options"){CloseHudPopup();return;}
            var p=HudPopup("Camera options",1228,62,220,368);p.name="Camera options";
            for(int i=0;i<compactCameraNames.Length;i++){int mode=i;HudButton(p,compactCameraNames[i],45,(i*44+6)*H/368,1510,40*H/368,()=>{
                target.SelectCamera(mode);onboardHudOverride=false;managementSeat=-1;CloseHudPopup();UpdateCameraText(target);
            },mode==target.CameraMode,17);}
        }));
        compactHudText=ButtonText(HudButton(screen,"HUD",1453,12,76,44,()=>{
            if(BroadcastHudLayout.IsOnboard(target.CameraMode)){onboardHudOverride=!onboardHudOverride;if(onboardHudOverride)overlayVisible=true;}else overlayVisible=!overlayVisible;managementSeat=-1;CloseHudPopup();ApplyCompactHud();
        }));
        HudButton(screen,allowQuit?"...":"II",1536,12,50,44,()=>{
            CloseHudPopup();if(allowQuit)ConfirmQuit();else{setRate(rate()==0?1:0);RefreshCompactControls(rate());}
        },false,22);
        RefreshCompactControls(rate());ApplyCompactHud();
    }
    void RefreshCompactControls(int rate){
        if(compactSpeedText)compactSpeedText.text=rate==0?"II":rate+"×";
        if(compactCameraText&&hudWorld)compactCameraText.text=compactCameraNames[hudWorld.CameraMode];
        if(compactHudText)compactHudText.text=overlayVisible&&(!hudWorld||!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)||onboardHudOverride)?"HUD":"HUD +";
    }
    void ApplyCompactHud(){
        if(!hudWorld)return;bool onboard=BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)&&!onboardHudOverride;
        if(onboard)managementSeat=-1;
        bool tower=BroadcastHudLayout.ShowTiming(overlayVisible,onboard);
        if(raceTowerRoot)raceTowerRoot.SetActive(tower);
        if(sessionTowerRoot)sessionTowerRoot.SetActive(tower);
        if(compactMapRoot)compactMapRoot.SetActive(tower);
        for(int i=0;i<2;i++){
            if(managementPanels[i])managementPanels[i].SetActive(BroadcastHudLayout.ShowManagement(overlayVisible,onboard,managementSeat)&&managementSeat==i);
            if(managementTabs[i])managementTabs[i].gameObject.SetActive(overlayVisible&&!onboard);
        }
        if(weatherText)weatherText.gameObject.SetActive(overlayVisible&&!onboard);
        if(profileText)profileText.gameObject.SetActive(overlayVisible&&!onboard&&profilerVisible);
        if(radioText)radioText.gameObject.SetActive(overlayVisible&&!onboard&&Time.unscaledTime<radioUntil);
        if(compactCameraText)compactCameraText.text=compactCameraNames[hudWorld.CameraMode];
        if(compactHudText)compactHudText.text=overlayVisible&&(!hudWorld||!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)||onboardHudOverride)?"HUD":"HUD +";
    }
    void DriverTab(int seat,string title){
        int i=seat;float x=seat==0?18:1260;
        managementTabs[seat]=HudButton(screen,title+"  +",x,839,322,48,()=>{
            managementSeat=managementSeat==i?-1:i;CloseHudPopup();ApplyCompactHud();
        });
    }
    void CompactRadio(string message){
        if(!radioText)return;
        if(message!=lastHudRadio){lastHudRadio=message;radioText.text=message;radioUntil=Time.unscaledTime+4.5f;}
        radioText.gameObject.SetActive(overlayVisible&&hudWorld&&(!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)||onboardHudOverride)&&Time.unscaledTime<radioUntil&&!string.IsNullOrEmpty(message));
    }
}
}
