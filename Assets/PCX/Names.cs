using System;
using System.IO;
using UnityEngine;

public static class Names
{
    const string FileName="PC-Creator-X-brands.json";
    public static string Export(){
        var text=Resources.Load<TextAsset>("brands").text;
#if UNITY_ANDROID && !UNITY_EDITOR
        using var version=new AndroidJavaClass("android.os.Build$VERSION");
        if(version.GetStatic<int>("SDK_INT")>=29){
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            using var resolver=activity.Call<AndroidJavaObject>("getContentResolver");
            using var downloads=new AndroidJavaClass("android.provider.MediaStore$Downloads");
            using var collection=downloads.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
            using var values=new AndroidJavaObject("android.content.ContentValues");
            values.Call("put","_display_name",FileName);
            values.Call("put","mime_type","application/json");
            using var uri=resolver.Call<AndroidJavaObject>("insert",collection,values);
            using var output=resolver.Call<AndroidJavaObject>("openOutputStream",uri);
            using var writer=new AndroidJavaObject("java.io.OutputStreamWriter",output,"UTF-8");
            try{writer.Call("write",text);writer.Call("flush");}
            finally{writer.Call("close");}
            return "Загрузки / "+FileName;
        }
#endif
        string path=Path.Combine(Application.persistentDataPath,FileName);
        File.WriteAllText(path,text);
        return path;
    }
}
