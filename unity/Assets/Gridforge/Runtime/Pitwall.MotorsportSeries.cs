using System;
using System.Collections.Generic;
using System.Linq;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    int wecTeamIndex=0, wecRoundIndex=0;
    int academyTab=0, academySelected=0; // 0=F2 Grid, 1=F3 Grid, 2=My Academy
    Action seriesReturn;

    static readonly string[] SprintVenues={"shanghai","miami","red-bull-ring","cota","interlagos","lusail"};
    static readonly int[] SprintPoints={8,7,6,5,4,3,2,1};
    int sprintAwardedRound=-1;
    string lastSprintSummary="";

    static bool IsSprintVenue(string key){
        if(string.IsNullOrEmpty(key))return false;
        for(int i=0;i<SprintVenues.Length;i++)if(SprintVenues[i]==key)return true;
        return false;
    }

    void RunSprintWeekendSession(){
        if(roster==null||weekend==null)return;
        int n=roster.carCount();
        var order=new List<int>(n);
        if(weekend.grid!=null&&weekend.grid.Length==n)order.AddRange(weekend.grid);
        else for(int i=0;i<n;i++)order.Add(i);
        var rng=new System.Random((track!=null?track.key.GetHashCode():17)^(career!=null?career.round*31:7));
        // Realistic Sprint 100km race shuffle weighted by grid position + small overtake variance
        var scored=order.Select((id,gridIdx)=>new{id,score=gridIdx+(float)(rng.NextDouble()*4.2-2.1)}).OrderBy(x=>x.score).Select(x=>x.id).ToArray();
        int playerPts=0;
        bool awardCareer=careerRace&&career!=null&&sprintAwardedRound!=career.round;
        for(int pos=0;pos<Math.Min(SprintPoints.Length,scored.Length);pos++){
            int id=scored[pos];
            int pts=SprintPoints[pos];
            if(awardCareer&&id>=0&&id<career.driverPoints.Length)career.driverPoints[id]+=pts;
            if(id/2==team)playerPts+=pts;
        }
        if(awardCareer){sprintAwardedRound=career.round;Save();}
        string p1=scored.Length>0?roster.slotDriver(scored[0]).name:"P1";
        string p1Last=p1.Contains(" ")?p1.Substring(p1.LastIndexOf(' ')+1).ToUpperInvariant():p1.ToUpperInvariant();
        lastSprintSummary="SPRINT 100KM: P1 "+p1Last+" (+8) · TEAM +"+playerPts+" PTS";
        WeekendPage();
    }

    sealed class WecEntry {
        public string teamId,name,cls,colorHex,carSpec;
        public int num1,num2,pwr,aero,reliab;
        public string driver1,driver2,driver3;
    }
    sealed class JuniorProspect {
        public string id,name,series,teamName,colorHex;
        public int age,number,ovr,pot,pts,seed;
        public bool signed;
    }

    static readonly WecEntry[] WecGrid={
        new WecEntry{teamId="team-ferrari",name="Ferraro AF Corse",cls="HYPERCAR",colorHex="DC0000",carSpec="499P LMH Hybrid",num1=51,num2=50,pwr=95,aero=94,reliab=91,driver1="Antonio Giovinazzi",driver2="Alessandro Pierguidi",driver3="James Calado"},
        new WecEntry{teamId="team-haas",name="Toyoda Gazoo Racing",cls="HYPERCAR",colorHex="E61E2A",carSpec="GR010 Hybrid",num1=7,num2=8,pwr=94,aero=93,reliab=96,driver1="Kamui Kobayashy",driver2="Sebastien Buemy",driver3="Brendon Hartly"},
        new WecEntry{teamId="team-audi",name="Porscha Penske",cls="HYPERCAR",colorHex="C2C7CE",carSpec="963 LMDh",num1=6,num2=5,pwr=93,aero=95,reliab=94,driver1="Kevin Estree",driver2="Laurens Vanthore",driver3="Matt Campbel"},
        new WecEntry{teamId="team-cadillac",name="Cadilac V-Series",cls="HYPERCAR",colorHex="D4AF37",carSpec="V-Series.R V8",num1=2,num2=3,pwr=92,aero=90,reliab=90,driver1="Earl Bamberr",driver2="Alex Lynnn",driver3="Sebastien Bourday"},
        new WecEntry{teamId="team-aston-martin",name="Aston Marten Valkyrie",cls="HYPERCAR",colorHex="008B74",carSpec="Valkyrie AMR-LMH V12",num1=7,num2=9,pwr=91,aero=91,reliab=88,driver1="Harry Tincknel",driver2="Marco Sorensenn",driver3="Alex Riberas"},
        new WecEntry{teamId="team-alpine",name="Alpyne Endurance",cls="HYPERCAR",colorHex="0070D2",carSpec="A424 LMDh",num1=35,num2=36,pwr=89,aero=90,reliab=89,driver1="Mick Schumachr",driver2="Nicolas Lapiere",driver3="Charles Milesi"},
        new WecEntry{teamId="team-mclaren",name="McLarren United GT3",cls="LMGT3",colorHex="FF8000",carSpec="720S GT3 Evo",num1=59,num2=95,pwr=86,aero=88,reliab=92,driver1="Gregoire Saucy",driver2="Nico Pino",driver3="Marino Satoh"},
        new WecEntry{teamId="team-mercedes",name="Silver Star Iron GT3",cls="LMGT3",colorHex="00D2BE",carSpec="AMG GT3 Evo",num1=60,num2=61,pwr=87,aero=86,reliab=93,driver1="Matteo Cairoli",driver2="Claudio Schiavoni",driver3="Lin Hodenius"},
    };

    static readonly (string key,string label,string dur)[] WecRounds={
        ("lusail","Lusail 1812km · Qatar","10 HOURS"),
        ("imola","6 Hours of Imola · Italy","6 HOURS"),
        ("spa","6 Hours of Spa · Belgium","6 HOURS"),
        ("monza","6 Hours of Monza · Italy","6 HOURS"),
        ("interlagos","6 Hours of Sao Paulo · Brazil","6 HOURS"),
        ("cota","Lone Star Le Mans · USA","6 HOURS"),
        ("suzuka","6 Hours of Fuji / Suzuka · Japan","6 HOURS"),
        ("bahrain","8 Hours of Bahrain · Sakhir","8 HOURS"),
    };

    List<JuniorProspect> academyPool;
    void EnsureAcademyPool(){
        if(academyPool!=null)return;
        academyPool=new List<JuniorProspect>{
            new JuniorProspect{id="jr-dunne",name="Alex Dunney",series="F2",teamName="Rodin Carlin",colorHex="FF8000",age=20,number=17,ovr=76,pot=91,pts=118,seed=19,signed=true},
            new JuniorProspect{id="jr-fornaroli",name="Leonardo Fornaroly",series="F2",teamName="Invicta Racing",colorHex="F5D000",age=21,number=2,ovr=77,pot=90,pts=124,seed=23,signed=false},
            new JuniorProspect{id="jr-browning",name="Luke Brownings",series="F2",teamName="Hitech GP",colorHex="005AFF",age=22,number=14,ovr=75,pot=88,pts=102,seed=31,signed=false},
            new JuniorProspect{id="jr-marti",name="Pepe Martyn",series="F2",teamName="Campos Racing",colorHex="3671C6",age=20,number=4,ovr=74,pot=89,pts=96,seed=37,signed=false},
            new JuniorProspect{id="jr-mini",name="Gabriele Miny",series="F2",teamName="Prema Racing",colorHex="DC0000",age=20,number=9,ovr=75,pot=90,pts=108,seed=41,signed=false},
            new JuniorProspect{id="jr-camara",name="Rafael Camarah",series="F3",teamName="Trident Junior",colorHex="00D2BE",age=19,number=5,ovr=71,pot=93,pts=114,seed=47,signed=true},
            new JuniorProspect{id="jr-tsolov",name="Nikola Tsoloff",series="F3",teamName="Campos Junior",colorHex="FF72B6",age=19,number=12,ovr=70,pot=89,pts=98,seed=53,signed=false},
            new JuniorProspect{id="jr-strome",name="Tim Tramnitzz",series="F3",teamName="MP Motorsport",colorHex="008B74",age=20,number=21,ovr=69,pot=87,pts=86,seed=59,signed=false},
            new JuniorProspect{id="jr-slater",name="Freddie Slatere",series="F3",teamName="Prema Junior",colorHex="C2C7CE",age=18,number=8,ovr=68,pot=94,pts=105,seed=61,signed=false},
            new JuniorProspect{id="jr-tukka",name="Tuukka Taponenn",series="F3",teamName="ART Junior",colorHex="D4AF37",age=19,number=11,ovr=70,pot=91,pts=92,seed=67,signed=false},
        };
        for(int i=0;i<academyPool.Count;i++){
            var p=academyPool[i];
            p.signed=PlayerPrefs.GetInt("acad_signed_"+p.id,p.signed?1:0)==1;
            p.ovr=PlayerPrefs.GetInt("acad_ovr_"+p.id,p.ovr);
            p.pts=PlayerPrefs.GetInt("acad_pts_"+p.id,p.pts);
        }
    }
    void SaveAcademyPool(){
        if(academyPool==null)return;
        foreach(var p in academyPool){
            PlayerPrefs.SetInt("acad_signed_"+p.id,p.signed?1:0);
            PlayerPrefs.SetInt("acad_ovr_"+p.id,p.ovr);
            PlayerPrefs.SetInt("acad_pts_"+p.id,p.pts);
        }
        PlayerPrefs.Save();
    }

    bool customSeriesRosterActive;

    SeasonRoster BuildWecSeasonRoster(int selectedIdx){
        TeamIdentity T(string id,string name,string code,string col,float str,string d1,int n1,string d2,int n2)=>new TeamIdentity{
            id=id,name=name,code=code,color=col,strength=str,
            drivers=new[]{
                new DriverIdentity{id=id+"-d1",name=d1,number=n1},
                new DriverIdentity{id=id+"-d2",name=d2,number=n2}
            }
        };
        var teams=new[]{
            // 7 HYPERCAR LMH/LMDh Teams (14 closed-cockpit wec_hypercar.glb prototypes on track!)
            T("wec-ferraro","Ferraro AF Corse","FAF","DC0000",1.04f,"Antonio Giovinazzi",51,"Alessandro Pierguidi",50),
            T("wec-toyoda","Toyoda Gazoo Racing","TGR","E61E2A",1.03f,"Kamui Kobayashy",7,"Sebastien Buemy",8),
            T("wec-porscha","Porscha Penske","PPM","C2C7CE",1.02f,"Kevin Estree",6,"Laurens Vanthore",5),
            T("wec-cadilac","Cadilac V-Series","CAD","D4AF37",1.00f,"Earl Bamberr",2,"Alex Lynnn",3),
            T("wec-aston","Aston Marten Valkyrie","AMV","008B74",0.99f,"Harry Tincknel",17,"Marco Sorensenn",19),
            T("wec-alpyne","Alpyne Endurance","ALP","0070D2",0.98f,"Mick Schumachr",35,"Charles Milesi",36),
            T("wec-peugot","Peugot TotalEnergies","PEU","94A3B8",0.97f,"Jean-Eric Vergne",93,"Mikkel Jensen",94),
            // 4 LMGT3 Teams (8 real 3D AMG GT R closed-cockpit GT3 cars on track!)
            T("wec-gt3-mclarren","McLarren United GT3","MUG","FF8000",0.90f,"Gregoire Saucy",59,"Marino Satoh",95),
            T("wec-gt3-amg","Silver Star Iron GT3","AMG","00D2BE",0.89f,"Matteo Cairoli",60,"Lin Hodenius",61),
            T("wec-gt3-porsche","Manthey PureRxcing GT3","MPR","F5B400",0.88f,"Klaus Bachler",92,"Richard Lietz",91),
            T("wec-gt3-bmw","WRT Motorsport GT3","WRT","1D4ED8",0.87f,"Valentino Rossy",46,"Maxime Martin",31),
        };
        int sel=selectedIdx<6?selectedIdx:(selectedIdx==6?7:8);
        return new SeasonRoster(teams,Mathf.Clamp(sel,0,teams.Length-1),tuning);
    }

    SeasonRoster BuildJuniorSeasonRoster(bool isF3,int selectedTeamIdx){
        string pfx=isF3?"f3-":"f2-";
        float baseStr=isF3?0.86f:0.94f;
        TeamIdentity T(string id,string name,string code,string col,float str,string d1,int n1,string d2,int n2)=>new TeamIdentity{
            id=pfx+id,name=name,code=code,color=col,strength=str,
            drivers=new[]{
                new DriverIdentity{id=pfx+id+"-d1",name=d1,number=n1},
                new DriverIdentity{id=pfx+id+"-d2",name=d2,number=n2}
            }
        };
        var teams=isF3?new[]{
            T("trident","Trident Junior","TRI","00D2BE",baseStr,"Rafael Camarah",5,"Noah Stromsted",6),
            T("campos","Campos Junior","CAM","FF72B6",baseStr-.01f,"Nikola Tsoloff",12,"Mari Boya",11),
            T("mp","MP Motorsport F3","MPM","008B74",baseStr-.01f,"Tim Tramnitzz",21,"Bruno Del Pino",22),
            T("prema","Prema Junior","PRE","DC0000",baseStr-.02f,"Freddie Slatere",8,"Ugo Ugochukwu",7),
            T("art","ART Junior","ART","D4AF37",baseStr-.02f,"Tuukka Taponenn",14,"Laurens Van Hoepen",15),
            T("hitech","Hitech Pulse F3","HIT","005AFF",baseStr-.03f,"Martinius Stenshorne",18,"Gerrard Xie",19),
            T("rodin","Rodin Junior","ROD","FF8000",baseStr-.03f,"Callum Voisin",25,"Louis Sharp",26),
            T("var","Van Amersfoort F3","VAR","E65100",baseStr-.04f,"Theophile Nael",30,"Santiago Ramos",31),
            T("aix","AIX Racing F3","AIX","64748B",baseStr-.04f,"Javier Sagrera",34,"Nicola Marinangeli",35),
            T("dams","DAMS Lucas F3","DAM","38BDF8",baseStr-.05f,"Nicola Lacorte",40,"Matias Zagazeta",41),
            T("jenzer","Jenzer Junior","JEN","94A3B8",baseStr-.05f,"Charlie Wurz",44,"Max Esterson",45),
        }:new[]{
            T("rodin","Rodin Carlin F2","ROD","FF8000",baseStr,"Alex Dunney",17,"Amaury Cordeel",16),
            T("invicta","Invicta Racing F2","INV","F5D000",baseStr-.01f,"Leonardo Fornaroly",2,"Roman Stanek",1),
            T("hitech","Hitech GP F2","HIT","005AFF",baseStr-.01f,"Luke Brownings",14,"Dino Beganovic",15),
            T("campos","Campos Racing F2","CAM","3671C6",baseStr-.02f,"Pepe Martyn",4,"Arvid Lindblad",3),
            T("prema","Prema Racing F2","PRE","DC0000",baseStr-.02f,"Gabriele Miny",9,"Sebastian Montoya",10),
            T("art","ART Grand Prix F2","ART","C2C7CE",baseStr-.03f,"Victor Martins",11,"Ritomo Miyata",12),
            T("dams","DAMS Lucas F2","DAM","00B4D8",baseStr-.03f,"Jak Crawford",20,"Kush Maini",21),
            T("mp","MP Motorsport F2","MPM","F97316",baseStr-.04f,"Richard Verschoor",22,"Oliver Goethe",23),
            T("trident","Trident F2","TRI","1E40AF",baseStr-.04f,"Sami Meguetounif",24,"Max Esterson",25),
            T("var","Van Amersfoort F2","VAR","EA580C",baseStr-.05f,"Rafael Villagomez",27,"John Bennett",28),
            T("aix","AIX Racing F2","AIX","475569",baseStr-.05f,"Joshua Durksen",30,"Cian Shields",31),
        };
        return new SeasonRoster(teams,Mathf.Clamp(selectedTeamIdx,0,teams.Length-1),tuning);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  WEC ENDURANCE CHAMPIONSHIP HUB (Hypercar & LMGT3)
    // ════════════════════════════════════════════════════════════════════════════════
    void OpenWecHub(){
        CloseMainMenu();EndGaragePreview();DestroySessionWorld();themedPage=true;EnsureTheme();
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        if(fullBackdrop)fullBackdrop.SetActive(true);
        screen=Rect(safe,"WEC Endurance Hub",0,0,W,H);

        wecTeamIndex=Mathf.Clamp(wecTeamIndex,0,WecGrid.Length-1);
        wecRoundIndex=Mathf.Clamp(wecRoundIndex,0,WecRounds.Length-1);
        var entry=WecGrid[wecTeamIndex];
        Color tc=TeamTint(entry.colorHex);

        MountLiveStudio(
            StudioMode.ChooseTeam,entry.teamId,tc,new Color(.08f,.10f,.14f,1f),Color.Lerp(tc,White,.28f),
            entry.num1,entry.num2,false,2,0,true,false,false,
            entry.cls=="HYPERCAR"?"wec_hypercar":"safety_car_amg");

        F1LightHeader("WEC ENDURANCE","HYPERCAR & LMGT3  ·  MULTI-CLASS CHAMPIONSHIP",seriesReturn??(Action)MainMenu,false);
        F1ActionRibbon("Start Endurance",WecRounds[wecRoundIndex].label,()=>{
            roster=BuildWecSeasonRoster(wecTeamIndex);
            customSeriesRosterActive=true;
            var targetKey=WecRounds[wecRoundIndex].key;
            for(int i=0;i<calendar.venues.Length;i++)if(calendar.venues[i].key==targetKey){venue=i;break;}
            lapMode=2;
            Prepare(false);
        },true,false);

        // Left Info & Crew Panel
        F1DarkCard(24,104,536,594,false,new Color(.09f,.10f,.15f,.94f));
        MenuLine(24,104,536,5,tc);
        MenuText(screen,entry.cls+"  ·  "+entry.carSpec.ToUpperInvariant(),46,120,492,28,16,F1Amber,TextAnchor.MiddleLeft,true);
        MenuText(screen,entry.name.ToUpperInvariant(),46,148,492,46,30,White,TextAnchor.MiddleLeft,true);
        MenuLine(46,200,492,1,F1Divider);

        // Endurance Spec Bars
        MenuText(screen,"HYBRID POWERTRAIN",46,214,240,26,16,F1Sub);MenuText(screen,entry.pwr+"/100",380,214,158,26,16,White,TextAnchor.MiddleRight,true);HqBar(46,242,492,8,entry.pwr/100f,tc);
        MenuText(screen,"AERO & DOWNFORCE",46,260,240,26,16,F1Sub);MenuText(screen,entry.aero+"/100",380,260,158,26,16,White,TextAnchor.MiddleRight,true);HqBar(46,288,492,8,entry.aero/100f,F1RibbonCyan);
        MenuText(screen,"24H RELIABILITY",46,306,240,26,16,F1Sub);MenuText(screen,entry.reliab+"/100",380,306,158,26,16,White,TextAnchor.MiddleRight,true);HqBar(46,334,492,8,entry.reliab/100f,F1Amber);

        // 3-Driver Endurance Crew with Matching 3D Portraits
        MenuText(screen,"ENDURANCE DRIVER CREW (CAR #"+entry.num1+")",46,356,492,28,16,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        string[] crew={entry.driver1,entry.driver2,entry.driver3};
        for(int d=0;d<3;d++){
            float dy=392+d*96;
            var rBox=Block(screen,46,dy,492,86,F1CardRow);SkinRound(rBox.GetComponent<Image>());rBox.GetComponent<Image>().raycastTarget=false;
            MenuLine(46,dy+8,5,70,tc);
            DrawDriverPortrait(screen,58,dy+7,72,72,"wec_"+entry.teamId+"_"+d,tc,new Color(.08f,.10f,.14f,1f),Color.Lerp(tc,White,.28f),entry.num1+d*9,d==1);
            MenuText(screen,"STINT "+(d+1)+" DRIVER",142,dy+12,240,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            MenuText(screen,crew[d].ToUpperInvariant(),142,dy+38,384,36,21,White,TextAnchor.MiddleLeft,true);
        }

        // Right Bottom Endurance Round Picker
        var rd=WecRounds[wecRoundIndex];
        F1DarkCard(584,552,992,146,false,new Color(.09f,.10f,.15f,.92f));
        MenuText(screen,"WEC CALENDAR · ROUND "+(wecRoundIndex+1)+" OF "+WecRounds.Length+"  ("+rd.dur+")",610,566,700,28,17,F1Amber,TextAnchor.MiddleLeft,true);
        MenuText(screen,rd.label.ToUpperInvariant(),610,602,680,44,26,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,"14 Hypercars + 8 LMGT3 on track · Closed-cockpit multi-class endurance race",610,650,680,32,16,F1Sub,TextAnchor.MiddleLeft,false);
        F1DarkCard(1316,596,112,64,false,F1CardRow,()=>{wecRoundIndex=(wecRoundIndex+WecRounds.Length-1)%WecRounds.Length;OpenWecHub();});
        MenuText(screen,"‹ PREV",1316,596,112,64,18,White,TextAnchor.MiddleCenter,true);
        F1DarkCard(1440,596,112,64,false,F1CardRow,()=>{wecRoundIndex=(wecRoundIndex+1)%WecRounds.Length;OpenWecHub();});
        MenuText(screen,"NEXT ›",1440,596,112,64,18,F1Amber,TextAnchor.MiddleCenter,true);

        // Bottom WEC Constructor Selector Strip
        int n=WecGrid.Length;float gap=10f,totalW=W-48f,tileW=(totalW-gap*(n-1))/n;
        for(int i=0;i<n;i++){
            int idx=i;var e=WecGrid[i];Color c=TeamTint(e.colorHex);bool act=i==wecTeamIndex;
            float tx=24+i*(tileW+gap);
            F1DarkCard(tx,720,tileW,144,act,act?new Color(c.r*.22f,c.g*.22f,c.b*.22f,.98f):F1CardDark,()=>{wecTeamIndex=idx;OpenWecHub();});
            MenuLine(tx+4,724,tileW-8,5,c);
            MenuText(screen,e.cls,tx+8,738,tileW-16,24,13,e.cls=="HYPERCAR"?F1Amber:F1RibbonCyan,TextAnchor.MiddleCenter,true);
            MenuText(screen,"#"+e.num1,tx+8,764,tileW-16,40,26,White,TextAnchor.MiddleCenter,true);
            MenuText(screen,e.name,tx+8,810,tileW-16,42,15,White,TextAnchor.MiddleCenter,true);
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    //  F2 & F3 JUNIOR DRIVER ACADEMY (Driver Didikan & Promotion)
    // ════════════════════════════════════════════════════════════════════════════════
    void OpenAcademyHub(){
        EnsureAcademyPool();
        CloseMainMenu();EndGaragePreview();DestroySessionWorld();themedPage=true;EnsureTheme();
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        if(fullBackdrop)fullBackdrop.SetActive(true);
        screen=Rect(safe,"F2 F3 Junior Academy",0,0,W,H);

        var filtered=academyPool.Where(p=>academyTab==0?p.series=="F2":academyTab==1?p.series=="F3":p.signed).OrderByDescending(p=>p.pts).ToList();
        if(filtered.Count==0){academyTab=0;filtered=academyPool.Where(p=>p.series=="F2").OrderByDescending(p=>p.pts).ToList();}
        academySelected=Mathf.Clamp(academySelected,0,filtered.Count-1);
        var sel=filtered[academySelected];
        Color tc=TeamTint(sel.colorHex);

        MountLiveStudio(
            StudioMode.ChooseTeam,"team-mclaren",tc,new Color(.08f,.10f,.14f,1f),Color.Lerp(tc,White,.28f),
            sel.number,sel.seed,true,0,0,true,false,false);

        F1LightHeader("F2 / F3 ACADEMY","3D JUNIOR CAR  ·  SPRINT (REVERSE GRID) & FEATURE",seriesReturn??(Action)MainMenu,false);
        F1ActionRibbon("Race "+sel.series+" Weekend",sel.teamName+" · #"+sel.number,()=>{
            roster=BuildJuniorSeasonRoster(sel.series=="F3",academySelected);
            customSeriesRosterActive=true;
            lapMode=0;
            Prepare(false);
        },true,false);

        // F2/F3 Reverse-Grid Sprint & Feature Sim Buttons in top bar
        var f2SpBtn=Block(screen,748,18,186,46,new Color(.94f,.60f,.06f,.96f));SkinRound(f2SpBtn.GetComponent<Image>());
        f2SpBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            var rng=new System.Random(Environment.TickCount^0x5A3F);
            int[] f2SprintPts={10,8,6,5,4,3,2,1};
            foreach(string ser in new[]{"F2","F3"}){
                var grid=academyPool.Where(p=>p.series==ser).OrderBy(p=>p.pts).ToList(); // Reverse-grid order!
                var res=grid.Select((p,idx)=>new{p,sc=idx+(float)(rng.NextDouble()*3.5-1.75)}).OrderBy(x=>x.sc).ToList();
                for(int k=0;k<Math.Min(f2SprintPts.Length,res.Count);k++)res[k].p.pts+=f2SprintPts[k];
            }
            SaveAcademyPool();
            OpenAcademyHub();
        });
        ChildText(f2SpBtn,186,46,"⚡ SIM SPRINT",0,0,186,46,15,F1ActiveInk,TextAnchor.MiddleCenter,true);

        var f2FtBtn=Block(screen,944,18,186,46,F1CardDark);SkinRound(f2FtBtn.GetComponent<Image>());
        f2FtBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
            var rng=new System.Random(Environment.TickCount);
            foreach(var p in academyPool){
                int gain=rng.Next(4,26)+(p.ovr-68)/2;
                p.pts+=Math.Max(2,gain);
                if(p.signed&&p.ovr<p.pot&&rng.Next(0,100)<45)p.ovr++;
            }
            SaveAcademyPool();
            OpenAcademyHub();
        });
        ChildText(f2FtBtn,186,46,"SIM FEATURE",0,0,186,46,15,F1RibbonCyan,TextAnchor.MiddleCenter,true);

        // Sub-Tabs: FORMULA 2 / FORMULA 3 / MY ACADEMY
        string[] tabs={"FORMULA 2","FORMULA 3","MY ACADEMY ("+academyPool.Count(p=>p.signed)+")"};
        F1SubTabBar(tabs,academyTab,24,104,idx=>{academyTab=idx;academySelected=0;OpenAcademyHub();});

        // Left Standings & Prospect List
        F1DarkCard(24,162,566,698,false,new Color(.09f,.10f,.15f,.95f));
        MenuText(screen,academyTab==0?"F2 CHAMPIONSHIP STANDINGS":academyTab==1?"F3 CHAMPIONSHIP STANDINGS":"SIGNED ACADEMY DRIVERS",46,178,522,30,18,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        MenuLine(46,214,522,1,F1Divider);
        int show=Math.Min(filtered.Count,6);
        for(int i=0;i<show;i++){
            int idx=i;var p=filtered[i];Color pc=TeamTint(p.colorHex);bool act=i==academySelected;
            float ry=226+i*102;
            F1DarkCard(40,ry,534,92,act,act?new Color(pc.r*.22f,pc.g*.22f,pc.b*.22f,.96f):F1CardRow,()=>{academySelected=idx;OpenAcademyHub();});
            MenuLine(40,ry+8,5,76,pc);
            DrawDriverPortrait(screen,54,ry+8,76,76,"acad_"+p.id,pc,new Color(.09f,.10f,.14f,1f),Color.Lerp(pc,White,.3f),p.seed,i%2==1);
            MenuText(screen,"P"+(i+1)+"  ·  "+p.series+"  ·  "+p.teamName.ToUpperInvariant(),142,ry+10,280,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            MenuText(screen,p.name.ToUpperInvariant(),142,ry+34,290,34,21,White,TextAnchor.MiddleLeft,true);
            MenuText(screen,p.signed?"★ ACADEMY SIGNED":"AVAILABLE SCOUT",142,ry+66,240,22,13,p.signed?F1Teal:F1Amber,TextAnchor.MiddleLeft,true);
            MenuText(screen,"OVR "+p.ovr,434,ry+14,124,28,19,White,TextAnchor.MiddleRight,true);
            MenuText(screen,p.pts+" PTS",434,ry+46,124,30,20,F1RibbonCyan,TextAnchor.MiddleRight,true);
        }

        // Right Bottom Selected Driver Development & Promotion Card (3D animated driver stands above!)
        F1DarkCard(616,490,960,370,false,new Color(.09f,.10f,.15f,.94f));
        MenuLine(616,490,960,5,tc);
        DrawDriverPortrait(screen,640,514,126,126,"acad_"+sel.id,tc,new Color(.09f,.10f,.14f,1f),Color.Lerp(tc,White,.3f),sel.seed,false);
        MenuText(screen,sel.series+" PROSPECT  ·  AGE "+sel.age+"  ·  #"+sel.number+"  ·  "+sel.teamName.ToUpperInvariant(),786,516,760,28,16,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        MenuText(screen,sel.name.ToUpperInvariant(),786,548,760,44,32,White,TextAnchor.MiddleLeft,true);
        MenuText(screen,"CURRENT OVR: "+sel.ovr+"   ·   POTENTIAL: "+sel.pot+"   ·   POINTS: "+sel.pts,786,598,760,32,20,F1Amber,TextAnchor.MiddleLeft,true);

        // Junior Training Bars
        MenuText(screen,"PACE & QUALIFYING",640,656,220,24,15,F1Sub);HqBar(640,684,290,8,Mathf.Clamp01((sel.ovr+2)/100f),tc);
        MenuText(screen,"RACECRAFT & OVERTAKING",950,656,240,24,15,F1Sub);HqBar(950,684,290,8,Mathf.Clamp01((sel.ovr-1)/100f),F1RibbonCyan);
        MenuText(screen,"POTENTIAL CEILING",1260,656,240,24,15,F1Sub);HqBar(1260,684,290,8,Mathf.Clamp01(sel.pot/100f),F1Amber);

        // Action Buttons: Sign / Train / Promote to F1 Seat
        HqButton(sel.signed?"RELEASE FROM ACADEMY":"SIGN TO ACADEMY",640,726,290,64,()=>{
            sel.signed=!sel.signed;SaveAcademyPool();OpenAcademyHub();
        },!sel.signed,true,18);

        HqButton(sel.ovr>=sel.pot?"MAX POTENTIAL":"TRAIN DRIVER (+1 OVR)",950,726,290,64,()=>{
            if(sel.signed&&sel.ovr<sel.pot){sel.ovr++;SaveAcademyPool();OpenAcademyHub();}
        },sel.signed&&sel.ovr<sel.pot,sel.signed&&sel.ovr<sel.pot,18);

        HqButton("PROMOTE TO F1 CAR 2",1260,726,290,64,()=>{
            if(sel.signed&&rosterData!=null&&team>=0&&team<rosterData.teams.Length){
                var t=rosterData.teams[team];
                if(t.drivers!=null&&t.drivers.Length>=2){
                    t.drivers[1].name=sel.name;
                    t.drivers[1].number=sel.number;
                    roster=new SeasonRoster(rosterData.teams,team,tuning);
                    if(custom!=null)roster.withCustom(custom);
                }
                OpenAcademyHub();
            }
        },sel.signed,sel.signed,18);

        MenuText(screen,sel.signed
            ?"Signed to your Young Driver Academy! Train them each round and promote them directly into your F1 Car 2 seat whenever ready."
            :"Sign this "+sel.series+" talent to your Young Driver Academy to unlock training and direct F1 promotion.",
            640,804,910,38,16,F1Sub,TextAnchor.MiddleLeft,false);
    }
}
}
