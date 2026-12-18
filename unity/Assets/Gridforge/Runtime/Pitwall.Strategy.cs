using System;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    void OpenPitPlan(int seat){
        var c=race.cars[roster.playerSlot(seat)];var plan=weekend.drivers[seat];
        var p=HudPopup("Pit strategy",seat==0?16:1124,200,460,440);
        TimingText(p,"PIT STRATEGY  ·  "+TimingDisplay.Code(race.driverName(c.id)),48,36,1504,90,22,White,TextAnchor.MiddleLeft,true);
        float remaining=Math.Max(0,race.laps-c.d/track.length);int best=RaceStrategy.BestAvailable(race,c,remaining);
        string advice=best<0?"No suitable fresh set":RaceSim.TYRES[best]+"  ·  est. pit gain "+RaceStrategy.PitGain(race,c,best,remaining).ToString("+0.0;-0.0")+"s";
        Label(p,advice,48,130,1504,95,19,F1Teal);
        HudButton(p,plan.autoBox?"AUTO PIT ON":"AUTO PIT OFF",48,240,726,118,()=>{plan.autoBox=!plan.autoBox;OpenPitPlan(seat);},plan.autoBox,19);
        HudButton(p,c.replaceFrontWing?"REPLACE WING":"KEEP WING",808,240,744,118,()=>{if(c.pit<2)c.replaceFrontWing=!c.replaceFrontWing;OpenPitPlan(seat);},c.replaceFrontWing,19).interactable=c.pit<2;
        int next=plan.planIndex+1;bool scheduled=next<=plan.stops;
        TimingText(p,scheduled?"NEXT STOP  ·  LAP "+plan.boxLap[next]:"PLANNED STOPS COMPLETE",48,382,1504,88,20,White,TextAnchor.MiddleLeft,true);
        HudButton(p,"− 1 LAP",48,482,726,114,()=>{weekend.moveStop(seat,next,-1,c.lap+1);OpenPitPlan(seat);},false,20).interactable=scheduled&&c.pit==0;
        HudButton(p,"+ 1 LAP",808,482,744,114,()=>{weekend.moveStop(seat,next,1,c.lap+1);OpenPitPlan(seat);},false,20).interactable=scheduled&&c.pit==0;
        HudButton(p,c.pit==1?"CANCEL PIT CALL":"BOX THIS LAP",48,622,1504,118,()=>{race.callPit(c.id);CloseHudPopup();RefreshRace();},c.pit==1,21).interactable=c.pit<2&&c.finish<=0;
        HudButton(p,"CLOSE",48,764,1504,98,CloseHudPopup,false,19);
    }
}
}
