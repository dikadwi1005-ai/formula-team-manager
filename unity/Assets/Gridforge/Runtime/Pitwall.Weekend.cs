using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    int weekendSeat,weekendTab;

    static readonly string[] SetupFullNames={
        "FRONT WING ANGLE","REAR WING ANGLE","ANTI-ROLL DISTRIBUTION","TYRE CAMBER","TOE-OUT"
    };
    static readonly string[] SetupMinLabels={"10.0°","6.0°","30% F","-4.0°","0.05°"};
    static readonly string[] SetupMaxLabels={"20.0°","18.0°","70% F","-2.0°","0.25°"};
    static readonly string[] HandlingFullNames={
        "OVERSTEER","BRAKING STABILITY","CORNERING","TRACTION","STRAIGHTS"
    };
    static readonly string[] HandlingLeftLabels={"UNDERSTEER","LOW","LOW","LOW","DRAGGY"};
    static readonly string[] HandlingRightLabels={"OVERSTEER","HIGH","HIGH","HIGH","SLIPPERY"};

    static string F1FeedbackBadge(Weekend w,int seat,int k,out Color badgeCol){
        var d=w.drivers[seat];
        if(d.feedbackLaps==0){badgeCol=F1Sub;return "UNTESTED";}
        if(d.feedbackLaps<3){badgeCol=F1Amber;return "DATA "+d.feedbackLaps+"/3";}
        float e=Mathf.Abs(d.measured[k]);
        if(e<.095f){badgeCol=F1Teal;return "OPTIMAL";}
        if(e<.20f){badgeCol=F1Green;return "GREAT";}
        if(e<.36f){badgeCol=new Color(.56f,.84f,.30f,1f);return "GOOD";}
        if(e<.55f){badgeCol=F1Amber;return "BAD";}
        badgeCol=F1Red;return d.measured[k]>0?"TOO HIGH":"TOO LOW";
    }

    void PanelLine(Transform parent,float x,float y,float w,float h,Color color){
        Block(parent,x,y,w,h,color).GetComponent<Image>().raycastTarget=false;
    }

    void DrawSetupSliderRow(Transform parent,float x,float y,float w,int seat,int part,bool canTune,Action<int,int> onTune){
        var dr=weekend.drivers[seat];
        int val=dr.setup[part]; // -10 .. +10
        float frac=(val+10f)/20f;

        PanelLine(parent,x,y,w,92,F1CardSub);
        PanelLine(parent,x,y,5,92,canTune?F1Teal:F1Border);
        HqText(parent,SetupFullNames[part],x+18,y+8,360,26,16,White,TextAnchor.MiddleLeft,true);
        HqText(parent,weekend.SetupValue(seat,part),x+380,y+8,164,26,18,F1Teal,TextAnchor.MiddleRight,true);

        // Slider Track with center notch, active fill & glowing marker
        float trackX=x+74,trackY=y+52,trackW=w-352;
        HqText(parent,SetupMinLabels[part],x+14,y+40,56,34,12,F1Sub,TextAnchor.MiddleLeft,true);
        PanelLine(parent,trackX,trackY,trackW,10,new Color(.13f,.17f,.25f,1f));
        // Subtle tick marks at 0%, 25%, 50%, 75%, 100%
        for(int t=0;t<=4;t++)PanelLine(parent,trackX+trackW*(t*.25f)-1,trackY-4,2,18,t==2?F1Sub:F1Divider);
        // Active fill from center (0.5) to current frac
        float lo=Mathf.Min(.5f,frac),hi=Mathf.Max(.5f,frac);
        if(hi-lo>.005f)PanelLine(parent,trackX+trackW*lo,trackY,trackW*(hi-lo),10,canTune?F1Teal:F1Sub);
        // Marker thumb
        float mx=trackX+trackW*frac-6;
        PanelLine(parent,mx,trackY-8,12,26,canTune?White:F1Sub);
        PanelLine(parent,mx+3,trackY-5,6,20,canTune?F1Red:F1Border);
        HqText(parent,SetupMaxLabels[part],trackX+trackW+6,y+40,58,34,12,F1Sub,TextAnchor.MiddleLeft,true);

        // Tactile steppers (-2, -, +, +2)
        float bx=x+w-206;
        int[] steps={-2,-1,1,2};
        string[] labels={"«","−","+","»"};
        for(int s=0;s<4;s++){
            int delta=steps[s];
            var b=Btn(parent,labels[s],bx+s*50,y+24,44,46,()=>onTune(part,delta),false);
            ButtonText(b).fontSize=s==1||s==2?22:17;
            b.interactable=canTune&&((delta<0&&val>-10)||(delta>0&&val<10));
        }
    }

    void DrawHandlingBalanceRow(Transform parent,float x,float y,float w,int seat,int k){
        var dr=weekend.drivers[seat];
        string badge=F1FeedbackBadge(weekend,seat,k,out Color bCol);
        bool hasData=dr.feedbackLaps>=3;

        PanelLine(parent,x,y,w,76,F1CardSub);
        PanelLine(parent,x,y,5,76,bCol);
        HqText(parent,HandlingFullNames[k],x+16,y+6,300,24,15,White,TextAnchor.MiddleLeft,true);

        // Right-aligned F1M24 status pill
        var pill=Block(parent,x+w-132,y+6,118,24,new Color(bCol.r*.22f,bCol.g*.22f,bCol.b*.22f,.95f));
        SkinPill(pill.GetComponent<Image>());pill.GetComponent<Image>().raycastTarget=false;
        HqText(parent,badge,x+w-132,y+6,118,24,12,bCol,TextAnchor.MiddleCenter,true);

        // Balance bar with shaded Blue/Teal Optimal Sweet Spot band in center!
        float barX=x+106,barY=y+46,barW=w-212;
        HqText(parent,HandlingLeftLabels[k],x+14,y+36,88,28,11,F1Sub,TextAnchor.MiddleLeft,true);
        PanelLine(parent,barX,barY,barW,10,new Color(.13f,.17f,.25f,1f));
        // Shaded Optimal Zone (center sweet spot 38%..62%)
        PanelLine(parent,barX+barW*.36f,barY-4,barW*.28f,18,new Color(.078f,.898f,.745f,.24f));
        PanelLine(parent,barX+barW*.42f,barY-2,barW*.16f,14,new Color(.078f,.898f,.745f,.42f));
        PanelLine(parent,barX+barW*.5f-1,barY-5,2,20,F1Teal);

        if(hasData){
            // measured[k] is residual error; 0 = dead center optimal, +/-0.8 = extreme edges
            float pos=Mathf.Clamp(.5f+dr.measured[k]*.55f,.04f,.96f);
            float px=barX+barW*pos-6;
            PanelLine(parent,px,barY-7,12,24,White);
            PanelLine(parent,px+3,barY-4,6,18,bCol);
        }
        HqText(parent,HandlingRightLabels[k],barX+barW+8,y+36,90,28,11,F1Sub,TextAnchor.MiddleLeft,true);
    }

    void WeekendPage(){
        weekendSeat=Mathf.Clamp(weekendSeat,0,1);
        weekendTab=Mathf.Clamp(weekendTab,0,1);
        bool notStarted=weekendFlow.Completed==0;
        bool setupOpen=weekendFlow.Completed<3;
        var tCol=TeamTint(roster.sourceTeam(team).color);

        NewPage("RACE WEEKEND  ·  "+track.country.ToUpperInvariant(),track.name.ToUpperInvariant()+"  ·  "+weekend.laps+" LAPS  ·  "+(rain?"DYNAMIC WEATHER":"DRY"));

        // ── TOP DRIVER & TAB SELECTOR BAR (y=88..146) ──
        for(int i=0;i<2;i++){
            int seatIdx=i;
            var drv=roster.slotDriver(roster.playerSlot(i));
            int confPct=Mathf.RoundToInt(weekend.drivers[i].confidence*100);
            float tx=24+i*306;
            bool sel=weekendSeat==i;
            var card=Block(screen,tx,88,296,56,sel?F1CardHi:F1CardSub);
            SkinChamfer(card.GetComponent<Image>());
            var btn=card.gameObject.AddComponent<Button>();btn.targetGraphic=card.GetComponent<Image>();
            btn.onClick.AddListener(()=>{weekendSeat=seatIdx;WeekendPage();});
            HqLine(tx,88,7,56,sel?tCol:F1Border);
            HqText(screen,"CAR "+(i+1)+"  #"+drv.number,tx+18,91,170,22,12,sel?F1Teal:F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,drv.name.ToUpperInvariant(),tx+18,112,200,28,17,sel?White:F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,confPct+"%",tx+216,94,68,44,20,confPct>=80?F1Teal:confPct>=60?F1Green:F1Amber,TextAnchor.MiddleRight,true);
        }

        // Sub-view Switcher: CAR SETUP | STRATEGY & TYRES
        HqButton("CAR SETUP",656,88,206,56,()=>{weekendTab=0;WeekendPage();},weekendTab==0,true,17);
        HqButton("TYRES & STRATEGY",872,88,236,56,()=>{weekendTab=1;WeekendPage();},weekendTab==1,true,17);

        // Weekend Race Length & Weather Toggles (cleanly locked once FP1 starts)
        HqButton("RACE: "+(lapMode==0?"12 LAPS":lapMode==1?"HALF GP":"FULL GP"),1132,88,216,56,()=>{lapMode=(lapMode+1)%3;Prepare(careerRace,false);},false,notStarted,15);
        HqButton(rain?"WEATHER: DYNAMIC":"WEATHER: DRY",1358,88,218,56,()=>{rain=!rain;Prepare(careerRace,false);},rain,notStarted,15);

        int seat=weekendSeat;
        var dr=weekend.drivers[seat];
        var activeDriver=roster.slotDriver(roster.playerSlot(seat));

        if(weekendTab==0){
            // ── TAB 0: 1:1 F1 MANAGER 24 CAR SETUP & HANDLING BALANCE (y=156..732) ──
            HqCard(24,156,840,576,"CAR SETUP  ·  "+activeDriver.name.ToUpperInvariant(),tCol,setupOpen?"GARAGE TUNING OPEN":"PARC FERMÉ LOCKED");
            for(int k=0;k<5;k++){
                DrawSetupSliderRow(screen,42,212+k*98,804,seat,k,setupOpen,(part,delta)=>{
                    weekend.Tune(seat,part,delta);WeekendPage();
                });
            }
            // Quick Setup Actions Footer inside Left Panel
            HqButton("RESET BASELINE",42,704-32,236,44,()=>{
                for(int k=0;k<5;k++)if(dr.setup[k]!=0)weekend.Tune(seat,k,-dr.setup[k]);
                WeekendPage();
            },false,setupOpen,14);
            bool canAuto=setupOpen&&dr.feedbackLaps>=3;
            HqButton(canAuto?"ENGINEER AUTO-TUNE":"AUTO-TUNE (NEED 3 LAPS)",290,704-32,292,44,()=>{
                if(weekend.AutoTune(seat))WeekendPage();
            },canAuto,canAuto,14);
            int other=1-seat;
            HqButton("COPY FROM CAR "+(other+1),594,704-32,252,44,()=>{
                for(int k=0;k<5;k++){int diff=weekend.drivers[other].setup[k]-dr.setup[k];if(diff!=0)weekend.Tune(seat,k,diff);}
                WeekendPage();
            },false,setupOpen,14);

            // RIGHT PANEL: DRIVER FEEDBACK & CAR HANDLING BALANCE (x=882..1576, y=156..732)
            HqCard(882,156,694,576,"SETUP CONFIDENCE & CAR HANDLING",F1Teal,dr.feedbackLaps>=3?"FEEDBACK READY":"RUN PRACTICE LAPS");

            // 3 Top Readiness KPIs (Setup Confidence | Track Acclimatisation | Feedback Laps)
            float conf=dr.confidence;
            float fam=weekend.Familiarity(seat);
            HqLine(900,210,214,84,F1CardSub);HqLine(900,210,214,3,conf>=.80f?F1Teal:conf>=.55f?F1Green:F1Amber);
            HqText(screen,"SETUP CONFIDENCE",912,216,190,22,12,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,Mathf.RoundToInt(conf*100)+"%",912,238,190,34,28,conf>=.80f?F1Teal:conf>=.55f?F1Green:F1Amber,TextAnchor.MiddleLeft,true);
            HqBar(912,276,190,8,conf,conf>=.80f?F1Teal:conf>=.55f?F1Green:F1Amber);

            HqLine(1122,210,214,84,F1CardSub);HqLine(1122,210,214,3,F1Teal);
            HqText(screen,"TRACK ACCLIMATISATION",1134,216,190,22,11,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,Mathf.RoundToInt(fam*100)+"%",1134,238,190,34,28,White,TextAnchor.MiddleLeft,true);
            HqBar(1134,276,190,8,fam,F1Teal);

            HqLine(1344,210,214,84,F1CardSub);HqLine(1344,210,214,3,dr.feedbackLaps>=3?F1Green:F1Amber);
            HqText(screen,"FEEDBACK DATA",1356,216,190,22,12,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,dr.feedbackLaps>=3?"COMPLETE":dr.feedbackLaps+" / 3 LAPS",1356,238,190,34,22,dr.feedbackLaps>=3?F1Green:F1Amber,TextAnchor.MiddleLeft,true);
            HqBar(1356,276,190,8,Mathf.Clamp01(dr.feedbackLaps/3f),dr.feedbackLaps>=3?F1Green:F1Amber);

            // 5 F1M24 Car Handling Balance Sliders
            for(int k=0;k<5;k++){
                DrawHandlingBalanceRow(screen,900,304+k*82,658,seat,k);
            }
        }else{
            // ── TAB 1: 1:1 F1 MANAGER 24 RACE STRATEGY & TYRE ALLOCATION (y=156..732) ──
            bool validStock=weekend.stockValid(seat),validDry=weekend.dryRule(seat);
            string stratStatus=validStock&&validDry?"STRATEGY LEGAL  ·  EST "+FormatLap(weekend.projectedTime(seat)/Mathf.Max(1,weekend.laps))+" AVG":"CHECK TYRE RULE (NEED 2 DRY COMPOUNDS)";
            HqCard(24,156,1552,188,"RACE STRATEGY TIMELINE  ·  "+activeDriver.name.ToUpperInvariant(),validStock&&validDry?F1Teal:F1Red,stratStatus);

            // Visual Full-Race Stint Timeline Bar (Lap 1 -> Lap N)
            float tlX=44,tlY=212,tlW=1512,tlH=46;
            HqLine(tlX,tlY,tlW,tlH,F1CardSub);
            for(int s=0;s<=dr.stops;s++){
                int sLap=s==0?0:dr.boxLap[s];
                int eLap=s==dr.stops?weekend.laps:dr.boxLap[s+1];
                float sx=tlX+tlW*(sLap/(float)Mathf.Max(1,weekend.laps));
                float sw=Mathf.Max(28f,tlW*((eLap-sLap)/(float)Mathf.Max(1,weekend.laps))-3f);
                Color tc=TyreTint(dr.compound[s]);
                HqLine(sx,tlY,sw,tlH,new Color(tc.r*.32f,tc.g*.32f,tc.b*.32f,.95f));
                HqLine(sx,tlY,sw,7,tc);
                HqText(screen,RaceSim.TYRES[dr.compound[s]].ToUpperInvariant()+"  ("+(eLap-sLap)+"L)",sx+8,tlY+8,sw-16,36,15,White,TextAnchor.MiddleCenter,true);
            }

            // Quick Strategy Presets & Stop Controls
            HqText(screen,"PRESETS:",44,276,96,46,15,F1Sub,TextAnchor.MiddleLeft,true);
            for(int p=0;p<Weekend.PRESETS.Length;p++){
                int kind=p;
                HqButton(Weekend.PRESETS[p].ToUpperInvariant(),146+p*176,276,164,46,()=>{weekend.preset(seat,kind);WeekendPage();},false,true,14);
            }
            HqButton("STOPS: "+dr.stops,696,276,184,46,()=>{weekend.changeStops(seat,dr.stops%3+1);WeekendPage();},false,true,15);
            HqButton("AUTO PIT: "+(dr.autoBox?"ON":"OFF"),892,276,204,46,()=>{dr.autoBox=!dr.autoBox;WeekendPage();},dr.autoBox,true,15);
            HqText(screen,"TOTAL EST. RACE TIME:  "+weekend.projectedTime(seat).ToString("0.0")+"s",1116,276,440,46,17,F1Teal,TextAnchor.MiddleRight,true);

            // Bottom-Left: Stint Compound Cards with Large Circular Pirelli Rings
            HqCard(24,358,1044,374,"STINT COMPOUNDS & PIT WINDOWS",tCol,(dr.stops+1)+" STINTS");
            float cardW=Mathf.Min(240f,(1004f-dr.stops*14f)/(dr.stops+1));
            for(int s=0;s<=dr.stops;s++){
                int stint=s;
                float cx=44+s*(cardW+14);
                int sLap=s==0?1:dr.boxLap[s];
                int eLap=s==dr.stops?weekend.laps:dr.boxLap[s+1];
                float endWear=weekend.projectedWear(seat,s);
                Color tc=TyreTint(dr.compound[s]);

                HqLine(cx,416,cardW,298,F1CardSub);
                HqLine(cx,416,cardW,5,tc);
                HqText(screen,"STINT "+(s+1),cx+12,424,cardW-24,24,14,F1Sub,TextAnchor.MiddleCenter,true);
                HqText(screen,"LAP "+sLap+" → "+eLap,cx+12,448,cardW-24,26,17,White,TextAnchor.MiddleCenter,true);

                // Circular Pirelli Ring Badge
                Image rImg;Text rTxt;
                MakeTyreBadge(screen,cx+(cardW-68f)*.5f,482,68,dr.compound[s],out rImg,out rTxt,24);

                HqButton(RaceSim.TYRES[dr.compound[s]].ToUpperInvariant()+" ▾",cx+12,560,cardW-24,42,()=>{weekend.cycleTyre(seat,stint,1);WeekendPage();},false,true,14);

                if(s>0){
                    HqButton("−1L",cx+12,610,(cardW-32)*.5f,36,()=>{weekend.moveStop(seat,stint,-1,1);WeekendPage();},false,true,14);
                    HqButton("+1L",cx+20+(cardW-32)*.5f,610,(cardW-32)*.5f,36,()=>{weekend.moveStop(seat,stint,1,1);WeekendPage();},false,true,14);
                }else{
                    HqText(screen,"STARTING SET",cx+12,610,cardW-24,36,13,F1Teal,TextAnchor.MiddleCenter,true);
                }

                Color wCol=endWear<25f?F1Red:endWear<45f?F1Amber:F1Green;
                HqText(screen,"END WEAR: "+Mathf.RoundToInt(endWear)+"%",cx+12,658,cardW-24,22,13,wCol,TextAnchor.MiddleCenter,true);
                HqBar(cx+14,686,cardW-28,12,endWear*.01f,wCol);
            }

            // Bottom-Right: Fuel Load & Fresh Tyre Stock
            HqCard(1086,358,490,374,"FUEL LOAD & TYRE ALLOCATION",F1Amber,"FUEL "+dr.fuelMargin.ToString("+0.0;-0.0")+"L");
            HqLine(1106,418,450,148,F1CardSub);HqLine(1106,418,5,148,F1Amber);
            HqText(screen,"STARTING FUEL MARGIN",1122,426,260,26,15,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,dr.fuelMargin.ToString("+0.0;-0.0")+" LAPS",1380,426,160,28,20,dr.fuelMargin<0?F1Red:F1Teal,TextAnchor.MiddleRight,true);
            HqBar(1122,464,418,14,Mathf.Clamp01((dr.fuelMargin+1f)/5f),dr.fuelMargin<0?F1Red:F1Amber);
            HqButton("−0.5 LAP (LIGHTER)",1122,496,202,52,()=>{weekend.fuel(seat,-.5f);WeekendPage();},false,true,14);
            HqButton("+0.5 LAP (PUSH FUEL)",1338,496,202,52,()=>{weekend.fuel(seat,.5f);WeekendPage();},false,true,14);

            // Weekend Fresh Tyre Stock with Circular Pirelli Rings
            HqText(screen,"WEEKEND PIRELLI ALLOCATION",1106,586,450,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            int[] stock={4,3,2,4,3};
            for(int s=0;s<=dr.stops;s++)stock[dr.compound[s]]--;
            for(int c=0;c<5;c++){
                float rx=1110+c*90;
                Image rImg;Text rTxt;
                MakeTyreBadge(screen,rx+16,618,50,c,out rImg,out rTxt,18);
                HqText(screen,stock[c]+" LEFT",rx,676,82,26,13,stock[c]<0?F1Red:White,TextAnchor.MiddleCenter,true);
            }
        }

        // ── BOTTOM WEEKEND SESSION PROGRESS & LAUNCH BAR (y=748..876) ──
        HqButton("HQ",24,748,158,78,HQ,false,notStarted,19);
        for(int i=0;i<WeekendFlow.Names.Length;i++){
            float px=196+i*130;bool done=i<weekendFlow.Completed,curr=i==weekendFlow.Completed;
            var pill=Block(screen,px,750,120,74,curr?F1CardHi:F1CardSub);Skin(pill.GetComponent<Image>());pill.GetComponent<Image>().raycastTarget=false;
            Block(screen,px+2,750,116,5,done?F1Green:curr?F1Red:F1Border).GetComponent<Image>().raycastTarget=false;
            HqText(screen,WeekendFlow.Names[i],px,758,120,36,20,curr?White:done?F1Green:F1Sub,TextAnchor.MiddleCenter,true);
            HqText(screen,done?"DONE":curr?"NEXT":"LOCK",px,792,120,24,13,done?F1Green:curr?F1Teal:F1Sub,TextAnchor.MiddleCenter,true);
        }
        if(weekendFlow.RaceReady){
            HqButton("VIEW STARTING GRID  ›",996,748,580,78,Qualifying,true,true,21,"play");
        }else{
            HqButton("MANAGE "+WeekendFlow.Names[weekendFlow.Completed]+"  ›",996,748,300,78,OpenManagedSession,true,true,19,"play");
            HqButton("SIMULATE "+WeekendFlow.Names[weekendFlow.Completed],1308,748,268,78,SimulateSession,false,true,18);
        }
        HqText(screen,notStarted?"Tune Car 1 & Car 2 setups, pick tyre stints, then launch FP1 or simulate to Qualifying.":setupOpen?"Practice open — complete 3+ flying laps to reveal driver handling feedback and reach 95–100% setup confidence.":"Parc Fermé active — setup locked for Qualifying & Grand Prix. Tyre & fuel strategy remains open.",24,836,1552,44,17,F1Sub,TextAnchor.MiddleLeft,false);
    }

    // Live Pitwall Setup Modal opened from inside FP1/FP2/FP3 Practice Sessions (1:1 F1M24!)
    void ShowEngineering(int seat,bool live){
        var d=weekend.drivers[seat];
        bool canTune=weekendFlow.Completed<3&&(!live||(weekendFlow.Active!=null&&!weekendFlow.Active.IsQualifying));
        var p=Modal("CAR SETUP  ·  "+roster.slotDriver(roster.playerSlot(seat)).name.ToUpperInvariant(),
            "SETUP CONFIDENCE "+Mathf.RoundToInt(d.confidence*100)+"%   ·   ACCLIMATISATION "+Mathf.RoundToInt(weekend.Familiarity(seat)*100)+"%   ·   FEEDBACK LAPS: "+d.feedbackLaps+"/3");

        HqText(p,"MECHANICAL & AERO PARAMETERS",58,184,780,34,19,F1Teal,TextAnchor.MiddleLeft,true);
        HqText(p,"CAR HANDLING BALANCE",868,184,670,34,19,F1Teal,TextAnchor.MiddleLeft,true);

        for(int k=0;k<5;k++){
            DrawSetupSliderRow(p,58,226+k*96,784,seat,k,canTune,(part,delta)=>{
                if(live)weekendFlow.Active.TuneSetup(roster.playerSlot(seat),part,delta);else weekend.Tune(seat,part,delta);
                ShowEngineering(seat,live);
            });
            DrawHandlingBalanceRow(p,868,234+k*96,672,seat,k);
        }

        HqText(p,canTune?"Complete 3 flying laps for driver feedback. Adjust sliders to center every handling bar inside the cyan optimal zone.":"Parc Fermé — setup is locked for Qualifying and Grand Prix.",58,712,1480,32,16,F1Sub);
        Btn(p,live?"BACK TO SESSION":"BACK TO PREPARATION",58,762,480,74,()=>{if(live){ResumeCurrent();RefreshManaged();}else{ClearPauseOverlay();WeekendPage();}},true);
        if(canTune&&d.feedbackLaps>=3){
            Btn(p,"ENGINEER AUTO-TUNE",568,762,420,74,()=>{
                if(weekend.AutoTune(seat))ShowEngineering(seat,live);
            },false);
        }
    }
}
}
