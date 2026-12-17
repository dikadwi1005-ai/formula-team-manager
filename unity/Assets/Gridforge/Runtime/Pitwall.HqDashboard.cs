using System;
using System.Linq;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    static readonly Color F1Bg=new Color(.043f,.055f,.078f,1f);
    static readonly Color F1Bar=new Color(.067f,.082f,.118f,.98f);
    static readonly Color F1Rail=new Color(.058f,.072f,.104f,.98f);
    static readonly Color F1Card=new Color(.082f,.102f,.145f,.96f);
    static readonly Color F1CardHi=new Color(.110f,.137f,.192f,.98f);
    static readonly Color F1Border=new Color(.17f,.21f,.29f,.85f);
    static readonly Color F1Red=new Color(.88f,.09f,.13f,1f);
    static readonly Color F1Green=new Color(.18f,.80f,.52f,1f);
    static readonly Color F1Amber=new Color(.96f,.72f,.20f,1f);
    static readonly Color F1Sub=new Color(.58f,.66f,.76f,1f);

    Text HqText(Transform parent,string value,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool bold=false){
        var t=Label(parent,value,x,y,w,h,size,color,align);
        if(bold&&menuBold)t.font=menuBold;else if(menuFont)t.font=menuFont;
        return t;
    }
    RectTransform HqCard(float x,float y,float w,float h,string header=null,Color? accent=null){
        Block(screen,x-1,y-1,w+2,h+2,F1Border).GetComponent<Image>().raycastTarget=false;
        var card=Block(screen,x,y,w,h,F1Card);
        card.GetComponent<Image>().raycastTarget=false;
        if(!string.IsNullOrEmpty(header)){
            Block(screen,x,y,w,40,F1Bar).GetComponent<Image>().raycastTarget=false;
            Block(screen,x,y,4,40,accent??F1Red).GetComponent<Image>().raycastTarget=false;
            Block(screen,x,y+40,w,1,F1Border).GetComponent<Image>().raycastTarget=false;
            HqText(screen,header,x+16,y,w-24,40,17,White,TextAnchor.MiddleLeft,true);
        }
        return card;
    }
    Button HqButton(string label,float x,float y,float w,float h,Action action,bool primary=false,bool enabled=true,int fontSize=19){
        var bgCol=primary?F1Red:F1CardHi;
        if(!enabled)bgCol=new Color(.10f,.12f,.16f,.75f);
        if(!primary)Block(screen,x-1,y-1,w+2,h+2,F1Border).GetComponent<Image>().raycastTarget=false;
        var rt=Block(screen,x,y,w,h,bgCol);
        var btn=rt.gameObject.AddComponent<Button>();
        btn.targetGraphic=rt.GetComponent<Image>();
        btn.interactable=enabled;
        var colors=btn.colors;
        colors.highlightedColor=primary?new Color(1f,.22f,.25f,1f):new Color(.20f,.25f,.34f,1f);
        colors.pressedColor=primary?new Color(.68f,.06f,.10f,1f):new Color(.14f,.18f,.25f,1f);
        colors.disabledColor=new Color(.5f,.5f,.55f,.7f);
        btn.colors=colors;
        HqText(rt,label,24,0,W-48,H,fontSize,enabled?White:F1Sub,TextAnchor.MiddleCenter,true);
        btn.onClick.AddListener(()=>action());
        return btn;
    }
    void HqBar(float x,float y,float w,float h,float frac,Color fill){
        Block(screen,x,y,w,h,new Color(.14f,.18f,.25f,1f)).GetComponent<Image>().raycastTarget=false;
        float fw=Mathf.Clamp01(frac)*w;
        if(fw>1f)Block(screen,x,y,fw,h,fill).GetComponent<Image>().raycastTarget=false;
    }
    void OpenHqShell(string activeTab,string pageTitle){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"HQ_"+activeTab,0,0,W,H);
        Block(screen,0,0,W,H,F1Bg).GetComponent<Image>().raycastTarget=false;
        ThemedBackdrop();

        var selected=roster.sourceTeam(team);
        var teamColor=TeamTint(selected.color);
        var ev=calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)];

        // Top Broadcast Header Bar (F1M24 style)
        Block(screen,0,0,W,70,F1Bar).GetComponent<Image>().raycastTarget=false;
        Block(screen,0,70,W,2,F1Border).GetComponent<Image>().raycastTarget=false;
        Block(screen,0,0,6,70,teamColor).GetComponent<Image>().raycastTarget=false;
        HqText(screen,selected.name.ToUpperInvariant(),22,8,340,32,24,White,TextAnchor.MiddleLeft,true);
        HqText(screen,career.year+" SEASON  ·  CONSTRUCTORS P"+career.constructorRank(team)+" ("+career.constructorPoints(team)+" PTS)",22,40,380,22,14,F1Sub,TextAnchor.MiddleLeft,false);

        // Center-left page title divider
        Block(screen,410,16,1,38,F1Border).GetComponent<Image>().raycastTarget=false;
        HqText(screen,pageTitle,428,12,300,46,21,White,TextAnchor.MiddleLeft,true);

        // Top-right KPIs: Budget + Next Event + Primary Continue CTA
        Block(screen,748,16,1,38,F1Border).GetComponent<Image>().raycastTarget=false;
        HqText(screen,"BALANCE",764,10,150,20,12,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,"$"+career.balance.ToString("0.0")+"M",764,30,170,30,22,F1Green,TextAnchor.MiddleLeft,true);

        Block(screen,936,16,1,38,F1Border).GetComponent<Image>().raycastTarget=false;
        HqText(screen,"ROUND "+(career.seasonComplete()?calendar.venues.Length:career.round+1)+" / "+calendar.venues.Length,952,10,330,20,12,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,ev.country.ToUpperInvariant()+" GP",952,30,330,30,21,White,TextAnchor.MiddleLeft,true);

        string ctaLabel=career.seasonComplete()?"NEXT SEASON  ›":"RACE WEEKEND  ›";
        HqButton(ctaLabel,1300,12,280,46,()=>{
            if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}
            venue=career.round;Prepare(true);
        },true,true,19);

        // Left Navigation Rail (x=0..226, y=72..900)
        Block(screen,0,72,226,H-72,F1Rail).GetComponent<Image>().raycastTarget=false;
        Block(screen,226,72,1,H-72,F1Border).GetComponent<Image>().raycastTarget=false;

        string[] navIds={"HOME","CAR","STAFF","FINANCE","STANDINGS","TEAMS","QUICK"};
        string[] navLabels={"HOME","CAR DEV","STAFF & FAC","FINANCES","STANDINGS","SWITCH TEAM","QUICK RACE"};
        Action[] navActions={HQ,Development,Personnel,Finance,Standings,Teams,Venues};
        for(int i=0;i<navIds.Length;i++){
            int idx=i;bool active=navIds[i]==activeTab;float ny=92+i*62;
            var row=Block(screen,0,ny,226,54,active?F1CardHi:new Color(0,0,0,0));
            if(active)Block(screen,0,ny,4,54,F1Red).GetComponent<Image>().raycastTarget=false;
            var btn=row.gameObject.AddComponent<Button>();btn.targetGraphic=row.GetComponent<Image>();
            var cols=btn.colors;cols.highlightedColor=F1CardHi;cols.pressedColor=F1Card;btn.colors=cols;
            HqText(row,navLabels[i],150,0,W-200,H,18,active?White:F1Sub,TextAnchor.MiddleLeft,active);
            btn.onClick.AddListener(()=>navActions[idx]());
        }

        // Bottom of Left Rail: Settings & Main Menu
        Block(screen,16,748,194,1,F1Border).GetComponent<Image>().raycastTarget=false;
        HqButton("SETTINGS",16,766,194,46,()=>{settingsReturn=HQ;Settings();},false,true,16);
        HqButton("MAIN MENU",16,824,194,46,MainMenu,false,true,16);
    }

    void RenderHqHome(){
        settingsReturn=HQ;venueReturn=HQ;creatorReturn=Teams;
        OpenHqShell("HOME","TEAM HEADQUARTERS");
        var selected=roster.sourceTeam(team);
        var teamColor=TeamTint(selected.color);
        var ev=calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)];

        // 1. Hero Next Event Card (x=248..1056, y=92..460)
        HqCard(248,92,808,368,"NEXT RACE WEEKEND",F1Red);
        var mapRect=Rect(screen,"HQ circuit map",272,152,220,165);
        var map=mapRect.gameObject.AddComponent<TitleCircuitGraphic>();map.color=White;map.raycastTarget=false;
        var venueData=Load<VenueData>("Tracks/"+ev.key);map.Bind(venueData.path);

        HqText(screen,"ROUND "+(career.seasonComplete()?calendar.venues.Length:career.round+1).ToString("00")+"  /  "+calendar.venues.Length,516,150,516,28,16,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,ev.name.ToUpperInvariant(),516,178,516,64,30,White,TextAnchor.MiddleLeft,true);
        HqText(screen,ev.location+"  ·  "+ev.country.ToUpperInvariant(),516,244,516,30,19,F1Sub,TextAnchor.MiddleLeft,false);
        HqText(screen,(ev.length/1000f).ToString("0.000")+" KM   |   "+ev.laps+" LAPS",516,278,516,30,18,White,TextAnchor.MiddleLeft,true);

        float seasonPct=(float)career.round/Mathf.Max(1,calendar.venues.Length);
        HqText(screen,"SEASON PROGRESS",272,334,260,22,13,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,Mathf.RoundToInt(seasonPct*100)+"%",960,334,72,22,13,White,TextAnchor.MiddleRight,true);
        HqBar(272,360,760,10,seasonPct,F1Red);

        if(CheckpointFile.Exists(team)){
            HqButton("RESUME SAVED WEEKEND  ›",272,388,370,52,ResumeCheckpoint,true,true,18);
            HqButton("START FRESH WEEKEND",662,388,370,52,()=>{if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}venue=career.round;Prepare(true);},false,true,17);
        }else{
            HqButton(career.seasonComplete()?"START NEXT SEASON  ›":"GO TO RACE WEEKEND  ›",272,388,470,52,()=>{if(career.seasonComplete()){if(career.nextSeason())Save();venue=0;HQ();return;}venue=career.round;Prepare(true);},true,true,19);
            HqButton("QUICK RACE",762,388,270,52,Venues,false,true,17);
        }

        // 2. Team Principal News / Inbox Card (x=1076..1576, y=92..460)
        HqCard(1076,92,500,368,"TEAM BRIEFING & INBOX",teamColor);
        HqText(screen,"LATEST UPDATE",1098,148,456,22,13,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,string.IsNullOrWhiteSpace(career.news)?"Team is preparing for the upcoming race weekend.":career.news,1098,176,456,112,20,White,TextAnchor.UpperLeft,false);
        Block(screen,1098,302,456,1,F1Border).GetComponent<Image>().raycastTarget=false;
        HqText(screen,"ACTIVE SPONSOR",1098,314,220,22,13,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)],1098,338,456,30,19,White,TextAnchor.MiddleLeft,true);
        if(!string.IsNullOrEmpty(status))HqText(screen,status,1098,378,456,66,15,F1Amber,TextAnchor.UpperLeft,false);
        else HqText(screen,"SPENT THIS SEASON: $"+career.spent.ToString("0.0")+"M",1098,388,456,26,15,F1Sub,TextAnchor.MiddleLeft,false);

        // 3. Drivers Card (x=248..1056, y=480..872)
        HqCard(248,480,808,392,"DRIVER LINEUP",teamColor);
        var order=career.driverOrder();
        for(int d=0;d<2;d++){
            int srcSlot=team*2+d;var drv=selected.drivers[d];
            int rank=Array.IndexOf(order,srcSlot)+1;int pts=srcSlot<career.driverPoints.Length?career.driverPoints[srcSlot]:0;
            float cx=272+d*392;
            Block(screen,cx,540,368,308,F1Bar).GetComponent<Image>().raycastTarget=false;
            Block(screen,cx,540,368,5,teamColor).GetComponent<Image>().raycastTarget=false;
            HqText(screen,"#"+drv.number,cx+18,560,120,64,44,teamColor,TextAnchor.MiddleLeft,true);
            HqText(screen,"P"+(rank>0?rank.ToString():"-"),cx+240,564,110,40,26,White,TextAnchor.MiddleRight,true);
            HqText(screen,drv.name.ToUpperInvariant(),cx+18,632,332,42,24,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"CAR "+(d+1)+"  ·  "+selected.code,cx+18,674,332,26,15,F1Sub,TextAnchor.MiddleLeft,false);
            Block(screen,cx+18,714,332,1,F1Border).GetComponent<Image>().raycastTarget=false;
            HqText(screen,"CHAMPIONSHIP POINTS",cx+18,728,220,24,13,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,pts+" PTS",cx+238,724,112,32,22,White,TextAnchor.MiddleRight,true);
            HqText(screen,"SETUP BONUS",cx+18,770,220,24,13,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"+"+Mathf.RoundToInt(career.setupGain(d)*100f)+"%",cx+238,766,112,32,20,F1Green,TextAnchor.MiddleRight,true);
        }

        // 4. Car & Operations Overview Card (x=1076..1576, y=480..872)
        HqCard(1076,480,500,392,"CAR & OPERATIONS",F1Red);
        for(int i=0;i<Career.PARTS.Length;i++){
            float py=538+i*48;
            HqText(screen,Career.PARTS[i].ToUpperInvariant(),1098,py,220,24,15,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"LVL "+career.parts[i],1440,py,114,24,15,F1Sub,TextAnchor.MiddleRight,true);
            HqBar(1098,py+26,456,8,career.parts[i]/5f,teamColor);
        }
        HqText(screen,"ENGINEERING STAFF: LVL "+career.staff,1098,742,456,28,16,White,TextAnchor.MiddleLeft,true);
        HqButton("OPEN CAR DEV",1098,796,220,52,Development,false,true,16);
        HqButton("STAFF & FAC",1334,796,220,52,Personnel,false,true,16);
    }

    void RenderHqDevelopment(){
        OpenHqShell("CAR","CAR DEVELOPMENT");
        var teamColor=TeamTint(roster.sourceTeam(team).color);
        for(int i=0;i<Career.PARTS.Length;i++){
            int k=i;float cx=248+(i%2)*674,cy=96+(i/2)*320;
            HqCard(cx,cy,650,296,Career.PARTS[i].ToUpperInvariant(),teamColor);
            double cost=career.cost(i);bool canAfford=career.balance>=cost&&career.parts[i]<5&&career.job==-1;
            HqText(screen,"CURRENT SPEC",cx+24,cy+62,240,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,"LEVEL "+career.parts[i]+" / 5",cx+24,cy+88,300,52,38,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"UPGRADE COST",cx+380,cy+62,246,24,14,F1Sub,TextAnchor.MiddleRight,true);
            HqText(screen,"$"+cost.ToString("0.0")+"M",cx+380,cy+88,246,52,34,canAfford?F1Green:F1Amber,TextAnchor.MiddleRight,true);
            HqBar(cx+24,cy+164,602,14,career.parts[i]/5f,teamColor);
            string devBtn=career.parts[i]>=5?"MAX SPEC":career.job==i?"IN DEVELOPMENT":career.job!=-1?"SLOT BUSY":canAfford?"COMMISSION UPGRADE":"INSUFFICIENT FUNDS";
            HqButton(devBtn,cx+24,cy+206,602,62,()=>{if(career.design(k))Save();Development();},canAfford,canAfford,19);
        }
        HqCard(248,744,1324,126,"ENGINEERING REPORT",F1Border);
        HqText(screen,career.news,272,796,1276,58,19,F1Sub,TextAnchor.MiddleLeft,false);
    }

    void RenderHqPersonnel(){
        OpenHqShell("STAFF","STAFF & FACILITIES");
        var teamColor=TeamTint(roster.sourceTeam(team).color);
        for(int i=0;i<3;i++){
            int k=i;float cx=248+i*448;
            HqCard(cx,96,428,320,Career.FACILITIES[i].ToUpperInvariant(),teamColor);
            double cost=career.facilityCost(i);bool canAfford=career.balance>=cost&&career.facilities[i]<5;
            HqText(screen,"LEVEL "+career.facilities[i]+" / 5",cx+22,162,200,48,34,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"$"+cost.ToString("0.0")+"M",cx+220,168,186,40,26,canAfford?F1Green:F1Amber,TextAnchor.MiddleRight,true);
            HqBar(cx+22,232,384,12,career.facilities[i]/5f,teamColor);
            HqButton(career.facilities[i]>=5?"MAX LEVEL":canAfford?"UPGRADE FACILITY":"INSUFFICIENT FUNDS",cx+22,332,384,58,()=>{if(career.upgrade(k))Save();Personnel();},canAfford,canAfford,17);
        }
        HqCard(248,440,650,428,"ENGINEERING DEPARTMENT",F1Red);
        HqText(screen,"STAFF LEVEL "+career.staff+" / 5",272,516,400,52,36,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"Improves car development pace and race-day execution.",272,578,600,60,18,F1Sub,TextAnchor.UpperLeft,false);
        HqBar(272,664,602,14,career.staff/5f,F1Red);
        HqButton("UPGRADE ENGINEERING STAFF",272,772,602,64,()=>{if(career.hire())Save();Personnel();},true,career.staff<5,19);

        HqCard(922,440,650,428,"DRIVER COACHING",teamColor);
        for(int d=0;d<2;d++){
            int k=d;var drv=roster.slotDriver(roster.playerSlot(d));float dy=512+d*170;
            Block(screen,946,dy,602,148,F1Bar).GetComponent<Image>().raycastTarget=false;
            Block(screen,946,dy,5,148,teamColor).GetComponent<Image>().raycastTarget=false;
            HqText(screen,drv.name.ToUpperInvariant()+"  #"+drv.number,968,dy+16,360,36,22,White,TextAnchor.MiddleLeft,true);
            HqText(screen,"SETUP BONUS +"+Mathf.RoundToInt(career.setupGain(d)*100f)+"%",968,dy+54,360,26,15,F1Green,TextAnchor.MiddleLeft,false);
            HqButton("COACH DRIVER",968,dy+88,558,46,()=>{if(career.coach(k))Save();Personnel();},false,true,17);
        }
    }

    void RenderHqFinance(){
        OpenHqShell("FINANCE","FINANCES & SPONSORS");
        HqCard(248,96,428,150,"AVAILABLE BUDGET",F1Green);
        HqText(screen,"$"+career.balance.ToString("0.0")+"M",272,158,380,64,42,F1Green,TextAnchor.MiddleLeft,true);

        HqCard(696,96,428,150,"SEASON SPENDING",F1Amber);
        HqText(screen,"$"+career.spent.ToString("0.0")+"M",720,158,380,64,42,White,TextAnchor.MiddleLeft,true);

        HqCard(1144,96,428,150,"TITLE SPONSOR",F1Red);
        HqText(screen,Career.SPONSORS[Mathf.Clamp(career.sponsor,0,Career.SPONSORS.Length-1)].ToUpperInvariant(),1168,162,380,54,26,White,TextAnchor.MiddleLeft,true);

        HqCard(248,270,1324,598,"COMMERCIAL PARTNERSHIPS",F1Red);
        for(int i=1;i<Career.SPONSORS.Length;i++){
            int j=i;float ry=334+(i-1)*126;bool active=career.sponsor==i;
            Block(screen,272,ry,1276,104,active?F1CardHi:F1Bar).GetComponent<Image>().raycastTarget=false;
            if(active)Block(screen,272,ry,5,104,F1Green).GetComponent<Image>().raycastTarget=false;
            HqText(screen,Career.SPONSORS[i].ToUpperInvariant(),300,ry+18,740,40,26,White,TextAnchor.MiddleLeft,true);
            HqText(screen,active?"CURRENT ACTIVE SPONSORSHIP":"AVAILABLE COMMERCIAL CONTRACT",300,ry+58,740,28,15,active?F1Green:F1Sub,TextAnchor.MiddleLeft,false);
            HqButton(active?"ACTIVE":"SIGN CONTRACT",1180,ry+22,340,60,()=>{if(career.sign(j))Save();Finance();},!active,!active,18);
        }
    }

    void RenderHqStandings(){
        OpenHqShell("STANDINGS","DRIVERS CHAMPIONSHIP");
        var a=career.driverOrder();
        HqCard(248,96,1324,774,career.year+" DRIVERS STANDINGS  ·  AFTER ROUND "+career.round,F1Red);
        for(int i=0;i<a.Length;i++){
            int id=a[i];int col=i/12,row=i%12;
            float rx=272+col*648,ry=154+row*58;
            bool isPlayer=id/2==team;
            var tColor=TeamTint(roster.sourceTeam(id/2).color);
            Block(screen,rx,ry,628,50,isPlayer?new Color(tColor.r*.35f,tColor.g*.35f,tColor.b*.35f,.55f):(row%2==0?F1Bar:F1Card)).GetComponent<Image>().raycastTarget=false;
            Block(screen,rx,ry,5,50,tColor).GetComponent<Image>().raycastTarget=false;
            HqText(screen,(i+1).ToString("00"),rx+16,ry,48,50,20,i<3?F1Amber:F1Sub,TextAnchor.MiddleCenter,true);
            HqText(screen,roster.sourceDriver(id).name.ToUpperInvariant(),rx+74,ry,300,50,20,White,TextAnchor.MiddleLeft,isPlayer);
            HqText(screen,roster.sourceTeam(id/2).code,rx+380,ry,90,50,15,F1Sub,TextAnchor.MiddleCenter,true);
            HqText(screen,career.driverPoints[id]+" PTS",rx+476,ry,134,50,20,White,TextAnchor.MiddleRight,true);
        }
    }
}
}
