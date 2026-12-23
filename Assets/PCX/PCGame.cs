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
    enum Page {Menu,Options,Help,Orders,Finance,Bench,Receipt}
    Page page;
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
        Go(game.job<0?Page.Orders:Page.Bench);
    }
    void Go(Page p){
        pending=verified=drag=false;notice="";page=p;rig.zoom=1;rig.angle=p==Page.Bench?13:44;
        Draw();
    }
    void Back(){
        if(busy)return;
        if(page==Page.Bench&&pending){pending=false;Draw();return;}
        if(page==Page.Finance||page==Page.Receipt)Go(Page.Orders);
        else if(page==Page.Menu)Application.Quit();
        else Go(Page.Menu);
    }
    float Center => page==Page.Menu||page==Page.Receipt?.70f:page==Page.Bench?((R-477+L)*.5f/W):.5f;
    void Draw(){
        width=Screen.width;height=Screen.height;marker=null;state=null;bar=null;
        Layout();
        rig.running=page!=Page.Bench||verified;
        if(page!=Page.Bench)rig.Show(9);
        rig.Tick(Center,page==Page.Menu);
        switch(page){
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
        var pointer=Pointer.current;
        if(page==Page.Bench&&pointer!=null&&!busy){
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
        marker.anchoredPosition=new Vector2(p.x/S-39,p.y/S-H+39);
        marker.localScale=Vector3.one*(1+Mathf.Sin(Time.time*5)*.032f);
    }
    static string Money(int sum)=>sum<0?"−$"+(-sum):"$"+sum;
    void Orders(){
        Panel(0,0,W,H,ink,.986f);Top("Заказы");
        Txt("Выберите заказ",L,Y+104,520,62,32,white,2);
        Txt("До конца дня   "+(3-game.done%3)+" из 3",R-406,Y+111,406,48,22,muted,1,A.MiddleRight);
        string[] desc={"Собрать и проверить системный блок","Очистить три участка корпуса","Установить ПО и проверить запуск","Проверить систему и удалить угрозы","Поставить новую карту и провести тест"};
        if(game.Premium){desc[0]="Игровой ПК с RTX 4080 и 32 ГБ памяти";desc[4]="Установить RTX 4080 и проверить ПК";}
        for(int i=0;i<5;i++){
            int id=i;float y=Y+179+i*84;
            Panel(L,y,R-L,76,dark);
            Panel(L,y,5,76,i==0?gold:line);
            Txt("0"+(i+1),L+23,y,50,76,22,muted,1);
            Txt(Workshop.Jobs[i],L+80,y,299,76,24,white,1);
            Txt(desc[i],L+396,y,479,76,21,muted);
            Txt(Money(game.Fee(i)),R-300,y,129,76,25,blue,1,A.MiddleRight);
            Btn("Принять",R-150,y+6,143,64,()=>{game.StartJob(id);Save();Go(Page.Bench);},i==0);
        }
        Txt("Расходы за день    "+Money(game.Daily),L,Y+612,560,71,23,muted,1);
        Btn("Моя мастерская",R-348,Y+610,348,73,()=>Go(Page.Finance));
    }
    void Finance(){
        Heading("Моя мастерская");
        Txt(Workshop.Rooms[game.room]+"    /    "+Money(game.balance),L,Y+121,780,68,31,blue,2);
        string[] title={game.room==3?"Компания развита":Workshop.Rooms[game.room+1],"Сотрудники   "+game.workers+" / "+game.room,"Кредит   "+Money(game.debt)};
        string[] sub={"Аренда за день "+Money(Workshop.Rent[game.room])+". Новый уровень даёт +$90 за заказ.",
            "Каждый мастер приносит +$35 за заказ. Зарплата $45 в день.","Банк выдаёт $1000. Проценты за день составляют $15."};
        for(int i=0;i<3;i++){
            float y=Y+205+i*131;
            Panel(L,y,R-L,118,dark);
            Txt(title[i],L+25,y+9,720,47,26,white,1);
            Txt(sub[i],L+25,y+52,781,51,21,muted);
        }
        Btn(game.room==3?"Максимум":"Открыть за "+Money(Workshop.Investment[game.room]),R-355,Y+227,332,73,()=>{game.Invest();Save();Draw();},true,game.room<3&&game.balance>=Workshop.Investment[game.room]);
        Btn(game.room==0?"Нужна мастерская":"Нанять",R-355,Y+358,332,73,()=>{game.Hire();Save();Draw();},false,game.workers<game.room);
        Btn(game.debt>0?"Погасить $1000":"Взять $1000",R-355,Y+489,332,73,()=>{game.Credit();Save();Draw();},false,game.balance>=game.debt);
        Txt("Расходы за день   "+Money(game.Daily)+"      /      Выполнено заказов   "+game.done,L,Y+616,R-L,62,22,muted,1);
    }
    void Choose(bool high){
        pro=high;
        if(manual){pending=true;Draw();}else Apply();
    }
    void Apply(){
        if(!game.Fit(pro))return;
        pending=verified=false;pro=false;Save();Beep(790);Draw();
    }
    void Option(float x,float y,bool high){
        string problem=game.Problem(high);
        var b=Btn("",x,y,407,83,()=>Choose(high),false,problem=="");
        var t=b.transform;
        var name=(high?Workshop.Pro:Workshop.Basic)[game.Part];
        Txt(name,16,5,373,38,23,white,1,A.MiddleLeft,t);
        Txt(problem!=""?problem:game.sandbox||game.Cost(high)==0?"Установить":"Купить за "+Money(game.Cost(high)),16,41,370,34,19,problem!=""?gold:blue,1,A.MiddleLeft,t);
    }
    void Bench(){
        int j=game.job;
        Top(game.sandbox?"Песочница":"Верстак");
        rig.Show(j==0?game.step:9,j==1?3-game.step:0,j==4&&game.step==0);
        rig.running=verified||j==2||j==3;
        float x=R-439;
        Panel(x-24,Y+108,455,583,ink);
        Panel(x-24,Y+108,455,4,gold);
        Txt(game.sandbox?"СВОБОДНАЯ СБОРКА":"ЗАКАЗ   /   "+Money(game.Fee(j)),x,Y+125,410,40,19,gold,1);
        Txt(Workshop.Jobs[j],x,Y+165,411,54,32,white,2);
        for(int i=0;i<game.Steps;i++){
            float w=411f/game.Steps; Panel(x+i*w,Y+236,w-5,6,i<game.step?blue:line);
        }
        Txt(game.Ready?"Все этапы выполнены":"Этап "+(game.step+1)+" из "+game.Steps,x,Y+253,327,38,20,muted,1);
        if(game.Ready){
            state=Txt(verified?"Проверка пройдена":"Проверка запуска",x,Y+304,405,54,29,white,1);
            Txt(verified?"Система работает стабильно.":"Убедитесь, что ПК загружается.",x,Y+358,406,54,22,muted);
            Panel(x,Y+428,407,7,line);
            bar=Panel(x,Y+428,verified?407:0,7,blue);
            if(!verified)Btn("Включить ПК",x,Y+462,407,80,()=>StartCoroutine(TestRun()),true);
            else if(!game.sandbox)Btn("Выдать клиенту",x,Y+462,407,80,Finish,true);
            else Btn("Разобрать ПК",x,Y+462,407,80,()=>{game.Cancel();game.StartJob(0);Save();Go(Page.Bench);},true);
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
        if(pending||j==1&&!game.Ready){
            var b=Btn(j==1?"×":"+",0,0,78,78,Apply,true,true,46);
            marker=b.GetComponent<RectTransform>();
        }
        if(!game.sandbox){
            Txt("Детали   "+Money(game.spent)+"     /     Доход   "+Money(game.Fee(j)-game.spent-game.Upkeep),x,Y+559,410,48,20,muted,1);
            Btn("Отменить заказ",x,Y+611,407,61,()=>{game.Cancel();Save();Go(Page.Orders);},false,true,21);
        }else Txt("Сборка без ограничений по цене",x,Y+585,410,64,21,muted);
        Btn("Ракурс",L,Y+617,150,67,()=>{rig.angle=rig.angle>20?0:38;rig.zoom=1;});
        Btn(rig.zoom>1?"Отдалить":"Приблизить",L+162,Y+617,188,67,()=>{rig.zoom=rig.zoom>1?1:1.16f;});
        if(game.Hardware)Btn("Снять",L+362,Y+617,135,67,()=>{game.Undo();verified=pending=false;Save();Draw();},false,game.step>0);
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
        Fade(W*.69f);
        float x=L+31;
        Txt("ЗАКАЗ ВЫПОЛНЕН",x,Y+108,492,48,22,blue,1);
        Txt(Workshop.Jobs[finished],x,Y+157,559,71,42,white,2);
        Txt((profit>=0?"+":"")+Money(profit),x,Y+221,510,108,71,profit<0?gold:blue,2);
        Txt("Оплата клиента     "+Money(paid)+"\nКомплектующие     "+Money(expense)+"\nРасходы за день     "+Money(charges),x,Y+345,508,139,26);
        Btn("К заказам",x,Y+527,412,82,()=>Go(Page.Orders),true,true,28);
    }
}
