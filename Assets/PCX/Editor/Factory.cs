using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Factory
{
    const string ScenePath = "Assets/Scenes/Workshop.unity";
    static void AppIcon()
    {
        const string path="Assets/PCX/Launcher.png";
        if(!File.Exists(path)){
            var tex=new Texture2D(512,512,TextureFormat.RGBA32,false);
            for(int y=0;y<512;y++)for(int x=0;x<512;x++){
                float u=(x-256)/256f,v=(y-256)/256f;
                bool cut=Mathf.Abs(v)<.53f;
                bool slash=cut&&Mathf.Abs(u-v*.85f)<.18f;
                bool back=cut&&Mathf.Abs(u+v*.54f)<.174f;
                tex.SetPixel(x,y,slash?new Color(1,.48f,.19f):back?new Color(.92f,.97f,1):new Color(.04f,.074f,.112f));
            }
            tex.Apply();
            File.WriteAllBytes(path,tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{AssetDatabase.LoadAssetAtPath<Texture2D>(path)},IconKind.Application);
    }
    [MenuItem("PC Creator X/Configure workshop")]
    public static void Setup()
    {
        PlayerSettings.productName = "PC Creator X";
        PlayerSettings.companyName = "PC Creator Mobile";
        AppIcon();
        PlayerSettings.bundleVersion = "0.8.0";
        PlayerSettings.Android.bundleVersionCode = 8;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.pccreatormobile.pccreatorx");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.Android,true);
        PlayerSettings.Android.optimizedFramePacing=true;
        PlayerSettings.MTRendering=true;
        EditorUserBuildSettings.buildAppBundle = false;
        var scene = File.Exists(ScenePath) ? EditorSceneManager.OpenScene(ScenePath) :
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (!Camera.main)
        {
            var cam = new GameObject("Inspection", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.035f,.055f,.08f);
            new GameObject("Bench lamp",typeof(Light));
            var v = new GameObject("Workshop grade",typeof(Volume)).GetComponent<Volume>();
            v.isGlobal = true;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p,"Assets/PCX/Grade.asset");
            var bloom = p.Add<Bloom>();

            AssetDatabase.AddObjectToAsset(bloom,p);
            var vignette = p.Add<Vignette>();
            vignette.intensity.Override(.29f);
            AssetDatabase.AddObjectToAsset(vignette,p);
            v.sharedProfile = p;
            EditorUtility.SetDirty(p);
        }
        var camera=Camera.main.GetUniversalAdditionalCameraData();
        camera.requiresDepthTexture=false;
        camera.requiresColorTexture=false;
        ConfigureLighting();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        Debug.Log($"BASELINE {GraphicsSettings.currentRenderPipeline} quality={QualitySettings.GetQualityLevel()} post={Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing} profile={UnityEngine.Object.FindAnyObjectByType<Volume>().sharedProfile}");
    }
    const string ProbePath="Assets/PCX/WorkshopReflection.exr";

    static ReflectionProbe ConfigureLighting(){
        var light=GameObject.Find("Bench lamp").GetComponent<Light>();
        light.type=LightType.Directional;
        light.shadows=LightShadows.Soft;
        light.shadowStrength=.76f;
        light.shadowBias=.12f;
        light.shadowNormalBias=.22f;
        light.transform.rotation=Quaternion.Euler(49,26,0);
        RenderSettings.sun=light;
        Garage.Ambient(1,UnityEngine.Object.FindAnyObjectByType<ReflectionProbe>());
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/PCX/Grade.asset");
        if(!profile.TryGet(out Bloom bloom))throw new Exception("Missing workshop Bloom");
        T Effect<T>() where T:VolumeComponent{
            if(!profile.TryGet(out T effect)){
                effect=profile.Add<T>();
                AssetDatabase.AddObjectToAsset(effect,profile);
                EditorUtility.SetDirty(profile);
            }
            EditorUtility.SetDirty(effect);
            return effect;
        }
        Effect<Tonemapping>().mode.Override(TonemappingMode.ACES);
        Effect<ColorAdjustments>().contrast.Override(9);
        Effect<Vignette>().intensity.Override(.14f);
        bloom.intensity.Override(.24f);
        bloom.scatter.Override(.57f);
        bloom.threshold.Override(1.3f);
        bloom.highQualityFiltering.Override(false);
        bloom.downscale.Override(BloomDownscaleMode.Half);
        bloom.maxIterations.Override(2);
        EditorUtility.SetDirty(bloom);
        var probe=UnityEngine.Object.FindAnyObjectByType<ReflectionProbe>();
        if(!probe)probe=new GameObject("Workshop reflections",typeof(ReflectionProbe)).GetComponent<ReflectionProbe>();
        probe.transform.position=new Vector3(0,4.7f,-27.43f);
        probe.center=Vector3.zero;
        probe.size=new Vector3(76,26.6f,64);
        probe.boxProjection=true;
        probe.hdr=true;
        probe.resolution=512;
        probe.farClipPlane=100;
        probe.mode=ReflectionProbeMode.Realtime;
        probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.customBakedTexture=AssetDatabase.LoadAssetAtPath<Cubemap>(ProbePath);
        return probe;
    }

    [MenuItem("PC Creator X/Bake workshop lighting")]
    public static void BakeWorkshop(){
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var probe=ConfigureLighting();
        probe.customBakedTexture=null;
        var room=Garage.Build(false);
        try{
            if(room.GetComponentsInChildren<Carryable>().Length!=4)throw new Exception("Invalid default garage layout");
            foreach(var r in room.GetComponentsInChildren<Renderer>())
                GameObjectUtility.SetStaticEditorFlags(r.gameObject,StaticEditorFlags.ReflectionProbeStatic);
            if(!Lightmapping.BakeReflectionProbe(probe,ProbePath))throw new Exception("Workshop reflection bake failed");
        }finally{
            UnityEngine.Object.DestroyImmediate(room);
        }
        AssetDatabase.ImportAsset(ProbePath,ImportAssetOptions.ForceSynchronousImport);
        probe.customBakedTexture=AssetDatabase.LoadAssetAtPath<Cubemap>(ProbePath);
        if(!probe.customBakedTexture)throw new Exception("Missing workshop cubemap");
        EditorSceneManager.SaveScene(scene,ScenePath);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("PC Creator X/Build Android")]
    public static void Android()
    {
        Checks.Rules();
        Setup();
        Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(new[]{ScenePath},"Builds/PC-Creator-X-0.8.0.apk",BuildTarget.Android,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("APK failed");
        Debug.Log("APK verified by Unity " + report.summary.totalSize);
    }
}
