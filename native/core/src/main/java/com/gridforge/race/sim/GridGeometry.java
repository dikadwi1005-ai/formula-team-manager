package com.gridforge.race.sim;
import com.gridforge.race.data.GridTuning;

public final class GridGeometry {
    private GridGeometry(){}
    public static float distance(GridTuning t,int position){return t.gridStart-position*t.gridSpacing;}
    public static float lane(GridTuning t,int position){return position%2==0?-t.gridLane:t.gridLane;}
    public static float pitBox(GridTuning t,float span,int teamSlot){return span*(t.pitStart+teamSlot*t.pitSpacing);}
}
