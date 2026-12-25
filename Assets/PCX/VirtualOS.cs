using System;
using UnityEngine;

public enum RGBMode { Cyan, Orange, Purple, White, Rainbow, Off }

public enum OSPage { Off, Post, Bios, NoBoot, Desktop, Setup, Shield, Bench, Properties, Trash }
public enum OSOperation { Idle, Install, Program, Scan, Benchmark }

[Serializable]
public sealed class VirtualOS
{
    public static readonly string[] Programs={"Браузер","Офис","Драйвер GPU","Антивирус","Видеоредактор"};
    public static readonly string[] Threats={"Троян   /   Dropper","Майнер   /   CoinTask","Рекламный модуль   /   AdPush"};
    public bool initialized,installed,postPassed,xmp,usb,usbFirst,scanned,infected,overheated;
    public int apps,score;
    public RGBMode rgbMode;
    public void CycleRGB()=>rgbMode=rgbMode==RGBMode.Off?RGBMode.Cyan:rgbMode+1;
    public static Color LightColor(RGBMode mode,float seconds)=>mode switch {
        RGBMode.Cyan=>new Color(.02f,.76f,1),
        RGBMode.Orange=>new Color(1,.21f,.01f),
        RGBMode.Purple=>new Color(.48f,.05f,1),
        RGBMode.White=>Color.white,
        RGBMode.Rainbow=>Color.HSVToRGB(Mathf.Repeat(seconds*.12f,1),.92f,1),
        _=>Color.black
    };
    // The disk survives saves. Power and incomplete operations do not.
    [NonSerialized] public OSPage page;
    [NonSerialized] public OSOperation operation;
    [NonSerialized] public float progress;
    [NonSerialized] public string fault;
    [NonSerialized] int program;
    public int Installing=>operation==OSOperation.Program?program:-1;
    public bool Powered=>page!=OSPage.Off;
    public bool Busy=>operation!=OSOperation.Idle;
    public bool Has(int index)=>(apps&(1<<index))!=0;
    public int RequiredCount=>(Has(0)?1:0)+(Has(1)?1:0)+(Has(2)?1:0);
    public bool Clean=>scanned&&!infected;

    public static VirtualOS ForJob(int job,int oldStep){
        var disk=new VirtualOS{initialized=true,installed=job!=0,usbFirst=job==0};
        if(job==2)disk.apps=(1<<Mathf.Clamp(oldStep,0,3))-1;
        if(job==3){
            disk.infected=oldStep<4;
            disk.scanned=oldStep>0;
            disk.apps=1<<3;
        }
        return disk;
    }
    public void Shutdown(){
        page=OSPage.Off;operation=OSOperation.Idle;progress=0;
    }
    public void HardwareChanged(){
        Shutdown();postPassed=false;score=0;overheated=false;
    }
    public bool Power(Workshop w){
        Shutdown();
        fault=w.PostFault();
        postPassed=fault=="";
        page=OSPage.Post;
        return postPassed;
    }
    public bool Bios(){
        if(!Powered||Busy||!postPassed)return false;
        page=OSPage.Bios;
        return true;
    }
    public void SetXmp(bool enabled){
        if(page!=OSPage.Bios||xmp==enabled)return;
        xmp=enabled;score=0;overheated=false;
    }
    public bool Boot(){
        if(!postPassed||Busy||(page!=OSPage.Post&&page!=OSPage.Bios))return false;
        page=installed&&!(usbFirst&&usb)?OSPage.Desktop:OSPage.NoBoot;
        return true;
    }
    public bool Open(OSPage app){
        if(!installed||!Powered||!postPassed||Busy||page<OSPage.Desktop||app<OSPage.Desktop)return false;
        page=app;progress=0;
        return true;
    }
    public bool Start(OSOperation task,int index=0){
        if(!postPassed||Busy)return false;
        switch(task){
            case OSOperation.Install:
                if(page!=OSPage.NoBoot||!usb)return false;
                break;
            case OSOperation.Program:
                if(page!=OSPage.Setup||index<0||index>=Programs.Length||Has(index))return false;
                program=index;
                break;
            case OSOperation.Scan:
                if(page!=OSPage.Shield)return false;
                break;
            case OSOperation.Benchmark:
                if(page!=OSPage.Bench)return false;
                score=0;overheated=false;
                break;
            default:return false;
        }
        progress=0;operation=task;
        return true;
    }
    public bool CleanThreats(){
        if(page!=OSPage.Shield||Busy||!scanned||!infected)return false;
        infected=false;
        return true;
    }
    public int CpuTemp(Workshop w,float load=0)=>Mathf.RoundToInt((w.Hot?76:36)+(w.choice[1]?4:0)+load*(w.Hot?32:34));
    public int GpuTemp(Workshop w,float load)=>Mathf.RoundToInt(33+load*(w.choice[6]?44:35));
    public int Rpm(Workshop w)=>w.Hot?2180:w.choice[5]?1120:1360;
    public int Points(Workshop w)=>w.Selected(1).score+w.Selected(6).score+
        Mathf.RoundToInt(w.Selected(3).score*(xmp?1.15f:1));
    public int Fps(Workshop w,float t)=>Mathf.RoundToInt(Points(w)/78f*(.93f+.10f*Mathf.Sin(21*t)+.06f*Mathf.Cos(39*t))*
        (CpuTemp(w,t)>=95?.5f:1));

