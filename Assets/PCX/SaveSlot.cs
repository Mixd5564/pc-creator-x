using System;
using UnityEngine;

// A slot is the only writer of its keys. Keep the last successfully read or
// written JSON in memory so that a checkpoint doesn't deserialize both careers.
public sealed partial class SaveSlot
{
    readonly string key;
    string valid;
    public bool UpgradingFromSeven=>valid!=null&&valid.Contains("\"catalogVersion\"")&&!valid.Contains("\"nextIndex\"");
    public bool Blocked {get;private set;}
    public bool Recovered {get;private set;}
    public SaveSlot(string name){key=name;}

    static bool TryRead(string raw,out Workshop saved){
        saved=null;
        if(string.IsNullOrWhiteSpace(raw)||!raw.TrimEnd().EndsWith("}",StringComparison.Ordinal)||
           !(raw.Contains("\"job\"")||raw.Contains("\"balance\"")||raw.Contains("\"day\"")))return false;
        try{
            var w=JsonUtility.FromJson<Workshop>(raw);
            if(w==null||w.job< -1||w.job>=Workshop.Jobs.Length||w.room<0||w.room>=Workshop.Rooms.Length||
                w.day<1||w.done<0||w.step<0||w.step>9||w.Detective&&(uint)w.faultType>6)return false;
            if(w.choice==null||w.choice.Length<9)Array.Resize(ref w.choice,9);
            if(w.startYear<Workshop.FirstYear)w.startYear=Workshop.FirstYear;
            if(w.job==0&&w.step>=3&&w.paste==0)w.paste=.78f;
            w.MigrateCatalog();
            w.RestoreOS();
            w.RestoreCases();
            w.RestoreAwards();
            _=w.Personal;
            w.Layout.Restore(w);
            if(w.Cleaning&&w.dust?.Length!=Workshop.Zones)w.StartDust(w.step);
            saved=w;
            return true;
        }catch(Exception e) when(e is ArgumentException or IndexOutOfRangeException or NullReferenceException or InvalidOperationException){
            return false;
        }
    }
    public Workshop Read(){
        string raw=PlayerPrefs.GetString(key,"");
        if(TryRead(raw,out var result)){valid=raw;return result;}
        if(!PlayerPrefs.HasKey(key)&&!PlayerPrefs.HasKey(key+"_backup"))return new Workshop().EnableCatalog();
        string backup=PlayerPrefs.GetString(key+"_backup","");
        if(TryRead(backup,out result)){
            valid=backup;
            Recovered=true;
            PlayerPrefs.SetString(key,backup);
        }else{
            Blocked=true;
            PlayerPrefs.SetString(key+"_corrupted_dump",raw);
            if(PlayerPrefs.HasKey(key+"_backup"))PlayerPrefs.SetString(key+"_backup_corrupted_dump",backup);
            result=new Workshop().EnableCatalog();
        }
        PlayerPrefs.Save();
        return result;
    }
    public void ConfirmReplacement(){Blocked=false;}
    public void Store(Workshop state){
        if(Blocked||state==null)return;
        var json=JsonUtility.ToJson(state);
        if(json==valid)return;
        if(valid!=null)PlayerPrefs.SetString(key+"_backup",valid);
        PlayerPrefs.SetString(key,json);
        valid=json;
    }
}

public sealed class SaveSchedule
{
    float due;
    bool dirty;
    public void Mark(float now){due=now+2.5f;dirty=true;}
    public bool Take(float now,bool force=false){
        if(!force&&(!dirty||now<due))return false;
        dirty=false;
        return true;
    }
}

public partial class PCGame
{
    readonly SaveSlot careerSlot=new("career1"),sandboxSlot=new("free1");
    readonly SaveSchedule writes=new();
    string saveWarning;
    (int,int,int,int,int,int,int,int,int) lastAccount;
    (int,int,int,int,int,int,int,int,int) Account=>(career.balance,career.debt,career.done,career.day,career.startYear,career.job,career.workers,career.room,free.startYear);
    static bool Persistent=>Application.isPlaying&&!Application.isBatchMode;
    void Save(){
        if(!Persistent||career==null||free==null)return;
        writes.Mark(Time.unscaledTime);
        if(lastAccount!=Account)SaveNow();
    }
    void SaveNow()=>Flush(true);
    void Flush(bool force=false){
        if(!Persistent||career==null||free==null||progress==null||!writes.Take(Time.unscaledTime,force))return;
        vibration.Save();
        mix.Store();
        careerSlot.Store(career);
        sandboxSlot.Store(free);
        PlayerPrefs.SetInt("difficulty",(int)difficulty);
        progress.Record(career);progress.Save();
        PlayerPrefs.SetInt("theme",theme);PlayerPrefs.SetInt("lookPercent",sensitivity);
        PlayerPrefs.SetInt("fps",showFps?1:0);
        PlayerPrefs.Save();
        lastAccount=Account;
    }
    void OnApplicationQuit()=>SaveNow();
    void RecoveryNotice(){
        if(string.IsNullOrEmpty(saveWarning))return;
        Panel(0,0,W,H,0x040914,.83f).raycastTarget=true;
        float x=W/2-338,y=H/2-149;
        Card(x,y,676,298,dark);
        Txt("Восстановление сохранения",x+28,y+15,620,53,26,white,1);
        Txt(saveWarning,x+28,y+68,620,130,19,white);
        Btn("Понятно",x+358,y+217,290,56,()=>{saveWarning=null;Draw();},true);
    }
    void CheckSlots(){
        void Message(SaveSlot slot,string name){
            if(slot.Blocked)saveWarning+=name+" — обе копии повреждены. Исходные данные сохранены. Запись заблокирована до начала новой игры.\n";
            else if(slot.Recovered)saveWarning+=name+" — загружена последняя исправная резервная копия.\n";
        }
        Message(careerSlot,"Карьера");Message(sandboxSlot,"Песочница");
        lastAccount=Account;
    }
}
