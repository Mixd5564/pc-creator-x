using System;
using UnityEngine;

public partial class Workshop
{
    static int Percent(int price,int rate)=>(price*rate+50)/100;
    int Rate(int arcade,int standard,int realistic)=>Real?realistic:Manual?standard:arcade;
    int LaborRate(int standard)=>Percent(standard,Rate(115,100,85))+workers*ExtraLabor;
    public static int Capital(AssemblyDifficulty mode)=>mode==AssemblyDifficulty.Arcade?750:mode==AssemblyDifficulty.Standard?550:400;
    public int RentToday=>Catalog?Percent(35+EraIndex*10+room*25,Rate(85,100,120)):Rent[room];
    public int Wage=>Catalog?65+EraIndex*9:45;
    public int Interest=>Catalog?Rate(18,22,28):15;
    public int ExtraLabor=>Wage*2/5;
    public int BreakEven=>(Wage+ExtraLabor-1)/ExtraLabor;
    public int Salary=>workers*Wage;
    public int Daily=>RentToday+Salary+(debt>0?Interest:0);
    public bool Repay(int amount){
        if(amount<=0||amount>debt||amount>balance)return false;
        debt-=amount;balance-=amount;return true;
    }
    public int UsedPrice(int price)=>price*Rate(65,60,55)/100;
    public int MarketPrice(PartInfo p){
        int discounted=Percent(p.price,80-5*((p.Index+day)%4));
        return Math.Clamp(discounted,(p.price*65+99)/100,p.price*80/100);
    }
    public int DefectRisk=>Rate(8,14,20);
    public bool BuyUsed(PartInfo p){
        if(!Catalog||sandbox||p==null||!Unlocks(p)||!LoosePart.Supported(p.Index))return false;
        int cost=MarketPrice(p);
        if(balance<cost||!Layout.Deliver(this,p.Index,p.Pro,false,p.id,true,UnityEngine.Random.Range(0,100)<DefectRisk))return false;
        balance-=cost;
        return true;
    }
    public int Consumable(int slot)=>slot==2?12:15+2*EraIndex;
}
