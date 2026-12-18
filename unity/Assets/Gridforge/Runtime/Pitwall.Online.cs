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
[Serializable] sealed class OnlineCreateReq {
    public int teamId;
    public int laps;
    public string venueKey;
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
    public string verificationStatus;
    public string error;
    public string[] reasons;
    public string[] violations;
}

public sealed partial class Pitwall {
    const string OnlineServerUrl="https://gridforge-online-354414447826.us-east1.run.app";
    static readonly string[] OnlineTeamNames={
        "McLaren","Ferrari","Red Bull","Mercedes","Aston Martin","Alpine",
        "Haas","Racing Bulls","Williams","Audi","Cadillac","Apex GP"
    };
    static readonly string[] OnlineTeamCodes={
        "MCL","FER","RBR","MER","AST","ALP","HAA","RCB","WIL","AUD","CAD","APX"
    };

    string onlineRoomCode="",onlineLeagueStatus="",onlineRoundNonce="",onlineVenueKey="bahrain";
    string onlineStatusText="Sign in with Google via the Web Lobby, copy your Firebase ID Token, and paste it to connect.";
    string onlineVerifyBanner="";
    int onlineRoundSeed,onlineRound=1,onlineLaps=12,onlineSelectedTeam=0,onlineLocalTeam=-1;
    bool onlineRaceActive,onlineBusy;
    OnlineLeagueDto onlineLeague;
    Action onlineReturn;
    InputField onlineTokenInput,onlineCodeInput;

