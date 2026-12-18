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
        fullRoot=Rect(canvasObj.transform,"Full display",0,0,W,H);fullBackdrop=Block(fullRoot,0,0,W,H,Ink).gameObject;fullBackdrop.GetComponent<Image>().raycastTarget=false;safe=Rect(fullRoot,"Touch safe area",0,0,W,H);hudSafe=Rect(fullRoot,"HUD full safe area",0,0,W,H);Fit();profilerVisible=PlayerPrefs.GetInt("showProfiler",0)==1;ChooseTeam(Mathf.Clamp(PlayerPrefs.GetInt("team",3),0,custom==null?10:11));Quality(Mathf.Clamp(PlayerPrefs.GetInt("quality",1),0,2));ShowBootSplash();StartUpdateChannel();
    }catch(Exception e){Debug.LogException(e);status=e.Message;if(safe!=null){NewPage("IMPORT ERROR","Check asset preparation");Label(screen,status,60,140,1480,120,28,White);}}}
    T Load<T>(string n){var asset=Resources.Load<TextAsset>("Gridforge/"+n);if(!asset)throw new InvalidOperationException("Missing packaged data "+n);return JsonUtility.FromJson<T>(asset.text);}
    void Fit(){if(safe==null)return;var a=Screen.safeArea;var b=SafeLayout.Bounds(Screen.width,Screen.height,a.x,a.y,a.width,a.height);
        if(hudSafe){hudSafe.anchorMin=new Vector2(b[0],b[1]);hudSafe.anchorMax=new Vector2(b[2],b[3]);hudSafe.offsetMin=hudSafe.offsetMax=Vector2.zero;}
        float sw=(b[2]-b[0])*Screen.width,sh=(b[3]-b[1])*Screen.height,targetAspect=W/H;
        float left=b[0],bottom=b[1],right=b[2],top=b[3];
        if(sh>1f&&sw/sh>targetAspect){
            float normW=(sh*targetAspect)/Mathf.Max(1f,Screen.width);
            float mid=(left+right)*.5f;left=mid-normW*.5f;right=mid+normW*.5f;
        }else if(sw>1f&&sw/sh<targetAspect){
            float normH=(sw/targetAspect)/Mathf.Max(1f,Screen.height);
            float mid=(bottom+top)*.5f;bottom=mid-normH*.5f;top=mid+normH*.5f;
        }
        safe.anchorMin=new Vector2(left,bottom);safe.anchorMax=new Vector2(right,top);safe.offsetMin=safe.offsetMax=Vector2.zero;
        previousWidth=Screen.width;previousHeight=Screen.height;lastSafeArea=a;var scaler=fullRoot.GetComponentInParent<CanvasScaler>();if(scaler)scaler.scaleFactor=Mathf.Max(.1f,(top-bottom)*Screen.height/H);
        foreach(var glass in safe.GetComponentsInChildren<MenuGlassGraphic>(true))glass.SetVerticesDirty();
    }
    RectTransform Rect(Transform parent,string name,float x,float y,float w,float h){var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rt.SetParent(parent,false);rt.anchorMin=new Vector2(x/W,1-(y+h)/H);rt.anchorMax=new Vector2((x+w)/W,1-y/H);rt.offsetMin=rt.offsetMax=Vector2.zero;return rt;}
    // All layout coordinates are normalized against the true 16:9 safe-area canvas (1:1 square pixels on every screen).
    RectTransform Block(Transform p,float x,float y,float w,float h,Color c){var rt=Rect(p,"Panel",x,y,w,h);var im=rt.gameObject.AddComponent<Image>();im.color=c;if(c==Panel||c==Panel2)Skin(im);return rt;}
    Text Label(Transform p,string value,float x,float y,float w,float h,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft){var rt=Rect(p,"Text",x,y,w,h);var t=rt.gameObject.AddComponent<Text>();t.font=themedPage&&menuFont?menuFont:font;t.text=value;t.fontSize=size;t.color=c;t.alignment=align;t.verticalOverflow=VerticalWrapMode.Truncate;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.raycastTarget=false;return t;}
    Button Btn(Transform p,string value,float x,float y,float w,float h,Action action,bool active=false){var rt=Block(p,x,y,w,h,active?Accent:Panel2);var im=rt.GetComponent<Image>();SkinChamfer(im);var btn=rt.gameObject.AddComponent<Button>();var colors=btn.colors;colors.highlightedColor=active?new Color(1.12f,.24f,.18f):new Color(1.22f,1.26f,1.35f);colors.pressedColor=active?new Color(.70f,.02f,0):new Color(.74f,.78f,.86f);btn.colors=colors;btn.targetGraphic=im;var lbl=Label(rt,value,40,0,1520,900,24,White,TextAnchor.MiddleCenter);if(menuBold)lbl.font=menuBold;btn.onClick.AddListener(()=>action());return btn;}
    void NewPage(string name,string sub,bool racePage=false){
        ClearPauseOverlay();CloseMainMenu();if(name!="WEEKEND PREPARATION")EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(!racePage);if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(racePage&&hudSafe?hudSafe:safe,name,0,0,W,H);
        if(!racePage){ThemedBackdrop();}
        if(racePage)return;
        Block(screen,-320,0,W+640,80,F1TopBar).GetComponent<Image>().raycastTarget=false;
        Block(screen,-320,80,W+640,2,F1Border).GetComponent<Image>().raycastTarget=false;
        Block(screen,0,0,7,80,F1Red).GetComponent<Image>().raycastTarget=false;Block(screen,7,0,340,3,F1Red).GetComponent<Image>().raycastTarget=false;
        var h=Label(screen,name,26,6,860,68,28,White);if(menuBold)h.font=menuBold;
        Label(screen,sub,890,6,686,68,19,F1Teal,TextAnchor.MiddleRight);
    }
    void ChooseTeam(int id){team=id;roster=id==11?standard.withCustom(custom):standard.standard(id);PlayerPrefs.SetInt("team",id);PlayerPrefs.Save();saveLocked=false;try{career=SaveFile.Load(roster,calendar.venues.Length);status=SaveFile.RecoveredBackup?"CAREER RECOVERED FROM BACKUP — latest save was unreadable":"";}catch(Exception e){career=new Career(roster,calendar.venues.Length);saveLocked=true;status="SAVE LOCKED — original retained: "+e.Message;}venue=Mathf.Min(career.round,calendar.venues.Length-1);}
    void Save(){if(saveLocked)return;try{SaveFile.Save(career);}catch(Exception e){saveLocked=true;status="Could not write save; original retained: "+e.Message;}}
    void HQ(){onlineScreenOpen=false;RestoreOfflineRosterIfNeeded();RenderHqHome();}
    void Teams(){NewPage("DRIVER & TEAM SELECT","2026 OPENING ROSTER");for(int i=0;i<11;i++){int id=i;var t=rosterData.teams[i];float x=24+(i%3)*520,y=102+(i/3)*156;var b=Btn(screen,t.name.ToUpperInvariant()+"\n"+t.drivers[0].name+"  /  "+t.drivers[1].name,x,y,496,138,()=>{ChooseTeam(id);HQ();},team==i);Block(screen,x+2,y+2,8,134,TeamTint(t.color)).GetComponent<Image>().raycastTarget=false;}
        Btn(screen,custom==null?"＋ CREATE TEAM 12":"CUSTOM  /  "+custom.name.ToUpperInvariant(),1064,570,496,138,()=>{if(custom==null)Creator();else{ChooseTeam(11);HQ();}},team==11);Btn(screen,"BACK",24,804,300,72,HQ);}
    InputField Entry(string prompt,string initial,float y,float x,float w){
        Label(screen,prompt,x,y,w,30,19,F1Sub);
        var border=Block(screen,x,y+32,w,68,new Color(.34f,.44f,.60f,.90f));SkinRound(border.GetComponent<Image>());border.GetComponent<Image>().raycastTarget=false;
        var rect=Block(screen,x+2,y+34,w-4,64,new Color(.088f,.116f,.178f,1f));SkinRound(rect.GetComponent<Image>());
        var input=rect.gameObject.AddComponent<InputField>();
        var txt=ChildText(rect,w-4,64,initial,18,0,w-40,64,26,White,TextAnchor.MiddleLeft,true);
        input.textComponent=txt;input.text=initial;
        return input;
    }
    void Creator(){NewPage("CREATE YOUR TEAM","24-CAR CAREER");HqCard(36,96,1528,620,"CONSTRUCTOR IDENTITY & DRIVER LINEUP",F1Red,"12TH TEAM");var n=Entry("Team name","Apex GP",154,64,700);var code=Entry("Team code","APX",256,64,700);var color=Entry("Paint hex","30B49A",358,64,700);var d1=Entry("Driver 1","A. Morgan",154,830,480);var num1=Entry("Number","2",154,1336,200);var d2=Entry("Driver 2","R. Silva",256,830,480);var num2=Entry("Number","4",256,1336,200);var error=Label(screen,"",64,495,1470,85,22,new Color(1,.55f,.4f));
        Btn(screen,"CREATE CAREER  ›",830,610,706,82,()=>{try{var t=SeasonRoster.createCustom(tuning,n.text,code.text,color.text,d1.text,int.Parse(num1.text),d2.text,int.Parse(num2.text));standard.withCustom(t);SaveFile.SaveCustom(t);custom=t;ChooseTeam(11);Save();HQ();}catch(Exception e){error.text=e.Message;}},true);Btn(screen,"BACK",64,610,700,82,creatorReturn??(Action)Teams);}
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
        sessionTower=BuildTower(10,10,BroadcastHudLayout.TowerWidth,WeekendFlow.Names[a.index],row=>{var ids=a.Ranked();int rank=row;if(rank<ids.Length){managedFocus=ids[rank];if(ids[rank]==roster.playerSlot(0))hudFocusSeat=0;else if(ids[rank]==roster.playerSlot(1))hudFocusSeat=1;UpdateManagedWorld();RefreshDriverCardHighlights();}},null,out sessionTowerFooter,out sessionTowerTitle);
        managedClock=sessionTowerLapText;
        var map=HudEdgeRect("Floating Session Map",1f,1f,-16f,-362f,328,266);compactMapRoot=map.gameObject;
        managedMap=map.gameObject.AddComponent<SessionTrackGraphic>();managedMap.raycastTarget=false;managedMap.Bind(a);
        BuildRadio();CompactControls(sessionWorld,()=>managedSpeed,rate=>{managedSpeed=rate;RefreshManaged();},new[]{0,1,4,16,64},false);
        managedDrivers=new Text[2];managedTyre=new Text[2];managedProgram=new Text[2];managedPace=new Text[2];
        managedRelease=new Button[2];managedBox=new Button[2];managedTyreBtn=new Button[2];managedProgramBtn=new Button[2];managedPaceBtn=new Button[2];managedSetupBtn=new Button[2];
        for(int i=0;i<2;i++){
            int iCaptured=i;int id=roster.playerSlot(i);Color tCol=TeamTint(roster.slotTeam(id/2).color);
            float mw=560f,mh=216f;
            var p=HudEdgeRect("Manage_"+i,i==0?0f:1f,0f,i==0?10f:-10f,242f,mw,mh);
            ChildBox(p,mw,mh,0,0,mw,mh,HudBorder,true,false);
            var inner=ChildBox(p,mw,mh,1.5f,1.5f,mw-3,mh-3,HudCardBg,true,true).rectTransform;
            managementPanels[i]=p.gameObject;
            float iw=mw-3f,ih=mh-3f;
            ChildBox(inner,iw,ih,4,2,iw-8,4,tCol,false,false);
            managedDrivers[i]=ChildText(inner,iw,ih,"",14,10,iw-28,52,17,White,TextAnchor.MiddleLeft,true);
            float bw4=(iw-46f)/4f;
            managedTyreBtn[i]=HudButtonChild(inner,iw,ih,"TYRE",14,68,bw4,56,()=>OpenSessionCommand(iCaptured,0),false,16);
            managedProgramBtn[i]=HudButtonChild(inner,iw,ih,"RUN",14+(bw4+6)*1,68,bw4,56,()=>OpenSessionCommand(iCaptured,1),false,16);
            managedPaceBtn[i]=HudButtonChild(inner,iw,ih,"PACE",14+(bw4+6)*2,68,bw4,56,()=>OpenSessionCommand(iCaptured,2),false,16);
            managedSetupBtn[i]=HudButtonChild(inner,iw,ih,"SETUP",14+(bw4+6)*3,68,bw4,56,()=>{PauseCurrent();ShowEngineering(iCaptured,true);},false,16);
            float bw2=(iw-36f)/2f;
            managedRelease[i]=HudButtonChild(inner,iw,ih,"SEND OUT",14,134,bw2,66,()=>{if(a.Release(id)){managedFocus=id;UpdateManagedWorld();CompactRadio(roster.slotDriver(id).name+" / leave the garage","PIT WALL",true);}RefreshManaged();},true,19);
            managedBox[i]=HudButtonChild(inner,iw,ih,"BOX",22+bw2,134,bw2,66,()=>{if(a.Box(id))CompactRadio(roster.slotDriver(id).name+" / box this lap","TEAM RADIO",true);RefreshManaged();},false,19);
            managedTyre[i]=ButtonText(managedTyreBtn[i]);managedProgram[i]=ButtonText(managedProgramBtn[i]);managedPace[i]=ButtonText(managedPaceBtn[i]);
            DriverTab(i,TimingDisplay.Code(roster.slotDriver(id).name));
        }
        var contRt=HudEdgeRect("NextSessionBtn",.5f,0f,0f,84f,380f,64f);
        managedContinue=HudButtonChild(contRt,380,64,"NEXT SESSION  ›",0,0,380,64,()=>{
            if(a.Finished)ShowSessionResults(a);
        },true,19);
        managementSeat=0;
        cam.enabled=true;UpdateManagedWorld();RefreshManaged();ApplyCompactHud();
    }
    void OpenSessionCommand(int seat,int mode){
        var a=weekendFlow.Active;int id=roster.playerSlot(seat);var c=a.cars[id];
        string[] choices=mode==0?RaceSim.TYRES:mode==1?new[]{"1 LAP","3 LAPS","5 LAPS"}:new[]{"CONSERVE","BALANCED","PUSH"};
        int current=mode==0?c.tyre:mode==1?(c.program-1)/2:c.pace;
        float w=340f,h=choices.Length*52f+54f;
        var panel=HudPopupAnchored(new[]{"TYRE COMPOUND","RUN LENGTH","PACE"}[mode],seat==0?0f:1f,0f,seat==0?10f:-10f,466f,w,h);
        float pw=w-3f,ph=h-3f;
        ChildText(panel,pw,ph,new[]{"TYRE COMPOUND","RUN LENGTH","PACE"}[mode],12,10,pw-24,32,16,F1Cyan,TextAnchor.MiddleCenter,true);
        for(int k=0;k<choices.Length;k++){
            int choice=k;HudButtonChild(panel,pw,ph,choices[k],12,48+k*52,pw-24,44,()=>{
                if(mode==2){if(a.SetPace(id,choice))CompactRadio(roster.slotDriver(id).name+" / pace "+choices[choice],"TEAM RADIO",true);}
                else a.Configure(id,mode==0?choice:c.tyre,mode==1?choice*2+1:c.program,c.pace);
                CloseHudPopup();RefreshManaged();
            },current==k,17);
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
            managedDrivers[i].text=roster.slotDriver(id).name.ToUpperInvariant()+"  ·  "+SessionPhase(c)+"\nBEST "+FormatLap(c.best)+"  ·  "+c.laps+" LAPS  ·  "+c.wear.ToString("0")+"%";
            managedTyre[i].text=RaceSim.TYRES[c.tyre];managedProgram[i].text=a.IsQualifying?"1 LAP":c.program+" LAPS";managedPace[i].text=(new[]{"SAVE","NORMAL","PUSH"})[c.pace];
            SetDriverChip(i,rank>0?"P"+rank:"—",TimingDisplay.Code(roster.slotDriver(id).name),SessionPhase(c),FormatLap(c.best),c.wear,100f,c.tyre,0.8f,c.laps+" LAPS");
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
    void Results(){NewPage("FINAL CLASSIFICATION",track.name.ToUpperInvariant()+(onlineRaceActive?"  ·  ONLINE ANTI-CHEAT VERIFIED":"  ·  CHEQUERED FLAG"));
        for(int i=0;i<race.order.Length;i++){var c=race.cars[race.order[i]];float x=24+i/12*786,y=102+i%12*55;
            var tc=TeamTint(roster.slotTeam(c.id/2).color);bool pl=race.isPlayer(c.id);
            Block(screen,x,y,766,49,pl?new Color(tc.r*.36f,tc.g*.36f,tc.b*.36f,.76f):(i%2==0?F1CardSub:F1Card)).GetComponent<Image>().raycastTarget=false;
            Block(screen,x,y,6,49,tc).GetComponent<Image>().raycastTarget=false;
            HqText(screen,(i+1).ToString("00"),x+14,y,50,49,21,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true);
            HqText(screen,race.driverName(c.id).ToUpperInvariant(),x+72,y,380,49,21,White,TextAnchor.MiddleLeft,pl);
            HqText(screen,c.retired?"DNF":c.stops+" STOPS  ·  "+FormatLap(c.best),x+455,y,294,49,19,c.retired?F1Red:F1Teal,TextAnchor.MiddleRight,true);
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
        NewPage("SETTINGS","DISPLAY  ·  AUDIO  ·  ONLINE & UPDATES");
        HqCard(28,100,1544,210,"GRAPHICS QUALITY",F1Red,"RENDER PRESET");
        string[] names={"BALANCED","HIGH","ULTRA"};for(int i=0;i<3;i++){int q=i;Btn(screen,names[q],48+i*507,168,491,116,()=>{Quality(q);Settings();},quality==q);}
        HqCard(28,330,750,432,"DISPLAY & AUDIO",F1Teal,"PERFORMANCE");
        HqText(screen,"FRAME RATE LIMIT",48,396,706,28,15,F1Sub,TextAnchor.MiddleLeft,true);
        Btn(screen,"30 FPS",48,430,344,74,()=>{Application.targetFrameRate=30;PlayerPrefs.SetInt("fps",30);Settings();},Application.targetFrameRate==30);
        Btn(screen,"60 FPS",409,430,345,74,()=>{Application.targetFrameRate=60;PlayerPrefs.SetInt("fps",60);Settings();},Application.targetFrameRate==60);
        HqText(screen,"AUDIO & COMMENTARY",48,524,706,28,15,F1Sub,TextAnchor.MiddleLeft,true);
        Btn(screen,PlayerPrefs.GetInt("engineAudio",1)==1?"ENGINE AUDIO: ON":"ENGINE AUDIO: OFF",48,558,706,74,()=>{PlayerPrefs.SetInt("engineAudio",1-PlayerPrefs.GetInt("engineAudio",1));Settings();},PlayerPrefs.GetInt("engineAudio",1)==1);
        Btn(screen,PlayerPrefs.GetInt("commentaryVoice",0)==1?"RACE COMMENTARY VOICE: ON":"RACE COMMENTARY VOICE: OFF",48,650,706,74,()=>{PlayerPrefs.SetInt("commentaryVoice",1-PlayerPrefs.GetInt("commentaryVoice",0));PlayerPrefs.Save();Settings();},PlayerPrefs.GetInt("commentaryVoice",0)==1);
        HqCard(798,330,774,432,"ACCOUNT, ONLINE & UPDATES",F1Red,"v"+Application.version);
        HqText(screen,"Gridforge: Pitwall v"+Application.version+"   ·   "+(ChannelConnected()?"Update channel connected":"Update channel ready"),820,396,730,44,18,F1Sub);
        Btn(screen,"ONLINE UPDATE & NOTIFICATIONS  ›",820,456,730,74,UpdateSettings,true);
        Btn(screen,"MANAGER PROFILE  ›",820,548,355,70,()=>{profileReturn=Settings;OpenProfile();});
        Btn(screen,"ONLINE LEAGUE  ›",1190,548,360,70,()=>{onlineReturn=Settings;OpenOnlineLeague();});
        Btn(screen,"SOUND PACK  ›",820,636,355,70,SoundPackSettings);
        Btn(screen,"RACE REALISM  ›",1190,636,360,70,RealismSettings);
        Btn(screen,"BACK",28,790,300,80,settingsReturn??(Action)HQ);
        HqText(screen,"Gridforge: Pitwall · Powered by Unity · Independent motorsport simulation",354,790,1218,80,15,F1Sub,TextAnchor.MiddleRight,false);
    }
}
}
