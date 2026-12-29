using System;
using UnityEngine;

public enum RGBMode { Cyan, Orange, Purple, White, Rainbow, Off, Blue, Red, Emerald }

public enum OSPage { Off, Post, Bios, NoBoot, Desktop, Setup, Shield, Bench, Properties, Trash, Personalize, Tune, Crash, Mail, Business, Store, Market, RGB }
public enum OSOperation { Idle, Install, Program, Scan, Benchmark, Reboot }

[Serializable]
public sealed partial class VirtualOS
{
    public static readonly string[] Programs={"Браузер","Офис","Драйвер GPU","Антивирус","Видеоредактор"};
    public static readonly string[] Threats={"Троян   /   Dropper","Майнер   /   CoinTask","Рекламный модуль   /   AdPush"};
    [NonSerialized] public bool personal;
    public bool initialized,installed,postPassed,xmp,usb,usbFirst,scanned,infected,overheated;
    public int apps,score,wallpaper;
    public bool emptied,cleanupPassed;
    public bool VerifyCleanup(){
        if(!AllConnected||!postPassed||page!=OSPage.Trash||Busy||JunkMB!=0)return false;
        cleanupPassed=true;return true;
    }
    public static readonly int[] JunkSizes={48,116,24};
    public int JunkMB=>emptied?0:JunkSizes[0]+JunkSizes[1]+JunkSizes[2];
    public bool EmptyTrash(){
        if(page!=OSPage.Trash||Busy||emptied)return false;
        emptied=true;
        return true;
    }
    public bool SetWallpaper(int id){
        if(page!=OSPage.Personalize||id<0||id>3)return false;
        wallpaper=id;
        return true;
    }
    public RGBMode rgbMode;
    public RgbEffect effect;
    public int dimming;
    public RgbZone Zone{
        get=>new(){color=rgbMode,effect=effect,dimming=dimming};
        set{rgbMode=value.color;effect=value.effect;dimming=value.dimming;}
    }
    public void CycleRGB(){
        rgbMode=rgbMode==RGBMode.Emerald?RGBMode.Cyan:rgbMode+1;
        effect=RgbEffect.Static;
        if(dimming==100)dimming=0;
    }
    public static Color LightColor(RGBMode mode,float seconds)=>mode switch {
        RGBMode.Cyan=>new Color(.02f,.76f,1),
        RGBMode.Orange=>new Color(1,.21f,.01f),
        RGBMode.Purple=>new Color(.65f,.012f,1),
        RGBMode.Blue=>new Color(.008f,.12f,1),
        RGBMode.Red=>new Color(1,.012f,.026f),
        RGBMode.Emerald=>new Color(.01f,1,.29f),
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
    public bool Starting=>page==OSPage.Post&&postPassed;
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
        Shutdown();postPassed=false;score=0;overheated=false;diskError=relayTrip=false;stopCode=fault=null;
    }
    public bool Power(Workshop w){
        Shutdown();
        RestoreTune(w);
        biosTime=0;diskError=relayTrip=false;stopCode=null;
        if(!Connected(0)){postPassed=false;fault="AC DISCONNECTED";return false;}
        fault=w.PostFault();
        if(fault is "NO POWER" or "MEM_ERR" or "VGA_ERR" or "VRM_ERR")w.Observe();
        diskError=w.HasFault(FaultType.DeadStorage);
        if(diskError||w.Detective&&w.Failed(Breakdown.FaultyGPU))w.Observe();
        if(fault=="NO POWER"){postPassed=false;return false;}
        postPassed=fault=="";
        page=OSPage.Post;
        return postPassed;
    }
    public bool Bios(){
        if(!Powered||Busy||!postPassed)return false;
        biosTime=0;progress=0;page=OSPage.Bios;
        return true;
    }
    public void SetXmp(bool enabled){
        if(page!=OSPage.Bios||xmp==enabled)return;
        xmp=enabled;InvalidateTest();
    }
    public bool Boot(){
        if(!postPassed||Busy||(page!=OSPage.Post&&page!=OSPage.Bios))return false;
        progress=0;page=!diskError&&installed&&!(usbFirst&&usb)?OSPage.Desktop:OSPage.NoBoot;
        return true;
    }
    public bool Open(OSPage app){
        if(app>=OSPage.Mail&&app<=OSPage.Market&&!personal)return false;
        if(!installed||!Powered||!postPassed||Busy||page<OSPage.Desktop||app<OSPage.Desktop||app==OSPage.Crash)return false;
        page=app;progress=0;
        return true;
    }
    public bool Start(OSOperation task,int index=0){
        if(!postPassed||Busy)return false;
        switch(task){
            case OSOperation.Install:
                if(diskError||page!=OSPage.NoBoot||!usb)return false;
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
                InvalidateTest();
                break;
            default:return false;
        }
        progress=0;operation=task;
        return true;
    }
    public void StopTest(){
        if(operation!=OSOperation.Benchmark)return;
        operation=OSOperation.Idle;progress=0;score=0;
    }
    public bool CleanThreats(){
        if(page!=OSPage.Shield||Busy||!scanned||!infected)return false;
        infected=false;
        return true;
    }
    public int Fps(Workshop w,float t)=>Mathf.RoundToInt(Points(w)/78f*(.93f+.10f*Mathf.Sin(21*t)+.06f*Mathf.Cos(39*t))*
        (CpuTemp(w,t)>=95?.5f:1));

