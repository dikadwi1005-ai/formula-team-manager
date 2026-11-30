package com.gridforge.race.save;

import com.badlogic.gdx.Preferences;
import com.badlogic.gdx.utils.*;
import com.gridforge.race.Career;
import com.gridforge.race.data.*;

/** Non-destructive migration. A corrupt primary never becomes a fresh saved career. */
public final class CareerSaveStore {
    private final Preferences prefs;
    private final int rounds;
    public static final String CUSTOM_PROFILE="custom-team-v2";
    public static final class Load {
        public final Career career; public final String warning; public final boolean blocked;
        Load(Career c,String warning,boolean blocked){this.career=c;this.warning=warning;this.blocked=blocked;}
    }
    public CareerSaveStore(Preferences prefs,int rounds){this.prefs=prefs;this.rounds=rounds;}
    public static String key(SeasonRoster r){return "career-v2-"+(r.custom()?"custom-":"standard-")+r.sourceTeam(r.selectedSource).id;}
    public SeasonRoster.Team readCustom(){
        String data=prefs.getString(CUSTOM_PROFILE,"");
        return data.isEmpty()?null:RosterLoader.readTeam(new JsonReader().parse(data));
    }
    public void writeCustom(SeasonRoster r){
        if(!r.custom()||prefs.contains(CUSTOM_PROFILE))throw new IllegalStateException("Custom team already exists");
        save(new Career(r,rounds));
        String data=RosterLoader.writeTeam(r.sourceTeam(11)).toJson(JsonWriter.OutputType.json);
        prefs.putString(CUSTOM_PROFILE,data).flush();
        if(!prefs.getString(CUSTOM_PROFILE,"").equals(data))throw new IllegalStateException("Cannot save custom identity");
    }
    public Load load(SeasonRoster r){
        String key=key(r),data=prefs.getString(key,"");String legacy=r.custom()?"":prefs.getString("career-"+r.selectedSource,"");
        if(!data.isEmpty()){
            try{return new Load(CareerSaveV2.decode(r,rounds,data),"",false);}
            catch(RuntimeException ex){
                String backup=prefs.getString(key+".backup","");
                if(!backup.isEmpty())try{return new Load(CareerSaveV2.decode(r,rounds,backup),"Save recovery: backup available; original preserved.",true);}catch(RuntimeException ignored){}
                if(!legacy.isEmpty())try{return new Load(Career.decodeLegacyStrict(r,rounds,legacy),"Save recovery: legacy preserved. Career is read-only.",true);}catch(RuntimeException ignored){}
                return new Load(new Career(r,rounds),"Save unreadable. Original preserved; career locked.",true);
            }
        }
        if(!legacy.isEmpty()){
            try{Career migrated=Career.decodeLegacyStrict(r,rounds,legacy);save(migrated);return new Load(migrated,"Legacy career migrated; original retained.",false);}
            catch(RuntimeException ex){return new Load(new Career(r,rounds),"Legacy save unreadable. Original preserved; career locked.",true);}
        }
        return new Load(new Career(r,rounds),"",false);
    }
    public void save(Career c){
        String key=key(c.roster),data=CareerSaveV2.encode(c);
        CareerSaveV2.decode(c.roster,rounds,data);
        String old=prefs.getString(key,"");
        if(!old.isEmpty()){CareerSaveV2.decode(c.roster,rounds,old);prefs.putString(key+".backup",old);}
        prefs.putString(key,data).flush();
        String saved=prefs.getString(key,"");
        if(!data.equals(saved))throw new IllegalStateException("Career write not verified");
        CareerSaveV2.decode(c.roster,rounds,saved);
    }
    public boolean hasBackup(SeasonRoster r){
        try{String b=prefs.getString(key(r)+".backup","");if(b.isEmpty())return false;CareerSaveV2.decode(r,rounds,b);return true;}catch(RuntimeException e){return false;}
    }
    public void restoreBackup(SeasonRoster r){
        String key=key(r),backup=prefs.getString(key+".backup","");
        if(backup.isEmpty())throw new IllegalStateException("No valid backup");
        CareerSaveV2.decode(r,rounds,backup);
        String old=prefs.getString(key,"");if(!old.isEmpty())prefs.putString(key+".recovery",old);
        prefs.putString(key,backup).flush();
        CareerSaveV2.decode(r,rounds,prefs.getString(key,""));
    }
}
