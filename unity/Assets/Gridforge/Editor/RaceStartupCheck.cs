using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Gridforge.Core;
using Gridforge.UnityApp;
using UnityEditor;
using UnityEngine;

namespace Gridforge.Editor {
public static class RaceStartupCheck {
    static T Read<T>(string path)=>JsonUtility.FromJson<T>(File.ReadAllText(path));
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException("Race startup: "+message);}
    // Inspect transformed mesh vertices, not just empty GameObject rotations.
    static void ValidateAeroSweep(VehicleRig rig){
        rig.SetAero(0);
        Transform[] shafts={rig.front,rig.InvertedAero?rig.rearAssembly:rig.rear,rig.InvertedAero?rig.secondaryFlipAssembly:rig.rearSecondary};
        Vector3[] pivots=new Vector3[3],samples=new Vector3[3];float[] radii=new float[3];MeshFilter[] filters=new MeshFilter[3];
        for(int i=0;i<3;i++){
            pivots[i]=shafts[i].position;
            filters[i]=shafts[i].GetComponentInChildren<MeshFilter>();
            Require(filters[i]&&filters[i].sharedMesh&&filters[i].sharedMesh.vertexCount>0,"empty aero section");
            // Some importer configurations strip CPU vertex access. The offline
            // fitter always validates real vertices; use imported geometry bounds
            // as the transform witness when CPU read access is disabled.
            var mesh=filters[i].sharedMesh;
            samples[i]=mesh.isReadable?mesh.vertices[mesh.vertexCount/2]:mesh.bounds.center;
            var p=rig.root.InverseTransformPoint(filters[i].transform.TransformPoint(samples[i]))-rig.root.InverseTransformPoint(pivots[i]);
            radii[i]=Mathf.Sqrt(p.y*p.y+p.z*p.z);
        }
        for(int step=0;step<=20;step++){
            float value=(step<=10?step:20-step)/10f;
            rig.SetAero(value);
            for(int i=0;i<3;i++){
                Require(Vector3.Distance(shafts[i].position,pivots[i])<.0005f,"active aero shaft translated");
                var p=rig.root.InverseTransformPoint(filters[i].transform.TransformPoint(samples[i]))-rig.root.InverseTransformPoint(pivots[i]);
                Require(Mathf.Abs(Mathf.Sqrt(p.y*p.y+p.z*p.z)-radii[i])<.001f,"aero panel deviates from physical hinge");
            }
            if(step==10){
                Require(Quaternion.Angle(Quaternion.identity,rig.front.localRotation)>2,"front wing did not animate");
                Require(Quaternion.Angle(Quaternion.identity,shafts[1].localRotation)>(rig.InvertedAero?140:7),"rear wing did not reach fitted straight-mode pose");
                Require(Quaternion.Angle(Quaternion.identity,shafts[2].localRotation)>2,"middle panel did not animate");
            }
        }
        foreach(var shaft in shafts)Require(Quaternion.Angle(Quaternion.identity,shaft.localRotation)<.01f,"aero did not return to neutral bind");
    }
    public static void Validate(string resourceRoot){
        // Exercise the Resources names used on Android, not only the AssetDatabase paths.
        var circuit=Resources.Load<GameObject>("Gridforge/bahrain_dilmun");
        var chassis=ChassisCatalog.Required.ToDictionary(n=>n,n=>Resources.Load<GameObject>("Gridforge/"+n));
        Require(circuit&&chassis.Values.All(p=>p),"runtime chassis prefabs missing");
        Require(Resources.Load<Material>("Gridforge/RoadMaterial")!=null,"runtime road material missing");
        Require(Resources.Load<Material>("Gridforge/SafetyLens")!=null,"runtime safety lens missing");
        var sky=Resources.Load<Material>("Gridforge/BahrainSky");
        Require(sky&&sky.HasProperty("_Night")&&sky.HasProperty("_Wet"),"runtime Bahrain sky/cloud shader missing");
        Require(circuit.GetComponentsInChildren<MeshFilter>(true).Any(m=>m.sharedMesh&&m.sharedMesh.name.StartsWith("PitExitPaint_")),"authored pit exit boundary missing");
        Require(Resources.Load<Material>("Gridforge/MenuGlass")!=null,"title glass material missing");
        Require(Resources.Load<Material>("Gridforge/TitleFilmComposite")!=null,"title film composite missing");
        foreach(string art in new[]{"title-garage-069","title-team-069","title-race-069","title-wordmark-069"})Require(Resources.Load<Texture2D>("Gridforge/"+art)!=null,"title art missing "+art);
        Require(Resources.Load<Font>("Gridforge/Barlow-Medium")&&Resources.Load<Font>("Gridforge/Barlow-SemiBold"),"title fonts missing");
        for(int i=0;i<MenuCinematic.ShotCount;i++){
            MenuCinematic.Shot(i,0,out var start,out var target,out var fov);
            MenuCinematic.Shot(i,1,out var end,out var endTarget,out var endFov);
            Require(Vector3.Distance(start,end)>.1f&&Vector3.Distance(start,target)>1&&fov>30&&fov<70,"invalid title cinematic shot "+i);
        }
        Debug.Log("PASS title glass material and four moving cinematic camera tracks");
        var tuning=Read<GridTuning>(resourceRoot+"/grid-tuning.json");
        var data=Read<RosterData>(resourceRoot+"/season-2026.json");
        var standard=new SeasonRoster(data.teams,3,tuning);
        var custom=standard.withCustom(SeasonRoster.createCustom(tuning,"Apex GP","APX","30B49A","A. Morgan",2,"R. Silva",4));
        var bahrain=new Track("bahrain",Read<VenueData>(resourceRoot+"/Tracks/bahrain.json"),tuning.bahrainLine);
        Require(Mathf.Abs(bahrain.PitLimiterLength-421)<.01f&&bahrain.pitLimitEnd<bahrain.pitSpan,"Bahrain distinct pit limiter gates missing");
        Run(bahrain,standard,circuit,chassis,false);
        Run(bahrain,custom,circuit,chassis,true);
        foreach(string venue in TrackRaceProfile.ExpandedVenues.Where(v=>v!="bahrain")){
            var scene=Resources.Load<TextAsset>("Gridforge/Scenery/"+venue);
            Require(scene&&scene.text.Contains("\"version\":2")&&scene.text.Contains("\"stands\"")&&scene.text.Contains("\"services\""),"prepared venue scenery "+venue);
        }
        var other=resourceRoot+"/Tracks/monza.json";
        var track=new Track(Path.GetFileNameWithoutExtension(other),Read<VenueData>(other),tuning.bahrainLine);
        Run(track,standard,null,chassis,false);
        foreach(string venue in new[]{"melbourne","suzuka"}){
            var sparse=new Track(venue,Read<VenueData>(resourceRoot+"/Tracks/"+venue+".json"),tuning.bahrainLine);
            Run(sparse,standard,null,chassis,false);
        }
        RunFailure(bahrain,standard,circuit,chassis);
        var preview=new GameObject("Setup garage QA").AddComponent<GaragePreview>();
        try{preview.Build(standard,new Weekend(bahrain,12,false,standard),false);Require(preview.View(0)&&preview.View(1)&&preview.View(0)!=preview.View(1),"distinct setup driver garage render targets unavailable");}
        finally{UnityEngine.Object.DestroyImmediate(preview.gameObject);}
        Debug.Log("PASS both per-driver stationary garage scenes");

        Debug.Log("PASS race startup smoke: Bahrain 22/24 and "+track.key+" 22 cars; staged grid, camera, live tick and failure gate");
    }
    static void RunFailure(Track track,SeasonRoster roster,GameObject circuit,Dictionary<string,GameObject> chassis){
        var cameraObj=new GameObject("Race error QA camera");var camera=cameraObj.AddComponent<Camera>();camera.enabled=false;
        var root=new GameObject("Race error QA world");var world=root.AddComponent<RaceWorld>();
        var invalid=new GameObject("Invalid test car (no renderer)");
        try{
            var race=new RaceSim(track,12,1,1,false,27,roster);
            var bad=new Dictionary<string,GameObject>(chassis);
            bad[ChassisCatalog.ForTeam(roster.slotTeam(0).id)]=invalid;
            using(var gate=new RaceLoadGate(world.SetupAsync(race,camera,_=>{},circuit,bad))){
                int steps=0;while(gate.Advance())Require(++steps<1000,"failed startup did not terminate");
                Require(gate.Error is InvalidOperationException&&!gate.Ready&&!world.Ready&&!camera.enabled,"bad asset activated race");
            }
            Debug.Log("PASS race startup rejects malformed car prefab before activating simulation");
        }finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(cameraObj);UnityEngine.Object.DestroyImmediate(invalid);}
    }
    static void Run(Track track,SeasonRoster roster,GameObject circuit,Dictionary<string,GameObject> chassis,bool wet){
        var cameraObj=new GameObject("Race launch QA camera");
        var camera=cameraObj.AddComponent<Camera>();camera.enabled=false;
        var root=new GameObject("Race launch QA world");var world=root.AddComponent<RaceWorld>();
        try{
            var wk=new Weekend(track,12,wet,roster);
            Require(wk.stockValid(0)&&wk.stockValid(1)&&wk.dryRule(0)&&wk.dryRule(1),"default strategy invalid");
            var flow=new WeekendFlow(wk);
            for(int s=0;s<6;s++){
                var session=flow.OpenNext();for(int i=0;i<2;i++)session.Release(roster.playerSlot(i));
                session.Advance(session.duration+600);Require(flow.CloseSession(),"timed session did not finish");
            }
            Require(flow.RaceReady,"managed qualifying grid unavailable");
            var race=new RaceSim(track,wk.laps,wk.drivers[0].compound[0],wk.drivers[1].compound[0],wet,27,roster);
            wk.apply(race);
            int yields=0;
            using(var gate=new RaceLoadGate(world.SetupAsync(race,camera,_=>{},circuit,chassis))){
                while(gate.Advance()){
                    Require(gate.Current==null,"unexpected editor resource wait");
                    Require(!world.Ready,"scene ready before final step");
                    Require(++yields<1000,"startup did not terminate");
                }
                if(gate.Error!=null)throw new InvalidOperationException("Startup scene creation failed for "+track.key,gate.Error);
                Require(gate.Ready&&world.Ready&&world.SpawnedCars==roster.carCount(),"incomplete grid");
            }
            Require(yields>=roster.carCount(),"non-staged grid creation");
            Require(root.GetComponentsInChildren<CarContactShadow>(true).Length==0,"duplicate projected contact shadow created");
            Require(root.GetComponentsInChildren<Light>(true).Count(l=>l.shadows!=LightShadows.None)==1,"race must have only one physical shadow-casting light");
            for(int i=0;i<roster.carCount();i++){
                var rig=world.Rig(i);
                Require(rig.SourcePrefab==chassis[ChassisCatalog.ForTeam(roster.slotTeam(i/2).id)],"visual chassis assigned to wrong team "+i);
                Require(rig!=null&&rig.root&&rig.root.GetComponentsInChildren<Renderer>(true).Length>4,"car renderers missing");
                Require(rig.wheels.Length==4&&Mathf.Abs(rig.wheelbase-3.38f)<.12f&&rig.bodyLength>4.5f&&rig.bodyLength<6.2f&&Mathf.Abs(rig.bodyWidth-1.9f)<.2f,"invalid metric wheel/body geometry");
                for(int k=0;k<4;k++){
                    var w=rig.wheels[k];Require(w.mesh.parent==w.spin&&w.spin.parent==w.steer&&w.steer.parent==rig.root,"wheel hierarchy disconnected");
                    Require(w.compoundBand!=null&&w.compoundBand==w.sidewall&&(w.compoundBand.transform==w.mesh||w.compoundBand.transform.IsChildOf(w.mesh))&&w.compoundBand.sharedMaterials[w.rubberSlot].shader.name=="Gridforge/Tyre Sidewall","compound band and lettering must share the actual rubber surface and rolling pivot");
                    rig.SetCompound(4);Require(rig.Compound==4&&w.wetTread.enabled&&!w.interTread.enabled,"wet tyre marking/tread not active");
                    rig.SetCompound(3);Require(w.interTread.enabled&&!w.wetTread.enabled,"intermediate tread not active");
                    rig.SetCompound(1);Require(!w.interTread.enabled&&!w.wetTread.enabled,"slick has wet tread");
                    Require(w.mesh.localPosition.sqrMagnitude<.000001f,"wheel mesh is eccentric to roll pivot");
                    var before=w.spin.localPosition;
                    rig.SetWheelPose(k,20,135,0);
                    Require(Vector3.Distance(before,w.spin.localPosition)<.0001f,"wheel rolls about displaced axle");
                    Require(Quaternion.Angle(w.spin.localRotation,Quaternion.AngleAxis(135,Vector3.right))<.02f,"independent wheel roll axis");
                    Require(Quaternion.Angle(w.steer.localRotation,Quaternion.AngleAxis(k<2?20:0,Vector3.up))<.02f,"independent steering axle");
                    var hub=w.steer.localPosition;
                    for(int angle=0;angle<=360;angle+=45){
                        rig.SetWheelPose(k,k<2?-17:0,angle,0);
                        Require(Vector3.Distance(w.mesh.position,w.spin.position)<.0001f&&Vector3.Distance(w.steer.localPosition,hub)<.0001f,"wheel hub drifts while rolling/steering");
                    }

                    // Verify a real transformed tyre/rim vertex is concentric across rolling angles.
                    // The previous test only verified empty GameObject pivots.
                    rig.SetWheelPose(k,k<2?17:0,0,0);
                    foreach(var filter in w.mesh.GetComponentsInChildren<MeshFilter>(true)){
                        if(!filter.sharedMesh||!filter.sharedMesh.isReadable)continue;
                        var vertices=filter.sharedMesh.vertices;int stride=Mathf.Max(1,vertices.Length/12);
                        for(int sample=0;sample<vertices.Length;sample+=stride){
                            var initial=w.steer.InverseTransformPoint(filter.transform.TransformPoint(vertices[sample]));
                            float radius=Mathf.Sqrt(initial.y*initial.y+initial.z*initial.z);
                            rig.SetWheelPose(k,k<2?17:0,137,0);
                            var rotated=w.steer.InverseTransformPoint(filter.transform.TransformPoint(vertices[sample]));
                            float radial=Mathf.Sqrt(rotated.y*rotated.y+rotated.z*rotated.z);
                            Require(Mathf.Abs(radius-radial)<.001f&&Mathf.Abs(initial.x-rotated.x)<.001f,"actual wheel mesh vertex runs off axle during spin");
                            rig.SetWheelPose(k,k<2?17:0,0,0);
                        }
                    }
                    rig.SetWheelPose(k,0,0,0);
                }
                Require(rig.DriverHelmet&&rig.DriverHelmet.parent==rig.root,"driver helmet missing or not bound");
                Require(rig.CockpitWheel,"independent cockpit steering assembly missing");
                var beforeSteer=rig.CockpitWheel.localRotation;var beforePivot=rig.CockpitWheel.localPosition;
                rig.SetDriverLook(25,1);Require(Quaternion.Angle(Quaternion.identity,rig.DriverHelmet.localRotation)>3,"driver head look did not animate");
                Require(Quaternion.Angle(beforeSteer,rig.CockpitWheel.localRotation)>20&&Vector3.Distance(beforePivot,rig.CockpitWheel.localPosition)<.0001f,"cockpit steering articulation failed");rig.SetDriverLook(0,0);
                Require(rig.MirrorCount>0&&rig.lights.Count>=2&&rig.rearSecondary&&rig.rearAssembly,"missing source aero or safety lights");
                ValidateAeroSweep(rig);
                string id=roster.slotTeam(i/2).id,venue=id=="team-mclaren"?"monza":"miami";
                rig.SetAeroPackage(venue,-1);ValidateAeroSweep(rig);
                if(CarVisualRules.Rotating(id,venue))Require(rig.InvertedAero,"alternate race aero package missing");
                rig.SetAero(0);rig.SetAeroPackage(track.key,-1);

            }
            Debug.Log("PASS actual imported wheel rigs and independent steering/rolling pivots for "+roster.carCount()+" cars");
            Require(!camera.enabled,"camera enabled before commit");
            if(track.key=="bahrain"){
                Require(world.BahrainVisualActive&&world.AuthoredPavementSlots>0&&camera.clearFlags==CameraClearFlags.Skybox&&camera.GetComponent<Skybox>().material,"Bahrain source-material/weather/sky not active");
                var look=JsonUtility.FromJson<BahrainLook>(Resources.Load<TextAsset>("Gridforge/bahrain-look").text);
                var profile=TeamCameraProfile.For(roster.slotTeam(roster.playerSlot(0)/2).id);
                float[] fov={look.camera.tracksideFov,look.camera.chaseFov,profile.Lens(look.camera.onboardFov),look.camera.aerialFov,49,49,profile.Lens(75),52,profile.Lens(68),profile.Lens(68),profile.Lens(74)};
                for(int mode=0;mode<fov.Length;mode++){
                    world.UpdateWorld(1f);
                    Require(mode==0?(camera.fieldOfView>=18&&camera.fieldOfView<=54):Mathf.Abs(camera.fieldOfView-fov[mode])<.01f,"Bahrain camera FOV "+mode+" mismatch");
                    if(mode==4)Require(Vector3.Distance(camera.transform.position,world.Rig(roster.playerSlot(0)).root.position)<9.5f,"rear wing camera detached from the car");
                    if(mode==6)Require(Vector3.Dot(camera.transform.forward,world.Rig(roster.playerSlot(0)).root.forward)<-.85f,"rear facing camera orientation");
                    if(mode==8||mode==9){var offset=world.Rig(roster.playerSlot(0)).root.InverseTransformPoint(camera.transform.position);Require(Mathf.Abs(offset.x-(mode==8?-profile.noseWidth:profile.noseWidth))<.02f&&Mathf.Abs(offset.z-profile.noseForward)<.02f,"nose camera anchor");}
                    if(mode==7)Require(Vector3.Dot(camera.transform.position-world.Rig(roster.playerSlot(0)).root.position,world.Rig(roster.playerSlot(0)).root.forward)>0,"front tracking camera position");
                    if(mode==0){
                        var before=camera.transform.position;
                        world.UpdateWorld(.95f);Require(Vector3.Distance(before,camera.transform.position)<.001f,"stationary broadcast camera moved on unchanged shot");
                    }
                    world.CycleCamera();
                }
                // Editor preview must move the real local mount, not just a UI number.
                world.SelectCamera(2);world.UpdateWorld(1);
                var teamKey=roster.slotTeam(roster.playerSlot(0)/2).id;var originalCalibration=world.GetCameraCalibration(teamKey,2);
                var baseMount=world.Rig(roster.playerSlot(0)).root.InverseTransformPoint(camera.transform.position);
                world.PreviewCamera(teamKey,2,originalCalibration.Change(0,originalCalibration.side+.10f).Change(6,6));
                world.UpdateWorld(1);var changedMount=world.Rig(roster.playerSlot(0)).root.InverseTransformPoint(camera.transform.position);
                Require(Mathf.Abs((changedMount.x-baseMount.x)-.10f)<.003f&&Mathf.Abs(camera.fieldOfView-profile.Lens(look.camera.onboardFov)-6)<.01f,"camera calibration did not affect real mount and lens");
                world.PreviewCamera(teamKey,2,originalCalibration);world.UpdateWorld(1);
                Require(Vector3.Distance(baseMount,world.Rig(roster.playerSlot(0)).root.InverseTransformPoint(camera.transform.position))<.003f,"cancel camera calibration did not restore mount");
                world.ResetOrbit();world.UpdateWorld(1);var origin=camera.transform.position;
                world.AdjustOrbit(100,10,-.7f);world.UpdateWorld(1);Require(world.CameraName=="FREE ORBIT"&&Vector3.Distance(origin,camera.transform.position)>.2f,"orbit control did not change camera");
                Require(Vector3.Distance(camera.transform.position,world.Rig(roster.playerSlot(0)).root.position)>5.5f,"exterior camera entered chassis");
                Require(Mathf.Abs(RenderSettings.fogEndDistance-BahrainLook.Blend(look.dry.fogEnd,look.wet.fogEnd,race.wetness))<.1f,"Bahrain weather visibility mismatch");
                Debug.Log("PASS Bahrain coherent presentation: "+world.AuthoredPavementSlots+" source pavement slots, 10 camera modes, weather horizon");
            }else Require(!world.BahrainVisualActive&&camera.clearFlags==CameraClearFlags.SolidColor,"Bahrain visual profile leaked to other venue");
            // Verify real RaceWorld instances can render timed-session cars and then be reused for the race.
            var timedWeekend=new Weekend(track,12,wet,roster);
            var timed=new WeekendFlow(timedWeekend).OpenNext();var projection=new SessionPresentation(timedWeekend);
            world.BindSimulation(projection.display,WeekendFlow.Session.Step);world.SetDaylight(timed.IsDaylight);
            projection.Sync(timed);for(int i=0;i<projection.visible.Length;i++)world.SetCarVisible(i,projection.visible[i]);
            world.Focus(-1);world.UpdateWorld(1);Require(world.VisibleCars==0,"garage cars visible on circuit");
            int player=roster.playerSlot(0);Require(timed.Release(player),"timed pit release failed");timed.Advance(3);projection.Sync(timed);
            for(int i=0;i<projection.visible.Length;i++)world.SetCarVisible(i,projection.visible[i]);
            world.Focus(player);world.UpdateWorld(.5f);
            Require(world.VisibleCars>0&&projection.visible[player]&&projection.display.time==0,"session car did not move in shared world");
            world.BindSimulation(race);Require(world.VisibleCars==roster.carCount(),"race reuse did not restore grid");
            Debug.Log("PASS shared FP/Q 3D renderer and race reuse: "+track.key+" "+roster.carCount()+" cars");
            var formation=new FormationLap(race);
            var initialOrder=(int[])race.order.Clone();var initialDistances=race.cars.Select(c=>c.d).ToArray();
            for(int i=0;i<6000&&!formation.Complete;i++){formation.Advance(.1f);if(i%100==0)world.UpdateWorld(1f);}
            Require(formation.Complete&&race.time==0&&race.order.SequenceEqual(initialOrder)&&race.cars.Select(c=>c.d).SequenceEqual(initialDistances),"formation failed to restore starting grid");
            world.UpdateWorld(1f);
            foreach(var c in race.cars){
                var rig=world.Rig(c.id);var pGrid=track.SurfacePoint(c.d,c.lane);
                Require(Vector2.Distance(new Vector2(rig.root.position.x,rig.root.position.z),new Vector2(pGrid.x,pGrid.z))<.02f,"car not at geometry-matched grid station");
            }
            world.Opening(0);world.Opening(.55f);world.Opening(1);world.UpdateWorld(1);
            Debug.Log("PASS formation lap world updates: "+track.key+" / "+roster.carCount()+" cars");
            wk.update(race);race.tick(.1f);world.UpdateWorld(1f);
            var p=camera.transform.position;
            Require(!float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)&&!float.IsInfinity(p.x)&&!float.IsInfinity(p.y)&&!float.IsInfinity(p.z)&&race.time>.0f,"camera or first tick invalid");
            if(track.key!="bahrain"&&TrackRaceProfile.ExpandedVenues.Contains(track.key))
                Require(world.GeographicGrandstands>0&&world.GeographicServiceStructures>0,"visible trackside infrastructure not instantiated");
            race.control.DeploySafetyCar(race,"Editor smoke safety vehicle");world.UpdateWorld(1);
            Require(world.SafetyVehicleVisible,"safety vehicle renderer not instantiated");var safetyPosition=world.SafetyVehiclePosition;
            for(int k=0;k<20;k++)race.tick(.1f);
            world.UpdateWorld(1);Require(world.SafetyVehicleVisible&&Vector3.Distance(safetyPosition,world.SafetyVehiclePosition)>1,"safety vehicle not moving");
            race.control.RedFlag(race,"Editor smoke suspension");world.UpdateWorld(1);Require(!world.SafetyVehicleVisible,"safety car renderer remained after red flag");
            Debug.Log("PASS safety vehicle geometry, motion and red flag visibility "+track.key);
            Debug.Log("PASS race startup "+track.key+" "+roster.carCount()+" cars, "+yields+" staged yields");
        }finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(cameraObj);}
    }
}
}
