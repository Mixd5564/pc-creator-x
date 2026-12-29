using UnityEngine;

public partial class Workshop
{
    public const int CasePrice=85;
    // A personal project uses the existing nine assembly steps and occupies the client bay.
    public bool resale,checkedForTransport;
    public string JobTitle=>resale?"ПК на продажу":Vip?"VIP · Тихий ПК":Jobs[job];
    public bool BuyCase(PartInfo chassis=null){
        if(Catalog)chassis??=Default(9,false);
        int price=chassis?.price??CasePrice;
        if(chassis!=null&&(chassis.Index!=9||!Unlocks(chassis)))return false;
        if(sandbox||localPC||job>=0||balance<price||!Layout.Receive(this))return false;
        balance-=price;
        BeginJob(0);
        if(chassis!=null)caseId=chassis.id;
        resale=true;spent=price;
        return true;
    }
    int Units(int slot)=>slot==3&&RamCount==4?2:1;
    public int ShelfCount(int slot,bool high)=>Catalog&&LoosePart.Supported(slot)?Personal.Count(Candidate(slot,high)):Personal.Available(slot,high);
    int StockCost(int slot,bool high)=>Catalog&&!legacyOrder&&(slot==2||slot==8)?Consumable(slot):(legacyOrder?PartCatalog.Get(slot,high):Candidate(slot,high)).price*Units(slot);
    void MoveStock(int slot,bool high,int direction){
        if(Catalog&&LoosePart.Supported(slot)){
            var part=Selected(slot);
            for(int i=0;i<Units(slot);i++){
                if(direction>0)Personal.shelf.Add(part.id);
                else Personal.shelf.Remove(part.id);
            }
            spent-=direction*(legacyOrder?StockCost(slot,high):part.price*Units(slot));
            return;
        }
        Personal.stock[slot*2+(high?1:0)]+=direction*Units(slot);
        spent-=direction*StockCost(slot,high);
    }
    public bool UnsafeHeat=>Catalog&&!legacyOrder&&Ready&&(Hardware||Repair)&&
        (Hot||os.overheated||os.CpuTemp(this,1)>95||os.GpuTemp(this,1)>95);
    public bool CheckedPC=>VipRgb&&missing==0&&job>=0&&!localPC&&!sandbox&&Ready&&!UnsafeHeat&&
        (!Catalog||legacyOrder||Cleaning||PostFault()=="")&&
        (Cleaning||checkedForTransport&&!Layout.On(Item.ClientPC,1,this)||os.postPassed&&os.installed&&os.Signal&&PassedBench&&
            (!Cleanup||os.AllConnected)&&(!resale||os.AllConnected&&os.score>0)&&PostFault()==""&&!os.Busy);
    public bool OnIntake=>Layout.On(Item.ClientPC,2,this);
    public bool CanHandOver=>CanDeliver&&(OnIntake||!Manual&&Layout.On(Item.ClientPC,1,this));
    public bool CanList=>resale&&CheckedPC&&(OnIntake||!Manual&&Layout.On(Item.ClientPC,1,this));
    int ListingBonus(int rate)=>Percent(spent,Rate(rate+1,rate,System.Math.Max(1,rate-1)));
    public int DualBonus=>Dual?(Catalog?ListingBonus(3):45):0;
    public int LightBonus=>os.rgbMode==RGBMode.Off||os.dimming==100?0:Catalog?ListingBonus(2):25;
    public int SystemBonus=>os.installed?(Catalog?ListingBonus(4):65):0;
    public int ScoreBonus=>Catalog?System.Math.Min(os.score/32,ListingBonus(6)):os.score/32;
    public int Estimate=>spent+ScoreBonus+DualBonus+LightBonus+SystemBonus;
    public int Offer(int buyer){
        if(!CanList||buyer<0||buyer>=3)return 0;
        if(Catalog)return Estimate+(buyer-1)*Percent(spent,3);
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
        fx.Play("cash_register");vibration.Pulse(30);Save();Go(Page.Receipt);
    }
    void MarketUI(){
        OfficeHeader(home.CanList?"Барахолка   /   Продажа ПК":"Барахолка    /    Б/у детали");
        if(home.Catalog&&!home.sandbox&&!home.CanList){
            Txt("Риск прогара "+home.DefectRisk+"%   ·   После покупки осмотрите деталь в руках.",wx+4,wy+52,ww-8,43,18,pen,1);
            var offers=System.Array.FindAll(PartCatalog.All,p=>p.year==home.CurrentYear&&LoosePart.Supported(p.Index));
            OfficeList("Б/у детали",wx,wy+101,ww,248,offers.Length*80,()=>{
                for(int i=0;i<offers.Length;i++){
                    var part=offers[i];int cost=home.MarketPrice(part);
                    float y=wy+101+i*80;
                    Slab(wx+2,y+2,ww-22,73,paperCard,10);
                    Slab(wx+ww-349,y+21,133,33,0xffeac7,10);
                    Txt("Б/у · риск "+home.DefectRisk+"%",wx+ww-349,y+21,133,33,16,0x854406,1,TextAnchor.MiddleCenter);
                    PreviewImage(part.Icon,wx+8,y+3,68,host);
                    Txt(part.Title,wx+88,y+4,ww-447,34,19,pen,2);
                    Txt("В магазине  "+Money(part.price)+"    ·    "+part.year,wx+88,y+38,ww-447,30,17,secondary);
                    Key("Купить   "+Money(cost),wx+ww-198,y+13,162,48,()=>OSChange(()=>{
                        notice=Delivered(home.BuyUsed(part))?"Доставлено на приёмку":"Освободите стол приёмки";
                    }),accent,snow,home.balance>=cost,18,1,7).name="Б/у "+part.id;
                }
            });
            Txt(notice!=""?notice:home.resale?"Для продажи подключите ПК и пройдите Bench3D":"Соберите ПК на продажу из деталей со склада.",wx+4,wy+358,ww-205,53,18,secondary);
            Key("В магазин",wx+ww-188,wy+358,188,51,()=>{storeSlot=9;OpenApp(OSPage.Store);},accent,snow,true,19,1,8);
            return;
        }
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
        Stat(1,"Bench3D   "+home.os.score,home.ScoreBonus);
        Stat(2,"Двухканал",home.DualBonus);
        Stat(3,"Подсветка RGB",home.LightBonus);
        Stat(4,"WinOS",home.SystemBonus);
        Panel(wx+18,wy+335,col-36,1,0xc0d4e5);
        Txt("Итого",wx+19,wy+340,120,56,21,pen,1);
        Txt(Money(home.Estimate),wx+col-160,wy+340,142,56,26,accent,1,TextAnchor.MiddleRight);
        float x=wx+col+22,w=ww-col-22;
        string[] names={"Анна  ·  Для дома","Максим  ·  Для игр","Алексей  ·  Для студии"};
        w-=18;
        OfficeList("Предложения",x,wy+69,w+18,334,3*111,()=>{
        for(int i=0;i<3;i++){
            int id=i,price=home.Offer(i);
            float y=wy+69+i*111;
            Slab(x,y,w,104,paperCard,11);
            Icon(Symbol.User,x+14,y+10,27,accent);
            Txt(names[i],x+52,y+6,w-65,34,19,pen,1);
            Txt(Money(price),x+18,y+36,140,35,24,pen,1);
            Txt("Прибыль  +"+Money(price-home.spent),x+18,y+70,w-162,28,17,okGreen,1);
            Key("Продать",x+w-136,y+43,123,49,()=>SellPC(id),accent,snow,true,18,1,7).name="Продать "+id;
        }
        });
    }
}
public partial class Hands
{
    static bool OwnSpare(LoosePart p)=>p.exists&&!p.client&&!p.issued&&!p.original&&!p.uncheckedPart&&LoosePart.Supported(p.slot);
    public bool CanDiscard=>IsLoose(Held)&&OwnSpare(Part(Held))&&Part(Held).faulty;
    public bool Discard(){
        if(!CanDiscard)return false;
        Consume();return true;
    }
    public int OfferUsed(Workshop w){
        if(!IsLoose(Held)||w.sandbox||w.localPC||w.Layout!=this)return 0;
        var p=Part(Held);
        if(!OwnSpare(p)||p.faulty)return 0;
        return w.UsedPrice(p.Info.price*(p.slot==3&&p.sticks==4?2:1));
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
        loose[i]=new LoosePart{exists=true,faulty=true,partId=w.Selected(slot).id,slot=slot,high=w.choice[slot]};
        for(int level=1;level<=4;level++)for(float x=25.2f;x<34.6f;x+=1.8f){
            var p=new Placement(x,2.25f,0,level);
            if(!Valid(Item.Loose+i,p,w))continue;
            loose[i].position=p;
            return;
        }
        loose[i]=default;
    }
}
