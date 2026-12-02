using System;
namespace Gridforge.Core {
    /// <summary>Time over a fixed network of virtual timing loops. Stores three
    /// laps of crossing history in a bounded ring, not speed-derived distance gaps.</summary>
    public sealed class TransponderClock {
        readonly int[,] stations;
        readonly float[,] times;
        readonly int[] latest;
        readonly int capacity;
        public readonly float Step;
        public TransponderClock(int carCount,float lapLength){
            int perLap=Math.Max(3,(int)Math.Ceiling(lapLength/35f));
            Step=lapLength/perLap;capacity=perLap*3+4;
            stations=new int[carCount,capacity];times=new float[carCount,capacity];latest=new int[carCount];
            for(int i=0;i<carCount;i++){latest[i]=-1;for(int j=0;j<capacity;j++)stations[i,j]=-1;}
        }
        public void Reset(){for(int i=0;i<latest.Length;i++){latest[i]=-1;for(int j=0;j<capacity;j++)stations[i,j]=-1;}}
        public static float CrossingTime(float from,float to,float marker,float now,float dt){
            if(to<=from)return now;
            return now-dt+dt*RaceSim.clamp((marker-from)/(to-from),0,1);
        }
        public void Record(int id,float from,float to,float now,float dt){
            if(to<0||to<=from)return;
            int a=Math.Max(0,(int)Math.Floor(from/Step)+1),b=(int)Math.Floor(to/Step);
            if(from==0&&latest[id]<0)a=0;
            for(int k=a;k<=b;k++){
                if(k<=latest[id])continue;
                int slot=k%capacity;stations[id,slot]=k;times[id,slot]=CrossingTime(from,to,k*Step,now,dt);latest[id]=k;
            }
        }
        public float Gap(int reference,int follower){
            if(reference==follower)return 0;
            int k=Math.Min(latest[reference],latest[follower]);
            if(k<0)return float.NaN;
            int slot=k%capacity;
            if(stations[reference,slot]!=k||stations[follower,slot]!=k)return float.NaN;
            return Math.Max(0,times[follower,slot]-times[reference,slot]);
        }
    }
}
