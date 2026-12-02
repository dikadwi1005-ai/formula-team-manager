using UnityEngine;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    void RealismSettings(){
        NewPage("RACE REALISM","AIRFLOW  /  COMPONENT RELIABILITY");
        Block(screen,28,114,1544,235,Panel);Label(screen,"DIRTY AIR",52,130,1490,52,31,White);
        var air=new[]{"LOW","MEDIUM","HIGH"};int selected=Mathf.Clamp(PlayerPrefs.GetInt("dirtyAirPreset",1),0,2);
        for(int i=0;i<air.Length;i++){int value=i;Btn(screen,air[i],52+500*i,215,480,92,()=>{PlayerPrefs.SetInt("dirtyAirPreset",value);PlayerPrefs.Save();RealismSettings();},selected==i);}
        Block(screen,28,372,1544,295,Panel);Label(screen,"MECHANICAL RETIREMENT FREQUENCY",52,388,1490,52,31,White);
        var mechanical=new[]{"LOW","MEDIUM","HIGH","VERY HIGH"};var targets=new[]{12,15,18,23};int preset=Mathf.Clamp(PlayerPrefs.GetInt("mechanicalPreset",1),0,3);
        for(int i=0;i<mechanical.Length;i++){int value=i;Btn(screen,mechanical[i]+"\n~"+targets[i]+" / SEASON",52+375*i,474,355,112,()=>{PlayerPrefs.SetInt("mechanicalPreset",value);PlayerPrefs.Save();RealismSettings();},preset==i);}
        Label(screen,"Estimates across the season, not fixed retirements. Changes apply to the next race.",52,600,1490,48,24,Muted);
        Btn(screen,"BACK",28,790,300,80,Settings);
    }
}
}
