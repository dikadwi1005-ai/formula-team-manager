using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using System.Collections;
using System.IO;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    Text updateStatus,menuUpdateStatus;Button updateAction;InputField updateToken;float updatePoll;bool updateAutoCheck;
    string updateState="idle",updateVersion="",updateDescription="Connect private channel",updatePercent="0";
    bool livePatchBusy,livePatchReady;string livePatchStatus="OTA Live Data: Ready";
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaClass updater;
    AndroidJavaObject updateActivity;
    bool UpdaterReady(){
        try{if(updater==null){updater=new AndroidJavaClass("com.gridforge.update.GridforgeUpdate");using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))updateActivity=unity.GetStatic<AndroidJavaObject>("currentActivity");}return updateActivity!=null;}
        catch(Exception){updateDescription="Android update bridge unavailable";return false;}
    }
    bool ChannelConnected()=>UpdaterReady()&&updater.CallStatic<bool>("hasToken",updateActivity);
    string SelectedUpdateChannel()=>UpdaterReady()?updater.CallStatic<string>("getChannel",updateActivity):"main";
    void SelectUpdateChannel(string branch){if(UpdaterReady()&&updater.CallStatic<bool>("setChannel",updateActivity,branch)){updateState="idle";updateVersion="";updateDescription="Channel selected. Check for an existing update.";}UpdateSettings();}
    void CheckChannel(){if(UpdaterReady())updater.CallStatic("check",updateActivity);}
    void SyncStagedUpdate(){if(UpdaterReady())updater.CallStatic("syncStaged",updateActivity);}
    void RequestAndroidNotifications(){if(UpdaterReady())updater.CallStatic("requestNotificationPermission",updateActivity);}
    bool RemindersEnabled()=>UpdaterReady()&&updater.CallStatic<bool>("areRemindersEnabled",updateActivity);
    void SetRemindersEnabled(bool enabled){if(UpdaterReady())updater.CallStatic("setRemindersEnabled",updateActivity,enabled);}
    void CancelAndroidReminders(){if(UpdaterReady())updater.CallStatic("cancelReminders",updateActivity);}
    void ScheduleAndroidReminder(int delayMinutes,string title,string body){if(UpdaterReady())updater.CallStatic("scheduleReminder",updateActivity,delayMinutes,title,body);}
    string AppSigningCertSha256()=>UpdaterReady()?updater.CallStatic<string>("getAppCertSha256",updateActivity):"";
    void ConnectChannel(){
        if(!UpdaterReady()||!updateToken)return;
        string value=updateToken.text;updateToken.text="";
        if(!updater.CallStatic<bool>("setToken",updateActivity,value)){updateDescription="Could not securely save token";if(updateStatus)updateStatus.text=updateDescription;return;}
        RequestAndroidNotifications();
        CheckChannel();
    }
    void DisconnectChannel(){if(UpdaterReady())updater.CallStatic("clearToken",updateActivity);}
    void ChannelAction(){
        if(!UpdaterReady())return;
        if(updateState=="available"||updateState=="paused"||(updateState=="error"&&!string.IsNullOrEmpty(updateVersion))){RequestAndroidNotifications();updater.CallStatic("download",updateActivity);}
        else if(updateState=="ready")updater.CallStatic("install",updateActivity);
        else CheckChannel();
    }
    void PollNativeChannel(){
        if(!UpdaterReady())return;try{var parts=updater.CallStatic<string>("getState").Split(new[]{'|'},4);if(parts.Length==4){updateState=parts[0];updateVersion=parts[1];updatePercent=parts[2];updateDescription=parts[3];}}
        catch(Exception){updateDescription="Update bridge unavailable";}
    }
#else
    bool ChannelConnected()=>false;
    string SelectedUpdateChannel()=>"main";
    void SelectUpdateChannel(string branch){updateDescription="Channel selection is available on Android";UpdateSettings();}
    void CheckChannel(){updateDescription="Online installation is available in Android builds";}
    void SyncStagedUpdate(){}
    void RequestAndroidNotifications(){}
    bool RemindersEnabled()=>PlayerPrefs.GetInt("remindersEnabled",1)==1;
    void SetRemindersEnabled(bool enabled){PlayerPrefs.SetInt("remindersEnabled",enabled?1:0);PlayerPrefs.Save();}
    void CancelAndroidReminders(){}
    void ScheduleAndroidReminder(int delayMinutes,string title,string body){}
    string AppSigningCertSha256()=>"";
    void ConnectChannel(){CheckChannel();}
    void DisconnectChannel(){}
    void ChannelAction(){CheckChannel();}
    void PollNativeChannel(){}
