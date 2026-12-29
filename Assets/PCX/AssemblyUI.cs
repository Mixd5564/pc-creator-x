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
            selectedYear=PartCatalog.Years[Mathf.Clamp(System.Array.IndexOf(PartCatalog.Years,selectedYear)+delta,0,5)];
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
        Txt(Description[(int)draft]+"   ·   Стартовый капитал  "+Money(Workshop.Capital(draft)),L,Y+498,R-L,54,22,blue,1);
        Txt(replaceCareer?"Текущая карьера будет заменена. Открытые годы сохранятся.":"6 заказов и расширение мастерской",
            L,Y+584,R-L-404,81,22,replaceCareer?accentText:muted,1);
        Btn(replaceCareer?"Заменить карьеру":"Начать в "+selectedYear,R-384,Y+584,384,81,()=>{
            if((career.Started||careerSlot.Blocked)&&!replaceCareer){replaceCareer=true;Draw();return;}
            careerSlot.ConfirmReplacement();
            career=progress.Start(selectedYear,draft);
            difficulty=draft;free.SetDifficulty(draft);SaveNow();Play(false);
        },true,unlocked);
    }

    int inspected=-1;
    bool comparing;
    string Comparison(int index,bool high){
        var part=game.Candidate(index,high);
        var other=game.Candidate(index,!high);
        if(index==3)return game.RamInfo;
        if(part==other)return part.specLine;
        int price=part.price-other.price,watts=part.Watts-other.Watts;
        return "К "+other.tier+"   "+(price>0?"+":"")+Money(price)+
            (watts==0?"":"   /   "+(watts>0?"+":"")+watts+" Вт");
    }
    void RamControls(float y){
        Btn("ОЗУ  × "+game.RamCount+"   ›",L,y+18,217,60,()=>{
            game.CycleRam();Changed();
        },false,true,22);
        Txt(game.Channel,L,y+83,220,36,21,blue,1);
        Txt(game.Dual?"+12% Bench3D":"Без бонуса",L,y+119,220,37,18,muted,1);
    }
    void CableButton(float x,float y,float width){
        Btn("Оплётка · "+Workshop.Sleeves[game.cableColor],x,y,width,58,()=>{
            game.CycleCable();if(game.localPC)home.Personal.cable=game.cableColor;Save();Draw();
        },false,true,18).name="Оплётка";
    }
    void RGBButton(float x,float y,float width,bool desktop){
        if(desktop&&Modern){
            var key=Key("",x,y,width,49,()=>OSChange(QuickRgb),0xe5edf6,pen,true,18,1,8);
            key.name="RGB";
            Circle(15,14,21,0xffffff,1,key.transform).color=OS.Zone.Tint(Time.time,OS.CpuTemp(game,OS.Stress)).gamma;
            Txt("RGB   "+ZoneName(OS.Zone),48,0,width-84,49,18,pen,1,TextAnchor.MiddleLeft,key.transform);
            Icon(Symbol.Next,width-29,15,18,accent,key.transform);
            return;
        }
        var b=Btn("",x,y,width,58,()=>OSChange(QuickRgb));
        b.name="RGB";
        int fill=desktop?0x213a59:dark;
        ActionFace(b,fill,false,false,12,.97f);
        var color=OS.Zone.Tint(Time.time,OS.CpuTemp(game,OS.Stress)).gamma;
        Circle(11,14,30,0x899ab5,.7f,b.transform);
        Circle(14,17,24,0xffffff,1,b.transform).color=color;
        int fg=desktop?0xffffff:white;
        Txt("RGB",53,5,width-87,20,15,desktop?sky:accentText,1,TextAnchor.MiddleLeft,b.transform);
        Txt(ZoneName(OS.Zone),53,24,width-87,28,18,fg,1,TextAnchor.MiddleLeft,b.transform);
        Icon(Symbol.Next,width-30,19,20,desktop?sky:accentText,b.transform);
    }
    void InstalledInfo(){
        var part=game.Selected(inspected);
        var info=Btn("",L+124,Y+93,355,93,()=>{inspected=-1;Draw();});
        info.name="Установлено";
        PreviewImage(part.Icon,9,7,78,info.transform);
        Txt("Установлено   /   "+part.tier,99,5,248,27,17,blue,1,TextAnchor.MiddleLeft,info.transform);
        Txt(inspected==3?part.brand+" "+game.RamTitle(game.choice[3]):part.Title,99,30,248,30,21,white,1,TextAnchor.MiddleLeft,info.transform);
        Txt(Comparison(inspected,game.choice[inspected]),99,59,248,28,18,muted,1,TextAnchor.MiddleLeft,info.transform);
    }
    void PartOptions(float y){
        float x=L+(game.localPC?301:240),width=R-x;
        var viewport=Panel(x,y+13,width,165,ink,0);
        viewport.raycastTarget=true;
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal=true;scroll.vertical=false;
        scroll.viewport=viewport.rectTransform;
        int count=(game.localPC?PartCatalog.HasPro(upgradeSlot):game.HasOption)&&!pending?2:1;
        float stride=Mathf.Clamp(width/2,454,536);
        int slot=game.localPC?upgradeSlot:game.Part;
        if(game.Catalog&&LoosePart.Supported(slot)&&!game.legacyOrder){
            CatalogShelf(scroll,stride,slot);
            return;
        }
        int extras=game.localPC&&!pending?8:0;
        scroll.content=Element("Полка",0,0,stride*count+extras*168,165,viewport.transform);
        void CardAt(int index,bool high){
            var card=game.localPC?UpgradeCard(high):Card(high);
            var rect=card.GetComponent<RectTransform>();
            rect.SetParent(scroll.content,false);
            rect.anchoredPosition=new Vector2(4+index*stride,-9);
            rect.sizeDelta=new Vector2(stride-15,146);
            Tile(9,8,5,129,high?0xb790ff:0x50c5fc,1,rect,2);
        }
        CardAt(0,pending&&pro);
        if(count==2)CardAt(1,true);
        for(int i=0;i<extras;i++){
            int id=(upgradeSlot+1+i)%9;
            int units=home.Personal.Available(id,false)+home.Personal.Available(id,true);
            var shortcut=Btn("",0,0,158,146,()=>{upgradeSlot=id;Draw();});
            shortcut.name="Полка "+id;
            var t=shortcut.GetComponent<RectTransform>();
            t.SetParent(scroll.content,false);
            t.anchoredPosition=new Vector2(count*stride+i*168,-9);
            CardSkin(shortcut.GetComponent<Image>());
            PreviewImage(PartCatalog.Get(id).Icon,32,1,92,t);
            Txt(Workshop.Parts[id],4,92,150,48,16,white,1,TextAnchor.MiddleCenter,t);
            if(units>0)Txt("×"+units,102,4,50,26,17,blue,1,TextAnchor.MiddleRight,t);
        }
        if(pending){
            Txt(!game.localPC&&comparing?Comparison(game.Part,pro):"Коснитесь зелёного слота",x+stride+9,y+34,width-stride-18,54,22,blue,1);
            Btn("Изменить выбор",x+stride+9,y+98,width-stride-18,62,()=>{pending=comparing=false;notice="";Draw();});
        }
    }
    Button UpgradeCard(bool high){
        var pc=home.Personal;
        var item=PartCatalog.Get(upgradeSlot,high);
        string reason=pc.Problem(upgradeSlot,high);
        bool ready=caseOpen&&reason=="";
        var button=Btn("",0,0,410,143,()=>{
            pro=high;pending=true;notice="";Draw();
        },false,ready&&!pending);
        button.name="Замена "+(high?1:0);
        CardSkin(button.GetComponent<Image>());
        var t=button.transform;
        Tile(18,12,116,122,high?0x43325e:0x203851,1,t,13);
        PreviewImage(item.Icon,24,12,104,t);
        Txt(item.tier.ToUpperInvariant(),17,105,117,25,17,high?0x60a5fa:0x93d4ff,2,TextAnchor.MiddleCenter,t);
        Txt(item.Title,146,11,277,33,21,white,2,TextAnchor.MiddleLeft,t);
        Txt(item.specLine,146,45,277,30,18,muted,1,TextAnchor.MiddleLeft,t);
        Txt("На складе  × "+pc.Available(upgradeSlot,high),146,73,276,24,17,blue,1,TextAnchor.MiddleLeft,t);
        Tile(145,102,260,32,ready?0x154e42:0x3c4659,1,t,8);
        Txt(!caseOpen?"Откройте корпус":reason!=""?reason:pending?"В руках":upgradeSlot<2?"Выбрать плату и CPU":"Взять в руки",145,102,260,32,16,white,1,TextAnchor.MiddleCenter,t);
        return button;
    }
    Button Card(bool high){
        var item=game.Candidate(game.Part,high);
        string reason=game.Real&&!game.resale&&!game.Layout.Waiting(game.Part)?"":game.Problem(high);
        var button=Btn("",0,0,407,138,()=>{
            if(pending){comparing=!comparing;Draw();}
            else {comparing=false;Choose(high);}
        },false,reason=="");
        CardSkin(button.GetComponent<Image>());
        button.name=high?"Деталь 2":"Деталь 1";
        var t=button.transform;
        int accent=high?0x60a5fa:0x79cbff;
        Tile(17,12,119,120,high?0x243b62:0x203851,1,t,14);
        PreviewImage(item.Icon,24,13,104,t);
        Txt(item.tier.ToUpperInvariant(),18,107,116,24,17,accent,2,TextAnchor.MiddleCenter,t);
        Txt(game.Part==3?item.brand+" "+game.RamTitle(high):item.Title,142,8,253,34,22,white,2,TextAnchor.MiddleLeft,t);
        Txt(game.Part==3?game.RamSpec(high):item.specLine,142,41,251,29,19,muted,1,TextAnchor.MiddleLeft,t);
        Txt(game.resale?"× "+game.ShelfCount(game.Part,high):Money(game.Price(high)),288,86,104,42,25,white,2,TextAnchor.MiddleRight,t);
        if(!game.Real||reason!=""){
            bool ok=reason=="";
            Tile(141,99,146,29,ok?0x164637:0x622932,1,t,9);
            Txt(ok?"Подходит":reason,144,99,140,29,17,ok?0x89ffca:0xffb4b6,1,TextAnchor.MiddleCenter,t);
        }else Txt(pending?"Выбрано":"Выбрать",142,99,142,29,18,accentText,1,TextAnchor.MiddleLeft,t);
        return button;
    }

    void RepairBar(float y){
        bool defect=game.Hint||!game.Detective&&game.difficulty==AssemblyDifficulty.Standard&&inspected==game.RepairPart&&game.repairIndex==game.Suspect;
        string label=game.Detective?game.DiagnosticReadout:defect?(game.Hint?"Неисправно · ":"Дефект · ")+Workshop.Components[game.Suspect]:game.Symptom;
        Txt(label,L,y+10,R-L-677,78,22,defect?danger:white,1);
        void Select(int d){
            game.repairIndex=(game.repairIndex+d+game.OptionCount)%game.OptionCount;
            inspected=game.RepairPart;notice="";Draw();
        }
        ActionIcon("Предыдущая деталь",Symbol.Previous,R-646,y+18,60,()=>Select(-1));
        Btn(Workshop.Components[game.repairIndex],R-578,y+16,248,65,()=>Select(0),false,true,20);
        ActionIcon("Следующая деталь",Symbol.Next,R-320,y+18,60,()=>Select(1));
        var swap=Btn("Снять",R-241,y+16,241,65,()=>{
            if(game.BeginRepair(game.repairIndex))Changed();
        },true,!OS.Busy&&game.missing==0,22);
        swap.name="Снять";
        if(game.Detective&&game.missing!=0)Txt("Верните снятые детали",L,y+69,405,30,17,warning,1);
    }
    string Instruction(){
        if(game.Repair){
            string part=Workshop.Components[game.repairIndex];
            switch(game.action){
                case AssemblyAction.Detach:return "Снимите · "+part;
                case AssemblyAction.Replace:
                    string defect=!game.Detective&&game.difficulty==AssemblyDifficulty.Standard&&game.repairIndex==game.Suspect?"Дефект · ":"";
                    return defect+(game.RepairPart==5?"Установите кулер":"Установите замену · "+part);
                case AssemblyAction.UnlockRam:return "Откройте защёлку · "+part;
                case AssemblyAction.LockRam:return "Закройте защёлку · "+part;
            }
        }
        if(game.Screwing){
            string part=game.fastenerPart==Workshop.Glass?"стекла":new[]{"платы","","","","SSD","кулера","GPU","БП"}[game.fastenerPart];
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
                applying=true;amount=0;fx.Play("paste_apply");
            }
        };
        assemblyTouch.onPinch=scale=>{if(!busy)rig.Adjust(0,scale);};
        assemblyTouch.onSwipe=delta=>{
            if(!busy&&!applying&&!airGesture)rig.Adjust(-delta.x*.18f/S,1);
        };
        assemblyTouch.onTap=p=>{
            if(busy)return;
            if(pending){if(rig.Hit(p)>=0)InsertSelected();return;}
            if(game.localPC){
                int slot=rig.Inspect(p);
                if(slot>=0&&caseOpen){rig.FocusSlot(slot);upgradeSlot=slot;notice="";Draw();}
                return;
            }
            if(!game.Cleaning&&rig.OnScreen(p)){PowerMonitor();return;}
            if(game.Cleaning&&game.action==AssemblyAction.Select)return;
            if((!game.Cleaning&&!game.Hardware&&!game.Repair)||game.action==AssemblyAction.Paste)return;
            int index=rig.Hit(p);
            if(index<0){
                if(game.Cleaning)return;
                int hit=rig.Inspect(p);
                if(game.Broken&&!game.Working&&hit>=0){
                    game.repairIndex=hit switch {7=>0,3=>1+rig.InspectedStick,6=>3,5 or 1=>4,4 when game.Detective=>5,0 when game.Detective=>6,_=>game.repairIndex};
                    inspected=hit;notice="";Draw();return;
                }
                if(hit>=0&&hit!=inspected&&game.Catalog)rig.FocusSlot(hit);
                if(hit!=inspected){inspected=hit;Draw();}
                return;
            }
            if(game.action!=AssemblyAction.Select)StartCoroutine(Operate(index));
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
        bar.color=C(amount>.98f?danger:amount>=.6f&&amount<=.95f?good:warning);
    }
    System.Collections.IEnumerator Operate(int index){
        busy=true;
        if(game.Screwing||game.action is AssemblyAction.OpenLatch or AssemblyAction.CloseLatch or
            AssemblyAction.ReleaseCpu or AssemblyAction.InstallGlass or AssemblyAction.RemoveGlass or
            AssemblyAction.Detach or AssemblyAction.Replace)vibration.Pulse(15);
        fx.Play(game.Screwing?"screw_turn":game.Wiring?"cable_plug":
            game.action is AssemblyAction.InstallGlass or AssemblyAction.RemoveGlass?"panel_click":"part_snap");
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
