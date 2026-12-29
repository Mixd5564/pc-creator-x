using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public partial class PCGame
{
    static readonly string[] Presets={"Низкая","Средняя","Высокая","Ультра"};
    static readonly float[] Scales={.58f,.68f,.76f,.84f};
    static int DefaultGraphics=>Application.isEditor?3:2;
    int graphicsLevel;
    [System.Serializable]
    struct Detail {
        public int scale,shadow,rays,aniso;
        public bool fxaa,glow;
        public bool Valid=>scale>=55&&scale<=100&&(scale%5==0||scale is 58 or 68 or 76 or 84)
            &&(uint)shadow<=3&&(uint)rays<=2&&(uint)aniso<=2;
    }
    Detail detail;
    bool custom;
    const string DetailKey="graphics.custom";
    bool showFps;
    int frameLimit=60;
    float fpsTop;
    UniversalRenderPipelineAsset mobile;
    RenderPipelineAsset previousPipeline;
    Bloom bloom;
    Text fpsLabel;
    readonly string[] fpsValues=new string[241];
    // Index in tenths of a millisecond, averaged over the sampling interval.
    static readonly string[] frameLabels=Captions(1001,n=>Mathf.RoundToInt(10000f/Mathf.Max(1,n))+" FPS · "+n/10+"."+n%10+" ms");
    int frameTenths;
    string FrameLabel=>frameTenths==0?"— FPS · — ms":frameTenths>1000?"<10 FPS · >100 ms":frameLabels[frameTenths];

    float fpsTime;
    int frames;

    void InitGraphics(){
        QualitySettings.vSyncCount=0;
        SetFrameLimit(PlayerPrefs.GetInt("fpsLimit",60));
        previousPipeline=QualitySettings.renderPipeline;
        mobile=Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);
        QualitySettings.renderPipeline=mobile;
        FindAnyObjectByType<Volume>().profile.TryGet(out bloom);
        for(int i=0;i<fpsValues.Length;i++)fpsValues[i]=i+" FPS";
        showFps=PlayerPrefs.GetInt("fps",0)!=0;
        LoadGraphics(DetailKey);
    }
    void LoadGraphics(string key){
        SetGraphics(PlayerPrefs.GetInt("graphics",DefaultGraphics));
        if(!PlayerPrefs.HasKey(key))return;
        Detail saved;
        try{saved=JsonUtility.FromJson<Detail>(PlayerPrefs.GetString(key));}
        catch(System.ArgumentException){return;}
        if(!saved.Valid)return;
        detail=saved;custom=true;ApplyGraphics();
    }
    void SaveGraphics(string key){
        PlayerPrefs.SetInt("graphics",graphicsLevel);
        if(custom)PlayerPrefs.SetString(key,JsonUtility.ToJson(detail));
        else PlayerPrefs.DeleteKey(key);
        Save();
    }
    void SetFrameLimit(int fps,bool save=false){
        frameLimit=fps==30?30:60;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=frameLimit;
        if(!save)return;
        PlayerPrefs.SetInt("fpsLimit",Application.targetFrameRate);
        Save();
    }
    void ChooseGraphics(int index){
        if(index!=graphicsLevel)vibration.Pulse(15);
        SetGraphics(index);
        SaveGraphics(DetailKey);
        Draw();
    }
    void SetGraphics(int index){
        graphicsLevel=Mathf.Clamp(index,0,Presets.Length-1);
        custom=false;
        detail=new Detail{scale=Mathf.RoundToInt(Scales[graphicsLevel]*100),shadow=Mathf.Min(2,graphicsLevel),
            rays=Mathf.Max(0,graphicsLevel-1),aniso=2,fxaa=graphicsLevel>0,glow=graphicsLevel>0};
        ApplyGraphics();
    }
    void ApplyGraphics(){
        if(QualitySettings.globalTextureMipmapLimit!=0)QualitySettings.globalTextureMipmapLimit=0;
        QualitySettings.anisotropicFiltering=detail.aniso==0?AnisotropicFiltering.Disable:AnisotropicFiltering.Enable;
        // Preserve the imported 4x / 2x / 0 per-map assignments under this ceiling.
        Texture.SetGlobalAnisotropicFilteringLimits(0,detail.aniso==1?2:4);
        mobile.renderScale=detail.scale*.01f;
        mobile.fsrOverrideSharpness=false;
        mobile.msaaSampleCount=1;
        mobile.supportsCameraDepthTexture=false;
        mobile.supportsCameraOpaqueTexture=false;
        mobile.supportsHDR=cam.allowHDR=graphicsLevel>=2;
        mobile.hdrColorBufferPrecision=HDRColorBufferPrecision._32Bits;
        mobile.shadowCascadeCount=1;
        mobile.mainLightShadowmapResolution=256<<detail.shadow;
        mobile.additionalLightsShadowmapResolution=256<<detail.shadow;
        cam.allowMSAA=false;
        var data=cam.GetUniversalAdditionalCameraData();
        data.SetRenderer(graphicsLevel>=2?0:2);
        data.requiresDepthTexture=false;
        data.renderPostProcessing=detail.fxaa||detail.glow;
        data.requiresColorTexture=false;
        data.renderShadows=detail.shadow>0;
        data.antialiasing=detail.fxaa?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.None;
        bloom.active=detail.glow;
        bloom.highQualityFiltering.Override(false);
        bloom.maxIterations.Override(2);
        // In LDR no channel can exceed 1. Keep the SDR halo subtle.
        bloom.threshold.Override(graphicsLevel<2?.88f:1.3f);
        bloom.intensity.Override(graphicsLevel<2?.13f:.24f);
        if(rig!=null)ApplyRoomQuality();
    }
    void ApplyRoomQuality(){
        mobile.shadowDistance=rig.shadowDistance;
        rig.roomLight.Quality(graphicsLevel,detail.shadow);
        foreach(var control in rig.switches)
            if(control.shaft)control.shaft.Quality(detail.rays>0,detail.rays==2);
    }
    void FpsOverlay(){
        fpsLabel=null;
        if(!showFps)return;
        float x=R-191,y=fpsTop,w=181;
        if(page==Page.Bench){
            y=Y+(thermal?38:25.5f);
            float center=(L+R)*.5f;
            if(!thermal&&!rearMode){
                if(game.localPC){
                    w=Mathf.Min(w,R-L-1050);
                    center=(L+274+R-754)*.5f;
                }else if(game.Hardware)center=R-518;
                else center=(L+478+R-417)*.5f;
            }
            x=center-w*.5f;
        }
        var hud=DynamicHud();
        hud.name="Frame time";
        Pill(x,y,w,25,0x051520,.95f,hud);
        fpsLabel=Txt(FrameLabel,x,y,w,25,16,0x84f2be,1,TextAnchor.MiddleCenter,hud);
    }
    void MeasureFps()=>SampleFps(Time.unscaledDeltaTime);
    void SampleFps(float dt){
        if(!fpsLabel)return;
        fpsTime+=dt;
        frames++;
        if(fpsTime<.5f)return;
        frameTenths=Mathf.Clamp(Mathf.RoundToInt(10000*fpsTime/frames),1,1001);
        fpsLabel.text=FrameLabel;
        frames=0;fpsTime=0;
    }
    void OnDestroy(){
        vibration.Dispose();
        if(surfaceMask){Destroy(surfaceMask.texture);Destroy(surfaceMask);}
        rig?.DisposeSensors();
        benchScene?.Dispose();
        if(!mobile)return;
        Texture.SetGlobalAnisotropicFilteringLimits(0,16);
        if(QualitySettings.renderPipeline==mobile)QualitySettings.renderPipeline=previousPipeline;
        Destroy(mobile);
    }
}
