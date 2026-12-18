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
        var p=Block(screen,0,0,W,H,new Color(.020f,.028f,.046f,.94f));
        pauseOverlay=p.gameObject;p.SetAsLastSibling();
        Block(p,23,23,1554,854,F1Border).GetComponent<Image>().raycastTarget=false;
        Block(p,24,24,1552,852,F1Card).GetComponent<Image>().raycastTarget=false;
        Block(p,24,24,1552,5,F1Red).GetComponent<Image>().raycastTarget=false;
        HqText(p,title,62,48,1476,76,34,White,TextAnchor.MiddleLeft,true,true);
        HqText(p,subtitle,62,126,1476,48,21,F1Sub,TextAnchor.MiddleLeft,true);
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
        Btn(p,"RESUME SESSION",440,212,720,88,ResumeCurrent,true);
        Btn(p,"SETTINGS",440,323,720,88,PauseSettings);
        bool timed=managedClock!=null&&a!=null;
        if(timed)Btn(p,a.Finished?"VIEW RESULTS":"SIMULATE REMAINING SESSION",440,434,720,88,SimulateSession);
        else Btn(p,"SIMULATE REMAINING RACE",440,434,720,88,SimulateRace);
        Btn(p,"RETURN TO MAIN MENU",440,545,720,88,PauseQuit);
        Label(p,"The race clock, starting lights and engine audio are paused.",110,712,1380,78,21,Muted,TextAnchor.MiddleCenter);
    }
    void PauseQuit(){
        var p=Modal("SAVE AND LEAVE?","Save the current weekend and resume it later from the main menu.");
        Btn(p,"CANCEL / BACK",250,405,530,92,PauseHome,true);
        Btn(p,"SAVE AND EXIT",820,405,530,92,()=>StartCoroutine(SaveAndExitCheckpoint()));
    }
    void PauseSettings(){
        var p=Modal("PAUSED • SETTINGS","Graphics, frame limit and audio can be changed without restarting the session.");
        Label(p,"GRAPHICS QUALITY",65,202,1470,55,25,Accent);
        string[] names={"BALANCED","HIGH","ULTRA"};
        for(int i=0;i<3;i++){int q=i;Btn(p,names[q],65+i*497,260,474,85,()=>{Quality(q);PlayerPrefs.Save();PauseSettings();},quality==q);}
        Label(p,"FRAME LIMIT",65,376,1470,48,25,Accent);
        Btn(p,"30 FPS",65,435,466,85,()=>{Application.targetFrameRate=30;PlayerPrefs.SetInt("fps",30);PlayerPrefs.Save();PauseSettings();},Application.targetFrameRate==30);
        Btn(p,"60 FPS",565,435,466,85,()=>{Application.targetFrameRate=60;PlayerPrefs.SetInt("fps",60);PlayerPrefs.Save();PauseSettings();},Application.targetFrameRate==60);
        Btn(p,PlayerPrefs.GetInt("engineAudio",1)==1?"ENGINE AUDIO ON":"ENGINE AUDIO OFF",1065,435,470,85,()=>{PlayerPrefs.SetInt("engineAudio",1-PlayerPrefs.GetInt("engineAudio",1));PlayerPrefs.Save();PauseSettings();},PlayerPrefs.GetInt("engineAudio",1)==1);
        Btn(p,profilerVisible?"PROFILER ON":"PROFILER OFF",65,550,470,82,()=>{profilerVisible=!profilerVisible;PlayerPrefs.SetInt("showProfiler",profilerVisible?1:0);PlayerPrefs.Save();PauseSettings();},profilerVisible);
        Btn(p,"BACK TO PAUSE",65,750,470,78,PauseHome,true);
        Label(p,"Online updates are available in the main-menu settings.",560,750,970,78,20,Muted);
    }
    void ShowEngineering(int seat,bool live){
        var d=weekend.drivers[seat];var p=Modal("CAR ENGINEERING / "+roster.slotDriver(roster.playerSlot(seat)).name,
            "Estimated fit "+Mathf.RoundToInt(d.confidence*100)+"%   •   familiarity "+Mathf.RoundToInt(weekend.Familiarity(seat)*100)+"%   •   "+d.feedbackLaps+" laps since last change");
        bool canTune=weekendFlow.Completed<3&&(!live||(weekendFlow.Active!=null&&!weekendFlow.Active.IsQualifying));
        Label(p,"MECHANICAL / AERO PARAMETERS",65,190,730,55,23,Accent);
        Label(p,"DRIVER HANDLING REPORT",835,190,685,55,23,Accent);
        for(int k=0;k<5;k++){
            int part=k;float y=253+k*81;
            Block(p,65,y,715,68,Panel2);
            Label(p,Weekend.SETUP[k],80,y,232,68,22,White);
            Label(p,weekend.SetupValue(seat,k),315,y,180,68,23,White);
            foreach(int delta in new[]{-1,1}){
                int step=delta;
                Btn(p,step<0?"−":"+",step<0?506:637,y+5,124,58,()=>{
                    if(live)weekendFlow.Active.TuneSetup(roster.playerSlot(seat),part,step);else weekend.Tune(seat,part,step);
                    ShowEngineering(seat,live);
                }).interactable=canTune;
            }
            Label(p,Weekend.HANDLING[k],835,y,352,32,21,White);
            Label(p,weekend.feedback(seat,k),1193,y,328,32,20,d.feedbackLaps>=3?Accent:Muted,TextAnchor.MiddleRight);
            Block(p,835,y+42,686,12,new Color(.21f,.26f,.33f));
            float fit=weekend.FeedbackQuality(seat,k);if(fit>0)Block(p,835,y+42,686*fit,12,Color.Lerp(new Color(.85f,.43f,.23f),Accent,fit));
        }
        Label(p,canTune?"Complete at least 3 flying laps for a usable report. Changing a setting invalidates that report; the five handling traits interact.":"Setup locked for qualifying and race.",65,685,1460,55,20,Muted);
        Btn(p,live?"BACK TO SESSION":"BACK TO PREPARATION",65,755,520,80,()=>{if(live){ResumeCurrent();RefreshManaged();}else{ClearPauseOverlay();WeekendPage();}},true);
    }
    void SimulateSession(){
        if(simulating||weekendFlow==null||weekendFlow.RaceReady)return;
        var a=weekendFlow.OpenNext();
        if(a.Finished){ShowSessionResults(a);return;}
        a.EnableAutoManagement();ClearPauseOverlay();if(sessionWorld)sessionWorld.FreezePresentation();
        managedClock=null;managedMap=null;cam.enabled=false;simulating=true;
        NewPage("SIMULATING "+WeekendFlow.Names[a.index],track.name);
        var msg=Label(screen,"",80,330,1440,96,34,White,TextAnchor.MiddleCenter);
        Label(screen,"AI runs actual timed laps, adapts tyre and run plan, and develops the setup in practice.",80,448,1440,112,24,Muted,TextAnchor.MiddleCenter);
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
        NewPage(WeekendFlow.Names[a.index]+" CLASSIFICATION",a.AutoManaged?"ENGINEER-MANAGED SIMULATION":"MANAGED SESSION");
        var order=a.Ranked();
        for(int i=0;i<order.Length;i++){
            var c=a.cars[order[i]];float x=24+i/12*786,y=98+i%12*46;
            Block(screen,x,y,766,42,c.player?Panel2:Panel);
            Label(screen,(i+1).ToString("00")+"  "+roster.slotDriver(c.id).name,x+10,y,385,42,21,White);
            Label(screen,c.laps+" L  /  "+FormatLap(c.best),x+400,y,350,42,21,Muted,TextAnchor.MiddleRight);
        }
        for(int d=0;d<2;d++){
            float x=24+d*786;var driver=weekend.drivers[d];var c=a.cars[roster.playerSlot(d)];
            string changed=string.Join("  •  ",Enumerable.Range(0,5).Where(k=>driver.setup[k]!=a.initialSetup[d][k]).Select(k=>Weekend.SETUP[k]+" "+weekend.SetupValue(d,k)));
            Block(screen,x,664,766,116,Panel);
            Label(screen,roster.slotDriver(c.id).name+"   •   "+Mathf.RoundToInt(driver.confidence*100)+"% fit   •   "+Mathf.RoundToInt(weekend.Familiarity(d)*100)+"% familiar",x+12,670,742,34,20,Accent);
            Label(screen,(driver.autoChanges-a.initialAutoChanges[d])+" auto adjustments  /  "+(string.IsNullOrEmpty(changed)?"No net setup changes":changed),x+12,711,742,62,18,White);
        }
        Btn(screen,weekendFlow.RaceReady?"VIEW FINAL GRID":"CONTINUE TO WEEKEND",1050,804,526,72,()=>{if(weekendFlow.RaceReady)Qualifying();else WeekendPage();},true);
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
        var progress=Label(screen,"",80,330,1440,96,34,White,TextAnchor.MiddleCenter);
        Label(screen,"The race engine runs the remaining laps and applies the existing team pit strategies.",80,448,1440,100,24,Muted,TextAnchor.MiddleCenter);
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
