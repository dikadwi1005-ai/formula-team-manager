using System;
using System.IO;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
[Serializable] public sealed class CareerSnapshot {
 public int schemaVersion=1,year,round,rounds,job,due,staff,sponsor;
 public double balance,spent,lastIncome;
 public string selectedTeamId,news;
 public string[] driverIds,teamIds;
 public int[] parts,facilities,morale,training,driverPoints,lastFinish,rivalLevel;
 public TeamIdentity custom;
 public static CareerSnapshot From(Career c){
    var s=new CareerSnapshot{year=c.year,round=c.round,rounds=c.rounds,job=c.job,due=c.due,staff=c.staff,sponsor=c.sponsor,balance=c.balance,spent=c.spent,lastIncome=c.lastIncome,news=c.news,selectedTeamId=c.roster.sourceTeam(c.team).id,parts=c.parts,facilities=c.facilities,morale=c.morale,training=c.training,driverPoints=c.driverPoints,lastFinish=c.lastFinish,rivalLevel=c.rivalLevel,custom=c.roster.custom()?c.roster.sourceTeam(11):null,driverIds=new string[c.roster.carCount()],teamIds=new string[c.roster.teamCount()]};
    for(int i=0;i<s.driverIds.Length;i++)s.driverIds[i]=c.roster.sourceDriver(i).id;
    for(int i=0;i<s.teamIds.Length;i++)s.teamIds[i]=c.roster.sourceTeam(i).id;return s;
 }
 public Career Restore(SeasonRoster r,int roundsExpected){
    if(schemaVersion!=1||rounds!=roundsExpected||selectedTeamId!=r.sourceTeam(r.selectedSource).id||driverIds.Length!=r.carCount()||teamIds.Length!=r.teamCount())throw new ArgumentException("Save schema or roster mismatch");
    for(int i=0;i<driverIds.Length;i++)if(driverIds[i]!=r.sourceDriver(i).id)throw new ArgumentException("Driver ID mismatch");
    for(int i=0;i<teamIds.Length;i++)if(teamIds[i]!=r.sourceTeam(i).id)throw new ArgumentException("Team ID mismatch");
    var c=new Career(r,rounds){year=year,round=round,job=job,due=due,staff=staff,sponsor=sponsor,balance=balance,spent=spent,lastIncome=lastIncome,news=news,parts=parts,facilities=facilities,morale=morale,training=training,driverPoints=driverPoints,lastFinish=lastFinish,rivalLevel=rivalLevel};c.validate();return c;
 }
}
public static class SaveFile {
 static string PathFor(string id)=>Path.Combine(Application.persistentDataPath,"career-"+id+".json");
 public static void Save(Career c){c.validate();var path=PathFor(c.roster.sourceTeam(c.team).id);var tmp=path+".new";string data=JsonUtility.ToJson(CareerSnapshot.From(c),true);File.WriteAllText(tmp,data);if(File.Exists(path)){File.Copy(path,path+".bak",true);File.Replace(tmp,path,null);}else File.Move(tmp,path);}
 public static Career Load(SeasonRoster r,int rounds){var path=PathFor(r.sourceTeam(r.selectedSource).id);if(!File.Exists(path))return new Career(r,rounds);return JsonUtility.FromJson<CareerSnapshot>(File.ReadAllText(path)).Restore(r,rounds);}
 public static void SaveCustom(TeamIdentity t){string p=Path.Combine(Application.persistentDataPath,"custom-team.json");if(File.Exists(p))throw new InvalidOperationException("Team already created");File.WriteAllText(p,JsonUtility.ToJson(t,true));}
 public static TeamIdentity ReadCustom(){string p=Path.Combine(Application.persistentDataPath,"custom-team.json");return File.Exists(p)?JsonUtility.FromJson<TeamIdentity>(File.ReadAllText(p)):null;}
}
}
