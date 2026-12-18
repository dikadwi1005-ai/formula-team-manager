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
        PanelBox(screen,0,0,W,H,Ink);
        ThemedBackdrop();

        // ── TOP BAR (EXACT IMAGE 4: ←  // RACE PREPARATION   ...   [Start Race / GRAND PRIX] Red Banner) ──
        PanelBox(screen,0,0,W,78,new Color(.086f,.102f,.146f,.94f));
        PanelBox(screen,0,78,W,1,HudBorder);

        var backBtn=Block(screen,20,16,46,46,F1SlateHi);Skin(backBtn.GetComponent<Image>());
        backBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{if(notStarted)HQ();else PauseQuit();});
        HqText(backBtn,"←",0,0,W,H,24,White,TextAnchor.MiddleCenter,true);

        // Signature Twin Crimson Slash "//"
        HqText(screen,"//",78,12,40,54,30,F1Red,TextAnchor.MiddleCenter,true);
        HqText(screen,weekendFlow.RaceReady?"RACE PREPARATION":"WEEKEND PREPARATION",120,12,440,54,26,White,TextAnchor.MiddleLeft,true);

        // Compact Session Stepper in top-center (FP1 FP2 FP3 Q1 Q2 Q3)
        for(int s=0;s<WeekendFlow.Names.Length;s++){
            float sx=536+s*64;bool done=s<weekendFlow.Completed,curr=s==weekendFlow.Completed;
            PanelBox(screen,sx,20,58,38,curr?F1SelWhite:done?new Color(.12f,.28f,.22f,.95f):F1SlateHi);
            HqText(screen,WeekendFlow.Names[s],sx,20,58,38,13,curr?F1DarkInk:done?F1Green:F1Sub,TextAnchor.MiddleCenter,true);
        }
        if(!weekendFlow.RaceReady){
            var simBtn=Block(screen,936,18,142,42,F1SlateHi);Skin(simBtn.GetComponent<Image>());
            simBtn.gameObject.AddComponent<Button>().onClick.AddListener(SimulateSession);
            HqText(simBtn,"SIM "+WeekendFlow.Names[weekendFlow.Completed],0,0,W,H,14,White,TextAnchor.MiddleCenter,true);
        }

        // Top-Right Signature Crimson Angled "Start Race" Banner (EXACT IMAGE 4!)
        var startBanner=Block(screen,1096,0,504,78,new Color(.56f,.07f,.10f,.96f));
        var sbBtn=startBanner.gameObject.AddComponent<Button>();sbBtn.targetGraphic=startBanner.GetComponent<Image>();
        var sbCols=sbBtn.colors;sbCols.highlightedColor=new Color(1.16f,.20f,.20f,1f);sbCols.pressedColor=new Color(.75f,.05f,.08f,1f);sbBtn.colors=sbCols;
        sbBtn.onClick.AddListener(()=>{if(weekendFlow.RaceReady)Qualifying();else OpenManagedSession();});
        // Red angled stripes on right edge
        PanelBox(screen,1504,0,28,78,F1Red);
        PanelBox(screen,1544,0,22,78,new Color(.76f,.06f,.08f,1f));
        HqIcon(screen,"brand",1120,20,44,34,F1Red);
        string startTitle=weekendFlow.RaceReady?"Start Race":"Start "+WeekendFlow.Names[weekendFlow.Completed];
        HqText(screen,startTitle,1180,8,310,36,24,White,TextAnchor.MiddleLeft,true);
        HqText(screen,track.country.ToUpperInvariant()+" GRAND PRIX",1180,42,310,26,14,new Color(.96f,.76f,.76f,1f),TextAnchor.MiddleLeft,true);

        // ── COLUMN 1 (CAR 1) & COLUMN 2 (CAR 2) — EXACT 1:1 IMAGE 4 SIDE-BY-SIDE CARDS ──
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

            // Card Outer Border (Crisp White Glow on selected car card — EXACT IMAGE 4!)
            PanelBox(screen,cx-2,94,516,748,isCardActive?F1SelWhite:HudBorder);
            PanelBox(screen,cx,96,512,744,new Color(.110f,.128f,.178f,.95f));

            // 1. Driver Header Strip (Portrait/Number + CAR 1 + 2ND | NAME)
            var hdrClick=Block(screen,cx+10,104,492,76,new Color(.135f,.158f,.218f,.96f));
            hdrClick.gameObject.AddComponent<Button>().onClick.AddListener(()=>{weekendSeat=seat;WeekendPage();});
            PanelBox(screen,cx+16,110,64,64,new Color(tCol.r*.28f,tCol.g*.28f,tCol.b*.28f,.98f));
            PanelBox(screen,cx+16,170,64,4,tCol);
            HqText(screen,"#"+drv.number,cx+16,112,64,58,22,White,TextAnchor.MiddleCenter,true);
            HqText(screen,"CAR "+(seat+1),cx+96,112,260,26,18,White,TextAnchor.MiddleLeft,true);
            HqText(screen,Ordinal(gridPos),cx+96,140,62,28,17,F1Sub,TextAnchor.MiddleLeft,true);
            PanelBox(screen,cx+158,144,4,20,tCol);
            HqText(screen,lastName,cx+172,140,260,28,18,White,TextAnchor.MiddleLeft,true);

            // 2. Embedded F1M24 Tyre Wear Degradation Graph + Strategy Stint Timeline (EXACT IMAGE 4!)
            PanelBox(screen,cx+12,188,488,184,new Color(.088f,.104f,.148f,.96f));
            var gRt=Rect(screen,"PrepWearGraph"+seat,cx+20,196,472,96);
            var wg=gRt.gameObject.AddComponent<StrategyWearGraphic>();wg.raycastTarget=false;
            wg.BindWeekend(weekend,seat,-1);

            // Lap scale markers (LAP 1 .. Mid .. Final)
            HqText(screen,"LAP   1",cx+22,294,110,20,11,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,(weekend.laps/2).ToString(),cx+210,294,90,20,11,F1Sub,TextAnchor.MiddleCenter,true);
            HqText(screen,weekend.laps.ToString(),cx+398,294,94,20,11,F1Sub,TextAnchor.MiddleRight,true);

            // Horizontal Stint Strategy Line with Circular Pirelli Rings
            PanelBox(screen,cx+24,328,460,5,new Color(.26f,.30f,.38f,1f));
            for(int s=0;s<=dr.stops;s++){
                int sLap=s==0?0:dr.boxLap[s];
                int eLap=s==dr.stops?weekend.laps:dr.boxLap[s+1];
                float sx=cx+24+460f*(sLap/(float)Mathf.Max(1,weekend.laps));
                float sw=Mathf.Max(16f,460f*((eLap-sLap)/(float)Mathf.Max(1,weekend.laps))-2f);
                PanelBox(screen,sx,328,sw,5,TyreTint(dr.compound[s]));
                Image rImg;Text rTxt;
                MakeTyreBadge(screen,sx-2,317,26,dr.compound[s],out rImg,out rTxt,11);
            }
            HqText(screen,"Strategy A  ·  "+dr.stops+" Stop"+(dr.stops>1?"s":""),cx+22,346,320,22,13,White,TextAnchor.MiddleLeft,false);
            HqText(screen,weekend.projectedTime(seat).ToString("0")+"s",cx+350,346,140,22,13,F1Sub,TextAnchor.MiddleRight,true);

            // 3. Driver Confidence Segmented Bar (EXACT IMAGE 4!)
            PanelBox(screen,cx+12,380,488,68,new Color(.128f,.148f,.206f,.94f));
            HqIcon(screen,"helmet",cx+24,394,32,32,F1Sub);
            HqText(screen,"Driver Confidence",cx+68,386,240,26,15,F1Sub,TextAnchor.MiddleLeft,false);
            string confWord=confPct>=80?"High":confPct>=58?"Medium":"Low";
            HqText(screen,confWord,cx+320,386,166,26,15,White,TextAnchor.MiddleRight,true);
            // 5-segment red -> white -> teal bar
            Color[] segCol={new Color(.75f,.24f,.30f,.9f),new Color(.75f,.24f,.30f,.9f),F1SelWhite,new Color(.16f,.68f,.64f,.85f),F1Cyan};
            for(int b=0;b<5;b++)PanelBox(screen,cx+68+b*84,424,78,6,b<(confPct/20)?segCol[b]:new Color(.20f,.24f,.32f,1f));
            PanelBox(screen,cx+68+416f*Mathf.Clamp01(dr.confidence)-2,418,4,18,F1Cyan);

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
                HqIcon(screen,rowIcons[r],cx+26,ry+13,28,28,selRow?F1DarkInk:F1Sub);
                HqText(screen,rowTitles[r],cx+68,ry,220,54,17,fg,TextAnchor.MiddleLeft,selRow);
                float valRight=r==0?cx+446:r==1&&parcFerme?cx+452:cx+486;
                HqText(screen,rowValues[r],cx+240,ry,valRight-(cx+240),54,16,valFg,TextAnchor.MiddleRight,true);
                if(r==0){
                    Image rImg;Text rTxt;
                    MakeTyreBadge(screen,cx+456,ry+11,32,dr.compound[0],out rImg,out rTxt,13);
                }else if(r==1&&parcFerme){
                    HqIcon(screen,"lock",cx+460,ry+15,24,24,selRow?F1DarkInk:F1Sub);
                }
            }

            // 5. Bottom Starting Position / Next Session Footer Bar
            PanelBox(screen,cx+12,768,488,60,new Color(.155f,.178f,.242f,.95f));
            string footLbl=weekendFlow.RaceReady?"STARTING POSITION   "+Ordinal(gridPos):"NEXT SESSION   "+WeekendFlow.Names[weekendFlow.Completed];
            HqText(screen,footLbl,cx+12,768,488,60,18,White,TextAnchor.MiddleCenter,true);
        }

        // ── COLUMN 3: CONTEXTUAL RIGHT INSPECTOR PANEL (EXACT 1:1 IMAGE 4: x=1086..1576) ──
        var actDr=weekend.drivers[weekendSeat];
        var actDrv=roster.slotDriver(roster.playerSlot(weekendSeat));
        PanelBox(screen,1084,94,494,748,HudBorder);
        PanelBox(screen,1086,96,490,744,new Color(.110f,.128f,.178f,.95f));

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
                PanelBox(screen,1110,ay,442,36,new Color(.135f,.156f,.216f,.82f));
                HqText(screen,aeroParts[a],1124,ay,220,36,15,White,TextAnchor.MiddleLeft,false);
                HqText(screen,"Spec "+specLevels[a]+" · No Issue",1330,ay,208,36,14,F1Sub,TextAnchor.MiddleRight,false);
            }
            HqText(screen,"POWERTRAIN CAR PARTS",1110,464,440,26,14,F1Sub,TextAnchor.MiddleLeft,true);
            string[] ptParts={"Engine","ERS","Gearbox"};
            int[] ptCond={94,86,91};
            for(int p=0;p<3;p++){
                float py=496+p*44;
                PanelBox(screen,1110,py,442,38,new Color(.135f,.156f,.216f,.82f));
                HqText(screen,ptParts[p],1124,py,220,38,15,White,TextAnchor.MiddleLeft,false);
                HqText(screen,ptCond[p]+"%",1350,py,188,38,15,F1Green,TextAnchor.MiddleRight,true);
            }
            // FIA Parc Fermé Notice Card (EXACT IMAGE 4 bottom-right box!)
            PanelBox(screen,1110,646,442,172,new Color(.086f,.102f,.146f,.96f));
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
                PanelBox(screen,1108,sy,446,100,new Color(.135f,.156f,.216f,.92f));
                Image rImg;Text rTxt;MakeTyreBadge(screen,1120,sy+24,52,actDr.compound[s],out rImg,out rTxt,18);
                HqText(screen,"STINT "+(s+1)+"  ·  LAP "+sLap+" → "+eLap,1186,sy+8,240,26,15,White,TextAnchor.MiddleLeft,true);
                HqText(screen,"END WEAR "+Mathf.RoundToInt(endW)+"%",1186,sy+34,200,22,13,endW<28?F1Red:F1Green,TextAnchor.MiddleLeft,true);
                HqButton(RaceSim.TYRES[actDr.compound[s]].ToUpperInvariant()+" ▾",1186,sy+60,164,32,()=>{weekend.cycleTyre(weekendSeat,stint,1);WeekendPage();},false,true,13);
                if(s>0){
                    HqButton("−1L",1362,sy+60,86,32,()=>{weekend.moveStop(weekendSeat,stint,-1,1);WeekendPage();},false,true,13);
                    HqButton("+1L",1456,sy+60,86,32,()=>{weekend.moveStop(weekendSeat,stint,1,1);WeekendPage();},false,true,13);
                }
            }
        }else if(prepInspectorRow==3){
            // FUEL LOAD INSPECTOR
            HqText(screen,"FUEL LOAD  ·  "+actDrv.name.ToUpperInvariant(),1108,112,446,34,18,White,TextAnchor.MiddleLeft,true);
            PanelBox(screen,1108,152,446,1,F1Divider);
            float fuelKg=(weekend.laps+actDr.fuelMargin)*track.length/1000f*.53f*1.45f;
            HqText(screen,"STARTING FUEL LOAD",1108,176,446,26,14,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,(weekend.laps+actDr.fuelMargin).ToString("0.0")+" LAPS  ("+fuelKg.ToString("0.0")+" kg)",1108,208,446,40,24,F1Cyan,TextAnchor.MiddleLeft,true);
            HqText(screen,"MARGIN VS RACE DISTANCE: "+actDr.fuelMargin.ToString("+0.0;-0.0")+" LAPS",1108,256,446,26,15,actDr.fuelMargin<0?F1Red:White,TextAnchor.MiddleLeft,true);
            HqBar(1108,294,446,16,Mathf.Clamp01((actDr.fuelMargin+1f)/5f),actDr.fuelMargin<0?F1Red:F1Amber);
            HqButton("−0.5 LAP (LIGHTER CAR)",1108,334,216,54,()=>{weekend.fuel(weekendSeat,-.5f);WeekendPage();},false,true,14);
            HqButton("+0.5 LAP (PUSH FUEL)",1338,334,216,54,()=>{weekend.fuel(weekendSeat,.5f);WeekendPage();},false,true,14);
            HqText(screen,"Under-fuelling saves car weight early in the race, requiring Lift & Coast later. Over-fuelling enables sustained Push Fuel mode.",1108,424,446,120,15,F1Sub,TextAnchor.UpperLeft,false);
        }else{
            // DRIVER OPTIONS & WEEKEND SETTINGS INSPECTOR
            HqText(screen,"WEEKEND & DRIVER OPTIONS",1108,112,446,34,18,White,TextAnchor.MiddleLeft,true);
            PanelBox(screen,1108,152,446,1,F1Divider);
            HqText(screen,"RACE DISTANCE (SET BEFORE FP1)",1108,176,446,24,13,F1Sub,TextAnchor.MiddleLeft,true);
            HqButton("LENGTH: "+(lapMode==0?"12 LAPS":lapMode==1?"HALF GP":"FULL GP"),1108,208,446,52,()=>{lapMode=(lapMode+1)%3;Prepare(careerRace,false);},false,notStarted,16);
            HqText(screen,"WEATHER CONDITIONS",1108,284,446,24,13,F1Sub,TextAnchor.MiddleLeft,true);
            HqButton(rain?"WEATHER: DYNAMIC RAIN":"WEATHER: DRY RACE",1108,316,446,52,()=>{rain=!rain;Prepare(careerRace,false);},rain,notStarted,16);
            HqText(screen,"CAR SETUP & TUNING",1108,402,446,24,13,F1Sub,TextAnchor.MiddleLeft,true);
            HqButton("OPEN CAR SET-UP SCREEN  ›",1108,434,446,58,()=>ShowCarSetupScreen(weekendSeat,false),true,true,17,"sliders");
        }

        // ── BOTTOM-RIGHT WEATHER & SETTINGS BAR (EXACT IMAGE 4!) ──
        PanelBox(screen,1194,852,384,40,new Color(.086f,.102f,.146f,.94f));
        PanelBox(screen,1194,852,384,1,HudBorder);
        HqText(screen,rain?"Partly Cloudy  |  Dynamic":"Clear Sky  |  0.00 mm",1208,852,300,40,14,White,TextAnchor.MiddleLeft,false);
        var setMini=Block(screen,1522,854,54,36,F1SlateHi);
        setMini.gameObject.AddComponent<Button>().onClick.AddListener(()=>{settingsReturn=WeekendPage;Settings();});
        HqIcon(setMini,"gear",480,180,640,640,White);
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
            var bg=Block(screen,0,0,W,H,new Color(.068f,.084f,.124f,.97f));
            pauseOverlay=bg.gameObject;bg.SetAsLastSibling();
            root=bg;
        }else{
            ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
            if(fullBackdrop)fullBackdrop.SetActive(true);
            if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
            themedPage=true;EnsureTheme();
            screen=Rect(safe,"CAR SETUP",0,0,W,H);
            PanelBox(screen,0,0,W,H,Ink);ThemedBackdrop();
            root=screen;
        }

        // Top Bar: ←  // P1 / CAR 1   [SWITCH CAR]
        PanelBox(root,0,0,W,74,new Color(.086f,.102f,.146f,.95f));
        PanelBox(root,0,74,W,1,HudBorder);
        var backBtn=Block(root,22,14,46,46,F1SlateHi);Skin(backBtn.GetComponent<Image>());
        backBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            if(live){ResumeCurrent();RefreshManaged();}else WeekendPage();
        });
        HqText(backBtn,"←",0,0,W,H,24,White,TextAnchor.MiddleCenter,true);
        HqText(root,"//",78,10,36,54,28,F1Red,TextAnchor.MiddleCenter,true);
        HqText(root,sessionTag+" / CAR "+(weekendSeat+1)+"  ·  "+roster.slotDriver(roster.playerSlot(weekendSeat)).name.ToUpperInvariant(),118,10,640,54,23,White,TextAnchor.MiddleLeft,true);

        var swBtn=Block(root,1310,15,264,44,F1SlateHi);Skin(swBtn.GetComponent<Image>());
        swBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{ShowCarSetupScreen(1-weekendSeat,live);});
        HqText(swBtn,"SWITCH TO CAR "+(2-weekendSeat)+"  ⇄",0,0,W,H,15,White,TextAnchor.MiddleCenter,true);

        // ── LEFT ACCORDION COLUMN (EXACT IMAGE 3 TOP-LEFT: x=24..516, y=92..876) ──
        PanelBox(root,24,92,492,46,new Color(.110f,.128f,.178f,.92f));
        HqText(root,"›  Compounds",40,92,260,46,16,F1Sub,TextAnchor.MiddleLeft,false);
        HqText(root,RaceSim.TYRES[d.compound[0]],300,92,198,46,15,White,TextAnchor.MiddleRight,true);

        PanelBox(root,24,144,492,46,new Color(.110f,.128f,.178f,.92f));
        HqText(root,"›  Car Parts",40,144,240,46,16,F1Sub,TextAnchor.MiddleLeft,false);
        HqText(root,canTune?"All Car Parts Fitted":"Parc Fermé",280,144,218,46,14,F1Sub,TextAnchor.MiddleRight,false);

        // Expanded Car Set-Up Box with bright blue/white active header
        PanelBox(root,22,198,496,556,F1Cyan);
        PanelBox(root,24,200,492,552,new Color(.102f,.122f,.176f,.96f));
        PanelBox(root,24,200,492,46,new Color(.175f,.235f,.395f,.98f));
        HqText(root,"⌄  Car Set-Up",40,200,260,46,17,White,TextAnchor.MiddleLeft,true);
        HqText(root,d.feedbackLaps==0?"Untested":Mathf.RoundToInt(d.confidence*100)+"% Fit",300,200,198,46,15,F1Cyan,TextAnchor.MiddleRight,true);

        HqText(root,"Adjust the car's set-up to improve your driver's satisfaction with their car. Testing on track will narrow the optimal range.",40,254,460,54,13,F1Sub,TextAnchor.UpperLeft,false);

        // 5 Compact Inline Slider Rows (EXACT IMAGE 3 TOP-LEFT!)
        for(int k=0;k<5;k++){
            int part=k;
            float ry=316+k*64;
            bool sel=setupSelectedParam==k;
            int val=d.setup[k];
            float frac=(val+10f)/20f;

            PanelBox(root,34,ry,472,56,sel?F1SelWhite:HudBorder);
            var rowBg=Block(root,36,ry+2,468,52,sel?new Color(.165f,.215f,.345f,.98f):new Color(.128f,.148f,.206f,.95f));
            rowBg.gameObject.AddComponent<Button>().onClick.AddListener(()=>{setupSelectedParam=part;ShowCarSetupScreen(weekendSeat,live);});

            HqText(root,SetupFullNames[k],46,ry+4,196,26,14,White,TextAnchor.MiddleLeft,sel);
            HqText(root,weekend.SetupValue(weekendSeat,k),244,ry+4,76,26,14,F1Cyan,TextAnchor.MiddleRight,true);

            // Clean thin white horizontal slider track + bright marker
            float tx=48,tw=268,ty=ry+38;
            PanelBox(root,tx,ty,tw,4,new Color(.32f,.38f,.50f,1f));
            PanelBox(root,tx+tw*.5f-1,ty-3,2,10,F1Sub);
            PanelBox(root,tx+tw*frac-3,ty-5,6,14,White);

            // Compact − / + steppers on right side of row
            var bm=Block(root,336,ry+9,74,38,F1SlateHi);Skin(bm.GetComponent<Image>());
            var btnM=bm.gameObject.AddComponent<Button>();btnM.interactable=canTune&&val>-10;
            btnM.onClick.AddListener(()=>{
                setupSelectedParam=part;
                if(live)weekendFlow.Active.TuneSetup(roster.playerSlot(weekendSeat),part,-1);else weekend.Tune(weekendSeat,part,-1);
                ShowCarSetupScreen(weekendSeat,live);
            });
            HqText(bm,"−",0,0,W,H,22,White,TextAnchor.MiddleCenter,true);

            var bp=Block(root,418,ry+9,74,38,F1SlateHi);Skin(bp.GetComponent<Image>());
            var btnP=bp.gameObject.AddComponent<Button>();btnP.interactable=canTune&&val<10;
            btnP.onClick.AddListener(()=>{
                setupSelectedParam=part;
                if(live)weekendFlow.Active.TuneSetup(roster.playerSlot(weekendSeat),part,1);else weekend.Tune(weekendSeat,part,1);
                ShowCarSetupScreen(weekendSeat,live);
            });
            HqText(bp,"+",0,0,W,H,22,White,TextAnchor.MiddleCenter,true);
        }

        // Highest Satisfaction Set-Up + Revert button (EXACT IMAGE 3!)
        HqText(root,"Highest Satisfaction Set-Up",40,646,320,28,15,F1Sub,TextAnchor.MiddleLeft,false);
        HqText(root,bestSetupPct[weekendSeat]+"%",380,646,118,28,16,F1Cyan,TextAnchor.MiddleRight,true);

        var revBtn=Block(root,36,686,468,48,F1SlateHi);Skin(revBtn.GetComponent<Image>());
        var rb=revBtn.gameObject.AddComponent<Button>();rb.interactable=canTune;
        rb.onClick.AddListener(()=>{
            for(int k=0;k<5;k++){
                int diff=savedBaselineSetup[weekendSeat,k]-d.setup[k];
                if(diff!=0){if(live)weekendFlow.Active.TuneSetup(roster.playerSlot(weekendSeat),k,diff);else weekend.Tune(weekendSeat,k,diff);}
            }
            ShowCarSetupScreen(weekendSeat,live);
        });
        HqText(revBtn,"↩  Revert to Baseline",0,0,W,H,16,White,TextAnchor.MiddleCenter,true);

        // Collapsed lower accordion items matching Image 3
        PanelBox(root,24,764,492,46,new Color(.110f,.128f,.178f,.92f));
        HqText(root,"›  Run Plan",40,764,240,46,16,F1Sub,TextAnchor.MiddleLeft,false);
        HqText(root,weekend.laps+" Laps",300,764,198,46,15,White,TextAnchor.MiddleRight,false);

        PanelBox(root,24,818,492,46,new Color(.110f,.128f,.178f,.92f));
        HqText(root,"›  Driving Options",40,818,280,46,16,F1Sub,TextAnchor.MiddleLeft,false);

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

    void ShowEngineering(int seat,bool live)=>ShowCarSetupScreen(seat,live);
}
}
