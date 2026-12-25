using UnityEngine;
using System.Collections.Generic;

public sealed class SoundFX
{
    public static readonly string[] Names={"screw","slot_snap","paste","air_spray","post_ok","post_err","fan_hum","ui_tap","order_done"};
    readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    readonly AudioSource shot,air,fan;

    public SoundFX(GameObject host){
        AudioSource Source(bool loop){
            var source=host.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.loop=loop;
            return source;
        }
        foreach(string name in Names)clips.Add(name,Resources.Load<AudioClip>("Audio/"+name));
        shot=Source(false);air=Source(true);fan=Source(true);
        air.clip=clips["air_spray"];fan.clip=clips["fan_hum"];
    }
    public bool Muted=>shot.mute;
    public void Mute(bool muted){
        shot.mute=air.mute=fan.mute=muted;
        if(muted){shot.Stop();Loops(false,false);}
    }
    public void Play(string name){
        if(!Muted&&Application.isPlaying)shot.PlayOneShot(clips[name]);
    }
    public void Loops(bool spraying,bool powered){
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
    bool paused;
    void SyncAudio(){
        fx.Mute(!sound||paused);
        bool bench=(page==Page.Bench||page==Page.Monitor)&&!confirmCancel;
        fx.Loops(bench&&spraying,bench&&game?.os?.Powered==true);
    }
    void OnApplicationPause(bool value){
        paused=value;
        if(fx!=null){StopSpray();SyncAudio();if(value)Save();}
    }
    void OnDisable(){fx?.Mute(true);}
}
