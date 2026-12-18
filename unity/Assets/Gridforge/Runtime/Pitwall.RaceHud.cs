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
    Text compactSpeedText,compactCameraText,compactHudText,compactMapText;
    Image compactMapBg,sessionFlagBar;
    bool overlayVisible=true,onboardHudOverride;int managementSeat=-1;float radioUntil,fastestUntil;string lastHudRadio="";int lastRadioVersion=-1,lastFastest=-1;float lastFastestTime=float.PositiveInfinity;RaceControl.Event lastControlEvent;GameObject radioRoot,fastestRoot;Text radioHeader,fastestName,fastestTime;
    Text[] driverChip=new Text[2],chipPos=new Text[2],chipCompound=new Text[2],chipTelemetry=new Text[2],chipFuel=new Text[2];
    Image[] chipTyreFill=new Image[2],chipErsFill=new Image[2],chipCompoundBg=new Image[2];
    readonly List<GameObject> optionalHudControls=new List<GameObject>();
    bool mapVisible;
    SessionTrackGraphic raceMap;RaceWorld hudWorld;CommentaryDirector commentary;CommentarySpeech commentarySpeech;GameObject commentaryRoot;Text commentaryText;float commentaryUntil;
    static readonly string[] compactCameraNames={"TV","CHASE","ONBOARD","HELI","REAR WING","ORBIT","REAR VIEW","FRONT","LEFT NOSE","RIGHT NOSE","HELMET CAM"};
    static readonly Color HudShell=new Color(.035f,.047f,.075f,.92f);
    static readonly Color HudCardBg=new Color(.047f,.063f,.098f,.95f);
    static readonly Color HudBorder=new Color(.24f,.31f,.44f,.68f);

    void ResetCompactHud(RaceWorld target){
        CancelCameraEdit();raceMap=null;
        hudWorld=target;overlayVisible=true;onboardHudOverride=false;optionalHudControls.Clear();mapVisible=false;
        chipTyreFill=new Image[2];chipErsFill=new Image[2];chipCompoundBg=new Image[2];
        chipTelemetry=new Text[2];chipPos=new Text[2];chipCompound=new Text[2];chipFuel=new Text[2];
        managementSeat=-1;hudPopup=null;compactMapRoot=null;compactMapText=null;compactMapBg=null;sessionFlagBar=null;
        raceTowerRoot=sessionTowerRoot=null;sessionText=weatherText=profileText=null;managementPanels=new GameObject[2];managementTabs=new Button[2];
        compactSpeedText=compactCameraText=compactHudText=null;commentaryRoot=null;commentaryText=null;commentary=null;commentaryUntil=0;radioRoot=fastestRoot=null;radioText=radioHeader=fastestName=fastestTime=null;driverChip=new Text[2];lastRadioVersion=-1;lastControlEvent=null;lastFastest=-1;lastFastestTime=float.PositiveInfinity;radioUntil=fastestUntil=0;lastHudRadio="";
    }
    Button HudButton(Transform p,string value,float x,float y,float w,float h,Action action,bool selected=false,int textSize=20){
        var b=Btn(p,value,x,y,w,h,action,selected);
        var im=b.GetComponent<Image>();
        im.sprite=null;
        im.color=selected?F1Red:new Color(.071f,.094f,.145f,.94f);
        var t=ButtonText(b);t.fontSize=textSize;t.color=White;
        if(selected&&timingItalic)t.font=timingItalic;else if(menuBold)t.font=menuBold;
        return b;
    }
    void CloseHudPopup(){CancelCameraEdit();if(hudPopup){hudPopup.SetActive(false);Destroy(hudPopup);}hudPopup=null;}
    RectTransform HudPopup(string name,float x,float y,float w,float h){
        CloseHudPopup();
        var panel=Block(screen,x,y,w,h,new Color(.043f,.056f,.088f,.98f));
        panel.GetComponent<Image>().sprite=null;
        Block(panel,0,0,W,26,F1Red).GetComponent<Image>().raycastTarget=false;
        hudPopup=panel.gameObject;panel.SetAsLastSibling();return panel;
    }
    void BuildLiveRaceMap(){
        if(race==null)return;
        // Positioned right below Team Radio & Fastest Lap banner so zero overlap
        var panel=Block(screen,1274,238,310,204,HudCardBg);compactMapRoot=panel.gameObject;
        panel.GetComponent<Image>().sprite=null;
        Block(panel,0,0,W,18,F1Teal).GetComponent<Image>().raycastTarget=false;
        TimingText(panel,"LIVE TRACK MAP",38,24,1520,126,15,F1Teal,TextAnchor.MiddleLeft,true);
        var rect=Rect(panel,"Race map geometry",28,158,1544,716);
        raceMap=rect.gameObject.AddComponent<SessionTrackGraphic>();raceMap.raycastTarget=false;raceMap.BindRace(race);
        mapVisible=false;compactMapRoot.SetActive(false);
    }
    void RefreshLiveRaceMap(){if(raceMap&&raceMap.gameObject.activeInHierarchy)raceMap.SetVerticesDirty();}
    void CompactControls(RaceWorld target,Func<int> rate,Action<int> setRate,int[] rates,bool allowQuit){
        // 1:1 F1M24 Top-Right Broadcast Controls: [ 1x ] [ TV ] [ MAP ] [ HUD ] [ II ]
        var spdBtn=HudButton(screen,"1× ▾",996,10,96,54,()=>{
            if(hudPopup&&hudPopup.name=="Speed options"){CloseHudPopup();return;}
            float popH=rates.Length*54+18;
            var p=HudPopup("Speed options",964,70,162,popH);p.name="Speed options";
            for(int i=0;i<rates.Length;i++){int r=rates[i];float y=(i*54+10)*H/popH;
                HudButton(p,r==0?"PAUSE":r+"×",40,y,1520,48*H/popH,()=>{CloseHudPopup();if(r==0)PauseCurrent();else{setRate(r);RefreshCompactControls(rate());}},r==rate(),20);
            }
        },false,20);
        compactSpeedText=ButtonText(spdBtn);

        var camBtn=HudButton(screen,"TV ▾",1100,10,170,54,()=>{
            if(hudPopup&&hudPopup.name=="Camera options"){CloseHudPopup();return;}
            float rowH=46f;int totalRows=compactCameraNames.Length+2;
            float cameraPopupHeight=totalRows*rowH+20;
            var p=HudPopup("Camera options",1054,70,256,cameraPopupHeight);p.name="Camera options";
            for(int i=0;i<compactCameraNames.Length;i++){int mode=i;HudButton(p,compactCameraNames[i],45,(i*rowH+12)*H/cameraPopupHeight,1510,(rowH-5)*H/cameraPopupHeight,()=>{
                target.SelectCamera(mode);onboardHudOverride=false;managementSeat=-1;CloseHudPopup();UpdateCameraText(target);
            },mode==target.CameraMode,18);}
            HudButton(p,"RESET ORBIT",45,(compactCameraNames.Length*rowH+12)*H/cameraPopupHeight,1510,(rowH-5)*H/cameraPopupHeight,()=>{target.ResetOrbit();CloseHudPopup();UpdateCameraText(target);},false,17);
            HudButton(p,"EDIT ONBOARD",45,((compactCameraNames.Length+1)*rowH+12)*H/cameraPopupHeight,1510,(rowH-5)*H/cameraPopupHeight,()=>OpenCameraEditor(target),false,17);
        },false,18);
        compactCameraText=ButtonText(camBtn);

        // Dedicated 1-tap MAP toggle right on the top broadcast bar
        var mapBtn=HudButton(screen,"MAP",1278,10,96,54,()=>{
            mapVisible=!mapVisible;CloseHudPopup();ApplyCompactHud();
        },false,18);
        compactMapText=ButtonText(mapBtn);
        compactMapBg=mapBtn.GetComponent<Image>();

        compactHudText=ButtonText(HudButton(screen,"HUD",1382,10,96,54,()=>{
            if(BroadcastHudLayout.IsOnboard(target.CameraMode)){onboardHudOverride=!onboardHudOverride;if(onboardHudOverride)overlayVisible=true;}else overlayVisible=!overlayVisible;managementSeat=-1;CloseHudPopup();ApplyCompactHud();
        },false,18));

        HudButton(screen,"Ⅱ",1486,10,98,54,()=>{
            CloseHudPopup();PauseCurrent();
        },true,22);

        optionalHudControls.Add(spdBtn.gameObject);
        optionalHudControls.Add(camBtn.gameObject);
        optionalHudControls.Add(mapBtn.gameObject);
        RefreshCompactControls(rate());ApplyCompactHud();
    }
    void RefreshCompactControls(int rate){
        if(compactSpeedText)compactSpeedText.text=rate==0?"II":rate+"× ▾";
        if(compactCameraText&&hudWorld)compactCameraText.text=compactCameraNames[hudWorld.CameraMode]+" ▾";
        if(compactHudText)compactHudText.text=overlayVisible&&(!hudWorld||!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)||onboardHudOverride)?"HUD":"HUD +";
        if(compactMapBg)compactMapBg.color=mapVisible?new Color(.05f,.42f,.36f,.96f):new Color(.071f,.094f,.145f,.94f);
        if(compactMapText)compactMapText.color=mapVisible?F1Teal:White;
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
        if(compactCameraText)compactCameraText.text=compactCameraNames[hudWorld.CameraMode]+" ▾";
        if(compactHudText)compactHudText.text=overlayVisible&&(!hudWorld||!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)||onboardHudOverride)?"HUD":"HUD +";
        if(compactMapBg)compactMapBg.color=mapVisible?new Color(.05f,.42f,.36f,.96f):new Color(.071f,.094f,.145f,.94f);
        if(compactMapText)compactMapText.color=mapVisible?F1Teal:White;
    }
    Image MiniGauge(Transform p,float x,float y,float w,float h,Color tint){
        var bar=Block(p,x,y,w,h,new Color(.15f,.19f,.28f,.92f));bar.GetComponent<Image>().sprite=null;bar.GetComponent<Image>().raycastTarget=false;
        var fill=Block(bar,0,0,W,H,tint).GetComponent<Image>();fill.sprite=panelSprite;fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;fill.fillAmount=1;fill.raycastTarget=false;return fill;
    }
    void DriverTab(int seat,string title){
        // 1:1 F1 Manager 24 Bottom-Corner Dual Driver Telemetry Card (432x112)
        int i=seat;float x=i==0?16:1152;int id=roster.playerSlot(i);Color color=TeamTint(roster.slotTeam(id/2).color);
        var p=Block(screen,x,776,432,112,HudCardBg);p.GetComponent<Image>().sprite=null;
        var btn=p.gameObject.AddComponent<Button>();btn.targetGraphic=p.GetComponent<Image>();managementTabs[i]=btn;
        var cols=btn.colors;cols.highlightedColor=F1CardHi;cols.pressedColor=F1Card;btn.colors=cols;
        btn.onClick.AddListener(()=>{managementSeat=managementSeat==i?-1:i;CloseHudPopup();ApplyCompactHud();});
        // Signature F1M24 team livery top + left frame
        Block(p,0,0,28,H,color).GetComponent<Image>().raycastTarget=false;
        Block(p,0,0,W,32,color).GetComponent<Image>().raycastTarget=false;
        // Position metallic badge box (left)
        var posBox=Block(p,44,68,266,430,new Color(.078f,.102f,.155f,.96f));posBox.GetComponent<Image>().sprite=null;posBox.GetComponent<Image>().raycastTarget=false;
        chipPos[i]=TimingText(p,"P—",44,68,266,430,27,White,TextAnchor.MiddleCenter,true);
        // Driver code + name + tap cue
        driverChip[i]=TimingText(p,title,336,62,920,250,21,White,TextAnchor.MiddleLeft,true);
        chipFuel[i]=TimingText(p,"▲ PITWALL",1180,62,380,250,14,F1Teal,TextAnchor.MiddleRight,true);
        // Compound circle/pill + telemetry readout
        var cBg=Block(p,336,336,120,220,new Color(.16f,.20f,.29f,.95f)).GetComponent<Image>();cBg.sprite=null;cBg.raycastTarget=false;
        chipCompoundBg[i]=cBg;
        chipCompound[i]=TimingText(p,"S",336,336,120,220,16,White,TextAnchor.MiddleCenter,true);
        chipTelemetry[i]=TimingText(p,"",478,336,1080,220,16,F1Sub,TextAnchor.MiddleLeft,true);
        // Dual F1M24 Live Telemetry Bars: TYRE LIFE (left) + ERS BATTERY (right)
        TimingText(p,"TYRE",44,610,180,140,12,F1Sub,TextAnchor.MiddleLeft,true);
        chipTyreFill[i]=MiniGauge(p,44,760,726,96,color);
        TimingText(p,"ERS",830,610,180,140,12,F1Teal,TextAnchor.MiddleLeft,true);
        chipErsFill[i]=MiniGauge(p,830,760,726,96,F1Teal);
    }
    void SetDriverChip(int seat,string posText,string title,string telemetry,string fuelText,float tyre,float ers,int compound){
        if(chipPos[seat])chipPos[seat].text=posText;
        if(driverChip[seat])driverChip[seat].text=title;
        if(chipTelemetry[seat])chipTelemetry[seat].text=telemetry;
        if(chipFuel[seat])chipFuel[seat].text=fuelText;
        var tCol=TyreTint(compound);
        if(chipCompound[seat]){chipCompound[seat].text=RaceSim.TYRE_LETTERS[Mathf.Clamp(compound,0,4)].ToString();chipCompound[seat].color=tCol;}
        if(chipCompoundBg[seat])chipCompoundBg[seat].color=new Color(tCol.r*.24f,tCol.g*.24f,tCol.b*.24f,.95f);
        if(chipTyreFill[seat]){
            chipTyreFill[seat].fillAmount=Mathf.Clamp01(tyre*.01f);
            chipTyreFill[seat].color=tyre<25f?F1Red:tyre<45f?F1Amber:tCol;
        }
        if(chipErsFill[seat])chipErsFill[seat].fillAmount=Mathf.Clamp01(ers*.01f);
    }
    void BuildRadio(){
        // 1:1 F1 Broadcast Team Radio Graphic with equalizer wave badge
        var p=Block(screen,1164,74,420,92,HudCardBg);radioRoot=p.gameObject;p.GetComponent<Image>().sprite=null;
        Block(p,0,0,22,H,F1Teal).GetComponent<Image>().raycastTarget=false;
        Block(p,0,0,W,34,F1Teal).GetComponent<Image>().raycastTarget=false;
        radioHeader=TimingText(p,"TEAM RADIO",52,58,1050,240,15,F1Teal,TextAnchor.MiddleLeft,true);
        TimingText(p,"▂▅▇▃▆▅▂",1120,48,430,260,17,F1Teal,TextAnchor.MiddleRight,false);
        radioText=Label(p,"",52,316,1500,540,18,White);
        radioRoot.SetActive(false);
    }
    void BuildCommentary(){
        commentary=new CommentaryDirector();commentarySpeech=screen.gameObject.AddComponent<CommentarySpeech>();
        // Clean bottom-center broadcast ticker between Driver 1 (16..448) and Driver 2 (1152..1584)
        var panel=Block(screen,462,804,676,84,HudShell);
        commentaryRoot=panel.gameObject;panel.GetComponent<Image>().sprite=null;panel.GetComponent<Image>().raycastTarget=false;
        Block(panel,0,0,W,36,F1Red).GetComponent<Image>().raycastTarget=false;
        TimingText(panel,"LIVE BROADCAST COMMENTARY",34,54,1520,240,13,F1Teal,TextAnchor.MiddleLeft,true);
        commentaryText=Label(panel,"",34,310,1520,560,18,White);
        commentaryRoot.SetActive(false);
    }
    void TickCommentary(){
        if(commentary==null||!commentaryRoot||race==null)return;
        string line=commentary.Observe(race);
        if(line!=null){if(commentarySpeech)commentarySpeech.Speak(line);commentaryText.text=line;commentaryUntil=Time.unscaledTime+5.5f;}
        commentaryRoot.SetActive(overlayVisible&&!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)&&Time.unscaledTime<commentaryUntil);
    }
    void BuildFastest(){
        // 1:1 Official F1 Purple Fastest Lap Broadcast Banner
        var p=Block(screen,1164,174,420,56,new Color(.11f,.04f,.20f,.95f));fastestRoot=p.gameObject;p.GetComponent<Image>().sprite=null;
        Block(p,0,0,26,H,FastPurple).GetComponent<Image>().raycastTarget=false;
        Block(p,0,0,W,36,FastPurple).GetComponent<Image>().raycastTarget=false;
        fastestName=TimingText(p,"",58,20,980,H-20,16,White,TextAnchor.MiddleLeft,true);
        fastestTime=TimingText(p,"",1020,20,530,H-20,20,FastPurple,TextAnchor.MiddleRight,true);
        fastestRoot.SetActive(false);
    }
    void CompactRadio(string message,string header="TEAM RADIO",bool force=false){
        if(!radioRoot||!radioHeader||!radioText||string.IsNullOrWhiteSpace(message))return;
        if(force||message!=lastHudRadio){lastHudRadio=message;radioHeader.text=header;radioText.text="\""+message+"\"";radioUntil=Time.unscaledTime+5.5f;radioRoot.SetActive(true);}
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
            if(id!=lastFastest||best<lastFastestTime-.0001f){lastFastest=id;lastFastestTime=best;fastestName.text="FASTEST LAP  ·  "+TimingDisplay.Code(race.driverName(id));fastestTime.text=FormatLap(best);fastestUntil=Time.unscaledTime+5.5f;}
        }
        if(fastestRoot)fastestRoot.SetActive(Time.unscaledTime<fastestUntil);
        TickCommentary();
        if(radioRoot)radioRoot.SetActive(Time.unscaledTime<radioUntil);
    }
}
}
