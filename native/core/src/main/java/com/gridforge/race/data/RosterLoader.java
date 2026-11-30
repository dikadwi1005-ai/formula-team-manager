package com.gridforge.race.data;

import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.utils.JsonReader;
import com.badlogic.gdx.utils.JsonValue;

/** JSON and file I/O boundary; the roster itself has no LibGDX dependency. */
public final class RosterLoader {
    private RosterLoader(){}
    public static SeasonRoster load(FileHandle data,int selected){
        JsonReader reader=new JsonReader();
        JsonValue t=reader.parse(data.child("grid-tuning.json"));
        if(t.getInt("schemaVersion")!=1)throw new IllegalArgumentException("Unsupported grid tuning");
        GridTuning tuning=new GridTuning(t.getFloat("gridStart"),t.getFloat("gridSpacing"),t.getFloat("gridLane"),
            t.getFloat("pitStart"),t.getFloat("pitSpacing"),t.getFloat("minPitBoxSpacing"),t.getFloat("newTeamStrength"),t.getInt("pageSize"),
            t.getInt("minName"),t.getInt("maxName"),t.getInt("minCode"),t.getInt("maxCode"),t.getInt("minNumber"),t.getInt("maxNumber"),
            t.getDouble("startingBalance"),t.getInt("startingMorale"),t.getInt("startingStaff"),t.getInt("startingFacility"));
        JsonValue v=reader.parse(data.child("season-2026.json"));
        if(v.getInt("schemaVersion")!=1||v.getInt("seasonYear")!=2026||v.get("teams").size!=11)throw new IllegalArgumentException("Invalid season roster");
        SeasonRoster.Team[] teams=new SeasonRoster.Team[11];
        int i=0;for(JsonValue team:v.get("teams"))teams[i++]=readTeam(team);
        return new SeasonRoster(teams,selected,tuning);
    }
    public static SeasonRoster.Team readTeam(JsonValue v){
        JsonValue a=v.get("drivers");if(a.size!=2)throw new IllegalArgumentException("A team must have two drivers");
        return new SeasonRoster.Team(v.getString("id"),v.getString("name"),v.getString("code"),v.getString("color"),
            v.getFloat("strength"),readDriver(a.get(0)),readDriver(a.get(1)));
    }
    private static SeasonRoster.Driver readDriver(JsonValue v){return new SeasonRoster.Driver(v.getString("id"),v.getString("name"),v.getInt("number"));}
    public static JsonValue writeTeam(SeasonRoster.Team t){
        JsonValue v=new JsonValue(JsonValue.ValueType.object);v.addChild("id",new JsonValue(t.id));v.addChild("name",new JsonValue(t.name));
        v.addChild("code",new JsonValue(t.code));v.addChild("color",new JsonValue(t.color));v.addChild("strength",new JsonValue(t.strength));
        JsonValue a=new JsonValue(JsonValue.ValueType.array);for(int i=0;i<2;i++){
            SeasonRoster.Driver d=t.driver(i);JsonValue x=new JsonValue(JsonValue.ValueType.object);x.addChild("id",new JsonValue(d.id));
            x.addChild("name",new JsonValue(d.name));x.addChild("number",new JsonValue(d.number));a.addChild(x);
        }v.addChild("drivers",a);return v;
    }
}
