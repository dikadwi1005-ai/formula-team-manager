using UnityEngine;
namespace Gridforge.UnityApp {
/// <summary>Optional speech from Android's installed TTS engine; never replaces recorded engine audio.</summary>
public sealed class CommentarySpeech : MonoBehaviour {
#if UNITY_ANDROID && !UNITY_EDITOR
    sealed class Listener : AndroidJavaProxy {
        public volatile int status=-999;
        public Listener():base("android.speech.tts.TextToSpeech$OnInitListener"){}
        public void onInit(int code){status=code;}
    }
    AndroidJavaObject engine;Listener listener;bool configured,failed;string pending;float expires;
    public void Speak(string line){
        if(PlayerPrefs.GetInt("commentaryVoice",0)==0||string.IsNullOrEmpty(line)||failed)return;
        pending=line;expires=Time.unscaledTime+7;
        if(engine!=null)return;
        try{
            listener=new Listener();
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
                engine=new AndroidJavaObject("android.speech.tts.TextToSpeech",activity,listener);
        }catch(System.Exception){failed=true;}
    }
    void Update(){
        if(engine==null||failed||listener==null||listener.status==-999)return;
        if(listener.status!=0){failed=true;return;}
        try{
            if(!configured){using(var locale=new AndroidJavaObject("java.util.Locale","en","US"))if(engine.Call<int>("setLanguage",locale)<0){failed=true;return;}configured=true;engine.Call<int>("setSpeechRate",.96f);}
            if(pending==null)return;
            var text=pending;pending=null;
            if(Time.unscaledTime>expires||PlayerPrefs.GetInt("commentaryVoice",0)==0)return;
            using(var args=new AndroidJavaObject("android.os.Bundle"))engine.Call<int>("speak",text,0,args,"gridforge-race-commentary");
        }catch(System.Exception){failed=true;}
    }
    public void Stop(){pending=null;if(engine!=null)try{engine.Call<int>("stop");}catch(System.Exception){}}
    void OnApplicationPause(bool paused){if(paused)Stop();}
    void OnDisable(){Stop();}
    void OnDestroy(){if(engine!=null){try{engine.Call<int>("stop");engine.Call("shutdown");}catch(System.Exception){}engine.Dispose();engine=null;}}
#else
    public void Speak(string line){}
    public void Stop(){}
#endif
}
}
