using System;
using System.Collections;
using System.Linq;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    float checkpointAt;bool checkpointEnabled;string checkpointConfiguration,checkpointError;
    string CheckpointRoster()=>string.Join("|",Enumerable.Range(0,roster.carCount()).Select(i=>roster.slotDriver(i).id));
    string CheckpointConfiguration()=>CheckpointFile.Digest(LoadText("grid-tuning")+LoadText("season-2026")+LoadText("Tracks/"+track.key));
    string LoadText(string key){try{string lp=LivePatchFile(key);if(System.IO.File.Exists(lp))return System.IO.File.ReadAllText(lp);}catch(Exception){}var asset=Resources.Load<TextAsset>("Gridforge/"+key);if(!asset)throw new InvalidOperationException("Missing checkpoint context");return asset.text;}
    void BeginCheckpoint(){checkpointEnabled=false;checkpointAt=Time.unscaledTime+45;try{checkpointConfiguration=CheckpointConfiguration();CheckpointFile.Open(team);checkpointEnabled=true;}catch(Exception e){checkpointError=e.Message;status="WEEKEND SAVE UNAVAILABLE: "+e.Message;Debug.LogWarning(status);}}
    void SaveCheckpoint(){
        if(!checkpointEnabled||CheckpointFile.Busy||weekend==null||weekendFlow==null||startingRace||sessionLoading||recorded&&race!=null)return;
        try{
            checkpointError=null;
            var s=new SessionCheckpoint{team=team,year=career.year,round=career.round,venue=venue,venueKey=track.key,laps=weekend.laps,weather=rain,careerMode=careerRace,configuration=checkpointConfiguration,rosterKey=CheckpointRoster(),completed=weekendFlow.Completed,activeSession=weekendFlow.Active!=null,hasRace=race!=null,hasFormation=formation!=null,lights=lightTime,release=lightRelease,camera=world?world.CameraMode:sessionWorld?sessionWorld.CameraMode:0,focus=world?world.FocusCar:sessionWorld?managedFocus:roster.playerSlot(0),seed=race!=null?race.Seed:0,weekend=CheckpointState.Capture(weekend),flow=CheckpointState.Capture(weekendFlow)};
            if(race!=null)s.race=CheckpointState.Capture(race);
            if(formation!=null)s.formation=CheckpointState.Capture(formation);
            CheckpointFile.Save(s);checkpointAt=Time.unscaledTime+45;
        }catch(Exception e){checkpointError=e.Message;status="WEEKEND SAVE FAILED: "+e.Message;Debug.LogWarning(status);}
    }
    void TickCheckpoint(){if(Time.unscaledTime>=checkpointAt){checkpointAt=Time.unscaledTime+45;SaveCheckpoint();}}
    SessionCheckpoint checkpointSession;
    void ApplyCheckpointSessionCamera(){if(checkpointSession==null)return;var s=checkpointSession;checkpointSession=null;managedFocus=s.focus;sessionWorld.SelectCamera(s.camera);UpdateManagedWorld();PauseCurrent();}
    bool checkpointExiting;
    IEnumerator SaveAndExitCheckpoint(){
        if(checkpointExiting)yield break;checkpointExiting=true;
        if(!checkpointEnabled){checkpointExiting=false;var p=Modal("SAVE UNAVAILABLE",checkpointError??"This session cannot currently be saved.");Btn(p,"BACK TO SESSION",440,420,720,88,PauseHome);yield break;}
        while(CheckpointFile.Busy)yield return null;
        SaveCheckpoint();while(CheckpointFile.Busy)yield return null;
        checkpointExiting=false;
        if(checkpointError!=null||CheckpointFile.Failure!=null){var p=Modal("SAVE FAILED",checkpointError??CheckpointFile.Failure);Btn(p,"BACK TO SESSION",440,420,720,88,PauseHome);yield break;}
        checkpointEnabled=false;ClearPauseOverlay();EndWorld();MainMenu();
    }
    void ResumeCheckpoint(){
        if(CheckpointFile.Busy){status="Weekend save is still finishing";HQ();return;}
        try{
            checkpointEnabled=false;
            var s=CheckpointFile.Load(team);
            if(s.team!=team||s.venue<0||s.venue>=calendar.venues.Length||calendar.venues[s.venue].key!=s.venueKey||s.rosterKey!=CheckpointRoster()||s.laps<1||s.laps>100||s.careerMode&&(s.year!=career.year||s.round!=career.round))throw new InvalidOperationException("Saved weekend no longer matches this career");
            var pendingTrack=new Track(s.venueKey,Load<VenueData>("Tracks/"+s.venueKey),tuning.bahrainLine);
            string config=CheckpointFile.Digest(LoadText("grid-tuning")+LoadText("season-2026")+LoadText("Tracks/"+s.venueKey));
            if(config!=s.configuration)throw new InvalidOperationException("Saved weekend uses different circuit or tuning data");
            var w=new Weekend(pendingTrack,s.laps,s.weather,roster);CheckpointState.Restore(w,s.weekend);
            var flow=new WeekendFlow(w);flow.PrepareCheckpointSlots(s.completed,s.activeSession);CheckpointState.Restore(flow,s.flow);
            RaceSim restored=null;FormationLap lap=null;
            if(s.hasRace){
                restored=new RaceSim(pendingTrack,s.laps,w.drivers[0].compound[0],w.drivers[1].compound[0],s.weather,s.seed,roster);
                if(s.hasFormation)lap=new FormationLap(restored);
                CheckpointState.Restore(restored,s.race);if(lap!=null)CheckpointState.Restore(lap,s.formation);
                if(restored.order.Distinct().Count()!=roster.carCount()||restored.order.Any(i=>i<0||i>=roster.carCount())||!JavaMath.Finite(restored.time)||restored.time<0||restored.cars.Any(c=>!JavaMath.Finite(c.d)||!JavaMath.Finite(c.lane)||!JavaMath.Finite(c.speed)||c.tyre<0||c.tyre>4||c.pit<0||c.pit>4))throw new InvalidOperationException("Invalid saved race state");
            }
            EndWorld();venue=s.venue;track=pendingTrack;rain=s.weather;careerRace=s.careerMode;weekend=w;weekendFlow=flow;race=restored;formation=lap;recorded=false;introTime=-1;lightTime=s.lights;lightRelease=s.release;BeginCheckpoint();
            if(race!=null){
                startingRace=true;NewPage("RESUMING WEEKEND",track.name);
                F1DarkCard(240,248,1120,340,true,F1CardDark);HqLine(244,252,1112,4,F1RibbonCyan);
                HqText(screen,track.country.ToUpperInvariant()+" GRAND PRIX  ·  CHECKPOINT RESTORE",280,292,1040,42,24,F1RibbonCyan,TextAnchor.MiddleCenter,true);
                var label=HqText(screen,"Restoring circuit and cars…",280,368,1040,80,32,White,TextAnchor.MiddleCenter,true);
                StartCoroutine(LoadCheckpointWorld(s,label));
            }
            else if(flow.Active!=null){checkpointSession=s;OpenManagedSession();}else WeekendPage();
        }catch(Exception e){
            status="WEEKEND RETAINED — "+e.Message;NewPage("CANNOT RESUME WEEKEND","Your saved file has not been overwritten");
            F1DarkCard(120,164,1360,560,false,F1CardDark);HqLine(124,168,1352,4,F1Red);
            HqText(screen,status,168,220,1264,220,24,White,TextAnchor.UpperLeft,false);
            HqButton("←  RETURN TO HQ",168,588,480,76,HQ,true,true,20);
        }
    }
    IEnumerator LoadCheckpointWorld(SessionCheckpoint s,Text label){
        var pending=new GameObject("Recovered race broadcast").AddComponent<RaceWorld>();Exception error;
        using(var gate=new RaceLoadGate(pending.SetupAsync(race,cam,message=>{if(label)label.text=message;}))){while(gate.Advance())yield return gate.Current;error=gate.Error;if(error==null&&!pending.Ready)error=new InvalidOperationException("Recovered world not ready");}
        startingRace=false;
        if(error!=null){checkpointEnabled=false;RaceStartFailed(pending,error,"Restoring saved weekend");yield break;}
        world=pending;cam.enabled=true;accum=managedAccum=0;speed=1;
        if(formation!=null){if(s.lights>=0){StartingLightsPage();lightTime=s.lights;lightRelease=s.release;}else FormationPage();}
        else RacePage();
        world.SelectCamera(s.camera);world.Focus(s.focus);world.UpdateWorld(1);PauseCurrent();
    }
}
}
