using UnityEngine;

public sealed partial class VirtualOS
{
    [System.NonSerialized] public bool diskError,relayTrip;
    public bool NoVideo=>!Powered||!Signal||page==OSPage.Post&&fault is "MEM_ERR" or "VGA_ERR" or "VRM_ERR";
    public string Code=>!Powered?"--":fault switch {
        "MEM_ERR"=>"C5","VGA_ERR"=>"d6","VRM_ERR"=>"00",_=>diskError?"A2":postPassed?"AA":"--"
    };
    public string DebugLed=>Code switch {"C5"=>"DRAM","d6"=>"VGA","00"=>"CPU","A2"=>"BOOT",_=>""};
    public PostTone Beeps=>Code switch {
        "C5"=>PostTone.ThreeShort,"d6"=>PostTone.LongTwoShort,
        "AA" or "A2"=>PostTone.Short,_=>PostTone.Silent
    };
    public float Stress=>operation==OSOperation.Benchmark?Mathf.Clamp01(progress*5):0;
    public int DrawWatts(Workshop w)=>Powered?Measure(w,Stress).watts:0;
    public int Sensor(Workshop w,int slot){
        if(slot==7&&relayTrip)return 89;
        if(!Powered||!w.Fitted(slot))return 24;
        float load=Stress;
        if(w.HasFault(FaultType.BlownVRM))return slot==0?109:26;
        return slot switch {
            0=>w.HasFault(FaultType.ThermalOverheat)?load>0||Crashed?96:54:Measure(w,load).vrm,
            1 or 2 or 5=>CpuTemp(w,load),
            3=>Mathf.RoundToInt(34+load*11+(xmp?4:0)),
            4=>w.HasFault(FaultType.DeadStorage)?25:Mathf.RoundToInt(37+load*12),
            6=>GpuTemp(w,load),
            7=>w.HasFault(FaultType.WeakPSU)&&load>0?89:Mathf.RoundToInt(38+load*17),
            _=>29
        };
    }
}

public partial class Workshop
{
    public string DiagnosticReadout{
        get{
            if(Real)return "Выберите узел для обслуживания";
            string reading=os.relayTrip?"Питание отключено под нагрузкой":
                os.Crashed?os.stopCode:os.Code=="--"?Complaint:
                os.diskError?"A2  ·  BOOT  /  DISK READ ERROR":
                os.DebugLed!=""?"Код "+os.Code+"  ·  "+os.DebugLed:
                os.stopCode??"POST  ·  "+os.Code;
            if(Manual||!diagnosed)return reading;
            return (HasFault(FaultType.ThermalOverheat)?"Очаг 101 °C":os.relayTrip?"Очаг 89 °C":os.Code=="--"?"Нет питания":reading)+
                "  ·  Проверьте "+Components[Suspect];
        }
    }
}
