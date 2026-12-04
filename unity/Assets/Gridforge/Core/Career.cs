using System;
using System.Collections.Generic;
using System.Linq;
namespace Gridforge.Core {
/** A persistent, independent season simulation. Currency values are millions of credits. */
public sealed class Career {
    public static readonly string[] PARTS={"Front wing","Rear wing","Floor","Cooling"};
    public static readonly string[] FACILITIES={"Design centre","Simulator","Pit crew academy"};
    public static readonly string[] SPONSORS={"Independent","Regional partner","Technology partner","Performance partner"};
    public static readonly int[] POINTS={25,18,15,12,10,8,6,4,2,1};
    public readonly int team,rounds;
    public readonly SeasonRoster roster;
    public int year=2026,round,job=-1,due,staff=1,sponsor=0;
    public double balance=38,spent=0,lastIncome=0;
    public int[] parts={0,0,0,0},facilities={1,1,1},morale={75,75},training={0,0};
    public int[] driverPoints,lastFinish,rivalLevel;
    public string news="Your appointment is confirmed. Prepare the opening round.";
    public Career(SeasonRoster roster,int rounds){
        this.roster=roster;this.team=roster.selectedSource;this.rounds=rounds;
        driverPoints=new int[roster.carCount()];lastFinish=new int[roster.carCount()];rivalLevel=new int[roster.teamCount()];
        balance=roster.tuning.startingBalance;staff=roster.tuning.startingStaff;Array.Fill(facilities,roster.tuning.startingFacility);Array.Fill(morale,roster.tuning.startingMorale);
    }
    public bool seasonComplete(){return round>=rounds;}
    public double cost(int part){return 3.2+parts[part]*1.35;}
    private bool pay(double value){if(seasonComplete()||value<0||balance+1e-6<value||spent+value>95)return false;balance-=value;spent+=value;return true;}
    public bool design(int part){if(part<0||part>=parts.Length||job!=-1||parts[part]>=5||!pay(cost(part)))return false;job=part;due=round+Math.Max(1,3-facilities[0]);news=PARTS[part]+" design commissioned for round "+(due+1)+".";return true;}
    public double facilityCost(int f){return 5+facilities[f]*3;}
    public bool upgrade(int f){if(f<0||f>=3||facilities[f]>=5||!pay(facilityCost(f)))return false;facilities[f]++;news=FACILITIES[f]+" upgraded to level "+facilities[f]+".";return true;}
    public bool hire(){if(staff>=5||!pay(2+staff*1.5))return false;staff++;news="Engineering group upgraded. Setup confidence improves.";return true;}
    public bool coach(int d){if(d<0||d>=2||training[d]>=5||!pay(1.5))return false;training[d]++;morale[d]=Math.Min(100,morale[d]+8);news="Driver coaching complete.";return true;}
    public int sponsorIncome(){return (new int[]{0,2,3,5})[sponsor];}
    public bool sign(int s){if(s<1||s>=SPONSORS.Length||sponsor!=0||round!=0||seasonComplete())return false;sponsor=s;news=SPONSORS[s]+" signed for the season.";return true;}
    public float paceGain(){return (parts[0]*.0016f+parts[1]*.0015f+parts[2]*.0022f+parts[3]*.0005f);}
    public float setupGain(int d){return .009f*staff+.013f*facilities[1]+.012f*training[d]+(morale[d]-75)*.001f;}
    public float rivalGain(int source){return TeamRaceProfile.RivalGain(source,rivalLevel[source]);}
    public int constructorPoints(int source){return driverPoints[source*2]+driverPoints[source*2+1];}
    public int constructorRank(int source){int rank=1;for(int i=0;i<roster.teamCount();i++)if(i!=source&&(constructorPoints(i)>constructorPoints(source)||constructorPoints(i)==constructorPoints(source)&&i<source))rank++;return rank;}
    public int[] driverOrder(){return Enumerable.Range(0,roster.carCount()).OrderByDescending(i=>driverPoints[i]).ThenBy(i=>i).ToArray();}
    public int[] constructorOrder(){return Enumerable.Range(0,roster.teamCount()).OrderByDescending(i=>constructorPoints(i)).ThenBy(i=>i).ToArray();}
    public bool record(int expectedRound,int[] order,bool[] classified){
        if(expectedRound!=round||seasonComplete()||order.Length!=roster.carCount()||classified.Length!=roster.carCount())return false;
        bool[] seen=new bool[roster.carCount()];foreach(int id in order){if(id<0||id>=roster.carCount()||seen[id])return false;seen[id]=true;}
        int earned=0;
        for(int pos=0;pos<roster.carCount();pos++){int id=order[pos];lastFinish[id]=classified[id]?pos+1:0;int pts=classified[id]&&pos<10?POINTS[pos]:0;driverPoints[id]+=pts;if(id/2==team){earned+=pts;int d=id%2;morale[d]=Math.Max(35,Math.Min(100,morale[d]+(pos<10&&classified[id]?4:-5)));}}
        lastIncome=2.4+sponsorIncome()+earned*.12;if(sponsor==3&&earned<12)lastIncome-=2;
        balance+=lastIncome;round++;
        news="Round "+round+" complete. "+earned+" points; +"+lastIncome.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)+"M revenue.";
        if(job!=-1&&round>=due){parts[job]++;news+=" "+PARTS[job]+" upgrade fitted.";job=-1;}
        for(int i=0;i<roster.teamCount();i++)if(i!=team&&TeamRaceProfile.UpgradeDue(i,round,constructorRank(i),roster.teamCount()))rivalLevel[i]=Math.Min(12,rivalLevel[i]+1);
        return true;
    }
    public bool nextSeason(){if(!seasonComplete())return false;year++;round=0;balance+=20;spent=0;sponsor=0;driverPoints=new int[roster.carCount()];lastFinish=new int[roster.carCount()];if(job!=-1){parts[job]++;job=-1;}due=0;news="New season. Develop the car and secure a commercial partner.";return true;}
    public void validate(){
        if(round<0||round>rounds||year<2026||job< -1||job>=4||due<0||staff<1||staff>5||sponsor<0||sponsor>3||
           !JavaMath.Finite(balance)||balance<0||!JavaMath.Finite(spent)||spent<0||!JavaMath.Finite(lastIncome)||
           parts==null||facilities==null||morale==null||training==null||driverPoints==null||lastFinish==null||rivalLevel==null||
           parts.Length!=4||facilities.Length!=3||morale.Length!=2||training.Length!=2||
           driverPoints.Length!=roster.carCount()||lastFinish.Length!=roster.carCount()||rivalLevel.Length!=roster.teamCount())
            throw new ArgumentException("Invalid career state");
        foreach(int v in parts)if(v<0||v>5)throw new ArgumentException("Invalid part");
        foreach(int v in facilities)if(v<1||v>5)throw new ArgumentException("Invalid facility");
        foreach(int v in morale)if(v<0||v>100)throw new ArgumentException("Invalid morale");
        foreach(int v in training)if(v<0||v>5)throw new ArgumentException("Invalid training");
        foreach(int v in driverPoints)if(v<0)throw new ArgumentException("Invalid points");
        foreach(int v in lastFinish)if(v<0||v>roster.carCount())throw new ArgumentException("Invalid finish position");
        foreach(int v in rivalLevel)if(v<0||v>12)throw new ArgumentException("Invalid rival level");
    }
}

}
