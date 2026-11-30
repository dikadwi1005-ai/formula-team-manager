package com.gridforge.race;
import org.junit.Test;
import static org.junit.Assert.*;
import com.badlogic.gdx.files.FileHandle;

public class WeekendTest {
    private final Track track=new Track(new FileHandle("../../assets/tracks"),"bahrain");
    @Test public void qualifyingAndPlannedStop(){
        Weekend w=new Weekend(track,12,false);w.practice();w.qualify();
        for(int i=1;i<22;i++)assertTrue(w.qualifying[w.grid[i]]>=w.qualifying[w.grid[i-1]]);
        w.moveStop(0,1,-100,1);assertTrue(w.drivers[0].boxLap[1]>=1);w.drivers[0].boxLap[1]=3;
        RaceSim r=new RaceSim(track,12,1,0,false,42);w.apply(r);
        assertEquals((int)w.grid[0],(int)r.order[0]);assertEquals(r.fuelPerLap*(12+w.drivers[0].fuelMargin),r.cars[6].fuel,.001);
        r.cars[6].energyMode=2;r.cars[6].attackMode=2;boolean called=false;
        for(int i=0;i<27000&&!r.complete;i++){w.update(r);r.tick(.1f);called|=r.cars[6].pit!=0;}
        assertTrue(called);assertTrue(r.cars[6].stops>=1);assertTrue(r.cars[6].lapTimes[2]>0);assertTrue(r.complete);
        assertEquals(22,r.finished);
    }
    @Test public void planConstraints(){
        Weekend w=new Weekend(track,12,true);w.changeStops(0,3);Weekend.Driver a=w.drivers[0];
        w.moveStop(0,2,100,1);w.moveStop(0,1,100,1);
        assertTrue(a.boxLap[1]<a.boxLap[2]&&a.boxLap[2]<a.boxLap[3]&&a.boxLap[3]<w.laps);
        w.fuel(0,100);assertEquals(4,a.fuelMargin,.01);w.fuel(0,-100);assertEquals(-1,a.fuelMargin,.01);
        for(int i=0;i<5;i++)w.tune(0,i,100);assertTrue(w.confidence(0)>=.25f);
        assertTrue(w.projectedTime(0)>0);
    }
}
