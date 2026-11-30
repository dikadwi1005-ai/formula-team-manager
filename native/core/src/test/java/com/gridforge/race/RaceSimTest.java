package com.gridforge.race;
import org.junit.Test;
import static org.junit.Assert.*;
import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.utils.JsonValue;
public class RaceSimTest {
    private final FileHandle root = new FileHandle("../../assets/tracks");
    @Test public void calendarGeometry(){
        int count=0;for(JsonValue j:Track.read(root.child("calendar.track"))){Track t=new Track(root,j.getString("key"));assertTrue(t.n>100);assertTrue(t.pitSpan>0);assertTrue(t.speed(0)>0);assertEquals(t.n,t.bank.length);count++;}
        assertEquals(25,count);
    }
    @Test public void raceAndCommands(){
        Track t=new Track(root,"bahrain");RaceSim r=new RaceSim(t,12,0,1,false,42);
        r.cars[6].energyMode=2;r.cars[7].pace=4;boolean wing=false,boost=false,stop=false;
        for(int tick=0;tick<27000&&!r.complete;tick++){
            if(tick==1500)r.callPit(6);r.tick(.1f);wing|=r.cars[7].straight;boost|=r.cars[6].boost;stop|=r.cars[6].stops>0;
            for(RaceSim.Car c:r.cars){assertTrue(Float.isFinite(c.d));assertTrue(c.wear>=0);assertTrue(c.energy>=0&&c.energy<=100);}
        }
        assertTrue(r.complete);assertEquals(22,r.finished);assertTrue(stop);assertTrue(wing);assertTrue(boost);
    }
    @Test public void wetForecastAndFuel(){
        RaceSim r=new RaceSim(new Track(root,"bahrain"),12,1,1,true,42);float start=r.cars[6].fuel;boolean rain=false;
        for(int i=0;i<15000&&!r.complete;i++){r.tick(.1f);rain|=r.wetness>.18f;}
        assertTrue(r.cars[6].fuel<start);assertTrue(rain);
    }
}
