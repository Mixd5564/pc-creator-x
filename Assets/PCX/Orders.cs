using System;
using UnityEngine;

public partial class Workshop
{
    // Freeze the quote when accepting a job. Installing a different board must not raise the budget.
    [SerializeField] int quotedParts,quotedWork;
    [SerializeField] bool repairMistake;
    bool Contract=>Catalog&&!legacyOrder&&!sandbox&&!resale;
    public int PartsEstimate(int id){
        if(id==job&&quotedWork>0)return quotedParts;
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
    public int Budget(int id)=>Percent(PartsEstimate(id),106);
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
            _=>throw new ArgumentOutOfRangeException(nameof(id))
        };
        return LaborRate(standard);
    }
    void Quote(){
        quotedWork=quotedParts=0;repairMistake=false;
        if(!Contract)return;
        quotedParts=PartsEstimate(job);quotedWork=Labor(job);
    }
    // Case and repair supplies are invoiced at handover. Stock was already paid for on purchase.
    int OnDelivery=>!Contract?0:job==0?Case.price:Repair?PartsEstimate(job):0;
    public int Expenses{
        get{
            int cost=spent+OnDelivery;
            if(Contract&&fromStock!=0)
                foreach(int s in LoosePart.Slots)if((fromStock&(1<<s))!=0)cost+=UnitPrice(Selected(s));
            return cost;
        }
    }
    public int Bonus{
        get{
            if(!Contract||job<0||os==null||repairMistake||!Ready||UnsafeHeat||os.overheated)return 0;
            if((Hardware||Repair)&&os.score>0&&os.score>=Math.Max(targetScore,os.Points(this)))return Percent(Labor(job),8);
            return (job==0&&paste>=.65f&&paste<=.9f||Cleaning&&DustReady)?Percent(Labor(job),5):0;
        }
    }
    public int Fee(int id){
        if(!Catalog||legacyOrder)return BaseFee(id);
        if(id!=job)return Labor(id);
        return Labor(id)+Math.Min(Expenses,Budget(id))+Bonus;
    }
    public int Net=>Fee(job)-Expenses-Upkeep;
}
