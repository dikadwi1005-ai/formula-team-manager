using System;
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
    void ConnectChannel(){
        if(!UpdaterReady()||!updateToken)return;
        string value=updateToken.text;updateToken.text="";
        if(!updater.CallStatic<bool>("setToken",updateActivity,value)){updateDescription="Could not securely save token";if(updateStatus)updateStatus.text=updateDescription;return;}
        CheckChannel();
    }
    void DisconnectChannel(){if(UpdaterReady())updater.CallStatic("clearToken",updateActivity);}
    void ChannelAction(){
        if(!UpdaterReady())return;
        if(updateState=="available")updater.CallStatic("download",updateActivity);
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
    void ConnectChannel(){CheckChannel();}
    void DisconnectChannel(){}
    void ChannelAction(){CheckChannel();}
    void PollNativeChannel(){}
#endif
    void StartUpdateChannel(){if(updateAutoCheck)return;updateAutoCheck=true;if(ChannelConnected())CheckChannel();}
    void TickUpdateChannel(float dt){
        updatePoll+=dt;if(updatePoll<.4f)return;updatePoll=0;PollNativeChannel();
        string description=updateState=="downloading"?updateDescription+"  •  "+updatePercent+"%":updateDescription;
        if(menuUpdateStatus&&updateState=="available"&&PlayerPrefs.GetInt("autoDownloadUpdates",1)==1){ChannelAction();updateState="downloading";}
        if(menuUpdateStatus)menuUpdateStatus.text=updateState=="available"?"UPDATE "+updateVersion+" AVAILABLE":updateState=="downloading"?"DOWNLOADING "+updatePercent+"%":updateState=="ready"?"UPDATE READY — SETTINGS":"";
        if(updateStatus)updateStatus.text=description;
        if(updateAction){ButtonText(updateAction).text=updateState=="available"?"DOWNLOAD "+updateVersion:updateState=="ready"?"INSTALL UPDATE":updateState=="downloading"?"DOWNLOADING":updateState=="checking"?"CHECKING":"CHECK FOR UPDATE";updateAction.interactable=updateState!="downloading"&&updateState!="checking"&&updateState!="installing"&&updateState!="verifying";}
    }
    void UpdateSettings(){
        NewPage("ONLINE UPDATE","PRIVATE CHANNEL  /  v"+Application.version);
        Block(screen,28,110,1544,610,Panel);Label(screen,"IN-PLACE APK UPDATES",54,130,1450,56,30,White);
        Label(screen,"Release channel checks the project's private GitHub Actions artifacts. Use a fine-grained token limited to this repository with Actions: Read only. The game stores it using Android Keystore. Never paste a GitHub password.",54,202,1485,122,23,Muted);
        updateToken=Entry("Private channel access token (optional)","",344,54,1050);updateToken.contentType=InputField.ContentType.Password;updateToken.inputType=InputField.InputType.Password;updateToken.ForceLabelUpdate();
        Btn(screen,"CONNECT",1130,380,414,62,ConnectChannel,true);
        updateStatus=Label(screen,updateDescription,54,453,1488,80,25,White);
        updateAction=Btn(screen,"CHECK FOR UPDATE",54,552,600,75,ChannelAction,true);
        Btn(screen,"DISCONNECT",676,552,320,75,DisconnectChannel);
        Btn(screen,PlayerPrefs.GetInt("autoDownloadUpdates",1)==1?"AUTO DL: ON":"AUTO DL: OFF",1017,552,525,75,()=>{PlayerPrefs.SetInt("autoDownloadUpdates",1-PlayerPrefs.GetInt("autoDownloadUpdates",1));UpdateSettings();});
        Label(screen,"Android verifies the signing certificate and displays its install confirmation. Career saves remain untouched for an in-place update.",54,642,1485,59,20,Muted);
        Btn(screen,"STABLE / MAIN",28,723,748,54,()=>SelectUpdateChannel("main"),SelectedUpdateChannel()=="main");
        Btn(screen,"RRACING / SOURCE",796,723,776,54,()=>SelectUpdateChannel("rracing-v031-source"),SelectedUpdateChannel()=="rracing-v031-source");
        Btn(screen,"BACK",28,790,300,80,Settings);
        TickUpdateChannel(1f);
    }
}
}
