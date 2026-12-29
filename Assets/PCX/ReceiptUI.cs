using UnityEngine;
using A=UnityEngine.TextAnchor;

public partial class PCGame
{
    void RatingBadge(float x,float y){
        Pill(x,y,102,37,0xffedbe);
        Icon(Symbol.Star,x+11,y+7,23,0xba6907);
        Txt(home.RatingLabel,x+39,y,54,37,21,0x864707,2,A.MiddleCenter);
    }
    void VipCard(float y){
        float x=wx+3,w=ww-26;
        Card(x,y+2,w,123,0xfff6dd);
        Pill(x+1,y+10,6,107,0xf5a314);
        Pill(x+19,y+13,76,32,0xffc247);
        Icon(Symbol.Star,x+25,y+19,19,0x753a00);
        Txt("VIP",x+48,y+11,45,36,17,0x703400,2);
        Txt(home.VipName,x+107,y+8,w-346,41,21,pen,2);
        Txt("Тихий ПК   /   Bench3D ≥ "+home.MailTarget(9)+"   /   до "+home.NoiseLimit+" дБА",x+21,y+49,w-262,34,19,pen,1);
        Txt("RGB Sync • "+home.VipTint+" / Статика     До "+home.HeatLimit(9)+" °C",x+21,y+83,w-262,31,17,0x80510c,1);
        Txt("Работа   +22%",x+w-222,y+6,203,26,16,0x80510c,1,A.MiddleCenter);
        Txt("+"+Money(home.VipLabor),x+w-222,y+29,203,38,28,0x895100,2,A.MiddleCenter);
        Key("Взять заказ",x+w-215,y+69,190,46,()=>{
            if(Delivered(home.StartVip())){Save();Go(Page.Room);}
            else {notice="Освободите стол приёмки";Draw();}
        },0xa95908,snow,true,18,1,8).name="Принять VIP";
    }
    void RepairHelp(Workshop owner,float x,float y,float width){
        bool bank=owner.debt==0;
        bool mail=owner==home;
        Txt(bank?"Не хватает на детали?":"Отказ не снизит рейтинг",x,y,width,34,18,mail?pen:white,1,A.MiddleCenter);
        Key(bank?"Взять кредит   $1000":"Отказаться без штрафа",x,y+40,width,53,()=>{
            if(bank){if(owner.debt==0)owner.Credit();Save();Draw();return;}
            orderOpen=false;confirmCancel=true;Draw();
        },bank?primary:stopRed,onAccent,true,18,1,10);
    }

    void OrderReceipt(Workshop.Review r){
        float x=W/2-510,y=Y+40;
        Tile(x,y,1020,640,dark,1,null,26).name="Чек заказа";
        Circle(x+33,y+27,62,good,.18f);
        Icon(Symbol.Check,x+47,y+41,34,good);
        Txt("ЗАКАЗ № "+game.done+"   /   ВЫПОЛНЕН",x+114,y+22,516,31,16,good,2);
        Txt(r.order,x+114,y+52,488,47,30,white,2);
        Txt(r.client,x+593,y+25,388,39,22,white,1,A.MiddleRight);
        for(int i=0;i<5;i++)Icon(Symbol.Star,x+834+i*31,y+66,26,i<r.stars?amber:line);
        Panel(x+34,y+112,952,1,line);
        float b=y+134;
        void Line(string label,int amount,bool total=false){
            int color=total?(amount<0?danger:good):white;
            Txt(label,x+36,b,345,46,total?22:19,total?white:muted,1);
            Txt((total&&amount>=0?"+":"")+Money(amount),x+376,b,126,46,total?25:21,color,2,A.MiddleRight);
            b+=47;
        }
        Line("Оплата работы",r.work);
        Line("Компенсация деталей",r.parts);
        Line(r.diagnosis&&r.bonus>0?"Точная диагностика  +8%":"Бонус за качество",r.bonus);
        Line("Затраты на детали",-expense);
        Line("Расходы за день",-charges);
        Panel(x+36,b+4,466,1,line);b+=12;
        Line("Чистая прибыль",profit,true);
        Line("Итоговый баланс",game.balance);
        float d=x+539;
        Card(d,y+135,447,159,mid,1,17);
        Txt("ОТЗЫВ КЛИЕНТА",d+21,y+151,404,32,16,accentText,2);
        Txt(r.comment,d+21,y+188,401,87,21,white,1);
        Card(d,y+311,447,151,mid,1,17);
        if(r.score>0){
            Txt("BENCH3D",d+21,y+323,178,30,16,muted,2);
            Txt(r.score+" pts",d+21,y+351,207,50,29,white,2);
            Txt("От стока  "+(r.delta>0?"+":"")+r.delta,d+205,y+355,217,40,19,accentText,1,A.MiddleRight);
            Icon(Symbol.Fan,d+21,y+410,26,blue);
            Txt("Пик  "+r.peak+" °C       Шум  "+r.noise+" дБА",d+60,y+400,366,46,20,white,1);
        }else{
            Txt("ПРОВЕРКА ЗАКАЗА",d+21,y+325,403,35,16,muted,2);
            for(int i=0;i<Mathf.Min(3,receiptItems.Count);i++){
                Icon(Symbol.Check,d+22,y+365+i*29,21,good);
                Txt(receiptItems[i],d+54,y+360+i*29,374,29,18,white,1);
            }
        }
        Icon(Symbol.Star,x+36,y+499,26,amber);
        Txt("Рейтинг мастерской   "+game.RatingLabel,x+73,y+485,364,54,21,white,1);
        int next=Mathf.Max(0,6-game.EraJobs);
        string era=game.NextYear==0?"Последняя эпоха":next>0?"До эпохи "+game.NextYear+"   •   Заказов осталось  "+next:
            game.room<1?"Для новой эпохи расширьте гараж":"Доступна эпоха "+game.NextYear;
        Txt(era,x+442,y+485,541,54,20,accentText,1,A.MiddleRight);
        Btn("Продолжить",x+34,y+548,952,62,()=>Go(Page.Room),true,true,23,"Success");
    }
}