using System;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    void RealismSettings(){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"RACE REALISM",0,0,W,H);

        F1LightBackdrop(false);
        F1LightHeader("RACE REALISM","AIRFLOW & RELIABILITY",Settings,false);

        F1DarkCard(24,104,1552,256,true,F1CardDark);
        HqLine(28,108,1544,4,F1RibbonCyan);
        HqText(screen,"//",48,124,30,34,22,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"DIRTY AIR EFFECT",80,124,620,34,22,White,TextAnchor.MiddleLeft,true);
        HqLine(48,166,1504,1,F1Divider);
        var air=new[]{"LOW","MEDIUM","HIGH"};int selected=Mathf.Clamp(PlayerPrefs.GetInt("dirtyAirPreset",1),0,2);
        for(int i=0;i<air.Length;i++){
            int value=i;bool act=selected==i;
            HqButton(air[i],48+508*i,196,488,104,()=>{PlayerPrefs.SetInt("dirtyAirPreset",value);PlayerPrefs.Save();RealismSettings();},act,true,22);
        }

        F1DarkCard(24,384,1552,374,false,F1CardDark);
        HqLine(28,388,1544,4,F1Red);
        HqText(screen,"//",48,404,30,34,22,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"MECHANICAL RETIREMENT FREQUENCY",80,404,840,34,22,White,TextAnchor.MiddleLeft,true);
        HqLine(48,446,1504,1,F1Divider);
        var mechanical=new[]{"LOW","MEDIUM","HIGH","VERY HIGH"};var targets=new[]{12,15,18,23};int preset=Mathf.Clamp(PlayerPrefs.GetInt("mechanicalPreset",1),0,3);
        for(int i=0;i<mechanical.Length;i++){
            int value=i;bool act=preset==i;
            HqButton(mechanical[i]+"\n~"+targets[i]+" / SEASON",48+380*i,476,360,126,()=>{PlayerPrefs.SetInt("mechanicalPreset",value);PlayerPrefs.Save();RealismSettings();},act,true,20);
        }
        HqText(screen,"Estimates across the season, not fixed retirements. Changes apply to the next race.",48,640,1500,56,18,F1Sub,TextAnchor.MiddleLeft,false);
        HqButton("←  BACK TO SETTINGS",24,790,340,68,Settings,false,true,19);
    }
}
}
