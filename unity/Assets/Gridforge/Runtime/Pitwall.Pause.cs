using System;
using System.Collections;
using System.Linq;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    GameObject pauseOverlay;
    bool livePause,simulating,applicationSuspended;
    int resumeRaceSpeed,resumeSessionSpeed;float pausedAt;

    void OnApplicationPause(bool paused){
        applicationSuspended=paused;
        if(!paused){
            CancelAndroidReminders();
            SyncStagedUpdate();
            return;
        }
        if(safe!=null&&!simulating)PauseCurrent();
        if(world)world.FreezePresentation();if(sessionWorld)sessionWorld.FreezePresentation();
        if(commentarySpeech)commentarySpeech.Stop();
        StopAudition();
        SaveCheckpoint();
        if(career!=null&&!saveLocked)Save();
        ScheduleSmartComebackReminder();
        PlayerPrefs.Save();
    }
    void OnApplicationQuit(){
        ScheduleSmartComebackReminder();
    }

    void ClearPauseOverlay(){
        if(pauseOverlay){pauseOverlay.SetActive(false);Destroy(pauseOverlay);}
        pauseOverlay=null;livePause=false;
    }
    RectTransform Modal(string title,string subtitle){
        if(pauseOverlay){pauseOverlay.SetActive(false);Destroy(pauseOverlay);}
        EnsureTheme();
        var dim=Block(fullRoot,0,0,W,H,new Color(.035f,.042f,.068f,.88f));
        pauseOverlay=dim.gameObject;dim.SetAsLastSibling();
        var p=new GameObject("ModalFrame",typeof(RectTransform)).GetComponent<RectTransform>();
        p.SetParent(dim,false);p.anchorMin=safe.anchorMin;p.anchorMax=safe.anchorMax;p.pivot=safe.pivot;p.sizeDelta=safe.sizeDelta;p.anchoredPosition=safe.anchoredPosition;
        var border=Block(p,140,56,1320,788,F1ActiveWhite);SkinRound(border.GetComponent<Image>());border.GetComponent<Image>().raycastTarget=false;
        var card=Block(p,142.5f,58.5f,1315,783,F1CardDark);SkinRound(card.GetComponent<Image>());card.GetComponent<Image>().raycastTarget=false;
        Block(p,146,60,1308,4,F1Red).GetComponent<Image>().raycastTarget=false;
        HqText(p,"//",184,84,42,56,34,F1Red,TextAnchor.MiddleLeft,true);
        HqText(p,title,232,84,1180,56,34,White,TextAnchor.MiddleLeft,true);
        HqText(p,subtitle,184,142,1230,38,19,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        Block(p,184,188,1232,1,F1Divider).GetComponent<Image>().raycastTarget=false;
        return p;
    }
    void PauseCurrent(){
        if(simulating||livePause)return;
        if(race!=null&&!recorded&&world&&world.Ready){resumeRaceSpeed=Math.Max(1,speed);speed=0;world.FreezePresentation();}
        else if(weekendFlow!=null&&weekendFlow.Active!=null&&managedClock!=null){resumeSessionSpeed=Math.Max(1,managedSpeed);managedSpeed=0;if(sessionWorld)sessionWorld.FreezePresentation();}
        else return;
        if(commentarySpeech)commentarySpeech.Stop();
        livePause=true;pausedAt=Time.unscaledTime;CloseHudPopup();RefreshCompactControls(0);PauseHome();
    }
    void ResumeCurrent(){
        if(!livePause)return;
        if(race!=null&&!recorded)speed=Math.Max(1,resumeRaceSpeed);
        if(managedClock!=null)managedSpeed=Math.Max(1,resumeSessionSpeed);
        float elapsed=Time.unscaledTime-pausedAt;if(radioUntil>pausedAt)radioUntil+=elapsed;if(fastestUntil>pausedAt)fastestUntil+=elapsed;if(commentaryUntil>pausedAt)commentaryUntil+=elapsed;
        ClearPauseOverlay();RefreshCompactControls(managedClock!=null?managedSpeed:speed);
    }
    void PauseHome(){
        var a=weekendFlow?.Active;
        var p=Modal("SESSION PAUSED",(managedClock!=null&&a!=null?WeekendFlow.Names[a.index]+"   /   "+FormatClock(a.Remaining):"RACE DAY")+"    •    "+track.name);
        Btn(p,"▶   RESUME SESSION",440,224,720,86,ResumeCurrent,true);
        Btn(p,"⚙   SETTINGS",440,330,720,86,PauseSettings);
        bool timed=managedClock!=null&&a!=null;
        if(timed)Btn(p,a.Finished?"VIEW RESULTS  ›":"↺   SIMULATE REMAINING SESSION",440,436,720,86,SimulateSession);
        else Btn(p,"↺   SIMULATE REMAINING RACE",440,436,720,86,SimulateRace);
        Btn(p,"←   SAVE & RETURN TO MAIN MENU",440,542,720,86,PauseQuit);
        HqText(p,"The race clock, starting lights and engine audio are paused.",184,726,1232,62,19,F1Sub,TextAnchor.MiddleCenter,false);
    }
    void PauseQuit(){
        var p=Modal("SAVE AND LEAVE?","Save the current weekend and resume it later from the main menu.");
        Btn(p,"CANCEL / BACK",250,410,530,90,PauseHome,true);
        Btn(p,"SAVE AND EXIT",820,410,530,90,()=>StartCoroutine(SaveAndExitCheckpoint()));
    }
    void PauseSettings(){
        var p=Modal("PAUSED  ·  SETTINGS","Graphics, frame rate and audio can be changed without restarting the session.");
        HqText(p,"GRAPHICS QUALITY",184,218,1232,42,20,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        string[] names={"BALANCED","HIGH","ULTRA"};
        for(int i=0;i<3;i++){int q=i;Btn(p,names[q],184+i*416,272,400,82,()=>{Quality(q);PlayerPrefs.Save();PauseSettings();},quality==q);}
        HqText(p,"FRAME RATE & AUDIO",184,386,1232,42,20,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        Btn(p,"30 FPS",184,440,396,82,()=>{Application.targetFrameRate=30;PlayerPrefs.SetInt("fps",30);PlayerPrefs.Save();PauseSettings();},Application.targetFrameRate==30);
        Btn(p,"60 FPS",600,440,396,82,()=>{Application.targetFrameRate=60;PlayerPrefs.SetInt("fps",60);PlayerPrefs.Save();PauseSettings();},Application.targetFrameRate==60);
        Btn(p,PlayerPrefs.GetInt("engineAudio",1)==1?"ENGINE AUDIO: ON":"ENGINE AUDIO: OFF",1016,440,400,82,()=>{PlayerPrefs.SetInt("engineAudio",1-PlayerPrefs.GetInt("engineAudio",1));PlayerPrefs.Save();PauseSettings();},PlayerPrefs.GetInt("engineAudio",1)==1);
        Btn(p,"←  BACK TO PAUSE",184,724,420,76,PauseHome,true);
    }
    void SimulateSession(){
        if(simulating||weekendFlow==null||weekendFlow.RaceReady)return;
        var a=weekendFlow.OpenNext();
        if(a.Finished){ShowSessionResults(a);return;}
        a.EnableAutoManagement();ClearPauseOverlay();if(sessionWorld)sessionWorld.FreezePresentation();
        managedClock=null;managedMap=null;cam.enabled=false;simulating=true;
        NewPage("SIMULATING "+WeekendFlow.Names[a.index],track.name);
        F1DarkCard(240,236,1120,360,true,F1CardDark);
        HqLine(244,240,1112,4,F1RibbonCyan);
        HqText(screen,WeekendFlow.Names[a.index].ToUpperInvariant()+"  ·  "+track.country.ToUpperInvariant()+" GRAND PRIX",280,278,1040,42,24,F1RibbonCyan,TextAnchor.MiddleCenter,true);
        var msg=HqText(screen,"Simulating timed session…",280,356,1040,86,34,White,TextAnchor.MiddleCenter,true);
        HqText(screen,"AI runs actual timed laps, adapts tyre and run plan, and develops the setup in practice.",280,468,1040,80,20,F1Sub,TextAnchor.MiddleCenter,false);
        StartCoroutine(SimulateTimed(a,msg));
    }
    IEnumerator SimulateTimed(WeekendFlow.Session a,Text progress){
        while(!a.Finished){
            if(applicationSuspended){yield return null;continue;}
            float deadline=Time.realtimeSinceStartup+.009f;
            do {a.AdvanceTick();}while(!a.Finished&&Time.realtimeSinceStartup<deadline);
            if(progress)progress.text=FormatClock(a.Remaining)+" left   •   "+Mathf.RoundToInt(100*a.Elapsed/(float)a.duration)+"%";
            yield return null;
        }
        simulating=false;ShowSessionResults(a);
    }
    void ShowSessionResults(WeekendFlow.Session a){
        if(!a.Finished||!weekendFlow.CloseSession())return;
        if(sessionWorld)sessionWorld.FreezePresentation();managedClock=null;managedMap=null;cam.enabled=false;
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"SESSION RESULTS",0,0,W,H);

        F1LightBackdrop(false);
        F1LightHeader(WeekendFlow.Names[a.index]+" CLASSIFICATION",a.AutoManaged?"SIMULATED":"MANAGED",null,false);
        F1ActionRibbon(weekendFlow.RaceReady?"Final Grid":"Continue",weekendFlow.RaceReady?"View Starting Grid":"Return to Weekend Prep",()=>{
            if(weekendFlow.RaceReady)Qualifying();else WeekendPage();
        },weekendFlow.RaceReady,false);

        F1DarkCard(24,96,1552,556,false,F1CardDark);
        var order=a.Ranked();
        for(int i=0;i<order.Length;i++){
            var c=a.cars[order[i]];var tc=TeamTint(roster.slotTeam(c.id/2).color);
            float x=42+(i/12)*768f,y=112+(i%12)*44f;
            var row=Block(screen,x,y,748,38,c.player?F1ActiveWhite:F1CardRow);SkinRound(row.GetComponent<Image>());row.GetComponent<Image>().raycastTarget=false;
            ChildBox(row.transform,748,38,0,5,6,28,tc,false,false);
            ChildText(row.transform,748,38,(i+1).ToString("00"),14,0,46,38,17,c.player?F1ActiveInk:(i<3?F1Amber:F1Sub),TextAnchor.MiddleCenter,true);
            ChildText(row.transform,748,38,roster.slotDriver(c.id).name.ToUpperInvariant(),66,0,360,38,16,c.player?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
            ChildText(row.transform,748,38,c.laps+" L  /  "+FormatLap(c.best),434,0,298,38,16,c.player?F1ActiveInk:F1RibbonCyan,TextAnchor.MiddleRight,true);
        }
        for(int d=0;d<2;d++){
            float x=24+d*786f;var driver=weekend.drivers[d];var c=a.cars[roster.playerSlot(d)];
            string changed=string.Join("  •  ",Enumerable.Range(0,5).Where(k=>driver.setup[k]!=a.initialSetup[d][k]).Select(k=>Weekend.SETUP[k]+" "+weekend.SetupValue(d,k)));
            F1DarkCard(x,668,766,120,d==0,F1CardDark);
            HqLine(x+4,672,758,3,TeamTint(roster.sourceTeam(team).color));
            HqText(screen,roster.slotDriver(c.id).name.ToUpperInvariant()+"   ·   "+Mathf.RoundToInt(driver.confidence*100)+"% FIT   ·   "+Mathf.RoundToInt(weekend.Familiarity(d)*100)+"% FAMILIAR",x+20,680,726,34,18,F1RibbonCyan,TextAnchor.MiddleLeft,true);
            HqText(screen,(driver.autoChanges-a.initialAutoChanges[d])+" auto adjustments  /  "+(string.IsNullOrEmpty(changed)?"No net setup changes":changed),x+20,718,726,56,16,White,TextAnchor.UpperLeft,false);
        }
        HqButton(weekendFlow.RaceReady?"VIEW FINAL GRID  ›":"CONTINUE TO WEEKEND  ›",1050,806,526,66,()=>{if(weekendFlow.RaceReady)Qualifying();else WeekendPage();},true,true,19);
    }
    void StartHeadlessRace(){
        if(simulating||startingRace||race!=null||weekendFlow==null||!weekendFlow.RaceReady)return;
        if(!weekend.stockValid(0)||!weekend.stockValid(1)||!weekend.dryRule(0)||!weekend.dryRule(1)){
            var p=Modal("STRATEGY INVALID","Plan needs fresh sets and two dry compounds or wet tyres.");
            Btn(p,"RETURN TO PLAN",440,420,720,88,WeekendPage,true);return;
        }
        try{race=CreateRaceSimulation();recorded=false;DestroySessionWorld();formation=new FormationLap(race);SimulateRace();}
        catch(Exception e){RaceStartFailed(null,e,"Preparing race simulation");}
    }
    void SimulateRace(){
        if(simulating||race==null||recorded)return;
        ClearPauseOverlay();if(world){world.FreezePresentation();world.SetLaunchAudio(false);}cam.enabled=false;
        introTime=lightTime=-1;speed=0;simulating=true;
        NewPage("SIMULATING RACE",track.name);
        F1DarkCard(240,236,1120,360,true,F1CardDark);
        HqLine(244,240,1112,4,F1Red);
        HqText(screen,track.country.ToUpperInvariant()+" GRAND PRIX  ·  LIVE RACE SIMULATION",280,278,1040,42,24,F1RibbonCyan,TextAnchor.MiddleCenter,true);
        var progress=HqText(screen,"Starting race simulation…",280,356,1040,86,34,White,TextAnchor.MiddleCenter,true);
        HqText(screen,"The race engine runs the remaining laps and applies the existing team pit strategies.",280,468,1040,80,20,F1Sub,TextAnchor.MiddleCenter,false);
        StartCoroutine(SimulateRaceTicks(progress));
    }
    IEnumerator SimulateRaceTicks(Text progress){
        // A skip requested before lights out must still restore the starting
        // grid through the real formation model before scoring any race laps.
        while(formation!=null&&!formation.Complete){
            if(applicationSuspended){yield return null;continue;}
            float deadline=Time.realtimeSinceStartup+.009f;
            do {formation.Advance(.05f);}while(!formation.Complete&&Time.realtimeSinceStartup<deadline);
            if(progress)progress.text="COMPLETING FORMATION LAP";
            yield return null;
        }
        formation=null;race.presentationTime=0;
        while(!race.complete){
            if(applicationSuspended){yield return null;continue;}
            float deadline=Time.realtimeSinceStartup+.009f;
            do {weekend.update(race);race.tick(.05f);}while(!race.complete&&Time.realtimeSinceStartup<deadline);
            if(progress)progress.text="RACE CLOCK  "+FormatClock((int)race.time)+"   •   LAP "+Math.Min(race.laps,race.cars[race.order[0]].lap+1)+"/"+race.laps;
            yield return null;
        }
        simulating=false;FinishAndRecordRace();
    }
}
}
