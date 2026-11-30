package com.gridforge.race.ui;

import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.Input;
import com.badlogic.gdx.graphics.Color;
import com.gridforge.race.data.*;
import java.util.function.*;

/** Team picker and functional custom identity editor, separate from the game orchestrator. */
public final class TeamSelectionPanel {
    public interface View {
        void clearHits();
        void rect(float x,float y,float w,float h,Color color);
        void outline(float x,float y,float w,float h,Color color);
        void text(String size,String s,float x,float y,Color color,int align);
        void fit(String s,float x,float y,float width,Color color);
        void button(String s,float x,float y,float w,float h,boolean active,Runnable action);
        void click(float x,float y,float w,float h,Runnable action);
    }
    private static Color color(String s){return Color.valueOf(s);}
    private static final Color PANEL=color("1b1f25"),CARD=color("292e36"),LINE=color("3d454f"),WHITE=color("f5f5f4"),GRAY=color("b4bdc7"),ACCENT=color("ff9c43"),RED=color("f26671"),SELECT=color("29434a");
    private final String[] values={"New Racing Team","NRT","30b49a","Driver One","2","Driver Two","4"};
    private static final String[] LABELS={"TEAM NAME","TEAM CODE","PRIMARY COLOUR (HEX)","DRIVER 1 NAME","DRIVER 1 NUMBER","DRIVER 2 NAME","DRIVER 2 NUMBER"};
    private boolean editing;
    private String error="";
    public boolean editing(){return editing;}
    public void cancelEditor(){editing=false;error="";}
    public void draw(View v,SeasonRoster standard,SeasonRoster.Team custom,int selected,String profileError,IntConsumer choose,Consumer<SeasonRoster.Team> create,Runnable close){
        v.clearHits();v.rect(0,0,1600,800,new Color(0,0,0,.84f));
        float x=194,y=70,w=1212,h=663;v.rect(x,y,w,h,PANEL);v.rect(x,y,w,5,ACCENT);
        if(editing){drawEditor(v,standard,create);return;}
        v.text("small","2026 OPENING-SEASON ROSTER",x+25,y+20,GRAY,-1);
        v.text("hero","Choose your race team",x+25,y+46,WHITE,-1);
        v.button("CLOSE",x+w-128,y+21,103,42,false,close);
        for(int i=0;i<12;i++){
            final int id=i;float xx=x+25+(i%2)*587,yy=y+121+(i/2)*77;
            if(i==11&&custom==null){
                v.rect(xx,yy,575,69,CARD);v.rect(xx,yy,5,69,ACCENT);v.outline(xx,yy,575,69,LINE);
                v.text("bold",profileError.isEmpty()?"CREATE YOUR TEAM":"CUSTOM SAVE LOCKED",xx+17,yy+7,WHITE,-1);
                v.text("small",profileError.isEmpty()?"New 12th team / 24 drivers":"Stored identity cannot be read; original preserved.",xx+17,yy+40,GRAY,-1);
                if(profileError.isEmpty())v.click(xx,yy,575,69,()->{editing=true;error="";});
                continue;
            }
            SeasonRoster.Team t=i==11?custom:standard.sourceTeam(i);Color tint=color(t.color);
            v.rect(xx,yy,575,69,i==selected?SELECT:CARD);v.rect(xx,yy,5,69,tint);
            v.outline(xx,yy,575,69,i==selected?ACCENT:LINE);
            v.fit(t.name,xx+17,yy+7,485,WHITE);v.text("small",t.code,xx+552,yy+12,tint,1);
            v.fit("#"+t.first.number+"  "+t.first.name+"     /     #"+t.second.number+"  "+t.second.name,xx+17,yy+40,536,GRAY);
            v.click(xx,yy,575,69,()->choose.accept(id));
        }
        v.text("small","Standard: 22 cars   •   Custom: 24 cars   •   Separate career saves",x+25,y+626,GRAY,-1);
    }
    private void drawEditor(View v,SeasonRoster standard,Consumer<SeasonRoster.Team> create){
        float x=194,y=70,w=1212;
        v.text("small","NEW TEAM / 24-CAR CAREER",x+25,y+21,GRAY,-1);
        v.text("hero","Create your team",x+25,y+46,WHITE,-1);
        v.button("BACK",x+w-128,y+21,103,62,false,this::cancelEditor);
        for(int i=0;i<values.length;i++){
            final int field=i;float xx=x+25+(i%2)*584,yy=y+124+(i/2)*108;
            v.text("small",LABELS[i],xx,yy,GRAY,-1);
            v.rect(xx,yy+23,557,79,CARD);v.outline(xx,yy+23,557,79,LINE);
            v.fit(values[i],xx+15,yy+45,490,WHITE);
            v.text("small","EDIT",xx+544,yy+48,ACCENT,1);
            v.click(xx,yy+23,557,79,()->Gdx.input.getTextInput(new Input.TextInputListener(){
                public void input(String text){Gdx.app.postRunnable(()->{values[field]=text;error="";});}
                public void canceled(){}
            },LABELS[field],values[field],""));
        }
        if(values[2].replaceFirst("^#","").matches("[0-9a-fA-F]{6}"))v.rect(x+634,y+456,38,38,color(values[2].replaceFirst("^#","")));
        v.text("small",error.isEmpty()?"Unique race numbers; use a six-digit colour. Tim dan pembalap fiktif.":error,x+25,y+566,error.isEmpty()?GRAY:RED,-1);
        v.button("CREATE 24-CAR CAREER",x+w-431,y+590,406,56,true,()->{
            try{
                SeasonRoster.Team custom=SeasonRoster.createCustom(standard.tuning,values[0],values[1],values[2],values[3],Integer.parseInt(values[4].trim()),values[5],Integer.parseInt(values[6].trim()));
                standard.withCustom(custom);create.accept(custom);editing=false;error="";
            }catch(NumberFormatException ex){error="Race numbers must be whole numbers.";}
            catch(RuntimeException ex){error=ex.getMessage()==null?"Unable to create team.":ex.getMessage();}
        });
    }
}
