using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector3;

public partial class Workshop
{
    public const int Zones=10;
    public float[] dust;
    public bool sealedCase;
    public bool Cleaning=>job==1;
    public float DustProgress {
        get {
            if(dust==null)return 0;
            float left=0;
            foreach(float d in dust)left+=d;
            return 1-left/Zones;
        }
    }
    public bool CanSpray=>Cleaning&&!GlassOn&&(action==AssemblyAction.Select||action==AssemblyAction.InstallGlass);
    public bool DustReady=>DustProgress>=.95f&&(!Real||sealedCase)&&action==AssemblyAction.Select;

    public void StartDust(int oldSteps=0){
        dust=new float[Zones];
        for(int i=0;i<Zones;i++)dust[i]=Mathf.Clamp01(1-oldSteps/3f);
        step=0;
        ResetDustPanel();
    }
    void ResetDustPanel(){
        sealedCase=false;
        action=Manual?AssemblyAction.RemoveGlass:AssemblyAction.Select;
        if(Real)Screws(AssemblyAction.UnscrewGlass,Glass);
    }
    public bool Blow(int zone,float seconds){
        if(!CanSpray||zone<0||zone>=Zones||dust[zone]<=0||seconds<=0)return false;
        dust[zone]=Mathf.Max(0,dust[zone]-seconds/.72f);
        if(Real&&DustProgress>=.95f)action=AssemblyAction.InstallGlass;
        return true;
    }
}

internal sealed partial class Rig
{
    // Cooler, two board areas, rear intake edge, two GPU zones, front fans, PSU and floor.
    static readonly V[] Dirt={
        new V(-.68f,2.88f,-.74f),new V(-.56f,3.83f,.12f),new V(.39f,2.96f,-.12f),
        new V(-1.64f,3.39f,-.53f),new V(-1.32f,1.54f,-.99f),new V(-.26f,1.54f,-.99f),
        new V(1.69f,3.58f,-.37f),new V(1.7f,2.28f,-.41f),
        new V(-1.11f,.72f,-.94f),new V(1.34f,.65f,-.99f)
    };
    static readonly Vector2[] Patches={
        new Vector2(1.12f,1.12f),new Vector2(1.54f,.89f),new Vector2(.92f,1.63f),
        new Vector2(.69f,1.41f),new Vector2(1.3f,.6f),new Vector2(1.4f,.63f),
        new Vector2(.77f,1.34f),new Vector2(.82f,1.39f),new Vector2(1.69f,.8f),new Vector2(1.12f,.79f)
    };
    // A single-channel field covers all components, with no extra mesh passes.
    const int Resolution=96;
    readonly Texture2D coverage=new Texture2D(Resolution,Resolution,TextureFormat.R8,false,true);
    readonly byte[] pixels=new byte[Resolution*Resolution];
    readonly byte[] nearest=new byte[Resolution*Resolution],second=new byte[Resolution*Resolution];
    readonly float[] blend=new float[Resolution*Resolution];
    readonly System.Collections.Generic.List<(MeshRenderer renderer,Material[] clean,Material[] dirty)> finishes=new();
    bool dusty;
    Transform can;
    V rest,canScale;
    ParticleSystem plume;

