using System;
using System.Collections.Generic;
using System.Linq;
namespace Gridforge.Core {
/** Independent session preparation and actionable stint plans. */
public sealed class Weekend {
    public static readonly string[] SETUP={"Front wing","Rear wing","Roll balance","Camber","Toe"};
    public static readonly string[] HANDLING={"Entry rotation","Braking stability","Mid-corner grip","Exit traction","Straight efficiency"};
    public static readonly string[] PRESETS={"One stop","Two stops","Rain-ready"};
    public readonly Track track;
    public readonly int laps;
    public readonly bool weather;
    public readonly Driver[] drivers={new Driver(),new Driver()};
    public readonly SeasonRoster roster;
    public readonly float[] qualifying,aiDevelopment;
    public readonly int[] grid,qualifyingOrder,gridPenalties;
    public bool practiceDone=false,qualified=false;
    public float baseline,pitLoss,forecastLap;
    public class Driver{
        public int[] setup={0,0,0,0,0};
        public int[] compound={1,2,0,2};
        public int[] boxLap={0,1,2,3};
        public int stops=1,planIndex=0;
        public float fuelMargin=.7f,confidence=.65f,setupBonus=0,performanceBonus=0;
        public bool autoBox=true;
        public int practiceLaps,feedbackLaps,changes,autoChanges;
        public readonly float[] measured=new float[5];
        public Driver(){}
    }
    public Weekend(Track track,int laps,bool weather,SeasonRoster roster){
        this.roster=roster;qualifying=new float[roster.carCount()];aiDevelopment=new float[roster.teamCount()];grid=new int[roster.carCount()];qualifyingOrder=new int[roster.carCount()];gridPenalties=new int[roster.carCount()];
        this.track=track;this.laps=laps;this.weather=weather;forecastLap=laps*.38f;
        float sum=0;foreach(float s in track.speedProfile)sum+=track.length/track.n/Math.Max(18,s);
        baseline=sum+2;pitLoss=Math.Max(12,track.PitTransitSeconds(0,track.pitSpan)-track.pitSpan/57+3);
        for(int i=0;i<grid.Length;i++)grid[i]=qualifyingOrder[i]=i;
        preset(0,0);preset(1,1);drivers[1].compound[0]=0;
    }
    public float rate(int tyre){return (new float[]{4.3f,3.1f,2.15f,3.5f,2.7f})[tyre]*Math.Max(.78f,track.length/5000);}
    // Five coupled handling responses. The target is deliberately never exposed
    // as a +/- hint; the crew learns the residual from completed practice laps.
    static readonly float[,] Coupling={
        { .74f,-.36f,.42f,-.11f,.24f },
        {-.23f,.65f,-.44f,.22f,-.20f },
        { .39f,.40f,-.28f,.65f,-.12f },
        {-.28f,.47f,.51f,-.22f,-.43f },
        {-.56f,-.79f,.12f,-.18f,-.22f }};
    float Ideal(int d,int k){
        float fast=track.speedProfile.Count(x=>x>71)/(float)track.n;
        int h=(JavaMath.Hash(track.key)&0x7fffffff)%101;
        float character=((h+13*d+17*k)%19-9)*.045f;
        return RaceSim.clamp(character+(k<2?(.47f-fast)*.75f:k==2?(d==0?.19f:-.13f):k==3?.16f:-.09f),-.75f,.75f);
    }
    float Residual(int d,int k,int[] settings){
        float v=0;for(int j=0;j<5;j++)v+=Coupling[k,j]*(settings[j]/10f-Ideal(d,j));return v;
    }
    public bool Tune(int d,int part,int delta,bool automatic=false){
        if(d<0||d>=2||part<0||part>=5)return false;
        var a=drivers[d];int next=Math.Max(-10,Math.Min(10,a.setup[part]+delta));
        if(next==a.setup[part])return false;
        a.setup[part]=next;a.feedbackLaps=0;a.confidence=.65f;a.changes++;if(automatic)a.autoChanges++;
        return true;
    }
    public void tune(int d,int part,int delta)=>Tune(d,part,delta);
    public string SetupValue(int d,int part){
        int v=drivers[d].setup[part];
        if(part==0)return (15+v*.5f).ToString("0.0")+"°";
        if(part==1)return (12+v*.6f).ToString("0.0")+"°";
        if(part==2)return (50+v*2)+"% front";
        if(part==3)return (-3+v*.1f).ToString("0.0")+"°";
        return (.15f+v*.01f).ToString("0.00")+"°";
    }
    public float confidence(int d){
        float score=0;for(int k=0;k<5;k++){float r=Residual(d,k,drivers[d].setup);score+=r*r;}
        return RaceSim.clamp(.99f-(float)Math.Sqrt(score/5)*.59f+drivers[d].setupBonus,.25f,1);
    }
    public float Familiarity(int d)=>Math.Min(1,drivers[d].practiceLaps/18f);
    public void RecordPracticeLap(int d){
        var a=drivers[d];a.practiceLaps++;a.feedbackLaps++;
        for(int k=0;k<5;k++){
            float noise=(float)Math.Sin((a.practiceLaps*11+k*7+d*3)*1.71)*.22f/(float)Math.Sqrt(a.feedbackLaps);
            float sample=Residual(d,k,a.setup)+noise;
            a.measured[k]+=(sample-a.measured[k])/Math.Min(5,a.feedbackLaps);
        }
        float error=0;foreach(float x in a.measured)error+=x*x;
        float measured=RaceSim.clamp(.99f-(float)Math.Sqrt(error/5)*.59f+a.setupBonus,.25f,1);
        a.confidence=.65f+(measured-.65f)*Math.Min(1,a.feedbackLaps/4f);
    }
    public string feedback(int d,int k){
        var a=drivers[d];if(a.feedbackLaps==0)return "UNTESTED";if(a.feedbackLaps<3)return "COLLECTING";
        float e=Math.Abs(a.measured[k]);
        return e<.095f?"EXCELLENT":e<.22f?"GOOD":e<.42f?"FAIR":a.measured[k]>0?"TOO HIGH":"TOO LOW";
    }
    public float FeedbackQuality(int d,int k)=>drivers[d].feedbackLaps<3?0:RaceSim.clamp(1-Math.Abs(drivers[d].measured[k])*.9f,0,1);
    public bool AutoTune(int d){
        var a=drivers[d];if(a.feedbackLaps<3)return false;
        // Evaluate candidate changes against the observed residual and known
        // engineering response, not the hidden ideal. At most two adjustments/run.
        var residual=(float[])a.measured.Clone();bool changed=false;
        for(int pass=0;pass<2;pass++){
            float best=0;int part=-1,delta=0;
            for(int j=0;j<5;j++)for(int step=-2;step<=2;step++){
                if(step==0||a.setup[j]+step<-10||a.setup[j]+step>10)continue;
                float gain=0;for(int k=0;k<5;k++){float z=residual[k]+Coupling[k,j]*step/10f;gain+=residual[k]*residual[k]-z*z;}
                if(gain>best+.0001f){best=gain;part=j;delta=step;}
            }
            if(part<0||best<.003f)break;
            Tune(d,part,delta,true);changed=true;
            for(int k=0;k<5;k++)residual[k]+=Coupling[k,part]*delta/10f;
        }
        return changed;
    }
    public void practice(){practiceDone=true;for(int d=0;d<2;d++){for(int k=0;k<4;k++)RecordPracticeLap(d);}}
    public void qualify(){if(!practiceDone)practice();JavaRandom random=new JavaRandom(2026L+JavaMath.Hash(track.key));
        for(int i=0;i<grid.Length;i++){float skill=(i-(grid.Length-2)/2)*.086f+random.nextFloat()*.85f;qualifying[i]=baseline+skill;}
        for(int d=0;d<2;d++)qualifying[roster.playerSlot(d)]=baseline+(.94f-drivers[d].confidence)*2.8f+(d==0?.28f:.36f)+random.nextFloat()*.2f-baseline*drivers[d].performanceBonus;
        Array.Sort(grid,(a,b)=>{int cmp=qualifying[a].CompareTo(qualifying[b]);return cmp==0?a.CompareTo(b):cmp;});qualified=true;
    }
    public void preset(int d,int kind){
        Driver a=drivers[d];a.stops=kind==0?1:2;a.planIndex=0;
        a.compound[0]=kind==1?0:1;a.compound[1]=kind==2?3:kind==0?2:1;a.compound[2]=kind==2?2:0;
        a.boxLap[1]=Math.Max(1,Math.Min(laps-2,JavaMath.Round(laps*(kind==0?.46f:kind==2?.38f:.27f))));
        a.boxLap[2]=Math.Max(a.boxLap[1]+1,Math.Min(laps-1,JavaMath.Round(laps*(kind==2?.78f:.68f))));
    }
    public void changeStops(int d,int n){Driver a=drivers[d];a.stops=Math.Max(1,Math.Min(3,n));for(int j=1;j<=a.stops;j++){a.boxLap[j]=Math.Max(j,Math.Min(laps-a.stops+j-1,JavaMath.Round(laps*j/(float)(a.stops+1))));a.compound[j]=(a.compound[0]+j)%3;}a.planIndex=0;}
    public void moveStop(int d,int k,int amount,int minLap){
        Driver a=drivers[d];if(k<1||k>a.stops||k<=a.planIndex)return;
        int lo=Math.Max(minLap,k==1?1:a.boxLap[k-1]+1),hi=k==a.stops?laps-1:a.boxLap[k+1]-1;
        if(lo<=hi)a.boxLap[k]=Math.Max(lo,Math.Min(hi,a.boxLap[k]+amount));
    }
    public void cycleTyre(int d,int k,int direction){Driver a=drivers[d];if(k<=a.planIndex&&k!=0)return;a.compound[k]=(a.compound[k]+direction+5)%5;}
    public void fuel(int d,float delta){drivers[d].fuelMargin=RaceSim.clamp(drivers[d].fuelMargin+delta,-1,4);}
    public float projectedWear(int d,int stint){Driver a=drivers[d];int end=stint==a.stops?laps:a.boxLap[stint+1];return Math.Max(0,100-rate(a.compound[stint])*(end-a.boxLap[stint]));}
    public float projectedTime(int d){Driver a=drivers[d];float cost=baseline*laps+pitLoss*a.stops;
        for(int j=0;j<=a.stops;j++){int end=j==a.stops?laps:a.boxLap[j+1];int len=end-a.boxLap[j];float endWear=projectedWear(d,j);cost+=len*((new float[]{-.75f,0,.65f,3.1f,4.2f})[a.compound[j]]+Math.Max(0,55-endWear)*.036f);}
        return cost;
    }
    public bool stockValid(int d){int[] stock={4,3,2,4,3};Driver a=drivers[d];for(int j=0;j<=a.stops;j++)if(--stock[a.compound[j]]<0)return false;return true;}
    public bool dryRule(int d){Driver a=drivers[d];int comp=-1;for(int j=0;j<=a.stops;j++){int b=a.compound[j];if(b>=3)return true;if(comp==-1)comp=b;else if(comp!=b)return true;}return false;}
    public void apply(RaceSim race){
        if(!qualified)throw new InvalidOperationException("Qualifying grid is not ready");for(int pos=0;pos<grid.Length;pos++){int id=grid[pos];RaceSim.Car c=race.cars[id];c.d=c.prevD=track.GridDistance(roster.tuning,pos);c.lane=c.prevLane=track.GridLane(roster.tuning,pos);race.order[pos]=id;c.gridPosition=pos+1;}
        for(int i=0;i<2;i++){Driver a=drivers[i];a.planIndex=0;RaceSim.Car c=race.cars[roster.playerSlot(i)];c.quality*=.96f+.044f*confidence(i);c.confidence=RaceSim.clamp(.45f+.35f*confidence(i)+.2f*Familiarity(i),.45f,1);c.fuel=race.fuelPerLap*(race.laps+a.fuelMargin);c.startFuel=c.fuel;c.tyreStock[c.tyre]++;c.tyre=a.compound[0];c.tyreStock[c.tyre]--;c.stintTyres[0]=c.tyre;c.nextTyre=a.compound[1];}
    }
    public void update(RaceSim race){
        for(int i=0;i<2;i++){Driver a=drivers[i];RaceSim.Car c=race.cars[roster.playerSlot(i)];
            // Completed stops advance the actual plan; a manual stop also advances it.
            a.planIndex=Math.Min(a.stops,c.stops);
            if(a.autoBox&&a.planIndex<a.stops&&c.pit==0&&c.finish==0&&c.lap+1>=a.boxLap[a.planIndex+1]&&c.lap<race.laps-1){
                c.nextTyre=a.compound[a.planIndex+1];if(c.tyreStock[c.nextTyre]>0)race.callPit(c.id);else a.autoBox=false;
            }
        }
    }
}

}
