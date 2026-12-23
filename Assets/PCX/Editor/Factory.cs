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
        PlayerSettings.bundleVersion = "0.2.0";
        PlayerSettings.Android.bundleVersionCode = 2;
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
            var light = new GameObject("Bench lamp",typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.intensity = 1.65f;
            light.color = new Color(1,.93f,.84f);
            light.transform.rotation = Quaternion.Euler(43,32,0);
            var v = new GameObject("Workshop grade",typeof(Volume)).GetComponent<Volume>();
            v.isGlobal = true;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p,"Assets/PCX/Grade.asset");
            var bloom = p.Add<Bloom>();
            bloom.intensity.Override(.4f);
            bloom.threshold.Override(.91f);
            AssetDatabase.AddObjectToAsset(bloom,p);
            var vignette = p.Add<Vignette>();
            vignette.intensity.Override(.29f);
            AssetDatabase.AddObjectToAsset(vignette,p);
            v.sharedProfile = p;
            EditorUtility.SetDirty(p);
        }
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        Debug.Log($"BASELINE {GraphicsSettings.currentRenderPipeline} quality={QualitySettings.GetQualityLevel()} post={Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing} profile={UnityEngine.Object.FindAnyObjectByType<Volume>().sharedProfile}");
    }
    [MenuItem("PC Creator X/Build Android")]
    public static void Android()
    {
        Checks.Rules();
        Setup();
        Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(new[]{ScenePath},"Builds/PC-Creator-X-0.2.0.apk",BuildTarget.Android,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("APK failed");
        Debug.Log("APK verified by Unity " + report.summary.totalSize);
    }
}
