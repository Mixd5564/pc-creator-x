using System;

public partial class Workshop
{
    public bool Fitted(int slot)=>InstalledAt(localPC?0:1,slot)&&!(Working&&removed&&RepairPart==slot);
    public int Consumption(PartInfo change=null){
        int Watts(int s)=>change?.Index==s?change.tdp:Fitted(s)?Selected(s).tdp:0;
        // The same allowance as POST covers board, fans and peripherals.
        return (Fitted(0)||change?.Index==0?65:0)+Watts(1)+Watts(3)*RamCount/2+Watts(4)+Watts(5)+Watts(6);
    }
    public int SupplyWatts=>Fitted(7)?Selected(7).wattage:0;
    public string ConflictFor(PartInfo change){
        bool Has(int s)=>change.Index==s||Fitted(s);
        PartInfo Unit(int s)=>change.Index==s?change:Selected(s);
        int i=change.Index;
        if(Has(0)){
            var mb=Unit(0);
            if((i==0||i==1)&&Has(1)&&mb.socket!=Unit(1).socket)return "Нужен сокет "+(i==0?Unit(1):mb).socket;
            if((i==0||i==3)&&Has(3)&&mb.ddr!=Unit(3).ddr)return i==0?"Нужна DDR"+Unit(3).ddr:"Плата под DDR"+mb.ddr;
            if((i==0||i==4)&&Has(4)&&Unit(4).m2&&!mb.m2)return "Нет слота M.2";
        }
        if(i==9&&Has(5)&&change.radiator<Unit(5).RadiatorSize||i==5&&change.RadiatorSize>(Case?.radiator??0))return "Нет места для СЖО";
        if((i==1||i==5)&&Has(1)&&Has(5)&&Unit(1).tdp>Unit(5).capacity)return "Слабый кулер";
        if(Has(7)&&i!=9&&Unit(7).wattage<Math.Max(Has(6)?Unit(6).minPsu:0,Consumption(change)))return "Не хватит БП";
        return "";
    }
    public PartInfo[] ShopRows(int slot,int year,bool compatible){
        // WinOS also works at the personal desk when the client bay is empty.
        var target=compatible?(Layout.Bench(this)==1?this:PersonalComputer()):null;
        var rows=Array.FindAll(PartCatalog.All,p=>p.Index==slot&&Unlocks(p)&&(year==0||year==p.year)&&
            (!compatible||target.ConflictFor(p)==""));
        Array.Sort(rows,(a,b)=>a.year==b.year?a.price.CompareTo(b.price):a.year.CompareTo(b.year));
        return rows;
    }
}
