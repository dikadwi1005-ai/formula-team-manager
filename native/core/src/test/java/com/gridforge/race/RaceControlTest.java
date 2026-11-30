package com.gridforge.race;
import org.junit.Test;
import static org.junit.Assert.*;
import com.badlogic.gdx.files.FileHandle;

public class RaceControlTest {
    private final Track track=new Track(new FileHandle("../../assets/tracks"),"bahrain");
    @Test public void rosterContainsAllTeamsAndDrivers(){
        try{
            for(int i=0;i<11;i++){
                RaceSim.selectTeam(i);
                assertEquals(RaceSim.ROSTER_TEAMS[i],RaceSim.TEAM_NAMES[3]);
                assertEquals(RaceSim.ROSTER_DRIVERS[2*i],RaceSim.NAMES[6]);
                assertEquals(22,new java.util.HashSet<>(java.util.Arrays.asList(RaceSim.NAMES)).size());
                assertEquals(11,new java.util.HashSet<>(java.util.Arrays.asList(RaceSim.TEAMS)).size());
            }
        }finally{RaceSim.selectTeam(3);}
    }
    @Test public void vscReducesTargetAndPitLossAndClears(){
        RaceSim r=new RaceSim(track,12,1,1,false,42);r.control.enabled=false;
        for(int i=0;i<150;i++)r.tick(.1f);
        float normal=r.pitLoss();
        r.control.deploy(r,8,true);
        assertEquals(RaceControl.VSC,r.control.flag);
        assertTrue(r.pitLoss()<normal);
        assertTrue(r.control.restricted(r,r.cars[6]));
        r.cars[6].energyMode=2;
        for(int i=0;i<100;i++)r.tick(.1f);
        assertFalse(r.cars[6].boost);
        for(int i=0;i<700;i++)r.tick(.1f);
        assertEquals(RaceControl.GREEN,r.control.flag);
        assertEquals(normal,r.pitLoss(),.001);
        assertTrue(r.control.events.stream().anyMatch(e->e.type.equals("VSC")));
        assertTrue(r.control.events.stream().anyMatch(e->e.type.equals("GREEN")));
    }
    @Test public void leadChatterIsDebounced(){
        RaceSim r=new RaceSim(track,12,1,1,false,23);
        for(int i=0;i<30;i++){r.order[0]=i%2;r.time=i*.2f;r.control.observeLeader(r);}
        assertFalse(r.control.events.stream().anyMatch(e->e.type.equals("LEAD")));
        r.time=20;r.control.observeLeader(r);
        assertEquals(1,r.control.events.stream().filter(e->e.type.equals("LEAD")).count());
    }
    @Test public void yellowZoneIsLocal(){
        RaceSim r=new RaceSim(track,12,1,1,false,2);r.control.enabled=false;
        r.cars[8].d=track.length*.5f;r.cars[6].d=r.cars[8].d-100;r.cars[7].d=0;
        r.control.deploy(r,8,false);
        assertEquals(RaceControl.YELLOW,r.control.flag);
        assertTrue(r.control.restricted(r,r.cars[6]));
        assertFalse(r.control.restricted(r,r.cars[7]));
    }
}
