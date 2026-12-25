using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    int weekendSeat,weekendTab;
    int prepInspectorRow=1; // 0=Compounds, 1=Car Parts (Image 4 default), 2=Car Set-Up, 3=Fuel, 4=Driver Options
    int setupSelectedParam=2; // 0..4 (default Anti-Roll Distribution like Image 3!)
    readonly int[,] savedBaselineSetup=new int[2,5];
    readonly int[] bestSetupPct={65,65};

    static readonly string[] SetupFullNames={
        "Front Wing Angle","Rear Wing Angle","Anti-Roll Distribution","Tyre Camber","Toe-Out"
    };
    static readonly string[] SetupExplainers={
        "Adjusting front wing angle increases front downforce and sharpens corner entry oversteer, while trading slightly higher straight-line drag.",
        "Adjusting rear wing angle stabilizes braking and high-speed rear grip, reducing oversteer at the expense of top-speed straight efficiency.",
        "Distributing anti-roll bar stiffness towards the front of the car will improve stability and bias the car towards braking stability and traction. Distributing towards the rear improves cornering and oversteer.",
        "Adjusting negative tyre camber maximizes mid-corner contact patch and cornering grip while slightly affecting braking stability and tyre heat.",
        "Adjusting front toe-out sharpens initial turn-in response and corner entry bite while slightly increasing rolling resistance on long straights."
    };
    static readonly string[] HandlingFullNames={
        "Oversteer","Braking Stability","Cornering","Traction","Straights"
    };

    static string Ordinal(int n){
        if(n<=0)return "—";
        int rem=n%100;
        if(rem>=11&&rem<=13)return n+"TH";
        switch(n%10){case 1:return n+"ST";case 2:return n+"ND";case 3:return n+"RD";default:return n+"TH";}
    }

    static string F1SatisfactionWord(Weekend w,int seat,int k,out Color col){
        var d=w.drivers[seat];
        if(d.feedbackLaps==0){col=F1Sub;return "Untested";}
        if(d.feedbackLaps<3){col=F1Amber;return "Data "+d.feedbackLaps+"/3";}
        float e=Mathf.Abs(d.measured[k]);
        if(e<.095f){col=F1Cyan;return "Optimal";}
        if(e<.20f){col=F1Green;return "Great";}
        if(e<.36f){col=new Color(.62f,.88f,.44f,1f);return "Good";}
        col=new Color(.96f,.36f,.58f,1f);return "Bad";
    }

    void PanelBox(Transform parent,float x,float y,float w,float h,Color c){
        Block(parent,x,y,w,h,c).GetComponent<Image>().raycastTarget=false;
    }

    // ────────────────────────────── 1:1 IMAGE 4: RACE PREPARATION SCREEN ──────────────────────────────
    void WeekendPage(){
        weekendSeat=Mathf.Clamp(weekendSeat,0,1);
        prepInspectorRow=Mathf.Clamp(prepInspectorRow,0,4);
        bool notStarted=weekendFlow.Completed==0;
        bool parcFerme=weekendFlow.Completed>=3;
        var selectedTeam=roster.sourceTeam(team);
        Color tCol=TeamTint(selectedTeam.color);

        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"RACE PREPARATION",0,0,W,H);
        MountLiveStudio(
            StudioMode.RacePrep,selectedTeam.id,tCol,new Color(.10f,.12f,.16f,1f),Color.Lerp(tCol,White,.28f),
            selectedTeam.drivers[0].number,selectedTeam.drivers[1].number,false,
            weekend.drivers[weekendSeat].compound[0],0,true,false,false);

        // ── TOP BAR: [←] // RACE PREPARATION + Session Stepper + Signature Action Ribbon ──
        bool isSprintWk=track!=null&&IsSprintVenue(track.key);
        F1LightHeader(weekendFlow.RaceReady?(isSprintWk?"SPRINT WEEKEND":"RACE PREPARATION"):(isSprintWk?"SPRINT PREP":"WEEKEND PREP"),null,()=>{if(notStarted){if(careerRace)HQ();else Venues();}else PauseQuit();},false);

        // Compact Session Stepper in top-center (FP1 FP2 FP3 Q1 Q2 Q3 — non-overlapping!)
        for(int s=0;s<WeekendFlow.Names.Length;s++){
            float sx=540+s*60;bool done=s<weekendFlow.Completed,curr=s==weekendFlow.Completed;
            var pill=Block(screen,sx,18,54,46,curr?F1ActiveWhite:done?new Color(.12f,.28f,.22f,.96f):F1CardDark);
            SkinRound(pill.GetComponent<Image>());pill.GetComponent<Image>().raycastTarget=false;
            ChildText(pill,54,46,WeekendFlow.Names[s],0,0,54,46,16,curr?F1ActiveInk:done?F1Green:F1Sub,TextAnchor.MiddleCenter,true);
        }
        if(isSprintWk){
            bool sprintDone=careerRace&&career!=null&&sprintAwardedRound==career.round;
            var spBtn=Block(screen,908,18,198,46,sprintDone?new Color(.12f,.28f,.22f,.96f):new Color(.94f,.60f,.06f,.96f));
            SkinRound(spBtn.GetComponent<Image>());
            if(!sprintDone)spBtn.gameObject.AddComponent<Button>().onClick.AddListener(RunSprintWeekendSession);
            ChildText(spBtn,198,46,sprintDone?"✓ SPRINT DONE":"⚡ SPRINT 100KM",0,0,198,46,16,sprintDone?F1Green:F1ActiveInk,TextAnchor.MiddleCenter,true);
            if(!string.IsNullOrEmpty(lastSprintSummary)){
                var sumBar=Block(screen,540,68,566,24,new Color(.10f,.12f,.18f,.92f));SkinRound(sumBar.GetComponent<Image>());sumBar.GetComponent<Image>().raycastTarget=false;
                ChildText(sumBar,566,24,lastSprintSummary,0,0,566,24,13,F1Amber,TextAnchor.MiddleCenter,true);
            }
        }else if(!weekendFlow.RaceReady){
            var simBtn=Block(screen,916,18,170,46,F1CardDark);SkinRound(simBtn.GetComponent<Image>());
            simBtn.gameObject.AddComponent<Button>().onClick.AddListener(SimulateSession);
            ChildText(simBtn,170,46,"SIM "+WeekendFlow.Names[weekendFlow.Completed],0,0,170,46,17,F1RibbonCyan,TextAnchor.MiddleCenter,true);
        }

        // Top-Right Signature Crimson/Teal Angled Banner
        F1ActionRibbon(weekendFlow.RaceReady?"Start Race":"Go to "+WeekendFlow.Names[weekendFlow.Completed],track.country.ToUpperInvariant()+(isSprintWk?" SPRINT GP":" GRAND PRIX"),()=>{
            if(weekendFlow.RaceReady)Qualifying();else ShowSessionOptionsScreen();
        },weekendFlow.RaceReady,false);

        // ── COLUMN 1 (CAR 1) & COLUMN 2 (CAR 2) — SIDE-BY-SIDE CARDS ──
        for(int d=0;d<2;d++){
            int seat=d;
            float cx=24+d*530;
            bool isCardActive=weekendSeat==seat;
            var dr=weekend.drivers[seat];
            int drvSlot=roster.playerSlot(seat);
            var drv=roster.slotDriver(drvSlot);
            string lastName=drv.name.Contains(" ")?drv.name.Substring(drv.name.LastIndexOf(' ')+1).ToUpperInvariant():drv.name.ToUpperInvariant();
            int gridPos=Array.IndexOf(weekend.grid,drvSlot)+1;
            int confPct=Mathf.RoundToInt(dr.confidence*100);
            if(confPct>bestSetupPct[seat])bestSetupPct[seat]=confPct;

            // Crisp Rounded F1DarkCard (Pure White Border on selected car)
            F1DarkCard(cx,94,514,746,isCardActive,F1CardDark);

            // 1. Driver Header Strip (Portrait/Number + CAR 1 + 2ND | NAME)
            var hdrClick=Block(screen,cx+10,104,494,76,F1CardRow);SkinRound(hdrClick.GetComponent<Image>());
            hdrClick.gameObject.AddComponent<Button>().onClick.AddListener(()=>{weekendSeat=seat;WeekendPage();});
            PanelBox(screen,cx+16,110,64,64,new Color(tCol.r*.28f,tCol.g*.28f,tCol.b*.28f,.98f));
            PanelBox(screen,cx+16,170,64,4,tCol);
            HqText(screen,"#"+drv.number,cx+16,112,64,58,24,White,TextAnchor.MiddleCenter,true);
            HqText(screen,"CAR "+(seat+1),cx+96,110,260,28,20,White,TextAnchor.MiddleLeft,true);
            HqText(screen,Ordinal(gridPos),cx+96,140,66,30,19,F1Sub,TextAnchor.MiddleLeft,true);
            PanelBox(screen,cx+164,145,4,20,tCol);
            HqText(screen,lastName,cx+178,140,260,30,20,White,TextAnchor.MiddleLeft,true);

            // 2. Embedded F1M24 Tyre Wear Degradation Graph + Strategy Stint Timeline (EXACT IMAGE 4!)
            PanelBox(screen,cx+12,188,488,184,new Color(.088f,.104f,.148f,.96f));
            var gRt=Rect(screen,"PrepWearGraph"+seat,cx+20,196,472,96);
            var wg=gRt.gameObject.AddComponent<StrategyWearGraphic>();wg.raycastTarget=false;
            wg.BindWeekend(weekend,seat,-1);

            // Lap scale markers (LAP 1 .. Mid .. Final)
            HqText(screen,"LAP   1",cx+22,294,110,22,14,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,(weekend.laps/2).ToString(),cx+210,294,90,22,14,F1Sub,TextAnchor.MiddleCenter,true);
            HqText(screen,weekend.laps.ToString(),cx+398,294,94,22,14,F1Sub,TextAnchor.MiddleRight,true);

            // Horizontal Stint Strategy Line with Circular Pirelli Rings
            PanelBox(screen,cx+24,328,460,5,new Color(.26f,.30f,.38f,1f));
            for(int s=0;s<=dr.stops;s++){
                int sLap=s==0?0:dr.boxLap[s];
                int eLap=s==dr.stops?weekend.laps:dr.boxLap[s+1];
                float sx=cx+24+460f*(sLap/(float)Mathf.Max(1,weekend.laps));
                float sw=Mathf.Max(16f,460f*((eLap-sLap)/(float)Mathf.Max(1,weekend.laps))-2f);
                PanelBox(screen,sx,328,sw,5,TyreTint(dr.compound[s]));
                Image rImg;Text rTxt;
                MakeTyreBadge(screen,sx-2,316,28,dr.compound[s],out rImg,out rTxt,13);
            }
            HqText(screen,"Strategy A  ·  "+dr.stops+" Stop"+(dr.stops>1?"s":""),cx+22,346,320,24,16,White,TextAnchor.MiddleLeft,false);
            HqText(screen,weekend.projectedTime(seat).ToString("0")+"s",cx+350,346,140,24,16,F1Sub,TextAnchor.MiddleRight,true);

            // 3. Driver Confidence Segmented Bar (EXACT IMAGE 4!)
            PanelBox(screen,cx+12,380,488,68,new Color(.128f,.148f,.206f,.94f));
            HqIcon(screen,"helmet",cx+24,394,34,34,F1Sub);
            HqText(screen,"Driver Confidence",cx+68,386,240,28,17,F1Sub,TextAnchor.MiddleLeft,false);
            string confWord=confPct>=80?"High":confPct>=58?"Medium":"Low";
            HqText(screen,confWord,cx+320,386,166,28,17,White,TextAnchor.MiddleRight,true);
            Color[] segCol={new Color(.75f,.24f,.30f,.9f),new Color(.75f,.24f,.30f,.9f),F1SelWhite,new Color(.16f,.68f,.64f,.85f),F1Cyan};
            for(int b=0;b<5;b++)PanelBox(screen,cx+68+b*84,424,78,7,b<(confPct/20)?segCol[b]:new Color(.20f,.24f,.32f,1f));
            PanelBox(screen,cx+68+416f*Mathf.Clamp01(dr.confidence)-2,418,4,19,F1Cyan);

            // 4. Five Clickable Configuration Rows (Selected row = CRISP WHITE with DARK TEXT — EXACT IMAGE 4!)
            string[] rowIcons={"tyre","car","sliders","fuel","helmet"};
            string[] rowTitles={"Compounds","Car Parts","Car Set-Up","Fuel","Driver Options"};
            float fuelKg=(weekend.laps+dr.fuelMargin)*track.length/1000f*.53f*1.45f;
            string[] rowValues={
                "100%",
                parcFerme?"Parc Fermé":"All Fitted",
                confPct+"%",
                (weekend.laps+dr.fuelMargin).ToString("0")+" Laps ("+fuelKg.ToString("0.0")+" kg)",
                dr.autoBox?"Auto Pit":"Manual Pit"
            };

            for(int r=0;r<5;r++){
                int rIdx=r;
                float ry=456+r*60;
                bool selRow=isCardActive&&prepInspectorRow==r;
                var rowBg=Block(screen,cx+12,ry,488,54,selRow?F1SelWhite:new Color(.135f,.156f,.216f,.94f));
                rowBg.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                    weekendSeat=seat;prepInspectorRow=rIdx;
                    if(rIdx==2){ShowCarSetupScreen(seat,false);}
                    else WeekendPage();
                });
                Color fg=selRow?F1DarkInk:White;
                Color valFg=selRow?F1DarkInk:(r==2?F1Cyan:F1Sub);
                HqIcon(screen,rowIcons[r],cx+26,ry+12,30,30,selRow?F1DarkInk:F1Sub);
                HqText(screen,rowTitles[r],cx+68,ry,220,54,19,fg,TextAnchor.MiddleLeft,selRow);
                float valRight=r==0?cx+444:r==1&&parcFerme?cx+450:cx+486;
                HqText(screen,rowValues[r],cx+240,ry,valRight-(cx+240),54,18,valFg,TextAnchor.MiddleRight,true);
                if(r==0){
                    Image rImg;Text rTxt;
                    MakeTyreBadge(screen,cx+454,ry+10,34,dr.compound[0],out rImg,out rTxt,15);
                }else if(r==1&&parcFerme){
                    HqIcon(screen,"lock",cx+458,ry+14,26,26,selRow?F1DarkInk:F1Sub);
                }
            }

            // 5. Bottom Starting Position / Next Session Footer Bar
            PanelBox(screen,cx+12,768,488,60,new Color(.155f,.178f,.242f,.95f));
            string footLbl=weekendFlow.RaceReady?"STARTING POSITION   "+Ordinal(gridPos):"NEXT SESSION   "+WeekendFlow.Names[weekendFlow.Completed];
            HqText(screen,footLbl,cx+12,768,488,60,20,White,TextAnchor.MiddleCenter,true);
        }

        // ── COLUMN 3: CONTEXTUAL RIGHT INSPECTOR PANEL (x=1084..1576) ──
        var actDr=weekend.drivers[weekendSeat];
        var actDrv=roster.slotDriver(roster.playerSlot(weekendSeat));
        F1DarkCard(1084,94,492,746,false,F1CardDark);

        if(prepInspectorRow==1){
            // CAR PARTS INSPECTOR (EXACT IMAGE 4 RIGHT PANEL!)
            HqText(screen,"CAR PARTS",1110,112,440,34,19,White,TextAnchor.MiddleLeft,true);
            PanelBox(screen,1110,152,442,1,F1Divider);
            HqText(screen,"AERODYNAMIC PARTS",1110,164,440,26,14,F1Sub,TextAnchor.MiddleLeft,true);
            string[] aeroParts={"Chassis","Front Wing","Rear Wing","Sidepods","Underfloor","Suspension"};
            int[] specLevels={
                careerRace?career.parts[2]:1,careerRace?career.parts[0]:1,careerRace?career.parts[1]:1,
                careerRace?career.parts[3]:1,careerRace?career.parts[2]:1,1
            };
            for(int a=0;a<aeroParts.Length;a++){
                float ay=196+a*42;
                PanelBox(screen,1110,ay,442,36,F1CardRow);
                HqText(screen,aeroParts[a],1124,ay,220,36,15,White,TextAnchor.MiddleLeft,false);
                HqText(screen,"Spec "+specLevels[a]+" · No Issue",1330,ay,208,36,14,F1Sub,TextAnchor.MiddleRight,false);
            }
            HqText(screen,"POWERTRAIN CAR PARTS",1110,464,440,26,14,F1Sub,TextAnchor.MiddleLeft,true);
            string[] ptParts={"Engine","ERS","Gearbox"};
            int[] ptCond={94,86,91};
            for(int p=0;p<3;p++){
                float py=496+p*44;
                PanelBox(screen,1110,py,442,38,F1CardRow);
                HqText(screen,ptParts[p],1124,py,220,38,15,White,TextAnchor.MiddleLeft,false);
                HqText(screen,ptCond[p]+"%",1350,py,188,38,15,F1Green,TextAnchor.MiddleRight,true);
            }
            // FIA Parc Fermé Notice Card
            var pfBox=Block(screen,1110,646,442,172,F1CardSub);SkinRound(pfBox.GetComponent<Image>());pfBox.GetComponent<Image>().raycastTarget=false;
            PanelBox(screen,1110,646,442,3,F1Cyan);
            HqText(screen,"FIA   Parc Fermé",1128,660,400,30,17,White,TextAnchor.MiddleLeft,true);
            HqText(screen,parcFerme?"Parc Fermé is active. Car set-up is locked until the chequered flag; tyre strategy and fuel remain adjustable.":"Once a car goes out on track during Q1, car set-up locks under Parc Fermé rules. Complete FP1–FP3 runs to optimize driver confidence.",1128,696,406,110,14,F1Sub,TextAnchor.UpperLeft,false);
        }else if(prepInspectorRow==0){
            // COMPOUNDS & STRATEGY INSPECTOR
            HqText(screen,"COMPOUNDS & STRATEGY  ·  "+actDrv.name.ToUpperInvariant(),1108,112,446,34,17,White,TextAnchor.MiddleLeft,true);
            PanelBox(screen,1108,152,446,1,F1Divider);
            HqText(screen,"STRATEGY PRESETS",1108,164,446,24,13,F1Sub,TextAnchor.MiddleLeft,true);
            for(int p=0;p<Weekend.PRESETS.Length;p++){
                int kind=p;
                HqButton(Weekend.PRESETS[p].ToUpperInvariant(),1108+p*150,194,142,42,()=>{weekend.preset(weekendSeat,kind);WeekendPage();},false,true,13);
            }
            HqButton("STOPS: "+actDr.stops,1108,248,218,42,()=>{weekend.changeStops(weekendSeat,actDr.stops%3+1);WeekendPage();},false,true,14);
            HqButton("AUTO PIT: "+(actDr.autoBox?"ON":"OFF"),1336,248,218,42,()=>{actDr.autoBox=!actDr.autoBox;WeekendPage();},actDr.autoBox,true,14);

            HqText(screen,"STINTS (TAP COMPOUND TO CYCLE)",1108,306,446,24,13,F1Sub,TextAnchor.MiddleLeft,true);
            for(int s=0;s<=actDr.stops;s++){
                int stint=s;float sy=338+s*112;
                int sLap=s==0?1:actDr.boxLap[s],eLap=s==actDr.stops?weekend.laps:actDr.boxLap[s+1];
                float endW=weekend.projectedWear(weekendSeat,s);
                var stBox=Block(screen,1108,sy,446,100,F1CardRow);SkinRound(stBox.GetComponent<Image>());stBox.GetComponent<Image>().raycastTarget=false;
                Image rImg;Text rTxt;MakeTyreBadge(screen,1120,sy+24,52,actDr.compound[s],out rImg,out rTxt,18);
                HqText(screen,"STINT "+(s+1)+"  ·  LAP "+sLap+" → "+eLap,1186,sy+8,240,26,15,White,TextAnchor.MiddleLeft,true);
                HqText(screen,"END WEAR "+Mathf.RoundToInt(endW)+"%",1186,sy+34,200,22,13,endW<28?F1Red:F1Green,TextAnchor.MiddleLeft,true);
                HqButton(RaceSim.TYRES[actDr.compound[s]].ToUpperInvariant()+" ▾",1186,sy+54,166,42,()=>{weekend.cycleTyre(weekendSeat,stint,1);WeekendPage();},false,true,16);
                if(s>0){
                    HqButton("−1L",1362,sy+54,88,42,()=>{weekend.moveStop(weekendSeat,stint,-1,1);WeekendPage();},false,true,16);
                    HqButton("+1L",1458,sy+54,88,42,()=>{weekend.moveStop(weekendSeat,stint,1,1);WeekendPage();},false,true,16);
                }
            }
        }else if(prepInspectorRow==3){
            // FUEL LOAD INSPECTOR
            HqText(screen,"FUEL LOAD  ·  "+actDrv.name.ToUpperInvariant(),1108,112,446,34,19,White,TextAnchor.MiddleLeft,true);
            PanelBox(screen,1108,152,446,1,F1Divider);
            float fuelKg=(weekend.laps+actDr.fuelMargin)*track.length/1000f*.53f*1.45f;
            HqText(screen,"STARTING FUEL LOAD",1108,176,446,26,16,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,(weekend.laps+actDr.fuelMargin).ToString("0.0")+" LAPS  ("+fuelKg.ToString("0.0")+" kg)",1108,208,446,40,25,F1Cyan,TextAnchor.MiddleLeft,true);
            HqText(screen,"MARGIN VS RACE DISTANCE: "+actDr.fuelMargin.ToString("+0.0;-0.0")+" LAPS",1108,256,446,28,17,actDr.fuelMargin<0?F1Red:White,TextAnchor.MiddleLeft,true);
            HqBar(1108,294,446,18,Mathf.Clamp01((actDr.fuelMargin+1f)/5f),actDr.fuelMargin<0?F1Red:F1Amber);
            HqButton("−0.5 LAP (LIGHTER)",1108,334,218,62,()=>{weekend.fuel(weekendSeat,-.5f);WeekendPage();},false,true,16);
            HqButton("+0.5 LAP (PUSH FUEL)",1336,334,218,62,()=>{weekend.fuel(weekendSeat,.5f);WeekendPage();},false,true,16);
            HqText(screen,"Under-fuelling saves car weight early in the race, requiring Lift & Coast later. Over-fuelling enables sustained Push Fuel mode.",1108,424,446,120,17,F1Sub,TextAnchor.UpperLeft,false);
        }else{
            // DRIVER OPTIONS & WEEKEND SETTINGS INSPECTOR
            HqText(screen,"WEEKEND & DRIVER OPTIONS",1108,112,446,34,19,White,TextAnchor.MiddleLeft,true);
            PanelBox(screen,1108,152,446,1,F1Divider);
            HqText(screen,"RACE DISTANCE (SET BEFORE FP1)",1108,176,446,26,15,F1Sub,TextAnchor.MiddleLeft,true);
            HqButton("LENGTH: "+(lapMode==0?"12 LAPS":lapMode==1?"HALF GP":"FULL GP"),1108,208,446,58,()=>{lapMode=(lapMode+1)%3;Prepare(careerRace,false);},false,notStarted,18);
            HqText(screen,"WEATHER CONDITIONS",1108,288,446,26,15,F1Sub,TextAnchor.MiddleLeft,true);
            HqButton(rain?"WEATHER: DYNAMIC RAIN":"WEATHER: DRY RACE",1108,320,446,58,()=>{rain=!rain;Prepare(careerRace,false);},rain,notStarted,18);
            HqText(screen,"CAR SETUP & TUNING",1108,404,446,26,15,F1Sub,TextAnchor.MiddleLeft,true);
            HqButton("OPEN CAR SET-UP SCREEN  ›",1108,436,446,64,()=>ShowCarSetupScreen(weekendSeat,false),true,true,19,"sliders");
        }

        // ── BOTTOM-RIGHT WEATHER & SETTINGS STRIP (Matches HQ Bottom-Right Status Strip!) ──
        var wBar=Block(screen,1194,846,382,44,F1CardDark);SkinRound(wBar.GetComponent<Image>());wBar.GetComponent<Image>().raycastTarget=false;
        HqText(screen,rain?"Partly Cloudy  |  Dynamic":"Clear Sky  |  0.00 mm",1210,846,300,44,15,White,TextAnchor.MiddleLeft,false);
        var setMini=Block(screen,1520,848,54,40,F1CardRow);SkinRound(setMini.GetComponent<Image>());
        setMini.gameObject.AddComponent<Button>().onClick.AddListener(()=>{settingsReturn=WeekendPage;Settings();});
        ChildIcon(setMini,54,40,"gear",15,8,24,24,White);
    }

    // ────────────────────────────── 1:1 IMAGE 3 (TOP-LEFT): CAR SET-UP SCREEN ──────────────────────────────
    void ShowCarSetupScreen(int seat,bool live){
        weekendSeat=Mathf.Clamp(seat,0,1);
        setupSelectedParam=Mathf.Clamp(setupSelectedParam,0,4);
        var d=weekend.drivers[weekendSeat];
        bool canTune=weekendFlow.Completed<3&&(!live||(weekendFlow.Active!=null&&!weekendFlow.Active.IsQualifying));
        string sessionTag=weekendFlow.Active!=null?WeekendFlow.Names[weekendFlow.Active.index]:WeekendFlow.Names[Mathf.Min(weekendFlow.Completed,WeekendFlow.Names.Length-1)];

        Transform root;
        if(live){
            if(pauseOverlay){pauseOverlay.SetActive(false);Destroy(pauseOverlay);}
            var dim=Block(fullRoot,0,0,W,H,new Color(.052f,.060f,.094f,.96f));
            pauseOverlay=dim.gameObject;dim.SetAsLastSibling();
            var frame=new GameObject("LiveSetupFrame",typeof(RectTransform)).GetComponent<RectTransform>();
            frame.SetParent(dim,false);frame.anchorMin=safe.anchorMin;frame.anchorMax=safe.anchorMax;frame.pivot=safe.pivot;frame.sizeDelta=safe.sizeDelta;frame.anchoredPosition=safe.anchoredPosition;
            root=frame;
        }else{
            ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
            if(fullBackdrop)fullBackdrop.SetActive(true);
            if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
            themedPage=true;EnsureTheme();
            screen=Rect(safe,"CAR SETUP",0,0,W,H);
            var st=roster.sourceTeam(team);Color stCol=TeamTint(st.color);
            MountLiveStudio(
                StudioMode.RacePrep,st.id,stCol,new Color(.10f,.12f,.16f,1f),Color.Lerp(stCol,White,.28f),
                st.drivers[0].number,st.drivers[1].number,false,d.compound[0],0,
                true,false,false);
            root=screen;
        }

        // Top Bar: [←] // P1 / CAR 1   [SWITCH CAR]
        if(live){
            PanelBox(root,-360,0,W+720,78,F1CardDark);
            PanelBox(root,-360,78,W+720,1,F1CardBorder);
        }
        var backBtn=Block(root,24,18,50,50,F1CardDark);SkinRound(backBtn.GetComponent<Image>());
        backBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(live){ResumeCurrent();RefreshManaged();}else WeekendPage();
        });
        ChildText(backBtn,50,50,"←",0,0,50,50,24,White,TextAnchor.MiddleCenter,true);
        HqText(root,"//",86,18,34,50,28,F1Red,TextAnchor.MiddleLeft,true);
        HqText(root,sessionTag+" / CAR "+(weekendSeat+1)+"  ·  "+roster.slotDriver(roster.playerSlot(weekendSeat)).name.ToUpperInvariant(),122,18,760,50,25,live?White:F1LightInk,TextAnchor.MiddleLeft,true);

        var swBtn=Block(root,1280,18,296,50,F1CardDark);SkinRound(swBtn.GetComponent<Image>());
        swBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{ShowCarSetupScreen(1-weekendSeat,live);});
        ChildText(swBtn,296,50,"SWITCH TO CAR "+(2-weekendSeat)+"  ⇄",0,0,296,50,17,White,TextAnchor.MiddleCenter,true);

        // ── LEFT ACCORDION COLUMN (EXACT IMAGE 3 TOP-LEFT: x=24..516, y=92..880) ──
        PanelBox(root,24,90,492,46,new Color(.110f,.128f,.178f,.92f));
        HqText(root,"›  Compounds",40,90,260,46,17,F1Sub,TextAnchor.MiddleLeft,false);
        HqText(root,RaceSim.TYRES[d.compound[0]],300,90,198,46,17,White,TextAnchor.MiddleRight,true);

        PanelBox(root,24,142,492,46,new Color(.110f,.128f,.178f,.92f));
        HqText(root,"›  Car Parts",40,142,240,46,17,F1Sub,TextAnchor.MiddleLeft,false);
        HqText(root,canTune?"All Car Parts Fitted":"Parc Fermé",280,142,218,46,16,F1Sub,TextAnchor.MiddleRight,false);

        // Expanded Car Set-Up Box with bright blue/white active header
        PanelBox(root,22,194,496,586,F1Cyan);
        PanelBox(root,24,196,492,582,new Color(.102f,.122f,.176f,.96f));
        PanelBox(root,24,196,492,48,new Color(.175f,.235f,.395f,.98f));
        HqText(root,"⌄  Car Set-Up",40,196,260,48,19,White,TextAnchor.MiddleLeft,true);
        HqText(root,d.feedbackLaps==0?"Untested":Mathf.RoundToInt(d.confidence*100)+"% Fit",300,196,198,48,17,F1Cyan,TextAnchor.MiddleRight,true);

        HqText(root,"Adjust the car's set-up to improve your driver's satisfaction with their car.",40,248,460,46,15,F1Sub,TextAnchor.UpperLeft,false);

        // 5 Large Touch-Friendly Inline Slider Rows (h=66 with big 78x50 -/+ buttons!)
        for(int k=0;k<5;k++){
            int part=k;
            float ry=298+k*70;
            bool sel=setupSelectedParam==k;
            int val=d.setup[k];
            float frac=(val+10f)/20f;

            PanelBox(root,32,ry,476,64,sel?F1SelWhite:HudBorder);
            var rowBg=Block(root,34,ry+2,472,60,sel?new Color(.165f,.215f,.345f,.98f):new Color(.128f,.148f,.206f,.95f));
            rowBg.gameObject.AddComponent<Button>().onClick.AddListener(()=>{setupSelectedParam=part;ShowCarSetupScreen(weekendSeat,live);});

            HqText(root,SetupFullNames[k],44,ry+4,200,30,16,White,TextAnchor.MiddleLeft,true);
            HqText(root,weekend.SetupValue(weekendSeat,k),244,ry+4,80,30,16,F1Cyan,TextAnchor.MiddleRight,true);

            // Clean horizontal slider track + bright marker
            float tx=46,tw=272,ty=ry+44;
            PanelBox(root,tx,ty,tw,5,new Color(.32f,.38f,.50f,1f));
            PanelBox(root,tx+tw*.5f-1,ty-4,2,13,F1Sub);
            PanelBox(root,tx+tw*frac-4,ty-6,8,17,White);

            // Large thumb-friendly − / + steppers (78 x 50!)
            var bm=Block(root,332,ry+7,78,50,F1SlateHi);SkinRound(bm.GetComponent<Image>());
            var btnM=bm.gameObject.AddComponent<Button>();btnM.interactable=canTune&&val>-10;
            btnM.onClick.AddListener(()=>{
                setupSelectedParam=part;
                if(live)weekendFlow.Active.TuneSetup(roster.playerSlot(weekendSeat),part,-1);else weekend.Tune(weekendSeat,part,-1);
                ShowCarSetupScreen(weekendSeat,live);
            });
            ChildText(bm,78,50,"−",0,0,78,50,28,White,TextAnchor.MiddleCenter,true);

            var bp=Block(root,418,ry+7,78,50,F1SlateHi);SkinRound(bp.GetComponent<Image>());
            var btnP=bp.gameObject.AddComponent<Button>();btnP.interactable=canTune&&val<10;
            btnP.onClick.AddListener(()=>{
                setupSelectedParam=part;
                if(live)weekendFlow.Active.TuneSetup(roster.playerSlot(weekendSeat),part,1);else weekend.Tune(weekendSeat,part,1);
                ShowCarSetupScreen(weekendSeat,live);
            });
            ChildText(bp,78,50,"+",0,0,78,50,28,White,TextAnchor.MiddleCenter,true);
        }

        // Highest Satisfaction Set-Up + Revert button (EXACT IMAGE 3!)
        HqText(root,"Highest Satisfaction Set-Up",40,656,320,30,17,F1Sub,TextAnchor.MiddleLeft,false);
        HqText(root,bestSetupPct[weekendSeat]+"%",380,656,118,30,18,F1Cyan,TextAnchor.MiddleRight,true);

        var revBtn=Block(root,34,696,472,56,F1SlateHi);SkinRound(revBtn.GetComponent<Image>());
        var rb=revBtn.gameObject.AddComponent<Button>();rb.interactable=canTune;
        rb.onClick.AddListener(()=>{
            for(int k=0;k<5;k++){
                int diff=savedBaselineSetup[weekendSeat,k]-d.setup[k];
                if(diff!=0){if(live)weekendFlow.Active.TuneSetup(roster.playerSlot(weekendSeat),k,diff);else weekend.Tune(weekendSeat,k,diff);}
            }
            ShowCarSetupScreen(weekendSeat,live);
        });
        ChildText(revBtn,472,56,"↩  Revert to Baseline",0,0,472,56,18,White,TextAnchor.MiddleCenter,true);

        // Collapsed lower accordion items matching Image 3
        PanelBox(root,24,786,492,46,new Color(.110f,.128f,.178f,.92f));
        HqText(root,"›  Run Plan",40,786,240,46,17,F1Sub,TextAnchor.MiddleLeft,false);
        HqText(root,weekend.laps+" Laps",300,786,198,46,16,White,TextAnchor.MiddleRight,false);

        PanelBox(root,24,838,492,46,new Color(.110f,.128f,.178f,.92f));
        HqText(root,"›  Driving Options",40,838,280,46,17,F1Sub,TextAnchor.MiddleLeft,false);

        // ── RIGHT SIDE TOP PANEL: DRIVER SET-UP SATISFACTION (EXACT IMAGE 3 TOP-LEFT!) ──
        PanelBox(root,538,92,1038,492,HudBorder);
        PanelBox(root,540,94,1034,488,new Color(.102f,.122f,.176f,.96f));

        HqText(root,"DRIVER SET-UP SATISFACTION",566,110,600,32,20,White,TextAnchor.MiddleLeft,true);
        HqText(root,"Adjusting your set-up will impact the car's balance. The bars below represent the current balance and your driver's satisfaction with that balance.",566,144,980,36,14,F1Sub,TextAnchor.MiddleLeft,false);

        // Table Header: BIAS | MIN ... MAX | FEEDBACK
        HqText(root,"BIAS",566,192,240,26,13,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(root,"MIN",820,192,120,26,13,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(root,"MAX",1260,192,120,26,13,F1Sub,TextAnchor.MiddleRight,true);
        HqText(root,"RATING",1400,192,148,26,13,F1Sub,TextAnchor.MiddleRight,true);
        PanelBox(root,566,222,984,1,F1Divider);

        // 5 Balance Rows with Cyan Optimal Range Band + White "|" Current Marker
        for(int k=0;k<5;k++){
            float ry=232+k*52;
            string word=F1SatisfactionWord(weekend,weekendSeat,k,out Color wCol);
            bool hasData=d.feedbackLaps>=3;

            PanelBox(root,566,ry,984,44,k%2==0?new Color(.124f,.146f,.208f,.85f):new Color(.108f,.128f,.184f,.72f));
            HqText(root,HandlingFullNames[k],582,ry,226,44,16,White,TextAnchor.MiddleLeft,false);

            // Track bar (x=820..1380, w=560)
            float bx=820,bw=560,by=ry+20;
            PanelBox(root,bx,by,bw,4,new Color(.26f,.32f,.44f,1f));

            // Optimal Set-Up Range cyan band (narrows as feedbackLaps increases, just like F1M24!)
            float bandW=hasData?Mathf.Lerp(.26f,.13f,Mathf.Clamp01((d.feedbackLaps-3f)/9f)):.34f;
            float bandCenter=.50f;
            PanelBox(root,bx+bw*(bandCenter-bandW*.5f),by-5,bw*bandW,14,new Color(.15f,.78f,.92f,.42f));
            PanelBox(root,bx+bw*(bandCenter-bandW*.25f),by-3,bw*bandW*.5f,10,new Color(.15f,.78f,.92f,.78f));

            // Current marker "|" (derived from residual when tested, or neutral setup proxy when untested)
            float curPos=hasData?Mathf.Clamp(.5f+d.measured[k]*.55f,.05f,.95f):Mathf.Clamp(.5f+(d.setup[k]*.025f),.15f,.85f);
            PanelBox(root,bx+bw*curPos-2,by-9,4,22,White);

            HqText(root,word,1394,ry,144,44,16,wCol,TextAnchor.MiddleRight,true);
        }

        // Satisfaction Footer + Legend
        PanelBox(root,566,500,984,1,F1Divider);
        int satPct=Mathf.RoundToInt(d.confidence*100);
        HqText(root,"Driver Set-Up Satisfaction",566,508,420,34,17,White,TextAnchor.MiddleLeft,true);
        HqText(root,satPct+"%   ›››››",1120,508,430,34,19,F1Cyan,TextAnchor.MiddleRight,true);
        PanelBox(root,566,554,18,12,F1Cyan);
        HqText(root,"Optimal Set-Up Range     |  Current     ⋮  Practice Data: "+d.feedbackLaps+"/3 Laps     Acclimatisation: "+Mathf.RoundToInt(weekend.Familiarity(weekendSeat)*100)+"%",592,548,950,26,13,F1Sub,TextAnchor.MiddleLeft,false);

        // ── RIGHT SIDE BOTTOM PANEL: SELECTED PARAMETER EXPLAINER CARD (EXACT IMAGE 3!) ──
        PanelBox(root,538,600,1038,264,HudBorder);
        PanelBox(root,540,602,1034,260,new Color(.102f,.122f,.176f,.96f));
        HqText(root,SetupFullNames[setupSelectedParam].ToUpperInvariant(),566,618,640,32,19,White,TextAnchor.MiddleLeft,true);
        HqText(root,SetupExplainers[setupSelectedParam],566,658,980,76,15,F1Sub,TextAnchor.UpperLeft,false);

        PanelBox(root,566,748,984,1,F1Divider);
        HqText(root,"Current Value:  "+weekend.SetupValue(weekendSeat,setupSelectedParam)+"     ·     Changes Made: "+d.changes,566,762,560,34,15,F1Cyan,TextAnchor.MiddleLeft,true);

        if(canTune&&d.feedbackLaps>=3){
            Btn(root,"ENGINEER AUTO-TUNE  ›",1170,758,380,48,()=>{
                if(weekend.AutoTune(weekendSeat))ShowCarSetupScreen(weekendSeat,live);
            },true);
        }
        Btn(root,live?"CONFIRM & RETURN TO SESSION":"DONE  ·  BACK TO RACE PREPARATION",566,804,520,46,()=>{
            if(live){ResumeCurrent();RefreshManaged();}else WeekendPage();
        },false);
    }

    void ShowSessionOptionsScreen(){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"SESSION OPTIONS",0,0,W,H);

        // Exact Batch 4 image_11.png: Dark Slate Architectural Dot-Grid Backdrop!
        F1DarkGridBackdrop();

        string sName=WeekendFlow.Names[Mathf.Clamp(weekendFlow.Completed,0,WeekendFlow.Names.Length-1)];
        string sFull=sName=="FP1"?"PRACTICE 1":sName=="FP2"?"PRACTICE 2":sName=="FP3"?"PRACTICE 3":sName=="Q1"?"QUALIFYING 1":sName=="Q2"?"QUALIFYING 2":"QUALIFYING 3";

        // Top-Left Crisp Square Back Button (Exact Batch 4 image_11!)
        var backBtn=Block(screen,24,18,56,56,F1CardDark);SkinRound(backBtn.GetComponent<Image>());
        backBtn.gameObject.AddComponent<Button>().onClick.AddListener(WeekendPage);
        ChildText(backBtn,56,56,"←",0,0,56,56,28,White,TextAnchor.MiddleCenter,true);

        // Centered SESSION OPTIONS + Thin Red Accent + Large Session Title
        HqText(screen,"SESSION OPTIONS",300,32,1000,32,20,F1Sub,TextAnchor.MiddleCenter,true);
        HqLine(720,70,160,3,F1Red);
        HqText(screen,sFull+"  ·  "+track.country.ToUpperInvariant(),200,82,1200,52,38,White,TextAnchor.MiddleCenter,true);

        // Left Giant Pure-White MANAGE SESSION Card (Exact Batch 4 image_11!)
        F1DarkCard(256,192,560,364,true,F1ActiveWhite,OpenManagedSession);
        var manageCard=Rect(screen,"ManageSessionContent",258,194,556,360);
        ChildIcon(manageCard.transform,556,360,"brand",224,88,108,70,F1ActiveInk);
        ChildText(manageCard.transform,556,360,"MANAGE SESSION",24,188,508,54,34,F1ActiveInk,TextAnchor.MiddleCenter,true);
        ChildText(manageCard.transform,556,360,"Manually direct your team during "+sFull,24,252,508,34,18,new Color(.24f,.28f,.36f,1f),TextAnchor.MiddleCenter,false);

        // Bottom-Left Dark SIMULATE SESSION Card
        F1DarkCard(258,574,556,160,false,F1CardRow,SimulateSession);
        HqText(screen,"↺",258,596,556,54,42,F1Sub,TextAnchor.MiddleCenter,true);
        HqText(screen,"SIMULATE SESSION",258,660,556,46,26,White,TextAnchor.MiddleCenter,true);

        // Right Panel: SIMULATE TO: Q QUALIFYING / R RACE (Exact Batch 4 image_11!)
        F1DarkCard(846,194,498,540,false,new Color(.12f,.13f,.19f,.92f));
        HqText(screen,"SIMULATE TO:",874,224,442,34,20,F1Sub,TextAnchor.MiddleRight,true);
        bool beforeQuali=weekendFlow.Completed<3;
        F1DarkCard(874,284,442,102,false,F1CardRow,()=>{
            while(!weekendFlow.RaceReady&&weekendFlow.Completed<3){
                var s=weekendFlow.OpenNext();s.EnableAutoManagement();
                while(!s.Finished)s.AdvanceTick();
                weekendFlow.CloseSession();
            }
            WeekendPage();
        });
        HqText(screen,"Q",900,302,60,68,42,beforeQuali?F1Teal:F1Sub,TextAnchor.MiddleCenter,true);
        HqText(screen,beforeQuali?"QUALIFYING":"QUALIFYING READY",976,302,320,68,24,beforeQuali?White:F1Sub,TextAnchor.MiddleLeft,true);

        F1DarkCard(874,404,442,102,false,F1CardRow,()=>{
            while(!weekendFlow.RaceReady){
                var s=weekendFlow.OpenNext();s.EnableAutoManagement();
                while(!s.Finished)s.AdvanceTick();
                weekendFlow.CloseSession();
            }
            WeekendPage();
        });
        HqText(screen,"R",900,422,60,68,42,F1Red,TextAnchor.MiddleCenter,true);
        HqText(screen,"RACE",976,422,320,68,24,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"Fast-forwards remaining practice & qualifying runs with engineer auto-setup.",874,538,442,106,18,F1Sub,TextAnchor.UpperLeft,false);
    }

    void ShowEngineering(int seat,bool live)=>ShowCarSetupScreen(seat,live);
}
}
