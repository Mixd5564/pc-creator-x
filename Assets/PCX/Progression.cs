using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Workshop
{
    [SerializeField] int catalogVersion,eraStart;
    public string[] installed;
    public string caseId;
    public bool legacyOrder;
    [NonSerialized] public PartInfo pick;
    public bool Catalog=>catalogVersion>0;
    public int EraIndex=>Array.IndexOf(PartCatalog.Years,CurrentYear);
    public int NextYear=>EraIndex==5?0:PartCatalog.Years[EraIndex+1];
    public int EraJobs=>Math.Max(0,done-eraStart);
    public bool CanAdvance=>NextYear>0&&job<0&&EraJobs>=6&&room>=1;
    public bool Unlocks(PartInfo p)=>sandbox||p.year<=CurrentYear;
    public bool AdvanceEra(){
        if(!CanAdvance||sandbox)return false;
        startYear=NextYear;
        if(startYear==2026)Award(5);
        eraStart=done;
        mailReadDay=0;
        return true;
    }
    public bool SetSandboxYear(int year){
        if(!sandbox||Array.IndexOf(PartCatalog.Years,year)<0)return false;
        startYear=year;
        if(step==0)caseId=Default(9,false).id;
        pick=null;
        return true;
    }
    public Workshop EnableCatalog(){
        catalogVersion=1;
        installed=new string[9];
        caseId=Default(9,false).id;
        Personal.InitCatalog(false);
        return this;
    }
    public void MigrateCatalog(){
        if(Catalog){
            // RestoreTune reads the board and CPU even when an older save omitted empty slots.
            if(installed==null||installed.Length<9)Array.Resize(ref installed,9);
            return;
        }
        startYear=PartCatalog.Era(Math.Max(FirstYear,startYear)+Math.Max(0,day-1)/DaysPerYear);
        catalogVersion=1;
        installed=new string[9];
        legacyOrder=job>=0;
        caseId=job>=0?"case2020_0":Default(9,false).id;
        Personal.InitCatalog(true);
        foreach(int s in LoosePart.Slots){
            if(job>=0)installed[s]=PartCatalog.Legacy(s,choice[s]).id;
            for(int t=0;t<2;t++){
                int k=s*2+t;
                for(int n=0;n<Personal.stock[k];n++)Personal.shelf.Add(PartCatalog.Legacy(s,t==1).id);
                Personal.stock[k]=0;
            }
        }
        for(int i=0;i<Layout.boxes.Length;i++){
            ref var b=ref Layout.boxes[i];
            if(b.packed&&LoosePart.Supported(b.slot))b.partId=PartCatalog.Legacy(b.slot,b.high).id;
        }
        for(int i=0;i<Layout.loose.Length;i++){
            ref var p=ref Layout.loose[i];
            if(p.exists&&LoosePart.Supported(p.slot))p.partId=(p.original?Personal.Starter(p.slot):PartCatalog.Legacy(p.slot,p.high)).id;
        }
    }
    public PartInfo Case=>PartCatalog.Find(caseId);
    public PartInfo Default(int slot,bool high){
        PartInfo best=null;
        foreach(var p in PartCatalog.All){
            if(p.Index!=slot||p.year!=CurrentYear)continue;
            if(slot==1&&p.socket!=Selected(0).socket)continue;
            if(best==null||(high?p.price>best.price:p.price<best.price))best=p;
        }
        if(best!=null)return best;
        return Array.Find(PartCatalog.All,p=>p.Index==slot&&p.socket==Selected(0).socket);
    }
    public PartInfo Candidate(int slot,bool high){
        if(!Catalog||!LoosePart.Supported(slot))return PartCatalog.Get(slot,high);
        if(pick!=null&&pick.Index==slot&&pick.Pro==high)return pick;
        return legacyOrder?PartCatalog.Legacy(slot,high):Default(slot,high);
    }
    public int UnitPrice(PartInfo p)=>p.Index==3?(p.price*RamCount+1)/2:p.price;
    public int RequiredWatts(PartInfo gpu=null){
        gpu??=Selected(6);
        return Math.Max(gpu.minPsu,Selected(1).tdp+gpu.tdp+Selected(3).tdp*RamCount/2+Selected(4).tdp+Selected(5).tdp+65);
    }
    public string Incompatible(PartInfo p){
        int slot=p.Index;
        var board=Selected(0);
        if(slot==1&&p.socket!=board.socket)return "Нужен сокет "+board.socket;
        if(slot==3&&p.ddr!=board.ddr)return "Плата под DDR"+board.ddr;
        if(slot==4&&p.m2&&!board.m2)return "Нет слота M.2";
        if(slot==5&&p.RadiatorSize>Case.radiator)return "Нет места для СЖО";
        if(slot==7&&p.wattage<RequiredWatts())return "БП от "+RequiredWatts()+" Вт";
        if(slot==6&&job==4&&Selected(7).wattage<RequiredWatts(p))return "Недостаточно мощности БП";
        return "";
    }
    public bool Buy(PartInfo p){
        if(!Catalog||p==null||!Unlocks(p)||!LoosePart.Supported(p.Index))return false;
        int cost=sandbox?0:p.price;
        if(balance<cost||!Layout.Deliver(this,p.Index,p.Pro,false,p.id))return false;
        balance-=cost;
        return true;
    }
}

