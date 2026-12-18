using System;
using System.Collections.Generic;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    GameObject raceTowerRoot,sessionTowerRoot,compactMapRoot,hudPopup,hudDataOverlay;
    GameObject[] managementPanels=new GameObject[2];
    Button[] managementTabs=new Button[2];
    Text compactSpeedText,compactCameraText,compactHudText,compactMapText;
    Text topClockText,topAirTempText,topForecastText,topRainPctText;
    Text topTrackTempText,topSurfaceText,topWaterMmText,topRubberText,topGripText,topViewTitleText;
    Image topDataTabBg,topRaceTabBg,topMapTabBg,topPauseTabBg;
    Image[] drvHeaderBg=new Image[2],drvDrsBg=new Image[2],drvDamageIcon=new Image[2];
    Image[,] drvRailBg=new Image[2,4];
    Image[] drvPaceBtnBg=new Image[2],drvFuelBtnBg=new Image[2],drvErsBtnBg=new Image[2];
    Text[] drvPaceBtnLbl=new Text[2],drvFuelBtnLbl=new Text[2],drvErsBtnLbl=new Text[2];
    Text[] drvPosLbl=new Text[2],drvNameLbl=new Text[2],drvDrsLbl=new Text[2];
    Text[] drvTyrePctLbl=new Text[2],drvTyreTempLbl=new Text[2],drvTyreCharLbl=new Text[2];
    Image[] drvTyreRingImg=new Image[2];
    Image[,] drvPaceDots=new Image[2,5],drvFuelDots=new Image[2,3];
    Text[] drvFuelDeltaLbl=new Text[2],drvEngTempLbl=new Text[2];
    Text[] drvErsPctLbl=new Text[2],drvErsModeLbl=new Text[2];
    Image[] drvErsFillImg=new Image[2],drvErsSplitImg=new Image[2];
    GameObject[] drvCardRoot=new GameObject[2];
    int activeDriverPopupSeat=-1; // 0 or 1
    int activeDriverPopupKind=-1; // 0=PACE, 1=FUEL, 2=ERS, 3=OPTIONS, 4=PIT/DAMAGE, 5=STRATEGY GRAPH
    int hudDataTab=0; // 0=DRIVERS, 1=CAR CONDITION, 2=TRACK DETAILS

    bool overlayVisible=true,onboardHudOverride;int managementSeat=-1;float radioUntil,fastestUntil;string lastHudRadio="";int lastRadioVersion=-1,lastFastest=-1;float lastFastestTime=float.PositiveInfinity;RaceControl.Event lastControlEvent;GameObject radioRoot,fastestRoot;Text radioHeader,fastestName,fastestTime;
    readonly List<GameObject> optionalHudControls=new List<GameObject>();
    bool mapVisible=true;
    SessionTrackGraphic raceMap;RaceWorld hudWorld;CommentaryDirector commentary;CommentarySpeech commentarySpeech;GameObject commentaryRoot;Text commentaryText;float commentaryUntil;
    static readonly string[] compactCameraNames={"TV","CHASE","ONBOARD","HELI","REAR WING","ORBIT","REAR VIEW","FRONT","LEFT NOSE","RIGHT NOSE","HELMET CAM"};
    static readonly Color HudShell=new Color(.094f,.114f,.161f,.92f);
    static readonly Color HudCardBg=new Color(.098f,.118f,.168f,.94f);
    static readonly Color HudBorder=new Color(.36f,.42f,.54f,.58f);
    static readonly Color HudSubCell=new Color(.122f,.146f,.204f,.95f);

    void ResetCompactHud(RaceWorld target){
        CancelCameraEdit();raceMap=null;
        hudWorld=target;overlayVisible=true;onboardHudOverride=false;optionalHudControls.Clear();mapVisible=true;
        managementSeat=-1;hudPopup=null;hudDataOverlay=null;compactMapRoot=null;compactMapText=null;
        activeDriverPopupSeat=-1;activeDriverPopupKind=-1;hudDataTab=0;
        drvHeaderBg=new Image[2];drvDrsBg=new Image[2];drvDamageIcon=new Image[2];
        drvRailBg=new Image[2,4];
        drvPaceBtnBg=new Image[2];drvFuelBtnBg=new Image[2];drvErsBtnBg=new Image[2];
        drvPaceBtnLbl=new Text[2];drvFuelBtnLbl=new Text[2];drvErsBtnLbl=new Text[2];
        drvPosLbl=new Text[2];drvNameLbl=new Text[2];drvDrsLbl=new Text[2];
        drvTyrePctLbl=new Text[2];drvTyreTempLbl=new Text[2];drvTyreCharLbl=new Text[2];
        drvTyreRingImg=new Image[2];drvPaceDots=new Image[2,5];drvFuelDots=new Image[2,3];
        drvFuelDeltaLbl=new Text[2];drvEngTempLbl=new Text[2];drvErsPctLbl=new Text[2];drvErsModeLbl=new Text[2];
        drvErsFillImg=new Image[2];drvErsSplitImg=new Image[2];drvCardRoot=new GameObject[2];
        topClockText=topAirTempText=topForecastText=topRainPctText=null;
        topTrackTempText=topSurfaceText=topWaterMmText=topRubberText=topGripText=topViewTitleText=null;
        topDataTabBg=topRaceTabBg=topMapTabBg=topPauseTabBg=null;
        raceTowerRoot=sessionTowerRoot=null;sessionText=weatherText=profileText=null;
        managementPanels=new GameObject[2];managementTabs=new Button[2];
        compactSpeedText=compactCameraText=compactHudText=null;commentaryRoot=null;commentaryText=null;commentary=null;commentaryUntil=0;
        radioRoot=fastestRoot=null;radioText=radioHeader=fastestName=fastestTime=null;
        lastRadioVersion=-1;lastControlEvent=null;lastFastest=-1;lastFastestTime=float.PositiveInfinity;radioUntil=fastestUntil=0;lastHudRadio="";
    }

    Button HudButton(Transform p,string value,float x,float y,float w,float h,Action action,bool selected=false,int textSize=16){
        var rt=Block(p,x,y,w,h,selected?F1SelWhite:F1SlateHi);
        var im=rt.GetComponent<Image>();
        Skin(im);
        var btn=rt.gameObject.AddComponent<Button>();btn.targetGraphic=im;
        var colors=btn.colors;
        colors.highlightedColor=selected?Color.white:new Color(1.18f,1.22f,1.30f,1f);
        colors.pressedColor=new Color(.75f,.79f,.86f,1f);
        btn.colors=colors;
        var t=TimingText(rt,value,30,0,W-60,H,textSize,selected?F1DarkInk:White,TextAnchor.MiddleCenter);
        btn.onClick.AddListener(()=>action());
        return btn;
    }

    void CloseHudPopup(){
        CancelCameraEdit();
        if(hudPopup){hudPopup.SetActive(false);Destroy(hudPopup);}
        hudPopup=null;
        activeDriverPopupSeat=-1;activeDriverPopupKind=-1;
        RefreshDriverCardHighlights();
    }
    void CloseHudDataOverlay(){
        if(hudDataOverlay){hudDataOverlay.SetActive(false);Destroy(hudDataOverlay);}
        hudDataOverlay=null;
        if(topDataTabBg)topDataTabBg.color=F1SlateHi;
        if(topRaceTabBg)topRaceTabBg.color=F1SelWhite;
        if(topViewTitleText)topViewTitleText.text="RACE VIEW";
    }
    RectTransform HudPopup(string name,float x,float y,float w,float h){
        CloseHudPopup();
        var outer=Block(screen,x-1,y-1,w+2,h+2,HudBorder);
        var panel=Block(outer,1,1,W-2,H-2,HudCardBg);
        Skin(panel.GetComponent<Image>());
        hudPopup=outer.gameObject;outer.SetAsLastSibling();return panel;
    }

    // ── TOP-RIGHT: 1:1 F1M24 VIEW SWITCHER + WEATHER + TRACK CONDITIONS + FLOATING MAP (Image 1 & 2) ──
    void BuildTopRightF1M24Stack(bool isRace){
        // 1. View Switcher Bar (x=1306, y=14, w=278, h=76)
        var bar=Block(screen,1306,14,278,76,HudShell);
        optionalHudControls.Add(bar.gameObject);
        Block(bar,0,0,W,H,HudBorder).GetComponent<Image>().raycastTarget=false;
        Block(bar,6,12,W-12,H-24,HudShell).GetComponent<Image>().raycastTarget=false;

        // 4 top icon tabs: [DATA] [RACE VIEW (White active)] [MAP] [SETTINGS]
        var dTab=Block(bar,16,32,370,560,F1SlateHi);topDataTabBg=dTab.GetComponent<Image>();
        dTab.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(hudDataOverlay){CloseHudDataOverlay();}else{CloseHudPopup();OpenHudDataView();}
        });
        HqIcon(dTab,"bars",420,180,760,640,White);

        var rTab=Block(bar,402,32,400,560,F1SelWhite);topRaceTabBg=rTab.GetComponent<Image>();
        rTab.gameObject.AddComponent<Button>().onClick.AddListener(()=>{CloseHudDataOverlay();CloseHudPopup();});
        HqIcon(rTab,"flag",420,180,760,640,F1DarkInk);

        var mTab=Block(bar,818,32,370,560,F1SlateHi);topMapTabBg=mTab.GetComponent<Image>();
        mTab.gameObject.AddComponent<Button>().onClick.AddListener(()=>{mapVisible=!mapVisible;ApplyCompactHud();});
        HqIcon(mTab,"map",420,180,760,640,White);

        var sTab=Block(bar,1214,32,370,560,F1SlateHi);topPauseTabBg=sTab.GetComponent<Image>();
        sTab.gameObject.AddComponent<Button>().onClick.AddListener(()=>{CloseHudPopup();CloseHudDataOverlay();PauseCurrent();});
        HqIcon(sTab,"gear",420,180,760,640,White);

        topViewTitleText=TimingText(bar,"RACE VIEW",20,620,1560,340,13,White,TextAnchor.MiddleCenter);

        // 2. Clock & Air Weather Box (x=1306, y=98, w=278, h=64)
        var wBox=Block(screen,1306,98,278,64,HudShell);
        optionalHudControls.Add(wBox.gameObject);
        Block(wBox,0,0,W,H,HudBorder).GetComponent<Image>().raycastTarget=false;
        Block(wBox,6,14,W-12,H-28,HudShell).GetComponent<Image>().raycastTarget=false;
        Block(wBox,36,440,W-72,18,F1Divider).GetComponent<Image>().raycastTarget=false;
        topClockText=TimingText(wBox,"00:00:00",56,40,760,390,14,White,TextAnchor.MiddleLeft);
        topAirTempText=TimingText(wBox,"26.9°C",820,40,724,390,14,new Color(1f,.42f,.36f,1f),TextAnchor.MiddleRight);
        topForecastText=TimingText(wBox,"Dry forecast",56,470,920,390,13,F1Sub,TextAnchor.MiddleLeft);
        topRainPctText=TimingText(wBox,"0%",980,470,564,390,13,F1Cyan,TextAnchor.MiddleRight);

        // 3. TRACK CONDITIONS Box (x=1306, y=170, w=278, h=132)
        var tBox=Block(screen,1306,170,278,132,HudShell);
        optionalHudControls.Add(tBox.gameObject);
        Block(tBox,0,0,W,H,HudBorder).GetComponent<Image>().raycastTarget=false;
        Block(tBox,6,8,W-12,H-16,HudShell).GetComponent<Image>().raycastTarget=false;
        Block(tBox,36,225,W-72,10,F1Divider).GetComponent<Image>().raycastTarget=false;
        TimingText(tBox,"TRACK",56,22,720,196,13,F1Sub,TextAnchor.MiddleLeft);
        topTrackTempText=TimingText(tBox,"41.7°C",780,22,764,196,14,White,TextAnchor.MiddleRight);

        topSurfaceText=TimingText(tBox,"Dry",56,246,740,210,14,White,TextAnchor.MiddleLeft);
        topWaterMmText=TimingText(tBox,"0.00 mm",800,246,744,210,14,White,TextAnchor.MiddleRight);

        TimingText(tBox,"Rubber",56,462,640,210,14,F1Sub,TextAnchor.MiddleLeft);
        topRubberText=TimingText(tBox,"◆ Low",700,462,844,210,14,new Color(1f,.42f,.42f,1f),TextAnchor.MiddleRight);

        TimingText(tBox,"Grip",56,678,640,210,14,F1Sub,TextAnchor.MiddleLeft);
        topGripText=TimingText(tBox,"Normal",700,678,844,210,14,F1Green,TextAnchor.MiddleRight);

        // Keep weatherText pointing to topTrackTempText so ApplyCompactHud checks work seamlessly
        weatherText=topTrackTempText;
    }

    void BuildLiveRaceMap(){
        if(race==null)return;
        // 1:1 F1M24 Floating Track Map directly under Track Conditions (NO heavy card box!)
        var mapRect=Rect(screen,"Floating Race Track Map",1308,314,274,216);
        compactMapRoot=mapRect.gameObject;
        raceMap=mapRect.gameObject.AddComponent<SessionTrackGraphic>();
        raceMap.raycastTarget=false;
        raceMap.BindRace(race);
        mapVisible=true;
        compactMapRoot.SetActive(true);
    }
    void RefreshLiveRaceMap(){if(raceMap&&raceMap.gameObject.activeInHierarchy)raceMap.SetVerticesDirty();}

    // ── BOTTOM-CENTER: 1:1 F1M24 TIME CONTROL & CAMERA STRIP (Image 1 & 2: x=610..990, y=836) ──
    void CompactControls(RaceWorld target,Func<int> rate,Action<int> setRate,int[] rates,bool allowQuit){
        // Build Top-Right View/Weather/Track stack for both Race and Managed Practice/Quali
        BuildTopRightF1M24Stack(race!=null);

        int[] validRates=new int[Math.Max(1,rates.Length-1)];
        int k=0;for(int i=0;i<rates.Length;i++)if(rates[i]>0&&k<validRates.Length)validRates[k++]=rates[i];

        // Left Time Control Pill: [ II ]  <  1x  >  (x=612, y=834, w=182, h=48)
        var tPill=Block(screen,612,834,182,48,HudShell);
        optionalHudControls.Add(tPill.gameObject);
        Block(tPill,0,0,W,H,HudBorder).GetComponent<Image>().raycastTarget=false;
        Block(tPill,8,16,W-16,H-32,HudShell).GetComponent<Image>().raycastTarget=false;

        var pauseBtn=Block(tPill,16,32,420,836,F1SlateHi);
        pauseBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{CloseHudPopup();PauseCurrent();});
        HqIcon(pauseBtn,"pause",380,220,840,560,White);

        var slower=Block(tPill,460,32,270,836,new Color(0,0,0,.001f));
        slower.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            int cur=rate();int idx=Array.IndexOf(validRates,cur);
            if(idx<0)idx=0;else idx=Math.Max(0,idx-1);
            setRate(validRates[idx]);RefreshCompactControls(rate());
        });
        TimingText(slower,"‹",0,0,W,H,18,F1Sub,TextAnchor.MiddleCenter);

        compactSpeedText=TimingText(tPill,"1×",720,32,590,836,16,White,TextAnchor.MiddleCenter);

        var faster=Block(tPill,1310,32,270,836,new Color(0,0,0,.001f));
        faster.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            int cur=rate();int idx=Array.IndexOf(validRates,cur);
            if(idx<0)idx=0;else idx=Math.Min(validRates.Length-1,idx+1);
            setRate(validRates[idx]);RefreshCompactControls(rate());
        });
        TimingText(faster,"›",0,0,W,H,18,F1Sub,TextAnchor.MiddleCenter);

        // Right Camera & HUD Pill: [ MAP ]  <  [CAM]  >  (x=806, y=834, w=184, h=48)
        var cPill=Block(screen,806,834,184,48,HudShell);
        optionalHudControls.Add(cPill.gameObject);
        Block(cPill,0,0,W,H,HudBorder).GetComponent<Image>().raycastTarget=false;
        Block(cPill,8,16,W-16,H-32,HudShell).GetComponent<Image>().raycastTarget=false;

        var mapQuick=Block(cPill,16,32,370,836,F1SlateHi);
        mapQuick.gameObject.AddComponent<Button>().onClick.AddListener(()=>{mapVisible=!mapVisible;ApplyCompactHud();});
        HqIcon(mapQuick,"map",320,200,960,600,White);

        var camPrev=Block(cPill,406,32,250,836,new Color(0,0,0,.001f));
        camPrev.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            int m=(target.CameraMode+compactCameraNames.Length-1)%compactCameraNames.Length;
            target.SelectCamera(m);onboardHudOverride=false;CloseHudPopup();UpdateCameraText(target);
        });
        TimingText(camPrev,"‹",0,0,W,H,18,F1Sub,TextAnchor.MiddleCenter);

        var camMid=Block(cPill,656,32,680,836,F1SlateHi);
        camMid.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(hudPopup&&hudPopup.name=="Camera options"){CloseHudPopup();return;}
            float rowH=40f;int totalRows=compactCameraNames.Length+2;
            float popH=totalRows*rowH+16;
            var p=HudPopup("Camera options",774,826-popH,240,popH);p.name="Camera options";
            for(int i=0;i<compactCameraNames.Length;i++){int mode=i;HudButton(p,compactCameraNames[i],45,(i*rowH+8)*H/popH,1510,(rowH-4)*H/popH,()=>{
                target.SelectCamera(mode);onboardHudOverride=false;CloseHudPopup();UpdateCameraText(target);
            },mode==target.CameraMode,15);}
            HudButton(p,"RESET ORBIT",45,(compactCameraNames.Length*rowH+8)*H/popH,1510,(rowH-4)*H/popH,()=>{target.ResetOrbit();CloseHudPopup();UpdateCameraText(target);},false,14);
            HudButton(p,"HIDE / SHOW HUD",45,((compactCameraNames.Length+1)*rowH+8)*H/popH,1510,(rowH-4)*H/popH,()=>{
                if(BroadcastHudLayout.IsOnboard(target.CameraMode)){onboardHudOverride=!onboardHudOverride;if(onboardHudOverride)overlayVisible=true;}else overlayVisible=!overlayVisible;CloseHudPopup();ApplyCompactHud();
            },false,14);
        });
        HqIcon(camMid,"camera",120,220,420,560,White);
        compactCameraText=TimingText(camMid,"TV",540,0,1020,H,12,White,TextAnchor.MiddleCenter);

        var camNext=Block(cPill,1340,32,240,836,new Color(0,0,0,.001f));
        camNext.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            int m=(target.CameraMode+1)%compactCameraNames.Length;
            target.SelectCamera(m);onboardHudOverride=false;CloseHudPopup();UpdateCameraText(target);
        });
        TimingText(camNext,"›",0,0,W,H,18,F1Sub,TextAnchor.MiddleCenter);

        // Subtle floating HUD restore button when HUD is hidden
        var hudRestore=HudButton(screen,"HUD +",1512,844,72,38,()=>{
            if(BroadcastHudLayout.IsOnboard(target.CameraMode)){onboardHudOverride=true;overlayVisible=true;}else overlayVisible=true;ApplyCompactHud();
        },false,13);
        compactHudText=ButtonText(hudRestore);
        hudRestore.gameObject.SetActive(false);

        RefreshCompactControls(rate());ApplyCompactHud();
    }

    void RefreshCompactControls(int rate){
        if(compactSpeedText)compactSpeedText.text=rate<=0?"II":rate+"×";
        if(compactCameraText&&hudWorld)compactCameraText.text=compactCameraNames[hudWorld.CameraMode];
        if(topMapTabBg)topMapTabBg.color=mapVisible?F1SlateHi:new Color(.075f,.090f,.128f,.85f);
    }

    void ApplyCompactHud(){
        if(!hudWorld)return;bool onboard=BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)&&!onboardHudOverride;
        bool showUi=overlayVisible&&!onboard;
        if(!showUi){CloseHudPopup();CloseHudDataOverlay();}
        if(raceTowerRoot)raceTowerRoot.SetActive(BroadcastHudLayout.ShowTiming(overlayVisible,onboard));
        if(sessionTowerRoot)sessionTowerRoot.SetActive(BroadcastHudLayout.ShowTiming(overlayVisible,onboard));
        foreach(var ob in optionalHudControls)if(ob)ob.SetActive(showUi);
        if(compactMapRoot)compactMapRoot.SetActive(showUi&&mapVisible);
        for(int i=0;i<2;i++){
            if(drvCardRoot[i])drvCardRoot[i].SetActive(showUi);
            if(managementPanels[i])managementPanels[i].SetActive(showUi&&managementSeat==i);
            if(managementTabs[i])managementTabs[i].gameObject.SetActive(showUi);
        }
        if(compactHudText)compactHudText.transform.parent.gameObject.SetActive(!showUi);
        if(radioRoot)radioRoot.SetActive(showUi&&Time.unscaledTime<radioUntil);
        if(commentaryRoot)commentaryRoot.SetActive(showUi&&Time.unscaledTime<commentaryUntil);
    }

    // ── BOTTOM-LEFT & BOTTOM-RIGHT: 1:1 F1 MANAGER 24 DRIVER COMMAND CARDS (Image 1, 2 & 3) ──
    void BuildF1DriverCard(int seat,bool isRace){
        if(!f1TyreRingSprite)EnsureTheme();
        int i=seat;
        float x=i==0?16:1066;
        int id=roster.playerSlot(i);
        var drv=roster.slotDriver(id);
        string lastName=drv.name.Contains(" ")?drv.name.Substring(drv.name.LastIndexOf(' ')+1).ToUpperInvariant():drv.name.ToUpperInvariant();
        Color tCol=TeamTint(roster.slotTeam(id/2).color);

        // Outer border shell (518 x 186 at y=696)
        var outer=Block(screen,x,696,518,186,HudBorder);
        drvCardRoot[i]=outer.gameObject;
        var card=Block(outer,4,6,W-8,H-12,HudCardBg);card.GetComponent<Image>().raycastTarget=false;

        // 1. HEADER STRIP (h=38 -> normalized y=0..204)
        var hdr=Block(card,0,0,W,204,i==hudFocusSeat?F1SelWhite:new Color(.115f,.138f,.192f,.98f));
        drvHeaderBg[i]=hdr.GetComponent<Image>();
        hdr.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            hudFocusSeat=i;
            if(race!=null&&world)world.Focus(roster.playerSlot(i));
            else if(weekendFlow?.Active!=null){managedFocus=roster.playerSlot(i);UpdateManagedWorld();}
            RefreshDriverCardHighlights();
            if(race!=null)RefreshRaceTower();
        });
        drvPosLbl[i]=TimingText(hdr,"1",24,0,120,H,18,i==hudFocusSeat?F1DarkInk:White,TextAnchor.MiddleCenter);
        Block(hdr,150,210,16,580,tCol).GetComponent<Image>().raycastTarget=false;
        drvNameLbl[i]=TimingText(hdr,lastName,188,0,860,H,17,i==hudFocusSeat?F1DarkInk:White,TextAnchor.MiddleLeft);

        // Damage indicator icon + [DRS] Pill on right of header (Image 1 & Image 3!)
        var dmgRt=Rect(hdr,"DmgIcon",1140,200,90,600);
        var dmgIc=dmgRt.gameObject.AddComponent<MenuIconGraphic>();dmgIc.Kind="wrench";dmgIc.color=new Color(.48f,.54f,.64f,.55f);dmgIc.raycastTarget=false;
        var drsBox=Block(hdr,1270,150,296,700,new Color(.24f,.28f,.36f,.55f));
        drvDrsBg[i]=drsBox.GetComponent<Image>();drvDrsBg[i].raycastTarget=false;
        drvDrsLbl[i]=TimingText(drsBox,"DRS",0,0,W,H,14,new Color(.60f,.65f,.74f,.85f),TextAnchor.MiddleCenter);

        // Divider below header
        Block(card,0,204,W,8,HudBorder).GetComponent<Image>().raycastTarget=false;

        // 2. LEFT VERTICAL 4-ICON RAIL (x=0..158, y=212..900)
        string[] railIcons={"car","helmet","wrench","chart"};
        for(int r=0;r<4;r++){
            int rIdx=r;float ry=212+r*172;
            var rb=Block(card,0,ry,158,168,r==0?F1SelWhite:new Color(.110f,.132f,.184f,.96f));
            drvRailBg[i,r]=rb.GetComponent<Image>();
            rb.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                if(!isRace){
                    if(rIdx==2){PauseCurrent();ShowEngineering(i,true);}
                    else{managementSeat=managementSeat==i?-1:i;ApplyCompactHud();}
                    return;
                }
                if(rIdx==0){CloseHudPopup();}
                else if(rIdx==1)ToggleDriverPopup(i,3); // Driver Options
                else if(rIdx==2)ToggleDriverPopup(i,4); // Pit & Car Condition
                else if(rIdx==3)ToggleDriverPopup(i,5); // Strategy Wear Graph (Image 2!)
            });
            HqIcon(rb,railIcons[r],320,180,960,640,r==0?F1DarkInk:F1Sub);
            if(r<3)Block(card,0,ry+168,158,4,HudBorder).GetComponent<Image>().raycastTarget=false;
        }
        // Vertical separator after icon rail
        Block(card,158,212,6,688,HudBorder).GetComponent<Image>().raycastTarget=false;

        // 3. THREE TELEMETRY / COMMAND COLUMNS: PACE | FUEL | ERS (each w=478 -> x=164, 644, 1124)
        // ── COL 1: PACE (x=164..640) ──
        var paceCol=Block(card,164,212,474,688,new Color(.088f,.108f,.156f,.92f));
        paceCol.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(!isRace){managementSeat=managementSeat==i?-1:i;ApplyCompactHud();return;}
            ToggleDriverPopup(i,0);
        });
        var tRingRt=Rect(paceCol,"PirelliRing",68,68,260,210);
        var tRing=tRingRt.gameObject.AddComponent<Image>();tRing.sprite=f1TyreRingSprite;tRing.color=F1Red;tRing.raycastTarget=false;
        drvTyreRingImg[i]=tRing;
        drvTyreCharLbl[i]=TimingText(tRingRt,"S",0,0,W,H,14,F1Red,TextAnchor.MiddleCenter);
        drvTyrePctLbl[i]=TimingText(paceCol,"96%",560,60,960,220,18,White,TextAnchor.MiddleRight);

        HqIcon(paceCol,"tyre",76,320,230,190,F1Sub);
        drvTyreTempLbl[i]=TimingText(paceCol,"92 °C",520,310,1000,210,17,F1Sub,TextAnchor.MiddleRight);

        // 5 Colored Pace Dots (exact F1M24 dot indicator!)
        for(int d=0;d<5;d++){
            var dot=Block(paceCol,340+d*196,568,116,96,new Color(.24f,.28f,.36f,.75f));
            SkinPill(dot.GetComponent<Image>());dot.GetComponent<Image>().raycastTarget=false;
            drvPaceDots[i,d]=dot.GetComponent<Image>();
        }
        var paceFoot=Block(paceCol,0,716,W,184,F1SlateHi);drvPaceBtnBg[i]=paceFoot.GetComponent<Image>();drvPaceBtnBg[i].raycastTarget=false;
        drvPaceBtnLbl[i]=TimingText(paceFoot,"PACE",70,0,W-140,H,14,White,TextAnchor.MiddleLeft);

        Block(card,638,212,6,688,HudBorder).GetComponent<Image>().raycastTarget=false;

        // ── COL 2: FUEL (x=644..1118) ──
        var fuelCol=Block(card,644,212,474,688,new Color(.088f,.108f,.156f,.92f));
        fuelCol.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(!isRace){managementSeat=managementSeat==i?-1:i;ApplyCompactHud();return;}
            ToggleDriverPopup(i,1);
        });
        HqIcon(fuelCol,"fuel",76,68,230,200,White);
        drvFuelDeltaLbl[i]=TimingText(fuelCol,"+0.4 Δ",480,60,1040,220,17,White,TextAnchor.MiddleRight);

        HqIcon(fuelCol,"engine",76,320,230,190,F1Sub);
        drvEngTempLbl[i]=TimingText(fuelCol,"114 °C",520,310,1000,210,17,new Color(1f,.45f,.36f,1f),TextAnchor.MiddleRight);

        // 3 Colored Fuel Dots
        for(int d=0;d<3;d++){
            var dot=Block(fuelCol,520+d*220,568,124,96,new Color(.24f,.28f,.36f,.75f));
            SkinPill(dot.GetComponent<Image>());dot.GetComponent<Image>().raycastTarget=false;
            drvFuelDots[i,d]=dot.GetComponent<Image>();
        }
        var fuelFoot=Block(fuelCol,0,716,W,184,F1SlateHi);drvFuelBtnBg[i]=fuelFoot.GetComponent<Image>();drvFuelBtnBg[i].raycastTarget=false;
        drvFuelBtnLbl[i]=TimingText(fuelFoot,"FUEL",70,0,W-140,H,14,White,TextAnchor.MiddleLeft);

        Block(card,1118,212,6,688,HudBorder).GetComponent<Image>().raycastTarget=false;

        // ── COL 3: ERS (x=1124..1598) ──
        var ersCol=Block(card,1124,212,474,688,new Color(.088f,.108f,.156f,.92f));
        ersCol.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(!isRace){managementSeat=managementSeat==i?-1:i;ApplyCompactHud();return;}
            ToggleDriverPopup(i,2);
        });
        drvErsPctLbl[i]=TimingText(ersCol,"100%",64,60,640,220,17,F1Amber,TextAnchor.MiddleLeft);
        // Yellow Battery Gauge Box (exact F1M24 right-top yellow outline!)
        var batOut=Block(ersCol,760,104,760,136,F1Amber);batOut.GetComponent<Image>().raycastTarget=false;
        var batIn=Block(batOut,40,120,W-80,H-240,new Color(.10f,.12f,.17f,1f));batIn.GetComponent<Image>().raycastTarget=false;
        var batFill=Block(batIn,0,0,W,H,F1Amber).GetComponent<Image>();batFill.sprite=null;batFill.type=Image.Type.Filled;batFill.fillMethod=Image.FillMethod.Horizontal;batFill.fillOrigin=0;batFill.fillAmount=1f;batFill.raycastTarget=false;
        drvErsFillImg[i]=batFill;

        // Harvest / Deploy split indicator bar
        Block(ersCol,80,382,660,72,new Color(.24f,.28f,.36f,.75f)).GetComponent<Image>().raycastTarget=false;
        var splFill=Block(ersCol,840,382,680,72,F1Amber).GetComponent<Image>();splFill.sprite=null;splFill.type=Image.Type.Filled;splFill.fillMethod=Image.FillMethod.Horizontal;splFill.fillOrigin=0;splFill.fillAmount=.7f;splFill.raycastTarget=false;
        drvErsSplitImg[i]=splFill;

        drvErsModeLbl[i]=TimingText(ersCol,"N",80,520,1440,180,18,F1Sub,TextAnchor.MiddleCenter);

        var ersFoot=Block(ersCol,0,716,W,184,F1SlateHi);drvErsBtnBg[i]=ersFoot.GetComponent<Image>();drvErsBtnBg[i].raycastTarget=false;
        drvErsBtnLbl[i]=TimingText(ersFoot,"ERS",70,0,W-140,H,14,White,TextAnchor.MiddleLeft);
    }

    void RefreshDriverCardHighlights(){
        for(int i=0;i<2;i++){
            bool foc=i==hudFocusSeat;
            if(drvHeaderBg[i])drvHeaderBg[i].color=foc?F1SelWhite:new Color(.115f,.138f,.192f,.98f);
            if(drvPosLbl[i])drvPosLbl[i].color=foc?F1DarkInk:White;
            if(drvNameLbl[i])drvNameLbl[i].color=foc?F1DarkInk:White;

            bool openHere=activeDriverPopupSeat==i;
            bool pOpen=openHere&&activeDriverPopupKind==0;
            bool fOpen=openHere&&activeDriverPopupKind==1;
            bool eOpen=openHere&&activeDriverPopupKind==2;
            if(drvPaceBtnBg[i])drvPaceBtnBg[i].color=pOpen?F1SelWhite:F1SlateHi;
            if(drvPaceBtnLbl[i])drvPaceBtnLbl[i].color=pOpen?F1DarkInk:White;
            if(drvFuelBtnBg[i])drvFuelBtnBg[i].color=fOpen?F1SelWhite:F1SlateHi;
            if(drvFuelBtnLbl[i])drvFuelBtnLbl[i].color=fOpen?F1DarkInk:White;
            if(drvErsBtnBg[i])drvErsBtnBg[i].color=eOpen?F1SelWhite:F1SlateHi;
            if(drvErsBtnLbl[i])drvErsBtnLbl[i].color=eOpen?F1DarkInk:White;

            int activeRail=!openHere||activeDriverPopupKind<=2?0:activeDriverPopupKind==3?1:activeDriverPopupKind==4?2:3;
            for(int r=0;r<4;r++){
                if(!drvRailBg[i,r])continue;
                bool sel=r==activeRail;
                drvRailBg[i,r].color=sel?F1SelWhite:new Color(.110f,.132f,.184f,.96f);
                var ic=drvRailBg[i,r].GetComponentInChildren<MenuIconGraphic>();
                if(ic)ic.color=sel?F1DarkInk:F1Sub;
            }
        }
    }

    void ToggleDriverPopup(int seat,int kind){
        if(activeDriverPopupSeat==seat&&activeDriverPopupKind==kind){CloseHudPopup();return;}
        hudFocusSeat=seat;
        if(race!=null&&world)world.Focus(roster.playerSlot(seat));
        OpenDriverCommandPopup(seat,kind);
    }

    // ── 1:1 F1M24 COMMAND POPUPS DIRECTLY ABOVE DRIVER CARD (Image 2 Strategy Graph & Image 3 FUEL COMMANDS!) ──
    void OpenDriverCommandPopup(int seat,int kind){
        if(race==null)return;
        var c=race.cars[roster.playerSlot(seat)];
        float x=seat==0?16:1066,w=518;
        float h=kind==0?296:kind==5?246:kind==4?312:248;
        var p=HudPopup("DriverCmd",x,688-h,w,h);
        activeDriverPopupSeat=seat;activeDriverPopupKind=kind;
        RefreshDriverCardHighlights();

        string title=kind==0?"PACE COMMANDS":kind==1?"FUEL COMMANDS":kind==2?"ERS COMMANDS":kind==3?"DRIVING OPTIONS":kind==4?"CAR CONDITION & PIT STOP":"ACTIVE RACE STRATEGY";
        TimingText(p,title,48,24*H/h,1260,34*H/h,16,White,TextAnchor.MiddleLeft);
        HudButton(p,"✕",1410,16*H/h,146,34*H/h,CloseHudPopup,false,14);
        Block(p,36,64*H/h,W-72,4*H/h,HudBorder).GetComponent<Image>().raycastTarget=false;

        if(kind==0){
            // PACE COMMANDS (5 radio rows: Attack -> Conserve, exact F1M24 dots!)
            string[] names={"Attack","Aggressive","Standard","Light","Conserve"};
            string[] effects={"++ Pace · High Heat","+ Pace · Warm","Balanced","Cool · Save","Max Save"};
            int[] mapIdx={4,3,2,1,0};
            for(int r=0;r<5;r++){
                int lvl=mapIdx[r];bool sel=c.pace==lvl;
                float ry=(74+r*42)*H/h,rh=38*H/h;
                var row=Block(p,36,ry,W-72,rh,sel?new Color(.19f,.26f,.42f,.98f):HudSubCell);
                row.gameObject.AddComponent<Button>().onClick.AddListener(()=>{race.SetDriverCommand(c.id,0,lvl);RefreshRace();OpenDriverCommandPopup(seat,0);});
                if(sel)Block(row,0,0,18,H,F1Cyan).GetComponent<Image>().raycastTarget=false;
                TimingText(row,(sel?"●  ":"○  ")+names[r],44,0,660,H,15,White,TextAnchor.MiddleLeft);
                TimingText(row,effects[r],720,0,820,H,13,sel?F1Cyan:F1Sub,TextAnchor.MiddleRight);
            }
        }else if(kind==1){
            // FUEL COMMANDS (1:1 Image 3 Top-Right: Push ••• / Balanced •• / Conserve •!)
            TimingText(p,"COMMANDS",48,72*H/h,600,24*H/h,12,F1Sub,TextAnchor.MiddleLeft);
            TimingText(p,"PACE",940,72*H/h,240,24*H/h,12,F1Sub,TextAnchor.MiddleCenter);
            TimingText(p,"FUEL / LAP",1220,72*H/h,320,24*H/h,12,F1Sub,TextAnchor.MiddleCenter);
            string[] names={"Push","Balanced","Conserve"};
            string[] pImp={"✓ Faster","—","+ Slower"};
            string[] fImp={"▲▲ High","— Normal","▼▼ Save"};
            int[] mapIdx={2,1,0};
            for(int r=0;r<3;r++){
                int lvl=mapIdx[r];bool sel=c.fuelMode==lvl;
                float ry=(102+r*44)*H/h,rh=40*H/h;
                var row=Block(p,36,ry,W-72,rh,sel?new Color(.19f,.26f,.42f,.98f):HudSubCell);
                row.gameObject.AddComponent<Button>().onClick.AddListener(()=>{race.SetDriverCommand(c.id,2,lvl);RefreshRace();OpenDriverCommandPopup(seat,1);});
                if(sel)Block(row,0,0,18,H,F1Cyan).GetComponent<Image>().raycastTarget=false;
                TimingText(row,(sel?"●  ":"○  ")+names[r],44,0,760,H,15,White,TextAnchor.MiddleLeft);
                TimingText(row,pImp[r],860,0,320,H,13,r==0?F1Green:F1Sub,TextAnchor.MiddleCenter);
                TimingText(row,fImp[r],1180,0,360,H,13,r==0?new Color(1f,.42f,.42f,1f):r==2?F1Cyan:F1Sub,TextAnchor.MiddleCenter);
            }
        }else if(kind==2){
            // ERS COMMANDS (Deploy / Neutral / Harvest)
            string[] names={"Deploy","Neutral","Harvest"};
            string[] desc={"Max Straight Speed · Drains ERS","Balanced Auto Deployment","Recharges Battery · Slight Pace Loss"};
            int[] mapIdx={2,1,0};
            for(int r=0;r<3;r++){
                int lvl=mapIdx[r];bool sel=c.energyMode==lvl;
                float ry=(82+r*48)*H/h,rh=42*H/h;
                var row=Block(p,36,ry,W-72,rh,sel?new Color(.19f,.26f,.42f,.98f):HudSubCell);
                row.gameObject.AddComponent<Button>().onClick.AddListener(()=>{race.SetDriverCommand(c.id,1,lvl);RefreshRace();OpenDriverCommandPopup(seat,2);});
                if(sel)Block(row,0,0,18,H,F1Amber).GetComponent<Image>().raycastTarget=false;
                TimingText(row,(sel?"●  ":"○  ")+names[r],44,0,460,H,15,White,TextAnchor.MiddleLeft);
                TimingText(row,desc[r],520,0,1020,H,13,sel?F1Amber:F1Sub,TextAnchor.MiddleRight);
            }
        }else if(kind==3){
            // DRIVING OPTIONS (Overtake, Defend, Avoid Kerbs, Clean Air)
            string[] ovt={"Low","Standard","High"};
            string[] def={"Passive","Standard","Always Defend"};
            HudButton(p,"OVERTAKE AGGRESSION:  "+ovt[Mathf.Clamp(c.attackMode,0,2)],36,76*H/h,W-72,38*H/h,()=>{c.attackMode=(c.attackMode+1)%3;RefreshRace();OpenDriverCommandPopup(seat,3);},c.attackMode==2,14);
            HudButton(p,"DEFEND APPROACH:  "+def[Mathf.Clamp(c.defendMode,0,2)],36,120*H/h,W-72,38*H/h,()=>{c.defendMode=(c.defendMode+1)%3;RefreshRace();OpenDriverCommandPopup(seat,3);},c.defendMode==2,14);
            HudButton(p,"AVOID HIGH RISK KERBS:  "+(c.avoidKerbs?"ON":"OFF"),36,164*H/h,750,38*H/h,()=>{c.avoidKerbs=!c.avoidKerbs;RefreshRace();OpenDriverCommandPopup(seat,3);},c.avoidKerbs,13);
            HudButton(p,"DRIVE IN CLEAN AIR:  "+(c.cleanAir?"ON":"OFF"),814,164*H/h,750,38*H/h,()=>{c.cleanAir=!c.cleanAir;RefreshRace();OpenDriverCommandPopup(seat,3);},c.cleanAir,13);
        }else if(kind==4){
            // CAR CONDITION & PIT STOP
            int fw=Mathf.RoundToInt((1f-Mathf.Clamp01(c.frontWingDamage))*100f);
            int bd=Mathf.RoundToInt((1f-Mathf.Clamp01(c.bodyDamage))*100f);
            int rw=Mathf.RoundToInt((1f-Mathf.Clamp01(c.rearWingDamage))*100f);
            TimingText(p,"FRONT WING: "+fw+"%   ·   BODY: "+bd+"%   ·   REAR WING: "+rw+"%",44,74*H/h,W-88,28*H/h,13,fw<90||bd<90||rw<90?F1Amber:F1Green,TextAnchor.MiddleCenter);
            TimingText(p,"SELECT NEXT COMPOUND",44,110*H/h,W-88,24*H/h,12,F1Sub,TextAnchor.MiddleLeft);
            for(int t=0;t<5;t++){
                int comp=t;
                var tb=HudButton(p,RaceSim.TYRE_LETTERS[t]+" ("+c.tyreStock[t]+")",36+t*306,138*H/h,292,42*H/h,()=>{race.SetDriverCommand(c.id,3,comp);RefreshRace();OpenDriverCommandPopup(seat,4);},c.nextTyre==t,14);
                tb.interactable=c.tyreStock[t]>0;
            }
            var plan=weekend.drivers[seat];
            HudButton(p,plan.autoBox?"AUTO PIT: ON":"AUTO PIT: OFF",36,192*H/h,750,42*H/h,()=>{plan.autoBox=!plan.autoBox;OpenDriverCommandPopup(seat,4);},plan.autoBox,14);
            HudButton(p,c.replaceFrontWing?"FRONT WING: REPLACE":"FRONT WING: KEEP",814,192*H/h,750,42*H/h,()=>{if(c.pit<2)c.replaceFrontWing=!c.replaceFrontWing;OpenDriverCommandPopup(seat,4);},c.replaceFrontWing,14);
            var boxBtn=HudButton(p,c.pit==1?"CANCEL PIT CALL":"BOX THIS LAP  ›",36,246*H/h,W-72,50*H/h,()=>{race.callPit(c.id);CloseHudPopup();RefreshRace();},true,16);
            boxBtn.GetComponent<Image>().color=F1Red;ButtonText(boxBtn).color=White;
            boxBtn.interactable=c.pit<2&&c.finish<=0;
        }else if(kind==5){
            // 1:1 IMAGE 2 LIVE STRATEGY TYRE DEGRADATION GRAPH POPUP ABOVE DRIVER CARD!!
            var gRt=Rect(p,"LiveStrategyWearGraph",36,74*H/h,W-72,110*H/h);
            var wg=gRt.gameObject.AddComponent<StrategyWearGraphic>();wg.raycastTarget=false;
            wg.BindWeekend(weekend,seat,Math.Min(race.laps,c.lap+1));
            var dr=weekend.drivers[seat];
            string stints="";for(int s=0;s<=dr.stops;s++)stints+=(s>0?"  →  ":"")+RaceSim.TYRE_LETTERS[dr.compound[s]]+(s>0?" (L"+dr.boxLap[s]+")":"");
            TimingText(p,"STRATEGY A:  "+stints+"  ·  "+(dr.autoBox?"AUTO PIT ON":"MANUAL"),44,192*H/h,1040,42*H/h,13,F1Cyan,TextAnchor.MiddleLeft);
            HudButton(p,"PIT OPTIONS ›",1120,192*H/h,440,42*H/h,()=>OpenDriverCommandPopup(seat,4),false,13);
        }
    }

    // ── 1:1 IMAGE 3 BOTTOM: IN-SESSION DATA VIEW OVERLAY (DRIVERS / CAR CONDITION / TRACK DETAILS) ──
    void OpenHudDataView(){
        CloseHudDataOverlay();
        if(topDataTabBg)topDataTabBg.color=F1SelWhite;
        if(topRaceTabBg)topRaceTabBg.color=F1SlateHi;
        if(topViewTitleText)topViewTitleText.text="DATA VIEW";

        var ov=Block(screen,264,104,1026,576,new Color(.078f,.098f,.145f,.96f));
        hudDataOverlay=ov.gameObject;ov.SetAsLastSibling();
        Block(ov,0,0,W,H,HudBorder).GetComponent<Image>().raycastTarget=false;
        Block(ov,4,6,W-8,H-12,new Color(.078f,.098f,.145f,.97f)).GetComponent<Image>().raycastTarget=false;

        // Top Tabs: DRIVERS | CAR CONDITION | TRACK DETAILS (exact Image 3 bottom!)
        string[] tabs={"DRIVERS","CAR CONDITION","TRACK DETAILS"};
        for(int t=0;t<3;t++){
            int idx=t;bool sel=hudDataTab==t;
            var tb=HudButton(ov,tabs[t],24+t*360,22,340,72,()=>{hudDataTab=idx;OpenHudDataView();},sel,15);
            if(sel)Block(tb.transform,0,H-55,W,55,F1Cyan).GetComponent<Image>().raycastTarget=false;
        }
        HudButton(ov,"CLOSE  ✕",1360,22,216,72,CloseHudDataOverlay,false,14);
        Block(ov,24,104,W-48,4,HudBorder).GetComponent<Image>().raycastTarget=false;

        if(hudDataTab==0){
            // DRIVERS DATA VIEW (Track Acclimatisation, Setup Confidence, Wear & Lap Times)
            for(int i=0;i<2;i++){
                int id=roster.playerSlot(i);var drv=roster.slotDriver(id);Color tc=TeamTint(roster.slotTeam(id/2).color);
                float ry=134+i*368;
                Block(ov,28,ry,W-56,342,HudSubCell).GetComponent<Image>().raycastTarget=false;
                Block(ov,28,ry,16,342,tc).GetComponent<Image>().raycastTarget=false;
                TimingText(ov,"#"+drv.number+"  "+drv.name.ToUpperInvariant(),66,ry+18,560,72,20,White,TextAnchor.MiddleLeft);
                if(race!=null){
                    var c=race.cars[id];
                    TimingText(ov,"P"+race.rank(id)+"  ·  BEST "+FormatLap(c.best)+"  ·  LAST "+FormatLap(c.last),640,ry+18,900,72,16,F1Cyan,TextAnchor.MiddleRight);
                    var wgRt=Rect(ov,"DataWear"+i,66,ry+104,1480,174);
                    var wg=wgRt.gameObject.AddComponent<StrategyWearGraphic>();wg.raycastTarget=false;
                    wg.BindWeekend(weekend,i,Math.Min(race.laps,c.lap+1));
                    TimingText(ov,"TYRE "+Mathf.RoundToInt(c.wear)+"% ("+Mathf.RoundToInt(c.temp)+"°C)   ·   ERS "+Mathf.RoundToInt(c.energy)+"%   ·   FUEL "+race.fuelDelta(c).ToString("+0.0;-0.0")+"L   ·   STOPS "+c.stops,66,ry+284,1480,48,14,F1Sub,TextAnchor.MiddleLeft);
                }else{
                    var dr=weekend.drivers[i];
                    TimingText(ov,"SETUP CONFIDENCE: "+Mathf.RoundToInt(dr.confidence*100)+"%   ·   ACCLIMATISATION: "+Mathf.RoundToInt(weekend.Familiarity(i)*100)+"%   ·   FEEDBACK LAPS: "+dr.feedbackLaps,66,ry+130,1480,80,16,F1Cyan,TextAnchor.MiddleLeft);
                }
            }
        }else if(hudDataTab==1){
            // CAR CONDITION VIEW (Engine, Gearbox, ERS, Front Wing, Body, Rear Wing)
            for(int i=0;i<2;i++){
                int id=roster.playerSlot(i);var drv=roster.slotDriver(id);Color tc=TeamTint(roster.slotTeam(id/2).color);
                float ry=134+i*368;
                Block(ov,28,ry,W-56,342,HudSubCell).GetComponent<Image>().raycastTarget=false;
                Block(ov,28,ry,16,342,tc).GetComponent<Image>().raycastTarget=false;
                TimingText(ov,"CAR "+(i+1)+"  ·  "+drv.name.ToUpperInvariant(),66,ry+18,700,66,19,White,TextAnchor.MiddleLeft);
                float fw=100f,bd=100f,rw=100f,eng=94f,gbx=91f,ers=88f;
                if(race!=null){
                    var c=race.cars[id];
                    fw=(1f-Mathf.Clamp01(c.frontWingDamage))*100f;
                    bd=(1f-Mathf.Clamp01(c.bodyDamage))*100f;
                    rw=(1f-Mathf.Clamp01(c.rearWingDamage))*100f;
                    eng=Mathf.Clamp(c.condition,20f,100f);
                    gbx=Mathf.Clamp(c.condition-3f,20f,100f);
                    ers=Mathf.Clamp(c.energy,0f,100f);
                }
                string[] parts={"FRONT WING","BODY / CHASSIS","REAR WING","ENGINE","GEARBOX","ERS BATTERY"};
                float[] vals={fw,bd,rw,eng,gbx,ers};
                for(int p=0;p<6;p++){
                    float px=66+(p%3)*496,py=ry+104+(p/3)*112;
                    Color vc=vals[p]<45f?F1Red:vals[p]<75f?F1Amber:F1Green;
                    TimingText(ov,parts[p],px,py,310,44,13,F1Sub,TextAnchor.MiddleLeft);
                    TimingText(ov,Mathf.RoundToInt(vals[p])+"%",px+310,py,150,44,14,vc,TextAnchor.MiddleRight);
                    Block(ov,px,py+50,460,26,new Color(.14f,.18f,.26f,1f)).GetComponent<Image>().raycastTarget=false;
                    Block(ov,px,py+50,460*Mathf.Clamp01(vals[p]/100f),26,vc).GetComponent<Image>().raycastTarget=false;
                }
            }
        }else{
            // TRACK DETAILS VIEW (Detailed Circuit Map + Optimal Line + DRS + Conditions)
            var mRt=Rect(ov,"DataTrackMap",40,130,860,720);
            var tg=mRt.gameObject.AddComponent<TitleCircuitGraphic>();tg.raycastTarget=false;tg.BindTrack(track);
            TimingText(ov,track.name.ToUpperInvariant(),940,140,620,66,20,White,TextAnchor.MiddleLeft);
            TimingText(ov,track.location.ToUpperInvariant()+", "+track.country.ToUpperInvariant(),940,206,620,46,14,F1Cyan,TextAnchor.MiddleLeft);
            string[] info={
                "LENGTH: "+(track.length/1000f).ToString("0.000")+" KM",
                "RACE LAPS: "+weekend.laps,
                "PIT LANE LOSS: ~"+(race!=null?race.pitLoss():weekend.pitLoss).ToString("0.0")+" SEC",
                "TRACK TEMP: "+(race!=null?race.trackTemp:34f).ToString("0.0")+"°C",
                "SURFACE WATER: "+(race!=null?race.wetness*4.5f:0f).ToString("0.00")+" mm",
                "OPTIMAL LINE: CYAN  ·  DRS: GREEN"
            };
            for(int k=0;k<info.Length;k++)TimingText(ov,info[k],940,286+k*86,620,66,15,k==5?F1Green:White,TextAnchor.MiddleLeft);
        }
    }

    // Legacy hook wrapper used by Practice/Qualifying ManagedSessionPage
    void DriverTab(int seat,string title){BuildF1DriverCard(seat,false);}
    void SetDriverChip(int seat,string posText,string title,string modeTag,string fuelText,float tyre,float ers,int compound,float fuelFrac=0.6f,string tyreMeta=null,string subLine=null){
        if(drvPosLbl[seat])drvPosLbl[seat].text=posText.Replace("P","");
        if(drvTyrePctLbl[seat])drvTyrePctLbl[seat].text=Mathf.RoundToInt(tyre)+"%";
        if(drvTyreTempLbl[seat]&&tyreMeta!=null)drvTyreTempLbl[seat].text=tyreMeta;
        if(drvFuelDeltaLbl[seat])drvFuelDeltaLbl[seat].text=fuelText;
        if(drvErsPctLbl[seat])drvErsPctLbl[seat].text=Mathf.RoundToInt(ers)+"%";
        if(drvErsFillImg[seat])drvErsFillImg[seat].fillAmount=Mathf.Clamp01(ers*.01f);
        var tCol=TyreTint(compound);
        if(drvTyreCharLbl[seat]){drvTyreCharLbl[seat].text=RaceSim.TYRE_LETTERS[Mathf.Clamp(compound,0,4)].ToString();drvTyreCharLbl[seat].color=tCol;}
        if(drvTyreRingImg[seat])drvTyreRingImg[seat].color=tCol;
    }

    void RefreshF1DriverCardLive(int seat,RaceSim.Car c){
        if(race==null||c==null)return;
        int rank=race.rank(c.id);
        if(drvPosLbl[seat])drvPosLbl[seat].text=rank.ToString();
        if(drvDrsBg[seat]&&drvDrsLbl[seat]){
            bool drsOn=c.wing>.3f;
            drvDrsBg[seat].color=drsOn?new Color(.12f,.72f,.30f,.96f):new Color(.24f,.28f,.36f,.55f);
            drvDrsLbl[seat].color=drsOn?White:new Color(.60f,.65f,.74f,.85f);
        }
        var tCol=TyreTint(c.tyre);
        if(drvTyreRingImg[seat])drvTyreRingImg[seat].color=tCol;
        if(drvTyreCharLbl[seat]){drvTyreCharLbl[seat].text=RaceSim.TYRE_LETTERS[Mathf.Clamp(c.tyre,0,4)].ToString();drvTyreCharLbl[seat].color=tCol;}
        if(drvTyrePctLbl[seat]){drvTyrePctLbl[seat].text=Mathf.RoundToInt(c.wear)+"%";drvTyrePctLbl[seat].color=c.wear<25f?F1Red:White;}
        if(drvTyreTempLbl[seat]){
            drvTyreTempLbl[seat].text=Mathf.RoundToInt(c.temp)+" °C";
            drvTyreTempLbl[seat].color=c.temp>108f?new Color(1f,.34f,.30f,1f):c.temp<78f?F1Cyan:F1Sub;
        }
        // 5 Pace dots
        for(int d=0;d<5;d++){
            if(drvPaceDots[seat,d])drvPaceDots[seat,d].color=d<=c.pace?PaceActiveColors[c.pace]:new Color(.22f,.26f,.34f,.65f);
        }
        // Fuel delta + engine temp + 3 Fuel dots
        float fDelta=race.fuelDelta(c);
        if(drvFuelDeltaLbl[seat]){
            drvFuelDeltaLbl[seat].text=(fDelta>=0?"+":"")+fDelta.ToString("0.0")+" Δ";
            drvFuelDeltaLbl[seat].color=fDelta<-.2f?F1Red:fDelta>.3f?F1Green:White;
        }
        float engTemp=106f+c.fuelMode*5.5f+c.pace*1.6f;
        if(drvEngTempLbl[seat]){
            drvEngTempLbl[seat].text=Mathf.RoundToInt(engTemp)+" °C";
            drvEngTempLbl[seat].color=engTemp>116f?new Color(1f,.40f,.34f,1f):F1Sub;
        }
        for(int d=0;d<3;d++){
            if(drvFuelDots[seat,d])drvFuelDots[seat,d].color=d<=c.fuelMode?(c.fuelMode==2?F1Red:c.fuelMode==1?F1Amber:F1Cyan):new Color(.22f,.26f,.34f,.65f);
        }
        // ERS % + yellow bar + mode letter
        if(drvErsPctLbl[seat])drvErsPctLbl[seat].text=Mathf.RoundToInt(c.energy)+"%";
        if(drvErsFillImg[seat])drvErsFillImg[seat].fillAmount=Mathf.Clamp01(c.energy*.01f);
        if(drvErsSplitImg[seat]){
            drvErsSplitImg[seat].fillAmount=c.energyMode==2?1f:c.energyMode==1?.55f:.25f;
            drvErsSplitImg[seat].color=c.energyMode==2?F1Amber:c.energyMode==0?F1Green:F1Amber;
        }
        if(drvErsModeLbl[seat])drvErsModeLbl[seat].text=c.energyMode==2?"D":c.energyMode==0?"H":"N";
    }

    void RefreshTopRightConditions(){
        if(race!=null){
            int totalSec=(int)race.time;
            int hh=15+(totalSec/3600),mm=(totalSec/60)%60,ss=totalSec%60;
            if(topClockText)topClockText.text=hh.ToString("00")+":"+mm.ToString("00")+":"+ss.ToString("00");
            if(topAirTempText)topAirTempText.text=(race.trackTemp-11.5f).ToString("0.0")+"°C";
            int rainPct=race.wetness>.05f?Mathf.Clamp(Mathf.RoundToInt(race.wetness*100f),15,100):(race.changingWeather?25:0);
            if(topRainPctText)topRainPctText.text=rainPct+"%";
            int curLap=Math.Min(race.laps,(int)race.leaderLap()+1);
            if(topForecastText)topForecastText.text=!race.changingWeather?"Clear sky":race.wetness>.10f?"Rain active":"Rain ~L"+Mathf.Max(curLap+1,Mathf.RoundToInt(race.weatherETA));
            if(topTrackTempText)topTrackTempText.text=race.trackTemp.ToString("0.0")+"°C";
            if(topSurfaceText)topSurfaceText.text=race.wetness>.45f?"Wet":race.wetness>.12f?"Damp":"Dry";
            if(topWaterMmText)topWaterMmText.text=(race.wetness*4.5f).ToString("0.00")+" mm";
            float prog=Mathf.Clamp01(curLap/(float)Mathf.Max(1,race.laps));
            if(topRubberText){
                topRubberText.text=prog>.66f?"◆ High":prog>.30f?"◆ Medium":"◆ Low";
                topRubberText.color=prog>.66f?F1Green:prog>.30f?F1Amber:new Color(1f,.42f,.42f,1f);
            }
            if(topGripText){
                string grip=race.wetness>.35f?"Low":prog>.45f&&race.wetness<.10f?"High":"Normal";
                topGripText.text=grip;
                topGripText.color=grip=="High"?F1Green:grip=="Low"?F1Amber:White;
            }
        }else if(weekendFlow?.Active!=null){
            var a=weekendFlow.Active;
            if(topClockText)topClockText.text=FormatClock(a.Remaining);
            if(topAirTempText)topAirTempText.text=(a.TrackTemperature-10f).ToString("0.0")+"°C";
            if(topRainPctText)topRainPctText.text=Mathf.RoundToInt(a.Wetness*100f)+"%";
            if(topForecastText)topForecastText.text=WeekendFlow.Names[a.index];
            if(topTrackTempText)topTrackTempText.text=a.TrackTemperature.ToString("0.0")+"°C";
            if(topSurfaceText)topSurfaceText.text=a.Wetness>.15f?"Wet":"Dry";
            if(topWaterMmText)topWaterMmText.text=(a.Wetness*4.5f).ToString("0.00")+" mm";
            if(topRubberText){topRubberText.text="◆ Medium";topRubberText.color=F1Amber;}
            if(topGripText){topGripText.text="Normal";topGripText.color=White;}
        }
    }

    void BuildRadio(){
        var p=Block(screen,590,14,420,80,HudCardBg);radioRoot=p.gameObject;Skin(p.GetComponent<Image>());
        Block(p,8,6,22,H-12,F1Cyan).GetComponent<Image>().raycastTarget=false;
        radioHeader=TimingText(p,"TEAM RADIO",52,58,1050,240,14,F1Cyan,TextAnchor.MiddleLeft);
        TimingText(p,"▂▅▇▃▆▅▂",1120,48,430,260,16,F1Cyan,TextAnchor.MiddleRight);
        radioText=Label(p,"",52,320,1500,540,17,White);
        radioRoot.SetActive(false);
    }
    void BuildCommentary(){
        commentary=new CommentaryDirector();commentarySpeech=screen.gameObject.AddComponent<CommentarySpeech>();
        var panel=Block(screen,550,750,500,72,HudShell);
        commentaryRoot=panel.gameObject;Skin(panel.GetComponent<Image>());panel.GetComponent<Image>().raycastTarget=false;
        Block(panel,10,4,W-20,30,F1Red).GetComponent<Image>().raycastTarget=false;
        TimingText(panel,"BROADCAST COMMENTARY",34,54,1520,240,12,F1Cyan,TextAnchor.MiddleLeft);
        commentaryText=Label(panel,"",34,310,1520,560,16,White);
        commentaryRoot.SetActive(false);
    }
    void TickCommentary(){
        if(commentary==null||!commentaryRoot||race==null)return;
        string line=commentary.Observe(race);
        if(line!=null){if(commentarySpeech)commentarySpeech.Speak(line);commentaryText.text=line;commentaryUntil=Time.unscaledTime+5.5f;}
        commentaryRoot.SetActive(overlayVisible&&!BroadcastHudLayout.IsOnboard(hudWorld.CameraMode)&&Time.unscaledTime<commentaryUntil);
    }
    void BuildFastest(){
        var p=Block(screen,590,102,420,50,new Color(.11f,.04f,.20f,.95f));fastestRoot=p.gameObject;Skin(p.GetComponent<Image>());
        Block(p,8,6,26,H-12,FastPurple).GetComponent<Image>().raycastTarget=false;
        fastestName=TimingText(p,"",58,20,980,H-20,15,White,TextAnchor.MiddleLeft);
        fastestTime=TimingText(p,"",1020,20,530,H-20,18,FastPurple,TextAnchor.MiddleRight);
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
