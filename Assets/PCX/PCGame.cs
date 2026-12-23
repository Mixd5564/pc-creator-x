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
    enum Page {Menu,Options,Help,Orders,Finance,Bench,Receipt,Room,Pause}
    Page page,financeFrom;
    Workshop career,free,game;
    bool manual,sound,busy,pending,pro,drag,verified;
    int width,height,profit,finished,paid,charges,expense;
    Vector2 last;
    string notice="";
    Rig rig;
    Camera cam;
    AudioSource source;
    readonly Dictionary<int,AudioClip> tones=new Dictionary<int,AudioClip>();
    RectTransform marker;
    Text state;
    Image bar;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){
        if(SceneManager.GetActiveScene().name=="Workshop")new GameObject("PC Creator X").AddComponent<PCGame>().Init();
    }
    static Workshop Load(string key){
        try{return JsonUtility.FromJson<Workshop>(PlayerPrefs.GetString(key,""))??new Workshop();}
        catch(ArgumentException){return new Workshop();}
    }
    void Init(){
        Application.targetFrameRate=60;
        cam=Camera.main;
        source=gameObject.AddComponent<AudioSource>();
        sound=PlayerPrefs.GetInt("sound",1)>0;manual=PlayerPrefs.GetInt("manual",1)>0;
        career=Load("career1");free=Load("free1");free.sandbox=true;
        sensitivity=Mathf.Clamp(PlayerPrefs.GetInt("speed",1),0,2);
        rig=new Rig(cam);InitUI();Go(Page.Menu);
    }
    void Save(){
        if(!Application.isPlaying)return;
#if UNITY_EDITOR
        if(Application.isBatchMode)return;
#endif
        PlayerPrefs.SetString("career1",JsonUtility.ToJson(career));
        PlayerPrefs.SetString("free1",JsonUtility.ToJson(free));
        PlayerPrefs.SetInt("sound",sound?1:0);PlayerPrefs.SetInt("manual",manual?1:0);
        PlayerPrefs.SetInt("theme",theme);PlayerPrefs.SetInt("speed",sensitivity);
        PlayerPrefs.Save();
    }
    void Beep(int freq,float length=.13f){
        if(!sound||!Application.isPlaying)return;
        if(!tones.TryGetValue(freq,out var clip)){
            int n=(int)(24000*length);
            var samples=new float[n];
            for(int i=0;i<n;i++){
                float t=i/24000f;
                samples[i]=.21f*Mathf.Min(1,t*900)*Mathf.Exp(-4*t/length)*(Mathf.Sin(6.283f*freq*t)+.26f*Mathf.Sin(9.42f*freq*t));
            }
            clip=AudioClip.Create("Click",n,1,24000,false);clip.SetData(samples,0);tones[freq]=clip;
        }
        source.PlayOneShot(clip);
    }
    void Play(bool sandbox){
        game=sandbox?free:career;
        if(sandbox&&game.job<0)game.StartJob(0);
        SpawnPlayer();Go(Page.Room);
    }
    void Go(Page p){
        bool switchView=(page==Page.Room||p==Page.Room||page==Page.Menu||p==Page.Menu)&&page!=p;
        movement=velocity=Vector2.zero;confirmCancel=false;
        pending=verified=drag=false;notice="";page=p;rig.zoom=1;rig.angle=p==Page.Bench?13:44;
        Draw();
        if(switchView&&!Application.isBatchMode){
            var shade=Panel(0,0,W,H,0x080a11,.8f);
            shade.CrossFadeAlpha(0,.19f,true);
            Destroy(shade.gameObject,.24f);
        }
    }
    void Back(){
        if(busy)return;
        if(page==Page.Bench&&pending&&!confirmCancel){pending=false;Draw();return;}
        if(confirmCancel){confirmCancel=false;Draw();return;}
        switch(page){
            case Page.Menu:Application.Quit();break;
            case Page.Options:Go(settingsOrigin);break;
            case Page.Room:Go(Page.Pause);break;
            case Page.Finance:Go(financeFrom);break;
            case Page.Pause:case Page.Orders:case Page.Receipt:case Page.Bench:Go(Page.Room);break;
            default:Go(Page.Menu);break;
        }
    }
    float Center => page==Page.Menu||page==Page.Receipt?.70f:page==Page.Bench?((R-477+L)*.5f/W):.5f;
    void Draw(){
        movement=Vector2.zero;
        width=Screen.width;height=Screen.height;marker=null;state=null;bar=null;
        Layout();
        bool walking=page==Page.Room||page==Page.Pause;
        rig.EnterGarage(walking);
        rig.running=page!=Page.Bench||verified;
        if(walking&&game.job>=0){
            ShowOrder();
            rig.running=game.Ready||game.job==2||game.job==3;
        }else if(page!=Page.Bench)rig.Show(9);
        rig.Tick(Center,page==Page.Menu,walking);
        switch(page){
            case Page.Room:Room();WalkFrame(0);break;
            case Page.Pause:WalkFrame(0);Pause();break;
            case Page.Menu:Menu();break;
            case Page.Options:Options();break;
            case Page.Help:Help();break;
            case Page.Orders:Orders();break;
            case Page.Finance:Finance();break;
            case Page.Bench:Bench();break;
            case Page.Receipt:Receipt();break;
        }
        PositionMarker();
    }
    void Update(){
        if(rig==null)return;
        if((width!=Screen.width||height!=Screen.height)&&!busy)Draw();
        if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Back();
        if(page==Page.Pause)return;
        if(page==Page.Room){
            rig.Tick(Center,false,true);WalkFrame(Time.unscaledDeltaTime);return;
        }
        var pointer=Pointer.current;
        if(page==Page.Bench&&pointer!=null&&!busy&&!confirmCancel){
            var pos=pointer.position.ReadValue();
            if(pointer.press.wasPressedThisFrame){
                drag=pos.x<(R-477)*S&&pos.y>S*(H-Y-615)&&pos.y<height-S*(Y+95);last=pos;
            }
            if(drag&&pointer.press.isPressed){
                rig.angle=Mathf.Clamp(rig.angle-(pos.x-last.x)*.18f/S,-43,59);
                last=pos;
            }else drag=false;
        }
        rig.Tick(Center,page==Page.Menu);
        PositionMarker();
    }
    void PositionMarker(){
        if(!marker)return;
        Vector3 p=cam.WorldToScreenPoint(rig.Target(game.job==1?game.step:game.Part,game.job==1));
        marker.anchoredPosition=new Vector2(Mathf.Clamp(p.x/S,L+42,R-526)-39,Mathf.Clamp(p.y/S,H-Y-569,H-Y-143)-H+39);
        marker.localScale=Vector3.one*(1+Mathf.Sin(Time.time*5)*.032f);
    }
    static string Money(int sum)=>sum<0?"−$"+(-sum):"$"+sum;
    void Orders(){
        Heading("Заказы");
        Txt("Выберите работу",L,Y+104,520,54,23,muted,1);
        Txt("До конца дня    "+(3-game.done%3)+" из 3",R-406,Y+105,406,50,21,muted,1,A.MiddleRight);
        string[] desc={"Собрать системный блок и проверить запуск","Продуть три участка корпуса","Установить драйверы и редактор фотографий","Просканировать систему и удалить угрозы","Поставить новую карту и проверить запуск"};
        Symbol[] marks={Symbol.Chip,Symbol.Dust,Symbol.Download,Symbol.Shield,Symbol.Gpu};
        if(game.Premium){desc[0]="Игровой ПК с RTX 4080 и 32 ГБ памяти";desc[4]="Установить RTX 4080 и проверить ПК";}
        for(int i=0;i<5;i++){
            int id=i;float y=Y+165+i*86;
            var order=Btn("",L,y,R-L,78,()=>{game.StartJob(id);Save();Go(Page.Bench);});
            order.name="Принять "+i;var t=order.transform;
            order.GetComponent<Image>().color=C(dark);
            Tile(14,11,56,56,accentText,.1f,t,12);
            Icon(marks[i],26,23,32,accentText,t);
            Txt(Workshop.Jobs[i],90,0,292,78,24,white,1,A.MiddleLeft,t);
            Txt(desc[i],396,0,R-L-699,78,20,muted,0,A.MiddleLeft,t);
            Txt(Money(game.Fee(i)),R-L-300,0,118,78,25,blue,1,A.MiddleRight,t);
            Tile(R-L-160,10,148,58,i==0?gold:mid,1,t,12);
            Txt("Принять",R-L-160,10,148,58,21,i==0?onAccent:white,1,A.MiddleCenter,t);
        }
        Txt("Расходы за день    "+Money(game.Daily),L,Y+612,560,71,22,muted,1);
        Btn("Моя мастерская",R-329,Y+610,329,73,()=>{financeFrom=Page.Orders;Go(Page.Finance);});
    }
    void Finance(){
        Heading("Моя мастерская");
        string[] title={game.room==3?"Компания развита":Workshop.Rooms[game.room+1],"Сотрудники","Кредит"};
        string[] value={game.room==3?"Максимум":Money(Workshop.Investment[game.room]),game.workers+" из "+game.room,Money(game.debt)};
        string[] desc={game.room==3?"Вы открыли все помещения.":"Переезд добавит $90 к оплате каждого заказа. Аренда вырастет до "+Money(Workshop.Rent[game.room+1])+" в день.",
            "Каждый мастер приносит +$35 за заказ. Зарплата составляет $45 в день.","Банк выдаёт $1000. До погашения долга вы платите $15 в день."};
        string[] action={game.room==3?"Всё открыто":game.balance<Workshop.Investment[game.room]?"Не хватает средств":"Переехать",game.room==0?"Нужна мастерская":game.workers>=game.room?"Штат набран":"Нанять",game.debt>0?"Погасить $1000":"Взять $1000"};
        bool[] available={game.room<3&&game.balance>=Workshop.Investment[game.room],game.workers<game.room,game.balance>=game.debt};
        Symbol[] icons={Symbol.House,Symbol.User,Symbol.Bank};
        Txt(Workshop.Rooms[game.room]+"    /    Выполнено заказов   "+game.done,L,Y+105,R-L,60,24,muted,1);
        float w=(R-L-36)/3;
        for(int i=0;i<3;i++){
            int id=i;float x=L+i*(w+18);
            Tile(x,Y+184,w,375,dark);
            Icon(icons[i],x+24,Y+215,33,accentText);
            Txt(title[i],x+74,Y+200,w-93,61,24,white,1);
            Txt(value[i],x+24,Y+264,w-45,64,38,white,2);
            Txt(desc[i],x+24,Y+341,w-48,114,21,muted,0,A.UpperLeft);
            Btn(action[i],x+22,Y+467,w-44,70,()=>{
                if(id==0)game.Invest();else if(id==1)game.Hire();else game.Credit();
                Save();Draw();
            },i==0,available[i],22);
        }
        Tile(L,Y+582,R-L,96,dark);
        int[] costs={Workshop.Rent[game.room],game.Salary,game.debt>0?15:0,game.Daily};
        string[] captions={"Аренда","Зарплаты","Проценты","Итого в день"};
        for(int i=0;i<4;i++){
            float x=L+26+(R-L)*i/4;
            Txt(captions[i],x,Y+590,220,36,19,muted);
            Txt(Money(costs[i]),x,Y+622,220,43,27,i==3?accentText:white,1);
        }
    }
    void Choose(bool high){
        pro=high;
        if(manual){pending=true;Draw();}else Apply();
    }
    void Apply(){
        if(!game.Fit(pro))return;
        pending=verified=false;pro=false;Save();Beep(790);Draw();
    }
    bool confirmCancel;
    void ShowOrder(){
        int j=game.job;
        rig.Show(j==0?game.step:9,j==1?3-game.step:0,j==4&&game.step==0);
    }
    void Option(float x,float y,bool high){
        string problem=game.Problem(high);
        var b=Btn("",x,y,407,83,()=>Choose(high),false,problem=="");
        b.name=high?"Деталь 2":"Деталь 1";
        var t=b.transform;
        var name=(high?Workshop.Pro:Workshop.Basic)[game.Part];
        Txt(name,16,5,339,38,23,white,1,A.MiddleLeft,t);
        if(problem=="")Icon(Symbol.Next,362,28,26,muted,t);
        Txt(problem!=""?problem:game.sandbox||game.Cost(high)==0?"Установить":"Купить за "+Money(game.Cost(high)),16,41,370,34,19,problem!=""?accentText:blue,1,A.MiddleLeft,t);
    }
    void Bench(){
        int j=game.job;
        Top("Верстак");
        ShowOrder();
        rig.running=verified||j==2||j==3;
        float x=R-439;
        Tile(x-24,Y+108,455,583,ink,1,null,23);
        Txt(game.sandbox?"СВОБОДНАЯ СБОРКА":"ЗАКАЗ   /   "+Money(game.Fee(j)),x,Y+125,410,40,19,accentText,1);
        Txt(Workshop.Jobs[j],x,Y+165,411,54,32,white,2);
        for(int i=0;i<game.Steps;i++){
            float w=411f/game.Steps; Panel(x+i*w,Y+236,w-5,6,i<game.step?blue:i==game.step?gold:line);
        }
        Txt(game.Ready?"Все этапы выполнены":"Этап "+(game.step+1)+" из "+game.Steps,x,Y+253,327,38,20,muted,1);
        if(game.Ready){
            state=Txt(verified?"Проверка пройдена":"Проверка запуска",x,Y+304,405,54,29,white,1);
            Txt(verified?"Система работает стабильно.":"Убедитесь, что ПК загружается.",x,Y+358,406,54,22,muted);
            Panel(x,Y+428,407,7,line);
            bar=Panel(x,Y+428,verified?407:0,7,blue);
            if(!verified)Btn("Включить ПК",x,Y+462,407,80,()=>StartCoroutine(TestRun()),true);
            else if(!game.sandbox)Btn("Выдать клиенту",x,Y+462,407,80,Finish,true);
            else Btn("Разобрать ПК",x,Y+462,407,80,()=>{confirmCancel=true;Draw();},true);
        }else if(game.Hardware){
            Txt(Workshop.Parts[game.Part],x,Y+302,410,55,28,white,1);
            if(!pending){
                Option(x,Y+369,false);
                if(game.HasOption)Option(x,Y+461,true);
            }else{
                Txt((pro?Workshop.Pro:Workshop.Basic)[game.Part],x,Y+373,405,47,23,blue,1);
                Txt("Нажмите на метку в корпусе",x,Y+424,405,51,22,muted);
                Btn("Изменить выбор",x,Y+488,407,64,()=>{pending=false;Draw();});
            }
        }else if(j==1){
            Txt("Удалите пыль",x,Y+306,406,56,29,white,1);
            Txt("Нажмите на метку, чтобы продуть участок сжатым воздухом.",x,Y+366,407,104,23,muted);
        }else{
            bool scan=j==3&&game.step==0;
            string action=j==2?"Установить":scan?"Сканировать":"Удалить угрозу";
            Txt(j==2?Workshop.Software[game.step]:scan?"Проверка системы":Workshop.Threats[game.step-1],x,Y+300,410,64,26,white,1);
            state=Txt(j==2?"Пакет готов к установке":scan?"Антивирус готов к работе":"Обнаружена угроза",x,Y+364,405,45,21,muted);
            Panel(x,Y+428,407,7,line);bar=Panel(x,Y+428,0,7,blue);
            Btn(action,x,Y+460,407,80,()=>StartCoroutine(TestRun()),true);
        }
        if(!confirmCancel&&(pending||j==1&&!game.Ready)){
            var b=ActionIcon(j==1?"Продуть":"+",j==1?Symbol.Dust:Symbol.Plus,0,0,78,Apply,true);
            b.GetComponent<Image>().sprite=disc;b.GetComponent<Image>().type=Image.Type.Simple;
            marker=b.GetComponent<RectTransform>();
        }
        if(!game.sandbox){
            int net=game.Fee(j)-game.spent-game.Upkeep;
            Txt("Детали  "+Money(game.spent),x,Y+555,190,49,20,muted,1);
            Txt("Прибыль  "+Money(net),x+174,Y+555,233,49,20,net<0?accentText:blue,1,A.MiddleRight);
            Btn("Отменить заказ",x,Y+611,407,61,()=>{confirmCancel=true;Draw();},false,true,21);
        }else Txt("Сборка без ограничений по цене",x,Y+585,410,64,21,muted);
        ActionIcon("Ракурс",Symbol.Turn,L,Y+617,71,()=>{rig.angle=rig.angle>20?0:38;rig.zoom=1;Draw();});
        ActionIcon("Масштаб",rig.zoom>1?Symbol.Minus:Symbol.Zoom,L+82,Y+617,71,()=>{rig.zoom=rig.zoom>1?1:1.16f;Draw();});
        if(game.Hardware){
            var undo=Btn("",L+164,Y+617,174,71,()=>{game.Undo();verified=pending=false;Save();Draw();},false,game.step>0);
            undo.name="Снять";
            Icon(Symbol.Undo,19,21,29,game.step>0?white:muted,undo.transform);
            Txt("Снять",62,0,105,71,23,game.step>0?white:muted,1,A.MiddleLeft,undo.transform);
        }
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
    IEnumerator TestRun(){
        busy=true;rig.running=true;Beep(282,.34f);
        float t=0;
        while(t<1){
            t=Mathf.Min(1,t+Time.unscaledDeltaTime*.69f);
            state.text=(game.Ready?"Загрузка":game.job==2?"Установка":"Проверка")+"   "+(int)(100*t)+"%";
            bar.rectTransform.sizeDelta=new Vector2(407*t,7);
            yield return null;
        }
        busy=false;
        if(game.Ready){verified=true;Draw();}else Apply();
        Beep(960,.21f);
    }
    void Finish(){
        if(!verified||game.sandbox||!game.Ready)return;
        finished=game.job;paid=game.Fee(finished);expense=game.spent;charges=game.Upkeep;
        profit=game.Complete();Save();Beep(1120,.35f);Go(Page.Receipt);
    }
    void Receipt(){
        Fade(W*.7f);
        float x=L+40;
        Circle(x,Y+77,52,blue,.15f);
        Icon(Symbol.Check,x+10,Y+87,32,blue);
        Txt("ЗАКАЗ ВЫПОЛНЕН",x+71,Y+76,420,53,22,blue,1);
        Txt(Workshop.Jobs[finished],x,Y+148,544,63,41,white,2);
        Txt((profit>=0?"+":"")+Money(profit),x,Y+218,516,91,66,profit<0?accentText:blue,2);
        string[] labels={"Оплата клиента","Комплектующие","Расходы за день"};
        int[] values={paid,-expense,-charges};
        for(int i=0;i<3;i++){
            float y=Y+329+i*54;
            Panel(x,y,477,1,line);
            Txt(labels[i],x,y,304,54,23,muted);
            Txt(Money(values[i]),x+311,y,166,54,23,white,1,A.MiddleRight);
        }
        Btn("К заказам",x,Y+527,477,76,()=>Go(Page.Orders),true,true,26);
        Btn("В мастерскую",x,Y+615,477,65,()=>Go(Page.Room),false,true,22);
    }
}