#endif
    void StartUpdateChannel(){
        if(updateAutoCheck)return;updateAutoCheck=true;
        CancelAndroidReminders();
        SyncStagedUpdate();
        if(ChannelConnected())CheckChannel();
        StartCoroutine(SyncLiveHotPatch(false));
    }
    void ScheduleSmartComebackReminder(){
        if(!RemindersEnabled()||roster==null||career==null||calendar==null)return;
        var tName=roster.sourceTeam(team).name;
        var ev=calendar.venues[Mathf.Clamp(career.round,0,calendar.venues.Length-1)];
        // Varied, context-aware, non-spammy reminders (strictly 1 scheduled at a time):
        if(!string.IsNullOrEmpty(onlineRoomCode)&&onlineLeagueStatus=="WAITING_FOR_RIVAL"){
            ScheduleAndroidReminder(360,"Online League "+onlineRoomCode,"Menunggu lawan online bergabung di grid 12 tim. Cek lobby Pitwall!");
            return;
        }
        if(CheckpointFile.Exists(team)){
            ScheduleAndroidReminder(1440,"Pitwall Menunggu — "+tName,"Akhir pekan balap di "+ev.country+" belum selesai. Lanjutkan strategi dari Pitwall!");
            return;
        }
        if(career.job>=0&&career.job<Career.PARTS.Length){
            ScheduleAndroidReminder(2160,"Update R&D — "+tName,"Pengembangan "+Career.PARTS[career.job]+" sedang berjalan menuju Round "+(career.due+1)+". Siapkan mobilmu!");
            return;
        }
        int pick=Mathf.Abs((career.round+career.year+team)%3);
        string title,body;
        if(pick==0){
            title="Grid 2026 Siap — "+ev.country+" GP";
            body=tName+" menunggu komandomu untuk Round "+(career.round+1)+" di "+ev.name+".";
        }else if(pick==1){
            title="Klasemen Konstruktor P"+career.constructorRank(team);
            body="Saatnya dorong "+tName+" naik peringkat! Lanjutkan musim "+career.year+" sekarang.";
        }else{
            title="Strategi Pitwall — "+tName;
            body="Pilih strategi ban & setup terbaik bersama "+roster.sourceTeam(team).drivers[0].name+" untuk balapan berikutnya.";
        }
        ScheduleAndroidReminder(2880,title,body);
    }
    void TickUpdateChannel(float dt){
        updatePoll+=dt;if(updatePoll<.4f)return;updatePoll=0;PollNativeChannel();
        bool hasSaved=!string.IsNullOrEmpty(updateVersion)&&updatePercent!="0"&&!string.IsNullOrEmpty(updatePercent);
        string description=updateState=="downloading"?updateDescription+"  •  "+updatePercent+"%":updateDescription;
        if(menuUpdateStatus&&updateState=="available"&&PlayerPrefs.GetInt("autoDownloadUpdates",1)==1){ChannelAction();updateState="downloading";}
        if(menuUpdateStatus)menuUpdateStatus.text=livePatchReady?"LIVE PATCH READY — TAP SETTINGS TO RESTART":updateState=="available"?(hasSaved?"RESUME UPDATE "+updateVersion+" ("+updatePercent+"%)":"UPDATE "+updateVersion+" AVAILABLE"):updateState=="downloading"?"DOWNLOADING "+updatePercent+"%":updateState=="ready"?"UPDATE READY — TAP SETTINGS":(updateState=="error"&&hasSaved)?"DOWNLOAD PAUSED ("+updatePercent+"%) — TAP SETTINGS TO RESUME":"";
        if(updateStatus)updateStatus.text=description;
        if(updateAction){
            string btn;
            if(updateState=="available")btn=hasSaved?"RESUME "+updateVersion+" ("+updatePercent+"%)":"DOWNLOAD "+updateVersion;
            else if(updateState=="paused"||(updateState=="error"&&!string.IsNullOrEmpty(updateVersion)))btn=hasSaved?"RESUME "+updateVersion+" ("+updatePercent+"%)":"RETRY "+updateVersion;
            else if(updateState=="ready")btn="INSTALL UPDATE";
            else if(updateState=="downloading")btn="DOWNLOADING ("+updatePercent+"%)";
            else if(updateState=="verifying")btn="VERIFYING...";
            else if(updateState=="checking")btn="CHECKING";
            else btn="CHECK FOR UPDATE";
            ButtonText(updateAction).text=btn;
            updateAction.interactable=updateState!="downloading"&&updateState!="checking"&&updateState!="installing"&&updateState!="verifying";
        }
    }
    void UpdateSettings(){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"ONLINE UPDATE",0,0,W,H);

        F1LightBackdrop(false);
        F1LightHeader("LIVE UPDATES","v"+Application.version,settingsReturn??(Action)Settings,false);
        F1ActionRibbon("Check Update","4x Parallel Resumable Channel",ChannelAction,false,false);

        int chIdx=SelectedUpdateChannel()=="rracing-v031-source"?1:0;
        F1SubTabBar(new[]{"STABLE / MAIN","RRACING / SOURCE"},chIdx,24,92,idx=>SelectUpdateChannel(idx==0?"main":"rracing-v031-source"));

        F1DarkCard(24,152,1552,636,true,F1CardDark);
        HqLine(28,156,1544,4,F1RibbonCyan);
        HqText(screen,"//",48,172,30,34,22,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"FAST RESUMABLE BACKGROUND APK UPDATES",80,172,960,34,22,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"4X PARALLEL • RESUME",1140,172,408,34,15,F1RibbonCyan,TextAnchor.MiddleRight,true);
        HqLine(48,214,1504,1,F1Divider);

        HqText(screen,"Uses 4 parallel connections in a Foreground Service with automatic chunk persistence. If the network drops or the app closes, tap Resume to continue from your saved progress instead of restarting from 0%.",48,232,1500,66,18,F1Sub,TextAnchor.UpperLeft,false);
        updateToken=Entry("PRIVATE CHANNEL ACCESS TOKEN (OPTIONAL)","",312,48,1080);updateToken.contentType=InputField.ContentType.Password;updateToken.inputType=InputField.InputType.Password;updateToken.ForceLabelUpdate();
        HqButton("CONNECT TOKEN",1148,342,400,64,ConnectChannel,true,true,18);

        var stBox=Block(screen,48,432,1500,68,F1CardSub);SkinRound(stBox.GetComponent<Image>());stBox.GetComponent<Image>().raycastTarget=false;
        HqLine(48,440,6,52,F1RibbonCyan);
        updateStatus=HqText(screen,updateDescription,70,432,1460,68,20,White,TextAnchor.MiddleLeft,true);

        updateAction=HqButton("CHECK FOR UPDATE",48,524,490,74,ChannelAction,true,true,19,"play");
        HqButton("DISCONNECT",556,524,256,74,DisconnectChannel,false,true,17);
        HqButton(PlayerPrefs.GetInt("autoDownloadUpdates",1)==1?"AUTO DL: ON":"AUTO DL: OFF",830,524,344,74,()=>{PlayerPrefs.SetInt("autoDownloadUpdates",1-PlayerPrefs.GetInt("autoDownloadUpdates",1));UpdateSettings();},PlayerPrefs.GetInt("autoDownloadUpdates",1)==1,true,17);
        HqButton(RemindersEnabled()?"NOTIF: ON":"NOTIF: OFF",1192,524,356,74,()=>{bool next=!RemindersEnabled();SetRemindersEnabled(next);if(next)RequestAndroidNotifications();UpdateSettings();},RemindersEnabled(),true,17);

        HqText(screen,livePatchStatus+"  •  Data/roster hot-patches apply via instant restart without APK reinstall; engine/3D/code updates require APK install.",48,618,1500,56,17,livePatchReady?F1RibbonCyan:F1Sub,TextAnchor.UpperLeft,false);
        HqButton(livePatchReady?"RESTART & APPLY PATCH":livePatchBusy?"SYNCING DATA...":"SYNC HOT-PATCH (NO APK)",48,690,460,64,()=>{if(livePatchReady)RestartAppClean();else if(!livePatchBusy)StartCoroutine(SyncLiveHotPatch(true));},livePatchReady,true,17);
        HqButton("←  BACK TO SETTINGS",24,804,340,66,Settings,false,true,18);
        TickUpdateChannel(1f);
    }
    void RestartAppClean(){
        livePatchReady=false;
        EndStudioShowcase();EndGaragePreview();DestroySessionWorld();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    IEnumerator SyncLiveHotPatch(bool refreshUi){
        if(livePatchBusy)yield break;
        livePatchBusy=true;livePatchStatus="OTA Live Data: Checking...";
        string branch=SelectedUpdateChannel();
        string baseUrl="https://raw.githubusercontent.com/dikadwi1005-ai/formula-team-manager/"+branch+"/assets/data/";
        string dir=Path.Combine(Application.persistentDataPath,"live-patch");
        bool changed=false;
        string[] keys={"season-2026","grid-tuning"};
        for(int i=0;i<keys.Length;i++){
            string k=keys[i];
            using(var req=UnityWebRequest.Get(baseUrl+k+".json")){
                req.timeout=12;
                yield return req.SendWebRequest();
                if(req.result!=UnityWebRequest.Result.Success)continue;
                string body=req.downloadHandler.text;
                if(string.IsNullOrWhiteSpace(body)||body.Length<60)continue;
                bool valid=false;
                try{
                    if(k=="season-2026"){var rd=JsonUtility.FromJson<RosterData>(body);valid=rd!=null&&rd.teams!=null&&rd.teams.Length==11;}
                    else{var gt=JsonUtility.FromJson<GridTuning>(body);valid=gt!=null&&gt.gridSpacing>0;}
                }catch(Exception){valid=false;}
                if(!valid)continue;
                string current=File.Exists(LivePatchFile(k))?File.ReadAllText(LivePatchFile(k)):(Resources.Load<TextAsset>("Gridforge/"+k)?.text??"");
                if(body.Trim()!=current.Trim()){
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(LivePatchFile(k),body);
                    changed=true;
                }
            }
        }
        livePatchBusy=false;
        if(changed){livePatchReady=true;livePatchStatus="OTA Live Data: New roster/tuning downloaded! Tap Restart to apply.";}
        else livePatchStatus="OTA Live Data: Up to date ("+branch+")";
        if(refreshUi&&updateStatus)UpdateSettings();
    }
}
}
