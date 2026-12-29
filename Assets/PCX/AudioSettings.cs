using UnityEngine;

public sealed class AudioLevels
{
    // At 50% the perceived level is approximately halved (-10 dB).
    public static float Gain(int percent){
        if(percent<=0)return 0;
        float db=10*Mathf.Log(Mathf.Min(100,percent)*.01f,2);
        return Mathf.Pow(10,db/20);
    }
    readonly int[] values={85,90,55,45};
    public int this[int channel]{
        get=>values[channel];
        set=>values[channel]=Mathf.Clamp(value,0,100);
    }
    public bool muted,radio=true;
    public int station=1;
    public float Output(int channel)=>muted?0:Gain(this[0])*Gain(this[channel]);
    public void Load(string prefix=""){
        for(int i=0;i<4;i++)this[i]=PlayerPrefs.GetInt(prefix+"mix."+i,values[i]);
        muted=PlayerPrefs.GetInt(prefix+"sound",1)==0;
        radio=PlayerPrefs.GetInt(prefix+"radio",1)!=0;
        station=Mathf.Clamp(PlayerPrefs.GetInt(prefix+"station",1),1,3);
    }
    public void Store(string prefix=""){
        for(int i=0;i<4;i++)PlayerPrefs.SetInt(prefix+"mix."+i,this[i]);
        PlayerPrefs.SetInt(prefix+"sound",muted?0:1);
        PlayerPrefs.SetInt(prefix+"radio",radio?1:0);
        PlayerPrefs.SetInt(prefix+"station",station);
    }
}
