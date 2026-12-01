namespace Gridforge.Core {
/// <summary>Logical canvas geometry: smaller than the previous 354x544 tower.
/// The phone safe area still scales every control; no full-width race banner.</summary>
public static class BroadcastHudLayout {
    public const float TowerWidth=232,TowerHeight=365,TowerHeader=38,TowerRow=29,TowerFooter=27;
    public const int Rows=10;
    public static bool IsOnboard(int mode)=>mode==2||mode==6;
    public static bool ShowTiming(bool overlay,bool onboard)=>overlay&&!onboard;
    public static bool ShowManagement(bool overlay,bool onboard,int seat)=>overlay&&!onboard&&seat>=0&&seat<2;
}
}
