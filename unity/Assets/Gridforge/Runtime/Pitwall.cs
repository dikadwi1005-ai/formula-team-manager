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
    int venue,team=3,lapMode=0,speed=1,page,quality=1;bool rain=true,careerRace,saveLocked,recorded,profilerVisible=true,startingRace;float accum,hudTime,lastFrame;string status="";
    Text sessionText,weatherText,radioText,profileText,cameraText;Text[] timing,driverRead;Image[] timingColor;
    Text managedClock;Text[] managedRows,managedTimes,managedLaps,managedStates,managedDrivers,managedTyre,managedProgram,managedPace;Button[] managedRelease,managedBox,managedTyreBtn,managedProgramBtn,managedPaceBtn;Button managedContinue;Button[] managedSpeedButtons;SessionTrackGraphic managedMap;
    int managedSpeed=1;float managedAccum,managedRefresh;Text formationText,lightsText;Image[] startLight;float lightTime=-1;
    readonly float[] frameMs=new float[600],scratch=new float[600];int frameCount,frameCursor;float simMs;int previousWidth,previousHeight;
    void Start(){try{
        Screen.fullScreen=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;Screen.sleepTimeout=SleepTimeout.NeverSleep;
        rosterData=Load<RosterData>("season-2026");tuning=Load<GridTuning>("grid-tuning");calendar=Load<CalendarData>("calendar");standard=new SeasonRoster(rosterData.teams,3,tuning);custom=SaveFile.ReadCustom();if(custom!=null)standard.withCustom(custom);
        font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");if(!font)throw new InvalidOperationException("Font unavailable");
        cam=new GameObject("Broadcast camera").AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Ink;cam.enabled=false;
        var eventObj=new GameObject("Touch input");eventObj.AddComponent<EventSystem>();eventObj.AddComponent<StandaloneInputModule>();
        var canvasObj=new GameObject("Pitwall UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=canvasObj.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;var scaler=canvasObj.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;scaler.scaleFactor=1f;
        fullRoot=Rect(canvasObj.transform,"Full display",0,0,W,H);fullBackdrop=Block(fullRoot,0,0,W,H,Ink).gameObject;fullBackdrop.GetComponent<Image>().raycastTarget=false;safe=Rect(fullRoot,"Touch safe area",0,0,W,H);Fit();ChooseTeam(Mathf.Clamp(PlayerPrefs.GetInt("team",3),0,custom==null?10:11));Quality(Mathf.Clamp(PlayerPrefs.GetInt("quality",1),0,2));MainMenu();
    }catch(Exception e){Debug.LogException(e);status=e.Message;if(safe!=null){NewPage("IMPORT ERROR","Check asset preparation");Label(screen,status,60,140,1480,120,28,White);}}}
    T Load<T>(string n){var asset=Resources.Load<TextAsset>("Gridforge/"+n);if(!asset)throw new InvalidOperationException("Missing packaged data "+n);return JsonUtility.FromJson<T>(asset.text);}
    void Fit(){if(safe==null)return;var a=Screen.safeArea;var b=SafeLayout.Bounds(Screen.width,Screen.height,a.x,a.y,a.width,a.height);
        safe.anchorMin=new Vector2(b[0],b[1]);safe.anchorMax=new Vector2(b[2],b[3]);safe.offsetMin=safe.offsetMax=Vector2.zero;
        previousWidth=Screen.width;previousHeight=Screen.height;lastSafeArea=a;var scaler=fullRoot.GetComponentInParent<CanvasScaler>();if(scaler)scaler.scaleFactor=Mathf.Max(.1f,(b[3]-b[1])*Screen.height/H);
        foreach(var glass in safe.GetComponentsInChildren<MenuGlassGraphic>(true))glass.SetVerticesDirty();
    }
    RectTransform Rect(Transform parent,string name,float x,float y,float w,float h){var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rt.SetParent(parent,false);rt.anchorMin=new Vector2(x/W,1-(y+h)/H);rt.anchorMax=new Vector2((x+w)/W,1-y/H);rt.offsetMin=rt.offsetMax=Vector2.zero;return rt;}
    // All layout coordinates are normalized against the safe-area canvas, including nested controls via a virtual 1600x900 child space.
    RectTransform Block(Transform p,float x,float y,float w,float h,Color c){var rt=Rect(p,"Panel",x,y,w,h);rt.gameObject.AddComponent<Image>().color=c;return rt;}
    Text Label(Transform p,string value,float x,float y,float w,float h,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft){var rt=Rect(p,"Text",x,y,w,h);var t=rt.gameObject.AddComponent<Text>();t.font=font;t.text=value;t.fontSize=size;t.color=c;t.alignment=align;t.verticalOverflow=VerticalWrapMode.Truncate;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.raycastTarget=false;return t;}
    Button Btn(Transform p,string value,float x,float y,float w,float h,Action action,bool active=false){var rt=Block(p,x,y,w,h,active?Accent:Panel2);var btn=rt.gameObject.AddComponent<Button>();var colors=btn.colors;colors.highlightedColor=new Color(.75f,.85f,.9f);colors.pressedColor=new Color(.58f,.72f,.75f);btn.colors=colors;btn.targetGraphic=rt.GetComponent<Image>();Label(rt,value,50,0,1500,900,21,active?Ink:White,TextAnchor.MiddleCenter);btn.onClick.AddListener(()=>action());return btn;}
    void NewPage(string name,string sub,bool racePage=false){CloseMainMenu();if(fullBackdrop)fullBackdrop.SetActive(!racePage);if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}screen=Rect(safe,name,0,0,W,H);if(!racePage)Block(screen,0,0,W,H,Ink);Block(screen,0,0,W,83,Ink);Label(screen,"GRIDFORGE  /  "+name,28,3,850,72,27,White);Label(screen,sub,875,3,700,72,20,Muted,TextAnchor.MiddleRight);}
    void ChooseTeam(int id){team=id;roster=id==11?standard.withCustom(custom):standard.standard(id);PlayerPrefs.SetInt("team",id);PlayerPrefs.Save();saveLocked=false;try{career=SaveFile.Load(roster,calendar.venues.Length);status="";}catch(Exception e){career=new Career(roster,calendar.venues.Length);saveLocked=true;status="SAVE LOCKED — original retained: "+e.Message;}venue=Mathf.Min(career.round,calendar.venues.Length-1);}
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
        Label(screen,"Independent motorsport simulation   /   UNITY 0.6.13",26,824,1120,56,18,Muted);Btn(screen,"MAIN MENU",1250,823,326,57,MainMenu);}
    void Teams(){NewPage("DRIVER & TEAM SELECT","2026 opening roster");for(int i=0;i<11;i++){int id=i;var t=rosterData.teams[i];float x=24+(i%3)*520,y=106+(i/3)*156;Btn(screen,t.name+"\n"+t.drivers[0].name+"  /  "+t.drivers[1].name,x,y,496,138,()=>{ChooseTeam(id);HQ();},team==i);}
        Btn(screen,custom==null?"＋ CREATE TEAM 12":"CUSTOM  /  "+custom.name,1064,574,496,138,()=>{if(custom==null)Creator();else{ChooseTeam(11);HQ();}},team==11);Btn(screen,"BACK",24,804,300,72,HQ);}
    InputField Entry(string prompt,string initial,float y,float x,float w){Label(screen,prompt,x,y,w,32,21,Muted);var rect=Block(screen,x,y+36,w,62,Panel2);var input=rect.gameObject.AddComponent<InputField>();input.textComponent=Label(rect,initial,35,0,1530,900,25,White);input.text=initial;return input;}
    void Creator(){NewPage("CREATE YOUR TEAM","24-car career");var n=Entry("Team name","Apex GP",110,64,700);var code=Entry("Team code","APX",224,64,700);var color=Entry("Paint hex","30B49A",338,64,700);var d1=Entry("Driver 1","A. Morgan",110,830,480);var num1=Entry("Number","2",110,1336,200);var d2=Entry("Driver 2","R. Silva",224,830,480);var num2=Entry("Number","4",224,1336,200);var error=Label(screen,"",64,495,1470,85,24,new Color(1,.55f,.4f));
        Btn(screen,"CREATE CAREER",830,610,706,82,()=>{try{var t=SeasonRoster.createCustom(tuning,n.text,code.text,color.text,d1.text,int.Parse(num1.text),d2.text,int.Parse(num2.text));standard.withCustom(t);SaveFile.SaveCustom(t);custom=t;ChooseTeam(11);Save();HQ();}catch(Exception e){error.text=e.Message;}},true);Btn(screen,"BACK",64,610,700,82,creatorReturn??(Action)Teams);}
    void Venues(){NewPage("CIRCUIT SELECT",calendar.venues.Length+" CIRCUITS");for(int i=0;i<calendar.venues.Length;i++){int j=i;float x=24+i%5*312,y=106+i/5*128;var ev=calendar.venues[i];Btn(screen,ActiveCalendar.SelectionLabel(ev),x,y,296,110,()=>{venue=j;Prepare(false);});}Btn(screen,"BACK",24,804,290,70,venueReturn??(Action)HQ);}
    void Prepare(bool careerMode,bool resetWeather=true){DestroySessionWorld();careerRace=careerMode;track=new Track(calendar.venues[venue].key,Load<VenueData>("Tracks/"+calendar.venues[venue].key),tuning.bahrainLine);if(resetWeather)rain=track.key!="bahrain";int laps=lapMode==0?12:lapMode==1?Math.Max(12,track.laps/2):track.laps;weekend=new Weekend(track,laps,rain,roster);
        if(careerRace)for(int i=0;i<2;i++){weekend.drivers[i].setupBonus=career.setupGain(i);weekend.drivers[i].performanceBonus=career.paceGain();}
        weekendFlow=new WeekendFlow(weekend);WeekendPage();}
    void WeekendPage(){NewPage("WEEKEND PREPARATION",track.name+"  /  "+weekend.laps+" LAPS");Label(screen,"STRATEGY & SETUP",24,93,850,52,25,Accent);bool notStarted=weekendFlow.Completed==0;bool setupOpen=weekendFlow.Completed<=3;Btn(screen,"LENGTH: "+(lapMode==0?"12 LAPS":lapMode==1?"HALF GP":"FULL GP"),850,98,380,57,()=>{lapMode=(lapMode+1)%3;Prepare(careerRace,false);}).interactable=notStarted;Btn(screen,rain?"DYNAMIC WEATHER":"DRY RACE",1246,98,330,57,()=>{rain=!rain;Prepare(careerRace,false);}).interactable=notStarted;
        for(int d=0;d<2;d++){int seat=d;float x=24+d*786;var dr=weekend.drivers[d];Block(screen,x,172,766,546,Panel);Label(screen,roster.slotDriver(roster.playerSlot(d)).name+"  /  "+Mathf.RoundToInt(weekend.confidence(d)*100)+"% setup",x+20,182,726,52,29,White);
            for(int k=0;k<5;k++){int part=k;float y=244+k*50;Label(screen,Weekend.SETUP[k]+"  "+dr.setup[k]+"  · "+weekend.feedback(d,k),x+18,y,470,46,19,Muted);Btn(screen,"−",x+490,y,112,44,()=>{weekend.tune(seat,part,-1);WeekendPage();}).interactable=setupOpen;Btn(screen,"+",x+616,y,112,44,()=>{weekend.tune(seat,part,1);WeekendPage();}).interactable=setupOpen;}
            Label(screen,"STOP PLAN  /  "+dr.stops+" stops  •  projected "+weekend.projectedTime(d).ToString("0")+" s",x+18,498,730,46,20,Accent);
            for(int k=0;k<=dr.stops;k++){int stint=k;float sx=x+18+k*180;Btn(screen,RaceSim.TYRES[dr.compound[k]]+"\nL"+dr.boxLap[k],sx,548,167,70,()=>{weekend.cycleTyre(seat,stint,1);WeekendPage();});}
            Btn(screen,"STOPS "+dr.stops,x+18,632,215,62,()=>{weekend.changeStops(seat,dr.stops%3+1);WeekendPage();});Btn(screen,"AUTO PIT "+(dr.autoBox?"ON":"OFF"),x+248,632,240,62,()=>{dr.autoBox=!dr.autoBox;WeekendPage();});Btn(screen,"FUEL "+dr.fuelMargin.ToString("+0.0;-0.0"),x+503,632,242,62,()=>{dr.fuelMargin=dr.fuelMargin>=3.5f?-.5f:dr.fuelMargin+.5f;WeekendPage();});
        }
        Btn(screen,"HQ",24,748,210,80,HQ).interactable=notStarted;
        Label(screen,string.Join("   /   ",WeekendFlow.Names.Select((name,i)=>(i<weekendFlow.Completed?"✓ ":i==weekendFlow.Completed?"› ":"")+name)),255,746,770,80,23,Muted);
        if(weekendFlow.RaceReady)Btn(screen,"VIEW FINAL GRID",1050,748,526,80,Qualifying,true);
        else Btn(screen,"MANAGE "+WeekendFlow.Names[weekendFlow.Completed],1050,748,526,80,()=>{OpenManagedSession();},true);
        Label(screen,notStarted?"FULL NON-SPRINT WEEKEND  •  Choose race length before FP1":setupOpen?"Setup remains adjustable until Q1 begins.":"Qualifying setup locked. Race strategy remains adjustable.",24,836,1552,46,20,Muted);
    }
    static string FormatLap(float t)=>float.IsInfinity(t)||t<=0?"—":((int)(t/60)).ToString()+":"+(t%60).ToString("00.000",CultureInfo.InvariantCulture);
    static string FormatClock(int t)=>(t/60).ToString("00")+":"+(t%60).ToString("00");
    string SessionPhase(WeekendFlow.Car c){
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
        sessionWorld=pending;sessionWorld.SetSnapshotDuration(WeekendFlow.Session.Step);sessionWorld.SetDaylight(weekendFlow.Active.IsDaylight);ManagedSessionPage();
    }
    void UpdateManagedWorld(){
        if(!sessionWorld||!sessionWorld.Ready||sessionPresentation==null||weekendFlow.Active==null)return;
        var a=weekendFlow.Active;sessionPresentation.Sync(a);
        for(int i=0;i<sessionPresentation.visible.Length;i++)sessionWorld.SetCarVisible(i,sessionPresentation.visible[i]);
        managedCameraFocus=sessionPresentation.VisibleFocus(managedFocus,managedCameraFocus);sessionWorld.Focus(managedCameraFocus);
        sessionWorld.UpdateWorld(Mathf.Clamp01(managedAccum/WeekendFlow.Session.Step));
    }
    void ManagedSessionPage(){
        var a=weekendFlow.Active;managedSpeed=1;managedAccum=managedRefresh=0;managedPage=0;
        NewPage(WeekendFlow.Names[a.index]+"  /  PITWALL",track.name+"  ·  "+(a.IsQualifying?"QUALIFYING":"FREE PRACTICE"),true);
        managedClock=Label(screen,"",24,87,642,66,22,White);
        Block(screen,18,153,367,565,new Color(.035f,.052f,.075f,.90f));
        Label(screen,"TIMING",31,160,335,32,23,Accent);Label(screen,"DRIVER",30,197,154,24,15,Muted);Label(screen,"BEST",192,197,82,24,15,Muted);Label(screen,"STATUS",276,197,96,24,15,Muted,TextAnchor.MiddleRight);
        int rows=12;managedRows=new Text[rows];managedTimes=new Text[rows];managedLaps=new Text[rows];managedStates=new Text[rows];
        for(int i=0;i<rows;i++){
            int row=i;float y=226+i*36;if(i%2==0)Block(screen,26,y,350,34,new Color(.095f,.135f,.181f,.72f));
            managedRows[i]=Label(screen,"",33,y,160,34,16,White);managedTimes[i]=Label(screen,"",193,y,82,34,16,White,TextAnchor.MiddleRight);managedStates[i]=Label(screen,"",278,y,93,34,14,Muted,TextAnchor.MiddleRight);managedLaps[i]=null;
            var hit=Rect(screen,"Focus timed driver",26,y,350,34);var img=hit.gameObject.AddComponent<Image>();img.color=new Color(0,0,0,0);var btn=hit.gameObject.AddComponent<Button>();btn.targetGraphic=img;
            btn.onClick.AddListener(()=>{var ids=a.Ranked();int rank=managedPage*rows+row;if(rank<ids.Length){managedFocus=ids[rank];UpdateManagedWorld();}});
        }
        Btn(screen,"TIMING PAGE  ›",30,661,343,47,()=>{int pages=Math.Max(1,(a.Ranked().Length+rows-1)/rows);managedPage=(managedPage+1)%pages;RefreshManaged();});
        // Actual race scene remains visible in the center; the map is a small auxiliary overlay.
        Block(screen,1308,215,268,180,new Color(.035f,.052f,.075f,.70f));var map=Rect(screen,"Live circuit map",1320,230,244,145);managedMap=map.gameObject.AddComponent<SessionTrackGraphic>();managedMap.raycastTarget=false;managedMap.Bind(a);
        Btn(screen,"CAMERA",1360,154,216,51,()=>{sessionWorld.CycleCamera();managedCamera.text=sessionWorld.CameraName;});
        managedCamera=Label(screen,sessionWorld.CameraName,1100,154,245,51,18,White,TextAnchor.MiddleRight);
        OrbitButtons(sessionWorld,1308,404);
        int[] speeds={0,1,4,16,64};managedSpeedButtons=new Button[speeds.Length];for(int i=0;i<speeds.Length;i++){int rate=speeds[i];managedSpeedButtons[i]=Btn(screen,rate==0?"PAUSE":rate+"×",677+i*137,96,128,49,()=>{managedSpeed=rate;RefreshManaged();},rate==1);}
        managedDrivers=new Text[2];managedTyre=new Text[2];managedProgram=new Text[2];managedPace=new Text[2];
        managedRelease=new Button[2];managedBox=new Button[2];managedTyreBtn=new Button[2];managedProgramBtn=new Button[2];managedPaceBtn=new Button[2];
        for(int i=0;i<2;i++){
            int id=roster.playerSlot(i);float x=399+i*593;
            Block(screen,x,655,580,178,new Color(.035f,.052f,.075f,.92f));
            managedDrivers[i]=Label(screen,"",x+12,658,556,57,20,White);
            managedTyreBtn[i]=Btn(screen,"TYRE",x+12,720,174,47,()=>{var c=a.cars[id];a.Configure(id,(c.tyre+1)%5,c.program,c.pace);RefreshManaged();});
            managedProgramBtn[i]=Btn(screen,"RUN",x+198,720,174,47,()=>{var c=a.cars[id];a.Configure(id,c.tyre,c.program==5?1:c.program+2,c.pace);RefreshManaged();});
            managedPaceBtn[i]=Btn(screen,"PACE",x+384,720,184,47,()=>{var c=a.cars[id];a.SetPace(id,(c.pace+1)%3);RefreshManaged();});
            managedRelease[i]=Btn(screen,"SEND OUT",x+12,773,274,48,()=>{if(a.Release(id)){managedFocus=id;UpdateManagedWorld();}RefreshManaged();},true);
            managedBox[i]=Btn(screen,"BOX",x+294,773,274,48,()=>{a.Box(id);RefreshManaged();});
            managedTyre[i]=ButtonText(managedTyreBtn[i]);managedProgram[i]=ButtonText(managedProgramBtn[i]);managedPace[i]=ButtonText(managedPaceBtn[i]);
        }
        managedContinue=Btn(screen,"NEXT SESSION",1153,844,423,48,()=>{
            if(weekendFlow.CloseSession()){managedClock=null;managedMap=null;cam.enabled=false;if(weekendFlow.RaceReady)Qualifying();else WeekendPage();}
        },true);
        cam.enabled=true;UpdateManagedWorld();RefreshManaged();
    }
    void RefreshManaged(){
        var a=weekendFlow.Active;if(a==null||managedClock==null)return;
        managedClock.text=(a.Finished?"CHEQUERED FLAG":FormatClock(a.Remaining))+"    •    "+a.TrackTemperature.ToString("0")+"°C    /    WET "+(a.Wetness*100).ToString("0")+"%    /    "+(managedSpeed==0?"PAUSED":managedSpeed+"×");
        var ids=a.Ranked();
        for(int i=0;i<managedRows.Length;i++){
            var row=managedRows[i];int rank=managedPage*managedRows.Length+i;if(rank>=ids.Length){row.text=managedTimes[i].text=managedStates[i].text="";continue;}
            int id=ids[rank];var c=a.cars[id];row.color=c.player?Accent:White;
            var name=roster.slotDriver(id).name;int space=name.LastIndexOf(' ');if(space>0)name=name.Substring(space+1);
            row.text=(rank+1).ToString("00")+"  "+name;
            managedTimes[i].text=FormatLap(c.best);managedStates[i].text=SessionPhase(c);
        }
        for(int i=0;i<2;i++){
            int id=roster.playerSlot(i);var c=a.cars[id];bool garage=c.phase==WeekendFlow.Phase.Garage&&a.Remaining>0;
            managedDrivers[i].text=roster.slotDriver(id).name+"   /   "+SessionPhase(c)+"\nBEST "+FormatLap(c.best)+"   •   "+c.laps+" LAPS     "+c.wear.ToString("0")+"%";
            managedTyre[i].text=RaceSim.TYRES[c.tyre];managedProgram[i].text=a.IsQualifying?"ONE FLYING LAP":c.program+" LAP RUN";managedPace[i].text="NEXT LAP: "+(new[]{"CONSERVE","BALANCED","PUSH"})[c.pace];
            managedRelease[i].interactable=garage;managedBox[i].interactable=c.phase==WeekendFlow.Phase.PitOut||c.phase==WeekendFlow.Phase.OutLap||c.phase==WeekendFlow.Phase.FlyingLap;
            managedTyreBtn[i].interactable=garage;managedProgramBtn[i].interactable=garage&&!a.IsQualifying;managedPaceBtn[i].interactable=!a.Finished&&c.phase!=WeekendFlow.Phase.Eliminated;
        }
        int[] rates={0,1,4,16,64};for(int i=0;i<rates.Length;i++){var button=managedSpeedButtons[i];bool selected=rates[i]==managedSpeed;button.GetComponent<Image>().color=selected?Accent:Panel2;ButtonText(button).color=selected?Ink:White;}
        managedContinue.interactable=a.Finished;ButtonText(managedContinue).text=a.Finished?(a.index==5?"FINAL GRID":"CONTINUE"):"SESSION IN PROGRESS";
        if(managedMap)managedMap.SetVerticesDirty();
    }
    void Qualifying(){NewPage("QUALIFYING CLASSIFICATION",track.name);for(int i=0;i<weekend.grid.Length;i++){int id=weekend.grid[i];float x=24+i/12*786,y=108+i%12*54;Block(screen,x,y,766,49,roster.isPlayer(id)?Panel2:Panel);Label(screen,(i+1).ToString("00")+"  "+roster.slotDriver(id).name,x+12,y,470,49,23,White);Label(screen,FormatLap(weekend.qualifying[id]),x+485,y,260,49,23,Muted,TextAnchor.MiddleRight);}Btn(screen,"SETUP",24,790,280,78,WeekendPage);Btn(screen,"START RACE",1050,790,526,78,StartRace,true);}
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
    IEnumerator StartRaceRoutine(Text loading){
        // Allow the loading page to reach the screen before doing any heavy work.
        yield return null;
        RaceSim pendingRace=null;RaceWorld pendingWorld=null;Exception failure=null;
        try{
            pendingRace=new RaceSim(track,weekend.laps,weekend.drivers[0].compound[0],weekend.drivers[1].compound[0],rain,27+venue+(careerRace?career.year*31+career.round*11:0),roster);
            weekend.apply(pendingRace);
            if(careerRace)foreach(var car in pendingRace.cars){int source=roster.sourceTeamIndex(car.id/2);if(pendingRace.isPlayer(car.id)){car.quality+=career.paceGain();car.coolingBonus=career.parts[3]*1.8f;car.pitCrewFactor=1-career.facilities[2]*.035f;}else car.quality+=career.rivalGain(source);}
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
        Btn(screen,"SKIP INTRO  ›",1240,772,330,80,FinishOpening,true);world.Opening(0);
    }
    void FinishOpening(){introTime=-1;FormationPage();world.UpdateWorld(1);}
    void FormationPage(){
        NewPage("FORMATION LAP",track.name,true);
        formationText=Label(screen,"",30,100,1500,70,28,White);
        Block(screen,24,741,1552,133,Panel);Label(screen,"PRE-RACE   /   No overtaking • warm-up and return to starting grid",46,750,1508,45,24,White);
        for(int i=0;i<3;i++){int rate=new[]{1,4,16}[i];Btn(screen,rate+"×",46+i*155,806,141,55,()=>speed=rate,rate==1);}
        Btn(screen,"PAUSE",515,806,162,55,()=>speed=0);
        Btn(screen,"CAMERA",1073,806,480,55,()=>world.CycleCamera());OrbitButtons(world,790,811);RefreshFormation();
    }
    void RefreshFormation(){if(formationText!=null&&formation!=null)formationText.text="WARM-UP LAP   •   "+(formation.Progress/track.length*100).ToString("0")+"%   /   "+FormatClock((int)formation.Elapsed)+"   /   "+(speed==0?"PAUSED":speed+"×");}
    void StartingLightsPage(){
        NewPage("STARTING GRID",track.name,true);
        Block(screen,442,101,716,145,Panel);Label(screen,"ALL CARS IN POSITION",456,109,688,45,24,White,TextAnchor.MiddleCenter);
        startLight=new Image[5];for(int i=0;i<5;i++)startLight[i]=Block(screen,565+i*96,161,86,60,new Color(.22f,.095f,.105f)).GetComponent<Image>();
        lightsText=Label(screen,"WAIT FOR LIGHTS",385,251,830,57,29,White,TextAnchor.MiddleCenter);
        lightTime=0;speed=1;
    }
    void UpdateLights(float dt){
        lightTime+=dt;int on=Mathf.Clamp(Mathf.FloorToInt(lightTime),0,5);bool go=lightTime>=6.2f;
        for(int i=0;i<5;i++)startLight[i].color=!go&&i<on?new Color(1,.06f,.06f):new Color(.22f,.095f,.105f);
        lightsText.text=go?"LIGHTS OUT":on==5?"HOLD":"START PROCEDURE";
        if(lightTime>=6.6f){lightTime=-1;formation=null;accum=0;hudTime=0;speed=1;race.radio="Lights out — race underway";RacePage();}
    }
    void RacePage(){NewPage("RACE CONTROL",track.name,true);sessionText=Label(screen,"",30,85,720,54,24,White);weatherText=Label(screen,"",1090,85,480,54,23,White,TextAnchor.MiddleRight);
        Block(screen,18,148,340,526,Panel);Label(screen,"TIMING",32,155,330,40,21,Accent);timing=new Text[11];timingColor=new Image[11];
        for(int i=0;i<11;i++){int row=i;float y=198+i*39;timingColor[i]=Block(screen,30,y,5,33,Accent).GetComponent<Image>();timing[i]=Label(screen,"",42,y,306,35,18,White);var hit=Rect(screen,"Focus driver",29,y,320,39);var img=hit.gameObject.AddComponent<Image>();img.color=new Color(0,0,0,0);var b=hit.gameObject.AddComponent<Button>();b.targetGraphic=img;b.onClick.AddListener(()=>{int p=page*11+row;if(p<race.order.Length)world.Focus(race.order[p]);});}
        Btn(screen,"TIMING PAGE  ›",32,637,312,54,()=>{page=(page+1)%((race.cars.Length+10)/11);RefreshRace();});
        var pause=Btn(screen,"PAUSE",383,150,135,62,()=>{speed=0;});Btn(screen,"1×",528,150,90,62,()=>speed=1);Btn(screen,"2×",628,150,90,62,()=>speed=2);Btn(screen,"4×",728,150,90,62,()=>speed=4);Btn(screen,"16×",828,150,105,62,()=>speed=16);Btn(screen,"CAMERA",1196,148,174,62,()=>{world.CycleCamera();cameraText.text=world.CameraName;});Btn(screen,"QUIT",1380,148,193,62,ConfirmQuit);
        cameraText=Label(screen,world.CameraName,1196,220,377,42,19,White,TextAnchor.MiddleRight);
        OrbitButtons(world,1320,270);
        Block(screen,379,550,1194,62,new Color(.04f,.07f,.10f,.88f));radioText=Label(screen,"",395,550,1160,62,20,White);
        driverRead=new Text[2];for(int i=0;i<2;i++){int seat=i;float x=18+i*790;var c=race.cars[roster.playerSlot(i)];Block(screen,x,706,774,178,Panel);Label(screen,roster.slotDriver(c.id).name+"  #"+roster.slotDriver(c.id).number,x+12,710,340,44,23,White);
            driverRead[i]=Label(screen,"",x+12,754,750,48,19,Muted);Btn(screen,"PACE  ›",x+12,814,151,57,()=>{c.pace=(c.pace+1)%5;RefreshRace();});Btn(screen,"ENERGY  ›",x+174,814,151,57,()=>{c.energyMode=(c.energyMode+1)%3;RefreshRace();});Btn(screen,"FUEL  ›",x+336,814,125,57,()=>{c.fuelMode=(c.fuelMode+1)%3;RefreshRace();});Btn(screen,"TYRE  ›",x+472,814,133,57,()=>{c.nextTyre=(c.nextTyre+1)%5;RefreshRace();});Btn(screen,"BOX",x+616,814,146,57,()=>{race.callPit(c.id);RefreshRace();},true);}
        profileText=Label(screen,"",384,632,1184,43,18,White);RefreshRace();}
    void ConfirmQuit(){speed=0;Btn(screen,"CONFIRM QUIT",1080,298,493,74,()=>{EndWorld();HQ();},true);Btn(screen,"RESUME",1080,380,493,74,()=>{speed=1;RacePage();});}
    void RefreshRace(){if(race==null||sessionText==null)return;sessionText.text="LAP "+Mathf.Clamp((int)race.leaderLap()+1,1,race.laps)+" / "+race.laps+"   •   "+race.control.label();weatherText.text="TRACK "+race.trackTemp.ToString("0")+"°C   /   WET "+(race.wetness*100).ToString("0")+"%";radioText.text=race.radio;
        for(int i=0;i<11;i++){int p=page*11+i;if(p>=race.order.Length){timing[i].text="";timingColor[i].color=Color.clear;continue;}int id=race.order[p];var c=race.cars[id];ColorUtility.TryParseHtmlString("#"+roster.slotTeam(id/2).color,out var col);timingColor[i].color=col;timing[i].text=(p+1).ToString("00")+"  "+roster.slotDriver(id).name+"   "+RaceSim.TYRE_LETTERS[c.tyre]+"   "+(p==0?"LEAD":c.gapLeader.ToString("+0.0"));}
        for(int i=0;i<2;i++){var c=race.cars[roster.playerSlot(i)];driverRead[i].text=RaceSim.TYRE_LETTERS[c.tyre]+" "+c.wear.ToString("0")+"%  |  "+RaceSim.PACE[c.pace]+"  |  "+RaceSim.ENERGY[c.energyMode]+" "+c.energy.ToString("0")+"%  |  "+RaceSim.FUEL[c.fuelMode]+" "+race.fuelDelta(c).ToString("+0.0;-0.0")+"L   |   NEXT "+RaceSim.TYRE_LETTERS[c.nextTyre]+" "+(c.pit>0?"BOX":"");}
    }
    void Update(){if(safe==null)return;if(previousWidth!=Screen.width||previousHeight!=Screen.height||lastSafeArea!=Screen.safeArea)Fit();float dt=Time.unscaledDeltaTime;frameMs[frameCursor]=dt*1000;frameCursor=(frameCursor+1)%frameMs.Length;frameCount=Math.Min(frameCount+1,frameMs.Length);
        if(weekendFlow!=null&&weekendFlow.Active!=null&&managedClock!=null){
            var active=weekendFlow.Active;managedAccum+=Math.Min(dt,.25f)*managedSpeed;
            int sessionSteps=0;while(managedAccum>=WeekendFlow.Session.Step&&!active.Finished&&sessionSteps<128){active.AdvanceTick();managedAccum-=WeekendFlow.Session.Step;sessionSteps++;}
            CameraGesture(sessionWorld);UpdateManagedWorld();managedRefresh+=dt;if(managedRefresh>=.25f){managedRefresh=0;RefreshManaged();}
        }
        if(startingRace||race==null||!world||!world.Ready||recorded)return;
        if(introTime>=0){introTime+=dt;world.Opening(Mathf.Clamp01(introTime/9f));if(introTime>=9)FinishOpening();return;}
        CameraGesture(world);
        if(formation!=null){
            if(lightTime>=0){world.UpdateWorld(1);UpdateLights(dt);return;}
            accum+=Math.Min(dt,.25f)*speed;int formationTicks=0;
            while(accum>=.05f&&!formation.Complete&&formationTicks<128){formation.Advance(.05f);accum-=.05f;formationTicks++;}
            world.UpdateWorld(Mathf.Clamp01(accum/.05f));RefreshFormation();
            if(formation.Complete){world.UpdateWorld(1);StartingLightsPage();}return;
        }
        float begin=Time.realtimeSinceStartup;accum+=Math.Min(dt,.25f)*speed;int ticks=0;while(accum>=.05f&&!race.complete&&ticks<128){weekend.update(race);race.tick(.05f);accum-=.05f;ticks++;}simMs=(Time.realtimeSinceStartup-begin)*1000;world.UpdateWorld(Mathf.Clamp01(accum/.05f));hudTime+=dt;if(hudTime>=.25f){hudTime=0;RefreshRace();if(profileText!=null&&profilerVisible){Array.Copy(frameMs,scratch,frameCount);Array.Sort(scratch,0,frameCount);float p95=scratch[Math.Max(0,(int)Math.Ceiling(frameCount*.95)-1)];profileText.text="FPS "+(1/Math.Max(.001f,dt)).ToString("0")+"   P95 "+p95.ToString("0.0")+" ms   SIM "+simMs.ToString("0.00")+" ms   UNITY MEM "+(Profiler.GetTotalAllocatedMemoryLong()/1048576)+" MiB";}}
        if(race.complete&&!recorded){recorded=true;speed=0;if(careerRace&&!saveLocked){int[] order=race.order.Select(id=>roster.sourceDriverIndex(id)).ToArray();bool[] classified=new bool[roster.carCount()];foreach(var c in race.cars)classified[roster.sourceDriverIndex(c.id)]=c.finish>0;if(career.record(career.round,order,classified))Save();}Results();}}
    void Results(){NewPage("FINAL CLASSIFICATION",track.name+"  /  CHEQUERED FLAG");for(int i=0;i<race.order.Length;i++){var c=race.cars[race.order[i]];float x=24+i/12*786,y=106+i%12*54;Block(screen,x,y,766,49,race.isPlayer(c.id)?Panel2:Panel);Label(screen,(i+1).ToString("00")+"   "+race.driverName(c.id),x+12,y,465,49,23,White);Label(screen,c.stops+" stops  /  "+c.best.ToString("0.000")+" best",x+475,y,275,49,20,Muted,TextAnchor.MiddleRight);}Btn(screen,"RETURN TO HQ",960,790,616,82,()=>{EndWorld();HQ();},true);}
    void EndWorld(){DestroySessionWorld();race=null;formation=null;lightTime=-1;introTime=-1;if(world)Destroy(world.gameObject);world=null;cam.enabled=false;}
    void Standings(){NewPage("CHAMPIONSHIP",career.year+"  /  "+career.round+" ROUNDS");var a=career.driverOrder();for(int i=0;i<a.Length;i++){int id=a[i];float x=24+i/12*786,y=106+i%12*54;Block(screen,x,y,766,49,id/2==team?Panel2:Panel);Label(screen,(i+1).ToString("00")+"   "+roster.sourceDriver(id).name,x+12,y,475,49,23,White);Label(screen,career.driverPoints[id]+" pts",x+485,y,265,49,22,Muted,TextAnchor.MiddleRight);}Btn(screen,"BACK",24,790,300,80,HQ);}
    void Development(){NewPage("DEVELOPMENT","Design and manufacturing");for(int i=0;i<Career.PARTS.Length;i++){int k=i;float y=120+i*135;Label(screen,Career.PARTS[i]+"    LEVEL "+career.parts[i]+"   /   "+career.cost(i).ToString("0.0")+" M",28,y,1030,90,31,White);Btn(screen,"COMMISSION",1090,y,480,90,()=>{if(career.design(k))Save();Development();});}Label(screen,career.news,28,690,1500,64,23,Muted);Btn(screen,"HQ",28,790,300,80,HQ);}
    void Personnel(){NewPage("PERSONNEL & FACILITIES","Performance operations");for(int i=0;i<3;i++){int k=i;float y=118+i*112;Label(screen,Career.FACILITIES[i]+"    LEVEL "+career.facilities[i]+"   /   "+career.facilityCost(i)+" M",28,y,1040,80,27,White);Btn(screen,"UPGRADE",1090,y,480,80,()=>{if(career.upgrade(k))Save();Personnel();});}Label(screen,"Engineering level "+career.staff,28,472,900,64,28,White);Btn(screen,"UPGRADE STAFF",1090,466,480,80,()=>{if(career.hire())Save();Personnel();});for(int d=0;d<2;d++){int k=d;Btn(screen,"COACH "+roster.slotDriver(roster.playerSlot(d)).name,28+d*780,580,750,82,()=>{if(career.coach(k))Save();Personnel();});}Btn(screen,"HQ",28,790,300,80,HQ);}
    void Finance(){NewPage("COMMERCIAL","Team budget");Label(screen,"Remaining "+career.balance.ToString("0.0")+" M   /   Spending "+career.spent.ToString("0.0")+" M",28,102,1520,92,34,White);for(int i=1;i<Career.SPONSORS.Length;i++){int j=i;float y=230+(i-1)*130;Label(screen,Career.SPONSORS[i]+(career.sponsor==i?"  •  ACTIVE":""),28,y,1040,90,30,White);Btn(screen,"SIGN",1090,y,480,90,()=>{if(career.sign(j))Save();Finance();});}Btn(screen,"HQ",28,790,300,80,HQ);}
    void Quality(int q){quality=q;QualitySettings.antiAliasing=q==2?4:2;QualitySettings.lodBias=2f;QualitySettings.maximumLODLevel=0;QualitySettings.shadowDistance=q==0?45:q==1?90:180;QualitySettings.shadows=q==0?ShadowQuality.HardOnly:ShadowQuality.All;QualitySettings.shadowResolution=q==2?ShadowResolution.High:ShadowResolution.Medium;QualitySettings.shadowProjection=ShadowProjection.StableFit;QualitySettings.shadowCascades=q==0?0:2;Application.targetFrameRate=60;PlayerPrefs.SetInt("quality",q);}
    void Settings(){NewPage("DISPLAY & PERFORMANCE","Android landscape");string[] names={"BALANCED","HIGH","ULTRA"};for(int i=0;i<3;i++){int q=i;Btn(screen,names[q],28+i*520,170,500,102,()=>{Quality(q);Settings();},quality==q);}Btn(screen,profilerVisible?"PROFILER ON":"PROFILER OFF",28,320,500,80,()=>{profilerVisible=!profilerVisible;Settings();});Btn(screen,"BATTERY 30 FPS",548,320,500,80,()=>Application.targetFrameRate=30);Btn(screen,"60 FPS",1068,320,500,80,()=>Application.targetFrameRate=60);Label(screen,"Models: Tyler_Dave and CarlosCG31 (CC BY 4.0). Geographic data: OpenStreetMap contributors (ODbL), OpenF1, bacinger/f1-circuits and terrain sources. See bundled credits / ASSETS.md. Unofficial project.",28,450,1540,230,23,Muted);Btn(screen,"BACK",28,790,300,80,settingsReturn??(Action)HQ);}
}
}
