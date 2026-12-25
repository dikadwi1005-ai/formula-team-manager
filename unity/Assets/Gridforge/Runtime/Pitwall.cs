using System;
using System.Linq;
using System.Collections;
using System.Globalization;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Profiling;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall : MonoBehaviour {
    static readonly Color Ink=new Color(.051f,.067f,.102f,1), Panel=new Color(.086f,.110f,.165f,.96f), Panel2=new Color(.122f,.157f,.235f,.98f), Accent=new Color(.882f,.024f,.000f,1), Muted=new Color(.62f,.69f,.80f), White=new Color(.97f,.98f,1);
    const float W=1600,H=900;
    RosterData rosterData;GridTuning tuning;CalendarData calendar;SeasonRoster standard,roster;TeamIdentity custom;
    Career career;Track track;Weekend weekend;RaceWorld sessionWorld;SessionPresentation sessionPresentation;bool sessionLoading;int managedPage,managedFocus,managedCameraFocus=-1;Text managedCamera;WeekendFlow weekendFlow;RaceSim race;FormationLap formation;RaceWorld world;Camera cam;RectTransform fullRoot,safe,hudSafe,screen;GameObject fullBackdrop;UnityEngine.Rect lastSafeArea;Font font;float introTime=-1f;
    int venue,team=3,lapMode=0,speed=1,page,quality=1;bool rain=true,careerRace,saveLocked,recorded,profilerVisible=false,startingRace;float accum,hudTime,lastFrame,safeAspectScale=1f,sideExtra=0f;string status="";
    Text sessionText,weatherText,radioText,profileText,cameraText;Text[] timing,driverRead;Image[] timingColor;
    Text managedClock;Text[] managedRows,managedTimes,managedLaps,managedStates,managedDrivers,managedTyre,managedProgram,managedPace;Button[] managedRelease,managedBox,managedTyreBtn,managedProgramBtn,managedPaceBtn,managedSetupBtn;Button managedContinue;Button[] managedSpeedButtons;SessionTrackGraphic managedMap;
    int managedSpeed=1;float managedAccum,managedRefresh;Text formationText,lightsText;Image[] startLight;float lightTime=-1,lightRelease=6.2f;GameObject lightOverlay;
    readonly float[] frameMs=new float[600],scratch=new float[600];int frameCount,frameCursor;float simMs;int previousWidth,previousHeight;
    void Start(){try{
        Screen.fullScreen=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;Screen.sleepTimeout=SleepTimeout.NeverSleep;
        rosterData=Load<RosterData>("season-2026");tuning=Load<GridTuning>("grid-tuning");calendar=Load<CalendarData>("calendar");standard=new SeasonRoster(rosterData.teams,3,tuning);custom=SaveFile.ReadCustom();if(custom!=null)standard.withCustom(custom);
        font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");if(!font)throw new InvalidOperationException("Font unavailable");
        cam=new GameObject("Broadcast camera").AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Ink;cam.enabled=false;cam.gameObject.AddComponent<AudioListener>();
        var eventObj=new GameObject("Touch input");eventObj.AddComponent<EventSystem>();eventObj.AddComponent<StandaloneInputModule>();
        var canvasObj=new GameObject("Pitwall UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=canvasObj.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;var scaler=canvasObj.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;scaler.scaleFactor=1f;
        fullRoot=Rect(canvasObj.transform,"Full display",0,0,W,H);fullBackdrop=Block(fullRoot,0,0,W,H,Ink).gameObject;fullBackdrop.GetComponent<Image>().raycastTarget=false;safe=Rect(fullRoot,"Touch safe area",0,0,W,H);hudSafe=Rect(fullRoot,"HUD full safe area",0,0,W,H);Fit();profilerVisible=PlayerPrefs.GetInt("showProfiler",0)==1;ChooseTeam(Mathf.Clamp(PlayerPrefs.GetInt("team",3),0,custom==null?10:11));int defaultQ=(SystemInfo.systemMemorySize>0&&SystemInfo.systemMemorySize<4500)||SystemInfo.processorCount<=4?0:1;if(!PlayerPrefs.HasKey("fps")&&defaultQ==0)PlayerPrefs.SetInt("fps",30);Quality(Mathf.Clamp(PlayerPrefs.GetInt("quality",defaultQ),0,2));ShowBootSplash();StartUpdateChannel();
    }catch(Exception e){Debug.LogException(e);status=e.Message;if(safe!=null){NewPage("IMPORT ERROR","Check asset preparation");F1DarkCard(120,160,1360,420,false,F1CardDark);HqText(screen,status,168,210,1264,320,24,White,TextAnchor.UpperLeft,false);}}}
    static string LivePatchFile(string n)=>System.IO.Path.Combine(Application.persistentDataPath,"live-patch",n+".json");
    T Load<T>(string n){
        try{string lp=LivePatchFile(n);if(System.IO.File.Exists(lp)){var parsed=JsonUtility.FromJson<T>(System.IO.File.ReadAllText(lp));if(parsed!=null)return parsed;}}catch(Exception){}
        var asset=Resources.Load<TextAsset>("Gridforge/"+n);if(!asset)throw new InvalidOperationException("Missing packaged data "+n);return JsonUtility.FromJson<T>(asset.text);
    }
    void Fit(){if(safe==null)return;var a=Screen.safeArea;var b=SafeLayout.Bounds(Screen.width,Screen.height,a.x,a.y,a.width,a.height);
        float cx=(b[0]+b[2])*.5f,cy=(b[1]+b[3])*.5f;
        safe.anchorMin=new Vector2(cx,cy);safe.anchorMax=new Vector2(cx,cy);safe.pivot=new Vector2(.5f,.5f);
        safe.sizeDelta=new Vector2(W,H);safe.anchoredPosition=Vector2.zero;
        if(hudSafe){hudSafe.anchorMin=new Vector2(b[0],b[1]);hudSafe.anchorMax=new Vector2(b[2],b[3]);hudSafe.offsetMin=hudSafe.offsetMax=Vector2.zero;}
        float sw=(b[2]-b[0])*Screen.width,sh=(b[3]-b[1])*Screen.height;
        safeAspectScale=1f;
        previousWidth=Screen.width;previousHeight=Screen.height;lastSafeArea=a;
        var scaler=fullRoot.GetComponentInParent<CanvasScaler>();
        float scale=Mathf.Max(.1f,Mathf.Min(sw/W,sh/H));
        if(scaler)scaler.scaleFactor=scale;
        sideExtra=Mathf.Max(0f,(sw/scale-W)*.5f);
        foreach(var glass in safe.GetComponentsInChildren<MenuGlassGraphic>(true))glass.SetVerticesDirty();
    }
    RectTransform Rect(Transform parent,string name,float x,float y,float w,float h){var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rt.SetParent(parent,false);rt.anchorMin=new Vector2(x/W,1-(y+h)/H);rt.anchorMax=new Vector2((x+w)/W,1-y/H);rt.offsetMin=rt.offsetMax=Vector2.zero;return rt;}
    // All layout coordinates are normalized against the true 16:9 safe-area canvas (1:1 square pixels on every screen).
    RectTransform Block(Transform p,float x,float y,float w,float h,Color c){var rt=Rect(p,"Panel",x,y,w,h);var im=rt.gameObject.AddComponent<Image>();im.color=c;if(c==Panel||c==Panel2)Skin(im);return rt;}
    Text Label(Transform p,string value,float x,float y,float w,float h,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft){var rt=Rect(p,"Text",x,y,w,h);var t=rt.gameObject.AddComponent<Text>();t.font=themedPage&&menuFont?menuFont:font;t.text=value;t.fontSize=size;t.color=c;t.alignment=align;t.verticalOverflow=VerticalWrapMode.Truncate;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.raycastTarget=false;return t;}
    Button Btn(Transform p,string value,float x,float y,float w,float h,Action action,bool active=false){
        var rt=Block(p,x,y,w,h,active?F1ActiveWhite:F1CardRow);
        var im=rt.GetComponent<Image>();SkinRound(im);
        var btn=rt.gameObject.AddComponent<Button>();
        var colors=btn.colors;
        colors.highlightedColor=active?new Color(.90f,.93f,.98f,1f):new Color(1.18f,1.22f,1.30f,1f);
        colors.pressedColor=new Color(.76f,.80f,.86f,1f);
        colors.disabledColor=new Color(.55f,.58f,.64f,.65f);
        btn.colors=colors;btn.targetGraphic=im;
        var lbl=Label(rt,value,36,0,1528,900,22,active?F1ActiveInk:White,TextAnchor.MiddleCenter);
        if(menuBold)lbl.font=menuBold;lbl.fontStyle=FontStyle.Normal;
        btn.onClick.AddListener(()=>action());return btn;
    }
    void NewPage(string name,string sub,bool racePage=false){
        ClearPauseOverlay();CloseMainMenu();if(name!="WEEKEND PREPARATION")EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(!racePage);if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(racePage&&hudSafe?hudSafe:safe,name,0,0,W,H);
        if(racePage)return;
        F1LightBackdrop(false);
        F1LightHeader(name,sub,null,false);
    }
    void ChooseTeam(int id){team=id;roster=id==11?standard.withCustom(custom):standard.standard(id);PlayerPrefs.SetInt("team",id);PlayerPrefs.Save();saveLocked=false;try{career=SaveFile.Load(roster,calendar.venues.Length);status=SaveFile.RecoveredBackup?"CAREER RECOVERED FROM BACKUP — latest save was unreadable":"";}catch(Exception e){career=new Career(roster,calendar.venues.Length);saveLocked=true;status="SAVE LOCKED — original retained: "+e.Message;}venue=Mathf.Min(career.round,calendar.venues.Length-1);}
    void Save(){if(saveLocked)return;try{SaveFile.Save(career);}catch(Exception e){saveLocked=true;status="Could not write save; original retained: "+e.Message;}}
    void HQ(){onlineScreenOpen=false;RestoreOfflineRosterIfNeeded();RenderHqHome();}
    void Teams(){chooseTeamIndex=team;CareerPicker(false);}
    InputField Entry(string prompt,string initial,float y,float x,float w){
        HqText(screen,prompt,x,y,w,28,16,F1Sub,TextAnchor.MiddleLeft,true);
        var border=Block(screen,x,y+30,w,64,F1CardBorder);SkinRound(border.GetComponent<Image>());border.GetComponent<Image>().raycastTarget=false;
        var rect=Block(screen,x+2,y+32,w-4,60,F1CardSub);SkinRound(rect.GetComponent<Image>());
        var input=rect.gameObject.AddComponent<InputField>();
        var txt=ChildText(rect,w-4,60,initial,18,0,w-40,60,24,White,TextAnchor.MiddleLeft,true);
        input.textComponent=txt;input.text=initial;
        return input;
    }
    void Creator(){OpenCreateTeamWizard();}
    void Prepare(bool careerMode,bool resetWeather=true){EndGaragePreview();DestroySessionWorld();careerRace=careerMode;track=new Track(calendar.venues[venue].key,Load<VenueData>("Tracks/"+calendar.venues[venue].key),tuning.bahrainLine);if(resetWeather)rain=track.key!="bahrain";int laps=lapMode==0?12:lapMode==1?Math.Max(12,track.laps/2):track.laps;weekend=new Weekend(track,laps,rain,roster);
        if(careerRace){for(int i=0;i<2;i++){weekend.drivers[i].setupBonus=career.setupGain(i);weekend.drivers[i].performanceBonus=career.paceGain();}for(int i=0;i<roster.teamCount();i++)if(i!=career.team)weekend.aiDevelopment[i]=career.rivalGain(i);}
        weekendFlow=new WeekendFlow(weekend);weekendSeat=0;weekendTab=0;BeginCheckpoint();SaveCheckpoint();WeekendPage();}
    static string FormatLap(float t)=>float.IsInfinity(t)||t<=0?"—":((int)(t/60)).ToString()+":"+(t%60).ToString("00.000",CultureInfo.InvariantCulture);
    static string FormatClock(int t)=>(t/60).ToString("00")+":"+(t%60).ToString("00");
    string SessionPhase(WeekendFlow.Car c){
        if(c.blocked)return "BLOCKED";if(c.yielding)return "YIELD";
        switch(c.phase){case WeekendFlow.Phase.Eliminated:return "OUT";case WeekendFlow.Phase.Garage:return "GARAGE";case WeekendFlow.Phase.PitOut:return "PIT OUT";case WeekendFlow.Phase.PitIn:return "PIT IN";case WeekendFlow.Phase.OutLap:return "OUT LAP";case WeekendFlow.Phase.FlyingLap:return "TIMED";case WeekendFlow.Phase.InLap:return "IN LAP";default:return "FLAG";}
    }
    Text ButtonText(Button b)=>b.GetComponentInChildren<Text>();
    void DestroySessionWorld(){
        managedClock=null;managedMap=null;sessionPresentation=null;
        if(sessionWorld){sessionWorld.gameObject.SetActive(false);Destroy(sessionWorld.gameObject);}
        sessionWorld=null;if(cam)cam.enabled=false;
    }
    void OpenManagedSession(){
        if(sessionLoading)return;EndStudioShowcase();weekendFlow.OpenNext();managedFocus=roster.playerSlot(0);managedCameraFocus=-1;managedPage=0;
        if(sessionWorld&&sessionWorld.Ready){sessionWorld.SetDaylight(weekendFlow.Active.IsDaylight);ManagedSessionPage();return;}
        sessionLoading=true;cam.enabled=false;NewPage("LOADING "+WeekendFlow.Names[weekendFlow.Active.index],track.name);
        F1DarkCard(240,248,1120,340,true,F1CardDark);
        HqLine(244,252,1112,4,F1RibbonCyan);
        HqText(screen,WeekendFlow.Names[weekendFlow.Active.index].ToUpperInvariant()+"  ·  "+track.country.ToUpperInvariant()+" GRAND PRIX",280,292,1040,42,26,F1RibbonCyan,TextAnchor.MiddleCenter,true);
        var loading=HqText(screen,"Loading 3D circuit and cars…",280,368,1040,76,32,White,TextAnchor.MiddleCenter,true);
        HqText(screen,"The session clock starts only after the 3D world is ready.",280,468,1040,56,20,F1Sub,TextAnchor.MiddleCenter,false);
        StartCoroutine(LoadSessionWorld(loading));
    }
    IEnumerator LoadSessionWorld(Text loading){
        yield return null;
        RaceWorld pending=null;Exception failure=null;
        try{sessionPresentation=new SessionPresentation(weekend);pending=new GameObject("Timed session 3D broadcast").AddComponent<RaceWorld>();}catch(Exception e){failure=e;}
        if(failure==null){
            using(var gate=new RaceLoadGate(pending.SetupAsync(sessionPresentation.display,cam,msg=>{if(loading)loading.text=msg;}))){
                while(gate.Advance())yield return gate.Current;
                failure=gate.Error;
                if(failure==null&&(!gate.Ready||!pending.Ready||pending.SpawnedCars!=roster.carCount()))failure=new InvalidOperationException("Incomplete 3D session world");
            }
        }
        sessionLoading=false;
        if(failure!=null){
            Debug.LogException(failure);if(pending){pending.gameObject.SetActive(false);Destroy(pending.gameObject);}
            sessionPresentation=null;NewPage("SESSION LOAD FAILED",track.name);
            F1DarkCard(120,164,1360,560,false,F1CardDark);
            HqLine(124,168,1352,4,F1Red);
            HqText(screen,failure.Message,168,218,1264,200,24,White,TextAnchor.UpperLeft,false);
            HqButton("RETRY 3D SESSION",168,588,610,76,OpenManagedSession,true,true,20);
            HqButton("RETURN TO SETUP",822,588,610,76,WeekendPage,false,true,20);yield break;
        }
        StopMenuMusic();
        sessionWorld=pending;sessionWorld.SetSnapshotDuration(WeekendFlow.Session.Step);sessionWorld.SetDaylight(weekendFlow.Active.IsDaylight);ManagedSessionPage();ApplyCheckpointSessionCamera();
    }
    void UpdateManagedWorld(){
        if(!sessionWorld||!sessionWorld.Ready||sessionPresentation==null||weekendFlow.Active==null)return;
        var a=weekendFlow.Active;sessionPresentation.Sync(a);
        for(int i=0;i<sessionPresentation.visible.Length;i++)sessionWorld.SetCarVisible(i,sessionPresentation.visible[i]);
        managedCameraFocus=sessionPresentation.VisibleFocus(managedFocus,managedCameraFocus);sessionWorld.Focus(managedCameraFocus);
        sessionWorld.QueuePresentation(Mathf.Clamp01(managedAccum/WeekendFlow.Session.Step),managedSpeed);
    }
    void ManagedSessionPage(){
        var a=weekendFlow.Active;managedSpeed=1;managedAccum=managedRefresh=0;managedPage=0;
        NewPage(WeekendFlow.Names[a.index]+"  /  PITWALL",track.name,true);ResetCompactHud(sessionWorld);
        sessionTower=BuildTower(10,10,BroadcastHudLayout.TowerWidth,WeekendFlow.Names[a.index],row=>{var ids=a.Ranked();int rank=row;if(rank<ids.Length){managedFocus=ids[rank];if(ids[rank]==roster.playerSlot(0))hudFocusSeat=0;else if(ids[rank]==roster.playerSlot(1))hudFocusSeat=1;UpdateManagedWorld();RefreshDriverCardHighlights();}},null,out sessionTowerFooter,out sessionTowerTitle);
        managedClock=sessionTowerLapText;
        var map=HudEdgeRect("Floating Session Map",1f,1f,-14f,-382f,350,270);compactMapRoot=map.gameObject;
        managedMap=map.gameObject.AddComponent<SessionTrackGraphic>();managedMap.raycastTarget=false;managedMap.Bind(a);
        BuildRadio();CompactControls(sessionWorld,()=>managedSpeed,rate=>{managedSpeed=rate;RefreshManaged();},new[]{0,1,4,16,64},false);

        // Top-Center Authentic F1M24 Broadcast Session Banner (Exact Batch 4 image_13!)
        var bBar=HudEdgeRect("SessionStartBanner",.5f,1f,0f,-12f,660,46);
        optionalHudControls.Add(bBar.gameObject);
        ChildBox(bBar,660,46,0,0,276,46,new Color(.06f,.20f,.38f,.95f),false,false);
        ChildText(bBar,660,46,"🏁  "+WeekendFlow.Names[a.index]+" LIVE",12,0,252,46,19,White,TextAnchor.MiddleCenter,true);
        ChildBox(bBar,660,46,276,0,384,46,F1ActiveWhite,false,false);
        ChildText(bBar,660,46,"NORMAL "+WeekendFlow.Names[a.index]+" CONDITIONS APPLY.",288,0,360,46,17,F1ActiveInk,TextAnchor.MiddleCenter,true);

        // PRACTICE GOALS floating panel directly above Car 1 (Exact Batch 4 image_13!)
        float pgW=584f,pgH=184f;
        var pgRt=HudEdgeRect("PracticeGoalsPanel",0f,0f,10f,254f,pgW,pgH);
        optionalHudControls.Add(pgRt.gameObject);
        ChildBox(pgRt,pgW,pgH,0,0,pgW,pgH,HudBorder,true,false);
        var pgIn=ChildBox(pgRt,pgW,pgH,1.5f,1.5f,pgW-3,pgH-3,HudCardBg,true,false).rectTransform;
        float piw=pgW-3f,pih=pgH-3f;
        ChildBox(pgIn,piw,pih,0,0,piw,38,new Color(.14f,.16f,.23f,.98f),false,false);
        ChildText(pgIn,piw,pih,"PRACTICE GOALS",16,0,260,38,17,White,TextAnchor.MiddleLeft,true);
        int fam0=Mathf.RoundToInt(weekend.Familiarity(0)*100),conf0=Mathf.RoundToInt(weekend.drivers[0].confidence*100);
        int fam1=Mathf.RoundToInt(weekend.Familiarity(1)*100),conf1=Mathf.RoundToInt(weekend.drivers[1].confidence*100);
        ChildText(pgIn,piw,pih,"ACCLIM "+((fam0+fam1)/2)+"%  ·  SETUP "+((conf0+conf1)/2)+"%",260,0,piw-276,38,16,F1Teal,TextAnchor.MiddleRight,true);
        ChildBox(pgIn,piw,pih,14,48,piw-28,8,new Color(.20f,.23f,.32f,1f),true,false);
        ChildBox(pgIn,piw,pih,14,48,Mathf.Max(14f,(piw-28)*Mathf.Clamp01(((fam0+fam1+conf0+conf1)/400f))),8,F1Teal,true,false);

        managedDrivers=new Text[2];managedTyre=new Text[2];managedProgram=new Text[2];managedPace=new Text[2];
        managedRelease=new Button[2];managedBox=new Button[2];managedTyreBtn=new Button[2];managedProgramBtn=new Button[2];managedPaceBtn=new Button[2];managedSetupBtn=new Button[2];
        for(int i=0;i<2;i++){
            int iCaptured=i;int id=roster.playerSlot(i);var drv=roster.slotDriver(id);
            string lastName=drv.name.Contains(" ")?drv.name.Substring(drv.name.LastIndexOf(' ')+1).ToUpperInvariant():drv.name.ToUpperInvariant();
            Color tCol=TeamTint(roster.slotTeam(id/2).color);

            // Live driver telemetry line inside PRACTICE GOALS panel
            ChildBox(pgIn,piw,pih,14,66+i*54,4,44,tCol,false,false);
            managedDrivers[i]=ChildText(pgIn,piw,pih,"",26,64+i*54,piw-40,48,16,White,TextAnchor.MiddleLeft,true);

            // Bottom-Left (Car 1) & Bottom-Right (Car 2) 1:1 F1M24 SEND OUT / RECONFIGURE Card (Exact Batch 4 image_13!)
            float mw=584f,mh=236f;
            var p=HudEdgeRect("PracticeCard_"+i,i==0?0f:1f,0f,i==0?10f:-10f,10f,mw,mh);
            drvCardRect[i]=p;drvCardRoot[i]=p.gameObject;
            ChildBox(p,mw,mh,0,0,mw,mh,HudBorder,true,false);
            var inner=ChildBox(p,mw,mh,1.5f,1.5f,mw-3,mh-3,HudCardBg,true,true).rectTransform;
            float iw=mw-3f,ih=mh-3f;

            // Top Driver Header Strip (Pure White on focused driver, Dark Slate on other!)
            bool foc=i==hudFocusSeat;
            var hdr=ChildBox(inner,iw,ih,0,0,iw,46,foc?F1SelWhite:HudHeaderDark,false,true);
            drvHeaderBg[i]=hdr;
            hdr.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                hudFocusSeat=iCaptured;managedFocus=id;UpdateManagedWorld();RefreshDriverCardHighlights();
            });
            drvPosLbl[i]=ChildText(hdr.transform,iw,46,"P"+(i+1),10,0,46,46,21,foc?F1DarkInk:White,TextAnchor.MiddleCenter,true);
            ChildBox(hdr.transform,iw,46,58,10,5,26,tCol,false,false);
            drvNameLbl[i]=ChildText(hdr.transform,iw,46,lastName,72,0,260,46,22,foc?F1DarkInk:White,TextAnchor.MiddleLeft,true);
            var drsB=ChildBox(hdr.transform,iw,46,iw-134,8,72,30,new Color(.22f,.26f,.34f,.66f),true,false);
            ChildText(drsB.transform,72,30,"DRS",0,0,72,30,16,new Color(.70f,.75f,.84f,.92f),TextAnchor.MiddleCenter,true);
            ChildText(hdr.transform,iw,46,"CAR "+(i+1),iw-56,0,48,46,15,foc?F1DarkInk:F1Sub,TextAnchor.MiddleRight,true);

            // Middle Giant Split Action Buttons: Pure-White ▲ SEND OUT (left) + Dark 🔧 RECONFIGURE (right)
            float bw2=(iw-34f)/2f;
            var relRt=ChildRect(inner,iw,ih,12,56,bw2,112,"SendOutBtn");
            var relIm=relRt.gameObject.AddComponent<Image>();relIm.color=F1ActiveWhite;SkinRound(relIm);
            var relBtn=relRt.gameObject.AddComponent<Button>();relBtn.targetGraphic=relIm;
            relBtn.onClick.AddListener(()=>{if(a.Release(id)){hudFocusSeat=iCaptured;managedFocus=id;UpdateManagedWorld();RefreshDriverCardHighlights();CompactRadio(roster.slotDriver(id).name+" / leave the garage","PIT WALL",true);}RefreshManaged();});
            ChildText(relRt,bw2,112,"▲   SEND OUT",0,0,bw2,112,23,F1ActiveInk,TextAnchor.MiddleCenter,true);
            managedRelease[i]=relBtn;

            var recRt=ChildRect(inner,iw,ih,22+bw2,56,bw2,112,"ReconfigBtn");
            var recIm=recRt.gameObject.AddComponent<Image>();recIm.color=F1CardRow;SkinRound(recIm);
            var recBtn=recRt.gameObject.AddComponent<Button>();recBtn.targetGraphic=recIm;
            recBtn.onClick.AddListener(()=>{PauseCurrent();ShowEngineering(iCaptured,true);});
            ChildText(recRt,bw2,112,"🔧   RECONFIGURE",0,0,bw2,112,21,White,TextAnchor.MiddleCenter,true);
            managedSetupBtn[i]=recBtn;

            // Bottom Quick Controls Row: TYRE | RUN | PACE | BOX
            float bw4=(iw-42f)/4f;
            managedTyreBtn[i]=HudButtonChild(inner,iw,ih,"TYRE",12,176,bw4,48,()=>OpenSessionCommand(iCaptured,0),false,17);
            managedProgramBtn[i]=HudButtonChild(inner,iw,ih,"RUN",12+(bw4+6)*1,176,bw4,48,()=>OpenSessionCommand(iCaptured,1),false,17);
            managedPaceBtn[i]=HudButtonChild(inner,iw,ih,"PACE",12+(bw4+6)*2,176,bw4,48,()=>OpenSessionCommand(iCaptured,2),false,17);
            managedBox[i]=HudButtonChild(inner,iw,ih,"BOX",12+(bw4+6)*3,176,bw4,48,()=>{if(a.Box(id))CompactRadio(roster.slotDriver(id).name+" / box this lap","TEAM RADIO",true);RefreshManaged();},false,17);
            managedTyre[i]=ButtonText(managedTyreBtn[i]);managedProgram[i]=ButtonText(managedProgramBtn[i]);managedPace[i]=ButtonText(managedPaceBtn[i]);
        }
        var contRt=HudEdgeRect("NextSessionBtn",.5f,0f,0f,88f,400f,68f);
        managedContinue=HudButtonChild(contRt,400,68,"NEXT SESSION  ›",0,0,400,68,()=>{
            if(a.Finished)ShowSessionResults(a);
        },true,21);
        managementSeat=-1;
        cam.enabled=true;UpdateManagedWorld();RefreshManaged();ApplyCompactHud();
    }
    void OpenSessionCommand(int seat,int mode){
        var a=weekendFlow.Active;int id=roster.playerSlot(seat);var c=a.cars[id];
        string[] choices=mode==0?RaceSim.TYRES:mode==1?new[]{"1 LAP","3 LAPS","5 LAPS"}:new[]{"CONSERVE","BALANCED","PUSH"};
        int current=mode==0?c.tyre:mode==1?(c.program-1)/2:c.pace;
        float w=360f,h=choices.Length*56f+58f;
        var panel=HudPopupAnchored(new[]{"TYRE COMPOUND","RUN LENGTH","PACE"}[mode],seat==0?0f:1f,0f,seat==0?10f:-10f,254f,w,h);
        float pw=w-3f,ph=h-3f;
        ChildText(panel,pw,ph,new[]{"TYRE COMPOUND","RUN LENGTH","PACE"}[mode],12,10,pw-24,36,18,F1Cyan,TextAnchor.MiddleCenter,true);
        for(int k=0;k<choices.Length;k++){
            int choice=k;HudButtonChild(panel,pw,ph,choices[k],12,50+k*56,pw-24,48,()=>{
                if(mode==2){if(a.SetPace(id,choice))CompactRadio(roster.slotDriver(id).name+" / pace "+choices[choice],"TEAM RADIO",true);}
                else a.Configure(id,mode==0?choice:c.tyre,mode==1?choice*2+1:c.program,c.pace);
                CloseHudPopup();RefreshManaged();
            },current==k,19);
        }
    }
    void RefreshManaged(){
        var a=weekendFlow.Active;if(a==null)return;
        RefreshCompactControls(managedSpeed);
        RefreshTopRightConditions();
        if(radioRoot)radioRoot.SetActive(Time.unscaledTime<radioUntil);
        RefreshSessionTower(a);
        var ranked=a.Ranked();
        for(int i=0;i<2;i++){
            int id=roster.playerSlot(i);var c=a.cars[id];bool garage=c.phase==WeekendFlow.Phase.Garage&&a.Remaining>0;
            int rank=Array.IndexOf(ranked,id)+1;
            if(drvPosLbl[i])drvPosLbl[i].text=rank>0?"P"+rank:"—";
            managedDrivers[i].text=roster.slotDriver(id).name.ToUpperInvariant()+"  ·  "+SessionPhase(c)+"\nBEST "+FormatLap(c.best)+"  ·  "+c.laps+" LAPS  ·  WEAR "+c.wear.ToString("0")+"%";
            managedTyre[i].text=RaceSim.TYRES[c.tyre];managedProgram[i].text=a.IsQualifying?"1 LAP":c.program+" LAPS";managedPace[i].text=(new[]{"SAVE","NORMAL","PUSH"})[c.pace];
            managedRelease[i].interactable=garage&&c.SetupWork<=0;
            ButtonText(managedRelease[i]).text=c.SetupWork>0?"WORK "+Mathf.CeilToInt(c.SetupWork)+"s":"▲   SEND OUT";
            managedSetupBtn[i].interactable=garage&&!a.IsQualifying;managedBox[i].interactable=c.phase==WeekendFlow.Phase.PitOut||c.phase==WeekendFlow.Phase.OutLap||c.phase==WeekendFlow.Phase.FlyingLap;
            managedTyreBtn[i].interactable=garage;managedProgramBtn[i].interactable=garage&&!a.IsQualifying;managedPaceBtn[i].interactable=!a.Finished&&c.phase!=WeekendFlow.Phase.Eliminated;
        }
        managedContinue.interactable=a.Finished;managedContinue.gameObject.SetActive(a.Finished);
        ButtonText(managedContinue).text=a.index==5?"FINAL GRID  ›":"CONTINUE  ›";
        if(managedMap)managedMap.SetVerticesDirty();
    }
    void Qualifying(){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"FINAL STARTING GRID",0,0,W,H);
        F1LightBackdrop(false);
        F1LightHeader("FINAL STARTING GRID",track.name.ToUpperInvariant(),WeekendPage,false);
        F1ActionRibbon("Start Race",track.country.ToUpperInvariant()+" Grand Prix",StartRace,true,false);

        F1DarkCard(24,96,1552,690,false,F1CardDark);
        for(int i=0;i<weekend.grid.Length;i++){
            int id=weekend.grid[i];
            float x=42+(i/12)*768f,y=114+(i%12)*54f;
            var tc=TeamTint(roster.slotTeam(id/2).color);bool pl=roster.isPlayer(id);
            var row=Block(screen,x,y,748,46,pl?F1ActiveWhite:F1CardRow);SkinRound(row.GetComponent<Image>());row.GetComponent<Image>().raycastTarget=false;
            ChildBox(row.transform,748,46,0,6,6,34,tc,false,false);
            ChildText(row.transform,748,46,(i+1).ToString("00"),14,0,48,46,19,pl?F1ActiveInk:(i<3?F1Amber:F1Sub),TextAnchor.MiddleCenter,true);
            ChildText(row.transform,748,46,roster.slotDriver(id).name.ToUpperInvariant(),68,0,380,46,18,pl?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
            string qTxt=weekend.gridPenalties[id]>0?"-"+weekend.gridPenalties[id]+" GRID  "+FormatLap(weekend.qualifying[id]):FormatLap(weekend.qualifying[id]);
            ChildText(row.transform,748,46,qTxt,454,0,278,46,17,pl?F1ActiveInk:(weekend.gridPenalties[id]>0?F1Amber:F1Teal),TextAnchor.MiddleRight,true);
        }
        HqButton("←  BACK TO PREPARATION",24,804,340,68,WeekendPage,false,true,18);
        HqButton("↺  SIMULATE RACE",382,804,340,68,StartHeadlessRace,false,true,18);
        HqButton("START RACE  ›",1176,804,400,68,StartRace,true,true,20,"play");
    }
    void StartRace(){
        if(startingRace||race!=null||weekendFlow==null||!weekendFlow.RaceReady)return;
        if(!weekend.stockValid(0)||!weekend.stockValid(1)||!weekend.dryRule(0)||!weekend.dryRule(1)){
            status="Plan needs fresh sets and two dry compounds or wet tyres.";
            NewPage("STRATEGY INVALID",track.name);
            F1DarkCard(240,220,1120,360,true,F1CardDark);
            HqLine(244,224,1112,4,F1Red);
            HqText(screen,status,288,280,1024,110,26,White,TextAnchor.MiddleCenter,true);
            HqButton("RETURN TO PREPARATION",560,446,480,76,WeekendPage,true,true,20);
            return;
        }
        startingRace=true;EndStudioShowcase();cam.enabled=false;
        NewPage("STARTING RACE",track.name);
        F1DarkCard(240,228,1120,380,true,F1CardDark);
        HqLine(244,232,1112,4,F1Red);
        HqText(screen,"PREPARING STARTING GRID",280,274,1040,64,34,White,TextAnchor.MiddleCenter,true);
        var loading=HqText(screen,"Preparing race strategy…",280,368,1040,76,26,F1RibbonCyan,TextAnchor.MiddleCenter,true);
        HqText(screen,"Loading the circuit and all "+roster.carCount()+" cars. Your career save is unchanged.",280,478,1040,76,20,F1Sub,TextAnchor.MiddleCenter,false);
        StartCoroutine(StartRaceRoutine(loading));
    }
    RaceSim CreateRaceSimulation(){
        int simSeed=onlineRaceActive&&onlineRoundSeed>0?onlineRoundSeed:27+venue+(careerRace?career.year*31+career.round*11:0);
        var sim=new RaceSim(track,weekend.laps,weekend.drivers[0].compound[0],weekend.drivers[1].compound[0],rain,simSeed,roster);
        sim.dynamics.DirtyAir=(DirtyAirLevel)Mathf.Clamp(PlayerPrefs.GetInt("dirtyAirPreset",1),0,2);sim.dynamics.Mechanical=(MechanicalLevel)Mathf.Clamp(PlayerPrefs.GetInt("mechanicalPreset",1),0,3);
        weekend.apply(sim);
        if(careerRace)foreach(var car in sim.cars){int source=roster.sourceTeamIndex(car.id/2);if(sim.isPlayer(car.id)){car.quality+=career.paceGain();car.coolingBonus=career.parts[3]*1.8f;car.pitCrewFactor=1-career.facilities[2]*.035f;}else car.development=career.rivalGain(source);}
        return sim;
    }
    IEnumerator StartRaceRoutine(Text loading){
        // Allow the loading page to reach the screen before doing any heavy work.
        yield return null;
        RaceSim pendingRace=null;RaceWorld pendingWorld=null;Exception failure=null;
        try{
            pendingRace=CreateRaceSimulation();
            if(sessionWorld&&sessionWorld.Ready){
                pendingWorld=sessionWorld;sessionWorld=null;sessionPresentation=null;pendingWorld.BindSimulation(pendingRace);
            }else pendingWorld=new GameObject("Race broadcast").AddComponent<RaceWorld>();
        }catch(Exception e){failure=e;}
        if(failure!=null){RaceStartFailed(pendingWorld,failure,"Preparing race simulation");yield break;}
        Debug.Log("Gridforge race launch: "+track.key+" / "+roster.carCount()+" cars");
        if(!pendingWorld.Ready)using(var gate=new RaceLoadGate(pendingWorld.SetupAsync(pendingRace,cam,message=>{if(loading)loading.text=message;}))){
            while(gate.Advance())yield return gate.Current;
            failure=gate.Error;
            if(failure==null&&(!gate.Ready||!pendingWorld.Ready||pendingWorld.SpawnedCars!=pendingRace.cars.Length))
                failure=new InvalidOperationException("Race scene did not finish initialization");
        }
        if(failure!=null){RaceStartFailed(pendingWorld,failure,loading?loading.text:"Loading race scene");yield break;}
        try{
            // Commit the pending race only after assets, grid and camera are ready.
            StopMenuMusic();
            race=pendingRace;world=pendingWorld;accum=0;hudTime=0;speed=1;recorded=false;page=0;
            formation=new FormationLap(race);lightTime=-1;RaceOpeningPage();cam.enabled=true;startingRace=false;
            Debug.Log("Gridforge race ready: "+track.key+" / "+world.SpawnedCars+" cars");
        }catch(Exception e){RaceStartFailed(pendingWorld,e,"Creating race HUD");}
    }
    void RaceStartFailed(RaceWorld pendingWorld,Exception e,string phase){
        Debug.LogException(e);race=null;formation=null;lightTime=-1;introTime=-1;world=null;startingRace=false;speed=0;cam.enabled=false;
        if(pendingWorld){pendingWorld.gameObject.SetActive(false);Destroy(pendingWorld.gameObject);}
        status=phase+": "+e.GetType().Name+" — "+e.Message;
        NewPage("RACE START FAILED",track.name);
        F1DarkCard(120,152,1360,596,false,F1CardDark);
        HqLine(124,156,1352,4,F1Red);
        HqText(screen,"Could not initialize the race.",168,196,1264,54,30,White,TextAnchor.MiddleLeft,true);
        HqText(screen,status,168,268,1264,190,22,F1Amber,TextAnchor.UpperLeft,false);
        HqText(screen,"No career result or save was written. You can retry without losing the weekend.",168,484,1264,56,20,F1Sub,TextAnchor.MiddleLeft,false);
        HqButton("RETURN TO PREPARATION",168,620,610,76,WeekendPage,false,true,20);
        HqButton("RETRY START RACE",822,620,610,76,StartRace,true,true,20);
    }
    void RaceOpeningPage(){
        introTime=0;NewPage("RACE DAY",track.name,true);
        Block(screen,28,650,750,158,new Color(.025f,.042f,.065f,.9f));Label(screen,track.name.ToUpperInvariant(),48,660,710,58,32,White);
        Label(screen,track.country.ToUpperInvariant()+"  •  "+(track.length/1000).ToString("0.000")+" KM  •  "+weekend.laps+" LAPS",48,720,710,58,20,Muted);
        Btn(screen,"SKIP INTRO  ›",1240,772,330,80,FinishOpening,true);HudButton(screen,"Ⅱ",1536,12,50,48,PauseCurrent,false,22);world.Opening(0);
    }
    void FinishOpening(){introTime=-1;FormationPage();world.UpdateWorld(1);}
    void FormationPage(){
        hudTime=0;
        NewPage("FORMATION LAP",track.name,true);ResetCompactHud(world);
        var fRt=HudEdgeRect("FormationStatus",.5f,1f,0f,-14f,680,44);
        formationText=ChildText(fRt,680,44,"",0,0,680,44,20,White,TextAnchor.MiddleCenter,true);BuildRaceTower();BuildLiveRaceMap();
        var skipRt=HudEdgeRect("SkipFormation",1f,0f,-14f,14f,320,62);
        HudButtonChild(skipRt,320,62,"SKIP FORMATION  ›",0,0,320,62,SkipFormation,true,19);
        CompactControls(world,()=>speed,r=>speed=r,new[]{0,1,4,16},false);RefreshFormation();
    }
    void SkipFormation(){
        if(formation==null||formation.Complete||lightTime>=0)return;
        formation.Skip();accum=0;world.CancelQueuedPresentation();world.UpdateWorld(1);StartingLightsPage();
    }
    void RefreshFormation(){
        if(formationText&&formation!=null)formationText.text=formation.Stage+"  •  "+(formation.Progress/track.length*100).ToString("0")+"%  /  "+FormatClock((int)formation.Elapsed)+(formation.Progress>track.length-190?"  /  GRID "+formation.CarsSettled+"/"+race.cars.Length:"");
        RefreshCompactControls(speed);RefreshRaceTower();RefreshLiveRaceMap();
    }
    void StartingLightsPage(){
        NewPage("STARTING GRID",track.name,true);ResetCompactHud(world);
        lightTime=0;lightRelease=5.30f+(float)new System.Random().NextDouble()*1.50f;speed=1;
        BuildRaceTower();world.SelectCamera(0);
        var p=HudEdgeRect("StartLights",.5f,1f,0f,-48f,380,82);lightOverlay=p.gameObject;
        ChildBox(p,380,82,0,0,380,82,new Color(.025f,.030f,.039f,.86f),true,false);
        startLight=new Image[5];
        for(int i=0;i<5;i++){
            var rt=ChildRect(p,380,82,22+i*70,13,56,56,"Start lamp "+i);
            var im=rt.gameObject.AddComponent<Image>();im.sprite=StartLampSprite();im.color=new Color(.21f,.075f,.088f,1);im.raycastTarget=false;startLight[i]=im;
        }
        var ltRt=HudEdgeRect("LightsLabel",.5f,1f,0f,-136f,380,28);
        lightsText=ChildText(ltRt,380,28,"",0,0,380,28,16,White,TextAnchor.MiddleCenter,true);
        world.SetLaunchAudio(true);
        var pRt=HudEdgeRect("LightsPause",1f,1f,-12f,-12f,56,56);
        HudButtonChild(pRt,56,56,"Ⅱ",0,0,56,56,PauseCurrent,false,22);
    }
    Sprite lampSprite;Texture2D lampTexture;
    Sprite StartLampSprite(){
        if(lampSprite)return lampSprite;
        const int n=64;lampTexture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Red start light lens",filterMode=FilterMode.Bilinear};
        var px=new Color[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));float a=1-Mathf.Clamp01(d-29.5f);float bright=Mathf.Lerp(1,.55f,Mathf.Clamp01((d-12)/19));px[x+y*n]=new Color(bright,bright,bright,a);}
        lampTexture.SetPixels(px);lampTexture.Apply(false,true);lampSprite=Sprite.Create(lampTexture,new UnityEngine.Rect(0,0,n,n),new Vector2(.5f,.5f));return lampSprite;
    }
    void UpdateLights(float dt){
        lightTime+=dt;int on=BroadcastHudLayout.RedLights(lightTime,lightRelease);bool go=BroadcastHudLayout.LightsOut(lightTime,lightRelease);
        for(int i=0;i<5;i++)startLight[i].color=!go&&i<on?new Color(1,.025f,.028f,1):new Color(.21f,.075f,.088f,1);
        lightsText.text="";
        if(go){world.SetLaunchAudio(false);lightTime=-1;formation=null;race.presentationTime=0;accum=0;hudTime=0;speed=1;race.radio="Lights out — race underway";RacePage();}
    }
    void RacePage(){
        NewPage("RACE CONTROL",track.name,true);ResetCompactHud(world);
        BuildRaceTower();
        BuildLiveRaceMap();
        for(int i=0;i<2;i++)BuildF1DriverCard(i,true);
        BuildRadio();BuildFastest();BuildCommentary();
        CompactControls(world,()=>speed,r=>speed=r,new[]{0,1,2,4,8,16},true);
        RefreshRace();ApplyCompactHud();
    }
    static readonly Color[] PaceActiveColors={
        new Color(.16f,.52f,.88f,1f),new Color(.12f,.72f,.68f,1f),new Color(.94f,.76f,.18f,1f),new Color(.96f,.54f,.12f,1f),new Color(.92f,.14f,.14f,1f)
    };
    void ConfirmQuit(){PauseCurrent();}
    void RefreshRace(){
        if(race==null)return;
        TickRaceMessages();
        RefreshRaceTower();
        RefreshCompactControls(speed);
        RefreshTopRightConditions();
        RefreshLiveRaceMap();
        RefreshDriverCardHighlights();
        for(int i=0;i<2;i++)RefreshF1DriverCardLive(i,race.cars[roster.playerSlot(i)]);
    }
    int orbitDragId=-1;bool orbitPinching; // orbitMouse is shared with Pitwall.CameraInput.cs.
    void StableCameraGesture(RaceWorld target){
        if(!target)return;
        if(target.CameraMode!=5){orbitDragId=-1;orbitPinching=orbitMouse=false;CameraGesture(target);return;}
        bool OverUi(int id)=>EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject(id);
        float sensitivity=170f/Mathf.Max(360,Screen.height);
        if(Input.touchCount>=2){
            var a=Input.GetTouch(0);var b=Input.GetTouch(1);
            if(OverUi(a.fingerId)||OverUi(b.fingerId)){orbitPinching=false;orbitDragId=-1;return;}
            if(orbitPinching){
                float current=Vector2.Distance(a.position,b.position);
                float previous=Vector2.Distance(a.position-a.deltaPosition,b.position-b.deltaPosition);
                if(current>12&&previous>12)target.AdjustOrbit(0,0,Mathf.Clamp(Mathf.Log(previous/current),-.14f,.14f));
            }
            orbitPinching=true;orbitDragId=-1;return;
        }
        if(Input.touchCount==1){
            var t=Input.GetTouch(0);
            if(orbitPinching){orbitPinching=false;orbitDragId=-1;return;}
            if(t.phase==TouchPhase.Began)orbitDragId=OverUi(t.fingerId)?-1:t.fingerId;
            if(t.fingerId==orbitDragId&&t.phase==TouchPhase.Moved)
                target.AdjustOrbit(Mathf.Clamp(-t.deltaPosition.x*sensitivity,-20,20),Mathf.Clamp(t.deltaPosition.y*sensitivity,-15,15),0);
            if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)orbitDragId=-1;
            return;
        }
        orbitDragId=-1;orbitPinching=false;
        if(Input.GetMouseButtonDown(0))orbitMouse=EventSystem.current==null||!EventSystem.current.IsPointerOverGameObject();
        if(Input.GetMouseButtonUp(0))orbitMouse=false;
        if(orbitMouse&&Input.GetMouseButton(0))target.AdjustOrbit(-Input.GetAxis("Mouse X")*4,Input.GetAxis("Mouse Y")*4,0);
        if(Input.mouseScrollDelta.y!=0&&(EventSystem.current==null||!EventSystem.current.IsPointerOverGameObject()))target.AdjustOrbit(0,0,-Input.mouseScrollDelta.y*.10f);
    }
    void Update(){if(safe==null)return;TickCheckpoint();if(previousWidth!=Screen.width||previousHeight!=Screen.height||lastSafeArea!=Screen.safeArea)Fit();float dt=Time.unscaledDeltaTime;if(race==null&&managedClock==null){TickUpdateChannel(dt);TickOnlineLobby(dt);}frameMs[frameCursor]=dt*1000;frameCursor=(frameCursor+1)%frameMs.Length;frameCount=Math.Min(frameCount+1,frameMs.Length);
        if(Input.GetKeyDown(KeyCode.Escape)&&!simulating){
            if(pauseOverlay&&livePause){ResumeCurrent();return;}
            if(pauseOverlay){ClearPauseOverlay();WeekendPage();return;}
            if((race!=null&&!recorded&&world&&world.Ready)||(managedClock!=null&&weekendFlow!=null&&weekendFlow.Active!=null)){PauseCurrent();return;}
        }
        if(applicationSuspended||pauseOverlay||simulating)return;
        if(weekendFlow!=null&&weekendFlow.Active!=null&&managedClock!=null){
            var active=weekendFlow.Active;managedAccum=Math.Min(4,managedAccum+Math.Min(dt,.25f)*managedSpeed);
            float sessionBegin=Time.realtimeSinceStartup;
            int sessionSteps=0;while(managedAccum>=WeekendFlow.Session.Step&&!active.Finished&&sessionSteps<128&&(sessionSteps==0||Time.realtimeSinceStartup-sessionBegin<.007f)){active.AdvanceTick();managedAccum-=WeekendFlow.Session.Step;sessionSteps++;}
            StableCameraGesture(sessionWorld);UpdateManagedWorld();managedRefresh+=dt;if(managedRefresh>=.25f){managedRefresh=0;RefreshManaged();}
        }
        if(startingRace||race==null||!world||!world.Ready||recorded)return;
        if(introTime>=0){introTime+=dt;world.Opening(Mathf.Clamp01(introTime/9f));if(introTime>=9)FinishOpening();return;}
        StableCameraGesture(world);
        if(formation!=null){
            if(lightTime>=0){world.UpdateWorld(1);UpdateLights(dt);return;}
            accum=Math.Min(4,accum+Math.Min(dt,.25f)*speed);int formationTicks=0;float formationBegin=Time.realtimeSinceStartup;
            while(accum>=.05f&&!formation.Complete&&formationTicks<128&&(formationTicks==0||Time.realtimeSinceStartup-formationBegin<.007f)){formation.Advance(.05f);accum-=.05f;formationTicks++;}
            race.presentationTime=formation.Elapsed;world.QueuePresentation(Mathf.Clamp01(accum/.05f),speed);
            hudTime+=dt;if(hudTime>=.1f){hudTime=0;RefreshFormation();}
            if(formation.Complete){world.CancelQueuedPresentation();world.UpdateWorld(1);StartingLightsPage();}return;
        }
        float begin=Time.realtimeSinceStartup;accum=Math.Min(4,accum+Math.Min(dt,.25f)*speed);int ticks=0;while(accum>=.05f&&!race.complete&&ticks<128&&(ticks==0||Time.realtimeSinceStartup-begin<.007f)){weekend.update(race);race.tick(.05f);accum-=.05f;ticks++;}simMs=(Time.realtimeSinceStartup-begin)*1000;world.QueuePresentation(Mathf.Clamp01(accum/.05f),speed);hudTime+=dt;if(hudTime>=.25f){hudTime=0;RefreshRace();}
        if(race.complete&&!recorded)FinishAndRecordRace();}
    void FinishAndRecordRace(){
        if(race==null||recorded)return;recorded=true;checkpointEnabled=false;speed=0;
        if(world)world.FreezePresentation();cam.enabled=false;
        if(onlineRaceActive)SubmitOnlineRaceFromFinish();
        if(careerRace&&!saveLocked){int[] order=race.order.Select(id=>roster.sourceDriverIndex(id)).ToArray();bool[] classified=new bool[roster.carCount()];foreach(var c in race.cars)classified[roster.sourceDriverIndex(c.id)]=c.finish>0&&!c.retired;if(career.record(career.round,order,classified))Save();}
        if(!onlineRaceActive&&(!careerRace||!saveLocked))try{CheckpointFile.Complete(team);}catch(Exception e){Debug.LogWarning(e.Message);}
        Results();
    }
    void Results(){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"FINAL CLASSIFICATION",0,0,W,H);
        F1LightBackdrop(false);
        F1LightHeader("FINAL CLASSIFICATION",track.country.ToUpperInvariant()+" GP",null,false);
        F1ActionRibbon(onlineRaceActive?"Online League":careerRace?"Continue":"Race Replay",onlineRaceActive?"Return to Online Paddock":careerRace?"Return to Team HQ":"Choose Another Circuit",()=>{
            EndWorld();
            if(onlineRaceActive)OpenOnlineLeague();else if(careerRace)HQ();else Venues();
        },false,false);

        F1DarkCard(24,96,1552,690,false,F1CardDark);
        for(int i=0;i<race.order.Length;i++){
            var c=race.cars[race.order[i]];
            float x=42+(i/12)*768f,y=114+(i%12)*54f;
            var tc=TeamTint(roster.slotTeam(c.id/2).color);bool pl=race.isPlayer(c.id);
            var row=Block(screen,x,y,748,46,pl?F1ActiveWhite:F1CardRow);SkinRound(row.GetComponent<Image>());row.GetComponent<Image>().raycastTarget=false;
            ChildBox(row.transform,748,46,0,6,6,34,tc,false,false);
            ChildText(row.transform,748,46,(i+1).ToString("00"),14,0,48,46,19,pl?F1ActiveInk:(i<3?F1Amber:F1Sub),TextAnchor.MiddleCenter,true);
            ChildText(row.transform,748,46,race.driverName(c.id).ToUpperInvariant(),68,0,380,46,18,pl?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
            ChildText(row.transform,748,46,c.retired?"DNF":c.stops+" STOPS  ·  "+FormatLap(c.best),454,0,278,46,17,pl?F1ActiveInk:(c.retired?F1Red:F1Teal),TextAnchor.MiddleRight,true);
        }
        if(onlineRaceActive){
            F1DarkCard(24,802,916,70,false,F1CardDark);
            HqText(screen,string.IsNullOrEmpty(onlineVerifyBanner)?"Submitting 24-car classification to Cloud Run Anti-Cheat...":onlineVerifyBanner,44,802,876,70,18,F1Teal,TextAnchor.MiddleLeft,true);
            HqButton("RETURN TO ONLINE LEAGUE  ›",960,802,616,70,()=>{EndWorld();OpenOnlineLeague();},true,true,19);
        }else if(careerRace){
            HqButton("RETURN TO HQ  ›",960,802,616,70,()=>{EndWorld();HQ();},true,true,19);
        }else{
            HqButton("BACK TO RACE REPLAY  ›",960,802,616,70,()=>{EndWorld();Venues();},true,true,19);
        }
    }
    void EndWorld(){checkpointEnabled=false;DestroySessionWorld();race=null;formation=null;lightTime=-1;introTime=-1;if(world){world.FreezePresentation();world.gameObject.SetActive(false);Destroy(world.gameObject);}world=null;cam.enabled=false;}
    void Standings(){RenderHqStandings();}
    void Development(){RenderHqDevelopment();}
    void Personnel(){RenderHqPersonnel();}
    void Finance(){RenderHqFinance();}
    void Quality(int q){
        quality=Mathf.Clamp(q,0,2);
        QualitySettings.antiAliasing=quality==2?4:quality==1?2:0;
        QualitySettings.lodBias=quality==2?2.6f:quality==1?1.5f:.75f;
        QualitySettings.anisotropicFiltering=quality==0?AnisotropicFiltering.Disable:quality==1?AnisotropicFiltering.Enable:AnisotropicFiltering.ForceEnable;
        QualitySettings.pixelLightCount=quality==2?3:quality==1?1:0;
        QualitySettings.maximumLODLevel=0;
        QualitySettings.globalTextureMipmapLimit=quality==0?1:0;
        QualitySettings.softParticles=quality==2;
        QualitySettings.realtimeReflectionProbes=quality==2;
        QualitySettings.shadowDistance=quality==0?0f:quality==1?65f:140f;
        QualitySettings.shadows=quality==0?ShadowQuality.Disable:quality==1?ShadowQuality.HardOnly:ShadowQuality.All;
        QualitySettings.shadowResolution=quality==2?ShadowResolution.High:quality==1?ShadowResolution.Low:ShadowResolution.Low;
        QualitySettings.shadowProjection=ShadowProjection.StableFit;
        QualitySettings.shadowCascades=quality==2?2:0;
        float resScale=quality==0?.70f:quality==1?.85f:1f;
        try{ScalableBufferManager.ResizeBuffers(resScale,resScale);}catch(Exception){}
        Application.targetFrameRate=PlayerPrefs.GetInt("fps",quality==0?30:60)==30?30:60;
        PlayerPrefs.SetInt("quality",quality);
        if(studioShowcase)studioShowcase.ApplyQuality(quality);
    }
    void Settings(){RenderF1Settings();}
}
}
