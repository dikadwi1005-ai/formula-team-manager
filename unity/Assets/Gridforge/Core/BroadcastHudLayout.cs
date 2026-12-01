using System;
namespace Gridforge.Core {
/// <summary>Safe-area normalized broadcast geometry. Every entrant is visible, including the optional twelfth team.</summary>
public static class BroadcastHudLayout {
    public const float TowerWidth=196,TowerHeader=33,TowerRow=23,TowerFooter=0,TowerOpacity=.62f;
    public const int Rows=24;
    public const float TowerHeight=TowerHeader+TowerRow*Rows;
    public static float Height(int count)=>TowerHeader+TowerRow*Math.Max(1,Math.Min(Rows,count));
    public static bool IsOnboard(int mode)=>mode==2||mode==6||mode==8||mode==9||mode==10;
    public static bool ShowTiming(bool overlay,bool onboard)=>true;
    public static bool ShowManagement(bool overlay,bool onboard,int seat)=>overlay&&!onboard&&seat>=0&&seat<2;
    public static int RedLights(float elapsed,float release)=>elapsed>=release?0:Math.Max(0,Math.Min(5,(int)Math.Floor(elapsed)));
    public static bool LightsOut(float elapsed,float release)=>elapsed>=release;
    public static int FastestDriver(RaceSim race){
        int id=-1;float best=float.PositiveInfinity;
        foreach(var c in race.cars)if(c.lap>0&&c.best>0&&!float.IsNaN(c.best)&&c.best<best){best=c.best;id=c.id;}
        return id;
    }
}
}
