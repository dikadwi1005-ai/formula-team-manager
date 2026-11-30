package com.gridforge.race.ui;
import com.badlogic.gdx.graphics.Color;
import java.util.function.IntConsumer;

public final class SettingsPanel {
    private SettingsPanel(){}
    private static final Color PANEL=Color.valueOf("1b1f25"),LINE=Color.valueOf("3d454f"),WHITE=Color.valueOf("f5f5f4"),GRAY=Color.valueOf("b4bdc7"),ACCENT=Color.valueOf("ff9c43");
    private static final String[] QUAL={"BALANCED","HIGH","ULTRA"};
    public static void draw(ClassificationPanels.View v,int quality,int frameCap,int renderScale,boolean adaptive,boolean showFPS,boolean autoPause,
                            IntConsumer qualityChange,IntConsumer fpsChange,IntConsumer scaleChange,Runnable adaptiveToggle,Runnable profilerToggle,Runnable pauseToggle,Runnable close,Runnable apply){
        v.clearHits();v.rect(0,0,1600,800,new Color(0,0,0,.78f));float x=251,y=88,w=1098,h=624;v.rect(x,y,w,h,PANEL);v.rect(x,y,w,5,ACCENT);
        v.tag("PREFERENCES / LOCAL DEVICE",x+27,y+22);v.text("hero","Game settings",x+27,y+49,WHITE,-1);v.button("CLOSE",x+w-140,y+25,113,45,false,close);
        float a=x+30,b=x+420;v.rect(a,y+135,w-60,1,LINE);
        v.tag("GRAPHICS PRESET",a,y+157);v.text("small","Track detail and near-car model complexity",a,y+185,GRAY,-1);
        for(int i=0;i<3;i++){int j=i;v.button(QUAL[i],b+i*207,y+151,197,48,quality==i,()->qualityChange.accept(j));}
        v.rect(a,y+218,w-60,1,LINE);v.tag("FRAME RATE TARGET",a,y+238);v.text("small","Target only; depends on device & temperature",a,y+267,GRAY,-1);
        for(int i=0;i<2;i++){int n=i==0?30:60;v.button(n+" FPS",b+i*207,y+231,197,48,frameCap==n,()->fpsChange.accept(n));}
        v.rect(a,y+298,w-60,1,LINE);v.tag("3D RENDER SCALE",a,y+321);v.text("small","Interface remains full-resolution",a,y+349,GRAY,-1);
        for(int i=0;i<3;i++){int n=new int[]{70,85,100}[i];v.button(n+"%",b+i*207,y+311,197,48,renderScale==n,()->scaleChange.accept(n));}
        v.rect(a,y+379,w-60,1,LINE);v.tag("PERFORMANCE",a,y+397);v.text("small","Adaptive scale lowers 3D load under pressure",a,y+427,GRAY,-1);
        v.button(adaptive?"ADAPTIVE: ON":"ADAPTIVE: OFF",b,y+392,295,48,adaptive,adaptiveToggle);
        v.button(showFPS?"PROFILER: ON":"PROFILER: OFF",b+311,y+392,295,48,showFPS,profilerToggle);
        v.rect(a,y+461,w-60,1,LINE);v.tag("RACE ASSIST",a,y+481);v.text("small","Pause when an auto strategy calls for a pit stop",a,y+510,GRAY,-1);
        v.button(autoPause?"PAUSE ON BOX: ON":"PAUSE ON BOX: OFF",b,y+472,606,48,autoPause,pauseToggle);
        v.primary("APPLY & RETURN",x+w-289,y+h-71,261,47,apply);
        v.text("small","Graphics settings take effect immediately.",a,y+h-51,GRAY,-1);
    
    }
}
