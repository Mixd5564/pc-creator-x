using System;
using UnityEngine;
using UnityEngine.UI;
using A=UnityEngine.TextAnchor;

public partial class PCGame
{
    int catalogFilter;
    void CatalogStore(){
        float tab=(ww-248)/7;
        var filter=Key("Совместимые с ПК",wx+ww-212,wy+136,212,34,()=>{
            compatibleOnly=!compatibleOnly;storeScroll=1;notice="";Draw();
        },compatibleOnly?accent:paperCard,compatibleOnly?snow:pen,true,17,1,7);
        Icon(compatibleOnly?Symbol.Check:Symbol.Tune,8,7,20,compatibleOnly?snow:accent,filter.transform);
        for(int i=0;i<7;i++){
            int year=i==0?0:PartCatalog.Years[i-1];
            Key(year==0?"Все":year.ToString(),wx+i*(tab+5),wy+136,tab,34,()=>{
                catalogFilter=year;storeScroll=1;notice="";Draw();
            },year==catalogFilter?accent:paperCard,year==catalogFilter?snow:pen,
                home.sandbox||year<=home.CurrentYear,17,1,6).name="Год "+year;
        }
        var rows=home.ShopRows(storeSlot,catalogFilter,compatibleOnly);
        var target=home.Layout.Bench(home)==1?home:home.PersonalComputer();
        OfficeList("Каталог",wx,wy+178,ww,216,rows.Length*72,()=>{
            for(int i=0;i<rows.Length;i++){
                var part=rows[i];
                float y=wy+178+i*72;
                Slab(wx+2,y+2,ww-22,66,paperCard,9).name="SKU "+part.id;
                PreviewImage(part.Icon,wx+7,y+4,60,host);
                Txt(part.Title,wx+80,y+3,ww-438,32,21,pen,2);
                Slab(wx+80,y+35,61,26,paperTint,7);
                bool fits=target.ConflictFor(part)=="";
                Slab(wx+ww-348,y+7,136,26,fits?0xd4f6e8:0xffeac7,8);
                Txt(fits?"Совместимо":"Конфликт",wx+ww-348,y+7,136,26,16,fits?okGreen:0x8c4808,1,A.MiddleCenter);
                Txt(part.year.ToString(),wx+80,y+35,61,26,16,0x11497b,1,A.MiddleCenter);
                Txt(Tags(part),wx+149,y+32,ww-352,32,17,secondary);
                int price=home.sandbox?0:part.price;
                bool chassis=storeSlot==9;
                Key(home.sandbox&&chassis?"Выбрать":"Купить   "+Money(price),wx+ww-198,y+6,169,36,()=>OSChange(()=>{
                    if(chassis&&home.sandbox){
                        if(home.step>5&&home.Selected(5).RadiatorSize>part.radiator){notice="Сначала снимите СЖО";return;}
                        home.caseId=part.id;notice=part.Title;return;
                    }
                    bool bought=chassis?home.BuyCase(part):home.Buy(part);
                    notice=Delivered(bought)?"Доставлено на приёмку":"Освободите стол приёмки";
                }),accent,snow,home.balance>=price&&(!chassis||home.sandbox||home.job<0),18,1,7).name="Купить "+i;
                Txt("На складе: "+home.Personal.Count(part),wx+ww-198,y+42,169,24,16,secondary,1,A.MiddleCenter);
            }
            if(rows.Length==0)Txt("Нет моделей по выбранным фильтрам",wx,wy+217,ww-20,56,19,secondary,1,A.MiddleCenter);
        });
        string source=home.Layout.Bench(home)==1?"ПК на верстаке":"Личный ПК";
        Txt(notice!=""?notice:"Моделей  "+rows.Length+(compatibleOnly?"     /     "+source:""),wx+3,wy+395,ww-6,28,17,secondary);
    }
    void EraRow(){
        float y=wy+308;
        int next=home.NextYear;
        string[] unlocks={"","LGA1155 · DDR3 · SATA SSD","AM4 · DDR4 · M.2 · GTX 1080",
            "X570 · СЖО 240 · RTX 3080","AM5 · DDR5 · СЖО 360","LGA1851 · RTX 5090 · PCIe 5"};
        Slab(wx,y,ww,106,paperTint,10);
        string status=home.sandbox?"Все 120 деталей доступны":next==0?"Все эпохи открыты":
            "Заказы "+Math.Min(home.EraJobs,6)+"/6   ·   "+(home.room>0?"Мастерская открыта":"Расширьте гараж");
        Txt(home.CurrentYear+"   /   "+status,wx+16,y+5,ww-290,36,19,pen,1);
        float fraction=home.sandbox||next==0?1:Mathf.Clamp01(home.EraJobs/6f);
        Box(wx+16,y+46,ww-315,6,0xb5c9db,1,3);
        if(fraction>0)Box(wx+16,y+46,(ww-315)*fraction,6,accent,1,3);
        string detail="В день  "+Money(home.Daily)+"    /    "+(next==0?"Финальная эпоха":unlocks[home.EraIndex+1]);
        Txt(home.job>=0&&!home.sandbox?"Завершите текущий заказ":detail,wx+16,y+58,ww-290,38,17,secondary);
        if(home.sandbox&&next==0)next=2008;
        if(next>0)Key("Перейти в "+next,wx+ww-266,y+25,248,54,()=>OSChange(()=>{
            int before=home.AwardMask;
            if(home.sandbox)home.SetSandboxYear(next);
            else if(!home.AdvanceEra())return;
            if(before!=home.AwardMask)vibration.Pulse(30);
            game.startYear=home.CurrentYear;
            catalogFilter=0;storeScroll=1;
            progress.Record(home);
        }),accent,snow,home.sandbox||home.CanAdvance,19,1,8);
    }

