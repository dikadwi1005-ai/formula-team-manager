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
    Image[] speedStripBg;int[] speedStripValues;
    bool overlayVisible=true,onboardHudOverride;int managementSeat=-1;float radioUntil,fastestUntil;string lastHudRadio="";int lastRadioVersion=-1,lastFastest=-1;float lastFastestTime=float.PositiveInfinity;RaceControl.Event lastControlEvent;GameObject radioRoot,fastestRoot;Text radioHeader,fastestName,fastestTime;
    Text[] driverChip=new Text[2],chipPos=new Text[2],chipCompound=new Text[2],chipTelemetry=new Text[2],chipFuel=new Text[2],chipTyrePct=new Text[2],chipErsPct=new Text[2];
    Image[] chipTyreFill=new Image[2],chipErsFill=new Image[2],chipFuelFill=new Image[2],chipCompoundRing=new Image[2];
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
        chipTyreFill=new Image[2];chipErsFill=new Image[2];chipFuelFill=new Image[2];chipCompoundRing=new Image[2];
        chipTelemetry=new Text[2];chipPos=new Text[2];chipCompound=new Text[2];chipFuel=new Text[2];chipTyrePct=new Text[2];chipErsPct=new Text[2];
        speedStripBg=null;speedStripValues=null;
        managementSeat=-1;hudPopup=null;compactMapRoot=null;compactMapText=null;compactMapBg=null;sessionFlagBar=null;
        raceTowerRoot=sessionTowerRoot=null;sessionText=weatherText=profileText=null;managementPanels=new GameObject[2];managementTabs=new Button[2];
        compactSpeedText=compactCameraText=compactHudText=null;commentaryRoot=null;commentaryText=null;commentary=null;commentaryUntil=0;radioRoot=fastestRoot=null;radioText=radioHeader=fastestName=fastestTime=null;driverChip=new Text[2];lastRadioVersion=-1;lastControlEvent=null;lastFastest=-1;lastFastestTime=float.PositiveInfinity;radioUntil=fastestUntil=0;lastHudRadio="";
    }
    Button HudButton(Transform p,string value,float x,float y,float w,float h,Action action,bool selected=false,int textSize=20){
        var b=Btn(p,value,x,y,w,h,action,selected);
        var im=b.GetComponent<Image>();
        SkinChamfer(im);
        im.color=selected?F1Red:new Color(.074f,.098f,.152f,.94f);
        var t=ButtonText(b);t.fontSize=textSize;t.color=White;
        if(selected&&timingItalic)t.font=timingItalic;else if(menuBold)t.font=menuBold;
        return b;
    }
    void CloseHudPopup(){CancelCameraEdit();if(hudPopup){hudPopup.SetActive(false);Destroy(hudPopup);}hudPopup=null;}
    RectTransform HudPopup(string name,float x,float y,float w,float h){
        CloseHudPopup();
        var panel=Block(screen,x,y,w,h,new Color(.043f,.056f,.088f,.98f));
        Skin(panel.GetComponent<Image>());
        Block(panel,8,4,W-16,24,F1Red).GetComponent<Image>().raycastTarget=false;
        hudPopup=panel.gameObject;panel.SetAsLastSibling();return panel;
    }
    void BuildLiveRaceMap(){
        if(race==null)return;
        var panel=Block(screen,1274,236,310,206,HudCardBg);compactMapRoot=panel.gameObject;
        Skin(panel.GetComponent<Image>());
        Block(panel,10,4,W-20,18,F1Teal).GetComponent<Image>().raycastTarget=false;
        TimingText(panel,"LIVE TRACK MAP",42,24,1520,126,15,F1Teal,TextAnchor.MiddleLeft,true);
        var rect=Rect(panel,"Race map geometry",28,158,1544,716);
        raceMap=rect.gameObject.AddComponent<SessionTrackGraphic>();raceMap.raycastTarget=false;raceMap.BindRace(race);
        mapVisible=false;compactMapRoot.SetActive(false);
    }
    void RefreshLiveRaceMap(){if(raceMap&&raceMap.gameObject.activeInHierarchy)raceMap.SetVerticesDirty();}
    void CompactControls(RaceWorld target,Func<int> rate,Action<int> setRate,int[] rates,bool allowQuit){
        // 1:1 F1 Manager 24 Top-Right Direct 1-Tap Time Strip: [ II ] [ 1x ] [ 2x ] [ 4x ] [ 16x ]  |  [ TV ] [ MAP ] [ HUD ]
        int[] directRates=new int[Math.Min(4,Math.Max(1,rates.Length-1))];
        int k=0;
        for(int i=0;i<rates.Length&&k<directRates.Length;i++)if(rates[i]>0)directRates[k++]=rates[i];
        speedStripValues=directRates;
        speedStripBg=new Image[directRates.Length];

        var pauseBtn=HudButton(screen,"",970,10,54,52,()=>{CloseHudPopup();PauseCurrent();},false,20);
        HqIcon(pauseBtn.transform,"pause",400,220,800,560,White);
        optionalHudControls.Add(pauseBtn.gameObject);

        for(int i=0;i<directRates.Length;i++){
            int r=directRates[i];
            float bx=1030+i*62;
            var sb=HudButton(screen,r+"×",bx,10,56,52,()=>{CloseHudPopup();setRate(r);RefreshCompactControls(rate());},r==rate(),17);
            speedStripBg[i]=sb.GetComponent<Image>();
            optionalHudControls.Add(sb.gameObject);
        }

        var camBtn=HudButton(screen,"TV ▾",1290,10,136,52,()=>{
            if(hudPopup&&hudPopup.name=="Camera options"){CloseHudPopup();return;}
            float rowH=46f;int totalRows=compactCameraNames.Length+2;
            float cameraPopupHeight=totalRows*rowH+20;
            var p=HudPopup("Camera options",1210,70,256,cameraPopupHeight);p.name="Camera options";
            for(int i=0;i<compactCameraNames.Length;i++){int mode=i;HudButton(p,compactCameraNames[i],45,(i*rowH+12)*H/cameraPopupHeight,1510,(rowH-5)*H/cameraPopupHeight,()=>{
                target.SelectCamera(mode);onboardHudOverride=false;managementSeat=-1;CloseHudPopup();UpdateCameraText(target);
            },mode==target.CameraMode,18);}
            HudButton(p,"RESET ORBIT",45,(compactCameraNames.Length*rowH+12)*H/cameraPopupHeight,1510,(rowH-5)*H/cameraPopupHeight,()=>{target.ResetOrbit();CloseHudPopup();UpdateCameraText(target);},false,17);
            HudButton(p,"EDIT ONBOARD",45,((compactCameraNames.Length+1)*rowH+12)*H/cameraPopupHeight,1510,(rowH-5)*H/cameraPopupHeight,()=>OpenCameraEditor(target),false,17);
        },false,17);
        compactCameraText=ButtonText(camBtn);

        var mapBtn=HudButton(screen,"MAP",1432,10,76,52,()=>{
            mapVisible=!mapVisible;CloseHudPopup();ApplyCompactHud();
        },false,16);
        compactMapText=ButtonText(mapBtn);
        compactMapBg=mapBtn.GetComponent<Image>();

        compactHudText=ButtonText(HudButton(screen,"HUD",1514,10,70,52,()=>{
            if(BroadcastHudLayout.IsOnboard(target.CameraMode)){onboardHudOverride=!onboardHudOverride;if(onboardHudOverride)overlayVisible=true;}else overlayVisible=!overlayVisible;managementSeat=-1;CloseHudPopup();ApplyCompactHud();
        },false,16));

        optionalHudControls.Add(camBtn.gameObject);
        optionalHudControls.Add(mapBtn.gameObject);
        RefreshCompactControls(rate());ApplyCompactHud();
    }
    void RefreshCompactControls(int rate){
        if(speedStripBg!=null&&speedStripValues!=null){
            for(int i=0;i<speedStripBg.Length;i++){
                if(speedStripBg[i])speedStripBg[i].color=speedStripValues[i]==rate?F1Red:new Color(.074f,.098f,.152f,.94f);
            }
        }
        if(compactCameraText&&hudWorld)compactCameraText.text=compactCameraNames[hudWorld.CameraMode]+" ▾";
        if(compactHudText)compactHudText.text=overlayVisible&&(!hudWorld||!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)||onboardHudOverride)?"HUD":"HUD +";
        if(compactMapBg)compactMapBg.color=mapVisible?new Color(.05f,.42f,.36f,.96f):new Color(.074f,.098f,.152f,.94f);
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
        if(compactMapBg)compactMapBg.color=mapVisible?new Color(.05f,.42f,.36f,.96f):new Color(.074f,.098f,.152f,.94f);
        if(compactMapText)compactMapText.color=mapVisible?F1Teal:White;
    }
    Image MiniGauge(Transform p,float x,float y,float w,float h,Color tint){
        var bar=Block(p,x,y,w,h,new Color(.14f,.18f,.27f,.94f));bar.GetComponent<Image>().sprite=null;bar.GetComponent<Image>().raycastTarget=false;
        var fill=Block(bar,0,0,W,H,tint).GetComponent<Image>();fill.sprite=f1PillSprite;fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;fill.fillAmount=1;fill.raycastTarget=false;return fill;
    }
    void DriverTab(int seat,string title){
        // 1:1 F1 Manager 24 Bottom-Corner Driver Telemetry Wing (440x134) with circular Pirelli Tyre Ring + 3 live bars (TYRE/ERS/FUEL)
        if(!f1TyreRingSprite)EnsureTheme();
        int i=seat;float x=i==0?16:1144;int id=roster.playerSlot(i);Color color=TeamTint(roster.slotTeam(id/2).color);
        var p=Block(screen,x,754,440,134,HudCardBg);Skin(p.GetComponent<Image>());
        var btn=p.gameObject.AddComponent<Button>();btn.targetGraphic=p.GetComponent<Image>();managementTabs[i]=btn;
        var cols=btn.colors;cols.highlightedColor=new Color(1.16f,1.20f,1.28f,1f);cols.pressedColor=new Color(.76f,.80f,.88f,1f);btn.colors=cols;
        btn.onClick.AddListener(()=>{managementSeat=managementSeat==i?-1:i;CloseHudPopup();ApplyCompactHud();});

        // Team livery top & left accents
        Block(p,6,4,26,H-8,color).GetComponent<Image>().raycastTarget=false;
        Block(p,6,4,W-12,28,color).GetComponent<Image>().raycastTarget=false;

        // Position metallic chamfered box (left-top)
        var posBox=Block(p,46,56,246,360,new Color(.078f,.102f,.155f,.98f));SkinChamfer(posBox.GetComponent<Image>());posBox.GetComponent<Image>().raycastTarget=false;
        chipPos[i]=TimingText(p,"P—",46,56,246,360,26,White,TextAnchor.MiddleCenter,true);

        // Large Circular Pirelli Tyre Ring right below Position (left-bottom)
        var ringObj=Rect(p,"PirelliRing",68,448,200,390);
        var ringImg=ringObj.gameObject.AddComponent<Image>();ringImg.sprite=f1TyreRingSprite;ringImg.color=F1Red;ringImg.raycastTarget=false;
        chipCompoundRing[i]=ringImg;
        chipCompound[i]=TimingText(ringObj,"S",0,0,W,H,20,White,TextAnchor.MiddleCenter,true);

        // Header: Driver Code + Status + Pitwall chevron
        driverChip[i]=TimingText(p,title,322,52,920,210,21,White,TextAnchor.MiddleLeft,true);
        chipTelemetry[i]=TimingText(p,"▲ PITWALL",1180,52,384,210,14,F1Teal,TextAnchor.MiddleRight,true);

        // 3 Live Horizontal Telemetry Bars (exact F1M24 right-column bars: TYRE, ERS, FUEL)
        TimingText(p,"TYRE",322,296,210,150,13,F1Sub,TextAnchor.MiddleLeft,true);
        chipTyreFill[i]=MiniGauge(p,536,334,760,82,color);
        chipTyrePct[i]=TimingText(p,"100%",1310,296,254,150,14,White,TextAnchor.MiddleRight,true);

        TimingText(p,"ERS",322,494,210,150,13,F1Teal,TextAnchor.MiddleLeft,true);
        chipErsFill[i]=MiniGauge(p,536,532,760,82,F1Teal);
        chipErsPct[i]=TimingText(p,"100%",1310,494,254,150,14,F1Teal,TextAnchor.MiddleRight,true);

        TimingText(p,"FUEL",322,690,210,150,13,F1Amber,TextAnchor.MiddleLeft,true);
        chipFuelFill[i]=MiniGauge(p,536,728,760,82,F1Green);
        chipFuel[i]=TimingText(p,"+0.0L",1310,690,254,150,14,F1Green,TextAnchor.MiddleRight,true);
    }
    void SetDriverChip(int seat,string posText,string title,string modeTag,string fuelText,float tyre,float ers,int compound,float fuelFrac=0.6f){
        if(chipPos[seat])chipPos[seat].text=posText;
        if(driverChip[seat])driverChip[seat].text=title;
        if(chipTelemetry[seat])chipTelemetry[seat].text=modeTag;
        if(chipFuel[seat])chipFuel[seat].text=fuelText;
        if(chipTyrePct[seat])chipTyrePct[seat].text=Mathf.RoundToInt(tyre)+"%";
        if(chipErsPct[seat])chipErsPct[seat].text=Mathf.RoundToInt(ers)+"%";
        var tCol=TyreTint(compound);
        if(chipCompound[seat]){chipCompound[seat].text=RaceSim.TYRE_LETTERS[Mathf.Clamp(compound,0,4)].ToString();chipCompound[seat].color=tCol;}
        if(chipCompoundRing[seat])chipCompoundRing[seat].color=tCol;
        if(chipTyreFill[seat]){
            chipTyreFill[seat].fillAmount=Mathf.Clamp01(tyre*.01f);
            chipTyreFill[seat].color=tyre<25f?F1Red:tyre<45f?F1Amber:tCol;
        }
        if(chipErsFill[seat])chipErsFill[seat].fillAmount=Mathf.Clamp01(ers*.01f);
        if(chipFuelFill[seat]){
            chipFuelFill[seat].fillAmount=Mathf.Clamp01(fuelFrac);
            chipFuelFill[seat].color=fuelFrac<.32f?F1Red:fuelFrac<.48f?F1Amber:F1Green;
        }
    }
    void BuildRadio(){
        var p=Block(screen,1164,72,420,92,HudCardBg);radioRoot=p.gameObject;Skin(p.GetComponent<Image>());
        Block(p,8,6,22,H-12,F1Teal).GetComponent<Image>().raycastTarget=false;
        Block(p,8,4,W-16,32,F1Teal).GetComponent<Image>().raycastTarget=false;
        radioHeader=TimingText(p,"TEAM RADIO",52,58,1050,240,15,F1Teal,TextAnchor.MiddleLeft,true);
        TimingText(p,"▂▅▇▃▆▅▂",1120,48,430,260,17,F1Teal,TextAnchor.MiddleRight,false);
        radioText=Label(p,"",52,316,1500,540,18,White);
        radioRoot.SetActive(false);
    }
    void BuildCommentary(){
        commentary=new CommentaryDirector();commentarySpeech=screen.gameObject.AddComponent<CommentarySpeech>();
        var panel=Block(screen,470,802,660,86,HudShell);
        commentaryRoot=panel.gameObject;Skin(panel.GetComponent<Image>());panel.GetComponent<Image>().raycastTarget=false;
        Block(panel,10,4,W-20,34,F1Red).GetComponent<Image>().raycastTarget=false;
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
        var p=Block(screen,1164,172,420,56,new Color(.11f,.04f,.20f,.95f));fastestRoot=p.gameObject;Skin(p.GetComponent<Image>());
        Block(p,8,6,26,H-12,FastPurple).GetComponent<Image>().raycastTarget=false;
        Block(p,8,4,W-16,32,FastPurple).GetComponent<Image>().raycastTarget=false;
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
