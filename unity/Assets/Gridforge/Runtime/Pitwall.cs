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
    Career career;Track track;Weekend weekend;RaceWorld sessionWorld;SessionPresentation sessionPresentation;bool sessionLoading;int managedPage,managedFocus,managedCameraFocus=-1;Text managedCamera;WeekendFlow weekendFlow;RaceSim race;FormationLap formation;RaceWorld world;Camera cam;RectTransform fullRoot,safe,screen;GameObject fullBackdrop;UnityEngine.Rect lastSafeArea;Font font;float introTime=-1f;
    int venue,team=3,lapMode=0,speed=1,page,quality=1;bool rain=true,careerRace,saveLocked,recorded,profilerVisible=false,startingRace;float accum,hudTime,lastFrame;string status="";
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
        fullRoot=Rect(canvasObj.transform,"Full display",0,0,W,H);fullBackdrop=Block(fullRoot,0,0,W,H,Ink).gameObject;fullBackdrop.GetComponent<Image>().raycastTarget=false;safe=Rect(fullRoot,"Touch safe area",0,0,W,H);Fit();profilerVisible=PlayerPrefs.GetInt("showProfiler",0)==1;ChooseTeam(Mathf.Clamp(PlayerPrefs.GetInt("team",3),0,custom==null?10:11));Quality(Mathf.Clamp(PlayerPrefs.GetInt("quality",1),0,2));MainMenu();StartUpdateChannel();
    }catch(Exception e){Debug.LogException(e);status=e.Message;if(safe!=null){NewPage("IMPORT ERROR","Check asset preparation");Label(screen,status,60,140,1480,120,28,White);}}}
    T Load<T>(string n){var asset=Resources.Load<TextAsset>("Gridforge/"+n);if(!asset)throw new InvalidOperationException("Missing packaged data "+n);return JsonUtility.FromJson<T>(asset.text);}
    void Fit(){if(safe==null)return;var a=Screen.safeArea;var b=SafeLayout.Bounds(Screen.width,Screen.height,a.x,a.y,a.width,a.height);
        safe.anchorMin=new Vector2(b[0],b[1]);safe.anchorMax=new Vector2(b[2],b[3]);safe.offsetMin=safe.offsetMax=Vector2.zero;
        previousWidth=Screen.width;previousHeight=Screen.height;lastSafeArea=a;var scaler=fullRoot.GetComponentInParent<CanvasScaler>();if(scaler)scaler.scaleFactor=Mathf.Max(.1f,(b[3]-b[1])*Screen.height/H);
        foreach(var glass in safe.GetComponentsInChildren<MenuGlassGraphic>(true))glass.SetVerticesDirty();
    }
    RectTransform Rect(Transform parent,string name,float x,float y,float w,float h){var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rt.SetParent(parent,false);rt.anchorMin=new Vector2(x/W,1-(y+h)/H);rt.anchorMax=new Vector2((x+w)/W,1-y/H);rt.offsetMin=rt.offsetMax=Vector2.zero;return rt;}
    // All layout coordinates are normalized against the safe-area canvas, including nested controls via a virtual 1600x900 child space.
    RectTransform Block(Transform p,float x,float y,float w,float h,Color c){var rt=Rect(p,"Panel",x,y,w,h);var im=rt.gameObject.AddComponent<Image>();im.color=c;if(c==Panel||c==Panel2)Skin(im);return rt;}
    Text Label(Transform p,string value,float x,float y,float w,float h,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft){var rt=Rect(p,"Text",x,y,w,h);var t=rt.gameObject.AddComponent<Text>();t.font=themedPage&&menuFont?menuFont:font;t.text=value;t.fontSize=size;t.color=c;t.alignment=align;t.verticalOverflow=VerticalWrapMode.Truncate;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.raycastTarget=false;return t;}
    Button Btn(Transform p,string value,float x,float y,float w,float h,Action action,bool active=false){var rt=Block(p,x,y,w,h,active?Accent:Panel2);var im=rt.GetComponent<Image>();SkinChamfer(im);var btn=rt.gameObject.AddComponent<Button>();var colors=btn.colors;colors.highlightedColor=active?new Color(1.12f,.24f,.18f):new Color(1.22f,1.26f,1.35f);colors.pressedColor=active?new Color(.70f,.02f,0):new Color(.74f,.78f,.86f);btn.colors=colors;btn.targetGraphic=im;var lbl=Label(rt,value,40,0,1520,900,22,White,TextAnchor.MiddleCenter);if(active&&timingItalic)lbl.font=timingItalic;else if(menuBold)lbl.font=menuBold;btn.onClick.AddListener(()=>action());return btn;}
    void NewPage(string name,string sub,bool racePage=false){
        ClearPauseOverlay();CloseMainMenu();if(name!="WEEKEND PREPARATION")EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(!racePage);if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=name!="CREDITS";EnsureTheme();if(!timingItalic)timingItalic=Resources.Load<Font>("Gridforge/Barlow-BoldItalic");
        screen=Rect(safe,name,0,0,W,H);
        if(!racePage){Block(screen,0,0,W,H,Ink);if(themedPage)ThemedBackdrop();}
        if(racePage)return;
        Block(screen,0,0,W,78,F1TopBar).GetComponent<Image>().raycastTarget=false;
        Block(screen,0,78,W,2,F1Border).GetComponent<Image>().raycastTarget=false;
        if(themedPage){Block(screen,0,0,7,78,F1Red).GetComponent<Image>().raycastTarget=false;Block(screen,7,0,340,3,F1Red).GetComponent<Image>().raycastTarget=false;}
        var h=Label(screen,name,26,6,860,66,27,White);if(timingItalic&&themedPage)h.font=timingItalic;else if(menuBold&&themedPage)h.font=menuBold;
        Label(screen,sub,890,6,686,66,18,F1Teal,TextAnchor.MiddleRight);
    }
    void ChooseTeam(int id){team=id;roster=id==11?standard.withCustom(custom):standard.standard(id);PlayerPrefs.SetInt("team",id);PlayerPrefs.Save();saveLocked=false;try{career=SaveFile.Load(roster,calendar.venues.Length);status=SaveFile.RecoveredBackup?"CAREER RECOVERED FROM BACKUP — latest save was unreadable":"";}catch(Exception e){career=new Career(roster,calendar.venues.Length);saveLocked=true;status="SAVE LOCKED — original retained: "+e.Message;}venue=Mathf.Min(career.round,calendar.venues.Length-1);}
    void Save(){if(saveLocked)return;try{SaveFile.Save(career);}catch(Exception e){saveLocked=true;status="Could not write save; original retained: "+e.Message;}}
    void HQ(){onlineScreenOpen=false;RestoreOfflineRosterIfNeeded();RenderHqHome();}
    void Teams(){NewPage("DRIVER & TEAM SELECT","2026 OPENING ROSTER");for(int i=0;i<11;i++){int id=i;var t=rosterData.teams[i];float x=24+(i%3)*520,y=102+(i/3)*156;var b=Btn(screen,t.name.ToUpperInvariant()+"\n"+t.drivers[0].name+"  /  "+t.drivers[1].name,x,y,496,138,()=>{ChooseTeam(id);HQ();},team==i);Block(screen,x+2,y+2,8,134,TeamTint(t.color)).GetComponent<Image>().raycastTarget=false;}
        Btn(screen,custom==null?"＋ CREATE TEAM 12":"CUSTOM  /  "+custom.name.ToUpperInvariant(),1064,570,496,138,()=>{if(custom==null)Creator();else{ChooseTeam(11);HQ();}},team==11);Btn(screen,"BACK",24,804,300,72,HQ);}
    InputField Entry(string prompt,string initial,float y,float x,float w){Label(screen,prompt,x,y,w,30,18,F1Sub);var rect=Block(screen,x,y+32,w,58,Panel2);Skin(rect.GetComponent<Image>());var input=rect.gameObject.AddComponent<InputField>();input.textComponent=Label(rect,initial,35,0,1530,900,23,White);input.text=initial;return input;}
    void Creator(){NewPage("CREATE YOUR TEAM","24-CAR CAREER");HqCard(36,96,1528,620,"CONSTRUCTOR IDENTITY & DRIVER LINEUP",F1Red,"12TH TEAM");var n=Entry("Team name","Apex GP",154,64,700);var code=Entry("Team code","APX",256,64,700);var color=Entry("Paint hex","30B49A",358,64,700);var d1=Entry("Driver 1","A. Morgan",154,830,480);var num1=Entry("Number","2",154,1336,200);var d2=Entry("Driver 2","R. Silva",256,830,480);var num2=Entry("Number","4",256,1336,200);var error=Label(screen,"",64,495,1470,85,22,new Color(1,.55f,.4f));
        Btn(screen,"CREATE CAREER  ›",830,610,706,82,()=>{try{var t=SeasonRoster.createCustom(tuning,n.text,code.text,color.text,d1.text,int.Parse(num1.text),d2.text,int.Parse(num2.text));standard.withCustom(t);SaveFile.SaveCustom(t);custom=t;ChooseTeam(11);Save();HQ();}catch(Exception e){error.text=e.Message;}},true);Btn(screen,"BACK",64,610,700,82,creatorReturn??(Action)Teams);}
    void Venues(){NewPage("CIRCUIT SELECT",calendar.venues.Length+" CIRCUITS");for(int i=0;i<calendar.venues.Length;i++){int j=i;float x=24+i%5*312,y=100+i/5*134;var ev=calendar.venues[i];Btn(screen,ActiveCalendar.SelectionLabel(ev),x,y,296,118,()=>{venue=j;Prepare(false);});}Btn(screen,"BACK",24,804,290,70,venueReturn??(Action)HQ);}
    void Prepare(bool careerMode,bool resetWeather=true){EndGaragePreview();DestroySessionWorld();careerRace=careerMode;track=new Track(calendar.venues[venue].key,Load<VenueData>("Tracks/"+calendar.venues[venue].key),tuning.bahrainLine);if(resetWeather)rain=track.key!="bahrain";int laps=lapMode==0?12:lapMode==1?Math.Max(12,track.laps/2):track.laps;weekend=new Weekend(track,laps,rain,roster);
        if(careerRace){for(int i=0;i<2;i++){weekend.drivers[i].setupBonus=career.setupGain(i);weekend.drivers[i].performanceBonus=career.paceGain();}for(int i=0;i<roster.teamCount();i++)if(i!=career.team)weekend.aiDevelopment[i]=career.rivalGain(i);}
        weekendFlow=new WeekendFlow(weekend);BeginCheckpoint();SaveCheckpoint();WeekendPage();}
    void WeekendPage(){NewPage("WEEKEND PREPARATION",track.name.ToUpperInvariant()+"  ·  "+weekend.laps+" LAPS");
        var tCol=TeamTint(roster.sourceTeam(team).color);
        HqText(screen,"CAR SETUP & RACE STRATEGY",24,88,780,54,23,F1Teal,TextAnchor.MiddleLeft,true,true);
        bool notStarted=weekendFlow.Completed==0;bool setupOpen=weekendFlow.Completed<3;
        Btn(screen,"LENGTH: "+(lapMode==0?"12 LAPS":lapMode==1?"HALF GP":"FULL GP"),836,90,390,54,()=>{lapMode=(lapMode+1)%3;Prepare(careerRace,false);}).interactable=notStarted;
        Btn(screen,rain?"DYNAMIC WEATHER":"DRY RACE",1240,90,336,54,()=>{rain=!rain;Prepare(careerRace,false);}).interactable=notStarted;
        for(int d=0;d<2;d++){int seat=d;float x=24+d*786;var dr=weekend.drivers[d];
            var card=Block(screen,x,162,766,560,F1Card);Skin(card.GetComponent<Image>());card.GetComponent<Image>().raycastTarget=false;
            Block(screen,x+2,162,762,4,tCol).GetComponent<Image>().raycastTarget=false;
            HqText(screen,roster.slotDriver(roster.playerSlot(d)).name.ToUpperInvariant()+"  ·  "+Mathf.RoundToInt(dr.confidence*100)+"% SETUP",x+20,170,726,40,24,White,TextAnchor.MiddleLeft,true,true);
            HqBar(x+20,214,726,9,dr.confidence,dr.confidence>=.80f?F1Teal:dr.confidence>=.55f?F1Green:F1Amber);
            for(int k=0;k<5;k++){int part=k;float y=234+k*51;HqText(screen,Weekend.SETUP[k]+"  "+weekend.SetupValue(d,k),x+18,y,252,46,19,Muted,TextAnchor.MiddleLeft,true);Btn(screen,"−",x+274,y,60,45,()=>{weekend.tune(seat,part,-1);WeekendPage();}).interactable=setupOpen;Btn(screen,"+",x+340,y,60,45,()=>{weekend.tune(seat,part,1);WeekendPage();}).interactable=setupOpen;}
            Btn(screen,"ENGINEERING ("+dr.feedbackLaps+" LAPS)",x+412,502,334,48,()=>ShowEngineering(seat,false));
            HqText(screen,"STOP PLAN · "+dr.stops+" STOPS · "+weekend.projectedTime(d).ToString("0")+"s",x+18,502,384,48,17,F1Teal,TextAnchor.MiddleLeft,true);
            for(int k=0;k<=dr.stops;k++){
                int stint=k;float sx=x+18+k*182;
                var sb=Btn(screen,"      "+RaceSim.TYRES[dr.compound[k]]+"\n      LAP "+dr.boxLap[k],sx,554,170,74,()=>{weekend.cycleTyre(seat,stint,1);WeekendPage();});
                ButtonText(sb).fontSize=16;
                Image rImg;Text rTxt;MakeTyreBadge(screen,sx+10,570,42,dr.compound[k],out rImg,out rTxt,16);
            }
            Btn(screen,"STOPS: "+dr.stops,x+18,640,218,66,()=>{weekend.changeStops(seat,dr.stops%3+1);WeekendPage();});Btn(screen,"AUTO PIT: "+(dr.autoBox?"ON":"OFF"),x+248,640,242,66,()=>{dr.autoBox=!dr.autoBox;WeekendPage();});Btn(screen,"FUEL: "+dr.fuelMargin.ToString("+0.0;-0.0"),x+502,640,244,66,()=>{dr.fuelMargin=dr.fuelMargin>=3.5f?-.5f:dr.fuelMargin+.5f;WeekendPage();});
        }
        AttachGaragePreview();
        Btn(screen,"HQ",24,742,190,82,HQ).interactable=notStarted;
        // F1M24 Weekend Session Progress Pills
        for(int i=0;i<WeekendFlow.Names.Length;i++){
            float px=230+i*130;bool done=i<weekendFlow.Completed,curr=i==weekendFlow.Completed;
            var pill=Block(screen,px,746,120,74,curr?F1CardHi:F1CardSub);Skin(pill.GetComponent<Image>());pill.GetComponent<Image>().raycastTarget=false;
            Block(screen,px+2,746,116,5,done?F1Green:curr?F1Red:F1Border).GetComponent<Image>().raycastTarget=false;
            HqText(screen,WeekendFlow.Names[i],px,754,120,38,20,curr?White:done?F1Green:F1Sub,TextAnchor.MiddleCenter,true,curr);
            HqText(screen,done?"DONE":curr?"NEXT":"LOCK",px,790,120,26,13,done?F1Green:curr?F1Teal:F1Sub,TextAnchor.MiddleCenter,true);
        }
        if(weekendFlow.RaceReady)Btn(screen,"VIEW FINAL GRID  ›",1026,742,550,82,Qualifying,true);
        else {
            Btn(screen,"MANAGE "+WeekendFlow.Names[weekendFlow.Completed]+"  ›",1026,742,276,82,OpenManagedSession,true);
            Btn(screen,"SIMULATE "+WeekendFlow.Names[weekendFlow.Completed],1314,742,262,82,SimulateSession);
        }
        HqText(screen,notStarted?"FULL GRAND PRIX WEEKEND  ·  Choose race distance & weather before FP1":setupOpen?"Car setup remains adjustable until qualifying. Complete practice runs for driver feedback.":"Parc Fermé active — setup locked. Race tyre & fuel strategy remains adjustable.",24,834,1552,48,19,Muted);
    }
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
        if(sessionLoading)return;weekendFlow.OpenNext();managedFocus=roster.playerSlot(0);managedCameraFocus=-1;managedPage=0;
        if(sessionWorld&&sessionWorld.Ready){sessionWorld.SetDaylight(weekendFlow.Active.IsDaylight);ManagedSessionPage();return;}
        sessionLoading=true;cam.enabled=false;NewPage("LOADING "+WeekendFlow.Names[weekendFlow.Active.index],track.name);
        var loading=Label(screen,"Loading 3D circuit and cars…",70,325,1460,120,32,White,TextAnchor.MiddleCenter);
        Label(screen,"The session clock starts only after the 3D world is ready.",70,460,1460,68,23,Muted,TextAnchor.MiddleCenter);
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
            Label(screen,failure.Message,48,210,1504,160,26,White);Btn(screen,"RETRY 3D SESSION",48,660,720,84,OpenManagedSession,true);Btn(screen,"RETURN TO SETUP",832,660,720,84,WeekendPage);yield break;
        }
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
        var clockPill=Block(screen,290,10,666,52,HudShell);Skin(clockPill.GetComponent<Image>());
        Block(clockPill,8,4,W-16,38,F1Red).GetComponent<Image>().raycastTarget=false;
        managedClock=TimingText(clockPill,"",34,46,1532,830,19,White,TextAnchor.MiddleLeft,true);
        sessionTower=BuildTower(16,10,BroadcastHudLayout.TowerWidth,WeekendFlow.Names[a.index]+" / TIMING",row=>{var ids=a.Ranked();int rank=row;if(rank<ids.Length){managedFocus=ids[rank];UpdateManagedWorld();}},null,out sessionTowerFooter,out sessionTowerTitle);
        var mapPanel=Block(screen,1274,236,310,206,HudCardBg);compactMapRoot=mapPanel.gameObject;Skin(mapPanel.GetComponent<Image>());
        Block(mapPanel,10,4,W-20,18,F1Teal).GetComponent<Image>().raycastTarget=false;
        TimingText(mapPanel,"LIVE TRACK MAP",42,24,1520,126,15,F1Teal,TextAnchor.MiddleLeft,true);
        var map=Rect(mapPanel,"Live circuit map",28,158,1544,716);managedMap=map.gameObject.AddComponent<SessionTrackGraphic>();managedMap.raycastTarget=false;managedMap.Bind(a);
        BuildRadio();CompactControls(sessionWorld,()=>managedSpeed,rate=>{managedSpeed=rate;RefreshManaged();},new[]{0,1,4,16,64},false);
        managedDrivers=new Text[2];managedTyre=new Text[2];managedProgram=new Text[2];managedPace=new Text[2];
        managedRelease=new Button[2];managedBox=new Button[2];managedTyreBtn=new Button[2];managedProgramBtn=new Button[2];managedPaceBtn=new Button[2];managedSetupBtn=new Button[2];
        for(int i=0;i<2;i++){
            int iCaptured=i;int id=roster.playerSlot(i);float x=i==0?16:1144;Color tCol=TeamTint(roster.slotTeam(id/2).color);
            var p=Block(screen,x,524,440,222,HudCardBg);Skin(p.GetComponent<Image>());managementPanels[i]=p.gameObject;
            Block(p,8,4,W-16,20,tCol).GetComponent<Image>().raycastTarget=false;
            Block(p,6,4,22,H-8,tCol).GetComponent<Image>().raycastTarget=false;
            managedDrivers[i]=TimingText(p,"",46,34,1518,240,19,White);
            managedTyreBtn[i]=HudButton(p,"TYRE",42,290,372,240,()=>OpenSessionCommand(iCaptured,0),false,17);
            managedProgramBtn[i]=HudButton(p,"RUN",428,290,372,240,()=>OpenSessionCommand(iCaptured,1),false,17);
            managedPaceBtn[i]=HudButton(p,"PACE",814,290,372,240,()=>OpenSessionCommand(iCaptured,2),false,17);
            managedSetupBtn[i]=HudButton(p,"SETUP",1200,290,372,240,()=>{PauseCurrent();ShowEngineering(iCaptured,true);},false,17);
            managedRelease[i]=HudButton(p,"SEND OUT",42,566,758,284,()=>{if(a.Release(id)){managedFocus=id;UpdateManagedWorld();CompactRadio(roster.slotDriver(id).name+" / leave the garage","PIT WALL",true);}RefreshManaged();},true,20);
            managedBox[i]=HudButton(p,"BOX",814,566,758,284,()=>{if(a.Box(id))CompactRadio(roster.slotDriver(id).name+" / box this lap","TEAM RADIO",true);RefreshManaged();},false,20);
            managedTyre[i]=ButtonText(managedTyreBtn[i]);managedProgram[i]=ButtonText(managedProgramBtn[i]);managedPace[i]=ButtonText(managedPaceBtn[i]);
            DriverTab(i,TimingDisplay.Code(roster.slotDriver(id).name)+"  ·  SETUP");
        }
        managedContinue=HudButton(screen,"NEXT SESSION  ›",610,804,380,68,()=>{
            if(a.Finished)ShowSessionResults(a);
        },true,21);
        cam.enabled=true;UpdateManagedWorld();RefreshManaged();ApplyCompactHud();
    }
    void OpenSessionCommand(int seat,int mode){
        var a=weekendFlow.Active;int id=roster.playerSlot(seat);var c=a.cars[id];
        string[] choices=mode==0?RaceSim.TYRES:mode==1?new[]{"1 LAP","3 LAPS","5 LAPS"}:new[]{"CONSERVE","BALANCED","PUSH"};
        int current=mode==0?c.tyre:mode==1?(c.program-1)/2:c.pace;
        float h=choices.Length*54+54,x=seat==0?16:1264;
        var panel=HudPopup(new[]{"TYRE COMPOUND","RUN LENGTH","PACE"}[mode],x,516-h,320,h);
        TimingText(panel,new[]{"TYRE COMPOUND","RUN LENGTH","PACE"}[mode],40,18*H/h,1520,30*H/h,17,F1Teal,TextAnchor.MiddleCenter,true);
        for(int k=0;k<choices.Length;k++){
            int choice=k;var b=HudButton(panel,choices[k],40,(50+k*54)*H/h,1520,48*H/h,()=>{
                if(mode==2){if(a.SetPace(id,choice))CompactRadio(roster.slotDriver(id).name+" / pace "+choices[choice],"TEAM RADIO",true);}
                else a.Configure(id,mode==0?choice:c.tyre,mode==1?choice*2+1:c.program,c.pace);
                CloseHudPopup();RefreshManaged();
            },current==k,19);
        }
    }
    void RefreshManaged(){
        var a=weekendFlow.Active;if(a==null||managedClock==null)return;
        managedClock.text=WeekendFlow.Names[a.index]+"  ·  "+(a.Finished?"CHEQUERED FLAG":FormatClock(a.Remaining))+"   |   "+a.TrackTemperature.ToString("0")+"°C  ·  WET "+(a.Wetness*100).ToString("0")+"%";
        RefreshCompactControls(managedSpeed);
        if(radioRoot)radioRoot.SetActive(Time.unscaledTime<radioUntil);
        RefreshSessionTower(a);
        var ranked=a.Ranked();
        for(int i=0;i<2;i++){
            int id=roster.playerSlot(i);var c=a.cars[id];bool garage=c.phase==WeekendFlow.Phase.Garage&&a.Remaining>0;
            int rank=Array.IndexOf(ranked,id)+1;
            managedDrivers[i].text=roster.slotDriver(id).name.ToUpperInvariant()+"  ·  "+SessionPhase(c)+"\nBEST "+FormatLap(c.best)+"  ·  "+c.laps+" LAPS  ·  "+c.wear.ToString("0")+"%";
            managedTyre[i].text=RaceSim.TYRES[c.tyre];managedProgram[i].text=a.IsQualifying?"1 LAP":c.program+" LAPS";managedPace[i].text=(new[]{"SAVE","NORMAL","PUSH"})[c.pace];
            SetDriverChip(i,rank>0?"P"+rank:"—",TimingDisplay.Code(roster.slotDriver(id).name)+"  ·  "+SessionPhase(c),"▲ SETUP",FormatLap(c.best),c.wear,100f,c.tyre,0.8f);
            managedRelease[i].interactable=garage&&c.SetupWork<=0;
            ButtonText(managedRelease[i]).text=c.SetupWork>0?"WORK "+Mathf.CeilToInt(c.SetupWork)+"s":"SEND OUT";
            managedSetupBtn[i].interactable=garage&&!a.IsQualifying;managedBox[i].interactable=c.phase==WeekendFlow.Phase.PitOut||c.phase==WeekendFlow.Phase.OutLap||c.phase==WeekendFlow.Phase.FlyingLap;
            managedTyreBtn[i].interactable=garage;managedProgramBtn[i].interactable=garage&&!a.IsQualifying;managedPaceBtn[i].interactable=!a.Finished&&c.phase!=WeekendFlow.Phase.Eliminated;
        }
        managedContinue.interactable=a.Finished;managedContinue.gameObject.SetActive(a.Finished);
        ButtonText(managedContinue).text=a.index==5?"FINAL GRID  ›":"CONTINUE  ›";
        if(managedMap)managedMap.SetVerticesDirty();
    }
    void Qualifying(){NewPage("FINAL STARTING GRID",track.name.ToUpperInvariant()+"  /  GRID PENALTIES APPLIED");
        for(int i=0;i<weekend.grid.Length;i++){int id=weekend.grid[i];float x=24+i/12*786,y=102+i%12*55;
            var tc=TeamTint(roster.slotTeam(id/2).color);bool pl=roster.isPlayer(id);
            Block(screen,x,y,766,49,pl?new Color(tc.r*.36f,tc.g*.36f,tc.b*.36f,.76f):(i%2==0?F1CardSub:F1Card)).GetComponent<Image>().raycastTarget=false;
            Block(screen,x,y,6,49,tc).GetComponent<Image>().raycastTarget=false;
            HqText(screen,(i+1).ToString("00"),x+14,y,50,49,21,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true,true);
            HqText(screen,roster.slotDriver(id).name.ToUpperInvariant(),x+72,y,380,49,21,White,TextAnchor.MiddleLeft,pl,pl);
            HqText(screen,weekend.gridPenalties[id]>0?"-"+weekend.gridPenalties[id]+" GRID  "+FormatLap(weekend.qualifying[id]):FormatLap(weekend.qualifying[id]),x+455,y,294,49,weekend.gridPenalties[id]>0?18:22,weekend.gridPenalties[id]>0?F1Amber:F1Teal,TextAnchor.MiddleRight,true,true);
        }
        Btn(screen,"SETUP",24,790,280,78,WeekendPage);Btn(screen,"SIMULATE RACE",714,790,324,78,StartHeadlessRace);Btn(screen,"START RACE  ›",1050,790,526,78,StartRace,true);}
    void StartRace(){
        if(startingRace||race!=null||weekendFlow==null||!weekendFlow.RaceReady)return;
        if(!weekend.stockValid(0)||!weekend.stockValid(1)||!weekend.dryRule(0)||!weekend.dryRule(1)){status="Plan needs fresh sets and two dry compounds or wet tyres.";NewPage("STRATEGY INVALID",track.name);Label(screen,status,48,180,1500,100,28,White);Btn(screen,"RETURN TO PLAN",48,320,700,80,WeekendPage);return;}
        startingRace=true;cam.enabled=false;
        NewPage("STARTING RACE",track.name);
        Label(screen,"PREPARING STARTING GRID",48,210,1504,112,38,White,TextAnchor.MiddleCenter);
        var loading=Label(screen,"Preparing race strategy…",48,350,1504,120,27,Accent,TextAnchor.MiddleCenter);
        Label(screen,"Loading the circuit and all "+roster.carCount()+" cars. Your career save is unchanged.",48,500,1504,100,23,Muted,TextAnchor.MiddleCenter);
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
        Label(screen,"Could not initialize the race.",48,135,1504,80,34,White);
        Label(screen,status,48,230,1504,210,25,new Color(1,.55f,.4f));
        Label(screen,"No career result or save was written. You can retry without losing the weekend.",48,462,1504,80,23,Muted);
        Btn(screen,"RETURN TO PLAN",48,640,716,92,WeekendPage);
        Btn(screen,"RETRY START RACE",836,640,716,92,StartRace,true);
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
        formationText=Label(screen,"",242,10,940,38,19,White);BuildRaceTower();BuildLiveRaceMap();
        HudButton(screen,"SKIP FORMATION  ›",1232,822,350,56,SkipFormation,false,18);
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
        var p=Block(screen,624,68,352,68,new Color(.025f,.030f,.039f,.80f));lightOverlay=p.gameObject;Skin(p.GetComponent<Image>());
        startLight=new Image[5];
        for(int i=0;i<5;i++){
            var rt=Rect(p,"Start lamp "+i,75+i*303,101,250,698);
            var im=rt.gameObject.AddComponent<Image>();im.sprite=StartLampSprite();im.color=new Color(.21f,.075f,.088f,1);im.raycastTarget=false;startLight[i]=im;
        }
        lightsText=Label(screen,"",624,140,352,24,15,White,TextAnchor.MiddleCenter);
        world.SetLaunchAudio(true);HudButton(screen,"Ⅱ",1536,12,50,48,PauseCurrent,false,22);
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
        // 1:1 F1M24 Top-Center Broadcast Lap/Flag & Weather Strip (cleanly between top-left Timing Tower & top-right Speed Strip)
        var sessionPill=Block(screen,290,10,360,52,HudShell);Skin(sessionPill.GetComponent<Image>());
        sessionFlagBar=Block(sessionPill,8,4,W-16,44,F1Red).GetComponent<Image>();sessionFlagBar.sprite=null;sessionFlagBar.raycastTarget=false;
        sessionText=TimingText(sessionPill,"",36,54,1528,820,18,White,TextAnchor.MiddleLeft,true);
        var weatherPill=Block(screen,660,10,296,52,HudShell);Skin(weatherPill.GetComponent<Image>());
        Block(weatherPill,8,4,W-16,44,F1Teal).GetComponent<Image>().raycastTarget=false;
        weatherText=TimingText(weatherPill,"",28,54,1544,820,17,F1Teal,TextAnchor.MiddleCenter,true);
        BuildRaceTower();BuildLiveRaceMap();
        driverRead=new Text[2];
        racePaceBg=new Image[2,5];raceErsBg=new Image[2,3];raceFuelBg=new Image[2,3];
        raceNextTyreLbl=new Text[2];raceBoxLbl=new Text[2];
        string[] paceShort={"CONS","LGHT","STD","PUSH","ATK"};
        string[] ersShort={"HARVEST","NEUTRAL","DEPLOY"};
        string[] fuelShort={"CONSERVE","BALANCED","PUSH"};
        for(int i=0;i<2;i++){
            int seat=i;float x=i==0?16:1144;var c=race.cars[roster.playerSlot(i)];Color tCol=TeamTint(roster.slotTeam(c.id/2).color);
            // 1:1 F1 Manager 24 1-Tap Strategy Command Deck (440x284 directly above bottom Driver Telemetry Wing)
            var p=Block(screen,x,462,440,284,HudCardBg);Skin(p.GetComponent<Image>());managementPanels[i]=p.gameObject;
            Block(p,8,4,W-16,18,tCol).GetComponent<Image>().raycastTarget=false;
            Block(p,6,4,22,H-8,tCol).GetComponent<Image>().raycastTarget=false;
            TimingText(p,roster.slotDriver(c.id).name.ToUpperInvariant()+"  #"+roster.slotDriver(c.id).number,44,24,1320,104,19,White,TextAnchor.MiddleLeft,true);
            HudButton(p,"✕",1410,24,152,100,()=>{managementSeat=-1;CloseHudPopup();ApplyCompactHud();},false,17);
            driverRead[i]=TimingText(p,"",44,128,1516,90,15,F1Teal,TextAnchor.MiddleLeft,true);

            // Row 1: 5-Level Tyre Pace 1-Tap Strip
            TimingText(p,"PACE",44,224,220,70,13,F1Sub,TextAnchor.MiddleLeft,true);
            for(int k=0;k<5;k++){
                int lvl=k;float bx=44+k*306;
                var b=HudButton(p,paceShort[k],bx,292,292,138,()=>{race.SetDriverCommand(race.cars[roster.playerSlot(seat)].id,0,lvl);RefreshRace();},false,15);
                racePaceBg[i,k]=b.GetComponent<Image>();
            }
            // Row 2: 3-Level ERS Mode 1-Tap Strip
            TimingText(p,"ERS",44,442,220,66,13,F1Teal,TextAnchor.MiddleLeft,true);
            for(int k=0;k<3;k++){
                int lvl=k;float bx=44+k*510;
                var b=HudButton(p,ersShort[k],bx,506,496,126,()=>{race.SetDriverCommand(race.cars[roster.playerSlot(seat)].id,1,lvl);RefreshRace();},false,15);
                raceErsBg[i,k]=b.GetComponent<Image>();
            }
            // Row 3: 3-Level Fuel Mode 1-Tap Strip
            TimingText(p,"FUEL",44,640,220,62,13,F1Amber,TextAnchor.MiddleLeft,true);
            for(int k=0;k<3;k++){
                int lvl=k;float bx=44+k*510;
                var b=HudButton(p,fuelShort[k],bx,700,496,118,()=>{race.SetDriverCommand(race.cars[roster.playerSlot(seat)].id,2,lvl);RefreshRace();},false,15);
                raceFuelBg[i,k]=b.GetComponent<Image>();
            }
            // Row 4: Next Tyre Picker + Pit Strategy / Box Call
            var ntBtn=HudButton(p,"NEXT: SOFT ▾",44,828,726,64,()=>OpenRaceCommand(seat,3),false,15);
            raceNextTyreLbl[i]=ButtonText(ntBtn);
            var boxBtn=HudButton(p,"PIT / BOX  ›",794,828,768,64,()=>OpenPitPlan(seat),true,16);
            raceBoxLbl[i]=ButtonText(boxBtn);

            DriverTab(seat,TimingDisplay.Code(roster.slotDriver(c.id).name));
        }
        BuildRadio();BuildFastest();BuildCommentary();
        profileText=Label(screen,"",290,68,840,30,15,White);profileText.gameObject.SetActive(profilerVisible);
        CompactControls(world,()=>speed,r=>speed=r,new[]{0,1,2,4,16},true);RefreshRace();ApplyCompactHud();
    }
    Image[,] racePaceBg,raceErsBg,raceFuelBg;
    Text[] raceNextTyreLbl,raceBoxLbl;
    static readonly Color[] PaceActiveColors={
        new Color(.16f,.48f,.84f,.98f),new Color(.08f,.62f,.58f,.98f),new Color(.34f,.40f,.52f,.98f),new Color(.86f,.58f,.10f,.98f),new Color(.88f,.06f,.04f,.98f)
    };
    static readonly Color[] ErsActiveColors={
        new Color(.14f,.66f,.38f,.98f),new Color(.34f,.40f,.52f,.98f),new Color(.06f,.72f,.62f,.98f)
    };
    static readonly Color[] FuelActiveColors={
        new Color(.16f,.48f,.84f,.98f),new Color(.34f,.40f,.52f,.98f),new Color(.86f,.58f,.10f,.98f)
    };
    static readonly Color CmdIdleBg=new Color(.078f,.102f,.155f,.94f);
    void OpenRaceCommand(int seat,int mode){
        var c=race.cars[roster.playerSlot(seat)];
        if(mode==4){OpenPitPlan(seat);return;}
        string[] choices=mode==0?new[]{"Conserve","Light","Standard","Push","Attack"}:mode==1?new[]{"Harvest","Neutral","Deploy"}:mode==2?new[]{"Conserve","Balanced","Push"}:RaceSim.TYRES;
        int current=mode==0?c.pace:mode==1?c.energyMode:mode==2?c.fuelMode:c.nextTyre;
        string title=new[]{"PACE","ERS","FUEL","NEXT TYRE"}[mode];float height=choices.Length*52+56;
        float x=seat==0?16:1264;var p=HudPopup(title,x,454-height,320,height);
        TimingText(p,title,35,18*H/height,1530,30*H/height,17,F1Teal,TextAnchor.MiddleCenter,true);
        for(int k=0;k<choices.Length;k++){
            int choice=k;var b=HudButton(p,choices[k]+(mode==3?" ("+c.tyreStock[k]+")":""),40,(52+k*52)*H/height,1520,46*H/height,()=>{race.SetDriverCommand(c.id,mode,choice);CloseHudPopup();RefreshRace();},current==k,19);
            if(mode==3)b.interactable=c.tyreStock[k]>0;
        }
    }
    void ConfirmQuit(){PauseCurrent();}
    void RefreshRace(){
        if(race==null||sessionText==null)return;
        string ctrl=race.control.label();
        sessionText.text="LAP "+Math.Min(race.laps,(int)race.leaderLap()+1)+"/"+race.laps+"  ·  "+ctrl;
        if(sessionFlagBar){
            string up=ctrl.ToUpperInvariant();
            sessionFlagBar.color=up.Contains("RED")?F1Red:(up.Contains("YELLOW")||up.Contains("SC")||up.Contains("VSC"))?F1Amber:F1Green;
        }
        weatherText.text=race.trackTemp.ToString("0")+"°C  ·  "+(race.wetness>.08f?"WET "+(race.wetness*100).ToString("0")+"%":"DRY 0%");
        TickRaceMessages();RefreshRaceTower();RefreshCompactControls(speed);RefreshLiveRaceMap();
        for(int i=0;i<2;i++){
            var c=race.cars[roster.playerSlot(i)];
            float fDelta=race.fuelDelta(c);
            string fStr=fDelta.ToString("+0.0;-0.0")+"L";
            float fuelFrac=Mathf.Clamp01(0.55f+fDelta*0.14f);
            driverRead[i].text="P"+race.rank(c.id)+"  ·  "+RaceSim.TYRE_LETTERS[c.tyre]+" "+c.wear.ToString("0")+"%  ·  ERS "+c.energy.ToString("0")+"%  ·  FUEL "+fStr;
            SetDriverChip(i,"P"+race.rank(c.id),TimingDisplay.Code(roster.slotDriver(c.id).name)+(c.pit>0?"  ·  BOX":""),RaceSim.PACE[c.pace].ToUpperInvariant()+"  ▲",fStr,c.wear,c.energy,c.tyre,fuelFrac);
            if(racePaceBg!=null)for(int k=0;k<5;k++)if(racePaceBg[i,k])racePaceBg[i,k].color=c.pace==k?PaceActiveColors[k]:CmdIdleBg;
            if(raceErsBg!=null)for(int k=0;k<3;k++)if(raceErsBg[i,k])raceErsBg[i,k].color=c.energyMode==k?ErsActiveColors[k]:CmdIdleBg;
            if(raceFuelBg!=null)for(int k=0;k<3;k++)if(raceFuelBg[i,k])raceFuelBg[i,k].color=c.fuelMode==k?FuelActiveColors[k]:CmdIdleBg;
            if(raceNextTyreLbl!=null&&raceNextTyreLbl[i])raceNextTyreLbl[i].text="NEXT: "+RaceSim.TYRES[c.nextTyre].ToUpperInvariant()+" ▾";
            if(raceBoxLbl!=null&&raceBoxLbl[i])raceBoxLbl[i].text=c.pit==1?"CANCEL BOX":c.pit>=2?"IN PIT LANE":"PIT / BOX  ›";
        }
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
        float begin=Time.realtimeSinceStartup;accum=Math.Min(4,accum+Math.Min(dt,.25f)*speed);int ticks=0;while(accum>=.05f&&!race.complete&&ticks<128&&(ticks==0||Time.realtimeSinceStartup-begin<.007f)){weekend.update(race);race.tick(.05f);accum-=.05f;ticks++;}simMs=(Time.realtimeSinceStartup-begin)*1000;world.QueuePresentation(Mathf.Clamp01(accum/.05f),speed);hudTime+=dt;if(hudTime>=.25f){hudTime=0;RefreshRace();if(profileText!=null&&profilerVisible){Array.Copy(frameMs,scratch,frameCount);Array.Sort(scratch,0,frameCount);float p95=scratch[Math.Max(0,(int)Math.Ceiling(frameCount*.95)-1)];profileText.text="FPS "+(1/Math.Max(.001f,dt)).ToString("0")+"   P95 "+p95.ToString("0.0")+" ms   SIM "+simMs.ToString("0.00")+" ms   UNITY MEM "+(Profiler.GetTotalAllocatedMemoryLong()/1048576)+" MiB";}}
        if(race.complete&&!recorded)FinishAndRecordRace();}
    void FinishAndRecordRace(){
        if(race==null||recorded)return;recorded=true;checkpointEnabled=false;speed=0;
        if(world)world.FreezePresentation();cam.enabled=false;
        if(onlineRaceActive)SubmitOnlineRaceFromFinish();
        if(careerRace&&!saveLocked){int[] order=race.order.Select(id=>roster.sourceDriverIndex(id)).ToArray();bool[] classified=new bool[roster.carCount()];foreach(var c in race.cars)classified[roster.sourceDriverIndex(c.id)]=c.finish>0&&!c.retired;if(career.record(career.round,order,classified))Save();}
        if(!onlineRaceActive&&(!careerRace||!saveLocked))try{CheckpointFile.Complete(team);}catch(Exception e){Debug.LogWarning(e.Message);}
        Results();
    }
    void Results(){NewPage("FINAL CLASSIFICATION",track.name.ToUpperInvariant()+(onlineRaceActive?"  ·  ONLINE ANTI-CHEAT VERIFIED":"  ·  CHEQUERED FLAG"));
        for(int i=0;i<race.order.Length;i++){var c=race.cars[race.order[i]];float x=24+i/12*786,y=102+i%12*55;
            var tc=TeamTint(roster.slotTeam(c.id/2).color);bool pl=race.isPlayer(c.id);
            Block(screen,x,y,766,49,pl?new Color(tc.r*.36f,tc.g*.36f,tc.b*.36f,.76f):(i%2==0?F1CardSub:F1Card)).GetComponent<Image>().raycastTarget=false;
            Block(screen,x,y,6,49,tc).GetComponent<Image>().raycastTarget=false;
            HqText(screen,(i+1).ToString("00"),x+14,y,50,49,21,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true,true);
            HqText(screen,race.driverName(c.id).ToUpperInvariant(),x+72,y,380,49,21,White,TextAnchor.MiddleLeft,pl,pl);
            HqText(screen,c.retired?"DNF":c.stops+" STOPS  ·  "+FormatLap(c.best),x+455,y,294,49,19,c.retired?F1Red:F1Teal,TextAnchor.MiddleRight,true,true);
        }
        if(onlineRaceActive){
            HqText(screen,string.IsNullOrEmpty(onlineVerifyBanner)?"Submitting 24-car classification to Cloud Run Anti-Cheat...":onlineVerifyBanner,24,790,910,82,20,F1Teal,TextAnchor.MiddleLeft,true);
            Btn(screen,"RETURN TO ONLINE LEAGUE  ›",960,790,616,82,()=>{EndWorld();OpenOnlineLeague();},true);
        }else{
            Btn(screen,"RETURN TO HQ  ›",960,790,616,82,()=>{EndWorld();HQ();},true);
        }
    }
    void EndWorld(){checkpointEnabled=false;DestroySessionWorld();race=null;formation=null;lightTime=-1;introTime=-1;if(world){world.FreezePresentation();world.gameObject.SetActive(false);Destroy(world.gameObject);}world=null;cam.enabled=false;}
    void Standings(){RenderHqStandings();}
    void Development(){RenderHqDevelopment();}
    void Personnel(){RenderHqPersonnel();}
    void Finance(){RenderHqFinance();}
    void Quality(int q){quality=q;QualitySettings.antiAliasing=q==2?4:2;QualitySettings.lodBias=q==2?3f:q==1?2f:1.3f;QualitySettings.anisotropicFiltering=q==0?AnisotropicFiltering.Enable:AnisotropicFiltering.ForceEnable;QualitySettings.pixelLightCount=q==2?3:q==1?2:1;QualitySettings.maximumLODLevel=0;QualitySettings.shadowDistance=q==0?65:q==1?105:150;QualitySettings.shadows=q==0?ShadowQuality.HardOnly:ShadowQuality.All;QualitySettings.shadowResolution=q==2?ShadowResolution.VeryHigh:q==1?ShadowResolution.High:ShadowResolution.Medium;QualitySettings.shadowProjection=ShadowProjection.StableFit;QualitySettings.shadowCascades=q==0?0:2;Application.targetFrameRate=PlayerPrefs.GetInt("fps",60)==30?30:60;PlayerPrefs.SetInt("quality",q);}
    void Settings(){
        NewPage("SETTINGS","DISPLAY  ·  GAMEPLAY  ·  UPDATES");
        HqCard(28,100,1544,210,"GRAPHICS QUALITY",F1Red,"RENDER PRESET");
        string[] names={"BALANCED","HIGH","ULTRA"};for(int i=0;i<3;i++){int q=i;Btn(screen,names[q],48+i*507,168,491,116,()=>{Quality(q);Settings();},quality==q);}
        HqCard(28,330,750,432,"DISPLAY & TELEMETRY",F1Teal,"PERFORMANCE");
        Btn(screen,profilerVisible?"PROFILER: ON":"PROFILER: OFF",48,402,706,68,()=>{profilerVisible=!profilerVisible;PlayerPrefs.SetInt("showProfiler",profilerVisible?1:0);Settings();},profilerVisible);
        Btn(screen,"30 FPS",48,490,344,68,()=>{Application.targetFrameRate=30;PlayerPrefs.SetInt("fps",30);Settings();},Application.targetFrameRate==30);
        Btn(screen,"60 FPS",409,490,345,68,()=>{Application.targetFrameRate=60;PlayerPrefs.SetInt("fps",60);Settings();},Application.targetFrameRate==60);
        Btn(screen,PlayerPrefs.GetInt("engineAudio",1)==1?"ENGINE AUDIO: ON":"ENGINE AUDIO: OFF",48,578,706,68,()=>{PlayerPrefs.SetInt("engineAudio",1-PlayerPrefs.GetInt("engineAudio",1));Settings();},PlayerPrefs.GetInt("engineAudio",1)==1);
        Btn(screen,PlayerPrefs.GetInt("commentaryVoice",0)==1?"DEVICE SPEECH: ON":"DEVICE SPEECH: OFF",48,666,706,68,()=>{PlayerPrefs.SetInt("commentaryVoice",1-PlayerPrefs.GetInt("commentaryVoice",0));PlayerPrefs.Save();Settings();},PlayerPrefs.GetInt("commentaryVoice",0)==1);
        HqCard(798,330,774,432,"GAME, ONLINE & RELEASE CHANNEL",F1Red,"v"+Application.version);
        HqText(screen,"Version "+Application.version+"   ·   "+(ChannelConnected()?"Private update channel connected":"Private channel ready to connect"),820,396,730,44,20,F1Sub);
        Btn(screen,"ONLINE UPDATE & NOTIFICATIONS  ›",820,456,730,74,UpdateSettings,true);
        Btn(screen,"MANAGER PROFILE  ›",820,548,355,70,()=>{profileReturn=Settings;OpenProfile();});
        Btn(screen,"ONLINE LEAGUE  ›",1190,548,360,70,()=>{onlineReturn=Settings;OpenOnlineLeague();});
        Btn(screen,"SOUND PACK  ›",820,636,355,70,SoundPackSettings);
        Btn(screen,"RACE REALISM  ›",1190,636,360,70,RealismSettings);
        Btn(screen,"BACK",28,790,300,80,settingsReturn??(Action)HQ);
    }
}
}
