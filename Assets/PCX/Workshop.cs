using System;
using UnityEngine;

[Serializable]
public partial class Workshop
{
    public bool NeedsIntake=>Manual&&!OnIntake&&CanDeliver;
    public static readonly string[] Rooms={"Гараж","Мастерская","Сервисный центр","Компания"};
    public static readonly int[] Rent={20,55,110,210}, Investment={2600,4200,6800};
    public static readonly string[] Jobs={"Сборка ПК","Чистка от пыли","Установка ПО","Удаление вирусов","Замена видеокарты","Ремонт ПК","Тормозит ПК / Очистка","Диагностика","Разгон","Тихий ПК"};
    public static readonly string[] Parts={"Материнская плата","Процессор","Термопаста","Оперативная память","Накопитель","Кулер","Видеокарта","Блок питания","Кабели питания"};
    public int balance=1300,day=1,room,workers,debt,done,job=-1,step,spent;
    public bool sandbox;
    public bool[] choice=new bool[9];
    public int Part => Repair?RepairPart:job==4?6:step;
    public bool Hardware => job==0||job==4;
    public int Steps => Tuning?1:Cleanup?2:Repair?1:job==0?9:job==4?1:job==3?4:3;
    public bool Ready => Tuning|| (Cleanup?os.emptied&&os.cleanupPassed:Cleaning?DustReady:job==2?os.RequiredCount==3:job==3?os.Clean:step>=Steps&&action==AssemblyAction.Select);
    public int CompletedSteps=>Tuning?(PassedBench?1:0):Cleanup?(os.cleanupPassed?2:os.emptied?1:0):job==2?os.RequiredCount:job==3?(os.Clean?4:os.scanned?1:0):step;
    // Older saves start at slot done % 3. Rest starts a fresh shift without completing orders.
    [UnityEngine.SerializeField] int shiftStart,orderDay;
    int Shift=>(done-shiftStart)%3;
    public int MailJob(int row)=>row==Jobs.Length-1?7:row<2?8+(row+day-1)%2:(row+day-3)%7;
    public void Rest(){
        if(job>=0&&orderDay==0)orderDay=day;
        if(!sandbox)balance-=Daily;
        shiftStart=done;
        day++;
    }
    public string WorkTime=>ClockLabels[DisplayHour];
    static readonly string[] ClockLabels={"","","","","","","","","","09:00","10:00","11:00","12:00","13:00","14:00","15:00","16:00","17:00","18:00","19:00","20:00","21:00"};
    public int Upkeep => Shift==2?Daily:0;
    public bool Premium => !resale&&!sandbox&&(job>=0&&orderDay>0?orderDay:day)%2==0;
    int BaseFee(int id) => id>=7?Labor(id):id==6?155+10*room:id==5?380+60*(int)(Repair?breakdown:NextFault): new[]{1150,125,155,205,510}[id]+room*90+workers*35+
        (Premium?(id==0?810:id==4?660:0):0);
    public PartInfo Selected(int slot)=>localPC?Personal.Installed(slot):Catalog&&LoosePart.Supported(slot)?PartCatalog.Find(installed[slot])??Default(slot,false):PartCatalog.Get(slot,choice[slot]);
    public int Price(bool high){
        if(Catalog&&!legacyOrder&&(Part==2||Part==8))return Consumable(Part);
        if(resale)return StockCost(Part,high);
        return UnitPrice(legacyOrder?PartCatalog.Get(Part,high):Candidate(Part,high));
    }
    public int Cost(bool high)=>sandbox?0:Price(high);
    public bool HasOption => Hardware&&step<Steps&&PartCatalog.HasPro(Part);
    public string Problem(bool high){
        if(missing!=0)return "Верните снятые детали";
        if(!Hardware||step>=Steps)return "";
        if(Layout.Issued(Part))return "Установите деталь из рук";
        if(resale&&Layout.Bench(this)!=1)return "Нужен верстак";
        if(job==0&&Layout.Waiting(Part))return "В коробке";
        var candidate=Candidate(Part,high);
        if(Catalog&&LoosePart.Supported(Part)){
            string conflict=Incompatible(candidate);
            if(conflict!="")return conflict;
            if(!Unlocks(candidate)&&!legacyOrder&&!resale)return "Эпоха закрыта";
        }
        if(Part==1&&Selected(0).socket!=candidate.socket)return "Нужен "+Selected(0).socket;
        if(Premium&&!high&&(Part==3||Part==6))return "Нужна Pro";
        if(Part==7&&candidate.wattage<Selected(6).minPsu)return "БП < "+Selected(6).minPsu+" Вт";
        if(resale)return ShelfCount(Part,high)<Units(Part)?"Нет на складе":"";
        if(Cost(high)>0&&Cost(high)>balance)return "Нет средств";
        return "";
    }
    public void StartJob(int type){
        if(job>=0||type<0||type>=Jobs.Length||!Layout.Receive(this))return;
        orderDay=0;
        if(Catalog){installed=new string[9];legacyOrder=false;}
        if(type==0&&!sandbox){
            job=type;
            bool delivered=Layout.Supply(this);
            job=-1;
            if(!delivered)return;
        }
        BeginJob(type);
        os.siliconSeed=done*31+type+day*113;
        Quote();
        if(Catalog&&type!=0){
            foreach(int s in LoosePart.Slots)installed[s]=Default(s,s==7).id;
        }
        if(Tuning)tuningTarget=GoalFor(job,os.Points(this));
        if(job==4&&!originalGpu)clientTray|=1<<6;
    }
    void BeginJob(int type){
        if(Catalog){
            installed=new string[9];pick=null;legacyOrder=false;
            caseId=Default(9,false).id;
        }
        tuningCrash=false;vipClient=wrongReplacements=0;lastReview=null;
        missing=fromStock=clientTray=0;openClient=false;
        resale=checkedForTransport=false;
        sticks=2;cableColor=0;
        job=type;spent=step=0;choice=new bool[9];os=null;RestoreOS();ResetAssembly();if(Repair)InitRepair();if(Cleaning)StartDust();
        if(!sandbox)os.Disconnect();
        Layout.SyncPorts(this,true);
    }
    public bool Fit(bool high=false){
        if(job<0||Repair||Cleaning||Service||Ready||action!=AssemblyAction.Select||Problem(high)!="")return false;
        os.HardwareChanged();
        if(Hardware){
            int price=Cost(high);
            if(Part==2&&!Manual)paste=.78f;
            if(Catalog&&LoosePart.Supported(Part))installed[Part]=Candidate(Part,high).id;
            choice[Part]=high;
            if(resale)MoveStock(Part,high,-1);
            else {spent+=price;balance-=price;}
        }
        pick=null;
        int fitted=Part;
        step++;
        if(Hardware)Installed(fitted);
        return true;
    }
    public void Cancel(){
        if(job<0)return;
        vipClient=0;
        if(linkedPc==2)linkedPc=0;
        Layout.ClearIssued();Layout.ClearClient();
        for(int s=0;s<8;s++)if((fromStock&(1<<s))!=0)ReturnStock(s);
        missing=0;openClient=false;
        if(resale){
            for(int i=0;i<step;i++)MoveStock(i,choice[i],1);
            resale=false;
        }
        checkedForTransport=false;
        legacyOrder=false;
        balance+=spent;spent=step=0;job=-1;choice=new bool[9];os=null;ResetAssembly();
    }
    public int Complete(){
        if(!CanHandOver)throw new InvalidOperationException();
        ReviewOrder();
        AwardOrder();
        int net=Net;
        int received=Fee(job)-OnDelivery-Upkeep;
        vipClient=0;
        if(linkedPc==2)linkedPc=0;
        Layout.ClearClient();
        if(Repair&&RepairPart!=5)Layout.Scrap(this,RepairPart);
        balance+=received;
        fromStock=0;
        legacyOrder=false;
        done++;
        if(Shift==0)day++;
        checkedForTransport=false;job=-1;spent=step=0;os=null;return net;
    }
    public bool Invest(){
        if(room>=3||balance<Investment[room])return false;
        balance-=Investment[room++];return true;
    }
    public bool Hire(){
        if(workers>=room)return false;
        workers++;return true;
    }
    public bool Credit(){
        if(debt==0){balance+=1000;debt=1000;return true;}
        return Repay(debt);
    }
}
