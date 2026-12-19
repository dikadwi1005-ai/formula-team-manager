using System;
using System.Linq;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    // Authentic F1 Manager 24 carbon-navy + official F1 Red + telemetry cyan palette
    static readonly Color F1Bg=new Color(.043f,.059f,.090f,1f);
    static readonly Color F1TopBar=new Color(.063f,.082f,.129f,.98f);
    static readonly Color F1Rail=new Color(.051f,.067f,.104f,.98f);
    static readonly Color F1Card=new Color(.114f,.125f,.176f,.96f);
    static readonly Color F1CardSub=new Color(.088f,.098f,.142f,.98f);
    static readonly Color F1CardHi=new Color(.165f,.180f,.248f,.98f);
    static readonly Color F1Border=new Color(.29f,.32f,.42f,.82f);
    static readonly Color F1Divider=new Color(.28f,.31f,.42f,.48f);
    static readonly Color F1Red=new Color(.882f,.024f,.000f,1f);
    static readonly Color F1Teal=new Color(.060f,.860f,.820f,1f);
    static readonly Color F1Green=new Color(.17f,.84f,.51f,1f);
    static readonly Color F1Amber=new Color(.98f,.73f,.18f,1f);
    static readonly Color F1Sub=new Color(.64f,.70f,.80f,1f);

    bool standingsConstructors;
    int hqInboxSelected,hqCalPage,hqCircuitSel,hqCarFocus,hqCarsSubMode,hqDesignPart,hqDriverFocus=-1,hqDriverDetailTab;
    int hqFacTab,hqFacSel,hqBoardTab,hqFinanceTab,hqTargetIdx=1;
    bool hqInboxRead;

    Text HqText(Transform parent,string value,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool bold=false,bool italic=false){
        var t=Label(parent,value,x,y,w,h,size,color,align);
        if((bold||italic)&&menuBold)t.font=menuBold;
        else if(menuFont)t.font=menuFont;
        t.fontStyle=FontStyle.Normal;
        return t;
    }
    void HqIcon(Transform parent,string kind,float x,float y,float w,float h,Color color){
        var r=Rect(parent,kind+" icon",x,y,w,h);
        var ic=r.gameObject.AddComponent<MenuIconGraphic>();
        ic.Kind=kind;ic.color=color;ic.raycastTarget=false;
    }
    void HqLine(float x,float y,float w,float h,Color color){
        Block(screen,x,y,w,h,color).GetComponent<Image>().raycastTarget=false;
    }
    void HqCard(float x,float y,float w,float h,string header=null,Color? accent=null,string rightTag=null){
        F1DarkCard(x,y,w,h,false,F1CardDark);
        if(!string.IsNullOrEmpty(header)){
            HqLine(x+3,y+3,w-6,40,F1CardSub);
            HqLine(x+3,y+2,w-6,3,accent??F1Teal);
            HqLine(x+3,y+43,w-6,1,F1Divider);
            HqText(screen,header,x+18,y+4,w-210,38,18,White,TextAnchor.MiddleLeft,true,true);
            if(!string.IsNullOrEmpty(rightTag))HqText(screen,rightTag,x+w-204,y+4,188,38,14,accent??F1Sub,TextAnchor.MiddleRight,true,false);
        }
    }
    Button HqButton(string label,float x,float y,float w,float h,Action action,bool primary=false,bool enabled=true,int fontSize=19,string icon=null){
        var bgCol=primary?F1ActiveWhite:F1CardRow;
        if(!enabled)bgCol=new Color(.10f,.11f,.16f,.82f);
        var rt=Block(screen,x,y,w,h,bgCol);
        var im=rt.GetComponent<Image>();
        SkinRound(im);
        var btn=rt.gameObject.AddComponent<Button>();
        btn.targetGraphic=im;
        btn.interactable=enabled;
        var colors=btn.colors;
        colors.highlightedColor=primary?new Color(.90f,.93f,.98f,1f):new Color(1.18f,1.22f,1.30f,1f);
        colors.pressedColor=primary?new Color(.78f,.82f,.88f,1f):new Color(.78f,.82f,.88f,1f);
        colors.disabledColor=new Color(.55f,.58f,.64f,.65f);
        btn.colors=colors;
        Color txtCol=!enabled?F1Sub:(primary?F1ActiveInk:White);
        if(!string.IsNullOrEmpty(icon)){
            HqIcon(screen,icon,x+w-36,y+(h-20f)*.5f,20,20,txtCol);
            HqText(rt,label,60,0,W-220,H,fontSize,txtCol,TextAnchor.MiddleLeft,true,primary);
        }else{
            HqText(rt,label,20,0,W-40,H,fontSize,txtCol,TextAnchor.MiddleCenter,true,primary);
        }
        btn.onClick.AddListener(()=>action());
        return btn;
    }
    void HqSegments(float x,float y,float w,float h,int filled,int total,Color color){
        float gap=6f,segW=(w-gap*(total-1))/Mathf.Max(1,total);
        for(int i=0;i<total;i++){
            HqLine(x+i*(segW+gap),y,segW,h,i<filled?color:new Color(.24f,.27f,.36f,1f));
        }
    }
    void HqBar(float x,float y,float w,float h,float frac,Color fill){
        HqLine(x,y,w,h,new Color(.19f,.22f,.30f,1f));
        float fw=Mathf.Clamp01(frac)*w;
        if(fw>1f)HqLine(x,y,fw,h,fill);
    }
    static string MoraleLabel(int morale)=>morale>=82?"Enthusiastic":morale>=68?"Positive":morale>=52?"Neutral":"Negative";
    static Color MoraleColor(int morale)=>morale>=82?F1Purple:morale>=68?F1Teal:morale>=52?White:F1Amber;

    static string RoundDateString(int round){
        string[] dates={"29 Feb - 2 Mar","7 - 9 Mar","22 - 24 Mar","5 - 7 Apr","19 - 21 Apr","3 - 5 May","17 - 19 May","24 - 26 May","7 - 9 Jun","21 - 23 Jun","28 - 30 Jun","5 - 7 Jul","19 - 21 Jul","26 - 28 Jul","23 - 25 Aug","30 Aug - 1 Sep","13 - 15 Sep","20 - 22 Sep","18 - 20 Oct","25 - 27 Oct","1 - 3 Nov","21 - 23 Nov","29 Nov - 1 Dec","6 - 8 Dec"};
        return dates[Mathf.Clamp(round,0,dates.Length-1)];
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  1:1 F1 MANAGER 24 CAREER HQ SHELL (Light Silver Grid + Bottom Icon Dock!)
    //  Matches Batch 1 image_12..15, Batch 2 image_1..2, Batch 3 image_3..15, Batch 4 image_1..4
    // ════════════════════════════════════════════════════════════════════════════════
    void OpenHqShell(string activeTab,string pageTitle,bool showStudioRight=false,Action backAction=null,string customRibbonTitle=null,string customRibbonSub=null,Action customRibbonAction=null,bool crimsonRibbon=false){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        if(!timingItalic)timingItalic=Resources.Load<Font>("Gridforge/Barlow-BoldItalic");
        screen=Rect(safe,"HQ_"+activeTab,0,0,W,H);

        // Authentic F1 Manager 24 Light Silver Architectural Grid Backdrop + Live 3D HQ Garage/Drivers Showroom
        F1LightBackdrop(showStudioRight,activeTab=="DRIVERS"?1:0);

        var selected=roster.sourceTeam(team);
        var ev=calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)];

        // Top-Left: [←] // PAGE TITLE (Red double slash + dark crisp ink!)
        F1LightHeader(pageTitle,null,backAction,false);

        // Top-Right Signature Angled Action Ribbon (» Continue / Race Targets / Start Season)
        if(customRibbonAction!=null){
            F1ActionRibbon(customRibbonTitle??"Continue",customRibbonSub??"",customRibbonAction,crimsonRibbon,false);
        }else if(career.seasonComplete()){
            F1ActionRibbon("Start Next Season","2027 Regulation Reset",()=>{career.nextSeason();venue=0;Save();HQ();},true,false);
        }else{
            F1ActionRibbon("Continue","To "+ev.country+" GP  ·  Round "+(career.round+1),()=>{
                venue=Mathf.Min(career.round,calendar.venues.Length-1);
                RenderHqRaceTargets();
            },false,false);
        }

        // ── BOTTOM-LEFT F1 MANAGER 24 FLOATING ICON DOCK (Chunky Mobile 956x70 — Exact Batch 1 image_12..15!) ──
        var dock=HudEdgeRect("HqBottomDock",0f,0f,18f,8f,956f,70f);
        ChildBox(dock,956,70,0,0,956,70,F1CardDark,true,false);
        ChildBox(dock,956,70,0,0,956,2,F1CardBorder,false,false);

        string[] navIds={"HOME","INBOX","CALENDAR","CIRCUITS","CARS","DRIVERS","FACILITIES","BOARD","FINANCES","STANDINGS","ONLINE"};
        string[] navIcons={"home","mail","calendar","map","car","helmet","wrench","people","chart","trophy","flag"};
        Action[] navActions={
            HQ,RenderHqInbox,RenderHqCalendar,RenderHqCircuits,
            ()=>{hqCarsSubMode=0;Development();},
            ()=>{hqDriverFocus=-1;RenderHqDrivers();},
            Personnel,RenderHqBoard,Finance,Standings,
            ()=>{onlineReturn=HQ;OpenOnlineLeague();}
        };

        float itemW=72f;
        for(int i=0;i<navIds.Length;i++){
            int idx=i;bool act=navIds[i]==activeTab;
            float ix=8f+i*itemW;
            var btnImg=ChildBox(dock,956,70,ix,6,itemW-6,58,act?F1ActiveWhite:new Color(0,0,0,0),true,true);
            var btn=btnImg.gameObject.AddComponent<Button>();btn.targetGraphic=btnImg;
            btn.onClick.AddListener(()=>navActions[idx]());
            Color icCol=act?F1ActiveInk:(navIds[i]=="ONLINE"?F1Teal:White);
            ChildIcon(dock,956,70,navIcons[i],ix+16,18,34,34,icCol);
            if(navIds[i]=="INBOX"&&!hqInboxRead){
                var badge=ChildBox(dock,956,70,ix+42,4,22,22,F1Red,true,false);
                ChildText(badge.transform,22,22,"1",0,0,22,22,13,White,TextAnchor.MiddleCenter,true);
            }
        }
        // Dock Utility Buttons: [⚙ Settings] & [⌂ Main Menu]
        ChildBox(dock,956,70,804,14,1,42,F1Divider,false,false);
        var gearBox=ChildBox(dock,956,70,814,6,62,58,F1CardRow,true,true);
        gearBox.gameObject.AddComponent<Button>().onClick.AddListener(()=>{settingsReturn=HQ;Settings();});
        ChildIcon(dock,956,70,"gear",830,20,30,30,White);

        var menuBox=ChildBox(dock,956,70,884,6,62,58,F1CardRow,true,true);
        menuBox.gameObject.AddComponent<Button>().onClick.AddListener(MainMenu);
        ChildText(dock,956,70,"⌂",884,6,62,58,28,F1Sub,TextAnchor.MiddleCenter,true);

        // ── BOTTOM-RIGHT DARK STATUS STRIP (Chunky Mobile 546x60 — Exact Batch 1 image_12!) ──
        var stRt=HudEdgeRect("HqStatusStrip",1f,0f,-18f,10f,546f,60f);
        ChildBox(stRt,546,60,0,0,546,60,new Color(.11f,.12f,.17f,.95f),true,false);
        ChildText(stRt,546,60,"2026",14,0,64,60,20,F1Sub,TextAnchor.MiddleLeft,true);
        ChildBox(stRt,546,60,82,18,10,24,F1Red,false,false);
        ChildText(stRt,546,60,ev.country+" · R"+(career.round+1),100,0,174,60,18,White,TextAnchor.MiddleLeft,true);
        ChildBox(stRt,546,60,278,14,1,32,F1Divider,false,false);
        ChildText(stRt,546,60,RoundDateString(career.round),286,0,130,60,16,F1Sub,TextAnchor.MiddleCenter,false);
        ChildBox(stRt,546,60,420,14,1,32,F1Divider,false,false);
        ChildText(stRt,546,60,"$"+career.balance.ToString("0.0")+"M",428,0,108,60,19,F1Teal,TextAnchor.MiddleRight,true);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  1. // HOME — Exact 2x3 Bento Grid (Batch 1 image_12.png!)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderHqHome(){
        OpenHqShell("HOME","HOME",false);
        var selected=roster.sourceTeam(team);
        var teamCol=TeamTint(selected.color);
        var ev=calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)];

        // ── TOP ROW (y=96..442) ──
        // 1A. Top-Left: TEAM + BOARD OBJECTIVES + WHITE "The Board" FOOTER (x=24..536)
        F1DarkCard(24,96,512,346,true,F1CardDark);
        var crestRt=Rect(screen,"HomeCrest",60,126,132,102);
        var crest=crestRt.gameObject.AddComponent<TimingTeamMark>();crest.SetIdentity(team,teamCol);crest.raycastTarget=false;
        HqLine(214,132,1,92,F1Divider);
        HqText(screen,selected.name.ToUpperInvariant(),234,136,284,84,28,White,TextAnchor.MiddleLeft,true);

        HqLine(42,252,476,1,F1Divider);
        int cRank=career.constructorRank(team);
        HqText(screen,"Season Objective",42,262,220,34,19,F1Sub);
        HqText(screen,cRank<=3?"Top 3 Finish":cRank<=6?"Top 6 Finish":"Points Contender",260,262,258,34,19,White,TextAnchor.MiddleRight,true);
        HqLine(42,302,476,1,F1Divider);
        HqText(screen,"Long-Term Objective",42,310,220,34,19,F1Sub);
        HqText(screen,"Constructors' Champion",240,310,278,34,19,White,TextAnchor.MiddleRight,true);

        // Pure Crisp White "The Board" Footer Button (Exact Batch 1 image_12!)
        var boardBtn=Block(screen,40,366,480,58,F1ActiveWhite);SkinRound(boardBtn.GetComponent<Image>());
        boardBtn.gameObject.AddComponent<Button>().onClick.AddListener(RenderHqBoard);
        ChildText(boardBtn,480,58,"The Board",20,0,380,58,21,F1ActiveInk,TextAnchor.MiddleLeft,true);
        ChildText(boardBtn,480,58,"›",420,0,44,58,28,F1ActiveInk,TextAnchor.MiddleCenter,true);

        // 1B. Top-Center: 2 SIDE-BY-SIDE DRIVER CARDS (x=554..1056)
        for(int i=0;i<2;i++){
            int seat=i;var drv=selected.drivers[i];int dPts=career.driverPoints[team*2+i];
            int mor=career.morale[i];float dx=554+i*256f;
            F1DarkCard(dx,96,246,346,false,F1CardDark,()=>{hqDriverFocus=seat;hqDriverDetailTab=0;RenderHqDrivers();});
            HqLine(dx+4,100,238,4,teamCol);
            HqText(screen,Ordinal(Mathf.Clamp(cRank*2-1+i,1,24)),dx+16,110,110,36,26,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"CAR "+(i+1),dx+148,112,82,30,17,F1Sub,TextAnchor.MiddleRight,true);
            HqText(screen,"★ "+(78+career.training[i]*2+(i==0?3:0)),dx+16,148,100,28,18,F1Teal,TextAnchor.MiddleLeft,true);
            HqText(screen,MoraleLabel(mor),dx+110,148,120,28,16,MoraleColor(mor),TextAnchor.MiddleRight,true);

            HqIcon(screen,"helmet",dx+58,186,128,128,teamCol);
            HqLine(dx+16,334,4,48,teamCol);
            string[] parts=drv.name.Split(' ');
            string first=parts.Length>1?parts[0]:"#"+drv.number;
            string last=parts.Length>1?parts[parts.Length-1]:drv.name;
            HqText(screen,first.ToUpperInvariant(),dx+28,330,204,24,16,F1Sub,TextAnchor.MiddleLeft,false);
            HqText(screen,last.ToUpperInvariant(),dx+28,356,204,34,24,White,TextAnchor.MiddleLeft,true);
            HqText(screen,dPts+" PTS  ·  SETUP +"+career.training[i],dx+16,400,214,28,16,F1Sub,TextAnchor.MiddleLeft,true);
        }

        // 1C. Top-Right: MENTALITY HUB CARD WITH DONUT RING (x=1074..1576)
        F1DarkCard(1074,96,502,346,false,F1CardDark,RenderHqMentalityHub);
        int avgMor=(career.morale[0]+career.morale[1])/2;
        F1DonutWidget(screen,1108,124,142,MoraleColor(avgMor),avgMor+"%",MoraleColor(avgMor),26);
        HqText(screen,"MENTALITY HUB",1270,146,288,38,24,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"("+MoraleLabel(avgMor)+")",1270,184,288,32,20,MoraleColor(avgMor),TextAnchor.MiddleLeft,true);
        HqLine(1096,280,458,1,F1Divider);
        HqText(screen,"Lowest Mentality",1096,290,220,30,18,F1Sub);
        HqText(screen,selected.drivers[career.morale[0]<=career.morale[1]?0:1].name,1300,290,254,30,18,White,TextAnchor.MiddleRight,true);
        HqText(screen,"Biggest Issue",1096,326,200,30,18,F1Sub);
        HqText(screen,career.job==-1?"Open Design Slot":"Car Performance",1280,326,274,30,18,F1Magenta,TextAnchor.MiddleRight,true);
        var mhBtn=Block(screen,1090,370,470,54,F1CardRow);SkinRound(mhBtn.GetComponent<Image>());mhBtn.GetComponent<Image>().raycastTarget=false;
        ChildText(mhBtn,470,54,"Mentality Hub",18,0,380,54,20,White,TextAnchor.MiddleLeft,true);
        ChildText(mhBtn,470,54,"›",416,0,40,54,26,F1Sub,TextAnchor.MiddleCenter,true);

        // ── BOTTOM ROW (y=458..808) ──
        // 2A. Bottom-Left: STANDINGS CARD (x=24..536)
        F1DarkCard(24,458,512,350,false,F1CardDark);
        string[] stIc={"people","helmet","trophy"};
        for(int t=0;t<3;t++){
            int ti=t;bool act=(t==0&&!standingsConstructors)||(t==1&&standingsConstructors);
            var tb=Block(screen,40+t*78,472,70,40,act?F1ActiveWhite:F1CardRow);SkinRound(tb.GetComponent<Image>());
            tb.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                if(ti==2){Standings();return;}
                standingsConstructors=ti==1;RenderHqHome();
            });
            ChildIcon(tb,70,40,stIc[t],22,7,26,26,act?F1ActiveInk:White);
        }
        if(!standingsConstructors){
            var cOrder=Enumerable.Range(0,roster.teamCount()).OrderByDescending(i=>career.constructorPoints(i)).Take(6).ToArray();
            for(int r=0;r<cOrder.Length;r++){
                int tid=cOrder[r];float ry=522+r*36f;
                Color col=TeamTint(roster.sourceTeam(tid).color);
                HqText(screen,(r+1).ToString(),44,ry,34,32,19,tid==team?F1Teal:F1Sub,TextAnchor.MiddleCenter,true);
                HqLine(82,ry+6,5,20,col);
                HqText(screen,roster.sourceTeam(tid).name,98,ry,310,32,19,tid==team?F1Teal:White,TextAnchor.MiddleLeft,tid==team);
                HqText(screen,career.constructorPoints(tid).ToString(),420,ry,92,32,19,White,TextAnchor.MiddleRight,true);
            }
        }else{
            var dOrder=Enumerable.Range(0,roster.carCount()).OrderByDescending(i=>career.driverPoints[i]).Take(6).ToArray();
            for(int r=0;r<dOrder.Length;r++){
                int slot=dOrder[r];int tid=slot/2;float ry=522+r*36f;
                Color col=TeamTint(roster.slotTeam(tid).color);
                HqText(screen,(r+1).ToString(),44,ry,34,32,19,tid==team?F1Teal:F1Sub,TextAnchor.MiddleCenter,true);
                HqLine(82,ry+6,5,20,col);
                HqText(screen,roster.slotDriver(slot).name,98,ry,310,32,19,tid==team?F1Teal:White,TextAnchor.MiddleLeft,tid==team);
                HqText(screen,career.driverPoints[slot].ToString(),420,ry,92,32,19,White,TextAnchor.MiddleRight,true);
            }
        }
        var stBtn=Block(screen,40,744,480,50,F1CardRow);SkinRound(stBtn.GetComponent<Image>());
        stBtn.gameObject.AddComponent<Button>().onClick.AddListener(Standings);
        ChildText(stBtn,480,50,"Standings",18,0,380,50,20,White,TextAnchor.MiddleLeft,true);
        ChildText(stBtn,480,50,"›",426,0,40,50,26,F1Sub,TextAnchor.MiddleCenter,true);

        // 2B. Bottom-Center: UP NEXT CIRCUIT CARD WITH DARKENED TRACK PHOTO (Exact Batch 1 image_12!)
        F1DarkCard(554,458,502,350,false,F1CardDark,()=>{hqCircuitSel=venue;RenderHqCircuits();});
        var raceTex=Resources.Load<Texture2D>("Gridforge/title-race-069");
        if(raceTex){
            var upPhoto=Rect(screen,"HomeUpNextPhoto",558,462,494,342).gameObject.AddComponent<RawImage>();
            upPhoto.texture=raceTex;upPhoto.color=new Color(.52f,.56f,.68f,.78f);upPhoto.raycastTarget=false;
            CoverCrop(upPhoto,494f,342f);
            var upTint=Block(screen,558,462,494,342,new Color(.08f,.10f,.16f,.58f));upTint.GetComponent<Image>().raycastTarget=false;
        }else{
            var upBg=Block(screen,558,462,494,342,new Color(.16f,.18f,.25f,.92f));upBg.GetComponent<Image>().raycastTarget=false;
        }
        var upTag=Block(screen,574,476,120,36,new Color(.07f,.09f,.14f,.92f));SkinRound(upTag.GetComponent<Image>());upTag.GetComponent<Image>().raycastTarget=false;
        ChildText(upTag,120,36,"UP NEXT",0,0,120,36,16,White,TextAnchor.MiddleCenter,true);
        var rdTag=Block(screen,988,476,50,36,F1ActiveWhite);SkinRound(rdTag.GetComponent<Image>());rdTag.GetComponent<Image>().raycastTarget=false;
        ChildText(rdTag,50,36,(career.round+1).ToString("00"),0,0,50,36,18,F1ActiveInk,TextAnchor.MiddleCenter,true);

        var cirRt=Rect(screen,"HomeUpNextCircuit",706,512,200,136);
        var cirGfx=cirRt.gameObject.AddComponent<TitleCircuitGraphic>();cirGfx.color=White;cirGfx.raycastTarget=false;
        cirGfx.Bind(Load<VenueData>("Tracks/"+ev.key).path);

        HqText(screen,ev.country.ToUpperInvariant(),574,656,462,50,36,White,TextAnchor.MiddleCenter,true);
        var datePill=Block(screen,634,720,342,44,new Color(.07f,.09f,.14f,.94f));SkinPill(datePill.GetComponent<Image>());datePill.GetComponent<Image>().raycastTarget=false;
        ChildText(datePill,342,44,(career.round+1).ToString("00")+"  "+RoundDateString(career.round).ToUpperInvariant(),0,0,342,44,17,White,TextAnchor.MiddleCenter,true);

        // 2C. Bottom-Right: UPCOMING EVENTS CARD (x=1074..1576)
        F1DarkCard(1074,458,502,350,false,F1CardDark);
        HqText(screen,"UPCOMING EVENTS",1098,476,450,34,22,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"IN 3 DAYS",1098,518,450,26,16,F1Sub,TextAnchor.MiddleLeft,true);
        var ev1=Block(screen,1096,548,458,60,F1CardRow);SkinRound(ev1.GetComponent<Image>());
        ev1.gameObject.AddComponent<Button>().onClick.AddListener(()=>{hqFinanceTab=2;Finance();});
        ChildIcon(ev1.transform,458,60,"chart",14,15,30,30,F1Teal);
        ChildText(ev1.transform,458,60,"Sponsor Negotiation",56,6,380,26,19,White,TextAnchor.MiddleLeft,true);
        ChildText(ev1.transform,458,60,"Title: "+Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)],56,32,380,22,15,F1Sub,TextAnchor.MiddleLeft,false);

        var ev2=Block(screen,1096,618,458,60,F1CardRow);SkinRound(ev2.GetComponent<Image>());
        ev2.gameObject.AddComponent<Button>().onClick.AddListener(()=>{hqCarsSubMode=1;Development();});
        ChildIcon(ev2.transform,458,60,"wrench",14,15,30,30,F1Purple);
        ChildText(ev2.transform,458,60,career.job==-1?"Car Parts Design Available":"Design Complete: "+Career.PARTS[career.job],56,6,380,26,19,White,TextAnchor.MiddleLeft,true);
        ChildText(ev2.transform,458,60,career.job==-1?"Assign engineers in Cars tab":"Spec "+(career.parts[career.job]+1)+" ready Round "+(career.due+1),56,32,380,22,15,F1Sub,TextAnchor.MiddleLeft,false);

        HqText(screen,"THIS WEEKEND",1098,688,450,24,16,F1Sub,TextAnchor.MiddleLeft,true);
        var ev3=Block(screen,1096,718,458,72,F1CardRow);SkinRound(ev3.GetComponent<Image>());
        ev3.gameObject.AddComponent<Button>().onClick.AddListener(()=>{venue=Mathf.Min(career.round,calendar.venues.Length-1);RenderHqRaceTargets();});
        ChildBox(ev3.transform,458,72,0,0,6,72,F1Red,false,false);
        ChildText(ev3.transform,458,72,ev.country.ToUpperInvariant()+" GRAND PRIX 2026",20,8,380,32,19,White,TextAnchor.MiddleLeft,true);
        ChildText(ev3.transform,458,72,"Round "+(career.round+1)+"  ·  "+ev.name,20,40,380,24,18,F1Sub,TextAnchor.MiddleLeft,false);
        ChildText(ev3.transform,458,72,"›",416,0,34,72,28,F1Teal,TextAnchor.MiddleCenter,true);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  2. // INBOX (Exact Batch 1 image_13.png!)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderHqInbox(){
        hqInboxRead=true;
        OpenHqShell("INBOX","INBOX",false);
        var selected=roster.sourceTeam(team);
        var teamCol=TeamTint(selected.color);
        var ev=calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)];

        string[] senders={"Annie Benoit","Race Engineering","Head of Aerodynamics","Commercial & Board"};
        string[] roles={"Personnel Officer","Chief Race Engineer","Aero Department","Board of Directors"};
        string[] subjects={
            "Pre-Race Briefing — "+ev.country+" GP",
            career.job!=-1?"Design Update: "+Career.PARTS[career.job]:"Design Centre Slot Available",
            "Financial Report & Cost Cap",
            "Driver Mentality & Targets"
        };
        string[] bodies={
            "Hi Team Principal,\n\nWelcome to "+selected.name+" ahead of the "+ev.country+" Grand Prix at "+ev.name+" ("+(ev.length/1000f).ToString("0.000")+" km · "+ev.laps+" laps).\n\n"+(string.IsNullOrWhiteSpace(career.news)?"Both cars have cleared scrutineering and are ready for FP1 practice runs.":career.news)+"\n\nOptimize tyre wear, ERS deployment, and driver confidence in Practice to maximize race pace.\n\nYours sincerely,\nAnnie Benoit",
            career.job!=-1?"Manufacturing of "+Career.PARTS[career.job]+" Spec "+(career.parts[career.job]+1)+" is on schedule for Round "+(career.due+1)+".\n\nDesign Centre Level "+career.facilities[0]+"/5 is currently operating at full capacity.":"The Design Centre currently has an open project slot.\n\nOpen the CARS tab to start a new Chassis, Front Wing, Rear Wing, Sidepods, Underfloor, or Suspension design within the $95M Cost Cap.",
            "Available Balance: $"+career.balance.ToString("0.0")+"M\nCost Cap Spent: $"+career.spent.ToString("0.0")+"M / $95.0M ($"+Math.Max(0,95.0-career.spent).ToString("0.0")+"M remaining).\n\nTitle Sponsor: "+Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)]+" (+$"+career.sponsorIncome()+".0M per race).\nLast race revenue: +$"+career.lastIncome.ToString("0.0")+"M.",
            selected.drivers[0].name+" ("+MoraleLabel(career.morale[0])+" "+career.morale[0]+"%) & "+selected.drivers[1].name+" ("+MoraleLabel(career.morale[1])+" "+career.morale[1]+"%).\n\nCurrent Constructors' Standing: P"+career.constructorRank(team)+" ("+career.constructorPoints(team)+" PTS)."
        };
        hqInboxSelected=Mathf.Clamp(hqInboxSelected,0,senders.Length-1);

        // Left Narrow Message List Card (x=24..512, y=104..810)
        F1DarkCard(24,104,488,706,true,F1CardDark);
        var flt=Block(screen,40,120,456,42,F1CardRow);SkinRound(flt.GetComponent<Image>());flt.GetComponent<Image>().raycastTarget=false;
        ChildText(flt,456,42,"▼   Filter   ·   All Messages",16,0,420,42,18,F1Sub,TextAnchor.MiddleLeft,true);

        for(int i=0;i<senders.Length;i++){
            int idx=i;bool act=i==hqInboxSelected;float ry=174+i*86f;
            var row=Block(screen,40,ry,456,76,act?F1ActiveWhite:F1CardRow);SkinRound(row.GetComponent<Image>());
            row.gameObject.AddComponent<Button>().onClick.AddListener(()=>{hqInboxSelected=idx;RenderHqInbox();});
            ChildIcon(row.transform,456,76,"people",14,22,30,30,act?F1ActiveInk:F1Sub);
            ChildBox(row.transform,456,76,56,16,4,18,teamCol,false,false);
            ChildText(row.transform,456,76,senders[i],68,10,280,28,17,act?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
            ChildText(row.transform,456,76,i==0?"Today":"R"+(career.round+1),356,10,86,28,17,act?F1ActiveInk:F1Sub,TextAnchor.MiddleRight,false);
            ChildText(row.transform,456,76,subjects[i],68,40,374,26,17,act?new Color(.24f,.28f,.36f,1f):F1Sub,TextAnchor.MiddleLeft,false);
        }

        var markAll=Block(screen,40,746,456,48,F1CardRow);SkinRound(markAll.GetComponent<Image>());
        markAll.gameObject.AddComponent<Button>().onClick.AddListener(()=>{hqInboxRead=true;RenderHqInbox();});
        ChildText(markAll,456,48,"✉   Mark All as Read",18,0,420,48,18,White,TextAnchor.MiddleLeft,true);

        // Right Wide Email Reader Card (x=532..1576, y=104..810)
        F1DarkCard(532,104,1044,706,false,F1CardDark);
        var hdr=Block(screen,536,108,1036,118,F1CardSub);hdr.GetComponent<Image>().raycastTarget=false;
        HqIcon(screen,"user",564,132,70,70,teamCol);
        HqText(screen,subjects[hqInboxSelected],656,120,760,38,26,White,TextAnchor.MiddleLeft,true);
        HqText(screen,senders[hqInboxSelected],656,160,500,26,17,White,TextAnchor.MiddleLeft,false);
        HqText(screen,roles[hqInboxSelected],656,186,500,24,18,F1Sub,TextAnchor.MiddleLeft,false);
        HqText(screen,hqInboxSelected==0?"Today":"Round "+(career.round+1),1410,126,136,28,18,F1Sub,TextAnchor.MiddleRight,false);
        HqLine(556,226,996,1,F1Divider);

        HqText(screen,bodies[hqInboxSelected],564,254,980,440,20,new Color(.88f,.91f,.96f,1f),TextAnchor.UpperLeft,false);
        Action[] quick={RenderHqRaceTargets,()=>{hqCarsSubMode=1;Development();},Finance,RenderHqDrivers};
        string[] quickLbl={"GO TO RACE TARGETS  ›","OPEN CAR DEVELOPMENT  ›","OPEN FINANCES  ›","OPEN DRIVERS  ›"};
        HqButton(quickLbl[hqInboxSelected],1180,726,364,58,quick[hqInboxSelected],true,true,17);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  3. // CALENDAR (Exact Batch 1 image_14.png!)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderHqCalendar(){
        OpenHqShell("CALENDAR","CALENDAR",false);
        int month=Mathf.Clamp(hqCalPage,0,9);
        string[] months={"FEB 2026","MAR 2026","APR 2026","MAY 2026","JUN 2026","JUL 2026","AUG 2026","SEP 2026","OCT 2026","NOV 2026"};

        // Left Full Monthly Grid Card (x=24..1128, y=104..810)
        F1DarkCard(24,104,1104,706,true,F1CardDark);
        var prevM=Block(screen,44,122,42,38,F1CardRow);SkinRound(prevM.GetComponent<Image>());
        prevM.gameObject.AddComponent<Button>().onClick.AddListener(()=>{hqCalPage=Mathf.Max(0,hqCalPage-1);RenderHqCalendar();});
        ChildText(prevM,42,38,"‹",0,0,42,38,24,White,TextAnchor.MiddleCenter,true);
        var nextM=Block(screen,94,122,42,38,F1CardRow);SkinRound(nextM.GetComponent<Image>());
        nextM.gameObject.AddComponent<Button>().onClick.AddListener(()=>{hqCalPage=Mathf.Min(months.Length-1,hqCalPage+1);RenderHqCalendar();});
        ChildText(nextM,42,38,"›",0,0,42,38,24,White,TextAnchor.MiddleCenter,true);
        HqText(screen,months[month],154,122,260,38,24,White,TextAnchor.MiddleLeft,true);

        var todayPill=Block(screen,580,122,190,38,F1CardRow);SkinRound(todayPill.GetComponent<Image>());
        todayPill.gameObject.AddComponent<Button>().onClick.AddListener(()=>{hqCalPage=Mathf.Clamp(career.round/3,0,9);RenderHqCalendar();});
        ChildText(todayPill,190,38,"📅   Today",0,0,190,38,18,White,TextAnchor.MiddleCenter,true);

        string[] days={"MON","TUE","WED","THU","FRI","SAT","SUN"};
        float cw=150f,ch=112f;
        for(int d=0;d<7;d++)HqText(screen,days[d],40+d*cw,174,cw,26,17,F1Sub,TextAnchor.MiddleLeft,true);

        int rStart=Mathf.Min(calendar.venues.Length-1,month*2);
        for(int cell=0;cell<35;cell++){
            int col=cell%7,row=cell/7;
            float cx=40+col*cw,cy=206+row*ch;
            int dayNum=cell-2;
            bool valid=dayNum>=1&&dayNum<=30;
            bool isToday=valid&&dayNum==18&&month==Mathf.Clamp(career.round/3,0,9);
            bool isGp=valid&&(dayNum==7||dayNum==21||dayNum==29);
            bool isEvent=valid&&dayNum==24;
            var cellBg=Block(screen,cx,cy,cw-6,ch-6,isToday?F1CardHi:isGp?new Color(.19f,.20f,.30f,.98f):F1CardSub);
            if(isToday){
                var ol=Block(screen,cx-2,cy-2,cw-2,ch-2,F1ActiveWhite);ol.GetComponent<Image>().raycastTarget=false;cellBg.SetAsLastSibling();
            }
            if(valid){
                HqText(screen,isToday?"Today":dayNum.ToString("00"),cx+10,cy+8,90,26,16,isToday?White:F1Sub,TextAnchor.MiddleLeft,true);
                if(isGp){
                    int gIdx=Mathf.Clamp(rStart+(dayNum>15?1:0),0,calendar.venues.Length-1);
                    HqLine(cx+10,cy+44,6,40,F1Red);
                    HqText(screen,calendar.venues[gIdx].country.ToUpperInvariant(),cx+22,cy+44,cw-34,22,16,White,TextAnchor.MiddleLeft,true);
                    HqText(screen,"R"+(gIdx+1).ToString("00")+" GP",cx+22,cy+66,cw-34,20,15,F1Teal,TextAnchor.MiddleLeft,true);
                }else if(isEvent){
                    HqIcon(screen,"wrench",cx+12,cy+52,24,24,F1Purple);
                    HqIcon(screen,"chart",cx+44,cy+52,24,24,F1Teal);
                }
            }
        }

        // Right Details Card (x=1148..1576, y=104..440 — Exact Batch 1 image_14!)
        F1DarkCard(1148,104,428,340,false,F1CardDark);
        var ev=calendar.venues[Mathf.Clamp(career.round,0,calendar.venues.Length-1)];
        HqText(screen,"NEXT RACE WEEKEND",1172,126,380,28,17,White,TextAnchor.MiddleLeft,true);
        HqLine(1172,162,380,1,F1Divider);
        HqText(screen,ev.country.ToUpperInvariant()+" GRAND PRIX",1172,176,380,34,22,F1Teal,TextAnchor.MiddleLeft,true);
        HqText(screen,ev.name+"\nRound "+(career.round+1)+" / "+calendar.venues.Length+"  ·  "+ev.laps+" Laps\n"+RoundDateString(career.round),1172,216,380,100,17,F1Sub,TextAnchor.UpperLeft,false);
        HqButton("GO TO RACE TARGETS  ›",1172,360,380,58,RenderHqRaceTargets,true,true,17);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  4. // CIRCUITS (Exact Batch 1 image_15.png!)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderHqCircuits(){
        OpenHqShell("CIRCUITS","CIRCUITS",false);
        hqCircuitSel=Mathf.Clamp(hqCircuitSel,0,calendar.venues.Length-1);
        int pageStart=(hqCircuitSel/8)*8;

        // Left Circuit Directory Card (x=24..564, y=104..810 — Exact Batch 1 image_15!)
        F1DarkCard(24,104,540,706,true,F1CardDark);
        HqText(screen,"//",42,120,30,36,24,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"GRAND PRIX 2026",74,120,310,36,22,White,TextAnchor.MiddleLeft,true);
        // Compact pager (1-8 | 9-16 | 17-24)
        for(int p=0;p<3;p++){
            int pg=p;bool act=pageStart==p*8;
            var pb=Block(screen,392+p*52,122,46,32,act?F1ActiveWhite:F1CardRow);SkinRound(pb.GetComponent<Image>());
            pb.gameObject.AddComponent<Button>().onClick.AddListener(()=>{hqCircuitSel=pg*8;RenderHqCircuits();});
            ChildText(pb,46,32,(p*8+1)+"",0,0,46,32,17,act?F1ActiveInk:White,TextAnchor.MiddleCenter,true);
        }

        int end=Mathf.Min(calendar.venues.Length,pageStart+8);
        for(int i=pageStart;i<end;i++){
            int idx=i;var v=calendar.venues[i];bool act=i==hqCircuitSel;bool nextRd=i==career.round;
            float ry=170+(i-pageStart)*77f;
            var row=Block(screen,40,ry,508,70,act?F1ActiveWhite:F1CardRow);SkinRound(row.GetComponent<Image>());
            row.gameObject.AddComponent<Button>().onClick.AddListener(()=>{hqCircuitSel=idx;RenderHqCircuits();});
            var miniRt=Rect(row,"MiniCir"+i,14*W/508f,10*H/70f,66*W/508f,50*H/70f);
            var mc=miniRt.gameObject.AddComponent<TitleCircuitGraphic>();mc.color=act?F1ActiveInk:F1Sub;mc.raycastTarget=false;
            mc.Bind(Load<VenueData>("Tracks/"+v.key).path);
            ChildText(row.transform,508,70,v.location.ToUpperInvariant(),92,10,270,28,18,act?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
            ChildText(row.transform,508,70,v.country,92,38,240,24,17,act?new Color(.25f,.29f,.38f,1f):F1Sub,TextAnchor.MiddleLeft,false);
            if(nextRd){
                var nr=ChildBox(row.transform,508,70,368,20,124,30,act?new Color(.82f,.85f,.90f,1f):F1CardSub,true,false);
                ChildText(nr.transform,124,30,"NEXT ROUND",0,0,124,30,15,act?F1ActiveInk:F1Teal,TextAnchor.MiddleCenter,true);
            }else{
                ChildText(row.transform,508,70,"R"+(i+1).ToString("00"),430,20,62,30,18,act?F1ActiveInk:F1Sub,TextAnchor.MiddleRight,true);
            }
        }

        // Right Circuit Detail Hero Card (x=590..1576, y=104..670 — Exact Batch 1 image_15!)
        var ev=calendar.venues[hqCircuitSel];
        var trk=GetPreviewTrack(ev.key);
        AnalyzeTrackTelemetry(trk,out int drsZones,out int corners,out float topKmh,out float estLap,out float pitLoss,out float downforce,out float tyreWear,out float overtaking);

        F1DarkCard(590,104,986,580,false,F1CardDark);
        // Hero Banner Top
        HqLine(594,108,978,194,new Color(.17f,.19f,.27f,.96f));
        var stPill=Block(screen,612,118,176,30,new Color(.09f,.11f,.16f,.88f));SkinRound(stPill.GetComponent<Image>());stPill.GetComponent<Image>().raycastTarget=false;
        ChildText(stPill,176,30,string.IsNullOrEmpty(ev.style)?"Power Circuit":ev.style+" Circuit",0,0,176,30,16,White,TextAnchor.MiddleCenter,true);
        var heroCir=Rect(screen,"CircuitHeroMap",974,116,220,96);
        var hc=heroCir.gameObject.AddComponent<TitleCircuitGraphic>();hc.color=White;hc.raycastTarget=false;
        hc.Bind(Load<VenueData>("Tracks/"+ev.key).path);
        HqText(screen,ev.country.ToUpperInvariant()+" GRAND PRIX",612,216,942,38,28,White,TextAnchor.MiddleCenter,true);
        HqText(screen,ev.name.ToUpperInvariant(),612,254,942,26,18,F1Sub,TextAnchor.MiddleCenter,false);

        // Pirelli Tyre Allocation Strip (S) C3 [x8]  (M) C2 [x3]  (H) C1 [x2]
        HqLine(594,302,978,44,F1CardSub);
        Image r1,r2,r3;Text t1,t2,t3;
        MakeTyreBadge(screen,612,310,28,0,out r1,out t1,13);HqText(screen,"C3 (x8)",646,306,86,36,18,White,TextAnchor.MiddleLeft,true);
        MakeTyreBadge(screen,744,310,28,1,out r2,out t2,13);HqText(screen,"C2 (x3)",778,306,86,36,18,White,TextAnchor.MiddleLeft,true);
        MakeTyreBadge(screen,876,310,28,2,out r3,out t3,13);HqText(screen,"C1 (x2)",910,306,86,36,18,White,TextAnchor.MiddleLeft,true);
        HqText(screen,drsZones+" DRS ZONES  ·  "+corners+" CORNERS",1230,306,326,36,17,F1Teal,TextAnchor.MiddleRight,true);

        // Key Circuit Stats Row
        string[] kLbl={"First Grand Prix","Laps","Circuit Length","Race Distance","Est. Lap Pace"};
        string[] kVal={"2004",ev.laps.ToString(),(ev.length/1000f).ToString("0.000")+" km",(ev.length*ev.laps/1000f).ToString("0.0")+" km",FormatLap(estLap)};
        for(int k=0;k<5;k++){
            float kx=614+k*192f;
            HqText(screen,kLbl[k],kx,358,184,24,17,F1Sub);
            HqText(screen,kVal[k],kx,384,184,32,22,White,TextAnchor.MiddleLeft,true);
        }
        HqLine(612,428,944,1,F1Divider);

        // Bottom-Left Weather Forecast Box + Bottom-Right Track Telemetry
        F1DarkCard(612,444,544,218,false,F1CardSub);
        HqIcon(screen,"calendar",864,462,40,40,F1Sub);
        HqText(screen,"WEATHER FORECAST",632,510,504,30,19,White,TextAnchor.MiddleCenter,true);
        HqText(screen,RoundDateString(hqCircuitSel),764,548,240,34,18,F1Teal,TextAnchor.MiddleCenter,true);
        HqLine(632,600,504,1,F1Divider);
        HqText(screen,"Chance of Rain",632,612,240,34,18,F1Sub);
        HqText(screen,ev.key=="bahrain"?"0%":(15+(hqCircuitSel*13)%50)+"%",910,612,226,34,18,F1Teal,TextAnchor.MiddleRight,true);

        HqText(screen,"Track Abrasiveness",1180,456,220,34,17,F1Sub);
        HqText(screen,DemandRating(tyreWear),1390,456,164,34,17,DemandColor(tyreWear),TextAnchor.MiddleRight,true);
        HqLine(1180,498,374,1,F1Divider);
        HqText(screen,"Historic Safety Car",1180,508,220,34,17,F1Sub);
        HqText(screen,(35+(hqCircuitSel*17)%55)+"%",1390,508,164,34,17,F1Amber,TextAnchor.MiddleRight,true);
        HqLine(1180,550,374,1,F1Divider);
        HqText(screen,"Pit Lane Time Loss",1180,560,220,34,17,F1Sub);
        HqText(screen,"~ "+pitLoss.ToString("0")+"s",1390,560,164,34,17,White,TextAnchor.MiddleRight,true);

        HqButton("QUICK RACE THIS CIRCUIT  ›",1180,612,374,50,()=>{venue=hqCircuitSel;Prepare(false);},true,true,16);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  5. // CARS & // CAR PARTS DEVELOPMENT (Exact Batch 2 image_1..2 & Batch 3 image_5..10!)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderHqDevelopment(){
        if(hqCarsSubMode==1){RenderHqCarDevelopmentQueue();return;}
        OpenHqShell("CARS","CARS",true);
        var selected=roster.sourceTeam(team);
        var teamCol=TeamTint(selected.color);
        hqCarFocus=Mathf.Clamp(hqCarFocus,0,1);
        var drv=selected.drivers[hqCarFocus];

        // Left Column (x=24..596): CAR 1 | CAR 2 (live 3D car preview!) + CAR PARTS DEVELOPMENT + Team Branding
        for(int c=0;c<2;c++){
            int ci=c;bool act=hqCarFocus==c;float cx=24+c*292f;
            F1DarkCard(cx,104,280,220,act,F1CardDark,()=>{hqCarFocus=ci;RenderHqDevelopment();});
            if(studioShowcase&&studioShowcase.Texture){
                var pvRt=Rect(screen,"CarCard3D_"+c,cx+4,108,272,162);
                var pvIm=pvRt.gameObject.AddComponent<RawImage>();pvIm.texture=studioShowcase.Texture;pvIm.raycastTarget=false;
                pvIm.uvRect=c==0?new UnityEngine.Rect(.32f,.14f,.64f,.72f):new UnityEngine.Rect(.24f,.14f,.64f,.72f);
            }else{
                HqIcon(screen,"car",cx+74,132,132,110,act?teamCol:F1Sub);
            }
            HqLine(cx+4,268,272,52,new Color(.09f,.10f,.15f,.96f));
            HqLine(cx+4,268,272,3,act?teamCol:F1Divider);
            HqText(screen,"CAR "+(c+1),cx+18,274,140,36,21,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"#"+selected.drivers[c].number,cx+168,274,94,36,18,F1Teal,TextAnchor.MiddleRight,true);
        }

        // Car Analysis button
        F1DarkCard(24,336,572,50,false,F1CardDark,()=>{hqCarsSubMode=1;RenderHqDevelopment();});
        HqText(screen,"|·|   Car Analysis & Specs",46,336,460,50,18,White,TextAnchor.MiddleLeft,true);

        // Large CAR PARTS DEVELOPMENT Blueprint Card (Exact Batch 2 image_1!)
        F1DarkCard(24,404,572,226,false,new Color(.10f,.12f,.18f,.96f),()=>{hqCarsSubMode=1;RenderHqDevelopment();});
        HqIcon(screen,"car",196,432,228,136,new Color(.42f,.52f,.72f,.45f));
        HqIcon(screen,"wrench",44,574,30,30,F1Sub);
        HqText(screen,"CAR PARTS DEVELOPMENT",86,570,380,38,21,White,TextAnchor.MiddleLeft,true);
        HqText(screen,career.job==-1?"OPEN SLOT ›":"ACTIVE: "+Career.PARTS[career.job].ToUpperInvariant()+" ›",380,570,198,38,17,F1Purple,TextAnchor.MiddleRight,true);

        F1DarkCard(24,648,572,54,false,F1CardDark,()=>{hqCarsSubMode=1;RenderHqDevelopment();});
        HqText(screen,"Warehouse  ·  Fitted Parts: "+string.Join(" / ",career.parts.Select((p,idx)=>Career.PARTS[idx].Substring(0,2).ToUpperInvariant()+" S"+p)),44,648,532,54,18,White,TextAnchor.MiddleLeft,true);

        F1DarkCard(24,714,572,54,false,F1CardDark,()=>{creatorReturn=Development;OpenCreateTeamWizard();ctStep=4;RenderCreateTeamWizard();});
        HqText(screen,"Team Branding & Livery",44,714,532,54,17,White,TextAnchor.MiddleLeft,true);

        // Center Floating Driver & Assigned Engineer Card (x=616..1068, y=104..476)
        F1DarkCard(616,104,452,374,false,F1CardDark);
        HqIcon(screen,"helmet",638,124,72,72,teamCol);
        HqText(screen,"CAR "+(hqCarFocus+1),726,126,280,28,20,White,TextAnchor.MiddleLeft,true);
        HqLine(726,162,4,20,teamCol);
        HqText(screen,drv.name.ToUpperInvariant(),740,158,300,28,17,White,TextAnchor.MiddleLeft,true);
        HqLine(638,212,408,1,F1Divider);
        HqText(screen,"Total Points this Season",638,224,260,28,18,F1Sub);
        HqText(screen,career.driverPoints[team*2+hqCarFocus].ToString(),920,224,126,28,18,White,TextAnchor.MiddleRight,true);
        HqText(screen,"Car Pace Gain",638,258,260,28,18,F1Sub);
        HqText(screen,"+"+(career.paceGain()*100f).ToString("0.0")+"%",920,258,126,28,18,F1Teal,TextAnchor.MiddleRight,true);

        var quoteBox=Block(screen,638,300,408,74,F1CardSub);SkinRound(quoteBox.GetComponent<Image>());quoteBox.GetComponent<Image>().raycastTarget=false;
        ChildText(quoteBox,408,74,career.morale[hqCarFocus]>=68?"HAPPY WITH CAR BALANCE":"WANTS MORE DOWNFORCE",16,0,376,74,16,career.morale[hqCarFocus]>=68?F1Teal:F1Magenta,TextAnchor.MiddleCenter,true);

        HqText(screen,"ASSIGNED STAFF",638,386,300,24,17,F1Sub,TextAnchor.MiddleLeft,true);
        HqLine(638,418,4,36,teamCol);
        HqText(screen,hqCarFocus==0?"A. LARDON · RACE ENGINEER":"A. CHAN · RACE ENGINEER",652,418,390,36,18,White,TextAnchor.MiddleLeft,true);

        // Right Column: CAR PERFORMANCE RANKING PANEL (x=1090..1576, y=104..810 — Exact Batch 2 image_1!)
        F1DarkCard(1090,104,486,706,false,F1CardDark);
        HqText(screen,"CAR "+(hqCarFocus+1)+" - PERFORMANCE",1114,122,380,32,20,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"Current Overall Ranking",1114,154,280,24,17,F1Sub);
        int carRank=Mathf.Clamp(career.constructorRank(team)*2-1+hqCarFocus,1,24);
        HqText(screen,Ordinal(carRank),1114,182,160,44,32,carRank<=8?F1Teal:F1Amber,TextAnchor.MiddleLeft,true);

        string[] pLabels={"Top Speed","DRS Effectiveness","Low Speed Cornering","Medium Speed Cornering","High Speed Cornering","Dirty Air Tolerance","Tyre Preservation","Engine Cooling"};
        for(int a=0;a<pLabels.Length;a++){
            float ay=244+a*66f;
            int rank=Mathf.Clamp(carRank+((a*3+career.parts[a%4])%5)-2,1,24);
            float frac=1f-(rank-1)/23f;
            HqText(screen,pLabels[a],1114,ay,320,26,18,F1Sub);
            HqText(screen,Ordinal(rank),1450,ay,102,26,17,rank<=8?F1Teal:rank<=15?White:F1Amber,TextAnchor.MiddleRight,true);
            HqBar(1114,ay+32,438,8,Mathf.Max(.12f,frac),rank<=8?F1Teal:rank<=15?White:F1Amber);
            // Average on Grid tick
            HqLine(1114+219,ay+27,2,18,F1Sub);
        }
        HqText(screen,"|  Average on Grid",1114,774,300,24,17,F1Sub);
    }

    void RenderHqCarDevelopmentQueue(){
        OpenHqShell("CARS","CARS / CAR PARTS DEVELOPMENT",true,()=>{hqCarsSubMode=0;RenderHqDevelopment();});
        // Sub-tabs: DESIGN AND RESEARCH (active white) | MANUFACTURE
        F1SubTabBar(new[]{"DESIGN AND RESEARCH","MANUFACTURE"},0,24,92,_=>{});

        // Left Queue + 6-Part Design Selector (Exact Batch 3 image_6 & image_10!)
        F1DarkCard(24,152,780,658,true,F1CardDark);
        HqText(screen,"//",44,168,30,34,22,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"CHOOSE A CAR PART TO DESIGN",76,168,520,34,21,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"Cost Cap: $"+career.spent.ToString("0.0")+"M / $95M",560,170,224,30,18,F1Teal,TextAnchor.MiddleRight,true);

        // Active Project Banner if running
        if(career.job!=-1){
            var actBox=Block(screen,44,216,740,68,new Color(.20f,.13f,.32f,.96f));SkinRound(actBox.GetComponent<Image>());actBox.GetComponent<Image>().raycastTarget=false;
            ChildIcon(actBox.transform,740,68,"wrench",16,18,32,32,F1Purple);
            ChildText(actBox.transform,740,68,Career.PARTS[career.job].ToUpperInvariant()+"  ·  SPEC "+(career.parts[career.job]+1),62,10,360,28,19,White,TextAnchor.MiddleLeft,true);
            ChildText(actBox.transform,740,68,"In Design  ·  Completes Round "+(career.due+1),62,38,360,22,17,F1Purple,TextAnchor.MiddleLeft,true);
        }

        // 4 Real Upgradable Core Parts (Front Wing, Rear Wing, Floor, Cooling) styled exactly like Batch 3 image_6!
        hqDesignPart=Mathf.Clamp(hqDesignPart,0,Career.PARTS.Length-1);
        for(int p=0;p<Career.PARTS.Length;p++){
            int idx=p;bool sel=p==hqDesignPart;
            float ry=(career.job!=-1?300f:224f)+p*88f;
            var row=Block(screen,44,ry,740,78,sel?F1ActiveWhite:F1CardRow);SkinRound(row.GetComponent<Image>());
            row.gameObject.AddComponent<Button>().onClick.AddListener(()=>{hqDesignPart=idx;RenderHqCarDevelopmentQueue();});
            ChildIcon(row.transform,740,78,"wrench",18,22,34,34,sel?F1ActiveInk:F1Sub);
            ChildText(row.transform,740,78,Career.PARTS[p].ToUpperInvariant(),68,12,340,30,20,sel?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
            ChildText(row.transform,740,78,"Current Spec "+career.parts[p]+"  ·  Est. Cost $"+career.cost(p).ToString("0.0")+"M",68,44,420,24,17,sel?new Color(.25f,.29f,.38f,1f):F1Sub,TextAnchor.MiddleLeft,false);
            ChildText(row.transform,740,78,career.job==p?"IN DESIGN":"SELECT ›",560,20,162,38,18,sel?F1ActiveInk:(career.job==p?F1Purple:F1Teal),TextAnchor.MiddleRight,true);
        }

        // Right Panel: DESIGN DETAILS + START PROJECT (Exact Batch 3 image_7..9!)
        int sp=hqDesignPart;
        double cost=career.cost(sp);
        bool canStart=career.job==-1&&career.parts[sp]<5&&career.balance>=cost&&career.spent+cost<=95.0;
        F1DarkCard(828,152,748,658,false,F1CardDark);
        HqText(screen,"//  DESIGN "+Career.PARTS[sp].ToUpperInvariant(),856,174,690,36,24,White,TextAnchor.MiddleLeft,true);
        HqLine(856,218,692,1,F1Divider);
        HqText(screen,"DESIGN SUMMARY",856,236,400,26,18,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,"Next Spec",856,272,300,32,18,F1Sub);HqText(screen,"Spec "+(career.parts[sp]+1),1220,272,324,32,19,White,TextAnchor.MiddleRight,true);
        HqText(screen,"Estimated Cost",856,312,300,32,18,F1Sub);HqText(screen,"$"+cost.ToString("0.0")+"M",1220,312,324,32,20,F1Purple,TextAnchor.MiddleRight,true);
        HqText(screen,"Cash Remaining",856,352,300,32,18,F1Sub);HqText(screen,"$"+Math.Max(0,career.balance-cost).ToString("0.0")+"M",1220,352,324,32,19,F1Teal,TextAnchor.MiddleRight,true);
        HqText(screen,"Cost Cap Remaining",856,392,300,32,18,F1Sub);HqText(screen,"$"+Math.Max(0,95.0-career.spent-cost).ToString("0.0")+"M",1220,392,324,32,19,White,TextAnchor.MiddleRight,true);
        HqText(screen,"Performance Gain",856,432,300,32,18,F1Sub);HqText(screen,"+0.8% Pace  ·  +Cornering",1180,432,364,32,19,F1Green,TextAnchor.MiddleRight,true);
        HqLine(856,482,692,1,F1Divider);
        HqText(screen,"Upgrading your Design Centre & Wind Tunnel in Facilities reduces development cost and increases performance gains.",856,502,692,90,17,F1Sub,TextAnchor.UpperLeft,false);

        // Purple Confirm Project Button (Exact Batch 3 image_8!)
        var goBtn=Block(screen,856,698,692,76,canStart?F1Purple:F1CardRow);SkinRound(goBtn.GetComponent<Image>());
        var gb=goBtn.gameObject.AddComponent<Button>();gb.targetGraphic=goBtn.GetComponent<Image>();gb.interactable=canStart;
        gb.onClick.AddListener(()=>{if(career.design(sp)){Save();RenderHqCarDevelopmentQueue();}});
        ChildText(goBtn,692,76,career.job!=-1?"PROJECT ALREADY IN PROGRESS":canStart?"✓   START DESIGN PROJECT   ($"+cost.ToString("0.0")+"M)":"INSUFFICIENT FUNDS / COST CAP",0,0,692,76,20,canStart?White:F1Sub,TextAnchor.MiddleCenter,true);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  6. // DRIVERS & // DRIVERS / CAR X & // MENTALITY HUB (Batch 3 image_3, 4, 11..14)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderHqDrivers(){
        if(hqDriverFocus>=0){RenderHqDriverDetail(hqDriverFocus);return;}
        OpenHqShell("DRIVERS","DRIVERS",true);
        var selected=roster.sourceTeam(team);
        var teamCol=TeamTint(selected.color);

        F1SubTabBar(new[]{"RACING TEAM","MENTALITY HUB"},0,24,92,idx=>{if(idx==1)RenderHqMentalityHub();});

        // 2x2 MAIN DRIVERS + RACE ENGINEERS (Exact Batch 3 image_4!)
        for(int i=0;i<2;i++){
            int seat=i;var drv=selected.drivers[i];float dx=24+i*276f;
            // Top Driver Card
            F1DarkCard(dx,152,262,274,i==0,F1CardDark,()=>{hqDriverFocus=seat;hqDriverDetailTab=0;RenderHqDrivers();});
            HqLine(dx+4,156,254,4,teamCol);
            HqText(screen,Ordinal(Mathf.Clamp(career.constructorRank(team)*2-1+i,1,24)),dx+16,166,100,32,22,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"★ "+(78+career.training[i]*2+(i==0?3:0)),dx+16,198,100,26,18,F1Teal,TextAnchor.MiddleLeft,true);
            HqText(screen,"CAR "+(i+1),dx+166,168,80,26,18,F1Sub,TextAnchor.MiddleRight,true);
            HqIcon(screen,"helmet",dx+74,228,112,102,teamCol);
            HqLine(dx+16,356,4,46,teamCol);
            HqText(screen,drv.name.ToUpperInvariant(),dx+28,354,220,48,20,White,TextAnchor.MiddleLeft,true);

            // Affinity Link Badge
            var aff=Block(screen,dx+68,434,126,30,F1CardDark);SkinRound(aff.GetComponent<Image>());aff.GetComponent<Image>().raycastTarget=false;
            bool highAff=career.morale[i]>=65;
            ChildText(aff,126,30,highAff?"HIGH AFFINITY":"MED AFFINITY",0,0,126,30,12,highAff?F1Teal:F1Amber,TextAnchor.MiddleCenter,true);

            // Bottom Race Engineer Card
            F1DarkCard(dx,474,262,272,false,F1CardDark);
            HqText(screen,"★ "+(75+career.facilities[2]*3+i),dx+16,490,100,26,17,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"ENG "+(i+1),dx+166,490,80,26,18,F1Sub,TextAnchor.MiddleRight,true);
            HqIcon(screen,"user",dx+78,530,106,106,F1Sub);
            HqLine(dx+16,664,4,46,F1Teal);
            HqText(screen,i==0?"AMAURY LARDON":"ALEX CHAN",dx+28,664,220,46,19,White,TextAnchor.MiddleLeft,true);
        }

        // Middle DETAILS Card (x=592..1096, y=152..534)
        var d0=selected.drivers[0];
        F1DarkCard(592,152,504,382,false,F1CardDark);
        HqText(screen,"DETAILS  ·  "+d0.name.ToUpperInvariant(),616,172,456,30,19,White,TextAnchor.MiddleLeft,true);
        HqLine(616,210,456,1,F1Divider);
        string[] dKeys={"Driver Number","Overall Rating","Setup Knowledge","Overall Mentality","Season Points","Development Focus"};
        string[] dVals={"#"+d0.number,(81+career.training[0]*2).ToString(),"Level "+career.training[0]+" / 5",MoraleLabel(career.morale[0])+" ("+career.morale[0]+"%)",career.driverPoints[team*2]+" PTS","Balanced Training"};
        for(int k=0;k<dKeys.Length;k++){
            float ky=224+k*44f;
            HqText(screen,dKeys[k],616,ky,220,34,18,F1Sub);
            HqText(screen,dVals[k],836,ky,236,34,18,k==3?MoraleColor(career.morale[0]):White,TextAnchor.MiddleRight,true);
        }

        // Bottom Training / Prep Action
        HqButton("INSPECT DRIVER 1 PROFILE  ›",592,554,244,62,()=>{hqDriverFocus=0;hqDriverDetailTab=0;RenderHqDrivers();},true,true,16);
        HqButton("INSPECT DRIVER 2 PROFILE  ›",852,554,244,62,()=>{hqDriverFocus=1;hqDriverDetailTab=0;RenderHqDrivers();},false,true,16);

        // Right MENTALITY HUB Shortcut Card (Exact Batch 3 image_4!)
        F1DarkCard(1124,524,452,188,false,F1CardDark,RenderHqMentalityHub);
        int avgMor=(career.morale[0]+career.morale[1])/2;
        F1DonutWidget(screen,1152,554,124,MoraleColor(avgMor),avgMor+"%",MoraleColor(avgMor),22);
        HqText(screen,"MENTALITY HUB",1294,574,264,34,21,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"("+MoraleLabel(avgMor)+")",1294,610,264,30,17,MoraleColor(avgMor),TextAnchor.MiddleLeft,true);
    }

    void RenderHqDriverDetail(int seat){
        var selected=roster.sourceTeam(team);
        var drv=selected.drivers[seat];
        var teamCol=TeamTint(selected.color);
        OpenHqShell("DRIVERS","DRIVERS / CAR "+(seat+1),true,()=>{hqDriverFocus=-1;RenderHqDrivers();});

        // Left Tall Driver Card (Exact Batch 3 image_11..14!)
        F1DarkCard(24,104,480,706,false,F1CardDark);
        HqLine(28,108,472,4,teamCol);
        HqIcon(screen,"helmet",164,146,200,180,teamCol);
        HqText(screen,drv.name.ToUpperInvariant(),48,342,432,46,28,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"★ "+(78+career.training[seat]*2+(seat==0?3:0))+"  ·  "+MoraleLabel(career.morale[seat]),48,392,432,28,17,MoraleColor(career.morale[seat]),TextAnchor.MiddleLeft,true);
        HqLine(48,436,432,1,F1Divider);
        string[] pk={"Team","Championship","Driver Position","Driver Number","Setup Level","Season Points"};
        string[] pv={selected.name,"Formula 2026","Car "+(seat+1),"#"+drv.number,career.training[seat]+" / 5",career.driverPoints[team*2+seat]+" PTS"};
        for(int k=0;k<pk.Length;k++){
            float ky=452+k*44f;
            HqText(screen,pk[k],48,ky,210,34,18,F1Sub);
            HqText(screen,pv[k],260,ky,220,34,18,White,TextAnchor.MiddleRight,true);
        }
        HqButton("SWITCH TO CAR "+(seat==0?2:1),48,732,432,54,()=>{hqDriverFocus=1-seat;RenderHqDrivers();},false,true,17);

        // Top 4 Sub-Tabs: MENTALITY | RATINGS | DEVELOPMENT | FACILITIES
        string[] dTabs={"MENTALITY","RATINGS","DEVELOPMENT","FACILITIES"};
        hqDriverDetailTab=Mathf.Clamp(hqDriverDetailTab,0,3);
        F1SubTabBar(dTabs,hqDriverDetailTab,536,104,idx=>{hqDriverDetailTab=idx;RenderHqDrivers();});

        F1DarkCard(536,162,560,648,true,F1CardDark);
        HqText(screen,"//",558,180,30,34,22,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,dTabs[hqDriverDetailTab],590,180,460,34,22,White,TextAnchor.MiddleLeft,true);
        HqLine(558,224,516,1,F1Divider);

        if(hqDriverDetailTab==0){
            HqText(screen,"Overall Mentality",558,244,240,36,19,White);
            HqText(screen,MoraleLabel(career.morale[seat])+" ("+career.morale[seat]+"%)",800,244,270,36,20,MoraleColor(career.morale[seat]),TextAnchor.MiddleRight,true);
            HqText(screen,"KEY OPINIONS",558,312,400,26,18,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"Personal Situation",558,350,240,32,17,F1Sub);HqText(screen,"Positive",840,350,230,32,17,F1Teal,TextAnchor.MiddleRight,true);
            HqText(screen,"Team Performance",558,392,240,32,17,F1Sub);HqText(screen,career.constructorRank(team)<=5?"Positive":"Neutral",840,392,230,32,17,White,TextAnchor.MiddleRight,true);
            HqText(screen,"Team Principal",558,434,240,32,17,F1Sub);HqText(screen,MoraleLabel(career.morale[seat]),840,434,230,32,17,MoraleColor(career.morale[seat]),TextAnchor.MiddleRight,true);
            HqButton("OPEN MENTALITY HUB  ›",558,520,516,54,RenderHqMentalityHub,false,true,17);
        }else if(hqDriverDetailTab==1){
            string[] skills={"Cornering","Braking","Reactions","Accuracy","Control","Smoothness","Adaptability","Overtaking","Defending"};
            int bVal=76+career.training[seat]*3+(seat==0?3:0);
            for(int s=0;s<9;s++){
                float sx=558+(s%3)*174f,sy=246+(s/3)*126f;
                var sb=Block(screen,sx,sy,164,108,F1CardRow);SkinRound(sb.GetComponent<Image>());sb.GetComponent<Image>().raycastTarget=false;
                int sv=Mathf.Clamp(bVal+((s*5+seat*7)%11)-5,55,99);
                ChildText(sb,164,108,skills[s],0,18,164,28,18,F1Sub,TextAnchor.MiddleCenter,false);
                ChildText(sb,164,108,sv+" / 100",0,52,164,38,22,sv>=84?F1Teal:White,TextAnchor.MiddleCenter,true);
            }
        }else if(hqDriverDetailTab==2){
            double simCost=1.5;
            bool canTrain=career.training[seat]<5&&career.balance>=simCost&&career.spent+simCost<=95.0;
            HqText(screen,"Driver Simulator Training boosts setup confidence and cornering speed every race weekend.",558,244,516,74,17,F1Sub,TextAnchor.UpperLeft,false);
            HqText(screen,"Current Setup Level",558,340,260,32,18,F1Sub);HqText(screen,"Level "+career.training[seat]+" / 5",830,340,240,32,20,F1Teal,TextAnchor.MiddleRight,true);
            HqSegments(558,386,516,14,career.training[seat],5,F1Teal);
            HqButton(career.training[seat]>=5?"MAX LEVEL REACHED":"TRAIN DRIVER  ($"+simCost.ToString("0.0")+"M)",558,440,516,64,()=>{if(career.coach(seat)){Save();RenderHqDrivers();}},canTrain,canTrain,18);
        }else{
            string[] facs={"Race Simulator","Team Hub","Memorabilia Room"};
            for(int f=0;f<3;f++){
                float fy=244+f*92f;
                var fb=Block(screen,558,fy,516,78,f==0?F1ActiveWhite:F1CardRow);SkinRound(fb.GetComponent<Image>());
                fb.gameObject.AddComponent<Button>().onClick.AddListener(Personnel);
                ChildText(fb,516,78,facs[f],20,12,340,28,18,f==0?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
                ChildText(fb,516,78,"Level "+career.facilities[Mathf.Min(f,career.facilities.Length-1)]+" / 5",20,42,340,24,14,f==0?new Color(.25f,.29f,.38f,1f):F1Sub,TextAnchor.MiddleLeft,false);
            }
        }
    }

    void RenderHqMentalityHub(){
        OpenHqShell("DRIVERS","MENTALITY HUB",true,HQ);
        int avgMor=(career.morale[0]+career.morale[1])/2;
        var selected=roster.sourceTeam(team);

        F1SubTabBar(new[]{"OVERVIEW","FULL REPORT"},0,24,92,_=>{});
        F1DarkCard(24,152,556,658,true,F1CardDark);
        F1DonutWidget(screen,192,186,220,MoraleColor(avgMor),avgMor+"%",White,34);
        HqText(screen,"MENTALITY SUMMARY",44,418,516,28,18,White,TextAnchor.MiddleCenter,true);
        HqText(screen,"("+MoraleLabel(avgMor)+")",44,446,516,26,18,MoraleColor(avgMor),TextAnchor.MiddleCenter,true);

        string[] states={"Enthusiastic","Positive","Neutral","Negative","Demoralised"};
        Color[] sCols={F1Purple,F1Teal,White,F1Amber,F1Red};
        int[] counts={
            career.morale.Count(m=>m>=82),
            career.morale.Count(m=>m>=68&&m<82),
            career.morale.Count(m=>m>=52&&m<68),
            career.morale.Count(m=>m<52),
            0
        };
        for(int s=0;s<5;s++){
            float sy=496+s*56f;
            var r=Block(screen,44,sy,516,48,s==1?F1CardRow:F1CardSub);SkinRound(r.GetComponent<Image>());r.GetComponent<Image>().raycastTarget=false;
            ChildText(r,516,48,states[s],20,0,320,48,18,sCols[s],TextAnchor.MiddleLeft,true);
            ChildText(r,516,48,counts[s]>0?counts[s].ToString():"-",380,0,116,48,18,sCols[s],TextAnchor.MiddleRight,true);
        }

        // Right Biggest Issue & Lowest Mentality (Exact Batch 3 image_3!)
        F1DarkCard(1084,152,492,174,false,F1CardDark);
        HqText(screen,"BIGGEST ISSUE",1108,174,440,26,18,White,TextAnchor.MiddleLeft,true);
        HqText(screen,career.job==-1?"Car Development Idle":"Car Performance",1108,206,440,34,22,F1Magenta,TextAnchor.MiddleLeft,true);
        HqLine(1108,256,444,1,F1Divider);
        HqText(screen,"TEAM MEMBERS AFFECTED",1108,270,300,28,18,F1Sub);
        HqText(screen,"2 / 2",1420,270,132,28,17,F1Magenta,TextAnchor.MiddleRight,true);

        int lowIdx=career.morale[0]<=career.morale[1]?0:1;
        F1DarkCard(1084,348,492,380,false,F1CardDark);
        HqIcon(screen,"helmet",1108,372,72,72,TeamTint(selected.color));
        HqText(screen,"CAR "+(lowIdx+1)+" DRIVER",1198,376,340,26,18,F1Sub);
        HqText(screen,selected.drivers[lowIdx].name.ToUpperInvariant(),1198,404,340,34,21,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"OVERALL MENTALITY",1108,468,360,24,17,F1Sub);
        HqText(screen,MoraleLabel(career.morale[lowIdx])+" ("+career.morale[lowIdx]+"%)",1108,494,360,36,24,MoraleColor(career.morale[lowIdx]),TextAnchor.MiddleLeft,true);
        HqButton("BOOST TEAM MORALE  ($0.8M)",1108,644,444,58,()=>{
            if(career.balance>=0.8){career.balance-=0.8;career.morale[0]=Mathf.Min(100,career.morale[0]+10);career.morale[1]=Mathf.Min(100,career.morale[1]+10);Save();RenderHqMentalityHub();}
        },career.balance>=0.8,career.balance>=0.8,17);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  7. // FACILITIES MANAGEMENT (Exact Batch 3 image_15 & Batch 4 image_1!)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderHqPersonnel(){
        OpenHqShell("FACILITIES","FACILITIES MANAGEMENT",true);
        string[] fTabs={"CAR DEVELOPMENT","STAFF","OPERATIONS"};
        hqFacTab=Mathf.Clamp(hqFacTab,0,2);
        F1SubTabBar(fTabs,hqFacTab,24,92,idx=>{hqFacTab=idx;RenderHqPersonnel();});

        // 2x3 Grid of Facility Cards (mapped cleanly to our 4 Career.FACILITIES + 2 operational wings!)
        string[] allNames={"Design Centre","Wind Tunnel","Factory & Pit Crew","Race Simulator","Weather Centre","Board Room"};
        string[] allDescs={
            "Increases car part development speed and unlocks extra engineering slots.",
            "Improves aerodynamic testing accuracy and cornering performance gains.",
            "Reduces pit-stop times and speeds up part manufacturing turnaround.",
            "Accelerates driver setup familiarity and confidence gain in practice.",
            "Improves rainfall forecast accuracy for race-day tyre strategy.",
            "Raises Board confidence gain and team attractiveness for top drivers."
        };
        hqFacSel=Mathf.Clamp(hqFacSel,0,allNames.Length-1);

        for(int f=0;f<allNames.Length;f++){
            int idx=f;bool sel=f==hqFacSel;
            int coreIdx=Mathf.Min(f,career.facilities.Length-1);
            int lvl=career.facilities[coreIdx];
            float fx=24+(f%2)*352f,fy=156+(f/2)*172f;
            var card=Block(screen,fx,fy,336,154,sel?F1ActiveWhite:F1CardDark);SkinRound(card.GetComponent<Image>());
            if(!sel){
                var ol=Block(screen,fx-1.5f,fy-1.5f,339,157,F1CardBorder);SkinRound(ol.GetComponent<Image>());ol.GetComponent<Image>().raycastTarget=false;
                card.SetAsLastSibling();
            }
            card.gameObject.AddComponent<Button>().onClick.AddListener(()=>{hqFacSel=idx;RenderHqPersonnel();});
            ChildText(card.transform,336,154,allNames[f],16,38,304,38,22,sel?F1ActiveInk:White,TextAnchor.MiddleCenter,true);
            for(int s=0;s<5;s++){
                ChildBox(card.transform,336,154,96+s*30,92,24,8,s<lvl?(sel?F1ActiveInk:White):new Color(.42f,.46f,.56f,.55f),true,false);
            }
            ChildText(card.transform,336,154,"Level "+lvl+" / 5",16,112,304,26,17,sel?new Color(.24f,.28f,.36f,1f):F1Sub,TextAnchor.MiddleCenter,true);
        }

        // Bottom Left Description Box
        HqText(screen,allNames[hqFacSel].ToUpperInvariant(),24,696,688,26,18,F1LightInk,TextAnchor.MiddleLeft,true);
        HqText(screen,allDescs[hqFacSel],24,724,688,74,18,new Color(.22f,.25f,.34f,1f),TextAnchor.UpperLeft,false);

        // Right Detail & Upgrade Card (Exact Batch 3 image_15 & Batch 4 image_1!)
        int selCore=Mathf.Min(hqFacSel,career.facilities.Length-1);
        int curLvl=career.facilities[selCore];
        double upCost=career.facilityCost(selCore);
        bool canUp=curLvl<5&&career.balance>=upCost&&career.spent+upCost<=95.0;

        F1DarkCard(1040,156,536,480,false,F1CardDark);
        var lvlBadge=Block(screen,1066,180,44,44,F1CardRow);SkinRound(lvlBadge.GetComponent<Image>());lvlBadge.GetComponent<Image>().raycastTarget=false;
        ChildText(lvlBadge,44,44,curLvl.ToString(),0,0,44,44,22,F1Purple,TextAnchor.MiddleCenter,true);
        HqText(screen,allNames[hqFacSel],1124,178,420,34,24,White,TextAnchor.MiddleLeft,true);
        HqSegments(1124,216,180,7,curLvl,5,F1Purple);

        HqText(screen,"Condition",1066,258,200,26,18,F1Sub);
        HqText(screen,"98%",1440,258,110,26,17,F1Teal,TextAnchor.MiddleRight,true);
        HqBar(1066,290,484,8,.98f,F1Teal);

        HqText(screen,"100%",1066,322,230,34,24,F1Teal,TextAnchor.MiddleCenter,true);
        HqText(screen,"Effectiveness",1066,356,230,24,17,F1Sub,TextAnchor.MiddleCenter,false);
        HqLine(1308,326,1,54,F1Divider);
        HqText(screen,"$"+(curLvl*74)+"k",1320,322,230,34,24,White,TextAnchor.MiddleCenter,true);
        HqText(screen,"Monthly Upkeep",1320,356,230,24,17,F1Sub,TextAnchor.MiddleCenter,false);
        HqLine(1066,400,484,1,F1Divider);

        HqText(screen,"FACILITY EFFECTS",1066,416,320,24,17,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,"Performance Bonus",1066,450,280,28,17,White);
        HqText(screen,"+"+(curLvl*12)+"%  →  +"+((Mathf.Min(5,curLvl+1))*12)+"%",1320,450,230,28,17,F1Purple,TextAnchor.MiddleRight,true);

        var upBtn=Block(screen,1066,544,484,64,canUp?F1ActiveWhite:F1CardRow);SkinRound(upBtn.GetComponent<Image>());
        var ub=upBtn.gameObject.AddComponent<Button>();ub.targetGraphic=upBtn.GetComponent<Image>();ub.interactable=canUp;
        ub.onClick.AddListener(()=>{if(career.upgrade(selCore)){Save();RenderHqPersonnel();}});
        ChildText(upBtn,484,64,curLvl>=5?"MAX LEVEL (5 / 5)":"↑   UPGRADE TO LEVEL "+(curLvl+1)+"   ($"+upCost.ToString("0.0")+"M)",0,0,484,64,18,canUp?F1ActiveInk:F1Sub,TextAnchor.MiddleCenter,true);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  8. // BOARD (Exact Batch 4 image_2.png!)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderHqBoard(){
        OpenHqShell("BOARD","BOARD",true);
        var selected=roster.sourceTeam(team);
        var teamCol=TeamTint(selected.color);

        F1SubTabBar(new[]{"TEAM RATING","BOARD CONFIDENCE","BOARD BUDGET"},hqBoardTab,24,92,idx=>{hqBoardTab=idx;RenderHqBoard();});

        int rating=Mathf.Clamp(340+(12-career.constructorRank(team))*42+career.constructorPoints(team),140,950);
        string tier=rating>=750?"Leader":rating>=600?"Revered":rating>=525?"Noteworthy":rating>=450?"Established":"Underdog";

        // Left Team Rating Card (Exact Batch 4 image_2!)
        F1DarkCard(24,156,560,654,true,F1CardDark);
        var mkRt=Rect(screen,"BoardCrest",148,194,108,86);
        var mk=mkRt.gameObject.AddComponent<TimingTeamMark>();mk.SetIdentity(team,teamCol);mk.raycastTarget=false;
        HqLine(278,198,1,78,F1Divider);
        HqText(screen,selected.name.ToUpperInvariant(),298,208,268,58,24,White,TextAnchor.MiddleLeft,true);
        int stars=Mathf.Clamp(rating/170,1,5);
        HqText(screen,new string('★',stars)+new string('☆',5-stars),44,302,520,34,22,White,TextAnchor.MiddleCenter,true);

        HqText(screen,"TEAM DETAILS",48,366,300,26,18,White,TextAnchor.MiddleLeft,true);
        HqLine(48,398,512,1,F1Divider);
        HqText(screen,"Name",48,410,200,30,17,F1Sub);HqText(screen,selected.name,260,410,300,30,17,White,TextAnchor.MiddleRight,true);
        HqText(screen,"Nationality",48,448,200,30,17,F1Sub);HqText(screen,ManagerNat(),260,448,300,30,17,White,TextAnchor.MiddleRight,true);

        var rBox=Block(screen,48,500,512,72,F1CardRow);SkinRound(rBox.GetComponent<Image>());rBox.GetComponent<Image>().raycastTarget=false;
        ChildText(rBox,512,72,"Rating",18,10,160,28,17,White,TextAnchor.MiddleLeft,true);
        ChildText(rBox,512,72,rating+" ("+tier+")",220,10,274,28,17,F1Teal,TextAnchor.MiddleRight,true);
        ChildBox(rBox,512,72,18,48,476,8,F1CardSub,true,false);
        ChildBox(rBox,512,72,18,48,476f*(rating/1000f),8,F1Teal,true,false);

        HqText(screen,"Constructors' Results",48,596,260,32,17,F1Sub);HqText(screen,career.constructorPoints(team)+" / 750",340,596,220,32,17,White,TextAnchor.MiddleRight,true);
        HqText(screen,"Drivers' Results",48,638,260,32,17,F1Sub);HqText(screen,(career.driverPoints[team*2]+career.driverPoints[team*2+1])+" / 250",340,638,220,32,17,White,TextAnchor.MiddleRight,true);
        HqText(screen,"Season Progress",48,680,260,32,17,F1Sub);HqText(screen,"Round "+(career.round+1)+" / "+calendar.venues.Length,340,680,220,32,17,F1Teal,TextAnchor.MiddleRight,true);

        // Middle TEAM RATING TIERS Card (Exact Batch 4 image_2!)
        F1DarkCard(606,156,430,540,false,F1CardDark);
        HqText(screen,"TEAM RATING",630,178,380,30,19,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"Team rating measures how well your team performs in the Constructors' and Drivers' Championships. Higher tiers unlock stronger sponsors and top talent.",630,218,382,130,18,F1Sub,TextAnchor.UpperLeft,false);
        HqText(screen,"TEAM RATING TIERS",630,368,380,26,18,F1Sub,TextAnchor.MiddleLeft,true);
        HqLine(630,398,382,1,F1Divider);
        string[] tiers={"Leader","Revered","Noteworthy","Established","Underdog"};
        string[] ranges={"750+","600 - 749","525 - 599","450 - 524","< 450"};
        for(int t=0;t<5;t++){
            float ty=414+t*48f;bool act=tiers[t]==tier;
            HqText(screen,tiers[t],630,ty,200,36,18,act?F1Teal:White,TextAnchor.MiddleLeft,act);
            HqText(screen,ranges[t],830,ty,182,36,18,act?F1Teal:F1Sub,TextAnchor.MiddleRight,true);
        }

        // Right TEAM PRINCIPAL PROFILE Card (Exact Batch 4 image_2!)
        F1DarkCard(1176,472,400,220,false,F1CardDark,()=>{profileReturn=RenderHqBoard;OpenProfile();});
        HqIcon(screen,"user",1350,496,52,52,F1Sub);
        HqText(screen,"TEAM PRINCIPAL",1200,554,352,24,17,F1Sub,TextAnchor.MiddleCenter,true);
        HqText(screen,"PROFILE",1200,580,352,36,26,White,TextAnchor.MiddleCenter,true);
        HqText(screen,"Rating "+ManagerRating(),1200,620,352,26,17,F1Teal,TextAnchor.MiddleCenter,true);
        HqBar(1224,658,304,8,Mathf.Clamp01(ManagerRating()/2000f),F1Teal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  9. // FINANCES & // SPONSORS (Exact Batch 4 image_3 & Batch 2 image_5..8!)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderHqFinance(){
        OpenHqShell("FINANCES","FINANCES",true);
        var selected=roster.sourceTeam(team);
        var teamCol=TeamTint(selected.color);

        hqFinanceTab=Mathf.Clamp(hqFinanceTab,0,2);
        F1SubTabBar(new[]{"OVERVIEW","SPENDING BREAKDOWN","SPONSOR NEGOTIATION"},hqFinanceTab,24,92,idx=>{hqFinanceTab=idx;RenderHqFinance();});

        if(hqFinanceTab==2){
            // Exact Batch 2 image_5 Sponsor Negotiation 3-Card Showcase!
            HqText(screen,"SELECT TITLE SPONSOR FOR "+career.year+(career.sponsor!=0?"  ·  SIGNED":career.round>0?"  ·  LOCKED AFTER ROUND 1":""),24,158,960,30,19,F1LightInk,TextAnchor.MiddleLeft,true);
            Color[] spCols={new Color(.08f,.25f,.30f,.96f),new Color(.17f,.22f,.13f,.96f),new Color(.24f,.09f,.25f,.96f)};
            int[] spPay={0,2,3,5};
            for(int s=1;s<Career.SPONSORS.Length;s++){
                int idx=s;bool act=career.sponsor==s;float sx=24+(s-1)*332f;
                F1DarkCard(sx,204,314,444,act,spCols[(s-1)%spCols.Length],()=>{if(career.sign(idx)){Save();RenderHqFinance();}});
                HqText(screen,"★ "+s,sx+18,220,80,28,17,White,TextAnchor.MiddleLeft,true);
                HqText(screen,Career.SPONSORS[s].ToUpperInvariant(),sx+20,358,274,64,24,White,TextAnchor.MiddleCenter,true);
                HqText(screen,"+$"+spPay[s]+".0M / RACE",sx+20,446,274,34,19,F1Teal,TextAnchor.MiddleCenter,true);
                HqText(screen,s==3?"Bonus target: 12+ pts":"Guaranteed per race",sx+20,486,274,26,17,F1Sub,TextAnchor.MiddleCenter,false);
                if(act)HqText(screen,"✓  ACTIVE SPONSOR",sx+20,584,274,36,18,F1ActiveWhite,TextAnchor.MiddleCenter,true);
                else if(career.sponsor==0&&career.round==0)HqText(screen,"TAP TO SIGN DEAL",sx+20,584,274,36,18,F1Teal,TextAnchor.MiddleCenter,true);
            }
            // Right TOTAL FUNDING Panel
            F1DarkCard(1060,156,516,544,false,F1CardDark);
            F1DonutWidget(screen,1088,186,116,F1Magenta,"+",F1Magenta,28);
            HqText(screen,"TOTAL FUNDING",1224,192,320,24,18,F1Sub);
            HqText(screen,"$"+(career.sponsorIncome()*24).ToString("0.0")+"M",1224,220,320,44,34,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"/ $95.0M Cost Cap",1224,268,320,24,17,F1Sub);
            HqLine(1088,332,460,1,F1Divider);
            HqText(screen,"GUARANTEED PER RACE",1088,350,300,24,17,F1Sub);
            HqText(screen,"Title Sponsor",1088,386,240,30,18,F1Teal);HqText(screen,"+$"+career.sponsorIncome().ToString("0.0")+"M",1340,386,208,30,19,F1Teal,TextAnchor.MiddleRight,true);
            HqText(screen,"Last Race Income",1088,430,240,30,18,F1Magenta);HqText(screen,"+$"+career.lastIncome.ToString("0.0")+"M",1340,430,208,30,19,F1Magenta,TextAnchor.MiddleRight,true);
            return;
        }

        // Left Current Balance Card (Exact Batch 4 image_3!)
        F1DarkCard(24,156,560,654,true,F1CardDark);
        var mkRt=Rect(screen,"FinCrest",148,192,108,86);
        var mk=mkRt.gameObject.AddComponent<TimingTeamMark>();mk.SetIdentity(team,teamCol);mk.raycastTarget=false;
        HqLine(278,196,1,78,F1Divider);
        HqText(screen,selected.name.ToUpperInvariant(),298,206,268,58,24,White,TextAnchor.MiddleLeft,true);

        HqText(screen,"Current Balance",44,322,520,26,18,F1Sub,TextAnchor.MiddleCenter,false);
        HqText(screen,"$"+career.balance.ToString("0.0")+"M",44,352,520,56,42,White,TextAnchor.MiddleCenter,true);
        HqLine(48,434,512,1,F1Divider);

        var r1=Block(screen,48,458,512,62,F1CardRow);SkinRound(r1.GetComponent<Image>());r1.GetComponent<Image>().raycastTarget=false;
        ChildText(r1,512,62,"Sponsor Per Race",20,0,260,62,18,White,TextAnchor.MiddleLeft,true);
        ChildText(r1,512,62,"+$"+career.sponsorIncome().ToString("0.0")+"M",280,0,212,62,19,F1Teal,TextAnchor.MiddleRight,true);

        var r2=Block(screen,48,534,512,62,F1CardSub);SkinRound(r2.GetComponent<Image>());r2.GetComponent<Image>().raycastTarget=false;
        ChildText(r2,512,62,"Last Race Income",20,0,260,62,18,F1Sub,TextAnchor.MiddleLeft,false);
        ChildText(r2,512,62,"+$"+career.lastIncome.ToString("0.0")+"M",280,0,212,62,19,White,TextAnchor.MiddleRight,true);

        var r3=Block(screen,48,610,512,62,F1CardSub);SkinRound(r3.GetComponent<Image>());r3.GetComponent<Image>().raycastTarget=false;
        ChildText(r3,512,62,"Cost Cap Spent",20,0,260,62,18,F1Sub,TextAnchor.MiddleLeft,false);
        ChildText(r3,512,62,"$"+career.spent.ToString("0.0")+"M",280,0,212,62,19,F1Magenta,TextAnchor.MiddleRight,true);

        // Middle MONTHLY BALANCE Donut Card (Exact Batch 4 image_3!)
        F1DarkCard(606,156,464,580,false,F1CardDark);
        F1DonutWidget(screen,636,184,116,F1Teal,"↺",White,28);
        HqText(screen,"MONTHLY BALANCE",774,196,274,24,18,F1Sub);
        HqText(screen,"+$"+career.sponsorIncome().ToString("0.0")+"M",774,224,274,40,28,White,TextAnchor.MiddleLeft,true);
        HqLine(636,326,404,1,F1Divider);
        HqText(screen,"↑  INCOMING",636,342,200,30,18,F1Teal,TextAnchor.MiddleLeft,true);
        HqText(screen,"+$"+(career.sponsorIncome()+career.lastIncome).ToString("0.0")+"M",830,342,210,30,19,F1Teal,TextAnchor.MiddleRight,true);
        HqText(screen,"Sponsor Payments",636,386,220,28,18,F1Sub);HqText(screen,"$"+career.sponsorIncome().ToString("0.0")+"M",850,386,190,28,18,F1Teal,TextAnchor.MiddleRight,true);
        HqText(screen,"Prize Money",636,422,220,28,18,F1Sub);HqText(screen,"$"+career.lastIncome.ToString("0.0")+"M",850,422,190,28,18,White,TextAnchor.MiddleRight,true);

        HqLine(636,472,404,1,F1Divider);
        HqText(screen,"↓  OUTGOING",636,488,200,30,18,F1Magenta,TextAnchor.MiddleLeft,true);
        HqText(screen,"-$"+career.spent.ToString("0.0")+"M",830,488,210,30,19,F1Magenta,TextAnchor.MiddleRight,true);
        HqText(screen,"Car Development & HQ",636,532,240,28,18,F1Sub);HqText(screen,"$"+career.spent.ToString("0.0")+"M",850,532,190,28,18,F1Magenta,TextAnchor.MiddleRight,true);

        // Right COST CAP REMAINING + SPONSOR PLAN Card (Exact Batch 4 image_3!)
        double capLeft=Math.Max(0,95.0-career.spent);
        int capPct=Mathf.RoundToInt((float)(capLeft/95.0*100.0));
        F1DarkCard(1176,436,400,224,false,F1CardDark);
        HqText(screen,"COST CAP REMAINING",1200,468,352,24,18,F1Sub,TextAnchor.MiddleCenter,true);
        HqText(screen,"$"+capLeft.ToString("0.0")+"M",1200,498,352,44,32,White,TextAnchor.MiddleCenter,true);
        HqText(screen,"("+capPct+"%)",1200,546,352,26,17,F1Teal,TextAnchor.MiddleCenter,true);
        HqBar(1214,592,324,8,capPct/100f,White);

        HqButton("SPONSOR NEGOTIATION  ›",1176,680,400,62,()=>{hqFinanceTab=2;RenderHqFinance();},true,true,17);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  10. // STANDINGS (Constructors & Drivers)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderHqStandings(){
        OpenHqShell("STANDINGS","STANDINGS",false);
        F1SubTabBar(new[]{"CONSTRUCTORS","DRIVERS"},standingsConstructors?1:0,24,92,idx=>{standingsConstructors=idx==1;RenderHqStandings();});

        F1DarkCard(24,152,1552,658,false,F1CardDark);
        if(!standingsConstructors){
            var order=Enumerable.Range(0,roster.teamCount()).OrderByDescending(i=>career.constructorPoints(i)).ToArray();
            for(int i=0;i<order.Length;i++){
                int tid=order[i];var t=roster.sourceTeam(tid);bool mine=tid==team;
                float ry=170+i*52f;
                var row=Block(screen,44,ry,1512,44,mine?F1ActiveWhite:F1CardRow);SkinRound(row.GetComponent<Image>());row.GetComponent<Image>().raycastTarget=false;
                ChildText(row.transform,1512,44,(i+1).ToString("00"),16,0,54,44,18,mine?F1ActiveInk:F1Sub,TextAnchor.MiddleCenter,true);
                ChildBox(row.transform,1512,44,78,8,6,28,TeamTint(t.color),false,false);
                ChildText(row.transform,1512,44,t.name.ToUpperInvariant(),98,0,460,44,19,mine?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
                ChildText(row.transform,1512,44,t.drivers[0].name+"  /  "+t.drivers[1].name,580,0,580,44,18,mine?new Color(.24f,.28f,.36f,1f):F1Sub,TextAnchor.MiddleLeft,false);
                ChildText(row.transform,1512,44,career.constructorPoints(tid)+" PTS",1320,0,170,44,20,mine?F1ActiveInk:F1Teal,TextAnchor.MiddleRight,true);
            }
        }else{
            var order=Enumerable.Range(0,roster.carCount()).OrderByDescending(i=>career.driverPoints[i]).ToArray();
            for(int i=0;i<order.Length;i++){
                int slot=order[i];int tid=slot/2;bool mine=tid==team;
                var d=roster.slotDriver(slot);var t=roster.slotTeam(tid);
                float x=44+(i/12)*768f,ry=170+(i%12)*52f;
                var row=Block(screen,x,ry,744,44,mine?F1ActiveWhite:F1CardRow);SkinRound(row.GetComponent<Image>());row.GetComponent<Image>().raycastTarget=false;
                ChildText(row.transform,744,44,(i+1).ToString("00"),12,0,44,44,17,mine?F1ActiveInk:F1Sub,TextAnchor.MiddleCenter,true);
                ChildBox(row.transform,744,44,62,8,5,28,TeamTint(t.color),false,false);
                ChildText(row.transform,744,44,d.name,80,0,320,44,17,mine?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
                ChildText(row.transform,744,44,t.code,410,0,120,44,18,mine?new Color(.24f,.28f,.36f,1f):F1Sub,TextAnchor.MiddleCenter,true);
                ChildText(row.transform,744,44,career.driverPoints[slot]+" PTS",570,0,156,44,18,mine?F1ActiveInk:F1Teal,TextAnchor.MiddleRight,true);
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  11. // RACE TARGETS (Exact Batch 4 image_4.png — Pre-Weekend Target Selector!)
    // ════════════════════════════════════════════════════════════════════════════════
    void RenderHqRaceTargets(){
        var ev=calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)];
        OpenHqShell("HOME","RACE TARGETS",false,HQ,"Start Weekend",ev.country+" Grand Prix · FP1",()=>Prepare(true),true);
        var selected=roster.sourceTeam(team);
        var teamCol=TeamTint(selected.color);

        HqText(screen,"Choose race targets for your drivers to earn sponsor bonuses.",28,96,760,30,17,new Color(.24f,.28f,.36f,1f));

        // Car 1 Banner
        F1DarkCard(28,144,580,96,false,F1CardDark);
        HqIcon(screen,"helmet",48,160,64,64,teamCol);
        HqText(screen,"CAR 1 & CAR 2",130,158,340,28,19,White,TextAnchor.MiddleLeft,true);
        HqLine(130,192,4,22,teamCol);
        HqText(screen,selected.drivers[0].name.ToUpperInvariant()+"  /  "+selected.drivers[1].name.ToUpperInvariant(),144,190,444,28,18,F1Teal,TextAnchor.MiddleLeft,true);

        string[] tPos={"6TH or Higher","10TH or Higher","15TH or Higher"};
        string[] tRew={"$1,250,000","$750,000","$450,000"};
        string[] tRisk={"High Risk — Ambitious bonus target","Moderate Risk — Balanced objective","Low Risk — Safe sponsor guarantee"};
        Color[] tCol={F1Magenta,F1Amber,F1Teal};
        for(int i=0;i<3;i++){
            int idx=i;bool act=hqTargetIdx==i;float ty=264+i*104f;
            F1DarkCard(28,ty,580,88,act,act?F1CardHi:F1CardDark,()=>{hqTargetIdx=idx;RenderHqRaceTargets();});
            HqText(screen,tPos[i],56,ty+18,280,52,26,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"Reward",360,ty+16,180,22,16,F1Sub,TextAnchor.MiddleRight,false);
            HqText(screen,tRew[i],360,ty+38,180,34,22,tCol[i],TextAnchor.MiddleRight,true);
        }
        HqText(screen,tRisk[hqTargetIdx],28,596,580,34,18,F1LightInk,TextAnchor.MiddleLeft,true);

        // Right Circuit & Performance Preview Card (Exact Batch 4 image_4!)
        F1DarkCard(1040,124,536,336,false,F1CardDark);
        var cirRt=Rect(screen,"TargetCircuit",1220,144,176,84);
        var cg=cirRt.gameObject.AddComponent<TitleCircuitGraphic>();cg.color=White;cg.raycastTarget=false;
        cg.Bind(Load<VenueData>("Tracks/"+ev.key).path);
        HqText(screen,ev.country,1060,234,496,38,28,White,TextAnchor.MiddleCenter,true);
        HqText(screen,"ROUND "+(career.round+1)+"  ·  "+RoundDateString(career.round).ToUpperInvariant(),1060,276,496,26,17,F1Teal,TextAnchor.MiddleCenter,true);
        HqLine(1066,316,484,1,F1Divider);
        HqText(screen,"CAR PERFORMANCE · RANK ON GRID",1066,332,484,26,18,F1Sub,TextAnchor.MiddleLeft,true);
        int carRank=Mathf.Clamp(career.constructorRank(team)*2-1,1,24);
        HqText(screen,Ordinal(carRank),1066,368,200,52,38,carRank<=8?F1Teal:F1Amber,TextAnchor.MiddleLeft,true);

        F1DarkCard(1040,484,536,164,false,F1CardDark);
        int avgMor=(career.morale[0]+career.morale[1])/2;
        HqText(screen,"OVERALL MENTALITY",1066,506,480,26,18,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,MoraleLabel(avgMor)+" ("+avgMor+"%)",1066,540,480,42,26,MoraleColor(avgMor),TextAnchor.MiddleLeft,true);
    }
}
}
