package com.gridforge.race.ui;
import java.util.Arrays;

/** Fixed allocation ring; only presentation formatting occurs on refresh. */
public final class FrameProfiler {
    private final float[] frames,scratch;
    private int index,count;
    private float elapsed,median,p95,avg,simMs,renderMs;
    private long heap,capacity;private int calls;
    public FrameProfiler(int window){if(window<1)throw new IllegalArgumentException();frames=new float[window];scratch=new float[window];}
    public void sample(float delta,float sim,float render,int draws){
        if(!Float.isFinite(delta)||delta<=0)return;
        frames[index]=delta*1000;index=(index+1)%frames.length;count=Math.min(count+1,frames.length);
        elapsed+=delta;simMs=sim;renderMs=render;calls=draws;
        if(elapsed>=1){elapsed=0;refresh();}
    }
    public void refresh(){
        if(count==0)return;System.arraycopy(frames,0,scratch,0,count);Arrays.sort(scratch,0,count);
        median=scratch[(count-1)/2];p95=scratch[(int)Math.ceil(count*.95)-1];float sum=0;for(int i=0;i<count;i++)sum+=scratch[i];avg=sum/count;
        Runtime r=Runtime.getRuntime();capacity=r.totalMemory();heap=capacity-r.freeMemory();
    }
    public float median(){return median;}public float p95(){return p95;}public float fps(){return avg>0?1000/avg:0;}
    public float simMs(){return simMs;}public float renderMs(){return renderMs;}public int draws(){return calls;}
    public long heapBytes(){return heap;}public long capacityBytes(){return capacity;}
}
