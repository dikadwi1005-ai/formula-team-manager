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
    static readonly Color Ink=new Color(.035f,.052f,.075f,1), Panel=new Color(.067f,.094f,.132f,.98f), Panel2=new Color(.095f,.135f,.181f,.98f), Accent=new Color(.25f,.82f,.77f), Muted=new Color(.64f,.72f,.80f), White=new Color(.95f,.97f,1);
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
    Button Btn(Transform p,string value,float x,float y,float w,float h,Action action,bool active=false){var rt=Block(p,x,y,w,h,active?Accent:Panel2);Skin(rt.GetComponent<Image>());var btn=rt.gameObject.AddComponent<Button>();var colors=btn.colors;colors.highlightedColor=new Color(.75f,.85f,.9f);colors.pressedColor=new Color(.58f,.72f,.75f);btn.colors=colors;btn.targetGraphic=rt.GetComponent<Image>();Label(rt,value,50,0,1500,900,21,active?Ink:White,TextAnchor.MiddleCenter);btn.onClick.AddListener(()=>action());return btn;}
    void NewPage(string name,string sub,bool racePage=false){
        ClearPauseOverlay();CloseMainMenu();if(name!="WEEKEND PREPARATION")EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(!racePage);if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=name!="CREDITS";EnsureTheme();screen=Rect(safe,name,0,0,W,H);
        if(!racePage){Block(screen,0,0,W,H,Ink);if(themedPage)ThemedBackdrop();}
        if(racePage)return;
        Block(screen,0,0,W,83,new Color(.025f,.034f,.048f,.96f));if(themedPage)Block(screen,28,18,5,46,MenuRed);
        var h=Label(screen,name,46,3,820,72,27,White);if(menuBold&&themedPage)h.font=menuBold;
        Label(screen,sub,875,3,700,72,20,Muted,TextAnchor.MiddleRight);
    }
    void ChooseTeam(int id){team=id;roster=id==11?standard.withCustom(custom):standard.standard(id);PlayerPrefs.SetInt("team",id);PlayerPrefs.Save();saveLocked=false;try{career=SaveFile.Load(roster,calendar.venues.Length);status=SaveFile.RecoveredBackup?"CAREER RECOVERED FROM BACKUP — latest save was unreadable":"";}catch(Exception e){career=new Career(roster,calendar.venues.Length);saveLocked=true;status="SAVE LOCKED — original retained: "+e.Message;}venue=Mathf.Min(career.round,calendar.venues.Length-1);}
    void Save(){if(saveLocked)return;try{SaveFile.Save(career);}catch(Exception e){saveLocked=true;status="Could not write save; original retained: "+e.Message;}}
    void HQ(){settingsReturn=HQ;venueReturn=HQ;creatorReturn=Teams;NewPage("TEAM HEADQUARTERS",career.year+" SEASON  /  "+roster.sourceTeam(team).name.ToUpperInvariant());var selected=roster.sourceTeam(team);
        Block(screen,24,104,402,700,Panel);Label(screen,"TEAM OPERATIONS",44,118,360,50,26,Accent);Label(screen,selected.name,44,178,360,82,39,White);Label(screen,"Constructors  P"+career.constructorRank(team)+"   /   "+career.constructorPoints(team)+" pts",44,260,360,48,22,Muted);Label(screen,selected.drivers[0].name+"   #"+selected.drivers[0].number+"\n"+selected.drivers[1].name+"   #"+selected.drivers[1].number,44,325,360,130,26,White);Btn(screen,"SELECT TEAM",44,489,360,70,Teams);Btn(screen,"STANDINGS",44,569,360,70,Standings);Btn(screen,"SETTINGS",44,649,360,70,Settings);
        Block(screen,446,104,682,700,Panel);Label(screen,"NEXT EVENT",470,118,630,50,24,Accent);var ev=calendar.venues[venue];Label(screen,ev.name,470,178,630,112,38,White);Label(screen,ev.location+"  /  "+ev.country+"   •   "+(ev.length/1000).ToString("0.000")+" km",470,292,630,48,23,Muted);
        Label(screen,"ROUND "+(career.round+1)+" / "+calendar.venues.Length+"   |   "+ev.laps+" LAPS",470,344,630,58,23,White);
        Label(screen,career.news,470,412,630,130,25,Muted);Btn(screen,"RACE WEEKEND",470,560,630,83,()=>{if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}venue=career.round;Prepare(true);},true);
        Btn(screen,"QUICK RACE  /  VENUE SELECT",470,660,630,72,Venues);
        Block(screen,1148,104,428,700,Panel);Label(screen,"TEAM RESOURCES",1170,118,380,50,24,Accent);
        Label(screen,career.balance.ToString("0.0")+" M",1170,178,380,94,52,White);Label(screen,"Available budget  /  spent "+career.spent.ToString("0.0")+" M",1170,275,380,60,21,Muted);
        Btn(screen,"DEVELOPMENT",1170,364,380,70,Development);Btn(screen,"PERSONNEL",1170,448,380,70,Personnel);Btn(screen,"COMMERCIAL",1170,532,380,70,Finance);Label(screen,status,1170,620,380,140,19,new Color(1,.54f,.40f));
        if(CheckpointFile.Exists(team))Btn(screen,"RESUME SAVED WEEKEND",470,748,630,50,ResumeCheckpoint);
        Label(screen,"Independent motorsport simulation   /   UNITY "+Application.version,26,824,1120,56,18,Muted);Btn(screen,"MAIN MENU",1250,823,326,57,MainMenu);}
    void Teams(){NewPage("DRIVER & TEAM SELECT","2026 opening roster");for(int i=0;i<11;i++){int id=i;var t=rosterData.teams[i];float x=24+(i%3)*520,y=106+(i/3)*156;Btn(screen,t.name+"\n"+t.drivers[0].name+"  /  "+t.drivers[1].name,x,y,496,138,()=>{ChooseTeam(id);HQ();},team==i);}
        Btn(screen,custom==null?"＋ CREATE TEAM 12":"CUSTOM  /  "+custom.name,1064,574,496,138,()=>{if(custom==null)Creator();else{ChooseTeam(11);HQ();}},team==11);Btn(screen,"BACK",24,804,300,72,HQ);}
    InputField Entry(string prompt,string initial,float y,float x,float w){Label(screen,prompt,x,y,w,32,21,Muted);var rect=Block(screen,x,y+36,w,62,Panel2);var input=rect.gameObject.AddComponent<InputField>();input.textComponent=Label(rect,initial,35,0,1530,900,25,White);input.text=initial;return input;}
    void Creator(){NewPage("CREATE YOUR TEAM","24-car career");var n=Entry("Team name","Apex GP",110,64,700);var code=Entry("Team code","APX",224,64,700);var color=Entry("Paint hex","30B49A",338,64,700);var d1=Entry("Driver 1","A. Morgan",110,830,480);var num1=Entry("Number","2",110,1336,200);var d2=Entry("Driver 2","R. Silva",224,830,480);var num2=Entry("Number","4",224,1336,200);var error=Label(screen,"",64,495,1470,85,24,new Color(1,.55f,.4f));
        Btn(screen,"CREATE CAREER",830,610,706,82,()=>{try{var t=SeasonRoster.createCustom(tuning,n.text,code.text,color.text,d1.text,int.Parse(num1.text),d2.text,int.Parse(num2.text));standard.withCustom(t);SaveFile.SaveCustom(t);custom=t;ChooseTeam(11);Save();HQ();}catch(Exception e){error.text=e.Message;}},true);Btn(screen,"BACK",64,610,700,82,creatorReturn??(Action)Teams);}
    void Venues(){NewPage("CIRCUIT SELECT",calendar.venues.Length+" CIRCUITS");for(int i=0;i<calendar.venues.Length;i++){int j=i;float x=24+i%5*312,y=106+i/5*128;var ev=calendar.venues[i];Btn(screen,ActiveCalendar.SelectionLabel(ev),x,y,296,110,()=>{venue=j;Prepare(false);});}Btn(screen,"BACK",24,804,290,70,venueReturn??(Action)HQ);}
    void Prepare(bool careerMode,bool resetWeather=true){EndGaragePreview();DestroySessionWorld();careerRace=careerMode;track=new Track(calendar.venues[venue].key,Load<VenueData>("Tracks/"+calendar.venues[venue].key),tuning.bahrainLine);if(resetWeather)rain=track.key!="bahrain";int laps=lapMode==0?12:lapMode==1?Math.Max(12,track.laps/2):track.laps;weekend=new Weekend(track,laps,rain,roster);
        if(careerRace){for(int i=0;i<2;i++){weekend.drivers[i].setupBonus=career.setupGain(i);weekend.drivers[i].performanceBonus=career.paceGain();}for(int i=0;i<roster.teamCount();i++)if(i!=career.team)weekend.aiDevelopment[i]=career.rivalGain(i);}
        weekendFlow=new WeekendFlow(weekend);BeginCheckpoint();SaveCheckpoint();WeekendPage();}
    void WeekendPage(){NewPage("WEEKEND PREPARATION",track.name+"  /  "+weekend.laps+" LAPS");Label(screen,"STRATEGY & SETUP",24,93,850,52,25,Accent);bool notStarted=weekendFlow.Completed==0;bool setupOpen=weekendFlow.Completed<3;Btn(screen,"LENGTH: "+(lapMode==0?"12 LAPS":lapMode==1?"HALF GP":"FULL GP"),850,98,380,57,()=>{lapMode=(lapMode+1)%3;Prepare(careerRace,false);}).interactable=notStarted;Btn(screen,rain?"DYNAMIC WEATHER":"DRY RACE",1246,98,330,57,()=>{rain=!rain;Prepare(careerRace,false);}).interactable=notStarted;
        for(int d=0;d<2;d++){int seat=d;float x=24+d*786;var dr=weekend.drivers[d];Block(screen,x,172,766,546,Panel);Label(screen,roster.slotDriver(roster.playerSlot(d)).name+"  /  "+Mathf.RoundToInt(dr.confidence*100)+"% estimated setup",x+20,182,726,52,29,White);
            for(int k=0;k<5;k++){int part=k;float y=244+k*50;Label(screen,Weekend.SETUP[k]+"  "+weekend.SetupValue(d,k),x+18,y,247,46,18,Muted);Btn(screen,"−",x+275,y,58,44,()=>{weekend.tune(seat,part,-1);WeekendPage();}).interactable=setupOpen;Btn(screen,"+",x+339,y,58,44,()=>{weekend.tune(seat,part,1);WeekendPage();}).interactable=setupOpen;}
            Btn(screen,"ENGINEERING / "+dr.feedbackLaps+" TEST LAPS",x+417,500,326,46,()=>ShowEngineering(seat,false));
            Label(screen,"STOP PLAN  /  "+dr.stops+" stops  •  projected "+weekend.projectedTime(d).ToString("0")+" s",x+18,500,382,46,18,Accent);
            for(int k=0;k<=dr.stops;k++){int stint=k;float sx=x+18+k*180;Btn(screen,RaceSim.TYRES[dr.compound[k]]+"\nL"+dr.boxLap[k],sx,548,167,70,()=>{weekend.cycleTyre(seat,stint,1);WeekendPage();});}
            Btn(screen,"STOPS "+dr.stops,x+18,632,215,62,()=>{weekend.changeStops(seat,dr.stops%3+1);WeekendPage();});Btn(screen,"AUTO PIT "+(dr.autoBox?"ON":"OFF"),x+248,632,240,62,()=>{dr.autoBox=!dr.autoBox;WeekendPage();});Btn(screen,"FUEL "+dr.fuelMargin.ToString("+0.0;-0.0"),x+503,632,242,62,()=>{dr.fuelMargin=dr.fuelMargin>=3.5f?-.5f:dr.fuelMargin+.5f;WeekendPage();});
        }
        AttachGaragePreview();
        Btn(screen,"HQ",24,748,210,80,HQ).interactable=notStarted;
        Label(screen,string.Join("   /   ",WeekendFlow.Names.Select((name,i)=>(i<weekendFlow.Completed?"✓ ":i==weekendFlow.Completed?"› ":"")+name)),255,746,770,80,23,Muted);
        if(weekendFlow.RaceReady)Btn(screen,"VIEW FINAL GRID",1050,748,526,80,Qualifying,true);
        else {
            Btn(screen,"MANAGE "+WeekendFlow.Names[weekendFlow.Completed],1050,748,260,80,OpenManagedSession,true);
            Btn(screen,"SIMULATE "+WeekendFlow.Names[weekendFlow.Completed],1322,748,254,80,SimulateSession);
        }
        Label(screen,notStarted?"FULL NON-SPRINT WEEKEND  •  Choose race length before FP1":setupOpen?"Setup remains adjustable until qualifying. Complete practice runs for driver feedback.":"Qualifying setup locked. Race strategy remains adjustable.",24,836,1552,46,20,Muted);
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
        managedClock=Label(screen,"",18,12,1080,41,18,White);
        sessionTower=BuildTower(16,54,BroadcastHudLayout.TowerWidth,WeekendFlow.Names[a.index]+" / TIMING",row=>{var ids=a.Ranked();int rank=row;if(rank<ids.Length){managedFocus=ids[rank];UpdateManagedWorld();}},null,out sessionTowerFooter,out sessionTowerTitle);
        // Small timing-only overview, an unobstructed view by default.
        var mapPanel=Block(screen,1380,65,202,126,new Color(.035f,.052f,.075f,.58f));compactMapRoot=mapPanel.gameObject;
        var map=Rect(mapPanel,"Live circuit map",50,60,1500,780);managedMap=map.gameObject.AddComponent<SessionTrackGraphic>();managedMap.raycastTarget=false;managedMap.Bind(a);
        BuildRadio();CompactControls(sessionWorld,()=>managedSpeed,rate=>{managedSpeed=rate;RefreshManaged();},new[]{0,1,4,16,64},false);
        managedDrivers=new Text[2];managedTyre=new Text[2];managedProgram=new Text[2];managedPace=new Text[2];
        managedRelease=new Button[2];managedBox=new Button[2];managedTyreBtn=new Button[2];managedProgramBtn=new Button[2];managedPaceBtn=new Button[2];managedSetupBtn=new Button[2];
        for(int i=0;i<2;i++){
            int iCaptured=i;int id=roster.playerSlot(i);float x=i==0?16:1212;
            var p=Block(screen,x,654,372,160,new Color(.035f,.044f,.060f,.83f));Skin(p.GetComponent<Image>());managementPanels[i]=p.gameObject;
            managedDrivers[i]=Label(p,"",35,12,1530,250,19,White);
            managedTyreBtn[i]=HudButton(p,"TYRE",25,280,370,245,()=>OpenSessionCommand(iCaptured,0),false,15);
            managedProgramBtn[i]=HudButton(p,"RUN",415,280,370,245,()=>OpenSessionCommand(iCaptured,1),false,15);
            managedPaceBtn[i]=HudButton(p,"PACE",805,280,370,245,()=>OpenSessionCommand(iCaptured,2),false,15);
            managedSetupBtn[i]=HudButton(p,"SETUP",1195,280,380,245,()=>{PauseCurrent();ShowEngineering(iCaptured,true);},false,15);
            managedRelease[i]=HudButton(p,"SEND OUT",35,555,750,290,()=>{if(a.Release(id)){managedFocus=id;UpdateManagedWorld();CompactRadio(roster.slotDriver(id).name+" / leave the garage","PIT WALL",true);}RefreshManaged();},true);
            managedBox[i]=HudButton(p,"BOX",815,555,750,290,()=>{if(a.Box(id))CompactRadio(roster.slotDriver(id).name+" / box this lap","TEAM RADIO",true);RefreshManaged();});
            managedTyre[i]=ButtonText(managedTyreBtn[i]);managedProgram[i]=ButtonText(managedProgramBtn[i]);managedPace[i]=ButtonText(managedPaceBtn[i]);
            DriverTab(i,TimingDisplay.Code(roster.slotDriver(id).name)+"  •  SETUP");
        }
        managedContinue=HudButton(screen,"NEXT SESSION",635,839,330,48,()=>{
            if(a.Finished)ShowSessionResults(a);
        },true);
        cam.enabled=true;UpdateManagedWorld();RefreshManaged();ApplyCompactHud();
    }
    void OpenSessionCommand(int seat,int mode){
        var a=weekendFlow.Active;int id=roster.playerSlot(seat);var c=a.cars[id];
        string[] choices=mode==0?RaceSim.TYRES:mode==1?new[]{"1 LAP","3 LAPS","5 LAPS"}:new[]{"CONSERVE","BALANCED","PUSH"};
        int current=mode==0?c.tyre:mode==1?(c.program-1)/2:c.pace;
        float h=choices.Length*45+38,x=seat==0?220:1310;
        var panel=HudPopup(new[]{"TYRE COMPOUND","RUN LENGTH","PACE"}[mode],x,640-h,274,h);
        for(int k=0;k<choices.Length;k++){
            int choice=k;var b=HudButton(panel,choices[k],35,(25+k*45)*H/h,1530,42*H/h,()=>{
                if(mode==2){if(a.SetPace(id,choice))CompactRadio(roster.slotDriver(id).name+" / pace "+choices[choice],"TEAM RADIO",true);}
                else a.Configure(id,mode==0?choice:c.tyre,mode==1?choice*2+1:c.program,c.pace);
                CloseHudPopup();RefreshManaged();
            },current==k,17);
        }
    }
    void RefreshManaged(){
        var a=weekendFlow.Active;if(a==null||managedClock==null)return;
        managedClock.text=WeekendFlow.Names[a.index]+"  •  "+(a.Finished?"FLAG":FormatClock(a.Remaining))+"  /  "+a.TrackTemperature.ToString("0")+"°C  •  WET "+(a.Wetness*100).ToString("0")+"%";
        RefreshCompactControls(managedSpeed);
        if(radioRoot)radioRoot.SetActive(Time.unscaledTime<radioUntil);
        RefreshSessionTower(a);
        for(int i=0;i<2;i++){
            int id=roster.playerSlot(i);var c=a.cars[id];bool garage=c.phase==WeekendFlow.Phase.Garage&&a.Remaining>0;
            managedDrivers[i].text=roster.slotDriver(id).name+"   /   "+SessionPhase(c)+"\nBEST "+FormatLap(c.best)+"   •   "+c.laps+" LAPS     "+c.wear.ToString("0")+"%";
            managedTyre[i].text=RaceSim.TYRES[c.tyre];managedProgram[i].text=a.IsQualifying?"1 LAP":c.program+" LAPS";managedPace[i].text=(new[]{"SAVE","NORMAL","PUSH"})[c.pace];
            SetDriverChip(i,TimingDisplay.Code(roster.slotDriver(id).name)+"   •   "+SessionPhase(c),RaceSim.TYRE_LETTERS[c.tyre]+" "+c.wear.ToString("0")+"%  /  "+c.laps+" LAPS",c.wear,0,c.tyre);
            managedRelease[i].interactable=garage&&c.SetupWork<=0;
            ButtonText(managedRelease[i]).text=c.SetupWork>0?"WORK "+Mathf.CeilToInt(c.SetupWork)+"s":"SEND OUT";
            managedSetupBtn[i].interactable=garage&&!a.IsQualifying;managedBox[i].interactable=c.phase==WeekendFlow.Phase.PitOut||c.phase==WeekendFlow.Phase.OutLap||c.phase==WeekendFlow.Phase.FlyingLap;
            managedTyreBtn[i].interactable=garage;managedProgramBtn[i].interactable=garage&&!a.IsQualifying;managedPaceBtn[i].interactable=!a.Finished&&c.phase!=WeekendFlow.Phase.Eliminated;
        }
        managedContinue.interactable=a.Finished;managedContinue.gameObject.SetActive(a.Finished);
        ButtonText(managedContinue).text=a.index==5?"FINAL GRID":"CONTINUE";
        if(managedMap)managedMap.SetVerticesDirty();
    }
    void Qualifying(){NewPage("FINAL STARTING GRID",track.name+"  /  GRID PENALTIES APPLIED");for(int i=0;i<weekend.grid.Length;i++){int id=weekend.grid[i];float x=24+i/12*786,y=108+i%12*54;Block(screen,x,y,766,49,roster.isPlayer(id)?Panel2:Panel);Label(screen,(i+1).ToString("00")+"  "+roster.slotDriver(id).name,x+12,y,470,49,23,White);Label(screen,weekend.gridPenalties[id]>0?"-"+weekend.gridPenalties[id]+" GRID  "+FormatLap(weekend.qualifying[id]):FormatLap(weekend.qualifying[id]),x+455,y,290,49,weekend.gridPenalties[id]>0?19:23,weekend.gridPenalties[id]>0?new Color(1f,.72f,.26f):Muted,TextAnchor.MiddleRight);}Btn(screen,"SETUP",24,790,280,78,WeekendPage);Btn(screen,"SIMULATE RACE",714,790,324,78,StartHeadlessRace);Btn(screen,"START RACE",1050,790,526,78,StartRace,true);}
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
        var sim=new RaceSim(track,weekend.laps,weekend.drivers[0].compound[0],weekend.drivers[1].compound[0],rain,27+venue+(careerRace?career.year*31+career.round*11:0),roster);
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
        sessionText=Label(screen,"",16,8,580,42,16,White);
        weatherText=Label(screen,"",860,10,328,40,15,White,TextAnchor.MiddleRight);
        BuildRaceTower();BuildLiveRaceMap();
        driverRead=new Text[2];raceModeText=new Text[2,5];
        for(int i=0;i<2;i++){
            int seat=i;float x=i==0?16:1212;var c=race.cars[roster.playerSlot(i)];
            var p=Block(screen,x,638,372,176,new Color(.035f,.044f,.060f,.83f));Skin(p.GetComponent<Image>());managementPanels[i]=p.gameObject;
            Block(p,0,0,12,H,TeamTint(roster.slotTeam(c.id/2).color));
            Label(p,roster.slotDriver(c.id).name+"  #"+roster.slotDriver(c.id).number,44,18,1480,160,17,White);
            driverRead[i]=Label(p,"",44,185,1500,194,15,White);
            for(int k=0;k<5;k++){
                int mode=k;float col=k<3?38+k*520:38+(k-3)*780;float y=k<3?403:654;float width=k<3?494:752;
                var b=HudButton(p,"",col,y,width,220,()=>OpenRaceCommand(seat,mode),false,14);
                raceModeText[i,k]=ButtonText(b);
            }
            DriverTab(seat,TimingDisplay.Code(roster.slotDriver(c.id).name));
        }
        BuildRadio();BuildFastest();BuildCommentary();
        profileText=Label(screen,"",226,54,840,28,15,White);profileText.gameObject.SetActive(profilerVisible);
        CompactControls(world,()=>speed,r=>speed=r,new[]{0,1,2,4,16},true);RefreshRace();ApplyCompactHud();
    }
    Text[,] raceModeText;
    void OpenRaceCommand(int seat,int mode){
        var c=race.cars[roster.playerSlot(seat)];
        if(mode==4){OpenPitPlan(seat);return;}
        string[] choices=mode==0?new[]{"Conserve","Light","Standard","Push","Attack"}:mode==1?new[]{"Harvest","Neutral","Deploy"}:mode==2?new[]{"Conserve","Balanced","Push"}:RaceSim.TYRES;
        int current=mode==0?c.pace:mode==1?c.energyMode:mode==2?c.fuelMode:c.nextTyre;
        string title=new[]{"PACE","ERS","FUEL","NEXT TYRE"}[mode];float height=choices.Length*37+38;
        float x=seat==0?220:1310;var p=HudPopup(title,x,660-height,274,height);
        Label(p,title,35,0,1530,31*H/height,15,Muted,TextAnchor.MiddleCenter);
        for(int k=0;k<choices.Length;k++){
            int choice=k;var b=HudButton(p,choices[k],40,(33+k*37)*H/height,1520,33*H/height,()=>{race.SetDriverCommand(c.id,mode,choice);CloseHudPopup();RefreshRace();},current==k,15);
            if(mode==3)b.interactable=c.tyreStock[k]>0;
        }
    }
    void ConfirmQuit(){PauseCurrent();}
    void RefreshRace(){
        if(race==null||sessionText==null)return;
        sessionText.text=race.control.label();
        weatherText.text=race.trackTemp.ToString("0")+"°C  /  WET "+(race.wetness*100).ToString("0")+"%";
        TickRaceMessages();RefreshRaceTower();RefreshCompactControls(speed);RefreshLiveRaceMap();
        for(int i=0;i<2;i++){
            var c=race.cars[roster.playerSlot(i)];
            driverRead[i].text="P"+race.rank(c.id)+"   "+RaceSim.TYRE_LETTERS[c.tyre]+" "+c.wear.ToString("0")+"%   •   ERS "+c.energy.ToString("0")+"%   •   "+race.fuelDelta(c).ToString("+0.0;-0.0")+" L";
            SetDriverChip(i,"P"+race.rank(c.id)+"   "+TimingDisplay.Code(roster.slotDriver(c.id).name)+(c.pit>0?"   BOX":""),RaceSim.TYRE_LETTERS[c.tyre]+" "+c.wear.ToString("0")+"%   •   ERS "+c.energy.ToString("0")+"%   •   "+race.fuelDelta(c).ToString("+0.0;-0.0"),c.wear,c.energy,c.tyre);
            raceModeText[i,0].text="PACE  "+RaceSim.PACE[c.pace];raceModeText[i,1].text="ERS  "+RaceSim.ENERGY[c.energyMode];raceModeText[i,2].text="FUEL  "+RaceSim.FUEL[c.fuelMode];
            raceModeText[i,3].text="NEXT  "+RaceSim.TYRES[c.nextTyre];raceModeText[i,4].text=c.pit==1?"CANCEL BOX":c.pit>=2?"IN PIT":"BOX";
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
    void Update(){if(safe==null)return;TickCheckpoint();if(previousWidth!=Screen.width||previousHeight!=Screen.height||lastSafeArea!=Screen.safeArea)Fit();float dt=Time.unscaledDeltaTime;if(race==null&&managedClock==null)TickUpdateChannel(dt);frameMs[frameCursor]=dt*1000;frameCursor=(frameCursor+1)%frameMs.Length;frameCount=Math.Min(frameCount+1,frameMs.Length);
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
        if(careerRace&&!saveLocked){int[] order=race.order.Select(id=>roster.sourceDriverIndex(id)).ToArray();bool[] classified=new bool[roster.carCount()];foreach(var c in race.cars)classified[roster.sourceDriverIndex(c.id)]=c.finish>0&&!c.retired;if(career.record(career.round,order,classified))Save();}
        if(!careerRace||!saveLocked)try{CheckpointFile.Complete(team);}catch(Exception e){Debug.LogWarning(e.Message);}
        Results();
    }
    void Results(){NewPage("FINAL CLASSIFICATION",track.name+"  /  CHEQUERED FLAG");for(int i=0;i<race.order.Length;i++){var c=race.cars[race.order[i]];float x=24+i/12*786,y=106+i%12*54;Block(screen,x,y,766,49,race.isPlayer(c.id)?Panel2:Panel);Label(screen,(i+1).ToString("00")+"   "+race.driverName(c.id),x+12,y,465,49,23,White);Label(screen,c.retired?"DNF":c.stops+" stops  /  "+c.best.ToString("0.000")+" best",x+475,y,275,49,20,Muted,TextAnchor.MiddleRight);}Btn(screen,"RETURN TO HQ",960,790,616,82,()=>{EndWorld();HQ();},true);}
    void EndWorld(){checkpointEnabled=false;DestroySessionWorld();race=null;formation=null;lightTime=-1;introTime=-1;if(world){world.FreezePresentation();world.gameObject.SetActive(false);Destroy(world.gameObject);}world=null;cam.enabled=false;}
    void Standings(){NewPage("CHAMPIONSHIP",career.year+"  /  "+career.round+" ROUNDS");var a=career.driverOrder();for(int i=0;i<a.Length;i++){int id=a[i];float x=24+i/12*786,y=106+i%12*54;Block(screen,x,y,766,49,id/2==team?Panel2:Panel);Label(screen,(i+1).ToString("00")+"   "+roster.sourceDriver(id).name,x+12,y,475,49,23,White);Label(screen,career.driverPoints[id]+" pts",x+485,y,265,49,22,Muted,TextAnchor.MiddleRight);}Btn(screen,"BACK",24,790,300,80,HQ);}
    void Development(){NewPage("DEVELOPMENT","Design and manufacturing");for(int i=0;i<Career.PARTS.Length;i++){int k=i;float y=120+i*135;Label(screen,Career.PARTS[i]+"    LEVEL "+career.parts[i]+"   /   "+career.cost(i).ToString("0.0")+" M",28,y,1030,90,31,White);Btn(screen,"COMMISSION",1090,y,480,90,()=>{if(career.design(k))Save();Development();});}Label(screen,career.news,28,690,1500,64,23,Muted);Btn(screen,"HQ",28,790,300,80,HQ);}
    void Personnel(){NewPage("PERSONNEL & FACILITIES","Performance operations");for(int i=0;i<3;i++){int k=i;float y=118+i*112;Label(screen,Career.FACILITIES[i]+"    LEVEL "+career.facilities[i]+"   /   "+career.facilityCost(i)+" M",28,y,1040,80,27,White);Btn(screen,"UPGRADE",1090,y,480,80,()=>{if(career.upgrade(k))Save();Personnel();});}Label(screen,"Engineering level "+career.staff,28,472,900,64,28,White);Btn(screen,"UPGRADE STAFF",1090,466,480,80,()=>{if(career.hire())Save();Personnel();});for(int d=0;d<2;d++){int k=d;Btn(screen,"COACH "+roster.slotDriver(roster.playerSlot(d)).name,28+d*780,580,750,82,()=>{if(career.coach(k))Save();Personnel();});}Btn(screen,"HQ",28,790,300,80,HQ);}
    void Finance(){NewPage("COMMERCIAL","Team budget");Label(screen,"Remaining "+career.balance.ToString("0.0")+" M   /   Spending "+career.spent.ToString("0.0")+" M",28,102,1520,92,34,White);for(int i=1;i<Career.SPONSORS.Length;i++){int j=i;float y=230+(i-1)*130;Label(screen,Career.SPONSORS[i]+(career.sponsor==i?"  •  ACTIVE":""),28,y,1040,90,30,White);Btn(screen,"SIGN",1090,y,480,90,()=>{if(career.sign(j))Save();Finance();});}Btn(screen,"HQ",28,790,300,80,HQ);}
    void Quality(int q){quality=q;QualitySettings.antiAliasing=q==2?4:2;QualitySettings.lodBias=q==2?3f:q==1?2f:1.3f;QualitySettings.anisotropicFiltering=q==0?AnisotropicFiltering.Enable:AnisotropicFiltering.ForceEnable;QualitySettings.pixelLightCount=q==2?3:q==1?2:1;QualitySettings.maximumLODLevel=0;QualitySettings.shadowDistance=q==0?65:q==1?105:150;QualitySettings.shadows=q==0?ShadowQuality.HardOnly:ShadowQuality.All;QualitySettings.shadowResolution=q==2?ShadowResolution.VeryHigh:q==1?ShadowResolution.High:ShadowResolution.Medium;QualitySettings.shadowProjection=ShadowProjection.StableFit;QualitySettings.shadowCascades=q==0?0:2;Application.targetFrameRate=PlayerPrefs.GetInt("fps",60)==30?30:60;PlayerPrefs.SetInt("quality",q);}
    void Settings(){
        NewPage("SETTINGS","DISPLAY  /  GAMEPLAY  /  UPDATES");
        Block(screen,28,112,1544,217,Panel);Label(screen,"GRAPHICS QUALITY",48,124,1492,48,27,White);
        string[] names={"BALANCED","HIGH","ULTRA"};for(int i=0;i<3;i++){int q=i;Btn(screen,names[q],48+i*507,185,491,92,()=>{Quality(q);Settings();},quality==q);}
        Block(screen,28,348,750,328,Panel);Label(screen,"DISPLAY & TELEMETRY",48,360,710,48,26,White);
        Btn(screen,profilerVisible?"PROFILER ON":"PROFILER OFF",48,426,706,64,()=>{profilerVisible=!profilerVisible;PlayerPrefs.SetInt("showProfiler",profilerVisible?1:0);Settings();});
        Btn(screen,"30 FPS",48,514,344,64,()=>{Application.targetFrameRate=30;PlayerPrefs.SetInt("fps",30);Settings();},Application.targetFrameRate==30);
        Btn(screen,"60 FPS",409,514,345,64,()=>{Application.targetFrameRate=60;PlayerPrefs.SetInt("fps",60);Settings();},Application.targetFrameRate==60);
        Btn(screen,PlayerPrefs.GetInt("engineAudio",1)==1?"ENGINE AUDIO ON":"ENGINE AUDIO OFF",48,590,706,64,()=>{PlayerPrefs.SetInt("engineAudio",1-PlayerPrefs.GetInt("engineAudio",1));Settings();});
        Block(screen,798,348,774,328,Panel);Label(screen,"GAME & RELEASE CHANNEL",820,360,730,48,26,White);
        Label(screen,"Version "+Application.version+"   /   "+(ChannelConnected()?"Private channel connected":"Private channel not connected"),820,417,730,53,23,Muted);
        Btn(screen,"ONLINE UPDATE   ›",820,486,730,70,UpdateSettings,true);
        Btn(screen,"SOUND PACK   ›",820,572,355,63,SoundPackSettings);
        Btn(screen,"CREDITS   ›",1190,572,360,63,TitleCredits);
        Btn(screen,"RACE REALISM   ›",820,690,350,65,RealismSettings);
        Btn(screen,PlayerPrefs.GetInt("commentaryVoice",0)==1?"DEVICE SPEECH ON":"DEVICE SPEECH OFF",1185,690,365,65,()=>{PlayerPrefs.SetInt("commentaryVoice",1-PlayerPrefs.GetInt("commentaryVoice",0));PlayerPrefs.Save();Settings();});
        Btn(screen,"BACK",28,790,300,80,settingsReturn??(Action)HQ);
    }
}
}
