package com.gridforge.race;

import java.util.*;
import com.gridforge.race.data.*;
import com.gridforge.race.sim.GridGeometry;
public final class RaceSim {
    // 2026 opening-season factual roster, not visual assets from an existing game.
    // Sources are listed in native/README.md. Performance values remain simulated.
    public static final String[] ROSTER_TEAMS={"McLaren","Ferrari","Red Bull Racing","Mercedes","Aston Martin","Alpine","Racing Bulls","Haas","Williams","Audi","Cadillac"};
    public static final String[] ROSTER_DRIVERS={"L. Norris","O. Piastri","C. Leclerc","L. Hamilton","M. Verstappen","I. Hadjar","G. Russell","K. Antonelli","F. Alonso","L. Stroll","P. Gasly","F. Colapinto","L. Lawson","A. Lindblad","O. Bearman","E. Ocon","C. Sainz","A. Albon","N. Hulkenberg","G. Bortoleto","S. Perez","V. Bottas"};
    public static final String[] ROSTER_CODES={"MCL","FER","RBR","MER","AST","ALP","RB","HAA","WIL","AUD","CAD"};
    public static final String[] ROSTER_COLORS={"ff941f","e2423f","486abf","47d5c0","329977","dc82c2","6a91e8","d2d5d7","327dc9","aaabad","8b93a5"};
    public static final int[] ROSTER_NUMBERS={1,81,16,44,3,6,63,12,14,18,10,43,30,41,87,31,55,23,27,5,11,77};
    public static final String[] NAMES=new String[22],TEAMS=new String[11],TEAM_NAMES=new String[11],COLORS=new String[11];
    public static final int[] NUMBERS=new int[22],TEAM_SOURCE=new int[11];
    private static final float[] TEAM_STRENGTH={1.021f,1.014f,1.017f,1.02f,1.001f,.992f,.997f,.989f,1.002f,.991f,.978f};
    private static int legacySelected=3;
    static { selectTeam(3); }
    // A stable pair of simulation slots is reserved for the user's selected team.
    public static void selectTeam(int selected){
        if(selected<0||selected>=11)selected=3;
        legacySelected=selected;
        for(int i=0;i<11;i++){int src=i==3?selected:i==selected?3:i;TEAM_SOURCE[i]=src;
            TEAM_NAMES[i]=ROSTER_TEAMS[src];TEAMS[i]=ROSTER_CODES[src];COLORS[i]=ROSTER_COLORS[src];
            for(int k=0;k<2;k++){NAMES[i*2+k]=ROSTER_DRIVERS[src*2+k];NUMBERS[i*2+k]=ROSTER_NUMBERS[src*2+k];}
        }
    }
    /** Compatibility path only. Production sessions receive a JSON-loaded immutable snapshot. */
    public static SeasonRoster legacyRoster(){
        SeasonRoster.Team[] teams=new SeasonRoster.Team[ROSTER_TEAMS.length];
        for(int i=0;i<teams.length;i++){
            SeasonRoster.Driver a=new SeasonRoster.Driver("driver-"+ROSTER_DRIVERS[i*2].toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9]+","-"),ROSTER_DRIVERS[i*2],ROSTER_NUMBERS[i*2]);
            SeasonRoster.Driver b=new SeasonRoster.Driver("driver-"+ROSTER_DRIVERS[i*2+1].toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9]+","-"),ROSTER_DRIVERS[i*2+1],ROSTER_NUMBERS[i*2+1]);
            teams[i]=new SeasonRoster.Team("team-"+ROSTER_TEAMS[i].toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9]+","-"),ROSTER_TEAMS[i],ROSTER_CODES[i],ROSTER_COLORS[i],TEAM_STRENGTH[i],a,b);
        }
        return new SeasonRoster(teams,legacySelected,GridTuning.legacy());
    }
    public static final String[] TYRES={"Soft","Medium","Hard","Intermediate","Wet"};
    public static final String[] TYRE_LETTERS={"S","M","H","I","W"};
    public static final String[] TYRE_COLORS={"ff565a","f7cc4c","e5eaf1","4dce94","4b91f4"};
    public static final String[] PACE={"SAVE","LIGHT","NORM","PUSH","MAX"}, FUEL={"SAVE","BAL","PUSH"}, ENERGY={"CHG","BAL","BOOST"};
    public static final int PLAYER1=6,PLAYER2=7;
    public static final class Car {
        public final int id;
        public float d,prevD,lane,prevLane,speed,wear=100,temp=83,fuel,energy=80,quality,skill,aggression,lapStart,last,best,finish,wing,spin,steer,lock,targetLane,stopTime,sectorStart;
        public float gapAhead=999, gapLeader, interval, pitDuration,startFuel,confidence=.72f,condition=100,pitCrewFactor=1,coolingBonus=0;public int fault=0;
        public int attackMode=1,defendMode=1;public boolean avoidKerbs=false,cleanAir=false;
        public final int[] tyreStock={4,3,2,4,3};
        public final float[] lapTimes=new float[100],lapWear=new float[100],lapFuel=new float[100];
        public boolean straight,boost,battle;
        public int tyre,nextTyre,pace=2,fuelMode=1,energyMode=1,pit,stops,lap,sector;
        public final float[] sectors=new float[3];
        public final int[] stintTyres=new int[16],stintLap=new int[16];
        public int stints=1;
        Car(int i){id=i;}
    }
    public final Track track;
    public final RaceControl control;
    public final SeasonRoster roster;
    public final Car[] cars;
    public final Integer[] order;
    private final float[] pos,lane,vel;
    private static final float[] WEAR_RATE={4.3f,3.1f,2.15f,3.5f,2.7f}, TYRE_FACTOR={1.023f,1f,.981f,.94f,.89f};
    private final Random random;
    public final int laps;
    public final boolean changingWeather;
    public final float fuelPerLap;
    public float time,wetness,trackTemp=34,weatherETA;
    public int finished,passes,boostUses;
    public boolean complete;
    public String radio="Grid ready / all systems nominal";
    public int radioVersion;
    public RaceSim(Track t,int lapCount,int compound1,int compound2,boolean weather,long seed){
        this(t,lapCount,compound1,compound2,weather,seed,legacyRoster());
    }
    public RaceSim(Track t,int lapCount,int compound1,int compound2,boolean weather,long seed,SeasonRoster roster){
        this.roster=Objects.requireNonNull(roster);int n=roster.carCount();cars=new Car[n];order=new Integer[n];pos=new float[n];lane=new float[n];vel=new float[n];
        track=t;laps=lapCount;changingWeather=weather;random=new Random(seed);control=new RaceControl(lapCount,seed);weatherETA=laps*.38f;
        fuelPerLap=t.length/1000f*.53f;
        for(int i=0;i<cars.length;i++){
            Car c=cars[i]=new Car(i);order[i]=i;
            c.d=c.prevD=GridGeometry.distance(roster.tuning,i);c.lane=c.prevLane=GridGeometry.lane(roster.tuning,i);
            c.quality=roster.slotTeam(i/2).strength+random.nextFloat()*.009f;c.skill=.88f+random.nextFloat()*.22f;c.aggression=random.nextFloat();
            c.tyre=i==roster.playerSlot(0)?compound1:i==roster.playerSlot(1)?compound2:i%5==0?0:i%7==0?2:1;c.nextTyre=1;
            c.fuel=laps*fuelPerLap*1.055f+1.4f;c.startFuel=c.fuel;c.stintTyres[0]=c.tyre;c.tyreStock[c.tyre]--;
        }
        control.log(this,-1,"GRID","Grid formed. Awaiting race start.");
    }
    public static boolean player(int i){return i==PLAYER1||i==PLAYER2;}
    public boolean isPlayer(int i){return roster.isPlayer(i);}
    public String driverName(int i){return roster.slotDriver(i).name;}
    public int rank(int i){if(i<0||i>=cars.length)throw new IllegalArgumentException("Invalid car");for(int j=0;j<order.length;j++)if(order[j]==i)return j+1;throw new IllegalStateException("Car not on grid");}
    public float leaderLap(){return Math.max(0,cars[order[0]].d/track.length);}
    public float rate(int tyre){return WEAR_RATE[tyre]*Math.max(.78f,track.length/5000);}
    public float estimatedLife(Car c){return Math.max(0,(c.wear-30)/rate(c.tyre)/(1+(c.pace-2)*.12f));}
    public float pitLoss(){return Math.max(control.flag==RaceControl.VSC?6:12,track.pitSpan/22.22f-track.pitSpan/(control.flag==RaceControl.VSC?35.34f:57)+3);}
    public float fuelDelta(Car c){return c.fuel/fuelPerLap-Math.max(0,laps-c.d/track.length);}
    public void callPit(int id){Car c=cars[id];if(!isPlayer(id)||c.finish>0||c.pit>=2)return;if(c.pit==0&&c.tyreStock[c.nextTyre]<=0){message(driverName(id)+" / no fresh "+TYRES[c.nextTyre]+" sets available");return;}c.pit=c.pit==1?0:1;message(driverName(id)+(c.pit==1?" / BOX THIS LAP - "+TYRES[c.nextTyre]:" / pit call cancelled"));}
    private void message(String s){radio=s;radioVersion++;}
    public static float clamp(float x,float lo,float hi){return Math.max(lo,Math.min(hi,x));}
    private static float move(float x,float target,float amount){return x+clamp(target-x,-amount,amount);}
    private static int compare(Car x,Car y){
        if(x.finish>0&&y.finish>0)return Float.compare(x.finish,y.finish);if(x.finish>0)return -1;if(y.finish>0)return 1;return Float.compare(y.d,x.d);
    }
    public void tick(float dt){
        if(complete)return;
        time+=dt;
        if(time-dt<3&&time>=3)control.log(this,-1,"START","Race started - green flag");
        float ll=leaderLap();
        float wetTarget=changingWeather?clamp((ll-weatherETA)*.55f,0,.85f)*clamp((laps*.8f-ll)*.7f,0,1):0;
        wetness=move(wetness,wetTarget,dt*.0018f);trackTemp=34-wetness*12;control.update(this);
        int prevLeader=order[0];
        for(Car c:cars){pos[c.id]=c.prevD=c.d;lane[c.id]=c.prevLane=c.lane;vel[c.id]=c.speed;}
        for(Car c:cars){
            if(c.finish>0)continue;
            int i=c.id;float p=track.wrap(c.d),gap=track.length,rear=track.length;int ahead=-1,behind=-1;
            for(Car o:cars){if(o.id==i||o.pit>=2||o.finish>0||c.pit>=2)continue;float f=track.wrap(pos[o.id]-pos[i]);if(f>.01f&&f<gap){gap=f;ahead=o.id;}float b=track.wrap(pos[i]-pos[o.id]);if(b>.01f&&b<rear){rear=b;behind=o.id;}}
            c.gapAhead=gap/Math.max(18,c.speed); c.battle=gap<24;
            float remaining=Math.max(0,laps-c.d/track.length), pp=track.wrap(p-track.pitEntry);
            if(!isPlayer(i)){
                c.attackMode=gap<25?2:1;c.defendMode=rear<15?2:1;c.pace=c.temp>105||c.wear<29?1:remaining<2||gap<25?3:2;
                c.fuelMode=fuelDelta(c)<.15f?0:remaining<2?2:1;c.energyMode=c.energy<22?0:gap<60||remaining<1?2:1;
                if(c.pit==0&&c.lap>0&&remaining>1.05f){
                    int bestTyre=wetness>.65?4:wetness>.19?3:2;float best=Float.POSITIVE_INFINITY;
                    if(wetness<.19f)for(int k=0;k<3;k++){float end=100-rate(k)*remaining;float cost=k*.95f*remaining+Math.max(0,35-end)*.44f*remaining; if(cost<best){best=cost;bestTyre=k;}}
                    float predicted=c.wear-rate(c.tyre)*(1-p/track.length);
                    boolean mismatch=(wetness>.28&&c.tyre<3)||(wetness<.10&&c.tyre>=3)||(wetness>.74&&c.tyre==3);
                    boolean undercut=ahead>=0&&gap<90&&cars[ahead].wear>c.wear+7&&predicted<52&&remaining>3;
                    boolean newCompound=false;for(int j=1;j<c.stints;j++)if(c.stintTyres[j]!=c.stintTyres[0])newCompound=true;
                    boolean mandatory=wetness<.10f&&c.stintTyres[0]<3&&!newCompound&&remaining<2.8f;
                    if(mandatory&&bestTyre==c.tyre)bestTyre=c.tyre==2?1:2;
                    boolean worthwhile=predicted-rate(c.tyre)*remaining<24&&Math.max(0,48-predicted)*remaining*.48f>pitLoss()+best*.35f;
                    if(c.fault>0||mismatch||predicted<29||worthwhile||undercut||mandatory||(control.flag==RaceControl.VSC&&predicted<62&&remaining>3)){if(c.tyreStock[bestTyre]==0){for(int k=0;k<5;k++)if(c.tyreStock[k]>0&&(wetness>.19?k>=3:k<3)){bestTyre=k;break;}}if(c.tyreStock[bestTyre]>0){c.pit=1;c.nextTyre=bestTyre;}}
                }
            }
            if(c.pit==1&&c.d>0&&pp<Math.max(12,c.speed*dt+1)){c.pit=2;control.log(this,i,"PIT IN",driverName(i)+" enters pit lane");if(isPlayer(i))message(driverName(i)+" / entering pit lane");}
            float curve=track.speed(c.d);
            boolean restricted=control.restricted(this,c)&&c.pit<2;
            boolean aero=!restricted&&c.pit<2&&time>3&&c.speed>32&&track.straight(c.d)&&wetness<.7;
            boolean boost=c.pit<2&&c.energyMode==2&&c.energy>2&&aero;
            if(boost&&!c.boost)boostUses++;c.straight=aero;c.boost=boost;
            c.wing=move(c.wing,aero?1:0,dt*3.6f);
            float thermal=1-Math.max(0,Math.abs(c.temp-91)-11)*.0028f;
            float tyreFactor=TYRE_FACTOR[c.tyre];
            float waterGrip=c.tyre<3?1-wetness*.51f:c.tyre==3?1-Math.abs(wetness-.42f)*.21f:1-Math.abs(wetness-.85f)*.24f;
            float wearFactor=1-Math.max(0,52-c.wear)*.0047f-Math.max(0,18-c.wear)*.009f;
            float target=curve*c.quality*tyreFactor*thermal*wearFactor*waterGrip*(.952f+c.pace*.024f)*(1+.008f*(c.fuelMode-1));
            target*=1+(aero?.031f:0)+(boost?.032f:0)+(gap<60?(1-gap/60)*.028f:0);
            target*=1+(c.attackMode-1)*.007f+(c.defendMode-1)*.003f-(c.avoidKerbs?.006f:0)-(c.cleanAir&&gap<18?.016f:0);
            target*=(.995f+.005f*c.confidence)*(.9f+.1f*c.condition/100);if(c.fault>0)target*=c.pace<=1?.95f:.88f;
            if(restricted)target=Math.min(target,curve*(control.flag==RaceControl.VSC?.62f:.73f));
            if(c.fuel<.03f)target*=.48f;
            float maxLane=track.width*.5f-1.3f;
            float desired=clamp(track.curvature[(int)(p/track.length*track.n)]*145,-2.5f,2.5f);
            c.lock=Math.max(0,c.lock-dt);
            if(c.lock>0)desired=c.targetLane;
            if(!restricted&&ahead>=0&&c.lock==0&&gap<Math.max(17,c.speed*.58)&&target>vel[ahead]+(c.attackMode==0?2.4f:c.attackMode==2?.1f:.35f)&&time>3.2&&!(c.cleanAir&&gap<16)){
                float choice=lane[ahead]>=0?-Math.min(3.2f,maxLane):Math.min(3.2f,maxLane);boolean clear=true;
                for(Car o:cars)if(o.id!=i&&o.pit<2&&Math.abs(track.wrap(pos[o.id]-pos[i]+track.length/2)-track.length/2)<9&&Math.abs(lane[o.id]-choice)<2.2f)clear=false;
                if(clear){c.lock=2.6f+c.aggression;c.targetLane=desired=choice;}
            }else if(behind>=0&&rear<13&&c.defendMode==2&&c.aggression>.55&&c.lock==0&&curve>79)desired=lane[behind];
            desired=clamp(desired,-maxLane,maxLane);
            if(time<3||restricted){desired=c.lane;c.lock=0;}
            if(c.pit>=2){
                desired=track.pitOffset(c.d);target=Math.min(target,22.22f);
                float garage=GridGeometry.pitBox(roster.tuning,track.pitSpan,i/2,roster.teamCount());
                if(c.pit==2&&pp>=garage&&pp<garage+Math.max(18,c.speed*dt)){
                    c.pit=3;c.stopTime=(2.35f+random.nextFloat()*.86f)*c.pitCrewFactor+(c.fault>0?6:0);c.pitDuration=c.stopTime;
                }
                if(c.pit==3){target=0;c.stopTime-=dt;if(c.speed<.5f&&c.stopTime<=0){
                    c.pit=4;if(c.fault>0){c.fault=0;control.log(this,i,"REPAIR",driverName(i)+" power unit connection repaired");}c.tyre=c.nextTyre;if(c.tyreStock[c.tyre]>0)c.tyreStock[c.tyre]--;c.wear=100;c.temp=77;c.stops++;
                    if(c.stints<16){c.stintLap[c.stints]=c.lap;c.stintTyres[c.stints++]=c.tyre;}
                    control.log(this,i,"PIT STOP",driverName(i)+" fitted "+TYRES[c.tyre]+" in "+String.format(java.util.Locale.ROOT,"%.1fs",c.pitDuration));
                    if(isPlayer(i))message(driverName(i)+" / "+TYRES[c.tyre]+" fitted - "+String.format(java.util.Locale.ROOT,"%.1fs",c.pitDuration));
                }}
                if(c.pit==4&&pp>=track.pitSpan&&pp<track.pitSpan+45)c.pit=0;
            }
            float nextLane=move(c.lane,desired,dt*(c.pit>=2?5:2.6f));
            if(ahead>=0&&c.pit<2&&Math.abs(nextLane-lane[ahead])<1.97f&&gap<Math.max(13,c.speed*.32f))target=Math.min(target,Math.max(0,vel[ahead]+(gap-6)*1.0f));
            if(restricted&&ahead>=0&&gap<25)target=Math.min(target,Math.max(0,vel[ahead]+(gap-7)*.28f));
            if(c.avoidKerbs)nextLane=clamp(nextLane,-maxLane*.75f,maxLane*.75f);
            c.lane=nextLane;c.speed=move(c.speed,target,dt*(target>c.speed?(time<6?9:7.8f):19));
            c.d+=c.speed*dt;
            c.steer=move(c.steer,clamp(track.curvature[(int)(p/track.length*track.n)]*250,-24,24),dt*65);
            c.spin=(c.spin+c.speed*dt/0.34f*57.29578f)%360;
            float fraction=c.speed*dt/track.length;
            c.fuel=Math.max(0,c.fuel-fraction*fuelPerLap*(.91f+c.fuelMode*.09f)*(1+(c.pace-2)*.026f));
            c.wear=Math.max(0,c.wear-rate(c.tyre)*fraction*(1+(c.pace-2)*.16f+(c.attackMode-1)*.06f-(c.avoidKerbs?.045f:0)+Math.max(0,c.temp-100)*.012f+(wetness>.23&&c.tyre<3?.6f:0)));
            c.temp=move(c.temp,82+c.pace*4+trackTemp*.15f-c.coolingBonus+(c.cleanAir?-4:0)-(c.tyre>=3?5:0)-(c.pit>=2?22:0),dt*.42f);
            c.condition=Math.max(65,c.condition-fraction*(.17f+Math.max(0,c.pace-2)*.16f+Math.max(0,c.temp-104)*.025f));
            c.energy=clamp(c.energy+dt*(boost?-2.45f:c.energyMode==0?.79f:curve<55?.42f:.12f),0,100);
            int newLap=(int)Math.floor(c.d/track.length), newSector=(int)(track.wrap(c.d)/track.length*3);
            if(c.prevD<0&&c.d>=0){c.lapStart=time;c.sectorStart=time;c.sector=0;}
            if(newSector!=c.sector&&c.d>=0&&c.prevD>=0){c.sectors[c.sector]=time-c.sectorStart;c.sectorStart=time;c.sector=newSector;}
            if(newLap>c.lap){c.lap=newLap;if(newLap<laps-1&&newLap>2&&c.fault==0&&c.pit==0&&random.nextFloat()<.0018f*(1+Math.max(0,100-c.condition)/12+Math.max(0,c.pace-2)*.6f)/(1+c.coolingBonus*.14f)){c.fault=1;control.log(this,i,"FAULT",driverName(i)+" power delivery fault; reduce pace or repair in pit");if(isPlayer(i))message(driverName(i)+" / POWER UNIT FAULT");}c.last=time-c.lapStart;if(newLap<100){c.lapTimes[newLap]=c.last;c.lapWear[newLap]=c.wear;c.lapFuel[newLap]=c.fuel;}c.confidence=clamp(c.confidence+(c.last>0&&c.best>0&&c.last<c.best?.025f:.004f),.25f,1);if(c.best==0||c.last<c.best)c.best=c.last;c.lapStart=time;
                if(c.lap>=laps){c.finish=time;finished++;control.log(this,i,"FINISH",driverName(i)+" takes the chequered flag");if(isPlayer(i))message(driverName(i)+" / chequered flag");}}
        }
        // Stable insertion sort of existing boxed slots: no sort-buffer allocation.
        for(int j=1;j<order.length;j++){Integer id=order[j];int k=j-1;while(k>=0&&compare(cars[id],cars[order[k]])<0){order[k+1]=order[k];k--;}order[k+1]=id;}
        Car leader=cars[order[0]];for(int r=0;r<order.length;r++){Car c=cars[order[r]];c.gapLeader=Math.max(0,(leader.d-c.d)/Math.max(35,leader.speed));c.interval=r==0?0:Math.max(0,(cars[order[r-1]].d-c.d)/Math.max(35,cars[order[r-1]].speed));}
        if(prevLeader!=order[0])passes++;control.observeLeader(this);
        complete=finished==cars.length;
    }
}
