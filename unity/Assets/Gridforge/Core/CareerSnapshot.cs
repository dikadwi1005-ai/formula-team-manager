using System;
namespace Gridforge.Core {
[Serializable] public sealed class CareerSnapshot {
 public int schemaVersion=2,year,round,rounds,job,due,staff,sponsor;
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
    bool migrate=schemaVersion==1&&rounds==ActiveCalendar.LegacyRoundCount&&roundsExpected==ActiveCalendar.RoundCount;
    if((schemaVersion!=1&&schemaVersion!=2)||(!migrate&&rounds!=roundsExpected)||selectedTeamId!=r.sourceTeam(r.selectedSource).id||
       driverIds==null||teamIds==null||driverIds.Length!=r.carCount()||teamIds.Length!=r.teamCount())
        throw new ArgumentException("Save schema or roster mismatch");
    for(int i=0;i<driverIds.Length;i++)if(driverIds[i]!=r.sourceDriver(i).id)throw new ArgumentException("Driver ID mismatch");
    for(int i=0;i<teamIds.Length;i++)if(teamIds[i]!=r.sourceTeam(i).id)throw new ArgumentException("Team ID mismatch");
    var original=Materialize(r,rounds,round,due);original.validate();
    if(!migrate)return original;
    // The removed round was first. Preserve every already-scored point and financial result;
    // map the next round to the same remaining venue. Unstarted saves remain at round zero.
    int migratedRound=Math.Max(0,round-1);
    int migratedDue=job!=-1?migratedRound+Math.Max(0,due-round):Math.Max(0,due-1);
    var migrated=Materialize(r,roundsExpected,migratedRound,migratedDue);
    migrated.validate();return migrated;
 }
 Career Materialize(SeasonRoster r,int total,int nextRound,int designDue){
    return new Career(r,total){year=year,round=nextRound,job=job,due=designDue,staff=staff,sponsor=sponsor,balance=balance,spent=spent,lastIncome=lastIncome,news=news,parts=parts,facilities=facilities,morale=morale,training=training,driverPoints=driverPoints,lastFinish=lastFinish,rivalLevel=rivalLevel};
 }

}
}
