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
    static readonly Color HudShell=new Color(.043f,.055f,.086f,.90f);
    static readonly Color HudCardBg=new Color(.055f,.071f,.110f,.94f);
    static readonly Color HudBorder=new Color(.24f,.30f,.42f,.68f);

    void ResetCompactHud(RaceWorld target){
        CancelCameraEdit();raceMap=null;
        hudWorld=target;overlayVisible=true;onboardHudOverride=false;optionalHudControls.Clear();mapVisible=false;chipTyreFill=new Image[2];chipErsFill=new Image[2];chipTelemetry=new Text[2];managementSeat=-1;hudPopup=null;compactMapRoot=null;
        raceTowerRoot=sessionTowerRoot=null;sessionText=weatherText=profileText=null;managementPanels=new GameObject[2];managementTabs=new Button[2];
        compactSpeedText=compactCameraText=compactHudText=null;commentaryRoot=null;commentaryText=null;commentary=null;commentaryUntil=0;radioRoot=fastestRoot=null;radioText=radioHeader=fastestName=fastestTime=null;driverChip=new Text[2];lastRadioVersion=-1;lastControlEvent=null;lastFastest=-1;lastFastestTime=float.PositiveInfinity;radioUntil=fastestUntil=0;lastHudRadio="";
    }
    Button HudButton(Transform p,string value,float x,float y,float w,float h,Action action,bool selected=false,int textSize=20){
        var b=Btn(p,value,x,y,w,h,action,selected);
        var im=b.GetComponent<Image>();
        im.sprite=null;
        im.color=selected?F1Red:new Color(.078f,.102f,.155f,.92f);
        var t=ButtonText(b);t.fontSize=textSize;t.color=White;
        if(selected&&timingItalic)t.font=timingItalic;else if(menuBold)t.font=menuBold;
        return b;
    }
    void CloseHudPopup(){CancelCameraEdit();if(hudPopup){hudPopup.SetActive(false);Destroy(hudPopup);}hudPopup=null;}
    RectTransform HudPopup(string name,float x,float y,float w,float h){
        CloseHudPopup();
        var panel=Block(screen,x,y,w,h,new Color(.050f,.064f,.100f,.98f));
        panel.GetComponent<Image>().sprite=null;
        Block(panel,0,0,W,26,F1Red).GetComponent<Image>().raycastTarget=false;
        hudPopup=panel.gameObject;panel.SetAsLastSibling();return panel;
    }
    void BuildLiveRaceMap(){
        if(race==null)return;
        var panel=Block(screen,1294,76,290,192,HudCardBg);compactMapRoot=panel.gameObject;
        panel.GetComponent<Image>().sprite=null;
        Block(panel,0,0,W,18,F1Teal).GetComponent<Image>().raycastTarget=false;
        TimingText(panel,"TRACK MAP",42,24,1516,130,17,F1Teal,TextAnchor.MiddleLeft,true);
        var rect=Rect(panel,"Race map geometry",28,168,1544,704);
        raceMap=rect.gameObject.AddComponent<SessionTrackGraphic>();raceMap.raycastTarget=false;raceMap.BindRace(race);
        mapVisible=false;compactMapRoot.SetActive(false);
    }
    void RefreshLiveRaceMap(){if(raceMap&&raceMap.gameObject.activeInHierarchy)raceMap.SetVerticesDirty();}
    void CompactControls(RaceWorld target,Func<int> rate,Action<int> setRate,int[] rates,bool allowQuit){
        // F1M24 mobile-friendly top-right broadcast controls (54px tall)
        compactSpeedText=ButtonText(HudButton(screen,"1×",1140,12,102,54,()=>{
            if(hudPopup&&hudPopup.name=="Speed options"){CloseHudPopup();return;}
            float popH=rates.Length*56+16;
            var p=HudPopup("Speed options",1112,72,164,popH);p.name="Speed options";
            for(int i=0;i<rates.Length;i++){int r=rates[i];float y=(i*56+10)*H/popH;
                HudButton(p,r==0?"PAUSE":r+"×",40,y,1520,50*H/popH,()=>{CloseHudPopup();if(r==0)PauseCurrent();else{setRate(r);RefreshCompactControls(rate());}},r==rate(),20);
            }
        },false,21));
        compactCameraText=ButtonText(HudButton(screen,"TV",1250,12,164,54,()=>{
            if(hudPopup&&hudPopup.name=="Camera options"){CloseHudPopup();return;}
            float rowH=48f;int totalRows=compactCameraNames.Length+2+(compactMapRoot?1:0);
            float cameraPopupHeight=totalRows*rowH+20;
            var p=HudPopup("Camera options",1184,72,248,cameraPopupHeight);p.name="Camera options";
            for(int i=0;i<compactCameraNames.Length;i++){int mode=i;HudButton(p,compactCameraNames[i],45,(i*rowH+12)*H/cameraPopupHeight,1510,(rowH-5)*H/cameraPopupHeight,()=>{
                target.SelectCamera(mode);onboardHudOverride=false;managementSeat=-1;CloseHudPopup();UpdateCameraText(target);
            },mode==target.CameraMode,19);}
            HudButton(p,"RESET ORBIT",45,(compactCameraNames.Length*rowH+12)*H/cameraPopupHeight,1510,(rowH-5)*H/cameraPopupHeight,()=>{target.ResetOrbit();CloseHudPopup();UpdateCameraText(target);},false,17);
            HudButton(p,"EDIT ONBOARD",45,((compactCameraNames.Length+1)*rowH+12)*H/cameraPopupHeight,1510,(rowH-5)*H/cameraPopupHeight,()=>OpenCameraEditor(target),false,17);
            if(compactMapRoot)HudButton(p,mapVisible?"HIDE MAP":"SHOW MAP",45,((compactCameraNames.Length+2)*rowH+12)*H/cameraPopupHeight,1510,(rowH-5)*H/cameraPopupHeight,()=>{
                mapVisible=!mapVisible;CloseHudPopup();ApplyCompactHud();
            },mapVisible,17);
        },false,19));
        compactHudText=ButtonText(HudButton(screen,"HUD",1422,12,92,54,()=>{
            if(BroadcastHudLayout.IsOnboard(target.CameraMode)){onboardHudOverride=!onboardHudOverride;if(onboardHudOverride)overlayVisible=true;}else overlayVisible=!overlayVisible;managementSeat=-1;CloseHudPopup();ApplyCompactHud();
        },false,19));
        HudButton(screen,"Ⅱ",1522,12,64,54,()=>{
            CloseHudPopup();PauseCurrent();
        },false,24);
        optionalHudControls.Add(compactSpeedText.transform.parent.gameObject);optionalHudControls.Add(compactCameraText.transform.parent.gameObject);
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
        if(sessionText&&raceTowerRoot)sessionText.transform.parent.gameObject.SetActive(extras);
        if(managedClock&&sessionTowerRoot)managedClock.transform.parent.gameObject.SetActive(extras);
        for(int i=0;i<2;i++){
            if(managementPanels[i])managementPanels[i].SetActive(BroadcastHudLayout.ShowManagement(overlayVisible,onboard,managementSeat)&&managementSeat==i);
            if(managementTabs[i])managementTabs[i].gameObject.SetActive(overlayVisible&&!onboard);
        }
        if(weatherText)weatherText.transform.parent.gameObject.SetActive(overlayVisible&&!onboard);
        if(profileText)profileText.gameObject.SetActive(overlayVisible&&!onboard&&profilerVisible);
        if(radioRoot)radioRoot.SetActive(Time.unscaledTime<radioUntil);
        if(commentaryRoot)commentaryRoot.SetActive(extras&&Time.unscaledTime<commentaryUntil);
        if(compactCameraText)compactCameraText.text=compactCameraNames[hudWorld.CameraMode];
        if(compactHudText)compactHudText.text=overlayVisible&&(!hudWorld||!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)||onboardHudOverride)?"HUD":"HUD +";
    }
    Image MiniGauge(Transform p,float x,float y,float w,float h,Color tint){
        var bar=Block(p,x,y,w,h,new Color(.16f,.20f,.29f,.88f));bar.GetComponent<Image>().raycastTarget=false;
        var fill=Block(bar,0,0,W,H,tint).GetComponent<Image>();fill.sprite=panelSprite;fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;fill.fillAmount=1;fill.raycastTarget=false;return fill;
    }
    void DriverTab(int seat,string title){
        // F1M24-style dual bottom driver pit-wall cards (mobile-scaled 378x86)
        int i=seat;float x=i==0?16:1206;int id=roster.playerSlot(i);Color color=TeamTint(roster.slotTeam(id/2).color);
        var p=Block(screen,x,802,378,86,HudCardBg);p.GetComponent<Image>().sprite=null;
        var btn=p.gameObject.AddComponent<Button>();btn.targetGraphic=p.GetComponent<Image>();managementTabs[i]=btn;
        var cols=btn.colors;cols.highlightedColor=F1CardHi;cols.pressedColor=F1Card;btn.colors=cols;
        btn.onClick.AddListener(()=>{managementSeat=managementSeat==i?-1:i;CloseHudPopup();ApplyCompactHud();});
        Block(p,0,0,34,H,color).GetComponent<Image>().raycastTarget=false;
        Block(p,0,0,W,34,color).GetComponent<Image>().raycastTarget=false;
        driverChip[i]=TimingText(p,title,74,60,1450,390,22,White,TextAnchor.MiddleLeft,true);
        chipTelemetry[i]=TimingText(p,"",74,450,1460,310,16,F1Sub);
        chipTyreFill[i]=MiniGauge(p,74,790,715,90,color);
        chipErsFill[i]=MiniGauge(p,820,790,715,90,F1Teal);
    }
    void SetDriverChip(int seat,string title,string telemetry,float tyre,float ers,int compound){
        if(driverChip[seat])driverChip[seat].text=title;
        if(chipTelemetry[seat])chipTelemetry[seat].text=telemetry;
        if(chipTyreFill[seat]){chipTyreFill[seat].fillAmount=Mathf.Clamp01(tyre*.01f);chipTyreFill[seat].color=TyreTint(compound);}
        if(chipErsFill[seat])chipErsFill[seat].fillAmount=Mathf.Clamp01(ers*.01f);
    }
    void BuildRadio(){
        var p=Block(screen,1164,76,420,86,HudCardBg);radioRoot=p.gameObject;p.GetComponent<Image>().sprite=null;
        Block(p,0,0,18,H,F1Teal).GetComponent<Image>().raycastTarget=false;
        Block(p,0,0,W,34,F1Teal).GetComponent<Image>().raycastTarget=false;
        radioHeader=TimingText(p,"TEAM RADIO",48,64,1500,260,15,F1Teal,TextAnchor.MiddleLeft,true);
        radioText=Label(p,"",48,330,1500,540,19,White);
        radioRoot.SetActive(false);
    }
    void BuildCommentary(){
        commentary=new CommentaryDirector();commentarySpeech=screen.gameObject.AddComponent<CommentarySpeech>();
        // Clean bottom-center broadcast strip between the two Driver Tabs (408..1192)
        var panel=Block(screen,408,808,784,78,new Color(.043f,.055f,.086f,.92f));
        commentaryRoot=panel.gameObject;panel.GetComponent<Image>().sprite=null;panel.GetComponent<Image>().raycastTarget=false;
        Block(panel,0,0,W,34,F1Red).GetComponent<Image>().raycastTarget=false;
        TimingText(panel,"BROADCAST COMMENTARY",34,54,1520,250,14,F1Teal,TextAnchor.MiddleLeft,true);
        commentaryText=Label(panel,"",34,320,1520,560,19,White);
        commentaryRoot.SetActive(false);
    }
    void TickCommentary(){
        if(commentary==null||!commentaryRoot||race==null)return;
        string line=commentary.Observe(race);
        if(line!=null){if(commentarySpeech)commentarySpeech.Speak(line);commentaryText.text=line;commentaryUntil=Time.unscaledTime+5.5f;}
        commentaryRoot.SetActive(overlayVisible&&!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)&&Time.unscaledTime<commentaryUntil);
    }
    void BuildFastest(){
        var p=Block(screen,1164,170,420,56,new Color(.11f,.05f,.19f,.94f));fastestRoot=p.gameObject;p.GetComponent<Image>().sprite=null;
        Block(p,0,0,22,H,FastPurple).GetComponent<Image>().raycastTarget=false;
        fastestName=TimingText(p,"",56,0,980,H,17,White,TextAnchor.MiddleLeft,true);
        fastestTime=TimingText(p,"",1020,0,530,H,20,FastPurple,TextAnchor.MiddleRight,true);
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