    string SavedOnlineToken()=>PlayerPrefs.GetString("onlineFirebaseToken","");
    void SaveOnlineToken(string tok){
        PlayerPrefs.SetString("onlineFirebaseToken",(tok??"").Trim());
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

    void OpenOnlineLeague(){
        RestoreOfflineRosterIfNeeded();
        if(string.IsNullOrEmpty(onlineRoomCode))onlineRoomCode=PlayerPrefs.GetString("onlineLastRoom","");
        if(onlineSelectedTeam<0||onlineSelectedTeam>=12)onlineSelectedTeam=Mathf.Clamp(team,0,11);
        RenderOnlineLeaguePage();
    }

    void RenderOnlineLeaguePage(){
        NewPage("ONLINE 12-TEAM LEAGUE","2 HUMAN PLAYERS  +  10 AI TEAMS   /   ANTI-CHEAT PROTECTED");
        bool hasToken=!string.IsNullOrEmpty(SavedOnlineToken());

        // LEFT COLUMN: Google Auth + Create / Join Room (x=24..774)
        HqCard(24,94,752,320,"1. GOOGLE ACCOUNT & ANTI-CHEAT SHIELD",hasToken?F1Teal:F1Red,hasToken?"TOKEN CONNECTED":"SIGN IN REQUIRED");
        HqText(screen,"Server-authoritative Cloud Run + Firestore + Firebase Auth (Google Sign-In). APK integrity, cost-cap, nonce & race physics are validated on every race.",42,148,716,58,17,F1Sub);
        Btn(screen,"SIGN IN WITH GOOGLE (WEB LOBBY)  ›",42,212,438,54,()=>Application.OpenURL(OnlineServerUrl),true);
        var pingBtn=Btn(screen,"TEST SERVER",492,212,266,54,()=>StartCoroutine(TestOnlineServerRoutine()));
        pingBtn.interactable=!onlineBusy;
        onlineTokenInput=Entry("Paste Firebase ID Token from Web Lobby",hasToken?"(token saved — paste new token to refresh)":"",276,42,506);
        onlineTokenInput.contentType=InputField.ContentType.Password;
        onlineTokenInput.inputType=InputField.InputType.Password;
        onlineTokenInput.ForceLabelUpdate();
        Btn(screen,"SAVE TOKEN",560,312,198,62,()=>{
            string raw=onlineTokenInput?onlineTokenInput.text.Trim():"";
            if(raw.Length<40||raw.StartsWith("(")){onlineStatusText="Paste the full Firebase ID Token from the Web Lobby first.";RenderOnlineLeaguePage();return;}
            SaveOnlineToken(raw);
            onlineStatusText="Google Auth token saved! Create a 12-team league or join by room code.";
            RequestAndroidNotifications();
            RenderOnlineLeaguePage();
        },true);

        // ROOM CONTROLS CARD (x=24..774, y=426..782)
        HqCard(24,426,752,356,"2. CREATE OR JOIN 12-TEAM LEAGUE",F1Teal,"TEAM: "+OnlineTeamCodes[onlineSelectedTeam]);
        HqText(screen,"SELECT YOUR ONLINE TEAM (12-TEAM GRID)",42,480,480,28,16,F1Sub,TextAnchor.MiddleLeft,true);
        for(int i=0;i<12;i++){
            int tid=i;
            float tx=42+(i%4)*179,ty=512+(i/4)*46;
            bool picked=onlineSelectedTeam==tid;
            bool takenHost=onlineLeague!=null&&onlineLeague.hostTeamId==tid;
            bool takenRival=onlineLeague!=null&&onlineLeague.rivalTeamId==tid;
            string tag=OnlineTeamCodes[tid]+(takenHost?" P1":takenRival?" P2":"");
            var b=Btn(screen,tag,tx,ty,171,40,()=>{onlineSelectedTeam=tid;RenderOnlineLeaguePage();},picked);
            ButtonText(b).fontSize=16;
        }
        onlineCodeInput=Entry("Room Code (e.g. GF-ABCD)",onlineRoomCode,654,42,270);
        var createBtn=Btn(screen,"CREATE LEAGUE (P1)",326,690,214,62,()=>StartCoroutine(CreateOnlineLeagueRoutine()),true);
        ButtonText(createBtn).fontSize=17;createBtn.interactable=!onlineBusy&&hasToken;
        var joinBtn=Btn(screen,"JOIN ROOM (P2)",552,690,206,62,()=>{
            string code=(onlineCodeInput?onlineCodeInput.text:onlineRoomCode).Trim().ToUpperInvariant();
            if(string.IsNullOrEmpty(code)){onlineStatusText="Enter a Room Code like GF-ABCD to join as Player 2.";RenderOnlineLeaguePage();return;}
            onlineRoomCode=code;
            StartCoroutine(JoinOnlineLeagueRoutine(code));
        });
        ButtonText(joinBtn).fontSize=17;joinBtn.interactable=!onlineBusy&&hasToken;

        // RIGHT COLUMN: ACTIVE 12-TEAM LEAGUE LOBBY (x=794..1576)
        string rightTag=onlineLeague!=null?onlineLeague.code+" · R"+onlineLeague.round:"NO ROOM";
        HqCard(794,94,782,688,"3. LIVE 12-TEAM GRID (2 ONLINE + 10 AI)",onlineLeague!=null&&onlineLeague.status=="RACING"?F1Green:F1Teal,rightTag);

        if(onlineLeague==null){
            HqText(screen,"NO ACTIVE ONLINE LEAGUE LOADED",820,174,730,44,24,White,TextAnchor.MiddleCenter,true,true);
            HqText(screen,"1. Tap SIGN IN WITH GOOGLE (WEB LOBBY) and copy your ID Token.\n2. Pick 1 of the 12 teams on the left.\n3. Host creates a league (Player 1) and shares the GF-XXXX room code.\n4. Friend joins as Player 2; the remaining 10 teams run as AI.\n5. Both players tap READY and race with the server's anti-cheat seed.",826,232,718,220,19,F1Sub);
            if(!string.IsNullOrEmpty(onlineRoomCode)&&hasToken){
                Btn(screen,"LOAD LAST ROOM ("+onlineRoomCode+")",954,474,462,64,()=>StartCoroutine(FetchOnlineLeagueRoutine(onlineRoomCode)),true).interactable=!onlineBusy;
            }
        }else{
            var lg=onlineLeague;
            string p1Team=lg.hostTeamId>=0&&lg.hostTeamId<12?OnlineTeamNames[lg.hostTeamId]:"—";
            string p2Team=lg.rivalTeamId>=0&&lg.rivalTeamId<12?OnlineTeamNames[lg.rivalTeamId]:"OPEN SLOT";
            HqText(screen,"ROOM "+lg.code+"   ·   STATUS: "+lg.status,814,150,510,36,22,lg.status=="RACING"?F1Green:F1Teal,TextAnchor.MiddleLeft,true,true);
            var refBtn=Btn(screen,"REFRESH",1372,148,184,42,()=>StartCoroutine(FetchOnlineLeagueRoutine(lg.code)));
            ButtonText(refBtn).fontSize=17;refBtn.interactable=!onlineBusy;

            // Human P1 & P2 cards
            Block(screen,814,198,366,86,F1CardSub).GetComponent<Image>().raycastTarget=false;
            Block(screen,814,198,6,86,F1Red).GetComponent<Image>().raycastTarget=false;
            HqText(screen,"PLAYER 1 (HOST)  ·  "+(lg.hostReady?"READY":"WAITING"),828,204,344,26,15,lg.hostReady?F1Green:F1Amber,TextAnchor.MiddleLeft,true);
            HqText(screen,(string.IsNullOrEmpty(lg.hostName)?"Host":lg.hostName).ToUpperInvariant(),828,230,344,26,19,White,TextAnchor.MiddleLeft,true);
            HqText(screen,p1Team.ToUpperInvariant(),828,256,344,24,16,F1Teal,TextAnchor.MiddleLeft,true);

            Block(screen,1190,198,366,86,F1CardSub).GetComponent<Image>().raycastTarget=false;
            Block(screen,1190,198,6,86,F1Teal).GetComponent<Image>().raycastTarget=false;
            HqText(screen,"PLAYER 2 (ONLINE)  ·  "+(string.IsNullOrEmpty(lg.rivalUid)?"OPEN":lg.rivalReady?"READY":"WAITING"),1204,204,344,26,15,lg.rivalReady?F1Green:F1Amber,TextAnchor.MiddleLeft,true);
            HqText(screen,string.IsNullOrEmpty(lg.rivalName)?"WAITING FOR RIVAL...":lg.rivalName.ToUpperInvariant(),1204,230,344,26,19,White,TextAnchor.MiddleLeft,true);
            HqText(screen,p2Team.ToUpperInvariant(),1204,256,344,24,16,F1Teal,TextAnchor.MiddleLeft,true);

            // 12-team grid summary (2 columns x 6 rows)
            HqText(screen,"12-TEAM GRID  ·  ROUND "+lg.round+"  ·  "+lg.venueKey.ToUpperInvariant()+" ("+lg.laps+" LAPS)  ·  FLAGS: "+lg.antiCheatFlags,814,292,742,26,15,F1Sub,TextAnchor.MiddleLeft,true);
            for(int i=0;i<12;i++){
                float gx=814+(i/6)*376,gy=322+(i%6)*44;
                bool isP1=i==lg.hostTeamId,isP2=i==lg.rivalTeamId;
                Block(screen,gx,gy,366,38,isP1||isP2?F1CardHi:F1CardSub).GetComponent<Image>().raycastTarget=false;
                Block(screen,gx,gy,5,38,isP1?F1Red:isP2?F1Teal:F1Border).GetComponent<Image>().raycastTarget=false;
                int pts=lg.standings!=null&&lg.standings.Length>=24?lg.standings[i*2]+lg.standings[i*2+1]:0;
                HqText(screen,OnlineTeamCodes[i]+"  "+OnlineTeamNames[i].ToUpperInvariant(),gx+12,gy,204,38,16,White,TextAnchor.MiddleLeft,isP1||isP2);
                HqText(screen,(isP1?"P1 HOST":isP2?"P2 ONLINE":"AI TEAM")+"  ·  "+pts+"P",gx+216,gy,142,38,14,isP1?F1Red:isP2?F1Teal:F1Sub,TextAnchor.MiddleRight,true);
            }

            // Ready / Launch Race buttons
            var readyBtn=Btn(screen,"MARK READY (ANTI-CHEAT CHECK)",814,600,366,68,()=>StartCoroutine(MarkOnlineReadyRoutine(lg.code)),lg.status=="LOBBY_READY");
            ButtonText(readyBtn).fontSize=17;readyBtn.interactable=!onlineBusy&&!string.IsNullOrEmpty(lg.rivalUid)&&lg.status!="RACING";

            var raceBtn=Btn(screen,"LAUNCH ONLINE RACE  ›",1190,600,366,68,LaunchOnlineRace,lg.status=="RACING");
            ButtonText(raceBtn).fontSize=18;raceBtn.interactable=!onlineBusy&&lg.status=="RACING"&&lg.roundSeed>0;

            HqText(screen,"SEED #"+lg.roundSeed+"  ·  NONCE "+(string.IsNullOrEmpty(lg.roundNonce)?"—":lg.roundNonce.Substring(0,Math.Min(10,lg.roundNonce.Length)))+"…  ·  "+(string.IsNullOrEmpty(onlineVerifyBanner)?"Server Anti-Cheat Ready":onlineVerifyBanner),814,678,742,88,16,F1Teal);
        }

        // BOTTOM STATUS BAR + BACK BUTTON
        HqText(screen,onlineBusy?"SYNCING WITH GOOGLE CLOUD RUN SERVER...":onlineStatusText,336,796,1240,76,19,onlineBusy?F1Amber:White);
        Btn(screen,"BACK",24,796,290,76,onlineReturn??(Action)MainMenu);
    }

    void LaunchOnlineRace(){
        if(onlineLeague==null||onlineLeague.status!="RACING"||onlineLeague.roundSeed<=0)return;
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

    IEnumerator TestOnlineServerRoutine(){
        onlineBusy=true;
        onlineStatusText="Connecting to "+OnlineServerUrl+" ...";
        RenderOnlineLeaguePage();
        using(var req=UnityWebRequest.Get(OnlineServerUrl+"/api/health")){
            req.timeout=15;
            yield return req.SendWebRequest();
            onlineBusy=false;
            if(req.result==UnityWebRequest.Result.Success){
                onlineStatusText="Cloud Run Online Server OK (12-Team Anti-Cheat Active). Tap SIGN IN WITH GOOGLE to play.";
            }else{
                onlineStatusText="Server unreachable: "+req.error;
            }
            RenderOnlineLeaguePage();
        }
    }

    IEnumerator CreateOnlineLeagueRoutine(){
        onlineStatusText="Creating 12-team online league on Google Cloud Run...";
        RenderOnlineLeaguePage();
        string vKey=calendar!=null&&calendar.venues.Length>0?calendar.venues[Mathf.Clamp(venue,0,calendar.venues.Length-1)].key:"bahrain";
        var payload=new OnlineCreateReq{
            teamId=onlineSelectedTeam,
            laps=12,
            venueKey=vKey,
            integrity=BuildOnlineIntegrity()
        };
        yield return SendOnlineJson("POST","/api/leagues",JsonUtility.ToJson(payload),(env,err)=>{
            if(err!=null){onlineStatusText="Create failed: "+err;}
            else{
                onlineLocalTeam=onlineSelectedTeam;
                ApplyOnlineLeague(env.league,"League created — share code "+env.league.code+" with Player 2!");
                onlineStatusText="League "+env.league.code+" created! Share code with Player 2 to fill the 12-team grid.";
            }
            RenderOnlineLeaguePage();
        });
    }

    IEnumerator JoinOnlineLeagueRoutine(string code){
        onlineStatusText="Joining room "+code+" as Player 2...";
        RenderOnlineLeaguePage();
        var payload=new OnlineJoinReq{
            teamId=onlineSelectedTeam,
            integrity=BuildOnlineIntegrity()
        };
        yield return SendOnlineJson("POST","/api/leagues/"+UnityWebRequest.EscapeURL(code)+"/join",JsonUtility.ToJson(payload),(env,err)=>{
            if(err!=null){onlineStatusText="Join failed: "+err;}
            else{
                onlineLocalTeam=onlineSelectedTeam;
                ApplyOnlineLeague(env.league,"Joined 12-team league as Player 2!");
                onlineStatusText="Joined "+env.league.code+"! Tap MARK READY when both players are set.";
            }
            RenderOnlineLeaguePage();
        });
    }

    IEnumerator FetchOnlineLeagueRoutine(string code){
        onlineStatusText="Syncing room "+code+"...";
        RenderOnlineLeaguePage();
        yield return SendOnlineJson("GET","/api/leagues/"+UnityWebRequest.EscapeURL(code),null,(env,err)=>{
            if(err!=null){onlineStatusText="Refresh failed: "+err;}
            else{
                ApplyOnlineLeague(env.league);
                onlineStatusText="Synced room "+env.league.code+" ("+env.league.status+").";
            }
            RenderOnlineLeaguePage();
        });
    }

    IEnumerator MarkOnlineReadyRoutine(string code){
        onlineStatusText="Verifying client integrity & marking READY...";
        RenderOnlineLeaguePage();
        var payload=new OnlineReadyReq{integrity=BuildOnlineIntegrity()};
        yield return SendOnlineJson("POST","/api/leagues/"+UnityWebRequest.EscapeURL(code)+"/ready",JsonUtility.ToJson(payload),(env,err)=>{
            if(err!=null){onlineStatusText="Ready check rejected: "+err;}
            else{
                ApplyOnlineLeague(env.league,env.league.status=="RACING"?"BOTH READY — Launch Online Race!":"Waiting for opponent to mark Ready...");
                onlineStatusText=env.league.status=="RACING"?"Both players READY! Seed #"+env.league.roundSeed+" issued by server.":"Marked READY! Waiting for the other player.";
            }
            RenderOnlineLeaguePage();
        });
    }

    IEnumerator SubmitOnlineRaceRoutine(int[] order,float fastestLap){
        string code=onlineRoomCode;
        onlineVerifyBanner="Submitting 24-car result to Cloud Run Anti-Cheat...";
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
