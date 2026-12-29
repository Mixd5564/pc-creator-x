using System;
using UnityEngine;

public enum FanPreset { Balanced, Quiet, Performance, Manual }

[Serializable]
public struct FanCurve
{
    public FanPreset preset;
    public int low,mid,high;
    public int Speed(int point)=>preset switch {
        FanPreset.Quiet=>point==0?20:point==1?34:58,
        FanPreset.Performance=>point==0?48:point==1?81:100,
        FanPreset.Manual=>Mathf.Clamp(point==0?low:point==1?mid:high,15,100),
        _=>point==0?30:point==1?57:82
    };
    public float Duty(float t)=>t<65?Mathf.Lerp(Speed(0),Speed(1),(t-40)/25):Mathf.Lerp(Speed(1),Speed(2),(t-65)/20);
}

[Serializable]
public struct TuneProfile
{
    // Zero is stock even for JSON written before the power slider existed.
    public int cpuMHz,cpuMV,gpuMHz,gpuMV,memoryMHz,powerOffset;
    public int PowerLimit=>100+powerOffset;
    public static int CpuMax(Workshop w){
        var cpu=w.Selected(1);
        bool unlocked=cpu.id?.EndsWith("k",StringComparison.OrdinalIgnoreCase)==true||cpu.Pro;
        return (w.CurrentYear<=2012?250:350)+(unlocked?250:0);
    }
    public void Clamp(Workshop w){
        cpuMHz=Mathf.Clamp(cpuMHz,-200,CpuMax(w));
        gpuMHz=Mathf.Clamp(gpuMHz,-150,250);
        memoryMHz=Mathf.Clamp(memoryMHz,0,800);
        cpuMV=Mathf.Clamp(cpuMV,-150,150);
        gpuMV=Mathf.Clamp(gpuMV,-100,100);
        powerOffset=Mathf.Clamp(powerOffset,-30,20);
    }
}

public struct PcSample
{
    public int cpu,gpu,vrm,watts,rpm,noise,points,cpuMargin,gpuMargin;
    public bool Throttled=>cpu>95||gpu>91;
    public bool Unstable=>cpuMargin<0||gpuMargin<0;
    public bool Borderline=>Mathf.Min(cpuMargin,gpuMargin)<15||Throttled;
    public int Peak=>Mathf.Max(cpu,gpu);
}

public sealed partial class VirtualOS
{
    // Read the three percentage controls from pre-S4 saves once, including suspended jobs.
    [SerializeField] int cpuBoost,gpuBoost,voltage;
    public int siliconSeed,lastScore;
    public TuneProfile tune;
    public FanCurve fans;
    public bool tuneReset;
    [NonSerialized] public string stopCode;
    [NonSerialized] float biosTime;
    public bool Crashed=>page==OSPage.Crash;
    public void RestoreTune(Workshop w){
        if(cpuBoost==0&&gpuBoost==0&&voltage==0)return;
        tune=new TuneProfile{cpuMHz=cpuBoost*20,gpuMHz=gpuBoost*10,cpuMV=voltage*50,gpuMV=voltage*50};
        tune.Clamp(w);
        cpuBoost=gpuBoost=voltage=0;
    }
    public void ApplyTune(Workshop w,TuneProfile profile){
        if(page!=OSPage.Tune||Busy)return;
        profile.Clamp(w);
        tune=profile;tuneReset=false;InvalidateTest();
    }
    public void Configure(bool profile,FanCurve curve,bool flash){
        if(page!=OSPage.Bios)return;
        if(xmp!=profile||!fans.Equals(curve))InvalidateTest();
        xmp=profile;fans=curve;usbFirst=flash;
    }
    void InvalidateTest(){
        if(score>0)lastScore=score;
        score=0;overheated=false;
    }
    public static int Jedec(PartInfo ram)=>ram.ddr switch {2=>667,3=>1333,4=>2133,_=>4800};
    public static int MemoryClock(PartInfo ram,bool profile)=>profile?Mathf.Max(ram.mhz,ram.ddr switch {2=>800,3=>1600,4=>2666,_=>5200}):Jedec(ram);

