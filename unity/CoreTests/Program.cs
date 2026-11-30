using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Gridforge.Core;
static class Program {
 static int count;
 static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);count++;Console.WriteLine("PASS "+name);}
 static JsonSerializerOptions json=new(){IncludeFields=true};
 static T Data<T>(string path)=>JsonSerializer.Deserialize<T>(File.ReadAllText(path),json);
 static Track ReadTrack(string root,string k){using var f=File.OpenRead(Path.Combine(root,k+".venue.track"));using var gz=new GZipStream(f,CompressionMode.Decompress);return new Track(k,JsonSerializer.Deserialize<VenueData>(gz,json));}
 static void Main(string[] args){
    string assets=Path.GetFullPath(args.Length>0?args[0]:"assets");
    var d=Data<RosterData>(assets+"/data/season-2026.json");var tuning=Data<GridTuning>(assets+"/data/grid-tuning.json");var standard=new SeasonRoster(d.teams,3,tuning);
    var custom=standard.withCustom(SeasonRoster.createCustom(tuning,"Apex GP","APX","30B49A","A. Morgan",2,"R. Silva",4));
    Check(standard.carCount()==22&&custom.carCount()==24,"rosters 22/24");
    Check(custom.sourceTeam(11).name=="Apex GP"&&custom.slotDriver(custom.playerSlot(0)).name=="A. Morgan","custom mapping");
    Check(Enumerable.Range(0,24).All(i=>custom.slotForSourceDriver(custom.sourceDriverIndex(i))==i),"round-trip stable slots");
    bool rejected=false;try{standard.withCustom(SeasonRoster.createCustom(tuning,"Apex GP","MER","30B49A","A. Morgan",2,"R. Silva",4));}catch(ArgumentException){rejected=true;}Check(rejected,"duplicate team code rejected");
    var calendar=JsonSerializer.Deserialize<VenueData[]>(File.ReadAllText(assets+"/tracks/calendar.track"),json);
    Check(calendar.Length==25,"25 geographic venue datasets");
    foreach(var v in calendar){var tr=ReadTrack(assets+"/tracks",v.key);Check(tr.n>100&&tr.path.All(p=>float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z))&&GridGeometry.pitBox(tuning,tr.pitSpan,11,12)<tr.pitSpan&&GridGeometry.pitBox(tuning,tr.pitSpan,1,12)-GridGeometry.pitBox(tuning,tr.pitSpan,0,12)>=4.7f,"venue "+v.key);}
    var track=ReadTrack(assets+"/tracks","bahrain");var wk=new Weekend(track,12,true,custom);wk.practice();wk.qualify();Check(wk.grid.Distinct().Count()==24&&wk.grid.Length==24,"qualifying 24");
    foreach(var roster in new[]{standard,custom})foreach(bool wet in new[]{false,true}){
      var a=new RaceSim(track,12,1,1,wet,42,roster);var b=new RaceSim(track,12,1,1,wet,42,roster);a.cars[roster.playerSlot(0)].energyMode=2;b.cars[roster.playerSlot(0)].energyMode=2;bool wetSeen=false,boost=false;
      for(int i=0;i<40000&&!a.complete;i++){if(i==1500){a.callPit(roster.playerSlot(0));b.callPit(roster.playerSlot(0));}a.tick(.1f);b.tick(.1f);wetSeen|=a.wetness>.18f;boost|=a.cars[roster.playerSlot(0)].boost;}
      Check(a.complete&&a.finished==roster.carCount()&&a.order.Distinct().Count()==roster.carCount(),"race finish "+roster.carCount()+" wet="+wet);
      Check(a.order.SequenceEqual(b.order)&&a.cars.Zip(b.cars,(x,y)=>x.d==y.d&&x.wear==y.wear&&x.energy==y.energy).All(x=>x),"seed repeatability "+roster.carCount()+" wet="+wet);
      Check(a.cars[roster.playerSlot(0)].stops>0&&boost&&(!wet||wetSeen),"pit/boost/weather "+roster.carCount()+" wet="+wet);
    }
    var c=new Career(custom,25);Check(c.design(1)&&c.coach(0),"career operations");
    int[] result=Enumerable.Range(0,24).OrderBy(i=>i==22?-2:i==23?-1:i).ToArray();bool[] classified=Enumerable.Repeat(true,24).ToArray();
    Check(c.record(0,result,classified)&&c.constructorPoints(11)==43&&!c.record(0,result,classified),"points and double record guard");
    Console.WriteLine("TOTAL PASS "+count);
 }
}
