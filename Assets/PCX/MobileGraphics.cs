using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public partial class PCGame
{
    static readonly string[] Presets={"Низкая","Средняя","Высокая"};
    static readonly float[] Scales={.75f,.9f,1f};
    int graphicsLevel;
    bool showFps;
    UniversalRenderPipelineAsset mobile;
    RenderPipelineAsset previousPipeline;
    Bloom bloom;
    Text fpsLabel;
    readonly string[] fpsValues=new string[241];
    float fpsTime;
    int frames,lastFps;

    void InitGraphics(){
        previousPipeline=QualitySettings.renderPipeline;
        mobile=Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);
        QualitySettings.renderPipeline=mobile;
        FindAnyObjectByType<Volume>().profile.TryGet(out bloom);
        for(int i=0;i<fpsValues.Length;i++)fpsValues[i]=i+" FPS";
        showFps=PlayerPrefs.GetInt("fps",0)!=0;
        SetGraphics(PlayerPrefs.GetInt("graphics",2));
    }
    void ChooseGraphics(int index){
        SetGraphics(index);
        PlayerPrefs.SetInt("graphics",graphicsLevel);
        PlayerPrefs.Save();
        Draw();
    }
    void SetGraphics(int index){
        graphicsLevel=Mathf.Clamp(index,0,2);
        mobile.renderScale=Scales[graphicsLevel];
        mobile.msaaSampleCount=1<<graphicsLevel;
        mobile.mainLightShadowmapResolution=512<<graphicsLevel;
        // Both URP assets list full, half-resolution and no SSAO in that order.
        cam.GetUniversalAdditionalCameraData().SetRenderer(2-graphicsLevel);
        RenderSettings.sun.shadows=graphicsLevel==2?LightShadows.Soft:LightShadows.Hard;
        bloom.active=graphicsLevel>0;
        bloom.highQualityFiltering.Override(graphicsLevel==2);
    }
    void FpsOverlay(){
        fpsLabel=null;
        if(!showFps)return;
        float y=page==Page.Bench||page==Page.Monitor?Y+693:page==Page.Room?Y+78:Y+1;
        Tile(R-96,y,94,25,0x051520,.9f,null,5);
        fpsLabel=Txt(fpsValues[lastFps],R-96,y,94,25,16,0x84f2be,1,TextAnchor.MiddleCenter);
    }
    void MeasureFps(){
        if(!fpsLabel)return;
        fpsTime+=Time.unscaledDeltaTime;
        frames++;
        if(fpsTime<.5f)return;
        lastFps=Mathf.Clamp(Mathf.RoundToInt(frames/fpsTime),0,fpsValues.Length-1);
        fpsLabel.text=fpsValues[lastFps];
        frames=0;fpsTime=0;
    }
    void OnDestroy(){
        benchScene?.Dispose();
        if(!mobile)return;
        if(QualitySettings.renderPipeline==mobile)QualitySettings.renderPipeline=previousPipeline;
        Destroy(mobile);
    }
}