    public bool Advance(Workshop w,float seconds){
        if(!Busy)return false;
        float duration=operation==OSOperation.Program?1.25f:operation==OSOperation.Scan?2:3;
        progress=Mathf.Clamp01(progress+seconds/duration);
        if(progress<1)return false;
        var completed=operation;
        operation=OSOperation.Idle;
        switch(completed){
            case OSOperation.Install:
                installed=true;usbFirst=false;
                if(Power(w))Boot();
                break;
            case OSOperation.Program:apps|=1<<program;break;
            case OSOperation.Scan:scanned=true;break;
            case OSOperation.Benchmark:
                overheated=CpuTemp(w,1)>=100;
                score=overheated?0:Points(w);
                break;
        }
        return true;
    }
    public string TaskName=>operation switch {
        OSOperation.Install=>"Установка WinOS",
        OSOperation.Scan=>"Сканирование системы",
        OSOperation.Program=>"Установка • "+Programs[program],
        OSOperation.Benchmark=>"Bench3D",
        _=>""
    };
}

public partial class Workshop
{
    public VirtualOS os;
    public bool Service=>job==2||job==3;
    public int TargetFor(int id)=>!Premium?0:id==0?7000:id==4?6600:0;
    public int targetScore=>TargetFor(job);
    public bool PassedBench=>targetScore==0||(!os.overheated&&os.score>=targetScore);
    public bool CanDeliver=>job>=0&&!sandbox&&Ready&&(Cleaning||os.postPassed&&os.installed&&
        PassedBench&&PostFault()==""&&!os.Busy);
    public void RestoreOS(){
        if(job<0||os!=null&&os.initialized)return;
        os=VirtualOS.ForJob(job,step);
        if(job==4)choice[7]=true;
    }
    public string PostFault(){
        if(job==0){
            if(step<1)return "NO MB";
            if(step<2)return "NO CPU";
            if(Selected(0).socket!=Selected(1).socket)return "CPU SOCKET";
            if(step<4)return "NO RAM";
            if(step<5)return "NO SSD";
            if(step<6)return "CPU FAN";
            if(step<7)return "NO VIDEO";
            if(step<8)return "NO PSU";
            if(step<9||removing||Wiring)return "POWER CABLE";
        }
        if(job==4){
            if(step==0)return "NO VIDEO";
            if(Wiring||action==AssemblyAction.Tighten||removing)return "POWER CABLE";
        }
        if(Selected(7).wattage<Selected(6).minPsu)return "PSU OVERLOAD";
        if(Hardware&&!Ready)return "CASE OPEN";
        return "";
    }
    public string PostReason=>PostFault() switch {
        "NO MB"=>"Установите материнскую плату",
        "NO CPU"=>"Установите процессор",
        "CPU SOCKET"=>"Сокет процессора не подходит к плате",
        "NO RAM"=>"Установите оперативную память",
        "NO SSD"=>"Подключите накопитель M.2",
        "CPU FAN"=>"Установите кулер процессора",
        "NO VIDEO"=>"Установите видеокарту",
        "NO PSU"=>"Установите блок питания",
        "POWER CABLE"=>"Проверьте кабели питания",
        "PSU OVERLOAD"=>"Требуется БП от "+Selected(6).minPsu+" Вт",
        "CASE OPEN"=>"Завершите сборку и установите стекло",
        _=>"Оборудование готово к загрузке"
    };
}

