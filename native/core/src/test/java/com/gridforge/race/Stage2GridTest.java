package com.gridforge.race;

import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.utils.JsonValue;
import com.gridforge.race.data.*;
import com.gridforge.race.sim.GridGeometry;
import com.gridforge.race.save.*;
import com.gridforge.race.ui.*;
import org.junit.Test;
import java.util.*;
import static org.junit.Assert.*;

public class Stage2GridTest {
    final FileHandle root=new FileHandle("../../assets/tracks");
    final SeasonRoster standard=RosterLoader.load(new FileHandle("../../assets/data"),3);
    private SeasonRoster custom(){
        return standard.withCustom(new SeasonRoster.Team("team-test-apx","Apex GP","APX","30b49a",standard.tuning.newTeamStrength,
            new SeasonRoster.Driver("driver-custom-first","A. Morgan",2),new SeasonRoster.Driver("driver-custom-second","R. Silva",4)));
    }
    @Test public void standard22AndCustom24(){
        SeasonRoster r=custom();assertEquals(22,standard.carCount());assertEquals(24,r.carCount());assertEquals(12,r.teamCount());
        for(int i=0;i<11;i++)assertEquals(standard.sourceTeam(i).id,r.sourceTeam(i).id);
        Set<String> ids=new HashSet<>();Set<Integer> numbers=new HashSet<>();
        for(int i=0;i<24;i++){
            int source=r.sourceDriverIndex(i);assertEquals(i,r.slotForSourceDriver(source));assertTrue(ids.add(r.slotDriver(i).id));assertTrue(numbers.add(r.slotDriver(i).number));
        }
        assertEquals("A. Morgan",r.slotDriver(r.playerSlot(0)).name);assertTrue(r.isPlayer(r.playerSlot(1)));assertEquals(11,r.selectedSource);
    }
    @Test public void invalidCustomIdentityRejected(){
        try{standard.withCustom(new SeasonRoster.Team("bad","Apex GP","MER","30b49a",.98f,
            new SeasonRoster.Driver("d1","A. Morgan",2),new SeasonRoster.Driver("d2","R. Silva",4)));fail("duplicate code");}catch(IllegalArgumentException expected){}
        try{standard.withCustom(new SeasonRoster.Team("bad","Apex GP","APX","30b49a",.98f,
            new SeasonRoster.Driver("d1","A. Morgan",1),new SeasonRoster.Driver("d2","R. Silva",4)));fail("duplicate number");}catch(IllegalArgumentException expected){}
        try{SeasonRoster.createCustom(standard.tuning,"","APX","30b49a","A. Morgan",2,"R. Silva",4);fail("empty name");}catch(IllegalArgumentException expected){}
    }
    @Test public void concurrentSessionsIsolated(){
        RaceSim a=new RaceSim(new Track(root,"bahrain"),12,1,1,false,42,standard.standard(0));
        RaceSim b=new RaceSim(a.track,12,1,1,false,42,custom());
        assertEquals("L. Norris",a.driverName(a.roster.playerSlot(0)));assertEquals("A. Morgan",b.driverName(b.roster.playerSlot(0)));
        RaceSim.selectTeam(10);
        try{a.tick(.1f);b.tick(.1f);assertEquals("L. Norris",a.driverName(a.roster.playerSlot(0)));assertEquals("A. Morgan",b.driverName(b.roster.playerSlot(0)));}
        finally{RaceSim.selectTeam(3);}
    }
    @Test public void allExistingTracksGridGeometry(){
        int count=0;SeasonRoster r=custom();
        assertEquals(-111.1f,GridGeometry.distance(r.tuning,21),.001f);assertEquals(-121.3f,GridGeometry.distance(r.tuning,23),.001f);
        for(JsonValue j:Track.read(root.child("calendar.track"))){
            Track t=new Track(root,j.getString("key"));count++;
            for(int i=0;i<r.carCount();i++){assertTrue(Float.isFinite(t.wrap(GridGeometry.distance(r.tuning,i))));assertTrue(Math.abs(GridGeometry.lane(r.tuning,i))<t.width/2);}
            float previous=0;
            for(int i=0;i<r.teamCount();i++){float box=GridGeometry.pitBox(r.tuning,t.pitSpan,i,r.teamCount());assertTrue(box>previous&&box<t.pitSpan);if(i>0)assertTrue("Pit box separation at "+t.key,box-previous>=4.7f);previous=box;}
        }
        assertEquals(25,count);
    }
    @Test public void shortPitBoxSpacing(){
        for(float span:new float[]{103f,136f}){
            GridTuning t=custom().tuning;
            float standardSpacing=GridGeometry.pitBox(t,span,1,11)-GridGeometry.pitBox(t,span,0,11);
            assertEquals(span*t.pitSpacing,standardSpacing,.001f);
            float customSpacing=GridGeometry.pitBox(t,span,1,12)-GridGeometry.pitBox(t,span,0,12);
            assertEquals(5.1f,customSpacing,.001f);
            assertTrue(GridGeometry.pitBox(t,span,11,12)<span);
        }
    }
    @Test public void dryWetRaceAndPitFinish(){
        SeasonRoster r=custom();Track t=new Track(root,"bahrain");
        for(boolean wet:new boolean[]{false,true}){
            RaceSim race=new RaceSim(t,12,1,1,wet,42,r);race.cars[r.playerSlot(0)].energyMode=2;
            boolean rain=false,wing=false,boost=false;
            for(int i=0;i<40000&&!race.complete;i++){
                if(i==1500)race.callPit(r.playerSlot(0));race.tick(.1f);rain|=race.wetness>.18f;wing|=race.cars[r.playerSlot(0)].straight;boost|=race.cars[r.playerSlot(0)].boost;
            }
            assertTrue("24-car race must finish",race.complete);assertEquals(24,race.finished);assertEquals(24,new HashSet<>(Arrays.asList(race.order)).size());
            assertTrue(wing);assertTrue(boost);assertTrue(race.cars[r.playerSlot(0)].stops>0);if(wet)assertTrue(rain);
            for(RaceSim.Car car:race.cars){assertTrue(Float.isFinite(car.d));assertTrue(car.wear>=0);assertTrue(car.energy>=0&&car.energy<=100);}
        }
    }
    @Test public void seedRepeatability(){
        SeasonRoster r=custom();Track t=new Track(root,"bahrain");RaceSim a=new RaceSim(t,12,1,1,true,123,r),b=new RaceSim(t,12,1,1,true,123,r);
        for(int i=0;i<3000;i++){if(i==600){a.callPit(r.playerSlot(1));b.callPit(r.playerSlot(1));}a.tick(.1f);b.tick(.1f);}
        assertArrayEquals(a.order,b.order);assertEquals(a.time,b.time,0);assertEquals(a.wetness,b.wetness,0);
        for(int i=0;i<a.cars.length;i++){assertEquals(a.cars[i].d,b.cars[i].d,0);assertEquals(a.cars[i].wear,b.cars[i].wear,0);assertEquals(a.cars[i].energy,b.cars[i].energy,0);}
    }
    @Test public void raceControlAndQualifying24(){
        SeasonRoster r=custom();Track t=new Track(root,"bahrain");
        Weekend w=new Weekend(t,12,true,r);w.practice();w.qualify();assertEquals(24,new HashSet<>(Arrays.asList(w.grid)).size());
        for(int i=1;i<w.grid.length;i++)assertTrue(w.qualifying[w.grid[i-1]]<=w.qualifying[w.grid[i]]);
        RaceSim race=new RaceSim(t,12,1,1,true,42,r);w.apply(race);assertArrayEquals(w.grid,race.order);
        assertEquals(w.drivers[0].compound[0],race.cars[r.playerSlot(0)].tyre);
        race.control.deploy(race,23,true);assertEquals(RaceControl.VSC,race.control.flag);assertTrue(race.control.restricted(race,race.cars[r.playerSlot(0)]));
    }
    @Test public void pointsMappingAndDuplicateGuard(){
        SeasonRoster r=custom();Career c=new Career(r,1);int n=r.carCount();
        int[] order=new int[n];boolean[] classified=new boolean[n];Arrays.fill(classified,true);
        order[0]=22;order[1]=23;for(int i=2;i<n;i++)order[i]=i-2;
        assertTrue(c.record(0,order,classified));assertFalse(c.record(0,order,classified));assertEquals(43,c.constructorPoints(11));assertEquals(24,c.driverOrder().length);assertEquals(12,c.constructorOrder().length);
        assertTrue(c.nextSeason());assertEquals(24,c.driverPoints.length);assertEquals(0,c.constructorPoints(11));
        order[1]=22;assertFalse(c.record(0,order,classified));assertEquals(0,c.round);
    }
    @Test public void v1RoundTripAndStrictValidation(){
        Career old=new Career(3,25);old.design(1);old.coach(0);int[] order=new int[22];boolean[] classified=new boolean[22];for(int i=0;i<22;i++)order[i]=i;Arrays.fill(classified,true);assertTrue(old.record(0,order,classified));
        Career v1=Career.decodeLegacyStrict(standard,25,old.encode());String v2=CareerSaveV2.encode(v1);Career restored=CareerSaveV2.decode(standard,25,v2);
        assertArrayEquals(old.driverPoints,restored.driverPoints);assertEquals(old.balance,restored.balance,0);assertEquals(old.round,restored.round);assertEquals(old.job,restored.job);
        assertEquals(v2,CareerSaveV2.encode(restored));try{Career.decodeLegacyStrict(standard,25,"corrupt");fail("Corrupt save");}catch(RuntimeException expected){}
        try{CareerSaveV2.decode(standard,25,v2.replace("\"schemaVersion\":2","\"schemaVersion\":9"));fail("Unsupported version");}catch(RuntimeException expected){}
    }
    @Test public void customRoundTrip(){
        SeasonRoster r=custom();Career c=new Career(r,25);c.driverPoints[22]=25;c.driverPoints[23]=18;c.rivalLevel[11]=2;c.coach(0);
        String data=CareerSaveV2.encode(c);Career after=CareerSaveV2.decode(r,25,data);
        assertEquals(43,after.constructorPoints(11));assertEquals("team-test-apx",after.roster.sourceTeam(11).id);assertArrayEquals(c.rivalLevel,after.rivalLevel);assertEquals(data,CareerSaveV2.encode(after));
    }
    @Test public void timingPagesAndProfiler(){
        assertEquals(2,TimingPagination.count(22,11));assertEquals(3,TimingPagination.count(24,11));assertEquals(22,TimingPagination.start(2,11));assertEquals(24,TimingPagination.end(24,2,11));assertEquals("P23–24",TimingPagination.label(24,2,11));assertEquals(0,TimingPagination.next(24,2,11));
        FrameProfiler p=new FrameProfiler(20);for(int i=1;i<=20;i++)p.sample(i*.001f,1,2,120);p.refresh();
        assertEquals(19,p.p95(),.001);assertEquals(120,p.draws());assertEquals(1,p.simMs(),0);assertEquals(2,p.renderMs(),0);
    }
}
