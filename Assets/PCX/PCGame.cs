using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using A=UnityEngine.TextAnchor;

public partial class PCGame : MonoBehaviour
{
    enum Page {Menu,Options,Help,Orders,Finance,Bench,Receipt,Room,Pause,Create,Monitor}
    Page page,financeFrom;
    Workshop career,free,game;
    bool sound,busy,pending,pro;
    readonly Haptics vibration=new Haptics();
    int width,height,profit,finished,paid,charges,expense;
    string notice="";
    Rig rig;
    Camera cam;
    Image bar;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){
        if(SceneManager.GetActiveScene().name=="Workshop")new GameObject("PC Creator X").AddComponent<PCGame>().Init();
    }
    static Workshop Load(string key){
        try{
            var saved=JsonUtility.FromJson<Workshop>(PlayerPrefs.GetString(key,""))??new Workshop();
            if(saved.startYear<Workshop.FirstYear)saved.startYear=Workshop.FirstYear;
            if(saved.job==0&&saved.step>=3&&saved.paste==0)saved.paste=.78f;
            saved.RestoreOS();
            if(saved.Cleaning&&saved.dust?.Length!=Workshop.Zones)saved.StartDust(saved.step);
            return saved;
        }
        catch(ArgumentException){return new Workshop();}
    }
    void Init(){
        Application.targetFrameRate=60;
        cam=Camera.main;InitGraphics();
        fx=new SoundFX(gameObject);
        vibration.Load();
        sound=PlayerPrefs.GetInt("sound",1)>0;
        difficulty=(AssemblyDifficulty)Mathf.Clamp(PlayerPrefs.GetInt("difficulty",PlayerPrefs.GetInt("manual",1)),0,2);
        career=Load("career1");free=Load("free1");free.sandbox=true;
        progress=new CareerProgress();progress.Record(career);
        career.SetDifficulty(difficulty);free.SetDifficulty(difficulty);
        sensitivity=Mathf.Clamp(PlayerPrefs.GetInt("speed",1),0,2);
        rig=new Rig(cam);objective=Garage.CreateMarker(transform);InitUI();Go(Page.Menu);
    }
    void Save(){
        if(!Application.isPlaying)return;
#if UNITY_EDITOR
        if(Application.isBatchMode)return;
#endif
        vibration.Save();
        PlayerPrefs.SetString("career1",JsonUtility.ToJson(career));
        PlayerPrefs.SetString("free1",JsonUtility.ToJson(free));
        PlayerPrefs.SetInt("sound",sound?1:0);PlayerPrefs.SetInt("difficulty",(int)difficulty);
        progress.Record(career);progress.Save();
        PlayerPrefs.SetInt("theme",theme);PlayerPrefs.SetInt("speed",sensitivity);
        PlayerPrefs.SetInt("graphics",graphicsLevel);PlayerPrefs.SetInt("fps",showFps?1:0);
        PlayerPrefs.Save();
    }
    void Play(bool sandbox){
        game=sandbox?free:career;
        if(sandbox&&game.job<0)game.StartJob(0);
        SpawnPlayer();Go(Page.Room);
    }
    void Go(Page p){
        bool switchView=(page==Page.Room||p==Page.Room||page==Page.Menu||p==Page.Menu)&&page!=p;
        movement=velocity=Vector2.zero;confirmCancel=false;startOpen=minimized=false;
        inspected=-1;pending=false;notice="";page=p;rig.ResetCamera(p==Page.Bench);orderOpen=false;
        Draw();
        if(switchView&&!Application.isBatchMode){
            var shade=Panel(0,0,W,H,0x080a11,.8f);
            shade.CrossFadeAlpha(0,.19f,true);
            Destroy(shade.gameObject,.24f);
        }
    }
    void Back(){
        if(busy)return;
        if(page==Page.Monitor&&startOpen){startOpen=false;Draw();return;}
        if(page==Page.Bench&&pending&&!confirmCancel){pending=false;notice="";Draw();return;}
        if(confirmCancel){confirmCancel=false;Draw();return;}
        switch(page){
            case Page.Monitor:Go(Page.Bench);break;
            case Page.Menu:Application.Quit();break;
            case Page.Options:Go(settingsOrigin);break;
            case Page.Room:Go(Page.Pause);break;
            case Page.Finance:Go(financeFrom);break;
            case Page.Pause:case Page.Orders:case Page.Receipt:case Page.Bench:Go(Page.Room);break;
            default:Go(Page.Menu);break;
        }
    }
    float Center=>page==Page.Menu?.7f:page==Page.Bench?(L+R)*.5f/W:.5f;
    void Draw(){
        movement=Vector2.zero;
        width=Screen.width;height=Screen.height;bar=null;StopSpray();SyncAudio();
        applying=false;assemblyTouch=null;
        Layout();
        bool walking=page==Page.Room||page==Page.Pause;
        rig.EnterGarage(walking);
        objective.gameObject.SetActive(page==Page.Room);
        bool atPC=(walking||page==Page.Bench||page==Page.Monitor)&&game!=null&&game.job>=0;
        rig.running=!atPC||game.os.Powered;
        rig.Monitor(atPC?game.os:null,page==Page.Bench&&!game.Cleaning&&(game.Ready||game.Service),atPC&&game.os.Powered?Wallpaper:null);
        if(atPC)ShowOrder();else rig.Show(9);
        if(atPC&&game.Cleaning)rig.DisplayDust(game);
        switch(page){
            case Page.Room:Room();WalkFrame(0);break;
            case Page.Pause:WalkFrame(0);Pause();break;
            case Page.Menu:Menu();break;
            case Page.Create:CareerSetup();break;
            case Page.Options:Options();break;
            case Page.Help:Help();break;
            case Page.Orders:Orders();break;
            case Page.Finance:Finance();break;
            case Page.Bench:Bench();break;
            case Page.Monitor:MonitorUI();break;
            case Page.Receipt:Receipt();break;
        }
        FpsOverlay();
        bool bench=page==Page.Bench&&!confirmCancel;
        rig.benchView=page==Page.Bench;
        rig.Controls(atPC?game:null,bench,pending,notice!="");
        rig.Tick(Center,page==Page.Menu,walking);
    }
    void Update(){
        if(rig==null)return;
        MeasureFps();
        if((width!=Screen.width||height!=Screen.height)&&!busy)Draw();
        if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Back();
        if(page==Page.Pause)return;
        if(game?.os!=null&&game.os.Busy)AdvanceOS(Time.unscaledDeltaTime);
        if(page==Page.Room){
            rig.Tick(Center,false,true);WalkFrame(Time.unscaledDeltaTime);return;
        }
        if(page==Page.Bench&&!busy&&!confirmCancel){
            rig.MoveCamera(Time.unscaledDeltaTime);
            ApplyPaste(Time.unscaledDeltaTime);
            if(airGesture)Spray(Time.unscaledDeltaTime);
        }
        rig.Tick(Center,page==Page.Menu);
    }
    static string Money(int sum)=>sum<0?"−$"+(-sum):"$"+sum;
    void Orders(){
        Heading("Заказы");
        Txt("Доступные заявки",L,Y+101,510,53,24,white,1);
        Txt("До конца дня    "+(3-game.done%3)+" из 3",R-406,Y+101,406,53,20,muted,1,A.MiddleRight);
        string[] desc={game.Premium?"Игровой ПК  •  RAM и GPU Pro":"Собрать компьютер и установить WinOS",
            "Продуть комплектующие баллончиком","Браузер, офис и драйвер GPU","Проверить и очистить систему",
            game.Premium?"Установить "+PartCatalog.Get(6,true).Title:"Сменить карту и проверить запуск"};
        Symbol[] marks={Symbol.Chip,Symbol.Dust,Symbol.Download,Symbol.Shield,Symbol.Gpu};
        int[] tones={0x2585c6,0x098575,0x795bce,0xbd4764,0xb96b20};
        string[] requirements={"POST  +  USB","Пыль ≥ 95%","3 программы","ShieldScan","POST"};
        for(int i=0;i<5;i++){
            int id=i;float y=Y+161+i*89;
            var order=Btn("",L,y,R-L,80,()=>{game.StartJob(id);Save();Go(Page.Bench);});
            order.name="Принять "+i;var t=order.transform;
            order.GetComponent<Image>().color=C(dark);
            Tile(14,11,58,58,tones[i],1,t,14);
            Icon(marks[i],27,24,32,0xffffff,t);
            Txt(Workshop.Jobs[i],94,6,490,37,23,white,1,A.MiddleLeft,t);
            Txt(desc[i],94,41,R-L-663,31,18,muted,0,A.MiddleLeft,t);
            float edge=R-L;
            string requirement=game.TargetFor(i)>0?"Bench3D ≥ "+game.TargetFor(i):requirements[i];
            Tile(edge-540,17,212,46,mid,1,t,12);
            Txt(requirement,edge-535,17,202,46,19,white,1,A.MiddleCenter,t);
            Txt(Money(game.Fee(i)),edge-318,0,124,80,26,blue,2,A.MiddleCenter,t);
            Tile(edge-167,10,153,60,gold,1,t,13);
            Txt("Взять",edge-167,10,153,60,22,onAccent,1,A.MiddleCenter,t);
        }
        Txt("Расходы за день    "+Money(game.Daily),L,Y+614,560,71,22,muted,1);
        Btn("Моя мастерская",R-329,Y+614,329,69,()=>{financeFrom=Page.Orders;Go(Page.Finance);});
    }
    void Finance(){
        Heading("Моя мастерская");
        float w=R-L;
        Tile(L,Y+119,w,164,dark);
        Tile(L+19,Y+138,129,126,0x16465d);
        Icon(Symbol.House,L+49,Y+155,69,0xb5e7ff);
        for(int i=0;i<4;i++)Tile(L+35+i*26,Y+239,19,6,i<=game.room?0x72eac8:0x537282,1,null,3);
        Txt("ПОМЕЩЕНИЕ   /   "+(game.room+1)+" ИЗ 4",L+170,Y+138,343,34,17,accentText,1);
        Txt(Workshop.Rooms[game.room],L+170,Y+174,340,51,30,white,2);
        Txt("Выполнено заказов   "+game.done,L+170,Y+226,323,35,19,muted,1);
        string[] labels={"Баланс","Аренда","Сотрудники","Кредит"};
        string[] values={Money(game.balance),Money(Workshop.Rent[game.room]),game.workers+" / "+game.room,Money(game.debt)};
        for(int i=0;i<4;i++){
            float stride=(w-504)/4,x=L+504+stride*i;
            Panel(x,Y+154,1,93,line);
            Txt(labels[i],x+4,Y+155,stride-8,43,19,muted,1,A.MiddleCenter);
            Txt(values[i],x+4,Y+198,stride-8,52,27,i==0?blue:white,2,A.MiddleCenter);
        }
        bool max=game.room==3;
        string[] titles={max?"Компания":Workshop.Rooms[game.room+1],"Команда","Банк"};
        string[] sub={max?"Все помещения открыты":"Переезд за "+Money(Workshop.Investment[game.room]),
            "Зарплаты   "+Money(game.Salary)+" в день",game.debt>0?"Долг   "+Money(game.debt):"Кредит до $1000"};
        string[] details={max?"Достигнут максимальный уровень.":"Каждый заказ принесёт ещё $90. Аренда составит "+Money(Workshop.Rent[game.room+1])+" в день.",
            "Каждый мастер приносит $35 за заказ и получает $45 в день.","Проценты по кредиту составляют $15 за игровой день."};
        string[] action={max?"Всё открыто":game.balance<Workshop.Investment[game.room]?"Не хватает средств":"Переехать",
            game.room==0?"Нужна мастерская":game.workers>=game.room?"Штат набран":"Нанять",game.debt>0?"Погасить $1000":"Взять $1000"};
        bool[] available={!max&&game.balance>=Workshop.Investment[game.room],game.workers<game.room,game.balance>=game.debt};
        Symbol[] icons={Symbol.House,Symbol.User,Symbol.Bank};
        float widthCard=(w-36)/3;
        for(int i=0;i<3;i++){
            int id=i;float x=L+i*(widthCard+18);
            Tile(x,Y+303,widthCard,310,dark);
            Icon(icons[i],x+19,Y+326,34,accentText);
            Txt(titles[i],x+67,Y+316,widthCard-86,53,24,white,1);
            Txt(sub[i],x+20,Y+379,widthCard-40,41,21,blue,1);
            Txt(details[i],x+20,Y+427,widthCard-40,89,19,muted,0,A.UpperLeft);
            Btn(action[i],x+18,Y+529,widthCard-36,64,()=>{
                if(id==0)game.Invest();else if(id==1)game.Hire();else game.Credit();
                Save();Draw();
            },i==0,available[i],21);
        }
        Txt("Расходы за день    "+Money(game.Daily),L,Y+626,w,58,23,accentText,1,A.MiddleRight);
    }
    void Choose(bool high){
        inspected=-1;pro=high;
        notice="";
        if(game.Manual&&game.Part!=8){pending=true;Draw();}else Apply();
    }
    void Apply(){
        bool pasteStep=game.job==0&&game.Part==2;
        if(!game.Fit(pro)){notice=game.Problem(pro);Draw();return;}
        if(!pasteStep)vibration.Pulse(25);
        fx.Play(pasteStep?"paste":"slot_snap");Changed();
    }
    bool confirmCancel;
    void ShowOrder(){
        int j=game.job;
        rig.Show(j==0?game.step:9,j==4&&game.step==0&&!game.originalGpu,game.choice);
    }
    bool orderOpen;
    float guideWidth;
    float ShelfTop=>Y+(rig.shelf?524:610);
    void Bench(){
        rig.shelf=game.Hardware&&!game.Ready&&game.action==AssemblyAction.Select;
        float bottom=ShelfTop;
        rig.viewCenter=(Y+76+bottom)/(2*H);
        rig.viewSpan=(bottom-Y-76)/H;
        if(!confirmCancel)BenchInput(bottom);
        Panel(0,0,W,Y+76,ink,.98f);
        ActionIcon("Назад",Symbol.Back,L,Y+9,57,Back);
        Txt(Workshop.Jobs[game.job],L+74,Y+6,296,62,25,white,2);
        if(game.Hardware){
            float width=(R-L-886)/game.Steps;
            for(int i=0;i<game.Steps;i++)
                Tile(L+372+i*width,Y+34,width-5,8,i<game.step?blue:i==game.step?gold:line,1,null,4);
            Txt(Mathf.Min(game.Steps,game.step+1)+" / "+game.Steps,R-500,Y+8,78,60,21,muted,1);
        }else Txt(game.Calendar,L+378,Y+6,200,62,21,muted,1);
        if(!game.sandbox){
            Icon(Symbol.Wallet,R-404,Y+24,28,blue);
            Txt(Money(game.balance),R-362,Y+7,120,62,24,blue,1);
        }
        var badge=Btn("",R-235,Y+10,235,55,()=>{orderOpen=!orderOpen;Draw();});
        badge.name="Заказ";
        Icon(Symbol.Board,13,13,28,accentText,badge.transform);
        Txt(game.sandbox?"Песочница":"Заказ  "+Money(game.Fee(game.job)),50,0,144,55,20,white,1,A.MiddleLeft,badge.transform);
        Icon(orderOpen?Symbol.Minus:Symbol.Plus,198,16,23,white,badge.transform);

        string[] labels={"Спереди","Сзади","Крупно"};
        Symbol[] symbols={Symbol.Cube,Symbol.Turn,Symbol.Zoom};
        for(int i=0;i<3;i++){
            int id=i;
            var view=Btn("",L,Y+111+i*91,109,80,()=>{rig.QuickView(id);Draw();});
            view.name=labels[i];
            view.GetComponent<Image>().color=C(ink,.91f);
            int tint=rig.preset==i?accentText:white;
            Icon(symbols[i],39,10,31,tint,view.transform);
            Txt(labels[i],2,44,105,30,17,tint,1,A.MiddleCenter,view.transform);
        }
        if(game.Hardware){
            var undo=Btn("",L,bottom-89,109,69,()=>{game.Undo();Changed();},false,game.CanUndo);
            undo.name="Снять";
            Icon(Symbol.Undo,11,22,25,game.CanUndo?white:muted,undo.transform);
            Txt("Снять",42,0,62,69,17,game.CanUndo?white:muted,1,A.MiddleLeft,undo.transform);
        }
        if(!game.Cleaning){
            if(OS.Powered&&!orderOpen)RGBButton(R-211,bottom-155,211,false);
            var power=Btn("",R-211,bottom-86,211,65,PowerMonitor,game.os.Powered);
            power.name="Питание / Монитор";
            Icon(Symbol.Power,15,17,31,game.os.Powered?onAccent:blue,power.transform);
            Txt("Монитор",57,0,140,65,23,game.os.Powered?onAccent:white,1,A.MiddleLeft,power.transform);
        }
        Panel(0,bottom,W,H-bottom,ink,1);
        Panel(0,bottom,W,2,line);
        if(rig.shelf){
            Txt(pending?"ВЫБРАНО":"ВЫБОР ДЕТАЛИ",L,bottom+23,224,32,17,accentText,1);
            Txt(Workshop.Parts[game.Part],L,bottom+57,221,77,26,white,2);
            Txt(game.sandbox?"Без ограничений":"Потрачено  "+Money(game.spent),L,bottom+134,224,37,18,muted,1);
            PartOptions(bottom);
        }else Guide(bottom);
        if(notice!=""||game.Hot){
            Tile(W/2-235,Y+85,470,52,0x752d2c);
            Txt(notice!=""?notice:"Риск перегрева! Проверьте пасту.",W/2-227,Y+85,454,52,20,0xffffff,1,A.MiddleCenter);
        }
        if(orderOpen){
            float x=R-321,y=Y+87;
            Tile(x,y,321,312,ink,1).raycastTarget=true;
            Checklist(x+19,y+10,291,39);
            Panel(x+17,y+173,287,1,line);
            int net=game.Fee(game.job)-game.spent-game.Upkeep;
            Txt(game.sandbox?"Свободная сборка":"Прибыль   "+Money(net),x+19,y+182,282,48,22,net<0?accentText:blue,1);
            Btn(game.sandbox?"Разобрать ПК":"Отменить заказ",x+15,y+238,291,58,()=>{orderOpen=false;confirmCancel=true;Draw();},false,true,20);
        }
        if(game.Hardware&&inspected>=0&&!confirmCancel)InstalledInfo();
        if(confirmCancel){
            Panel(0,0,W,H,0x040608,.72f).raycastTarget=true;
            float left=W/2-302;
            Tile(left,Y+207,604,302,dark);
            Txt(game.sandbox?"Разобрать ПК?":"Отменить заказ?",left+35,Y+230,534,67,34,white,2);
            Txt(game.sandbox?"Все детали будут сняты. В корпусе можно будет собрать новый компьютер.":"Вернётся "+Money(game.spent)+". Выполненные этапы будут сброшены.",left+35,Y+302,537,70,23,muted);
            Btn("Продолжить",left+35,Y+400,254,72,()=>{confirmCancel=false;Draw();},true);
            Btn(game.sandbox?"Разобрать":"Отменить",left+303,Y+400,265,72,()=>{
                game.Cancel();if(game.sandbox)game.StartJob(0);
                Save();Go(game.sandbox?Page.Bench:Page.Orders);
            });
        }
    }
    void Guide(float y){
        bool dust=game.Cleaning,pasteStep=game.action==AssemblyAction.Paste;
        bool disassemble=game.sandbox&&OS.installed&&OS.postPassed;
        guideWidth=R-L-315;
        string hint=game.action!=AssemblyAction.Select?Instruction():
            game.CanDeliver?"Все требования выполнены":dust?"Ведите по пыли, удерживая палец":
            game.Service?game.job==2?"Установите программы по заказу":"Проверьте систему в ShieldScan":
            !OS.postPassed?"Включите монитор для проверки POST":!OS.installed?"Установите WinOS с флешки":
            game.targetScore>0&&!game.PassedBench?"Запустите Bench3D  •  Цель "+game.targetScore+" pts":"Проверка завершена";
        Icon(dust?Symbol.Dust:game.CanDeliver?Symbol.Check:game.Screwing?Symbol.Tools:Symbol.Chip,L,y+23,37,blue);
        Txt(hint,L+52,y+5,guideWidth-54,70,23,white,1);
        Panel(L,y+83,guideWidth,8,line);
        float fraction=game.Screwing?game.ScrewProgress/(float)game.ScrewCount:game.Wiring?(game.wire*2+(game.portSelected?1:0))/6f:
            pasteStep?0:(float)game.CompletedSteps/game.Steps;
        bar=Panel(L,y+83,guideWidth*fraction,8,blue);
        if(dust){
            dustLabel=Txt("",L+guideWidth-218,y+12,218,58,21,blue,1,A.MiddleRight);
            UpdateDustBar();
        }
        if(game.CanDeliver)Btn("Выдать клиенту",R-282,y+19,282,72,Finish,true,true,23);
        else if(disassemble)Btn("Начать разборку",R-282,y+19,282,72,()=>{game.Undo();Changed();},false,true,21);
        else if(pasteStep)pasteLabel=Txt("0%   /   Оптимум 60–95%",R-294,y+13,294,74,20,blue,1,A.MiddleRight);
        else Txt(dust?"Баллончик сжатого воздуха":game.Service||game.Ready?"Питание / Монитор":"Коснитесь метки",
            R-286,y+13,286,74,20,muted,1,A.MiddleRight);
    }
    readonly List<string> receiptItems=new List<string>();
    void Finish(){
        if(!game.CanDeliver)return;
        receiptItems.Clear();
        Requirements((label,done)=>{if(done)receiptItems.Add(label);});
        finished=game.job;paid=game.Fee(finished);expense=game.spent;charges=game.Upkeep;
        profit=game.Complete();progress.Record(game);Save();vibration.Pulse(40);fx.Play("order_done");Go(Page.Receipt);
    }
    void Receipt(){
        Panel(0,0,W,H,0x060b13,.77f).raycastTarget=true;
        float x=W/2-388,y=Y+44;
        Tile(x,y,776,632,dark,1,null,26).name="Чек заказа";
        Circle(x+31,y+29,59,blue,.17f);
        Icon(Symbol.Check,x+45,y+43,31,blue);
        Txt("ЗАКАЗ ВЫПОЛНЕН",x+109,y+19,475,36,17,blue,1);
        Txt(Workshop.Jobs[finished],x+109,y+53,546,51,30,white,2);
        Txt("№ "+game.done,x+601,y+30,140,47,22,muted,1,A.MiddleRight);
        for(int i=0;i<receiptItems.Count;i++){
            float a=x+33+i%2*358,b=y+124+i/2*42;
            Icon(Symbol.Check,a,b+7,23,blue);
            Txt(receiptItems[i],a+34,b,315,38,20,white,1);
        }
        string[] labels={"Оплата клиента","Расходы на детали","Расходы за день","Чистая прибыль","Итоговый баланс"};
        int[] values={paid,-expense,-charges,profit,game.balance};
        for(int i=0;i<5;i++){
            float b=y+223+i*57;
            if(i==0||i==3)Panel(x+33,b,710,1,line);
            int color=i==3?(profit<0?accentText:blue):white;
            Txt(labels[i],x+33,b,424,57,i>=3?24:21,i>=3?white:muted,1);
            Txt((i==3&&profit>=0?"+":"")+Money(values[i]),x+464,b,276,57,i>=3?28:23,color,2,A.MiddleRight);
        }
        Btn("Продолжить",x+32,y+536,712,68,()=>Go(Page.Orders),true,true,24);
    }
}
