using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class StationBuilder
{
    static void Lighting()
    {
        RenderSettings.skybox=mats["Horizon"];
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=C("A3BBD4");
        RenderSettings.ambientEquatorColor=C("768CAB");
        RenderSettings.ambientGroundColor=C("4F5361");
        RenderSettings.ambientIntensity=1;
        RenderSettings.reflectionIntensity=.82f;
        RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Exponential;
        RenderSettings.fogDensity=.0074f;RenderSettings.fogColor=C("8898AB");
        var sun=Node("Sun",station).gameObject.AddComponent<Light>();
        sun.type=LightType.Directional;sun.color=C("FFBC84");sun.intensity=3.1f;
        sun.transform.rotation=Quaternion.Euler(16,154,0);sun.shadows=LightShadows.Soft;
        sun.shadowStrength=.94f;sun.shadowBias=.055f;sun.shadowNormalBias=.34f;
        RenderSettings.sun=sun;
        var vol=Node("Grade",station).gameObject.AddComponent<Volume>();vol.isGlobal=true;
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="Exposure";
        var old=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Gen+"Exposure.asset");
        if(old) {
            UnityEngine.Object.DestroyImmediate(profile);profile=old;
        } else AssetDatabase.CreateAsset(profile,Gen+"Exposure.asset");
        T Effect<T>() where T:VolumeComponent{
            if(!profile.TryGet(out T e)){ e=profile.Add<T>(false);AssetDatabase.AddObjectToAsset(e,profile); }
            EditorUtility.SetDirty(e);return e;
        }
        var tone=Effect<Tonemapping>();tone.mode.Override(TonemappingMode.ACES);
        var adjust=Effect<ColorAdjustments>();
        adjust.contrast.Override(9);adjust.saturation.Override(-8);adjust.postExposure.Override(.14f);
        var bloom=Effect<Bloom>();bloom.threshold.Override(.97f);bloom.intensity.Override(.27f);bloom.scatter.Override(.68f);bloom.highQualityFiltering.Override(true);
        var v=Effect<Vignette>();v.intensity.Override(.24f);v.smoothness.Override(.38f);
        var grain=Effect<FilmGrain>();grain.intensity.Override(.19f);grain.response.Override(.84f);
        var focus=Effect<DepthOfField>();focus.mode.Override(DepthOfFieldMode.Gaussian);
        // Keep the Gaussian pass during shader stripping. Gameplay disables it.
        focus.gaussianStart.Override(22f);focus.gaussianEnd.Override(54f);
        focus.highQualitySampling.Override(true);focus.gaussianMaxRadius.Override(1.08f);
        EditorUtility.SetDirty(profile);vol.sharedProfile=profile;
    }
    [MenuItem("Breakwater/Rebuild authored level")]
    public static void Bake(){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        Art(); World();Lighting();
        var game=Node("Operation Breakwater",null).gameObject.AddComponent<Operation>();
        var cam=Node("View",game.transform,V(0,1.64f,-4)).gameObject.AddComponent<Camera>();
        cam.tag="MainCamera";cam.nearClipPlane=.017f;cam.farClipPlane=470;cam.fieldOfView=68;cam.allowHDR=true;
        cam.gameObject.AddComponent<AudioListener>();
        var data=cam.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;
        data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality=AntialiasingQuality.High;
        var templates=Node("Templates",game.transform);templates.gameObject.SetActive(false);
        Loadout(cam.transform,templates);
        AddChapters(game,templates);
        var drone=Place(templates,"Wasp",Vector3.zero);
        foreach(int a in signs)foreach(int b in signs)
            Place(drone,"Fan",V(.51f*a,.115f,.388f*b));
        var body=drone.gameObject.AddComponent<BoxCollider>();body.size=V(1.46f,.43f,1.07f);
        var air=Place(templates,"Petrel",Vector3.zero);
        Place(air,"Rotor",V(0,1.894f,0));
        var tail=Place(air,"Rotor",V(.328f,2.055f,-9.26f),0,.205f);tail.localEulerAngles=ahead*90;tail.name="Tail";
        game.stencils=mats["Stencils"];game.flare=mats["Flare"];game.trail=mats["Line"];game.smoke=mats["Smoke"];
        CaptureRooms(game);
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.bundleVersion="3.0.0";
        PlayerSettings.resizableWindow=true;
        PlayerSettings.companyName="Northwake";PlayerSettings.productName="Breakwater";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.northwake.breakwater");
        AssetDatabase.SaveAssets();
        Debug.Log("STATION_READY");
    }
    [MenuItem("Breakwater/Build Windows x64")]
    public static void Build(){
        Directory.CreateDirectory("Build");
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},"Build/Breakwater.exe",BuildTarget.StandaloneWindows64,BuildOptions.CompressWithLz4);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.result);
        Debug.Log("BREAKWATER_SUCCESS "+report.summary.totalSize);
    }
    public static void All(){Bake();Build();}
}