    int Quality(string part){
        uint hash=unchecked((uint)siliconSeed+2166136261u);
        for(int i=0;i<part.Length;i++)hash=unchecked((hash^part[i])*16777619u);
        return (int)(hash%21);
    }
    public PcSample Measure(Workshop w,float load)=>Measure(w,load,tune,fans,xmp);
    public PcSample Measure(Workshop w,float load,TuneProfile p,FanCurve curve,bool profile){
        var cpu=w.Selected(1);
        var gpu=w.Selected(6);
        var cooler=w.Selected(5);
        bool aio=cooler.RadiatorSize!=0,box=cooler.modelKey=="air_box";
        float c=p.cpuMHz/(float)TuneProfile.CpuMax(w),g=p.gpuMHz/250f,m=p.memoryMHz/800f;
        float cpuPower=.18f*c+.0026f*p.cpuMV;
        float gpuPower=.15f*g+.045f*m+.0028f*p.gpuMV+.006f*p.powerOffset;
        float draw=w.Consumption()+cpu.tdp*cpuPower+gpu.tdp*gpuPower+(profile?4:0);
        // Drive the curve from the package demand before fan cooling, avoiding a feedback loop.
        float cpuHeat=(w.Hot?76:36)+(cpu.Pro?4:0)+(w.Hot?32:34)*load+
            (w.Catalog&&cpu.tdp>cooler.capacity?load*37:0)+(c*15+p.cpuMV*.13f)*(.23f+.77f*load);
        float gpuHeat=33+load*(gpu.Pro?44:38)+(g*8+m*2+p.gpuMV*.145f+p.powerOffset*.22f)*(.23f+.77f*load);
        float demand=Mathf.Max(cpuHeat,gpuHeat);
        float duty=w.Hot?100:curve.Duty(demand);
        float cooling=(duty-64)*.23f;
        var s=new PcSample{
            cpuMargin=85+Quality(cpu.id??cpu.name)+p.cpuMV-Mathf.RoundToInt(c*138),
            gpuMargin=65+Quality(gpu.id??gpu.name)+p.gpuMV-Mathf.RoundToInt(g*94+m*34),
            watts=Mathf.RoundToInt(draw*Mathf.Lerp(.22f,1,load)),
            rpm=Mathf.RoundToInt(duty*(box?25:aio?18:21)),
            cpu=Mathf.RoundToInt(cpuHeat-cooling+(box?4:aio?-4:cooler.Pro?-2:0)*load),
            gpu=Mathf.RoundToInt(gpuHeat-cooling*.72f),
            vrm=Mathf.RoundToInt(39+load*(26+cpuPower*18)-cooling*.8f),
            noise=Mathf.Clamp(Mathf.RoundToInt(19+duty*.22f+load*(5+5*(cpuPower+gpuPower))+(box?3:aio?0:1)),24,48)
        };
        if(w.Failed(Breakdown.OverheatCPU))s.cpu=w.Detective&&!Crashed&&page!=OSPage.Bios&&load==0?62:101;
        int stock=StockPoints(cpu,w.Selected(3),gpu,w.Dual);
        float gain=(profile?.08f:0)+.064f*c+.058f*g+.026f*m+.0014f*p.powerOffset;
        float throttle=Mathf.Max(0,Mathf.Max(s.cpu-95,s.gpu-91))*.032f;
        s.points=Mathf.RoundToInt(stock*(1+Mathf.Min(.22f,gain))*Mathf.Max(.55f,1-throttle));
        return s;
    }
    public static int StockPoints(PartInfo cpu,PartInfo ram,PartInfo gpu,bool dual)=>
        Mathf.RoundToInt((cpu.score+ram.score+gpu.score)*(dual?1.12f:1));
    public int Points(Workshop w)=>Measure(w,1).points;
    public int Rpm(Workshop w)=>Measure(w,Stress).rpm;
    public int CpuTemp(Workshop w,float load=0)=>Measure(w,load).cpu;
    public int GpuTemp(Workshop w,float load)=>Measure(w,load).gpu;
    public bool Glitch(Workshop w)=>operation==OSOperation.Benchmark&&progress>=.54f&&
        (Measure(w,1).gpuMargin<0||w.Failed(Breakdown.FaultyGPU));
    bool Crash(Workshop w,string code,bool profile=false){
        if(w.job>=0&&!w.localPC&&!w.Broken)w.tuningCrash=true;
        stopCode=code;overheated=code=="THERMAL_SHUTDOWN";
        postPassed=false;score=0;page=OSPage.Crash;progress=0;
        operation=OSOperation.Reboot;
        if(profile){
            // Persist recovery before the dump, even when the game is closed mid-reboot.
            tune=default;tuneReset=true;
        }else w.Observe();
        return true;
    }
    public bool Reboot(Workshop w){
        if(!Crashed)return false;
        Power(w);return true;
    }
    public bool TimedBios(Workshop w)=>page==OSPage.Bios&&w.Failed(Breakdown.OverheatCPU);
}