    public bool Advance(Workshop w,float seconds){
        if(Starting){
            progress=Mathf.Clamp01(progress+seconds/1.3f);
            return progress>=1&&Boot();
        }
        if(TimedBios(w)){
            biosTime+=seconds;
            return biosTime>=1.15f&&Crash(w,w.Detective?"CLOCK_WATCHDOG_TIMEOUT":"THERMAL_SHUTDOWN");
        }
        if(!Busy)return false;
        if(Crashed){
            progress=Mathf.Clamp01(progress+seconds/2.5f);
            return progress>=1&&Reboot(w);
        }
        float duration=operation==OSOperation.Program?1.25f:operation==OSOperation.Scan?2:3;
        if(operation==OSOperation.Install||operation==OSOperation.Program)seconds*=w.InstallSpeed;
        progress=Mathf.Clamp01(progress+seconds/duration);
        if(operation==OSOperation.Benchmark){
            var sample=Measure(w,Stress);
            bool weak=w.HasFault(FaultType.WeakPSU);
            if(weak&&progress>=.065f||sample.watts>w.SupplyWatts){
                relayTrip=true;Shutdown();postPassed=false;score=0;if(weak)w.Observe();return true;
            }
            if(w.Failed(Breakdown.FaultyGPU)&&progress>=.72f)return Crash(w,"VIDEO_TDR_FAILURE");
            if(w.Failed(Breakdown.OverheatCPU)){
                if(progress>=.26f)return Crash(w,w.Detective?"CLOCK_WATCHDOG_TIMEOUT":"THERMAL_SHUTDOWN");
            }else if(progress>=.72f&&sample.Unstable){
                return Crash(w,sample.cpuMargin<0?"WHEA_UNCORRECTABLE_ERROR":"VIDEO_TDR_FAILURE",true);
            }else if(!sample.Unstable&&(sample.cpu>=105||w.Hot&&sample.cpu>95||sample.gpu>=100)){
                var stock=Measure(w,1,default,fans,xmp);
                bool causedByTune=!w.Hot&&stock.cpu<105&&stock.gpu<100;
                return Crash(w,"THERMAL_SHUTDOWN",causedByTune);
            }
        }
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
                score=lastScore=Points(w);
                if(!w.localPC)w.RecordBench(score);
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
    public bool Cleanup=>job==6;
    public bool Service=>job==2||job==3||Cleanup;
    public int TargetFor(int id)=>!Premium?0:Catalog&&(id==0||id==4)?2000+EraIndex*1050:id==0?7000:id==4?6600:0;
    public int targetScore=>localPC?0:Tuning?tuningTarget:TargetFor(job);
    public bool PassedBench=>Tuning?TuningPassed:!os.overheated&&(Repair||resale?os.score>0:os.score>=targetScore);
    public bool CanDeliver=>!resale&&CheckedPC;
    public void RestoreOS(){
        if(job<0)return;
        if(os!=null&&os.initialized){os.RestoreTune(this);return;}
        os=VirtualOS.ForJob(job,step);
        if(job==4)choice[7]=true;
    }
    public string PostFault(){
        if(Working||(localPC?Personal.missing:missing)!=0)return "CASE OPEN";
        if(Failed(Breakdown.DeadPSU))return "NO POWER";
        if(VideoBlocked)return "VGA_ERR";
        if(HasFault(FaultType.BlownVRM))return "VRM_ERR";
        if(Failed(Breakdown.FaultyRAM))return "MEM_ERR";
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
        if(Catalog){
            if(Selected(0).ddr!=Selected(3).ddr)return "DDR";
            if(!Selected(0).m2&&Selected(4).m2)return "M.2";
            if(Selected(7).wattage<RequiredWatts())return "PSU OVERLOAD";
        }
        if(Selected(7).wattage<Selected(6).minPsu)return "PSU OVERLOAD";
        if(Hardware&&!Ready)return "CASE OPEN";
        return "";
    }
    public string PostReason=>PostFault() switch {
        "MEM_ERR"=>"DIMM "+(badStick==0?"A2":"B2")+"   /   Memory test failed",
        "NO MB"=>"Установите материнскую плату",
        "NO CPU"=>"Установите процессор",
        "CPU SOCKET"=>"Сокет процессора не подходит к плате",
        "NO RAM"=>"Установите оперативную память",
        "DDR"=>"Память не подходит к плате",
        "M.2"=>"На плате нет слота M.2",
        "NO SSD"=>"Подключите накопитель",
        "CPU FAN"=>"Установите кулер процессора",
        "NO VIDEO"=>"Установите видеокарту",
        "NO PSU"=>"Установите блок питания",
        "POWER CABLE"=>"Проверьте кабели питания",
        "PSU OVERLOAD"=>"Требуется БП от "+(Catalog?RequiredWatts():Selected(6).minPsu)+" Вт",
        "CASE OPEN"=>"Завершите сборку и установите стекло",
        _=>"Оборудование готово к загрузке"
    };
}

