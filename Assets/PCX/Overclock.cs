using System;
using UnityEngine;

public sealed partial class VirtualOS
{
    public int cpuBoost,gpuBoost,voltage;
    [NonSerialized] public string stopCode;
    [NonSerialized] float biosTime;
    public bool Crashed=>page==OSPage.Crash;
    public static bool Risk(int cpu,int gpu,int volts)=>Mathf.Max(cpu,gpu)>15+volts*5;
    public bool Unstable=>Risk(cpuBoost,gpuBoost,voltage);
    public bool Glitch(Workshop w)=>operation==OSOperation.Benchmark&&progress>=.54f&&
        (Unstable||w.Failed(Breakdown.FaultyGPU));
    public void Tune(int cpu,int gpu,int volts){
        if((page!=OSPage.Tune&&page!=OSPage.Bios)||Busy)return;
        cpuBoost=Mathf.Clamp(cpu,0,25);gpuBoost=Mathf.Clamp(gpu,0,25);
        voltage=Mathf.Clamp(volts,-2,2);
        score=0;overheated=false;
    }
    bool Crash(Workshop w,string code){
        stopCode=code;overheated=code=="THERMAL_SHUTDOWN";
        postPassed=false;score=0;page=OSPage.Crash;progress=0;
        operation=OSOperation.Reboot;
        if(code!="CLOCK_WATCHDOG_TIMEOUT")w.Observe();
        // Persist a safe profile even if the player leaves during the dump.
        cpuBoost=gpuBoost=voltage=0;
        return true;
    }
    public bool Reboot(Workshop w){
        if(!Crashed)return false;
        Power(w);return true;
    }
    public bool TimedBios(Workshop w)=>page==OSPage.Bios&&w.Failed(Breakdown.OverheatCPU);
    public int CpuTemp(Workshop w,float load=0)=>w.Failed(Breakdown.OverheatCPU)?101:
        Mathf.RoundToInt((w.Hot?76:36)+(w.choice[1]?4:0)+load*(w.Hot?32:34)+
            (w.Catalog&&w.Selected(1).tdp>w.Selected(5).capacity?load*35:0)+
            cpuBoost*(.18f+.42f*load)+voltage*3);
    public int GpuTemp(Workshop w,float load)=>Mathf.RoundToInt(33+load*(w.choice[6]?44:35)+
        gpuBoost*(.15f+.4f*load)+voltage*2);
}
