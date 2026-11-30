package com.gridforge.race.sim;
import com.gridforge.race.data.GridTuning;

public final class GridGeometry {
    private GridGeometry(){}
    public static float distance(GridTuning t,int position){return t.gridStart-position*t.gridSpacing;}
    public static float lane(GridTuning t,int position){return position%2==0?-t.gridLane:t.gridLane;}
    public static float pitBox(GridTuning t,float span,int teamSlot,int teamCount){
        if(teamCount==11)return span*(t.pitStart+teamSlot*t.pitSpacing);
        float spacing=Math.max(span*t.pitSpacing,t.minPitBoxSpacing);
        float start=span*t.pitStart;
        if(start+spacing*(teamCount-1)>=span)throw new IllegalArgumentException("Pit lane cannot fit all teams");
        return start+spacing*teamSlot;
    }
}
