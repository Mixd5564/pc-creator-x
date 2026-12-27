using UnityEngine;
using System.Collections.Generic;

public sealed class SoundFX
{
    public static readonly string[] Names={"screw","slot_snap","paste","air_spray","post_ok","post_err","fan_hum","ui_tap","order_done","garage_radio","box_open","cable_plug","switch_click",
        "kettle_boil","microwave_ding","microwave_hum","courier_bell","sip","discard"};
    readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    readonly AudioSource shot,air,fan,music,gate;

    public SoundFX(GameObject host){
        AudioSource Source(bool loop){
            var source=host.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.loop=loop;
            return source;
        }
        foreach(string name in Names)clips.Add(name,Resources.Load<AudioClip>("Audio/"+name));
        gate=new GameObject("Courier at gate").AddComponent<AudioSource>();
        gate.transform.SetParent(host.transform,false);
        gate.transform.position=new Vector3(37,3,-28);
        gate.spatialBlend=.75f;gate.minDistance=10;gate.maxDistance=95;
        gate.rolloffMode=AudioRolloffMode.Linear;
        gate.clip=clips["courier_bell"];gate.playOnAwake=false;
        shot=Source(false);air=Source(true);fan=Source(true);
        music=Source(true);music.clip=clips["garage_radio"];music.volume=.28f;
        fan.pitch=.84f;fan.volume=.34f;
        air.clip=clips["air_spray"];fan.clip=clips["fan_hum"];
    }
    public bool Muted=>shot.mute;
    public void Mute(bool muted){
        shot.mute=air.mute=fan.mute=music.mute=gate.mute=muted;
        if(muted){gate.Stop();shot.Stop();Loops(false,false);}
    }
    public void Relay(){
        if(Muted||!Application.isPlaying)return;
        shot.pitch=.42f;shot.PlayOneShot(clips["slot_snap"],.64f);
    }
    public void Play(string name){
        if(name=="courier_bell"){if(!Muted&&Application.isPlaying)gate.Play();return;}
        shot.pitch=1;
        if(!Muted&&Application.isPlaying)shot.PlayOneShot(clips[name]);
    }
    public void UpdateFan(Workshop w,float delta){
        var os=w.os;
        float load=os.operation==OSOperation.Benchmark?os.progress:0;
        float heat=Mathf.InverseLerp(36,96,Mathf.Max(os.CpuTemp(w,load),os.GpuTemp(w,load)));
        float blend=1-Mathf.Exp(-delta*3);
        fan.pitch=Mathf.Lerp(fan.pitch,.84f+.66f*heat,blend);
        fan.volume=Mathf.Lerp(fan.volume,.34f+.56f*heat,blend);
    }
    public void Loops(bool spraying,bool powered,bool radio=false){
        Set(music,radio);
        Set(air,spraying);Set(fan,powered);
    }
    void Set(AudioSource source,bool active){
        if(!active||Muted){source.Stop();return;}
        if(Application.isPlaying&&!source.isPlaying)source.Play();
    }
}

public partial class PCGame
{
    SoundFX fx;
    bool paused,radio;
    void RadioButton(float x,float y,float width){
        Btn("Радио  "+(radio&&sound?"Вкл":"Выкл"),x,y,width,59,()=>{
            radio=!radio;Save();Draw();
        },radio&&sound,sound,19).name="Радио";
    }
    void SyncAudio(){
        fx.Mute(!sound||paused);
        bool bench=(page==Page.Bench||page==Page.Monitor)&&!confirmCancel;
        fx.Loops(bench&&spraying,bench&&game?.os?.Powered==true,radio&&(bench||page==Page.Room));
    }
    void OnApplicationPause(bool value){
        paused=value;
        if(fx!=null){StopSpray();SyncAudio();if(value)Save();}
    }
    void OnDisable(){benchScene?.Stop();fx?.Mute(true);}
}
