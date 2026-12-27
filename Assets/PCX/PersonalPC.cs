using System;
using UnityEngine;

[Serializable]
public sealed partial class PersonalRig
{
    public int missing;
    public bool open;
    public int original=0b1011011; // board, CPU, memory, disk and graphics
    static readonly PartInfo[] starter={
        new(){brand="PCX",name="G31",year=2008,socket="775",specLine="LGA 775"},
        new(){brand="Intal",name="Core 2 Duo E5200",year=2008,socket="775",specLine="2,50 ГГц · 2 ядра",score=480},
        null,new(){brand="Kington",name="4 ГБ",year=2008,specLine="2 × 2 ГБ · DDR2",score=145},
        new(){brand="PCX",name="SATA 250",year=2008,specLine="250 ГБ · HDD"},null,
        new(){brand="NVIDEA",name="8600 GT",year=2008,specLine="512 МБ",score=740,minPsu=300}
    };
    public bool Original(int slot)=>(original&(1<<slot))!=0;
    public PartInfo Installed(int slot)=>installed?.Length==9&&LoosePart.Supported(slot)?PartCatalog.Find(installed[slot]):Original(slot)?starter[slot]:PartCatalog.Get(slot,parts[slot]);
    public bool[] parts=new bool[9];
    public int[] stock=new int[18];
    public int sticks=2,cable;
    public VirtualOS disk=VirtualOS.ForJob(2,0);
    public int Available(int slot,bool high)=>stock[slot*2+(high?1:0)];
    public bool Buy(Workshop owner,int slot,bool high){
        if(slot<0||slot>=9||high&&!PartCatalog.HasPro(slot))return false;
        int cost=owner.sandbox?0:owner.Catalog&&(slot==2||slot==8)?owner.Consumable(slot):PartCatalog.Get(slot,high).price;
        if(owner.balance<cost||!owner.Layout.Deliver(owner,slot,high))return false;
        owner.balance-=cost;
        return true;
    }
    public string Problem(int slot,bool high){
        if(slot==7&&PartCatalog.Get(7,high).wattage<PartCatalog.Get(6,parts[6]).minPsu)return "Сначала замените GPU";
        if(slot==6&&PartCatalog.Get(6,high).minPsu>PartCatalog.Get(7,parts[7]).wattage)return "Сначала установите БП 850 Вт";
        if(slot<=1&&(Available(0,high)==0||Available(1,high)==0))return "Нужны плата и CPU одного сокета";
        return Available(slot,high)>0?"":"Нет на складе";
    }
    public bool Swap(Workshop owner,int slot,bool high){
        if(missing!=0||slot<0||slot>=9||high&&!PartCatalog.HasPro(slot)||!owner.Layout.On(Item.PersonalPC,1,owner)||Problem(slot,high)!="")return false;
        void Exchange(int id){
            stock[id*2+(high?1:0)]--;
            if(!Original(id)&&id!=2)stock[id*2+(parts[id]?1:0)]++;
            original&=~(1<<id);
            parts[id]=high;
        }
        // Both available platforms use different sockets.
        if(slot<=1){Exchange(0);Exchange(1);}else Exchange(slot);
        disk.HardwareChanged();
        return true;
    }
}

public partial class Workshop
{
    public Hands layout;
    public bool placed;
    public PersonalRig personalRig;
    public Hands Layout{
        get{
            // Unity can create inline objects for absent JSON fields. Old jobs were already on the bench.
            if(!placed||layout?.items?.Length!=8){
                layout=new Hands();placed=true;
                if(job>=0)layout.items[1]=new Placement(0,0);
            }
            if(layout.boxes?.Length!=PartBox.Limit)layout.boxes=new PartBox[PartBox.Limit];
            if(layout.pro?.Length!=3)layout.pro=new Placement[3];
            if(layout.loose?.Length!=LoosePart.Limit||layout.copies==null||layout.additional?.Length!=6)layout.EnsureStorage();
            return layout;
        }
    }
    public PersonalRig Personal{
        get{
            if(personalRig?.parts?.Length!=9||personalRig.stock?.Length!=18||personalRig.disk?.initialized!=true)
                personalRig=new PersonalRig();
            return personalRig;
        }
    }
    [NonSerialized] public bool localPC;
    public Workshop PersonalComputer(){
        var pc=Personal;
        pc.disk.personal=true;
        return new Workshop{catalogVersion=catalogVersion,caseId=Catalog?Default(9,false).id:null,localPC=true,personalRig=pc,job=0,step=9,choice=pc.parts,sticks=pc.sticks,cableColor=pc.cable,
            difficulty=difficulty,paste=.78f,os=pc.disk,day=day,startYear=startYear,done=done,shiftStart=shiftStart,energySeconds=energySeconds};
    }
}

public partial class PCGame
{
    Workshop home;
    bool caseOpen;
    int upgradeSlot=1,storeSlot=1;

    void OpenPersonal(bool bench){
        int table=game.Layout.At(Item.PersonalPC).Table;
        if(game.Layout.Carrying||table>1||bench&&table!=1)return;
        if(!bench&&!game.Personal.disk.Connected(0)){if(table==0)RearDesk();else OpenPersonal(true);return;}
        if(!bench&&game.Personal.missing!=0){Go(Page.NoSignal);return;}
        var view=game.PersonalComputer();
        if(!bench&&(!view.os.Power(view)||!view.os.Boot()||view.os.page!=OSPage.Desktop))return;
        home=game;game=view;caseOpen=home.Personal.open;
        Go(bench?Page.Bench:Page.Monitor);
    }
    void PersonalBench(){
        rig.shelf=true;
        float y=ShelfTop;
        rig.viewCenter=(Y+76+y)/(2*H);rig.viewSpan=(y-Y-76)/H;
        BenchInput(y);
        BarSurface(0,Y+76);
        ActionIcon("Назад",Symbol.Back,L,Y+9,57,Back);
        Txt("Личный ПК",L+74,Y+6,200,62,25,white,2);
        CableButton(R-754,Y+9,241);
        RGBButton(R-502,Y+10,214,false);
        Btn(caseOpen?"Закрыть корпус":"Открыть корпус",R-276,Y+9,276,58,()=>{home.Personal.open=caseOpen=!caseOpen;Save();pending=false;Draw();},!caseOpen);
        BarSurface(y,H-y);
        Views();
        void Select(int d){pending=false;upgradeSlot=(upgradeSlot+d+9)%9;notice="";Draw();}
        ActionIcon("Предыдущая деталь",Symbol.Previous,L,y+18,51,()=>Select(-1));
        ActionIcon("Следующая деталь",Symbol.Next,L+227,y+18,51,()=>Select(1));
        Txt(Workshop.Parts[upgradeSlot],L+54,y+10,170,67,18,white,1,TextAnchor.MiddleCenter);
        Txt(home.Personal.Installed(upgradeSlot).Title,L,y+77,285,46,19,blue,1);
        Txt(caseOpen?"Склад деталей":"Откройте корпус",L,y+125,281,42,18,muted);
        PartOptions(y);
    }
}
