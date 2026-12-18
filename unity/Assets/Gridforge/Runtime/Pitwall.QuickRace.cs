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
        NewPage("QUICK RACE  ·  CIRCUIT SELECT",calendar.venues.Length+" GRAND PRIX CIRCUITS  ·  TRACK TELEMETRY & OPTIMAL LINES");
        var ev=calendar.venues[venue];
        var previewTrack=GetPreviewTrack(ev.key);
        AnalyzeTrackTelemetry(previewTrack,out int drsZones,out int corners,out float topKmh,out float estLapSec,out float pitLossSec,out float downforce,out float tyreWear,out float overtaking);

        // ── LEFT COLUMN: CIRCUIT DIRECTORY (x=24..536, y=90..784) ──
        HqCard(24,90,512,694,"SELECT CIRCUIT",F1Red,"R"+(venue+1).ToString("00")+" / "+calendar.venues.Length);

        // Clean 2-tab page switcher (R01-R12 | R13-R24)
        HqButton("ROUNDS 01 – 12",40,144,236,42,()=>{quickRacePage=0;RenderQuickRaceCircuitSelect();},quickRacePage==0,true,15);
        HqButton("ROUNDS 13 – 24",284,144,236,42,()=>{quickRacePage=1;RenderQuickRaceCircuitSelect();},quickRacePage==1,true,15);

        int startIdx=quickRacePage*12;
        int endIdx=Mathf.Min(calendar.venues.Length,startIdx+12);
        for(int i=startIdx;i<endIdx;i++){
            int idx=i;
            var item=calendar.venues[i];
            bool selected=idx==venue;
            float ry=196+(i-startIdx)*48;
            var row=Block(screen,38,ry,484,43,selected?F1CardHi:((i%2==0)?F1CardSub:new Color(.048f,.063f,.098f,.92f)));
            if(selected)SkinChamfer(row.GetComponent<Image>());
            var btn=row.gameObject.AddComponent<Button>();btn.targetGraphic=row.GetComponent<Image>();
            var cols=btn.colors;cols.highlightedColor=new Color(1.18f,1.22f,1.30f,1f);cols.pressedColor=new Color(.76f,.80f,.88f,1f);btn.colors=cols;
            btn.onClick.AddListener(()=>{venue=idx;RenderQuickRaceCircuitSelect();});

            HqLine(38,ry,6,43,selected?F1Red:F1Border);
            HqText(screen,"R"+(i+1).ToString("00"),50,ry,46,43,15,selected?F1Red:F1Sub,TextAnchor.MiddleCenter,true);
            HqText(screen,item.country.ToUpperInvariant(),100,ry+2,238,22,16,selected?White:new Color(.88f,.92f,.97f),TextAnchor.MiddleLeft,true);
            HqText(screen,item.name,100,ry+22,268,19,12,selected?F1Teal:F1Sub,TextAnchor.MiddleLeft,false);
            HqText(screen,(item.length/1000f).ToString("0.0")+" km · "+item.laps+"L",370,ry,142,43,13,selected?White:F1Sub,TextAnchor.MiddleRight,true);
        }

        // ── RIGHT PANE: CIRCUIT LAYOUT + OPTIMAL LINE + DRS + FULL TELEMETRY (x=554..1576, y=90..784) ──
        HqCard(554,90,1022,694,ev.country.ToUpperInvariant()+" GRAND PRIX  ·  "+ev.name.ToUpperInvariant(),F1Teal,"ROUND "+(venue+1).ToString("00"));

        // Top Circuit Quick Controls Strip (Location + Race Distance + Weather)
        HqLine(572,146,986,54,F1CardSub);HqLine(572,146,5,54,F1Red);
        HqText(screen,ev.location.ToUpperInvariant()+", "+ev.country.ToUpperInvariant()+"  ·  "+(string.IsNullOrEmpty(ev.style)?"PERMANENT CIRCUIT":ev.style.ToUpperInvariant()+" CIRCUIT"),588,150,490,46,16,White,TextAnchor.MiddleLeft,true);
        HqButton("LENGTH: "+(lapMode==0?"12 LAPS":lapMode==1?"HALF GP":"FULL GP"),1090,152,226,42,()=>{lapMode=(lapMode+1)%3;RenderQuickRaceCircuitSelect();},false,true,14);
        HqButton(rain?"WEATHER: DYNAMIC":"WEATHER: DRY",1326,152,222,42,()=>{rain=!rain;RenderQuickRaceCircuitSelect();},rain,true,14);

        // CENTER-LEFT: LARGE TRACK LAYOUT MAP WITH OPTIMAL LINE, DRS & BRAKING ZONES (x=572..1168, y=214..658)
        HqLine(572,214,596,444,new Color(.032f,.044f,.072f,.98f));
        HqLine(572,214,596,3,F1Teal);
        HqText(screen,"CIRCUIT LAYOUT  ·  RACING LINE & OVERTAKE ZONES",588,220,440,28,14,F1Teal,TextAnchor.MiddleLeft,true);
        HqText(screen,drsZones+" DRS / OVERTAKE",1010,220,146,28,13,F1Green,TextAnchor.MiddleRight,true);

        var mapRt=Rect(screen,"QuickRace Detailed Circuit Map",586,252,568,342);
        var mapGfx=mapRt.gameObject.AddComponent<TitleCircuitGraphic>();
        mapGfx.raycastTarget=false;
        mapGfx.BindTrack(previewTrack);

        // Authentic Track Map Legend Bar (bottom of map box)
        HqLine(572,602,596,56,new Color(.048f,.064f,.102f,.98f));
        HqLine(572,602,596,1,F1Divider);
        Color[] legCol={F1Teal,F1Green,F1Red,F1Amber,White};
        string[] legTxt={"OPTIMAL LINE","DRS / OVERTAKE","BRAKING APEX","PIT LANE","START / FINISH"};
        for(int l=0;l<legCol.Length;l++){
            float lx=584+l*116;
            HqLine(lx,624,14,10,legCol[l]);
            HqText(screen,legTxt[l],lx+18,610,96,38,11,White,TextAnchor.MiddleLeft,true);
        }

        // CENTER-RIGHT: TRACK TELEMETRY & ENGINEERING CHARACTERISTICS (x=1182..1558, y=214..658)
        HqLine(1182,214,376,444,F1CardSub);
        HqLine(1182,214,376,3,F1Red);
        HqText(screen,"TRACK TELEMETRY DOSSIER",1198,222,344,28,15,White,TextAnchor.MiddleLeft,true);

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
            float kx=1194+col*180,ky=258+row*64;
            HqLine(kx,ky,172,56,F1Card);
            HqText(screen,tKeys[i],kx+10,ky+4,152,20,11,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,tVals[i],kx+10,ky+24,152,28,16,i==2||i==3?F1Teal:White,TextAnchor.MiddleLeft,true);
        }

        // 3 F1 Manager 24 Circuit Characteristic Demand Bars
        HqLine(1194,458,352,1,F1Divider);
        string[] dLbl={"DOWNFORCE DEMAND","TYRE DEGRADATION","OVERTAKING POTENTIAL"};
        float[] dVal={downforce,tyreWear,overtaking};
        for(int i=0;i<3;i++){
            float dy=468+i*44;
            HqText(screen,dLbl[i],1194,dy,216,20,12,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,DemandRating(dVal[i]),1412,dy,134,20,12,DemandColor(dVal[i]),TextAnchor.MiddleRight,true);
            HqBar(1194,dy+24,352,9,dVal[i],DemandColor(dVal[i]));
        }

        // Pirelli Tyre Allocation Preview (circular rings S / M / H)
        HqText(screen,"PIRELLI ALLOCATION",1194,610,164,34,12,F1Sub,TextAnchor.MiddleLeft,true);
        for(int c=0;c<3;c++){
            Image rImg;Text rTxt;
            MakeTyreBadge(screen,1380+c*56,608,38,c,out rImg,out rTxt,15);
        }

        // BOTTOM ACTION BAR INSIDE RIGHT PANE (x=572..1558, y=676..766)
        var selTeam=roster.sourceTeam(team);
        Color tc=TeamTint(selTeam.color);
        HqLine(572,676,472,88,F1CardSub);HqLine(572,676,7,88,tc);
        HqText(screen,"CONSTRUCTOR ENTRY  ·  24-CAR GRID",592,684,440,22,13,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,selTeam.code+" · "+selTeam.name.ToUpperInvariant(),592,706,320,30,20,White,TextAnchor.MiddleLeft,true);
        HqText(screen,selTeam.drivers[0].name+"  /  "+selTeam.drivers[1].name,592,736,330,22,13,F1Teal,TextAnchor.MiddleLeft,true);
        HqButton("CHANGE",932,698,100,44,()=>{venueReturn=Venues;Teams();},false,true,13);

        HqButton("LAUNCH RACE WEEKEND  ›",1062,676,496,88,()=>Prepare(false),true,true,22,"play");

        // Bottom Left Back button
        HqButton("BACK",24,798,300,74,venueReturn??(Action)HQ,false,true,20);
        HqText(screen,"TIP: Select any circuit on the left to inspect its optimal racing line, DRS overtake zones, braking apexes and pit loss.",346,798,1230,74,17,F1Sub,TextAnchor.MiddleLeft,false);
    }
}
}
