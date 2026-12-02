using System;
namespace Gridforge.Core {
/// <summary>Deterministic component damage from actual resolved contact. The
/// cosmetic state is separate from tyre wear and mechanical faults.</summary>
public static class CrashDamage {
    public static void Impact(RaceSim.Car c,float closingSpeed,float side,bool front,bool barrier,float station,float lane){
        float severity=RaceSim.clamp((closingSpeed-(barrier?15:1.5f))/(barrier?52f:19f),.06f,1);
        c.damage=Math.Min(1,c.damage+(barrier?.35f+.48f*severity:.12f+.24f*severity));
        c.bodyDamage=Math.Min(1,c.bodyDamage+severity*(barrier?.8f:.32f));
        if(front)c.frontWingDamage=Math.Min(1,c.frontWingDamage+severity*(barrier?1.1f:.85f));
        else c.rearWingDamage=Math.Min(1,c.rearWingDamage+severity*.55f);
        c.damageSide=side==0?1:Math.Sign(side);c.damageStation=station;c.damageLane=lane;
        c.debrisPieces=severity>.15f?Math.Min(8,2+(int)(severity*7)):0;c.impactSerial++;
    }
    public static bool NeedsWing(RaceSim.Car c)=>c.frontWingDamage>=.17f;
    public static float RepairSeconds(RaceSim.Car c)=>c.damage*5.5f+c.bodyDamage*1.5f+c.rearWingDamage*3+(NeedsWing(c)?5.2f+3*c.frontWingDamage:0);
    public static void Repair(RaceSim.Car c){c.damage=c.frontWingDamage=c.bodyDamage=c.rearWingDamage=0;c.wingReplaced=true;}
}
}
