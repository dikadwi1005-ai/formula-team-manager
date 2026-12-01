using System;
using System.Linq;

namespace Gridforge.Core {
/// <summary>Active Unity calendar. The 25-venue source catalogue is retained for legacy engines.</summary>
public static class ActiveCalendar {
    public const string ExcludedVenue="sepang";
    public const int LegacyRoundCount=25,RoundCount=24;
    public static VenueData[] FromLegacy(VenueData[] legacy){
        if(legacy==null||legacy.Length!=LegacyRoundCount||legacy.Any(v=>v==null||string.IsNullOrWhiteSpace(v.key))||
           legacy.Select(v=>v.key).Distinct(StringComparer.Ordinal).Count()!=LegacyRoundCount||
           !string.Equals(legacy[0].key,ExcludedVenue,StringComparison.Ordinal))
            throw new ArgumentException("Unexpected legacy calendar: migration requires Sepang as its original first round");
        var active=legacy.Where(v=>!string.Equals(v.key,ExcludedVenue,StringComparison.Ordinal)).ToArray();
        if(active.Length!=RoundCount||active.Count(v=>v.key=="bahrain")!=1||
           active.Any(v=>string.IsNullOrWhiteSpace(v.name)||string.IsNullOrWhiteSpace(v.country)))
            throw new ArgumentException("Invalid active calendar");
        return active;
    }
    public static string SelectionLabel(VenueData venue)=>venue.name+"\n"+venue.country;
}
}
