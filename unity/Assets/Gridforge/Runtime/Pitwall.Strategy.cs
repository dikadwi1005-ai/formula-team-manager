using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    void OpenPitPlan(int seat){
        var c=race.cars[roster.playerSlot(seat)];var plan=weekend.drivers[seat];
        var p=HudPopup("Pit strategy",seat==0?16:1120,164,464,496);
        TimingText(p,"PIT STRATEGY  ·  "+TimingDisplay.Code(race.driverName(c.id)),48,34,1504,76,22,White,TextAnchor.MiddleLeft,true);
        float remaining=Math.Max(0,race.laps-c.d/track.length);int best=RaceStrategy.BestAvailable(race,c,remaining);
        string advice=best<0?"No suitable fresh set":"RECOMMENDED: "+RaceSim.TYRES[best].ToUpperInvariant()+"  ·  EST. GAIN "+RaceStrategy.PitGain(race,c,best,remaining).ToString("+0.0;-0.0")+"s";
        Label(p,advice,48,116,1504,84,18,F1Teal);
        // Quick Pirelli Compound selector right inside Pit Plan
        TimingText(p,"NEXT COMPOUND (FRESH SETS)",48,208,1504,64,15,F1Sub,TextAnchor.MiddleLeft,true);
        for(int k=0;k<RaceSim.TYRES.Length;k++){
            int comp=k;float bx=48+k*304;
            var tb=HudButton(p,RaceSim.TYRE_LETTERS[k]+" ("+c.tyreStock[k]+")",bx,276,288,96,()=>{race.SetDriverCommand(c.id,3,comp);OpenPitPlan(seat);RefreshRace();},c.nextTyre==k,17);
            tb.interactable=c.tyreStock[k]>0;
            if(c.nextTyre==k)tb.GetComponent<Image>().color=Color.Lerp(TyreTint(k),new Color(.08f,.10f,.14f),.35f);
        }
        HudButton(p,plan.autoBox?"AUTO PIT: ON":"AUTO PIT: OFF",48,392,732,102,()=>{plan.autoBox=!plan.autoBox;OpenPitPlan(seat);},plan.autoBox,18);
        HudButton(p,c.replaceFrontWing?"WING: REPLACE":"WING: KEEP",816,392,736,102,()=>{if(c.pit<2)c.replaceFrontWing=!c.replaceFrontWing;OpenPitPlan(seat);},c.replaceFrontWing,18).interactable=c.pit<2;
        int next=plan.planIndex+1;bool scheduled=next<=plan.stops;
        TimingText(p,scheduled?"SCHEDULED STOP  ·  LAP "+plan.boxLap[next]:"ALL PLANNED STOPS COMPLETE",48,512,1504,72,18,White,TextAnchor.MiddleLeft,true);
        HudButton(p,"− 1 LAP",48,590,732,96,()=>{weekend.moveStop(seat,next,-1,c.lap+1);OpenPitPlan(seat);},false,19).interactable=scheduled&&c.pit==0;
        HudButton(p,"+ 1 LAP",816,590,736,96,()=>{weekend.moveStop(seat,next,1,c.lap+1);OpenPitPlan(seat);},false,19).interactable=scheduled&&c.pit==0;
        HudButton(p,c.pit==1?"CANCEL PIT CALL":"BOX THIS LAP  ›",48,704,1504,102,()=>{race.callPit(c.id);CloseHudPopup();RefreshRace();},c.pit==1||c.pit==0,20).interactable=c.pit<2&&c.finish<=0;
        HudButton(p,"CLOSE",48,816,1504,74,CloseHudPopup,false,18);
    }
}
}
