using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    const int TowerCapacity=10;
    sealed class TowerRow {public Text position,code,gap,tyre;public TimingTeamMark mark;public Image background;public GameObject root;}
    TowerRow[] raceTower,sessionTower;Text raceTowerFooter,sessionTowerFooter,raceTowerTitle,sessionTowerTitle;
    Font timingItalic;
    static Color TeamTint(string hex){return ColorUtility.TryParseHtmlString("#"+hex,out var c)?c:White;}
    static Color TyreTint(int compound)=>TeamTint(RaceSim.TYRE_COLORS[Mathf.Clamp(compound,0,4)]);
    Text TimingText(Transform parent,string value,float x,float y,float width,float height,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool italic=false){
        var t=Label(parent,value,x,y,width,height,size,color,align);
        if(!timingItalic)timingItalic=Resources.Load<Font>("Gridforge/Barlow-BoldItalic");
        if(italic&&timingItalic)t.font=timingItalic;else if(menuBold)t.font=menuBold;
        t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
    }
    TowerRow[] BuildTower(float x,float y,float width,string title,Action<int> focus,Action cycle,out Text footer,out Text header){
        const float height=544,step=42.5f,headerH=82;
        var shell=Block(screen,x,y,width,height,new Color(.043f,.047f,.057f,.94f));Skin(shell.GetComponent<Image>());
        // Broadcast hierarchy: large independent series/phase mark, then a
        // dedicated centered lap or session clock; no tiny column headings.
        var bar=Block(screen,x+1,y+1,width-2,48,new Color(.11f,.12f,.14f,.93f));Skin(bar.GetComponent<Image>());
        var logo=Rect(screen,"Gridforge brand",x+15,y+10,29,28).gameObject.AddComponent<MenuIconGraphic>();logo.Kind="brand";logo.color=White;logo.raycastTarget=false;
        TimingText(screen,"GRIDFORGE",x+48,y+5,width*.43f,40,26,White,TextAnchor.MiddleLeft);
        TimingText(screen,title=="RACE"?"RACE":title.Split(' ')[0],x+width*.57f,y+4,width*.38f,41,31,White,TextAnchor.MiddleRight);
        header=TimingText(screen,"",x+8,y+49,width-16,31,27,White,TextAnchor.MiddleCenter,true);
        Block(screen,x+8,y+80,width-16,1.5f,new Color(.68f,.72f,.78f,.28f)).GetComponent<Image>().raycastTarget=false;
        var rows=new TowerRow[TowerCapacity];
        for(int i=0;i<rows.Length;i++){
            int index=i;var rt=Rect(screen,"Timing row "+i,x+6,y+headerH+i*step,width-12,step);var bg=rt.gameObject.AddComponent<Image>();bg.color=new Color(.045f,.049f,.060f,i%2==0?.29f:.12f);
            var hit=rt.gameObject.AddComponent<Button>();hit.targetGraphic=bg;hit.onClick.AddListener(()=>focus(index));
            // Nested Rect coordinates are normalized to 1600 x 900. Actual
            // content is one horizontal line at the reference's proportions.
            var mark=Rect(rt,"Original team mark",196,136,176,628).gameObject.AddComponent<TimingTeamMark>();mark.raycastTarget=false;
            rows[i]=new TowerRow{root=rt.gameObject,background=bg,mark=mark,
                position=TimingText(rt,"",14,0,170,900,25,White,TextAnchor.MiddleCenter,true),
                code=TimingText(rt,"",405,0,362,900,30,White),
                gap=TimingText(rt,"",740,0,620,900,25,White,TextAnchor.MiddleRight,true),
                tyre=TimingText(rt,"",1370,0,210,900,25,White,TextAnchor.MiddleCenter,true)};
        }
        var b=Btn(screen,"",x+6,y+height-33,width-12,29,cycle);
        b.targetGraphic.color=new Color(.12f,.13f,.16f,.85f);footer=ButtonText(b);footer.fontSize=16;footer.font=menuBold?menuBold:font;
        return rows;
    }
    void FillTower(TowerRow row,int rank,int id,string gap,int tyre,bool player){
        row.root.SetActive(true);row.position.text=(rank+1).ToString();
        var tint=TeamTint(roster.slotTeam(id/2).color);row.mark.SetIdentity(id/2,tint);
        row.code.text=TimingDisplay.Code(roster.slotDriver(id).name);row.code.color=White;
        row.gap.text=gap;row.tyre.text=RaceSim.TYRE_LETTERS[Mathf.Clamp(tyre,0,4)].ToString();row.tyre.color=TyreTint(tyre);
        row.background.color=player?new Color(tint.r*.24f+.05f,tint.g*.24f+.05f,tint.b*.24f+.05f,.78f):new Color(.06f,.065f,.08f,rank%2==0?.30f:.12f);
    }
    void RefreshRaceTower(){
        if(raceTower==null||race==null||!raceTowerTitle)return;
        var leader=race.cars[race.order[0]];
        raceTowerTitle.text="LAP "+Mathf.Clamp((int)race.leaderLap()+1,1,race.laps)+"/"+race.laps;
        int pages=TimingDisplay.PageCount(race.cars.Length,TowerCapacity);
        for(int i=0;i<raceTower.Length;i++){
            int p=page*TowerCapacity+i;var row=raceTower[i];
            if(p>=race.order.Length){row.root.SetActive(false);continue;}
            int id=race.order[p];var c=race.cars[id];bool done=c.finish>0&&leader.finish>0;
            string gap=c.pit>=2?"PIT":TimingDisplay.Gap(p,c.gapLeader,TimingDisplay.LapsBehind(leader.d,c.d,track.length),done,c.finish-leader.finish);
            FillTower(row,p,id,gap,c.tyre,race.isPlayer(id));
        }
        raceTowerFooter.text="POSITIONS "+(page*TowerCapacity+1)+"–"+Math.Min((page+1)*TowerCapacity,race.cars.Length)+"   /   "+(page+1)+"/"+pages+"  ›";
    }
    void RefreshSessionTower(WeekendFlow.Session a){
        if(sessionTower==null||!sessionTowerFooter)return;
        var ids=a.Ranked();int pages=TimingDisplay.PageCount(ids.Length,TowerCapacity);
        if(sessionTowerTitle)sessionTowerTitle.text="BEST LAP";
        for(int i=0;i<sessionTower.Length;i++){
            var row=sessionTower[i];int p=managedPage*TowerCapacity+i;
            if(p>=ids.Length){row.root.SetActive(false);continue;}
            int id=ids[p];var c=a.cars[id];string gap=c.best>0&&!float.IsInfinity(c.best)?FormatLap(c.best):SessionPhase(c);
            FillTower(row,p,id,gap,c.tyre,c.player);
        }
        sessionTowerFooter.text="POSITIONS "+(managedPage*TowerCapacity+1)+"–"+Math.Min((managedPage+1)*TowerCapacity,ids.Length)+"   /   "+(managedPage+1)+"/"+pages+"  ›";
    }
}
}
