package com.gridforge.race.ui;
import com.badlogic.gdx.graphics.Color;
import com.gridforge.race.Career;
import com.gridforge.race.data.SeasonRoster;

/** Management screens; presentation delegates mutation and persistent save to the session. */
public final class CareerPanels {
    private CareerPanels(){}
    public interface View extends ClassificationPanels.View {
        String money(double amount);
        void bar(float x,float y,float w,float val,Color color);
        void metric(String label,String value,float x,float y,float w,Color color);
        void mark(int id,float x,float y,float size);
    }
    private static Color color(String s){return Color.valueOf(s);}
    private static final Color BG=color("111317"),CARD=color("292e36"),LINE=color("3d454f"),WHITE=color("f5f5f4"),GRAY=color("b4bdc7"),GREEN=color("55d9b2"),ORANGE=color("ffad65");
    public static void officeEngineering(View v,Career career,SeasonRoster roster,Color[] team,Runnable save){        v.rect(318,258,760,425,BG);v.tag("DEVELOPMENT PROJECTS",338,274);
        for(int i=0;i<4;i++){final int n=i;float y=308+i*89;v.rect(334,y,727,79,CARD);v.text("bold",Career.PARTS[i],350,y+7,WHITE,-1);v.text("tiny","SPEC "+(career.parts[i]+1)+"   /   "+(career.job==i?"DUE ROUND "+(career.due+1):"COST "+v.money(career.cost(i))),351,y+39,career.job==i?GREEN:GRAY,-1);v.bar(350,y+63,280,career.parts[i]/5f,team[roster.playerTeamSlot()]);
            v.button(career.job==i?"IN DESIGN":career.parts[i]>=5?"MAX SPEC":"COMMISSION",795,y+15,242,46,career.job==i,()->{if(career.design(n))save.run();});}
        v.rect(1091,258,462,425,BG);v.tag("FACILITIES",1110,274);for(int i=0;i<3;i++){final int n=i;float y=308+i*116;v.rect(1107,y,430,106,CARD);v.text("bold",Career.FACILITIES[i],1121,y+7,WHITE,-1);v.text("small","LEVEL "+career.facilities[i]+"   /   "+v.money(career.facilityCost(i)),1122,y+39,GRAY,-1);v.button("UPGRADE",1328,y+59,194,38,false,()->{if(career.upgrade(n))save.run();});}
        v.rect(318,698,1235,58,CARD);v.fit(career.news,338,716,1188,WHITE);
    
    }
    public static void officePersonnel(View v,Career career,SeasonRoster roster,Color[] team,Runnable save){        for(int i=0;i<2;i++){final int n=i;float x=318+i*623;v.rect(x,260,610,322,CARD);v.rect(x,260,610,4,team[roster.playerTeamSlot()]);v.mark(roster.playerTeamSlot(),x+21,284,48);
            v.text("big",roster.slotDriver(roster.playerSlot(i)).name,x+82,276,WHITE,-1);v.text("small","RACE DRIVER  /  #"+roster.slotDriver(roster.playerSlot(i)).number,x+83,325,GRAY,-1);
            v.metric("MORALE",career.morale[i]+"%",x+22,375,220,career.morale[i]>=70?GREEN:ORANGE);v.metric("COACHING","LV "+career.training[i],x+305,375,240,WHITE);
            v.bar(x+22,456,566,career.morale[i]/100f,GREEN);v.button("COACH DRIVER  /  1.5 M",x+22,510,566,49,false,()->{if(career.coach(n))save.run();});}
        v.rect(318,598,1235,158,BG);v.tag("ENGINEERING STAFF",339,617);v.text("big","Engineering group  /  LV "+career.staff,339,645,WHITE,-1);v.text("small","Benefits: faster setup confidence development.",339,702,GRAY,-1);
        v.primary("RECRUIT   "+v.money(2+career.staff*1.5),1150,660,381,53,()->{if(career.hire())save.run();});
    
    }
    public static void officeFinance(View v,Career career,SeasonRoster roster,Color[] team,Runnable save){        String[] names={"CASH BALANCE","SPENT / ANNUAL CAP","LAST EVENT REVENUE"};String[] vals={v.money(career.balance),v.money(career.spent)+" / 95 M",v.money(career.lastIncome)};
        for(int i=0;i<3;i++){float x=318+i*415;v.rect(x,257,405,131,CARD);v.metric(names[i],vals[i],x+19,276,360,i==0?GREEN:WHITE);}
        v.tag("SEASON PARTNER OFFERS",320,412);
        for(int i=1;i<4;i++){final int n=i;float x=318+(i-1)*415;v.rect(x,446,405,247,CARD);v.rect(x,446,405,4,i==career.sponsor?GREEN:LINE);v.text("bold",Career.SPONSORS[i],x+16,465,WHITE,-1);v.text("big","+"+new int[]{0,2,3,5}[i]+" M / EVENT",x+16,511,GREEN,-1);v.text("small",i==3?"2 M penalty below 12 points":"Guaranteed per-race contribution",x+16,567,GRAY,-1);
            v.button(career.sponsor==i?"SIGNED":career.round>0||career.sponsor!=0?"UNAVAILABLE":"SIGN DEAL",x+16,629,373,46,career.sponsor==i,()->{if(career.sign(n))save.run();});}
        v.fit(career.news,320,722,1232,GRAY);
    
    }
}
