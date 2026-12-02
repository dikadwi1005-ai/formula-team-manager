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
        var parent=Rect(screen,"Full field timing",x,y,width,height);
        if(title=="RACE")raceTowerRoot=parent.gameObject;else sessionTowerRoot=parent.gameObject;
        var shell=Block(parent,0,0,W,H,new Color(.036f,.040f,.054f,BroadcastHudLayout.TowerOpacity));Skin(shell.GetComponent<Image>());
        Block(parent,0,0,W,headerH*H/height,new Color(.08f,.09f,.12f,.34f)).GetComponent<Image>().raycastTarget=false;
        header=TimingText(parent,"",45,0,1510,(headerH-1)*H/height,16,White,TextAnchor.MiddleCenter,true);
        if(title=="RACE"){
            var tap=Rect(parent,"Cycle race timing data",0,0,W,headerH*H/height);
            var hitImage=tap.gameObject.AddComponent<Image>();hitImage.color=new Color(0,0,0,0.001f);
            var hitButton=tap.gameObject.AddComponent<Button>();hitButton.targetGraphic=hitImage;
            hitButton.onClick.AddListener(()=>{
                if(hudPopup&&hudPopup.name=="Timing metrics"){CloseHudPopup();return;}
                var popup=HudPopup("Timing metrics",x+width+5,y,204,7*43+10);popup.name="Timing metrics";
                foreach(TowerMetric metric in Enum.GetValues(typeof(TowerMetric))){
                    var chosen=metric;HudButton(popup,BroadcastFeatures.Heading(chosen),40,(5+(int)chosen*43)*H/(7*43+10),1520,40*H/(7*43+10),()=>{towerMetric=chosen;CloseHudPopup();RefreshRaceTower();},chosen==towerMetric,16);
                }
            });
        }
        Block(parent,35,(headerH-1)*H/height,1530,1.4f*H/height,new Color(.75f,.78f,.86f,.23f)).GetComponent<Image>().raycastTarget=false;
        var rows=new TowerRow[count];
        for(int i=0;i<count;i++){
            int index=i;var rt=Rect(parent,"Timing row "+i,12,(headerH+i*step)*H/height,1576,step*H/height);var bg=rt.gameObject.AddComponent<Image>();bg.color=new Color(.055f,.06f,.075f,i%2==0?.12f:.02f);
            var hit=rt.gameObject.AddComponent<Button>();hit.targetGraphic=bg;hit.onClick.AddListener(()=>focus(index));
            var mark=Rect(rt,"Team identity",160,85,274,826).gameObject.AddComponent<TimingTeamMark>();mark.raycastTarget=false;
            rows[i]=new TowerRow{root=rt.gameObject,background=bg,mark=mark,team=TimingText(rt,"",166,80,260,820,10,White,TextAnchor.MiddleCenter,true),
                position=TimingText(rt,"",5,0,166,900,15,White,TextAnchor.MiddleCenter,true),
                code=TimingText(rt,"",432,0,275,900,17,White),
                fast=TimingText(rt,"",711,0,137,900,12,FastPurple,TextAnchor.MiddleCenter),
                gap=TimingText(rt,"",852,0,516,900,15,White,TextAnchor.MiddleRight,true),
                tyre=TimingText(rt,"",1360,0,212,900,16,White,TextAnchor.MiddleCenter,true)};
        }
        footer=null;return rows;
    }
    void FillTower(TowerRow row,int rank,int id,string gap,int tyre,bool player,bool fastest=false){
        row.root.SetActive(true);row.position.text=(rank+1).ToString();
        var tint=TeamTint(roster.slotTeam(id/2).color);row.mark.SetIdentity(roster.sourceTeamIndex(id/2),Color.Lerp(tint,new Color(.06f,.08f,.11f),.35f));row.team.text=roster.slotTeam(id/2).code;row.team.color=White;
        row.code.text=TimingDisplay.Code(roster.slotDriver(id).name);row.code.color=White;
        row.gap.text=gap;row.gap.color=fastest?FastPurple:White;row.fast.text=fastest?"FL":"";
        row.tyre.text=RaceSim.TYRE_LETTERS[Mathf.Clamp(tyre,0,4)].ToString();row.tyre.color=TyreTint(tyre);
        row.background.color=player?new Color(tint.r*.50f,tint.g*.50f,tint.b*.50f,.34f):new Color(.055f,.06f,.075f,rank%2==0?.12f:.02f);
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
                if(c.pit==3||c.pit==2||c.pit==4){row.fast.text=c.pit==3?"BOX":c.pit==2?"IN":"OUT";row.fast.color=new Color(1f,.72f,.26f);}
                else if(c.punctured){row.fast.text="PUNC";row.fast.color=new Color(1f,.35f,.28f);}
                else if(c.blueFlag){row.fast.text="BLUE";row.fast.color=new Color(.28f,.63f,1f);}
                else{row.fast.color=FastPurple;}
                if(towerMetric==TowerMetric.Sector&&c.pit<2){
                    int status=BroadcastFeatures.SectorStatus(race,c);
                    row.gap.color=status==3?FastPurple:status==2?new Color(.30f,.89f,.56f):status==1?new Color(1f,.78f,.26f):White;
                }
                if(towerMetric==TowerMetric.GridDelta){int delta=c.gridPosition-i-1;row.gap.color=delta>0?new Color(.30f,.89f,.56f):delta<0?new Color(1,.37f,.36f):White;}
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
            FillTower(row,i,id,gap,c.tyre,c.player,i==0&&timed);if(c.blocked||c.yielding||c.impedingWarnings>0||c.gridPenalty>0){row.fast.text=c.gridPenalty>0?"-"+c.gridPenalty+" GRID":c.blocked?"BLOCK":c.yielding?"YIELD":"WARN "+c.impedingWarnings;row.fast.color=new Color(1f,.72f,.26f);}else row.fast.color=FastPurple;
        }
    }
    void BuildRaceTower(){
        page=0;raceTower=BuildTower(16,54,BroadcastHudLayout.TowerWidth,"RACE",row=>{if(row<race.order.Length)world.Focus(race.order[row]);},null,out raceTowerFooter,out raceTowerTitle);
        RefreshRaceTower();
    }
}
}
