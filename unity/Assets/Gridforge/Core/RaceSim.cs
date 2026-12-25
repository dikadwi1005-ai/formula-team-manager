using System;
using System.Collections.Generic;
using System.Linq;
namespace Gridforge.Core {
public sealed class RaceSim {
    public static readonly string[] TYRES={"Soft","Medium","Hard","Intermediate","Wet"};
    public static readonly string[] TYRE_LETTERS={"S","M","H","I","W"};
    public static readonly string[] TYRE_COLORS={"ff565a","f7cc4c","e5eaf1","4dce94","4b91f4"};
    public static readonly string[] PACE={"SAVE","LIGHT","NORM","PUSH","MAX"}, FUEL={"SAVE","BAL","PUSH"}, ENERGY={"CHG","BAL","BOOST"};
    public static readonly int PLAYER1=6,PLAYER2=7;
    public sealed class Car {
        public readonly int id;
        public float d,prevD,lane,prevLane,speed,wear=100,temp=83,fuel,energy=80,quality,skill,aggression,lapStart,last,best,finish,wing,spin,steer,laneLock,targetLane,stopTime,sectorStart;
        public float routeLaneVelocity,laneVelocity,prevLaneVelocity,prevSpin,prevWing,prevSteer,prevSpeed;
        public float gapAhead=999, gapLeader, interval, pitDuration,startFuel,confidence=.72f,condition=100,pitCrewFactor=1,coolingBonus=0;public int fault=0;
        public int attackMode=1,defendMode=1;public bool avoidKerbs=false,cleanAir=false;
        public readonly int[] tyreStock={4,3,2,4,3};
        public readonly float[] lapTimes=new float[100],lapWear=new float[100],lapFuel=new float[100];
        public bool straight,boost,battle,followReference=true;
        public bool replaceFrontWing=true;
        public string lastEngineer="";public float nextEngineer,nextStrategy;
        public int incident; // 1 lockup, 2 run wide, 3 spin, 4 contact, 5 barrier approach
        public bool wallImpact;public float incidentEntrySpeed;
        public float frontWingDamage,bodyDamage,rearWingDamage,damageSide,damageStation,damageLane; public int impactSerial,debrisPieces; public bool wingReplaced;
        public bool restartGridCrossing,invalidRestartLap; public bool redPresentation; public float redD,prevRedD,redLane,prevRedLane,redSpeed,prevRedSpeed;
        public float incidentStart,incidentDuration,incidentLane,incidentTarget,lockup,prevLockup,incidentYaw,prevIncidentYaw,damage;
        public float hazardUntil;public bool cooldownDone,retired;public float graining,blistering,flatSpot;public float dirtyAir,penaltySeconds,pitSpeedTime,pitErrorSeconds;public int trackLimits,lastLimitLap=-1;public bool pitSpeedPenalized,blueFlag,punctured;public int blueFor=-1;public float lapVariation,development;public TeamRaceProfile teamProfile;
        public int gridPosition;public int tyre,nextTyre,pace=2,fuelMode=1,energyMode=1,pit,stops,lap,sector;
        public readonly float[] sectors=new float[3],sectorBest=new float[3];
        public readonly bool[] sectorImproved=new bool[3];
        public readonly int[] stintTyres=new int[16],stintLap=new int[16];
        public int stints=1;
        public Car(int i){id=i;}
    }
    public readonly Track track;
    public readonly RaceControl control;public readonly RaceDynamics dynamics;
    public readonly TransponderClock transponders;
    public readonly SeasonRoster roster;
    public readonly Car[] cars;
    public readonly int[] order;
    private readonly long raceSeed;private readonly float[] pos,lane,vel,referenceLane,motionCurve,pitQueue;private readonly int[] priorPit;
    public long Seed=>raceSeed;
    private static readonly float[] WEAR_RATE={4.3f,3.1f,2.15f,3.5f,2.7f}, TYRE_FACTOR={1.023f,1f,.981f,.94f,.89f};
    private readonly JavaRandom random;
    public readonly int laps;
    public readonly bool changingWeather;
    public readonly float fuelPerLap;
    public float time,presentationTime,wetness,trackTemp=34,weatherETA;
    public int finished,passes,boostUses;public int aeroSession=-1;
    public bool complete;
    public string radio="Grid ready / all systems nominal";
    public int radioVersion;
    public RaceSim(Track t,int lapCount,int compound1,int compound2,bool weather,long seed,SeasonRoster roster){
        this.roster=roster ?? throw new ArgumentNullException(nameof(roster));int n=roster.carCount();cars=new Car[n];order=new int[n];pos=new float[n];lane=new float[n];vel=new float[n];referenceLane=new float[n];motionCurve=new float[n];pitQueue=new float[n];priorPit=new int[n];
        raceSeed=seed;track=t;transponders=new TransponderClock(n,t.length);laps=lapCount;changingWeather=weather;random=new JavaRandom(seed);control=new RaceControl(lapCount,seed);dynamics=new RaceDynamics(t,seed);weatherETA=laps*.38f;
        fuelPerLap=t.length/1000f*.53f;
        for(int i=0;i<cars.Length;i++){
            Car c=cars[i]=new Car(i);order[i]=i;c.gridPosition=i+1;
            c.d=c.prevD=t.GridDistance(roster.tuning,i);c.lane=c.prevLane=t.GridLane(roster.tuning,i);
            c.teamProfile=TeamRaceProfile.For(roster.sourceTeamIndex(i/2));c.quality=roster.slotTeam(i/2).strength+random.nextFloat()*.009f;c.skill=.88f+random.nextFloat()*.22f;c.aggression=random.nextFloat();
            c.tyre=i==roster.playerSlot(0)?compound1:i==roster.playerSlot(1)?compound2:i%5==0?0:i%7==0?2:1;c.nextTyre=1;
            c.fuel=laps*fuelPerLap*1.055f+1.4f;c.startFuel=c.fuel;c.stintTyres[0]=c.tyre;c.tyreStock[c.tyre]--;
        }
        control.log(this,-1,"GRID","Grid formed. Awaiting race start.");
    }
    public static bool player(int i){return i==PLAYER1||i==PLAYER2;}
    public bool isPlayer(int i){return roster.isPlayer(i);}
    public string driverName(int i){return roster.slotDriver(i).name;}
    public int rank(int i){if(i<0||i>=cars.Length)throw new ArgumentException("Invalid car");for(int j=0;j<order.Length;j++)if(order[j]==i)return j+1;throw new InvalidOperationException("Car not on grid");}
    public float leaderLap(){return Math.Max(0,cars[order[0]].d/track.length);}
    public float rate(int tyre){return WEAR_RATE[tyre]*Math.Max(.78f,track.length/5000)*dynamics.WearScale;}
    public float estimatedLife(Car c){return Math.Max(0,(c.wear-30)/rate(c.tyre)/(1+(c.pace-2)*.12f));}
    public float pitLoss(){return Math.Max(control.flag==RaceControl.VSC||control.flag==RaceControl.SAFETY_CAR?6:12,track.PitTransitSeconds(0,track.pitSpan)-track.pitSpan/(control.flag==RaceControl.VSC?35.34f:57)+3);}
    public float fuelDelta(Car c){return c.fuel/fuelPerLap-Math.Max(0,laps-c.d/track.length);}
    public void callPit(int id){Car c=cars[id];if(!isPlayer(id)||c.finish>0||c.pit>=2)return;if(c.pit==0&&c.tyreStock[c.nextTyre]<=0){message(driverName(id)+" / no fresh "+TYRES[c.nextTyre]+" sets available");return;}c.pit=c.pit==1?0:1;message(driverName(id)+(c.pit==1?" / BOX THIS LAP - "+TYRES[c.nextTyre]:" / pit call cancelled"));}
    public void SetDriverCommand(int id,int mode,int value){
        if(id<0||id>=cars.Length||!isPlayer(id)||cars[id].finish>0)return;
        var c=cars[id];string label;
        switch(mode){
            case 0: if(value<0||value>=PACE.Length||c.pace==value)return;c.pace=value;label="Pace: "+new[]{"conserve","light","standard","push","attack"}[value];break;
            case 1: if(value<0||value>=ENERGY.Length||c.energyMode==value)return;c.energyMode=value;label="ERS: "+new[]{"harvest","neutral","deploy"}[value];break;
            case 2: if(value<0||value>=FUEL.Length||c.fuelMode==value)return;c.fuelMode=value;label="Fuel: "+new[]{"conserve","balanced","push"}[value];break;
            case 3: if(value<0||value>=TYRES.Length||c.nextTyre==value||c.pit>=2||c.tyreStock[value]<=0)return;c.nextTyre=value;label="Next tyres: "+TYRES[value];break;
            default:return;
        }
        string reply=mode==0?(value>=3?"Copy. Pushing now.":"Understood. Managing the tyres."):mode==1?(value==2?"Copy. Deploying on the straight.":"Understood. Managing the battery."):mode==2?(value==0?"Copy. Lifting and coasting.":"Understood. Fuel mode set."):"Copy. Ready for the next set.";
        message(driverName(id)+" / ENGINEER: "+label+" — DRIVER: "+reply);
    }
    private void message(string s){radio=s;radioVersion++;}
    public void Retire(Car c,string reason){if(c==null||c.finish>0)return;c.retired=true;c.finish=Math.Max(.001f,time);c.cooldownDone=false;c.speed=0;c.boost=false;c.wing=0;finished++;control.log(this,c.id,"DNF",driverName(c.id)+" / "+reason);control.MechanicalRecovery(this,c);if(isPlayer(c.id))message(driverName(c.id)+" / RETIRED: "+reason);}
    public static float clamp(float x,float lo,float hi){return Math.Max(lo,Math.Min(hi,x));}
    private static float move(float x,float target,float amount){return x+clamp(target-x,-amount,amount);}
    // Predict nearest corridor occupancy from the same pre-tick snapshots for every driver.
    private float alignedLane(Car c,int other){
        return lane[other]+(track.racingLine!=null?referenceLane[c.id]-referenceLane[other]:0);
    }
    private bool corridorClear(Car c,float choice,RacingLineTuning cfg){
        foreach(Car o in cars){
            if(o.id==c.id||o.pit>=2||o.finish>0)continue;
            float rel=track.wrap(pos[o.id]-pos[c.id]+track.length*.5f)-track.length*.5f;
            float predicted=rel+(vel[o.id]-vel[c.id])*cfg.passHorizon;
            if(Math.Min(rel,predicted)>cfg.clearanceFront||Math.Max(rel,predicted)<-cfg.clearanceRear)continue;
            if(Math.Abs(alignedLane(c,o.id)-choice)<cfg.laneClearance)return false;
        }
        return true;
    }
    private bool tryPass(Car c,int ahead,float preferred,float limit,RacingLineTuning cfg,out float choice){
        float a=alignedLane(c,ahead);float left=a-cfg.passSeparation,right=a+cfg.passSeparation;
        bool l=left>=-limit&&corridorClear(c,left,cfg),r=right<=limit&&corridorClear(c,right,cfg);
        if(!l&&!r){choice=preferred;return false;}
        choice=l&&(!r||Math.Abs(left-preferred)<Math.Abs(right-preferred))?left:right;
        return true;
    }
    private float advanceLane(Car c,float desired,float dt,RacingLineTuning cfg){
        if(c.pit>=2){float p=move(c.lane,desired,dt*5);c.laneVelocity=(p-c.lane)/dt;return p;}
        float delta=desired-c.lane;float target=clamp(delta/cfg.laneResponse,-cfg.laneRate,cfg.laneRate);
        c.laneVelocity=move(c.laneVelocity,target,dt*cfg.laneAcceleration);
        float step=c.laneVelocity*dt;
        if(delta*step>=0&&Math.Abs(step)>=Math.Abs(delta)){c.laneVelocity=0;return desired;}
        return c.lane+step;
    }
    private static int compare(Car x,Car y){
        if(x.retired!=y.retired)return x.retired?1:-1;if(x.retired&&y.retired)return y.d.CompareTo(x.d);if(x.finish>0&&y.finish>0)return x.finish.CompareTo(y.finish);if(x.finish>0)return -1;if(y.finish>0)return 1;return y.d.CompareTo(x.d);
    }
    public void tick(float dt){
        if(!JavaMath.Finite(dt)||dt<=0)throw new ArgumentOutOfRangeException(nameof(dt));
        if(complete)return;
        if(control.SuspensionTick(this,dt)){
            foreach(var c in cars){c.prevD=c.d;c.prevLane=c.lane;c.prevSpin=c.spin;c.prevSpeed=c.speed=0;c.prevSteer=c.steer;c.prevWing=c.wing=0;c.prevLaneVelocity=c.laneVelocity=0;c.routeLaneVelocity=0;c.boost=false;}
            return;
        }
        time+=dt;
        if(time-dt<3&&time>=3&&control.flag==RaceControl.GREEN)control.log(this,-1,"START","Race started - green flag");
        float ll=leaderLap();
        float wetTarget=changingWeather?clamp((ll-weatherETA)*.55f,0,.85f)*clamp((laps*.8f-ll)*.7f,0,1):0;
        wetness=move(wetness,wetTarget,dt*.0018f*(wetness>wetTarget?dynamics.Profile.drainage:1));dynamics.AdvanceSurface(dt,cars.Length-finished,wetness);trackTemp=34-wetness*12;control.update(this,dt);
        int prevLeader=order[0];
        var line=track.racingLine;var cfg=line?.tuning;
        foreach(Car c in cars){priorPit[c.id]=c.pit;pitQueue[c.id]=0;referenceLane[c.id]=track.racingLine!=null?track.preferredLane(c.d):0;pos[c.id]=c.prevD=c.d;lane[c.id]=c.prevLane=c.lane;vel[c.id]=c.prevSpeed=c.speed;c.prevLaneVelocity=c.laneVelocity;c.prevSpin=c.spin;c.prevWing=c.wing;c.prevSteer=c.steer;c.prevLockup=c.lockup;c.prevIncidentYaw=c.incidentYaw;}
        foreach(Car c in cars){
            if(c.finish>0){
                if(c.retired){if(time-c.finish>15)c.cooldownDone=true;continue;}
                if(!c.retired&&c.lap>=laps&&!c.cooldownDone){
                    float ds=track.wrap(c.d-track.pitEntry);
                    if(c.pit<2&&c.d>laps*track.length+track.length*.75f&&ds<12)c.pit=2;
                    float targetSpeed=c.pit>=2?21:Math.Min(42f,track.speed(c.d)*.72f);
                    c.speed=move(c.speed,targetSpeed,dt*8);
                    c.d+=c.speed*dt;
                    float aim=c.pit>=2?track.pitOffset(c.d):track.ClampLane(c.d,track.preferredLane(c.d)-1.2f);
                    c.lane=move(c.lane,aim,dt*4.0f);c.wing=move(c.wing,0,dt*4);c.boost=false;
                    if(c.pit>=2&&track.wrap(c.d-track.pitEntry)>=track.PitBox(roster.tuning,c.id/2,roster.teamCount()))c.cooldownDone=true;
                }
                continue;
            }
            int i=c.id;float p=track.wrap(c.d),gap=track.length,rear=track.length;int ahead=-1,behind=-1;
            foreach(Car o in cars){if(o.id==i||o.pit>=2||o.finish>0||c.pit>=2)continue;float f=track.wrap(pos[o.id]-pos[i]);if(f>.01f&&f<gap){gap=f;ahead=o.id;}float b=track.wrap(pos[i]-pos[o.id]);if(b>.01f&&b<rear){rear=b;behind=o.id;}}
            c.gapAhead=gap/Math.Max(18,c.speed); c.battle=gap<24;c.dirtyAir=ahead<0?0:RaceDynamics.Wake(c.gapAhead,alignedLane(c,ahead)-c.lane,Math.Min(1,Math.Abs(track.routeCurvature(c.d))/.013f),dynamics.DirtyAir);
            c.blueFlag=c.pit<2&&behind>=0&&RaceDynamics.BlueFlag(pos[i],pos[behind],rear,track.length);
            if(c.blueFlag&&c.blueFor!=behind){c.blueFor=behind;control.log(this,i,"BLUE FLAG",driverName(i)+" / yield to "+driverName(behind));if(isPlayer(i))message(driverName(i)+" / blue flag - let faster car pass");}
            else if(!c.blueFlag)c.blueFor=-1;
            c.lapVariation=TeamRaceProfile.LapVariation(raceSeed,i,c.lap,c.skill);
            float remaining=Math.Max(0,laps-c.d/track.length), pp=track.wrap(p-track.pitEntry);
            if(!isPlayer(i)){
                c.attackMode=!c.blueFlag&&gap<25?2:1;c.defendMode=!c.blueFlag&&rear<15?2:1;c.pace=c.temp>105||c.wear<29?1:remaining<2||gap<25?3:2;
                c.fuelMode=fuelDelta(c)<.15f?0:remaining<2?2:1;c.energyMode=c.energy<22?0:gap<60||remaining<1?2:1;
                if(c.pit==0&&c.lap>0&&remaining>1.05f&&time>=c.nextStrategy){
                    c.nextStrategy=time+1+(i%4)*.1f;
                    float predicted=c.wear-rate(c.tyre)*(1-p/track.length);
                    bool mismatch=(wetness>.28&&c.tyre<3)||(wetness<.10&&c.tyre>=3)||(wetness>.74&&c.tyre==3);
                    bool mandatory=wetness<.10f&&!RaceStrategy.UsedAlternative(c)&&remaining<2.8f;
                    int bestTyre=RaceStrategy.BestAvailable(this,c,remaining,mandatory);
                    bool worthwhile=bestTyre>=0&&RaceStrategy.PitGain(this,c,bestTyre,remaining)>1.5f;
                    bool undercut=ahead>=0&&gap<90&&cars[ahead].wear>c.wear+7&&predicted<52&&remaining>3&&bestTyre>=0&&RaceStrategy.PitGain(this,c,bestTyre,remaining)>-2;
                    if(bestTyre>=0&&(c.fault>0||c.punctured||CrashDamage.NeedsWing(c)||mismatch||predicted<29||worthwhile||undercut||mandatory)){c.pit=1;c.nextTyre=bestTyre;}
                }
            }else if(time>=c.nextEngineer&&c.pit==0){
                c.nextEngineer=time+8;string advice=RaceStrategy.Engineer(this,c);
                if(advice!=null&&advice!=c.lastEngineer)message(driverName(i)+" / ENGINEER: "+advice);
                c.lastEngineer=advice;
            }
            if(c.pit==1&&c.incident==0&&c.d>0&&pp<Math.Max(12,c.speed*dt+1)){c.pit=2;c.pitSpeedTime=0;c.pitSpeedPenalized=false;control.log(this,i,"PIT IN",driverName(i)+" enters pit lane");if(isPlayer(i))message(driverName(i)+" / entering pit lane");}
            float curve=track.speed(c.d);
            // Off-line drivers have less room to open the steering; a modest curvature-dependent
            // penalty keeps attacks/defence from using the optimal line speed at full lock.
            if(track.racingLine!=null&&c.pit<2){
                float deviation=Math.Abs(c.lane-referenceLane[c.id]);
                float bend=Math.Min(1,Math.Abs(track.routeCurvature(c.d))/.018f);
                curve*=1-Math.Min(.13f,deviation*.013f)*bend;
            }
            bool restricted=control.restricted(this,c)&&c.pit<2;
            float demand=time>3?CarVisualRules.AeroDemand(track,c.d,c.speed,wetness,c.pit>=2,restricted):0;
            c.wing=CarVisualRules.AdvanceAero(c.wing,demand,dt);
            bool aero=demand>.75f;
            bool boost=c.pit<2&&c.energyMode==2&&c.energy>2&&aero;
            var mechanical=RaceDynamics.Fault(c.fault);if(mechanical!=null&&mechanical.energyLoss>.45f)boost=false;
            if(boost&&!c.boost)boostUses++;c.straight=aero;c.boost=boost;
            float thermal=1-Math.Max(0,Math.Abs(c.temp-91)-11)*.0028f;
            float tyreFactor=TYRE_FACTOR[c.tyre];
            float waterGrip=c.tyre<3?1-wetness*.51f:c.tyre==3?1-Math.Abs(wetness-.42f)*.21f:1-Math.Abs(wetness-.85f)*.24f;
            float wearFactor=1-Math.Max(0,52-c.wear)*.0047f-Math.Max(0,18-c.wear)*.009f;
            float target=curve*c.quality*tyreFactor*thermal*wearFactor*waterGrip*(.952f+c.pace*.024f)*(1+.008f*(c.fuelMode-1));
            target*=1+Math.Min(c.wing,demand)*.031f+(boost?.032f:0)+(gap<60?(1-gap/60)*.028f:0);
            target*=dynamics.Grip(c,wetness)*(1-c.dirtyAir*.026f*dynamics.Profile.cornerSensitivity);
            target*=1+(c.attackMode-1)*.007f+(c.defendMode-1)*.003f-(c.avoidKerbs?.006f:0)-(c.cleanAir&&gap<18?.016f:0);
            target*=(.995f+.005f*c.confidence)*(.9f+.1f*c.condition/100);if(c.fault>0){var fault=RaceDynamics.Fault(c.fault);if(fault!=null)target*=1-fault.speedLoss*(c.pace<=1?.72f:1);}
            target*=1+(c.skill-1)*.11f;
            target*=c.teamProfile.SpeedFactor(Math.Min(1,Math.Abs(track.routeCurvature(c.d))/.014f),c.lapVariation,c.development);
            target*=1-Math.Min(.026f,c.fuel*.00022f)*Math.Min(1,Math.Abs(track.routeCurvature(c.d))/.015f);
            target*=1-c.damage*.13f-c.frontWingDamage*.095f-c.rearWingDamage*.06f;
            if(restricted)target=Math.Min(target,control.SpeedCap(curve));
            if(c.fuel<.03f)target*=.48f;
            if(c.punctured&&c.pit<2)target=Math.Min(target,24f);
            float maxLane=line!=null?line.laneLimit:track.width*.5f-1.3f;
            bool packed=false;
            if(track.racingLine!=null&&c.pit<2)foreach(var other in cars){
                if(other.id==i||other.pit>=2||other.finish>0)continue;
                float rel=TrafficClearance.SignedGap(track,c.d,pos[other.id]);
                // When racing two-abreast, the track-wide preferred line is not a
                // valid target for both drivers. Keep an independent lane through the bend.
                if(Math.Abs(rel)<16&&Math.Abs(lane[other.id]-c.lane)<5.1f){packed=true;break;}
            }
            // Two drivers legitimately on different radii cannot both use the
            // same apex target or identical corner speed. Apply a mild radius-based
            // adjustment only during an adjacent battle; reservation still has priority.
            if(packed&&!restricted)target*=EngineTone.CornerSpeedScale(-track.routeCurvature(c.d),c.lane,track.preferredLane(c.d));
            bool feedForward=track.racingLine!=null&&c.pit<2&&time>=3&&!packed;
            float desired=packed?c.lane:track.preferredLane(c.d);
            c.laneLock=Math.Max(0,c.laneLock-dt);
            if(c.laneLock>0){desired=c.targetLane;if(cfg!=null&&c.pit<2&&!corridorClear(c,desired,cfg)){c.laneLock=0;desired=c.lane;}}
            if(!restricted&&ahead>=0&&c.laneLock==0&&(cfg==null||curve>=cfg.passMinSpeed)&&gap<Math.Max(22,c.speed*.66f)&&target>vel[ahead]+(c.attackMode==0?2.0f:c.attackMode==2?.05f:.25f)&&time>3.0&&!(c.cleanAir&&gap<16)){
                float choice;bool clear;
                if(cfg!=null)clear=tryPass(c,ahead,desired,maxLane,cfg,out choice);
                else {
                    choice=lane[ahead]>=0?-Math.Min(3.2f,maxLane):Math.Min(3.2f,maxLane);clear=true;
                    foreach(Car o in cars)if(o.id!=i&&o.pit<2&&Math.Abs(track.wrap(pos[o.id]-pos[i]+track.length/2)-track.length/2)<9&&Math.Abs(lane[o.id]-choice)<2.2f)clear=false;
                }
                if(clear){c.laneLock=3.1f+c.aggression*1.4f;c.targetLane=desired=choice;}
            }else if(!packed&&behind>=0&&rear>6.5f&&rear<22&&c.defendMode==2&&c.aggression>.55&&c.laneLock==0&&curve>70&&vel[behind]>c.speed+.2f){
                // One committed defensive move; leave racing room if a car is already alongside.
                float cover=track.ClampLane(c.d,desired+clamp(alignedLane(c,behind)-desired,-2.6f,2.6f));
                if(cfg==null||corridorClear(c,cover,cfg)){desired=cover;c.targetLane=cover;c.laneLock=2.4f;}
            }
            if(c.blueFlag&&!restricted&&c.pit<2&&time>3&&behind>=0&&c.incident==0){
                float baseLane=track.preferredLane(c.d),side=c.lane>=alignedLane(c,behind)?1:-1;
                float yield=track.ClampLane(c.d,baseLane+side*3.1f);
                if(cfg==null||corridorClear(c,yield,cfg)){desired=yield;c.laneLock=0;}
                if(rear<40&&Math.Abs(c.lane-alignedLane(c,behind))>1.6f)target*=.965f;
            }
            // Actively steer around slow/incident cars ahead so AI never stalls behind a hazard.
            if(c.pit<2&&c.incident==0&&time>3.5f){
                foreach(Car o in cars){
                    if(o.id==i||o.pit>=2||o.finish>0)continue;
                    if(o.incident==0&&vel[o.id]>=10f)continue;
                    float fwd=track.wrap(pos[o.id]-pos[i]);
                    if(fwd>0.5f&&fwd<34f&&Math.Abs(c.lane-alignedLane(c,o.id))<2.4f){
                        float avoidSide=alignedLane(c,o.id)>=0?-1f:1f;
                        desired=track.ClampLane(c.d,alignedLane(c,o.id)+avoidSide*3.2f);
                        c.laneLock=0;
                        break;
                    }
                }
            }
            desired=track.ClampLane(c.d,desired);
            if(time<3||restricted){desired=c.lane;c.laneLock=0;if(c.incident==0)c.laneVelocity=c.routeLaneVelocity=0;}
            // A scored incident drives the same bounded car state as normal racing.
            bool incidentActive=c.incident!=0&&c.pit<2;
            if(incidentActive){
                float age=time-c.incidentStart,u=clamp(age/Math.Max(.1f,c.incidentDuration),0,1);
                bool severe=c.incident>=3;
                float enter=Track.Smooth01(u*(c.incident==5?4.8f:3.4f)),recover=Track.Smooth01((u-.50f)*2);
                float aim=VehicleMotion.Lerp(c.incidentLane,c.incidentTarget,enter);
                desired=VehicleMotion.Lerp(aim,track.preferredLane(c.d),recover);
                c.lockup=c.incident==1||c.incident==2?Track.Smooth01(u*14)*(1-Track.Smooth01((u-.22f)*4)):0;
                c.incidentYaw=(c.incident==5?29:c.incident==3?42:c.incident==4?15:4)*Math.Sign(c.incidentTarget-c.incidentLane)*enter*(1-recover);
                float low=severe?8.5f:c.incident==2?15:20;
                float recoverSpeed=VehicleMotion.Lerp(low,Math.Min(curve,44),recover);
                target=Math.Min(target,recoverSpeed);feedForward=false;c.laneLock=0;c.boost=false;c.wing=move(c.wing,0,dt*5);
                if(u>=1&&Math.Abs(c.lane)<=track.LaneLimit(c.d,c.lane)+.2f){
                    if(c.incident==2&&c.lastLimitLap!=c.lap){c.lastLimitLap=c.lap;c.trackLimits++;
                        if(c.trackLimits%3==0){c.penaltySeconds+=5;control.log(this,i,"PENALTY",driverName(i)+" / +5s repeated track limits");}
                        else control.log(this,i,"TRACK LIMITS",driverName(i)+" / track limits warning "+c.trackLimits);
                    }
                    c.incident=0;c.lockup=0;c.incidentYaw=0;
                }
            }else{c.lockup=0;c.incidentYaw=0;}
            c.followReference=feedForward;
            if(c.pit==1)target=Math.Min(target,track.PitApproachSpeed(c.d));
            if(c.pit>=2){
                desired=track.pitOffset(c.d);target=Math.Min(target,track.PitSpeedAtOffset(pp));
                float garage=track.PitBox(roster.tuning,i/2,roster.teamCount());
                desired=track.PitServiceLane(c.d,garage);
                if(c.pit==2){
                    float remainingBox=Math.Max(0,garage-pp);
                    target=Math.Min(target,(float)Math.Sqrt(2*9.5f*remainingBox));
                    // Commit team-box ownership from the same pre-tick snapshot. Queue
                    // before the service lane branches, not beside a car already parked.
                    int mateId=i^1;float matePP=track.wrap(pos[mateId]-track.pitEntry);
                    bool owner=priorPit[mateId]==3||(priorPit[mateId]==4&&matePP<garage+8f)||
                        (priorPit[mateId]==2&&matePP>=pp-.04f&&matePP<garage+1f&&(matePP>pp+.04f||mateId<i));
                    if(owner){
                        pitQueue[i]=10f;
                        target=Math.Min(target,(float)Math.Sqrt(2*9.5f*Math.Max(0,remainingBox-pitQueue[i])));
                        desired=track.pitOffset(c.d);
                    }
                    if(pp>=garage-.18f&&!owner&&Math.Abs(c.lane-desired)<.45f){
                        c.d+=garage-pp;c.pit=3;c.speed=0;
                        c.pitErrorSeconds=dynamics.PitError(c.pitCrewFactor);
                        c.wingReplaced=false;c.stopTime=(2.35f+random.nextFloat()*.86f)*c.pitCrewFactor+(RaceDynamics.Fault(c.fault)?.serviceTime??0)+CrashDamage.RepairSeconds(c)+c.pitErrorSeconds+c.penaltySeconds;c.pitDuration=c.stopTime;
                        if(c.pitErrorSeconds>0)control.log(this,i,"PIT ERROR",driverName(i)+" / slow wheel change");
                        if(c.penaltySeconds>0){control.log(this,i,"PENALTY SERVED",driverName(i)+" time penalty served at pit stop");c.penaltySeconds=0;}
                    }
                }
                if(c.pit==3){target=0;c.speed=0;c.stopTime-=dt;if(c.stopTime<=0){
                    c.pit=4;if(c.damage>.01f||c.frontWingDamage>.01f||c.bodyDamage>.01f||c.rearWingDamage>.01f){CrashDamage.Repair(c);if(c.wingReplaced)control.log(this,i,"REPAIR",driverName(i)+" replaced front wing; structural damage remains");}if(c.fault>0){var fault=RaceDynamics.Fault(c.fault);c.fault=0;control.log(this,i,"REPAIR",driverName(i)+" serviced "+(fault?.name??"component"));}c.tyre=c.nextTyre;if(c.tyreStock[c.tyre]>0)c.tyreStock[c.tyre]--;c.wear=100;c.temp=77;c.graining=c.blistering=c.flatSpot=0;c.punctured=false;c.stops++;
                    if(c.stints<16){c.stintLap[c.stints]=c.lap;c.stintTyres[c.stints++]=c.tyre;}
                    control.log(this,i,"PIT STOP",driverName(i)+" fitted "+TYRES[c.tyre]+" in "+c.pitDuration.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)+"s");
                    if(isPlayer(i))message(driverName(i)+" / "+TYRES[c.tyre]+" fitted - "+c.pitDuration.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)+"s");
                }}
                if(c.pit==4&&pp>=track.pitSpan&&pp<track.pitSpan+45)c.pit=0;
            }
            float nextLane;
            if(cfg==null){
                nextLane=move(c.lane,desired,dt*(c.pit>=2?5:2.6f));
                if(ahead>=0&&c.pit<2&&cars[ahead].incident==0&&vel[ahead]>=9f&&Math.Abs(nextLane-lane[ahead])<1.97f&&gap<Math.Max(13,c.speed*.32f))target=Math.Min(target,Math.Max(10f,vel[ahead]+(gap-6)*1.0f));
                if(c.avoidKerbs)nextLane=clamp(nextLane,-maxLane*.75f,maxLane*.75f);
            }else{
                if(c.avoidKerbs&&c.pit<2)desired=clamp(desired,-maxLane*.75f,maxLane*.75f);
                // Stay committed alongside another car instead of steering through its cockpit.
                if(c.pit<2&&Math.Abs(desired-c.lane)>.05f&&!corridorClear(c,desired,cfg)){desired=c.lane;c.laneVelocity=0;}
                // Servo only the residual to the reference. Steep entry/apex/exit shifts
                // are travelled along the line, not treated as independent lane changes.
                if(feedForward)c.laneVelocity=clamp(c.laneVelocity-c.routeLaneVelocity,-cfg.laneRate,cfg.laneRate);
                nextLane=advanceLane(c,desired,dt,cfg);
                if(c.pit<2){
                    if(!incidentActive&&Math.Abs(c.lane)<=track.LaneLimit(c.d,c.lane)+.001f){nextLane=track.ClampLane(c.d,nextLane);}
                    foreach(Car o in cars){
                        if(o.id==i||o.pit>=2||o.finish>0)continue;
                        float f=track.wrap(pos[o.id]-pos[i]);float rel=f>track.length*.5f?f-track.length:f;
                        if(Math.Abs(rel)<cfg.carGap&&Math.Abs(nextLane-alignedLane(c,o.id))<cfg.laneClearance&&Math.Abs(c.lane-alignedLane(c,o.id))>=cfg.laneClearance){nextLane=c.lane;c.laneVelocity=0;}
                        if(o.incident==0&&vel[o.id]>=9f&&f>0&&f<Math.Max(13,c.speed*.32f)&&Math.Min(Math.Abs(nextLane-alignedLane(c,o.id)),Math.Abs(c.lane-alignedLane(c,o.id)))<cfg.laneClearance)
                            target=Math.Min(target,Math.Max(10f,vel[o.id]+(f-(track.racingLine!=null?TrafficClearance.StationGap(track,c.d,c.lane):cfg.carGap))));
                    }
                }
            }
            if(cfg!=null&&c.pit<2){
                foreach(var o in cars){
                    if(o.id==i||o.pit>=2||o.finish>0||o.incident!=0||vel[o.id]<9f)continue;
                    float forward=track.wrap(pos[o.id]-pos[i]);
                    if(forward<=.01f||forward>90||Math.Min(Math.Abs(nextLane-alignedLane(c,o.id)),Math.Abs(c.lane-alignedLane(c,o.id)))>=cfg.laneClearance)continue;
                    float physicalGap=track.racingLine!=null?TrafficClearance.StationGap(track,c.d,c.lane):cfg.carGap;float room=Math.Max(0,forward-physicalGap);float allowed=(float)Math.Sqrt(vel[o.id]*vel[o.id]+2*13f*room);
                    target=Math.Min(target,Math.Max(10f,allowed));
                }
            }
            if(restricted&&ahead>=0&&gap<25&&cars[ahead].incident==0&&vel[ahead]>4f)target=Math.Min(target,Math.Max(6f,vel[ahead]+(gap-7)*.28f));
            if(control.flag==RaceControl.SAFETY_CAR&&c.pit<2){
                target=control.Safety.HeadwayLimit(this,c,target);
                if(ahead>=0&&gap<60&&cars[ahead].incident==0&&vel[ahead]>4f)target=Math.Min(target,Math.Max(6f,vel[ahead]+(gap-11)*.50f));
            }
            if(!restricted&&control.flag!=RaceControl.RED&&control.flag!=RaceControl.SAFETY_CAR&&c.pit<2&&c.finish==0&&!incidentActive&&time>4f)
                target=Math.Max(target,Math.Min(curve,11.5f));
            if(control.flag==RaceControl.RED)target=0;
            c.speed=move(c.speed,target,dt*(target>c.speed?(time<6?9:(cfg!=null?cfg.acceleration:7.8f)):(cfg!=null?cfg.braking:19)));
            float deltaD=c.speed*dt;
            // Preserve longitudinal order under local yellow/VSC as well as SC.
            // A stopped incident car may be passed safely; active competitors may not.
            if(restricted&&ahead>=0&&gap<60&&cars[ahead].incident==0&&vel[ahead]>4f){deltaD=Math.Min(deltaD,Math.Max(0,gap-6.2f+vel[ahead]*dt));c.speed=deltaD/dt;}
            if(control.flag==RaceControl.SAFETY_CAR&&c.pit<2){
                deltaD=control.Safety.AdvanceLimit(c,deltaD);
                if(ahead>=0&&gap<60&&cars[ahead].incident==0&&vel[ahead]>4f)deltaD=Math.Min(deltaD,Math.Max(0,gap-7+vel[ahead]*dt));
                c.speed=deltaD/dt;
            }
            if(c.pit==2){float box=track.PitBox(roster.tuning,i/2,roster.teamCount());float rem=box-track.wrap(c.d-track.pitEntry);
                float queue=pitQueue[i];deltaD=Math.Min(deltaD,Math.Max(0,rem-queue));c.speed=deltaD/dt;}
            if(c.pit==3)deltaD=0;
            if(c.pit>=2&&pp>=track.pitLimitStart&&pp<=track.pitLimitEnd&&c.speed>24.2f&&!c.pitSpeedPenalized){
                c.pitSpeedTime+=dt;if(c.pitSpeedTime>.65f){c.pitSpeedPenalized=true;c.penaltySeconds+=5;control.log(this,i,"PENALTY",driverName(i)+" / +5s pit lane speeding");}
            }else c.pitSpeedTime=0;
            float oldLane=c.lane,refShift=feedForward?track.preferredLane(c.d+deltaD)-track.preferredLane(c.d):0;
            c.routeLaneVelocity=refShift/dt;
            nextLane+=refShift;
            if(feedForward){
                if(c.laneLock>0)c.targetLane=track.ClampLane(c.d+deltaD,c.targetLane+refShift);
                nextLane=track.ClampLane(c.d+deltaD,nextLane);
                if(c.avoidKerbs)nextLane=clamp(nextLane,-maxLane*.75f,maxLane*.75f);
            }
            // Reference motion is inherent in the selected geometric trajectory,
            // not an independent lane change. Bound only the residual servo motion.
            // Otherwise the old 5 m/s total budget clipped the apex on fast entries.
            nextLane=track.AuthoredSurface&&feedForward?oldLane+refShift+clamp(nextLane-oldLane-refShift,-5f*dt,5f*dt):move(oldLane,nextLane,5f*dt);
            // Impact is conditional on reaching the atlas-free, actually rendered guard rail.
            float wallLane=track.GuardRailContactLaneAt(c.d+deltaD,Math.Sign(nextLane));
            if(c.incident==5&&!c.wallImpact&&wallLane>0&&Math.Abs(nextLane)>=wallLane-.025f
               &&track.GuardRailPresent(c.d+deltaD,Math.Sign(nextLane))){
                c.wallImpact=true;nextLane=Math.Sign(nextLane)*wallLane;
                CrashDamage.Impact(c,c.incidentEntrySpeed,Math.Sign(nextLane),true,true,c.d+deltaD,nextLane);
                c.hazardUntil=Math.Max(c.hazardUntil,time+10);c.speed=Math.Min(c.speed,6.5f);deltaD=Math.Min(deltaD,c.speed*dt);
                control.log(this,i,"BARRIER",driverName(i)+" strikes the trackside barrier");
                if(c.damage>=.58f){c.lane=nextLane;c.laneVelocity=(nextLane-oldLane)/dt;c.d+=deltaD;c.incidentYaw=0;Retire(c,"barrier damage");control.DeploySafetyCar(this,"Safety car deployed for barrier recovery");continue;}
                if(c.pit==0){c.pit=1;c.nextTyre=c.tyre;}
            }
            c.lane=nextLane;c.laneVelocity=(nextLane-oldLane)/dt;
            c.d+=deltaD;
            motionCurve[i]=curve;
        }
        if(track.racingLine!=null)TrafficClearance.Reserve(track,cars,dt);
        foreach(Car c in cars){
            if(c.finish>0)continue;
            int i=c.id;float curve=motionCurve[i];bool boost=c.boost;
            c.steer=move(c.steer,VehicleMotion.Steering(track,c.d,c.lane,c.laneVelocity/Math.Max(12,c.speed),3.4f,.74f,0),dt*65);
            c.spin=VehicleMotion.SpinByTravel(c.spin,c.d-c.prevD,.367f);
            float fraction=c.speed*dt/track.length;
            c.fuel=Math.Max(0,c.fuel-fraction*fuelPerLap*(.91f+c.fuelMode*.09f)*(1+(c.pace-2)*.026f));
            c.wear=Math.Max(0,c.wear-rate(c.tyre)*fraction*(1+(c.pace-2)*.16f+(c.attackMode-1)*.06f-(c.avoidKerbs?.045f:0)+Math.Max(0,c.temp-100)*.012f+(wetness>.23&&c.tyre<3?.6f:0)));
            c.temp=move(c.temp,82+c.pace*4+trackTemp*.15f-c.coolingBonus+(c.cleanAir?-4:0)-(c.tyre>=3?5:0)-(c.pit>=2?22:0),dt*.42f);
            dynamics.UpdateTyres(c,dt,fraction,wetness,c.dirtyAir,trackTemp);
            if(!c.punctured&&c.pit<2&&RaceDynamics.TyreFailure(c.wear,c.flatSpot,c.damage)){
                c.punctured=true;c.wear=Math.Min(5,c.wear);
                control.log(this,i,"PUNCTURE",driverName(i)+" / tyre failure");
                if(isPlayer(i))message(driverName(i)+" / puncture - box for replacement tyres");
            }
            c.condition=Math.Max(65,c.condition-fraction*(.17f+Math.Max(0,c.pace-2)*.16f+Math.Max(0,c.temp-104)*.025f));
            float charge=boost?-2.45f:c.energyMode==0?.79f:curve<55?.42f:.12f;var energyFault=RaceDynamics.Fault(c.fault);if(charge>0&&energyFault!=null)charge*=1-energyFault.energyLoss;c.energy=clamp(c.energy+dt*charge,0,100);
            transponders.Record(c.id,c.prevD,c.d,time,dt);
            int newLap=(int)Math.Floor(c.d/track.length), newSector=Math.Min(2,(int)(track.wrap(c.d)/track.length*3));
            float crossing=TransponderClock.CrossingTime(c.prevD,c.d,newLap*track.length,time,dt);
            if(c.prevD<0&&c.d>=0){c.lapStart=crossing;c.sectorStart=crossing;c.sector=0;}
            if(c.restartGridCrossing&&newLap>=c.lap){c.restartGridCrossing=false;c.lapStart=c.sectorStart=TransponderClock.CrossingTime(c.prevD,c.d,c.lap*track.length,time,dt);c.sector=0;}
            if(!c.restartGridCrossing&&!c.invalidRestartLap&&newSector!=c.sector&&c.d>=0&&c.prevD>=0){float sectorCrossing=TransponderClock.CrossingTime(c.prevD,c.d,newLap*track.length+newSector*(track.length/3f),time,dt);float value=Math.Max(0,sectorCrossing-c.sectorStart);c.sectors[c.sector]=value;
                c.sectorImproved[c.sector]=value>0&&(c.sectorBest[c.sector]<=0||value<c.sectorBest[c.sector]-.001f);
                if(c.sectorImproved[c.sector])c.sectorBest[c.sector]=value;
                c.sectorStart=sectorCrossing;c.sector=newSector;}
            if(newLap>c.lap){c.lap=newLap;int faultCode=dynamics.RollFault(c,laps,cars.Length);if(faultCode>0){c.fault=faultCode;var f=RaceDynamics.Fault(faultCode);control.log(this,i,"FAULT",driverName(i)+" / "+f.name);if(isPlayer(i))message(driverName(i)+" / "+f.name);if(f.terminal){Retire(c,f.name);continue;}}c.last=c.invalidRestartLap?0:Math.Max(0,crossing-c.lapStart);c.invalidRestartLap=false;if(newLap<100){c.lapTimes[newLap]=c.last;c.lapWear[newLap]=c.wear;c.lapFuel[newLap]=c.fuel;}c.confidence=clamp(c.confidence+(c.last>0&&c.best>0&&c.last<c.best?.025f:.004f),.25f,1);if(c.last>0&&(c.best==0||c.last<c.best))c.best=c.last;c.lapStart=crossing;
                if(c.lap>=laps){c.finish=crossing+c.penaltySeconds;finished++;control.log(this,i,"FINISH",driverName(i)+" takes the chequered flag");if(isPlayer(i))message(driverName(i)+" / chequered flag");}}
        }
        // Stable insertion sort of existing boxed slots: no sort-buffer allocation.
        for(int j=1;j<order.Length;j++){int id=order[j];int k=j-1;while(k>=0&&compare(cars[id],cars[order[k]])<0){order[k+1]=order[k];k--;}order[k+1]=id;}
        Car leader=cars[order[0]];for(int r=0;r<order.Length;r++){Car c=cars[order[r]];c.gapLeader=transponders.Gap(leader.id,c.id);c.interval=r==0?0:transponders.Gap(order[r-1],c.id);}
        if(prevLeader!=order[0])passes++;control.observeLeader(this);
        complete=finished==cars.Length;
    }
}

}
