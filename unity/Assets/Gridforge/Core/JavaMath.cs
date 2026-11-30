using System;
using System.Collections.Generic;
using System.Linq;
namespace Gridforge.Core {
public static class JavaMath {
    public static int Round(float v)=>(int)Math.Floor(v+.5f);
    public static int Hash(string s){int h=0;foreach(char c in s)h=unchecked(h*31+c);return h;}
    public static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
}
public sealed class JavaRandom {
    private const long Mask=(1L<<48)-1;
    private long state;
    public JavaRandom(long seed){state=(seed^0x5DEECE66DL)&Mask;}
    private int Bits(int bits){state=unchecked(state*0x5DEECE66DL+11)&Mask;return (int)((ulong)state>>(48-bits));}
    public float nextFloat()=>Bits(24)/(float)(1<<24);
    public int nextInt(int bound){if(bound<=0)throw new ArgumentException("bound");if((bound&(bound-1))==0)return (int)((bound*(long)Bits(31))>>31);int b,v;do{b=Bits(31);v=b%bound;}while(unchecked(b-v+bound-1)<0);return v;}
}
}
