using System;
using System.Collections.Generic;
namespace Gridforge.Core {
/// <summary>Visual chassis only; teams, driver skill, engine and save identity are unchanged.
/// A fallback chassis represents bodywork approximation, never a change of team.</summary>
public static class ChassisCatalog {
    public const string RedBull="rb22_active", Ferrari="sf26_active", Mercedes="w17_active", McLaren="mcl40_active", Audi="r26_active";
    public static readonly IReadOnlyList<string> Required=Array.AsReadOnly(new[]{RedBull,Ferrari,Mercedes,McLaren,Audi});
    public static string ForTeam(string teamId){
        switch(teamId){
            case "team-red-bull-racing":case "team-racing-bulls":return RedBull;
            case "team-ferrari":case "team-haas":case "team-cadillac":return Ferrari;
            case "team-mercedes":case "team-williams":case "team-alpine":return Mercedes;
            case "team-mclaren":case "team-aston-martin":return McLaren;
            case "team-audi":return Audi;
            default:return Audi; // independent/custom team receives neutral R26-derived bodywork
        }
    }
}
}
