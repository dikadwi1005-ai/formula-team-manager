using System;
using System.Linq;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    // Authentic F1 Manager 24 midnight-slate palette + F1 Red CTA + Telemetry Teal
    static readonly Color F1Bg=new Color(.051f,.067f,.102f,1f);
    static readonly Color F1TopBar=new Color(.071f,.090f,.137f,.98f);
    static readonly Color F1Rail=new Color(.059f,.075f,.114f,.98f);
    static readonly Color F1Card=new Color(.086f,.110f,.165f,.93f);
    static readonly Color F1CardSub=new Color(.067f,.086f,.133f,.95f);
    static readonly Color F1CardHi=new Color(.122f,.157f,.235f,.98f);
    static readonly Color F1Border=new Color(.22f,.27f,.38f,.55f);
    static readonly Color F1Divider=new Color(.25f,.31f,.42f,.35f);
    static readonly Color F1Red=new Color(.882f,.024f,.000f,1f);
    static readonly Color F1Teal=new Color(.114f,.886f,.737f,1f);
    static readonly Color F1Green=new Color(.18f,.82f,.52f,1f);
    static readonly Color F1Amber=new Color(.98f,.73f,.18f,1f);
    static readonly Color F1Sub=new Color(.56f,.63f,.74f,1f);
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
        HqLine(x-1,y-1,w+2,h+2,F1Border);
        Block(screen,x,y,w,h,F1Card).GetComponent<Image>().raycastTarget=false;
        if(!string.IsNullOrEmpty(header)){
            Block(screen,x,y,w,38,F1TopBar).GetComponent<Image>().raycastTarget=false;
            HqLine(x,y,w,2,accent??F1Teal);
            HqLine(x,y+38,w,1,F1Divider);
            HqText(screen,header,x+16,y+2,w-140,36,15,White,TextAnchor.MiddleLeft,true,true);
            if(!string.IsNullOrEmpty(rightTag))HqText(screen,rightTag,x+w-150,y+2,136,36,12,F1Sub,TextAnchor.MiddleRight,true,false);
        }
    }
    Button HqButton(string label,float x,float y,float w,float h,Action action,bool primary=false,bool enabled=true,int fontSize=17,string icon=null){
        var bgCol=primary?F1Red:F1CardHi;
        if(!enabled)bgCol=new Color(.10f,.12f,.17f,.80f);
        if(!primary)HqLine(x-1,y-1,w+2,h+2,F1Border);
        var rt=Block(screen,x,y,w,h,bgCol);
        var btn=rt.gameObject.AddComponent<Button>();
        btn.targetGraphic=rt.GetComponent<Image>();
        btn.interactable=enabled;
        var colors=btn.colors;
        colors.highlightedColor=primary?new Color(1f,.18f,.14f,1f):new Color(.20f,.26f,.38f,1f);
        colors.pressedColor=primary?new Color(.68f,.02f,.00f,1f):new Color(.14f,.18f,.26f,1f);
        colors.disabledColor=new Color(.55f,.58f,.64f,.65f);
        btn.colors=colors;
        if(!string.IsNullOrEmpty(icon)){
            HqIcon(screen,icon,x+w-34,y+(h-18f)*.5f,18,18,enabled?White:F1Sub);
            HqText(rt,label,60,0,W-220,H,fontSize,enabled?White:F1Sub,TextAnchor.MiddleLeft,true,primary);
        }else{
            HqText(rt,label,24,0,W-48,H,fontSize,enabled?White:F1Sub,TextAnchor.MiddleCenter,true,primary);
        }
        btn.onClick.AddListener(()=>action());
        return btn;
    }
    void HqSegments(float x,float y,float w,float h,int filled,int total,Color color){
        float gap=5f,segW=(w-gap*(total-1))/Mathf.Max(1,total);
        for(int i=0;i<total;i++){
            HqLine(x+i*(segW+gap),y,segW,h,i<filled?color:new Color(.16f,.20f,.29f,1f));
        }
    }
    void HqBar(float x,float y,float w,float h,float frac,Color fill){
        HqLine(x,y,w,h,new Color(.14f,.18f,.27f,1f));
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

        // ── TOP BAR (F1 Manager 24 style: Team | Page | Balance | Cost Cap | Round | CONTINUE ▸) ──
        HqLine(0,0,W,64,F1TopBar);
        HqLine(0,64,W,2,F1Border);
        HqLine(0,0,7,64,teamColor);

        // Team badge & name
        HqLine(18,12,42,40,new Color(teamColor.r*.28f,teamColor.g*.28f,teamColor.b*.28f,.95f));
        HqLine(18,12,42,3,teamColor);
        HqText(screen,selected.code,18,14,42,36,14,White,TextAnchor.MiddleCenter,true,true);
        HqText(screen,selected.name.ToUpperInvariant(),70,8,240,28,20,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"P"+career.constructorRank(team)+" CONSTRUCTORS · "+career.constructorPoints(team)+" PTS",70,36,250,20,12,F1Sub,TextAnchor.MiddleLeft,true);

        // Page title
        HqLine(326,14,1,36,F1Divider);
        HqText(screen,pageTitle,342,10,248,44,21,White,TextAnchor.MiddleLeft,true,true);

        // Balance KPI
        HqLine(602,14,1,36,F1Divider);
        HqText(screen,"BALANCE",616,9,130,18,11,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,"$"+career.balance.ToString("0.0")+"M",616,27,140,28,21,F1Teal,TextAnchor.MiddleLeft,true,true);

        // Cost Cap KPI
        HqLine(762,14,1,36,F1Divider);
        HqText(screen,"COST CAP",776,9,165,18,11,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,"$"+career.spent.ToString("0.0")+"M / $95M",776,27,175,26,17,career.spent>80?F1Amber:White,TextAnchor.MiddleLeft,true);

        // Next GP KPI
        HqLine(958,14,1,36,F1Divider);
        HqText(screen,"ROUND "+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+" / "+calendar.venues.Length+" · "+career.year,972,9,240,18,11,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,ev.country.ToUpperInvariant()+" GRAND PRIX",972,27,246,28,18,White,TextAnchor.MiddleLeft,true,true);

        // F1M24 signature Red CONTINUE button (top-right)
        string ctaLabel=career.seasonComplete()?"NEXT SEASON":"CONTINUE";
        HqButton(ctaLabel,1244,10,276,44,()=>{
            if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}
            venue=career.round;Prepare(true);
        },true,true,18,"play");

        // Settings gear icon button (far top-right)
        var gearBg=Block(screen,1532,10,50,44,F1CardHi);
        HqLine(1531,9,52,1,F1Border);HqLine(1531,54,52,1,F1Border);
        var gearBtn=gearBg.gameObject.AddComponent<Button>();gearBtn.targetGraphic=gearBg.GetComponent<Image>();
        gearBtn.onClick.AddListener(()=>{settingsReturn=HQ;Settings();});
        HqIcon(screen,"gear",1546,21,22,22,White);

        // ── LEFT NAVIGATION SIDEBAR (x=0..216, y=66..900) ──
        HqLine(0,66,216,H-66,F1Rail);
        HqLine(216,66,1,H-66,F1Border);

        string[] navIds={"HOME","CARS","DRIVERS","STAFF","FINANCE","CALENDAR","STANDINGS"};
        string[] navLabels={"HOME","CARS","DRIVERS","FACILITIES","FINANCES","CALENDAR","STANDINGS"};
        string[] navIcons={"home","wrench","people","gear","chart","calendar","trophy"};
        Action[] navActions={HQ,Development,RenderHqDrivers,Personnel,Finance,RenderHqCalendar,Standings};

        for(int i=0;i<navIds.Length;i++){
            int idx=i;bool active=navIds[i]==activeTab;float ny=82+i*58;
            var row=Block(screen,0,ny,216,52,active?F1CardHi:new Color(0,0,0,0));
            if(active){
                HqLine(0,ny,5,52,F1Red);
                HqLine(0,ny,216,1,F1Divider);
                HqLine(0,ny+51,216,1,F1Divider);
            }
            var btn=row.gameObject.AddComponent<Button>();btn.targetGraphic=row.GetComponent<Image>();
            var cols=btn.colors;cols.highlightedColor=F1CardHi;cols.pressedColor=F1Card;btn.colors=cols;
            HqIcon(screen,navIcons[i],20,ny+15,22,22,active?F1Teal:F1Sub);
            HqText(screen,navLabels[i],54,ny,152,52,16,active?White:F1Sub,TextAnchor.MiddleLeft,true,active);
            btn.onClick.AddListener(()=>navActions[idx]());
        }

        // Bottom Sidebar utilities
        HqLine(16,696,184,1,F1Divider);
        HqButton("QUICK RACE",16,712,184,42,Venues,false,true,14,"flag");
        HqButton("SWITCH TEAM",16,766,184,42,Teams,false,true,14,"career");
        HqButton("MAIN MENU",16,820,184,42,MainMenu,false,true,14,"arrow");
        HqText(screen,"v"+Application.version,16,868,184,24,11,F1Sub,TextAnchor.MiddleCenter);
    }

    // ────────────────────────────── 1. HOME DASHBOARD ──────────────────────────────
    void RenderHqHome(){
        settingsReturn=HQ;venueReturn=HQ;creatorReturn=Teams;
        OpenHqShell("HOME","HOME");
        var selected=roster.sourceTeam(team);
        var teamColor=TeamTint(selected.color);
        var ev=calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)];

        // TOP-LEFT HERO: NEXT RACE WEEKEND (x=236..1034, y=82..438)
        HqCard(236,82,798,356,"NEXT RACE WEEKEND",F1Red,"ROUND "+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+" OF "+calendar.venues.Length);

        // Circuit graphic frame
        HqLine(254,136,246,192,F1CardSub);
        HqLine(254,136,246,2,F1Divider);
        var mapRect=Rect(screen,"HQ circuit map",270,152,214,158);
        var map=mapRect.gameObject.AddComponent<TitleCircuitGraphic>();map.color=F1Teal;map.raycastTarget=false;
        var venueData=Load<VenueData>("Tracks/"+ev.key);map.Bind(venueData.path);

        // Event typography
        HqText(screen,ev.country.ToUpperInvariant(),520,136,496,24,15,F1Red,TextAnchor.MiddleLeft,true,true);
        HqText(screen,ev.name.ToUpperInvariant(),520,160,496,66,30,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,ev.location+"  ·  "+(ev.length/1000f).ToString("0.000")+" KM  ·  "+ev.laps+" LAPS",520,228,496,26,16,F1Sub,TextAnchor.MiddleLeft,true);

        // Session schedule pills (FP1..RACE)
        string[] sessions={"FP1","FP2","FP3","QUALI","RACE"};
        for(int s=0;s<sessions.Length;s++){
            float sx=520+s*98;
            HqLine(sx,266,88,30,s==4?new Color(F1Red.r*.30f,F1Red.g*.30f,F1Red.b*.30f,.9f):F1CardSub);
            HqLine(sx,266,88,2,s==4?F1Red:F1Border);
            HqText(screen,sessions[s],sx,266,88,30,13,s==4?White:F1Sub,TextAnchor.MiddleCenter,true);
        }

        // Season progress bar
        float seasonPct=(float)career.round/Mathf.Max(1,calendar.venues.Length);
        HqText(screen,"SEASON PROGRESS ("+career.round+"/"+calendar.venues.Length+" COMPLETED)",254,336,460,22,12,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,Mathf.RoundToInt(seasonPct*100)+"%",954,336,60,22,12,F1Teal,TextAnchor.MiddleRight,true);
        HqBar(254,360,760,6,seasonPct,F1Teal);

        if(CheckpointFile.Exists(team)){
            HqButton("RESUME SAVED WEEKEND",254,376,372,46,ResumeCheckpoint,true,true,16,"play");
            HqButton("START FRESH WEEKEND",642,376,372,46,()=>{if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}venue=career.round;Prepare(true);},false,true,15);
        }else{
            HqButton(career.seasonComplete()?"START NEXT SEASON":"GO TO RACE WEEKEND",254,376,474,46,()=>{if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}venue=career.round;Prepare(true);},true,true,17,"play");
            HqButton("VIEW CALENDAR",744,376,270,46,RenderHqCalendar,false,true,15,"calendar");
        }

        // TOP-RIGHT: TEAM INBOX (x=1052..1580, y=82..438)
        HqCard(1052,82,528,356,"INBOX & TEAM BRIEFING",teamColor,"3 MESSAGES");

        // Email 1: Engineering / News
        HqLine(1068,136,496,92,F1CardSub);HqLine(1068,136,4,92,F1Teal);
        HqText(screen,"RACE ENGINEERING",1084,142,260,20,11,F1Teal,TextAnchor.MiddleLeft,true);
        HqText(screen,"ROUND "+(career.round+1),1440,142,110,20,11,F1Sub,TextAnchor.MiddleRight,true);
        HqText(screen,string.IsNullOrWhiteSpace(career.news)?"Cars prepared for opening scrutineering.":career.news,1084,164,468,58,16,White,TextAnchor.UpperLeft,false);

        // Email 2: Car R&D Status
        HqLine(1068,238,496,82,F1CardSub);HqLine(1068,238,4,82,career.job!=-1?F1Amber:F1Border);
        HqText(screen,"CAR DEVELOPMENT",1084,244,260,20,11,career.job!=-1?F1Amber:F1Sub,TextAnchor.MiddleLeft,true);
        string rdMsg=career.job!=-1
            ?(Career.PARTS[career.job].ToUpperInvariant()+" upgrade in progress — ready for Round "+(career.due+1)+".")
            :"No active part design. Open Cars to commission a new upgrade.";
        HqText(screen,rdMsg,1084,266,468,48,15,White,TextAnchor.UpperLeft,false);

        // Email 3: Commercial / Status
        HqLine(1068,330,496,90,F1CardSub);HqLine(1068,330,4,90,string.IsNullOrEmpty(status)?F1Green:F1Red);
        HqText(screen,string.IsNullOrEmpty(status)?"FINANCE & SPONSORSHIP":"SYSTEM NOTICE",1084,336,300,20,11,string.IsNullOrEmpty(status)?F1Green:F1Red,TextAnchor.MiddleLeft,true);
        string finMsg=string.IsNullOrEmpty(status)
            ?("Sponsor: "+Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)]+" (+"+career.sponsorIncome()+"M/race). Last revenue: $"+career.lastIncome.ToString("0.0")+"M.")
            :status;
        HqText(screen,finMsg,1084,358,468,54,15,White,TextAnchor.UpperLeft,false);

        // BOTTOM-LEFT: DRIVERS & MENTALITY (x=236..752, y=456..882)
        HqCard(236,456,516,426,"DRIVERS & MENTALITY",teamColor,"2026 LINEUP");
        var dOrder=career.driverOrder();
        for(int d=0;d<2;d++){
            int srcSlot=team*2+d;var drv=selected.drivers[d];
            int rank=Array.IndexOf(dOrder,srcSlot)+1;
            int pts=srcSlot<career.driverPoints.Length?career.driverPoints[srcSlot]:0;
            int morale=career.morale[d];
            float dy=510+d*156;
            HqLine(254,dy,480,142,F1CardSub);
            HqLine(254,dy,5,142,teamColor);
            HqText(screen,"#"+drv.number,272,dy+10,92,52,36,teamColor,TextAnchor.MiddleLeft,true,true);
            HqText(screen,drv.name.ToUpperInvariant(),364,dy+12,240,30,20,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"CAR "+(d+1)+"  ·  TRAINING LVL "+career.training[d]+"/5",364,dy+42,250,20,12,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"P"+(rank>0?rank.ToString():"-"),622,dy+10,96,30,22,White,TextAnchor.MiddleRight,true,true);
            HqText(screen,pts+" PTS",622,dy+40,96,22,13,F1Teal,TextAnchor.MiddleRight,true);
            HqLine(272,dy+74,444,1,F1Divider);
            HqText(screen,"MENTALITY: "+MoraleLabel(morale),272,dy+82,250,20,12,MoraleColor(morale),TextAnchor.MiddleLeft,true);
            HqText(screen,morale+"%",640,dy+82,76,20,12,White,TextAnchor.MiddleRight,true);
            HqBar(272,dy+106,444,7,morale/100f,MoraleColor(morale));
            HqText(screen,"SETUP CONFIDENCE BONUS: +"+Mathf.RoundToInt(career.setupGain(d)*100f)+"%",272,dy+117,444,20,12,F1Sub,TextAnchor.MiddleLeft,false);
        }
        HqButton("MANAGE DRIVERS",254,826,480,40,RenderHqDrivers,false,true,15,"arrow");

        // BOTTOM-CENTER: CAR PERFORMANCE (x=770..1182, y=456..882)
        HqCard(770,456,412,426,"CAR PERFORMANCE",F1Teal,"PACE +"+(career.paceGain()*100f).ToString("0.00")+"%");
        for(int i=0;i<Career.PARTS.Length;i++){
            float py=516+i*62;
            HqText(screen,Career.PARTS[i].ToUpperInvariant(),790,py,220,24,15,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"SPEC "+career.parts[i]+"/5",1050,py,112,24,14,career.job==i?F1Amber:F1Teal,TextAnchor.MiddleRight,true);
            HqSegments(790,py+28,372,14,career.parts[i],5,career.job==i?F1Amber:teamColor);
        }
        HqLine(790,768,372,1,F1Divider);
        HqText(screen,"ENGINEERING STAFF: LVL "+career.staff+" / 5",790,778,372,26,14,White,TextAnchor.MiddleLeft,true);
        HqButton("CAR DEVELOPMENT",790,826,372,40,Development,false,true,15,"arrow");

        // BOTTOM-RIGHT: CONSTRUCTORS SNAPSHOT (x=1200..1580, y=456..882)
        HqCard(1200,456,380,426,"CONSTRUCTORS",F1Red,"TOP 6");
        var cOrder=career.constructorOrder();
        int rowsToShow=Mathf.Min(6,cOrder.Length);
        for(int i=0;i<rowsToShow;i++){
            int tid=cOrder[i];var t=roster.sourceTeam(tid);var tc=TeamTint(t.color);
            bool isMe=tid==team;float ry=512+i*50;
            HqLine(1216,ry,348,42,isMe?new Color(tc.r*.35f,tc.g*.35f,tc.b*.35f,.75f):F1CardSub);
            HqLine(1216,ry,5,42,tc);
            HqText(screen,(i+1).ToString(),1228,ry,28,42,17,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true,true);
            HqText(screen,t.name.ToUpperInvariant(),1260,ry,212,42,15,White,TextAnchor.MiddleLeft,isMe);
            HqText(screen,career.constructorPoints(tid)+" PTS",1476,ry,78,42,15,isMe?F1Teal:White,TextAnchor.MiddleRight,true);
        }
        HqButton("FULL STANDINGS",1216,826,348,40,Standings,false,true,15,"arrow");
    }

    // ────────────────────────────── 2. CARS & DEVELOPMENT ──────────────────────────────
    void RenderHqDevelopment(){
        OpenHqShell("CARS","CAR DEVELOPMENT");
        var teamColor=TeamTint(roster.sourceTeam(team).color);
        for(int i=0;i<Career.PARTS.Length;i++){
            int k=i;float cx=236+(i%2)*680,cy=86+(i/2)*312;
            double cost=career.cost(i);bool inProgress=career.job==i;
            bool canAfford=career.balance>=cost&&career.spent+cost<=95&&career.parts[i]<5&&career.job==-1;
            HqCard(cx,cy,664,294,Career.PARTS[i].ToUpperInvariant(),inProgress?F1Amber:teamColor,inProgress?"DUE ROUND "+(career.due+1):"SPEC "+career.parts[i]+" / 5");
            HqText(screen,"CURRENT SPECIFICATION",cx+24,cy+56,280,22,12,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"LEVEL "+career.parts[i],cx+24,cy+80,280,52,38,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"DEVELOPMENT COST",cx+380,cy+56,260,22,12,F1Sub,TextAnchor.MiddleRight,true);
            HqText(screen,"$"+cost.ToString("0.0")+"M",cx+380,cy+80,260,52,34,canAfford?F1Teal:F1Amber,TextAnchor.MiddleRight,true,true);
            HqSegments(cx+24,cy+156,616,18,career.parts[i],5,inProgress?F1Amber:teamColor);
            string devBtn=career.parts[i]>=5?"MAX SPECIFICATION":inProgress?"UPGRADE IN PRODUCTION":career.job!=-1?"DESIGN SLOT BUSY":canAfford?"COMMISSION NEW DESIGN":"INSUFFICIENT FUNDS / CAP";
            HqButton(devBtn,cx+24,cy+210,616,58,()=>{if(career.design(k))Save();Development();},canAfford,canAfford,17,canAfford?"play":null);
        }
        HqCard(236,718,1344,162,"DESIGN OFFICE BRIEFING",F1Teal,"PACE GAIN +"+(career.paceGain()*100f).ToString("0.00")+"%");
        HqText(screen,career.news,260,774,1296,46,19,White,TextAnchor.MiddleLeft,false);
        HqText(screen,"Design Centre Level "+career.facilities[0]+"/5 determines build lead time. One part upgrade may be commissioned at a time.",260,824,1296,36,15,F1Sub,TextAnchor.MiddleLeft,false);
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
            float cx=236+d*682;
            HqCard(cx,86,662,794,"CAR "+(d+1)+"  ·  "+drv.name.ToUpperInvariant(),teamColor,"#"+drv.number);

            HqLine(cx+24,144,614,132,F1CardSub);
            HqLine(cx+24,144,6,132,teamColor);
            HqText(screen,"#"+drv.number,cx+46,156,140,98,64,teamColor,TextAnchor.MiddleLeft,true,true);
            HqText(screen,drv.name.ToUpperInvariant(),cx+196,162,420,44,30,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,selected.name.ToUpperInvariant()+"  ·  "+selected.code,cx+196,210,420,28,16,F1Sub,TextAnchor.MiddleLeft,true);

            // Key stats row
            HqLine(cx+24,296,194,104,F1CardSub);
            HqText(screen,"STANDING",cx+36,306,170,22,12,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"P"+(rank>0?rank.ToString():"-"),cx+36,334,170,52,36,White,TextAnchor.MiddleLeft,true,true);

            HqLine(cx+234,296,194,104,F1CardSub);
            HqText(screen,"POINTS",cx+246,306,170,22,12,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,pts.ToString(),cx+246,334,170,52,36,F1Teal,TextAnchor.MiddleLeft,true,true);

            HqLine(cx+444,296,194,104,F1CardSub);
            HqText(screen,"LAST FINISH",cx+456,306,170,22,12,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,lastPos>0?"P"+lastPos:"—",cx+456,334,170,52,36,White,TextAnchor.MiddleLeft,true,true);

            // Mentality / Morale
            HqText(screen,"DRIVER MENTALITY",cx+24,432,300,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,MoraleLabel(morale)+" ("+morale+"%)",cx+324,432,314,24,14,MoraleColor(morale),TextAnchor.MiddleRight,true);
            HqBar(cx+24,462,614,14,morale/100f,MoraleColor(morale));

            // Training level
            HqText(screen,"COACHING & TRAINING",cx+24,512,300,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"LEVEL "+career.training[d]+" / 5",cx+324,512,314,24,14,F1Teal,TextAnchor.MiddleRight,true);
            HqSegments(cx+24,544,614,18,career.training[d],5,teamColor);

            // Setup Confidence bonus
            HqLine(cx+24,598,614,88,F1CardSub);
            HqText(screen,"WEEKEND SETUP CONFIDENCE BONUS",cx+42,610,578,24,13,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"+"+Mathf.RoundToInt(career.setupGain(d)*100f)+"% INITIAL FEEDBACK",cx+42,638,578,36,24,F1Green,TextAnchor.MiddleLeft,true,true);

            bool canCoach=career.training[d]<5&&career.balance>=1.5&&career.spent+1.5<=95;
            HqButton(career.training[d]>=5?"TRAINING MAXED":"COACH DRIVER  ($1.5M · +8 MORALE)",cx+24,782,614,68,()=>{if(career.coach(k))Save();RenderHqDrivers();},canCoach,canCoach,17,canCoach?"play":null);
        }
    }

    // ────────────────────────────── 4. STAFF & FACILITIES ──────────────────────────────
    void RenderHqPersonnel(){
        OpenHqShell("STAFF","FACILITIES & STAFF");
        var teamColor=TeamTint(roster.sourceTeam(team).color);
        for(int i=0;i<3;i++){
            int k=i;float cx=236+i*454;
            double cost=career.facilityCost(i);
            bool canAfford=career.balance>=cost&&career.spent+cost<=95&&career.facilities[i]<5;
            HqCard(cx,86,436,360,Career.FACILITIES[i].ToUpperInvariant(),teamColor,"LVL "+career.facilities[i]+" / 5");
            HqText(screen,"LEVEL "+career.facilities[i],cx+22,150,200,52,36,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"$"+cost.ToString("0.0")+"M",cx+220,158,194,40,26,canAfford?F1Teal:F1Amber,TextAnchor.MiddleRight,true,true);
            HqSegments(cx+22,226,392,16,career.facilities[i],5,teamColor);
            string desc=i==0?"Reduces car part design lead time between rounds.":i==1?"Increases driver setup confidence gain each weekend.":"Improves pit stop execution and consistency.";
            HqText(screen,desc,cx+22,262,392,76,15,F1Sub,TextAnchor.UpperLeft,false);
            HqButton(career.facilities[i]>=5?"MAX LEVEL":canAfford?"UPGRADE FACILITY":"INSUFFICIENT FUNDS",cx+22,364,392,58,()=>{if(career.upgrade(k))Save();Personnel();},canAfford,canAfford,16);
        }
        double staffCost=2+career.staff*1.5;
        bool canHire=career.staff<5&&career.balance>=staffCost&&career.spent+staffCost<=95;
        HqCard(236,468,1344,412,"ENGINEERING DEPARTMENT",F1Red,"STAFF LVL "+career.staff+" / 5");
        HqText(screen,"ENGINEERING GROUP LEVEL "+career.staff,264,536,680,54,36,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"UPGRADE COST: $"+staffCost.ToString("0.0")+"M",960,544,592,42,26,canHire?F1Teal:F1Amber,TextAnchor.MiddleRight,true,true);
        HqSegments(264,614,1288,20,career.staff,5,F1Red);
        HqText(screen,"Expanding the engineering team directly boosts practice setup feedback and weekend execution across both cars.",264,660,1288,68,19,F1Sub,TextAnchor.UpperLeft,false);
        HqButton(career.staff>=5?"ENGINEERING MAXED":"EXPAND ENGINEERING STAFF ($"+staffCost.ToString("0.0")+"M)",264,774,620,66,()=>{if(career.hire())Save();Personnel();},canHire,canHire,18,canHire?"play":null);
        HqButton("GO TO DRIVER COACHING",924,774,628,66,RenderHqDrivers,false,true,17,"arrow");
    }

    // ────────────────────────────── 5. FINANCES & COST CAP ──────────────────────────────
    void RenderHqFinance(){
        OpenHqShell("FINANCE","FINANCES & SPONSORS");
        HqCard(236,86,436,178,"AVAILABLE BALANCE",F1Teal);
        HqText(screen,"$"+career.balance.ToString("0.0")+"M",260,148,388,64,44,F1Teal,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"LAST RACE REVENUE: +$"+career.lastIncome.ToString("0.0")+"M",260,218,388,28,14,F1Sub,TextAnchor.MiddleLeft,true);

        HqCard(690,86,436,178,"COST CAP USAGE",career.spent>80?F1Amber:F1Green,"$95.0M LIMIT");
        HqText(screen,"$"+career.spent.ToString("0.0")+"M",714,144,388,54,38,White,TextAnchor.MiddleLeft,true,true);
        HqBar(714,210,388,12,(float)(career.spent/95.0),career.spent>80?F1Amber:F1Green);
        HqText(screen,"$"+Math.Max(0,95.0-career.spent).ToString("0.0")+"M REMAINING",714,228,388,24,13,F1Sub,TextAnchor.MiddleLeft,true);

        HqCard(1144,86,436,178,"ACTIVE SPONSOR",F1Red);
        HqText(screen,Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)].ToUpperInvariant(),1168,148,388,52,24,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"+$"+career.sponsorIncome()+".0M GUARANTEED PER RACE",1168,214,388,28,14,F1Green,TextAnchor.MiddleLeft,true);

        HqCard(236,284,1344,596,"COMMERCIAL PARTNERSHIPS",F1Red,career.round==0?"OPEN FOR ROUND 1":"LOCKED MID-SEASON");
        int[] payouts={0,2,3,5};
        string[] terms={"","Guaranteed +$2.0M per race weekend with no points target.","Guaranteed +$3.0M per race weekend for steady team growth.","+$5.0M per race weekend (-$2.0M penalty if team scores under 12 pts)."};
        for(int i=1;i<Career.SPONSORS.Length;i++){
            int j=i;float ry=348+(i-1)*166;bool active=career.sponsor==i;
            bool canSign=career.sponsor==0&&career.round==0&&!career.seasonComplete();
            HqLine(260,ry,1296,144,active?F1CardHi:F1CardSub);
            HqLine(260,ry,6,144,active?F1Teal:F1Border);
            HqText(screen,Career.SPONSORS[i].ToUpperInvariant(),290,ry+18,620,38,26,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"+$"+payouts[i]+".0M / RACE",920,ry+18,220,38,24,F1Teal,TextAnchor.MiddleRight,true,true);
            HqText(screen,terms[i],290,ry+64,840,56,16,F1Sub,TextAnchor.UpperLeft,false);
            HqButton(active?"ACTIVE PARTNER":canSign?"SIGN CONTRACT":"UNAVAILABLE",1180,ry+42,352,60,()=>{if(career.sign(j))Save();Finance();},canSign,canSign,17);
        }
    }

    // ────────────────────────────── 6. SEASON CALENDAR ──────────────────────────────
    void RenderHqCalendar(){
        OpenHqShell("CALENDAR","SEASON CALENDAR");
        HqCard(236,86,1344,794,career.year+" WORLD CHAMPIONSHIP CALENDAR",F1Red,calendar.venues.Length+" ROUNDS");
        int cols=5;
        for(int i=0;i<calendar.venues.Length;i++){
            var ev=calendar.venues[i];
            int c=i%cols,r=i/cols;
            float cx=256+c*263,cy=138+r*146;
            bool done=i<career.round,next=i==career.round;
            HqLine(cx-1,cy-1,252,136,next?F1Red:F1Border);
            HqLine(cx,cy,250,134,next?F1CardHi:F1CardSub);
            HqLine(cx,cy,250,4,done?F1Green:next?F1Red:F1Divider);
            HqText(screen,"R"+(i+1).ToString("00"),cx+10,cy+8,60,22,14,next?F1Red:done?F1Green:F1Sub,TextAnchor.MiddleLeft,true,true);
            HqText(screen,done?"DONE":next?"NEXT":"UPCOMING",cx+110,cy+8,130,22,11,done?F1Green:next?F1Teal:F1Sub,TextAnchor.MiddleRight,true);
            HqText(screen,ev.country.ToUpperInvariant(),cx+10,cy+36,230,28,18,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,ev.name,cx+10,cy+66,230,36,13,F1Sub,TextAnchor.UpperLeft,false);
            HqText(screen,ev.laps+" LAPS · "+(ev.length/1000f).ToString("0.0")+" KM",cx+10,cy+104,230,22,12,White,TextAnchor.MiddleLeft,true);
        }
    }

    // ────────────────────────────── 7. STANDINGS (DRIVERS / CONSTRUCTORS) ──────────────────────────────
    void RenderHqStandings(){
        OpenHqShell("STANDINGS","CHAMPIONSHIP STANDINGS");
        // F1M24 horizontal sub-tabs: DRIVERS | CONSTRUCTORS
        HqButton("DRIVERS CHAMPIONSHIP",236,82,310,44,()=>{standingsConstructors=false;RenderHqStandings();},!standingsConstructors,true,16);
        HqButton("CONSTRUCTORS CHAMPIONSHIP",560,82,330,44,()=>{standingsConstructors=true;RenderHqStandings();},standingsConstructors,true,16);

        if(!standingsConstructors){
            var a=career.driverOrder();
            HqCard(236,140,1344,740,career.year+" DRIVERS STANDINGS",F1Red,"ROUND "+career.round+" / "+calendar.venues.Length);
            for(int i=0;i<a.Length;i++){
                int id=a[i];int col=i/12,row=i%12;
                float rx=256+col*658,ry=192+row*56;
                bool isPlayer=id/2==team;
                var tColor=TeamTint(roster.sourceTeam(id/2).color);
                HqLine(rx,ry,642,48,isPlayer?new Color(tColor.r*.36f,tColor.g*.36f,tColor.b*.36f,.72f):(row%2==0?F1CardSub:F1Card));
                HqLine(rx,ry,5,48,tColor);
                HqText(screen,(i+1).ToString("00"),rx+16,ry,48,48,19,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true,true);
                HqText(screen,roster.sourceDriver(id).name.ToUpperInvariant(),rx+74,ry,304,48,18,White,TextAnchor.MiddleLeft,isPlayer,isPlayer);
                HqText(screen,roster.sourceTeam(id/2).code,rx+386,ry,84,48,14,F1Sub,TextAnchor.MiddleCenter,true);
                HqText(screen,career.driverPoints[id]+" PTS",rx+478,ry,146,48,19,isPlayer?F1Teal:White,TextAnchor.MiddleRight,true,true);
            }
        }else{
            var cOrder=career.constructorOrder();
            HqCard(236,140,1344,740,career.year+" CONSTRUCTORS STANDINGS",F1Red,"ROUND "+career.round+" / "+calendar.venues.Length);
            for(int i=0;i<cOrder.Length;i++){
                int tid=cOrder[i];var t=roster.sourceTeam(tid);var tc=TeamTint(t.color);
                bool isMe=tid==team;float ry=192+i*56;
                HqLine(260,ry,1296,48,isMe?new Color(tc.r*.36f,tc.g*.36f,tc.b*.36f,.75f):(i%2==0?F1CardSub:F1Card));
                HqLine(260,ry,6,48,tc);
                HqText(screen,(i+1).ToString("00"),280,ry,54,48,20,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true,true);
                HqText(screen,t.name.ToUpperInvariant(),348,ry,420,48,20,White,TextAnchor.MiddleLeft,true,isMe);
                HqText(screen,t.drivers[0].name+"  /  "+t.drivers[1].name,780,ry,460,48,16,F1Sub,TextAnchor.MiddleLeft,false);
                HqText(screen,career.constructorPoints(tid)+" PTS",1260,ry,276,48,22,isMe?F1Teal:White,TextAnchor.MiddleRight,true,true);
            }
        }
    }
}
}
