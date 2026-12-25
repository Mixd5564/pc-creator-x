using UnityEngine;
using UnityEngine.UI;

public partial class PCGame
{
    static readonly string[] Modes={"Аркадный (Лёгкий)","Стандартный (Средний)","Реалистичный (Высокий)"};
    static readonly string[] Description={"Установка и снятие в одно касание","Стекло, подсветка слотов и термопаста","Винты, защёлка сокета и порты питания"};
    CareerProgress progress;
    AssemblyDifficulty difficulty,draft;
    int selectedYear;
    bool replaceCareer,applying;
    float amount;
    Vector2 fingerPos;
    Text pasteLabel;
    TouchArea assemblyTouch;

    void SetMode(AssemblyDifficulty mode){
        difficulty=mode;
        career.SetDifficulty(mode);
        free.SetDifficulty(mode);
        Save();Draw();
    }
    void NewCareer(){
        draft=difficulty;selectedYear=Workshop.FirstYear;replaceCareer=false;
        Go(Page.Create);
    }
    void CareerSetup(){
        Heading("Новая карьера");
        float midX=(L+R)/2;
        bool unlocked=progress.Unlocked(selectedYear);
        Txt("Год старта",L,Y+111,R-L,48,25,muted,1,TextAnchor.MiddleCenter);
        void ChangeYear(int delta){
            selectedYear=Mathf.Clamp(selectedYear+delta,Workshop.FirstYear,Workshop.LastStartYear);
            replaceCareer=false;Draw();
        }
        ActionIcon("Предыдущий год",Symbol.Previous,midX-228,Y+181,78,()=>ChangeYear(-1),false,selectedYear>Workshop.FirstYear);
        ActionIcon("Следующий год",Symbol.Next,midX+150,Y+181,78,()=>ChangeYear(1),false,selectedYear<Workshop.LastStartYear);
        Txt(selectedYear.ToString(),midX-146,Y+154,292,118,76,unlocked?white:muted,2,TextAnchor.MiddleCenter);
        Txt(unlocked?"Январь   /   Начало карьеры":"Дойдите до "+selectedYear,L,Y+271,R-L,52,22,
            unlocked?blue:accentText,1,TextAnchor.MiddleCenter);
        Panel(L,Y+338,R-L,1,line);
        Txt("Сложность сборки",L,Y+354,540,48,26,white,1);
        for(int i=0;i<3;i++){
            int id=i;
            float width=(R-L-24)/3;
            Btn(Modes[i],L+(width+12)*i,Y+412,width,75,()=>{
                draft=(AssemblyDifficulty)id;replaceCareer=false;Draw();
            },i==(int)draft,true,21);
        }
        Txt(Description[(int)draft]+". Оплата одинакова во всех режимах.",L,Y+498,R-L,54,22,blue,1);
        Txt(replaceCareer?"Текущая карьера будет заменена. Открытые годы сохранятся.":"3 заказа за месяц   /   36 заказов за год",
            L,Y+584,R-L-404,81,22,replaceCareer?accentText:muted,1);
        Btn(replaceCareer?"Заменить карьеру":"Начать в "+selectedYear,R-384,Y+584,384,81,()=>{
            if(career.Started&&!replaceCareer){replaceCareer=true;Draw();return;}
            career=progress.Start(selectedYear,draft);
            difficulty=draft;free.SetDifficulty(draft);Save();Play(false);
        },true,unlocked);
    }

