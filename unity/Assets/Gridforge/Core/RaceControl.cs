using System;
using System.Collections.Generic;
using System.Linq;
namespace Gridforge.Core {
/** Lightweight race director: local yellow zones, virtual safety car, and an
 * event history. No real-world telemetry or official race-control software. */
public sealed class RaceControl {
    public static readonly int GREEN=0,YELLOW=1,VSC=2,SAFETY_CAR=3,RED=4;
    public sealed class Event {
        public readonly float time;public readonly int lap,car;public readonly string type,text;
        public Event(float time,int lap,int car,string type,string text){this.time=time;this.lap=lap;this.car=car;this.type=type;this.text=text;}
    }
    public readonly List<Event> events=new List<Event>();
    private readonly JavaRandom random;
    private float next,until,zone;
    public readonly SafetyCarProcedure Safety=new SafetyCarProcedure();
    public readonly RedFlagProcedure Red=new RedFlagProcedure(); public bool Suspended=>Red.Active;
    private int weatherBand=0,leadCandidate=-1,lastReportedLeader=-1;
    private float leadSince=0,lastLeadNotice=-60;
    public int flag=GREEN,incidents=0;
    public bool enabled=true;
    public RaceControl(int laps,long seed){random=new JavaRandom(seed^0x6d14e9b3L);next=Math.Max(1.6f,laps*(.16f+random.nextFloat()*.12f));}
    public void log(RaceSim r,int car,string type,string text){
        events.Add(new Event(r.time,Math.Min(r.laps,Math.Max(1,(int)r.leaderLap()+1)),car,type,text));
        if(events.Count>160)events.RemoveAt(0);
    }
    public void observeLeader(RaceSim r){
        int leader=r.order[0];
        if(leadCandidate!=leader){leadCandidate=leader;leadSince=r.time;return;}
        if(r.time-leadSince>=8&&r.time-lastLeadNotice>=30&&lastReportedLeader!=leader){
            lastLeadNotice=r.time;lastReportedLeader=leader;log(r,leader,"LEAD",r.driverName(leader)+" has established the lead");
        }
    }
    public void update(RaceSim r,float dt){
        if(flag==SAFETY_CAR){
            if(Safety.Tick(r,dt)){flag=GREEN;log(r,-1,"GREEN","Safety car restart — green flag");}
        }else if(flag!=GREEN&&flag!=RED&&r.time>=until){flag=GREEN;log(r,-1,"GREEN","Track clear. Racing resumes.");}
        int wet=r.wetness>.68f?2:r.wetness>.21f?1:0;
        if(wet!=weatherBand){weatherBand=wet;log(r,-1,"WEATHER",wet==2?"Standing water - full wets advised":wet==1?"Crossover reached - evaluate intermediates":"Surface drying - evaluate slicks");}
        if(enabled&&r.wetness>.81f&&flag!=RED){extremeRainSeconds+=dt;if(!stormSuspension&&extremeRainSeconds>18){stormSuspension=true;RedFlag(r,"Extreme rainfall and standing water — poor visibility");return;}}
        if(r.wetness<.64f){extremeRainSeconds=0;stormSuspension=false;}
        if(enabled&&(flag==YELLOW||flag==VSC))SecondaryContact(r);
        if(!enabled||flag!=GREEN||r.leaderLap()<next||r.leaderLap()>r.laps-2)return;
        // Risk is evaluated where braking/turning actually happens, not assigned
        // to a random car on the middle of a straight.
        RaceSim.Car victim=null;float risk=0;
        foreach(var c in r.cars){
            if(c.retired||c.finish>0||c.pit>=2||c.incident!=0||r.isPlayer(c.id)||c.speed<14)continue;
            float braking=Math.Max(0,r.track.speed(c.d)-r.track.speed(c.d+35));
            float bend=Math.Abs(r.track.routeCurvature(c.d));
            if(braking<4&&bend<.009f)continue;
            float score=(.45f+braking*.06f+bend*23)*(1+r.wetness*1.7f+Math.Max(0,55-c.wear)*.018f)*(.8f+c.aggression*.45f+(1-c.skill)*2);
            score*=.85f+random.nextFloat()*.3f;
            if(score>risk){risk=score;victim=c;}
        }
        if(victim==null)return;
        bool serious=random.nextFloat()<.35f+r.wetness*.35f;
        deploy(r,victim.id,serious);
        if(serious&&victim.incident==4&&r.wetness>.65f)RedFlag(r,"Heavy rain and contact: race suspended for recovery");
        next+=Math.Max(2.3f,r.laps*(.25f+random.nextFloat()*.18f));
    }
    float nextSecondary,extremeRainSeconds;bool stormSuspension;
    void SecondaryContact(RaceSim r){
        if(r.time<nextSecondary)return;
        foreach(var hazard in r.cars){
            if(hazard.finish>0||hazard.pit>=2||hazard.incident<2||hazard.hazardUntil<=r.time)continue;
            foreach(var follower in r.cars){
                if(follower==hazard||follower.retired||follower.finish>0||follower.pit>=2||follower.incident!=0)continue;
                float gap=TrafficClearance.SignedGap(r.track,follower.d,hazard.d),closing=follower.speed-hazard.speed;
                if(!ChainContactRisk(gap,closing,Math.Abs(follower.lane-hazard.lane),r.wetness))continue;
                float side=Math.Sign(hazard.lane-follower.lane);if(side==0)side=1;
                CrashDamage.Impact(follower,closing,side,true,false,follower.d,follower.lane);
                CrashDamage.Impact(hazard,closing,-side,false,false,hazard.d,hazard.lane);
                Begin(r,follower,4,r.track.ClampLane(follower.d,follower.lane-side*.7f));
                log(r,follower.id,"CHAIN CONTACT",r.driverName(follower.id)+" caught in a secondary contact");
                incidents++;nextSecondary=r.time+6;
                if(closing>13||r.wetness>.65f)DeploySafetyCar(r,"Safety car for multiple cars involved");
                return;
            }
        }
    }
    public static bool ChainContactRisk(float gap,float closing,float lateral,float wetness)=>gap>0&&gap<9.5f&&closing>Math.Max(5,9-wetness*4)&&lateral<1.3f;
    void Begin(RaceSim r,RaceSim.Car c,int kind,float target){
        c.incident=kind;c.incidentStart=r.time;c.incidentDuration=kind==1?2.6f:kind==2?5.5f:kind==3?8:kind==5?11:5;
        c.incidentLane=c.lane;c.incidentTarget=target;c.wallImpact=false;c.incidentEntrySpeed=c.speed;c.hazardUntil=r.time+c.incidentDuration;
        c.wear=Math.Max(0,c.wear-(kind==1?3.7f:2.5f));c.condition=Math.Max(71,c.condition-(kind>=3?5:1));
        if(kind==3)c.damage=Math.Min(.5f,c.damage+.10f);
        string[] names={"","LOCKUP","RUN WIDE","SPIN","CONTACT","LOSS OF CONTROL"};
        log(r,c.id,names[kind],r.driverName(c.id)+(kind==1?" locks a front tyre under braking":kind==2?" loses grip and runs wide":kind==3?" spins and recovers from the runoff":kind==5?" loses control towards the guard rail":" suffers contact damage"));
    }
    public void deploy(RaceSim r,int car,bool serious){
        if(flag!=GREEN||r.complete)return;
        RaceSim.Car a=r.cars[car];if(a.retired||a.pit>=2||a.finish>0||a.incident!=0)return;
        zone=r.track.wrap(a.d);incidents++;
        float side=Math.Sign(r.track.routeCurvature(a.d));if(side==0)side=a.lane>=0?1:-1;
        int kind=serious?3:random.nextFloat()<.55f?1:2;
        // Resolve a contact only for a genuinely adjacent closing pair, before
        // the conservative collision envelope would otherwise interpenetrate.
        RaceSim.Car contact=null;
        if(serious)foreach(var b in r.cars){
            if(b==a||b.retired||b.pit>=2||b.finish>0||b.incident!=0)continue;
            float gap=TrafficClearance.SignedGap(r.track,a.d,b.d);
            float lateral=Math.Abs(a.lane-b.lane);
            if(gap>0&&gap<TrafficClearance.StationGap(r.track,a.d,a.lane)+1.4f&&lateral<1.25f&&a.speed>b.speed+2.2f){contact=b;kind=4;break;}
        }
        // A barrier incident is eligible only where authored or procedural
        // geometry actually supplies a reachable wall.
        if(kind==3&&a.speed>48&&Math.Abs(r.track.routeCurvature(a.d))>.004f
           &&r.track.GuardRailPresent(a.d,(int)side)&&r.track.GuardRailPresent(a.d+45,(int)side)&&r.track.GuardRailContactLaneAt(a.d+45,(int)side)<r.track.width*.5f+9)kind=5;
        float target=kind==1?r.track.ClampLane(a.d,a.lane+side*.6f):
            kind==5?side*r.track.GuardRailContactLaneAt(a.d+45,(int)side):
            side*(r.track.width*.5f+(r.track.HasKerbAtlas?1.6f:1.25f));
        Begin(r,a,kind,target);
        if(contact!=null){float closing=a.speed-contact.speed;CrashDamage.Impact(a,closing,side,true,false,a.d,a.lane);CrashDamage.Impact(contact,closing,-side,false,false,contact.d,contact.lane);Begin(r,contact,4,r.track.ClampLane(contact.d,contact.lane-side*.55f));a.penaltySeconds+=5;log(r,a.id,"PENALTY",r.driverName(a.id)+" / +5s causing contact");}
        flag=serious?VSC:YELLOW;until=r.time+(serious?32+random.nextFloat()*15:13+random.nextFloat()*8);
        log(r,car,serious?"VSC":"YELLOW",r.driverName(car)+(serious?" needs recovery; virtual safety car deployed":" incident; local yellow flags"));
    }
    public bool restricted(RaceSim r,RaceSim.Car a){
        if(flag==VSC||flag==SAFETY_CAR||flag==RED)return true;
        if(flag==GREEN)return false;
        float gap=r.track.wrap(zone-r.track.wrap(a.d));return gap<220||gap>r.track.length-55;
    }
    public void MechanicalRecovery(RaceSim r,RaceSim.Car c){
        if(flag!=GREEN)return;zone=r.track.wrap(c.d);
        bool full=random.nextFloat()<.34f;
        if(full)DeploySafetyCar(r,"Safety car deployed for stranded car");
        else{flag=VSC;until=r.time+38;log(r,c.id,"VSC","Virtual safety car while car is recovered");}
    }
    public void DeploySafetyCar(RaceSim r,string reason){
        if(r.complete||Safety.Active||flag==RED)return;
        Safety.Start(r);if(!Safety.Active)return;
        flag=SAFETY_CAR;log(r,-1,"SC",reason);
    }
    public void RedFlag(RaceSim r,string reason){
        if(flag==RED||r.complete)return;
        Safety.Cancel();flag=RED;Red.Start(r);log(r,-1,"RED FLAG",reason);
    }
    // Presentation can proceed through pit lane without scoring race distance.
    public bool SuspensionTick(RaceSim r,float dt){
        if(flag!=RED)return false;
        int result=Red.Tick(r,dt);
        if(result==1){flag=GREEN;log(r,-1,"RESTART","Standing restart — green flag");}
        if(result==2){Safety.Start(r,true);flag=Safety.Active?SAFETY_CAR:GREEN;log(r,-1,"RESTART","Wet rolling restart behind safety car");}
        return true;
    }
    public float SpeedCap(float ordinary)=>flag==RED?0:flag==SAFETY_CAR?Math.Min(35,ordinary*.64f):ordinary*(flag==VSC?.62f:.73f);
    public float remaining(RaceSim r){return flag==RED?Red.Remaining:flag==SAFETY_CAR?0:Math.Max(0,until-r.time);}
    public string label(){return flag==RED?Red.Label:flag==SAFETY_CAR?Safety.Label:flag==VSC?"VIRTUAL SAFETY CAR":flag==YELLOW?"LOCAL YELLOW":"GREEN FLAG";}
}

}
