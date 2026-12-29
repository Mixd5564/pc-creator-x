using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using A=UnityEngine.TextAnchor;

public sealed partial class SaveSlot
{
    const string Prefix="PCX1:",GameId="com.pccreatormobile.pccreatorx/career";
    public const int Limit=512*1024;
    [Serializable] sealed class Backup { public string game,data,checksum; }
    static string Digest(string data){
        using var sha=SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(GameId+"\n"+data)));
    }

    // Only the transfer format is strict. Older local checkpoints keep their migration path.
    static bool ValidCareer(Workshop w){
        if(w==null||w.sandbox||!w.Catalog||w.choice?.Length!=9||w.installed?.Length!=9||
           (uint)w.difficulty>2||(uint)w.action>(uint)AssemblyAction.LockRam||
           (uint)w.breakdown>3||(uint)w.faultType>6||(uint)w.cableColor>=Workshop.Sleeves.Length||
           w.startYear<Workshop.FirstYear||w.startYear>Workshop.LastStartYear||w.debt<0||
           w.Wiring&&(uint)w.wire>=Workshop.Leads.Length||
           w.Screwing&&w.fastenerPart!=Workshop.Glass&&(uint)w.fastenerPart>=8||
           !float.IsFinite(w.paste)||!float.IsFinite(w.energySeconds)||
           w.workers<0||w.workers>w.room||w.day<1||w.day>10000000||w.done<0||w.done>10000000||
           w.job< -1||w.job>=Workshop.Jobs.Length||(uint)w.room>=Workshop.Rooms.Length||
           w.step<0||w.step>9||w.job>=0&&w.step>w.Steps||w.job>=0&&w.os==null||
           w.personalRig?.parts?.Length!=9||w.personalRig.stock?.Length!=18||
           w.personalRig.installed?.Length!=9||w.personalRig.shelf==null||
           w.personalRig.disk?.initialized!=true||w.layout?.items?.Length!=8||
           w.layout.boxes?.Length!=PartBox.Limit||w.layout.loose?.Length!=LoosePart.Limit||
           w.layout.additional?.Length!=6||w.layout.pro?.Length!=3||w.layout.copies==null)return false;
        bool Slot(int id,string part)=>string.IsNullOrEmpty(part)||PartCatalog.Find(part)?.Index==id;
        bool Disk(VirtualOS os)=>os==null||(uint)os.wallpaper<=3&&(uint)os.rgbMode<=8&&(uint)os.effect<=3;
        if(!Disk(w.os)||!Disk(w.personalRig.disk)||!Slot(9,w.caseId))return false;
        for(int i=0;i<9;i++)
            if(!Slot(i,w.installed[i])||!Slot(i,w.personalRig.installed[i])||
               LoosePart.Supported(i)&&string.IsNullOrEmpty(w.personalRig.installed[i]))return false;
        foreach(var id in w.personalRig.shelf)if(PartCatalog.Find(id)==null)return false;
        foreach(var b in w.layout.boxes)if(b.packed&&(!LoosePart.Supported(b.slot)||!Slot(b.slot,b.partId)))return false;
        foreach(var p in w.layout.loose)if(p.exists&&(!LoosePart.Supported(p.slot)||!Slot(p.slot,p.partId)))return false;
        return true;
    }
    public static string Export(Workshop current){
        if(current==null||current.sandbox||!TryRead(JsonUtility.ToJson(current),out var normalized))
            return null;
        if(normalized.Personal.installed?.Length!=9)normalized.Personal.InitCatalog(true);
        if(!ValidCareer(normalized))return null;
        string raw=JsonUtility.ToJson(normalized);
        string json=JsonUtility.ToJson(new Backup{game=GameId,data=raw,checksum=Digest(raw)});
        string code=Prefix+Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        return code.Length<=Limit?code:null;
    }

    static bool Decode(string code,out Workshop next){
        next=null;
        if(string.IsNullOrEmpty(code)||code.Length>Limit||!code.StartsWith(Prefix,StringComparison.Ordinal))return false;
        try{
            var data=Convert.FromBase64String(code.Substring(Prefix.Length));
            if(code!=Prefix+Convert.ToBase64String(data))return false;
            string json=new UTF8Encoding(false,true).GetString(data);
            if(!json.StartsWith("{",StringComparison.Ordinal)||!json.EndsWith("}",StringComparison.Ordinal))return false;
            var backup=JsonUtility.FromJson<Backup>(json);
            if(backup?.game!=GameId||string.IsNullOrEmpty(backup.data)||JsonUtility.ToJson(backup)!=json||
               backup.checksum!=Digest(backup.data))return false;
            var w=JsonUtility.FromJson<Workshop>(backup.data);
            if(!ValidCareer(w)||JsonUtility.ToJson(w)!=backup.data)return false;
            return TryRead(backup.data,out next)&&ValidCareer(next);
        }catch(Exception){return false;}
    }
    public bool Import(string code,Workshop current,out Workshop restored){
        restored=null;
        if(!Decode(code,out var next))return false;
        string old=PlayerPrefs.GetString(key,"");
        string before=Blocked?old:JsonUtility.ToJson(current);
        string after=JsonUtility.ToJson(next);
        try{
            // Flush the rollback point before changing the live slot.
            if(!Blocked){PlayerPrefs.SetString(key+"_backup",before);PlayerPrefs.Save();}
            PlayerPrefs.SetString(key,after);PlayerPrefs.Save();
        }catch(PlayerPrefsException){
            if(old.Length==0)PlayerPrefs.DeleteKey(key);else PlayerPrefs.SetString(key,old);
            return false;
        }
        valid=after;Blocked=Recovered=false;restored=next;
        return true;
    }
}

