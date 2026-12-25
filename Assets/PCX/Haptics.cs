using UnityEngine;

public sealed class Haptics
{
    const string Key="vibration";
    public bool Enabled=true;
    public void Load(string key=Key)=>Enabled=PlayerPrefs.GetInt(key,1)!=0;
    public void Save(string key=Key)=>PlayerPrefs.SetInt(key,Enabled?1:0);

    public void Pulse(int ms,bool twice=false){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!Enabled)return;
        try{
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            using var motor=activity.Call<AndroidJavaObject>("getSystemService","vibrator");
            if(motor==null||!motor.Call<bool>("hasVibrator"))return;
            // Min SDK 26. Use the device's default amplitude on simple motors.
            using var effects=new AndroidJavaClass("android.os.VibrationEffect");
            using var effect=twice
                ?effects.CallStatic<AndroidJavaObject>("createWaveform",new long[]{0,ms,60,ms},-1)
                :effects.CallStatic<AndroidJavaObject>("createOneShot",(long)ms,-1);
            motor.Call("vibrate",effect);
        }catch(AndroidJavaException){ /* Optional feedback on devices without vibration support. */ }
#endif
    }
}
