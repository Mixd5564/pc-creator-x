using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Unity.Profiling;
using System;
using System.Reflection;
using System.Collections.Generic;

// Isolated play-mode runs, no APK code and no writes to the user's career.
public static class PerfAudit
{
    const string Key="PCX.measure";
    static int frame=-1,stage;
    static float started;
    static RenderTexture target;
    static ProfilerRecorder draws,passes;
    static readonly List<long> counts=new(),changes=new();
    static readonly HashSet<string> dirty=new();
    static PCGame game;
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/Workshop.unity");
        QualitySettings.SetQualityLevel(0,true);
        Debug.Log($"AUDIT Android MT={PlayerSettings.MTRendering} jobs={PlayerSettings.graphicsJobs} pacing={PlayerSettings.Android.optimizedFramePacing} static={PlayerSettings.GetStaticBatchingForPlatform(BuildTarget.Android)}");
        SessionState.SetBool(Key,true);
        EditorApplication.update+=Measure;
        EditorApplication.delayCall+=()=>EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod]
    static void Init(){if(SessionState.GetBool(Key,false)){EditorApplication.update-=Measure;EditorApplication.update+=Measure;}}
    static void Invoke(string name,params object[] args)=>typeof(PCGame).GetMethod(name,Flags).Invoke(game,args);
    static void CheckView(bool menu,int unloads){
        if(!game.ViewReady(menu)||game.Unloads!=unloads||game.LoadTime<2f)throw new Exception("View transition "+unloads);
        Debug.Log($"AUDIT transition {unloads} menu={menu} seconds={game.LoadTime:F3} unloads={game.Unloads}");
    }
    static void Measure(){
        if(!EditorApplication.isPlaying||Time.frameCount<14||Time.frameCount==frame)return;
        frame=Time.frameCount;
        try{
            if(!game){
                var candidate=UnityEngine.Object.FindAnyObjectByType<PCGame>();
                if(!candidate||candidate.Loading){
                    if(Time.timeSinceLevelLoad>35)throw new TimeoutException("startup");
                    return;
                }
                game=candidate;
                CheckView(true,0);
                SessionState.SetBool(Key,false);
                target=new RenderTexture(2400,1080,24);
                Camera.main.targetTexture=target;
                var canvas=GameObject.Find("PCX").GetComponent<Canvas>();
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=1;
                typeof(PCGame).GetField("showFps",Flags).SetValue(game,false);
                typeof(PCGame).GetField("career",Flags).SetValue(game,new Workshop().EnableCatalog());
                draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
                passes=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
            }
            if(game.Loading){
                if(Time.unscaledTime-started>35)throw new TimeoutException("transition "+stage);
                return;
            }
            if(stage>=140){
                CheckView(stage!=141,stage-138);
                if(stage==142){
                    EditorApplication.update-=Measure;
                    EditorApplication.Exit(0);return;
                }
                if(stage==140)Invoke("Play",true);else game.PreviewReturn();
                started=Time.unscaledTime;stage++;return;
            }
            int n=stage%70;
            bool garage=stage>=70;
            if(n==0){
                Invoke("SetGraphics",3);
                if(garage)Invoke("Play",false);else Invoke("Draw");
                counts.Clear();changes.Clear();
                started=Time.unscaledTime;
            }
            // Compare sustained rendering with RC1 once the temporary radio banner is gone.
            if(n==1&&Time.unscaledTime-started<(garage?5.2f:2.6f))return;
            if(n==1&&garage)CheckView(false,1);
            if(n==44){
                dirty.Clear();
                foreach(var g in GameObject.Find("PCX").GetComponentsInChildren<Graphic>()){
                    string label=g.canvas.name+"/"+g.name;
                    g.RegisterDirtyVerticesCallback(()=>dirty.Add(label));
                }
            }
            if(n>=45){
                counts.Add(draws.LastValue);changes.Add(passes.LastValue);
            }
            if(n==69){
                counts.Sort();changes.Sort();
                int d=0,p=0,s=0,mpb=0,renderers=0;
                foreach(var light in UnityEngine.Object.FindObjectsByType<Light>())if(light.isActiveAndEnabled){
                    if(light.type==LightType.Directional)d++;else if(light.type==LightType.Point)p++;else if(light.type==LightType.Spot)s++;
                }
                foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>())if(r.enabled){renderers++;if(r.HasPropertyBlock())mpb++;}
                var asset=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
                Debug.Log($"AUDIT {(garage?"garage":"menu")} D/P/S={d}/{p}/{s} MPB={mpb}/{renderers} scale={asset.renderScale} filter={((UniversalRenderPipeline)UnityEngine.Rendering.RenderPipelineManager.currentPipeline).activeUpscalerName} sharpness={asset.fsrSharpness} median draw={counts[12]} setpass={changes[12]} stats={UnityStats.drawCalls}/{UnityStats.setPassCalls} range={counts[0]}-{counts[24]} dirty={string.Join(",",dirty)}");
            }
            if(++stage==140){
                draws.Dispose();passes.Dispose();Camera.main.targetTexture=null;target.Release();
                game.PreviewReturn();started=Time.unscaledTime;
            }
        }catch(Exception e){Debug.LogException(e);EditorApplication.update-=Measure;EditorApplication.Exit(1);}
    }
}
