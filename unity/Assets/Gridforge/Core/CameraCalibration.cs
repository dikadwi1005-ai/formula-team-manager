using System;
namespace Gridforge.Core {
/// <summary>Mobile camera calibration, relative to the independently authored
/// team mount. Values are bounded to keep the camera near the car.</summary>
[Serializable] public struct CameraCalibration {
    public float side,height,forward,pitch,yaw,roll,fov,stabilization,pitchDamp,yawDamp,shake;
    public static CameraCalibration Default=>new CameraCalibration{stabilization=1,pitchDamp=.68f};
    static float Finite(float v,float fallback)=>JavaMath.Finite(v)?v:fallback;
    public CameraCalibration Bounded(){
        var c=this;
        c.side=RaceSim.clamp(Finite(c.side,0),-.25f,.25f);
        c.height=RaceSim.clamp(Finite(c.height,0),-.20f,.35f);
        c.forward=RaceSim.clamp(Finite(c.forward,0),-.30f,.30f);
        c.pitch=RaceSim.clamp(Finite(c.pitch,0),-18,18);
        c.yaw=RaceSim.clamp(Finite(c.yaw,0),-25,25);
        c.roll=RaceSim.clamp(Finite(c.roll,0),-18,18);
        c.fov=RaceSim.clamp(Finite(c.fov,0),-18,18);
        c.stabilization=RaceSim.clamp(Finite(c.stabilization,1),0,1);
        c.pitchDamp=RaceSim.clamp(Finite(c.pitchDamp,.68f),0,1);
        c.yawDamp=RaceSim.clamp(Finite(c.yawDamp,0),0,1);
        c.shake=RaceSim.clamp(Finite(c.shake,0),0,1);
        return c;
    }
    public float Value(int field){
        switch(field){case 0:return side;case 1:return height;case 2:return forward;case 3:return pitch;case 4:return yaw;case 5:return roll;case 6:return fov;case 7:return stabilization;case 8:return pitchDamp;case 9:return yawDamp;case 10:return shake;default:throw new ArgumentOutOfRangeException(nameof(field));}
    }
    public CameraCalibration Change(int field,float value){
        var c=this;
        switch(field){case 0:c.side=value;break;case 1:c.height=value;break;case 2:c.forward=value;break;case 3:c.pitch=value;break;case 4:c.yaw=value;break;case 5:c.roll=value;break;case 6:c.fov=value;break;case 7:c.stabilization=value;break;case 8:c.pitchDamp=value;break;case 9:c.yawDamp=value;break;case 10:c.shake=value;break;default:throw new ArgumentOutOfRangeException(nameof(field));}
        return c.Bounded();
    }
    public float Lens(float baseline)=>RaceSim.clamp(baseline+fov,35,85);
    public static string Key(string team,int mode){
        if(!BroadcastHudLayout.IsOnboard(mode)||string.IsNullOrWhiteSpace(team))throw new ArgumentException("Onboard calibration requires a stable team and mount");
        return "gridforge.camera.v1."+team+"."+mode;
    }
}
}
