using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    const int TowerCapacity=BroadcastHudLayout.Rows;
    static readonly Color FastPurple=new Color(.74f,.30f,1f,1);
    sealed class TowerRow {
        public Text position,code,gap,tyre,fast,team;
        public TimingTeamMark mark;
        public Image background,teamBar,tyrePill;
        public GameObject root;
    }
    TowerRow[] raceTower,sessionTower;Text raceTowerFooter,sessionTowerFooter,raceTowerTitle,sessionTowerTitle;
    Font timingItalic;TowerMetric towerMetric=TowerMetric.Leader;
    Text TimingText(Transform parent,string value,float x,float y,float width,float height,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool italic=false){
        var t=Label(parent,value,x,y,width,height,size,color,align);
        if(!timingItalic)timingItalic=Resources.Load<Font>("Gridforge/Barlow-BoldItalic");
        if(italic&&timingItalic)t.font=timingItalic;else if(menuBold)t.font=menuBold;
        t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
    }
    static Color TeamTint(string hex){return ColorUtility.TryParseHtmlString("#"+hex,out var c)?c:White;}
    static Color TyreTint(int compound)=>TeamTint(RaceSim.TYRE_COLORS[Mathf.Clamp(compound,0,4)]);
    TowerRow[] BuildTower(float x,float y,float width,string title,Action<int> focus,Action cycle,out Text footer,out Text header){
        int count=Math.Min(TowerCapacity,roster.carCount());float height=BroadcastHudLayout.Height(count),step=BroadcastHudLayout.TowerRow,headerH=BroadcastHudLayout.TowerHeader;
        // 1:1 F1 TV / F1 Manager 24 Broadcast Timing Tower (254px wide on 1600x900 mobile canvas)
        float displayW=Mathf.Max(width,254f);
        var parent=Rect(screen,"Full field timing",x,y,displayW,height);
        if(title=="RACE")raceTowerRoot=parent.gameObject;else sessionTowerRoot=parent.gameObject;
        // Outer subtle hairline border + obsidian broadcast backdrop
        var border=Block(parent,-6,-3,W+12,H+6,new Color(.24f,.31f,.44f,.58f));border.GetComponent<Image>().sprite=null;border.GetComponent<Image>().raycastTarget=false;
        var shell=Block(parent,0,0,W,H,new Color(.035f,.047f,.075f,.88f));shell.GetComponent<Image>().sprite=null;
        Block(parent,0,0,W,headerH*H/height,new Color(.063f,.082f,.129f,.98f)).GetComponent<Image>().raycastTarget=false;
        Block(parent,0,0,W,3.5f*H/height,F1Red).GetComponent<Image>().raycastTarget=false;
        header=TimingText(parent,"",40,3f*H/height,1520,(headerH-4)*H/height,17,White,TextAnchor.MiddleCenter,true);
        if(title=="RACE"){
            var tap=Rect(parent,"Cycle race timing data",0,0,W,headerH*H/height);
            var hitImage=tap.gameObject.AddComponent<Image>();hitImage.color=new Color(0,0,0,0.001f);
            var hitButton=tap.gameObject.AddComponent<Button>();hitButton.targetGraphic=hitImage;
            hitButton.onClick.AddListener(()=>{
                if(hudPopup&&hudPopup.name=="Timing metrics"){CloseHudPopup();return;}
                float popH=7*52+18;
                var popup=HudPopup("Timing metrics",x+displayW+10,y,252,popH);popup.name="Timing metrics";
                foreach(TowerMetric metric in Enum.GetValues(typeof(TowerMetric))){
                    var chosen=metric;HudButton(popup,BroadcastFeatures.Heading(chosen),40,(10+(int)chosen*52)*H/popH,1520,46*H/popH,()=>{towerMetric=chosen;CloseHudPopup();RefreshRaceTower();},chosen==towerMetric,19);
                }
            });
        }
        Block(parent,0,(headerH-1)*H/height,W,1.5f*H/height,new Color(.28f,.36f,.48f,.68f)).GetComponent<Image>().raycastTarget=false;
        var rows=new TowerRow[count];
        for(int i=0;i<count;i++){
            int index=i;var rt=Rect(parent,"Timing row "+i,6,(headerH+i*step)*H/height,1588,step*H/height);
            var bg=rt.gameObject.AddComponent<Image>();bg.color=new Color(.058f,.075f,.115f,i%2==0?.46f:.16f);
            var hit=rt.gameObject.AddComponent<Button>();hit.targetGraphic=bg;hit.onClick.AddListener(()=>focus(index));
            // F1 Broadcast signature vertical team livery bar
            var tBar=Block(rt,156,110,32,680,White).GetComponent<Image>();tBar.sprite=null;tBar.raycastTarget=false;
            var mark=Rect(rt,"Team identity",198,100,210,700).gameObject.AddComponent<TimingTeamMark>();mark.raycastTarget=false;
            // Pirelli Tyre Compound pill backing
            var tPill=Block(rt,1390,95,180,710,new Color(.12f,.15f,.22f,.88f)).GetComponent<Image>();tPill.sprite=null;tPill.raycastTarget=false;
            rows[i]=new TowerRow{
                root=rt.gameObject,background=bg,teamBar=tBar,mark=mark,tyrePill=tPill,
                position=TimingText(rt,"",4,0,150,900,17,White,TextAnchor.MiddleCenter,true),
                team=TimingText(rt,"",198,80,210,740,11,White,TextAnchor.MiddleCenter,true),
                code=TimingText(rt,"",424,0,285,900,18,White,TextAnchor.MiddleLeft,true),
                fast=TimingText(rt,"",714,0,150,900,13,FastPurple,TextAnchor.MiddleCenter,true),
                gap=TimingText(rt,"",868,0,506,900,16,White,TextAnchor.MiddleRight,true),
                tyre=TimingText(rt,"",1390,0,180,900,16,White,TextAnchor.MiddleCenter,true)
            };
        }
        footer=null;return rows;
    }
    void FillTower(TowerRow row,int rank,int id,string gap,int tyre,bool player,bool fastest=false){
        row.root.SetActive(true);
        row.position.text=(rank+1).ToString();
        row.position.color=rank==0?F1Amber:rank<3?White:new Color(.82f,.86f,.92f);
        var tint=TeamTint(roster.slotTeam(id/2).color);
        row.teamBar.color=tint;
        row.mark.SetIdentity(roster.sourceTeamIndex(id/2),Color.Lerp(tint,new Color(.05f,.07f,.10f),.30f));
        row.team.text=roster.slotTeam(id/2).code;row.team.color=White;
        row.code.text=TimingDisplay.Code(roster.slotDriver(id).name);row.code.color=player?White:new Color(.94f,.96f,.99f);
        row.gap.text=gap;row.gap.color=fastest?FastPurple:White;
        row.fast.text=fastest?"FL":"";
        var tCol=TyreTint(tyre);
        row.tyre.text=RaceSim.TYRE_LETTERS[Mathf.Clamp(tyre,0,4)].ToString();
        row.tyre.color=tCol;
        row.tyrePill.color=new Color(tCol.r*.22f,tCol.g*.22f,tCol.b*.22f,.88f);
        row.background.color=player?new Color(tint.r*.52f,tint.g*.52f,tint.b*.52f,.56f):new Color(.058f,.075f,.115f,rank%2==0?.46f:.16f);
    }
    void RefreshRaceTower(){
        if(raceTower==null||race==null||!raceTowerTitle)return;
        raceTowerTitle.text=formation!=null?"FORMATION · "+formation.CarsSettled+"/"+race.cars.Length:"LAP "+Mathf.Clamp((int)race.leaderLap()+1,1,race.laps)+"/"+race.laps+"  ·  "+BroadcastFeatures.Heading(towerMetric)+" ▾";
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
                else if(c.blueFlag){row.fast.text="BLUE";row.fast.color=F1Teal;}
                else{row.fast.color=FastPurple;}
                if(towerMetric==TowerMetric.Sector&&c.pit<2){
                    int status=BroadcastFeatures.SectorStatus(race,c);
                    row.gap.color=status==3?FastPurple:status==2?F1Green:status==1?F1Amber:White;
                }
                if(towerMetric==TowerMetric.GridDelta){int delta=c.gridPosition-i-1;row.gap.color=delta>0?F1Green:delta<0?F1Red:White;}
            }
        }
    }
    void RefreshSessionTower(WeekendFlow.Session a){
        if(sessionTower==null||!sessionTowerTitle)return;
        var ids=a.Ranked();
        sessionTowerTitle.text=WeekendFlow.Names[a.index]+"  ·  BEST LAP";
        for(int i=0;i<sessionTower.Length;i++){
            var row=sessionTower[i];if(i>=ids.Length){row.root.SetActive(false);continue;}
            int id=ids[i];var c=a.cars[id];bool timed=c.best>0&&!float.IsInfinity(c.best);string gap=timed?FormatLap(c.best):SessionPhase(c);
            FillTower(row,i,id,gap,c.tyre,c.player,i==0&&timed);
            if(c.blocked||c.yielding||c.impedingWarnings>0||c.gridPenalty>0){row.fast.text=c.gridPenalty>0?"-"+c.gridPenalty+"G":c.blocked?"BLK":c.yielding?"YLD":"W"+c.impedingWarnings;row.fast.color=F1Amber;}else row.fast.color=FastPurple;
        }
    }
    void BuildRaceTower(){
        page=0;raceTower=BuildTower(16,72,BroadcastHudLayout.TowerWidth,"RACE",row=>{if(row<race.order.Length)world.Focus(race.order[row]);},null,out raceTowerFooter,out raceTowerTitle);
        RefreshRaceTower();
    }
}
}
