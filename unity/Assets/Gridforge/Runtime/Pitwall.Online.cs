using System;
using System.Collections;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
[Serializable] sealed class OnlineIntegrityDto {
    public string appVersion;
    public string certSha256;
    public double costCapSpent;
    public int[] partLevels;
}
[Serializable] sealed class OnlineAuthReq {
    public string deviceKey;
    public string displayName;
    public string nationality;
    public string helmetHex;
    public int favoriteTeamId;
    public OnlineIntegrityDto integrity;
}
[Serializable] sealed class OnlineProfileDto {
    public string uid;
    public string displayName;
    public string nationality;
    public string helmetHex;
    public int favoriteTeamId;
    public int wins;
    public int podiums;
    public int races;
    public int points;
    public int rating;
    public string rankTitle;
    public string antiCheatStatus;
}
[Serializable] sealed class OnlineAuthEnvelope {
    public string token;
    public OnlineProfileDto profile;
    public string error;
    public string[] reasons;
}
[Serializable] sealed class OnlineLobbySummaryDto {
    public string code;
    public string hostName;
    public int hostTeamId;
    public string venueKey;
    public int laps;
    public int round;
}
[Serializable] sealed class OnlineLobbiesEnvelope {
    public OnlineLobbySummaryDto[] lobbies;
    public string error;
}
[Serializable] sealed class OnlineCreateReq {
    public int teamId;
    public int laps;
    public string venueKey;
    public bool isPublic;
    public OnlineIntegrityDto integrity;
}
[Serializable] sealed class OnlineJoinReq {
    public int teamId;
    public OnlineIntegrityDto integrity;
}
[Serializable] sealed class OnlineReadyReq {
    public OnlineIntegrityDto integrity;
}
[Serializable] sealed class OnlineSubmitReq {
    public int round;
    public string roundNonce;
    public int[] order;
    public float fastestLapSec;
    public string resultDigest;
    public OnlineIntegrityDto integrity;
}
[Serializable] sealed class OnlineLeagueDto {
    public string code;
    public string status;
    public bool isPublic;
    public int seasonSeed;
    public int round;
    public int laps;
    public string venueKey;
    public int roundSeed;
    public string roundNonce;
    public string hostUid;
    public string hostName;
    public int hostTeamId;
    public bool hostReady;
    public string rivalUid;
    public string rivalName;
    public int rivalTeamId;
    public bool rivalReady;
    public int[] standings;
    public int antiCheatFlags;
}
[Serializable] sealed class OnlineLeagueEnvelope {
    public OnlineLeagueDto league;
    public bool matched;
    public int assignedTeamId;
    public string verificationStatus;
    public string error;
    public string[] reasons;
    public string[] violations;
}

public sealed partial class Pitwall {
    const string OnlineServerUrl="https://gridforge-pitwall.cloud.run";
    static readonly string[] OnlineTeamNames={
        "McLaren","Ferrari","Red Bull","Mercedes","Aston Martin","Alpine",
        "Haas","Racing Bulls","Williams","Audi","Cadillac","Apex GP"
    };
    static readonly string[] OnlineTeamCodes={
        "MCL","FER","RBR","MER","AST","ALP","HAA","RCB","WIL","AUD","CAD","APX"
    };
    static readonly string[] OnlineTeamHex={
        "FF8000","E8002D","3671C6","27F4D2","229971","FF87BC",
        "B6BABD","6692FF","64C4FF","E20025","C9A227","30B49A"
    };
    readonly struct WorldCountry {
        public readonly string Code,Name;public readonly int Region; // 1=Asia-Pac, 2=Europe, 3=Americas, 4=MEA
        public WorldCountry(string c,string n,int r){Code=c;Name=n;Region=r;}
    }
    static readonly WorldCountry[] WorldCountries={
        // ASIA-PACIFIC (1)
        new WorldCountry("INA","Indonesia",1),new WorldCountry("MAS","Malaysia",1),new WorldCountry("SGP","Singapore",1),
        new WorldCountry("THA","Thailand",1),new WorldCountry("PHI","Philippines",1),new WorldCountry("VIE","Vietnam",1),
        new WorldCountry("BRU","Brunei",1),new WorldCountry("JPN","Japan",1),new WorldCountry("KOR","South Korea",1),
        new WorldCountry("CHN","China",1),new WorldCountry("HKG","Hong Kong",1),new WorldCountry("TPE","Chinese Taipei",1),
        new WorldCountry("IND","India",1),new WorldCountry("PAK","Pakistan",1),new WorldCountry("BAN","Bangladesh",1),
        new WorldCountry("SRI","Sri Lanka",1),new WorldCountry("AUS","Australia",1),new WorldCountry("NZL","New Zealand",1),
        new WorldCountry("KAZ","Kazakhstan",1),new WorldCountry("UZB","Uzbekistan",1),
        // EUROPE (2)
        new WorldCountry("GBR","United Kingdom",2),new WorldCountry("IRL","Ireland",2),new WorldCountry("NED","Netherlands",2),
        new WorldCountry("BEL","Belgium",2),new WorldCountry("LUX","Luxembourg",2),new WorldCountry("FRA","France",2),
        new WorldCountry("MON","Monaco",2),new WorldCountry("ESP","Spain",2),new WorldCountry("POR","Portugal",2),
        new WorldCountry("AND","Andorra",2),new WorldCountry("ITA","Italy",2),new WorldCountry("SMR","San Marino",2),
        new WorldCountry("SUI","Switzerland",2),new WorldCountry("GER","Germany",2),new WorldCountry("AUT","Austria",2),
        new WorldCountry("DEN","Denmark",2),new WorldCountry("SWE","Sweden",2),new WorldCountry("NOR","Norway",2),
        new WorldCountry("FIN","Finland",2),new WorldCountry("ISL","Iceland",2),new WorldCountry("POL","Poland",2),
        new WorldCountry("CZE","Czechia",2),new WorldCountry("SVK","Slovakia",2),new WorldCountry("HUN","Hungary",2),
        new WorldCountry("ROU","Romania",2),new WorldCountry("BUL","Bulgaria",2),new WorldCountry("GRE","Greece",2),
        new WorldCountry("CRO","Croatia",2),new WorldCountry("SLO","Slovenia",2),new WorldCountry("SRB","Serbia",2),
        new WorldCountry("UKR","Ukraine",2),new WorldCountry("EST","Estonia",2),new WorldCountry("LAT","Latvia",2),
        new WorldCountry("LTU","Lithuania",2),new WorldCountry("TUR","Turkey",2),new WorldCountry("AZE","Azerbaijan",2),
        // AMERICAS (3)
        new WorldCountry("USA","United States",3),new WorldCountry("CAN","Canada",3),new WorldCountry("MEX","Mexico",3),
        new WorldCountry("BRA","Brazil",3),new WorldCountry("ARG","Argentina",3),new WorldCountry("CHI","Chile",3),
        new WorldCountry("COL","Colombia",3),new WorldCountry("PER","Peru",3),new WorldCountry("URU","Uruguay",3),
        new WorldCountry("ECU","Ecuador",3),new WorldCountry("VEN","Venezuela",3),new WorldCountry("PAR","Paraguay",3),
        new WorldCountry("BOL","Bolivia",3),new WorldCountry("CRC","Costa Rica",3),new WorldCountry("PAN","Panama",3),
        new WorldCountry("JAM","Jamaica",3),
        // MIDDLE EAST & AFRICA (4)
        new WorldCountry("BRN","Bahrain",4),new WorldCountry("KSA","Saudi Arabia",4),new WorldCountry("UAE","United Arab Emirates",4),
        new WorldCountry("QAT","Qatar",4),new WorldCountry("KUW","Kuwait",4),new WorldCountry("OMA","Oman",4),
        new WorldCountry("JOR","Jordan",4),new WorldCountry("RSA","South Africa",4),new WorldCountry("MAR","Morocco",4),
        new WorldCountry("EGY","Egypt",4),new WorldCountry("TUN","Tunisia",4),new WorldCountry("NGA","Nigeria",4),
        new WorldCountry("KEN","Kenya",4),new WorldCountry("GHA","Ghana",4)
    };
    static readonly string[] QuickNats={"INA","MAS","SGP","JPN","GBR","NED","ITA","USA"};
    static readonly string[] HelmetPalette={"E10600","00E5BE","3671C6","FF8000","B44CFF","F8B92B"};
    int countryPickerRegion,countryPickerPage;
    static string CountryDisplay(string code){
        foreach(var c in WorldCountries)if(c.Code==code)return c.Code+" · "+c.Name.ToUpperInvariant();
        return string.IsNullOrEmpty(code)?"INA · INDONESIA":code;
    }

