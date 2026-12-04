using System;
using System.Linq;
namespace Gridforge.Core {
[Serializable] public sealed class WeekendSessionTuning {
    public float teamSecondsPerStrength=55,setupSeconds=2.6f,fuelSecondsPerLap=.42f,paceSeconds=.55f,wearSecondsPerPercent=.022f;
    public float evolutionSeconds=.9f,randomSeconds=.7f,experienceSecondsPerLap=.035f,wetSlickSeconds=27,wetTyreSeconds=10,dryWetTyreSeconds=5;
    public float trafficRange=85,trafficSlowdown=.045f,outLapFactor=1.24f,inLapFactor=1.28f,minimumLapRatio=.9f;
    public int fullFamiliarityLaps=12;
    public float[] compoundSeconds={0,.7f,1.5f,3.5f,5f};
    public void Validate(){
        var values=new[]{teamSecondsPerStrength,setupSeconds,fuelSecondsPerLap,paceSeconds,wearSecondsPerPercent,evolutionSeconds,randomSeconds,experienceSecondsPerLap,wetSlickSeconds,wetTyreSeconds,dryWetTyreSeconds,trafficRange,trafficSlowdown,outLapFactor,inLapFactor,minimumLapRatio};
        if(values.Any(v=>!JavaMath.Finite(v)||v<0)||trafficSlowdown>=.5f||trafficRange<=0||minimumLapRatio<=0||minimumLapRatio>1||outLapFactor<1||inLapFactor<1||fullFamiliarityLaps<1||compoundSeconds==null||compoundSeconds.Length!=5||compoundSeconds.Any(v=>!JavaMath.Finite(v)))throw new ArgumentException("Invalid timed weekend calibration");
    }
}
/// <summary>Managed, timed non-sprint race weekend. The race grid can only be committed after Q3.</summary>
public sealed class WeekendFlow {
    public static readonly string[] Names={"FP1","FP2","FP3","Q1","Q2","Q3"};
    public static readonly int[] Duration={3600,3600,3600,1080,900,780};
    public readonly Weekend weekend;
    public readonly Session[] sessions=new Session[6];
    readonly int[] finalOrder;
    readonly float[] finalBest;
    readonly bool[] eligible;
    readonly int[] practiceLaps=new int[2];
    readonly WeekendSessionTuning tuning;
    public int Completed {get;private set;}
    public Session Active {get;private set;}
    public bool RaceReady=>Completed==6&&weekend.qualified;
    public WeekendFlow(Weekend weekend){
        this.weekend=weekend;tuning=weekend.roster.tuning.weekendSessions??new WeekendSessionTuning();tuning.Validate();int count=weekend.roster.carCount();
        finalOrder=new int[count];finalBest=new float[count];eligible=Enumerable.Repeat(true,count).ToArray();
        for(int i=0;i<count;i++)finalOrder[i]=i;
    }
    public Session OpenNext(){
        if(Active!=null)return Active;
        if(Completed>=6)throw new InvalidOperationException("All timed sessions completed");
        Active=new Session(weekend,Completed,eligible,practiceLaps,tuning);
        sessions[Completed]=Active;return Active;
    }
    public void PrepareCheckpointSlots(int completed,bool active){
        if(completed<0||completed>6||active&&completed==6)throw new ArgumentException("Invalid saved session");
        for(int i=0;i<6;i++)sessions[i]=i<completed||i==completed&&active?new Session(weekend,i,eligible,practiceLaps,tuning):null;
        Active=active?sessions[completed]:null;
    }
    public bool CloseSession(){
        if(Active==null||!Active.Finished)return false;
        int index=Completed;
        if(index<3){
            for(int d=0;d<2;d++){
                practiceLaps[d]+=Active.cars[weekend.roster.playerSlot(d)].laps;
                // Confidence is measured on completed practice laps, not granted for closing a session.
            }
            if(index==2)weekend.practiceDone=true;
        }else{
            foreach(var c in Active.cars)weekend.gridPenalties[c.id]+=c.gridPenalty;
            int keep=index==3?16:index==4?10:0;
            var ranked=Active.Ranked();
            for(int p=keep;p<ranked.Length;p++){
                int id=ranked[p];finalOrder[p]=id;finalBest[id]=Active.cars[id].best;eligible[id]=false;
            }
        }
        Active=null;Completed++;
        if(Completed==6){
            Array.Copy(finalOrder,weekend.qualifyingOrder,finalOrder.Length);
            Array.Copy(ApplyGridPenalties(finalOrder,weekend.gridPenalties),weekend.grid,finalOrder.Length);
            Array.Copy(finalBest,weekend.qualifying,finalBest.Length);
            weekend.practiceDone=true;weekend.qualified=true;
        }
        return true;
    }
    // Move each sanctioned driver back from the unpenalized qualifying order.
    // Process from the back so equal penalties preserve relative order.
    public static int[] ApplyGridPenalties(int[] raw,int[] penalties){
        if(raw==null||penalties==null||raw.Length!=penalties.Length||raw.Any(id=>id<0||id>=penalties.Length)||raw.Distinct().Count()!=raw.Length)throw new ArgumentException("Invalid grid");
        var result=raw.ToList();
        for(int i=raw.Length-1;i>=0;i--){
            int id=raw[i],drop=Math.Max(0,penalties[id]);if(drop==0)continue;
            int pos=result.IndexOf(id);result.RemoveAt(pos);result.Insert(Math.Min(result.Count,pos+drop),id);
        }
        return result.ToArray();
    }
    public enum Phase { Eliminated, Garage, PitOut, OutLap, FlyingLap, InLap, PitIn, Complete }
    public sealed class Car {
        public readonly int id;public readonly bool player;
        public Phase phase;
        public int tyre=0,program=1,pace=1,laps,runLaps,runs;
        public int impedingWarnings,gridPenalty;public float impedingSeconds,impedingCooldown,blockedSeconds;public bool yielding,blocked;
        public float SetupWork {get;internal set;}
        public float best=float.PositiveInfinity,last=float.PositiveInfinity,distance,wear=100;
        internal float hold,phaseElapsed,phaseTime,target,lapActual,pitBox;
        public float renderDistance,previousRenderDistance,renderLane,previousRenderLane,renderSpeed,previousRenderSpeed,renderLaneVelocity,previousRenderLaneVelocity;
        internal bool box;
        internal Car(int id,bool player,bool active){this.id=id;this.player=player;phase=active?Phase.Garage:Phase.Eliminated;}
        public bool OnPitLane=>phase==Phase.PitOut||phase==Phase.PitIn;
        public bool OnTrack=>OnPitLane||phase==Phase.OutLap||phase==Phase.FlyingLap||phase==Phase.InLap;
    }
    /// <summary>Uses the same circuit speed profile and distance coordinates as the race. Time advances independently of UI.</summary>
    public sealed class Session {
        public readonly Weekend weekend;
        public readonly int index,duration;
        public readonly Car[] cars;
        public const float Step=.2f;
        const int StepsPerSecond=5;
        int ticks;
        public int Elapsed=>ticks/StepsPerSecond;
        public float SimulationTime=>ticks*Step;
        public int Remaining=>Math.Max(0,duration-Elapsed);
        public bool Finished {get;private set;}
        public bool AutoManaged {get;private set;}
        public readonly int[] initialChanges=new int[2],initialAutoChanges=new int[2];
        public readonly int[][] initialSetup=new int[2][];
        public void EnableAutoManagement(){
            if(AutoManaged)return;AutoManaged=true;
            if(!IsQualifying&&Remaining>referenceTime*5)for(int d=0;d<2;d++){
                var c=cars[weekend.roster.playerSlot(d)];
                if(c.phase==Phase.Garage&&weekend.AutoTune(d))c.SetupWork+=24;
            }
        }
        public bool TuneSetup(int id,int part,int delta){
            if(IsQualifying||Finished||Remaining<=0||id<0||id>=cars.Length||!cars[id].player||cars[id].phase!=Phase.Garage)return false;
            if(!weekend.Tune(weekend.roster.playerSlot(0)==id?0:1,part,delta))return false;
            cars[id].SetupWork+=12;return true;
        }
        public bool IsQualifying=>index>=3;
        public bool IsDaylight=>weekend.track.key!="bahrain"||index==0||index==2;
        public float TrackTemperature=>weekend.track.key=="bahrain"?(index==0?43:index==1?31:index==2?42:30):33;
        public float Wetness {get;private set;}
        public float TrackEvolution=>Math.Min(1,Elapsed/(float)duration);
        readonly JavaRandom random;
        readonly float[] cumulative;
        readonly float referenceTime,ds;
        readonly int[] practiceLaps;readonly WeekendSessionTuning tuning;readonly float[] previousDistance;readonly bool[] previousOnTrack,previousInPit;readonly Phase[] previousPhase;
        public float ReferenceTime=>referenceTime;
        internal Session(Weekend w,int index,bool[] eligible,int[] familiarity,WeekendSessionTuning tuning){
            weekend=w;for(int d=0;d<2;d++){initialChanges[d]=w.drivers[d].changes;initialAutoChanges[d]=w.drivers[d].autoChanges;initialSetup[d]=(int[])w.drivers[d].setup.Clone();}this.tuning=tuning;this.index=index;duration=Duration[index];practiceLaps=(int[])familiarity.Clone();
            random=new JavaRandom(2026L+JavaMath.Hash(w.track.key)*31L+index*7919L);
            int points=Math.Max(2,(int)Math.Ceiling(w.track.length/5));ds=w.track.length/points;
            cumulative=new float[points+1];
            for(int i=0;i<points;i++)cumulative[i+1]=cumulative[i]+ds/Math.Max(15,w.track.speed((i+.5f)*ds));
            referenceTime=cumulative[points];
            cars=new Car[w.roster.carCount()];previousDistance=new float[cars.Length];previousOnTrack=new bool[cars.Length];previousInPit=new bool[cars.Length];previousPhase=new Phase[cars.Length];
            for(int i=0;i<cars.Length;i++){
                var c=cars[i]=new Car(i,w.roster.isPlayer(i),eligible[i]);
                c.pitBox=w.track.PitBox(w.roster.tuning,i/2,cars.Length/2);c.hold=12+random.nextFloat()*125+(i%2)*8;c.tyre=IsQualifying?0:1+(i%2);c.program=IsQualifying?1:3+(i%2)*2;
            }
        }
        public int[] Ranked()=>cars.Where(c=>c.phase!=Phase.Eliminated).OrderBy(c=>c.best).ThenBy(c=>c.id).Select(c=>c.id).ToArray();
        public bool Configure(int id,int tyre,int program,int pace){
            if(id<0||id>=cars.Length||tyre<0||tyre>4||pace<0||pace>2||program<1||program>5)return false;
            var c=cars[id];if(!c.player||c.phase!=Phase.Garage||Remaining<=0)return false;
            c.tyre=tyre;c.program=IsQualifying?1:program;c.pace=pace;return true;
        }
        public bool Release(int id){
            if(id<0||id>=cars.Length||!cars[id].player)return false;
            return ReleaseCar(cars[id]);
        }
        bool ReleaseCar(Car c){
            if(Finished||Remaining<=0||c.phase!=Phase.Garage||c.SetupWork>0)return false;
            var track=weekend.track;
            float start=track.wrap(track.pitEntry+c.pitBox);
            // Prevent two team cars materializing at the same pit box.
            foreach(var other in cars)if(other.id!=c.id&&other.OnPitLane&&Math.Min(track.wrap(other.distance-start),track.wrap(start-other.distance))<12)return false;
            c.runs++;c.runLaps=0;c.box=false;c.wear=100;
            c.distance=start;c.renderDistance=c.previousRenderDistance=c.distance;
            c.renderLane=c.previousRenderLane=track.PitServiceLane(c.distance,c.pitBox);c.renderSpeed=c.previousRenderSpeed=c.renderLaneVelocity=c.previousRenderLaneVelocity=0;
            Begin(c,Phase.PitOut,Math.Max(1,track.PitTransitSeconds(c.pitBox,track.pitSpan)));return true;
        }
        public bool Box(int id){
            if(id<0||id>=cars.Length||!cars[id].player||!cars[id].OnTrack)return false;
            cars[id].box=true;return true;
        }
        public bool SetPace(int id,int pace){
            if(id<0||id>=cars.Length||!cars[id].player||pace<0||pace>2||cars[id].phase==Phase.Eliminated||Finished)return false;
            cars[id].pace=pace;return true;
        }
        float TimeAt(float distance){
            float f=Math.Max(0,Math.Min(cumulative.Length-1,distance/ds));int i=Math.Min(cumulative.Length-2,(int)f);
            return cumulative[i]+(cumulative[i+1]-cumulative[i])*(f-i);
        }
        float DistanceAt(float time){
            time=Math.Max(0,Math.Min(referenceTime,time));int lo=0,hi=cumulative.Length-1;
            while(hi-lo>1){int mid=(lo+hi)/2;if(cumulative[mid]<=time)lo=mid;else hi=mid;}
            return Math.Min(weekend.track.length,(lo+(time-cumulative[lo])/Math.Max(.001f,cumulative[hi]-cumulative[lo]))*ds);
        }
        void Begin(Car c,Phase phase,float time){c.phase=phase;c.phaseTime=Math.Max(1,time);c.phaseElapsed=0;}
        float LapTarget(Car c){
            float rating=weekend.roster.slotTeam(c.id/2).strength;
            float strongest=weekend.roster.slotTeam(0).strength;
            for(int i=1;i<cars.Length/2;i++)strongest=Math.Max(strongest,weekend.roster.slotTeam(i).strength);
            float delta=(strongest-rating)*tuning.teamSecondsPerStrength;
            float tyre=tuning.compoundSeconds[c.tyre];
            float wet=Wetness*(c.tyre>=3?tuning.wetTyreSeconds:tuning.wetSlickSeconds)+(Wetness<.1f&&c.tyre>=3?tuning.dryWetTyreSeconds:0);
            float fuel=IsQualifying?0:Math.Max(0,c.program-c.runLaps)*tuning.fuelSecondsPerLap;
            float confidence=c.player?weekend.confidence(weekend.roster.playerSlot(0)==c.id?0:1):.85f+(c.id%2)*.025f;
            float development=(c.player?weekend.drivers[weekend.roster.playerSlot(0)==c.id?0:1].performanceBonus:weekend.aiDevelopment[weekend.roster.sourceTeamIndex(c.id/2)])*referenceTime;
            float practice=c.player?Math.Min(tuning.fullFamiliarityLaps,practiceLaps[weekend.roster.playerSlot(0)==c.id?0:1]+c.laps)*tuning.experienceSecondsPerLap:tuning.fullFamiliarityLaps*tuning.experienceSecondsPerLap;
            return Math.Max(referenceTime*tuning.minimumLapRatio,referenceTime+delta+tyre+wet+fuel+(1-confidence)*tuning.setupSeconds-development-practice-c.pace*tuning.paceSeconds+(100-c.wear)*tuning.wearSecondsPerPercent-TrackEvolution*tuning.evolutionSeconds+random.nextFloat()*tuning.randomSeconds);
        }
        void Flying(Car c){
            if(c.box||Remaining<=0){InLap(c);return;}
            c.lapActual=0;c.target=LapTarget(c);Begin(c,Phase.FlyingLap,c.target);c.distance=0;
        }
        void InLap(Car c){Begin(c,Phase.InLap,Math.Max(5,TimeAt(weekend.track.pitEntry)*tuning.inLapFactor));c.distance=0;}
        void FinishPhase(Car c){
            switch(c.phase){
            case Phase.PitOut:
                Begin(c,Phase.OutLap,Math.Max(4,(referenceTime-TimeAt(weekend.track.pitExit))*tuning.outLapFactor));c.distance=weekend.track.pitExit;break;
            case Phase.OutLap:Flying(c);break;
            case Phase.FlyingLap:
                c.laps++;c.runLaps++;c.last=c.lapActual;c.best=Math.Min(c.best,c.last);
                if(c.player&&!IsQualifying)weekend.RecordPracticeLap(weekend.roster.playerSlot(0)==c.id?0:1);
                c.wear=Math.Max(0,c.wear-weekend.rate(c.tyre)*(c.pace==2?1.15f:.85f));
                if(c.box||c.runLaps>=c.program||Remaining<=0)InLap(c);else Flying(c);
                break;
            case Phase.InLap:
                Begin(c,Phase.PitIn,Math.Max(1,weekend.track.PitTransitSeconds(0,c.pitBox)));c.distance=weekend.track.pitEntry;break;
            case Phase.PitIn:
                c.phase=Remaining<=0?Phase.Complete:Phase.Garage;c.hold=45+random.nextFloat()*95;c.distance=0;
                if(AutoManaged&&c.player&&!IsQualifying&&Remaining>referenceTime*5&&weekend.AutoTune(weekend.roster.playerSlot(0)==c.id?0:1))c.SetupWork=24;
                break;
            }
        }
        void TickCar(Car c){
            if(c.phase==Phase.Garage){
                if(Remaining<=0){c.phase=Phase.Complete;return;}
                c.SetupWork=Math.Max(0,c.SetupWork-Step);
                if((!c.player||AutoManaged)&&(c.hold-=Step)<=0&&Remaining>referenceTime*1.3f&&c.SetupWork<=0){
                    if(c.player)c.program=IsQualifying?1:(Remaining>referenceTime*6?5:3);
                    c.tyre=IsQualifying?0:(c.runs%3);c.pace=IsQualifying?2:1;
                    if(Wetness>.18f)c.tyre=Wetness>.55f?4:3;ReleaseCar(c);
                }
                return;
            }
            if(!c.OnTrack)return;
            // Five deterministic movement samples per second, while all session
            // clocks remain integer seconds. Traffic braking is based on the
            // preceding common snapshot, never on iteration order.
            float step=Step;
            while(step>0&&c.OnTrack){
                float rate=1;
                if(c.phase==Phase.FlyingLap){
                    float closest=tuning.trafficRange;
                    for(int i=0;i<cars.Length;i++)if(i!=c.id&&previousOnTrack[i]&&!previousInPit[i]){
                        float gap=weekend.track.wrap(previousDistance[i]-previousDistance[c.id]);
                        if(gap>0&&gap<closest)closest=gap;
                    }
                    rate-=tuning.trafficSlowdown*(1-closest/tuning.trafficRange);
                }
                var track=weekend.track;
                float nativeSpeed=c.OnPitLane?track.PitSpeedAtOffset(track.wrap(c.distance-track.pitEntry)):Math.Max(12,track.speed(c.distance))*(c.phase==Phase.FlyingLap?referenceTime/c.phaseTime:c.phase==Phase.OutLap?1/tuning.outLapFactor:1/tuning.inLapFactor);
                // Hold a safe queue where projected bounding envelopes share a
                // lane. A slower out-lap yields early; a fast lap brakes if the
                // alternate corridor is not yet available.
                for(int i=0;i<cars.Length;i++){
                    if(i==c.id||!previousOnTrack[i]||previousInPit[c.id]!=previousInPit[i])continue;
                    float gap=track.wrap(previousDistance[i]-previousDistance[c.id]);
                    if(gap<=.001f||gap>Math.Max(30,nativeSpeed*1.1f))continue;
                    float lat=Math.Abs(c.previousRenderLane-cars[i].previousRenderLane);
                    if(lat>2.3f)continue;
                    float safe=TrafficClearance.StationGap(track,c.distance,c.previousRenderLane);
                    float ahead=Math.Max(0,cars[i].previousRenderSpeed);
                    float allowed=(float)Math.Sqrt(ahead*ahead+2*13*Math.Max(0,gap-safe));
                    float cap=Math.Min(allowed,Math.Max(0,(gap-safe)/Math.Max(step,.01f)+ahead*.90f));
                    rate=Math.Min(rate,RaceSim.clamp(cap/nativeSpeed,.025f,1));
                }
                float use=Math.Min(step,Math.Max(0,c.phaseTime-c.phaseElapsed)/rate);c.phaseElapsed+=use*rate;step-=use;
                if(c.phase==Phase.FlyingLap)c.lapActual+=use;
                float f=Math.Min(1,c.phaseElapsed/c.phaseTime),begin=0,end=referenceTime;
                if(c.OnPitLane){
                    float offset=c.phase==Phase.PitOut?track.PitOffsetAtFraction(c.pitBox,track.pitSpan,f):track.PitOffsetAtFraction(0,c.pitBox,f);
                    c.distance=weekend.track.wrap(weekend.track.pitEntry+offset);
                }else{
                    if(c.phase==Phase.OutLap)begin=TimeAt(weekend.track.pitExit);
                    if(c.phase==Phase.InLap)end=TimeAt(weekend.track.pitEntry);
                    c.distance=weekend.track.wrap(DistanceAt(begin+(end-begin)*f));
                }
                if(c.phaseElapsed>=c.phaseTime-.0001f)FinishPhase(c);else break;
            }
        }
        public void Advance(int seconds){
            if(seconds<0)throw new ArgumentException("Negative session time");
            for(int n=0;n<seconds*StepsPerSecond&&!Finished;n++)AdvanceTick();
        }
        public void AdvanceTick(){
            if(Finished)return;
            ticks++;
            // Bahrain normally stays dry. Deterministic wet scenario at suitable venues.
            Wetness=weekend.weather&&weekend.track.key!="bahrain"&&index==1?Math.Max(0,.35f*(float)Math.Sin(Math.PI*Math.Min(1,SimulationTime/duration))):0;
            for(int i=0;i<cars.Length;i++){
                var c=cars[i];previousDistance[i]=c.distance;previousInPit[i]=c.OnPitLane;previousOnTrack[i]=c.OnTrack;previousPhase[i]=c.phase;
                c.previousRenderDistance=c.renderDistance;c.previousRenderLane=c.renderLane;c.previousRenderSpeed=c.renderSpeed;c.previousRenderLaneVelocity=c.renderLaneVelocity;
            }
            foreach(var c in cars){c.yielding=c.blocked=false;c.impedingCooldown=Math.Max(0,c.impedingCooldown-Step);}
            if(IsQualifying){
                foreach(var slow in cars){
                    if(previousPhase[slow.id]!=Phase.OutLap&&previousPhase[slow.id]!=Phase.InLap){slow.impedingSeconds=0;continue;}
                    bool obstructing=false;
                    foreach(var fast in cars){
                        if(previousPhase[fast.id]!=Phase.FlyingLap)continue;
                        float gap=weekend.track.wrap(previousDistance[slow.id]-previousDistance[fast.id]);
                        float intended=Math.Max(fast.previousRenderSpeed,weekend.track.speed(fast.distance)*.80f);
                        if(gap>0&&gap<75&&intended>slow.previousRenderSpeed+3)slow.yielding=true;
                        if(!RaceDynamics.Impeding(gap,slow.previousRenderLane-fast.previousRenderLane,intended,slow.previousRenderSpeed))continue;
                        obstructing=true;
                        fast.blocked=true;fast.blockedSeconds+=Step;slow.impedingSeconds+=Step;
                        if(slow.impedingSeconds>=1.2f&&slow.impedingCooldown==0){slow.impedingWarnings++;slow.impedingCooldown=12;}
                        // Only sustained obstruction, not a passing car's one-frame proximity,
                        // triggers the in-game three-place steward penalty.
                        if(slow.impedingSeconds>=2.4f&&slow.gridPenalty==0)slow.gridPenalty=3;
                        break;
                    }
                    if(!obstructing)slow.impedingSeconds=0;
                }
            }
            foreach(var c in cars){
                bool before=c.OnTrack;float beforeDistance=c.distance;TickCar(c);
                if(!c.OnTrack){c.renderSpeed=0;continue;}
                if(before){
                    float delta=weekend.track.wrap(c.distance-beforeDistance);
                    if(delta>weekend.track.length*.5f)delta=0;
                    c.renderDistance+=delta;c.renderSpeed=delta/Step;
                }
                c.renderLane=c.OnPitLane?weekend.track.PitServiceLane(c.distance,c.pitBox):weekend.track.preferredLane(c.distance);
            }
            foreach(var c in cars){
                if(!c.OnTrack||c.OnPitLane)continue;
                var track=weekend.track;float target=track.preferredLane(c.distance);
                int nearest=-1;float gap=75;
                foreach(var other in cars)if(other.id!=c.id&&other.OnTrack&&!other.OnPitLane){
                    float now=TrafficClearance.SignedGap(track,c.distance,other.distance);
                    float predicted=now+(other.previousRenderSpeed-c.previousRenderSpeed)*1.15f;
                    float g=now*predicted<=0?0:Math.Min(Math.Abs(now),Math.Abs(predicted));
                    if(g<gap){gap=g;nearest=other.id;}
                }
                if(nearest>=0){
                    float blend=RaceSim.clamp((75-gap)/45,0,1);
                    target+=(c.id<nearest?-2.7f:2.7f)*blend;
                    if(gap<14&&Math.Abs(c.previousRenderLane-cars[nearest].previousRenderLane)>2.2f)target=c.previousRenderLane;
                }
                if(c.yielding){
                    float side=c.previousRenderLane>=track.preferredLane(c.distance)?1:-1;
                    target=track.preferredLane(c.distance)+side*3.15f;
                }
                target=track.ClampLane(c.distance,target);
                if(track.HasKerbAtlas&&previousOnTrack[c.id]&&!previousInPit[c.id]){
                    float reference=nearest>=0&&gap<25?0:track.preferredLane(c.renderDistance)-track.preferredLane(c.previousRenderDistance);
                    float shifted=c.previousRenderLane+reference;
                    float delta=target-shifted;
                    c.renderLane=track.ClampLane(c.distance,shifted+RaceSim.clamp(delta*.78f*Step,-3.4f*Step,3.4f*Step));
                }else{
                    float delta=target-c.previousRenderLane;float demand=RaceSim.clamp(delta*.65f,-2.2f,2.2f);
                    float v=c.previousRenderLaneVelocity+RaceSim.clamp(demand-c.previousRenderLaneVelocity,-1.25f*Step,1.25f*Step);
                    c.renderLane=c.previousRenderLane+(delta*v>=0&&Math.Abs(v*Step)>Math.Abs(delta)?delta:v*Step);
                }
            }
            foreach(var c in cars)c.renderLaneVelocity=c.OnTrack?(c.renderLane-c.previousRenderLane)/Step:0;
            if(Remaining==0&&cars.All(c=>!c.OnTrack&&c.phase!=Phase.Garage))Finished=true;
        }
    }
}
}
