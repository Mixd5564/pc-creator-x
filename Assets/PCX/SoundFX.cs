using UnityEngine;
using System.Collections.Generic;

public sealed class SoundFX
{
    public static readonly string[] Names={"part_snap","panel_click","screw_turn","cable_plug","air_spray",
        "power_btn","post_beep","pc_fan_loop","paste_apply","light_switch","item_pickup","item_place",
        "courier_bell","kettle_boil","microwave_ding","microwave_hum","coffee_sip","trash_drop","box_open",
        "ui_click","ui_tab","cash_register","ui_error","garage_ambient","radio_lofi","radio_synthwave",
        "radio_menu","radio_focus"};
    public static bool Stream(string key)=>key.StartsWith("radio_")||key=="garage_ambient"||key=="pc_fan_loop";
    readonly Dictionary<string,AudioClip> clips=new();
    readonly AudioSource air,fan,gate,room;
    static readonly string[] musicKeys={"radio_menu","radio_lofi","radio_synthwave","radio_focus"};
    readonly AudioSource[] music=new AudioSource[4];
    readonly float[] gains=new float[4],from=new float[4];
    float fade=1,duck=1,hold,lastGain=-1;
    public int Track {get;private set;}=-1;
    public float DuckGain=>duck;
    public void Replay(){
        if(Track<0||Muted||!Application.isPlaying)return;
        music[Track].Stop();
        music[Track].Play();
    }
    public void Duck(float seconds)=>hold=Mathf.Max(hold,seconds);
    public void Tick(float dt){
        if(Muted||fade>=1&&hold<=0&&duck>=1&&lastGain==musicGain)return;
        if(fade<1){
            fade=Mathf.Min(1,fade+dt/1.2f);
            for(int i=0;i<music.Length;i++){
                gains[i]=Mathf.Lerp(from[i],Track==i?1:0,fade);
                if(fade==1&&i!=Track&&from[i]>0)music[i].Stop();
            }
        }
        duck=Mathf.MoveTowards(duck,hold>0?.5f:1,dt*(hold>0?6:.85f));
        hold=Mathf.Max(0,hold-dt);
        MusicLevel();
    }
    void MusicLevel(){
        lastGain=musicGain;
        float volume=Muted?0:mix.Output(2)*musicGain*duck;
        for(int i=0;i<music.Length;i++)music[i].volume=gains[i]*volume;
    }
    void Select(int id){
        if(Track==id)return;
        Track=id;fade=0;
        for(int i=0;i<music.Length;i++){
            from[i]=gains[i];
            if(!Application.isPlaying||Muted)continue;
            if(i==id&&!music[i].isPlaying)music[i].Play();
            if(i!=id&&from[i]==0&&music[i].isPlaying)music[i].Stop();
        }
    }
    readonly AudioSource[] shots=new AudioSource[6];
    readonly AudioSource[] speaker=new AudioSource[3];
    int next;
    float fanLevel=.34f,fanGain=1,roomGain=1,musicGain=1;
    public void Atmosphere(float dt,float hour,bool bench,bool monitor,float distance){
        float night=Mathf.InverseLerp(15,20,hour),t=1-Mathf.Exp(-dt*2);
        roomGain=Mathf.Lerp(roomGain,(monitor?.48f:bench?.75f:1)*(1-.65f*night),t);
        musicGain=Mathf.Lerp(musicGain,(monitor?.51f:bench?.78f:1)*(1-.17f*night),t);
        fanGain=Mathf.Lerp(fanGain,(monitor?.83f:bench?1:Mathf.Lerp(.79f,.12f,Mathf.InverseLerp(6,42,distance)))*(1+.12f*night),t);
        room.volume=Muted?0:mix.Output(3)*.65f*roomGain;
    }
    AudioLevels mix=new();
    public bool Muted {get;private set;}

