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
    MenuIconGraphic topDataTabIc,topRaceTabIc,topMapTabIc;
    RectTransform[] drvCardRect=new RectTransform[2];
    GameObject[] drvCardRoot=new GameObject[2],drvBodyRoot=new GameObject[2],drvHeaderOnlyFrame=new GameObject[2];
    Image[] drvHeaderBg=new Image[2],drvDrsBg=new Image[2],drvDamageBoxBg=new Image[2];
    MenuIconGraphic[] drvRadioIc=new MenuIconGraphic[2],drvDamageIc=new MenuIconGraphic[2];
    Image[,] drvRailBg=new Image[2,4];
    MenuIconGraphic[,] drvRailIc=new MenuIconGraphic[2,4];
    Image[,] drvColOutline=new Image[2,3];
    Image[] drvPaceBtnBg=new Image[2],drvFuelBtnBg=new Image[2],drvErsBtnBg=new Image[2];
    Text[] drvPaceBtnLbl=new Text[2],drvFuelBtnLbl=new Text[2],drvErsBtnLbl=new Text[2];
    Text[] drvPosLbl=new Text[2],drvNameLbl=new Text[2],drvDrsLbl=new Text[2],drvCollapseLbl=new Text[2];
    Text[] drvTyrePctLbl=new Text[2],drvTyreTempLbl=new Text[2],drvTyreTrendLbl=new Text[2],drvTyreCharLbl=new Text[2];
    Image[] drvTyreRingImg=new Image[2];
    Image[,] drvPaceDots=new Image[2,5],drvFuelDots=new Image[2,3];
    Text[] drvFuelDeltaLbl=new Text[2],drvEngTempLbl=new Text[2];
    Text[] drvErsPctLbl=new Text[2],drvErsModeLbl=new Text[2];
    Image[] drvErsFillImg=new Image[2],drvErsHarvestImg=new Image[2],drvErsDeployImg=new Image[2];
    bool[] drvCollapsed=new bool[2];
    float[] drvPrevTemp=new float[2];
    int activeDriverPopupSeat=-1; // 0 or 1
    int activeDriverPopupKind=-1; // 0=PACE, 1=FUEL, 2=ERS, 3=OPTIONS, 4=PIT/DAMAGE, 5=STRATEGY GRAPH
    int hudDataTab=0; // 0=DRIVERS, 1=CAR CONDITION, 2=TRACK DETAILS

    bool overlayVisible=true,onboardHudOverride;int managementSeat=-1;float radioUntil,fastestUntil;string lastHudRadio="";int lastRadioVersion=-1,lastFastest=-1;float lastFastestTime=float.PositiveInfinity;RaceControl.Event lastControlEvent;GameObject radioRoot,fastestRoot;Text radioHeader,fastestName,fastestTime;
    readonly List<GameObject> optionalHudControls=new List<GameObject>();
    bool mapVisible=true;
    SessionTrackGraphic raceMap;RaceWorld hudWorld;CommentaryDirector commentary;CommentarySpeech commentarySpeech;GameObject commentaryRoot;Text commentaryText;float commentaryUntil;
    static readonly string[] compactCameraNames={"TV","CHASE","ONBOARD","HELI","REAR WING","ORBIT","REAR VIEW","FRONT","LEFT NOSE","RIGHT NOSE","HELMET CAM"};
    static readonly Color HudShell=new Color(.094f,.114f,.161f,.92f);
    static readonly Color HudCardBg=new Color(.096f,.116f,.166f,.94f);
    static readonly Color HudBorder=new Color(.48f,.54f,.64f,.58f);
    static readonly Color HudSubCell=new Color(.124f,.148f,.206f,.95f);
    static readonly Color HudHeaderDark=new Color(.165f,.195f,.265f,.94f);
    static readonly Color HudBtnDark=new Color(.138f,.164f,.226f,.94f);
    static readonly Color HudCoralRed=new Color(.96f,.38f,.36f,1f);
    static readonly Color HudDotOff=new Color(.24f,.28f,.36f,.72f);

    void ResetCompactHud(RaceWorld target){
        CancelCameraEdit();raceMap=null;
        hudWorld=target;overlayVisible=true;onboardHudOverride=false;optionalHudControls.Clear();mapVisible=true;
        managementSeat=-1;hudPopup=null;hudDataOverlay=null;compactMapRoot=null;compactMapText=null;
        activeDriverPopupSeat=-1;activeDriverPopupKind=-1;hudDataTab=0;
        drvCollapsed=new bool[2];drvPrevTemp=new float[]{-1f,-1f};
        drvCardRect=new RectTransform[2];drvCardRoot=new GameObject[2];drvBodyRoot=new GameObject[2];drvHeaderOnlyFrame=new GameObject[2];
        drvHeaderBg=new Image[2];drvDrsBg=new Image[2];drvDamageBoxBg=new Image[2];
        drvRadioIc=new MenuIconGraphic[2];drvDamageIc=new MenuIconGraphic[2];
        drvRailBg=new Image[2,4];drvRailIc=new MenuIconGraphic[2,4];drvColOutline=new Image[2,3];
        drvPaceBtnBg=new Image[2];drvFuelBtnBg=new Image[2];drvErsBtnBg=new Image[2];
        drvPaceBtnLbl=new Text[2];drvFuelBtnLbl=new Text[2];drvErsBtnLbl=new Text[2];
        drvPosLbl=new Text[2];drvNameLbl=new Text[2];drvDrsLbl=new Text[2];drvCollapseLbl=new Text[2];
        drvTyrePctLbl=new Text[2];drvTyreTempLbl=new Text[2];drvTyreTrendLbl=new Text[2];drvTyreCharLbl=new Text[2];
        drvTyreRingImg=new Image[2];drvPaceDots=new Image[2,5];drvFuelDots=new Image[2,3];
        drvFuelDeltaLbl=new Text[2];drvEngTempLbl=new Text[2];drvErsPctLbl=new Text[2];drvErsModeLbl=new Text[2];
        drvErsFillImg=new Image[2];drvErsHarvestImg=new Image[2];drvErsDeployImg=new Image[2];
        topClockText=topAirTempText=topForecastText=topRainPctText=null;
        topTrackTempText=topSurfaceText=topWaterMmText=topRubberText=topGripText=topViewTitleText=null;
        topDataTabBg=topRaceTabBg=topMapTabBg=topPauseTabBg=null;
        topDataTabIc=topRaceTabIc=topMapTabIc=null;
        raceTowerRoot=sessionTowerRoot=null;sessionText=weatherText=profileText=null;
        managementPanels=new GameObject[2];managementTabs=new Button[2];
        compactSpeedText=compactCameraText=compactHudText=null;commentaryRoot=null;commentaryText=null;commentary=null;commentaryUntil=0;
        radioRoot=fastestRoot=null;radioText=radioHeader=fastestName=fastestTime=null;
        lastRadioVersion=-1;lastControlEvent=null;lastFastest=-1;lastFastestTime=float.PositiveInfinity;radioUntil=fastestUntil=0;lastHudRadio="";
    }

    Button HudButton(Transform p,string value,float x,float y,float w,float h,Action action,bool selected=false,int textSize=16){
        var rt=Block(p,x,y,w,h,selected?F1SelWhite:F1SlateHi);
        var im=rt.GetComponent<Image>();
        SkinRound(im);
        var btn=rt.gameObject.AddComponent<Button>();btn.targetGraphic=im;
        var colors=btn.colors;
        colors.highlightedColor=selected?Color.white:new Color(1.18f,1.22f,1.30f,1f);
        colors.pressedColor=new Color(.75f,.79f,.86f,1f);
        btn.colors=colors;
        TimingText(rt,value,30,0,W-60,H,textSize,selected?F1DarkInk:White,TextAnchor.MiddleCenter);
        btn.onClick.AddListener(()=>action());
        return btn;
    }

    Button HudButtonChild(Transform p,float pw,float ph,string value,float x,float y,float w,float h,Action action,bool selected=false,int textSize=14){
        var im=ChildBox(p,pw,ph,x,y,w,h,selected?F1SelWhite:F1SlateHi,true,true);
        var btn=im.gameObject.AddComponent<Button>();btn.targetGraphic=im;
        var colors=btn.colors;
        colors.highlightedColor=selected?Color.white:new Color(1.18f,1.22f,1.30f,1f);
        colors.pressedColor=new Color(.75f,.79f,.86f,1f);
        btn.colors=colors;
        ChildText(im.transform,w,h,value,6,0,w-12,h,textSize,selected?F1DarkInk:White,TextAnchor.MiddleCenter,true);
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
        if(topDataTabBg)topDataTabBg.color=HudBtnDark;
        if(topDataTabIc)topDataTabIc.color=White;
        if(topRaceTabBg)topRaceTabBg.color=F1SelWhite;
        if(topRaceTabIc)topRaceTabIc.color=F1DarkInk;
        if(topViewTitleText)topViewTitleText.text="RACE VIEW";
    }
    RectTransform HudPopup(string name,float x,float y,float w,float h){
        if(!f1RoundedSprite)EnsureTheme();
        CloseHudPopup();
        var outer=Rect(screen,name,x,y,w,h);
        ChildBox(outer,w,h,0,0,w,h,HudBorder,true,false);
        var panel=ChildBox(outer,w,h,1.5f,1.5f,w-3,h-3,HudCardBg,true,true).rectTransform;
        hudPopup=outer.gameObject;outer.SetAsLastSibling();return panel;
    }

    // ── TOP-RIGHT: 1:1 F1M24 VIEW SWITCHER + SEPARATE GEAR + WEATHER + TRACK + FLOATING MAP (Image 1 & 2) ──
    void BuildTopRightF1M24Stack(bool isRace){
        if(!f1RoundedSprite)EnsureTheme();

        // 1A. 3-Tab View Switcher Capsule (x=1306, y=14, w=226, h=44)
        float vw=226f,vh=44f;
        var vBar=Rect(screen,"View Switcher",1306,14,vw,vh);
        optionalHudControls.Add(vBar.gameObject);
        ChildBox(vBar,vw,vh,0,0,vw,vh,HudBorder,true,false);
        ChildBox(vBar,vw,vh,1.5f,1.5f,vw-3,vh-3,HudShell,true,false);

        var dBg=ChildBox(vBar,vw,vh,4,4,70,36,HudBtnDark,true,true);topDataTabBg=dBg;
        dBg.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(hudDataOverlay){CloseHudDataOverlay();}else{CloseHudPopup();OpenHudDataView();}
        });
        topDataTabIc=ChildIcon(dBg.transform,70,36,"bars",26,9,18,18,White);

        var rBg=ChildBox(vBar,vw,vh,78,4,70,36,F1SelWhite,true,true);topRaceTabBg=rBg;
        rBg.gameObject.AddComponent<Button>().onClick.AddListener(()=>{CloseHudDataOverlay();CloseHudPopup();});
        topRaceTabIc=ChildIcon(rBg.transform,70,36,"flag",26,9,18,18,F1DarkInk);

        var mBg=ChildBox(vBar,vw,vh,152,4,70,36,HudBtnDark,true,true);topMapTabBg=mBg;
        mBg.gameObject.AddComponent<Button>().onClick.AddListener(()=>{mapVisible=!mapVisible;ApplyCompactHud();RefreshCompactControls(race!=null?speed:managedSpeed);});
        topMapTabIc=ChildIcon(mBg.transform,70,36,"map",26,9,18,18,White);

        // 1B. Separate Rounded Square Settings/Pause Button (x=1540, y=14, w=44, h=44 -> exact 8px gap from 3-tab group!)
        var sBox=Rect(screen,"Settings Gear",1540,14,44,44);
        optionalHudControls.Add(sBox.gameObject);
        ChildBox(sBox,44,44,0,0,44,44,HudBorder,true,false);
        var sBg=ChildBox(sBox,44,44,1.5f,1.5f,41,41,HudShell,true,true);topPauseTabBg=sBg;
        sBg.gameObject.AddComponent<Button>().onClick.AddListener(()=>{CloseHudPopup();CloseHudDataOverlay();PauseCurrent();});
        ChildIcon(sBg.transform,41,41,"gear",10.5f,10.5f,20,20,White);

        // 1C. RACE VIEW Rounded Sub-Bar (x=1306, y=62, w=278, h=24)
        var rvBar=Rect(screen,"View Title",1306,62,278,24);
        optionalHudControls.Add(rvBar.gameObject);
        ChildBox(rvBar,278,24,0,0,278,24,HudBorder,true,false);
        ChildBox(rvBar,278,24,1.5f,1.5f,275,21,HudShell,true,false);
        topViewTitleText=ChildText(rvBar,278,24,"RACE VIEW",8,0,262,24,12,White,TextAnchor.MiddleCenter,true);

        // 2. Weather & Clock Rounded Box (x=1306, y=92, w=278, h=64)
        float ww=278f,wh=64f;
        var wBox=Rect(screen,"Weather Clock",1306,92,ww,wh);
        optionalHudControls.Add(wBox.gameObject);
        ChildBox(wBox,ww,wh,0,0,ww,wh,HudBorder,true,false);
        ChildBox(wBox,ww,wh,1.5f,1.5f,ww-3,wh-3,HudShell,true,false);
        ChildBox(wBox,ww,wh,10,32,ww-20,1,F1Divider,false,false);

        topClockText=ChildText(wBox,ww,wh,"15:01:30",12,2,124,29,14,White,TextAnchor.MiddleLeft,true);
        ChildIcon(wBox,ww,wh,"sun",188,9,15,15,F1Amber);
        topAirTempText=ChildText(wBox,ww,wh,"26.9°C",206,2,60,29,14,HudCoralRed,TextAnchor.MiddleRight,true);

        topForecastText=ChildText(wBox,ww,wh,"3 minutes",12,33,156,29,13,F1Sub,TextAnchor.MiddleLeft,false);
        ChildIcon(wBox,ww,wh,"drop",200,41,11,13,F1Cyan);
        topRainPctText=ChildText(wBox,ww,wh,"0%",214,33,34,29,13,F1Cyan,TextAnchor.MiddleRight,true);
        ChildIcon(wBox,ww,wh,"sun",253,40,14,14,F1Amber);

        // 3. TRACK Conditions Rounded Box (x=1306, y=162, w=278, h=134)
        float tw=278f,th=134f;
        var tBox=Rect(screen,"Track Conditions",1306,162,tw,th);
        optionalHudControls.Add(tBox.gameObject);
        ChildBox(tBox,tw,th,0,0,tw,th,HudBorder,true,false);
        ChildBox(tBox,tw,th,1.5f,1.5f,tw-3,th-3,HudShell,true,false);
        ChildBox(tBox,tw,th,10,31,tw-20,1,F1Divider,false,false);

        ChildText(tBox,tw,th,"TRACK",12,2,110,28,13,F1Sub,TextAnchor.MiddleLeft,true);
        topTrackTempText=ChildText(tBox,tw,th,"41.7°C",130,2,136,28,14,White,TextAnchor.MiddleRight,true);

        ChildIcon(tBox,tw,th,"road",12,41,16,16,F1Sub);
        topSurfaceText=ChildText(tBox,tw,th,"Dry",34,34,116,30,14,White,TextAnchor.MiddleLeft,false);
        topWaterMmText=ChildText(tBox,tw,th,"0.00 mm",150,34,116,30,14,White,TextAnchor.MiddleRight,true);

        ChildIcon(tBox,tw,th,"tyre",12,73,16,16,F1Sub);
        ChildText(tBox,tw,th,"Rubber",34,66,110,30,14,F1Sub,TextAnchor.MiddleLeft,false);
        topRubberText=ChildText(tBox,tw,th,"◆ Very Low",144,66,122,30,14,HudCoralRed,TextAnchor.MiddleRight,true);

        ChildIcon(tBox,tw,th,"grip",12,105,16,16,F1Sub);
        ChildText(tBox,tw,th,"Grip",34,98,110,30,14,F1Sub,TextAnchor.MiddleLeft,false);
        topGripText=ChildText(tBox,tw,th,"Normal",144,98,122,30,14,White,TextAnchor.MiddleRight,true);

        weatherText=topTrackTempText;
    }

    void BuildLiveRaceMap(){
        if(race==null)return;
        // 1:1 F1M24 Floating Track Map directly under Track Conditions (NO heavy card box!)
        var mapRect=Rect(screen,"Floating Race Track Map",1308,304,274,212);
        compactMapRoot=mapRect.gameObject;
        raceMap=mapRect.gameObject.AddComponent<SessionTrackGraphic>();
        raceMap.raycastTarget=false;
        raceMap.BindRace(race);
        mapVisible=true;
        compactMapRoot.SetActive(true);
    }
    void RefreshLiveRaceMap(){if(raceMap&&raceMap.gameObject.activeInHierarchy)raceMap.SetVerticesDirty();}

    // ── BOTTOM-CENTER: 1:1 F1M24 TIME CONTROL & CAMERA CAPSULES (Image 1 & 2: x=634..966, y=840, h=44) ──
    void CompactControls(RaceWorld target,Func<int> rate,Action<int> setRate,int[] rates,bool allowQuit){
        BuildTopRightF1M24Stack(race!=null);

        int[] validRates=new int[Math.Max(1,rates.Length-1)];
        int k=0;for(int i=0;i<rates.Length;i++)if(rates[i]>0&&k<validRates.Length)validRates[k++]=rates[i];

        // Left Time Control Capsule: [ II ]  ‹ 1× ›  (x=634, y=840, w=160, h=44)
        float pw=160f,ph=44f;
        var tPill=Rect(screen,"Time Capsule",634,840,pw,ph);
        optionalHudControls.Add(tPill.gameObject);
        ChildBox(tPill,pw,ph,0,0,pw,ph,HudBorder,true,false);
        ChildBox(tPill,pw,ph,1.5f,1.5f,pw-3,ph-3,HudShell,true,false);

        var pauseBg=ChildBox(tPill,pw,ph,5,5,38,34,HudBtnDark,true,true);
        pauseBg.gameObject.AddComponent<Button>().onClick.AddListener(()=>{CloseHudPopup();PauseCurrent();});
        ChildIcon(pauseBg.transform,38,34,"pause",11,9,16,16,White);

        var slower=ChildRect(tPill,pw,ph,46,4,24,36,"Slower");
        slower.gameObject.AddComponent<Image>().color=new Color(0,0,0,.001f);
        slower.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            int cur=rate();int idx=Array.IndexOf(validRates,cur);
            if(idx<0)idx=0;else idx=Math.Max(0,idx-1);
            setRate(validRates[idx]);RefreshCompactControls(rate());
        });
        ChildText(slower,24,36,"‹",0,0,24,36,18,F1Sub,TextAnchor.MiddleCenter,true);

        compactSpeedText=ChildText(tPill,pw,ph,"1×",70,4,56,36,15,White,TextAnchor.MiddleCenter,true);

        var faster=ChildRect(tPill,pw,ph,126,4,28,36,"Faster");
        faster.gameObject.AddComponent<Image>().color=new Color(0,0,0,.001f);
        faster.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            int cur=rate();int idx=Array.IndexOf(validRates,cur);
            if(idx<0)idx=0;else idx=Math.Min(validRates.Length-1,idx+1);
            setRate(validRates[idx]);RefreshCompactControls(rate());
        });
        ChildText(faster,28,36,"›",0,0,28,36,18,F1Sub,TextAnchor.MiddleCenter,true);

        // Right Camera & Map Capsule: [ MAP ]  ‹ [🎥] ›  (x=806, y=840, w=160, h=44)
        var cPill=Rect(screen,"Camera Capsule",806,840,pw,ph);
        optionalHudControls.Add(cPill.gameObject);
        ChildBox(cPill,pw,ph,0,0,pw,ph,HudBorder,true,false);
        ChildBox(cPill,pw,ph,1.5f,1.5f,pw-3,ph-3,HudShell,true,false);

        var mapBg=ChildBox(cPill,pw,ph,5,5,36,34,HudBtnDark,true,true);
        mapBg.gameObject.AddComponent<Button>().onClick.AddListener(()=>{mapVisible=!mapVisible;ApplyCompactHud();RefreshCompactControls(rate());});
        ChildIcon(mapBg.transform,36,34,"map",10,9,16,16,White);

        var camPrev=ChildRect(cPill,pw,ph,43,4,22,36,"CamPrev");
        camPrev.gameObject.AddComponent<Image>().color=new Color(0,0,0,.001f);
        camPrev.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            int m=(target.CameraMode+compactCameraNames.Length-1)%compactCameraNames.Length;
            target.SelectCamera(m);CloseHudPopup();UpdateCameraText(target);
        });
        ChildText(camPrev,22,36,"‹",0,0,22,36,18,F1Sub,TextAnchor.MiddleCenter,true);

        var camMid=ChildBox(cPill,pw,ph,65,5,68,34,HudBtnDark,true,true);
        camMid.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(hudPopup&&hudPopup.name=="Camera options"){CloseHudPopup();return;}
            float rowH=34f;int totalRows=compactCameraNames.Length+2;
            float popW=232f,popH=totalRows*rowH+16f;
            var p=HudPopup("Camera options",770,832-popH,popW,popH);p.name="Camera options";
            for(int i=0;i<compactCameraNames.Length;i++){
                int mode=i;
                HudButtonChild(p,popW,popH,compactCameraNames[i],8,8+i*rowH,popW-16,rowH-4,()=>{
                    target.SelectCamera(mode);CloseHudPopup();UpdateCameraText(target);
                },mode==target.CameraMode,13);
            }
            HudButtonChild(p,popW,popH,"RESET ORBIT",8,8+compactCameraNames.Length*rowH,popW-16,rowH-4,()=>{target.ResetOrbit();CloseHudPopup();UpdateCameraText(target);},false,13);
            HudButtonChild(p,popW,popH,"HIDE / SHOW HUD",8,8+(compactCameraNames.Length+1)*rowH,popW-16,rowH-4,()=>{
                overlayVisible=!overlayVisible;CloseHudPopup();ApplyCompactHud();
            },false,13);
        });
        ChildIcon(camMid.transform,68,34,"camera",6,9,16,16,White);
        compactCameraText=ChildText(camMid.transform,68,34,"TV",24,0,42,34,11,White,TextAnchor.MiddleCenter,true);

        var camNext=ChildRect(cPill,pw,ph,134,4,22,36,"CamNext");
        camNext.gameObject.AddComponent<Image>().color=new Color(0,0,0,.001f);
        camNext.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            int m=(target.CameraMode+1)%compactCameraNames.Length;
            target.SelectCamera(m);CloseHudPopup();UpdateCameraText(target);
        });
        ChildText(camNext,22,36,"›",0,0,22,36,18,F1Sub,TextAnchor.MiddleCenter,true);

        // Subtle floating HUD restore button when user hides HUD manually
        var hudRestore=HudButton(screen,"HUD +",1512,844,72,38,()=>{overlayVisible=true;ApplyCompactHud();},false,13);
        compactHudText=ButtonText(hudRestore);
        hudRestore.gameObject.SetActive(false);

        RefreshCompactControls(rate());ApplyCompactHud();
    }

    void RefreshCompactControls(int rate){
        if(compactSpeedText)compactSpeedText.text=rate<=0?"II":rate+"×";
        if(compactCameraText&&hudWorld){
            string n=compactCameraNames[hudWorld.CameraMode];
            compactCameraText.text=n.Length>6?n.Substring(0,6):n;
        }
        if(topMapTabBg)topMapTabBg.color=mapVisible?F1SlateHi:new Color(.075f,.090f,.128f,.85f);
        if(topMapTabIc)topMapTabIc.color=mapVisible?White:F1Sub;
    }

    void ApplyCompactHud(){
        if(!hudWorld)return;
        // 1:1 F1M24 Image 2: Onboard/Helmet Cam KEEPS the full HUD visible unless user explicitly hides HUD!
        bool showUi=overlayVisible;
        if(!showUi){CloseHudPopup();CloseHudDataOverlay();}
        if(raceTowerRoot)raceTowerRoot.SetActive(showUi);
        if(sessionTowerRoot)sessionTowerRoot.SetActive(showUi);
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

    void ApplyDriverCardCollapseLayout(int seat){
        if(!drvCardRect[seat]||!drvBodyRoot[seat])return;
        bool col=drvCollapsed[seat];
        float x=seat==0?16f:1080f,cw=504f;
        if(col){
            // 1:1 Image 2 bottom-left collapsed bar (e.g. OCON [🔧][DRS] sleek 36px strip at bottom!)
            drvCardRect[seat].anchorMin=new Vector2(x/W,1f-(848f+36f)/H);
            drvCardRect[seat].anchorMax=new Vector2((x+cw)/W,1f-848f/H);
            drvBodyRoot[seat].SetActive(false);
            if(drvHeaderBg[seat]){
                drvHeaderBg[seat].rectTransform.anchorMin=new Vector2(2f/cw,2f/36f);
                drvHeaderBg[seat].rectTransform.anchorMax=new Vector2((cw-2f)/cw,1f-2f/36f);
            }
            if(activeDriverPopupSeat==seat)CloseHudPopup();
        }else{
            drvCardRect[seat].anchorMin=new Vector2(x/W,1f-(708f+176f)/H);
            drvCardRect[seat].anchorMax=new Vector2((x+cw)/W,1f-708f/H);
            drvBodyRoot[seat].SetActive(true);
            if(drvHeaderBg[seat]){
                drvHeaderBg[seat].rectTransform.anchorMin=new Vector2(2f/cw,1f-36f/176f);
                drvHeaderBg[seat].rectTransform.anchorMax=new Vector2((cw-2f)/cw,1f-2f/176f);
            }
        }
        if(drvCollapseLbl[seat])drvCollapseLbl[seat].text=col?"▴":"▾";
    }

    // ── BOTTOM-LEFT & BOTTOM-RIGHT: 1:1 F1 MANAGER 24 DRIVER COMMAND CARDS (Image 1, 2 & 3) ──
    void BuildF1DriverCard(int seat,bool isRace){
        if(!f1RoundedSprite||!f1DotSprite||!f1TyreRingSprite)EnsureTheme();
        int i=seat;
        float x=i==0?16f:1080f,cw=504f,ch=176f;
        int id=roster.playerSlot(i);
        var drv=roster.slotDriver(id);
        string lastName=drv.name.Contains(" ")?drv.name.Substring(drv.name.LastIndexOf(' ')+1).ToUpperInvariant():drv.name.ToUpperInvariant();
        Color tCol=TeamTint(roster.slotTeam(id/2).color);

        // Outer smooth rounded card shell (504 x 176 at y=708)
        var outer=Rect(screen,"DriverCard_"+i,x,708,cw,ch);
        drvCardRect[i]=outer;drvCardRoot[i]=outer.gameObject;
        ChildBox(outer,cw,ch,0,0,cw,ch,HudBorder,true,false);
        ChildBox(outer,cw,ch,1.5f,1.5f,cw-3,ch-3,HudCardBg,true,false);

        // 1. HEADER STRIP (500 x 34 at y=2..36)
        float hw=cw-4,hh=34f;
        var hdr=ChildBox(outer,cw,ch,2,2,hw,hh,i==hudFocusSeat?F1SelWhite:HudHeaderDark,true,true);
        drvHeaderBg[i]=hdr;
        hdr.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            hudFocusSeat=i;
            if(race!=null&&world)world.Focus(roster.playerSlot(i));
            else if(weekendFlow?.Active!=null){managedFocus=roster.playerSlot(i);UpdateManagedWorld();}
            RefreshDriverCardHighlights();
            if(race!=null)RefreshRaceTower();
        });
        bool foc=i==hudFocusSeat;
        drvPosLbl[i]=ChildText(hdr.transform,hw,hh,"1",6,0,26,hh,15,foc?F1DarkInk:White,TextAnchor.MiddleCenter,true);
        ChildBox(hdr.transform,hw,hh,34,7,3,20,tCol,false,false);
        drvNameLbl[i]=ChildText(hdr.transform,hw,hh,lastName,44,0,174,hh,15,foc?F1DarkInk:White,TextAnchor.MiddleLeft,true);
        drvRadioIc[i]=ChildIcon(hdr.transform,hw,hh,"radio",218,10,14,14,foc?new Color(.36f,.42f,.52f,.85f):F1Sub);

        // Muted [🔧] Damage square + Outlined [DRS] Pill + Collapse Toggle (▾/▴) on right of header
        var dmgBox=ChildBox(hdr.transform,hw,hh,380,6,26,22,new Color(.24f,.28f,.36f,.55f),true,false);
        drvDamageBoxBg[i]=dmgBox;
        drvDamageIc[i]=ChildIcon(dmgBox.transform,26,22,"wrench",6,4,14,14,new Color(.58f,.64f,.72f,.80f));

        var drsBox=ChildBox(hdr.transform,hw,hh,410,6,52,22,new Color(.22f,.26f,.34f,.62f),true,false);
        drvDrsBg[i]=drsBox;
        drvDrsLbl[i]=ChildText(drsBox.transform,52,22,"DRS",0,0,52,22,12,new Color(.66f,.71f,.80f,.90f),TextAnchor.MiddleCenter,true);

        var colBtn=ChildBox(hdr.transform,hw,hh,466,6,26,22,new Color(0,0,0,.001f),false,true);
        colBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            drvCollapsed[i]=!drvCollapsed[i];
            ApplyDriverCardCollapseLayout(i);
        });
        drvCollapseLbl[i]=ChildText(colBtn.transform,26,22,"▾",0,0,26,22,13,foc?F1DarkInk:F1Sub,TextAnchor.MiddleCenter,true);

        // 2. CARD BODY (500 x 138 at y=36..174)
        float bw=500f,bh=138f;
        var body=ChildRect(outer,cw,ch,2,36,bw,bh,"Body");
        drvBodyRoot[i]=body.gameObject;
        ChildBox(body,bw,bh,0,0,bw,1,HudBorder,false,false);

        // 2A. LEFT VERTICAL 4-ICON RAIL (w=46, 4 stacked square-icon cells)
        string[] railIcons={"car","helmet","wrench","chart"};
        float rCellH=34f;
        for(int r=0;r<4;r++){
            int rIdx=r;float ry=1+r*rCellH;
            var rb=ChildBox(body,bw,bh,0,ry,46,rCellH-1,r==0?F1SelWhite:new Color(.110f,.132f,.184f,.96f),false,true);
            drvRailBg[i,r]=rb;
            rb.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                if(!isRace){
                    if(rIdx==2){PauseCurrent();ShowEngineering(i,true);}
                    else{managementSeat=managementSeat==i?-1:i;ApplyCompactHud();}
                    return;
                }
                if(rIdx==0){CloseHudPopup();}
                else if(rIdx==1)ToggleDriverPopup(i,3); // Driving Options
                else if(rIdx==2)ToggleDriverPopup(i,4); // Pit & Car Condition
                else if(rIdx==3)ToggleDriverPopup(i,5); // Active Strategy Wear Graph (Image 2!)
            });
            drvRailIc[i,r]=ChildIcon(rb.transform,46,rCellH-1,railIcons[r],14,7.5f,18,18,r==0?F1DarkInk:F1Sub);
            if(r<3)ChildBox(body,bw,bh,0,ry+rCellH-1,46,1,HudBorder,false,false);
        }
        ChildBox(body,bw,bh,46,1,1,bh-1,HudBorder,false,false);

        // 2B. THREE PIXEL-EXACT COLUMNS: PACE | FUEL | ERS (each 150 x 137)
        float colW=150f,colH=137f;

        // ── COL 1: PACE (x=47..197) ──
        var paceOutline=ChildBox(body,bw,bh,47,1,colW,colH,new Color(0,0,0,0),false,false);
        drvColOutline[i,0]=paceOutline;
        var paceCol=ChildBox(paceOutline.transform,colW,colH,1.5f,1.5f,colW-3,colH-3,new Color(.088f,.108f,.156f,.94f),false,true);
        paceCol.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(!isRace){managementSeat=managementSeat==i?-1:i;ApplyCompactHud();return;}
            ToggleDriverPopup(i,0);
        });
        float iw=colW-3,ih=colH-3;
        var tRingRt=ChildRect(paceCol.transform,iw,ih,10,8,22,22,"PirelliRing");
        var tRing=tRingRt.gameObject.AddComponent<Image>();tRing.sprite=f1TyreRingSprite;tRing.color=F1Red;tRing.raycastTarget=false;
        drvTyreRingImg[i]=tRing;
        drvTyreCharLbl[i]=ChildText(tRingRt,22,22,"S",0,0,22,22,11,F1Red,TextAnchor.MiddleCenter,true);
        drvTyrePctLbl[i]=ChildText(paceCol.transform,iw,ih,"96%",42,6,94,26,16,White,TextAnchor.MiddleRight,true);

        ChildIcon(paceCol.transform,iw,ih,"tyre",12,41,16,16,F1Sub);
        drvTyreTrendLbl[i]=ChildText(paceCol.transform,iw,ih,"",32,39,28,20,12,F1Cyan,TextAnchor.MiddleLeft,true);
        drvTyreTempLbl[i]=ChildText(paceCol.transform,iw,ih,"90 °C",58,38,78,22,15,F1Sub,TextAnchor.MiddleRight,true);

        // 5 Crisp 8x8 Circular Pace Dots (f1DotSprite — ZERO oval/box distortion!)
        for(int d=0;d<5;d++){
            var dRt=ChildRect(paceCol.transform,iw,ih,37+d*16,74,8,8,"PaceDot"+d);
            var dIm=dRt.gameObject.AddComponent<Image>();dIm.sprite=f1DotSprite;dIm.color=HudDotOff;dIm.raycastTarget=false;
            drvPaceDots[i,d]=dIm;
        }
        var paceFoot=ChildBox(paceCol.transform,iw,ih,0,101,iw,33,HudBtnDark,false,false);drvPaceBtnBg[i]=paceFoot;
        drvPaceBtnLbl[i]=ChildText(paceFoot.transform,iw,33,"PACE",10,0,iw-20,33,13,White,TextAnchor.MiddleLeft,true);

        ChildBox(body,bw,bh,197,1,1,bh-1,HudBorder,false,false);

        // ── COL 2: FUEL (x=198..348) ──
        var fuelOutline=ChildBox(body,bw,bh,198,1,colW,colH,new Color(0,0,0,0),false,false);
        drvColOutline[i,1]=fuelOutline;
        var fuelCol=ChildBox(fuelOutline.transform,colW,colH,1.5f,1.5f,colW-3,colH-3,new Color(.088f,.108f,.156f,.94f),false,true);
        fuelCol.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(!isRace){managementSeat=managementSeat==i?-1:i;ApplyCompactHud();return;}
            ToggleDriverPopup(i,1);
        });
        ChildIcon(fuelCol.transform,iw,ih,"fuel",12,11,16,16,White);
        drvFuelDeltaLbl[i]=ChildText(fuelCol.transform,iw,ih,"+0.4 Δ",36,6,100,26,15,White,TextAnchor.MiddleRight,true);

        ChildIcon(fuelCol.transform,iw,ih,"engine",12,41,16,16,F1Sub);
        drvEngTempLbl[i]=ChildText(fuelCol.transform,iw,ih,"118 °C",36,38,100,22,15,HudCoralRed,TextAnchor.MiddleRight,true);

        // 3 Crisp 8x8 Circular Fuel Dots
        for(int d=0;d<3;d++){
            var dRt=ChildRect(fuelCol.transform,iw,ih,53+d*16,74,8,8,"FuelDot"+d);
            var dIm=dRt.gameObject.AddComponent<Image>();dIm.sprite=f1DotSprite;dIm.color=HudDotOff;dIm.raycastTarget=false;
            drvFuelDots[i,d]=dIm;
        }
        var fuelFoot=ChildBox(fuelCol.transform,iw,ih,0,101,iw,33,HudBtnDark,false,false);drvFuelBtnBg[i]=fuelFoot;
        drvFuelBtnLbl[i]=ChildText(fuelFoot.transform,iw,33,"FUEL",10,0,iw-20,33,13,White,TextAnchor.MiddleLeft,true);

        ChildBox(body,bw,bh,348,1,1,bh-1,HudBorder,false,false);

        // ── COL 3: ERS (x=349..499) ──
        var ersOutline=ChildBox(body,bw,bh,349,1,colW,colH,new Color(0,0,0,0),false,false);
        drvColOutline[i,2]=ersOutline;
        var ersCol=ChildBox(ersOutline.transform,colW,colH,1.5f,1.5f,colW-3,colH-3,new Color(.088f,.108f,.156f,.94f),false,true);
        ersCol.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(!isRace){managementSeat=managementSeat==i?-1:i;ApplyCompactHud();return;}
            ToggleDriverPopup(i,2);
        });
        drvErsPctLbl[i]=ChildText(ersCol.transform,iw,ih,"100%",10,6,56,26,15,F1Amber,TextAnchor.MiddleLeft,true);

        // Sleek 66x12 Yellow Battery Outline + Fill Gauge (exact Image 1, 2 & 3!)
        var batOut=ChildBox(ersCol.transform,iw,ih,70,13,66,12,F1Amber,false,false);
        var batIn=ChildBox(batOut.transform,66,12,1.5f,1.5f,63,9,new Color(.09f,.11f,.16f,1f),false,false);
        var batFill=ChildBox(batIn.transform,63,9,0,0,63,9,F1Amber,false,false);
        batFill.type=Image.Type.Filled;batFill.fillMethod=Image.FillMethod.Horizontal;batFill.fillOrigin=0;batFill.fillAmount=1f;
        drvErsFillImg[i]=batFill;

        // Dual Harvest (left) / Deploy (right) 4px horizontal bars
        ChildBox(ersCol.transform,iw,ih,10,48,60,4,HudDotOff,false,false);
        var harv=ChildBox(ersCol.transform,iw,ih,10,48,60,4,F1Green,false,false);
        harv.type=Image.Type.Filled;harv.fillMethod=Image.FillMethod.Horizontal;harv.fillOrigin=1;harv.fillAmount=.2f;
        drvErsHarvestImg[i]=harv;

        ChildBox(ersCol.transform,iw,ih,76,48,60,4,HudDotOff,false,false);
        var depl=ChildBox(ersCol.transform,iw,ih,76,48,60,4,F1Amber,false,false);
        depl.type=Image.Type.Filled;depl.fillMethod=Image.FillMethod.Horizontal;depl.fillOrigin=0;depl.fillAmount=.6f;
        drvErsDeployImg[i]=depl;

        drvErsModeLbl[i]=ChildText(ersCol.transform,iw,ih,"N",10,64,iw-20,28,17,new Color(.82f,.86f,.92f,1f),TextAnchor.MiddleCenter,true);

        var ersFoot=ChildBox(ersCol.transform,iw,ih,0,101,iw,33,HudBtnDark,false,false);drvErsBtnBg[i]=ersFoot;
        drvErsBtnLbl[i]=ChildText(ersFoot.transform,iw,33,"ERS",10,0,iw-20,33,13,White,TextAnchor.MiddleLeft,true);
    }

    void RefreshDriverCardHighlights(){
        for(int i=0;i<2;i++){
            bool foc=i==hudFocusSeat;
            if(drvHeaderBg[i])drvHeaderBg[i].color=foc?F1SelWhite:HudHeaderDark;
            if(drvPosLbl[i])drvPosLbl[i].color=foc?F1DarkInk:White;
            if(drvNameLbl[i])drvNameLbl[i].color=foc?F1DarkInk:White;
            if(drvRadioIc[i])drvRadioIc[i].color=foc?new Color(.36f,.42f,.52f,.85f):F1Sub;
            if(drvCollapseLbl[i])drvCollapseLbl[i].color=foc?F1DarkInk:F1Sub;

            bool openHere=activeDriverPopupSeat==i;
            bool pOpen=openHere&&activeDriverPopupKind==0;
            bool fOpen=openHere&&activeDriverPopupKind==1;
            bool eOpen=openHere&&activeDriverPopupKind==2;
            // Highlight active column with crisp white border + white bottom bar (exact Image 1, 2 & 3!)
            if(drvColOutline[i,0])drvColOutline[i,0].color=pOpen?F1SelWhite:new Color(0,0,0,0);
            if(drvColOutline[i,1])drvColOutline[i,1].color=fOpen?F1SelWhite:new Color(0,0,0,0);
            if(drvColOutline[i,2])drvColOutline[i,2].color=eOpen?F1SelWhite:new Color(0,0,0,0);

            if(drvPaceBtnBg[i])drvPaceBtnBg[i].color=pOpen?F1SelWhite:HudBtnDark;
            if(drvPaceBtnLbl[i])drvPaceBtnLbl[i].color=pOpen?F1DarkInk:White;
            if(drvFuelBtnBg[i])drvFuelBtnBg[i].color=fOpen?F1SelWhite:HudBtnDark;
            if(drvFuelBtnLbl[i])drvFuelBtnLbl[i].color=fOpen?F1DarkInk:White;
            if(drvErsBtnBg[i])drvErsBtnBg[i].color=eOpen?F1SelWhite:HudBtnDark;
            if(drvErsBtnLbl[i])drvErsBtnLbl[i].color=eOpen?F1DarkInk:White;

            int activeRail=!openHere||activeDriverPopupKind<=2?0:activeDriverPopupKind==3?1:activeDriverPopupKind==4?2:3;
            for(int r=0;r<4;r++){
                if(!drvRailBg[i,r])continue;
                bool sel=r==activeRail;
                drvRailBg[i,r].color=sel?F1SelWhite:new Color(.110f,.132f,.184f,.96f);
                if(drvRailIc[i,r])drvRailIc[i,r].color=sel?F1DarkInk:F1Sub;
            }
        }
    }

    void ToggleDriverPopup(int seat,int kind){
        if(drvCollapsed[seat]){drvCollapsed[seat]=false;ApplyDriverCardCollapseLayout(seat);}
        if(activeDriverPopupSeat==seat&&activeDriverPopupKind==kind){CloseHudPopup();return;}
        hudFocusSeat=seat;
        if(race!=null&&world)world.Focus(roster.playerSlot(seat));
        OpenDriverCommandPopup(seat,kind);
    }

    // ── 1:1 F1M24 COMMAND POPUPS DIRECTLY ABOVE DRIVER CARD (Image 2 Strategy Graph & Image 3 FUEL COMMANDS!) ──
    void OpenDriverCommandPopup(int seat,int kind){
        if(race==null)return;
        if(!f1DotSprite)EnsureTheme();
        var c=race.cars[roster.playerSlot(seat)];
        float x=seat==0?16f:1080f,w=504f;
        float h=kind==0?276f:kind==5?236f:kind==4?294f:226f;
        var p=HudPopup("DriverCmd",x,700f-h,w,h);
        float pw=w-3f,ph=h-3f;
        activeDriverPopupSeat=seat;activeDriverPopupKind=kind;
        RefreshDriverCardHighlights();

        string title=kind==0?"PACE COMMANDS":kind==1?"FUEL COMMANDS":kind==2?"ERS COMMANDS":kind==3?"DRIVING OPTIONS":kind==4?"CAR CONDITION & PIT STOP":"ACTIVE RACE STRATEGY";
        ChildText(p,pw,ph,title,14,10,pw-64,28,15,White,TextAnchor.MiddleLeft,true);
        HudButtonChild(p,pw,ph,"✕",pw-40,8,30,30,CloseHudPopup,false,13);
        ChildBox(p,pw,ph,10,44,pw-20,1,HudBorder,false,false);

        if(kind==0){
            // PACE COMMANDS (5 radio rows with crisp circular dots matching F1M24!)
            string[] names={"Attack","Aggressive","Standard","Light","Conserve"};
            string[] effects={"++ Pace · High Heat","+ Pace · Warm","Balanced","Cool · Save","Max Save"};
            int[] mapIdx={4,3,2,1,0};
            for(int r=0;r<5;r++){
                int lvl=mapIdx[r];bool sel=c.pace==lvl;
                float ry=54f+r*42f;
                var row=ChildBox(p,pw,ph,10,ry,pw-20,38,sel?new Color(.19f,.26f,.42f,.98f):HudSubCell,true,true);
                row.gameObject.AddComponent<Button>().onClick.AddListener(()=>{race.SetDriverCommand(c.id,0,lvl);RefreshRace();OpenDriverCommandPopup(seat,0);});
                if(sel)ChildBox(row.transform,pw-20,38,0,0,4,38,F1Cyan,false,false);
                ChildText(row.transform,pw-20,38,sel?"●":"○",12,0,20,38,14,sel?F1SelWhite:F1Sub,TextAnchor.MiddleCenter,true);
                for(int d=0;d<5;d++){
                    var dRt=ChildRect(row.transform,pw-20,38,36+d*12,15,7,7,"PDot");
                    var dIm=dRt.gameObject.AddComponent<Image>();dIm.sprite=f1DotSprite;
                    dIm.color=d<=lvl?PaceActiveColors[lvl]:HudDotOff;dIm.raycastTarget=false;
                }
                ChildText(row.transform,pw-20,38,names[r],104,0,150,38,14,White,TextAnchor.MiddleLeft,true);
                ChildText(row.transform,pw-20,38,effects[r],260,0,pw-294,38,12,sel?F1Cyan:F1Sub,TextAnchor.MiddleRight,false);
            }
        }else if(kind==1){
            // FUEL COMMANDS (1:1 Image 3 Top-Right: Push ••• / Balanced •• / Conserve •!)
            ChildText(p,pw,ph,"COMMANDS",14,50,180,22,12,F1Sub,TextAnchor.MiddleLeft,true);
            ChildText(p,pw,ph,"PACE",294,50,86,22,12,F1Sub,TextAnchor.MiddleCenter,true);
            ChildText(p,pw,ph,"FUEL / LAP",386,50,104,22,12,F1Sub,TextAnchor.MiddleCenter,true);
            string[] names={"Push","Balanced","Conserve"};
            string[] pImp={"✓","—","▲"};
            string[] fImp={"▲▲","▲","▲"};
            int[] mapIdx={2,1,0};
            for(int r=0;r<3;r++){
                int lvl=mapIdx[r];bool sel=c.fuelMode==lvl;
                float ry=78f+r*44f;
                var row=ChildBox(p,pw,ph,10,ry,pw-20,40,sel?new Color(.19f,.26f,.42f,.98f):HudSubCell,true,true);
                row.gameObject.AddComponent<Button>().onClick.AddListener(()=>{race.SetDriverCommand(c.id,2,lvl);RefreshRace();OpenDriverCommandPopup(seat,1);});
                if(sel)ChildBox(row.transform,pw-20,40,0,0,4,40,F1Cyan,false,false);
                ChildText(row.transform,pw-20,40,sel?"●":"○",12,0,20,40,14,sel?F1SelWhite:F1Sub,TextAnchor.MiddleCenter,true);
                Color dotCol=lvl==2?HudCoralRed:lvl==1?F1Amber:new Color(.70f,.46f,.98f,1f);
                for(int d=0;d<3;d++){
                    var dRt=ChildRect(row.transform,pw-20,40,36+d*12,16,7,7,"FDot");
                    var dIm=dRt.gameObject.AddComponent<Image>();dIm.sprite=f1DotSprite;
                    dIm.color=d<=lvl?dotCol:HudDotOff;dIm.raycastTarget=false;
                }
                ChildText(row.transform,pw-20,40,names[r],80,0,180,40,14,White,TextAnchor.MiddleLeft,true);
                ChildText(row.transform,pw-20,40,pImp[r],284,0,86,40,14,r==0?F1Green:r==2?HudCoralRed:F1Sub,TextAnchor.MiddleCenter,true);
                ChildText(row.transform,pw-20,40,fImp[r],376,0,104,40,14,r==0?HudCoralRed:r==2?F1Cyan:HudCoralRed,TextAnchor.MiddleCenter,true);
            }
        }else if(kind==2){
            // ERS COMMANDS (Deploy / Neutral / Harvest)
            string[] names={"Deploy","Neutral","Harvest"};
            string[] desc={"Max Straight Speed · Drains ERS","Balanced Auto Deployment","Recharges Battery · Slight Pace Loss"};
            int[] mapIdx={2,1,0};
            for(int r=0;r<3;r++){
                int lvl=mapIdx[r];bool sel=c.energyMode==lvl;
                float ry=58f+r*48f;
                var row=ChildBox(p,pw,ph,10,ry,pw-20,42,sel?new Color(.19f,.26f,.42f,.98f):HudSubCell,true,true);
                row.gameObject.AddComponent<Button>().onClick.AddListener(()=>{race.SetDriverCommand(c.id,1,lvl);RefreshRace();OpenDriverCommandPopup(seat,2);});
                if(sel)ChildBox(row.transform,pw-20,42,0,0,4,42,F1Amber,false,false);
                ChildText(row.transform,pw-20,42,(sel?"●  ":"○  ")+names[r],14,0,150,42,14,White,TextAnchor.MiddleLeft,true);
                ChildText(row.transform,pw-20,42,desc[r],170,0,pw-204,42,12,sel?F1Amber:F1Sub,TextAnchor.MiddleRight,false);
            }
        }else if(kind==3){
            // DRIVING OPTIONS
            string[] ovt={"Low","Standard","High"};
            string[] def={"Passive","Standard","Always Defend"};
            HudButtonChild(p,pw,ph,"OVERTAKE AGGRESSION:  "+ovt[Mathf.Clamp(c.attackMode,0,2)],12,56,pw-24,38,()=>{c.attackMode=(c.attackMode+1)%3;RefreshRace();OpenDriverCommandPopup(seat,3);},c.attackMode==2,13);
            HudButtonChild(p,pw,ph,"DEFEND APPROACH:  "+def[Mathf.Clamp(c.defendMode,0,2)],12,102,pw-24,38,()=>{c.defendMode=(c.defendMode+1)%3;RefreshRace();OpenDriverCommandPopup(seat,3);},c.defendMode==2,13);
            HudButtonChild(p,pw,ph,"AVOID KERBS: "+(c.avoidKerbs?"ON":"OFF"),12,148,(pw-32)*.5f,38,()=>{c.avoidKerbs=!c.avoidKerbs;RefreshRace();OpenDriverCommandPopup(seat,3);},c.avoidKerbs,12);
            HudButtonChild(p,pw,ph,"CLEAN AIR: "+(c.cleanAir?"ON":"OFF"),20+(pw-32)*.5f,148,(pw-32)*.5f,38,()=>{c.cleanAir=!c.cleanAir;RefreshRace();OpenDriverCommandPopup(seat,3);},c.cleanAir,12);
        }else if(kind==4){
            // CAR CONDITION & PIT STOP
            int fw=Mathf.RoundToInt((1f-Mathf.Clamp01(c.frontWingDamage))*100f);
            int bd=Mathf.RoundToInt((1f-Mathf.Clamp01(c.bodyDamage))*100f);
            int rw=Mathf.RoundToInt((1f-Mathf.Clamp01(c.rearWingDamage))*100f);
            ChildText(p,pw,ph,"FRONT WING "+fw+"%   ·   BODY "+bd+"%   ·   REAR WING "+rw+"%",12,52,pw-24,26,13,fw<90||bd<90||rw<90?F1Amber:F1Green,TextAnchor.MiddleCenter,true);
            ChildText(p,pw,ph,"SELECT NEXT COMPOUND",14,84,pw-28,22,11,F1Sub,TextAnchor.MiddleLeft,true);
            float twBtn=(pw-24-4*6)/5f;
            for(int t=0;t<5;t++){
                int comp=t;
                var tb=HudButtonChild(p,pw,ph,RaceSim.TYRE_LETTERS[t]+" ("+c.tyreStock[t]+")",12+t*(twBtn+6),110,twBtn,38,()=>{race.SetDriverCommand(c.id,3,comp);RefreshRace();OpenDriverCommandPopup(seat,4);},c.nextTyre==t,13);
                tb.interactable=c.tyreStock[t]>0;
            }
            var plan=weekend.drivers[seat];
            HudButtonChild(p,pw,ph,plan.autoBox?"AUTO PIT: ON":"AUTO PIT: OFF",12,160,(pw-32)*.5f,38,()=>{plan.autoBox=!plan.autoBox;OpenDriverCommandPopup(seat,4);},plan.autoBox,13);
            HudButtonChild(p,pw,ph,c.replaceFrontWing?"FRONT WING: REPLACE":"FRONT WING: KEEP",20+(pw-32)*.5f,160,(pw-32)*.5f,38,()=>{if(c.pit<2)c.replaceFrontWing=!c.replaceFrontWing;OpenDriverCommandPopup(seat,4);},c.replaceFrontWing,12);
            var boxBtn=HudButtonChild(p,pw,ph,c.pit==1?"CANCEL PIT CALL":"BOX THIS LAP  ›",12,212,pw-24,46,()=>{race.callPit(c.id);CloseHudPopup();RefreshRace();},true,15);
            boxBtn.GetComponent<Image>().color=F1Red;ButtonText(boxBtn).color=White;
            boxBtn.interactable=c.pit<2&&c.finish<=0;
        }else if(kind==5){
            // 1:1 IMAGE 2 LIVE STRATEGY TYRE DEGRADATION GRAPH POPUP ABOVE DRIVER CARD!!
            var gRt=ChildRect(p,pw,ph,12,54,pw-24,116,"LiveStrategyWearGraph");
            var wg=gRt.gameObject.AddComponent<StrategyWearGraphic>();wg.raycastTarget=false;
            wg.BindWeekend(weekend,seat,Math.Min(race.laps,c.lap+1));
            var dr=weekend.drivers[seat];
            string stints="";for(int s=0;s<=dr.stops;s++)stints+=(s>0?"  →  ":"")+RaceSim.TYRE_LETTERS[dr.compound[s]]+(s>0?" (L"+dr.boxLap[s]+")":"");
            ChildText(p,pw,ph,"STRATEGY A:  "+stints+"  ·  "+(dr.autoBox?"AUTO":"MANUAL"),14,180,pw-152,40,12,F1Cyan,TextAnchor.MiddleLeft,true);
            HudButtonChild(p,pw,ph,"PIT OPTIONS ›",pw-132,182,120,36,()=>OpenDriverCommandPopup(seat,4),false,12);
        }
    }

    // ── 1:1 IMAGE 3 BOTTOM: IN-SESSION DATA VIEW OVERLAY (DRIVERS / CAR CONDITION / TRACK DETAILS) ──
    void OpenHudDataView(){
        CloseHudDataOverlay();
        if(topDataTabBg)topDataTabBg.color=F1SelWhite;
        if(topDataTabIc)topDataTabIc.color=F1DarkInk;
        if(topRaceTabBg)topRaceTabBg.color=HudBtnDark;
        if(topRaceTabIc)topRaceTabIc.color=White;
        if(topViewTitleText)topViewTitleText.text="DATA VIEW";

        float ow=1024f,oh=576f;
        var ov=Rect(screen,"HudDataView",264,104,ow,oh);
        hudDataOverlay=ov.gameObject;ov.SetAsLastSibling();
        ChildBox(ov,ow,oh,0,0,ow,oh,HudBorder,true,false);
        ChildBox(ov,ow,oh,1.5f,1.5f,ow-3,oh-3,new Color(.078f,.098f,.145f,.97f),true,true);

        // Top Tabs: DRIVERS | CAR CONDITION | TRACK DETAILS (exact Image 3 bottom!)
        string[] tabs={"DRIVERS","CAR CONDITION","TRACK DETAILS"};
        for(int t=0;t<3;t++){
            int idx=t;bool sel=hudDataTab==t;
            var tb=HudButtonChild(ov,ow,oh,tabs[t],16+t*220,14,208,42,()=>{hudDataTab=idx;OpenHudDataView();},sel,14);
            if(sel)ChildBox(tb.transform,208,42,0,38,208,4,F1Cyan,false,false);
        }
        HudButtonChild(ov,ow,oh,"CLOSE  ✕",ow-138,14,122,42,CloseHudDataOverlay,false,13);
        ChildBox(ov,ow,oh,16,66,ow-32,1,HudBorder,false,false);

        if(hudDataTab==0){
            for(int i=0;i<2;i++){
                int id=roster.playerSlot(i);var drv=roster.slotDriver(id);Color tc=TeamTint(roster.slotTeam(id/2).color);
                float ry=82+i*240;
                ChildBox(ov,ow,oh,18,ry,ow-36,226,HudSubCell,true,false);
                ChildBox(ov,ow,oh,18,ry,8,226,tc,false,false);
                ChildText(ov,ow,oh,"#"+drv.number+"  "+drv.name.ToUpperInvariant(),38,ry+10,360,36,18,White,TextAnchor.MiddleLeft,true);
                if(race!=null){
                    var c=race.cars[id];
                    ChildText(ov,ow,oh,"P"+race.rank(id)+"  ·  BEST "+FormatLap(c.best)+"  ·  LAST "+FormatLap(c.last),420,ry+10,ow-450,36,14,F1Cyan,TextAnchor.MiddleRight,true);
                    var wgRt=ChildRect(ov,ow,oh,38,ry+54,ow-76,120,"DataWear"+i);
                    var wg=wgRt.gameObject.AddComponent<StrategyWearGraphic>();wg.raycastTarget=false;
                    wg.BindWeekend(weekend,i,Math.Min(race.laps,c.lap+1));
                    ChildText(ov,ow,oh,"TYRE "+Mathf.RoundToInt(c.wear)+"% ("+Mathf.RoundToInt(c.temp)+"°C)   ·   ERS "+Mathf.RoundToInt(c.energy)+"%   ·   FUEL "+race.fuelDelta(c).ToString("+0.0;-0.0")+"L   ·   STOPS "+c.stops,38,ry+184,ow-76,30,13,F1Sub,TextAnchor.MiddleLeft,true);
                }else{
                    var dr=weekend.drivers[i];
                    ChildText(ov,ow,oh,"SETUP CONFIDENCE: "+Mathf.RoundToInt(dr.confidence*100)+"%   ·   ACCLIMATISATION: "+Mathf.RoundToInt(weekend.Familiarity(i)*100)+"%   ·   FEEDBACK LAPS: "+dr.feedbackLaps,38,ry+84,ow-76,46,15,F1Cyan,TextAnchor.MiddleLeft,true);
                }
            }
        }else if(hudDataTab==1){
            for(int i=0;i<2;i++){
                int id=roster.playerSlot(i);var drv=roster.slotDriver(id);Color tc=TeamTint(roster.slotTeam(id/2).color);
                float ry=82+i*240;
                ChildBox(ov,ow,oh,18,ry,ow-36,226,HudSubCell,true,false);
                ChildBox(ov,ow,oh,18,ry,8,226,tc,false,false);
                ChildText(ov,ow,oh,"CAR "+(i+1)+"  ·  "+drv.name.ToUpperInvariant(),38,ry+12,480,36,17,White,TextAnchor.MiddleLeft,true);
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
                    float px=38+(p%3)*316,py=ry+64+(p/3)*74;
                    Color vc=vals[p]<45f?F1Red:vals[p]<75f?F1Amber:F1Green;
                    ChildText(ov,ow,oh,parts[p],px,py,190,26,12,F1Sub,TextAnchor.MiddleLeft,true);
                    ChildText(ov,ow,oh,Mathf.RoundToInt(vals[p])+"%",px+190,py,100,26,13,vc,TextAnchor.MiddleRight,true);
                    ChildBox(ov,ow,oh,px,py+30,290,14,new Color(.14f,.18f,.26f,1f),true,false);
                    ChildBox(ov,ow,oh,px,py+30,290*Mathf.Clamp01(vals[p]/100f),14,vc,true,false);
                }
            }
        }else{
            var mRt=ChildRect(ov,ow,oh,24,84,540,468,"DataTrackMap");
            var tg=mRt.gameObject.AddComponent<TitleCircuitGraphic>();tg.raycastTarget=false;tg.BindTrack(track);
            ChildText(ov,ow,oh,track.name.ToUpperInvariant(),590,92,410,38,19,White,TextAnchor.MiddleLeft,true);
            ChildText(ov,ow,oh,track.location.ToUpperInvariant()+", "+track.country.ToUpperInvariant(),590,132,410,28,13,F1Cyan,TextAnchor.MiddleLeft,true);
            string[] info={
                "LENGTH: "+(track.length/1000f).ToString("0.000")+" KM",
                "RACE LAPS: "+weekend.laps,
                "PIT LANE LOSS: ~"+(race!=null?race.pitLoss():weekend.pitLoss).ToString("0.0")+" SEC",
                "TRACK TEMP: "+(race!=null?race.trackTemp:34f).ToString("0.0")+"°C",
                "SURFACE WATER: "+(race!=null?race.wetness*4.5f:0f).ToString("0.00")+" mm",
                "OPTIMAL LINE: CYAN  ·  DRS: GREEN"
            };
            for(int k=0;k<info.Length;k++)ChildText(ov,ow,oh,info[k],590,184+k*54,410,38,14,k==5?F1Green:White,TextAnchor.MiddleLeft,true);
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
            drvDrsBg[seat].color=drsOn?new Color(.12f,.76f,.32f,.98f):new Color(.22f,.26f,.34f,.62f);
            drvDrsLbl[seat].color=drsOn?White:new Color(.66f,.71f,.80f,.90f);
        }
        bool hasDmg=c.frontWingDamage>.15f||c.bodyDamage>.15f||c.rearWingDamage>.15f;
        if(drvDamageBoxBg[seat])drvDamageBoxBg[seat].color=hasDmg?new Color(.76f,.20f,.18f,.92f):new Color(.24f,.28f,.36f,.55f);
        if(drvDamageIc[seat])drvDamageIc[seat].color=hasDmg?White:new Color(.58f,.64f,.72f,.80f);

        var tCol=TyreTint(c.tyre);
        if(drvTyreRingImg[seat])drvTyreRingImg[seat].color=tCol;
        if(drvTyreCharLbl[seat]){drvTyreCharLbl[seat].text=RaceSim.TYRE_LETTERS[Mathf.Clamp(c.tyre,0,4)].ToString();drvTyreCharLbl[seat].color=tCol;}
        if(drvTyrePctLbl[seat]){drvTyrePctLbl[seat].text=Mathf.RoundToInt(c.wear)+"%";drvTyrePctLbl[seat].color=c.wear<25f?F1Red:White;}

        // 1:1 F1M24 Tyre temperature trend arrows << (cooling) / >> (heating) + color coding (Image 1, 2 & 3!)
        if(drvTyreTrendLbl[seat]){
            if(drvPrevTemp[seat]<0f)drvPrevTemp[seat]=c.temp;
            float dt=c.temp-drvPrevTemp[seat];
            drvPrevTemp[seat]=Mathf.Lerp(drvPrevTemp[seat],c.temp,.25f);
            if(dt>.12f||c.pace>=3){drvTyreTrendLbl[seat].text=">>";drvTyreTrendLbl[seat].color=c.temp>106f?HudCoralRed:F1Amber;}
            else if(dt<-.12f||c.pace<=1){drvTyreTrendLbl[seat].text="<<";drvTyreTrendLbl[seat].color=F1Cyan;}
            else{drvTyreTrendLbl[seat].text="";}
        }
        if(drvTyreTempLbl[seat]){
            drvTyreTempLbl[seat].text=Mathf.RoundToInt(c.temp)+" °C";
            drvTyreTempLbl[seat].color=c.temp>108f?HudCoralRed:c.temp<78f?F1Cyan:new Color(.82f,.86f,.92f,1f);
        }
        // 5 Crisp Circular Pace dots
        for(int d=0;d<5;d++){
            if(drvPaceDots[seat,d])drvPaceDots[seat,d].color=d<=c.pace?PaceActiveColors[c.pace]:HudDotOff;
        }
        // Fuel delta + engine temp + 3 Crisp Circular Fuel dots
        float fDelta=race.fuelDelta(c);
        if(drvFuelDeltaLbl[seat]){
            drvFuelDeltaLbl[seat].text=(fDelta>=0?"+":"")+fDelta.ToString("0.0")+" Δ";
            drvFuelDeltaLbl[seat].color=fDelta<-.2f?HudCoralRed:fDelta>.3f?F1Green:White;
        }
        float engTemp=106f+c.fuelMode*5.5f+c.pace*1.6f;
        if(drvEngTempLbl[seat]){
            drvEngTempLbl[seat].text=Mathf.RoundToInt(engTemp)+" °C";
            drvEngTempLbl[seat].color=engTemp>116f?HudCoralRed:new Color(.82f,.86f,.92f,1f);
        }
        Color fDotCol=c.fuelMode==2?HudCoralRed:c.fuelMode==1?F1Amber:new Color(.70f,.46f,.98f,1f);
        for(int d=0;d<3;d++){
            if(drvFuelDots[seat,d])drvFuelDots[seat,d].color=d<=c.fuelMode?fDotCol:HudDotOff;
        }
        // ERS % + yellow battery gauge + dual Harvest/Deploy meter + mode letter
        if(drvErsPctLbl[seat])drvErsPctLbl[seat].text=Mathf.RoundToInt(c.energy)+"%";
        if(drvErsFillImg[seat])drvErsFillImg[seat].fillAmount=Mathf.Clamp01(c.energy*.01f);
        if(drvErsHarvestImg[seat])drvErsHarvestImg[seat].fillAmount=c.energyMode==0?.85f:c.energyMode==1?.25f:0f;
        if(drvErsDeployImg[seat])drvErsDeployImg[seat].fillAmount=c.energyMode==2?.92f:c.energyMode==1?.45f:0f;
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
            if(topForecastText)topForecastText.text=!race.changingWeather?"3 minutes":race.wetness>.10f?"Rain active":"Rain ~L"+Math.Max(curLap+1,Mathf.RoundToInt(race.weatherETA));
            if(topTrackTempText)topTrackTempText.text=race.trackTemp.ToString("0.0")+"°C";
            if(topSurfaceText)topSurfaceText.text=race.wetness>.45f?"Wet":race.wetness>.12f?"Damp":"Dry";
            if(topWaterMmText)topWaterMmText.text=(race.wetness*4.5f).ToString("0.00")+" mm";
            float prog=Mathf.Clamp01(curLap/(float)Math.Max(1,race.laps));
            if(topRubberText){
                topRubberText.text=prog>.66f?"◆ High":prog>.30f?"◆ Medium":"◆ Very Low";
                topRubberText.color=prog>.66f?F1Green:prog>.30f?F1Amber:HudCoralRed;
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
        var p=Rect(screen,"TeamRadio",590,14,420,76);radioRoot=p.gameObject;
        ChildBox(p,420,76,0,0,420,76,HudBorder,true,false);
        ChildBox(p,420,76,1.5f,1.5f,417,73,HudCardBg,true,false);
        ChildBox(p,420,76,4,8,4,60,F1Cyan,false,false);
        radioHeader=ChildText(p,420,76,"TEAM RADIO",18,6,260,22,13,F1Cyan,TextAnchor.MiddleLeft,true);
        ChildText(p,420,76,"▂▅▇▃▆▅▂",290,4,116,24,14,F1Cyan,TextAnchor.MiddleRight,true);
        radioText=ChildText(p,420,76,"",18,28,386,42,15,White,TextAnchor.MiddleLeft,false);
        radioText.horizontalOverflow=HorizontalWrapMode.Wrap;
        radioRoot.SetActive(false);
    }
    void BuildCommentary(){
        commentary=new CommentaryDirector();commentarySpeech=screen.gameObject.AddComponent<CommentarySpeech>();
        var panel=Rect(screen,"BroadcastCommentary",550,756,500,68);
        commentaryRoot=panel.gameObject;
        ChildBox(panel,500,68,0,0,500,68,HudBorder,true,false);
        ChildBox(panel,500,68,1.5f,1.5f,497,65,HudShell,true,false);
        ChildBox(panel,500,68,4,2,492,3,F1Red,false,false);
        ChildText(panel,500,68,"BROADCAST COMMENTARY",14,8,472,18,11,F1Cyan,TextAnchor.MiddleLeft,true);
        commentaryText=ChildText(panel,500,68,"",14,26,472,38,14,White,TextAnchor.MiddleLeft,false);
        commentaryText.horizontalOverflow=HorizontalWrapMode.Wrap;
        commentaryRoot.SetActive(false);
    }
    void TickCommentary(){
        if(commentary==null||!commentaryRoot||race==null)return;
        string line=commentary.Observe(race);
        if(line!=null){if(commentarySpeech)commentarySpeech.Speak(line);commentaryText.text=line;commentaryUntil=Time.unscaledTime+5.5f;}
        commentaryRoot.SetActive(overlayVisible&&Time.unscaledTime<commentaryUntil);
    }
    void BuildFastest(){
        var p=Rect(screen,"FastestLapBanner",590,98,420,46);fastestRoot=p.gameObject;
        ChildBox(p,420,46,0,0,420,46,FastPurple,true,false);
        ChildBox(p,420,46,1.5f,1.5f,417,43,new Color(.11f,.04f,.20f,.95f),true,false);
        ChildBox(p,420,46,4,6,4,34,FastPurple,false,false);
        fastestName=ChildText(p,420,46,"",18,0,264,46,14,White,TextAnchor.MiddleLeft,true);
        fastestTime=ChildText(p,420,46,"",286,0,120,46,16,FastPurple,TextAnchor.MiddleRight,true);
        fastestRoot.SetActive(false);
    }
    void CompactRadio(string message,string header="TEAM RADIO",bool force=false){
        if(!radioRoot||!radioHeader||!radioText||string.IsNullOrWhiteSpace(message))return;
        if(force||message!=lastHudRadio){lastHudRadio=message;radioHeader.text=header;radioText.text="\""+message+"\"";radioUntil=Time.unscaledTime+5.5f;radioRoot.SetActive(overlayVisible);}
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
        if(fastestRoot)fastestRoot.SetActive(overlayVisible&&Time.unscaledTime<fastestUntil);
        TickCommentary();
        if(radioRoot)radioRoot.SetActive(overlayVisible&&Time.unscaledTime<radioUntil);
    }
}
}
