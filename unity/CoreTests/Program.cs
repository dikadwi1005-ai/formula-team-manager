using System;
using System.IO;
using System.Collections;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Gridforge.Core;
static class Program {
 static int count;
 static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);count++;Console.WriteLine("PASS "+name);}
 static JsonSerializerOptions json=new(){IncludeFields=true};
 static T Data<T>(string path)=>JsonSerializer.Deserialize<T>(File.ReadAllText(path),json);
 static Track ReadTrack(string root,string k,RacingLineTuning tuning=null){using var f=File.OpenRead(Path.Combine(root,k+".venue.track"));using var gz=new GZipStream(f,CompressionMode.Decompress);return new Track(k,JsonSerializer.Deserialize<VenueData>(gz,json),tuning);}
 static IEnumerator LaunchSteps(bool fail,Action onDispose){
    try{yield return null;yield return "grid";if(fail)throw new InvalidOperationException("model missing");yield return "camera";}finally{onDispose();}
 }
 static void MotionChecks(){
    var calibration=CameraCalibration.Default;
    Check(calibration.side==0&&calibration.stabilization==1&&Math.Abs(calibration.pitchDamp-.68f)<.001f&&calibration.Lens(62)==62,"default camera preserves existing team optics");
    var adjusted=calibration.Change(0,9).Change(3,-90).Change(6,90).Change(9,float.NaN);
    Check(adjusted.side==.25f&&adjusted.pitch==-18&&adjusted.Lens(75)==85&&adjusted.yawDamp==0,"camera editor bounds and non-finite recovery");
    Check(CameraCalibration.Key("team-ferrari",2)!=CameraCalibration.Key("team-ferrari",8)&&CameraCalibration.Key("team-ferrari",2)!=CameraCalibration.Key("team-mclaren",2),"team and camera settings independent");

    var pitStart=PitServiceMotion.At(0);var pitWork=PitServiceMotion.At(.46f);var pitEnd=PitServiceMotion.At(1);
    Check(pitStart.approach==0&&pitStart.work==0&&pitWork.approach>.99f&&pitWork.work>.99f&&pitWork.swap>0&&pitWork.swap<1&&pitEnd.clear==1&&pitEnd.lift==0,"pit service presentation phases and release");
    Check(Math.Abs(PitServiceMotion.Progress(1.5f,3)-.5f)<.001f&&PitServiceMotion.Progress(-1,3)==1&&PitServiceMotion.Progress(9,3)==0,"pit animation follows actual stop clock");

    var liveryIds=new[]{"team-mclaren","team-ferrari","team-red-bull-racing","team-mercedes","team-aston-martin","team-alpine","team-racing-bulls","team-haas","team-williams","team-audi","team-cadillac","custom"};
    var allLiveries=liveryIds.Select(LiveryDesign.ForTeam).ToArray();
    Check(allLiveries.Select(v=>(v.Edge,v.Sweep,v.Curve,v.Stripe,v.Spine,v.Tail)).Distinct().Count()==12,"twelve independent paint layouts");
    bool validPaint=true;foreach(var design in allLiveries)for(int z=0;z<=100;z++)for(int x=0;x<=100;x++){
        var w=design.Weights(x/100f,z/100f);validPaint&=w.side>=0&&w.side<=1&&w.accent>=0&&w.accent<=1;
    }
    Check(validPaint&&allLiveries.All(d=>d.Weights(d.Boundary(.6f),.6f).accent>.9f&&d.Weights(1,.6f).side>.99f),"original accent lines and body paint regions are bounded");
    Check(BroadcastHudLayout.TowerWidth<200&&BroadcastHudLayout.Height(22)==539&&BroadcastHudLayout.Height(24)==585&&BroadcastHudLayout.Rows==24&&BroadcastHudLayout.TowerOpacity<=.62f,"translucent full-field tower fits both 22 and 24 cars");
    Check(BroadcastHudLayout.IsOnboard(2)&&BroadcastHudLayout.IsOnboard(6)&&!BroadcastHudLayout.IsOnboard(5)&&BroadcastHudLayout.ShowTiming(true,true)&&BroadcastHudLayout.ShowTiming(true,false)&&BroadcastHudLayout.ShowTiming(false,true)&&BroadcastHudLayout.ShowTiming(false,false),"timing remains visible with every camera and HUD state");
    Check(!BroadcastHudLayout.ShowManagement(true,false,-1)&&BroadcastHudLayout.ShowManagement(true,false,0)&&!BroadcastHudLayout.ShowManagement(true,true,0)&&!BroadcastHudLayout.ShowManagement(false,false,1),"one collapsible management drawer");
    float inside=VehicleMotion.RigidWheelTravel(1,.04f,.75f,1.69f),outside=VehicleMotion.RigidWheelTravel(1,.04f,-.75f,1.69f);
    Check(inside<outside&&inside>.9f&&outside<1.1f&&VehicleMotion.RigidWheelTravel(1,0,.75f,1.69f)==1,"turning rigid axle produces smooth independent wheel travel");
    Check(VehicleMotion.RigidWheelTravel(0,.1f,.75f,1.69f)==0,"stationary steering cannot rotate tyres");
    Check(Math.Abs(VehicleMotion.InterpolateRate(0,5,50,50,.1f,.25f)-50)<.001f&&Math.Abs(VehicleMotion.InterpolateRate(0,5,50,50,.1f,.75f)-50)<.001f,"analytic sample rate on constant speed segment");
    float d0=VehicleMotion.InterpolateRate(0,5,30,70,.1f,0),d1=VehicleMotion.InterpolateRate(0,5,30,70,.1f,1);
    Check(Math.Abs(d0-30)<.001f&&Math.Abs(d1-70)<.001f,"endpoint velocities retained");
    Check(VehicleMotion.RollingDistance(1,5,0,0,0)<=1.161f&&VehicleMotion.RollingDistance(0,5,0,0,0)==0,"no wheel-speed spike from atlas or lateral discontinuity");

    Check(VehicleMotion.UprightTravel(.08f,false)==0&&Math.Abs(VehicleMotion.UprightTravel(.08f,true)-.012f)<.00001f,"front upright fixed on asphalt and bounded on kerbs");
    var loops=new TransponderClock(3,350);
    Check(float.IsNaN(loops.Gap(0,1)),"no fabricated timing gap before both cars cross a loop");
    loops.Record(0,-5,5,10,1);loops.Record(1,-5,5,12,1);
    Check(Math.Abs(loops.Gap(0,1)-2f)<.001f,"timing gaps from same start-line crossing");
    loops.Record(0,5,45,11,1);loops.Record(1,5,45,15,3);
    Check(Math.Abs(loops.Gap(0,1)-3.5f)<.001f,"time gap tracks checkpoint crossings despite different speeds");
    Check(Math.Abs(TransponderClock.CrossingTime(30,50,35,10,2)-8.5f)<.001f,"sub-tick sector and finish crossing interpolation");
    Check(TimingDisplay.Code("C. Leclerc")=="LEC"&&TimingDisplay.Code("M. Verstappen")=="VER","compact driver timing codes");
    Check(TimingDisplay.Gap(1,1.23f,0,false,0)=="+1.230"&&TimingDisplay.Gap(1,122,1,false,0)=="+1 LAP"&&TimingDisplay.Gap(0,0,0,false,0)=="LEADER","independent timing columns and lapped leader gaps");
    Check(BroadcastFeatures.Next(TowerMetric.Sector)==TowerMetric.GridDelta&&BroadcastFeatures.Next(TowerMetric.GridDelta)==TowerMetric.Leader&&BroadcastFeatures.LapTime(91.25f)=="1:31.250"&&BroadcastFeatures.LapTime(float.PositiveInfinity)=="—","broadcast timing modes cycle with invariant lap formatting");
    Check(BroadcastHudLayout.IsOnboard(8)&&BroadcastHudLayout.IsOnboard(9),"left and right nose cameras retain timing overlay");
    var mcl=TeamCameraProfile.For("team-mclaren");var fer=TeamCameraProfile.For("team-ferrari");
    Check(mcl.height!=fer.height&&mcl.side!=fer.side&&mcl.Lens(62)!=fer.Lens(62)&&mcl.horizon>0&&mcl.horizon<1,"independent team camera anchors and optics");
    Check(FormationLap.DepartureRev(.3f,3,0)&&!FormationLap.DepartureRev(.3f,10,0)&&!FormationLap.DepartureRev(.3f,3,8),"staggered departure rev windows");
    Check(TimingDisplay.PageCount(22,BroadcastHudLayout.Rows)==1&&TimingDisplay.PageCount(24,BroadcastHudLayout.Rows)==1,"whole roster without pagination");
    Check(BroadcastHudLayout.RedLights(.99f,6.2f)==0&&BroadcastHudLayout.RedLights(1f,6.2f)==1&&BroadcastHudLayout.RedLights(3.6f,6.2f)==3&&BroadcastHudLayout.RedLights(5.9f,6.2f)==5&&BroadcastHudLayout.RedLights(6.2f,6.2f)==0&&BroadcastHudLayout.LightsOut(6.2f,6.2f),"five start lamps extinguish simultaneously at actual release");
    Check(EngineTone.LaunchRpm(0,1)>8000&&EngineTone.LaunchRpm(0,1)<11000&&EngineTone.LaunchRpm(0,1)!=EngineTone.LaunchRpm(1,1),"grid launch RPM varies independently by car");
    var spring=new MotionSpring();spring.Reset(0);float oldRate=0,prevValue=0;bool boundedRate=true;float dt=1f/60;
    for(int i=0;i<240;i++){
        float target=i<60?28:i<120?-28:0;float value=spring.Step(target,dt,18,58,420);
        boundedRate&=Math.Abs(value-prevValue)<=58*dt+.002f&&Math.Abs(spring.Rate-oldRate)<=420*dt+.01f;
        prevValue=value;oldRate=spring.Rate;
    }
    Check(boundedRate&&Math.Abs(spring.Value)<.02f,"virtual rack rate and acceleration bound, settles on straight");
    spring.Reset(179);for(int i=0;i<90;i++)spring.Step(-179,dt,27,220,1320,true);
    Check(Math.Abs(VehicleMotion.SignedAngle(spring.Value+179))<.02f,"heading spring takes shortest lap/angle seam");
    float hold=spring.Value;Check(spring.Step(90,0,27,220,1320,true)==hold,"paused rendering does not advance steering");
    Check(VisualRoadMotion.SuspensionTarget(.003f,false)==0&&Math.Abs(VisualRoadMotion.SuspensionTarget(.12f,false)-.018f)<.0001f&&Math.Abs(VisualRoadMotion.SuspensionTarget(-.12f,true)+.035f)<.0001f,"rigid F1 upright suspension deadband and physical bounds");
    Check(Math.Abs(VehicleMotion.StableSlope(50000,50004,4,4,50,50,.5f,0)-.08f)<.001f,"stable lane slope at large accumulated distance");
    Check(Math.Abs(VehicleMotion.Follow(0,32,.016f,17,125))<=2.001f&&VehicleMotion.Follow(1,1,.05f,20,125)==1,"steering rate limit with stable hold");
    Check(EngineTone.Family("team-mclaren")==0&&EngineTone.Family("team-alpine")==0&&EngineTone.Family("team-cadillac")==1&&EngineTone.Family("team-racing-bulls")==2&&EngineTone.Family("team-aston-martin")==3&&EngineTone.Family("team-audi")==4,"all five supplier audio families");
    Check(EngineTone.GearWithHysteresis(24.3f,1)==1&&EngineTone.GearWithHysteresis(25,1)==2&&EngineTone.GearWithHysteresis(23,2)==2&&EngineTone.GearWithHysteresis(22,2)==1,"gear boundaries do not chatter");
    float rack=VehicleMotion.BoundRackCurvature(.3f,3.38f,.736f,80);
    Check(VehicleMotion.Ackermann(rack,3.38f,.736f,1)<=12.01f&&VehicleMotion.Ackermann(rack,3.38f,.736f,1)>VehicleMotion.Ackermann(rack,3.38f,.736f,-1),"high-speed rack respects inside tyre clearance and Ackermann");
    Check(EngineTone.Gear(0)==1&&EngineTone.Gear(91)==8&&EngineTone.Rpm(91,8)>10000&&EngineTone.Rpm(0,1)==4200,"bounded gear and engine rev model");
    Check(EngineTone.CornerSpeedScale(.03f,4,0)<1&&EngineTone.CornerSpeedScale(.03f,-4,0)>1,"side-by-side corner radius changes pace");
    float prev=-1;bool monotonic=true;
    for(int i=0;i<=120;i++){float x=VehicleMotion.Interpolate(0,85,15,100,1,i/120f);monotonic&=x>=prev&&x>=0&&x<=89;prev=x;}
    Check(monotonic&&prev==85,"monotone 1-second FP/Q interpolation with no backward jump");
    Check(VehicleMotion.Interpolate(12,18,5,7,.1f,0)==12&&VehicleMotion.Interpolate(12,18,5,7,.1f,1)==18,"render tick boundaries exact");
    float a=VehicleMotion.Interpolate(50,57,70,75,.1f,.42f);
    Check(a==VehicleMotion.Interpolate(50,57,70,75,.1f,.42f),"pause keeps identical interpolated position");
    float rightInner=VehicleMotion.Ackermann(.045f,3.38f,.736f,1),rightOuter=VehicleMotion.Ackermann(.045f,3.38f,.736f,-1);
    float leftInner=VehicleMotion.Ackermann(-.045f,3.38f,.736f,-1),leftOuter=VehicleMotion.Ackermann(-.045f,3.38f,.736f,1);
    Check(rightInner>rightOuter&&rightOuter>0&&leftInner<leftOuter&&leftOuter<0,"front tyres turn into corner with correct inner/outer Ackermann");
    Check(VehicleMotion.Ackermann(0,3.38f,.736f,1)==0&&Math.Abs(VehicleMotion.SignedAngle(179-(-179))+2)<.001f,"straight wheels and heading seam");
    float angle=VehicleMotion.SpinByTravel(12,2*MathF.PI*.367f,.367f);
    Check(Math.Abs(angle-12)<.001f&&VehicleMotion.SpinByTravel(12,0,.367f)==12,"wheel rotation follows actual tyre circumference and stops at rest");
    // Analytic 180-degree low-speed turns in both directions. Compare real
    // rigid hub distances with the exact concentric tyre-track arcs.
    foreach(int side in new[]{-1,1}){
        const float turnRadius=12f,wb=3.38f,half=.74f,rearZ=-1.69f;
        float expectedK=side/turnRadius;
        Point3 Centre(float theta)=>new Point3(side*turnRadius*(1-MathF.Cos(theta))-rearZ*MathF.Sin(side*theta),0,turnRadius*MathF.Sin(theta)-rearZ*MathF.Cos(theta));
        float[] distances=new float[4];float maxErr=0;
        var prior=Centre(0);var state=ArticulatedMotion.Advance(0,0,0,expectedK,prior,prior,0,12,rearZ,wb,half,true);
        for(int i=1;i<=360;i++){
            float theta=i*MathF.PI/360;var next=Centre(theta);
            float travel=VehicleMotion.HorizontalDistance(prior,next);
            var motion=ArticulatedMotion.Advance(state.yaw,state.curvature,side*theta*VehicleMotion.RadToDeg,expectedK,prior,next,travel,12,rearZ,wb,half,false);
            maxErr=Math.Max(maxErr,Math.Abs(motion.curvature-expectedK));
            for(int k=0;k<4;k++){
                float sign=k%2==0?-1:1,z=k<2?rearZ+wb:rearZ;
                distances[k]+=ArticulatedMotion.WheelTravel(prior,next,state.yaw,motion.yaw,k<2?state.Steer(wb,half,sign):0,k<2?motion.Steer(wb,half,sign):0,sign*half,z,travel);
            }
            state=motion;prior=next;
        }
        for(int k=0;k<4;k++){
            float sign=k%2==0?-1:1,r=turnRadius-side*sign*half;
            float expected=MathF.PI*(k<2?MathF.Sqrt(r*r+wb*wb):r);
            Check(Math.Abs(distances[k]-expected)<.12f,"hairpin "+side+" wheel "+k+" arc error "+Math.Abs(distances[k]-expected).ToString("F4")+"m");
        }
        Check(maxErr<.003f&&Math.Abs(VehicleMotion.SignedAngle(state.yaw-180*side))<.05f,"hairpin chassis and common steering curvature agree");
        var held=ArticulatedMotion.Advance(state.yaw,state.curvature,45,0,prior,prior,0,0,rearZ,wb,half,false);
        Check(held.yaw==state.yaw&&held.curvature==state.curvature&&ArticulatedMotion.WheelTravel(prior,prior,held.yaw,held.yaw,0,0,half,rearZ,0)==0,"standstill holds rack, heading and tyre phase");
    }
    var orbit=new OrbitView();orbit.Reset(90);Check(Math.Abs(orbit.yaw-245)<.001f,"orbit starts relative to current car heading");orbit.Rotate(720,200);orbit.Zoom(-100);
    Check(orbit.yaw>=0&&orbit.yaw<360&&orbit.pitch==78&&orbit.distance==6.1f,"free camera full orbit and near-distance safety");
    orbit.Zoom(100);orbit.Rotate(-1080,-300);var offset=orbit.Offset();
    Check(orbit.distance==48&&orbit.pitch==7&&Math.Abs(Math.Sqrt(offset.x*offset.x+offset.y*offset.y+offset.z*offset.z)-48)<.001,"free camera pitch/zoom clamps");
    Check(CarVisualRules.RearAngle("team-ferrari","miami")==180&&CarVisualRules.RearAngle("team-red-bull-racing","miami")==-180&&CarVisualRules.Rotating("team-mclaren","monza")&&!CarVisualRules.Rotating("team-haas","miami"),"team-specific dual-axis active aero, not proxy inheritance");
    Check(!CarVisualRules.Rotating("team-ferrari","bahrain")&&CarVisualRules.Rotating("team-ferrari","bahrain",0)&&!CarVisualRules.Rotating("team-ferrari","shanghai",3)&&!CarVisualRules.Rotating("team-red-bull-racing","spa")&&CarVisualRules.Rotating("team-red-bull-racing","silverstone"),"venue-specific Ferrari and Red Bull debut and removal");
    Check(!CarVisualRules.Rotating("team-mclaren","red-bull-ring",0)&&CarVisualRules.Rotating("team-mclaren","hungaroring",0)&&!CarVisualRules.Rotating("team-mclaren","hungaroring",3)&&CarVisualRules.Rotating("team-mclaren","baku"),"McLaren H-wing practice and low-drag venue packages");
    Check(CarVisualRules.AeroProgress(0)==0&&CarVisualRules.AeroProgress(1)==1&&Math.Abs(CarVisualRules.AeroProgress(.5f)-.5f)<.001,"continuous wing command endpoints");
    var off=CarVisualRules.Lights(1,80,80,.05f,0,true,true,false,false,false,false);
    var wet=CarVisualRules.Lights(4,80,80,.05f,.19f,true,true,false,false,false,false);
    var stopped=CarVisualRules.Lights(1,2,2,.05f,0,true,true,false,false,false,false);
    var pit=CarVisualRules.Lights(1,2,2,.05f,0,false,true,false,false,false,false);
    Check(off.rear==0&&off.amber==0&&wet.rear>0&&wet.amber==0&&stopped.rear>0&&stopped.amber>0&&pit.amber==0,"rear wet lights and amber hazard vs routine pit lane");
    int n=360;float radius=34;var path=new float[n*3];
    for(int i=0;i<n;i++){float theta=(float)i/n*2*MathF.PI;path[i*3]=radius*(1-MathF.Cos(theta));path[i*3+1]=-radius*MathF.Sin(theta);}
    var track=new Track("qa",new VenueData{key="qa",name="Right turn",location="Test",country="Test",style="test",length=2*MathF.PI*radius,width=12,laps=1,path=path,banks=new float[n],pit=new float[]{1,30,50}});
    float pathSteer=VehicleMotion.Steering(track,10,0,0,3.38f,.736f,0);
    Check(pathSteer>0&&pathSteer<15&&track.routeCurvature(10)<0,"actual path tangent corrects previously reversed curvature steering");
 }
 static void RouteMotionChecks(Track track){
    bool finite=true,bounded=true;float last=VehicleMotion.Steering(track,-1,track.preferredLane(-1),0,3.38f,.736f,0);
    for(float d=0;d<track.length;d+=.5f){
      float a=VehicleMotion.Steering(track,d,track.preferredLane(d),0,3.38f,.736f,1),b=VehicleMotion.Steering(track,d,track.preferredLane(d),0,3.38f,.736f,-1);
      finite&=float.IsFinite(a)&&float.IsFinite(b)&&Math.Abs(a)<=32&&Math.Abs(b)<=32;
      float s=VehicleMotion.Steering(track,d,track.preferredLane(d),0,3.38f,.736f,0);
      bounded&=Math.Abs(s-last)<32;last=s;
    }
    Check(finite&&bounded,"continuous finite steering through every Bahrain corner");
 }
 static void SurfaceAndLayoutChecks(Track track,GridTuning tuning){
    if(!track.AuthoredSurface)return;
    Check(track.data.grid.Length==4&&Math.Abs(track.GridDistance(tuning,0)-track.GridDistance(tuning,1)-8)<.001f&&track.GridLane(tuning,0)*track.GridLane(tuning,1)<0,"grid stations match new 8m authored markings");
    bool finite=true,stable=true;float maxJump=0;
    for(float d=0;d<track.length;d+=.25f){
        foreach(float lane in new[]{-5.7f,0f,5.7f}){
            var a=track.SurfacePoint(d,lane);var b=track.SurfacePoint(d+.25f,lane);
            finite&=float.IsFinite(a.y)&&Math.Abs(a.y)<30;maxJump=Math.Max(maxJump,Math.Abs(a.y-b.y));
            stable&=Math.Abs(a.y-b.y)<.35f;
        }
    }
    Check(finite&&stable,"continuous actual pavement height through lap and corners; max 0.25m-step jump="+maxJump.ToString("F3"));
    bool tapered=true;float prev=0;
    for(float s=0;s<=track.pitSpan;s+=.5f){float v=track.pitOffset(track.pitEntry+s);tapered&=Math.Abs(v-prev)<.2f;prev=v;}
    Check(tapered&&Math.Abs(track.pitOffset(track.pitEntry))<.001f&&Math.Abs(track.pitOffset(track.pitExit))<.001f,"pit branch tapers with no abrupt diagonal jump");
    bool align=true;for(int i=0;i<12;i++){float box=track.PitBox(tuning,i,12);float d=track.pitEntry+box;
        if(i<11)align&=Math.Abs(track.PitBox(tuning,i,11)-box)<.001f;
        align&=Math.Abs(track.PitServiceLane(d,box)-18.2f)<.01f;
    }Check(align,"12 fixed service box stations align for standard and custom roster");
    int opportunities=0;bool noLate=true;
    for(int i=0;i<24;i++)for(float d=0;d<track.length;d+=10){float w=FormationLap.WarmingLane(track,d,d,i,26);if(Math.Abs(w)>.03)opportunities++;if(d<track.length*.10||d>track.length*.85||Math.Abs(track.routeCurvature(d))>.0035f)noLate&=Math.Abs(w)<.001f;}
    Check(opportunities>0&&noLate,"formation tyre weaving limited to eligible straights/windows");
 }
 static void KerbAndMotionChecks(Track t,SeasonRoster roster){
    Check(t.HasKerbAtlas&&t.data.surfaceLaneStep==.5f&&t.data.kerbLeft.Count(x=>x>=7.5f)>100&&t.data.kerbRight.Count(x=>x>=7.5f)>100,"source kerb atlas both sides at 0.5m lateral resolution");
    int kerb=0;bool bounded=true;float lap=0,headingJump=0,steerJump=0,lastYaw=0,lastSteer=0;
    for(float d=0;d<t.length;d+=.25f){
        float lane=t.preferredLane(d),slope=t.PreferredSlope(d);
        int at=(int)(d/t.length*t.n);
        bool onKerb=lane>6.3f&&t.data.kerbRight[at]>=7.5f||lane< -6.3f&&t.data.kerbLeft[at]>=7.5f;
        if(onKerb)kerb++;
        bounded&=Math.Abs(lane)<=t.LaneLimit(d,lane)+.005f&&Math.Abs(lane)<6.6f;
        lap+=.25f/t.speed(d);
        float yaw=VehicleMotion.PathHeading(t,d,lane,slope,true);
        float steer=VehicleMotion.PathSteering(t,d,lane,slope,3.38f,.74f,1,true);
        if(d>0){headingJump=Math.Max(headingJump,Math.Abs(VehicleMotion.SignedAngle(yaw-lastYaw)));steerJump=Math.Max(steerJump,Math.Abs(steer-lastSteer));}
        lastYaw=yaw;lastSteer=steer;
    }
    Check(bounded&&kerb>300,"legal trajectory reaches source kerb while leaving opposite tyres inside");
    Check(lap>83&&lap<97&&t.speed(3520)*3.6f>230&&t.speed(2496)*3.6f<120,"reference-derived lap envelope "+lap.ToString("F2")+"s, fast T12 vs tight T10");
    Check(headingJump<10&&steerJump<12,"sub-metre trajectory heading/steering continuous max "+headingJump.ToString("F2")+"/"+steerJump.ToString("F2")+" degrees");
    var visual=new VisualRoadMotion(t);float maxDisplacement=0,peakHeadingChange=0,previousHeading=0;bool finitePose=true;
    for(float d=0;d<t.length;d+=.5f){
        float lane=t.preferredLane(d),slope=t.PreferredSlope(d),v=t.speed(d);
        var raw=t.SurfacePoint(d,lane);var pos=visual.Position(d,lane,v,raw);
        maxDisplacement=Math.Max(maxDisplacement,VehicleMotion.HorizontalDistance(raw,pos));
        float heading=visual.Heading(d,lane,slope,v,1),k=visual.Curvature(d,lane,slope,v,1);
        finitePose&=float.IsFinite(heading)&&float.IsFinite(k);
        if(d>0)peakHeadingChange=Math.Max(peakHeadingChange,Math.Abs(VehicleMotion.SignedAngle(heading-previousHeading)));
        previousHeading=heading;
    }
    Check(finitePose&&maxDisplacement<=.081f&&peakHeadingChange<12,"continuous render road frame preserves Bahrain geometry: max offset "+maxDisplacement.ToString("F3")+" m, 0.5 m yaw delta "+peakHeadingChange.ToString("F2")+"°");
    // Rear-axle frame and common steering rack through the full real route.
    float prevAxle=0,prevRack=0,maxAxleDelta=0,maxRackDelta=0;bool rackFinite=true;
    for(float d=0;d<t.length;d+=.5f){
        float l=t.preferredLane(d),v=t.speed(d),slope=visual.LaneSlope(d,d-.1f,d+.1f,v*t.PreferredSlope(d-.1f),v*t.PreferredSlope(d+.1f),v,v,.5f,1);
        float heading=visual.AxleHeading(d,l,slope,v,1,-1.69f);
        float curvature=VehicleMotion.BoundRackCurvature(visual.AxleCurvature(d,l,slope,v,1,-1.69f),3.38f,.74f,v);
        float center=VehicleMotion.Ackermann(curvature,3.38f,.74f,0);
        float left=VehicleMotion.Ackermann(curvature,3.38f,.74f,-1),right=VehicleMotion.Ackermann(curvature,3.38f,.74f,1);
        rackFinite&=float.IsFinite(center)&&float.IsFinite(heading)&&Math.Abs(left)<=32&&Math.Abs(right)<=32&&Math.Sign(left)==Math.Sign(right);
        if(d>0){maxAxleDelta=Math.Max(maxAxleDelta,Math.Abs(VehicleMotion.SignedAngle(heading-prevAxle)));maxRackDelta=Math.Max(maxRackDelta,Math.Abs(center-prevRack));}
        prevAxle=heading;prevRack=center;
    }
    Check(rackFinite&&maxAxleDelta<14&&maxRackDelta<14,"rear-axle frame and common rack throughout Bahrain, including hairpins; yaw/rack 0.5m changes "+maxAxleDelta.ToString("F2")+"/"+maxRackDelta.ToString("F2"));
    float maxGroundError=0,maxAero=0;bool aeroSafe=true;
    for(float d=0;d<t.length;d+=2f){
        float lane=t.preferredLane(d);var target=t.lanePoint(d+.45f,lane+.32f);float probe=d,offset=lane;
        visual.GroundCoordinates(target.x,target.z,ref probe,ref offset);
        maxGroundError=Math.Max(maxGroundError,VehicleMotion.HorizontalDistance(target,t.lanePoint(probe,offset)));
        float demand=CarVisualRules.AeroDemand(t,d,t.speed(d),0,false,false);maxAero=Math.Max(maxAero,demand);
        aeroSafe&=(demand<=.0001f||t.straight(d))&&CarVisualRules.AeroDemand(t,d,85,.7f,false,false)==0&&
            CarVisualRules.AeroDemand(t,d,85,0,true,false)==0&&CarVisualRules.AeroDemand(t,d,85,0,false,true)==0&&
            CarVisualRules.AeroDemand(t,d,20,0,false,false)==0;
    }
    Check(maxGroundError<.09f,"actual hub road projection error "+maxGroundError.ToString("F4")+"m");
    float insideError=0;
    for(float d=0;d<t.length;d+=2)foreach(float lane in new[]{-6.8f,-5.4f,-3.2f,0,3.2f,5.4f,6.8f}){
        var target=t.lanePoint(d+.45f,lane+.32f);float station=d,offset=lane;
        visual.GroundCoordinates(target.x,target.z,ref station,ref offset);
        insideError=Math.Max(insideError,VehicleMotion.HorizontalDistance(target,t.lanePoint(station,offset)));
    }
    Check(insideError<.09f,"actual road projection on independent inside/outside lines "+insideError.ToString("F4")+"m");
    // Include the independent inside radius, not only the optimized racing line.
    // Before the fix, station increases could push a car backwards at T1/T10.
    float minForward=float.PositiveInfinity,atForward=0,atLane=0;
    for(float d=0;d<t.length;d+=.25f){
        t.HorizontalFrame(d,out _,out float rx,out float rz);
        foreach(float l in new[]{-6.8f,-5f,-3f,0,3f,5f,6.8f}){
            var a=t.lanePoint(d,l);var b=t.lanePoint(d+.25f,l);
            float forward=((b.x-a.x)*-rz+(b.z-a.z)*rx)/.25f;
            if(forward<minForward){minForward=forward;atForward=d;atLane=l;}
        }
    }
    Check(minForward>.30f,"all independent inside/outside paths remain forward through T1/T10 and every other corner; min ratio "+minForward.ToString("F3")+" at "+atForward.ToString("F2")+"m lane "+atLane.ToString("F1"));

    var impactRace=new RaceSim(t,12,1,1,false,123,roster);impactRace.time=20;impactRace.control.enabled=false;
    var impact=impactRace.cars[0];var rival=impactRace.cars[1];
    impact.d=impact.prevD=500;impact.lane=impact.prevLane=0;impact.speed=35;
    rival.d=rival.prevD=impact.d+TrafficClearance.StationGap(t,impact.d,0)+.2f;rival.lane=rival.prevLane=0;rival.speed=20;
    impactRace.control.deploy(impactRace,impact.id,true);
    Check(impact.incident==4&&rival.incident==4&&impact.damage>.1f&&rival.damage>.1f&&impactRace.control.flag==RaceControl.VSC,"adjacent closing cars receive actual contact state and damage");
    impactRace.tick(.05f);
    Check(impact.speed<35&&impact.incident!=0&&impact.hazardUntil>impactRace.time,"contact changes live physics rather than just race-control text");
    var spinRace=new RaceSim(t,12,1,1,false,246,roster);spinRace.time=20;spinRace.control.enabled=false;
    var spinner=spinRace.cars[0];spinner.d=spinner.prevD=800;spinner.lane=spinner.prevLane=0;spinner.speed=36;
    spinRace.control.deploy(spinRace,spinner.id,true);
    Check(spinner.incident==3&&Math.Abs(spinner.incidentTarget)>t.width*.5f,"unobstructed severe incident targets measured adjacent runoff");
    for(int tick=0;tick<40;tick++)spinRace.tick(.05f);
    Check(spinner.speed<36&&Math.Abs(spinner.incidentYaw)>3&&Math.Abs(spinner.lane)>.05f,"spin state produces braking, yaw and lateral movement");


    Check(aeroSafe&&maxAero>.8f,"geometry-derived straight mode opens on real straights and locks out wet/pit/restrictions/hairpins");
    var seamA=visual.Point(-.001f,t.preferredLane(-.001f));var seamB=visual.Point(t.length-.001f,t.preferredLane(t.length-.001f));
    Check(VehicleMotion.HorizontalDistance(seamA,seamB)<.003f,"render road frame periodic across lap");
    var parked=t.SurfacePoint(-42,t.GridLane(roster.tuning,0));var parkedVisual=visual.Position(-42,t.GridLane(roster.tuning,0),0,parked);
    Check(VehicleMotion.HorizontalDistance(parked,parkedVisual)<.00001f,"stationary grid positions are not filtered away");
    // Isolated rolling car: evaluate physical line tracking, not only the ideal trajectory.
    var r=new RaceSim(t,2,1,1,false,41,roster);r.control.enabled=false;var c=r.cars[roster.playerSlot(0)];
    foreach(var other in r.cars)if(other!=c)other.finish=1;
    c.d=c.prevD=400;c.lane=c.prevLane=t.preferredLane(c.d);c.speed=c.prevSpeed=65;r.time=5;int touches=0;float worst=0;
    for(int i=0;i<5000&&c.d<400+t.length;i++){
        r.tick(.05f);float d=t.wrap(c.d);int k=(int)(d/t.length*t.n);float pref=t.preferredLane(c.d);
        if(c.lane>6.3f&&t.data.kerbRight[k]>=7.5f||c.lane< -6.3f&&t.data.kerbLeft[k]>=7.5f)touches++;
        worst=Math.Max(worst,Math.Abs(c.lane-pref));
    }
    Check(c.d>=400+t.length&&touches>30&&worst<.7f,"unobstructed race car actually follows and contacts kerbs; "+touches+" ticks, max residual "+worst.ToString("F3")+"m");
    bool continuous=true;float maxAngle=0;lastYaw=0;
    for(float d=0;d<t.length;d+=55){
        float d1=d+55,l0=t.preferredLane(d),l1=t.preferredLane(d1);
        for(int i=0;i<=60;i++){
            float a=i/60f,ad=d+55*a;
            float l=VehicleMotion.RenderLane(t,ad,d,d1,l0,l1,55*t.PreferredSlope(d),55*t.PreferredSlope(d1),1,a,true);
            continuous&=Math.Abs(l-t.preferredLane(ad))<.001f;
            float yaw=VehicleMotion.PathHeading(t,ad,l,t.PreferredSlope(ad),true);
            if(i>0)maxAngle=Math.Max(maxAngle,Math.Abs(VehicleMotion.SignedAngle(yaw-lastYaw)));lastYaw=yaw;
        }
    }
    Check(continuous&&maxAngle<15,"FP/Q 60 render samples per scoring interval follow reference apex; max angular step "+maxAngle.ToString("F2"));
 }
 static void LayoutChecks(){
    foreach(var a in new[]{new[]{2400f,1080f,96,0,2304,1080},new[]{2400f,1080f,0,0,2304,1080},new[]{2200f,1080f,88,36,2024,1008},new[]{1440f,1080f,0,0,1440,1080},new[]{1920f,1080f,0,0,1920,1080}}){
      var b=SafeLayout.Bounds(a[0],a[1],a[2],a[3],a[4],a[5]);
      Check(b[0]*a[0]>=a[2]-.001f&&b[1]*a[1]>=a[3]-.001f&&b[2]*a[0]<=a[2]+a[4]+.001f&&b[3]*a[1]<=a[3]+a[5]+.001f,"safe interactive rectangle "+a[0]+"x"+a[1]+" inset "+a[2]);
    }
 }
 static void AutoWeekendChecks(Track bh,SeasonRoster field){
    var w=new Weekend(bh,12,false,field);var flow=new WeekendFlow(w);
    Check(w.feedback(0,0)=="UNTESTED"&&w.FeedbackQuality(0,0)==0,"setup feedback hidden before flying laps");
    var manual=new WeekendFlow(new Weekend(bh,12,false,field)).OpenNext();int p1=field.playerSlot(0);
    Check(manual.TuneSetup(p1,0,1)&&!manual.Release(p1),"setup changes cost garage time");
    manual.Advance(13);Check(manual.Release(p1),"release after engineering work");
    for(int i=0;i<6;i++){
        var a=flow.OpenNext();a.EnableAutoManagement();a.Advance(a.duration+600);
        Check(a.Finished&&a.Ranked().All(id=>a.cars[id].laps>0&&float.IsFinite(a.cars[id].best)),"auto skip uses actual on-track laps "+WeekendFlow.Names[i]);
        if(i<3)Check(w.drivers.All(d=>d.practiceLaps>0&&d.feedbackLaps>0),"automated practice collects driver data "+i);
        Check(flow.CloseSession(),"skip commits session "+i);
    }
    Check(w.drivers.All(d=>d.autoChanges>0)&&flow.RaceReady&&w.grid.Distinct().Count()==field.carCount(),"auto weekend progresses setup and produces genuine qualifying grid");
    if(bh.data.pitLimiter!=null){
        Check(Math.Abs(bh.PitLimiterLength-421)<.01f&&bh.pitLimitStart>0&&bh.pitLimitEnd<bh.pitSpan,"separate 421m pit limiter zone");
        Check(bh.PitSpeedAtOffset(0)>22.22f&&Math.Abs(bh.PitSpeedAtOffset(bh.pitLimitStart+5)-22.22f)<.001f&&bh.PitSpeedAtOffset(bh.pitSpan)>22.22f,"80 km/h only between marked gates");
        Check(bh.PitTransitSeconds(0,bh.pitSpan)<bh.pitSpan/22.22f&&Math.Abs(bh.PitOffsetAtFraction(0,bh.pitSpan,1)-bh.pitSpan)<.01f,"pit progression measured by variable-speed transit");
    }
 }
 static void ManagedWeekendChecks(Track bh,SeasonRoster standard,SeasonRoster custom){
    RouteMotionChecks(bh);SurfaceAndLayoutChecks(bh,standard.tuning);
    // Managed weekend: no automatic player laps, full session clock, category elimination and final grid.
    var first=new WeekendFlow(new Weekend(bh,57,true,standard)).OpenNext();
    var second=new WeekendFlow(new Weekend(bh,57,true,standard)).OpenNext();
    first.Advance(600);second.Advance(600);
    Check(first.cars.Zip(second.cars,(a,b)=>a.best==b.best&&a.distance==b.distance&&a.phase==b.phase).All(x=>x),"timed sessions seed repeatability");
    Check(float.IsPositiveInfinity(first.cars[standard.playerSlot(0)].best),"garage player cannot receive a synthetic time");
    Console.WriteLine("TRACK SESSION REFERENCE (seconds): "+first.ReferenceTime.ToString("F2"));

    foreach(var field in new[]{standard,custom}){
      var managed=new Weekend(bh,57,true,field);var flow=new WeekendFlow(managed);
      Check(!flow.RaceReady&&!flow.CloseSession(),"managed race gate before FP1 "+field.carCount());
      bool blocked=false;try{managed.apply(new RaceSim(bh,57,1,1,false,2026,field));}catch(InvalidOperationException){blocked=true;}
      Check(blocked,"race core refuses unqualified grid "+field.carCount());
      int p1=field.playerSlot(0),p2=field.playerSlot(1);
      for(int session=0;session<6;session++){
        var live=flow.OpenNext();
        Check(live.index==session&&live.duration==WeekendFlow.Duration[session]&&flow.OpenNext()==live&&!flow.CloseSession(),"managed session order and gate "+WeekendFlow.Names[session]+" "+field.carCount());
        Check(live.IsDaylight==(session==0||session==2),"Bahrain session daylight "+WeekendFlow.Names[session]);
        int expected=session<=3?field.carCount():session==4?16:10;
        Check(live.Ranked().Length==expected,"managed entrants "+WeekendFlow.Names[session]+" "+field.carCount());
        if(session==0){
          live.Advance(90);
          Check(live.cars[p1].phase==WeekendFlow.Phase.Garage&&float.IsPositiveInfinity(live.cars[p1].best),"no synthetic player time");
          Check(live.Configure(p1,1,3,2)&&live.Release(p1)&&!live.Release(p1),"player sends configured practice run");
          var presentation=new SessionPresentation(managed);
          presentation.Sync(live);
          Check(live.cars[p1].phase==WeekendFlow.Phase.PitOut&&presentation.visible[p1]&&!presentation.visible[p2]&&!live.Release(p2),"3D session renders pit exit and prevents overlapping release");
          Check(presentation.display.time==0&&presentation.display.cars[p1].d==live.cars[p1].renderDistance,"render proxy is not scored race state");
          live.Advance(2);
          Check(live.cars[p1].OnTrack&&live.cars[p1].distance!=bh.pitExit&&live.cars[p1].laps==0,"managed position advances along circuit");
          presentation.Sync(live);var visual=presentation.display.cars[p1];
          Check(float.IsFinite(visual.prevSpeed)&&float.IsFinite(visual.prevLaneVelocity)&&presentation.VisibleFocus(-1,p1)==p1,"timed-session stable camera fallback and motion history");
          Check(visual.d>=visual.prevD&&visual.d-visual.prevD<=120&&JavaMath.Finite(visual.steer)&&presentation.VisibleFocus(p1)==p1,"3D interpolation continuous on pit lane");
          bool crossed=false,continuous=true;float prior=live.cars[p1].renderDistance;
          for(int tick=0;tick<(int)Math.Ceiling(live.ReferenceTime*2.6f);tick++){
            var before=live.cars[p1].distance;live.Advance(1);var cv=live.cars[p1];
            if(cv.OnTrack){crossed|=cv.distance<before-100;continuous&=cv.renderDistance>=prior-.01f&&cv.renderDistance-prior<120;}
            prior=cv.renderDistance;
          }
          Check(crossed&&continuous,"3D session crosses start finish without backwards animation");
          Check(live.cars[p1].laps>=1&&float.IsFinite(live.cars[p1].best)&&live.cars[p1].wear<100,"managed practice collects timed lap and tyre wear");
          Check(live.Box(p1),"player requests return to garage");
          live.Advance((int)Math.Ceiling(live.ReferenceTime*2.8f));
          Check(live.cars[p1].phase==WeekendFlow.Phase.Garage,"managed return to garage");
          presentation.Sync(live);Check(!presentation.visible[p1]&&presentation.display.time==0,"garaged car hidden without advancing race");
        }
        foreach(int id in new[]{p1,p2})if(live.cars[id].phase==WeekendFlow.Phase.Garage){
          live.Configure(id,0,session<3?5:1,2);live.Release(id);
        }
        live.Advance(live.duration+600);
        Check(live.Finished&&live.Remaining==0&&live.cars.All(c=>!c.OnTrack),"chequered flag clears track "+WeekendFlow.Names[session]+" "+field.carCount());
        var classification=live.Ranked();Check(classification.Select(id=>live.cars[id].best).SequenceEqual(classification.Select(id=>live.cars[id].best).OrderBy(x=>x)),"session timing sorted "+WeekendFlow.Names[session]+" "+field.carCount());
        Check(flow.CloseSession()&&flow.RaceReady==(session==5),"only Q3 commits race grid "+WeekendFlow.Names[session]+" "+field.carCount());
      }
      Check(managed.grid.Distinct().Count()==field.carCount()&&managed.qualifyingOrder.Take(10).SequenceEqual(flow.sessions[5].Ranked())&&managed.qualifyingOrder.Skip(10).Take(6).SequenceEqual(flow.sessions[4].Ranked().Skip(10))&&managed.qualifyingOrder.Skip(16).SequenceEqual(flow.sessions[3].Ranked().Skip(16))&&managed.grid.SequenceEqual(WeekendFlow.ApplyGridPenalties(managed.qualifyingOrder,managed.gridPenalties)),"knockout grid grouping "+field.carCount());
      Check(managed.practiceDone&&managed.qualified&&managed.qualifying.Any(float.IsFinite),"session grid finalized "+field.carCount());
      var managedRace=new RaceSim(bh,57,1,1,false,2026,field);managed.apply(managedRace);
      Check(managedRace.order.SequenceEqual(managed.grid),"managed qualifying grid carried to race "+field.carCount());
      Check(BroadcastHudLayout.FastestDriver(managedRace)==-1,"no fastest lap on unrun grid "+field.carCount());
      var fastA=managedRace.cars[0];var fastB=managedRace.cars[1];fastA.best=90;fastA.lap=1;fastB.best=89;fastB.lap=1;
      Check(BroadcastHudLayout.FastestDriver(managedRace)==1,"fastest lap resolves genuine completed laps "+field.carCount());
      fastA.best=88;Check(BroadcastHudLayout.FastestDriver(managedRace)==0,"new fastest lap replaces previous holder "+field.carCount());
      fastA.lap=fastB.lap=0;fastA.best=fastB.best=0;
      int playerId=field.playerSlot(0);var commandCar=managedRace.cars[playerId];int v=managedRace.radioVersion;int originalPace=commandCar.pace;
      managedRace.SetDriverCommand(playerId,0,4);
      Check(commandCar.pace==4&&managedRace.radioVersion==v+1&&managedRace.radio.Contains("Pace: attack"),"pace commands generate player radio "+field.carCount());
      managedRace.SetDriverCommand(playerId,0,4);Check(managedRace.radioVersion==v+1,"unchanged command does not spam radio");
      commandCar.pace=originalPace;managedRace.callPit(playerId);Check(commandCar.pit==1&&managedRace.radio.Contains("BOX THIS LAP"),"real pit request emits box message");managedRace.callPit(playerId);

      int secondCarId=managedRace.order[1];var sample=managedRace.cars[secondCarId];
      sample.interval=1.25f;sample.gapLeader=3.25f;sample.last=91.25f;sample.best=90;sample.sector=1;sample.sectors[0]=28.5f;
      Check(BroadcastFeatures.RaceTiming(managedRace,1,TowerMetric.GridDelta,false)=="0","grid delta begins at qualifying rank");
      Check(BroadcastFeatures.RaceTiming(managedRace,1,TowerMetric.Leader,false)=="+3.250"&&BroadcastFeatures.RaceTiming(managedRace,1,TowerMetric.Interval,false)=="+1.250"&&BroadcastFeatures.RaceTiming(managedRace,1,TowerMetric.LastLap,false)=="1:31.250"&&BroadcastFeatures.RaceTiming(managedRace,1,TowerMetric.Sector,false)=="S1 28.50"&&BroadcastFeatures.RaceTiming(managedRace,1,TowerMetric.TyreAge,false)=="0 L","live broadcast metrics read true race state");
      sample.last=sample.best=0;sample.sector=0;sample.sectors[0]=0;
      var director=new CommentaryDirector();Check(director.Observe(managedRace)!=null&&director.Observe(managedRace)==null,"commentary opening once");
      managedRace.control.log(managedRace,-1,"VSC","Neutralised");Check(director.Observe(managedRace)=="Neutralised"&&director.Observe(managedRace)==null,"commentary uses actual event once");
      var skipRace=new RaceSim(bh,57,1,1,false,77,field);var skipPositions=skipRace.cars.Select(c=>c.d).ToArray();var skipFuel=skipRace.cars.Select(c=>c.fuel).ToArray();
      var skipped=new FormationLap(skipRace);skipped.Advance(.1f);skipped.Skip();skipped.Skip();
      Check(skipped.Complete&&skipped.CarsSettled==field.carCount()&&skipRace.cars.Select(c=>c.d).SequenceEqual(skipPositions)&&skipRace.cars.Select(c=>c.fuel).SequenceEqual(skipFuel)&&skipRace.time==0&&skipRace.passes==0,"skip formation restores grid without scoring or fuel loss");
      var formation=new FormationLap(managedRace);Check(formation.DriverStatus(0)=="WAIT"&&formation.DriverStatus(-1)=="—","formation tower states before release");var originalGrid=managedRace.cars.Select(c=>c.d).ToArray();var originalLanes=managedRace.cars.Select(c=>c.lane).ToArray();
      var originalWear=managedRace.cars.Select(c=>c.wear).ToArray();bool separated=true,moved=false,staggered=false;
      int formationTicks=0;while(!formation.Complete&&formationTicks++<5000){
        formation.Advance(.1f);moved|=formation.Progress>1000;
        if(formation.Progress>bh.length-10&&!formation.Complete&&managedRace.cars.Any(c=>c.speed<.05f)&&managedRace.cars.Any(c=>c.speed>1))staggered=true;
        for(int i=1;i<managedRace.order.Length;i++)separated&=managedRace.cars[managedRace.order[i-1]].d>managedRace.cars[managedRace.order[i]].d;
      }
      Check(formation.DriverStatus(0)=="GRID"&&formation.DriverStatus(field.carCount()-1)=="GRID","formation tower confirms every grid slot");
      Check(formation.Complete&&moved&&separated&&formation.Elapsed>100&&staggered,"formation lap travels circuit and preserves starting order "+field.carCount());
      Check(managedRace.time==0&&managedRace.passes==0&&managedRace.cars.All(c=>c.lap==0&&c.stops==0&&c.speed==0)&&managedRace.cars.Select(c=>c.d).SequenceEqual(originalGrid)&&managedRace.cars.Select(c=>c.lane).SequenceEqual(originalLanes)&&managedRace.cars.Select(c=>c.wear).SequenceEqual(originalWear),"formation returns to grid without scoring or modifying race wear "+field.carCount());
      managedRace.tick(.1f);Check(managedRace.time>0&&managedRace.order.Distinct().Count()==field.carCount(),"race starts only after formation "+field.carCount());
    }
 }
 static void RracingChecks(string assets,GridTuning tuning,SeasonRoster roster){
    Check(RaceDynamics.TyreFailure(3,0,0)&&RaceDynamics.TyreFailure(10,.9f,0)&&!RaceDynamics.TyreFailure(80,0,0),"tyre failure from actual wear and damage");
    Check(RaceDynamics.BlueFlag(120,5145,25,5000)&&!RaceDynamics.BlueFlag(120,85,35,5000),"blue flag progress and approach");
    Check(RaceDynamics.Impeding(19,.4f,70,25)&&!RaceDynamics.Impeding(19,4,70,25),"qualifying impeding uses actual traffic");
    Check(TeamRaceProfile.For(1).SpeedFactor(1,0,0)!=TeamRaceProfile.For(2).SpeedFactor(1,0,0),"independent team aerodynamic differences");
    Check(TeamRaceProfile.LapVariation(42,1,4,.9f)==TeamRaceProfile.LapVariation(42,1,4,.9f)&&TeamRaceProfile.LapVariation(42,1,4,.9f)!=TeamRaceProfile.LapVariation(42,1,5,.9f),"deterministic lap consistency");
    Check(TeamRaceProfile.RivalGain(2,6)>TeamRaceProfile.RivalGain(2,3)&&TeamRaceProfile.UpgradeDue(0,2,11,11),"rival development and catchup cycle");
    Check(RaceDynamics.Faults.Length==33&&RaceDynamics.Faults.Select(x=>x.name).Distinct().Count()==33&&RaceDynamics.Faults.GroupBy(x=>x.system).All(g=>g.Count()==11),"33 independent mechanical diagnostic conditions");
    Check(RaceDynamics.Faults.Count(x=>x.terminal)==12&&RaceDynamics.Fault(0)==null,"recoverable and terminal mechanical classification");
    Check(RaceDynamics.Wake(.5f,0,1,DirtyAirLevel.Low)<RaceDynamics.Wake(.5f,0,1,DirtyAirLevel.Medium)&&RaceDynamics.Wake(.5f,0,1,DirtyAirLevel.Medium)<RaceDynamics.Wake(.5f,0,1,DirtyAirLevel.High)&&RaceDynamics.Wake(2,0,1,DirtyAirLevel.High)==0,"dirty air preset and gap response");
    var catalog=Data<SoundPackCatalog>(assets+"/data/soundpack-2026.json");catalog.Validate();
    var mobile=Data<MobileSoundCatalog>(assets+"/data/soundpack-mobile.json");mobile.Validate();
    Check(mobile.samples.Length==89&&mobile.samples.All(x=>x.channels==1&&x.seconds<=1.6f)&&mobile.samples.Sum(x=>x.bytes)<4500000,"bounded mobile PCM source recordings");
    Check(mobile.samples.Where(x=>x.profile!="shared").All(x=>x.rpm>2600&&x.anchor>0)&&mobile.samples.Select(x=>x.path).Distinct().Count()==89,"measured source loop anchors and distinct paths");
    Check(MobileEngineMix.Cars==3&&MobileEngineMix.MaxCache==24&&MobileEngineMix.MaxQueue==6,"fixed mobile audio voice/decode bounds");
    Check(MobileEngineMix.Anchor(7950,30,false,false,"low")=="low"&&MobileEngineMix.Anchor(8200,30,false,false,"low")=="mid"&&MobileEngineMix.Anchor(7450,30,false,false,"mid")=="mid","RPM hysteresis prevents rapidly switching engine loops");
    Check(MobileEngineMix.Anchor(11500,60,false,false,"mid")=="high"&&MobileEngineMix.Anchor(8500,60,false,true,"high")=="coast"&&MobileEngineMix.Anchor(4200,0,false,false,"coast")=="idle","idle, high and deceleration have separate recorded anchors");
    Check(MobileEngineMix.Gain(0,true,true)+2*MobileEngineMix.Gain(0,false,false)+.26f<=1.10f&&MobileEngineMix.Gain(60,false,false)<.02f,"focus mix and distant field headroom");
    Check(MobileEngineMix.Pitch(9500,9500,1)==1f&&MobileEngineMix.Pitch(12000,4000,1)<=1.38f,"measured pitch and bounded playback rate");

    Check(catalog.events.Length==36&&catalog.events.Any(e=>e.path=="common/screw"&&e.status=="recorded auxiliary")&&catalog.events.Any(e=>e.path=="surfaces/gravel"&&e.status=="shared recording"),"36 event routing catalogue with honest provenance");
    Check(catalog.samples.Length==685&&catalog.samples.Select(x=>x.profile).Distinct().Count()==8,"eight recorded profiles and all 685 indexed files");
    Check(catalog.samples.Count(x=>x.category=="unclassified")==12&&SoundPackRouting.Profile("team-red-bull-racing")!=SoundPackRouting.Profile("team-racing-bulls")&&SoundPackRouting.Profile("team-mclaren")=="mclaren","no invented classification of ambiguous samples; distinct team recordings");
    foreach(var name in TrackRaceProfile.ExpandedVenues){
        var track=ReadTrack(assets+"/tracks",name,tuning.bahrainLine);
        Check(track.racingLine!=null&&track.racingLine.Count>500&&track.racingLine.lineCurvatureEnergy<=track.racingLine.centerCurvatureEnergy,"independent smooth trajectory "+name);
        bool legal=true;
        for(float d=0;d<track.length;d+=4){
            float lane=track.preferredLane(d),v=track.speed(d);
            legal &= float.IsFinite(lane)&&Math.Abs(lane)<=track.LaneLimit(d,lane)+.001f&&float.IsFinite(v)&&v>0f&&v<=tuning.bahrainLine.straightSpeed+.001f;
        }
        Check(legal,"bounded lane and speed profile "+name);
    }
    var street=ReadTrack(assets+"/tracks","monaco",tuning.bahrainLine);
    Check(!street.GuardRailPresent(street.pitEntry,(int)street.pitSide)&&street.GuardRailPresent(street.pitEntry,-(int)street.pitSide),"wall physics shares rendered pit opening");
    var wallRace=new RaceSim(street,12,1,1,false,44,roster);wallRace.time=10;wallRace.control.enabled=false;
    var wallCar=wallRace.cars[0];foreach(var o in wallRace.cars)if(o!=wallCar){o.finish=1;o.cooldownDone=true;}
    float wallAt=0;int wallSide=0;
    for(float d=50;d<street.length-100;d+=2){
        int side=Math.Sign(street.routeCurvature(d));
        if(Math.Abs(street.routeCurvature(d))>.005f&&street.GuardRailPresent(d,side)&&street.GuardRailPresent(d+45,side)){wallAt=d;wallSide=side;break;}
    }
    Check(wallSide!=0,"street venue has a verifiable guard rail incident location");
    wallCar.d=wallCar.prevD=wallAt;wallCar.lane=wallCar.prevLane=wallSide*(street.GuardRailContactLane-.24f);
    wallCar.speed=wallCar.prevSpeed=65;wallRace.control.deploy(wallRace,wallCar.id,true);
    Check(wallCar.incident==5&&!wallCar.wallImpact&&wallCar.damage==0,"barrier damage not applied before actual contact");
    for(int k=0;k<200&&!wallCar.wallImpact;k++)wallRace.tick(.05f);
    Check(wallCar.wallImpact&&wallCar.retired&&wallRace.control.events.Any(e=>e.type=="BARRIER"),"actual wall envelope triggers collision, damage and retirement");
    var t=ReadTrack(assets+"/tracks","bahrain",tuning.bahrainLine);
    var race=new RaceSim(t,12,1,1,true,2026,roster);
    CheckpointChecks(t,roster);
    var model=race.dynamics;var c=race.cars[0];
    model.Mechanical=MechanicalLevel.Low;float low=model.FaultChance(90,2,0,57,22);
    model.Mechanical=MechanicalLevel.VeryHigh;Check(model.FaultChance(90,2,0,57,22)>low,"four mechanical probability presets");
    c.temp=73;for(int n=0;n<200;n++)model.UpdateTyres(c,.1f,.008f,0,0,35);
    Check(c.graining>0&&c.blistering==0,"cold tyre graining");c.temp=117;
    for(int n=0;n<200;n++)model.UpdateTyres(c,.1f,.008f,0,0,35);
    Check(c.blistering>0,"hot tyre blistering");
    c.lockup=1;float flat=c.flatSpot;model.UpdateTyres(c,1,.01f,0,0,35);
    Check(c.flatSpot>flat&&model.Grip(c,0)<1,"flat spot affects grip");
    model.AdvanceSurface(500,22,0);float dry=model.Rubber;model.AdvanceSurface(500,22,1);
    Check(dry>0&&model.Rubber<dry,"rubber builds then washes away");
    race.Retire(c,"diagnostic failure");
    Check(c.retired&&race.finished==1&&c.finish>0&&!TrafficClearance.Active(c),"terminal fault DNF counted once and removed from traffic");
    race.Retire(c,"second call");Check(race.finished==1,"duplicate retirement prevented");
    race.control.RedFlag(race,"test suspension");Check(race.control.flag==RaceControl.RED&&race.control.SpeedCap(80)==0,"race control red flag speed hold");
    var raw=new[]{0,1,2,3,4,5};var penalty=new[]{3,0,0,0,0,0};
    Check(WeekendFlow.ApplyGridPenalties(raw,penalty).SequenceEqual(new[]{1,2,3,0,4,5}),"qualifying grid penalty applied after classification");
    var neutral=new RaceSim(t,12,1,1,false,21,roster);neutral.control.enabled=false;neutral.time=50;
    for(int i=0;i<neutral.cars.Length;i++){var x=neutral.cars[i];x.d=x.prevD=t.length+150-i*14;x.lap=1;x.lane=x.prevLane=t.preferredLane(x.d);x.speed=24;}
    neutral.control.DeploySafetyCar(neutral,"Test safety vehicle deployment");
    float scStart=neutral.control.Safety.Distance;bool travelled=false,pacing=false,returning=false,finite=true;
    for(int n=0;n<18000&&neutral.control.flag==RaceControl.SAFETY_CAR;n++){
        neutral.tick(.1f);var sc=neutral.control.Safety;
        if(sc.Visible){travelled|=sc.Distance>scStart+20;finite&=float.IsFinite(sc.Distance)&&float.IsFinite(sc.Lane)&&sc.Distance>=sc.PreviousDistance;}
        pacing|=sc.Phase==SafetyCarPhase.Pacing;returning|=sc.Phase==SafetyCarPhase.PitReturn||sc.Phase==SafetyCarPhase.Restart;
    }
    Check(travelled&&pacing&&returning&&finite&&neutral.control.flag==RaceControl.GREEN,"moving safety car gathers field, returns to pits and restarts");
    neutral.control.RedFlag(neutral,"Test suspension");for(int n=0;n<60&&!neutral.control.Suspended;n++)neutral.tick(.1f);
    Check(neutral.control.Suspended&&neutral.control.Red.Phase==RedFlagProcedure.Stage.ReturnToPit,"red flag begins unscored return to pit lane");float clock=neutral.time,distance=neutral.cars[0].d,wear=neutral.cars[0].wear,fuel=neutral.cars[0].fuel;
    for(int n=0;n<100;n++)neutral.tick(.1f);
    Check(neutral.time==clock&&neutral.cars[0].d==distance&&neutral.cars[0].wear==wear&&neutral.cars[0].fuel==fuel,"red flag freezes clock, progress, tyres and fuel");
    bool queued=false,grid=false,moved=false;int active=neutral.cars.Count(c=>c.finish==0);int[] beforeOrder=neutral.order.ToArray();
    for(int n=0;n<16000&&neutral.control.flag==RaceControl.RED;n++){
        neutral.tick(.1f);queued|=neutral.control.Red.Phase==RedFlagProcedure.Stage.PitHold;
        grid|=neutral.control.Red.Phase==RedFlagProcedure.Stage.GridHold;
        moved|=neutral.cars.Any(c=>c.redPresentation&&c.redD>c.d+10);
        if(neutral.control.Red.Phase==RedFlagProcedure.Stage.PitHold&&active>1){var returning=neutral.cars.Where(c=>c.redPresentation).ToArray();Check(returning.All(c=>c.redSpeed==0),"red flag pit queue stationary");active=0;}
    }
    Check(moved&&queued&&grid&&neutral.control.flag==RaceControl.GREEN&&!neutral.control.Suspended,"red flag pit queue and dry standing restart completes");
    Check(neutral.order.SequenceEqual(beforeOrder)&&neutral.time==clock&&neutral.cars[0].wear==wear&&neutral.cars[0].fuel==fuel,"standing restart keeps classification and resources");
    var wetRestart=new RaceSim(neutral.track,8,3,3,false,779,roster);wetRestart.wetness=.76f;wetRestart.control.enabled=false;
    wetRestart.control.RedFlag(wetRestart,"wet restart test");bool wetQueued=false;
    for(int n=0;n<14000&&wetRestart.control.flag==RaceControl.RED;n++){wetRestart.tick(.1f);wetQueued|=wetRestart.control.Red.Phase==RedFlagProcedure.Stage.PitHold;}
    Check(wetQueued&&wetRestart.control.flag==RaceControl.SAFETY_CAR&&wetRestart.control.Safety.Active&&!wetRestart.control.Suspended,"wet red flag pit and rolling restart");
    var impact=new RaceSim.Car(0);CrashDamage.Impact(impact,42,1,true,true,100,12);
    Check(impact.frontWingDamage>.17f&&impact.bodyDamage>0&&impact.debrisPieces>0&&CrashDamage.RepairSeconds(impact)>5,"actual impact creates component damage and repair delay");
    CrashDamage.Repair(impact);Check(impact.damage>0&&impact.frontWingDamage==0&&impact.bodyDamage>0&&impact.wingReplaced,"front wing replacement retains structural damage");
    Check(RaceControl.ChainContactRisk(7,16,.9f,.45f)&&!RaceControl.ChainContactRisk(-5,16,.9f,.45f)&&!RaceControl.ChainContactRisk(7,16,2.3f,.45f),"secondary collision needs closing adjacent geometry");

 }
 static void CheckpointChecks(Track track,SeasonRoster roster){
    CheckpointNode RoundTrip(object value){var wire=CheckpointWire.Pack(new SessionCheckpoint{weekend=CheckpointState.Capture(value)});return JsonSerializer.Deserialize<CheckpointWire>(JsonSerializer.Serialize(wire,json),json).Unpack().weekend;}
    var a=new RaceSim(track,12,1,1,true,318,roster);a.control.enabled=false;
    var formation=new FormationLap(a);for(int i=0;i<20;i++)formation.Advance(.05f);
    var b=new RaceSim(track,12,1,1,true,318,roster);var resumedFormation=new FormationLap(b);
    CheckpointState.Restore(b,RoundTrip(a));CheckpointState.Restore(resumedFormation,RoundTrip(formation));
    formation.Advance(.05f);resumedFormation.Advance(.05f);
    Check(a.cars.Zip(b.cars).All(p=>p.First.d==p.Second.d&&p.First.lane==p.Second.lane),"checkpoint preserves formation progression");
    formation.Skip();for(int i=0;i<40;i++)a.tick(.05f);
    CheckpointState.Restore(b,RoundTrip(a));a.tick(.05f);b.tick(.05f);
    Check(JsonSerializer.Serialize(CheckpointState.Capture(a),json)==JsonSerializer.Serialize(CheckpointState.Capture(b),json),"race checkpoint preserves next tick, RNG and timing history");
    a.control.RedFlag(a,"checkpoint test");a.tick(.05f);CheckpointState.Restore(b,RoundTrip(a));a.tick(.05f);b.tick(.05f);
    Check(a.cars.Zip(b.cars).All(p=>p.First.redD==p.Second.redD)&&a.control.Red.Phase==b.control.Red.Phase,"checkpoint preserves red flag return and arrays");
    var w=new Weekend(track,12,false,roster);var flow=new WeekendFlow(w);var session=flow.OpenNext();session.EnableAutoManagement();for(int i=0;i<75;i++)session.AdvanceTick();
    var w2=new Weekend(track,12,false,roster);CheckpointState.Restore(w2,RoundTrip(w));var flow2=new WeekendFlow(w2);flow2.PrepareCheckpointSlots(flow.Completed,true);CheckpointState.Restore(flow2,RoundTrip(flow));
    session.AdvanceTick();flow2.Active.AdvanceTick();
    Check(JsonSerializer.Serialize(CheckpointState.Capture(flow),json)==JsonSerializer.Serialize(CheckpointState.Capture(flow2),json),"managed session checkpoint preserves deterministic next step");
    var malformed=RoundTrip(a);malformed.children[0].name="unknown";bool rejected=false;
    try{CheckpointState.Restore(b,malformed);}catch(ArgumentException){rejected=true;}Check(rejected,"unknown checkpoint field rejected");
    var cyclic=CheckpointWire.Pack(new SessionCheckpoint{weekend=CheckpointState.Capture(w)});cyclic.nodes[cyclic.weekend].children[0]=cyclic.weekend;rejected=false;
    try{cyclic.Unpack();}catch(ArgumentException){rejected=true;}Check(rejected,"cyclic checkpoint references rejected");
    var damaged=new RaceSim.Car(0){frontWingDamage=.6f,bodyDamage=.4f,rearWingDamage=.3f,damage=.7f,replaceFrontWing=false};
    Check(CrashDamage.RepairSeconds(damaged)==0,"declined wing replacement has no service charge");CrashDamage.Repair(damaged);Check(damaged.frontWingDamage==.6f,"declined replacement preserves wing damage");
    var strategy=new RaceSim(track,12,1,1,false,5,roster);var car=strategy.cars[0];car.stintTyres[0]=0;Array.Fill(car.tyreStock,0);car.tyreStock[2]=1;
    Check(RaceStrategy.BestAvailable(strategy,car,4,true)==2,"strategy uses only available alternative compound");
    car.stintTyres[0]=3;Check(RaceStrategy.UsedAlternative(car),"wet stint satisfies compound exemption");
 }
 static void Main(string[] args){
    string assets=Path.GetFullPath(args.Length>0?args[0]:"assets");
    var look=Data<BahrainLook>(assets+"/data/bahrain-look.json");look.Validate();
    Check(look.dry.zenith.Max()>.04f&&look.dry.zenith.Max()<.1f&&look.dry.horizon.Max()>look.dry.zenith.Max()&&look.dry.horizon.Max()<.2f&&look.dry.sunIntensity>.8f&&look.sunPitch>70,"Bahrain night sky and overhead floodlight approximation");
    using(var arch=JsonDocument.Parse(File.ReadAllText(assets+"/data/bahrain-architecture.json"))){
      var profile=arch.RootElement;
      Check(profile.GetProperty("pit").GetProperty("garages").GetInt32()==39&&profile.GetProperty("tower").GetProperty("floors").GetInt32()==8,"Bahrain documented pit and Sakhir Tower counts");
      Check(profile.GetProperty("budget").GetProperty("maxNewTriangles").GetInt32()<=39000&&profile.GetProperty("budget").GetProperty("maxNewBatches").GetInt32()<=96,"Bahrain architecture mobile geometry budget");
      var access=profile.GetProperty("access");
      Check(access.GetProperty("maxTriangles").GetInt32()<=2040&&access.GetProperty("raceClearanceM").GetSingle()>=20&&access.GetProperty("minNetworkSegments").GetInt32()>=3,"Bahrain mapped service access budget and safety clearance");
    }
    Check(look.dry.sunIntensity>look.wet.sunIntensity&&look.dry.fogEnd>look.wet.fogEnd,"Bahrain weather reduces light and visibility coherently");
    Check(Math.Abs(look.Roughness(0)-look.dryRoughness)<.0001f&&Math.Abs(look.Roughness(1)-look.wetRoughness)<.0001f&&look.Roughness(.5f)<look.Roughness(.25f),"Bahrain asphalt roughness dry to wet");
    Check(look.Roughness(-1)==look.Roughness(0)&&look.Roughness(2)==look.Roughness(1),"Bahrain look clamps weather boundaries");
    Check(look.camera.Anchor(-1)<look.camera.Anchor(0)&&look.camera.Anchor(look.camera.anchorSpacing)==look.camera.Anchor(0)+look.camera.anchorSpacing,"Bahrain stable broadcast anchor including grid start");
    bool badLook=false;float originalFog=look.wet.fogEnd;look.wet.fogEnd=look.dry.fogEnd;
    try{look.Validate();}catch(ArgumentException){badLook=true;}look.wet.fogEnd=originalFog;
    Check(badLook,"Bahrain visual profile rejects incoherent weather");
    var d=Data<RosterData>(assets+"/data/season-2026.json");var tuning=Data<GridTuning>(assets+"/data/grid-tuning.json");var standard=new SeasonRoster(d.teams,3,tuning);
    var custom=standard.withCustom(SeasonRoster.createCustom(tuning,"Apex GP","APX","30B49A","A. Morgan",2,"R. Silva",4));
    Check(standard.carCount()==22&&custom.carCount()==24,"rosters 22/24");
    Check(custom.sourceTeam(11).name=="Apex GP"&&custom.slotDriver(custom.playerSlot(0)).name=="A. Morgan","custom mapping");
    Check(Enumerable.Range(0,24).All(i=>custom.slotForSourceDriver(custom.sourceDriverIndex(i))==i),"round-trip stable slots");
    bool rejected=false;try{standard.withCustom(SeasonRoster.createCustom(tuning,"Apex GP","MER","30B49A","A. Morgan",2,"R. Silva",4));}catch(ArgumentException){rejected=true;}Check(rejected,"duplicate team code rejected");
    Check(ChassisCatalog.Required.Count==12&&ChassisCatalog.Required.Distinct().Count()==12,"twelve distinct visual chassis resources");
    string[] chosen={ChassisCatalog.McLaren,ChassisCatalog.Ferrari,ChassisCatalog.RedBull,ChassisCatalog.Mercedes,ChassisCatalog.Aston,ChassisCatalog.Alpine,ChassisCatalog.RacingBulls,ChassisCatalog.Haas,ChassisCatalog.Williams,ChassisCatalog.Audi,ChassisCatalog.Cadillac};
    for(int player=0;player<11;player++){
      var rr=standard.standard(player);
      Check(Enumerable.Range(0,rr.carCount()).All(i=>ChassisCatalog.ForTeam(rr.slotTeam(i/2).id)==chosen[rr.sourceTeamIndex(i/2)]),"team chassis assignment independent of player slot "+player);
    }
    Check(ChassisCatalog.Required.Select(ChassisCatalog.MarkingModel).Distinct().Count()==5,"unchanged base tyres reuse exactly five fitted atlas families");
    Check(ChassisCatalog.ForTeam(custom.sourceTeam(11).id)==ChassisCatalog.Custom,"custom team visual chassis");
    if(args.Length>1&&args[1]=="--rracing-only"){RracingChecks(assets,tuning,standard);Console.WriteLine("TOTAL PASS "+count);return;}
    MotionChecks();LayoutChecks();RracingChecks(assets,tuning,standard);
    if(args.Length>2&&args[1]=="--drive-only"){
      var authored=new Track("bahrain",Data<VenueData>(args[2]),tuning.bahrainLine);
      if(authored.HasKerbAtlas)KerbAndMotionChecks(authored,standard);
      foreach(var roster in new[]{standard,custom})foreach(bool wet in new[]{false,true}){
        var a=new RaceSim(authored,12,1,1,wet,42,roster);var b=new RaceSim(authored,12,1,1,wet,42,roster);bool valid=true,boxSeen=false;float maxResidual=0;int violations=0,overlap=0;
        int slot=roster.playerSlot(0);
        for(int i=0;i<80000&&!a.complete;i++){
          if(i==3000){a.callPit(slot);b.callPit(slot);}a.tick(.05f);b.tick(.05f);
          foreach(var x in a.cars){float res=Math.Abs(x.lane-x.prevLane-(x.pit<2?x.routeLaneVelocity*.05f:0));maxResidual=Math.Max(res,maxResidual);bool good=float.IsFinite(x.d)&&float.IsFinite(x.lane)&&x.d>=x.prevD&&Math.Abs(x.lane-x.prevLane)<=2.1f;if(!good&&violations++<5)Console.WriteLine($"BAD {i} car={x.id} pit={x.pit} d={x.d} prev={x.prevD} lane={x.lane} prevLane={x.prevLane} ref={x.routeLaneVelocity} residual={res}");valid&=good;}
          for(int u=0;u<a.cars.Length;u++)for(int v=u+1;v<a.cars.Length;v++){if(TrafficClearance.BodiesOverlap(authored,a.cars[u],a.cars[v])){overlap++;if(overlap<=8){var e=a.cars[u];var f=a.cars[v];Console.WriteLine($"OVERLAP {i} {u}/{v} d={e.d:F2}/{f.d:F2} lane={e.lane:F2}/{f.lane:F2} prev={e.prevLane:F2}/{f.prevLane:F2} pit={e.pit}/{f.pit} sp={e.speed:F2}/{f.speed:F2}");}}}
          var z=a.cars[slot];if(z.pit==3&&z.speed==0&&Math.Abs(authored.wrap(z.d-authored.pitEntry)-authored.PitBox(tuning,slot/2,roster.teamCount()))<.25f)boxSeen=true;
        }
        string suffix=roster.carCount()+" wet="+wet;
        Console.WriteLine($"DIAG {suffix} complete={a.complete} finished={a.finished} valid={valid} violations={violations} maxResidual={maxResidual} bodyOverlapTicks={overlap} deterministic={a.cars.Zip(b.cars,(x,y)=>x.d==y.d&&x.lane==y.lane).All(x=>x)}");
        Check(valid&&a.complete&&a.finished==roster.carCount()&&a.order.SequenceEqual(b.order)&&a.cars.Zip(b.cars,(x,y)=>x.d==y.d&&x.lane==y.lane).All(x=>x),"authored driving continuity/determinism "+suffix);
        Check(boxSeen&&a.cars[slot].stops>0,"authored pit stops at marked box "+suffix);
        Check(overlap<=10,"authored bounded body-envelope contacts "+suffix+" ("+overlap+" pair-ticks; not zero)");
      }
      Console.WriteLine("TOTAL PASS "+count);return;
    }
    if(args.Length>1&&args[1]=="--managed-only"){
      ManagedWeekendChecks(ReadTrack(assets+"/tracks","bahrain",tuning.bahrainLine),standard,custom);
      if(args.Length>2)ManagedWeekendChecks(new Track("bahrain",Data<VenueData>(args[2]),tuning.bahrainLine),standard,custom);
      Console.WriteLine("TOTAL PASS "+count);return;
    }
    var calendar=JsonSerializer.Deserialize<VenueData[]>(File.ReadAllText(assets+"/tracks/calendar.track"),json);
    Check(calendar.Length==25,"25 geographic venue datasets");
    var active=ActiveCalendar.FromLegacy(calendar);
    Check(active.Length==24&&active.All(v=>v.key!="sepang")&&active.Select(v=>v.key).SequenceEqual(calendar.Skip(1).Select(v=>v.key)),"active Unity calendar removes Sepang only");
    var bahrainEntry=active.Single(v=>v.key=="bahrain");
    Check(ActiveCalendar.SelectionLabel(bahrainEntry)=="Bahrain International Circuit\nBahrain"&&bahrainEntry.location=="Sakhir","Bahrain circuit name, Sakhir remains location");
    foreach(var roster in new[]{standard,custom}){
      var old=new Career(roster,25);
      var initial=CareerSnapshot.From(old);initial.schemaVersion=1;
      Check(initial.Restore(roster,24).round==0&&initial.Restore(roster,24).rounds==24,"unstarted legacy career migrates "+roster.carCount());
      if(!old.design(1))throw new Exception("legacy design setup");
      var order=Enumerable.Range(0,roster.carCount()).ToArray();var classes=Enumerable.Repeat(true,roster.carCount()).ToArray();
      if(!old.record(0,order,classes))throw new Exception("legacy Sepang result setup");
      var prior=CareerSnapshot.From(old);prior.schemaVersion=1;
      var serialized=JsonSerializer.Serialize(prior,json);var restored=JsonSerializer.Deserialize<CareerSnapshot>(serialized,json).Restore(roster,24);
      Check(restored.round==0&&active[restored.round].key==calendar[old.round].key&&restored.job==old.job&&restored.due-restored.round==old.due-old.round,"legacy next round and pending research preserved "+roster.carCount());
      Check(restored.driverPoints.SequenceEqual(old.driverPoints)&&restored.balance==old.balance&&restored.spent==old.spent&&restored.lastFinish.SequenceEqual(old.lastFinish)&&restored.year==old.year&&restored.roster.carCount()==old.roster.carCount(),"legacy points, balance and roster preserved "+roster.carCount());
      var latest=CareerSnapshot.From(restored);
      Check(latest.schemaVersion==2&&latest.Restore(roster,24).round==restored.round,"schema 2 roundtrip "+roster.carCount());
      old.round=25;var complete=CareerSnapshot.From(old);complete.schemaVersion=1;
      Check(complete.Restore(roster,24).seasonComplete()&&complete.Restore(roster,24).round==24,"completed season remains complete "+roster.carCount());
    }
    foreach(var v in calendar){var tr=ReadTrack(assets+"/tracks",v.key);Check(tr.n>100&&tr.path.All(p=>float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z))&&GridGeometry.pitBox(tuning,tr.pitSpan,11,12)<tr.pitSpan&&GridGeometry.pitBox(tuning,tr.pitSpan,1,12)-GridGeometry.pitBox(tuning,tr.pitSpan,0,12)>=4.7f,"venue "+v.key);}
    var track=ReadTrack(assets+"/tracks","bahrain");var wk=new Weekend(track,12,true,custom);wk.practice();wk.qualify();Check(wk.grid.Distinct().Count()==24&&wk.grid.Length==24,"qualifying 24");
    foreach(var roster in new[]{standard,custom})foreach(bool wet in new[]{false,true}){
      var a=new RaceSim(track,12,1,1,wet,42,roster);var b=new RaceSim(track,12,1,1,wet,42,roster);a.cars[roster.playerSlot(0)].energyMode=2;b.cars[roster.playerSlot(0)].energyMode=2;bool wetSeen=false,boost=false;
      for(int i=0;i<40000&&!a.complete;i++){if(i==1500){a.callPit(roster.playerSlot(0));b.callPit(roster.playerSlot(0));}a.tick(.1f);b.tick(.1f);wetSeen|=a.wetness>.18f;boost|=a.cars[roster.playerSlot(0)].boost;}
      Check(a.complete&&a.finished==roster.carCount()&&a.order.Distinct().Count()==roster.carCount(),"race finish "+roster.carCount()+" wet="+wet);
      Check(a.order.SequenceEqual(b.order)&&a.cars.Zip(b.cars,(x,y)=>x.d==y.d&&x.wear==y.wear&&x.energy==y.energy).All(x=>x),"seed repeatability "+roster.carCount()+" wet="+wet);
      Check(a.cars[roster.playerSlot(0)].stops>0&&boost&&(!wet||wetSeen),"pit/boost/weather "+roster.carCount()+" wet="+wet);
    }
    // Preserve the original 45 checks on the unchanged legacy paths; validate the opt-in live Bahrain separately.
    var bh=ReadTrack(assets+"/tracks","bahrain",tuning.bahrainLine);
    ManagedWeekendChecks(bh,standard,custom);
    var line=bh.racingLine;var cfg=tuning.bahrainLine;
    Check(line!=null&&line.Count==(int)Math.Ceiling(bh.length/cfg.sampleMeters)&&Math.Abs(line.measuredCenterLength-bh.length)<bh.length*.01f,"Bahrain 2m arc-length geometry");
    Check(line.lineCurvatureEnergy<=line.centerCurvatureEnergy&&line.measuredLineLength>bh.length*.95f&&line.measuredLineLength<bh.length*1.05f,"Bahrain curvature objective");
    bool bounded=true,continuous=true,braking=true,accelerating=true;float largestOffset=0;
    for(int i=0;i<line.Count;i++){
      float x=i*line.Step,y=x+line.Step,ds=line.Step;
      float a=bh.preferredLane(x),b=bh.preferredLane(y),v0=bh.speed(x),v1=bh.speed(y);
      bounded&=float.IsFinite(a)&&Math.Abs(a)<=cfg.maxOffset+.001f&&Math.Abs(a)+cfg.carHalfWidth+cfg.edgeMargin<=bh.width*.5f+.001f;
      largestOffset=Math.Max(largestOffset,Math.Abs(a));
      continuous&=Math.Abs(b-a)<=ds*.38f&&float.IsFinite(bh.motionYaw(x,a,(b-a)/ds));
      braking&=float.IsFinite(v0)&&v0>0&&v0<=cfg.straightSpeed+.01f&&v0*v0-v1*v1<=2*cfg.braking*ds+1;
      accelerating&=v1*v1-v0*v0<=2*cfg.acceleration*ds+1;
    }
    Check(bounded&&largestOffset>.5f,"Bahrain nontrivial bounded racing line");
    Check(continuous&&Math.Abs(bh.preferredLane(-.01f)-bh.preferredLane(.01f))<.02f&&Math.Abs(bh.speed(-.01f)-bh.speed(.01f))<.1f,"Bahrain line and lap seam continuity");
    Check(braking&&accelerating,"Bahrain acceleration/braking envelope");
    var seamA=bh.lanePoint(-.01f,bh.preferredLane(-.01f));var seamB=bh.lanePoint(.01f,bh.preferredLane(.01f));
    Check(Math.Sqrt(Math.Pow(seamA.x-seamB.x,2)+Math.Pow(seamA.z-seamB.z,2))<.05,"Bahrain positional seam");
    var other=ReadTrack(assets+"/tracks","monza",cfg);
    Check(other.racingLine!=null,"Monza geometry rollout alongside Bahrain");
    foreach(var roster in new[]{standard,custom})foreach(bool wet in new[]{false,true}){
      var a=new RaceSim(bh,12,1,1,wet,42,roster);var b=new RaceSim(bh,12,1,1,wet,42,roster);bool valid=true,lanesMoved=false,boost=false,wetSeen=false;
      a.cars[roster.playerSlot(0)].energyMode=2;b.cars[roster.playerSlot(0)].energyMode=2;
      for(int i=0;i<40000&&!a.complete;i++){
        if(i==1500){a.callPit(roster.playerSlot(0));b.callPit(roster.playerSlot(0));}
        a.tick(.1f);b.tick(.1f);
        wetSeen|=a.wetness>.18f;boost|=a.cars[roster.playerSlot(0)].boost;
        foreach(var z in a.cars){
          bool motionValid=float.IsFinite(z.d)&&float.IsFinite(z.speed)&&float.IsFinite(z.lane)&&z.speed>=0&&z.d>=z.prevD&&Math.Abs(z.lane-z.prevLane)<=.501f;
          if(valid&&!motionValid)Console.WriteLine("MOTION DIAGNOSTIC "+z.id+" t="+a.time+" d="+z.d+" prevD="+z.prevD+" lane="+z.lane+" prevLane="+z.prevLane+" speed="+z.speed+" pit="+z.pit+" retired="+z.retired);
          valid&=motionValid;
          lanesMoved|=z.pit==0&&Math.Abs(z.lane-z.prevLane)>.02f;
        }
      }
      string suffix=roster.carCount()+" wet="+wet;
      Check(a.complete&&a.finished==roster.carCount()&&a.order.Distinct().Count()==roster.carCount(),"Bahrain live line race finish "+suffix);
      Check(valid&&lanesMoved,"Bahrain finite continuous car motion "+suffix);
      Check(a.order.SequenceEqual(b.order)&&a.cars.Zip(b.cars,(x,y)=>x.d==y.d&&x.lane==y.lane&&x.wear==y.wear&&x.energy==y.energy).All(x=>x),"Bahrain line determinism "+suffix);
      Check(a.cars[roster.playerSlot(0)].stops>0&&boost&&(!wet||wetSeen),"Bahrain line pit/boost/weather "+suffix);
    }
    var c=new Career(custom,25);Check(c.design(1)&&c.coach(0),"career operations");
    int[] result=Enumerable.Range(0,24).OrderBy(i=>i==22?-2:i==23?-1:i).ToArray();bool[] classified=Enumerable.Repeat(true,24).ToArray();
    Check(c.record(0,result,classified)&&c.constructorPoints(11)==43&&!c.record(0,result,classified),"points and double record guard");
    if(args.Length>1){
      var author=Data<VenueData>(args[1]);var authored=new Track("bahrain",author,tuning.bahrainLine);
      ManagedWeekendChecks(authored,standard,custom);
      AutoWeekendChecks(authored,standard);
      KerbAndMotionChecks(authored,standard);
      Check(author.pitBoxes!=null&&author.pitBoxes.Length==2&&author.pit[0]==1&&author.width==14,"authored Bahrain source road and pit geometry");
      float signed=0;for(int i=0;i<authored.n;i++){var a=authored.path[i];var b=authored.path[(i+1)%authored.n];signed+=a.x*b.z-a.z*b.x;}
      Check(signed<0&&authored.pitSide==1,"Bahrain clockwise lap and pit on right");
      var before=authored.point(400);var earlier=authored.point(380);var after=authored.point(520);var corner=authored.point(500);
      Check((before.x-earlier.x)*(after.z-corner.z)-(before.z-earlier.z)*(after.x-corner.x)<0,"Bahrain Turn 1 is right-hand");
      Check(authored.path.Max(x=>x.y)-authored.path.Min(x=>x.y)>12,"Bahrain geographic elevation range");
      Check(authored.racingLine.Count==2706&&Math.Abs(authored.racingLine.measuredCenterLength-authored.length)<authored.length*.02f,"authored Bahrain closed continuous lap");
      for(int n=11;n<=12;n++){float first=authored.PitBox(tuning,0,n),last=authored.PitBox(tuning,n-1,n);Check(first>0&&last<authored.pitSpan&&(last-first)/(n-1)>=4.7f,"authored Bahrain pit box capacity "+n);}
      foreach(var roster in new[]{standard,custom})foreach(bool wet in new[]{false,true}){
        var a=new RaceSim(authored,12,1,1,wet,42,roster);var b=new RaceSim(authored,12,1,1,wet,42,roster);bool finite=true;int contacts=0;
        for(int i=0;i<80000&&!a.complete;i++){
          if(i==3000){a.callPit(roster.playerSlot(0));b.callPit(roster.playerSlot(0));}a.tick(.05f);b.tick(.05f);
          finite&=a.cars.All(x=>float.IsFinite(x.d)&&float.IsFinite(x.lane));
          for(int u=0;u<a.cars.Length;u++)for(int v=u+1;v<a.cars.Length;v++)if(TrafficClearance.BodiesOverlap(authored,a.cars[u],a.cars[v]))contacts++;
        }
        Check(contacts<=10,"authored bounded body-envelope contacts "+roster.carCount()+" wet="+wet+" ("+contacts+" pair-ticks; not zero)");
        Check(finite&&a.complete&&a.finished==roster.carCount()&&a.order.SequenceEqual(b.order)&&a.cars.Zip(b.cars,(x,y)=>x.d==y.d&&x.lane==y.lane).All(x=>x),"authored Bahrain seeded race "+roster.carCount()+" wet="+wet);
        Check(a.cars[roster.playerSlot(0)].stops>0,"authored Bahrain pit stop "+roster.carCount()+" wet="+wet);
      }
    }
    bool disposed=false;int stages=0;
    using(var gate=new RaceLoadGate(LaunchSteps(false,()=>disposed=true))){
      while(gate.Advance()){if(gate.Ready)throw new Exception("Race started before loading finished");stages++;}
      Check(gate.Ready&&gate.Finished&&gate.Error==null&&stages==3,"race launch gate completes all stages before commit");
    }
    Check(disposed,"race launch gate releases success iterator");
    disposed=false;stages=0;
    using(var gate=new RaceLoadGate(LaunchSteps(true,()=>disposed=true))){
      while(gate.Advance())stages++;
      Check(!gate.Ready&&gate.Finished&&gate.Error is InvalidOperationException&&stages==2&&!gate.Advance(),"race launch failure never activates simulation");
    }
    Check(disposed,"race launch failure releases partial iterator");
    disposed=false;
    var cancelled=new RaceLoadGate(LaunchSteps(false,()=>disposed=true));cancelled.Advance();cancelled.Dispose();
    Check(disposed&&!cancelled.Ready&&!cancelled.Advance(),"race launch cancelled iterator cannot become ready");
    Console.WriteLine("TOTAL PASS "+count);
 }
}