    public SoundFX(GameObject host){
        AudioSource Source(string loop=null){
            var source=host.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.loop=loop!=null;
            if(loop!=null)source.clip=clips[loop];
            return source;
        }
        foreach(string name in Names)clips.Add(name,Resources.Load<AudioClip>("Audio/"+name));
        gate=new GameObject("Courier at gate").AddComponent<AudioSource>();
        gate.transform.SetParent(host.transform,false);
        gate.transform.position=new Vector3(37,3,-28);
        gate.spatialBlend=.75f;gate.minDistance=10;gate.maxDistance=95;
        gate.rolloffMode=AudioRolloffMode.Linear;
        gate.clip=clips["courier_bell"];gate.playOnAwake=false;
        for(int i=0;i<shots.Length;i++)shots[i]=Source();
        for(int i=0;i<speaker.Length;i++){
            speaker[i]=Source();speaker[i].clip=clips["post_beep"];
        }
        air=Source("air_spray");fan=Source("pc_fan_loop");fan.pitch=.84f;
        for(int i=0;i<music.Length;i++)music[i]=Source(musicKeys[i]);
        room=Source("garage_ambient");
        Apply(mix);
    }
    public void Apply(AudioLevels levels,bool paused=false){
        bool wasMuted=Muted;
        mix=levels;Muted=paused||mix.muted;
        void SetVolume(AudioSource source,float gain){
            source.mute=Muted;
            source.volume=Muted?0:gain;
            if(Muted)source.Stop();
        }
        float effects=mix.Output(1);
        foreach(var shot in shots)SetVolume(shot,effects);
        foreach(var voice in speaker)SetVolume(voice,effects);
        SetVolume(air,effects);
        SetVolume(gate,effects);
        SetVolume(fan,mix.Output(3)*fanLevel*fanGain);
        SetVolume(room,mix.Output(3)*.65f*roomGain);
        MusicLevel();
        for(int i=0;i<music.Length;i++){
            var source=music[i];
            source.mute=Muted;
            if(!Application.isPlaying||wasMuted==Muted)continue;
            if(Muted)source.Pause();
            else if(gains[i]>0||Track==i){
                source.UnPause();
                if(!source.isPlaying)source.Play();
            }else source.Stop();
        }
    }
    public void Post(PostTone pattern){
        foreach(var voice in speaker)voice.Stop();
        if(Muted||pattern==PostTone.Silent||mix.Output(1)<=0||!Application.isPlaying)return;
        double start=AudioSettings.dspTime+.055;
        int count=pattern==PostTone.Short?1:3;
        for(int i=0;i<count;i++){
            var source=speaker[i];
            source.pitch=i==0&&pattern==PostTone.LongTwoShort?.5f:1;
            source.PlayScheduled(start);
            start+=source.clip.length/source.pitch+.105;
        }
        Duck((float)(start-AudioSettings.dspTime));
    }
    public void Play(string name){
        if(Muted||!Application.isPlaying||mix.Output(1)<=0)return;
        if(name=="post_beep")Duck(clips[name].length+.12f);
        if(name=="courier_bell"){gate.Play();return;}
        var shot=shots[next++%shots.Length];
        // Each voice retains its pitch until it is reused.
        shot.pitch=name is "part_snap" or "screw_turn" or "ui_click" or "item_pickup" or "item_place" or "cable_plug"
            ?Random.Range(.95f,1.05f):1;
        shot.clip=clips[name];
        shot.Play();
    }
    public void UpdateFan(Workshop w,float delta){
        var os=w.os;
        var sample=os.Measure(w,os.Stress);
        float heat=Mathf.InverseLerp(24,48,sample.noise);
        float blend=1-Mathf.Exp(-delta*3);
        fan.pitch=Mathf.Lerp(fan.pitch,.84f+.43f*heat+.00007f*(sample.rpm-600),blend);
        fanLevel=Mathf.Lerp(fanLevel,.31f+.46f*heat,blend);
        fan.volume=Muted?0:mix.Output(3)*fanLevel*fanGain;
    }
    public void Loops(bool spraying,bool powered,bool radio=false,bool ambient=false,bool menu=false){
        Select(!mix.radio?-1:menu?0:radio?mix.station:-1);
        if(menu)musicGain=1;
        Set(room,ambient);
        Set(air,spraying);Set(fan,powered);
    }
    void Set(AudioSource source,bool active){
        if(!active||Muted){if(source.isPlaying)source.Stop();return;}
        if(Application.isPlaying&&!source.isPlaying)source.Play();
    }
}

public partial class PCGame
{
    SoundFX fx;
    AudioLevels mix=new();
    bool paused,unfocused;
    bool sound {get=>!mix.muted;set=>mix.muted=!value;}
    bool radio {get=>mix.radio;set=>mix.radio=value;}
    static readonly string[] trackTitles={"Cosmic Navigation","First Snow","Eyeless","Steller Dreams"};
    static readonly string[] songLabels={"♪  Cosmic Navigation  ·  Главное меню","♪  First Snow  ·  Lo-Fi Гараж",
        "♪  Eyeless  ·  Night Synthwave","♪  Steller Dreams  ·  Focus Tech"};
    CanvasGroup songToast;
    float songTime;
    void MusicToast(){
        if(songTime<=0||fx.Muted||fx.Track<0||page is not (Page.Room or Page.Menu or Page.Options))return;
        var toast=Pill((L+R)/2-244,Y+(page==Page.Room?97:29),488,45,0x0b172b,.9f);
        toast.name="Сейчас играет";
        songToast=toast.gameObject.AddComponent<CanvasGroup>();
        songToast.blocksRaycasts=false;
        var label=Txt(songLabels[fx.Track],9,0,470,45,19,0xa9e7ff,1,TextAnchor.MiddleCenter,toast.transform);
        if(!bold.HasCharacter('♪')&&desktopFont)label.font=desktopFont;
    }
    void TickMusicToast(float dt){
        if(songTime<=0||fx.Muted)return;
        songTime=Mathf.Max(0,songTime-dt);
        if(!songToast||songTime>.3f)return;
        songToast.alpha=songTime/.3f;
        if(songTime<=0)songToast.gameObject.SetActive(false);
    }
    void SyncAudio(){
        fx.Apply(mix,paused||unfocused);
        bool bench=(page==Page.Bench||page==Page.Monitor)&&!confirmCancel;
        bool workshop=bench||page==Page.Room;
        bool audioPreview=page==Page.Options&&settingsTab==0;
        bool menu=page is Page.Menu or Page.Create or Page.Help||page==Page.Options&&settingsOrigin==Page.Menu&&!audioPreview;
        int previous=fx.Track;
        fx.Loops(bench&&spraying,workshop&&game?.os?.Powered==true,!menu,workshop||audioPreview,menu);
        if(fx.Track!=previous)songTime=fx.Track>=0&&!fx.Muted?2.5f:0;
    }
    void OnApplicationPause(bool value){
        paused=value;
        SyncLifecycle();
    }
    void SyncLifecycle(){
        if(fx==null||rig==null)return;
        if(paused||unfocused){StopSpray();SaveNow();}
        else SetFrameLimit(frameLimit);
        SyncAudio();
    }
    void OnDisable(){benchScene?.Stop();fx?.Apply(mix,true);}
}
