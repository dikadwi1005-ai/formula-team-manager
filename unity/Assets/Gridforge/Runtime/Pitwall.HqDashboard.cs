using System;
using System.Linq;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    // Authentic F1 Manager 24 carbon-navy palette + Official F1 Red + Telemetry Teal
    static readonly Color F1Bg=new Color(.043f,.059f,.090f,1f);
    static readonly Color F1TopBar=new Color(.063f,.082f,.129f,.98f);
    static readonly Color F1Rail=new Color(.051f,.067f,.104f,.98f);
    static readonly Color F1Card=new Color(.078f,.102f,.155f,.96f);
    static readonly Color F1CardSub=new Color(.058f,.076f,.118f,.98f);
    static readonly Color F1CardHi=new Color(.115f,.149f,.224f,.98f);
    static readonly Color F1Border=new Color(.22f,.28f,.39f,.64f);
    static readonly Color F1Divider=new Color(.25f,.31f,.42f,.42f);
    static readonly Color F1Red=new Color(.882f,.024f,.000f,1f);
    static readonly Color F1Teal=new Color(.078f,.898f,.745f,1f);
    static readonly Color F1Green=new Color(.17f,.84f,.51f,1f);
    static readonly Color F1Amber=new Color(.98f,.73f,.18f,1f);
    static readonly Color F1Sub=new Color(.63f,.70f,.81f,1f);
    bool standingsConstructors;

    Text HqText(Transform parent,string value,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool bold=false,bool italic=false){
        var t=Label(parent,value,x,y,w,h,size,color,align);
        if(italic&&!timingItalic)timingItalic=Resources.Load<Font>("Gridforge/Barlow-BoldItalic");
        if(italic&&timingItalic)t.font=timingItalic;
        else if(bold&&menuBold)t.font=menuBold;
        else if(menuFont)t.font=menuFont;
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
        var bg=Block(screen,x,y,w,h,F1Card);Skin(bg.GetComponent<Image>());bg.GetComponent<Image>().raycastTarget=false;
        if(!string.IsNullOrEmpty(header)){
            var hdr=Block(screen,x+2,y+2,w-4,42,F1TopBar);hdr.GetComponent<Image>().sprite=null;hdr.GetComponent<Image>().raycastTarget=false;
            HqLine(x+2,y+1,w-4,3,accent??F1Teal);
            HqLine(x+2,y+44,w-4,1,F1Divider);
            HqText(screen,header,x+18,y+3,w-210,41,19,White,TextAnchor.MiddleLeft,true,true);
            if(!string.IsNullOrEmpty(rightTag))HqText(screen,rightTag,x+w-204,y+3,188,41,15,accent??F1Sub,TextAnchor.MiddleRight,true,false);
        }
    }
    Button HqButton(string label,float x,float y,float w,float h,Action action,bool primary=false,bool enabled=true,int fontSize=20,string icon=null){
        var bgCol=primary?F1Red:F1CardHi;
        if(!enabled)bgCol=new Color(.09f,.11f,.16f,.82f);
        var rt=Block(screen,x,y,w,h,bgCol);
        var im=rt.GetComponent<Image>();
        SkinChamfer(im);
        var btn=rt.gameObject.AddComponent<Button>();
        btn.targetGraphic=im;
        btn.interactable=enabled;
        var colors=btn.colors;
        colors.highlightedColor=primary?new Color(1.12f,.24f,.18f,1f):new Color(1.22f,1.26f,1.35f,1f);
        colors.pressedColor=primary?new Color(.72f,.03f,.00f,1f):new Color(.74f,.78f,.86f,1f);
        colors.disabledColor=new Color(.55f,.58f,.64f,.65f);
        btn.colors=colors;
        if(!string.IsNullOrEmpty(icon)){
            HqIcon(screen,icon,x+w-38,y+(h-22f)*.5f,22,22,enabled?White:F1Sub);
            HqText(rt,label,66,0,W-240,H,fontSize,enabled?White:F1Sub,TextAnchor.MiddleLeft,true,primary);
        }else{
            HqText(rt,label,24,0,W-48,H,fontSize,enabled?White:F1Sub,TextAnchor.MiddleCenter,true,primary);
        }
        btn.onClick.AddListener(()=>action());
        return btn;
    }
    void HqSegments(float x,float y,float w,float h,int filled,int total,Color color){
        float gap=6f,segW=(w-gap*(total-1))/Mathf.Max(1,total);
        for(int i=0;i<total;i++){
            HqLine(x+i*(segW+gap),y,segW,h,i<filled?color:new Color(.15f,.19f,.28f,1f));
        }
    }
    void HqBar(float x,float y,float w,float h,float frac,Color fill){
        HqLine(x,y,w,h,new Color(.13f,.17f,.26f,1f));
        float fw=Mathf.Clamp01(frac)*w;
        if(fw>1f)HqLine(x,y,fw,h,fill);
    }
    static string MoraleLabel(int morale)=>morale>=82?"ENTHUSIASTIC":morale>=68?"POSITIVE":morale>=52?"NEUTRAL":"LOW";
    static Color MoraleColor(int morale)=>morale>=82?F1Teal:morale>=68?F1Green:morale>=52?F1Amber:F1Red;

    void OpenHqShell(string activeTab,string pageTitle){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        if(!timingItalic)timingItalic=Resources.Load<Font>("Gridforge/Barlow-BoldItalic");
        screen=Rect(safe,"HQ_"+activeTab,0,0,W,H);
        HqLine(0,0,W,H,F1Bg);
        ThemedBackdrop();

        var selected=roster.sourceTeam(team);
        var teamColor=TeamTint(selected.color);
        var ev=calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)];

        // Subtle F1M24 top-left team ambient glow stripe
        HqLine(0,0,W,76,F1TopBar);
        HqLine(0,76,W,2,F1Border);
        HqLine(0,0,8,76,teamColor);
        HqLine(8,0,360,3,teamColor);

        // Team crest + name + championship badge
        HqLine(18,12,56,52,new Color(teamColor.r*.28f,teamColor.g*.28f,teamColor.b*.28f,.96f));
        HqLine(18,12,56,4,teamColor);
        HqText(screen,selected.code,18,14,56,48,18,White,TextAnchor.MiddleCenter,true,true);
        HqText(screen,selected.name.ToUpperInvariant(),84,8,292,34,23,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"P"+career.constructorRank(team)+"  ·  "+career.constructorPoints(team)+" PTS  ·  "+pageTitle,84,42,300,26,15,F1Sub,TextAnchor.MiddleLeft,true);

        // Balance KPI
        HqLine(390,14,1,48,F1Divider);
        HqText(screen,"BALANCE",404,8,150,22,13,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,"$"+career.balance.ToString("0.0")+"M",404,29,164,38,27,F1Teal,TextAnchor.MiddleLeft,true,true);

        // Cost Cap KPI + live progress bar
        HqLine(572,14,1,48,F1Divider);
        HqText(screen,"COST CAP",586,8,194,20,13,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,"$"+career.spent.ToString("0.0")+"M / 95M",586,27,194,28,19,career.spent>80?F1Amber:White,TextAnchor.MiddleLeft,true,true);
        HqBar(586,58,184,6,(float)(career.spent/95.0),career.spent>80?F1Amber:F1Green);

        // Mentality / Board KPI (authentic F1 Manager 24 header indicator)
        int avgMorale=(career.morale[0]+career.morale[1])/2;
        HqLine(790,14,1,48,F1Divider);
        HqText(screen,"MENTALITY",804,8,176,20,13,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,MoraleLabel(avgMorale)+" "+avgMorale+"%",804,29,182,34,17,MoraleColor(avgMorale),TextAnchor.MiddleLeft,true,true);

        // Next GP KPI
        HqLine(994,14,1,48,F1Divider);
        HqText(screen,"R"+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+"/"+calendar.venues.Length+"  ·  "+career.year,1008,8,196,20,13,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,ev.country.ToUpperInvariant()+" GP",1008,29,198,36,22,White,TextAnchor.MiddleLeft,true,true);

        // F1M24 signature Red CONTINUE button (top-right)
        string ctaLabel=career.seasonComplete()?"NEXT SEASON":"CONTINUE";
        HqButton(ctaLabel,1214,10,236,56,()=>{
            if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}
            venue=career.round;Prepare(true);
        },true,true,21,"play");

        // Manager Profile icon button (top-right)
        var profBg=Block(screen,1460,10,56,56,F1CardHi);SkinChamfer(profBg.GetComponent<Image>());
        var profBtn=profBg.gameObject.AddComponent<Button>();profBtn.targetGraphic=profBg.GetComponent<Image>();
        profBtn.onClick.AddListener(()=>{profileReturn=HQ;OpenProfile();});
        HqIcon(screen,"user",1474,24,28,28,TeamTint(ManagerHelmetHex()));

        // Settings gear icon button (far top-right)
        var gearBg=Block(screen,1526,10,56,56,F1CardHi);SkinChamfer(gearBg.GetComponent<Image>());
        var gearBtn=gearBg.gameObject.AddComponent<Button>();gearBtn.targetGraphic=gearBg.GetComponent<Image>();
        gearBtn.onClick.AddListener(()=>{settingsReturn=HQ;Settings();});
        HqIcon(screen,"gear",1540,24,28,28,White);

        // ── LEFT NAVIGATION SIDEBAR (1:1 F1M24 9-Tab Rail) ──
        HqLine(0,78,236,H-78,F1Rail);
        HqLine(236,78,1,H-78,F1Border);

        string[] navIds={"HOME","INBOX","CARS","DRIVERS","STAFF","FINANCE","CALENDAR","STANDINGS","ONLINE"};
        string[] navLabels={"HOME","INBOX","CARS","DRIVERS","FACILITIES","FINANCES","CALENDAR","STANDINGS","ONLINE"};
        string[] navIcons={"home","mail","wrench","people","gear","chart","calendar","trophy","flag"};
        Action[] navActions={HQ,RenderHqInbox,Development,RenderHqDrivers,Personnel,Finance,RenderHqCalendar,Standings,()=>{onlineReturn=HQ;OpenOnlineLeague();}};

        for(int i=0;i<navIds.Length;i++){
            int idx=i;bool active=navIds[i]==activeTab;float ny=86+i*56;
            var row=Block(screen,4,ny,228,50,active?F1CardHi:new Color(0,0,0,0));
            if(active){
                SkinChamfer(row.GetComponent<Image>());
                HqLine(0,ny,6,50,F1Red);
            }
            var btn=row.gameObject.AddComponent<Button>();btn.targetGraphic=row.GetComponent<Image>();
            var cols=btn.colors;cols.highlightedColor=F1CardHi;cols.pressedColor=F1Card;btn.colors=cols;
            Color iconCol=active?F1Teal:navIds[i]=="ONLINE"?F1Teal:F1Sub;
            HqIcon(screen,navIcons[i],18,ny+13,24,24,iconCol);
            HqText(screen,navLabels[i],54,ny,168,50,18,active?White:navIds[i]=="ONLINE"?F1Teal:F1Sub,TextAnchor.MiddleLeft,true,active);
            if(navIds[i]=="CARS"&&career.job!=-1)HqLine(212,ny+20,10,10,F1Amber);
            if(navIds[i]=="INBOX")HqLine(212,ny+20,10,10,F1Teal);
            btn.onClick.AddListener(()=>navActions[idx]());
        }

        // Bottom Sidebar utilities
        HqLine(14,610,208,1,F1Divider);
        HqButton("QUICK RACE",14,624,208,52,Venues,false,true,17,"flag");
        HqButton("PROFILE",14,686,208,52,()=>{profileReturn=HQ;OpenProfile();},false,true,17,"user");
        HqButton("SWITCH TEAM",14,748,208,52,Teams,false,true,17,"career");
        HqButton("MAIN MENU",14,810,208,52,MainMenu,false,true,17,"arrow");
        HqText(screen,"v"+Application.version+"  ·  PITWALL 26",14,866,208,24,13,F1Sub,TextAnchor.MiddleCenter,true);
    }

    // ────────────────────────────── 1B. DEDICATED F1M24 INBOX SCREEN ──────────────────────────────
    void RenderHqInbox(){
        OpenHqShell("INBOX","INBOX");
        var selected=roster.sourceTeam(team);
        var teamColor=TeamTint(selected.color);
        var ev=calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)];
        HqCard(254,92,1328,792,"TEAM INBOX  ·  HEADQUARTERS COMMUNICATIONS",teamColor,"ROUND "+(career.round+1)+" / "+calendar.venues.Length);

        string[] senders={"RACE ENGINEERING","HEAD OF AERODYNAMICS","COMMERCIAL & BOARD","SPORTING DIRECTOR"};
        string[] subjects={
            "PRE-RACE BRIEFING — "+ev.country.ToUpperInvariant()+" GRAND PRIX",
            career.job!=-1?"PART PRODUCTION UPDATE: "+Career.PARTS[career.job].ToUpperInvariant():"DESIGN CENTRE SLOT AVAILABLE",
            "FINANCIAL REPORT & COST CAP STATUS",
            "DRIVER MENTALITY & SEASON TARGETS"
        };
        string[] bodies={
            (string.IsNullOrWhiteSpace(career.news)?"Both cars have cleared scrutineering and are ready for FP1.":career.news)+"\nCircuit: "+ev.name+" ("+(ev.length/1000f).ToString("0.000")+" km · "+ev.laps+" laps). Optimize tyre wear and ERS deployment during practice.",
            career.job!=-1?"Manufacturing of "+Career.PARTS[career.job]+" Spec "+(career.parts[career.job]+1)+" is on schedule for Round "+(career.due+1)+". Design Centre Level "+career.facilities[0]+"/5 is operating at full capacity.":"The Design Centre currently has an open project slot. Visit CARS to commission a Front Wing, Rear Wing, Floor, or Cooling upgrade within the $95M Cost Cap.",
            "Available Balance: $"+career.balance.ToString("0.0")+"M | Cost Cap Spent: $"+career.spent.ToString("0.0")+"M / $95.0M ($"+Math.Max(0,95.0-career.spent).ToString("0.0")+"M remaining).\nTitle Sponsor: "+Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)]+" (+$"+career.sponsorIncome()+".0M per race). Last race revenue: +$"+career.lastIncome.ToString("0.0")+"M.",
            selected.drivers[0].name+" ("+MoraleLabel(career.morale[0])+" "+career.morale[0]+"%) & "+selected.drivers[1].name+" ("+MoraleLabel(career.morale[1])+" "+career.morale[1]+"%). Current Constructors standing: P"+career.constructorRank(team)+" ("+career.constructorPoints(team)+" PTS)."
        };
        Color[] accents={F1Teal,career.job!=-1?F1Amber:F1Green,F1Red,teamColor};
        Action[] actions={HQ,Development,Finance,RenderHqDrivers};
        string[] ctaLbl={"RACE WEEKEND ›","OPEN CARS ›","OPEN FINANCES ›","OPEN DRIVERS ›"};

        for(int i=0;i<4;i++){
            int idx=i;float ry=154+i*178;
            HqLine(276,ry,1284,162,F1CardSub);HqLine(276,ry,7,162,accents[i]);
            HqText(screen,"●  "+senders[i],298,ry+12,420,24,14,accents[i],TextAnchor.MiddleLeft,true);
            HqText(screen,subjects[i],298,ry+38,940,34,22,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,bodies[i],298,ry+76,940,76,17,F1Sub,TextAnchor.UpperLeft,false);
            HqButton(ctaLbl[i],1268,ry+52,272,56,()=>actions[idx](),i==0,true,16);
        }
    }

    // ────────────────────────────── 1. HOME DASHBOARD (1:1 F1M24 Overview Bento) ──────────────────────────────
    void RenderHqHome(){
        settingsReturn=HQ;venueReturn=HQ;creatorReturn=Teams;
        OpenHqShell("HOME","HOME");
        var selected=roster.sourceTeam(team);
        var teamColor=TeamTint(selected.color);
        var ev=calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)];

        // TOP-LEFT HERO: NEXT RACE WEEKEND (x=254..1074, y=92..476)
        HqCard(254,92,820,384,"NEXT RACE WEEKEND",F1Red,"ROUND "+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+" / "+calendar.venues.Length);

        // Circuit graphic frame with dark telemetry backing
        HqLine(272,150,242,190,F1CardSub);
        HqLine(272,150,242,3,teamColor);
        var mapRect=Rect(screen,"HQ circuit map",288,164,210,158);
        var map=mapRect.gameObject.AddComponent<TitleCircuitGraphic>();map.color=F1Teal;map.raycastTarget=false;
        var venueData=Load<VenueData>("Tracks/"+ev.key);map.Bind(venueData.path);

        // Event typography + Board Target strip
        HqText(screen,ev.country.ToUpperInvariant()+" GRAND PRIX",530,148,528,28,18,F1Red,TextAnchor.MiddleLeft,true,true);
        HqText(screen,ev.name.ToUpperInvariant(),530,176,528,62,32,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,(ev.length/1000f).ToString("0.000")+" KM   ·   "+ev.laps+" LAPS   ·   24-CAR GRID",530,238,528,28,18,F1Sub,TextAnchor.MiddleLeft,true);

        // Session schedule pills (FP1 -> FP2 -> FP3 -> QUALI -> RACE)
        string[] sessions={"FP1","FP2","FP3","QUALI","RACE"};
        for(int s=0;s<sessions.Length;s++){
            float sx=530+s*105;
            HqLine(sx,274,98,34,s==4?new Color(F1Red.r*.34f,F1Red.g*.34f,F1Red.b*.34f,.94f):F1CardSub);
            HqLine(sx,274,98,3,s==4?F1Red:F1Border);
            HqText(screen,sessions[s],sx,274,98,34,15,s==4?White:F1Sub,TextAnchor.MiddleCenter,true,s==4);
        }

        // Board Objective strip
        int curRank=career.constructorRank(team);
        string objText=curRank<=3?"BOARD TARGET: PODIUM FINISH & CONSTRUCTORS TITLE FIGHT":curRank<=6?"BOARD TARGET: DOUBLE POINTS FINISH (TOP 10)":"BOARD TARGET: BEAT DIRECT RIVALS & SCORE POINTS";
        HqLine(530,316,524,26,F1CardSub);HqLine(530,316,4,26,F1Teal);
        HqText(screen,objText,542,316,506,26,14,F1Teal,TextAnchor.MiddleLeft,true);

        // Season progress bar
        float seasonPct=(float)career.round/Mathf.Max(1,calendar.venues.Length);
        HqText(screen,"CHAMPIONSHIP PROGRESS ("+career.round+"/"+calendar.venues.Length+" COMPLETED)",272,352,460,22,14,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,Mathf.RoundToInt(seasonPct*100)+"%",962,352,92,22,15,F1Teal,TextAnchor.MiddleRight,true,true);
        HqBar(272,378,782,9,seasonPct,F1Teal);

        if(CheckpointFile.Exists(team)){
            HqButton("RESUME WEEKEND",272,398,384,62,ResumeCheckpoint,true,true,20,"play");
            HqButton("START FRESH",672,398,382,62,()=>{if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}venue=career.round;Prepare(true);},false,true,19);
        }else{
            HqButton(career.seasonComplete()?"START NEXT SEASON":"GO TO RACE WEEKEND",272,398,500,62,()=>{if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}venue=career.round;Prepare(true);},true,true,20,"play");
            HqButton("CALENDAR",786,398,268,62,RenderHqCalendar,false,true,19,"calendar");
        }

        // TOP-RIGHT: TEAM INBOX (1:1 F1M24 3-item inbox feed) (x=1090..1582, y=92..476)
        HqCard(1090,92,492,384,"INBOX  ·  TEAM BRIEFINGS",teamColor,"3 MESSAGES");

        // Message 1: Race Engineering
        HqLine(1106,150,460,96,F1CardSub);HqLine(1106,150,5,96,F1Teal);
        HqText(screen,"●  RACE ENGINEERING",1120,156,310,22,14,F1Teal,TextAnchor.MiddleLeft,true);
        HqText(screen,"R"+(career.round+1),1482,156,74,22,14,F1Sub,TextAnchor.MiddleRight,true);
        HqText(screen,string.IsNullOrWhiteSpace(career.news)?"Cars prepared for opening scrutineering.":career.news,1120,180,434,62,17,White,TextAnchor.UpperLeft,false);

        // Message 2: Aero / R&D
        HqLine(1106,256,460,96,F1CardSub);HqLine(1106,256,5,96,career.job!=-1?F1Amber:F1Green);
        HqText(screen,career.job!=-1?"●  HEAD OF AERODYNAMICS":"●  DESIGN OFFICE READY",1120,262,330,22,14,career.job!=-1?F1Amber:F1Green,TextAnchor.MiddleLeft,true);
        HqText(screen,career.job!=-1?"IN PROD":"OPEN",1474,262,82,22,13,career.job!=-1?F1Amber:F1Green,TextAnchor.MiddleRight,true);
        string rdMsg=career.job!=-1
            ?(Career.PARTS[career.job].ToUpperInvariant()+" Spec "+(career.parts[career.job]+1)+" in production — arrives Round "+(career.due+1)+".")
            :("Design slot is free. Upgrade Aero/Chassis in CARS (Cost Cap left: $"+Math.Max(0,95.0-career.spent).ToString("0.0")+"M).");
        HqText(screen,rdMsg,1120,286,434,62,17,White,TextAnchor.UpperLeft,false);

        // Message 3: Commercial / Status
        HqLine(1106,362,460,98,F1CardSub);HqLine(1106,362,5,98,F1Red);
        HqText(screen,"●  COMMERCIAL & BOARD",1120,368,330,22,14,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"+$"+career.sponsorIncome()+"M/R",1468,368,88,22,14,F1Teal,TextAnchor.MiddleRight,true);
        string commMsg=!string.IsNullOrEmpty(status)
            ?status
            :("Partner: "+Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)]+". Last race income: +$"+career.lastIncome.ToString("0.0")+"M.");
        HqText(screen,commMsg,1120,392,434,62,17,White,TextAnchor.UpperLeft,false);

        // BOTTOM-LEFT: DRIVERS & MENTALITY (x=254..910, y=492..884)
        HqCard(254,492,656,392,"DRIVERS & MENTALITY",teamColor,"2026 LINEUP");
        var dOrder=career.driverOrder();
        for(int d=0;d<2;d++){
            int srcSlot=team*2+d;var drv=selected.drivers[d];
            int rank=Array.IndexOf(dOrder,srcSlot)+1;
            int pts=srcSlot<career.driverPoints.Length?career.driverPoints[srcSlot]:0;
            int morale=career.morale[d];
            float dy=550+d*164;
            var dBox=Block(screen,272,dy,620,152,F1CardSub);
            var dBtn=dBox.gameObject.AddComponent<Button>();dBtn.targetGraphic=dBox.GetComponent<Image>();
            var dCols=dBtn.colors;dCols.highlightedColor=F1CardHi;dCols.pressedColor=F1Card;dBtn.colors=dCols;
            dBtn.onClick.AddListener(RenderHqDrivers);
            HqLine(272,dy,6,152,teamColor);
            HqText(screen,"#"+drv.number,290,dy+8,104,58,42,teamColor,TextAnchor.MiddleLeft,true,true);
            HqText(screen,drv.name.ToUpperInvariant(),400,dy+10,330,36,24,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"CAR "+(d+1)+"  ·  COACHING LVL "+career.training[d]+"/5",400,dy+46,330,24,15,F1Sub,TextAnchor.MiddleLeft,true);
            HqLine(748,dy+10,126,58,F1Card);
            HqText(screen,"P"+(rank>0?rank.ToString():"-"),748,dy+10,126,32,24,White,TextAnchor.MiddleCenter,true,true);
            HqText(screen,pts+" PTS",748,dy+40,126,24,15,F1Teal,TextAnchor.MiddleCenter,true);
            HqLine(290,dy+80,584,1,F1Divider);
            HqText(screen,"MENTALITY: "+MoraleLabel(morale)+" ("+morale+"%)",290,dy+90,370,24,15,MoraleColor(morale),TextAnchor.MiddleLeft,true);
            HqText(screen,"SETUP +"+Mathf.RoundToInt(career.setupGain(d)*100f)+"%",680,dy+90,194,24,15,F1Green,TextAnchor.MiddleRight,true);
            HqBar(290,dy+122,584,12,morale/100f,MoraleColor(morale));
        }

        // BOTTOM-RIGHT: CAR PERFORMANCE & STANDINGS (x=926..1582, y=492..884)
        HqCard(926,492,656,392,"CAR SPEC & CONSTRUCTORS",F1Teal,"PACE +"+(career.paceGain()*100f).ToString("0.00")+"%");
        for(int i=0;i<Career.PARTS.Length;i++){
            float py=552+i*62;
            HqText(screen,Career.PARTS[i].ToUpperInvariant(),944,py,200,26,16,White,TextAnchor.MiddleLeft,true);
            HqText(screen,career.job==i?"UPGRADING":"SPEC "+career.parts[i]+"/5",1140,py,118,26,15,career.job==i?F1Amber:F1Teal,TextAnchor.MiddleRight,true);
            HqSegments(944,py+30,314,16,career.parts[i],5,career.job==i?F1Amber:teamColor);
        }
        HqLine(1272,552,1,246,F1Divider);
        var cOrder=career.constructorOrder();
        int rowsToShow=Mathf.Min(5,cOrder.Length);
        for(int i=0;i<rowsToShow;i++){
            int tid=cOrder[i];var t=roster.sourceTeam(tid);var tc=TeamTint(t.color);
            bool isMe=tid==team;float ry=552+i*50;
            HqLine(1288,ry,278,42,isMe?new Color(tc.r*.38f,tc.g*.38f,tc.b*.38f,.80f):F1CardSub);
            HqLine(1288,ry,6,42,tc);
            HqText(screen,(i+1).ToString(),1298,ry,30,42,19,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true,true);
            HqText(screen,t.code,1334,ry,108,42,19,White,TextAnchor.MiddleLeft,true,isMe);
            HqText(screen,career.constructorPoints(tid)+" PTS",1446,ry,108,42,18,isMe?F1Teal:White,TextAnchor.MiddleRight,true,true);
        }
        HqButton("CAR DEVELOPMENT",944,814,314,54,Development,false,true,18,"arrow");
        HqButton("FULL STANDINGS",1272,814,294,54,Standings,false,true,18,"arrow");
    }

    // ────────────────────────────── 2. CARS & DEVELOPMENT ──────────────────────────────
    void RenderHqDevelopment(){
        OpenHqShell("CARS","CAR DEV");
        var teamColor=TeamTint(roster.sourceTeam(team).color);
        string[] partImpacts={"+0.16% LOW-SPEED CORNERING","+0.15% HIGH-SPEED DOWNFORCE","+0.22% GROUND EFFECT PACE","+1.8°C THERMAL & TYRE COOLING"};
        for(int i=0;i<Career.PARTS.Length;i++){
            int k=i;float cx=254+(i%2)*672,cy=92+(i/2)*318;
            double cost=career.cost(i);bool inProgress=career.job==i;
            bool canAfford=career.balance>=cost&&career.spent+cost<=95&&career.parts[i]<5&&career.job==-1;
            HqCard(cx,cy,656,302,Career.PARTS[i].ToUpperInvariant(),inProgress?F1Amber:teamColor,inProgress?"DUE R"+(career.due+1):"SPEC "+career.parts[i]+"/5");
            HqText(screen,"CURRENT SPEC",cx+24,cy+56,260,22,15,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"LEVEL "+career.parts[i],cx+24,cy+80,280,50,40,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"UPGRADE COST",cx+366,cy+56,266,22,15,F1Sub,TextAnchor.MiddleRight,true);
            HqText(screen,"$"+cost.ToString("0.0")+"M",cx+366,cy+80,266,50,36,canAfford?F1Teal:F1Amber,TextAnchor.MiddleRight,true,true);
            HqText(screen,partImpacts[i],cx+24,cy+136,608,24,15,F1Teal,TextAnchor.MiddleLeft,true);
            HqSegments(cx+24,cy+168,608,20,career.parts[i],5,inProgress?F1Amber:teamColor);
            string devBtn=career.parts[i]>=5?"MAX SPECIFICATION":inProgress?"IN PRODUCTION · DUE R"+(career.due+1):career.job!=-1?"DESIGN SLOT BUSY":canAfford?"COMMISSION DESIGN ($"+cost.ToString("0.0")+"M)":"INSUFFICIENT FUNDS / CAP";
            HqButton(devBtn,cx+24,cy+216,608,64,()=>{if(career.design(k))Save();Development();},canAfford,canAfford,19,canAfford?"play":null);
        }
        HqCard(254,732,1328,152,"DESIGN OFFICE TELEMETRY",F1Teal,"TOTAL CAR PACE +"+(career.paceGain()*100f).ToString("0.00")+"%");
        HqText(screen,career.news,278,788,1280,42,21,White,TextAnchor.MiddleLeft,false);
        HqText(screen,"Design Centre Level "+career.facilities[0]+"/5 controls production lead time. Upgrade facilities in STAFF to ship parts faster.",278,834,1280,32,17,F1Sub,TextAnchor.MiddleLeft,false);
    }

    // ────────────────────────────── 3. DRIVERS & COACHING ──────────────────────────────
    void RenderHqDrivers(){
        OpenHqShell("DRIVERS","DRIVERS");
        var selected=roster.sourceTeam(team);
        var teamColor=TeamTint(selected.color);
        var order=career.driverOrder();
        for(int d=0;d<2;d++){
            int k=d,srcSlot=team*2+d;var drv=selected.drivers[d];
            int rank=Array.IndexOf(order,srcSlot)+1;
            int pts=srcSlot<career.driverPoints.Length?career.driverPoints[srcSlot]:0;
            int lastPos=srcSlot<career.lastFinish.Length?career.lastFinish[srcSlot]:0;
            int morale=career.morale[d];
            float cx=254+d*672;
            HqCard(cx,92,656,792,"CAR "+(d+1)+"  ·  "+drv.name.ToUpperInvariant(),teamColor,"#"+drv.number);

            HqLine(cx+24,152,608,130,F1CardSub);
            HqLine(cx+24,152,6,130,teamColor);
            HqText(screen,"#"+drv.number,cx+44,164,144,98,64,teamColor,TextAnchor.MiddleLeft,true,true);
            HqText(screen,drv.name.ToUpperInvariant(),cx+194,166,422,46,32,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,selected.name.ToUpperInvariant()+"  ·  "+selected.code,cx+194,216,422,30,18,F1Sub,TextAnchor.MiddleLeft,true);

            // Key stats row
            HqLine(cx+24,300,192,108,F1CardSub);HqLine(cx+24,300,192,3,F1Border);
            HqText(screen,"STANDING",cx+36,310,168,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"P"+(rank>0?rank.ToString():"-"),cx+36,338,168,54,38,White,TextAnchor.MiddleLeft,true,true);

            HqLine(cx+232,300,192,108,F1CardSub);HqLine(cx+232,300,192,3,F1Teal);
            HqText(screen,"POINTS",cx+244,310,168,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,pts.ToString(),cx+244,338,168,54,38,F1Teal,TextAnchor.MiddleLeft,true,true);

            HqLine(cx+440,300,192,108,F1CardSub);HqLine(cx+440,300,192,3,F1Border);
            HqText(screen,"LAST RACE",cx+452,310,168,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,lastPos>0?"P"+lastPos:"—",cx+452,338,168,54,38,White,TextAnchor.MiddleLeft,true,true);

            // Mentality / Morale
            HqText(screen,"DRIVER MENTALITY",cx+24,436,260,28,17,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,MoraleLabel(morale)+" ("+morale+"%)",cx+280,436,352,28,17,MoraleColor(morale),TextAnchor.MiddleRight,true,true);
            HqBar(cx+24,470,608,18,morale/100f,MoraleColor(morale));

            // Training level
            HqText(screen,"COACHING LEVEL",cx+24,518,280,28,17,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"LVL "+career.training[d]+" / 5",cx+320,518,312,28,17,F1Teal,TextAnchor.MiddleRight,true,true);
            HqSegments(cx+24,554,608,22,career.training[d],5,teamColor);

            // Setup Confidence bonus
            HqLine(cx+24,608,608,96,F1CardSub);HqLine(cx+24,608,5,96,F1Green);
            HqText(screen,"SETUP CONFIDENCE BONUS",cx+42,620,572,26,15,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"+"+Mathf.RoundToInt(career.setupGain(d)*100f)+"% WEEKEND FEEDBACK",cx+42,650,572,40,26,F1Green,TextAnchor.MiddleLeft,true,true);

            bool canCoach=career.training[d]<5&&career.balance>=1.5&&career.spent+1.5<=95;
            HqButton(career.training[d]>=5?"TRAINING MAXED":"COACH DRIVER ($1.5M · +8 MORALE)",cx+24,790,608,68,()=>{if(career.coach(k))Save();RenderHqDrivers();},canCoach,canCoach,19,canCoach?"play":null);
        }
    }

    // ────────────────────────────── 4. STAFF & FACILITIES ──────────────────────────────
    void RenderHqPersonnel(){
        OpenHqShell("STAFF","FACILITIES");
        var teamColor=TeamTint(roster.sourceTeam(team).color);
        for(int i=0;i<3;i++){
            int k=i;float cx=254+i*448;
            double cost=career.facilityCost(i);
            bool canAfford=career.balance>=cost&&career.spent+cost<=95&&career.facilities[i]<5;
            HqCard(cx,92,432,376,Career.FACILITIES[i].ToUpperInvariant(),teamColor,"LVL "+career.facilities[i]+"/5");
            HqText(screen,"LVL "+career.facilities[i],cx+22,156,190,52,38,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"$"+cost.ToString("0.0")+"M",cx+210,162,200,44,30,canAfford?F1Teal:F1Amber,TextAnchor.MiddleRight,true,true);
            HqSegments(cx+22,230,388,20,career.facilities[i],5,teamColor);
            string desc=i==0?"Reduces car part design lead time between championship rounds.":i==1?"Boosts driver setup confidence gain during FP1–FP3 practice.":"Improves pit stop execution speed & lowers pit crew errors.";
            HqText(screen,desc,cx+22,268,388,94,18,F1Sub,TextAnchor.UpperLeft,false);
            HqButton(career.facilities[i]>=5?"MAX LEVEL":canAfford?"UPGRADE FACILITY":"INSUFFICIENT FUNDS",cx+22,386,388,62,()=>{if(career.upgrade(k))Save();Personnel();},canAfford,canAfford,18);
        }
        double staffCost=2+career.staff*1.5;
        bool canHire=career.staff<5&&career.balance>=staffCost&&career.spent+staffCost<=95;
        HqCard(254,488,1328,396,"ENGINEERING DEPARTMENT",F1Red,"LVL "+career.staff+" / 5");
        HqText(screen,"ENGINEERING GROUP LEVEL "+career.staff,282,556,680,54,36,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"COST: $"+staffCost.ToString("0.0")+"M",984,562,572,44,28,canHire?F1Teal:F1Amber,TextAnchor.MiddleRight,true,true);
        HqSegments(282,632,1272,24,career.staff,5,F1Red);
        HqText(screen,"Expanding the engineering team directly boosts practice setup feedback and weekend execution across both cars.",282,680,1272,72,21,F1Sub,TextAnchor.UpperLeft,false);
        HqButton(career.staff>=5?"ENGINEERING MAXED":"EXPAND STAFF ($"+staffCost.ToString("0.0")+"M)",282,788,616,68,()=>{if(career.hire())Save();Personnel();},canHire,canHire,20,canHire?"play":null);
        HqButton("DRIVER COACHING",930,788,624,68,RenderHqDrivers,false,true,20,"arrow");
    }

    // ────────────────────────────── 5. FINANCES & COST CAP ──────────────────────────────
    void RenderHqFinance(){
        OpenHqShell("FINANCE","FINANCES");
        HqCard(254,92,432,186,"AVAILABLE BALANCE",F1Teal);
        HqText(screen,"$"+career.balance.ToString("0.0")+"M",278,152,384,66,46,F1Teal,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"LAST RACE: +$"+career.lastIncome.ToString("0.0")+"M",278,226,384,30,17,F1Sub,TextAnchor.MiddleLeft,true);

        HqCard(702,92,432,186,"SEASON COST CAP",career.spent>80?F1Amber:F1Green,"$95M LIMIT");
        HqText(screen,"$"+career.spent.ToString("0.0")+"M",726,148,384,56,40,White,TextAnchor.MiddleLeft,true,true);
        HqBar(726,212,384,14,(float)(career.spent/95.0),career.spent>80?F1Amber:F1Green);
        HqText(screen,"$"+Math.Max(0,95.0-career.spent).ToString("0.0")+"M REMAINING",726,234,384,26,16,F1Sub,TextAnchor.MiddleLeft,true);

        HqCard(1150,92,432,186,"TITLE SPONSOR",F1Red);
        HqText(screen,Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)].ToUpperInvariant(),1174,152,384,56,26,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"+$"+career.sponsorIncome()+".0M PER RACE",1174,222,384,30,17,F1Green,TextAnchor.MiddleLeft,true);

        HqCard(254,296,1328,588,"COMMERCIAL PARTNERSHIPS",F1Red,career.round==0?"OPEN FOR SIGNING":"LOCKED UNTIL NEXT SEASON");
        int[] payouts={0,2,3,5};
        string[] terms={"","Guaranteed +$2.0M per race weekend with no points target.","Guaranteed +$3.0M per race weekend for steady team growth.","+$5.0M per race (-$2.0M penalty if team scores under 12 pts)."};
        for(int i=1;i<Career.SPONSORS.Length;i++){
            int j=i;float ry=360+(i-1)*168;bool active=career.sponsor==i;
            bool canSign=career.sponsor==0&&career.round==0&&!career.seasonComplete();
            HqLine(278,ry,1280,148,active?F1CardHi:F1CardSub);
            HqLine(278,ry,6,148,active?F1Teal:F1Border);
            HqText(screen,Career.SPONSORS[i].ToUpperInvariant(),306,ry+16,580,40,26,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"+$"+payouts[i]+".0M / RACE",910,ry+16,240,40,26,F1Teal,TextAnchor.MiddleRight,true,true);
            HqText(screen,terms[i],306,ry+66,836,66,19,F1Sub,TextAnchor.UpperLeft,false);
            HqButton(active?"ACTIVE":canSign?"SIGN CONTRACT":"UNAVAILABLE",1186,ry+42,350,64,()=>{if(career.sign(j))Save();Finance();},canSign,canSign,19);
        }
    }

    // ────────────────────────────── 6. SEASON CALENDAR ──────────────────────────────
    void RenderHqCalendar(){
        OpenHqShell("CALENDAR","CALENDAR");
        HqCard(254,92,1328,792,career.year+" CHAMPIONSHIP CALENDAR",F1Red,calendar.venues.Length+" GRANDS PRIX");
        int cols=5;
        for(int i=0;i<calendar.venues.Length;i++){
            var ev=calendar.venues[i];
            int c=i%cols,r=i/cols;
            float cx=272+c*260,cy=150+r*144;
            bool done=i<career.round,next=i==career.round;
            HqLine(cx-1,cy-1,250,136,next?F1Red:F1Border);
            HqLine(cx,cy,248,134,next?F1CardHi:F1CardSub);
            HqLine(cx,cy,248,5,done?F1Green:next?F1Red:F1Divider);
            HqText(screen,"R"+(i+1).ToString("00"),cx+10,cy+10,64,24,17,next?F1Red:done?F1Green:F1Sub,TextAnchor.MiddleLeft,true,true);
            HqText(screen,done?"DONE":next?"NEXT GP":"UPCOMING",cx+106,cy+10,130,24,13,done?F1Green:next?F1Teal:F1Sub,TextAnchor.MiddleRight,true);
            HqText(screen,ev.country.ToUpperInvariant(),cx+10,cy+38,228,32,21,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,ev.name,cx+10,cy+72,228,30,15,F1Sub,TextAnchor.MiddleLeft,false);
            HqText(screen,ev.laps+" LAPS · "+(ev.length/1000f).ToString("0.0")+" KM",cx+10,cy+102,228,24,14,White,TextAnchor.MiddleLeft,true);
        }
    }

    // ────────────────────────────── 7. STANDINGS (DRIVERS / CONSTRUCTORS) ──────────────────────────────
    void RenderHqStandings(){
        OpenHqShell("STANDINGS","STANDINGS");
        HqButton("DRIVERS CHAMPIONSHIP",254,90,348,54,()=>{standingsConstructors=false;RenderHqStandings();},!standingsConstructors,true,19);
        HqButton("CONSTRUCTORS CHAMPIONSHIP",616,90,368,54,()=>{standingsConstructors=true;RenderHqStandings();},standingsConstructors,true,19);

        if(!standingsConstructors){
            var a=career.driverOrder();
            int leaderPts=a.Length>0?career.driverPoints[a[0]]:0;
            HqCard(254,156,1328,728,career.year+" DRIVERS STANDINGS",F1Red,"ROUND "+career.round+" / "+calendar.venues.Length);
            for(int i=0;i<a.Length;i++){
                int id=a[i];int col=i/12,row=i%12;
                float rx=272+col*652,ry=212+row*55;
                bool isPlayer=id/2==team;
                var drv=roster.sourceDriver(id);
                var tColor=TeamTint(roster.sourceTeam(id/2).color);
                int pts=career.driverPoints[id];
                HqLine(rx,ry,638,48,isPlayer?new Color(tColor.r*.38f,tColor.g*.38f,tColor.b*.38f,.78f):(row%2==0?F1CardSub:F1Card));
                HqLine(rx,ry,6,48,tColor);
                HqText(screen,(i+1).ToString("00"),rx+14,ry,44,48,21,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true,true);
                HqText(screen,"#"+drv.number,rx+60,ry,50,48,16,tColor,TextAnchor.MiddleCenter,true,true);
                HqText(screen,drv.name.ToUpperInvariant(),rx+114,ry,236,48,19,White,TextAnchor.MiddleLeft,isPlayer,isPlayer);
                HqText(screen,roster.sourceTeam(id/2).code,rx+354,ry,68,48,16,F1Sub,TextAnchor.MiddleCenter,true);
                string gap=i==0?"LDR":pts==leaderPts?"—":"-"+(leaderPts-pts);
                HqText(screen,gap,rx+426,ry,72,48,15,i==0?F1Amber:F1Sub,TextAnchor.MiddleRight,true);
                HqText(screen,pts+" PTS",rx+502,ry,122,48,20,isPlayer?F1Teal:White,TextAnchor.MiddleRight,true,true);
            }
        }else{
            var cOrder=career.constructorOrder();
            int leaderPts=cOrder.Length>0?career.constructorPoints(cOrder[0]):0;
            HqCard(254,156,1328,728,career.year+" CONSTRUCTORS STANDINGS",F1Red,"ROUND "+career.round+" / "+calendar.venues.Length);
            for(int i=0;i<cOrder.Length;i++){
                int tid=cOrder[i];var t=roster.sourceTeam(tid);var tc=TeamTint(t.color);
                bool isMe=tid==team;float ry=212+i*55;
                int pts=career.constructorPoints(tid);
                HqLine(276,ry,1284,48,isMe?new Color(tc.r*.38f,tc.g*.38f,tc.b*.38f,.80f):(i%2==0?F1CardSub:F1Card));
                HqLine(276,ry,6,48,tc);
                HqText(screen,(i+1).ToString("00"),294,ry,52,48,22,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true,true);
                HqText(screen,t.code,354,ry,76,48,18,tc,TextAnchor.MiddleCenter,true,true);
                HqText(screen,t.name.ToUpperInvariant(),438,ry,360,48,22,White,TextAnchor.MiddleLeft,true,isMe);
                HqText(screen,t.drivers[0].name+"   /   "+t.drivers[1].name,806,ry,410,48,18,F1Sub,TextAnchor.MiddleLeft,false);
                string gap=i==0?"LEADER":pts==leaderPts?"—":"-"+(leaderPts-pts)+" PTS";
                HqText(screen,gap,1220,ry,140,48,16,i==0?F1Amber:F1Sub,TextAnchor.MiddleRight,true);
                HqText(screen,pts+" PTS",1368,ry,176,48,23,isMe?F1Teal:White,TextAnchor.MiddleRight,true,true);
            }
        }
    }
}
}
