package com.gridforge.race.ui;
import com.badlogic.gdx.graphics.Color;
import com.gridforge.race.*;
import com.gridforge.race.data.SeasonRoster;
import java.util.Locale;

/** Shared standings, qualifying and race classifications for both grid sizes. */
public final class ClassificationPanels {
    private ClassificationPanels(){}
    public interface View extends TeamSelectionPanel.View {
        void tag(String s,float x,float y);
        void primary(String s,float x,float y,float w,float h,Runnable action);
        String gap(float s);
        String time(float s);
    }
    private static Color color(String s){return Color.valueOf(s);}
    private static final Color BG=color("111317"),PANEL=color("1b1f25"),CARD=color("292e36"),WHITE=color("f5f5f4"),GRAY=color("b4bdc7"),GREEN=color("55d9b2"),RED=color("f26671"),ACCENT=color("ff9c43");
    public static void standings(View v,Career career,SeasonRoster roster){        v.rect(318,257,569,499,BG);v.tag("CONSTRUCTORS",337,276);v.tag("PTS",855,276);
        int[] teams=career.constructorOrder();for(int i=0;i<teams.length;i++){int id=teams[i];float step=roster.custom()?36:39,y=305+i*step;v.rect(330,y,545,step-4,id==roster.selectedSource?color("2b4146"):CARD);v.rect(330,y,4,step-4,color(roster.sourceTeam(id).color));v.text("body",""+(i+1),345,y+6,WHITE,-1);v.fit(roster.sourceTeam(id).name,392,y+6,360,WHITE);v.text("bold",""+career.constructorPoints(id),860,y+4,WHITE,1);}
        v.rect(899,257,654,499,BG);v.tag("DRIVERS",917,276);v.tag("PTS",1211,276);v.tag("DRIVERS",1231,276);v.tag("PTS",1530,276);
        int[] drivers=career.driverOrder();for(int i=0;i<drivers.length;i++){int id=drivers[i],rows=roster.teamCount();float step=roster.custom()?36:39,x=911+(i/rows)*315,y=305+(i%rows)*step;v.rect(x,y,308,step-4,id/2==roster.selectedSource?color("2b4146"):CARD);v.rect(x,y,3,step-4,color(roster.sourceTeam(id/2).color));v.text("small",""+(i+1),x+10,y+9,GRAY,-1);v.fit(roster.sourceDriver(id).name,x+45,y+6,205,WHITE);v.text("body",""+career.driverPoints[id],x+293,y+6,WHITE,1);}
    
    }
    public static void results(View v,RaceSim race,SeasonRoster roster,Color[] team,boolean careerRace,boolean saveBlocked,Runnable close,Runnable returnHq){
        v.clearHits();v.rect(0,0,1600,800,new Color(0,0,0,.88f));v.rect(190,55,1220,690,PANEL);v.rect(190,55,1220,5,GREEN);
        v.tag("GRAND PRIX  /  FINAL CLASSIFICATION",216,80);v.text("hero","Race results",214,105,WHITE,-1);
        v.button("CLOSE",1281,83,105,42,false,close);
        int points=0;for(int i=0;i<2;i++){int id=roster.playerSlot(i),rank=race.rank(id);if(rank<=10)points+=Career.POINTS[rank-1];float x=216+i*590;v.rect(x,184,578,103,CARD);v.rect(x,184,5,103,team[roster.playerTeamSlot()]);v.text("big","P"+rank,x+19,203,WHITE,-1);v.text("bold",roster.slotDriver(id).name,x+112,200,WHITE,-1);v.text("small","BEST "+v.time(race.cars[id].best)+"   /   "+race.cars[id].stops+" STOPS",x+113,238,GRAY,-1);}
        for(int i=0;i<race.order.length;i++){int id=race.order[i],rows=roster.teamCount();float x=216+(i/rows)*590,y=301+(i%rows)*31;v.rect(x,y,578,28,roster.isPlayer(id)?color("2b4146"):CARD);v.rect(x,y,3,28,team[id/2]);v.text("small",""+(i+1),x+11,y+5,WHITE,-1);v.text("small",roster.slotDriver(id).name,x+61,y+5,WHITE,-1);v.text("small",roster.slotTeam(id/2).code,x+269,y+5,GRAY,-1);v.text("small",v.time(race.cars[id].finish),x+557,y+5,WHITE,1);}
        v.text("bold",points+" TEAM POINTS",216,666,GREEN,-1);if(careerRace)v.text("small",saveBlocked?"Career save failed; original preserved.":"Career saved. Next round is ready.",216,696,saveBlocked?RED:GRAY,-1);
        v.primary("RETURN TO HEADQUARTERS",1010,663,373,54,returnHq);
    
    }
    public static void qualifying(View v,Weekend weekend,SeasonRoster roster,Color[] team,Runnable next){
        v.rect(294,96,1285,683,PANEL);v.tag("WEEKEND  /  QUALIFYING",321,117);v.text("hero","Set the starting grid",320,146,WHITE,-1);
        v.button(weekend.qualified?"RUN AGAIN":"SIMULATE QUALIFYING",1254,159,298,49,false,weekend::qualify);
        v.rect(321,224,1232,490,CARD);
        for(int page=0;page<2;page++){float x=340+page*608;String[] h={"POS","DRIVER","TEAM","BEST LAP","DELTA"};float[] xx={0,57,234,342,490};for(int i=0;i<h.length;i++)v.tag(h[i],x+xx[i],246);
            for(int r=0;r<roster.teamCount();r++){int pos=r+page*roster.teamCount(),id=weekend.grid[pos];float step=roster.custom()?35:37,y=279+r*step;v.rect(x-5,y,590,step-4,roster.isPlayer(id)?color("294450"):r%2==0?PANEL:CARD);v.rect(x-5,y,4,step-4,team[id/2]);v.text("body",String.format(Locale.ROOT,"%02d",pos+1),x+4,y+6,WHITE,-1);v.text("body",roster.slotDriver(id).name,x+57,y+6,WHITE,-1);v.text("small",roster.slotTeam(id/2).code,x+234,y+9,GRAY,-1);v.text("body",weekend.qualified?v.time(weekend.qualifying[id]):"– : –",x+342,y+6,WHITE,-1);v.text("small",weekend.qualified?(pos==0?"POLE":v.gap(weekend.qualifying[id]-weekend.qualifying[weekend.grid[0]])):"—",x+490,y+9,weekend.qualified&&pos==0?ACCENT:GRAY,-1);}
        }
        v.text("small",weekend.qualified?"Starting grid saved. Car balance and driver performance determined lap times.":"Simulate qualifying to determine grid positions.",321,742,GRAY,-1);
        v.primary("NEXT  /  RACE PLAN",1264,720,288,49,next);
    
    }
}
