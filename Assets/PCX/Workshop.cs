using System;
using UnityEngine;

[Serializable]
public class Workshop
{
    public static readonly string[] Rooms={"Гараж","Мастерская","Сервисный центр","Компания"};
    public static readonly int[] Rent={20,55,110,210}, Investment={900,2400,5200};
    public static readonly string[] Jobs={"Сборка ПК","Чистка от пыли","Установка ПО","Удаление вирусов","Замена видеокарты"};
    public static readonly string[] Parts={"Материнская плата","Процессор","Термопаста","Оперативная память","Накопитель","Кулер","Видеокарта","Блок питания","Кабели питания"};
    public static readonly string[] Basic={"ASYS B650  •  AM5","AMDZ Ryzen 5 7600","Arctik MX-6","Kington 16 ГБ","Samsang 980  •  1 ТБ","DeepKool AK400","NVIDEA RTX 4060","Corsir 650 Вт","ATX 24 pin + PCIe"};
    public static readonly string[] Pro={"ASYS B760  •  LGA 1700","Intal Core i5-14400","Arctik MX-6","Kington 32 ГБ","Samsang 990  •  2 ТБ","DeepKool AK620","NVIDEA RTX 4080","Corsir 850 Вт","ATX 24 pin + PCIe"};
    static readonly int[] Low={119,179,6,49,65,35,295,65,0}, High={139,205,6,89,129,69,799,119,0};
    public static readonly string[] Software={"Драйвер чипсета","Драйвер видеокарты","Редактор фотографий"};
    public static readonly string[] Threats={"Рекламное расширение","Ложное обновление","Вредоносный автозапуск"};
    public int balance=1300,day=1,room,workers,debt,done,job=-1,step,spent;
    public bool sandbox;
    public bool[] choice=new bool[9];
    public int Part => job==4?6:step;
    public bool Hardware => job==0||job==4;
    public int Steps => job==0?9:job==4?1:job==3?4:3;
    public bool Ready => step>=Steps;
    public int Salary => workers*45;
    public int Daily => Rent[room]+Salary+(debt>0?15:0);
    public int Upkeep => (done+1)%3==0?Daily:0;
    public bool Premium => !sandbox&&day%2==0;
    public int Fee(int id) => new[]{1150,125,155,205,510}[id]+room*90+workers*35+
        (Premium?(id==0?810:id==4?660:0):0);
    public int Cost(bool high) => sandbox?0:(high?High:Low)[Part];
    public bool HasOption => Hardware&&!Ready&&Low[Part]!=High[Part];
    public string Problem(bool high){
        if(!Hardware||Ready)return "";
        if(Part==1&&choice[0]!=high)return "Сокет не подходит к плате";
        if(Premium&&!high&&(Part==3||Part==6))return "Клиенту нужна старшая модель";
        if(Part==7&&choice[6]&&!high)return "Для RTX 4080 нужно 850 Вт";
        if(Cost(high)>balance)return "Недостаточно денег";
        return "";
    }
    public void StartJob(int type){
        if(job>=0||type<0||type>4)return;
        job=type;spent=step=0;choice=new bool[9];
    }
    public bool Fit(bool high=false){
        if(job<0||Ready||Problem(high)!="")return false;
        if(Hardware){
            int price=Cost(high);
            choice[Part]=high;
            spent+=price;
            balance-=price;
        }
        step++;return true;
    }
    public void Undo(){
        if(job<0||step==0||!Hardware)return;
        step--;
        int price=Cost(choice[Part]);
        balance+=price;spent-=price;
        choice[Part]=false;
    }
    public void Cancel(){
        if(job<0)return;
        balance+=spent;spent=step=0;job=-1;choice=new bool[9];
    }
    public int Complete(){
        if(job<0||!Ready||sandbox)throw new InvalidOperationException();
        int received=Fee(job)-Upkeep;
        balance+=received;
        int net=received-spent;
        if(++done%3==0) day++;
        job=-1;spent=step=0;return net;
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
