using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    const int TowerCapacity=BroadcastHudLayout.Rows;
    static readonly Color FastPurple=new Color(.83f,.40f,1f,1);
    sealed class TowerRow {public Text position,code,gap,tyre,fast,team;public TimingTeamMark mark;public Image background;public GameObject root;}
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
        // Slightly wider readable F1M24 broadcast timing tower for mobile screens
        float displayW=Mathf.Max(width,228f);
        var parent=Rect(screen,"Full field timing",x,y,displayW,height);
        if(title=="RACE")raceTowerRoot=parent.gameObject;else sessionTowerRoot=parent.gameObject;
        var shell=Block(parent,0,0,W,H,new Color(.043f,.055f,.086f,.84f));shell.GetComponent<Image>().sprite=null;
        Block(parent,0,0,W,headerH*H/height,new Color(.071f,.090f,.137f,.96f)).GetComponent<Image>().raycastTarget=false;
        Block(parent,0,0,W,3f*H/height,F1Red).GetComponent<Image>().raycastTarget=false;
        header=TimingText(parent,"",45,2f*H/height,1510,(headerH-3)*H/height,18,White,TextAnchor.MiddleCenter,true);
        if(title=="RACE"){
            var tap=Rect(parent,"Cycle race timing data",0,0,W,headerH*H/height);
            var hitImage=tap.gameObject.AddComponent<Image>();hitImage.color=new Color(0,0,0,0.001f);
            var hitButton=tap.gameObject.AddComponent<Button>();hitButton.targetGraphic=hitImage;
            hitButton.onClick.AddListener(()=>{
                if(hudPopup&&hudPopup.name=="Timing metrics"){CloseHudPopup();return;}
                float popH=7*52+18;
                var popup=HudPopup("Timing metrics",x+displayW+8,y,246,popH);popup.name="Timing metrics";
                foreach(TowerMetric metric in Enum.GetValues(typeof(TowerMetric))){
                    var chosen=metric;HudButton(popup,BroadcastFeatures.Heading(chosen),40,(10+(int)chosen*52)*H/popH,1520,46*H/popH,()=>{towerMetric=chosen;CloseHudPopup();RefreshRaceTower();},chosen==towerMetric,19);
                }
            });
        }
        Block(parent,24,(headerH-1)*H/height,1552,1.5f*H/height,new Color(.28f,.36f,.48f,.60f)).GetComponent<Image>().raycastTarget=false;
        var rows=new TowerRow[count];
        for(int i=0;i<count;i++){
            int index=i;var rt=Rect(parent,"Timing row "+i,12,(headerH+i*step)*H/height,1576,step*H/height);var bg=rt.gameObject.AddComponent<Image>();bg.color=new Color(.065f,.082f,.122f,i%2==0?.38f:.12f);
            var hit=rt.gameObject.AddComponent<Button>();hit.targetGraphic=bg;hit.onClick.AddListener(()=>focus(index));
            var mark=Rect(rt,"Team identity",160,85,250,826).gameObject.AddComponent<TimingTeamMark>();mark.raycastTarget=false;
            rows[i]=new TowerRow{root=rt.gameObject,background=bg,mark=mark,team=TimingText(rt,"",164,80,242,820,11,White,TextAnchor.MiddleCenter,true),
                position=TimingText(rt,"",5,0,162,900,17,White,TextAnchor.MiddleCenter,true),
                code=TimingText(rt,"",424,0,295,900,18,White,TextAnchor.MiddleLeft,true),
                fast=TimingText(rt,"",720,0,136,900,13,FastPurple,TextAnchor.MiddleCenter,true),
                gap=TimingText(rt,"",854,0,506,900,16,White,TextAnchor.MiddleRight,true),
                tyre=TimingText(rt,"",1364,0,210,900,18,White,TextAnchor.MiddleCenter,true)};
        }
        footer=null;return rows;
    }
    void FillTower(TowerRow row,int rank,int id,string gap,int tyre,bool player,bool fastest=false){
        row.root.SetActive(true);row.position.text=(rank+1).ToString();
        var tint=TeamTint(roster.slotTeam(id/2).color);row.mark.SetIdentity(roster.sourceTeamIndex(id/2),Color.Lerp(tint,new Color(.06f,.08f,.11f),.22f));row.team.text=roster.slotTeam(id/2).code;row.team.color=White;
        row.code.text=TimingDisplay.Code(roster.slotDriver(id).name);row.code.color=White;
        row.gap.text=gap;row.gap.color=fastest?FastPurple:White;row.fast.text=fastest?"FL":"";
        row.tyre.text=RaceSim.TYRE_LETTERS[Mathf.Clamp(tyre,0,4)].ToString();row.tyre.color=TyreTint(tyre);
        row.background.color=player?new Color(tint.r*.55f,tint.g*.55f,tint.b*.55f,.52f):new Color(.065f,.082f,.122f,rank%2==0?.38f:.12f);
    }
    void RefreshRaceTower(){
        if(raceTower==null||race==null||!raceTowerTitle)return;
        raceTowerTitle.text=formation!=null?"FORMATION · "+formation.CarsSettled+"/"+race.cars.Length:"LAP "+Mathf.Clamp((int)race.leaderLap()+1,1,race.laps)+"/"+race.laps+"  ·  "+BroadcastFeatures.Heading(towerMetric)+" ›";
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
        sessionTowerTitle.text=WeekendFlow.Names[a.index]+"  /  BEST";
        for(int i=0;i<sessionTower.Length;i++){
            var row=sessionTower[i];if(i>=ids.Length){row.root.SetActive(false);continue;}
            int id=ids[i];var c=a.cars[id];bool timed=c.best>0&&!float.IsInfinity(c.best);string gap=timed?FormatLap(c.best):SessionPhase(c);
            FillTower(row,i,id,gap,c.tyre,c.player,i==0&&timed);if(c.blocked||c.yielding||c.impedingWarnings>0||c.gridPenalty>0){row.fast.text=c.gridPenalty>0?"-"+c.gridPenalty+" GRID":c.blocked?"BLOCK":c.yielding?"YIELD":"WARN "+c.impedingWarnings;row.fast.color=F1Amber;}else row.fast.color=FastPurple;
        }
    }
    void BuildRaceTower(){
        page=0;raceTower=BuildTower(16,74,BroadcastHudLayout.TowerWidth,"RACE",row=>{if(row<race.order.Length)world.Focus(race.order[row]);},null,out raceTowerFooter,out raceTowerTitle);
        RefreshRaceTower();
    }
}
}
