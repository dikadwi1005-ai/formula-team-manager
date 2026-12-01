using System;
using System.Collections.Generic;
using System.Linq;
namespace Gridforge.Core {
/** Lightweight race director: local yellow zones, virtual safety car, and an
 * event history. No real-world telemetry or official race-control software. */
public sealed class RaceControl {
    public static readonly int GREEN=0,YELLOW=1,VSC=2;
    public sealed class Event {
        public readonly float time;public readonly int lap,car;public readonly string type,text;
        public Event(float time,int lap,int car,string type,string text){this.time=time;this.lap=lap;this.car=car;this.type=type;this.text=text;}
    }
    public readonly List<Event> events=new List<Event>();
    private readonly JavaRandom random;
    private float next,until,zone;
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
    public void update(RaceSim r){
        if(flag!=GREEN&&r.time>=until){flag=GREEN;log(r,-1,"GREEN","Track clear. Racing resumes.");}
        int wet=r.wetness>.68f?2:r.wetness>.21f?1:0;
        if(wet!=weatherBand){weatherBand=wet;log(r,-1,"WEATHER",wet==2?"Standing water - full wets advised":wet==1?"Crossover reached - evaluate intermediates":"Surface drying - evaluate slicks");}
        if(!enabled||flag!=GREEN||r.leaderLap()<next||r.leaderLap()>r.laps-2)return;
        RaceSim.Car victim=r.cars[r.order[5+random.nextInt(r.cars.Length-6)]];
        if(victim.finish>0||victim.pit>=2||r.isPlayer(victim.id)){next+=.3f;return;}
        bool serious=random.nextFloat()<.43f||r.wetness>.24f;
        deploy(r,victim.id,serious);
        next+=Math.Max(2.3f,r.laps*(.25f+random.nextFloat()*.18f));
    }
    public void deploy(RaceSim r,int car,bool serious){
        if(flag!=GREEN||r.complete)return;
        RaceSim.Car a=r.cars[car];zone=r.track.wrap(a.d);flag=serious?VSC:YELLOW;until=r.time+(serious?42+random.nextFloat()*19:19+random.nextFloat()*11);incidents++;
        a.hazardUntil=r.time+(serious?6f:2f);a.speed*=.44f;a.condition=Math.Max(71,a.condition-(serious?7:3));a.wear=Math.Max(0,a.wear-2.5f);
        log(r,car,serious?"VSC":"YELLOW",r.driverName(car)+(serious?" stopped briefly; virtual safety car deployed":" ran wide; local yellow flags"));
    }
    public bool restricted(RaceSim r,RaceSim.Car a){
        if(flag==VSC)return true;
        if(flag==GREEN)return false;
        float gap=r.track.wrap(zone-r.track.wrap(a.d));return gap<220||gap>r.track.length-55;
    }
    public float remaining(RaceSim r){return Math.Max(0,until-r.time);}
    public string label(){return flag==VSC?"VIRTUAL SAFETY CAR":flag==YELLOW?"LOCAL YELLOW":"GREEN FLAG";}
}

}