    int inspected=-1;
    bool comparing;
    string Comparison(int index,bool high){
        var part=PartCatalog.Get(index,high);
        var other=PartCatalog.Get(index,!high);
        if(part==other)return part.specLine;
        int price=part.price-other.price,watts=part.Watts-other.Watts;
        return "К "+other.tier+"   "+(price>0?"+":"")+Money(price)+
            (watts==0?"":"   /   "+(watts>0?"+":"")+watts+" Вт");
    }
    void RGBButton(float x,float y,float width,bool desktop){
        int bg=desktop?0x213a59:ink;
        var b=Btn("",x,y,width,56,()=>{OS.CycleRGB();Save();Draw();});
        b.name="RGB";
        b.GetComponent<Image>().color=C(bg);
        Circle(14,15,26,0x71879f,1,b.transform);
        Circle(17,18,20,0xffffff,1,b.transform).color=VirtualOS.LightColor(OS.rgbMode,Time.time);
        Txt("RGB  "+OS.rgbMode,49,0,width-81,56,19,0xffffff,1,TextAnchor.MiddleLeft,b.transform);
        Icon(Symbol.Next,width-31,17,22,0xc3deff,b.transform);
    }
    void InstalledInfo(){
        var part=game.Selected(inspected);
        var info=Btn("",L,Y+111,390,93,()=>{inspected=-1;Draw();});
        info.name="Установлено";
        PreviewImage(part.Icon,9,7,78,info.transform);
        Txt("Установлено   /   "+part.tier,99,5,280,27,17,blue,1,TextAnchor.MiddleLeft,info.transform);
        Txt(part.Title,99,30,279,30,21,white,1,TextAnchor.MiddleLeft,info.transform);
        Txt(Comparison(inspected,game.choice[inspected]),99,59,277,28,18,muted,1,TextAnchor.MiddleLeft,info.transform);
    }
    void PartOptions(float y){
        float x=L+240,width=R-x;
        var viewport=Panel(x,y+13,width,165,ink,0);
        viewport.raycastTarget=true;
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal=true;scroll.vertical=false;
        scroll.viewport=viewport.rectTransform;
        int count=game.HasOption&&!pending?2:1;
        float stride=Mathf.Clamp(width/2,454,536);
        scroll.content=Element("Полка",0,0,stride*count,165,viewport.transform);
        void CardAt(int index,bool high){
            var card=Card(high);
            var rect=card.GetComponent<RectTransform>();
            rect.SetParent(scroll.content,false);
            rect.anchoredPosition=new Vector2(4+index*stride,-9);
            rect.sizeDelta=new Vector2(stride-15,146);
            Tile(9,8,5,129,high?0xb790ff:0x50c5fc,1,rect,2);
        }
        CardAt(0,pending&&pro);
        if(count==2)CardAt(1,true);
        if(pending){
            Txt(comparing?Comparison(game.Part,pro):"Коснитесь зелёной метки",x+stride+9,y+34,width-stride-18,54,22,blue,1);
            Btn("Изменить выбор",x+stride+9,y+98,width-stride-18,62,()=>{pending=comparing=false;notice="";Draw();});
        }
    }
    Button Card(bool high){
        var item=PartCatalog.Get(game.Part,high);
        string reason=game.Real?"":game.Problem(high);
        var button=Btn("",0,0,407,138,()=>{
            if(pending){comparing=!comparing;Draw();}
            else {comparing=false;Choose(high);}
        },false,reason=="");
        button.name=high?"Деталь 2":"Деталь 1";
        var t=button.transform;
        int accent=high?0xffab5a:0x79cbff;
        Tile(17,12,119,120,high?0x463124:0x203851,1,t,14);
        PreviewImage(item.Icon,24,13,104,t);
        Txt(item.tier.ToUpperInvariant(),18,107,116,24,17,accent,2,TextAnchor.MiddleCenter,t);
        Txt(item.Title,142,8,253,34,22,white,2,TextAnchor.MiddleLeft,t);
        Txt(item.specLine,142,41,251,29,19,muted,1,TextAnchor.MiddleLeft,t);
        Txt(item.year+" г.",142,71,95,26,18,muted,1,TextAnchor.MiddleLeft,t);
        Txt(Money(item.price),288,86,104,42,25,white,2,TextAnchor.MiddleRight,t);
        if(!game.Real){
            bool ok=reason=="";
            Tile(141,99,146,29,ok?0x164637:0x622932,1,t,9);
            Txt(ok?"Подходит":reason,144,99,140,29,17,ok?0x89ffca:0xffb4b6,1,TextAnchor.MiddleCenter,t);
        }else Txt(pending?"Выбрано":"Выбрать",142,99,142,29,18,accentText,1,TextAnchor.MiddleLeft,t);
        return button;
    }

