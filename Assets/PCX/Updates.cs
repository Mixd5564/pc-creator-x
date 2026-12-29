using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using A=UnityEngine.TextAnchor;

[Serializable]
public sealed class ReleaseInfo
{
    public const string Repo="Mixd5564/pc-creator-x";
    public const string Endpoint="https://api.github.com/repos/"+Repo+"/releases/latest";
    const string TagUrl="https://github.com/"+Repo+"/releases/tag/";
    public const string SkipKey="release.later";
    public string tag_name,html_url,body;
    public bool draft,prerelease;
    public string Version=>tag_name.TrimStart('v','V');
    public bool Dismissed(string key=SkipKey)=>PlayerPrefs.GetString(key)==tag_name;
    public void Dismiss(string key=SkipKey){PlayerPrefs.SetString(key,tag_name);PlayerPrefs.Save();}

    static bool Numeric(string s){
        foreach(char c in s)if(c<'0'||c>'9')return false;
        return s.Length!=0;
    }
    static bool Identifiers(string value,bool pre){
        foreach(string s in value.Split('.')){
            if(s.Length==0||pre&&Numeric(s)&&s.Length>1&&s[0]=='0')return false;
            foreach(char c in s)if(!(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-'))return false;
        }
        return true;
    }
    static string[] Parse(string tag){
        if(string.IsNullOrEmpty(tag)||tag.Length>96)return null;
        if(tag[0] is 'v' or 'V')tag=tag.Substring(1);
        int plus=tag.IndexOf('+');
        if(plus>=0){
            if(!Identifiers(tag.Substring(plus+1),false))return null;
            tag=tag.Substring(0,plus);
        }
        int dash=tag.IndexOf('-');
        if(dash>=0&&!Identifiers(tag.Substring(dash+1),true))return null;
        var core=(dash<0?tag:tag.Substring(0,dash)).Split('.');
        if(core.Length!=3)return null;
        foreach(var n in core)if(!Numeric(n)||n.Length>1&&n[0]=='0')return null;
        return dash<0?core:(tag.Substring(0,dash)+"."+tag.Substring(dash+1)).Split('.');
    }
    public static int? Compare(string tag,string installed){
        var a=Parse(tag);var b=Parse(installed);
        if(a==null||b==null)return null;
        for(int i=0;i<Math.Min(a.Length,b.Length);i++){
            if(a[i]==b[i])continue;
            bool x=Numeric(a[i]),y=Numeric(b[i]);
            if(x!=y)return x?-1:1;
            if(x&&a[i].Length!=b[i].Length)return a[i].Length.CompareTo(b[i].Length);
            return string.CompareOrdinal(a[i],b[i]);
        }
        if(a.Length==3||b.Length==3)return b.Length.CompareTo(a.Length);
        return a.Length.CompareTo(b.Length);
    }
    public static ReleaseInfo Read(string json){
        if(string.IsNullOrEmpty(json)||json.Length>512*1024)return null;
        try{
            var info=JsonUtility.FromJson<ReleaseInfo>(json);
            if(info==null||info.draft||info.prerelease||Parse(info.tag_name)==null)return null;
            // Accept only this repository's HTTPS tag page, including encoded build metadata.
            string url=TagUrl+info.tag_name;
            return info.html_url==url||info.html_url==url.Replace("+","%2B")?info:null;
        }catch(ArgumentException){return null;}
    }
}

public partial class PCGame
{
    ReleaseInfo latest;
    bool checkedRelease,checking,manualCheck,showRelease;
    string checkStatus;
    bool ReleaseVisible=>showRelease&&latest!=null&&string.IsNullOrEmpty(saveWarning);
    void Later(){
        latest.Dismiss();showRelease=false;Draw();
    }
    void ManualUpdate(){
        if(latest!=null){Application.OpenURL(latest.html_url);return;}
        manualCheck=true;
        if(!checking)StartCoroutine(CheckRelease());
        Draw();
    }
    IEnumerator CheckRelease(){
        checking=checkedRelease=true;
        // A fast response must not be lost behind the startup transition.
        while(loading)yield return null;
        ReleaseInfo release=null;
        using(var request=UnityWebRequest.Get(ReleaseInfo.Endpoint)){
            request.timeout=4;request.redirectLimit=0;
            request.SetRequestHeader("User-Agent","PCCreatorX");
            UnityWebRequestAsyncOperation op=null;
            try{op=request.SendWebRequest();}
            catch(InvalidOperationException){}
            if(op!=null)yield return op;
            if(request.result==UnityWebRequest.Result.Success)
                release=ReleaseInfo.Read(request.downloadHandler.text);
        }
        checking=false;
        int? diff=ReleaseInfo.Compare(release?.tag_name,Application.version);
        if(diff>0){
            latest=release;checkStatus="Доступна v"+release.Version+" — открыть";
            showRelease=!manualCheck&&!release.Dismissed();
        }else if(diff.HasValue)checkStatus="Установлена последняя версия "+Application.version;
        else if(manualCheck)checkStatus="Нет подключения";
        if(page==Page.Menu&&ReleaseVisible&&!loading||page==Page.Options&&settingsTab==2&&!importOpen&&!confirmReset&&!showNews)Draw();
        manualCheck=false;
    }
    void UpdatePanel(){
        if(Persistent&&!checkedRelease)StartCoroutine(CheckRelease());
        if(!ReleaseVisible)return;
        Panel(0,0,W,H,0x040812,.82f).raycastTarget=true;
        var rows=new string[5];
        int count=0;
        foreach(string lineText in (latest.body??"").Split('\n')){
            string s=lineText.Trim(' ','\r','\t','#','-','*');
            if(s.Length==0)continue;
            rows[count++]=s.Length>57?s.Substring(0,56)+"…":s;
            if(count==rows.Length)break;
        }
        if(count==0)rows[count++]="Подробности доступны на странице релиза GitHub.";
        float h=224+count*42,x=(L+R)/2-365,y=Y+360-h/2;
        Slab(x,y,730,h,dark,23);
        Tone(Panel(x+31,y+26,61,61,0),0x1d51bd,0x358af6,18,8,true);
        Icon(Symbol.Download,x+44,y+39,35,snow);
        Txt("Доступно обновление v"+latest.Version,x+114,y+22,586,65,30,white,2);
        for(int i=0;i<count;i++){
            Circle(x+39,y+119+i*42,8,blue);
            Txt(rows[i],x+65,y+101+i*42,633,42,21,white);
        }
        Tone((UnityEngine.UI.Image)Btn("Позже",x+32,y+h-96,260,65,Later).targetGraphic,raised);
        BlueFace(Btn("Обновить",x+308,y+h-96,390,65,()=>Application.OpenURL(latest.html_url),true));
    }
}
