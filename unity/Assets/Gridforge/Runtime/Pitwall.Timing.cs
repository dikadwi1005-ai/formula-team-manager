using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    const int TowerCapacity=12;
    sealed class TowerRow {public Text position,code,gap,tyre,state;public Image stripe,background;public GameObject root;}
    TowerRow[] raceTower,sessionTower;Text raceTowerFooter,sessionTowerFooter,raceTowerTitle;
    static Color TeamTint(string hex){return ColorUtility.TryParseHtmlString("#"+hex,out var c)?c:White;}
    static Color TyreTint(int compound){
        return TeamTint(RaceSim.TYRE_COLORS[Mathf.Clamp(compound,0,4)]);
    }
    TowerRow[] BuildTower(float x,float y,float width,string title,Action<int> focus,Action cycle,out Text footer,out Text header){
        const float height=536,step=35;
        Block(screen,x,y,width,height,new Color(.026f,.032f,.044f,.93f));
        Block(screen,x,y,5,58,MenuRed).GetComponent<Image>().raycastTarget=false;
        header=Label(screen,title,x+17,y+2,width-30,36,25,White);
        Label(screen,"P",x+12,y+36,width*.112f,23,14,Muted,TextAnchor.MiddleCenter);
        Label(screen,"TEAM",x+width*.145f,y+36,width*.14f,23,14,Muted,TextAnchor.MiddleCenter);
        Label(screen,"DRIVER",x+width*.29f,y+36,width*.18f,23,14,Muted);
        Label(screen,"GAP",x+width*.46f,y+36,width*.34f,23,14,Muted,TextAnchor.MiddleRight);
        Label(screen,"TYRE",x+width*.81f,y+36,width*.17f,23,14,Muted,TextAnchor.MiddleCenter);
        var rows=new TowerRow[TowerCapacity];
        for(int i=0;i<rows.Length;i++){
            int index=i;float ry=y+62+i*step;
            var rt=Rect(screen,"Timing row "+i,x+7,ry,width-14,step-1);var bg=rt.gameObject.AddComponent<Image>();bg.color=new Color(.075f,.09f,.12f,i%2==0?.91f:.67f);
            var hit=rt.gameObject.AddComponent<Button>();hit.targetGraphic=bg;hit.onClick.AddListener(()=>focus(index));
            var r=new TowerRow{root=rt.gameObject,background=bg,
              position=Label(rt,"",22,0,170,900,17,Muted,TextAnchor.MiddleCenter),
              stripe=Block(rt,218,168,17,564,Accent).GetComponent<Image>(),
              code=Label(rt,"",442,0,285,900,22,White),
              gap=Label(rt,"",728,0,556,900,19,White,TextAnchor.MiddleRight),
              tyre=Label(rt,"",1305,0,265,900,19,White,TextAnchor.MiddleCenter),
              state=Label(rt,"",233,0,207,900,13,Muted,TextAnchor.MiddleCenter)};
            r.stripe.raycastTarget=false;rows[i]=r;
        }
        var b=Btn(screen,"",x+7,y+height-47,width-14,39,cycle);
        footer=ButtonText(b);return rows;
    }
    void FillTower(TowerRow row,int rank,int id,string gap,int tyre,bool player){
        row.root.SetActive(true);row.position.text=(rank+1).ToString("00");row.stripe.color=TeamTint(roster.slotTeam(id/2).color);
        row.state.text=roster.slotTeam(id/2).code;row.state.color=TeamTint(roster.slotTeam(id/2).color);
        row.code.text=TimingDisplay.Code(roster.slotDriver(id).name);row.code.color=player?Accent:White;
        row.gap.text=gap;row.tyre.text=RaceSim.TYRE_LETTERS[Mathf.Clamp(tyre,0,4)].ToString();row.tyre.color=TyreTint(tyre);
        row.background.color=player?new Color(.095f,.16f,.19f,.96f):new Color(.065f,.080f,.105f,rank%2==0?.91f:.67f);
    }
    void RefreshRaceTower(){
        if(raceTower==null||race==null||!raceTowerTitle)return;
        var leader=race.cars[race.order[0]];
        raceTowerTitle.text="RACE  /  LAP "+Mathf.Clamp((int)race.leaderLap()+1,1,race.laps)+"/"+race.laps;
        int pages=TimingDisplay.PageCount(race.cars.Length,TowerCapacity);
        for(int i=0;i<raceTower.Length;i++){
            int p=page*TowerCapacity+i;var row=raceTower[i];
            if(p>=race.order.Length){row.root.SetActive(false);continue;}
            int id=race.order[p];var c=race.cars[id];bool done=c.finish>0&&leader.finish>0;
            string gap=c.pit>=2?"PIT":TimingDisplay.Gap(p,c.gapLeader,TimingDisplay.LapsBehind(leader.d,c.d,track.length),done,c.finish-leader.finish);
            FillTower(row,p,id,gap,c.tyre,race.isPlayer(id));
        }
        raceTowerFooter.text="TIMING  "+(page+1)+"/"+pages+"  ›";
    }
    void RefreshSessionTower(WeekendFlow.Session a){
        if(sessionTower==null||!sessionTowerFooter)return;
        var ids=a.Ranked();int pages=TimingDisplay.PageCount(ids.Length,TowerCapacity);
        for(int i=0;i<sessionTower.Length;i++){
            var row=sessionTower[i];int p=managedPage*TowerCapacity+i;
            if(p>=ids.Length){row.root.SetActive(false);continue;}
            int id=ids[p];var c=a.cars[id];string gap=c.best>0&&!float.IsInfinity(c.best)?FormatLap(c.best):SessionPhase(c);
            FillTower(row,p,id,gap,c.tyre,c.player);
        }
        sessionTowerFooter.text="TIMING  "+(managedPage+1)+"/"+pages+"  ›";
    }
}
}
