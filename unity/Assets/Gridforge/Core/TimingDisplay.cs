using System;
using System.Globalization;
namespace Gridforge.Core {
public static class TimingDisplay {
    public static string Code(string name){
        if(string.IsNullOrWhiteSpace(name))return "---";
        var bits=name.Trim().Split(' ');string last=bits[bits.Length-1].Replace("-","").ToUpperInvariant();
        return last.Length<=3?last:last.Substring(0,3);
    }
    public static string Gap(int rank,float gap,int lapsBehind,bool finished,float finishGap){
        if(rank==0)return "LEADER";
        if(lapsBehind>0)return "+"+lapsBehind+(lapsBehind==1?" LAP":" LAPS");
        float seconds=finished?finishGap:gap;
        if(float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<0)return "—";
        return "+"+seconds.ToString("0.000",CultureInfo.InvariantCulture);
    }
    public static int LapsBehind(float leaderDistance,float distance,float lapLength)=>
        (int)Math.Max(0,Math.Floor((leaderDistance-distance)/Math.Max(1,lapLength)));
    public static int PageCount(int count,int capacity)=>Math.Max(1,(count+capacity-1)/capacity);
}
}
