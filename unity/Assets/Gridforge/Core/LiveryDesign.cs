using System;
namespace Gridforge.Core {
/// <summary>Original, repeatable paint layouts in normalized chassis coordinates.
/// Describes multi-zone F1-inspired color blocking (sidepod sweep, stripe, spine,
/// tail carbon, nose-cone accent band, and sidepod racing slash).</summary>
public readonly struct LiveryDesign {
    public readonly float Edge,Sweep,Curve,Stripe,Spine,Tail,NoseBand,SideSlash;
    public LiveryDesign(float edge,float sweep,float curve,float stripe,float spine,float tail,float noseBand=0f,float sideSlash=0f){
        Edge=edge;Sweep=sweep;Curve=curve;Stripe=stripe;Spine=spine;Tail=tail;NoseBand=noseBand;SideSlash=sideSlash;
    }
    public static LiveryDesign ForTeam(string id){
        switch(id){
            case "team-mclaren":return new LiveryDesign(.52f,-.36f,.08f,.055f,.0f,.20f,.84f,.42f);
            case "team-ferrari":return new LiveryDesign(.64f,.42f,-.06f,.045f,.062f,.14f,.88f,.55f);
            case "team-red-bull-racing":return new LiveryDesign(.56f,-.22f,.13f,.068f,.052f,.22f,.80f,.48f);
            case "team-mercedes":return new LiveryDesign(.47f,.26f,.08f,.054f,.032f,.18f,.85f,.50f);
            case "team-aston-martin":return new LiveryDesign(.68f,-.28f,-.03f,.044f,0,.17f,.86f,.38f);
            case "team-alpine":return new LiveryDesign(.43f,-.43f,.11f,.084f,.065f,.25f,.82f,.52f);
            case "team-racing-bulls":return new LiveryDesign(.58f,.38f,.05f,.048f,.085f,.19f,.83f,.46f);
            case "team-haas":return new LiveryDesign(.63f,-.55f,-.06f,.076f,0,.14f,.87f,.44f);
            case "team-williams":return new LiveryDesign(.49f,.48f,.07f,.046f,.057f,.21f,.84f,.40f);
            case "team-audi":return new LiveryDesign(.55f,-.12f,-.10f,.086f,0,.28f,.81f,.58f);
            case "team-cadillac":return new LiveryDesign(.42f,.35f,.12f,.038f,.038f,.24f,.85f,.45f);
            default:return new LiveryDesign(.51f,-.25f,.06f,.052f,.048f,.16f,.84f,.46f);
        }
    }
    public float Boundary(float z)=>RaceSim.clamp(Edge+Sweep*(z-.5f)+Curve*(float)Math.Sin(z*Math.PI),.20f,.82f);
    static float Smooth(float a,float b,float x)=>Track.Smooth01((x-a)/(b-a));
    // First weight selects side/tail finish; second selects the continuous accent stripe.
    public (float side,float accent) Weights(float x,float z){
        x=Math.Abs(x);z=RaceSim.clamp(z,0,1);float boundary=Boundary(z);
        float side=Math.Max(Smooth(boundary-.018f,boundary+.018f,x),1-Smooth(Tail-.025f,Tail+.025f,z));
        float stripe=(1-Smooth(Stripe*.5f,Stripe*.5f+.016f,Math.Abs(x-boundary)))*Smooth(Tail-.02f,Tail+.04f,z);
        float spine=Spine>0?(1-Smooth(Spine,Spine+.015f,x))*Smooth(.30f,.34f,z)*(1-Smooth(.88f,.92f,z)):0;
        return (side,Math.Max(stripe,spine));
    }
}
}
