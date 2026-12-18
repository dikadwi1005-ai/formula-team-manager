using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    Text updateStatus,menuUpdateStatus;Button updateAction;InputField updateToken;float updatePoll;bool updateAutoCheck;
    string updateState="idle",updateVersion="",updateDescription="Connect private channel",updatePercent="0";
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
        if(updateState=="available"){RequestAndroidNotifications();updater.CallStatic("download",updateActivity);}
        else if(updateState=="ready")updater.CallStatic("install",updateActivity);
        else CheckChannel();
    }
    void PollNativeChannel(){
        if(!UpdaterReady())return;try{var parts=updater.CallStatic<string>("getState").Split('|');if(parts.Length==4){updateState=parts[0];updateVersion=parts[1];updatePercent=parts[2];updateDescription=parts[3];}}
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
        string description=updateState=="downloading"?updateDescription+"  •  "+updatePercent+"%":updateDescription;
        if(menuUpdateStatus&&updateState=="available"&&PlayerPrefs.GetInt("autoDownloadUpdates",1)==1){ChannelAction();updateState="downloading";}
        if(menuUpdateStatus)menuUpdateStatus.text=updateState=="available"?"UPDATE "+updateVersion+" AVAILABLE":updateState=="downloading"?"DOWNLOADING "+updatePercent+"%":updateState=="ready"?"UPDATE READY — TAP SETTINGS":"";
        if(updateStatus)updateStatus.text=description;
        if(updateAction){ButtonText(updateAction).text=updateState=="available"?"DOWNLOAD "+updateVersion:updateState=="ready"?"INSTALL UPDATE":updateState=="downloading"?"DOWNLOADING ("+updatePercent+"%)":updateState=="checking"?"CHECKING":"CHECK FOR UPDATE";updateAction.interactable=updateState!="downloading"&&updateState!="checking"&&updateState!="installing"&&updateState!="verifying";}
    }
    void UpdateSettings(){
        NewPage("ONLINE UPDATE","PRIVATE CHANNEL  ·  v"+Application.version);
        HqCard(28,104,1544,616,"IN-PLACE BACKGROUND APK UPDATES",F1Teal,"FOREGROUND SERVICE");
        HqText(screen,"Downloads run in an Android Foreground Service with a progress notification even if you close the game. Uses a read-only GitHub Actions token stored securely in Android Keystore.",54,166,1488,76,20,F1Sub);
        updateToken=Entry("Private channel access token (optional)","",266,54,1050);updateToken.contentType=InputField.ContentType.Password;updateToken.inputType=InputField.InputType.Password;updateToken.ForceLabelUpdate();
        Btn(screen,"CONNECT",1130,302,414,62,ConnectChannel,true);
        updateStatus=HqText(screen,updateDescription,54,392,1488,72,22,White,TextAnchor.MiddleLeft,true);
        updateAction=Btn(screen,"CHECK FOR UPDATE",54,484,520,76,ChannelAction,true);
        Btn(screen,"DISCONNECT",592,484,260,76,DisconnectChannel);
        Btn(screen,PlayerPrefs.GetInt("autoDownloadUpdates",1)==1?"AUTO DL: ON":"AUTO DL: OFF",870,484,310,76,()=>{PlayerPrefs.SetInt("autoDownloadUpdates",1-PlayerPrefs.GetInt("autoDownloadUpdates",1));UpdateSettings();},PlayerPrefs.GetInt("autoDownloadUpdates",1)==1);
        Btn(screen,RemindersEnabled()?"NOTIF: ON":"NOTIF: OFF",1198,484,344,76,()=>{bool next=!RemindersEnabled();SetRemindersEnabled(next);if(next)RequestAndroidNotifications();UpdateSettings();},RemindersEnabled());
        HqText(screen,"Background download verifies SHA-256 & signing key automatically. Comeback reminders are limited to at most 1 notification every 24–48 hours.",54,584,1488,64,18,F1Sub);
        Btn(screen,"STABLE / MAIN",28,726,748,54,()=>SelectUpdateChannel("main"),SelectedUpdateChannel()=="main");
        Btn(screen,"RRACING / SOURCE",796,726,776,54,()=>SelectUpdateChannel("rracing-v031-source"),SelectedUpdateChannel()=="rracing-v031-source");
        Btn(screen,"BACK",28,796,300,76,Settings);
        TickUpdateChannel(1f);
    }
}
}