    string Instruction(){
        if(game.Screwing){
            string part=game.fastenerPart==Workshop.Glass?"стекла":new[]{"платы","","","","SSD","","GPU","БП"}[game.fastenerPart];
            return (game.Loosening?"Открутите":"Закрутите")+(game.ScrewCount==1?" винт ":" винты ")+part+" ("+game.ScrewProgress+"/"+game.ScrewCount+")";
        }
        if(game.Wiring){
            bool reverse=game.action==AssemblyAction.Disconnect;
            return (reverse?"Отключите ":"Подключите ")+Workshop.Leads[game.wire]+"\n"+
                (!game.portSelected?"Коснитесь порта БП":game.wire==2?"Коснитесь порта GPU":"Коснитесь порта на плате");
        }
        switch(game.action){
            case AssemblyAction.RemoveGlass:return "Снимите боковое стекло";
            case AssemblyAction.InstallGlass:return "Установите боковое стекло";
            case AssemblyAction.CloseLatch:return "Закройте защёлку сокета";
            case AssemblyAction.OpenLatch:case AssemblyAction.ReleaseCpu:return "Откройте защёлку сокета";
            case AssemblyAction.Paste:return "Удерживайте палец на CPU";
            default:return "Коснитесь зелёной метки";
        }
    }
    void BenchInput(float bottom){
        var view=Panel(0,Y+76,W,bottom-Y-76,ink,0);
        view.raycastTarget=true;
        assemblyTouch=view.gameObject.AddComponent<TouchArea>();
        assemblyTouch.captured=()=>airGesture||applying;
        assemblyTouch.onPosition=p=>{
            fingerPos=p;
            if(!busy&&game.CanSpray&&rig.DustHit(p,game)>=0)airGesture=true;
            if(!busy&&!applying&&game.action==AssemblyAction.Paste&&rig.Hit(p)==0){
                applying=true;amount=0;fx.Play("paste");
            }
        };
        assemblyTouch.onPinch=scale=>{if(!busy)rig.Adjust(0,scale);};
        assemblyTouch.onSwipe=delta=>{
            if(!busy&&!applying&&!airGesture)rig.Adjust(-delta.x*.18f/S,1);
        };
        assemblyTouch.onTap=p=>{
            if(busy)return;
            if(!game.Cleaning&&rig.OnScreen(p)){PowerMonitor();return;}
            if(game.Cleaning&&game.action==AssemblyAction.Select)return;
            if((!game.Cleaning&&!game.Hardware)||game.action==AssemblyAction.Paste)return;
            int index=rig.Hit(p);
            if(index<0){
                if(game.Cleaning)return;
                int hit=rig.Inspect(p);
                if(hit!=inspected){inspected=hit;Draw();}
                return;
            }
            if(pending)Apply();
            else if(game.action!=AssemblyAction.Select)StartCoroutine(Operate(index));
        };
        assemblyTouch.onRelease=()=>{
            if(airGesture){StopSpray();Save();if(game.DustProgress>=.95f)Draw();return;}
            if(!applying)return;
            applying=false;
            if(amount>0&&game.FinishPaste(amount))Changed();
            else {notice=game.Problem(false);Draw();}
        };
    }
    void ApplyPaste(float delta){
        if(!applying||rig.Hit(fingerPos)!=0)return;
        amount=Mathf.Min(1,amount+delta*.60f);
        rig.Paste(amount);
        pasteLabel.text=Mathf.RoundToInt(amount*100)+"%   /   Оптимум 60–95%";
        bar.rectTransform.sizeDelta=new Vector2(guideWidth*amount,8);
        bar.color=C(amount>.98f?0xff5757:amount>=.6f&&amount<=.95f?0x54f794:gold);
    }
    System.Collections.IEnumerator Operate(int index){
        busy=true;
        if(game.Screwing&&!game.Loosening)vibration.Pulse(15);
        else if(game.action==AssemblyAction.OpenLatch||game.action==AssemblyAction.CloseLatch||
                game.action==AssemblyAction.ReleaseCpu||game.action==AssemblyAction.InstallGlass)vibration.Pulse(25);
        fx.Play(game.Screwing?"screw":"slot_snap");
        yield return rig.Animate(game,index);
        busy=false;
        int target=game.Wiring?game.wire*2+(game.portSelected?1:0):index;
        if(game.Interact(target))Changed();
    }
    void Changed(){
        inspected=-1;comparing=false;pending=false;pro=false;notice="";
        Save();Draw();
    }
}
