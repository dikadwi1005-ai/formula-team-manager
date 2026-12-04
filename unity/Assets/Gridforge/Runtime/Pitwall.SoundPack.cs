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
        NewPage("RACE SOUND PACK","RECORDED 2026 SAMPLES");
        Block(screen,28,110,1544,535,Panel);
        Label(screen,"8 ENGINE PROFILES  /  89 MOBILE RECORDINGS",55,134,1490,52,30,White);
        soundPackStatus=Label(screen,SoundPackInstall.Ready?"MOBILE SOUND PACK INSTALLED":SoundPackInstall.LegacyReady?"LEGACY PACK PRESERVED — INSTALL MOBILE PACK":"MOBILE SOUND PACK NOT INSTALLED",55,201,1490,58,29,SoundPackInstall.Ready?Color.green:Muted);
        Label(screen,"Choose GRIDFORGE-Mobile-Sound-Pack-v2.zip.\n\nShort measured PCM loops and trimmed recorded effects for mobile.\nThe original full archive is preserved and no longer decoded during races.",55,278,1490,180,24,White);
        Btn(screen,"IMPORT SOUND PACK ZIP",55,507,1490,88,()=>{if(!soundPackBusy)StartCoroutine(ImportSoundPack());},true);
        Btn(screen,"BROWSE 89 MOBILE RECORDINGS",55,615,1490,65,()=>{if(!soundPackBusy&&SoundPackInstall.Ready)SoundPackBrowser();});
        Btn(screen,"EVENT ROUTING  /  36 EVENTS",55,690,1490,65,()=>{if(!soundPackBusy)SoundEvents();});
        Btn(screen,"BACK",28,790,300,80,()=>{if(!soundPackBusy)Settings();});
    }
    void SoundEvents(){
        StopAudition();NewPage("SOUND EVENT ROUTING","36 ORIGINAL EVENT PATHS — AUDIT, NOT LIVE MOBILE ROUTING");
        var events=SoundPackInstall.OriginalCatalog().events;const int pageSize=8;int pages=(events.Length+pageSize-1)/pageSize;
        eventPage=Mathf.Clamp(eventPage,0,pages-1);
        for(int j=0;j<pageSize;j++){
            int i=eventPage*pageSize+j;if(i>=events.Length)break;
            var e=events[i];float y=115+j*78;Block(screen,35,y,1530,70,Panel);
            Label(screen,e.path,48,y+3,890,30,20,White);
            Label(screen,e.mapping,48,y+35,1180,29,16,Muted);
            Label(screen,e.status.ToUpperInvariant(),1230,y+7,315,54,17,e.status=="direct"?Color.green:e.status=="not identified"?new Color(1,.55f,.32f):White,TextAnchor.MiddleRight);
        }
        Btn(screen,"PREV",40,785,280,75,()=>{eventPage=(eventPage+pages-1)%pages;SoundEvents();});
        Label(screen,(eventPage+1)+"/"+pages,620,785,360,75,24,White,TextAnchor.MiddleCenter);
        Btn(screen,"NEXT",1050,785,240,75,()=>{eventPage=(eventPage+1)%pages;SoundEvents();});
        Btn(screen,"BACK",1301,785,270,75,SoundPackSettings);
    }
    void StopAudition(){
        if(auditionLoad!=null){StopCoroutine(auditionLoad);auditionLoad=null;}
        if(auditionSource){auditionSource.Stop();auditionSource.clip=null;}
        if(auditionClip){Destroy(auditionClip);auditionClip=null;}
    }
    void SoundPackBrowser(){
        StopAudition();NewPage("SAMPLE LIBRARY","SHORT SOURCE-DERIVED RECORDINGS");
        var catalog=SoundPackInstall.Catalog();string profile=audioProfile==SoundPackCatalog.Profiles.Length?"shared":SoundPackCatalog.Profiles[audioProfile];var clips=catalog.samples.Where(x=>x.profile==profile).ToArray();
        int pages=Mathf.Max(1,Mathf.CeilToInt(clips.Length/9f));audioPage=Mathf.Clamp(audioPage,0,pages-1);
        Label(screen,profile.ToUpperInvariant()+"  /  "+clips.Length+" SAMPLES",40,100,1100,60,32,White);
        Btn(screen,"PROFILE  ›",1200,100,362,65,()=>{audioProfile=(audioProfile+1)%(SoundPackCatalog.Profiles.Length+1);audioPage=0;SoundPackBrowser();});
        for(int k=0;k<9&&audioPage*9+k<clips.Length;k++){
            var item=clips[audioPage*9+k];float y=179+k*63;
            Block(screen,28,y,1544,56,Panel);Label(screen,item.name,45,y,420,56,21,White);
            Label(screen,item.category+"  /  "+item.view+(item.rpm>0?" / "+item.anchor+" RPM band":""),475,y,625,56,18,Muted);
            Label(screen,item.seconds.ToString("0.0")+"s",1110,y,200,56,21,White);
            Btn(screen,"PLAY",1320,y+3,240,50,()=>{StopAudition();auditionLoad=StartCoroutine(Audition(item));});
        }
        Btn(screen,"BACK",28,790,290,75,()=>{StopAudition();SoundPackSettings();});
        Btn(screen,"PREV",720,790,240,75,()=>{audioPage=Mathf.Max(0,audioPage-1);SoundPackBrowser();});
        Label(screen,(audioPage+1)+"/"+pages,978,790,155,75,24,White);
        Btn(screen,"NEXT",1140,790,420,75,()=>{audioPage=Mathf.Min(pages-1,audioPage+1);SoundPackBrowser();});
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
