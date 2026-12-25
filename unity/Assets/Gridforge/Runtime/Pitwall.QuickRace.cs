using System;
using System.Linq;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    int quickRacePage;
    string cachedPreviewKey="";
    Track cachedPreviewTrack;

    Track GetPreviewTrack(string key){
        if(cachedPreviewTrack!=null&&cachedPreviewKey==key)return cachedPreviewTrack;
        cachedPreviewKey=key;
        cachedPreviewTrack=new Track(key,Load<VenueData>("Tracks/"+key),tuning.bahrainLine);
        return cachedPreviewTrack;
    }

    static void AnalyzeTrackTelemetry(Track t,out int drsZones,out int corners,out float topKmh,out float estLapSec,out float pitLossSec,out float downforce,out float tyreWear,out float overtaking){
        drsZones=0;corners=0;topKmh=0;estLapSec=0;
        bool inDrs=false;int drsSamples=0;int lastCorner=-10;
        const int samples=240;
        float ds=t.length/samples;
        float[] sp=new float[samples];
        for(int i=0;i<samples;i++){
            float d=i*ds;
            float v=Mathf.Max(18f,t.speed(d));
            sp[i]=v;
            if(v*3.6f>topKmh)topKmh=v*3.6f;
            estLapSec+=ds/v;
            bool isDrs=t.key!="monaco"&&t.straight(d);
            if(isDrs){drsSamples++;if(!inDrs){drsZones++;inDrs=true;}}else inDrs=false;
        }
        estLapSec+=2.2f;
        for(int i=0;i<samples;i++){
            if(sp[i]<52f&&sp[i]<=sp[(i+samples-2)%samples]&&sp[i]<=sp[(i+2)%samples]&&i-lastCorner>=10){
                corners++;lastCorner=i;
            }
        }
        corners=Mathf.Clamp(corners,8,24);
        drsZones=t.key=="monaco"?1:Mathf.Clamp(drsZones,1,4);
        pitLossSec=Mathf.Max(14f,t.PitTransitSeconds(0,t.pitSpan)-t.pitSpan/57f+3f);
        float fastFrac=t.speedProfile.Count(x=>x>71)/(float)Mathf.Max(1,t.n);
        downforce=Mathf.Clamp01(1.05f-fastFrac*1.25f);
        tyreWear=Mathf.Clamp01(.32f+(t.length/5800f)*.42f+(corners/24f)*.26f);
        overtaking=Mathf.Clamp01(.22f+(drsSamples/(float)samples)*1.35f+(t.key=="monaco"?-.25f:0f));
    }

    static string DemandRating(float v)=>v>=.72f?"VERY HIGH":v>=.52f?"HIGH":v>=.32f?"MEDIUM":"LOW";
    static Color DemandColor(float v)=>v>=.72f?F1Red:v>=.52f?F1Amber:v>=.32f?F1Teal:F1Green;

    void Venues(){
        venue=Mathf.Clamp(venue,0,calendar.venues.Length-1);
        quickRacePage=venue>=12?1:0;
        RenderQuickRaceCircuitSelect();
    }

    void RenderQuickRaceCircuitSelect(){
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"RACE REPLAY",0,0,W,H);

        var ev=calendar.venues[venue];
        var previewTrack=GetPreviewTrack(ev.key);
        AnalyzeTrackTelemetry(previewTrack,out int drsZones,out int corners,out float topKmh,out float estLapSec,out float pitLossSec,out float downforce,out float tyreWear,out float overtaking);

        F1LightBackdrop(false);
        F1LightHeader("RACE REPLAY","STEP 2 OF 2  ·  SELECT CIRCUIT",venueReturn??(Action)(()=>{chooseTeamIndex=team;venueReturn=MainMenu;CareerPicker(false,true);}),false);
        F1ActionRibbon("Launch Weekend",ev.country.ToUpperInvariant()+" Grand Prix",()=>Prepare(false),true,false);

        // Sub-tabs matching Settings & HQ (pure white active tab!)
        F1SubTabBar(new[]{"ROUNDS 01 - 12","ROUNDS 13 - 24"},quickRacePage,24,90,idx=>{quickRacePage=idx;RenderQuickRaceCircuitSelect();});

        // ── LEFT COLUMN: CIRCUIT DIRECTORY CARD (x=24..536, y=144..868) ──
        F1DarkCard(24,144,512,724,true,F1CardDark);
        HqText(screen,"//",42,158,30,32,21,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"SELECT CIRCUIT",74,158,310,32,21,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"R"+(venue+1).ToString("00")+" / "+calendar.venues.Length,400,158,118,32,17,F1RibbonCyan,TextAnchor.MiddleRight,true);
        HqLine(42,196,476,1,F1Divider);

        int startIdx=quickRacePage*12;
        int endIdx=Mathf.Min(calendar.venues.Length,startIdx+12);
        for(int i=startIdx;i<endIdx;i++){
            int idx=i;
            var item=calendar.venues[i];
            bool selected=idx==venue;
            float ry=206+(i-startIdx)*54f;
            var row=Block(screen,38,ry,484,48,selected?F1ActiveWhite:F1CardRow);
            SkinRound(row.GetComponent<Image>());
            var btn=row.gameObject.AddComponent<Button>();btn.targetGraphic=row.GetComponent<Image>();
            var cols=btn.colors;cols.highlightedColor=selected?new Color(.92f,.94f,.98f,1f):new Color(1.18f,1.22f,1.30f,1f);cols.pressedColor=new Color(.76f,.80f,.88f,1f);btn.colors=cols;
            btn.onClick.AddListener(()=>{venue=idx;RenderQuickRaceCircuitSelect();});

            bool isSp=IsSprintVenue(item.key);
            ChildBox(row.transform,484,48,0,6,6,36,selected?F1Red:isSp?F1Amber:F1CardBorder,false,false);
            ChildText(row.transform,484,48,"R"+(i+1).ToString("00"),14,0,46,48,16,selected?F1Red:isSp?F1Amber:F1Sub,TextAnchor.MiddleCenter,true);
            ChildText(row.transform,484,48,item.country.ToUpperInvariant()+(isSp?"  ⚡ SPRINT":""),64,2,266,24,16,selected?F1ActiveInk:(isSp?F1Amber:White),TextAnchor.MiddleLeft,true);
            ChildText(row.transform,484,48,item.name,64,25,264,20,14,selected?new Color(.24f,.28f,.38f,1f):F1Sub,TextAnchor.MiddleLeft,false);
            ChildText(row.transform,484,48,(item.length/1000f).ToString("0.0")+" km · "+item.laps+"L",334,0,138,48,15,selected?F1ActiveInk:F1RibbonCyan,TextAnchor.MiddleRight,true);
        }

        // ── RIGHT PANE: CIRCUIT LAYOUT + OPTIMAL LINE + DRS + FULL TELEMETRY (x=554..1576, y=96..868) ──
        F1DarkCard(554,96,1022,772,false,F1CardDark);
        bool evSprint=IsSprintVenue(ev.key);
        HqLine(558,100,1014,4,evSprint?F1Amber:F1Magenta);
        HqText(screen,"//",574,114,30,36,24,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,ev.country.ToUpperInvariant()+" GRAND PRIX  ·  "+ev.name.ToUpperInvariant(),606,114,760,36,22,White,TextAnchor.MiddleLeft,true);
        HqText(screen,evSprint?"⚡ SPRINT · R"+(venue+1).ToString("00"):"ROUND "+(venue+1).ToString("00"),1368,114,188,36,16,evSprint?F1Amber:F1RibbonCyan,TextAnchor.MiddleRight,true);
        HqLine(574,158,982,1,F1Divider);

        // Top Circuit Quick Controls Strip (Location + Race Distance + Weather)
        var ctrlStrip=Block(screen,574,170,982,56,F1CardSub);SkinRound(ctrlStrip.GetComponent<Image>());ctrlStrip.GetComponent<Image>().raycastTarget=false;
        HqLine(574,178,6,40,F1Red);
        HqText(screen,ev.location.ToUpperInvariant()+", "+ev.country.ToUpperInvariant()+"  ·  "+(string.IsNullOrEmpty(ev.style)?"PERMANENT CIRCUIT":ev.style.ToUpperInvariant()+" CIRCUIT"),592,174,480,48,17,White,TextAnchor.MiddleLeft,true);
        HqButton("LENGTH: "+(lapMode==0?"12 LAPS":lapMode==1?"HALF GP":"FULL GP"),1086,177,228,42,()=>{lapMode=(lapMode+1)%3;RenderQuickRaceCircuitSelect();},false,true,15);
        HqButton(rain?"WEATHER: DYNAMIC":"WEATHER: DRY",1324,177,220,42,()=>{rain=!rain;RenderQuickRaceCircuitSelect();},rain,true,15);

        // CENTER-LEFT: LARGE TRACK LAYOUT MAP WITH OPTIMAL LINE, DRS & BRAKING ZONES (x=574..1168, y=240..734)
        var mapCard=Block(screen,574,240,594,494,F1CardSub);SkinRound(mapCard.GetComponent<Image>());mapCard.GetComponent<Image>().raycastTarget=false;
        HqLine(576,242,590,3,F1RibbonCyan);
        HqText(screen,"CIRCUIT LAYOUT  ·  RACING LINE & OVERTAKE ZONES",590,250,420,28,15,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        HqText(screen,drsZones+" DRS / OVERTAKE",1004,250,152,28,15,F1Green,TextAnchor.MiddleRight,true);

        var mapRt=Rect(screen,"QuickRace Detailed Circuit Map",588,284,566,386);
        var mapGfx=mapRt.gameObject.AddComponent<TitleCircuitGraphic>();
        mapGfx.raycastTarget=false;
        mapGfx.BindTrack(previewTrack);

        // Track Map Legend Bar
        HqLine(576,676,590,56,new Color(.08f,.09f,.13f,.98f));
        HqLine(576,676,590,1,F1Divider);
        Color[] legCol={F1Teal,F1Green,F1Red,F1Amber,White};
        string[] legTxt={"OPTIMAL","DRS ZONE","BRAKING","PIT LANE","START"};
        for(int l=0;l<legCol.Length;l++){
            float lx=586+l*116;
            HqLine(lx,699,14,10,legCol[l]);
            HqText(screen,legTxt[l],lx+18,684,96,40,14,White,TextAnchor.MiddleLeft,true);
        }

        // CENTER-RIGHT: TRACK TELEMETRY & ENGINEERING CHARACTERISTICS (x=1182..1556, y=240..734)
        var telCard=Block(screen,1182,240,374,494,F1CardSub);SkinRound(telCard.GetComponent<Image>());telCard.GetComponent<Image>().raycastTarget=false;
        HqLine(1184,242,370,3,F1Red);
        HqText(screen,"TRACK TELEMETRY DOSSIER",1198,250,344,28,16,White,TextAnchor.MiddleLeft,true);

        int selLaps=lapMode==0?12:lapMode==1?Mathf.Max(12,ev.laps/2):ev.laps;
        float raceDistKm=(ev.length*selLaps)/1000f;
        string[] tKeys={"CIRCUIT LENGTH","RACE DISTANCE","EST. LAP TIME","TOP SPEED","PIT LANE LOSS","CORNERS / DRS"};
        string[] tVals={
            (ev.length/1000f).ToString("0.000")+" KM",
            raceDistKm.ToString("0.0")+" KM ("+selLaps+"L)",
            FormatLap(estLapSec),
            Mathf.RoundToInt(topKmh)+" KM/H",
            "~"+pitLossSec.ToString("0.0")+" SEC",
            corners+" TURNS · "+drsZones+" DRS"
        };
        for(int i=0;i<tKeys.Length;i++){
            int col=i%2,row=i/2;
            float kx=1194+col*178,ky=288+row*68;
            var kb=Block(screen,kx,ky,170,60,F1CardRow);SkinRound(kb.GetComponent<Image>());kb.GetComponent<Image>().raycastTarget=false;
            ChildText(kb.transform,170,60,tKeys[i],10,4,150,22,13,F1Sub,TextAnchor.MiddleLeft,true);
            ChildText(kb.transform,170,60,tVals[i],10,27,150,28,17,i==2||i==3?F1RibbonCyan:White,TextAnchor.MiddleLeft,true);
        }

        // 3 F1 Manager 24 Circuit Characteristic Demand Bars
        HqLine(1194,502,350,1,F1Divider);
        string[] dLbl={"DOWNFORCE DEMAND","TYRE DEGRADATION","OVERTAKING POTENTIAL"};
        float[] dVal={downforce,tyreWear,overtaking};
        for(int i=0;i<3;i++){
            float dy=516+i*48;
            HqText(screen,dLbl[i],1194,dy,224,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,DemandRating(dVal[i]),1418,dy,126,24,14,DemandColor(dVal[i]),TextAnchor.MiddleRight,true);
            HqBar(1194,dy+27,350,9,dVal[i],DemandColor(dVal[i]));
        }

        // Pirelli Tyre Allocation Preview (1:1 circular rings S / M / H)
        HqText(screen,"PIRELLI ALLOCATION",1194,672,174,40,14,F1Sub,TextAnchor.MiddleLeft,true);
        for(int c=0;c<3;c++){
            Image rImg;Text rTxt;
            MakeTyreBadge(screen,1376+c*56,672,40,c,out rImg,out rTxt,16);
        }

        // BOTTOM ACTION BAR INSIDE RIGHT PANE (x=574..1556, y=750..848)
        var selTeam=roster.sourceTeam(team);
        Color tc=TeamTint(selTeam.color);
        var teamStrip=Block(screen,574,750,486,98,F1CardRow);SkinRound(teamStrip.GetComponent<Image>());teamStrip.GetComponent<Image>().raycastTarget=false;
        HqLine(574,758,6,82,tc);
        var tmRt=Rect(screen,"QrTeamCrest",592,768,60,52);
        var tmk=tmRt.gameObject.AddComponent<TimingTeamMark>();tmk.SetIdentity(team,tc);tmk.raycastTarget=false;
        HqText(screen,"STEP 1 TEAM  ·  24-CAR GRID",662,756,280,22,14,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,selTeam.code+" · "+selTeam.name.ToUpperInvariant(),662,778,278,30,19,White,TextAnchor.MiddleLeft,true);
        HqText(screen,selTeam.drivers[0].name+"  /  "+selTeam.drivers[1].name,662,812,278,24,15,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        HqButton("CHANGE",942,774,106,50,()=>{chooseTeamIndex=team;venueReturn=Venues;CareerPicker(false,true);},false,true,15);

        HqButton("LAUNCH RACE WEEKEND  ›",1078,750,478,98,()=>Prepare(false),true,true,21,"play");
    }
}
}
