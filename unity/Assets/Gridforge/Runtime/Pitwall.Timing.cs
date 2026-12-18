using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    const int TowerCapacity=BroadcastHudLayout.Rows;
    static readonly Color FastPurple=new Color(.74f,.30f,1f,1);
    static readonly Color F1Slate=new Color(.094f,.114f,.161f,.92f);
    static readonly Color F1SlateHi=new Color(.145f,.173f,.239f,.95f);
    static readonly Color F1SelWhite=new Color(.95f,.96f,.98f,1f);
    static readonly Color F1DarkInk=new Color(.078f,.098f,.145f,1f);
    static readonly Color F1Cyan=new Color(.15f,.78f,.92f,1f);
    sealed class TowerRow {
        public Text position,code,gap,tyre,fast,team;
        public TimingTeamMark mark;
        public Image background,teamBar,tyreRing;
        public GameObject root;
    }
    TowerRow[] raceTower,sessionTower;Text raceTowerFooter,sessionTowerFooter,raceTowerTitle,sessionTowerTitle;
    Text raceTowerLapText,sessionTowerLapText;
    Font timingItalic;TowerMetric towerMetric=TowerMetric.Interval;
    int hudFocusSeat=0;

    Text TimingText(Transform parent,string value,float x,float y,float width,float height,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool italic=false){
        var t=Label(parent,value,x,y,width,height,size,color,align);
        if(menuBold)t.font=menuBold;else if(menuFont)t.font=menuFont;
        t.fontStyle=FontStyle.Normal;
        t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
    }
    static Color TeamTint(string hex){return ColorUtility.TryParseHtmlString("#"+hex,out var c)?c:White;}
    static Color TyreTint(int compound)=>TeamTint(RaceSim.TYRE_COLORS[Mathf.Clamp(compound,0,4)]);

    TowerRow[] BuildTower(float x,float y,float width,string title,Action<int> focus,Action cycle,out Text footer,out Text header){
        if(!f1CardSprite)EnsureTheme();
        int count=Math.Min(TowerCapacity,roster.carCount());
        float displayW=238f;
        float topHdrH=74f;
        float rowStep=24.5f;
        float height=topHdrH+count*rowStep+8f;
        var parent=Rect(screen,"Full field timing",x,y,displayW,height);
        if(title=="RACE")raceTowerRoot=parent.gameObject;else sessionTowerRoot=parent.gameObject;

        // 1:1 F1 Manager 24 Dark Carbon Translucent Shell + Subtle White/Silver Border (Image 1 & 2)
        Block(parent,0,0,W,H,new Color(.52f,.58f,.68f,.55f)).GetComponent<Image>().raycastTarget=false;
        var shell=Block(parent,10,4,W-20,H-8,F1Slate);shell.GetComponent<Image>().raycastTarget=false;

        // Top Row: [Logo]  RACE  (y=0..26)
        float h1=26f*H/height;
        Block(parent,10,4,W-20,h1,new Color(.115f,.138f,.192f,.96f)).GetComponent<Image>().raycastTarget=false;
        HqIcon(parent,"brand",70,8,340,h1-10,White);
        TimingText(parent,title=="RACE"?"RACE":title,440,4,1080,h1,15,White,TextAnchor.MiddleRight);

        // Second Row: LAP 1 / 70 (centered, y=26..48)
        float y2=26f*H/height,h2=22f*H/height;
        var lapLbl=TimingText(parent,title=="RACE"?"LAP 1 / 12":title,20,y2,1560,h2,13,F1Sub,TextAnchor.MiddleCenter);
        if(title=="RACE")raceTowerLapText=lapLbl;else sessionTowerLapText=lapLbl;

        // Third Row: <   INTERVAL   >  (y=48..74)
        float y3=48f*H/height,h3=26f*H/height;
        Block(parent,10,y3,W-20,h3,F1SlateHi).GetComponent<Image>().raycastTarget=false;
        header=TimingText(parent,title=="RACE"?"INTERVAL":"BEST LAP",260,y3,1080,h3,13,White,TextAnchor.MiddleCenter);
        if(title=="RACE"){
            int metricCount=Enum.GetValues(typeof(TowerMetric)).Length;
            var prevBtn=Rect(parent,"PrevMetric",20,y3,240,h3);
            var pImg=prevBtn.gameObject.AddComponent<Image>();pImg.color=new Color(0,0,0,.001f);
            prevBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                towerMetric=(TowerMetric)(((int)towerMetric+metricCount-1)%metricCount);RefreshRaceTower();
            });
            TimingText(prevBtn,"‹",0,0,W,H,16,F1Sub,TextAnchor.MiddleCenter);

            var nextBtn=Rect(parent,"NextMetric",1340,y3,240,h3);
            var nImg=nextBtn.gameObject.AddComponent<Image>();nImg.color=new Color(0,0,0,.001f);
            nextBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                towerMetric=(TowerMetric)(((int)towerMetric+1)%metricCount);RefreshRaceTower();
            });
            TimingText(nextBtn,"›",0,0,W,H,16,F1Sub,TextAnchor.MiddleCenter);

            var midBtn=Rect(parent,"MetricMenu",260,y3,1080,h3);
            var mImg=midBtn.gameObject.AddComponent<Image>();mImg.color=new Color(0,0,0,.001f);
            midBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                if(hudPopup&&hudPopup.name=="Timing metrics"){CloseHudPopup();return;}
                float popH=metricCount*42+14;
                var popup=HudPopup("Timing metrics",x+displayW+10,y+44,218,popH);popup.name="Timing metrics";
                foreach(TowerMetric metric in Enum.GetValues(typeof(TowerMetric))){
                    var chosen=metric;
                    HudButton(popup,BroadcastFeatures.Heading(chosen),40,(8+(int)chosen*42)*H/popH,1520,38*H/popH,()=>{towerMetric=chosen;CloseHudPopup();RefreshRaceTower();},chosen==towerMetric,15);
                }
            });
        }

        // Driver rows
        var rows=new TowerRow[count];
        for(int i=0;i<count;i++){
            int index=i;
            var rt=Rect(parent,"Timing row "+i,12,(topHdrH+i*rowStep)*H/height,1576,rowStep*H/height);
            var bg=rt.gameObject.AddComponent<Image>();bg.color=new Color(.082f,.098f,.140f,i%2==0?.88f:.72f);
            var hit=rt.gameObject.AddComponent<Button>();hit.targetGraphic=bg;hit.onClick.AddListener(()=>focus(index));

            var tBar=Block(rt,196,100,32,700,White).GetComponent<Image>();tBar.sprite=null;tBar.raycastTarget=false;
            var mark=Rect(rt,"Team identity",236,110,170,680).gameObject.AddComponent<TimingTeamMark>();mark.raycastTarget=false;
            var tRing=Rect(rt,"TyreRing",1418,80,142,740).gameObject.AddComponent<Image>();
            tRing.sprite=f1TyreRingSprite;tRing.color=White;tRing.raycastTarget=false;

            rows[i]=new TowerRow{
                root=rt.gameObject,background=bg,teamBar=tBar,mark=mark,tyreRing=tRing,
                position=TimingText(rt,"",8,0,180,900,14,White,TextAnchor.MiddleCenter),
                team=TimingText(rt,"",236,80,170,740,10,White,TextAnchor.MiddleCenter),
                code=TimingText(rt,"",424,0,280,900,15,White,TextAnchor.MiddleLeft),
                fast=TimingText(rt,"",706,0,150,900,11,FastPurple,TextAnchor.MiddleCenter),
                gap=TimingText(rt,"",856,0,546,900,14,White,TextAnchor.MiddleRight),
                tyre=TimingText(rt,"",1418,0,142,900,12,White,TextAnchor.MiddleCenter)
            };
        }
        footer=null;return rows;
    }

    void FillTower(TowerRow row,int rank,int id,string gap,int tyre,bool player,bool fastest=false){
        row.root.SetActive(true);
        bool focusedPlayer=player&&id==roster.playerSlot(hudFocusSeat);
        var tint=TeamTint(roster.slotTeam(id/2).color);
        row.teamBar.color=tint;
        row.mark.SetIdentity(roster.sourceTeamIndex(id/2),Color.Lerp(tint,new Color(.05f,.07f,.10f),.25f));
        row.team.text=roster.slotTeam(id/2).code;row.team.color=White;

        // 1:1 F1M24: Active focused player row highlights in crisp WHITE with dark text (Image 1 & 2!)
        Color fg=focusedPlayer?F1DarkInk:White;
        Color fgSub=focusedPlayer?new Color(.18f,.22f,.30f,1f):new Color(.82f,.86f,.92f,1f);
        row.position.text=(rank+1).ToString();
        row.position.color=focusedPlayer?F1DarkInk:(rank==0?F1Amber:fgSub);
        row.code.text=TimingDisplay.Code(roster.slotDriver(id).name);row.code.color=fg;
        row.gap.text=gap;row.gap.color=fastest&&!focusedPlayer?FastPurple:fg;
        row.fast.text=fastest?"FL":"";
        var tCol=TyreTint(tyre);
        row.tyre.text=RaceSim.TYRE_LETTERS[Mathf.Clamp(tyre,0,4)].ToString();
        row.tyre.color=tCol;
        if(row.tyreRing)row.tyreRing.color=tCol;

        if(focusedPlayer)row.background.color=F1SelWhite;
        else if(player)row.background.color=new Color(tint.r*.42f,tint.g*.42f,tint.b*.42f,.82f);
        else row.background.color=new Color(.082f,.098f,.140f,rank%2==0?.88f:.72f);
    }

    void RefreshRaceTower(){
        if(raceTower==null||race==null||!raceTowerTitle)return;
        int curLap=Math.Min(race.laps,(int)race.leaderLap()+1);
        if(raceTowerLapText){
            if(formation!=null)raceTowerLapText.text="FORMATION  ·  "+formation.CarsSettled+"/"+race.cars.Length;
            else if(race.complete){raceTowerLapText.text="FINISHED";raceTowerLapText.color=F1Red;}
            else{
                string ctrl=race.control.label().ToUpperInvariant();
                raceTowerLapText.text=ctrl=="GREEN"||ctrl=="GREEN FLAG"?"LAP "+curLap+" / "+race.laps:"LAP "+curLap+"/"+race.laps+" · "+ctrl;
                raceTowerLapText.color=ctrl.Contains("RED")?F1Red:(ctrl.Contains("YELLOW")||ctrl.Contains("SC")||ctrl.Contains("VSC"))?F1Amber:F1Sub;
            }
        }
        raceTowerTitle.text=BroadcastFeatures.Heading(towerMetric).ToUpperInvariant();
        int fastest=BroadcastHudLayout.FastestDriver(race);
        for(int i=0;i<raceTower.Length;i++){
            var row=raceTower[i];if(i>=race.order.Length){row.root.SetActive(false);continue;}
            int id=race.order[i];var c=race.cars[id];
            string gap=BroadcastFeatures.RaceTiming(race,i,towerMetric,formation!=null);
            if(formation!=null)gap=formation.DriverStatus(i);
            FillTower(row,i,id,gap,c.tyre,race.isPlayer(id),fastest==id);
            if(formation==null){
                if(c.pit==3||c.pit==2||c.pit==4){row.fast.text=c.pit==3?"BOX":c.pit==2?"IN":"OUT";row.fast.color=F1Amber;}
                else if(c.punctured){row.fast.text="PUNC";row.fast.color=F1Red;}
                else if(c.blueFlag){row.fast.text="BLUE";row.fast.color=F1Cyan;}
                else if(c.wing>.3f){row.fast.text="DRS";row.fast.color=F1Green;}
                else{row.fast.color=FastPurple;}
                if(towerMetric==TowerMetric.Sector&&c.pit<2){
                    int status=BroadcastFeatures.SectorStatus(race,c);
                    row.gap.color=status==3?FastPurple:status==2?F1Green:status==1?F1Amber:row.gap.color;
                }
                if(towerMetric==TowerMetric.GridDelta){int delta=c.gridPosition-i-1;row.gap.color=delta>0?F1Green:delta<0?F1Red:row.gap.color;}
            }
        }
    }

    void RefreshSessionTower(WeekendFlow.Session a){
        if(sessionTower==null||!sessionTowerTitle)return;
        var ids=a.Ranked();
        if(sessionTowerLapText)sessionTowerLapText.text=a.Finished?"FINISHED":FormatClock(a.Remaining);
        sessionTowerTitle.text="BEST LAP";
        for(int i=0;i<sessionTower.Length;i++){
            var row=sessionTower[i];if(i>=ids.Length){row.root.SetActive(false);continue;}
            int id=ids[i];var c=a.cars[id];bool timed=c.best>0&&!float.IsInfinity(c.best);string gap=timed?FormatLap(c.best):SessionPhase(c);
            FillTower(row,i,id,gap,c.tyre,c.player,i==0&&timed);
            if(c.blocked||c.yielding||c.impedingWarnings>0||c.gridPenalty>0){row.fast.text=c.gridPenalty>0?"-"+c.gridPenalty+"G":c.blocked?"BLK":c.yielding?"YLD":"W"+c.impedingWarnings;row.fast.color=F1Amber;}else row.fast.color=FastPurple;
        }
    }

    void BuildRaceTower(){
        page=0;raceTower=BuildTower(16,14,BroadcastHudLayout.TowerWidth,"RACE",row=>{
            if(row<race.order.Length){
                int id=race.order[row];
                world.Focus(id);
                if(id==roster.playerSlot(0))hudFocusSeat=0;else if(id==roster.playerSlot(1))hudFocusSeat=1;
                RefreshRace();
            }
        },null,out raceTowerFooter,out raceTowerTitle);
        RefreshRaceTower();
    }
}
}
