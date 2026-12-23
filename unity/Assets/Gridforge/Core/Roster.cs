using System;
using System.Collections.Generic;
using System.Linq;
namespace Gridforge.Core {
[Serializable] public sealed class DriverIdentity {public string id,name;public int number;}
[Serializable] public sealed class TeamIdentity {public string id,name,code,color;public float strength;public DriverIdentity[] drivers;}
[Serializable] public sealed class RosterData {public int schemaVersion,seasonYear;public TeamIdentity[] teams;}
[Serializable] public sealed class GridTuning {public int schemaVersion,pageSize,minName,maxName,minCode,maxCode,minNumber,maxNumber,startingMorale,startingStaff,startingFacility;public float gridStart,gridSpacing,gridLane,pitStart,pitSpacing,minPitBoxSpacing,newTeamStrength;public double startingBalance;public RacingLineTuning bahrainLine;public WeekendSessionTuning weekendSessions;}
public sealed class SeasonRoster {
    private readonly TeamIdentity[] teams;private readonly int[] sourceBySlot,slotBySource;
    public readonly int selectedSource;public readonly GridTuning tuning;
    public SeasonRoster(TeamIdentity[] input,int selected,GridTuning tuning):this(input,selected,tuning,false){}
    public SeasonRoster(TeamIdentity[] input,int selected,GridTuning tuning,bool allowAnySelected){
        if(input==null||(input.Length!=11&&input.Length!=12)||selected<0||selected>=input.Length||(!allowAnySelected&&input.Length==12&&selected!=11))throw new ArgumentException("Grid/selection");
        this.tuning=tuning??throw new ArgumentNullException(nameof(tuning));
        if(tuning.gridSpacing<=0||tuning.gridLane<=0||tuning.pitSpacing<=0||tuning.minPitBoxSpacing<=0)throw new ArgumentException("Grid tuning");
        selectedSource=selected;teams=new TeamIdentity[input.Length];sourceBySlot=new int[input.Length];slotBySource=new int[input.Length];
        var ids=new HashSet<string>();var codes=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var numbers=new HashSet<int>();
        for(int i=0;i<input.Length;i++){
            var a=input[i];if(a==null||string.IsNullOrWhiteSpace(a.id)||string.IsNullOrWhiteSpace(a.name)||string.IsNullOrWhiteSpace(a.code)||!ids.Add(a.id)||!codes.Add(a.code)||!System.Text.RegularExpressions.Regex.IsMatch(a.color??"","^[0-9a-fA-F]{6}$")||!JavaMath.Finite(a.strength)||a.strength<=0||a.drivers==null||a.drivers.Length!=2)throw new ArgumentException("Team identity");
            var drivers=new DriverIdentity[2];for(int k=0;k<2;k++){var d=a.drivers[k];if(d==null||string.IsNullOrWhiteSpace(d.id)||string.IsNullOrWhiteSpace(d.name)||!ids.Add(d.id)||d.number<1||d.number>99||!numbers.Add(d.number))throw new ArgumentException("Driver identity or duplicate number");drivers[k]=new DriverIdentity{id=d.id,name=d.name,number=d.number};}
            teams[i]=new TeamIdentity{id=a.id,name=a.name,code=a.code,color=a.color,strength=a.strength,drivers=drivers};int src=i==3?selected:i==selected?3:i;sourceBySlot[i]=src;slotBySource[src]=i;
        }
    }
    public int teamCount()=>teams.Length;public int carCount()=>teams.Length*2;public bool custom()=>teams.Length==12;
    public TeamIdentity sourceTeam(int i)=>teams[i];public DriverIdentity sourceDriver(int i)=>teams[i/2].drivers[i%2];
    public int sourceTeamIndex(int i)=>sourceBySlot[i];public int sourceDriverIndex(int i)=>sourceBySlot[i/2]*2+i%2;
    public int slotForSourceDriver(int i)=>slotBySource[i/2]*2+i%2;
    public TeamIdentity slotTeam(int i)=>sourceTeam(sourceTeamIndex(i));public DriverIdentity slotDriver(int i)=>sourceDriver(sourceDriverIndex(i));
    public int playerSlot(int i)=>slotBySource[selectedSource]*2+i;public bool isPlayer(int i)=>i>=0&&i<carCount()&&sourceBySlot[i/2]==selectedSource;
    public SeasonRoster standard(int selected)=>new SeasonRoster(teams.Take(11).ToArray(),selected,tuning);
    public SeasonRoster withCustom(TeamIdentity t){if(t==null||t.name.Length<tuning.minName||t.name.Length>tuning.maxName||!System.Text.RegularExpressions.Regex.IsMatch(t.code,"^[A-Z0-9]{2,4}$")||t.drivers.Any(d=>d.name.Length<tuning.minName||d.name.Length>tuning.maxName)||string.Equals(t.drivers[0].name,t.drivers[1].name,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Invalid custom identity");return new SeasonRoster(teams.Take(11).Concat(new[]{t}).ToArray(),11,tuning);}
    public SeasonRoster onlineTwelve(int selected,TeamIdentity twelfth){if(twelfth==null)throw new ArgumentNullException(nameof(twelfth));return new SeasonRoster(teams.Take(11).Concat(new[]{twelfth}).ToArray(),selected,tuning,true);}
    public static TeamIdentity createCustom(GridTuning t,string name,string code,string color,string first,int n1,string second,int n2)=>new TeamIdentity{id="team-"+Guid.NewGuid(),name=name.Trim(),code=code.Trim().ToUpperInvariant(),color=color.Trim().TrimStart('#'),strength=t.newTeamStrength,drivers=new[]{new DriverIdentity{id="driver-"+Guid.NewGuid(),name=first.Trim(),number=n1},new DriverIdentity{id="driver-"+Guid.NewGuid(),name=second.Trim(),number=n2}}};
}
public static class GridGeometry {
    public static float distance(GridTuning t,int pos)=>t.gridStart-pos*t.gridSpacing;
    public static float lane(GridTuning t,int pos)=>pos%2==0?-t.gridLane:t.gridLane;
    public static float pitBox(GridTuning t,float span,int slot,int count){float spacing=count==11?span*t.pitSpacing:Math.Max(span*t.pitSpacing,t.minPitBoxSpacing);float start=span*t.pitStart;if(start+spacing*(count-1)>=span)throw new ArgumentException("Pit lane capacity");return start+spacing*slot;}
}
}
