package com.gridforge.race.save;

import com.badlogic.gdx.utils.*;
import com.gridforge.race.Career;
import com.gridforge.race.data.*;

/** Versioned JSON; entrant statistics are keyed by permanent IDs, never race slots. */
public final class CareerSaveV2 {
    private CareerSaveV2(){}
    private static JsonValue obj(){return new JsonValue(JsonValue.ValueType.object);}
    private static void add(JsonValue v,String k,String x){v.addChild(k,new JsonValue(x));}
    private static void add(JsonValue v,String k,long x){v.addChild(k,new JsonValue(x));}
    private static void add(JsonValue v,String k,double x){v.addChild(k,new JsonValue(x));}
    private static void add(JsonValue v,String k,int[] a){JsonValue j=new JsonValue(JsonValue.ValueType.array);for(int x:a)j.addChild(new JsonValue(x));v.addChild(k,j);}
    public static String encode(Career c){
        c.validate();SeasonRoster r=c.roster;JsonValue v=obj();
        add(v,"schemaVersion",2);add(v,"mode",r.custom()?"CUSTOM":"STANDARD");add(v,"selectedTeamId",r.sourceTeam(c.team).id);
        add(v,"year",c.year);add(v,"round",c.round);add(v,"rounds",c.rounds);add(v,"rulesVersion",1);add(v,"tuningVersion",1);
        add(v,"balance",c.balance);add(v,"spent",c.spent);add(v,"lastIncome",c.lastIncome);
        add(v,"job",c.job);add(v,"due",c.due);add(v,"staff",c.staff);add(v,"sponsor",c.sponsor);
        add(v,"parts",c.parts);add(v,"facilities",c.facilities);add(v,"morale",c.morale);add(v,"training",c.training);add(v,"news",c.news);
        JsonValue d=obj(),t=obj();
        for(int i=0;i<r.carCount();i++){JsonValue a=obj();add(a,"points",c.driverPoints[i]);add(a,"lastFinish",c.lastFinish[i]);d.addChild(r.sourceDriver(i).id,a);}
        for(int i=0;i<r.teamCount();i++){JsonValue a=obj();add(a,"rivalLevel",c.rivalLevel[i]);t.addChild(r.sourceTeam(i).id,a);}
        v.addChild("driverStats",d);v.addChild("teamStats",t);
        if(r.custom())v.addChild("customTeam",RosterLoader.writeTeam(r.sourceTeam(11)));
        return v.toJson(JsonWriter.OutputType.json);
    }
    public static Career decode(SeasonRoster roster,int rounds,String data){
        JsonValue v=new JsonReader().parse(data);
        if(v.getInt("schemaVersion")!=2||v.getInt("rulesVersion")!=1||v.getInt("tuningVersion")!=1||
            v.getInt("rounds")!=rounds||!v.getString("mode").equals(roster.custom()?"CUSTOM":"STANDARD")||
            !v.getString("selectedTeamId").equals(roster.sourceTeam(roster.selectedSource).id))
            throw new IllegalArgumentException("Unsupported or mismatched career save");
        if(roster.custom()){
            SeasonRoster.Team t=RosterLoader.readTeam(v.get("customTeam"));
            SeasonRoster.Team expected=roster.sourceTeam(11);
            if(!RosterLoader.writeTeam(t).toJson(JsonWriter.OutputType.json).equals(RosterLoader.writeTeam(expected).toJson(JsonWriter.OutputType.json)))
                throw new IllegalArgumentException("Custom identity mismatch");
        }
        Career c=new Career(roster,rounds);
        c.year=v.getInt("year");c.round=v.getInt("round");c.balance=v.getDouble("balance");c.spent=v.getDouble("spent");c.lastIncome=v.getDouble("lastIncome");
        c.job=v.getInt("job");c.due=v.getInt("due");c.staff=v.getInt("staff");c.sponsor=v.getInt("sponsor");
        c.parts=v.get("parts").asIntArray();c.facilities=v.get("facilities").asIntArray();c.morale=v.get("morale").asIntArray();c.training=v.get("training").asIntArray();c.news=v.getString("news");
        JsonValue d=v.get("driverStats"),t=v.get("teamStats");
        if(d.size!=roster.carCount()||t.size!=roster.teamCount())throw new IllegalArgumentException("Save grid mismatch");
        for(int i=0;i<roster.carCount();i++){JsonValue a=d.get(roster.sourceDriver(i).id);c.driverPoints[i]=a.getInt("points");c.lastFinish[i]=a.getInt("lastFinish");}
        for(int i=0;i<roster.teamCount();i++)c.rivalLevel[i]=t.get(roster.sourceTeam(i).id).getInt("rivalLevel");
        c.validate();return c;
    }
}
