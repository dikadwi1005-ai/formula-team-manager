using System;
namespace Gridforge.Core {
/// <summary>Physical screen bounds and UI content safe rectangle are separate.</summary>
public static class SafeLayout {
    public static float[] Bounds(float width,float height,float x,float y,float w,float h){
        if(width<=0||height<=0)return new[]{0f,0f,1f,1f};
        float left=RaceSim.clamp(x,0,width),bottom=RaceSim.clamp(y,0,height);
        float right=RaceSim.clamp(x+w,left,width),top=RaceSim.clamp(y+h,bottom,height);
        if(right-left<1||top-bottom<1)return new[]{0f,0f,1f,1f};
        // On tablets or narrow landscape, retain usable height-to-width proportions.
        // The backdrop remains full-bleed, independent of this fitting step.
        float maxHeight=(right-left)/1.55f;if(top-bottom>maxHeight){float middle=(bottom+top)*.5f;bottom=middle-maxHeight*.5f;top=middle+maxHeight*.5f;}
        return new[]{left/width,bottom/height,right/width,top/height};
    }
}
}
