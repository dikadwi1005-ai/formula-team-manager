package com.gridforge.race.data;

/** Immutable numerical tuning for roster, grid, qualifying and creation. */
public final class GridTuning {
    public final float gridStart,gridSpacing,gridLane,pitStart,pitSpacing,minPitBoxSpacing,newTeamStrength;
    public final int pageSize,minName,maxName,minCode,maxCode,minNumber,maxNumber;
    public final double startingBalance;
    public final int startingMorale,startingStaff,startingFacility;
    public GridTuning(float gridStart,float gridSpacing,float gridLane,float pitStart,float pitSpacing,float minPitBoxSpacing,float newTeamStrength,
                      int pageSize,int minName,int maxName,int minCode,int maxCode,int minNumber,int maxNumber,
                      double startingBalance,int startingMorale,int startingStaff,int startingFacility) {
        if(!Float.isFinite(gridStart)||!Float.isFinite(gridSpacing)||!Float.isFinite(gridLane)||!Float.isFinite(pitStart)||
           !Float.isFinite(pitSpacing)||!Float.isFinite(minPitBoxSpacing)||minPitBoxSpacing<=0||!Float.isFinite(newTeamStrength)||gridSpacing<=0||gridLane<=0||pitStart<0||
           pitSpacing<=0||pitStart+11*pitSpacing>=1||newTeamStrength<=0||pageSize<=0||pageSize>11||minName<1||maxName<minName||
           minCode<1||maxCode<minCode||minNumber<1||maxNumber<minNumber||maxNumber>99||!Double.isFinite(startingBalance)||startingBalance<0||
           startingMorale<0||startingMorale>100||startingStaff<1||startingStaff>5||startingFacility<1||startingFacility>5)
            throw new IllegalArgumentException("Invalid grid tuning");
        this.gridStart=gridStart;this.gridSpacing=gridSpacing;this.gridLane=gridLane;this.pitStart=pitStart;this.pitSpacing=pitSpacing;
        this.minPitBoxSpacing=minPitBoxSpacing;this.newTeamStrength=newTeamStrength;this.pageSize=pageSize;this.minName=minName;this.maxName=maxName;
        this.minCode=minCode;this.maxCode=maxCode;this.minNumber=minNumber;this.maxNumber=maxNumber;
        this.startingBalance=startingBalance;this.startingMorale=startingMorale;this.startingStaff=startingStaff;this.startingFacility=startingFacility;
    }
    // Compatibility defaults for old public constructors. Production loads JSON.
    public static GridTuning legacy(){return new GridTuning(-4,5.1f,2.1f,.30f,.034f,5.1f,.985f,11,3,32,2,4,1,99,38,75,1,1);}
}
