using System;
using System.Collections.Generic;
namespace Gridforge.Core {
/// <summary>Visual chassis only. Five independently authored base meshes and seven
/// original engineering derivatives; no change to team, power unit or save identity.</summary>
public static class ChassisCatalog {
    public const string RedBull="rb22_active", Ferrari="sf26_active", Mercedes="w17_active", McLaren="mcl40_active", Audi="r26_active";
    public const string Aston="amr26_variant",Alpine="a526_variant",Williams="fw48_variant",Haas="vf26_variant",RacingBulls="vcarb03_variant",Cadillac="mac26_variant",Custom="custom_variant";
    public static readonly IReadOnlyList<string> Required=Array.AsReadOnly(new[]{RedBull,Ferrari,Mercedes,McLaren,Audi,Aston,Alpine,Williams,Haas,RacingBulls,Cadillac,Custom});
    public static string ForTeam(string teamId){
        switch(teamId){
            case "team-red-bull-racing":return RedBull;
            case "team-ferrari":return Ferrari;
            case "team-mercedes":return Mercedes;
            case "team-mclaren":return McLaren;
            case "team-audi":return Audi;
            case "team-aston-martin":return Aston;
            case "team-alpine":return Alpine;
            case "team-williams":return Williams;
            case "team-haas":return Haas;
            case "team-racing-bulls":return RacingBulls;
            case "team-cadillac":return Cadillac;
            default:return Custom;
        }
    }
    // Retained source tyres are unchanged on the derivatives, so reuse their
    // fitted bands and groove geometry instead of loading duplicate atlas rows.
    public static string MarkingModel(string model){
        switch(model){
            case Aston:return McLaren;
            case Alpine:case Williams:return Mercedes;
            case Haas:case Cadillac:return Ferrari;
            case RacingBulls:return RedBull;
            case Custom:return Audi;
            default:return model;
        }
    }
}
}
