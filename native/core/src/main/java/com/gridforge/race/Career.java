package com.gridforge.race;

import java.util.Arrays;

/** A persistent, independent season simulation. Currency values are millions of credits. */
public final class Career {
    public static final String[] PARTS={"Front wing","Rear wing","Floor","Cooling"};
    public static final String[] FACILITIES={"Design centre","Simulator","Pit crew academy"};
    public static final String[] SPONSORS={"Independent","Regional partner","Technology partner","Performance partner"};
    public static final int[] POINTS={25,18,15,12,10,8,6,4,2,1};
    public final int team,rounds;
    public int year=2026,round,job=-1,due,staff=1,sponsor=0;
    public double balance=38,spent=0,lastIncome=0;
    public int[] parts={0,0,0,0},facilities={1,1,1},morale={75,75},training={0,0};
    public int[] driverPoints=new int[22],lastFinish=new int[22],rivalLevel=new int[11];
    public String news="Your appointment is confirmed. Prepare the opening round.";
    public Career(int team,int rounds){this.team=team;this.rounds=rounds;}
    public boolean seasonComplete(){return round>=rounds;}
    public double cost(int part){return 3.2+parts[part]*1.35;}
    private boolean pay(double value){if(seasonComplete()||value<0||balance+1e-6<value||spent+value>95)return false;balance-=value;spent+=value;return true;}
    public boolean design(int part){if(part<0||part>=parts.length||job!=-1||parts[part]>=5||!pay(cost(part)))return false;job=part;due=round+Math.max(1,3-facilities[0]);news=PARTS[part]+" design commissioned for round "+(due+1)+".";return true;}
    public double facilityCost(int f){return 5+facilities[f]*3;}
    public boolean upgrade(int f){if(f<0||f>=3||facilities[f]>=5||!pay(facilityCost(f)))return false;facilities[f]++;news=FACILITIES[f]+" upgraded to level "+facilities[f]+".";return true;}
    public boolean hire(){if(staff>=5||!pay(2+staff*1.5))return false;staff++;news="Engineering group upgraded. Setup confidence improves.";return true;}
    public boolean coach(int d){if(d<0||d>=2||training[d]>=5||!pay(1.5))return false;training[d]++;morale[d]=Math.min(100,morale[d]+8);news="Driver coaching complete.";return true;}
    public int sponsorIncome(){return new int[]{0,2,3,5}[sponsor];}
    public boolean sign(int s){if(s<1||s>=SPONSORS.length||sponsor!=0||round!=0||seasonComplete())return false;sponsor=s;news=SPONSORS[s]+" signed for the season.";return true;}
    public float paceGain(){return (parts[0]*.0016f+parts[1]*.0015f+parts[2]*.0022f+parts[3]*.0005f);}
    public float setupGain(int d){return .009f*staff+.013f*facilities[1]+.012f*training[d]+(morale[d]-75)*.001f;}
    public float rivalGain(int source){return rivalLevel[source]*.0013f;}
    public int constructorPoints(int source){return driverPoints[source*2]+driverPoints[source*2+1];}
    public int constructorRank(int source){int rank=1;for(int i=0;i<11;i++)if(i!=source&&(constructorPoints(i)>constructorPoints(source)||constructorPoints(i)==constructorPoints(source)&&i<source))rank++;return rank;}
    public int[] driverOrder(){Integer[] ids=new Integer[22];for(int i=0;i<22;i++)ids[i]=i;Arrays.sort(ids,(a,b)->Integer.compare(driverPoints[b],driverPoints[a]));return Arrays.stream(ids).mapToInt(Integer::intValue).toArray();}
    public int[] constructorOrder(){Integer[] ids=new Integer[11];for(int i=0;i<11;i++)ids[i]=i;Arrays.sort(ids,(a,b)->Integer.compare(constructorPoints(b),constructorPoints(a)));return Arrays.stream(ids).mapToInt(Integer::intValue).toArray();}
    public boolean record(int expectedRound,int[] order,boolean[] classified){
        if(expectedRound!=round||seasonComplete()||order.length!=22||classified.length!=22)return false;
        boolean[] seen=new boolean[22];for(int id:order){if(id<0||id>=22||seen[id])return false;seen[id]=true;}
        int earned=0;
        for(int pos=0;pos<22;pos++){int id=order[pos];lastFinish[id]=classified[id]?pos+1:0;int pts=classified[id]&&pos<10?POINTS[pos]:0;driverPoints[id]+=pts;if(id/2==team){earned+=pts;int d=id%2;morale[d]=Math.max(35,Math.min(100,morale[d]+(pos<10&&classified[id]?4:-5)));}}
        lastIncome=2.4+sponsorIncome()+earned*.12;if(sponsor==3&&earned<12)lastIncome-=2;
        balance+=lastIncome;round++;
        news="Round "+round+" complete. "+earned+" points; +"+String.format(java.util.Locale.ROOT,"%.1f",lastIncome)+"M revenue.";
        if(job!=-1&&round>=due){parts[job]++;news+=" "+PARTS[job]+" upgrade fitted.";job=-1;}
        if(round%3==0)for(int i=0;i<11;i++)if(i!=team&&(i+round/3)%3!=0)rivalLevel[i]=Math.min(12,rivalLevel[i]+1);
        return true;
    }
    public boolean nextSeason(){if(!seasonComplete())return false;year++;round=0;balance+=20;spent=0;sponsor=0;driverPoints=new int[22];lastFinish=new int[22];if(job!=-1){parts[job]++;job=-1;}due=0;news="New season. Develop the car and secure a commercial partner.";return true;}
    private static String join(int[] a){StringBuilder b=new StringBuilder();for(int v:a){if(b.length()>0)b.append(',');b.append(v);}return b.toString();}
    private static int[] parse(String s,int n){String[] a=s.split(",");if(a.length!=n)throw new IllegalArgumentException();int[] b=new int[n];for(int i=0;i<n;i++)b[i]=Integer.parseInt(a[i]);return b;}
    public String encode(){return String.join(";", "1", ""+year,""+round,""+balance,""+spent,""+lastIncome,""+job,""+due,""+staff,""+sponsor,join(parts),join(facilities),join(morale),join(training),join(driverPoints),join(lastFinish),join(rivalLevel));}
    public static Career decode(int team,int rounds,String data){
        Career c=new Career(team,rounds);if(data==null||data.isEmpty())return c;
        try{String[] s=data.split(";");if(s.length!=17||!s[0].equals("1"))return c;
            c.year=Integer.parseInt(s[1]);c.round=Integer.parseInt(s[2]);c.balance=Double.parseDouble(s[3]);c.spent=Double.parseDouble(s[4]);c.lastIncome=Double.parseDouble(s[5]);c.job=Integer.parseInt(s[6]);c.due=Integer.parseInt(s[7]);c.staff=Integer.parseInt(s[8]);c.sponsor=Integer.parseInt(s[9]);
            c.parts=parse(s[10],4);c.facilities=parse(s[11],3);c.morale=parse(s[12],2);c.training=parse(s[13],2);c.driverPoints=parse(s[14],22);c.lastFinish=parse(s[15],22);c.rivalLevel=parse(s[16],11);
            if(c.round<0||c.round>rounds||c.year<2026||c.job< -1||c.job>=4||c.staff<1||c.staff>5||c.sponsor<0||c.sponsor>3||!Double.isFinite(c.balance)||c.balance<0||!Double.isFinite(c.spent)||c.spent<0)return new Career(team,rounds);
            for(int v:c.parts)if(v<0||v>5)return new Career(team,rounds);for(int v:c.facilities)if(v<1||v>5)return new Career(team,rounds);
            c.news=c.round==0?"Paddock ready for the upcoming season.":"Career restored after round "+c.round+".";
            return c;
        }catch(RuntimeException e){return new Career(team,rounds);}
    }
}