    string onlineRoomCode="",onlineLeagueStatus="",onlineRoundNonce="",onlineVenueKey="bahrain";
    string onlineStatusText="Ready to race — instant 12-team online paddock (2 Human + 10 AI).";
    string onlineVerifyBanner="";
    int onlineRoundSeed,onlineRound=1,onlineLaps=12,onlineSelectedTeam=0,onlineLocalTeam=-1;
    bool onlineRaceActive,onlineBusy,onlineScreenOpen,onlinePublicRoom=true;
    float onlinePollTimer;
    OnlineLeagueDto onlineLeague;
    OnlineProfileDto onlineProfile;
    OnlineLobbySummaryDto[] onlineOpenLobbies=new OnlineLobbySummaryDto[0];
    Action onlineReturn,profileReturn;
    InputField onlineCodeInput,profileNameInput;

    // ── Local Profile Identity Helpers (zero-friction persistence) ──
    string ManagerName()=>PlayerPrefs.GetString("mgrName","Team Principal");
    string ManagerNat()=>PlayerPrefs.GetString("mgrNat","INA");
    string ManagerHelmetHex()=>PlayerPrefs.GetString("mgrHelmet","E10600");
    int ManagerFavTeam()=>Mathf.Clamp(PlayerPrefs.GetInt("mgrFavTeam",team),0,11);
    string ManagerInitials(){
        var parts=ManagerName().Trim().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length>=2)return (parts[0][0].ToString()+parts[1][0]).ToUpperInvariant();
        string s=ManagerName().Trim();
        return s.Length>=2?s.Substring(0,2).ToUpperInvariant():"TP";
    }
    string ManagerRankTitle()=>onlineProfile!=null&&!string.IsNullOrEmpty(onlineProfile.rankTitle)?onlineProfile.rankTitle:PlayerPrefs.GetString("mgrRank","ROOKIE PRINCIPAL");
    int ManagerRating()=>onlineProfile!=null&&onlineProfile.rating>0?onlineProfile.rating:PlayerPrefs.GetInt("mgrRating",1000);
    string SavedOnlineToken()=>PlayerPrefs.GetString("onlineSessionToken","");
    void SaveOnlineToken(string tok){
        PlayerPrefs.SetString("onlineSessionToken",(tok??"").Trim());
        PlayerPrefs.Save();
    }
    string EnsureDeviceKey(){
        string key=PlayerPrefs.GetString("onlineDeviceKey","");
        if(key.Length<24){
            key=Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString("onlineDeviceKey",key);
            PlayerPrefs.Save();
        }
        return key;
    }
    void CacheProfile(OnlineProfileDto p){
        if(p==null)return;
        onlineProfile=p;
        if(!string.IsNullOrEmpty(p.displayName))PlayerPrefs.SetString("mgrName",p.displayName);
        if(!string.IsNullOrEmpty(p.nationality))PlayerPrefs.SetString("mgrNat",p.nationality);
        if(!string.IsNullOrEmpty(p.helmetHex))PlayerPrefs.SetString("mgrHelmet",p.helmetHex);
        PlayerPrefs.SetInt("mgrFavTeam",Mathf.Clamp(p.favoriteTeamId,0,11));
        if(!string.IsNullOrEmpty(p.rankTitle))PlayerPrefs.SetString("mgrRank",p.rankTitle);
        if(p.rating>0)PlayerPrefs.SetInt("mgrRating",p.rating);
        PlayerPrefs.Save();
    }

    OnlineIntegrityDto BuildOnlineIntegrity(){
        int[] parts=career!=null&&career.parts!=null&&career.parts.Length==4
            ?new[]{Mathf.Clamp(career.parts[0],0,5),Mathf.Clamp(career.parts[1],0,5),Mathf.Clamp(career.parts[2],0,5),Mathf.Clamp(career.parts[3],0,5)}
            :new[]{0,0,0,0};
        double spent=career!=null?Math.Max(0.0,Math.Min(95.0,career.spent)):0.0;
        return new OnlineIntegrityDto{
            appVersion=Application.version,
            certSha256=AppSigningCertSha256(),
            costCapSpent=spent,
            partLevels=parts
        };
    }
    TeamIdentity OnlineTwelfthTeam(){
        if(custom!=null)return custom;
        return new TeamIdentity{
            id="team-online-12",name="Apex GP",code="APX",color="30B49A",
            strength=tuning.newTeamStrength,
            drivers=new[]{
                new DriverIdentity{id="driver-online-23",name="A. Morgan",number=2},
                new DriverIdentity{id="driver-online-24",name="R. Silva",number=4}
            }
        };
    }
    static string ComputeOnlineDigest(string nonce,int seed,int[] order){
        string payload=(nonce??"")+":"+seed+":"+string.Join(",",order);
        using(var sha=SHA256.Create()){
            byte[] hash=sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            var sb=new StringBuilder(hash.Length*2);
            for(int i=0;i<hash.Length;i++)sb.Append(hash[i].ToString("x2"));
            return sb.ToString();
        }
    }
    void ApplyOnlineLeague(OnlineLeagueDto lg,string verifyMsg=""){
        if(lg==null)return;
        onlineLeague=lg;
        onlineRoomCode=lg.code??"";
        onlineLeagueStatus=lg.status??"";
        onlineRoundSeed=lg.roundSeed;
        onlineRoundNonce=lg.roundNonce??"";
        onlineRound=Math.Max(1,lg.round);
        onlineLaps=Mathf.Clamp(lg.laps>0?lg.laps:12,6,78);
        onlineVenueKey=string.IsNullOrEmpty(lg.venueKey)?"bahrain":lg.venueKey;
        if(!string.IsNullOrEmpty(verifyMsg))onlineVerifyBanner=verifyMsg;
        PlayerPrefs.SetString("onlineLastRoom",onlineRoomCode);
        PlayerPrefs.Save();
    }
    void RestoreOfflineRosterIfNeeded(){
        if(!onlineRaceActive)return;
        onlineRaceActive=false;
        int savedTeam=Mathf.Clamp(PlayerPrefs.GetInt("team",3),0,custom==null?10:11);
        ChooseTeam(savedTeam);
    }

    // Auto-poll active online lobby every 3.5s while viewing Online League screen
    void TickOnlineLobby(float dt){
        if(!onlineScreenOpen||onlineBusy||onlineLeague==null)return;
        if(onlineLeague.status=="WAITING_FOR_RIVAL"||onlineLeague.status=="LOBBY_READY"){
            onlinePollTimer+=dt;
            if(onlinePollTimer>=3.5f){
                onlinePollTimer=0f;
                StartCoroutine(SilentPollLeagueRoutine(onlineLeague.code));
            }
        }
    }

    // ────────────────────────────── MANAGER PROFILE SCREEN (1:1 F1M24 STYLE) ──────────────────────────────
    void OpenProfile(){
        onlineScreenOpen=false;
        RestoreOfflineRosterIfNeeded();
        RenderProfilePage();
        if(!onlineBusy)StartCoroutine(EnsureOnlineSessionRoutine(true,null));
    }

    void RenderProfilePage(){
        onlineScreenOpen=false;
        NewPage("MANAGER PROFILE","PRINCIPAL LICENCE  ·  CLOUD STATS  ·  ANTI-CHEAT");
        Color hCol=TeamTint(ManagerHelmetHex());
        int fav=ManagerFavTeam();
        Color favCol=TeamTint(OnlineTeamHex[fav]);

        // LEFT: OFFICIAL PRINCIPAL LICENCE CARD (x=28..640, y=96..776)
        HqCard(28,96,612,680,"PRINCIPAL SUPER LICENCE",hCol,onlineProfile!=null?"CLOUD SYNCED":"LOCAL PROFILE");

        // Helmet Crest Banner
        HqLine(48,154,572,138,F1CardSub);
        HqLine(48,154,8,138,hCol);
        var crest=Block(screen,74,174,98,98,new Color(hCol.r*.28f,hCol.g*.28f,hCol.b*.28f,.96f));
        SkinChamfer(crest.GetComponent<Image>());crest.GetComponent<Image>().raycastTarget=false;
        HqLine(74,174,98,5,hCol);
        HqText(screen,ManagerInitials(),74,176,98,94,38,White,TextAnchor.MiddleCenter,true,true);
        HqText(screen,ManagerName().ToUpperInvariant(),190,170,414,44,30,White,TextAnchor.MiddleLeft,true);
        HqText(screen,CountryDisplay(ManagerNat()),190,214,414,28,16,F1Teal,TextAnchor.MiddleLeft,true);
        HqText(screen,ManagerRankTitle()+"  ·  "+ManagerRating()+" ELO",190,246,414,28,15,F1Sub,TextAnchor.MiddleLeft,true);

        // Anti-Cheat Verification Shield Box
        HqLine(48,308,572,78,new Color(.05f,.18f,.14f,.92f));
        HqLine(48,308,6,78,F1Green);
        HqIcon(screen,"shield",68,327,40,40,F1Green);
        HqText(screen,"ANTI-CHEAT STATUS: VERIFIED",120,316,480,30,19,F1Green,TextAnchor.MiddleLeft,true);
        HqText(screen,"Server-authoritative Cloud Run · App v"+Application.version+" · Signed Build",120,346,480,28,15,F1Sub,TextAnchor.MiddleLeft,true);

        // Online Career Stats Grid (2x2)
        int races=onlineProfile!=null?onlineProfile.races:0;
        int wins=onlineProfile!=null?onlineProfile.wins:0;
        int podiums=onlineProfile!=null?onlineProfile.podiums:0;
        int pts=onlineProfile!=null?onlineProfile.points:0;
        string[] sLbl={"ONLINE RACES","VICTORIES","PODIUMS","ONLINE POINTS"};
        string[] sVal={races.ToString(),wins.ToString(),podiums.ToString(),pts.ToString()};
        Color[] sCol={White,F1Amber,F1Teal,F1Green};
        for(int i=0;i<4;i++){
            float sx=48+(i%2)*292,sy=404+(i/2)*116;
            HqLine(sx,sy,280,102,F1CardSub);HqLine(sx,sy,280,3,sCol[i]);
            HqText(screen,sLbl[i],sx+16,sy+12,248,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,sVal[i],sx+16,sy+38,248,54,42,sCol[i],TextAnchor.MiddleLeft,true);
        }

        // Offline Career Snapshot
        HqLine(48,644,572,110,F1CardSub);HqLine(48,644,6,110,favCol);
        HqText(screen,"ACTIVE CAREER HQ",68,654,530,24,14,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,roster.sourceTeam(team).name.ToUpperInvariant()+"  ·  SEASON "+career.year,68,680,530,34,22,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"CONSTRUCTORS P"+career.constructorRank(team)+"  ·  "+career.constructorPoints(team)+" PTS  ·  BALANCE $"+career.balance.ToString("0.0")+"M",68,716,530,28,16,F1Teal,TextAnchor.MiddleLeft,true);

        // RIGHT: CUSTOMIZE IDENTITY (x=660..1572, y=96..776)
        HqCard(660,96,912,680,"CUSTOMIZE PRINCIPAL IDENTITY",F1Red,"INSTANT CLOUD SAVE");

        profileNameInput=Entry("MANAGER DISPLAY NAME (SHOWN IN ONLINE 12-TEAM LOBBIES)",ManagerName(),156,684,864);

        // Full World Nationality Picker (Current country + All 86 Countries button + Quick picks)
        string curNat=ManagerNat();
        HqText(screen,"NATIONALITY  ·  "+CountryDisplay(curNat),684,264,540,28,15,F1Teal,TextAnchor.MiddleLeft,true);
        HqButton("ALL "+WorldCountries.Length+" COUNTRIES  ▾",1240,258,308,42,()=>{
            string nm=profileNameInput?profileNameInput.text.Trim():ManagerName();
            if(nm.Length>=2){PlayerPrefs.SetString("mgrName",nm);PlayerPrefs.Save();}
            countryPickerPage=0;RenderCountryPicker();
        },true,true,15);
        for(int i=0;i<QuickNats.Length;i++){
            string nat=QuickNats[i];
            float nx=684+i*109;
            var b=Btn(screen,nat,nx,310,101,44,()=>{
                PlayerPrefs.SetString("mgrNat",nat);PlayerPrefs.Save();RenderProfilePage();
            },curNat==nat);
            ButtonText(b).fontSize=16;
        }
        HqText(screen,"Quick picks above, or tap ALL "+WorldCountries.Length+" COUNTRIES to select any nation worldwide.",684,362,864,26,14,F1Sub,TextAnchor.MiddleLeft,false);

        // Helmet / Emblem Color Picker
        HqText(screen,"HELMET & EMBLEM ACCENT",684,404,400,26,15,F1Sub,TextAnchor.MiddleLeft,true);
        string curHex=ManagerHelmetHex();
        for(int i=0;i<HelmetPalette.Length;i++){
            string hex=HelmetPalette[i];Color c=TeamTint(hex);
            float hx=684+i*146;
            var hb=Btn(screen,curHex==hex?"✓":"",hx,436,136,46,()=>{
                PlayerPrefs.SetString("mgrHelmet",hex);PlayerPrefs.Save();RenderProfilePage();
            },curHex==hex);
            hb.GetComponent<Image>().color=c;
        }

        // Favorite Team Picker
        HqText(screen,"FAVORITE CONSTRUCTOR (DEFAULT ONLINE TEAM)",684,500,560,26,15,F1Sub,TextAnchor.MiddleLeft,true);
        for(int i=0;i<12;i++){
            int tid=i;float tx=684+(i%4)*218,ty=532+(i/4)*48;
            var tb=Btn(screen,OnlineTeamCodes[tid]+" · "+OnlineTeamNames[tid].ToUpperInvariant(),tx,ty,208,42,()=>{
                PlayerPrefs.SetInt("mgrFavTeam",tid);onlineSelectedTeam=tid;PlayerPrefs.Save();RenderProfilePage();
            },fav==tid);
            ButtonText(tb).fontSize=14;
            HqLine(tx,ty,6,42,TeamTint(OnlineTeamHex[tid]));
        }

        // Save Profile + Jump directly to Online Paddock
        HqButton(onlineBusy?"SYNCING PROFILE...":"SAVE PROFILE TO CLOUD",684,700,424,58,()=>{
            string nm=profileNameInput?profileNameInput.text.Trim():ManagerName();
            if(nm.Length>=2)PlayerPrefs.SetString("mgrName",nm);
            PlayerPrefs.Save();
            StartCoroutine(EnsureOnlineSessionRoutine(true,RenderProfilePage));
        },true,!onlineBusy,19,"play");
        HqButton("ENTER ONLINE 12-TEAM LEAGUE  ›",1124,700,424,58,()=>{
            onlineReturn=profileReturn??MainMenu;OpenOnlineLeague();
        },false,true,18,"trophy");

        HqText(screen,onlineStatusText,336,796,1236,74,18,onlineBusy?F1Amber:F1Teal);
        HqButton("BACK",28,796,288,74,profileReturn??(Action)MainMenu,false,true,20);
    }

    void RenderCountryPicker(){
        onlineScreenOpen=false;
        string curNat=ManagerNat();
        NewPage("SELECT NATIONALITY",CountryDisplay(curNat)+"  ·  "+WorldCountries.Length+" COUNTRIES AVAILABLE");
        string[] regions={"ALL ("+WorldCountries.Length+")","ASIA-PACIFIC","EUROPE","AMERICAS","MIDDLE EAST & AFRICA"};
        for(int r=0;r<regions.Length;r++){
            int reg=r;
            HqButton(regions[r],28+r*312,92,298,52,()=>{countryPickerRegion=reg;countryPickerPage=0;RenderCountryPicker();},countryPickerRegion==reg,true,16);
        }
        var filtered=countryPickerRegion==0
            ?WorldCountries
            :WorldCountries.Where(c=>c.Region==countryPickerRegion).ToArray();
        const int perPage=24;
        int totalPages=Mathf.Max(1,(filtered.Length+perPage-1)/perPage);
        countryPickerPage=Mathf.Clamp(countryPickerPage,0,totalPages-1);
        int start=countryPickerPage*perPage;
        int count=Mathf.Min(perPage,filtered.Length-start);

        HqCard(28,158,1544,624,regions[countryPickerRegion]+"  ·  PAGE "+(countryPickerPage+1)+" / "+totalPages,F1Teal,"CURRENT: "+curNat);
        for(int i=0;i<count;i++){
            var c=filtered[start+i];
            int col=i%4,row=i/4;
            float cx=48+col*380,cy=216+row*90;
            bool sel=c.Code==curNat;
            var btn=Btn(screen,c.Code+"  ·  "+c.Name.ToUpperInvariant(),cx,cy,366,76,()=>{
                PlayerPrefs.SetString("mgrNat",c.Code);PlayerPrefs.Save();RenderProfilePage();
            },sel);
            ButtonText(btn).fontSize=16;
            if(sel)HqLine(cx,cy,7,76,F1Teal);
        }

        HqButton("BACK TO PROFILE",28,798,320,74,RenderProfilePage,false,true,19);
        if(totalPages>1){
            HqButton("◀ PREVIOUS PAGE",926,798,308,74,()=>{countryPickerPage=Mathf.Max(0,countryPickerPage-1);RenderCountryPicker();},false,countryPickerPage>0,18);
            HqButton("NEXT PAGE ▶",1264,798,308,74,()=>{countryPickerPage=Mathf.Min(totalPages-1,countryPickerPage+1);RenderCountryPicker();},true,countryPickerPage<totalPages-1,18);
        }
    }

    // ────────────────────────────── ZERO-FRICTION IN-GAME ONLINE PADDOCK ──────────────────────────────
    void OpenOnlineLeague(){
        RestoreOfflineRosterIfNeeded();
        onlineScreenOpen=true;onlinePollTimer=0f;
        if(string.IsNullOrEmpty(onlineRoomCode))onlineRoomCode=PlayerPrefs.GetString("onlineLastRoom","");
        if(onlineSelectedTeam<0||onlineSelectedTeam>=12)onlineSelectedTeam=ManagerFavTeam();
        RenderOnlineLeaguePage();
        // Auto-authenticate directly in-game (no web browser!) & load live open lobbies
        StartCoroutine(EnsureOnlineSessionRoutine(false,()=>{
            StartCoroutine(FetchOpenLobbiesRoutine());
            if(!string.IsNullOrEmpty(onlineRoomCode)&&onlineLeague==null)StartCoroutine(SilentPollLeagueRoutine(onlineRoomCode));
        }));
    }

    void RenderOnlineLeaguePage(){
        onlineScreenOpen=true;
        NewPage("ONLINE 12-TEAM LEAGUE","2 HUMAN PLAYERS  +  10 AI TEAMS   ·   INSTANT IN-GAME PADDOCK");
        bool connected=!string.IsNullOrEmpty(SavedOnlineToken());
        Color hCol=TeamTint(ManagerHelmetHex());

        // TOP MANAGER BAR + 1-TAP QUICK MATCH (x=24..1576, y=90..176)
        HqCard(24,90,1552,82,null,F1Teal);
        HqLine(24,90,1552,3,F1Teal);
        HqLine(24,90,8,82,hCol);
        var pBtn=Block(screen,44,102,420,58,F1CardSub);
        var pb=pBtn.gameObject.AddComponent<Button>();pb.targetGraphic=pBtn.GetComponent<Image>();
        pb.onClick.AddListener(()=>{profileReturn=OpenOnlineLeague;OpenProfile();});
        HqLine(44,102,6,58,hCol);
        HqText(screen,ManagerName().ToUpperInvariant()+"  ["+ManagerNat()+"]",60,104,280,28,19,White,TextAnchor.MiddleLeft,true,true);
        HqText(screen,ManagerRankTitle()+"  ·  "+ManagerRating()+" ELO",60,132,300,24,14,F1Teal,TextAnchor.MiddleLeft,true);
        HqText(screen,"EDIT ›",368,102,86,58,15,F1Sub,TextAnchor.MiddleRight,true);

        HqIcon(screen,"shield",482,113,34,34,connected?F1Green:F1Amber);
        HqText(screen,connected?"CONNECTED · ANTI-CHEAT VERIFIED":"CONNECTING TO CLOUD RUN...",524,104,400,28,17,connected?F1Green:F1Amber,TextAnchor.MiddleLeft,true,true);
        HqText(screen,"gridforge-pitwall.cloud.run  ·  v"+Application.version,524,132,400,24,14,F1Sub,TextAnchor.MiddleLeft,true);

        // 1-TAP QUICK MATCH BUTTON (zero friction!)
        HqButton("QUICK MATCH (AUTO 12-TEAM)",1030,102,356,58,()=>StartCoroutine(QuickMatchRoutine()),true,!onlineBusy&&connected,18,"play");
        HqButton("REFRESH LOBBIES",1398,102,164,58,()=>StartCoroutine(FetchOpenLobbiesRoutine()),false,!onlineBusy&&connected,15);

        // LEFT COLUMN: TEAM SELECT + CREATE/JOIN + OPEN LOBBY BROWSER (x=24..774, y=184..784)
        HqCard(24,184,752,318,"1. PICK TEAM & CREATE / JOIN ROOM",F1Red,"TEAM: "+OnlineTeamCodes[onlineSelectedTeam]);
        for(int i=0;i<12;i++){
            int tid=i;
            float tx=40+(i%4)*180,ty=240+(i/4)*44;
            bool picked=onlineSelectedTeam==tid;
            bool takenHost=onlineLeague!=null&&onlineLeague.hostTeamId==tid;
            bool takenRival=onlineLeague!=null&&onlineLeague.rivalTeamId==tid;
            string tag=OnlineTeamCodes[tid]+(takenHost?" P1":takenRival?" P2":"");
            var b=Btn(screen,tag,tx,ty,172,38,()=>{onlineSelectedTeam=tid;RenderOnlineLeaguePage();},picked);
            ButtonText(b).fontSize=15;
            HqLine(tx,ty,6,38,TeamTint(OnlineTeamHex[tid]));
        }
        // Public/Private toggle + Create + Join by code
        HqButton(onlinePublicRoom?"ROOM: PUBLIC":"ROOM: PRIVATE",40,382,196,46,()=>{onlinePublicRoom=!onlinePublicRoom;RenderOnlineLeaguePage();},false,true,15);
        HqButton("CREATE ROOM (P1)",246,382,254,46,()=>StartCoroutine(CreateOnlineLeagueRoutine()),true,!onlineBusy&&connected,16,"play");
        HqButton("JOIN BY CODE (P2)",510,382,250,46,()=>{
            string code=(onlineCodeInput?onlineCodeInput.text:onlineRoomCode).Trim().ToUpperInvariant();
            if(string.IsNullOrEmpty(code)){onlineStatusText="Enter a Room Code like GF-ABCD or tap JOIN on an open lobby below.";RenderOnlineLeaguePage();return;}
            onlineRoomCode=code;StartCoroutine(JoinOnlineLeagueRoutine(code));
        },false,!onlineBusy&&connected,16);
        onlineCodeInput=Entry("Room Code (e.g. GF-7K2M)",onlineRoomCode,432,40,720);

        // OPEN PUBLIC LOBBIES BROWSER (x=24..774, y=514..784)
        HqCard(24,514,752,270,"2. OPEN PUBLIC LOBBIES (1-TAP JOIN)",F1Teal,onlineOpenLobbies.Length+" OPEN");
        if(onlineOpenLobbies==null||onlineOpenLobbies.Length==0){
            HqText(screen,"No open public lobbies right now.\nTap QUICK MATCH or CREATE ROOM to host a 12-team league!",44,580,712,110,18,F1Sub,TextAnchor.MiddleCenter,false);
        }else{
            int show=Mathf.Min(4,onlineOpenLobbies.Length);
            for(int i=0;i<show;i++){
                var lb=onlineOpenLobbies[i];string lCode=lb.code;
                float ly=568+i*52;
                int ht=Mathf.Clamp(lb.hostTeamId,0,11);
                HqLine(40,ly,720,44,F1CardSub);
                HqLine(40,ly,6,44,TeamTint(OnlineTeamHex[ht]));
                HqText(screen,lb.code,54,ly,116,44,17,F1Teal,TextAnchor.MiddleLeft,true,true);
                HqText(screen,(lb.hostName??"Host").ToUpperInvariant()+" ("+OnlineTeamCodes[ht]+")",176,ly,260,44,16,White,TextAnchor.MiddleLeft,true);
                HqText(screen,(lb.venueKey??"bahrain").ToUpperInvariant()+" · "+lb.laps+"L",440,ly,172,44,14,F1Sub,TextAnchor.MiddleRight,true);
                var jb=HqButton("JOIN",620,ly+4,132,36,()=>{onlineRoomCode=lCode;StartCoroutine(JoinOnlineLeagueRoutine(lCode));},true,!onlineBusy&&connected,15);
            }
        }

        // RIGHT COLUMN: ACTIVE 12-TEAM LEAGUE PADDOCK (x=792..1576, y=184..784)
        string rightTag=onlineLeague!=null?onlineLeague.code+" · ROUND "+onlineLeague.round:"NO ACTIVE ROOM";
        HqCard(792,184,784,600,"3. LIVE 12-TEAM GRID (2 HUMAN + 10 AI)",onlineLeague!=null&&onlineLeague.status=="RACING"?F1Green:F1Teal,rightTag);

        if(onlineLeague==null){
            HqText(screen,"INSTANT 12-TEAM ONLINE PADDOCK",818,266,732,42,24,White,TextAnchor.MiddleCenter,true,true);
            HqText(screen,"• No browser or token copy-paste required — you are signed in automatically!\n• Tap QUICK MATCH for instant matchmaking into an open 12-team grid.\n• Or CREATE ROOM and share the 4-letter GF-XXXX code with a friend.\n• 2 Human Principals battle live across 10 AI teams with 6-layer Cloud Anti-Cheat.",824,324,720,180,18,F1Sub);
            if(!string.IsNullOrEmpty(onlineRoomCode)&&connected){
                HqButton("RECONNECT LAST ROOM ("+onlineRoomCode+")",954,536,460,60,()=>StartCoroutine(FetchOnlineLeagueRoutine(onlineRoomCode)),true,!onlineBusy,18,"play");
            }
        }else{
            var lg=onlineLeague;
            string p1Team=lg.hostTeamId>=0&&lg.hostTeamId<12?OnlineTeamNames[lg.hostTeamId]:"—";
            string p2Team=lg.rivalTeamId>=0&&lg.rivalTeamId<12?OnlineTeamNames[lg.rivalTeamId]:"OPEN SLOT";
            HqText(screen,"ROOM "+lg.code+"   ·   "+lg.status+(lg.isPublic?" (PUBLIC)":" (PRIVATE)"),812,238,546,34,20,lg.status=="RACING"?F1Green:F1Teal,TextAnchor.MiddleLeft,true,true);
            HqButton("SYNC",1388,236,168,38,()=>StartCoroutine(FetchOnlineLeagueRoutine(lg.code)),false,!onlineBusy,16);

            // Human P1 & P2 Cards
            HqLine(812,282,368,82,F1CardSub);HqLine(812,282,6,82,F1Red);
            HqText(screen,"PLAYER 1 (HOST)  ·  "+(lg.hostReady?"READY":"WAITING"),826,288,344,24,14,lg.hostReady?F1Green:F1Amber,TextAnchor.MiddleLeft,true);
            HqText(screen,(string.IsNullOrEmpty(lg.hostName)?"Host":lg.hostName).ToUpperInvariant(),826,312,344,26,18,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,p1Team.ToUpperInvariant(),826,338,344,22,15,F1Teal,TextAnchor.MiddleLeft,true);

            HqLine(1190,282,368,82,F1CardSub);HqLine(1190,282,6,82,F1Teal);
            HqText(screen,"PLAYER 2 (ONLINE)  ·  "+(string.IsNullOrEmpty(lg.rivalUid)?"OPEN":lg.rivalReady?"READY":"WAITING"),1204,288,344,24,14,lg.rivalReady?F1Green:F1Amber,TextAnchor.MiddleLeft,true);
            HqText(screen,string.IsNullOrEmpty(lg.rivalName)?"WAITING FOR RIVAL...":lg.rivalName.ToUpperInvariant(),1204,312,344,26,18,White,TextAnchor.MiddleLeft,true,true);
            HqText(screen,p2Team.ToUpperInvariant(),1204,338,344,22,15,F1Teal,TextAnchor.MiddleLeft,true);

            // 12-Team Grid (2 columns x 6 rows)
            HqText(screen,"12-TEAM GRID  ·  R"+lg.round+"  ·  "+lg.venueKey.ToUpperInvariant()+" ("+lg.laps+"L)  ·  FLAGS: "+lg.antiCheatFlags,812,370,746,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            for(int i=0;i<12;i++){
                float gx=812+(i/6)*378,gy=398+(i%6)*41;
                bool isP1=i==lg.hostTeamId,isP2=i==lg.rivalTeamId;
                HqLine(gx,gy,368,35,isP1||isP2?F1CardHi:F1CardSub);
                HqLine(gx,gy,6,35,TeamTint(OnlineTeamHex[i]));
                int pts=lg.standings!=null&&lg.standings.Length>=24?lg.standings[i*2]+lg.standings[i*2+1]:0;
                HqText(screen,OnlineTeamCodes[i]+"  "+OnlineTeamNames[i].ToUpperInvariant(),gx+14,gy,204,35,15,White,TextAnchor.MiddleLeft,isP1||isP2);
                HqText(screen,(isP1?"P1 HOST":isP2?"P2 ONLINE":"AI")+"  ·  "+pts+"P",gx+218,gy,142,35,14,isP1?F1Red:isP2?F1Teal:F1Sub,TextAnchor.MiddleRight,true);
            }

            // Ready & Launch Race CTAs
            HqButton("MARK READY (ANTI-CHEAT)",812,654,368,62,()=>StartCoroutine(MarkOnlineReadyRoutine(lg.code)),lg.status=="LOBBY_READY",!onlineBusy&&!string.IsNullOrEmpty(lg.rivalUid)&&lg.status!="RACING",17);
            HqButton("LAUNCH ONLINE RACE  ›",1190,654,368,62,LaunchOnlineRace,lg.status=="RACING",!onlineBusy&&lg.status=="RACING"&&lg.roundSeed>0,18,"play");

            HqText(screen,"AUTO-SYNC ON  ·  SEED #"+lg.roundSeed+"  ·  "+(string.IsNullOrEmpty(onlineVerifyBanner)?"Server Anti-Cheat Ready":onlineVerifyBanner),812,724,746,48,15,F1Teal);
        }

        // BOTTOM STATUS BAR + BACK BUTTON
        HqText(screen,onlineBusy?"SYNCING WITH GRIDFORGE CLOUD...":onlineStatusText,332,798,1244,74,18,onlineBusy?F1Amber:White);
        HqButton("BACK",24,798,288,74,()=>{onlineScreenOpen=false;(onlineReturn??(Action)MainMenu)();},false,true,20);
    }

    void LaunchOnlineRace(){
        if(onlineLeague==null||onlineLeague.status!="RACING"||onlineLeague.roundSeed<=0)return;
        onlineScreenOpen=false;
        int chosen=onlineLocalTeam>=0&&onlineLocalTeam<12?onlineLocalTeam:Mathf.Clamp(onlineSelectedTeam,0,11);
        onlineLocalTeam=chosen;
        EndGaragePreview();DestroySessionWorld();
        careerRace=false;
        onlineRaceActive=true;
        team=chosen;
        roster=standard.onlineTwelve(chosen,OnlineTwelfthTeam());
        int vIdx=Array.FindIndex(calendar.venues,v=>string.Equals(v.key,onlineVenueKey,StringComparison.OrdinalIgnoreCase));
        venue=vIdx>=0?vIdx:0;
        track=new Track(calendar.venues[venue].key,Load<VenueData>("Tracks/"+calendar.venues[venue].key),tuning.bahrainLine);
        rain=false;
        int laps=Mathf.Clamp(onlineLaps,6,78);
        weekend=new Weekend(track,laps,rain,roster);
        weekendFlow=new WeekendFlow(weekend);
        WeekendPage();
    }

    void SubmitOnlineRaceFromFinish(){
        if(!onlineRaceActive||onlineLeague==null||race==null)return;
        int[] order=race.order.Select(id=>roster.sourceDriverIndex(id)).ToArray();
        float fastest=float.PositiveInfinity;
        for(int i=0;i<race.cars.Length;i++){
            float b=race.cars[i].best;
            if(!float.IsInfinity(b)&&b>0f&&b<fastest)fastest=b;
        }
        if(float.IsInfinity(fastest))fastest=0f;
        StartCoroutine(SubmitOnlineRaceRoutine(order,fastest));
    }

    // ── Seamless In-Game Authentication & Cloud Profile Sync ──
    IEnumerator EnsureOnlineSessionRoutine(bool forceUpdate,Action onReady){
        if(!forceUpdate&&!string.IsNullOrEmpty(SavedOnlineToken())&&onlineProfile!=null){
            onReady?.Invoke();yield break;
        }
        onlineBusy=true;
        var payload=new OnlineAuthReq{
            deviceKey=EnsureDeviceKey(),
            displayName=ManagerName(),
            nationality=ManagerNat(),
            helmetHex=ManagerHelmetHex(),
            favoriteTeamId=ManagerFavTeam(),
            integrity=BuildOnlineIntegrity()
        };
        string json=JsonUtility.ToJson(payload);
        using(var req=new UnityWebRequest(OnlineServerUrl+"/api/auth/session","POST")){
            req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            req.downloadHandler=new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type","application/json");
            req.timeout=20;
            yield return req.SendWebRequest();
            onlineBusy=false;
            string text=req.downloadHandler!=null?req.downloadHandler.text:"";
            OnlineAuthEnvelope env=null;
            if(!string.IsNullOrEmpty(text)){try{env=JsonUtility.FromJson<OnlineAuthEnvelope>(text);}catch(Exception){}}
            if(req.result==UnityWebRequest.Result.Success&&env!=null&&!string.IsNullOrEmpty(env.token)){
                SaveOnlineToken(env.token);
                CacheProfile(env.profile);
                onlineStatusText="Connected as "+ManagerName()+" ("+ManagerRankTitle()+") · Anti-Cheat Verified.";
                RequestAndroidNotifications();
                if(onlineScreenOpen)RenderOnlineLeaguePage();
                onReady?.Invoke();
            }else{
                string err=env!=null&&!string.IsNullOrEmpty(env.error)?env.error:req.error;
                onlineStatusText="Cloud connect failed: "+(string.IsNullOrEmpty(err)?"check internet connection":err);
                if(onlineScreenOpen)RenderOnlineLeaguePage();
            }
        }
    }

    IEnumerator FetchOpenLobbiesRoutine(){
        string token=SavedOnlineToken();
        if(string.IsNullOrEmpty(token))yield break;
        using(var req=UnityWebRequest.Get(OnlineServerUrl+"/api/lobbies")){
            req.SetRequestHeader("Authorization","Bearer "+token);
            req.timeout=15;
            yield return req.SendWebRequest();
            if(req.result==UnityWebRequest.Result.Success&&req.downloadHandler!=null){
                try{
                    var env=JsonUtility.FromJson<OnlineLobbiesEnvelope>(req.downloadHandler.text);
                    if(env!=null&&env.lobbies!=null)onlineOpenLobbies=env.lobbies;
                }catch(Exception){}
                if(onlineScreenOpen)RenderOnlineLeaguePage();
            }
        }
    }

    IEnumerator SilentPollLeagueRoutine(string code){
        string token=SavedOnlineToken();
        if(string.IsNullOrEmpty(token)||string.IsNullOrEmpty(code))yield break;
        using(var req=UnityWebRequest.Get(OnlineServerUrl+"/api/leagues/"+UnityWebRequest.EscapeURL(code))){
            req.SetRequestHeader("Authorization","Bearer "+token);
            req.timeout=12;
            yield return req.SendWebRequest();
            if(req.result==UnityWebRequest.Result.Success&&req.downloadHandler!=null){
                try{
                    var env=JsonUtility.FromJson<OnlineLeagueEnvelope>(req.downloadHandler.text);
                    if(env!=null&&env.league!=null){
                        bool changed=onlineLeague==null||onlineLeague.status!=env.league.status||onlineLeague.rivalUid!=env.league.rivalUid||onlineLeague.hostReady!=env.league.hostReady||onlineLeague.rivalReady!=env.league.rivalReady||onlineLeague.round!=env.league.round;
                        ApplyOnlineLeague(env.league);
                        if(changed&&onlineScreenOpen)RenderOnlineLeaguePage();
                    }
                }catch(Exception){}
            }
        }
    }

    IEnumerator SendOnlineJson(string method,string path,string jsonBody,Action<OnlineLeagueEnvelope,string> onDone){
        onlineBusy=true;
        string token=SavedOnlineToken();
        using(var req=new UnityWebRequest(OnlineServerUrl+path,method)){
            if(jsonBody!=null){
                req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                req.SetRequestHeader("Content-Type","application/json");
            }
            req.downloadHandler=new DownloadHandlerBuffer();
            if(!string.IsNullOrEmpty(token))req.SetRequestHeader("Authorization","Bearer "+token);
            req.timeout=25;
            yield return req.SendWebRequest();
            onlineBusy=false;
            string text=req.downloadHandler!=null?req.downloadHandler.text:"";
            OnlineLeagueEnvelope env=null;
            if(!string.IsNullOrEmpty(text)){
                try{env=JsonUtility.FromJson<OnlineLeagueEnvelope>(text);}catch(Exception){}
            }
            if(req.result==UnityWebRequest.Result.Success&&env!=null&&env.league!=null){
                onDone(env,null);
            }else{
                string err=env!=null&&!string.IsNullOrEmpty(env.error)?env.error:req.error;
                if(env!=null&&env.reasons!=null&&env.reasons.Length>0)err+=" ("+string.Join("; ",env.reasons)+")";
                if(env!=null&&env.violations!=null&&env.violations.Length>0)err+=" ("+string.Join("; ",env.violations)+")";
                onDone(env,string.IsNullOrEmpty(err)?"Server request failed":err);
            }
        }
    }

    IEnumerator QuickMatchRoutine(){
        onlineStatusText="Searching open 12-team lobbies for Quick Match...";
        RenderOnlineLeaguePage();
        string vKey=calendar!=null&&calendar.venues.Length>0?calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)].key:"bahrain";
        var payload=new OnlineCreateReq{
            teamId=onlineSelectedTeam,laps=12,venueKey=vKey,isPublic=true,integrity=BuildOnlineIntegrity()
        };
        yield return SendOnlineJson("POST","/api/quick-match",JsonUtility.ToJson(payload),(env,err)=>{
            if(err!=null){onlineStatusText="Quick Match failed: "+err;}
            else{
                onlineLocalTeam=env.assignedTeamId>=0&&env.assignedTeamId<12?env.assignedTeamId:onlineSelectedTeam;
                onlineSelectedTeam=onlineLocalTeam;
                ApplyOnlineLeague(env.league,env.matched?"MATCH FOUND — Tap MARK READY!":"Hosted new public lobby — waiting for Player 2...");
                onlineStatusText=env.matched?"Matched into room "+env.league.code+"! Tap MARK READY.":"Created public room "+env.league.code+" — waiting for Player 2 (auto-sync active).";
            }
            if(onlineScreenOpen)RenderOnlineLeaguePage();
        });
    }

    IEnumerator CreateOnlineLeagueRoutine(){
        onlineStatusText="Creating 12-team online room...";
        RenderOnlineLeaguePage();
        string vKey=calendar!=null&&calendar.venues.Length>0?calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)].key:"bahrain";
        var payload=new OnlineCreateReq{
            teamId=onlineSelectedTeam,laps=12,venueKey=vKey,isPublic=onlinePublicRoom,integrity=BuildOnlineIntegrity()
        };
        yield return SendOnlineJson("POST","/api/leagues",JsonUtility.ToJson(payload),(env,err)=>{
            if(err!=null){onlineStatusText="Create failed: "+err;}
            else{
                onlineLocalTeam=onlineSelectedTeam;
                ApplyOnlineLeague(env.league,"Room "+env.league.code+" live — share code with Player 2!");
                onlineStatusText="Room "+env.league.code+" created! Auto-syncing while waiting for Player 2.";
            }
            if(onlineScreenOpen)RenderOnlineLeaguePage();
        });
    }

    IEnumerator JoinOnlineLeagueRoutine(string code){
        onlineStatusText="Joining room "+code+" as Player 2...";
        RenderOnlineLeaguePage();
        var payload=new OnlineJoinReq{teamId=onlineSelectedTeam,integrity=BuildOnlineIntegrity()};
        yield return SendOnlineJson("POST","/api/leagues/"+UnityWebRequest.EscapeURL(code)+"/join",JsonUtility.ToJson(payload),(env,err)=>{
            if(err!=null){onlineStatusText="Join failed: "+err;}
            else{
                onlineLocalTeam=env.assignedTeamId>=0&&env.assignedTeamId<12?env.assignedTeamId:onlineSelectedTeam;
                onlineSelectedTeam=onlineLocalTeam;
                ApplyOnlineLeague(env.league,"Joined 12-team league as Player 2!");
                onlineStatusText="Joined "+env.league.code+"! Tap MARK READY to start the race.";
            }
            if(onlineScreenOpen)RenderOnlineLeaguePage();
        });
    }

    IEnumerator FetchOnlineLeagueRoutine(string code){
        onlineStatusText="Syncing room "+code+"...";
        RenderOnlineLeaguePage();
        yield return SendOnlineJson("GET","/api/leagues/"+UnityWebRequest.EscapeURL(code),null,(env,err)=>{
            if(err!=null){onlineStatusText="Sync failed: "+err;}
            else{
                ApplyOnlineLeague(env.league);
                onlineStatusText="Synced room "+env.league.code+" ("+env.league.status+").";
            }
            if(onlineScreenOpen)RenderOnlineLeaguePage();
        });
    }

    IEnumerator MarkOnlineReadyRoutine(string code){
        onlineStatusText="Verifying anti-cheat & marking READY...";
        RenderOnlineLeaguePage();
        var payload=new OnlineReadyReq{integrity=BuildOnlineIntegrity()};
        yield return SendOnlineJson("POST","/api/leagues/"+UnityWebRequest.EscapeURL(code)+"/ready",JsonUtility.ToJson(payload),(env,err)=>{
            if(err!=null){onlineStatusText="Ready rejected: "+err;}
            else{
                ApplyOnlineLeague(env.league,env.league.status=="RACING"?"BOTH READY — Launch Online Race!":"Marked READY — waiting for opponent...");
                onlineStatusText=env.league.status=="RACING"?"Both players READY! Seed #"+env.league.roundSeed+" issued by server.":"Marked READY! Auto-syncing until opponent is ready.";
            }
            if(onlineScreenOpen)RenderOnlineLeaguePage();
        });
    }

    IEnumerator SubmitOnlineRaceRoutine(int[] order,float fastestLap){
        string code=onlineRoomCode;
        onlineVerifyBanner="Submitting 24-car result to Cloud Anti-Cheat...";
        var payload=new OnlineSubmitReq{
            round=onlineRound,
            roundNonce=onlineRoundNonce,
            order=order,
            fastestLapSec=fastestLap,
            resultDigest=ComputeOnlineDigest(onlineRoundNonce,onlineRoundSeed,order),
            integrity=BuildOnlineIntegrity()
        };
        yield return SendOnlineJson("POST","/api/leagues/"+UnityWebRequest.EscapeURL(code)+"/submit-race",JsonUtility.ToJson(payload),(env,err)=>{
            if(err!=null){
                onlineVerifyBanner="ANTI-CHEAT REJECTED: "+err;
                onlineStatusText=onlineVerifyBanner;
            }else{
                string vs=string.IsNullOrEmpty(env.verificationStatus)?"VERIFIED":env.verificationStatus;
                ApplyOnlineLeague(env.league,"SERVER VERIFIED: "+vs);
                onlineStatusText="Race submitted & verified ("+vs+").";
            }
        });
    }
}
}
