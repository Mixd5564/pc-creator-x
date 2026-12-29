using UnityEngine;
using A=UnityEngine.TextAnchor;

public partial class Workshop
{
    [SerializeField] int awards,ownedDecor,shownDecor,bestBench;
    public bool tuningCrash;
    public static readonly string[] Diplomas={"Первая сборка","10 выполненных заказов","Идеальный диагност","Мастер разгона","Тихий инженер","Покоритель эпох","Рекордсмен Bench3D"};
    public static readonly string[] Furnishings={"Коврик Pro","Неон PCX LAB","Схемы ПК","Органайзер","Свет в гостиной"};
    public static readonly int[] Prices={350,900,450,650,750};
    public int Record=>bestBench;
    public bool Awarded(int i)=>(awards&(1<<i))!=0;
    public bool Owned(int i)=>(ownedDecor&(1<<i))!=0;
    public bool Visible(int i)=>Owned(i)&&(shownDecor&(1<<i))!=0;
    public bool ChangeDecor(int i){
        if((uint)i>=Prices.Length||sandbox)return false;
        if(!Owned(i)){
            if(balance<Prices[i])return false;
            balance-=Prices[i];
            ownedDecor|=1<<i;
        }
        shownDecor^=1<<i;
        return true;
    }
    public int AwardMask=>awards;
    void Award(int i){if(!sandbox&&!localPC)awards|=1<<i;}
    public void RecordBench(int score){
        if(sandbox||score<=bestBench)return;
        bestBench=score;Award(6);
    }
    public void RestoreAwards(){
        if(done>=10)Award(1);
        if(eraStart>0&&CurrentYear==2026)Award(5);
        RecordBench(Mathf.Max(os?.lastScore??0,Personal.disk?.lastScore??0));
    }
    void AwardOrder(){
        if(resale||sandbox)return;
        if(job==0)Award(0);
        if(done+1>=10)Award(1);
        if(Detective&&Bonus>0)Award(2);
        if(job==8&&!tuningCrash)Award(3);
        if(job==9)Award(4);
        RecordBench(os.score);
    }
}

public partial class PCGame
{
    bool decorTab;
    string StaffDetails=>"+"+Money(home.ExtraLabor)+"/заказ    −"+Money(home.Wage)+"/день    •    Окупается с "+home.BreakEven+" заказов/день";
    void DecorUI(){
        Card(wx,wy+60,ww,53,paperCard);
        Icon(Symbol.User,wx+12,wy+70,32,accent);
        Txt("Сотрудник    "+StaffDetails,wx+55,wy+60,ww-63,53,18,pen,1);
        float left=ww*.52f,right=ww-left-12,x=wx+left+12;
        Card(wx,wy+123,left,295,paperCard);
        Card(x,wy+123,right,295,paperCard);
        string[] criteria={"Сдать ПК",Mathf.Min(10,home.done)+" / 10","Бонус 8%","Без BSOD","Сдать заказ","Открыть 2026",home.Record>0?home.Record+" pts":"Пройти тест"};
        int count=0;
        for(int i=0;i<7;i++){
            float y=wy+168+i*35;
            bool earned=home.Awarded(i);
            if(earned)count++;
            Icon(earned?Symbol.Check:Symbol.Board,wx+14,y+6,21,earned?okGreen:secondary);
            Txt(Workshop.Diplomas[i],wx+44,y,left-156,32,17,earned?pen:secondary,1);
            Txt(earned&&i!=6?"Готово":criteria[i],wx+left-114,y,101,32,15,earned?okGreen:secondary,1,A.MiddleRight);
        }
        Txt("Зал славы     "+count+" / 7",wx+15,wy+127,left-30,39,20,accent,2);
        Txt("Декор гаража",x+16,wy+127,right-32,39,20,accent,2);
        for(int i=0;i<5;i++){
            int id=i,price=Workshop.Prices[i];
            bool bought=home.Owned(i),visible=home.Visible(i);
            float y=wy+168+i*49;
            Txt(Workshop.Furnishings[i],x+16,y,right-159,43,18,pen,1);
            Key(visible?"Скрыть":bought?"Показать":Money(price),x+right-137,y,124,43,()=>OSChange(()=>home.ChangeDecor(id)),
                visible?okGreen:accent,snow,bought||home.balance>=price,17,1,9).name="Декор "+id;
        }
    }
}
