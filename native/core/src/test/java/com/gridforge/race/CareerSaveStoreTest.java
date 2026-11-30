package com.gridforge.race;
import com.badlogic.gdx.Preferences;
import com.badlogic.gdx.files.FileHandle;
import com.gridforge.race.data.*;
import com.gridforge.race.save.*;
import java.util.*;
import org.junit.Test;
import static org.junit.Assert.*;

/** In-memory implementation of the same Preferences contract, with no graphics or Android. */
public class CareerSaveStoreTest {
    static class MemoryPrefs implements Preferences{
        final Map<String,Object> map=new HashMap<>();
        public Preferences putBoolean(String k,boolean v){map.put(k,v);return this;}public Preferences putInteger(String k,int v){map.put(k,v);return this;}
        public Preferences putLong(String k,long v){map.put(k,v);return this;}public Preferences putFloat(String k,float v){map.put(k,v);return this;}
        public Preferences putString(String k,String v){map.put(k,v);return this;}public Preferences put(Map<String,?> values){map.putAll(values);return this;}
        public boolean getBoolean(String k){return getBoolean(k,false);}public int getInteger(String k){return getInteger(k,0);}public long getLong(String k){return getLong(k,0);}
        public float getFloat(String k){return getFloat(k,0);}public String getString(String k){return getString(k,"");}
        public boolean getBoolean(String k,boolean v){return (Boolean)map.getOrDefault(k,v);}public int getInteger(String k,int v){return (Integer)map.getOrDefault(k,v);}
        public long getLong(String k,long v){return (Long)map.getOrDefault(k,v);}public float getFloat(String k,float v){return (Float)map.getOrDefault(k,v);}
        public String getString(String k,String v){return (String)map.getOrDefault(k,v);}public Map<String,?> get(){return map;}public boolean contains(String k){return map.containsKey(k);}
        public void clear(){map.clear();}public void remove(String k){map.remove(k);}public void flush(){}
    }
    private SeasonRoster roster(){return RosterLoader.load(new FileHandle("../../assets/data"),3);}
    @Test public void migrationIsIdempotentAndKeepsLegacy(){
        SeasonRoster r=roster();Career old=new Career(r,25);old.design(2);old.driverPoints[6]=25;
        MemoryPrefs p=new MemoryPrefs();String legacy=old.encode();p.putString("career-3",legacy).putInteger("quality",2).putInteger("points",42);
        CareerSaveStore s=new CareerSaveStore(p,25);CareerSaveStore.Load a=s.load(r);assertFalse(a.blocked);assertEquals(25,a.career.driverPoints[6]);assertEquals(legacy,p.getString("career-3"));
        String first=p.getString(CareerSaveStore.key(r));assertFalse(first.isEmpty());assertFalse(s.load(r).blocked);assertEquals(first,p.getString(CareerSaveStore.key(r)));
        assertEquals(2,p.getInteger("quality"));assertEquals(42,p.getInteger("points"));
        a.career.coach(0);s.save(a.career);assertTrue(s.hasBackup(r));String key=CareerSaveStore.key(r);p.putString(key,"broken");
        CareerSaveStore.Load recovery=s.load(r);assertTrue(recovery.blocked);assertEquals("broken",p.getString(key));
        s.restoreBackup(r);assertFalse(s.load(r).blocked);assertEquals("broken",p.getString(key+".recovery"));
    }
    @Test public void invalidLegacyIsNotOverwritten(){
        SeasonRoster r=roster();MemoryPrefs p=new MemoryPrefs();p.putString("career-3","invalid");CareerSaveStore s=new CareerSaveStore(p,25);
        assertTrue(s.load(r).blocked);assertEquals("invalid",p.getString("career-3"));assertFalse(p.contains(CareerSaveStore.key(r)));
    }
    @Test public void customIdentityAndIndependentSave(){
        SeasonRoster standard=roster();SeasonRoster custom=standard.withCustom(SeasonRoster.createCustom(standard.tuning,"Apex GP","APX","30b49a","A. Morgan",2,"R. Silva",4));
        MemoryPrefs p=new MemoryPrefs();CareerSaveStore s=new CareerSaveStore(p,25);s.writeCustom(custom);
        SeasonRoster reopened=standard.withCustom(s.readCustom());assertEquals(custom.sourceTeam(11).id,reopened.sourceTeam(11).id);
        Career c=s.load(reopened).career;c.driverPoints[22]=25;s.save(c);
        assertEquals(25,s.load(reopened).career.driverPoints[22]);assertEquals(0,s.load(standard).career.driverPoints[6]);
        assertNotEquals(CareerSaveStore.key(standard),CareerSaveStore.key(reopened));
    }
}
