using UnityEngine;
using A=UnityEngine.TextAnchor;

public partial class Workshop
{
    [SerializeField] int seenTools;
    public bool FirstToolVisit(int bit){
        if((seenTools&bit)!=0)return false;
        seenTools|=bit;
        return true;
    }
}

public partial class PCGame
{
    bool showNews,updateBanner;
    int tip;
    void ToolTip(){
        if(!Persistent)return;
        int tool=thermal?1:page!=Page.Monitor||minimized||OS.NoVideo?0:OS.page==OSPage.Bios?2:OS.page==OSPage.Tune?4:0;
        if(tip!=tool){
            tip=0;
            if(tool==0||!(home??game).FirstToolVisit(tool))return;
            tip=tool;
            Save();
        }
        if(tip==0)return;
        string title=tip==1?"Тепловизор":tip==2?"BIOS":"TuneX";
        string text=tip==1?"Запустите Bench3D. Красные зоны покажут перегрев.":
            tip==2?"Настройте память и вентиляторы. Сохраните изменения по F10.":
            "Меняйте частоты малыми шагами. Проверяйте каждый шаг в Bench3D.";
        float x=(L+R)/2-406,y=Y+92;
        Card(x,y,812,92,0x101f39,.98f,16);
        Icon(Symbol.Book,x+18,y+28,34,cyan);
        Txt(title,x+68,y+9,569,33,19,cyan,2);
        Txt(text,x+68,y+40,571,43,17,snow,1);
        Key("Понятно",x+655,y+19,141,54,()=>{tip=0;Draw();},electric,snow,true,18,1,11);
    }
    void News(){
        Panel(0,0,W,H,0x040608,.8f).raycastTarget=true;
        float x=(L+R)/2-398,y=Y+95;
        Card(x,y,796,530,dark,1,24);
        Txt("Новое в v0.8.0",x+37,y+20,724,76,34,white,2);
        void Row(int index,Symbol glyph,string title,string text){
            float top=y+106+index*104;
            Icon(glyph,x+38,top+18,36,accentText);
            Txt(title,x+99,top,657,39,22,white,1);
            Txt(text,x+99,top+39,657,54,19,muted,0,A.UpperLeft);
        }
        Row(0,Symbol.Target,"Диагностика и настройка","Найдите неисправность тепловизором. Сравните результаты до и после настройки BIOS и TuneX.");
        Row(1,Symbol.Star,"Отзывы и VIP-заказы","Точная диагностика приносит бонус 8%. С рейтингом от 4.5 в Почте появляются особые заказы.");
        Row(2,Symbol.Camera,"Мастерская и фото","Настройте RGB Sync, украсьте гараж и снимите свой ПК в фоторежиме. На Android 10+ снимки попадают в Галерею.");
        Btn("Понятно",x+36,y+437,724,64,()=>{showNews=false;Draw();},true);
    }
}