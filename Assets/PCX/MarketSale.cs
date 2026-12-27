using UnityEngine;

public partial class Workshop
{
    public const int CasePrice=85;
    // A personal project uses the existing nine assembly steps and occupies the client bay.
    public bool resale,checkedForTransport;
    public string JobTitle=>resale?"ПК на продажу":Jobs[job];
    public bool BuyCase(){
        if(sandbox||localPC||job>=0||balance<CasePrice||!Layout.Receive(this))return false;
        balance-=CasePrice;
        BeginJob(0);
        resale=true;spent=CasePrice;
        return true;
    }
    int Units(int slot)=>slot==3&&RamCount==4?2:1;
    public int ShelfCount(int slot,bool high)=>Personal.Available(slot,high);
    int StockCost(int slot,bool high)=>PartCatalog.Get(slot,high).price*Units(slot);
    void MoveStock(int slot,bool high,int direction){
        Personal.stock[slot*2+(high?1:0)]+=direction*Units(slot);
        spent-=direction*StockCost(slot,high);
    }
    public bool CheckedPC=>missing==0&&job>=0&&!localPC&&!sandbox&&Ready&&
        (Cleaning||checkedForTransport&&!Layout.On(Item.ClientPC,1,this)||os.postPassed&&os.installed&&os.Signal&&PassedBench&&
            (!Cleanup||os.AllConnected)&&(!resale||os.AllConnected&&os.score>0)&&PostFault()==""&&!os.Busy);
    public bool OnIntake=>Layout.On(Item.ClientPC,2,this);
    public bool CanHandOver=>CanDeliver&&(OnIntake||!Manual&&Layout.On(Item.ClientPC,1,this));
    public bool CanList=>resale&&CheckedPC&&(OnIntake||!Manual&&Layout.On(Item.ClientPC,1,this));
    public int DualBonus=>Dual?45:0;
    public int LightBonus=>os.rgbMode==RGBMode.Off?0:25;
    public int SystemBonus=>os.installed?65:0;
    public int Estimate=>spent+os.score/32+DualBonus+LightBonus+SystemBonus;
    public int Offer(int buyer){
        if(!CanList||buyer<0||buyer>=3)return 0;
        return buyer switch {
            0=>Estimate-40,
            1=>Estimate+os.score/84,
            _=>Estimate+os.score/84+spent/20+LightBonus
        };
    }
    public bool Sell(int buyer){
        int amount=Offer(buyer);
        if(amount<=0)return false;
        balance+=amount;
        resale=checkedForTransport=false;
        job=-1;spent=step=0;choice=new bool[9];os=null;
        ResetAssembly();
        return true;
    }
}

public partial class PCGame
{
    void SellPC(int buyer){
        paid=home.Offer(buyer);expense=home.spent;charges=0;
        if(!home.Sell(buyer))return;
        profit=paid-expense;finished=-1;
        receiptItems.Clear();
        receiptItems.Add("ПК передан покупателю");
        receiptItems.Add("Оплата получена");
        fx.Play("order_done");vibration.Pulse(40);Save();Go(Page.Receipt);
    }
    void MarketUI(){
        OfficeHeader("Барахолка   /   Продажа ПК");
        if(!home.CanList){
            AppIcon(8,wx+ww/2-48,wy+84,96);
            string hint=home.resale?home.CheckedPC?"Перенесите ПК на приёмку":
                "Соберите ПК, подключите кабели, установите WinOS и пройдите Bench3D":
                home.job>=0?"Сначала завершите заказ клиента":"Купите корпус в магазине и соберите ПК из деталей со склада";
            Txt(hint,wx+28,wy+193,ww-56,83,22,pen,1,TextAnchor.MiddleCenter);
            Key("В магазин",wx+ww/2-98,wy+300,196,51,()=>{storeSlot=9;OpenApp(OSPage.Store);},accent,snow,true,19,1,8);
            return;
        }
        float col=ww*.39f;
        Box(wx,wy+69,col,334,0xe9f1fb,1,10);
        Txt("Оценка сборки",wx+19,wy+80,col-30,39,22,pen,1);
        void Stat(int row,string name,int amount){
            float y=wy+126+row*40;
            Txt(name,wx+19,y,col-114,38,17,secondary);
            Txt((row==0?"":"+")+Money(amount),wx+col-99,y,82,38,18,row==0?pen:okGreen,1,TextAnchor.MiddleRight);
        }
        Stat(0,"Корпус и детали",home.spent);
        Stat(1,"Bench3D   "+home.os.score,home.os.score/32);
        Stat(2,"Двухканал",home.DualBonus);
        Stat(3,"Подсветка RGB",home.LightBonus);
        Stat(4,"WinOS",home.SystemBonus);
        Panel(wx+18,wy+335,col-36,1,0xc0d4e5);
        Txt("Итого",wx+19,wy+340,120,56,21,pen,1);
        Txt(Money(home.Estimate),wx+col-160,wy+340,142,56,26,accent,1,TextAnchor.MiddleRight);
        float x=wx+col+22,w=ww-col-22;
        string[] names={"Анна  ·  Для дома","Максим  ·  Для игр","Алексей  ·  Для студии"};
        for(int i=0;i<3;i++){
            int id=i,price=home.Offer(i);
            float y=wy+69+i*115;
            Box(x,y,w,104,0xf2f5f8,1,8);
            Icon(Symbol.User,x+14,y+16,27,accent);
            Txt(names[i],x+52,y+8,w-201,39,19,pen,1);
            Txt(Money(price),x+18,y+47,115,45,24,pen,1);
            Txt("Прибыль  +"+Money(price-home.spent),x+128,y+48,w-274,43,17,okGreen,1);
            Key("Продать",x+w-136,y+27,123,49,()=>SellPC(id),accent,snow,true,18,1,7).name="Продать "+id;
        }
    }
}
public partial class Hands
{
    static bool OwnSpare(LoosePart p)=>p.exists&&!p.client&&!p.issued&&!p.original&&LoosePart.Supported(p.slot);
    public bool CanDiscard=>IsLoose(Held)&&OwnSpare(Part(Held))&&Part(Held).faulty;
    public bool Discard(){
        if(!CanDiscard)return false;
        Consume();return true;
    }
    public int OfferUsed(Workshop w){
        if(!IsLoose(Held)||w.sandbox||w.localPC||w.Layout!=this)return 0;
        var p=Part(Held);
        if(!OwnSpare(p)||p.faulty)return 0;
        return PartCatalog.Get(p.slot,p.high).price*(p.slot==3&&p.sticks==4?2:1)*65/100;
    }
    public bool SellHeld(Workshop w){
        int price=OfferUsed(w);
        if(price<=0)return false;
        Consume();w.balance+=price;
        return true;
    }
    // Only the discarded original after a paid repair becomes workshop waste.
    internal void Scrap(Workshop w,int slot){
        int i=System.Array.FindIndex(loose,p=>!p.exists);
        if(i<0)return;
        loose[i]=new LoosePart{exists=true,faulty=true,slot=slot,high=w.choice[slot]};
        for(int level=1;level<=4;level++)for(float x=25.2f;x<34.6f;x+=1.8f){
            var p=new Placement(x,2.25f,0,level);
            if(!Valid(Item.Loose+i,p,w))continue;
            loose[i].position=p;
            return;
        }
        loose[i]=default;
    }
}
