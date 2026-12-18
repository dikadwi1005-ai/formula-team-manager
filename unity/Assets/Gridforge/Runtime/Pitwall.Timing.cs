using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    const int TowerCapacity=BroadcastHudLayout.Rows;
    static readonly Color FastPurple=new Color(.74f,.30f,1f,1);
    static readonly Color F1Slate=new Color(.088f,.106f,.150f,.92f);
    static readonly Color F1SlateHi=new Color(.155f,.184f,.248f,.94f);
    static readonly Color F1SelWhite=new Color(.945f,.955f,.975f,1f);
    static readonly Color F1DarkInk=new Color(.078f,.098f,.145f,1f);
    static readonly Color F1Cyan=new Color(.15f,.78f,.92f,1f);
    static readonly Color F1TowerGapTint=new Color(.205f,.238f,.305f,.74f);
    sealed class TowerRow {
        public Text position,code,gap,tyre,fast,team;
        public TimingTeamMark mark;
        public Image background,gapBg,teamBar,tyreRing;
        public GameObject root;
    }
    TowerRow[] raceTower,sessionTower;Text raceTowerFooter,sessionTowerFooter,raceTowerTitle,sessionTowerTitle;
    Text raceTowerLapText,sessionTowerLapText;
    Image raceTowerFrame,sessionTowerFrame;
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
        if(!f1RoundedSprite)EnsureTheme();
        int count=Math.Min(TowerCapacity,roster.carCount());
        float tw=230f;
        float topHdrH=76f;
        float rowH=24f;
        float th=topHdrH+count*rowH+8f;
        var parent=Rect(screen,"Full field timing",x,y,tw,th);
        if(title=="RACE")raceTowerRoot=parent.gameObject;else sessionTowerRoot=parent.gameObject;

        // 1:1 F1 Manager 24 Rounded Dark Carbon Timing Tower with crisp outer rim (Image 1 & 2)
        var frame=ChildBox(parent,tw,th,0,0,tw,th,new Color(.62f,.67f,.76f,.62f),true,false);
        if(title=="RACE")raceTowerFrame=frame;else sessionTowerFrame=frame;
        ChildBox(parent,tw,th,2,2,tw-4,th-4,F1Slate,true,false);

        // Row 1: [Brand Logo]   RACE (h=28)
        ChildBox(parent,tw,th,2,2,tw-4,28,new Color(.110f,.132f,.184f,.96f),false,false);
        ChildIcon(parent,tw,th,"brand",12,6,48,20,White);
        ChildText(parent,tw,th,title=="RACE"?"RACE":title,72,2,tw-84,28,15,White,TextAnchor.MiddleRight,true);

        // Row 2: LAP 1 / 70 (centered, h=22)
        var lapLbl=ChildText(parent,tw,th,title=="RACE"?"LAP 1 / 12":title,8,30,tw-16,22,13,White,TextAnchor.MiddleCenter,true);
        if(title=="RACE")raceTowerLapText=lapLbl;else sessionTowerLapText=lapLbl;

        // Row 3: <   INTERVAL   > (h=24)
        ChildBox(parent,tw,th,2,52,tw-4,24,F1SlateHi,false,false);
        header=ChildText(parent,tw,th,title=="RACE"?"INTERVAL":"BEST LAP",32,52,tw-64,24,13,White,TextAnchor.MiddleCenter,true);
        if(title=="RACE"){
            int metricCount=Enum.GetValues(typeof(TowerMetric)).Length;
            var prevBtn=ChildRect(parent,tw,th,4,52,28,24,"PrevMetric");
            prevBtn.gameObject.AddComponent<Image>().color=new Color(0,0,0,.001f);
            prevBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                towerMetric=(TowerMetric)(((int)towerMetric+metricCount-1)%metricCount);RefreshRaceTower();
            });
            ChildText(prevBtn,28,24,"‹",0,0,28,24,16,F1Sub,TextAnchor.MiddleCenter,true);

            var nextBtn=ChildRect(parent,tw,th,tw-32,52,28,24,"NextMetric");
            nextBtn.gameObject.AddComponent<Image>().color=new Color(0,0,0,.001f);
            nextBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                towerMetric=(TowerMetric)(((int)towerMetric+1)%metricCount);RefreshRaceTower();
            });
            ChildText(nextBtn,28,24,"›",0,0,28,24,16,F1Sub,TextAnchor.MiddleCenter,true);

            var midBtn=ChildRect(parent,tw,th,32,52,tw-64,24,"MetricMenu");
            midBtn.gameObject.AddComponent<Image>().color=new Color(0,0,0,.001f);
            midBtn.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                if(hudPopup&&hudPopup.name=="Timing metrics"){CloseHudPopup();return;}
                float popW=216f,popH=metricCount*38f+14f;
                var popup=HudPopup("Timing metrics",x+tw+10,y+44,popW,popH);popup.name="Timing metrics";
                foreach(TowerMetric metric in Enum.GetValues(typeof(TowerMetric))){
                    var chosen=metric;
                    HudButtonChild(popup,popW,popH,BroadcastFeatures.Heading(chosen),8,7+(int)chosen*38,popW-16,34,()=>{towerMetric=chosen;CloseHudPopup();RefreshRaceTower();},chosen==towerMetric,14);
                }
            });
        }

        // Driver rows: exact 1:1 F1M24 4-column spacious layout (Pos | Team Emblem | Code | Frosted Right Gap Cell)
        var rows=new TowerRow[count];
        float rw=tw-4;
        for(int i=0;i<count;i++){
            int index=i;
            var rt=ChildRect(parent,tw,th,2,topHdrH+i*rowH,rw,rowH,"Timing row "+i);
            var bg=rt.gameObject.AddComponent<Image>();bg.color=new Color(.078f,.095f,.136f,i%2==0?.90f:.82f);
            var hit=rt.gameObject.AddComponent<Button>();hit.targetGraphic=bg;hit.onClick.AddListener(()=>focus(index));

            // Right-half frosted translucent gap strip (matches Image 1 & 2 exact two-tone split!)
            var gapBg=ChildBox(rt,rw,rowH,112,0,rw-112,rowH,F1TowerGapTint,false,false);
            var tBar=ChildBox(rt,rw,rowH,28,4,3,rowH-8,White,false,false);
            var mark=ChildRect(rt,rw,rowH,34,4,22,16,"Team identity").gameObject.AddComponent<TimingTeamMark>();mark.raycastTarget=false;

            // Crisp square 18x18 circular Pirelli Tyre Ring — shown ONLY in Tyre / PitStops metric mode so INTERVAL is 100% clean!
            var tRingRt=ChildRect(rt,rw,rowH,rw-24,3,18,18,"TyreRing");
            var tRing=tRingRt.gameObject.AddComponent<Image>();
            tRing.sprite=f1TyreRingSprite;tRing.color=White;tRing.raycastTarget=false;

            var posLbl=ChildText(rt,rw,rowH,"",2,0,26,rowH,13,White,TextAnchor.MiddleCenter,true);
            var teamLbl=ChildText(rt,rw,rowH,"",34,4,22,16,9,White,TextAnchor.MiddleCenter,true);
            var codeLbl=ChildText(rt,rw,rowH,"",60,0,50,rowH,14,White,TextAnchor.MiddleLeft,true);
            var fastLbl=ChildText(rt,rw,rowH,"",114,0,34,rowH,10,FastPurple,TextAnchor.MiddleLeft,true);
            var gapLbl=ChildText(rt,rw,rowH,"",114,0,rw-122,rowH,13,White,TextAnchor.MiddleRight,true);
            var tyreLbl=ChildText(tRingRt,18,18,"",0,0,18,18,10,White,TextAnchor.MiddleCenter,true);

            rows[i]=new TowerRow{
                root=rt.gameObject,background=bg,gapBg=gapBg,teamBar=tBar,mark=mark,tyreRing=tRing,
                position=posLbl,team=teamLbl,code=codeLbl,fast=fastLbl,gap=gapLbl,tyre=tyreLbl
            };
        }
        footer=null;return rows;
    }

    void FillTower(TowerRow row,int rank,int id,string gap,int tyre,bool player,bool fastest=false,bool showTyreBadge=false){
        row.root.SetActive(true);
        bool focusedPlayer=player&&id==roster.playerSlot(hudFocusSeat);
        var tint=TeamTint(roster.slotTeam(id/2).color);
        row.teamBar.color=tint;
        row.mark.SetIdentity(roster.sourceTeamIndex(id/2),Color.Lerp(tint,new Color(.05f,.07f,.10f),.25f));
        row.team.text=roster.slotTeam(id/2).code;row.team.color=White;

        // 1:1 F1M24: Active focused player row highlights in CRISP WHITE with dark ink text (Image 1 & 2!)
        Color fg=focusedPlayer?F1DarkInk:White;
        Color fgSub=focusedPlayer?new Color(.16f,.20f,.28f,1f):new Color(.88f,.91f,.96f,1f);
        row.position.text=(rank+1).ToString();
        row.position.color=focusedPlayer?F1DarkInk:fgSub;
        row.code.text=TimingDisplay.Code(roster.slotDriver(id).name);row.code.color=fg;
        row.gap.text=gap;row.gap.color=fastest&&!focusedPlayer?FastPurple:fg;
        row.fast.text=fastest?"FL":"";

        var tCol=TyreTint(tyre);
        if(row.tyreRing)row.tyreRing.gameObject.SetActive(showTyreBadge);
        if(showTyreBadge){
            row.tyre.text=RaceSim.TYRE_LETTERS[Mathf.Clamp(tyre,0,4)].ToString();
            row.tyre.color=tCol;
            if(row.tyreRing)row.tyreRing.color=tCol;
            // Shift gap text left of tyre ring when badge is shown
            row.gap.rectTransform.anchorMax=new Vector2(0.86f,1f);
        }else{
            row.gap.rectTransform.anchorMax=new Vector2(0.965f,1f);
        }

        if(focusedPlayer){
            row.background.color=F1SelWhite;
            if(row.gapBg)row.gapBg.color=new Color(.89f,.91f,.95f,1f);
        }else if(player){
            row.background.color=new Color(tint.r*.38f,tint.g*.38f,tint.b*.38f,.88f);
            if(row.gapBg)row.gapBg.color=new Color(Mathf.Lerp(F1TowerGapTint.r,tint.r,.18f),Mathf.Lerp(F1TowerGapTint.g,tint.g,.18f),Mathf.Lerp(F1TowerGapTint.b,tint.b,.18f),.78f);
        }else{
            row.background.color=new Color(.078f,.095f,.136f,rank%2==0?.90f:.82f);
            if(row.gapBg)row.gapBg.color=F1TowerGapTint;
        }
    }

    void RefreshRaceTower(){
        if(raceTower==null||race==null||!raceTowerTitle)return;
        int curLap=Math.Min(race.laps,(int)race.leaderLap()+1);
        Color frameCol=new Color(.62f,.67f,.76f,.62f);
        if(raceTowerLapText){
            if(formation!=null){
                raceTowerLapText.text="FORMATION  "+formation.CarsSettled+"/"+race.cars.Length;
                raceTowerLapText.color=F1Amber;
            }else if(race.complete){
                raceTowerLapText.text="Finished";
                raceTowerLapText.color=F1Red;
                frameCol=new Color(.88f,.22f,.22f,.85f);
            }else{
                string ctrl=race.control.label().ToUpperInvariant();
                bool isGreen=ctrl=="GREEN"||ctrl=="GREEN FLAG";
                raceTowerLapText.text=isGreen?"LAP "+curLap+" / "+race.laps:"LAP "+curLap+"/"+race.laps+" · "+ctrl;
                if(ctrl.Contains("RED")){raceTowerLapText.color=F1Red;frameCol=F1Red;}
                else if(ctrl.Contains("YELLOW")||ctrl.Contains("SC")||ctrl.Contains("VSC")){raceTowerLapText.color=F1Amber;frameCol=F1Amber;}
                else raceTowerLapText.color=White;
            }
        }
        if(raceTowerFrame)raceTowerFrame.color=frameCol;
        raceTowerTitle.text=BroadcastFeatures.Heading(towerMetric).ToUpperInvariant();
        int fastest=BroadcastHudLayout.FastestDriver(race);
        bool showTyre=towerMetric==TowerMetric.TyreAge;
        for(int i=0;i<raceTower.Length;i++){
            var row=raceTower[i];if(i>=race.order.Length){row.root.SetActive(false);continue;}
            int id=race.order[i];var c=race.cars[id];
            string gap=BroadcastFeatures.RaceTiming(race,i,towerMetric,formation!=null);
            if(formation!=null)gap=formation.DriverStatus(i);
            else if(towerMetric==TowerMetric.Interval&&i==0)gap="-";
            FillTower(row,i,id,gap,c.tyre,race.isPlayer(id),fastest==id,showTyre);
            if(formation==null){
                if(c.pit==3||c.pit==2||c.pit==4){row.fast.text=c.pit==3?"PIT":c.pit==2?"IN":"OUT";row.fast.color=F1Amber;}
                else if(c.punctured){row.fast.text="PUNC";row.fast.color=F1Red;}
                else if(c.finish>0&&race.complete){row.fast.text="🏁";row.fast.color=White;}
                else if(c.blueFlag){row.fast.text="BLUE";row.fast.color=F1Cyan;}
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
        if(sessionTowerLapText)sessionTowerLapText.text=a.Finished?"Finished":FormatClock(a.Remaining);
        if(sessionTowerLapText&&a.Finished)sessionTowerLapText.color=F1Red;
        sessionTowerTitle.text="BEST LAP";
        for(int i=0;i<sessionTower.Length;i++){
            var row=sessionTower[i];if(i>=ids.Length){row.root.SetActive(false);continue;}
            int id=ids[i];var c=a.cars[id];bool timed=c.best>0&&!float.IsInfinity(c.best);string gap=timed?FormatLap(c.best):SessionPhase(c);
            FillTower(row,i,id,gap,c.tyre,c.player,i==0&&timed,false);
            if(c.blocked||c.yielding||c.impedingWarnings>0||c.gridPenalty>0){row.fast.text=c.gridPenalty>0?"-"+c.gridPenalty+"G":c.blocked?"BLK":c.yielding?"YLD":"W"+c.impedingWarnings;row.fast.color=F1Amber;}else row.fast.color=FastPurple;
        }
    }

    void BuildRaceTower(){
        page=0;raceTower=BuildTower(14,14,BroadcastHudLayout.TowerWidth,"RACE",row=>{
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
