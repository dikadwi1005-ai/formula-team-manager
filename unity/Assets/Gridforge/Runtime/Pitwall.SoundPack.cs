using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine.Networking;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    bool soundPackBusy;
    Text soundPackStatus;AudioSource auditionSource;AudioClip auditionClip;Coroutine auditionLoad;int audioProfile,audioPage,eventPage;
    void SoundPackSettings(){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"RACE SOUND PACK",0,0,W,H);

        F1LightBackdrop(false);
        F1LightHeader("RACE SOUND PACK","2026 RECORDED SAMPLES",()=>{if(!soundPackBusy)Settings();},false);

        F1DarkCard(24,104,1552,670,true,F1CardDark);
        HqLine(28,108,1544,4,F1RibbonCyan);
        HqText(screen,"//",48,124,30,34,22,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"8 ENGINE PROFILES  /  89 MOBILE RECORDINGS",80,124,1040,34,22,White,TextAnchor.MiddleLeft,true);
        HqLine(48,166,1504,1,F1Divider);

        var stBox=Block(screen,48,186,1504,68,F1CardSub);SkinRound(stBox.GetComponent<Image>());stBox.GetComponent<Image>().raycastTarget=false;
        HqLine(48,194,6,52,SoundPackInstall.Ready?F1Green:F1Amber);
        soundPackStatus=HqText(screen,SoundPackInstall.Ready?"MOBILE SOUND PACK INSTALLED":SoundPackInstall.LegacyReady?"LEGACY PACK PRESERVED — INSTALL MOBILE PACK":"MOBILE SOUND PACK NOT INSTALLED",70,186,1460,68,22,SoundPackInstall.Ready?F1Green:F1Sub,TextAnchor.MiddleLeft,true);

        HqText(screen,"Choose GRIDFORGE-Mobile-Sound-Pack-v2.zip.\n\nShort measured PCM loops and trimmed recorded effects for mobile.\nThe original full archive is preserved and no longer decoded during races.",48,278,1500,160,20,F1Sub,TextAnchor.UpperLeft,false);

        HqButton("IMPORT SOUND PACK ZIP",48,476,1504,84,()=>{if(!soundPackBusy)StartCoroutine(ImportSoundPack());},true,true,21,"play");
        HqButton("BROWSE 89 MOBILE RECORDINGS  ›",48,580,740,74,()=>{if(!soundPackBusy&&SoundPackInstall.Ready)SoundPackBrowser();},false,SoundPackInstall.Ready,18);
        HqButton("EVENT ROUTING  /  36 EVENTS  ›",812,580,740,74,()=>{if(!soundPackBusy)SoundEvents();},false,true,18);

        HqButton("←  BACK TO SETTINGS",24,796,340,68,()=>{if(!soundPackBusy)Settings();},false,true,19);
    }
    void SoundEvents(){
        StopAudition();
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"SOUND EVENT ROUTING",0,0,W,H);

        F1LightBackdrop(false);
        F1LightHeader("SOUND EVENT ROUTING","36 EVENT PATHS",SoundPackSettings,false);

        var events=SoundPackInstall.OriginalCatalog().events;const int pageSize=8;int pages=(events.Length+pageSize-1)/pageSize;
        eventPage=Mathf.Clamp(eventPage,0,pages-1);
        F1DarkCard(24,100,1552,676,false,F1CardDark);
        for(int j=0;j<pageSize;j++){
            int i=eventPage*pageSize+j;if(i>=events.Length)break;
            var e=events[i];float y=118+j*80;
            var row=Block(screen,44,y,1512,72,F1CardRow);SkinRound(row.GetComponent<Image>());row.GetComponent<Image>().raycastTarget=false;
            ChildText(row.transform,1512,72,e.path,18,6,920,30,18,White,TextAnchor.MiddleLeft,true);
            ChildText(row.transform,1512,72,e.mapping,18,38,1160,26,14,F1Sub,TextAnchor.MiddleLeft,false);
            ChildText(row.transform,1512,72,e.status.ToUpperInvariant(),1210,0,282,72,16,e.status=="direct"?F1Green:e.status=="not identified"?F1Amber:White,TextAnchor.MiddleRight,true);
        }
        HqButton("←  BACK",24,796,280,68,SoundPackSettings,false,true,18);
        HqButton("◀  PREV",940,796,240,68,()=>{eventPage=(eventPage+pages-1)%pages;SoundEvents();},false,true,18);
        F1DarkCard(1196,796,120,68,false,F1CardDark);
        HqText(screen,(eventPage+1)+"/"+pages,1196,796,120,68,20,White,TextAnchor.MiddleCenter,true);
        HqButton("NEXT  ▶",1332,796,244,68,()=>{eventPage=(eventPage+1)%pages;SoundEvents();},true,true,18);
    }
    void StopAudition(){
        if(auditionLoad!=null){StopCoroutine(auditionLoad);auditionLoad=null;}
        if(auditionSource){auditionSource.Stop();auditionSource.clip=null;}
        if(auditionClip){Destroy(auditionClip);auditionClip=null;}
    }
    void SoundPackBrowser(){
        StopAudition();
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"SAMPLE LIBRARY",0,0,W,H);

        F1LightBackdrop(false);
        F1LightHeader("SAMPLE LIBRARY","MOBILE RECORDINGS",()=>{StopAudition();SoundPackSettings();},false);

        var catalog=SoundPackInstall.Catalog();string profile=audioProfile==SoundPackCatalog.Profiles.Length?"shared":SoundPackCatalog.Profiles[audioProfile];var clips=catalog.samples.Where(x=>x.profile==profile).ToArray();
        int pages=Mathf.Max(1,Mathf.CeilToInt(clips.Length/9f));audioPage=Mathf.Clamp(audioPage,0,pages-1);

        F1DarkCard(24,100,1552,676,false,F1CardDark);
        HqText(screen,profile.ToUpperInvariant()+"  /  "+clips.Length+" SAMPLES",46,114,980,48,24,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        HqButton("SWITCH PROFILE  ›",1214,112,340,52,()=>{audioProfile=(audioProfile+1)%(SoundPackCatalog.Profiles.Length+1);audioPage=0;SoundPackBrowser();},true,true,17);
        HqLine(46,170,1508,1,F1Divider);
        for(int k=0;k<9&&audioPage*9+k<clips.Length;k++){
            var item=clips[audioPage*9+k];float y=182+k*64;
            var row=Block(screen,44,y,1512,56,F1CardRow);SkinRound(row.GetComponent<Image>());row.GetComponent<Image>().raycastTarget=false;
            ChildText(row.transform,1512,56,item.name,18,0,420,56,19,White,TextAnchor.MiddleLeft,true);
            ChildText(row.transform,1512,56,item.category+"  /  "+item.view+(item.rpm>0?" / "+item.anchor+" RPM band":""),450,0,620,56,16,F1Sub,TextAnchor.MiddleLeft,false);
            ChildText(row.transform,1512,56,item.seconds.ToString("0.0")+"s",1086,0,160,56,18,F1RibbonCyan,TextAnchor.MiddleRight,true);
            HqButton("PLAY ▶",1312,y+4,234,48,()=>{StopAudition();auditionLoad=StartCoroutine(Audition(item));},false,true,16);
        }
        HqButton("←  BACK",24,796,280,68,()=>{StopAudition();SoundPackSettings();},false,true,18);
        HqButton("◀  PREV",940,796,240,68,()=>{audioPage=Mathf.Max(0,audioPage-1);SoundPackBrowser();},false,audioPage>0,18);
        F1DarkCard(1196,796,120,68,false,F1CardDark);
        HqText(screen,(audioPage+1)+"/"+pages,1196,796,120,68,20,White,TextAnchor.MiddleCenter,true);
        HqButton("NEXT  ▶",1332,796,244,68,()=>{audioPage=Mathf.Min(pages-1,audioPage+1);SoundPackBrowser();},true,audioPage<pages-1,18);
    }
    IEnumerator Audition(MobileSoundSample item){
        if(!auditionSource){auditionSource=gameObject.AddComponent<AudioSource>();auditionSource.playOnAwake=false;auditionSource.spatialBlend=0;}
        using(var req=UnityWebRequestMultimedia.GetAudioClip(new Uri(Path.Combine(SoundPackInstall.Root,item.path)).AbsoluteUri,AudioType.WAV)){
            yield return req.SendWebRequest();
            if(req.result==UnityWebRequest.Result.Success){auditionClip=DownloadHandlerAudioClip.GetContent(req);auditionSource.clip=auditionClip;auditionSource.pitch=1;auditionSource.volume=.85f;auditionSource.Play();}
        }
        auditionLoad=null;
    }
    IEnumerator ImportSoundPack(){
        soundPackBusy=true;string selected=null;
        #if UNITY_EDITOR
        selected=UnityEditor.EditorUtility.OpenFilePanel("Choose converted sound pack","","zip");
        #elif UNITY_ANDROID
        bool started=false;
        try {
            if(File.Exists(SoundPackInstall.PickerStatus))File.Delete(SoundPackInstall.PickerStatus);
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var intent=new AndroidJavaObject("android.content.Intent")){
                intent.Call<AndroidJavaObject>("setClassName",activity.Call<string>("getPackageName"),"com.gridforge.soundpack.SoundPackPicker").Dispose();
                activity.Call("startActivity",intent);
                started=true;
            }
        }catch(Exception ex){if(soundPackStatus)soundPackStatus.text="FILE PICKER FAILED: "+ex.Message;}
        if(started){
            float deadline=Time.realtimeSinceStartup+900f;string state="";
            while(Time.realtimeSinceStartup<deadline){
                try{state=File.Exists(SoundPackInstall.PickerStatus)?File.ReadAllText(SoundPackInstall.PickerStatus):"";}catch(IOException){}
                if(state=="READY"){selected=SoundPackInstall.Inbox;break;}
                if(state=="CANCELLED"||state.StartsWith("ERROR:"))break;
                if(soundPackStatus)soundPackStatus.text=state=="COPYING"?"COPYING RECORDINGS…":"SELECT YOUR SOUND PACK ZIP";
                yield return new WaitForSecondsRealtime(.35f);
            }
            if(selected==null&&soundPackStatus)soundPackStatus.text=state.StartsWith("ERROR:")?state:"IMPORT CANCELLED";
        }
        #else
        selected=SoundPackInstall.Inbox;
        #endif
        if(string.IsNullOrEmpty(selected)||!File.Exists(selected)){soundPackBusy=false;yield break;}
        if(soundPackStatus)soundPackStatus.text="VERIFYING MOBILE RECORDINGS…";
        System.Threading.Tasks.Task task=null;
        try{task=SoundPackInstall.Install(selected);}catch(Exception ex){if(soundPackStatus)soundPackStatus.text="IMPORT FAILED: "+ex.Message;}
        if(task==null){soundPackBusy=false;yield break;}
        while(!task.IsCompleted){if(soundPackStatus)soundPackStatus.text="INSTALLING "+SoundPackInstall.InstalledCount+" / "+MobileSoundCatalog.ExpectedSamples+" RECORDINGS";yield return new WaitForSecondsRealtime(.12f);}
        if(task.IsFaulted){if(soundPackStatus)soundPackStatus.text="IMPORT FAILED: "+task.Exception.GetBaseException().Message;}
        else {if(soundPackStatus){soundPackStatus.text="MOBILE SOUND PACK INSTALLED / 89 VERIFIED";soundPackStatus.color=Color.green;}if(selected==SoundPackInstall.Inbox){try{File.Delete(selected);}catch(IOException){}}}
        soundPackBusy=false;
    }
}
}
