package com.gridforge.race.data;

import java.util.*;

/** An immutable, per-career roster. Source indices are stable for a season;
 * simulation slots preserve the legacy player-pair permutation. */
public final class SeasonRoster {
    public static final class Driver {
        public final String id,name; public final int number;
        public Driver(String id,String name,int number){this.id=Objects.requireNonNull(id);this.name=Objects.requireNonNull(name);this.number=number;}
    }
    public static final class Team {
        public final String id,name,code,color;public final float strength;
        public final Driver first,second;
        public Team(String id,String name,String code,String color,float strength,Driver first,Driver second){
            this.id=Objects.requireNonNull(id);this.name=Objects.requireNonNull(name);this.code=Objects.requireNonNull(code);
            this.color=Objects.requireNonNull(color);this.strength=strength;this.first=Objects.requireNonNull(first);this.second=Objects.requireNonNull(second);
        }
        public Driver driver(int seat){if(seat==0)return first;if(seat==1)return second;throw new IllegalArgumentException("Invalid seat");}
    }
    private final Team[] teams; private final int[] sourceBySlot,slotBySource;
    public final int selectedSource;public final GridTuning tuning;
    public SeasonRoster(Team[] teams,int selectedSource,GridTuning tuning){
        Objects.requireNonNull(teams);this.tuning=Objects.requireNonNull(tuning);this.teams=teams.clone();
        if(teams.length!=11&&teams.length!=12||selectedSource<0||selectedSource>=teams.length||teams.length==12&&selectedSource!=11)
            throw new IllegalArgumentException("Invalid team count or selection");
        this.selectedSource=selectedSource;
        Set<String> ids=new HashSet<>(),codes=new HashSet<>();Set<Integer> numbers=new HashSet<>();
        for(Team team:this.teams){
            if(team==null||team.id.trim().isEmpty()||team.name.trim().isEmpty()||!ids.add(team.id)||!codes.add(team.code.toUpperCase(Locale.ROOT))||
                !team.color.matches("[0-9a-fA-F]{6}")||!Float.isFinite(team.strength)||team.strength<=0)
                throw new IllegalArgumentException("Invalid team identity");
            for(int s=0;s<2;s++){Driver d=team.driver(s);
                if(d.id.trim().isEmpty()||d.name.trim().isEmpty()||d.number<1||d.number>99||!ids.add(d.id)||!numbers.add(d.number))
                    throw new IllegalArgumentException("Driver ID/number is invalid or already used");
            }
        }
        sourceBySlot=new int[teams.length];slotBySource=new int[teams.length];
        for(int i=0;i<teams.length;i++){int src=i==3?selectedSource:i==selectedSource?3:i;sourceBySlot[i]=src;slotBySource[src]=i;}
    }
    public int teamCount(){return teams.length;}
    public int carCount(){return teamCount()*2;}
    public boolean custom(){return teamCount()==12;}
    public Team sourceTeam(int index){return teams[index];}
    public Driver sourceDriver(int index){return teams[index/2].driver(index%2);}
    public int sourceTeamIndex(int slot){return sourceBySlot[slot];}
    public int sourceDriverIndex(int slot){return sourceTeamIndex(slot/2)*2+slot%2;}
    public int slotForSourceDriver(int index){return slotBySource[index/2]*2+index%2;}
    public Team slotTeam(int slot){return sourceTeam(sourceTeamIndex(slot));}
    public Driver slotDriver(int slot){return sourceDriver(sourceDriverIndex(slot));}
    public int playerSlot(int seat){if(seat<0||seat>1)throw new IllegalArgumentException("Invalid seat");return slotBySource[selectedSource]*2+seat;}
    public int playerTeamSlot(){return slotBySource[selectedSource];}
    public boolean isPlayer(int slot){return slot>=0&&slot<carCount()&&sourceTeamIndex(slot/2)==selectedSource;}
    public SeasonRoster standard(int selected){return new SeasonRoster(Arrays.copyOf(teams,11),selected,tuning);}
    public SeasonRoster withCustom(Team custom){
        Team[] typed=Arrays.copyOf(teams,12);validateCustom(custom,tuning);typed[11]=custom;
        return new SeasonRoster(typed,11,tuning);
    }
    public static Team createCustom(GridTuning t,String teamName,String code,String color,String firstName,int firstNumber,String secondName,int secondNumber){
        Team team=new Team("team-"+UUID.randomUUID(),teamName.trim(),code.trim().toUpperCase(Locale.ROOT),color.trim().replaceFirst("^#",""),t.newTeamStrength,
          new Driver("driver-"+UUID.randomUUID(),firstName.trim(),firstNumber),new Driver("driver-"+UUID.randomUUID(),secondName.trim(),secondNumber));
        validateCustom(team,t);return team;
    }
    public static void validateCustom(Team team,GridTuning t){
        if(team.name.length()<t.minName||team.name.length()>t.maxName)throw new IllegalArgumentException("Team name must have "+t.minName+"–"+t.maxName+" characters.");
        if(!team.code.matches("[A-Z0-9]{"+t.minCode+","+t.maxCode+"}"))throw new IllegalArgumentException("Team code must have "+t.minCode+"–"+t.maxCode+" letters or digits.");
        if(!team.color.matches("[0-9a-fA-F]{6}"))throw new IllegalArgumentException("Colour must be a six-digit hex value.");
        for(int s=0;s<2;s++){Driver d=team.driver(s);
            if(d.name.length()<t.minName||d.name.length()>t.maxName)throw new IllegalArgumentException("Driver names must have "+t.minName+"–"+t.maxName+" characters.");
            if(d.number<t.minNumber||d.number>t.maxNumber)throw new IllegalArgumentException("Racing number must be "+t.minNumber+"–"+t.maxNumber+".");
        }
        if(team.first.name.equalsIgnoreCase(team.second.name))throw new IllegalArgumentException("Driver names must be different.");
    }
}
