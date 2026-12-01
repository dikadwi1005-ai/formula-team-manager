using System;
namespace Gridforge.Core {
/// <summary>Original, repeatable paint layouts in normalized chassis coordinates.
/// This describes decorative regions, not official liveries or third-party mod textures.</summary>
public readonly struct LiveryDesign {
    public readonly float Edge,Sweep,Curve,Stripe,Spine,Tail;
    public LiveryDesign(float edge,float sweep,float curve,float stripe,float spine,float tail){
        Edge=edge;Sweep=sweep;Curve=curve;Stripe=stripe;Spine=spine;Tail=tail;
    }
    public static LiveryDesign ForTeam(string id){
        switch(id){
            case "team-mclaren":return new LiveryDesign(.52f,-.36f,.08f,.047f,.0f,.20f);
            case "team-ferrari":return new LiveryDesign(.63f,.42f,-.06f,.035f,.060f,.14f);
            case "team-red-bull-racing":return new LiveryDesign(.56f,-.22f,.13f,.060f,.045f,.22f);
            case "team-mercedes":return new LiveryDesign(.47f,.26f,.08f,.048f,.027f,.18f);
            case "team-aston-martin":return new LiveryDesign(.68f,-.28f,-.03f,.036f,0,.17f);
            case "team-alpine":return new LiveryDesign(.43f,-.43f,.11f,.080f,.065f,.25f);
            case "team-racing-bulls":return new LiveryDesign(.58f,.38f,.05f,.040f,.085f,.19f);
            case "team-haas":return new LiveryDesign(.63f,-.55f,-.06f,.076f,0,.14f);
            case "team-williams":return new LiveryDesign(.49f,.48f,.07f,.042f,.057f,.21f);
            case "team-audi":return new LiveryDesign(.55f,-.12f,-.10f,.086f,0,.28f);
            case "team-cadillac":return new LiveryDesign(.42f,.35f,.12f,.032f,.035f,.24f);
            default:return new LiveryDesign(.51f,-.25f,.06f,.052f,.048f,.16f);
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
