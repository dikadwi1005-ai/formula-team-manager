package com.gridforge.race;
import org.junit.Test;
import static org.junit.Assert.*;
import java.util.Arrays;
public class CareerTest {
    @Test public void economyProjectsAndRoundGuard(){
        Career c=new Career(3,24);double cash=c.balance;
        assertTrue(c.sign(2));assertFalse(c.sign(1));assertTrue(c.design(2));assertFalse(c.design(0));assertEquals(cash-c.cost(2),c.balance,.0001);
        int[] order=new int[22];boolean[] classified=new boolean[22];Arrays.fill(classified,true);for(int i=0;i<22;i++)order[i]=i;
        assertTrue(c.record(0,order,classified));assertFalse(c.record(0,order,classified));assertEquals(0,c.parts[2]);assertEquals(10,c.constructorPoints(3));
        assertTrue(c.record(1,order,classified));assertEquals(1,c.parts[2]);assertTrue(c.paceGain()>0);assertEquals(-1,c.job);
        assertTrue(c.balance>cash-c.cost(2));
        Career restored=Career.decode(3,24,c.encode());assertEquals(c.round,restored.round);assertEquals(c.balance,restored.balance,.0001);
        assertArrayEquals(c.driverPoints,restored.driverPoints);assertArrayEquals(c.parts,restored.parts);
    }
    @Test public void spendingAndNewSeason(){
        Career c=new Career(0,1);assertTrue(c.coach(0));assertTrue(c.setupGain(0)>c.setupGain(1));assertTrue(c.upgrade(1));
        c.balance=0;assertFalse(c.hire());assertFalse(c.design(1));int[] order=new int[22];boolean[] classified=new boolean[22];Arrays.fill(classified,true);for(int i=0;i<22;i++)order[i]=i;classified[0]=false;
        assertTrue(c.record(0,order,classified));assertEquals(18,c.constructorPoints(0));assertTrue(c.seasonComplete());assertFalse(c.record(1,order,classified));assertTrue(c.nextSeason());assertEquals(2027,c.year);assertEquals(0,c.round);assertEquals(0,c.constructorPoints(0));assertEquals(2,c.facilities[1]);
    }
    @Test public void rejectsMalformedClassification(){
        Career c=new Career(4,24);int[] order=new int[22];boolean[] classified=new boolean[22];assertFalse(c.record(0,order,classified));assertEquals(0,c.round);assertEquals(0,Career.decode(4,24,"corrupt").round);
    }
}
