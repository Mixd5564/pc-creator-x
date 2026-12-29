using System;
using UnityEngine;

public partial class Workshop
{
    public bool Tuning=>job is 8 or 9;
    [SerializeField] int tuningTarget;
    public int NoiseLimit=>34-(int)difficulty;
    public int HeatLimit(int id)=>(id==8?88:80)-(int)difficulty;
    public int GoalFor(int id,int stock)=>id==9?stock:Percent(stock,111+(int)difficulty);
    public int MailTarget(int id)=>GoalFor(id,VirtualOS.StockPoints(Default(1,false),Default(3,false),Default(6,false),true));
    public bool TuningPassed{
        get{
            if(!VipRgb||os.score<tuningTarget||os.score==0||os.overheated||os.relayTrip||os.Crashed)return false;
            var s=os.Measure(this,1);
            return !s.Unstable&&s.Peak<=HeatLimit(job)&&(job!=9||s.noise<=NoiseLimit);
        }
    }
    public void TuningChecklist(Action<string,bool> row,float? displayProgress=null){
        bool live=os.operation==OSOperation.Benchmark;
        float progress=displayProgress??os.progress;
        var s=os.Measure(this,live?UnityEngine.Mathf.Clamp01(progress*5):1);
        bool ran=os.score>0;
        int points=live?UnityEngine.Mathf.RoundToInt(s.points*progress):os.score;
        row("Bench3D  "+points+" / "+targetScore,ran&&os.score>=targetScore);
        row("Нагрев  "+(ran||live?s.Peak.ToString():"—")+" / ≤ "+HeatLimit(job)+" °C",ran&&s.Peak<=HeatLimit(job));
        if(job==9)row("Шум  "+(ran||live?s.noise.ToString():"—")+" / ≤ "+NoiseLimit+" дБА",ran&&s.noise<=NoiseLimit);
        if(Vip)row("RGB • "+VipTint+" / Статика",VipRgb);
        else row("Без BSOD и сбоев",ran&&!os.Crashed&&!os.relayTrip&&!s.Unstable);
    }
    public PartInfo BetterCooler{
        get{
            if(!Catalog)return null;
            var high=Default(5,true);
            return high.Pro&&high.RadiatorSize<=Default(9,false).radiator?high:null;
        }
    }
    public bool ImproveCooling(){
        var cooler=BetterCooler;
        if(job!=9||cooler==null||spent!=0||missing!=0||os.Busy||cooler.price>balance||cooler.price>Budget(9))return false;
        os.HardwareChanged();checkedForTransport=false;clientTray|=1<<5;
        installed[5]=cooler.id;choice[5]=true;spent=cooler.price;balance-=spent;
        return true;
    }
    // Freeze the quote when accepting a job. Installing a different board must not raise the budget.
    [SerializeField] int quotedParts,quotedWork,extraParts;
    [SerializeField] bool repairMistake;
    bool Contract=>Catalog&&!legacyOrder&&!sandbox&&!resale;
    public int PartsEstimate(int id){
        if(id==job&&quotedWork>0)return quotedParts;
        if(id==7){
            int slot=FaultSlot(Detective?Fault:NextCase);
            return slot==5?Consumable(2):Default(slot,slot==7).price;
        }
        if(id==9)return BetterCooler?.price??0;
        if(id==4)return Default(6,Premium).price;
        if(id==5)return (Repair?breakdown:NextFault) switch {
            Breakdown.DeadPSU=>Default(7,true).price,
            Breakdown.FaultyRAM=>Default(3,false).price,
            Breakdown.FaultyGPU=>Default(6,false).price,
            _=>Consumable(2)
        };
        if(id!=0)return 0;
        var board=Default(0,false);
        int cpu=int.MaxValue;
        foreach(var part in PartCatalog.All)
            if(part.Index==1&&part.year==CurrentYear&&part.socket==board.socket)cpu=Math.Min(cpu,part.price);
        return board.price+cpu+Default(3,Premium).price+Default(4,false).price+Default(5,false).price+
            Default(6,Premium).price+Default(7,Premium).price+Default(9,false).price+Consumable(2)+Consumable(8);
    }
    // Mail never discloses the internal quote, including after acceptance.
    public int Budget(int id){
        if(id!=7)return Percent(PartsEstimate(id),106);
        int ceiling=0;
        foreach(var part in PartCatalog.All)
            if(part.year==CurrentYear&&part.Index is 0 or 3 or 4 or 6 or 7)ceiling=Math.Max(ceiling,part.price);
        return (ceiling/50+1)*50;
    }
    public int Labor(int id){
        if(id==job&&quotedWork>0)return quotedWork;
        int e=EraIndex;
        int standard=id switch {
            0=>54+14*e+Percent(Budget(id),15),
            1=>42+9*e,
            2=>45+9*e,
            3=>50+10*e,
            4=>70+13*e+Percent(PartsEstimate(id),10),
            // An overheating repair includes diagnosis and Bench3D in addition to paste service.
            5 when (Repair?breakdown:NextFault)==Breakdown.OverheatCPU=>(48+10*e)+(26+3*e),
            5=>72+13*e+Percent(PartsEstimate(id),10),
            6=>38+8*e,
            7=>92+21*e,
            8 or 9=>90+21*e,
            _=>throw new ArgumentOutOfRangeException(nameof(id))
        };
        return LaborRate(standard);
    }
    void Quote(){
        extraParts=quotedWork=quotedParts=0;repairMistake=false;
        if(!Contract)return;
        quotedParts=PartsEstimate(job);quotedWork=Labor(job);
    }
    // Case and repair supplies are invoiced at handover. Stock was already paid for on purchase.
    int OnDelivery=>!Contract?0:job==0?Case.price:Repair?PartsEstimate(job):0;
    // Wrong swaps on a regular repair have already been charged and are never reimbursed.
    public int TotalCosts=>Expenses+(Contract&&job==5?extraParts:0);
    public int MailExpenses=>Detective?extraParts:TotalCosts;
    public int Expenses{
        get{
            int cost=spent+OnDelivery+(Detective?extraParts:0);
            if(Contract&&fromStock!=0)
                foreach(int s in LoosePart.Slots)if((fromStock&(1<<s))!=0)cost+=UnitPrice(Selected(s));
            return cost;
        }
    }
    public int Bonus{
        get{
            if(!Contract||job<0||os==null||repairMistake||!Ready||UnsafeHeat||os.overheated)return 0;
            if(Detective&&PassedBench&&os.postPassed)return Percent(Labor(job),8);
            if((Hardware||Repair)&&os.score>0&&os.score>=Math.Max(targetScore,os.Points(this)))return Percent(Labor(job),8);
            return (job==0&&paste>=.65f&&paste<=.9f||Cleaning&&DustReady)?Percent(Labor(job),5):0;
        }
    }
    public int Fee(int id){
        if(!Catalog||legacyOrder)return BaseFee(id);
        if(id!=job)return Labor(id);
        return Labor(id)+(Detective?OnDelivery:Math.Min(Expenses,Budget(id)))+Bonus;
    }
    public int Net=>Fee(job)-TotalCosts-Upkeep;
}
