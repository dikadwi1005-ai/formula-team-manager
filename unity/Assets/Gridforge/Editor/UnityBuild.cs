using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Gridforge.Core;

namespace Gridforge.Editor {
public static class UnityBuild {
    const string ScenePath="Assets/Generated/Pitwall.unity";
    const string ResourceRoot="Assets/Resources/Gridforge";
    [MenuItem("Gridforge/Prepare Project and Open Pitwall")]
    public static void Prepare(){
        string source=Path.GetFullPath(Path.Combine(Application.dataPath,"../../assets"));
        if(!Directory.Exists(source))throw new DirectoryNotFoundException(source);
        Directory.CreateDirectory(ResourceRoot+"/Tracks");Directory.CreateDirectory("Assets/Generated");
        var legacy=JsonUtility.FromJson<CalendarData>("{\"venues\":"+File.ReadAllText(source+"/tracks/calendar.track")+"}");
        var active=ActiveCalendar.FromLegacy(legacy.venues);
        // Only active venue data is copied into the Android Resources folder.
        var excluded=ResourceRoot+"/Tracks/"+ActiveCalendar.ExcludedVenue+".json";
        if(File.Exists(excluded))File.Delete(excluded);
        if(File.Exists(excluded+".meta"))File.Delete(excluded+".meta");
        foreach(var venue in active){
            string path=Path.Combine(source,"tracks",venue.key+".venue.track");
            using var input=File.OpenRead(path);using var zip=new GZipStream(input,CompressionMode.Decompress);using var output=File.Create(ResourceRoot+"/Tracks/"+venue.key+".json");zip.CopyTo(output);
        }
        File.WriteAllText(ResourceRoot+"/calendar.json",JsonUtility.ToJson(new CalendarData{venues=active}));
        string scenery=Path.Combine(source,"authored","bahrain","scenery");
        Directory.CreateDirectory(ResourceRoot+"/Scenery");
        foreach(string venue in TrackRaceProfile.ExpandedVenues.Where(k=>k!="bahrain")){
            string file=Path.Combine(scenery,venue+".json");
            if(!File.Exists(file))throw new FileNotFoundException("Missing prepared geographic scenery",file);
            File.Copy(file,ResourceRoot+"/Scenery/"+venue+".json",true);
        }
        foreach(string n in new[]{"season-2026.json","grid-tuning.json","bahrain-look.json","soundpack-2026.json","soundpack-mobile.json"})File.Copy(source+"/data/"+n,ResourceRoot+"/"+n,true);
        string authored=Path.Combine(source,"authored","bahrain");string rigged=Path.Combine(authored,"rigged");
        File.Copy(Path.Combine(rigged,"wheel-markings.json"),ResourceRoot+"/wheel-markings.json",true);
        File.Copy(Path.Combine(rigged,"number-placement.json"),ResourceRoot+"/number-placement.json",true);
        File.Copy(Path.Combine(rigged,"articulation.json"),ResourceRoot+"/articulation.json",true);
        File.Copy(Path.Combine(rigged,"race-numbers.png"),ResourceRoot+"/race-numbers.png",true);
        var sourceModels=ChassisCatalog.Required.Select(n=>Path.Combine(rigged,n+".glb")).ToArray();
        foreach(string model in sourceModels)if(!File.Exists(model))throw new FileNotFoundException("Required prepared neutral chassis is not installed yet: "+Path.GetFileName(model),model);
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            var fingerprints=sourceModels.Select(p=>Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(p)))).ToArray();
            if(fingerprints.Distinct().Count()!=ChassisCatalog.Required.Count)throw new InvalidOperationException("Twelve chassis must have distinct asset binaries");
        }
        foreach(string n in ChassisCatalog.Required)File.Copy(Path.Combine(rigged,n+".glb"),ResourceRoot+"/"+n+".glb",true);
        foreach(string n in new[]{"driver_helmet","pit_mechanic","studio_driver","pit_equipment"})File.Copy(Path.Combine(authored,"pit-art",n+".glb"),ResourceRoot+"/"+n+".glb",true);
        File.Copy(source+"/native/tyre-sidewall.png",ResourceRoot+"/tyre-sidewall.png",true);
        File.Copy(source+"/native/app-icon.png",ResourceRoot+"/app-icon.png",true);
        File.Copy(source+"/native/driver_figure.glb",ResourceRoot+"/driver_figure.glb",true);
        File.Copy(source+"/native/driver_rpm.glb",ResourceRoot+"/driver_rpm.glb",true);
        File.Copy(source+"/native/safety_car_amg.glb",ResourceRoot+"/safety_car_amg.glb",true);
        File.Copy(source+"/native/wec_hypercar.glb",ResourceRoot+"/wec_hypercar.glb",true);
        foreach(string n in new[]{"f1_w17_drive","f1_cadillac_drive","f1_amr26_drive","f1_r26_drive","f1_mcl40_drive","f1_rb22_drive","f2_2024","driver_f1_bell","wec_sc63_lmdh","wec_bmw_lmdh","wec_499p_lmdh","wec_m4_gt3","wec_296_gt3","wec_720s_gt3","wec_911_gt3","red_bull_ring_2025"}){
            string p=source+"/native/"+n+".glb";
            if(File.Exists(p))File.Copy(p,ResourceRoot+"/"+n+".glb",true);
        }
        foreach(string n in new[]{"title-garage-069.jpg","title-team-069.jpg","title-race-069.jpg","title-wordmark-069.png"})File.Copy(source+"/native/"+n,ResourceRoot+"/"+n,true);
        foreach(var path in Directory.GetFiles(source+"/fonts","*.ttf"))File.Copy(path,ResourceRoot+"/"+Path.GetFileName(path),true);
        foreach(var path in Directory.GetFiles(source+"/surfaces","*-color.jpg"))File.Copy(path,ResourceRoot+"/"+Path.GetFileName(path),true);
        foreach(var name in new[]{"bahrain_dilmun.glb","bahrain_authored_route.json","ATTRIBUTION.txt","geometry_report.json"})if(!File.Exists(Path.Combine(authored,name)))throw new FileNotFoundException("Run the authored Bahrain asset preparation before building: "+name);
        File.Copy(Path.Combine(authored,"bahrain_dilmun.glb"),ResourceRoot+"/bahrain_dilmun.glb",true);
        File.Copy(Path.Combine(authored,"bahrain_authored_route.json"),ResourceRoot+"/Tracks/bahrain.json",true);
        string rbrAuthoredRoute=source+"/data/red_bull_ring_authored_route.json";
        if(File.Exists(rbrAuthoredRoute))File.Copy(rbrAuthoredRoute,ResourceRoot+"/Tracks/red-bull-ring.json",true);
        File.Copy(Path.GetFullPath(source+"/../ASSETS.md"),ResourceRoot+"/credits.txt",true);
        File.AppendAllText(ResourceRoot+"/credits.txt","\n"+File.ReadAllText(Path.Combine(authored,"ATTRIBUTION.txt")));
        string audioRoot=ResourceRoot+"/Audio";Directory.CreateDirectory(audioRoot);
        // Engine samples come from the user-imported OGG pack, not generated RPM approximations.
        foreach(var old in Directory.GetFiles(audioRoot,"*.wav").Concat(new[]{audioRoot+"/f1_pass_a.ogg",audioRoot+"/f1_pass_b.ogg"})){
            if(File.Exists(old))File.Delete(old);if(File.Exists(old+".meta"))File.Delete(old+".meta");
        }
        foreach(string n in new[]{"grandstand.ogg","tyre_lock.ogg","wheelgun.ogg"})
            File.Copy(Path.Combine(source,"audio",n),Path.Combine(audioRoot,n),true);
        foreach(string bgm in new[]{"menu_bgm.ogg","menu_bgm.mp3","menu_bgm.wav"}){
            string bgmSrc=Path.Combine(source,"audio",bgm);
            if(File.Exists(bgmSrc))File.Copy(bgmSrc,Path.Combine(audioRoot,bgm),true);
        }
        File.AppendAllText(ResourceRoot+"/credits.txt","\n"+File.ReadAllText(Path.Combine(source,"audio","ATTRIBUTION.txt")));
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach(string n in new[]{"grandstand","tyre_lock","wheelgun"}){
            string path=audioRoot+"/"+n+".ogg";var importer=AssetImporter.GetAtPath(path) as AudioImporter;
            if(!importer)throw new InvalidOperationException("Recorded ancillary audio import failed "+n);
            var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.CompressedInMemory;settings.compressionFormat=AudioCompressionFormat.Vorbis;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
            var wave=Resources.Load<AudioClip>("Gridforge/Audio/"+n);
            if(!wave||wave.length<=0)throw new InvalidOperationException("Recorded ancillary audio missing "+n);
        }
        string bgmAsset=audioRoot+"/menu_bgm.mp3";
        if(File.Exists(bgmAsset)){
            var bgmImp=AssetImporter.GetAtPath(bgmAsset) as AudioImporter;
            if(bgmImp){
                var s=bgmImp.defaultSampleSettings;s.loadType=AudioClipLoadType.Streaming;s.compressionFormat=AudioCompressionFormat.Vorbis;s.quality=0.7f;
                bgmImp.defaultSampleSettings=s;bgmImp.SaveAndReimport();
            }
            var bgmClip=Resources.Load<AudioClip>("Gridforge/Audio/menu_bgm");
            if(!bgmClip||bgmClip.length<=0)throw new InvalidOperationException("Menu BGM audio import failed");
            Debug.Log("PASS Menu BGM imported ("+bgmClip.length.ToString("0.0")+"s)");
        }
        var packaged=Resources.Load<TextAsset>("Gridforge/calendar");
        if(!packaged)throw new InvalidOperationException("Packaged calendar missing");
        var actual=JsonUtility.FromJson<CalendarData>(packaged.text).venues;
        if(actual.Length!=ActiveCalendar.RoundCount||actual.Any(v=>v.key==ActiveCalendar.ExcludedVenue)||
           Resources.Load<TextAsset>("Gridforge/Tracks/"+ActiveCalendar.ExcludedVenue)!=null||
           ActiveCalendar.SelectionLabel(actual.Single(v=>v.key=="bahrain"))!="Bahrain International Circuit\nBahrain")
            throw new InvalidOperationException("Active calendar package mismatch");
        Debug.Log("PASS active Unity calendar: 24 circuits, Sepang excluded; Bahrain International Circuit label");
        var bandShader=Shader.Find("Gridforge/Tyre Band");if(!bandShader)throw new InvalidOperationException("Tyre band shader missing");
        string bandPath=ResourceRoot+"/TyreBand.mat";if(!AssetDatabase.LoadAssetAtPath<Material>(bandPath))AssetDatabase.CreateAsset(new Material(bandShader),bandPath);
        var printShader=Shader.Find("Gridforge/Tyre Sidewall");var printTexture=Resources.Load<Texture2D>("Gridforge/tyre-sidewall");
        if(!printShader||!printTexture)throw new InvalidOperationException("Fitted tyre sidewall print resources missing");
        string printPath=ResourceRoot+"/TyreSidewall.mat";var printMaterial=AssetDatabase.LoadAssetAtPath<Material>(printPath);
        if(!printMaterial){printMaterial=new Material(printShader);AssetDatabase.CreateAsset(printMaterial,printPath);}
        printMaterial.SetTexture("_MainTex",printTexture);EditorUtility.SetDirty(printMaterial);
        var lensShader=Shader.Find("Gridforge/Safety Lens");if(!lensShader)throw new InvalidOperationException("Safety lens shader missing");
        string lensPath=ResourceRoot+"/SafetyLens.mat";if(!AssetDatabase.LoadAssetAtPath<Material>(lensPath))AssetDatabase.CreateAsset(new Material(lensShader),lensPath);
        foreach(var item in new[]{"MirrorGlass"}){
            var shader=Shader.Find(item=="MirrorGlass"?"Gridforge/Mirror Glass":"Gridforge/Contact Shadow");
            if(!shader)throw new InvalidOperationException("Missing shader "+item);
            var path=ResourceRoot+"/"+item+".mat";if(!AssetDatabase.LoadAssetAtPath<Material>(path))AssetDatabase.CreateAsset(new Material(shader),path);
        }
        var liveryShader=Shader.Find("Gridforge/Season Livery");if(!liveryShader)throw new InvalidOperationException("Livery shader missing");
        string liveryPath=ResourceRoot+"/LiveryPaint.mat";
        var liveryMaterial=AssetDatabase.LoadAssetAtPath<Material>(liveryPath);
        if(!liveryMaterial){liveryMaterial=new Material(liveryShader);AssetDatabase.CreateAsset(liveryMaterial,liveryPath);}
        var numberImporter=AssetImporter.GetAtPath(ResourceRoot+"/race-numbers.png") as TextureImporter;
        if(numberImporter==null)throw new InvalidOperationException("Number atlas import failed");
        numberImporter.npotScale=TextureImporterNPOTScale.None;numberImporter.wrapMode=TextureWrapMode.Clamp;numberImporter.sRGBTexture=false;numberImporter.mipmapEnabled=true;numberImporter.textureCompression=TextureImporterCompression.Uncompressed;numberImporter.maxTextureSize=2048;numberImporter.SaveAndReimport();
        var numberTexture=Resources.Load<Texture2D>("Gridforge/race-numbers");
        if(!numberTexture)throw new InvalidOperationException("Number atlas missing");
        liveryMaterial.SetTexture("_RaceNumberAtlas",numberTexture);EditorUtility.SetDirty(liveryMaterial);
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        foreach(string name in ChassisCatalog.Required){
            var p=AssetDatabase.LoadAssetAtPath<GameObject>(ResourceRoot+"/"+name+".glb");
            if(!p||p.GetComponentsInChildren<MeshRenderer>(true).Length==0)throw new InvalidOperationException("glTF import failed: "+name);
            var testRoot=new GameObject("Chassis rig import QA");
            try{
                var rig=new Gridforge.UnityApp.VehicleRig(p,testRoot.transform,name,name);
                if(!rig.front||!rig.rear||!rig.rearSecondary||rig.lights.Count<2||rig.MirrorCount<1)throw new InvalidOperationException("Independent wing hinges missing: "+name);
                var paint=rig.root.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.name);
                if(!paint.Any(n=>n.IndexOf("paint_primary",StringComparison.OrdinalIgnoreCase)>=0))throw new InvalidOperationException("Neutral paint material missing: "+name);
                rig.Paint(Color.gray,"team-mclaren",81);if(!rig.DriverHelmet||rig.DriverHelmet.parent!=rig.root||!rig.CockpitWheel||rig.LiverySurfaceCount<=0)throw new InvalidOperationException("Paint layout not applied to static body: "+name);rig.SetAero(1);
                if(!rig.CockpitWheel.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Any(m=>m&&m.name.IndexOf("carbon",StringComparison.OrdinalIgnoreCase)>=0))throw new InvalidOperationException("Stationary carbon steering rim: "+name);
                for(int k=0;k<4;k++)rig.SetWheelPose(k,20,135,0);
            }finally{UnityEngine.Object.DestroyImmediate(testRoot);}

        }
        var qa=new GameObject("Pit art import QA");
        try{
            var crew=new Gridforge.UnityApp.PitMechanicRig(qa.transform,true);crew.Paint(Color.red);crew.Pose(1,.5f,qa.transform.position+Vector3.forward,true);
            var squad=new Gridforge.UnityApp.PitServiceVisual(qa.transform);if(squad.CrewCount!=4||squad.Active)throw new InvalidOperationException("Pit service pool invalid");
            if(crew.hips==null||crew.elbowR==null||crew.Gun==null)throw new InvalidOperationException("Articulated crew missing");
        }finally{UnityEngine.Object.DestroyImmediate(qa);}
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        BahrainModelCheck.Validate(ResourceRoot);
        var go=new GameObject("Gridforge • Pitwall");
        go.AddComponent<Gridforge.UnityApp.Pitwall>();
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.companyName="Gridforge";PlayerSettings.productName="Gridforge Pitwall Unity";PlayerSettings.bundleVersion="0.6.66";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.gridforge.pitwall.unity");
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64|AndroidArchitecture.ARMv7;PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel24;PlayerSettings.Android.bundleVersionCode=126;PlayerSettings.Android.renderOutsideSafeArea=true;PlayerSettings.Android.startInFullscreen=true;PlayerSettings.Android.optimizedFramePacing=true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3,GraphicsDeviceType.Vulkan});
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.SplashScreen.showUnityLogo=false;
        var iconImporter=AssetImporter.GetAtPath(ResourceRoot+"/app-icon.png") as TextureImporter;
        if(iconImporter==null)throw new InvalidOperationException("App icon import failed");
        iconImporter.isReadable=true;iconImporter.mipmapEnabled=false;iconImporter.npotScale=TextureImporterNPOTScale.None;iconImporter.textureCompression=TextureImporterCompression.Uncompressed;iconImporter.maxTextureSize=512;iconImporter.SaveAndReimport();
        var iconTex=AssetDatabase.LoadAssetAtPath<Texture2D>(ResourceRoot+"/app-icon.png");
        if(!iconTex)throw new InvalidOperationException("App icon texture missing");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{iconTex},IconKind.Any);
        int[] androidIconSizes=PlayerSettings.GetIconSizes(NamedBuildTarget.Android,IconKind.Any);
        if(androidIconSizes!=null&&androidIconSizes.Length>0)PlayerSettings.SetIcons(NamedBuildTarget.Android,Enumerable.Repeat(iconTex,androidIconSizes.Length).ToArray(),IconKind.Any);
        Debug.Log("PASS custom Android app icon & boot splash configured ("+iconTex.width+"x"+iconTex.height+")");
        var smokeShader=Shader.Find("Sprites/Default");if(!smokeShader)throw new InvalidOperationException("Incident smoke shader missing");
        string smokePath=ResourceRoot+"/IncidentSmoke.mat";if(!AssetDatabase.LoadAssetAtPath<Material>(smokePath))AssetDatabase.CreateAsset(new Material(smokeShader),smokePath);
        var standard=Shader.Find("Standard");if(!standard)throw new InvalidOperationException("Standard shader missing");
        var material=new Material(standard);
        string materialPath=ResourceRoot+"/RoadMaterial.mat";
        if(!AssetDatabase.LoadAssetAtPath<Material>(materialPath))AssetDatabase.CreateAsset(material,materialPath);else UnityEngine.Object.DestroyImmediate(material);
        var skyShader=Shader.Find("Gridforge/Bahrain Sky");if(!skyShader)throw new InvalidOperationException("Bahrain sky shader missing");
        var skyMaterial=new Material(skyShader);string skyPath=ResourceRoot+"/BahrainSky.mat";
        if(!AssetDatabase.LoadAssetAtPath<Material>(skyPath))AssetDatabase.CreateAsset(skyMaterial,skyPath);else UnityEngine.Object.DestroyImmediate(skyMaterial);
        var glassShader=Shader.Find("Gridforge/Menu Glass");if(!glassShader)throw new InvalidOperationException("Title glass shader missing");
        string glassPath=ResourceRoot+"/MenuGlass.mat";if(!AssetDatabase.LoadAssetAtPath<Material>(glassPath))AssetDatabase.CreateAsset(new Material(glassShader),glassPath);
        var filmShader=Shader.Find("Gridforge/Title Film Composite");if(!filmShader)throw new InvalidOperationException("Title film composite shader missing");
        string filmPath=ResourceRoot+"/TitleFilmComposite.mat";if(!AssetDatabase.LoadAssetAtPath<Material>(filmPath))AssetDatabase.CreateAsset(new Material(filmShader),filmPath);
        foreach(string photo in new[]{"title-garage-069","title-team-069","title-race-069","title-wordmark-069"})if(!Resources.Load<Texture2D>("Gridforge/"+photo))throw new InvalidOperationException("Title art missing "+photo);
        foreach(string driveGlb in new[]{"red_bull_ring_2025","f1_rb22_drive","wec_499p_lmdh","wec_296_gt3","safety_car_amg"}){
            if(!Resources.Load<GameObject>("Gridforge/"+driveGlb))throw new InvalidOperationException("Drive 3D asset missing or failed import: "+driveGlb);
        }
        var rbrTrackTxt=Resources.Load<TextAsset>("Gridforge/Tracks/red-bull-ring");
        if(!rbrTrackTxt)throw new InvalidOperationException("Red Bull Ring route missing");
        var rbrTrack=new Track("red-bull-ring",JsonUtility.FromJson<VenueData>(rbrTrackTxt.text));
        if(!rbrTrack.AuthoredSurface)throw new InvalidOperationException("Red Bull Ring authored 3D surface atlas missing");
        Debug.Log("PASS Red Bull Ring 2025 authored route verified ("+rbrTrack.length.ToString("0.0")+"m, "+rbrTrack.n+" stations, 3D surface atlas active) + Drive GLBs imported");
        AssetDatabase.SaveAssets();
        RaceStartupCheck.Validate(ResourceRoot);
        EditorSceneManager.SaveScene(scene,ScenePath);
    }
    public static void BuildAndroid(){
        Prepare();EditorUserBuildSettings.buildAppBundle=false;
        string path="build/Android/Gridforge-Pitwall-Unity-"+PlayerSettings.bundleVersion+".apk";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        try{
            // GameCI decodes androidKeystoreBase64 into the Unity project root before starting the Editor.
            // Use that exact file instead of a second copy in the container's temporary directory.
            string encoded=Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_BASE64");
            string password=Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
            string keyName=Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_NAME");
            string alias=Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME");
            string aliasPassword=Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS");
            bool signingRequested=new[]{encoded,password,keyName,alias,aliasPassword}.Any(v=>!string.IsNullOrEmpty(v));
            if(signingRequested){
                if(new[]{encoded,password,keyName,alias,aliasPassword}.Any(string.IsNullOrEmpty))
                    throw new InvalidOperationException("Incomplete persistent APK signing configuration");
                if(keyName!=Path.GetFileName(keyName)||alias!="gridforge")
                    throw new InvalidOperationException("Unexpected persistent APK keystore name or alias");
                string projectRoot=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
                string keyFile=Path.Combine(projectRoot,keyName);
                if(!File.Exists(keyFile)||new FileInfo(keyFile).Length==0)
                    throw new FileNotFoundException("GameCI did not prepare the configured project keystore");
                if(!File.ReadAllBytes(keyFile).SequenceEqual(Convert.FromBase64String(encoded)))
                    throw new InvalidOperationException("Prepared project keystore does not match the configured signing secret");
                PlayerSettings.Android.useCustomKeystore=true;
                PlayerSettings.Android.keystoreName=keyFile;
                PlayerSettings.Android.keystorePass=password;
                PlayerSettings.Android.keyaliasName=alias;
                PlayerSettings.Android.keyaliasPass=aliasPassword;
                // Unity normalizes a keystore inside the project to a project-relative path.
                string configured=PlayerSettings.Android.keystoreName;
                if(string.IsNullOrEmpty(configured)||!File.Exists(Path.GetFullPath(Path.Combine(projectRoot,configured))))
                    throw new InvalidOperationException("Unity did not resolve the configured project keystore");
                Debug.Log("PASS persistent signing: GameCI project keystore is present, matches the secret, and resolves in Unity");
            }else{PlayerSettings.Android.useCustomKeystore=false;Debug.LogWarning("Test APK only: no persistent signing key");}
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=path,target=BuildTarget.Android,options=BuildOptions.None});
            if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Unity Android build failed: "+result.summary.result);
        }finally{PlayerSettings.Android.keystorePass="";PlayerSettings.Android.keyaliasPass="";}
    }
}
}
