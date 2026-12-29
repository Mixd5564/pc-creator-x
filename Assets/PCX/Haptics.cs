using UnityEngine;

public sealed class Haptics : System.IDisposable
{
    const string Key="vibration";
    public bool Enabled=true;
    public void Load(string key=Key){
        Enabled=PlayerPrefs.GetInt(key,1)!=0;
#if UNITY_ANDROID && !UNITY_EDITOR
        if(bridge!=null)return;
        try{
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            bridge=new AndroidJavaObject("com.pccreatormobile.pccreatorx.PcxDevice",activity);
            pulse=AndroidJNI.GetMethodID(bridge.GetRawClass(),"pulse","(I)V");
        }catch(AndroidJavaException e){Debug.LogWarning(e.Message);}
#endif
    }
    public void Save(string key=Key)=>PlayerPrefs.SetInt(key,Enabled?1:0);

#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaObject bridge;
    System.IntPtr pulse;
    readonly jvalue[] args=new jvalue[1];
    public bool Publish(string path){
        try{return bridge!=null&&bridge.Call<bool>("publish",path);}
        catch(AndroidJavaException e){Debug.LogWarning(e.Message);return false;}
    }
#endif
    public void Pulse(int ms,bool twice=false){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!Enabled||bridge==null||pulse==System.IntPtr.Zero)return;
        args[0].i=twice?2:ms>=30?1:0;
        AndroidJNI.CallVoidMethod(bridge.GetRawObject(),pulse,args);
#endif
    }
    public void Dispose(){
#if UNITY_ANDROID && !UNITY_EDITOR
        bridge?.Dispose();bridge=null;
#endif
    }
}