    void BuildDust(){
        can=room.Find("workbench/AirCan");
        rest=can.localPosition;canScale=can.localScale;
        var dust=Resources.Load<Material>("Models/Workshop/Dust");
        coverage.wrapMode=TextureWrapMode.Clamp;
        var shader=Resources.Load<Shader>("DustSurface");
        var grain=Resources.Load<Texture2D>("Textures/dust_albedo");
        var variants=new System.Collections.Generic.Dictionary<Material,Material>();
        foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true)){
            if(renderer.transform.IsChildOf(glass.transform))continue;
            var clean=renderer.sharedMaterials;
            var dirty=(Material[])clean.Clone();
            bool changed=false;
            for(int i=0;i<clean.Length;i++){
                var m=clean[i];
                if(m.shader.name!="Universal Render Pipeline/Lit"||m.IsKeywordEnabled("_EMISSION"))continue;
                if(!variants.TryGetValue(m,out var layer)){
                    layer=new Material(m){shader=shader};
                    if(m.IsKeywordEnabled("_NORMALMAP"))layer.EnableKeyword("_NORMALMAP");
                    layer.SetTexture("_DustMap",grain);
                    layer.SetTexture("_ZoneMap",coverage);
                    variants.Add(m,layer);
                }
                dirty[i]=layer;changed=true;
            }
            if(changed)finishes.Add((renderer,clean,dirty));
        }
        for(int j=0;j<pixels.Length;j++){
            Vector2 point=new Vector2((j%Resolution+.5f)/Resolution-.5f,(j/Resolution+.5f)/Resolution-.04f)*5;
            // Every texel belongs to two adjacent cleaning zones. Equal dirt levels
            // produce constant coverage, including between targets and at the edges.
            float first=float.MaxValue,next=float.MaxValue;
            for(byte i=0;i<Dirt.Length;i++){
                float d=(point-(Vector2)Dirt[i]).sqrMagnitude;
                if(d<first){
                    next=first;second[j]=nearest[j];
                    first=d;nearest[j]=i;
                }else if(d<next){next=d;second[j]=i;}
            }
            blend[j]=.5f*Mathf.SmoothStep(1,0,(next-first)/.58f);
        }
        plume=new GameObject("Air jet").AddComponent<ParticleSystem>();
        plume.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=plume.main;
        main.playOnAwake=false;main.maxParticles=40;main.startLifetime=.48f;
        main.startSize=new ParticleSystem.MinMaxCurve(.045f,.17f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(1.2f,3.1f);
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        var size=plume.sizeOverLifetime;
        size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
        var emission=plume.emission;emission.enabled=false;
        var shape=plume.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.24f;shape.angle=46;
        var particles=plume.GetComponent<ParticleSystemRenderer>();
        particles.sharedMaterial=dust;
        particles.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    public void DisplayDust(Workshop w){
        bool show=w!=null&&w.DustProgress<1;
        if(show!=dusty){
            dusty=show;
            foreach(var item in finishes)item.renderer.sharedMaterials=show?item.dirty:item.clean;
        }
        if(!show)return;
        for(int j=0;j<pixels.Length;j++)
            pixels[j]=(byte)(255*Mathf.Lerp(w.dust[nearest[j]],w.dust[second[j]],blend[j]));
        coverage.SetPixelData(pixels,0);
        coverage.Apply(false);
    }
    public int DustHit(Vector2 p,Workshop w){
        int hit=-1;
        float best=1.8f;
        for(int i=0;i<Dirt.Length;i++){
            if(w.dust[i]<=0)continue;
            Vector2 center=cam.WorldToScreenPoint(Target(i,true));
            float scale=Vector2.Distance(center,cam.WorldToScreenPoint(Target(i,true)+V.up));
            float distance=((p-center)/(Patches[i]*.5f+Vector2.one*.15f)).sqrMagnitude/(scale*scale);
            if(distance<best){best=distance;hit=i;}
        }
        return hit;
    }
    float accumulated;
    public void Jet(int i,float dt){
        if(i<0){
            can.localScale=canScale;can.localPosition=rest;can.localRotation=Quaternion.identity;
            plume.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);accumulated=0;return;
        }
        var point=Target(i,true);
        // Approach from the centre side near the HUD and tilt up away from the worktop.
        float press=Mathf.Min(1,plume.time*12+dt*9);
        float tilt=point.y<2.1f?58:32;
        can.localScale=canScale*.72f;
        can.rotation=Quaternion.Euler(-8,0,tilt+press*5);
        var nozzle=point-cam.transform.forward*1.53f;
        can.position=nozzle+can.right*.28f-can.up*(.048f*press);
        if(!plume.isPlaying)plume.Play();
        plume.transform.position=point-V.forward*.24f;
        plume.transform.rotation=Quaternion.LookRotation(new V(-1,.8f,-.5f));
        accumulated+=dt*68;
        int n=Mathf.FloorToInt(accumulated);
        if(n>0){plume.Emit(Mathf.Min(n,40));accumulated-=n;}
    }
}

public partial class PCGame
{
    bool airGesture,spraying;
    Text dustLabel;
    void StopSpray(){
        airGesture=false;
        if(!spraying)return;
        spraying=false;rig.Jet(-1,0);SyncAudio();
    }
    void Spray(float dt){
        int i=rig.DustHit(fingerPos,game);
        bool active=game.Blow(i,dt);
        if(spraying!=active){spraying=active;SyncAudio();}
        rig.Jet(active?i:-1,dt);
        if(!active)return;
        rig.DisplayDust(game);
        UpdateDustBar();
    }
    void UpdateDustBar(){
        bar.rectTransform.sizeDelta=new Vector2(guideWidth*game.DustProgress,8);
        dustLabel.text="Очищено   "+Mathf.FloorToInt(game.DustProgress*100)+"%";
    }

}
