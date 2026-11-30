package com.gridforge.race.ui;
import com.badlogic.gdx.graphics.Color;
import java.util.Locale;

public final class ProfilerPanel {
    private static final Color PANEL=Color.valueOf("1b1f25"),LINE=Color.valueOf("3d454f"),WHITE=Color.valueOf("f5f5f4"),GRAY=Color.valueOf("b4bdc7"),GREEN=Color.valueOf("55d9b2");
    private ProfilerPanel(){}
    private static String f(float n){return String.format(Locale.ROOT,"%.1f",n);}
    public static void draw(TeamSelectionPanel.View v,FrameProfiler profiler,int carCount,String preset,int scale,Runnable close){
        float x=1060,y=92,w=519,h=206;v.rect(x,y,w,h,PANEL);v.outline(x,y,w,h,LINE);
        v.text("bold","FRAME PROFILER",x+15,y+13,WHITE,-1);v.button("CLOSE",x+w-110,y+8,100,46,false,close);
        v.text("body","FPS "+f(profiler.fps())+"  /  p95 "+f(profiler.p95())+" ms  /  p50 "+f(profiler.median())+" ms",x+15,y+62,GREEN,-1);
        v.text("small","Sim "+f(profiler.simMs())+" ms   •   CPU render "+f(profiler.renderMs())+" ms   •   GL draws "+profiler.draws(),x+15,y+94,WHITE,-1);
        v.text("small","Java heap "+(profiler.heapBytes()/1048576)+" / "+(profiler.capacityBytes()/1048576)+" MiB   •   "+carCount+" cars",x+15,y+121,GRAY,-1);
        v.text("small",preset+"  •  scale "+scale+"%  •  GPU/alloc: not measured",x+15,y+150,GRAY,-1);
        v.text("tiny","Rolling 600 frames / 1-second refresh",x+15,y+177,GRAY,-1);
    }
}
