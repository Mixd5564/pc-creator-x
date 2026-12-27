using UnityEngine;
using System.Collections.Generic;

public sealed class SoundFX
{
    public static readonly string[] Names={"part_snap","panel_click","screw_turn","cable_plug","air_spray",
        "power_btn","post_beep","pc_fan_loop","paste_apply","light_switch","item_pickup","item_place",
        "courier_bell","kettle_boil","microwave_ding","microwave_hum","coffee_sip","trash_drop","box_open",
        "ui_click","ui_tab","cash_register","ui_error","garage_ambient","radio_lofi","radio_synthwave"};
    public static bool Stream(string key)=>key.StartsWith("radio_")||key=="garage_ambient"||key=="pc_fan_loop";
    readonly Dictionary<string,AudioClip> clips=new();
    readonly AudioSource air,fan,music,gate,room;
    readonly AudioSource[] shots=new AudioSource[6];
    int next;
    float fanLevel=.34f;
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
        air=Source("air_spray");fan=Source("pc_fan_loop");fan.pitch=.84f;
        music=Source("radio_lofi");room=Source("garage_ambient");
        Apply(mix);
    }
    public void Apply(AudioLevels levels,bool paused=false){
        mix=levels;Muted=paused||mix.muted;
        void SetVolume(AudioSource source,float gain){
            source.mute=Muted;
            source.volume=Muted?0:gain;
            if(Muted&&source.isPlaying)source.Stop();
        }
        float effects=mix.Output(1);
        foreach(var shot in shots)SetVolume(shot,effects);
        SetVolume(air,effects);
        SetVolume(gate,effects);
        SetVolume(fan,mix.Output(3)*fanLevel);
        SetVolume(room,mix.Output(3)*.65f);
        var track=clips[mix.station==2?"radio_synthwave":"radio_lofi"];
        if(music.clip!=track){music.Stop();music.clip=track;}
        SetVolume(music,mix.Output(2));
    }
    public void Play(string name){
        if(Muted||!Application.isPlaying||mix.Output(1)<=0)return;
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
        float load=os.operation==OSOperation.Benchmark?os.progress:0;
        float heat=Mathf.InverseLerp(36,96,Mathf.Max(os.CpuTemp(w,load),os.GpuTemp(w,load)));
        float blend=1-Mathf.Exp(-delta*3);
        fan.pitch=Mathf.Lerp(fan.pitch,.84f+.66f*heat,blend);
        fanLevel=Mathf.Lerp(fanLevel,.34f+.56f*heat,blend);
        fan.volume=Muted?0:mix.Output(3)*fanLevel;
    }
    public void Loops(bool spraying,bool powered,bool radio=false,bool ambient=false){
        Set(music,radio&&mix.radio);Set(room,ambient);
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
    bool paused;
    bool sound {get=>!mix.muted;set=>mix.muted=!value;}
    bool radio {get=>mix.radio;set=>mix.radio=value;}
    void SyncAudio(){
        fx.Apply(mix,paused);
        bool bench=(page==Page.Bench||page==Page.Monitor)&&!confirmCancel;
        bool workshop=bench||page==Page.Room;
        bool audioPreview=page==Page.Options&&settingsTab==0;
        fx.Loops(bench&&spraying,bench&&game?.os?.Powered==true,workshop||audioPreview,workshop||audioPreview);
    }
    void OnApplicationPause(bool value){
        paused=value;
        if(fx!=null){StopSpray();SyncAudio();if(value)Save();}
    }
    void OnDisable(){benchScene?.Stop();fx?.Apply(mix,true);}
}