    // The full shelf keeps model identity through preview, animation and installation.
    void CatalogShelf(ScrollRect scroll,float stride,int slot){
        var owner=game.localPC?home:game;
        var list=Array.FindAll(PartCatalog.All,p=>p.Index==slot&&
            (game.localPC||game.resale?owner.Personal.Count(p)>0:owner.Unlocks(p)));
        int Rank(PartInfo p)=>p.year==owner.CurrentYear?int.MaxValue:p.year;
        Array.Sort(list,(a,b)=>a.year==b.year?a.price.CompareTo(b.price):Rank(b).CompareTo(Rank(a)));
        if(pending&&game.pick!=null)list=new[]{game.pick};
        scroll.content=Element("Полка",0,0,stride*list.Length,165,scroll.viewport);
        if(list.Length==0)Txt("Нет деталей на складе",10,10,stride,110,21,muted,1,A.MiddleCenter,scroll.viewport);
        for(int i=0;i<list.Length;i++){
            var p=list[i];
            var prior=game.pick;
            game.pick=p;
            string reason=game.localPC?owner.Personal.Conflict(p,owner.Personal.missing):game.Problem(p.Pro);
            if(game.localPC&&p.RadiatorSize>game.Case.radiator)reason="Нет места для СЖО";
            if(game.localPC&&!caseOpen)reason="Откройте корпус";
            int cost=game.localPC||game.resale?owner.Personal.Count(p):game.Cost(p.Pro);
            string conflict=game.ConflictFor(p);
            game.pick=prior;
            var button=Btn("",0,0,stride-15,146,()=>{
                if(pending){pending=false;game.pick=null;Draw();return;}
                game.pick=p;pro=p.Pro;pending=true;summaryOpen=componentList=false;notice="";Draw();
            },false,reason=="");
            button.name="Деталь "+(i+1);
            var t=button.GetComponent<RectTransform>();
            t.SetParent(scroll.content,false);t.anchoredPosition=new Vector2(4+i*stride,-9);
            CardSkin(button.GetComponent<Image>());
            PreviewImage(p.Icon,17,8,96,t);
            Txt(p.year.ToString(),10,111,110,26,17,blue,1,A.MiddleCenter,t);
            Txt(p.Title,127,7,stride-158,35,20,white,1,A.MiddleLeft,t);
            float left=127;
            foreach(string tag in Tags(p).Split('·')){
                var text=tag.Trim();
                float size=Mathf.Min(stride-35-left,24+text.Length*9);
                if(size<36)break;
                Tile(left,45,size,27,mid,1,t,7);
                Txt(text,left,45,size,27,16,blue,1,A.MiddleCenter,t);
                left+=size+6;
            }
            Txt(game.localPC||game.resale?"На складе  × "+cost:Money(cost),127,76,stride-158,27,18,good,1,A.MiddleLeft,t);
            string status=pending?"Изменить выбор":conflict!=""?conflict:reason==""?"Подходит":reason;
            int color=pending?blue:conflict!=""||reason!=""?danger:good;
            Icon(pending?Symbol.Undo:conflict!=""||reason!=""?Symbol.Close:Symbol.Check,126,109,23,color,t);
            Txt(status,156,103,stride-186,34,17,color,1,A.MiddleLeft,t);
        }
    }
}
