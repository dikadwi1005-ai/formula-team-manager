using System;
using System.Globalization;
namespace Gridforge.Core {
    public enum TowerMetric { Leader, Interval, LastLap, BestLap, TyreAge, Sector, GridDelta }
    public static class BroadcastFeatures {
        public static TowerMetric Next(TowerMetric metric) => (TowerMetric)(((int)metric+1)%7);
        public static string Heading(TowerMetric metric){
            switch(metric){case TowerMetric.GridDelta:return "GRID +/-";case TowerMetric.Interval:return "INTERVAL";case TowerMetric.LastLap:return "LAST LAP";case TowerMetric.BestLap:return "BEST LAP";case TowerMetric.TyreAge:return "TYRE AGE";case TowerMetric.Sector:return "SECTOR";default:return "GAP";}
        }
        public static string LapTime(float t){
            if(!JavaMath.Finite(t)||t<=0)return "—";
            return ((int)(t/60)).ToString(CultureInfo.InvariantCulture)+":"+(t%60).ToString("00.000",CultureInfo.InvariantCulture);
        }
        // 0 unavailable, 1 slower than PB, 2 PB, 3 fastest of field.
        public static int SectorStatus(RaceSim race,RaceSim.Car car){
            int k=(car.sector+2)%3;float t=car.sectors[k];if(t<=0)return 0;
            float overall=float.PositiveInfinity;
            foreach(var other in race.cars)if(other.sectorBest[k]>0)overall=Math.Min(overall,other.sectorBest[k]);
            if(t<=overall+.001f)return 3;
            return car.sectorImproved[k]?2:1;
        }
        public static string RaceTiming(RaceSim race,int rank,TowerMetric metric,bool formation){
            var c=race.cars[race.order[rank]];var leader=race.cars[race.order[0]];
            if(formation)return RaceSim.TYRES[c.tyre].ToUpperInvariant();if(c.retired)return "DNF";
            if(metric==TowerMetric.GridDelta){int delta=c.gridPosition-rank-1;return delta>0?"+"+delta.ToString(CultureInfo.InvariantCulture):delta.ToString(CultureInfo.InvariantCulture);}
            if(metric==TowerMetric.TyreAge)return Math.Max(0,c.lap-c.stintLap[Math.Max(0,Math.Min(c.stints-1,c.stintLap.Length-1))])+" L";
            if(c.pit>=2)return "PIT";
            if(metric==TowerMetric.LastLap)return LapTime(c.last);
            if(metric==TowerMetric.BestLap)return LapTime(c.best);
            if(metric==TowerMetric.Sector){int index=(c.sector+2)%3;float value=c.sectors[index];return value>0?"S"+(index+1)+" "+value.ToString("0.00",CultureInfo.InvariantCulture):"—";}
            var reference=metric==TowerMetric.Interval&&rank>0?race.cars[race.order[rank-1]]:leader;
            bool finished=c.finish>0&&reference.finish>0;
            return TimingDisplay.Gap(rank,metric==TowerMetric.Interval?c.interval:c.gapLeader,finished?0:TimingDisplay.LapsBehind(reference.d,c.d,race.track.length),finished,c.finish-reference.finish);
        }
    }
    /// <summary>Original approximate camera rig tuning, indexed by stable team ID, not grid order or external game presets.</summary>
    public readonly struct TeamCameraProfile {
        public readonly float side, height, back, fovOffset, noseWidth, noseHeight, noseForward, rearHeight, rearBack, horizon;
        TeamCameraProfile(float side,float height,float back,float fov,float noseWidth,float noseHeight,float noseForward,float rearHeight,float rearBack,float horizon){
            this.side=side;this.height=height;this.back=back;fovOffset=fov;this.noseWidth=noseWidth;this.noseHeight=noseHeight;this.noseForward=noseForward;this.rearHeight=rearHeight;this.rearBack=rearBack;this.horizon=horizon;
        }
        public static TeamCameraProfile For(string team){
            switch(team){
                case "team-mclaren":return new TeamCameraProfile(.035f,.04f,.08f,1,.40f,.76f,1.10f,1.29f,2.20f,.72f);
                case "team-ferrari":return new TeamCameraProfile(-.025f,.015f,-.04f,-2,.42f,.78f,1.06f,1.25f,2.23f,.68f);
                case "team-red-bull-racing":return new TeamCameraProfile(.045f,.06f,.06f,2,.39f,.80f,1.17f,1.32f,2.18f,.76f);
                case "team-mercedes":return new TeamCameraProfile(0,.035f,.11f,-1,.44f,.79f,1.08f,1.28f,2.24f,.72f);
                case "team-aston-martin":return new TeamCameraProfile(-.035f,.07f,.02f,3,.41f,.82f,1.15f,1.34f,2.19f,.78f);
                case "team-alpine":return new TeamCameraProfile(.025f,.02f,.13f,0,.43f,.75f,1.12f,1.27f,2.21f,.70f);
                case "team-racing-bulls":return new TeamCameraProfile(-.02f,.055f,.03f,1,.38f,.77f,1.14f,1.30f,2.20f,.75f);
                case "team-haas":return new TeamCameraProfile(.03f,.045f,-.01f,-1,.45f,.81f,1.09f,1.28f,2.25f,.73f);
                case "team-williams":return new TeamCameraProfile(-.04f,.03f,.07f,2,.41f,.76f,1.13f,1.26f,2.22f,.74f);
                case "team-audi":return new TeamCameraProfile(.015f,.085f,.02f,-2,.44f,.83f,1.16f,1.35f,2.22f,.79f);
                case "team-cadillac":return new TeamCameraProfile(-.015f,.065f,.09f,0,.46f,.80f,1.11f,1.31f,2.26f,.77f);
                default:return new TeamCameraProfile(0,.045f,.05f,0,.42f,.79f,1.12f,1.30f,2.22f,.73f);
            }
        }
        public float Lens(float baseFov)=>RaceSim.clamp(baseFov+fovOffset,35,85);
    }
    /// <summary>Original event-driven broadcast commentary. Text is deterministic and reactive to live race events.</summary>
    public sealed class CommentaryDirector {
        RaceControl.Event last;
        int passes,lastFastest=-1,lastLeader=-1,callIndex;
        float lastFastestTime=float.PositiveInfinity;
        float nextRoutine;bool opening,finished,finalLapCalled;
        public string Observe(RaceSim race){
            if(race==null)return null;
            if(!opening){
                opening=true;passes=race.passes;
                lastLeader=race.order.Length>0?race.order[0]:-1;
                string pole=lastLeader>=0?race.driverName(lastLeader):"the front row";
                return "LIGHTS OUT AND AWAY WE GO! "+pole+" leads the charge down into Turn 1!";
            }
            var list=race.control.events;int begin=0;
            if(last!=null){int index=list.IndexOf(last);begin=index>=0?index+1:0;}
            RaceControl.Event priority=null;
            for(int i=begin;i<list.Count;i++){
                var e=list[i];last=e;
                if(e.type=="GREEN"||e.type=="VSC"||e.type=="SC"||e.type=="RED FLAG"||e.type=="DNF"||e.type=="PENALTY"||e.type=="PIT ERROR"||e.type=="CHAIN CONTACT"||e.type=="BARRIER"||e.type=="RESTART"||e.type=="RESTART PROCEDURE"||e.type=="SUSPENDED"||e.type=="REPAIR"||e.type=="YELLOW"||e.type=="WEATHER"||e.type=="LEAD"||e.type=="FAULT"||e.type=="SPIN"||e.type=="LOCKUP"||e.type=="OFF TRACK"||(e.type=="PIT STOP"&&e.car>=0))priority=e;
            }
            if(race.complete&&!finished){
                finished=true;
                string win=race.driverName(race.order[0]);
                string p2=race.order.Length>1?race.driverName(race.order[1]):"";
                return p2.Length>0?"CHEQUERED FLAG! "+win+" takes a commanding victory ahead of "+p2+"!":"CHEQUERED FLAG! "+win+" takes the win!";
            }
            int fast=BroadcastHudLayout.FastestDriver(race);
            bool newFast=fast>=0&&(fast!=lastFastest||race.cars[fast].best<lastFastestTime-.0001f);
            if(newFast){lastFastest=fast;lastFastestTime=race.cars[fast].best;}
            if(priority!=null){
                nextRoutine=race.time+8;passes=race.passes;
                return race.time<=.1f?priority.text:FormatEventCall(race,priority);
            }
            if(race.order.Length>0&&!finalLapCalled&&race.cars[race.order[0]].lap>=race.laps-1&&race.laps>=3){
                finalLapCalled=true;nextRoutine=race.time+10;
                string ldr=race.driverName(race.order[0]);
                if(race.order.Length>1){
                    float gapSec=Math.Max(0,(race.cars[race.order[0]].d-race.cars[race.order[1]].d)/Math.Max(20f,race.cars[race.order[0]].speed));
                    if(gapSec<1.6f)return "FINAL LAP! "+ldr+" is under intense pressure from "+race.driverName(race.order[1])+" — it's going down to the wire!";
                }
                return "FINAL LAP! "+ldr+" begins the last tour of the circuit!";
            }
            if(race.time<nextRoutine)return null;
            if(newFast){
                nextRoutine=race.time+11;
                return "PURPLE SECTORS! "+race.driverName(fast)+" lights up the timing screen with a "+BroadcastFeatures.LapTime(race.cars[fast].best)+"!";
            }
            if(race.order.Length>0&&race.order[0]!=lastLeader&&race.time>8){
                lastLeader=race.order[0];passes=race.passes;nextRoutine=race.time+10;
                return "NEW RACE LEADER! "+race.driverName(lastLeader)+" surges to P1 with a decisive move!";
            }
            if(race.passes>passes){
                int change=race.passes-passes;passes=race.passes;nextRoutine=race.time+12;
                return change==1?"Wheel-to-wheel action up front — the lead has just changed hands!":change+" overtakes across the pack as this race comes alive!";
            }
            if(race.order.Length>=2&&race.time>20){
                float leadGap=(race.cars[race.order[0]].d-race.cars[race.order[1]].d)/Math.Max(20f,race.cars[race.order[0]].speed);
                if(leadGap<1.1f){
                    nextRoutine=race.time+14;
                    return "DRAMA FOR THE LEAD! "+race.driverName(race.order[1])+" is right in the slipstream of "+race.driverName(race.order[0])+"!";
                }
            }
            return null;
        }
        string FormatEventCall(RaceSim race,RaceControl.Event e){
            string drv=e.car>=0&&e.car<race.cars.Length?race.driverName(e.car):"A driver";
            int v=(callIndex++)%3;
            switch(e.type){
                case "BARRIER": return "HEAVY IMPACT! "+drv+" has hit the barrier — marshals are rushing to the scene!";
                case "CHAIN CONTACT": return "CONTACT ON TRACK! "+e.text+" — carbon fibre flying!";
                case "SPIN": return v==0?"SPIN! "+drv+" loses the rear end and slides across the asphalt!":"DRAMA! "+drv+" has spun out and drops back into the pack!";
                case "LOCKUP": return "BIG LOCK-UP! Smoke pours off the front tyres of "+drv+" into the braking zone!";
                case "OFF TRACK": return drv+" runs wide off the racing line and kicks up dust!";
                case "SC": return "SAFETY CAR DEPLOYED! The Mercedes-AMG GT R is out on track — pit wall strategists are scrambling!";
                case "VSC": return "VIRTUAL SAFETY CAR! Drivers must stick to the delta — prime window for a cheap pit stop!";
                case "RED FLAG": return "RED FLAG! Session neutralized as race control brings the field back to the pit lane.";
                case "GREEN": return "GREEN FLAG! Track is clear and we are back to full racing speed!";
                case "RESTART": return "SAFETY CAR IN THIS LAP! "+race.driverName(race.order[0])+" controls the pack for the restart!";
                case "DNF": return "HEARTBREAK! "+drv+" is out of the race — "+e.text+".";
                case "PIT ERROR": return "DISASTER IN THE PIT BOX! "+drv+" suffers a costly slow stop!";
                case "PIT STOP": return v==0?"BOX BOX! "+e.text+" — watch for the undercut!":"SWIFT SERVICE! "+e.text+".";
                case "WEATHER": return "WEATHER SHIFT! "+e.text+" — tyre strategy is about to become critical!";
                case "PENALTY": return "STEWARDS DECISION: "+e.text+"!";
                case "LEAD": return "BATTLE FOR P1! "+e.text+"!";
                default: return e.text;
            }
        }
    }
}
