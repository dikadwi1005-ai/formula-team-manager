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
    static readonly Color F1Card=new Color(.086f,.110f,.165f,.94f);
    static readonly Color F1CardSub=new Color(.067f,.086f,.133f,.96f);
    static readonly Color F1CardHi=new Color(.122f,.157f,.235f,.98f);
    static readonly Color F1Border=new Color(.22f,.27f,.38f,.60f);
    static readonly Color F1Divider=new Color(.25f,.31f,.42f,.40f);
    static readonly Color F1Red=new Color(.882f,.024f,.000f,1f);
    static readonly Color F1Teal=new Color(.114f,.886f,.737f,1f);
    static readonly Color F1Green=new Color(.18f,.82f,.52f,1f);
    static readonly Color F1Amber=new Color(.98f,.73f,.18f,1f);
    static readonly Color F1Sub=new Color(.62f,.69f,.80f,1f);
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
            Block(screen,x,y,w,46,F1TopBar).GetComponent<Image>().raycastTarget=false;
            HqLine(x,y,w,3,accent??F1Teal);
            HqLine(x,y+46,w,1,F1Divider);
            HqText(screen,header,x+18,y+3,w-180,43,20,White,TextAnchor.MiddleLeft,true,true);
            if(!string.IsNullOrEmpty(rightTag))HqText(screen,rightTag,x+w-190,y+3,174,43,16,F1Sub,TextAnchor.MiddleRight,true,false);
        }
    }
    Button HqButton(string label,float x,float y,float w,float h,Action action,bool primary=false,bool enabled=true,int fontSize=20,string icon=null){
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
            HqIcon(screen,icon,x+w-40,y+(h-22f)*.5f,22,22,enabled?White:F1Sub);
            HqText(rt,label,70,0,W-250,H,fontSize,enabled?White:F1Sub,TextAnchor.MiddleLeft,true,primary);
        }else{
            HqText(rt,label,24,0,W-48,H,fontSize,enabled?White:F1Sub,TextAnchor.MiddleCenter,true,primary);
        }
        btn.onClick.AddListener(()=>action());
        return btn;
    }
    void HqSegments(float x,float y,float w,float h,int filled,int total,Color color){
        float gap=6f,segW=(w-gap*(total-1))/Mathf.Max(1,total);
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

        // ── TOP BAR (Mobile-scaled 76px height) ──
        HqLine(0,0,W,76,F1TopBar);
        HqLine(0,76,W,2,F1Border);
        HqLine(0,0,8,76,teamColor);

        // Team badge & name
        HqLine(18,14,56,48,new Color(teamColor.r*.28f,teamColor.g*.28f,teamColor.b*.28f,.95f));
        HqLine(18,14,56,4,teamColor);
        HqText(screen,selected.code,18,16,56,44,18,White,TextAnchor.MiddleCenter,true,true);
        HqText(screen,selected.name.ToUpperInvariant(),84,8,290,34,24,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"P"+career.constructorRank(team)+"  ·  "+career.constructorPoints(team)+" PTS  ·  "+pageTitle,84,42,300,26,15,F1Sub,TextAnchor.MiddleLeft,true);

        // Balance KPI
        HqLine(394,14,1,48,F1Divider);
        HqText(screen,"BALANCE",410,8,160,22,14,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,"$"+career.balance.ToString("0.0")+"M",410,30,175,38,28,F1Teal,TextAnchor.MiddleLeft,true,true);

        // Cost Cap KPI
        HqLine(596,14,1,48,F1Divider);
        HqText(screen,"COST CAP",612,8,200,22,14,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,"$"+career.spent.ToString("0.0")+"M / 95M",612,30,210,38,22,career.spent>80?F1Amber:White,TextAnchor.MiddleLeft,true);

        // Next GP KPI
        HqLine(830,14,1,48,F1Divider);
        HqText(screen,"ROUND "+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+" / "+calendar.venues.Length+"  ·  "+career.year,846,8,340,22,14,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,ev.country.ToUpperInvariant()+" GP",846,30,340,38,25,White,TextAnchor.MiddleLeft,true,true);

        // F1M24 signature Red CONTINUE button (top-right, large mobile touch target)
        string ctaLabel=career.seasonComplete()?"NEXT SEASON":"CONTINUE";
        HqButton(ctaLabel,1204,10,308,56,()=>{
            if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}
            venue=career.round;Prepare(true);
        },true,true,22,"play");

        // Settings gear icon button (far top-right)
        var gearBg=Block(screen,1524,10,60,56,F1CardHi);
        HqLine(1523,9,62,1,F1Border);HqLine(1523,66,62,1,F1Border);
        var gearBtn=gearBg.gameObject.AddComponent<Button>();gearBtn.targetGraphic=gearBg.GetComponent<Image>();
        gearBtn.onClick.AddListener(()=>{settingsReturn=HQ;Settings();});
        HqIcon(screen,"gear",1540,24,28,28,White);

        // ── LEFT NAVIGATION SIDEBAR (Mobile-scaled 248px width, 62px rows) ──
        HqLine(0,78,248,H-78,F1Rail);
        HqLine(248,78,1,H-78,F1Border);

        string[] navIds={"HOME","CARS","DRIVERS","STAFF","FINANCE","CALENDAR","STANDINGS","ONLINE"};
        string[] navLabels={"HOME","CARS","DRIVERS","FACILITIES","FINANCES","CALENDAR","STANDINGS","ONLINE LEAGUE"};
        string[] navIcons={"home","wrench","people","gear","chart","calendar","trophy","flag"};
        Action[] navActions={HQ,Development,RenderHqDrivers,Personnel,Finance,RenderHqCalendar,Standings,()=>{onlineReturn=HQ;OpenOnlineLeague();}};

        for(int i=0;i<navIds.Length;i++){
            int idx=i;bool active=navIds[i]==activeTab;float ny=90+i*68;
            var row=Block(screen,0,ny,248,62,active?F1CardHi:new Color(0,0,0,0));
            if(active){
                HqLine(0,ny,6,62,F1Red);
                HqLine(0,ny,248,1,F1Divider);
                HqLine(0,ny+61,248,1,F1Divider);
            }
            var btn=row.gameObject.AddComponent<Button>();btn.targetGraphic=row.GetComponent<Image>();
            var cols=btn.colors;cols.highlightedColor=F1CardHi;cols.pressedColor=F1Card;btn.colors=cols;
            HqIcon(screen,navIcons[i],20,ny+18,26,26,active?F1Teal:F1Sub);
            HqText(screen,navLabels[i],58,ny,182,62,20,active?White:F1Sub,TextAnchor.MiddleLeft,true,active);
            btn.onClick.AddListener(()=>navActions[idx]());
        }

        // Bottom Sidebar utilities (large touch buttons)
        HqLine(16,646,216,1,F1Divider);
        HqButton("QUICK RACE",16,662,216,56,Venues,false,true,18,"flag");
        HqButton("SWITCH TEAM",16,730,216,56,Teams,false,true,18,"career");
        HqButton("MAIN MENU",16,798,216,56,MainMenu,false,true,18,"arrow");
        HqText(screen,"v"+Application.version,16,862,216,28,15,F1Sub,TextAnchor.MiddleCenter,true);
    }

    // ────────────────────────────── 1. HOME DASHBOARD (Mobile 2x2 Bento) ──────────────────────────────
    void RenderHqHome(){
        settingsReturn=HQ;venueReturn=HQ;creatorReturn=Teams;
        OpenHqShell("HOME","HOME");
        var selected=roster.sourceTeam(team);
        var teamColor=TeamTint(selected.color);
        var ev=calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)];

        // TOP-LEFT HERO: NEXT RACE WEEKEND (x=266..1070, y=92..476)
        HqCard(266,92,804,384,"NEXT RACE WEEKEND",F1Red,"R"+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+" / "+calendar.venues.Length);

        // Circuit graphic frame
        HqLine(284,152,232,182,F1CardSub);
        HqLine(284,152,232,3,F1Divider);
        var mapRect=Rect(screen,"HQ circuit map",298,166,204,154);
        var map=mapRect.gameObject.AddComponent<TitleCircuitGraphic>();map.color=F1Teal;map.raycastTarget=false;
        var venueData=Load<VenueData>("Tracks/"+ev.key);map.Bind(venueData.path);

        // Event typography
        HqText(screen,ev.country.ToUpperInvariant(),534,152,518,28,18,F1Red,TextAnchor.MiddleLeft,true,true);
        HqText(screen,ev.name.ToUpperInvariant(),534,180,518,74,34,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,(ev.length/1000f).ToString("0.000")+" KM  ·  "+ev.laps+" LAPS",534,258,518,30,19,F1Sub,TextAnchor.MiddleLeft,true);

        // Session schedule pills
        string[] sessions={"FP1","FP2","FP3","QUALI","RACE"};
        for(int s=0;s<sessions.Length;s++){
            float sx=534+s*104;
            HqLine(sx,298,96,36,s==4?new Color(F1Red.r*.32f,F1Red.g*.32f,F1Red.b*.32f,.92f):F1CardSub);
            HqLine(sx,298,96,3,s==4?F1Red:F1Border);
            HqText(screen,sessions[s],sx,298,96,36,16,s==4?White:F1Sub,TextAnchor.MiddleCenter,true);
        }

        // Season progress bar
        float seasonPct=(float)career.round/Mathf.Max(1,calendar.venues.Length);
        HqText(screen,"SEASON PROGRESS ("+career.round+"/"+calendar.venues.Length+")",284,346,420,26,16,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,Mathf.RoundToInt(seasonPct*100)+"%",960,346,92,26,16,F1Teal,TextAnchor.MiddleRight,true);
        HqBar(284,376,768,10,seasonPct,F1Teal);

        if(CheckpointFile.Exists(team)){
            HqButton("RESUME WEEKEND",284,398,376,62,ResumeCheckpoint,true,true,20,"play");
            HqButton("START FRESH",676,398,376,62,()=>{if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}venue=career.round;Prepare(true);},false,true,19);
        }else{
            HqButton(career.seasonComplete()?"START NEXT SEASON":"GO TO RACE WEEKEND",284,398,484,62,()=>{if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}venue=career.round;Prepare(true);},true,true,20,"play");
            HqButton("CALENDAR",784,398,268,62,RenderHqCalendar,false,true,19,"calendar");
        }

        // TOP-RIGHT: TEAM BRIEFING & INBOX (x=1086..1582, y=92..476)
        HqCard(1086,92,496,384,"TEAM BRIEFING",teamColor,"INBOX");

        HqLine(1104,154,460,148,F1CardSub);HqLine(1104,154,5,148,F1Teal);
        HqText(screen,"RACE ENGINEERING",1122,162,280,24,15,F1Teal,TextAnchor.MiddleLeft,true);
        HqText(screen,"R"+(career.round+1),1480,162,72,24,15,F1Sub,TextAnchor.MiddleRight,true);
        HqText(screen,string.IsNullOrWhiteSpace(career.news)?"Cars prepared for opening scrutineering.":career.news,1122,190,428,104,20,White,TextAnchor.UpperLeft,false);

        HqLine(1104,316,460,144,F1CardSub);HqLine(1104,316,5,144,career.job!=-1?F1Amber:F1Green);
        HqText(screen,career.job!=-1?"ACTIVE R&D PROJECT":"SPONSOR & REVENUE",1122,324,360,24,15,career.job!=-1?F1Amber:F1Green,TextAnchor.MiddleLeft,true);
        string secondMsg=career.job!=-1
            ?(Career.PARTS[career.job].ToUpperInvariant()+" upgrade due Round "+(career.due+1)+".\nSponsor: "+Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)])
            :("Sponsor: "+Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)]+" (+$"+career.sponsorIncome()+"M/race)\nLast revenue: +$"+career.lastIncome.ToString("0.0")+"M");
        if(!string.IsNullOrEmpty(status))secondMsg=status;
        HqText(screen,secondMsg,1122,354,428,98,19,White,TextAnchor.UpperLeft,false);

        // BOTTOM-LEFT: DRIVERS & MENTALITY (x=266..914, y=492..884)
        HqCard(266,492,648,392,"DRIVERS & MENTALITY",teamColor,"2026 LINEUP");
        var dOrder=career.driverOrder();
        for(int d=0;d<2;d++){
            int srcSlot=team*2+d;var drv=selected.drivers[d];
            int rank=Array.IndexOf(dOrder,srcSlot)+1;
            int pts=srcSlot<career.driverPoints.Length?career.driverPoints[srcSlot]:0;
            int morale=career.morale[d];
            float dy=552+d*162;
            var dBox=Block(screen,284,dy,612,150,F1CardSub);
            var dBtn=dBox.gameObject.AddComponent<Button>();dBtn.targetGraphic=dBox.GetComponent<Image>();
            dBtn.onClick.AddListener(RenderHqDrivers);
            HqLine(284,dy,6,150,teamColor);
            HqText(screen,"#"+drv.number,304,dy+10,104,58,42,teamColor,TextAnchor.MiddleLeft,true,true);
            HqText(screen,drv.name.ToUpperInvariant(),412,dy+10,330,36,24,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"CAR "+(d+1)+"  ·  TRAINING LVL "+career.training[d]+"/5",412,dy+46,330,24,16,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"P"+(rank>0?rank.ToString():"-"),760,dy+8,118,36,26,White,TextAnchor.MiddleRight,true,true);
            HqText(screen,pts+" PTS",760,dy+44,118,26,17,F1Teal,TextAnchor.MiddleRight,true);
            HqLine(304,dy+80,574,1,F1Divider);
            HqText(screen,"MENTALITY: "+MoraleLabel(morale)+" ("+morale+"%)",304,dy+90,370,24,16,MoraleColor(morale),TextAnchor.MiddleLeft,true);
            HqText(screen,"SETUP +"+Mathf.RoundToInt(career.setupGain(d)*100f)+"%",690,dy+90,188,24,16,F1Green,TextAnchor.MiddleRight,true);
            HqBar(304,dy+122,574,12,morale/100f,MoraleColor(morale));
        }

        // BOTTOM-RIGHT: CAR PERFORMANCE & STANDINGS (x=930..1582, y=492..884)
        HqCard(930,492,652,392,"CAR & STANDINGS",F1Teal,"PACE +"+(career.paceGain()*100f).ToString("0.00")+"%");
        for(int i=0;i<Career.PARTS.Length;i++){
            float py=554+i*62;
            HqText(screen,Career.PARTS[i].ToUpperInvariant(),948,py,190,26,17,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"L"+career.parts[i]+"/5",1160,py,96,26,16,career.job==i?F1Amber:F1Teal,TextAnchor.MiddleRight,true);
            HqSegments(948,py+30,308,16,career.parts[i],5,career.job==i?F1Amber:teamColor);
        }
        HqLine(1272,554,1,246,F1Divider);
        var cOrder=career.constructorOrder();
        int rowsToShow=Mathf.Min(5,cOrder.Length);
        for(int i=0;i<rowsToShow;i++){
            int tid=cOrder[i];var t=roster.sourceTeam(tid);var tc=TeamTint(t.color);
            bool isMe=tid==team;float ry=554+i*50;
            HqLine(1288,ry,276,42,isMe?new Color(tc.r*.38f,tc.g*.38f,tc.b*.38f,.78f):F1CardSub);
            HqLine(1288,ry,6,42,tc);
            HqText(screen,(i+1).ToString(),1298,ry,32,42,19,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true,true);
            HqText(screen,t.code,1334,ry,108,42,19,White,TextAnchor.MiddleLeft,true,isMe);
            HqText(screen,career.constructorPoints(tid)+" PTS",1444,ry,108,42,18,isMe?F1Teal:White,TextAnchor.MiddleRight,true);
        }
        HqButton("CAR DEV",948,814,308,54,Development,false,true,19,"arrow");
        HqButton("STANDINGS",1272,814,292,54,Standings,false,true,19,"arrow");
    }

    // ────────────────────────────── 2. CARS & DEVELOPMENT ──────────────────────────────
    void RenderHqDevelopment(){
        OpenHqShell("CARS","CAR DEV");
        var teamColor=TeamTint(roster.sourceTeam(team).color);
        for(int i=0;i<Career.PARTS.Length;i++){
            int k=i;float cx=266+(i%2)*666,cy=92+(i/2)*318;
            double cost=career.cost(i);bool inProgress=career.job==i;
            bool canAfford=career.balance>=cost&&career.spent+cost<=95&&career.parts[i]<5&&career.job==-1;
            HqCard(cx,cy,650,302,Career.PARTS[i].ToUpperInvariant(),inProgress?F1Amber:teamColor,inProgress?"DUE R"+(career.due+1):"SPEC "+career.parts[i]+"/5");
            HqText(screen,"CURRENT SPEC",cx+24,cy+60,260,24,16,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"LEVEL "+career.parts[i],cx+24,cy+86,280,54,42,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"UPGRADE COST",cx+360,cy+60,266,24,16,F1Sub,TextAnchor.MiddleRight,true);
            HqText(screen,"$"+cost.ToString("0.0")+"M",cx+360,cy+86,266,54,38,canAfford?F1Teal:F1Amber,TextAnchor.MiddleRight,true,true);
            HqSegments(cx+24,cy+164,602,22,career.parts[i],5,inProgress?F1Amber:teamColor);
            string devBtn=career.parts[i]>=5?"MAX SPECIFICATION":inProgress?"IN PRODUCTION":career.job!=-1?"DESIGN SLOT BUSY":canAfford?"COMMISSION DESIGN":"INSUFFICIENT FUNDS";
            HqButton(devBtn,cx+24,cy+216,602,64,()=>{if(career.design(k))Save();Development();},canAfford,canAfford,20,canAfford?"play":null);
        }
        HqCard(266,732,1316,152,"DESIGN OFFICE",F1Teal,"PACE +"+(career.paceGain()*100f).ToString("0.00")+"%");
        HqText(screen,career.news,290,790,1268,42,22,White,TextAnchor.MiddleLeft,false);
        HqText(screen,"Design Centre Level "+career.facilities[0]+"/5 controls lead time. One upgrade slot at a time.",290,836,1268,32,17,F1Sub,TextAnchor.MiddleLeft,false);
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
            float cx=266+d*666;
            HqCard(cx,92,650,792,"CAR "+(d+1)+"  ·  "+drv.name.ToUpperInvariant(),teamColor,"#"+drv.number);

            HqLine(cx+24,154,602,132,F1CardSub);
            HqLine(cx+24,154,6,132,teamColor);
            HqText(screen,"#"+drv.number,cx+44,166,144,98,66,teamColor,TextAnchor.MiddleLeft,true,true);
            HqText(screen,drv.name.ToUpperInvariant(),cx+194,168,418,46,32,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,selected.name.ToUpperInvariant()+"  ·  "+selected.code,cx+194,218,418,30,18,F1Sub,TextAnchor.MiddleLeft,true);

            // Key stats row
            HqLine(cx+24,304,190,108,F1CardSub);
            HqText(screen,"STANDING",cx+36,314,166,24,15,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"P"+(rank>0?rank.ToString():"-"),cx+36,342,166,54,38,White,TextAnchor.MiddleLeft,true,true);

            HqLine(cx+230,304,190,108,F1CardSub);
            HqText(screen,"POINTS",cx+242,314,166,24,15,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,pts.ToString(),cx+242,342,166,54,38,F1Teal,TextAnchor.MiddleLeft,true,true);

            HqLine(cx+436,304,190,108,F1CardSub);
            HqText(screen,"LAST RACE",cx+448,314,166,24,15,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,lastPos>0?"P"+lastPos:"—",cx+448,342,166,54,38,White,TextAnchor.MiddleLeft,true,true);

            // Mentality / Morale
            HqText(screen,"MENTALITY",cx+24,440,260,28,18,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,MoraleLabel(morale)+" ("+morale+"%)",cx+280,440,346,28,18,MoraleColor(morale),TextAnchor.MiddleRight,true);
            HqBar(cx+24,474,602,18,morale/100f,MoraleColor(morale));

            // Training level
            HqText(screen,"COACHING LEVEL",cx+24,522,280,28,18,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"LVL "+career.training[d]+" / 5",cx+320,522,306,28,18,F1Teal,TextAnchor.MiddleRight,true);
            HqSegments(cx+24,558,602,22,career.training[d],5,teamColor);

            // Setup Confidence bonus
            HqLine(cx+24,612,602,94,F1CardSub);
            HqText(screen,"SETUP CONFIDENCE BONUS",cx+42,624,566,26,16,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"+"+Mathf.RoundToInt(career.setupGain(d)*100f)+"% WEEKEND FEEDBACK",cx+42,654,566,38,26,F1Green,TextAnchor.MiddleLeft,true,true);

            bool canCoach=career.training[d]<5&&career.balance>=1.5&&career.spent+1.5<=95;
            HqButton(career.training[d]>=5?"TRAINING MAXED":"COACH DRIVER ($1.5M · +8 MORALE)",cx+24,790,602,68,()=>{if(career.coach(k))Save();RenderHqDrivers();},canCoach,canCoach,19,canCoach?"play":null);
        }
    }

    // ────────────────────────────── 4. STAFF & FACILITIES ──────────────────────────────
    void RenderHqPersonnel(){
        OpenHqShell("STAFF","FACILITIES");
        var teamColor=TeamTint(roster.sourceTeam(team).color);
        for(int i=0;i<3;i++){
            int k=i;float cx=266+i*444;
            double cost=career.facilityCost(i);
            bool canAfford=career.balance>=cost&&career.spent+cost<=95&&career.facilities[i]<5;
            HqCard(cx,92,428,376,Career.FACILITIES[i].ToUpperInvariant(),teamColor,"L"+career.facilities[i]+"/5");
            HqText(screen,"LVL "+career.facilities[i],cx+22,158,190,52,38,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"$"+cost.ToString("0.0")+"M",cx+210,164,196,44,30,canAfford?F1Teal:F1Amber,TextAnchor.MiddleRight,true,true);
            HqSegments(cx+22,232,384,20,career.facilities[i],5,teamColor);
            string desc=i==0?"Reduces car part design lead time between rounds.":i==1?"Increases setup confidence gain each weekend.":"Improves pit stop execution and consistency.";
            HqText(screen,desc,cx+22,270,384,92,18,F1Sub,TextAnchor.UpperLeft,false);
            HqButton(career.facilities[i]>=5?"MAX LEVEL":canAfford?"UPGRADE FACILITY":"INSUFFICIENT FUNDS",cx+22,386,384,62,()=>{if(career.upgrade(k))Save();Personnel();},canAfford,canAfford,18);
        }
        double staffCost=2+career.staff*1.5;
        bool canHire=career.staff<5&&career.balance>=staffCost&&career.spent+staffCost<=95;
        HqCard(266,488,1316,396,"ENGINEERING DEPARTMENT",F1Red,"LVL "+career.staff+" / 5");
        HqText(screen,"ENGINEERING GROUP LEVEL "+career.staff,294,558,680,54,36,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"COST: $"+staffCost.ToString("0.0")+"M",980,564,572,44,28,canHire?F1Teal:F1Amber,TextAnchor.MiddleRight,true,true);
        HqSegments(294,634,1260,24,career.staff,5,F1Red);
        HqText(screen,"Expanding the engineering team directly boosts practice setup feedback and weekend execution across both cars.",294,682,1260,72,21,F1Sub,TextAnchor.UpperLeft,false);
        HqButton(career.staff>=5?"ENGINEERING MAXED":"EXPAND STAFF ($"+staffCost.ToString("0.0")+"M)",294,788,610,68,()=>{if(career.hire())Save();Personnel();},canHire,canHire,20,canHire?"play":null);
        HqButton("DRIVER COACHING",934,788,620,68,RenderHqDrivers,false,true,20,"arrow");
    }

    // ────────────────────────────── 5. FINANCES & COST CAP ──────────────────────────────
    void RenderHqFinance(){
        OpenHqShell("FINANCE","FINANCES");
        HqCard(266,92,428,186,"AVAILABLE BALANCE",F1Teal);
        HqText(screen,"$"+career.balance.ToString("0.0")+"M",290,154,380,66,46,F1Teal,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"LAST RACE: +$"+career.lastIncome.ToString("0.0")+"M",290,228,380,30,17,F1Sub,TextAnchor.MiddleLeft,true);

        HqCard(710,92,428,186,"COST CAP",career.spent>80?F1Amber:F1Green,"$95M MAX");
        HqText(screen,"$"+career.spent.ToString("0.0")+"M",734,150,380,56,40,White,TextAnchor.MiddleLeft,true,true);
        HqBar(734,214,380,14,(float)(career.spent/95.0),career.spent>80?F1Amber:F1Green);
        HqText(screen,"$"+Math.Max(0,95.0-career.spent).ToString("0.0")+"M REMAINING",734,236,380,26,16,F1Sub,TextAnchor.MiddleLeft,true);

        HqCard(1154,92,428,186,"ACTIVE SPONSOR",F1Red);
        HqText(screen,Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)].ToUpperInvariant(),1178,154,380,56,26,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"+$"+career.sponsorIncome()+".0M PER RACE",1178,224,380,30,17,F1Green,TextAnchor.MiddleLeft,true);

        HqCard(266,296,1316,588,"COMMERCIAL PARTNERSHIPS",F1Red,career.round==0?"OPEN":"LOCKED");
        int[] payouts={0,2,3,5};
        string[] terms={"","Guaranteed +$2.0M per race weekend with no points target.","Guaranteed +$3.0M per race weekend for steady team growth.","+$5.0M per race (-$2.0M penalty if team scores under 12 pts)."};
        for(int i=1;i<Career.SPONSORS.Length;i++){
            int j=i;float ry=362+(i-1)*168;bool active=career.sponsor==i;
            bool canSign=career.sponsor==0&&career.round==0&&!career.seasonComplete();
            HqLine(290,ry,1268,148,active?F1CardHi:F1CardSub);
            HqLine(290,ry,6,148,active?F1Teal:F1Border);
            HqText(screen,Career.SPONSORS[i].ToUpperInvariant(),318,ry+16,580,40,26,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,"+$"+payouts[i]+".0M / RACE",910,ry+16,240,40,26,F1Teal,TextAnchor.MiddleRight,true,true);
            HqText(screen,terms[i],318,ry+66,830,66,19,F1Sub,TextAnchor.UpperLeft,false);
            HqButton(active?"ACTIVE":canSign?"SIGN CONTRACT":"UNAVAILABLE",1184,ry+42,350,64,()=>{if(career.sign(j))Save();Finance();},canSign,canSign,19);
        }
    }

    // ────────────────────────────── 6. SEASON CALENDAR ──────────────────────────────
    void RenderHqCalendar(){
        OpenHqShell("CALENDAR","CALENDAR");
        HqCard(266,92,1316,792,career.year+" CHAMPIONSHIP CALENDAR",F1Red,calendar.venues.Length+" ROUNDS");
        int cols=5;
        for(int i=0;i<calendar.venues.Length;i++){
            var ev=calendar.venues[i];
            int c=i%cols,r=i/cols;
            float cx=284+c*258,cy=152+r*144;
            bool done=i<career.round,next=i==career.round;
            HqLine(cx-1,cy-1,248,136,next?F1Red:F1Border);
            HqLine(cx,cy,246,134,next?F1CardHi:F1CardSub);
            HqLine(cx,cy,246,5,done?F1Green:next?F1Red:F1Divider);
            HqText(screen,"R"+(i+1).ToString("00"),cx+10,cy+10,64,24,17,next?F1Red:done?F1Green:F1Sub,TextAnchor.MiddleLeft,true,true);
            HqText(screen,done?"DONE":next?"NEXT":"OPEN",cx+114,cy+10,120,24,14,done?F1Green:next?F1Teal:F1Sub,TextAnchor.MiddleRight,true);
            HqText(screen,ev.country.ToUpperInvariant(),cx+10,cy+38,226,32,21,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,ev.name,cx+10,cy+72,226,30,15,F1Sub,TextAnchor.MiddleLeft,false);
            HqText(screen,ev.laps+" LAPS · "+(ev.length/1000f).ToString("0.0")+" KM",cx+10,cy+102,226,24,15,White,TextAnchor.MiddleLeft,true);
        }
    }

    // ────────────────────────────── 7. STANDINGS (DRIVERS / CONSTRUCTORS) ──────────────────────────────
    void RenderHqStandings(){
        OpenHqShell("STANDINGS","STANDINGS");
        HqButton("DRIVERS CHAMPIONSHIP",266,90,340,54,()=>{standingsConstructors=false;RenderHqStandings();},!standingsConstructors,true,19);
        HqButton("CONSTRUCTORS CHAMPIONSHIP",620,90,360,54,()=>{standingsConstructors=true;RenderHqStandings();},standingsConstructors,true,19);

        if(!standingsConstructors){
            var a=career.driverOrder();
            HqCard(266,156,1316,728,career.year+" DRIVERS STANDINGS",F1Red,"R"+career.round+" / "+calendar.venues.Length);
            for(int i=0;i<a.Length;i++){
                int id=a[i];int col=i/12,row=i%12;
                float rx=284+col*646,ry=214+row*55;
                bool isPlayer=id/2==team;
                var tColor=TeamTint(roster.sourceTeam(id/2).color);
                HqLine(rx,ry,632,48,isPlayer?new Color(tColor.r*.38f,tColor.g*.38f,tColor.b*.38f,.76f):(row%2==0?F1CardSub:F1Card));
                HqLine(rx,ry,6,48,tColor);
                HqText(screen,(i+1).ToString("00"),rx+16,ry,48,48,21,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true,true);
                HqText(screen,roster.sourceDriver(id).name.ToUpperInvariant(),rx+72,ry,304,48,20,White,TextAnchor.MiddleLeft,isPlayer,isPlayer);
                HqText(screen,roster.sourceTeam(id/2).code,rx+382,ry,84,48,17,F1Sub,TextAnchor.MiddleCenter,true);
                HqText(screen,career.driverPoints[id]+" PTS",rx+472,ry,144,48,21,isPlayer?F1Teal:White,TextAnchor.MiddleRight,true,true);
            }
        }else{
            var cOrder=career.constructorOrder();
            HqCard(266,156,1316,728,career.year+" CONSTRUCTORS STANDINGS",F1Red,"R"+career.round+" / "+calendar.venues.Length);
            for(int i=0;i<cOrder.Length;i++){
                int tid=cOrder[i];var t=roster.sourceTeam(tid);var tc=TeamTint(t.color);
                bool isMe=tid==team;float ry=214+i*55;
                HqLine(288,ry,1272,48,isMe?new Color(tc.r*.38f,tc.g*.38f,tc.b*.38f,.78f):(i%2==0?F1CardSub:F1Card));
                HqLine(288,ry,6,48,tc);
                HqText(screen,(i+1).ToString("00"),306,ry,54,48,22,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true,true);
                HqText(screen,t.name.ToUpperInvariant(),374,ry,430,48,22,White,TextAnchor.MiddleLeft,true,isMe);
                HqText(screen,t.drivers[0].name+"  /  "+t.drivers[1].name,816,ry,460,48,18,F1Sub,TextAnchor.MiddleLeft,false);
                HqText(screen,career.constructorPoints(tid)+" PTS",1290,ry,250,48,23,isMe?F1Teal:White,TextAnchor.MiddleRight,true,true);
            }
        }
    }
}
}
