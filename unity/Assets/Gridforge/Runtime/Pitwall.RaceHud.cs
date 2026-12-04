using System;
using System.Collections.Generic;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    GameObject raceTowerRoot,sessionTowerRoot,compactMapRoot,hudPopup;
    GameObject[] managementPanels=new GameObject[2];
    Button[] managementTabs=new Button[2];
    Text compactSpeedText,compactCameraText,compactHudText;
    bool overlayVisible=true,onboardHudOverride;int managementSeat=-1;float radioUntil,fastestUntil;string lastHudRadio="";int lastRadioVersion=-1,lastFastest=-1;float lastFastestTime=float.PositiveInfinity;RaceControl.Event lastControlEvent;GameObject radioRoot,fastestRoot;Text radioHeader,fastestName,fastestTime;Text[] driverChip=new Text[2];
    readonly List<GameObject> optionalHudControls=new List<GameObject>();
    Image[] chipTyreFill=new Image[2],chipErsFill=new Image[2];Text[] chipTelemetry=new Text[2];bool mapVisible;
    SessionTrackGraphic raceMap;RaceWorld hudWorld;CommentaryDirector commentary;CommentarySpeech commentarySpeech;GameObject commentaryRoot;Text commentaryText;float commentaryUntil;
    static readonly string[] compactCameraNames={"TV","CHASE","ONBOARD","HELI","REAR WING","ORBIT","REAR VIEW","FRONT","LEFT NOSE","RIGHT NOSE","HELMET CAM"};
    void ResetCompactHud(RaceWorld target){
        CancelCameraEdit();raceMap=null;
        hudWorld=target;overlayVisible=true;onboardHudOverride=false;optionalHudControls.Clear();mapVisible=false;chipTyreFill=new Image[2];chipErsFill=new Image[2];chipTelemetry=new Text[2];managementSeat=-1;hudPopup=null;compactMapRoot=null;
        raceTowerRoot=sessionTowerRoot=null;sessionText=weatherText=profileText=null;managementPanels=new GameObject[2];managementTabs=new Button[2];
        compactSpeedText=compactCameraText=compactHudText=null;commentaryRoot=null;commentaryText=null;commentary=null;commentaryUntil=0;radioRoot=fastestRoot=null;radioText=radioHeader=fastestName=fastestTime=null;driverChip=new Text[2];lastRadioVersion=-1;lastControlEvent=null;lastFastest=-1;lastFastestTime=float.PositiveInfinity;radioUntil=fastestUntil=0;lastHudRadio="";
    }
    Button HudButton(Transform p,string value,float x,float y,float w,float h,Action action,bool selected=false,int textSize=18){
        var b=Btn(p,value,x,y,w,h,action,selected);
        var im=b.GetComponent<Image>();im.color=selected?new Color(.47f,.12f,.16f,.94f):new Color(.055f,.064f,.082f,.73f);
        var t=ButtonText(b);t.fontSize=textSize;t.color=White;if(menuBold)t.font=menuBold;return b;
    }
    void CloseHudPopup(){CancelCameraEdit();if(hudPopup){hudPopup.SetActive(false);Destroy(hudPopup);}hudPopup=null;}
    RectTransform HudPopup(string name,float x,float y,float w,float h){
        CloseHudPopup();var panel=Block(screen,x,y,w,h,new Color(.025f,.031f,.042f,.97f));hudPopup=panel.gameObject;panel.SetAsLastSibling();return panel;
    }
    void BuildLiveRaceMap(){
        if(race==null)return;
        var panel=Block(screen,1324,66,258,170,new Color(.035f,.052f,.075f,.74f));compactMapRoot=panel.gameObject;
        Label(panel,"LIVE CIRCUIT",42,16,1516,130,15,White,TextAnchor.MiddleCenter);
        var rect=Rect(panel,"Race map geometry",25,160,1550,710);
        raceMap=rect.gameObject.AddComponent<SessionTrackGraphic>();raceMap.raycastTarget=false;raceMap.BindRace(race);
        mapVisible=false;compactMapRoot.SetActive(false);
    }
    void RefreshLiveRaceMap(){if(raceMap&&raceMap.gameObject.activeInHierarchy)raceMap.SetVerticesDirty();}
    void CompactControls(RaceWorld target,Func<int> rate,Action<int> setRate,int[] rates,bool allowQuit){
        // Only four small controls, in the corner. All choices open on demand.
        compactSpeedText=ButtonText(HudButton(screen,"1×",1212,12,93,48,()=>{
            if(hudPopup&&hudPopup.name=="Speed options"){CloseHudPopup();return;}
            var p=HudPopup("Speed options",1182,62,151,51*rates.Length+8);p.name="Speed options";
            for(int i=0;i<rates.Length;i++){int r=rates[i];float y=(i*51+4)*H/(51*rates.Length+8);
                HudButton(p,r==0?"PAUSE":r+"×",40,y,1520,47*H/(51*rates.Length+8),()=>{CloseHudPopup();if(r==0)PauseCurrent();else{setRate(r);RefreshCompactControls(rate());}},r==rate());
            }
        }));
        compactCameraText=ButtonText(HudButton(screen,"TV",1312,12,134,48,()=>{
            if(hudPopup&&hudPopup.name=="Camera options"){CloseHudPopup();return;}
            float cameraPopupHeight=(compactCameraNames.Length+2+(compactMapRoot?1:0))*44+16;
            var p=HudPopup("Camera options",1228,62,220,cameraPopupHeight);p.name="Camera options";
            for(int i=0;i<compactCameraNames.Length;i++){int mode=i;HudButton(p,compactCameraNames[i],45,(i*44+6)*H/cameraPopupHeight,1510,40*H/cameraPopupHeight,()=>{
                target.SelectCamera(mode);onboardHudOverride=false;managementSeat=-1;CloseHudPopup();UpdateCameraText(target);
            },mode==target.CameraMode,17);}
            HudButton(p,"RESET ORBIT",45,(compactCameraNames.Length*44+6)*H/cameraPopupHeight,1510,40*H/cameraPopupHeight,()=>{target.ResetOrbit();CloseHudPopup();UpdateCameraText(target);},false,15);
            HudButton(p,"EDIT ONBOARD",45,((compactCameraNames.Length+1)*44+6)*H/cameraPopupHeight,1510,40*H/cameraPopupHeight,()=>OpenCameraEditor(target),false,15);
            if(compactMapRoot)HudButton(p,mapVisible?"HIDE MAP":"SHOW MAP",45,((compactCameraNames.Length+2)*44+6)*H/cameraPopupHeight,1510,44*H/cameraPopupHeight,()=>{
                mapVisible=!mapVisible;CloseHudPopup();ApplyCompactHud();
            },mapVisible,15);
        }));
        compactHudText=ButtonText(HudButton(screen,"HUD",1453,12,76,48,()=>{
            if(BroadcastHudLayout.IsOnboard(target.CameraMode)){onboardHudOverride=!onboardHudOverride;if(onboardHudOverride)overlayVisible=true;}else overlayVisible=!overlayVisible;managementSeat=-1;CloseHudPopup();ApplyCompactHud();
        }));
        var options=HudButton(screen,"Ⅱ",1536,12,50,48,()=>{
            CloseHudPopup();PauseCurrent();
        },false,22);
        optionalHudControls.Add(compactSpeedText.transform.parent.gameObject);optionalHudControls.Add(compactCameraText.transform.parent.gameObject);// Pause remains visible even when the broadcast HUD is hidden.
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
        bool extras=overlayVisible&&!onboard;
        foreach(var ob in optionalHudControls)if(ob)ob.SetActive(extras);
        if(compactMapRoot)compactMapRoot.SetActive(extras&&mapVisible);
        if(sessionText&&raceTowerRoot)sessionText.gameObject.SetActive(extras);
        if(managedClock&&sessionTowerRoot)managedClock.gameObject.SetActive(extras);
        for(int i=0;i<2;i++){
            if(managementPanels[i])managementPanels[i].SetActive(BroadcastHudLayout.ShowManagement(overlayVisible,onboard,managementSeat)&&managementSeat==i);
            if(managementTabs[i])managementTabs[i].gameObject.SetActive(overlayVisible&&!onboard);
        }
        if(weatherText)weatherText.gameObject.SetActive(overlayVisible&&!onboard);
        if(profileText)profileText.gameObject.SetActive(overlayVisible&&!onboard&&profilerVisible);
        if(radioRoot)radioRoot.SetActive(Time.unscaledTime<radioUntil);
        if(commentaryRoot)commentaryRoot.SetActive(extras&&Time.unscaledTime<commentaryUntil);
        if(compactCameraText)compactCameraText.text=compactCameraNames[hudWorld.CameraMode];
        if(compactHudText)compactHudText.text=overlayVisible&&(!hudWorld||!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)||onboardHudOverride)?"HUD":"HUD +";
    }
    Image MiniGauge(Transform p,float x,float y,float w,float h,Color tint){
        var bar=Block(p,x,y,w,h,new Color(.20f,.23f,.27f,.72f));bar.GetComponent<Image>().raycastTarget=false;
        var fill=Block(bar,0,0,W,H,tint).GetComponent<Image>();fill.sprite=panelSprite;fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;fill.fillAmount=1;fill.raycastTarget=false;return fill;
    }
    void DriverTab(int seat,string title){
        int i=seat;float x=i==0?16:1288;int id=roster.playerSlot(i);Color color=TeamTint(roster.slotTeam(id/2).color);
        var p=Block(screen,x,820,296,66,new Color(.034f,.041f,.055f,.76f));Skin(p.GetComponent<Image>());
        var btn=p.gameObject.AddComponent<Button>();btn.targetGraphic=p.GetComponent<Image>();managementTabs[i]=btn;
        btn.onClick.AddListener(()=>{managementSeat=managementSeat==i?-1:i;CloseHudPopup();ApplyCompactHud();});
        Block(p,0,0,24,H,color).GetComponent<Image>().raycastTarget=false;
        driverChip[i]=TimingText(p,title,70,55,1350,370,18,White);
        chipTelemetry[i]=TimingText(p,"",70,430,1410,350,13,Muted);
        chipTyreFill[i]=MiniGauge(p,70,807,710,51,color);chipErsFill[i]=MiniGauge(p,850,807,675,51,new Color(.29f,.70f,.72f));
    }
    void SetDriverChip(int seat,string title,string telemetry,float tyre,float ers,int compound){
        if(driverChip[seat])driverChip[seat].text=title;
        if(chipTelemetry[seat])chipTelemetry[seat].text=telemetry;
        if(chipTyreFill[seat]){chipTyreFill[seat].fillAmount=Mathf.Clamp01(tyre*.01f);chipTyreFill[seat].color=TyreTint(compound);}
        if(chipErsFill[seat])chipErsFill[seat].fillAmount=Mathf.Clamp01(ers*.01f);
    }
    void BuildRadio(){
        var p=Block(screen,1194,70,390,70,new Color(.045f,.05f,.066f,.79f));radioRoot=p.gameObject;Skin(p.GetComponent<Image>());
        Block(p,0,0,11,H,new Color(.38f,.67f,.8f,.95f));
        radioHeader=TimingText(p,"TEAM RADIO",43,48,1500,255,13,new Color(.74f,.80f,.88f));
        radioText=Label(p,"",43,310,1500,560,16,White);
        radioRoot.SetActive(false);
    }
    void BuildCommentary(){
        commentary=new CommentaryDirector();commentarySpeech=screen.gameObject.AddComponent<CommentarySpeech>();var panel=Block(screen,385,716,830,67,new Color(.025f,.035f,.052f,.83f));
        commentaryRoot=panel.gameObject;Skin(panel.GetComponent<Image>());panel.GetComponent<Image>().raycastTarget=false;
        TimingText(panel,"RACE COMMENTARY",36,32,1510,250,13,new Color(.62f,.79f,.9f),TextAnchor.MiddleLeft);
        commentaryText=Label(panel,"",36,315,1510,610,17,White);
        commentaryRoot.SetActive(false);
    }
    void TickCommentary(){
        if(commentary==null||!commentaryRoot||race==null)return;
        string line=commentary.Observe(race);
        if(line!=null){if(commentarySpeech)commentarySpeech.Speak(line);commentaryText.text=line;commentaryUntil=Time.unscaledTime+5.5f;}
        commentaryRoot.SetActive(overlayVisible&&!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)&&Time.unscaledTime<commentaryUntil);
    }
    void BuildFastest(){
        var p=Block(screen,1194,148,390,48,new Color(.09f,.055f,.15f,.82f));fastestRoot=p.gameObject;Skin(p.GetComponent<Image>());
        Block(p,0,0,12,H,FastPurple);
        fastestName=TimingText(p,"",45,0,1000,H,15,White);
        fastestTime=TimingText(p,"",1000,0,545,H,17,FastPurple,TextAnchor.MiddleRight,true);
        fastestRoot.SetActive(false);
    }
    void CompactRadio(string message,string header="TEAM RADIO",bool force=false){
        if(!radioRoot||!radioHeader||!radioText||string.IsNullOrWhiteSpace(message))return;
        if(force||message!=lastHudRadio){lastHudRadio=message;radioHeader.text=header;radioText.text=message;radioUntil=Time.unscaledTime+5.5f;radioRoot.SetActive(true);}
    }
    void TickRaceMessages(){
        if(!radioRoot||race==null)return;
        if(lastRadioVersion!=race.radioVersion){lastRadioVersion=race.radioVersion;CompactRadio(race.radio,"TEAM RADIO",true);}
        var events=race.control.events;
        if(events.Count>0){
            // Scan every unseen event: a finish or pit message must not hide a
            // safety-car/red-flag announcement logged earlier in the same tick.
            int start=lastControlEvent==null?events.Count-1:events.IndexOf(lastControlEvent)+1;
            RaceControl.Event notice=null;bool controlNotice=false;
            for(int i=start;i<events.Count;i++){
                var e=events[i];
                bool control=e.type=="YELLOW"||e.type=="VSC"||e.type=="GREEN"||e.type=="WEATHER"||e.type.StartsWith("SC")||e.type=="RED FLAG"||e.type=="SUSPENDED"||e.type=="RESTART";
                if(control){notice=e;controlNotice=true;}
                else if(!controlNotice&&e.type=="PIT STOP"&&e.car>=0&&race.isPlayer(e.car))notice=e;
            }
            lastControlEvent=events[events.Count-1];
            if(notice!=null)CompactRadio(notice.text,controlNotice?"RACE CONTROL":"PIT WALL",true);
        }
        int id=BroadcastHudLayout.FastestDriver(race);
        if(id>=0){
            float best=race.cars[id].best;
            if(id!=lastFastest||best<lastFastestTime-.0001f){lastFastest=id;lastFastestTime=best;fastestName.text="FASTEST LAP  •  "+TimingDisplay.Code(race.driverName(id));fastestTime.text=FormatLap(best);fastestUntil=Time.unscaledTime+5.5f;}
        }
        if(fastestRoot)fastestRoot.SetActive(Time.unscaledTime<fastestUntil);
        TickCommentary();
        if(radioRoot)radioRoot.SetActive(Time.unscaledTime<radioUntil);
    }
}
}
