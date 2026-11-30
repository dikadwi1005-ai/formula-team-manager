package com.gridforge.race;
import java.util.*;
import com.gridforge.race.data.SeasonRoster;
import com.gridforge.race.sim.GridGeometry;

/** Independent session preparation and actionable stint plans. */
public final class Weekend {
    public static final String[] SETUP={"Front aero","Rear aero","Suspension","Differential","Brake balance"};
    public static final String[] PRESETS={"One stop","Two stops","Rain-ready"};
    public final Track track;
    public final int laps;
    public final boolean weather;
    public final Driver[] drivers={new Driver(),new Driver()};
    public final SeasonRoster roster;
    public final float[] qualifying;
    public final Integer[] grid;
    public boolean practiceDone=false,qualified=false;
    public float baseline,pitLoss,forecastLap;
    public static class Driver{
        public int[] setup={0,0,0,0,0};
        public int[] compound={1,2,0,2};
        public int[] boxLap={0,1,2,3};
        public int stops=1,planIndex=0;
        public float fuelMargin=.7f,confidence=.65f,setupBonus=0,performanceBonus=0;
        public boolean autoBox=true;
        Driver(){}
    }
    public Weekend(Track track,int laps,boolean weather){
        this(track,laps,weather,RaceSim.legacyRoster());
    }
    public Weekend(Track track,int laps,boolean weather,SeasonRoster roster){
        this.roster=roster;qualifying=new float[roster.carCount()];grid=new Integer[roster.carCount()];
        this.track=track;this.laps=laps;this.weather=weather;forecastLap=laps*.38f;
        float sum=0;for(float s:track.speed)sum+=track.length/track.n/Math.max(18,s);
        baseline=sum+2;pitLoss=Math.max(12,track.pitSpan/22.22f-track.pitSpan/57+3);
        for(int i=0;i<grid.length;i++)grid[i]=i;
        preset(0,0);preset(1,1);drivers[1].compound[0]=0;
    }
    public float rate(int tyre){return new float[]{4.3f,3.1f,2.15f,3.5f,2.7f}[tyre]*Math.max(.78f,track.length/5000);}
    private int target(int driver,int part){
        int v=Math.abs(track.key.hashCode()%17)+driver*3+part*11;
        return v%5-2;
    }
    public void tune(int d,int part,int delta){Driver a=drivers[d];a.setup[part]=Math.max(-2,Math.min(2,a.setup[part]+delta));practiceDone=false;qualified=false;}
    public float confidence(int d){int diff=0;for(int k=0;k<5;k++)diff+=Math.abs(drivers[d].setup[k]-target(d,k));return RaceSim.clamp(1-diff*.036f+drivers[d].setupBonus,.25f,1);}
    public String feedback(int d,int part){int diff=drivers[d].setup[part]-target(d,part);return diff==0?"In window":diff>0?"Reduce": "Increase";}
    public void practice(){practiceDone=true;for(int d=0;d<2;d++)drivers[d].confidence=confidence(d);}
    public void qualify(){if(!practiceDone)practice();Random random=new Random(2026L+track.key.hashCode());
        for(int i=0;i<grid.length;i++){float skill=(i-(grid.length-2)/2)*.086f+random.nextFloat()*.85f;qualifying[i]=baseline+skill;}
        for(int d=0;d<2;d++)qualifying[roster.playerSlot(d)]=baseline+(.94f-drivers[d].confidence)*2.8f+(d==0?.28f:.36f)+random.nextFloat()*.2f-baseline*drivers[d].performanceBonus;
        Arrays.sort(grid,Comparator.comparingDouble(i->qualifying[i]));qualified=true;
    }
    public void preset(int d,int kind){
        Driver a=drivers[d];a.stops=kind==0?1:2;a.planIndex=0;
        a.compound[0]=kind==1?0:1;a.compound[1]=kind==2?3:kind==0?2:1;a.compound[2]=kind==2?2:0;
        a.boxLap[1]=Math.max(1,Math.min(laps-2,Math.round(laps*(kind==0?.46f:kind==2?.38f:.27f))));
        a.boxLap[2]=Math.max(a.boxLap[1]+1,Math.min(laps-1,Math.round(laps*(kind==2?.78f:.68f))));
    }
    public void changeStops(int d,int n){Driver a=drivers[d];a.stops=Math.max(1,Math.min(3,n));for(int j=1;j<=a.stops;j++){a.boxLap[j]=Math.max(j,Math.min(laps-a.stops+j-1,Math.round(laps*j/(float)(a.stops+1))));a.compound[j]=(a.compound[0]+j)%3;}a.planIndex=0;}
    public void moveStop(int d,int k,int amount,int minLap){
        Driver a=drivers[d];if(k<1||k>a.stops||k<=a.planIndex)return;
        int lo=Math.max(minLap,k==1?1:a.boxLap[k-1]+1),hi=k==a.stops?laps-1:a.boxLap[k+1]-1;
        if(lo<=hi)a.boxLap[k]=Math.max(lo,Math.min(hi,a.boxLap[k]+amount));
    }
    public void cycleTyre(int d,int k,int direction){Driver a=drivers[d];if(k<=a.planIndex&&k!=0)return;a.compound[k]=(a.compound[k]+direction+5)%5;}
    public void fuel(int d,float delta){drivers[d].fuelMargin=RaceSim.clamp(drivers[d].fuelMargin+delta,-1,4);}
    public float projectedWear(int d,int stint){Driver a=drivers[d];int end=stint==a.stops?laps:a.boxLap[stint+1];return Math.max(0,100-rate(a.compound[stint])*(end-a.boxLap[stint]));}
    public float projectedTime(int d){Driver a=drivers[d];float cost=baseline*laps+pitLoss*a.stops;
        for(int j=0;j<=a.stops;j++){int end=j==a.stops?laps:a.boxLap[j+1];int len=end-a.boxLap[j];float endWear=projectedWear(d,j);cost+=len*(new float[]{-.75f,0,.65f,3.1f,4.2f}[a.compound[j]]+Math.max(0,55-endWear)*.036f);}
        return cost;
    }
    public boolean stockValid(int d){int[] stock={4,3,2,4,3};Driver a=drivers[d];for(int j=0;j<=a.stops;j++)if(--stock[a.compound[j]]<0)return false;return true;}
    public boolean dryRule(int d){Driver a=drivers[d];int comp=-1;for(int j=0;j<=a.stops;j++){int b=a.compound[j];if(b>=3)return true;if(comp==-1)comp=b;else if(comp!=b)return true;}return false;}
    public void apply(RaceSim race){
        if(!qualified)qualify();for(int pos=0;pos<grid.length;pos++){int id=grid[pos];RaceSim.Car c=race.cars[id];c.d=c.prevD=GridGeometry.distance(roster.tuning,pos);c.lane=c.prevLane=GridGeometry.lane(roster.tuning,pos);race.order[pos]=id;}
        for(int i=0;i<2;i++){Driver a=drivers[i];a.planIndex=0;RaceSim.Car c=race.cars[roster.playerSlot(i)];c.quality*=.97f+.034f*a.confidence;c.confidence=a.confidence;c.fuel=race.fuelPerLap*(race.laps+a.fuelMargin);c.startFuel=c.fuel;c.tyreStock[c.tyre]++;c.tyre=a.compound[0];c.tyreStock[c.tyre]--;c.stintTyres[0]=c.tyre;c.nextTyre=a.compound[1];}
    }
    public void update(RaceSim race){
        for(int i=0;i<2;i++){Driver a=drivers[i];RaceSim.Car c=race.cars[roster.playerSlot(i)];
            // Completed stops advance the actual plan; a manual stop also advances it.
            a.planIndex=Math.min(a.stops,c.stops);
            if(a.autoBox&&a.planIndex<a.stops&&c.pit==0&&c.finish==0&&c.lap+1>=a.boxLap[a.planIndex+1]&&c.lap<race.laps-1){
                c.nextTyre=a.compound[a.planIndex+1];if(c.tyreStock[c.nextTyre]>0)race.callPit(c.id);else a.autoBox=false;
            }
        }
    }
}