public partial class PCGame
{
    bool importOpen;
    void BackupNotice(string message){
        var toast=Card((L+R)/2-350,Y+16,700,62,dark,.99f,14,blue);
        Txt(message,14,0,672,62,19,white,1,A.MiddleCenter,toast.transform);
        Destroy(toast.gameObject,3);
    }
    void ExportBackup(){
        string code=careerSlot.Blocked?null:SaveSlot.Export(career);
        if(code==null){BackupNotice("Не удалось проверить сохранение карьеры.");return;}
        GUIUtility.systemCopyBuffer=code;
        try{
            File.WriteAllText(Path.Combine(Application.persistentDataPath,"pcx_save_backup.txt"),code,new UTF8Encoding(false));
            BackupNotice("Карьера скопирована в буфер и в файл pcx_save_backup.txt");
        }catch(Exception){BackupNotice("Карьера в буфере обмена. Записать файл не удалось.");}
    }
    void ImportDialog(){
        Panel(0,0,W,H,0x040914,.83f).raycastTarget=true;
        float x=(L+R)/2-412,y=Y+142;
        CardFrame(x,y,824,436);
        Txt("Импорт сейва",x+30,y+18,752,63,29,white,2);
        Txt("Текущая карьера останется в резервной копии. Песочница сохранится.",x+30,y+82,760,50,20,muted);
        var field=Card(x+30,y+145,764,73,ink,1,12,blue);
        field.name="Код карьеры";field.raycastTarget=true;
        var text=Txt("",15,0,734,73,19,white,0,A.MiddleLeft,field.transform);
        text.resizeTextForBestFit=false;text.supportRichText=false;
        var input=field.gameObject.AddComponent<InputField>();
        input.targetGraphic=field;input.textComponent=text;
        input.placeholder=Txt("PCX1:…",15,0,734,73,20,muted,0,A.MiddleLeft,field.transform);
        input.characterLimit=SaveSlot.Limit+1;
        input.customCaretColor=true;input.caretColor=C(blue);
        var status=Txt("",x+365,y+233,423,65,18,danger,1);
        Btn("Вставить из буфера",x+30,y+237,310,59,()=>{
            var code=GUIUtility.systemCopyBuffer?.Trim();
            input.text=code?.Length<=SaveSlot.Limit?code:"";
            status.text=string.IsNullOrEmpty(input.text)?"В буфере нет подходящего кода.":"";
        },false,true,20);
        Btn("Отмена",x+30,y+336,365,68,()=>{importOpen=false;Draw();});
        Btn("Загрузить карьеру",x+413,y+336,381,68,()=>{
            if(!careerSlot.Import(input.text.Trim(),career,out var restored)){
                status.text="Код не принят. Карьера не изменена.";return;
            }
            importOpen=false;career=restored;
            difficulty=career.difficulty;free.SetDifficulty(difficulty);
            progress.Record(career);
            home=game=null;
            Go(Page.Menu);
            BackupNotice("Карьера восстановлена. Предыдущий сейв сохранён.");
        },true);
    }
}