public sealed partial class PersonalRig
{
    public string[] installed;
    public List<string> shelf=new();
    public PartInfo Starter(int s)=>PartCatalog.Find(s switch {
        0=>"ga-g31m-s2l20080",1=>"e8400",3=>"ram2008_0",4=>"disk2008_0",
        5=>"cool2008_0",6=>"8800gt",7=>"psu2008_0",_=>""});
    public void InitCatalog(bool legacy){
        installed=new string[9];
        shelf??=new();
        foreach(int s in LoosePart.Slots)
            installed[s]=(legacy&&!Original(s)?PartCatalog.Legacy(s,parts[s]):Starter(s)).id;
    }
    public int Count(PartInfo p)=>shelf.FindAll(id=>id==p.id).Count;
    public string Conflict(PartInfo p,int absent){
        bool Has(int s)=>(absent&(1<<s))==0;
        var board=p.Index==0?p:Installed(0);
        if(p.Index==0||Has(0)){
            if((p.Index==0&&Has(1)||p.Index==1)&&board.socket!=(p.Index==1?p:Installed(1)).socket)return "Несовместимый сокет";
            if((p.Index==0&&Has(3)||p.Index==3)&&board.ddr!=(p.Index==3?p:Installed(3)).ddr)return "Плата под DDR"+board.ddr;
            if((p.Index==0&&Has(4)||p.Index==4)&&!board.m2&&(p.Index==4?p:Installed(4)).m2)return "Нет слота M.2";
        }
        var gpu=p.Index==6?p:Installed(6);
        var psu=p.Index==7?p:Installed(7);
        if((Has(6)||p.Index==6)&&(Has(7)||p.Index==7)&&psu.wattage<Math.Max(gpu.minPsu,gpu.tdp+(p.Index==1?p:Installed(1)).tdp+95))
            return "Недостаточно мощности БП";
        return "";
    }
    public bool Replace(Workshop w,PartInfo p){
        if(p.RadiatorSize>w.Default(9,false).radiator||!w.Layout.On(Item.PersonalPC,1,w)||!open||Conflict(p,missing)!=""||!shelf.Remove(p.id))return false;
        int s=p.Index;
        if((missing&(1<<s))==0)shelf.Add(installed[s]);
        installed[s]=p.id;
        missing&=~(1<<s);original&=~(1<<s);parts[s]=p.Pro;
        disk.HardwareChanged();
        return true;
    }
}
