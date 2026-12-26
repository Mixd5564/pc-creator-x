using System;
using UnityEngine;

[Serializable]
public partial class Workshop
{
    public bool NeedsIntake=>Manual&&!OnIntake&&CanDeliver;
    public static readonly string[] Rooms={"Гараж","Мастерская","Сервисный центр","Компания"};
    public static readonly int[] Rent={20,55,110,210}, Investment={900,2400,5200};
    public static readonly string[] Jobs={"Сборка ПК","Чистка от пыли","Установка ПО","Удаление вирусов","Замена видеокарты","Ремонт ПК","Тормозит ПК / Очистка"};
    public static readonly string[] Parts={"Материнская плата","Процессор","Термопаста","Оперативная память","Накопитель","Кулер","Видеокарта","Блок питания","Кабели питания"};
    public int balance=1300,day=1,room,workers,debt,done,job=-1,step,spent;
    public bool sandbox;
    public bool[] choice=new bool[9];
    public int Part => Repair?RepairPart:job==4?6:step;
    public bool Hardware => job==0||job==4;
    public int Steps => Cleanup?2:Repair?1:job==0?9:job==4?1:job==3?4:3;
    public bool Ready => Cleanup?os.emptied&&os.cleanupPassed:Cleaning?DustReady:job==2?os.RequiredCount==3:job==3?os.Clean:step>=Steps&&action==AssemblyAction.Select;
    public int CompletedSteps=>Cleanup?(os.cleanupPassed?2:os.emptied?1:0):job==2?os.RequiredCount:job==3?(os.Clean?4:os.scanned?1:0):step;
    // A workday consists of three order slots.
    public string WorkTime=>new[]{"09:00","12:00","15:00"}[done%3];
    public int Salary => workers*45;
    public int Daily => Rent[room]+Salary+(debt>0?15:0);
    public int Upkeep => (done+1)%3==0?Daily:0;
    public bool Premium => !resale&&!sandbox&&day%2==0;
    public int Fee(int id) => id==6?155+10*room:id==5?380+60*(int)(Repair?breakdown:NextFault): new[]{1150,125,155,205,510}[id]+room*90+workers*35+
        (Premium?(id==0?810:id==4?660:0):0);
    public PartInfo Selected(int slot)=>localPC?Personal.Installed(slot):PartCatalog.Get(slot,choice[slot]);
    public int Price(bool high){
        if(resale)return StockCost(Part,high);
        int kit=PartCatalog.Get(Part,high).price;
        return Part==3?(kit*RamCount+1)/2:kit;
    }
    public int Cost(bool high)=>sandbox?0:Price(high);
    public bool HasOption => Hardware&&step<Steps&&PartCatalog.HasPro(Part);
    public string Problem(bool high){
        if(!Hardware||step>=Steps)return "";
        if(resale&&Layout.Bench(this)!=1)return "Нужен верстак";
        if(job==0&&Layout.Waiting(Part))return "В коробке";
        var candidate=PartCatalog.Get(Part,high);
        if(Part==1&&Selected(0).socket!=candidate.socket)return "Нужен "+Selected(0).socket;
        if(Premium&&!high&&(Part==3||Part==6))return "Нужна Pro";
        if(Part==7&&candidate.wattage<Selected(6).minPsu)return "БП < "+Selected(6).minPsu+" Вт";
        if(resale)return ShelfCount(Part,high)<Units(Part)?"Нет на складе":"";
        if(Cost(high)>balance)return "Нет средств";
        return "";
    }
    public void StartJob(int type){
        if(job>=0||type<0||type>6||!Layout.Receive(this))return;
        if(type==0&&!sandbox){
            job=type;
            bool delivered=Layout.Supply(this);
            job=-1;
            if(!delivered)return;
        }
        BeginJob(type);
    }
    void BeginJob(int type){
        resale=checkedForTransport=false;
        sticks=2;cableColor=0;
        job=type;spent=step=0;choice=new bool[9];os=null;RestoreOS();ResetAssembly();if(Repair)InitRepair();if(Cleaning)StartDust();
        if(!sandbox)os.Disconnect();
    }
    public bool Fit(bool high=false){
        if(job<0||Repair||Cleaning||Service||Ready||action!=AssemblyAction.Select||Problem(high)!="")return false;
        os.HardwareChanged();
        if(Hardware){
            int price=Cost(high);
            if(Part==2&&!Manual)paste=.78f;
            choice[Part]=high;
            if(resale)MoveStock(Part,high,-1);
            else {spent+=price;balance-=price;}
        }
        int fitted=Part;
        step++;
        if(Hardware)Installed(fitted);
        return true;
    }
    public void Cancel(){
        if(job<0)return;
        Layout.ClearIssued();
        if(resale){
            for(int i=0;i<step;i++)MoveStock(i,choice[i],1);
            resale=false;
        }
        checkedForTransport=false;
        balance+=spent;spent=step=0;job=-1;choice=new bool[9];os=null;ResetAssembly();
    }
    public int Complete(){
        if(!CanHandOver)throw new InvalidOperationException();
        int received=Fee(job)-Upkeep;
        balance+=received;
        int net=received-spent;
        if(++done%3==0) day++;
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
        if(balance<debt)return false;
        balance-=debt;debt=0;return true;
    }
}
