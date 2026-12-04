using System;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    void OpenPitPlan(int seat){
        var c=race.cars[roster.playerSlot(seat)];var plan=weekend.drivers[seat];
        var p=HudPopup("Pit strategy",seat==0?16:1172,268,412,366);
        Label(p,"PIT STRATEGY / "+TimingDisplay.Code(race.driverName(c.id)),45,15,1510,95,19,White);
        float remaining=Math.Max(0,race.laps-c.d/track.length);int best=RaceStrategy.BestAvailable(race,c,remaining);
        string advice=best<0?"No suitable fresh set":RaceSim.TYRES[best]+" / estimated pit gain "+RaceStrategy.PitGain(race,c,best,remaining).ToString("+0.0;-0.0")+"s";
        Label(p,advice,45,110,1510,105,17,Muted);
        HudButton(p,plan.autoBox?"AUTO PIT ON":"AUTO PIT OFF",45,235,730,120,()=>{plan.autoBox=!plan.autoBox;OpenPitPlan(seat);},plan.autoBox,17);
        HudButton(p,c.replaceFrontWing?"REPLACE WING":"KEEP WING",810,235,745,120,()=>{if(c.pit<2)c.replaceFrontWing=!c.replaceFrontWing;OpenPitPlan(seat);},c.replaceFrontWing,17).interactable=c.pit<2;
        int next=plan.planIndex+1;bool scheduled=next<=plan.stops;
        Label(p,scheduled?"NEXT STOP / LAP "+plan.boxLap[next]:"PLANNED STOPS COMPLETE",45,380,1510,90,17,White);
        HudButton(p,"− 1 LAP",45,485,730,115,()=>{weekend.moveStop(seat,next,-1,c.lap+1);OpenPitPlan(seat);},false,17).interactable=scheduled&&c.pit==0;
        HudButton(p,"+ 1 LAP",810,485,745,115,()=>{weekend.moveStop(seat,next,1,c.lap+1);OpenPitPlan(seat);},false,17).interactable=scheduled&&c.pit==0;
        HudButton(p,c.pit==1?"CANCEL PIT CALL":"BOX THIS LAP",45,630,1510,115,()=>{race.callPit(c.id);CloseHudPopup();RefreshRace();},c.pit==1,18).interactable=c.pit<2&&c.finish<=0;
        HudButton(p,"CLOSE",45,770,1510,95,CloseHudPopup,false,17);
    }
}
}
