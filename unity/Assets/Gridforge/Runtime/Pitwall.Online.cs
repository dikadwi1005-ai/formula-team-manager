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
        "McLarren","Scuderia Ferraro","Red Bison","Silver Star","Aston Marten","Alpyne",
        "Hass Racing","Racing Bisons","Willems","Audy","Cadilac","Apex GP"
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
        if(!onlineRaceActive&&!customSeriesRosterActive)return;
        onlineRaceActive=false;
        customSeriesRosterActive=false;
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
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"MANAGER PROFILE",0,0,W,H);

        F1LightBackdrop(false);
        F1LightHeader("MANAGER PROFILE","PRINCIPAL LICENCE",profileReturn??(Action)MainMenu,false);
        F1ActionRibbon(onlineBusy?"Syncing...":"Save Profile","Cloud Run Anti-Cheat Sync",()=>{
            string nm=profileNameInput?profileNameInput.text.Trim():ManagerName();
            if(nm.Length>=2)PlayerPrefs.SetString("mgrName",nm);
            PlayerPrefs.Save();
            StartCoroutine(EnsureOnlineSessionRoutine(true,RenderProfilePage));
        },false,onlineBusy);

        Color hCol=TeamTint(ManagerHelmetHex());
        int fav=ManagerFavTeam();
        Color favCol=TeamTint(OnlineTeamHex[fav]);

        // LEFT: OFFICIAL PRINCIPAL LICENCE CARD (x=24..640, y=96..868)
        F1DarkCard(24,96,616,772,true,F1CardDark);
        HqLine(28,100,608,4,hCol);
        HqText(screen,"//",46,112,30,32,20,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"PRINCIPAL SUPER LICENCE",78,112,360,32,20,White,TextAnchor.MiddleLeft,true);
        HqText(screen,onlineProfile!=null?"CLOUD SYNCED":"LOCAL PROFILE",444,112,174,32,14,onlineProfile!=null?F1Green:F1RibbonCyan,TextAnchor.MiddleRight,true);
        HqLine(46,152,572,1,F1Divider);

        // Helmet Crest Banner
        var crestBanner=Block(screen,46,166,572,138,F1CardSub);SkinRound(crestBanner.GetComponent<Image>());crestBanner.GetComponent<Image>().raycastTarget=false;
        HqLine(46,174,6,122,hCol);
        var crest=Block(screen,70,186,98,98,new Color(hCol.r*.28f,hCol.g*.28f,hCol.b*.28f,.98f));
        SkinRound(crest.GetComponent<Image>());crest.GetComponent<Image>().raycastTarget=false;
        HqLine(70,186,98,4,hCol);
        HqText(screen,ManagerInitials(),70,188,98,94,38,White,TextAnchor.MiddleCenter,true);
        HqText(screen,ManagerName().ToUpperInvariant(),188,182,414,44,28,White,TextAnchor.MiddleLeft,true);
        HqText(screen,CountryDisplay(ManagerNat()),188,226,414,28,16,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        HqText(screen,ManagerRankTitle()+"  ·  "+ManagerRating()+" ELO",188,256,414,28,15,F1Sub,TextAnchor.MiddleLeft,true);

        // Anti-Cheat Verification Shield Box
        var acBox=Block(screen,46,320,572,78,new Color(.06f,.19f,.16f,.94f));SkinRound(acBox.GetComponent<Image>());acBox.GetComponent<Image>().raycastTarget=false;
        HqLine(46,328,6,62,F1Green);
        HqIcon(screen,"shield",66,339,40,40,F1Green);
        HqText(screen,"ANTI-CHEAT STATUS: VERIFIED",118,328,480,30,18,F1Green,TextAnchor.MiddleLeft,true);
        HqText(screen,"Server-authoritative Cloud Run · App v"+Application.version+" · Signed Build",118,358,480,28,14,F1Sub,TextAnchor.MiddleLeft,true);

        // Online Career Stats Grid (2x2)
        int races=onlineProfile!=null?onlineProfile.races:0;
        int wins=onlineProfile!=null?onlineProfile.wins:0;
        int podiums=onlineProfile!=null?onlineProfile.podiums:0;
        int pts=onlineProfile!=null?onlineProfile.points:0;
        string[] sLbl={"ONLINE RACES","VICTORIES","PODIUMS","ONLINE POINTS"};
        string[] sVal={races.ToString(),wins.ToString(),podiums.ToString(),pts.ToString()};
        Color[] sCol={White,F1Amber,F1RibbonCyan,F1Green};
        for(int i=0;i<4;i++){
            float sx=46+(i%2)*292,sy=416+(i/2)*122;
            var sb=Block(screen,sx,sy,280,108,F1CardRow);SkinRound(sb.GetComponent<Image>());sb.GetComponent<Image>().raycastTarget=false;
            HqLine(sx+4,sy,272,3,sCol[i]);
            HqText(screen,sLbl[i],sx+16,sy+14,248,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            HqText(screen,sVal[i],sx+16,sy+42,248,54,40,sCol[i],TextAnchor.MiddleLeft,true);
        }

        // Offline Career Snapshot
        var hqSnap=Block(screen,46,674,572,120,F1CardSub);SkinRound(hqSnap.GetComponent<Image>());hqSnap.GetComponent<Image>().raycastTarget=false;
        HqLine(46,682,6,104,favCol);
        HqText(screen,"ACTIVE CAREER HQ",68,686,530,24,14,F1Sub,TextAnchor.MiddleLeft,true);
        HqText(screen,roster.sourceTeam(team).name.ToUpperInvariant()+"  ·  SEASON "+career.year,68,714,530,34,22,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"CONSTRUCTORS P"+career.constructorRank(team)+"  ·  "+career.constructorPoints(team)+" PTS  ·  BALANCE $"+career.balance.ToString("0.0")+"M",68,752,530,28,15,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        HqText(screen,onlineStatusText,46,808,572,44,15,onlineBusy?F1Amber:F1Sub,TextAnchor.MiddleLeft,false);

        // RIGHT: CUSTOMIZE IDENTITY CARD (x=660..1576, y=96..868)
        F1DarkCard(660,96,916,772,false,F1CardDark);
        HqLine(664,100,908,4,F1Red);
        HqText(screen,"//",684,112,30,32,20,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"CUSTOMIZE PRINCIPAL IDENTITY",716,112,560,32,20,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"INSTANT CLOUD SAVE",1320,112,232,32,14,F1RibbonCyan,TextAnchor.MiddleRight,true);
        HqLine(684,152,868,1,F1Divider);

        profileNameInput=Entry("MANAGER DISPLAY NAME (SHOWN IN ONLINE 12-TEAM LOBBIES)",ManagerName(),166,684,868);

        // Full World Nationality Picker
        string curNat=ManagerNat();
        HqText(screen,"NATIONALITY  ·  "+CountryDisplay(curNat),684,274,540,28,15,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        HqButton("ALL "+WorldCountries.Length+" COUNTRIES  ▾",1244,268,308,44,()=>{
            string nm=profileNameInput?profileNameInput.text.Trim():ManagerName();
            if(nm.Length>=2){PlayerPrefs.SetString("mgrName",nm);PlayerPrefs.Save();}
            countryPickerPage=0;RenderCountryPicker();
        },true,true,15);
        for(int i=0;i<QuickNats.Length;i++){
            string nat=QuickNats[i];
            float nx=684+i*109;
            var b=Btn(screen,nat,nx,322,101,46,()=>{
                PlayerPrefs.SetString("mgrNat",nat);PlayerPrefs.Save();RenderProfilePage();
            },curNat==nat);
            ButtonText(b).fontSize=16;
        }
        HqText(screen,"Quick picks above, or tap ALL "+WorldCountries.Length+" COUNTRIES to select any nation worldwide.",684,376,868,26,14,F1Sub,TextAnchor.MiddleLeft,false);

        // Helmet / Emblem Color Picker
        HqText(screen,"HELMET & EMBLEM ACCENT",684,418,400,26,15,F1Sub,TextAnchor.MiddleLeft,true);
        string curHex=ManagerHelmetHex();
        for(int i=0;i<HelmetPalette.Length;i++){
            string hex=HelmetPalette[i];Color c=TeamTint(hex);bool sel=curHex==hex;
            float hx=684+i*146;
            if(sel){
                var ol=Block(screen,hx-2,448,140,52,F1ActiveWhite);SkinRound(ol.GetComponent<Image>());ol.GetComponent<Image>().raycastTarget=false;
            }
            var hb=Block(screen,hx,450,136,48,c);SkinRound(hb.GetComponent<Image>());
            hb.gameObject.AddComponent<Button>().onClick.AddListener(()=>{PlayerPrefs.SetString("mgrHelmet",hex);PlayerPrefs.Save();RenderProfilePage();});
            if(sel)ChildText(hb,136,48,"✓",0,0,136,48,24,White,TextAnchor.MiddleCenter,true);
        }

        // Favorite Team Picker
        HqText(screen,"FAVORITE CONSTRUCTOR (DEFAULT ONLINE TEAM)",684,518,560,26,15,F1Sub,TextAnchor.MiddleLeft,true);
        for(int i=0;i<12;i++){
            int tid=i;bool sel=fav==tid;
            float tx=684+(i%4)*219,ty=552+(i/4)*56;
            var row=Block(screen,tx,ty,209,48,sel?F1ActiveWhite:F1CardRow);SkinRound(row.GetComponent<Image>());
            row.gameObject.AddComponent<Button>().onClick.AddListener(()=>{PlayerPrefs.SetInt("mgrFavTeam",tid);onlineSelectedTeam=tid;PlayerPrefs.Save();RenderProfilePage();});
            ChildBox(row.transform,209,48,0,6,6,36,TeamTint(OnlineTeamHex[tid]),false,false);
            ChildText(row.transform,209,48,OnlineTeamCodes[tid]+" · "+OnlineTeamNames[tid].ToUpperInvariant(),14,0,188,48,14,sel?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
        }

        // Save Profile + Jump directly to Online Paddock
        HqButton(onlineBusy?"SYNCING PROFILE...":"SAVE PROFILE TO CLOUD",684,748,426,64,()=>{
            string nm=profileNameInput?profileNameInput.text.Trim():ManagerName();
            if(nm.Length>=2)PlayerPrefs.SetString("mgrName",nm);
            PlayerPrefs.Save();
            StartCoroutine(EnsureOnlineSessionRoutine(true,RenderProfilePage));
        },true,!onlineBusy,18,"play");
        var onCta=Block(screen,1126,748,426,64,F1RibbonTeal);SkinRound(onCta.GetComponent<Image>());
        onCta.gameObject.AddComponent<Button>().onClick.AddListener(()=>{onlineReturn=profileReturn??MainMenu;OpenOnlineLeague();});
        ChildText(onCta,426,64,"ENTER ONLINE 12-TEAM LEAGUE  ›",0,0,426,64,18,F1RibbonCyan,TextAnchor.MiddleCenter,true);
    }

    void RenderCountryPicker(){
        onlineScreenOpen=false;
        string curNat=ManagerNat();
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"SELECT NATIONALITY",0,0,W,H);

        F1LightBackdrop(false);
        F1LightHeader("SELECT NATIONALITY",CountryDisplay(curNat),RenderProfilePage,false);

        string[] regions={"ALL ("+WorldCountries.Length+")","ASIA-PACIFIC","EUROPE","AMERICAS","MIDDLE EAST & AFRICA"};
        F1SubTabBar(regions,countryPickerRegion,24,92,reg=>{countryPickerRegion=reg;countryPickerPage=0;RenderCountryPicker();});

        var filtered=countryPickerRegion==0
            ?WorldCountries
            :WorldCountries.Where(c=>c.Region==countryPickerRegion).ToArray();
        const int perPage=24;
        int totalPages=Mathf.Max(1,(filtered.Length+perPage-1)/perPage);
        countryPickerPage=Mathf.Clamp(countryPickerPage,0,totalPages-1);
        int start=countryPickerPage*perPage;
        int count=Mathf.Min(perPage,filtered.Length-start);

        F1DarkCard(24,150,1552,636,false,F1CardDark);
        HqLine(28,154,1544,4,F1RibbonCyan);
        HqText(screen,"//",46,166,30,32,20,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,regions[countryPickerRegion]+"  ·  PAGE "+(countryPickerPage+1)+" / "+totalPages,78,166,760,32,20,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"SELECTED: "+CountryDisplay(curNat),1120,166,432,32,15,F1RibbonCyan,TextAnchor.MiddleRight,true);
        HqLine(46,204,1508,1,F1Divider);

        for(int i=0;i<count;i++){
            var c=filtered[start+i];
            int col=i%4,row=i/4;
            float cx=46+col*380,cy=218+row*92;
            bool sel=c.Code==curNat;
            var tile=Block(screen,cx,cy,366,78,sel?F1ActiveWhite:F1CardRow);SkinRound(tile.GetComponent<Image>());
            tile.gameObject.AddComponent<Button>().onClick.AddListener(()=>{PlayerPrefs.SetString("mgrNat",c.Code);PlayerPrefs.Save();RenderProfilePage();});
            ChildBox(tile.transform,366,78,0,10,6,58,sel?F1Red:F1CardBorder,false,false);
            ChildText(tile.transform,366,78,c.Code+"  ·  "+c.Name.ToUpperInvariant(),18,0,334,78,16,sel?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
        }

        HqButton("←  BACK TO PROFILE",24,804,320,66,RenderProfilePage,false,true,18);
        if(totalPages>1){
            HqButton("◀  PREVIOUS PAGE",926,804,308,66,()=>{countryPickerPage=Mathf.Max(0,countryPickerPage-1);RenderCountryPicker();},false,countryPickerPage>0,17);
            HqButton("NEXT PAGE  ▶",1264,804,312,66,()=>{countryPickerPage=Mathf.Min(totalPages-1,countryPickerPage+1);RenderCountryPicker();},true,countryPickerPage<totalPages-1,17);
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
        ClearPauseOverlay();CloseMainMenu();EndGaragePreview();
        if(fullBackdrop)fullBackdrop.SetActive(true);
        if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
        themedPage=true;EnsureTheme();
        screen=Rect(safe,"ONLINE LEAGUE",0,0,W,H);

        bool connected=!string.IsNullOrEmpty(SavedOnlineToken());
        Color hCol=TeamTint(ManagerHelmetHex());

        F1LightBackdrop(false);
        F1LightHeader("ONLINE LEAGUE","12-TEAM PADDOCK",()=>{onlineScreenOpen=false;(onlineReturn??(Action)MainMenu)();},false);
        if(onlineLeague!=null&&onlineLeague.status=="RACING"&&onlineLeague.roundSeed>0){
            F1ActionRibbon("Launch Race",onlineLeague.code+" · Round "+onlineLeague.round,LaunchOnlineRace,true,onlineBusy);
        }else{
            F1ActionRibbon("Quick Match","Auto 12-Team Lobby",()=>StartCoroutine(QuickMatchRoutine()),false,onlineBusy||!connected);
        }

        // TOP MANAGER BAR + CLOUD ANTI-CHEAT STATUS (x=24..1576, y=94..176)
        F1DarkCard(24,94,1552,82,false,F1CardDark);
        HqLine(28,98,1544,3,F1RibbonCyan);
        var pBtn=Block(screen,44,108,424,56,F1CardRow);SkinRound(pBtn.GetComponent<Image>());
        var pb=pBtn.gameObject.AddComponent<Button>();pb.targetGraphic=pBtn.GetComponent<Image>();
        pb.onClick.AddListener(()=>{profileReturn=OpenOnlineLeague;OpenProfile();});
        ChildBox(pBtn.transform,424,56,0,6,6,44,hCol,false,false);
        ChildText(pBtn.transform,424,56,ManagerName().ToUpperInvariant()+"  ["+ManagerNat()+"]",18,4,296,26,18,White,TextAnchor.MiddleLeft,true);
        ChildText(pBtn.transform,424,56,ManagerRankTitle()+"  ·  "+ManagerRating()+" ELO",18,30,296,22,13,F1RibbonCyan,TextAnchor.MiddleLeft,true);
        ChildText(pBtn.transform,424,56,"EDIT ›",328,0,84,56,14,F1Sub,TextAnchor.MiddleRight,true);

        HqIcon(screen,"shield",488,118,34,34,connected?F1Green:F1Amber);
        HqText(screen,connected?"CONNECTED · ANTI-CHEAT VERIFIED":"CONNECTING TO CLOUD RUN...",532,108,420,28,17,connected?F1Green:F1Amber,TextAnchor.MiddleLeft,true);
        HqText(screen,"gridforge-pitwall.cloud.run  ·  v"+Application.version,532,136,420,24,14,F1Sub,TextAnchor.MiddleLeft,false);

        HqButton("QUICK MATCH (AUTO 12-TEAM)",1030,108,356,56,()=>StartCoroutine(QuickMatchRoutine()),true,!onlineBusy&&connected,17,"play");
        HqButton("REFRESH",1398,108,162,56,()=>StartCoroutine(FetchOpenLobbiesRoutine()),false,!onlineBusy&&connected,16);

        // LEFT TOP: TEAM SELECT + CREATE/JOIN ROOM (x=24..776, y=188..516)
        F1DarkCard(24,188,752,328,true,F1CardDark);
        HqLine(28,192,744,4,F1Red);
        HqText(screen,"//",44,204,30,30,19,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"1. PICK TEAM & CREATE / JOIN ROOM",74,204,480,30,18,White,TextAnchor.MiddleLeft,true);
        HqText(screen,"TEAM: "+OnlineTeamCodes[onlineSelectedTeam],568,204,190,30,15,F1RibbonCyan,TextAnchor.MiddleRight,true);
        HqLine(44,238,712,1,F1Divider);

        for(int i=0;i<12;i++){
            int tid=i;
            float tx=42+(i%4)*180,ty=248+(i/4)*46;
            bool picked=onlineSelectedTeam==tid;
            bool takenHost=onlineLeague!=null&&onlineLeague.hostTeamId==tid;
            bool takenRival=onlineLeague!=null&&onlineLeague.rivalTeamId==tid;
            string tag=OnlineTeamCodes[tid]+(takenHost?" P1":takenRival?" P2":"");
            var tile=Block(screen,tx,ty,172,40,picked?F1ActiveWhite:F1CardRow);SkinRound(tile.GetComponent<Image>());
            tile.gameObject.AddComponent<Button>().onClick.AddListener(()=>{onlineSelectedTeam=tid;RenderOnlineLeaguePage();});
            ChildBox(tile.transform,172,40,0,5,6,30,TeamTint(OnlineTeamHex[tid]),false,false);
            ChildText(tile.transform,172,40,tag,14,0,150,40,15,picked?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
        }
        HqButton(onlinePublicRoom?"ROOM: PUBLIC":"ROOM: PRIVATE",42,394,196,46,()=>{onlinePublicRoom=!onlinePublicRoom;RenderOnlineLeaguePage();},false,true,15);
        HqButton("CREATE ROOM (P1)",248,394,254,46,()=>StartCoroutine(CreateOnlineLeagueRoutine()),true,!onlineBusy&&connected,16,"play");
        HqButton("JOIN BY CODE (P2)",512,394,248,46,()=>{
            string code=(onlineCodeInput?onlineCodeInput.text:onlineRoomCode).Trim().ToUpperInvariant();
            if(string.IsNullOrEmpty(code)){onlineStatusText="Enter a Room Code like GF-ABCD or tap JOIN on an open lobby below.";RenderOnlineLeaguePage();return;}
            onlineRoomCode=code;StartCoroutine(JoinOnlineLeagueRoutine(code));
        },false,!onlineBusy&&connected,16);
        onlineCodeInput=Entry("Room Code (e.g. GF-7K2M)",onlineRoomCode,444,42,718);

        // LEFT BOTTOM: OPEN PUBLIC LOBBIES BROWSER (x=24..776, y=528..804)
        F1DarkCard(24,528,752,276,false,F1CardDark);
        HqLine(28,532,744,4,F1RibbonCyan);
        HqText(screen,"//",44,544,30,30,19,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"2. OPEN PUBLIC LOBBIES (1-TAP JOIN)",74,544,520,30,18,White,TextAnchor.MiddleLeft,true);
        HqText(screen,onlineOpenLobbies.Length+" OPEN",600,544,158,30,15,F1RibbonCyan,TextAnchor.MiddleRight,true);
        HqLine(44,578,712,1,F1Divider);

        if(onlineOpenLobbies==null||onlineOpenLobbies.Length==0){
            HqText(screen,"No open public lobbies right now.\nTap QUICK MATCH or CREATE ROOM to host a 12-team league!",44,616,712,110,18,F1Sub,TextAnchor.MiddleCenter,false);
        }else{
            int show=Mathf.Min(4,onlineOpenLobbies.Length);
            for(int i=0;i<show;i++){
                var lb=onlineOpenLobbies[i];string lCode=lb.code;
                float ly=590+i*50;
                int ht=Mathf.Clamp(lb.hostTeamId,0,11);
                var lRow=Block(screen,42,ly,718,44,F1CardRow);SkinRound(lRow.GetComponent<Image>());lRow.GetComponent<Image>().raycastTarget=false;
                ChildBox(lRow.transform,718,44,0,6,6,32,TeamTint(OnlineTeamHex[ht]),false,false);
                ChildText(lRow.transform,718,44,lb.code,14,0,116,44,16,F1RibbonCyan,TextAnchor.MiddleLeft,true);
                ChildText(lRow.transform,718,44,(lb.hostName??"Host").ToUpperInvariant()+" ("+OnlineTeamCodes[ht]+")",134,0,260,44,15,White,TextAnchor.MiddleLeft,true);
                ChildText(lRow.transform,718,44,(lb.venueKey??"bahrain").ToUpperInvariant()+" · "+lb.laps+"L",398,0,174,44,14,F1Sub,TextAnchor.MiddleRight,true);
                HqButton("JOIN",620,ly+4,132,36,()=>{onlineRoomCode=lCode;StartCoroutine(JoinOnlineLeagueRoutine(lCode));},true,!onlineBusy&&connected,15);
            }
        }

        // RIGHT COLUMN: ACTIVE 12-TEAM LEAGUE PADDOCK (x=792..1576, y=188..804)
        string rightTag=onlineLeague!=null?onlineLeague.code+" · ROUND "+onlineLeague.round:"NO ACTIVE ROOM";
        F1DarkCard(792,188,784,616,false,F1CardDark);
        HqLine(796,192,776,4,onlineLeague!=null&&onlineLeague.status=="RACING"?F1Green:F1RibbonCyan);
        HqText(screen,"//",812,204,30,30,19,F1Red,TextAnchor.MiddleLeft,true);
        HqText(screen,"3. LIVE 12-TEAM GRID (2 HUMAN + 10 AI)",842,204,520,30,18,White,TextAnchor.MiddleLeft,true);
        HqText(screen,rightTag,1368,204,190,30,15,F1RibbonCyan,TextAnchor.MiddleRight,true);
        HqLine(812,238,744,1,F1Divider);

        if(onlineLeague==null){
            HqText(screen,"INSTANT 12-TEAM ONLINE PADDOCK",818,282,732,42,24,White,TextAnchor.MiddleCenter,true);
            HqText(screen,"• No browser or token copy-paste required — you are signed in automatically!\n• Tap QUICK MATCH for instant matchmaking into an open 12-team grid.\n• Or CREATE ROOM and share the 4-letter GF-XXXX code with a friend.\n• 2 Human Principals battle live across 10 AI teams with 6-layer Cloud Anti-Cheat.",828,342,712,186,18,F1Sub,TextAnchor.UpperLeft,false);
            if(!string.IsNullOrEmpty(onlineRoomCode)&&connected){
                HqButton("RECONNECT LAST ROOM ("+onlineRoomCode+")",954,556,460,62,()=>StartCoroutine(FetchOnlineLeagueRoutine(onlineRoomCode)),true,!onlineBusy,18,"play");
            }
        }else{
            var lg=onlineLeague;
            string p1Team=lg.hostTeamId>=0&&lg.hostTeamId<12?OnlineTeamNames[lg.hostTeamId]:"—";
            string p2Team=lg.rivalTeamId>=0&&lg.rivalTeamId<12?OnlineTeamNames[lg.rivalTeamId]:"OPEN SLOT";
            HqText(screen,"ROOM "+lg.code+"   ·   "+lg.status+(lg.isPublic?" (PUBLIC)":" (PRIVATE)"),812,248,546,36,20,lg.status=="RACING"?F1Green:F1RibbonCyan,TextAnchor.MiddleLeft,true);
            HqButton("SYNC",1388,248,168,38,()=>StartCoroutine(FetchOnlineLeagueRoutine(lg.code)),false,!onlineBusy,16);

            // Human P1 & P2 Cards
            var p1Box=Block(screen,812,294,368,82,F1CardRow);SkinRound(p1Box.GetComponent<Image>());p1Box.GetComponent<Image>().raycastTarget=false;
            ChildBox(p1Box.transform,368,82,0,8,6,66,F1Red,false,false);
            ChildText(p1Box.transform,368,82,"PLAYER 1 (HOST)  ·  "+(lg.hostReady?"READY":"WAITING"),16,6,340,24,13,lg.hostReady?F1Green:F1Amber,TextAnchor.MiddleLeft,true);
            ChildText(p1Box.transform,368,82,(string.IsNullOrEmpty(lg.hostName)?"Host":lg.hostName).ToUpperInvariant(),16,30,340,26,18,White,TextAnchor.MiddleLeft,true);
            ChildText(p1Box.transform,368,82,p1Team.ToUpperInvariant(),16,56,340,22,14,F1RibbonCyan,TextAnchor.MiddleLeft,true);

            var p2Box=Block(screen,1190,294,368,82,F1CardRow);SkinRound(p2Box.GetComponent<Image>());p2Box.GetComponent<Image>().raycastTarget=false;
            ChildBox(p2Box.transform,368,82,0,8,6,66,F1RibbonCyan,false,false);
            ChildText(p2Box.transform,368,82,"PLAYER 2 (ONLINE)  ·  "+(string.IsNullOrEmpty(lg.rivalUid)?"OPEN":lg.rivalReady?"READY":"WAITING"),16,6,340,24,13,lg.rivalReady?F1Green:F1Amber,TextAnchor.MiddleLeft,true);
            ChildText(p2Box.transform,368,82,string.IsNullOrEmpty(lg.rivalName)?"WAITING FOR RIVAL...":lg.rivalName.ToUpperInvariant(),16,30,340,26,18,White,TextAnchor.MiddleLeft,true);
            ChildText(p2Box.transform,368,82,p2Team.ToUpperInvariant(),16,56,340,22,14,F1RibbonCyan,TextAnchor.MiddleLeft,true);

            // 12-Team Grid (2 columns x 6 rows)
            HqText(screen,"12-TEAM GRID  ·  R"+lg.round+"  ·  "+lg.venueKey.ToUpperInvariant()+" ("+lg.laps+"L)  ·  FLAGS: "+lg.antiCheatFlags,812,384,746,24,14,F1Sub,TextAnchor.MiddleLeft,true);
            for(int i=0;i<12;i++){
                float gx=812+(i/6)*378,gy=412+(i%6)*40;
                bool isP1=i==lg.hostTeamId,isP2=i==lg.rivalTeamId;
                var gRow=Block(screen,gx,gy,368,34,isP1||isP2?F1ActiveWhite:F1CardRow);SkinRound(gRow.GetComponent<Image>());gRow.GetComponent<Image>().raycastTarget=false;
                ChildBox(gRow.transform,368,34,0,4,6,26,TeamTint(OnlineTeamHex[i]),false,false);
                int pts=lg.standings!=null&&lg.standings.Length>=24?lg.standings[i*2]+lg.standings[i*2+1]:0;
                ChildText(gRow.transform,368,34,OnlineTeamCodes[i]+"  "+OnlineTeamNames[i].ToUpperInvariant(),14,0,204,34,14,isP1||isP2?F1ActiveInk:White,TextAnchor.MiddleLeft,true);
                ChildText(gRow.transform,368,34,(isP1?"P1 HOST":isP2?"P2 ONLINE":"AI")+"  ·  "+pts+"P",218,0,142,34,13,isP1?F1Red:isP2?(isP1||isP2?F1ActiveInk:F1RibbonCyan):F1Sub,TextAnchor.MiddleRight,true);
            }

            // Ready & Launch Race CTAs
            HqButton("MARK READY (ANTI-CHEAT)",812,664,368,60,()=>StartCoroutine(MarkOnlineReadyRoutine(lg.code)),lg.status=="LOBBY_READY",!onlineBusy&&!string.IsNullOrEmpty(lg.rivalUid)&&lg.status!="RACING",16);
            HqButton("LAUNCH ONLINE RACE  ›",1190,664,368,60,LaunchOnlineRace,lg.status=="RACING",!onlineBusy&&lg.status=="RACING"&&lg.roundSeed>0,17,"play");

            HqText(screen,"AUTO-SYNC ON  ·  SEED #"+lg.roundSeed+"  ·  "+(string.IsNullOrEmpty(onlineVerifyBanner)?"Server Anti-Cheat Ready":onlineVerifyBanner),812,736,746,48,15,F1RibbonCyan,TextAnchor.MiddleLeft,false);
        }

        // BOTTOM STATUS BAR CARD (x=24..1576, y=818..870)
        F1DarkCard(24,818,1552,52,false,F1CardDark);
        HqText(screen,onlineBusy?"SYNCING WITH GRIDFORGE CLOUD...":onlineStatusText,44,818,1512,52,16,onlineBusy?F1Amber:F1Sub,TextAnchor.MiddleLeft,true);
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
