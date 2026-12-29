using System;
using UnityEngine;
using UnityEngine.UI;
using A=UnityEngine.TextAnchor;

public partial class PCGame
{
    VirtualOS OS=>game.os;
    const int sky=0x75ccff,mint=0x34d399,snow=0xf2f7ff,slate=0x9eb3ce,
              coral=0xff9578;

    Text taskPercent,metricFps,metricCpu,metricGpu;
    Image taskBar;
    BenchScene benchScene;
    Text dumpPercent,metricWatts;
    GameObject artifacts;
    int lastSample;

    void Requirements(Action<string,bool> Row){
        if(game.Tuning){game.TuningChecklist(Row);return;}
        if(game.Detective){
            Row("Найти причину",game.Ready);
            Row("Исправить поломку",game.Ready);
            Row("POST и Bench3D",game.CheckedPC);
            return;
        }
        if(game.Cleaning){
            Row("Снять стекло",!game.GlassOn||game.sealedCase||game.action==AssemblyAction.SecureGlass);
            Row("Удалить 95% пыли",game.DustProgress>=.95f);
            if(game.Real)Row("Закрепить стекло",game.sealedCase);
            return;
        }
        if(game.Repair)Row("Устранить дефект",game.Ready);
        if(game.Hardware)Row(game.job==4?"Заменить видеокарту":"Собрать ПК",game.Ready);
        Row("Пройти POST",OS.postPassed||game.checkedForTransport);
        if(game.job==0)Row("Установить ОС",OS.installed);
        if(game.job==2)for(int i=0;i<3;i++)Row(VirtualOS.Programs[i],OS.Has(i));
        if(game.job==3){Row("Сканирование",OS.scanned);Row("Удалить угрозы",OS.Clean);}
        if(game.Cleanup){Row("Очистить корзину",OS.emptied);Row("Проверить систему",OS.cleanupPassed);}
        if(game.resale||game.Cleanup)Row("Подключить кабели",OS.AllConnected||game.checkedForTransport);
        if(game.Repair||game.resale)Row("Тест Bench3D",game.PassedBench);
        if(game.targetScore>0)Row("Bench3D ≥ "+game.targetScore+" pts",game.PassedBench);
    }
    readonly Text[] tuningRows=new Text[4];
    void Checklist(float x,float y,float width,float height){
        int index=0;
        bool monitor=page==Page.Monitor;
        void Row(string caption,bool done){
            int color=monitor?snow:done?blue:muted;
            if(done)Icon(Symbol.Check,x,y+(height-24)/2,24,monitor?0x34d399:blue);
            else{
                Tile(x+4,y+(height-16)/2,16,16,monitor?slate:muted,1,null,4);
                Tile(x+5.5f,y+(height-13)/2,13,13,monitor?toolKey:mid,1,null,3);
            }
            var row=Txt(caption,x+35,y,width-36,height,monitor?18:20,color,1);
            if(game.Tuning)tuningRows[index++]=row;
            y+=height;
        }
        Requirements(Row);
        if(game.Tuning&&OS.operation==OSOperation.Benchmark)PrepareTuningRows();
    }

    void PostFeedback(){
        fx.Post(OS.Beeps);
        if(!OS.postPassed)vibration.Pulse(18,true);
    }
    void PowerOn(){startOpen=minimized=false;fx.Play("power_btn");OS.Power(game);PostFeedback();}
    void UseDisplay(Item id){
        var h=game.Layout;
        int table=h.At(id).Table;
        int pc=table<2?h.Computer(table,game):-1;
        if(pc==0&&game.Personal.missing!=0){ShowMissingPart();return;}
        if(pc<0||h.Nearest(game,pc,1)!=id||!(pc==0?game.Personal.disk:game.os).Signal){
            Go(Page.NoSignal);
            return;
        }
        if(pc==0)OpenPersonal(false);
        else if(game.Working||game.Cleaning)Go(Page.Bench);
        else OpenMonitor(true);
    }
    public static string MissingPartHint(int missing){
        string reason=(missing&1)!=0?"Не установлена материнская плата":(missing&2)!=0?"Не установлен процессор":
            (missing&8)!=0?"Не установлена оперативная память":(missing&64)!=0?"Не установлена видеокарта":
            (missing&128)!=0?"Не установлен блок питания":(missing&32)!=0?"Не установлен кулер":"Не установлен накопитель";
        return reason+". Вернитесь к корпусу на верстаке.";
    }
    string signalReason;
    void ShowMissingPart(){
        signalReason=MissingPartHint(game.Personal.missing);Go(Page.NoSignal);
    }
    void SignalUI(){
        var shade=Panel(0,0,W,H,0x030508,.98f);
        shade.raycastTarget=true;
        Txt("Монитор",W/2-210,H/2-120,420,48,22,slate,1,A.MiddleCenter);
        Txt("Нет сигнала",W/2-210,H/2-58,420,66,34,snow,1,A.MiddleCenter);
        Txt(signalReason??"Проверьте питание и подключение HDMI/DP",W/2-385,H/2+5,770,68,21,slate,1,A.MiddleCenter);
        Btn("В гараж",W/2-125,H/2+88,250,62,()=>Go(Page.Room),true);
    }
    void PowerMonitor()=>OpenMonitor(false);
    void OpenMonitor(bool fromDisplay){
        if(game.Working)return;
        var owner=home??game;
        if(!fromDisplay&&owner.Layout.MissingKit(owner,game.localPC?0:1)){
            notice=Garage.KitHint;
            Draw();return;
        }
        if(!OS.Powered){
            PowerOn();Save();
            if(!OS.Powered){notice=game.Detective?"":OS.Connected(0)?"Нет питания":PowerHint;Draw();return;}
        }
        Go(Page.Monitor);
    }
    void OSChange(Action action){
        action();Save();Draw();
    }
    void AdvanceOS(float seconds){
        bool reboot=OS.operation is OSOperation.Install or OSOperation.Reboot;
        var account=home??game;
        int before=account.AwardMask;
        if(OS.Advance(game,seconds)){
            if(game.localPC&&OS.score>0)home.RecordBench(OS.score);
            if(OS.Crashed){vibration.Pulse(18,true);fx.Duck(2.4f);}
            else if(before!=account.AwardMask)vibration.Pulse(30);
            if(OS.relayTrip)fx.Play("panel_click");
            Save();if(reboot)PostFeedback();
            if(page==Page.Monitor||page==Page.Bench)Draw();
        }else if(game.Tuning&&OS.operation==OSOperation.Benchmark&&page==Page.Bench&&orderOpen){
            UpdateTuningRows();
        }else if(page==Page.Monitor&&!OS.NoVideo&&OS.InputReady){
            if(OS.Starting)UpdateStartup();
            else if(OS.Crashed)UpdateDump();
            else if(!minimized){
                if(OS.operation==OSOperation.Benchmark)benchScene?.Render(game,true);
                RefreshTask();
            }
        }
    }
    // The sandbox override belongs to the view, never to the saved disk or calendar.
    public static int WinVersion(int year)=>year<=2012?7:year<2015?8:year<2021?10:11;
    int previewVersion;
    int Version=>game.sandbox&&previewVersion!=0?previewVersion:WinVersion(game.CurrentYear);
    bool Aero=>Version==7;
    bool Modern=>Version==11;
    int accent=>theme==2?primary:Aero?0x1168b9:Modern?electric:0x006cc4;
    int radius=>Modern?15:Aero?10:6;
    const int paper=0xf8fafc,okGreen=0x057449;
    int pen=>theme==2?0x291948:0x142540;
    int secondary=>theme==2?0x544672:0x415874;
    int paperCard=>theme==2?0xfaf8ff:0xffffff;
    int paperBase=>theme==1?0xf5f8fd:theme==2?0xece7fa:0xe9f0fa;
    int paperTint=>theme==2?0xe2d9fa:0xd9e8ff;
    readonly Texture2D[] wallpapers=new Texture2D[12];
    Texture2D Background(int id){
        int index=id==0?Version:id;
        if(!wallpapers[index])wallpapers[index]=Resources.Load<Texture2D>("Textures/OS/win"+(id==0?Version.ToString():"Alt"+id));
        return wallpapers[index];
    }
    Texture2D Wallpaper=>Background(OS.wallpaper);
    bool startOpen,minimized;
    float left,top,span,wx,wy,ww,progressWidth;
    Text liveInfo;
    Font biosFont;
    static readonly OSPage[] clientApps={OSPage.Properties,OSPage.Setup,OSPage.Shield,OSPage.Bench,OSPage.Trash,OSPage.Personalize,OSPage.Tune,OSPage.RGB};
    static readonly string[] clientNames={"Этот ПК","Установщик","ShieldScan","Bench3D","Корзина","Персонализация","TuneX","RGB Sync"};
    static readonly OSPage[] officeApps={OSPage.Properties,OSPage.Mail,OSPage.Business,OSPage.Bench,OSPage.Trash,OSPage.Personalize,OSPage.Tune,OSPage.Store,OSPage.Market,OSPage.RGB};
    static readonly string[] officeNames={"Этот ПК","Почта / Заказы","Моя мастерская","Bench3D","Корзина","Персонализация","TuneX","Магазин","Барахолка","RGB Sync"};
    OSPage[] apps=>game.localPC?officeApps:clientApps;
    string[] namesOS=>game.localPC?officeNames:clientNames;
    static readonly int[] appColor={0x1862ab,0x7142ba,0x00845e,0xc55019,0x496b8c,0x6453a0,electric};

    void RefreshTask(){
        if(!taskBar)return;
        float t=OS.progress;
        taskBar.rectTransform.sizeDelta=new Vector2(progressWidth*t,9);
        taskPercent.text=percentText[Mathf.FloorToInt(t*100)];
        int n=Mathf.FloorToInt(t*benchSteps);
        if(n==lastSample)return;
        lastSample=n;
        if(OS.operation==OSOperation.Install)
            liveInfo.text=t<.51f?"1 / 3    Копирование файлов":t<.87f?"2 / 3    Настройка драйверов":"3 / 3    Перезагрузка";
        if(OS.operation==OSOperation.Scan)
            liveInfo.text=scanText[n];
        if(OS.operation!=OSOperation.Benchmark)return;
        if(game.Tuning&&n%3==0)UpdateTuningRows();
        metricFps.text=benchFps[OS.Fps(game,t)];
        var s=OS.Measure(game,OS.Stress);
        metricCpu.text=sensorText[1][s.cpu];
        metricGpu.text=sensorText[5][s.gpu];
        metricWatts.text=loadText[Mathf.Min(n,loadText.Length-1)];
        artifacts.SetActive(OS.Glitch(game));
    }
    void Progress(float x,float y,float width,string label,int fg,int fill){
        var hud=DynamicHud();
        liveInfo=Txt(label,x,y,width-89,37,20,fg,1,A.MiddleLeft,hud);
        taskPercent=Txt("",x+width-89,y,89,37,21,fg,1,A.MiddleRight,hud);
        Pill(x,y+41,width,9,fg,.19f,hud);
        progressWidth=width;taskBar=Pill(x,y+41,0,9,fill,1,hud);
        RefreshTask();
    }
    Image Box(float x,float y,float w,float h,int color,float alpha=1,int round=0)=>
        round==0?Panel(x,y,w,h,color,alpha):Tile(x,y,w,h,color,alpha,null,round);
    Button Key(string label,float x,float y,float w,float h,Action action,int bg,int fg=0xffffff,
        bool active=true,int size=20,float alpha=1,int round=0){
        var b=Btn("",x,y,w,h,action,false,active);
        var img=b.GetComponent<Image>();
        if(alpha<.4f){
            img.sprite=null;img.type=Image.Type.Simple;img.color=C(bg,alpha);
        }else{
            bool cta=bg==accent||bg==electric||bg==primary||bg==okGreen||bg==stopRed||bg==0x1471bd;
            bool filter=h<=35&&w>60;
            ActionFace(b,bg,filter&&cta&&active,cta&&active,filter?h/2:round==0?4:10,alpha);
        }
        b.name=label;
        if(label!="")Txt(label,5,0,w-10,h,size,fg,1,A.MiddleCenter,b.transform);
        return b;
    }
    void HitArea(string id,float x,float y,float w,float h,Action run,bool active=true){
        Key("",x,y,w,h,run,0,0,active,20,0).name=id;
    }
    void SwitchVersion(){
        if(game.Catalog){
            game.SetSandboxYear(PartCatalog.Years[(game.EraIndex+1)%6]);Save();Draw();return;
        }
        previewVersion=Version==7?8:Version==8?10:Version==10?11:7;
        Draw();
    }
    void MonitorUI(){
        left=L-14;top=Y+72;span=R-L+28;
        taskBar=null;lastSample=-1;
        Panel(0,0,W,H,0x0b1120);
        Tile(left-9,Y+6,span+18,706,0x334155,1,null,17);
        Tile(left-7,Y+8,span+14,702,0x131c31,1,null,16);
        bool signal=!OS.NoVideo;
        Circle(left+15,Y+34,10,signal?0x38bdf8:OS.Connected(0)?0xf59e0b:0x34404c);
        bool firmware=OS.page==OSPage.Bios;
        Txt(!signal?"Монитор":firmware?"PCX Firmware":"WinOS "+Version,left+40,Y+14,firmware?201:146,50,23,snow,1);
        Txt(!signal?"Нет сигнала":OS.Crashed?"Системная ошибка":firmware?LegacyBios?"Legacy BIOS":"UEFI BIOS":OS.page>=OSPage.Desktop?"Рабочий стол":"Загрузка системы",left+(firmware?238:186),Y+14,250,50,18,slate);
        if(game.sandbox&&OS.Signal)Key("Эпоха  •  "+(game.Catalog?game.CurrentYear:Version)+"   ›",W/2-98,Y+14,196,50,SwitchVersion,0x284058,snow,true,20,1,9).name="Сменить эпоху";
        Key(game.localPC?"В гараж":"К корпусу",left+span-181,Y+14,176,50,()=>Go(game.localPC?Page.Room:Page.Bench),0x2563eb,snow,true,21,1,8);
        if(!signal){
            Panel(left,top,span,630,0x030508);
            float x=left+span/2-256,y=top+219;
            Box(x,y,512,192,0x59748b,1,13);
            Box(x+2,y+2,508,188,0x111b28,1,11);
            Icon(Symbol.Screen,x+25,y+17,30,sky);
            Txt("ВХОД    /    HDMI  •  DP",x+69,y+11,391,42,18,sky,1);
            Panel(x+22,y+62,468,1,0x405366);
            Txt("Нет сигнала",x,y+73,512,57,32,snow,1,A.MiddleCenter);
            Txt(OS.Signal?"HDMI 1   /   Переход в режим ожидания":"Проверьте видеокабель на задней панели",x,y+131,512,38,19,slate,0,A.MiddleCenter);
            return;
        }
        if(!OS.InputReady){
            Panel(left,top,span,630,0x030508);
            Txt("Подключите клавиатуру и мышь",W/2-350,top+249,700,82,27,snow,1,A.MiddleCenter);
            return;
        }
        if(OS.Starting)StartupUI();
        else if(OS.Crashed)CrashUI();
        else if(OS.diskError&&OS.page==OSPage.NoBoot){
            Panel(left,top,span,630,0x030508);
            Txt("NO BOOTABLE DEVICE",left+68,top+96,span-136,72,37,snow,1);
            Txt("DISK READ ERROR     /     0xA2",left+68,top+176,span-136,51,24,slate);
            Key("Перезагрузка в BIOS",left+326,top+293,296,60,EnterBios,0x1471bd);
            Key("Перезагрузка",left+68,top+293,245,60,()=>OSChange(PowerOn),0x263d5a);
        }
        else if(OS.page>=OSPage.Desktop)DesktopUI();
        else if(OS.page==OSPage.Bios)BiosUI();
        else BootUI();
        if(game.Detective&&game.Failed(Breakdown.FaultyGPU)&&!game.VideoBlocked&&OS.page>=OSPage.Desktop){
            for(int i=0;i<23;i++){
                float len=span*(.034f+.027f*(i%6));
                Panel(left+(span-len)*((i*37)%101)/101f,top+17+i*26,len,i%4==0?15:4,
                    i%3==0?0xfc397c:i%3==1?0x45fff0:0xb282ff,.84f).name="VRAM glitch";
            }
        }
    }
    void Wall(float height=562){
        var bg=Element("WinOS "+Version,left,top,span,height).gameObject.AddComponent<RawImage>();
        bg.texture=Wallpaper;bg.raycastTarget=false;
    }
    void Logo(float x,float y,float size,int color){
        for(int i=0;i<4;i++)Panel(x+i%2*size*.55f,y+i/2*size*.55f,size*.45f,size*.45f,color);
    }
    void ShutdownOS(){OS.Shutdown();Save();Go(game.localPC?Page.Room:Page.Bench);}
    void Eject(){
        OSChange(()=>{OS.usb=false;if(OS.installed&&OS.page==OSPage.NoBoot)OS.Boot();});
    }
    readonly Image[] bootDots=new Image[12];
    RectTransform bootLine;
    void UpdateStartup(){
        int phase=(int)(OS.progress*64);
        for(int i=0;i<bootDots.Length;i++){
            int age=(phase-i+12)%12;
            bootDots[i].color=C(Modern?0x77caff:snow,Mathf.Max(.08f,1-age*.14f));
        }
        bootLine.sizeDelta=new Vector2((span-96)*OS.progress,3);
    }
    void StartupUI(){
        bool bootable=!OS.diskError&&OS.installed&&!(OS.usbFirst&&OS.usb);
        float cx=left+span/2;
        Panel(left,top,span,630,Aero?0x061021:0x03070e);
        Txt("PCX   /   "+(LegacyBios?"BIOS":"UEFI"),left+47,top+18,350,48,18,slate,1);
        Txt("POST OK",left+span-244,top+18,196,48,18,mint,1,A.MiddleRight);
        if(bootable){
            int[] colors={0xf45c30,0x82bd22,0x13a4ed,0xffbf22};
            for(int i=0;i<4;i++)Panel(cx-66+i%2*69,top+124+i/2*69,63,63,Aero?colors[i]:Modern?0x218eff:0x02adef);
        }else Icon(Symbol.Chip,cx-62,top+128,124,sky);
        Txt(bootable?"WinOS "+Version:"PCX   /   SYSTEM",left,top+279,span,54,31,snow,1,A.MiddleCenter);
        for(int i=0;i<12;i++){
            float a=i*Mathf.PI/6;
            bootDots[i]=Circle(cx+Mathf.Cos(a)*22-3,top+383+Mathf.Sin(a)*22,7,snow);
        }
        Txt(bootable?"Запуск системы":"Поиск загрузочного диска",left,top+425,span,48,20,slate,1,A.MiddleCenter);
        Panel(left+48,top+505,span-96,3,0x182439);
        bootLine=Panel(left+48,top+505,1,3,0x3aaaff).rectTransform;
        Key("[DEL / F2]  Вход в BIOS",left+48,top+532,380,68,EnterBios,0x1471bd,snow,true,24,1,8).name="BIOS";
        Key("Продолжить загрузку",left+span-355,top+532,307,68,()=>OSChange(()=>OS.Boot()),0x202c3d,snow,true,21,1,8);
        UpdateStartup();
    }
    void BootUI(){
        bool post=OS.page==OSPage.Post,ok=OS.postPassed;
        int bg=Version==8?0x42157c:Aero?0x06467b:Modern?0x132b61:0x004594;
        if(!post&&(Aero||Modern))Wall(630);
        Panel(left,top,span,630,post?0x060b13:bg,!post&&(Aero||Modern)?.79f:1);
        float x=W/2-406,y=top+76;
        if(post){
            Txt("PCX   /   "+(LegacyBios?"BIOS":"UEFI")+"     •     Power-On Self-Test",x,y,812,56,24,slate,1);
            Panel(x,y+69,812,2,slate,.5f);
            Txt(ok?"POST OK":OS.fault,x,y+109,812,90,54,ok?mint:coral,1);
            Txt(game.PostReason,x,y+214,812,58,25,snow);
            Key("Вернуться к сборке",x,y+318,423,70,ShutdownOS,0x923939);
        }else{
            Logo(x,y+23,61,snow);
            Txt("Установка WinOS "+Version,x+93,y,720,98,41,snow,1);
            Txt(game.Selected(4).Title+"   •   "+game.Selected(4).specLine,x,y+139,810,50,23,snow);
            if(OS.Busy)Progress(x,y+268,812,"",snow,focusColor);
            else{
                Txt(OS.usb?"USB Boot":"No Bootable Device",x,y+203,812,60,29,snow,1);
                Key(OS.usb?"Установить ОС":"Вставить USB-флешку",x,y+313,423,70,()=>OSChange(()=>{
                    OS.usb=true;OS.Start(OSOperation.Install);
                }),paper,accent,true,22,1,radius);
            }
        }
        if(!OS.Busy){
            if(ok)Key("Перезагрузка в BIOS",x,top+523,229,60,EnterBios,0x263d5a);
            if(OS.usb)Key("Извлечь USB",x+238,top+523,146,60,Eject,0x263d5a);
            Key("Перезагрузка",x+392,top+523,216,60,()=>OSChange(PowerOn),0x263d5a);
            Key("Выключить",x+620,top+523,192,60,ShutdownOS,0x263d5a);
        }
    }
    Texture2D desktopAtlas;
    void AppIcon(int i,float x,float y,float s){
        if(!desktopAtlas)desktopAtlas=Resources.Load<Texture2D>("Textures/DesktopAtlas");
        int cell=apps[i] switch {
            OSPage.RGB=>7,OSPage.Mail=>8,OSPage.Business=>9,OSPage.Store=>10,OSPage.Market=>11,
            OSPage.Trash when OS.emptied=>12,_=>i
        };
        var icon=Widget<RawImage>(Element("App "+apps[i],x,y,s,s));
        icon.texture=desktopAtlas;icon.raycastTarget=false;
        icon.uvRect=new Rect(cell%4*.25f,.75f-cell/4*.25f,.25f,.25f);
    }
    void OpenApp(OSPage id){
        if(!OS.Open(id))return;
        notice="";
        if(id==OSPage.Business)decorTab=false;
        if(id==OSPage.Tune)LoadTune();
        if(id==OSPage.RGB)garageZone=false;
        startOpen=minimized=false;Draw();
    }
    void DesktopUI(){
        Wall();
        ww=Mathf.Min(894,span-502);
        wx=left+234+(span-502-ww)*.5f;wy=top+30;
        if(game.localPC){ww=Mathf.Min(950,span-323);wx=left+306+(span-323-ww)*.5f;}
        int current=Array.IndexOf(apps,OS.page);
        for(int cell=0;cell<(game.localPC?10:7);cell++){
            int i=game.localPC?cell:cell>=5?cell+1:cell;
            float x=left+4+cell/3*109,y=top+20+cell%3*125;
            float width=game.localPC?142:109;
            if(!game.localPC&&cell==6){x=left+4;y=top+395;}
            if(game.localPC){x=left+4+(cell<4||cell==8?0:width);y=top+OfficeRowY(cell);}
            HitArea(namesOS[i],x,y,width,game.localPC?OfficeStep:108,()=>OpenApp(apps[i]),!OS.Busy);
            if(startOpen&&Version==8)continue;
            AppIcon(i,x+(width-61)*.5f,y+3,61);
            var label=Txt(namesOS[i],x+2,y+65,width-4,game.localPC?36:40,game.localPC?(i==5?15:16):18,0xffffff,2,A.MiddleCenter);
            var shadow=label.gameObject.AddComponent<Shadow>();
            shadow.effectDistance=new Vector2(1,-2);shadow.effectColor=new Color(0,0,0,.92f);
        }
        if(current>=0&&!minimized)WindowOS(current);
        if(!game.localPC)OrderRail();
        if(startOpen){
            if(Version==8)Panel(left,top,span,562,0x02091b,.49f);
            HitArea("Скрыть меню",left,top,span,562,()=>{startOpen=false;Draw();});
            StartMenu();
        }
        Taskbar(current);
        if(OS.tuneReset&&OS.page==OSPage.Desktop&&!startOpen){
            Key("Профиль TuneX сброшен из-за нестабильности     ×",W/2-270,top+486,540,58,
                ()=>OSChange(()=>OS.tuneReset=false),0x823820,snow,true,19,1,10);
        }
    }
    void OrderRail(){
        float rail=left+span-267;
        bool done=game.CheckedPC;
        Card(rail,top+18,250,done?259:203,0x0b162b,.92f,14,focusColor);
        Txt(game.resale?"На продажу":game.sandbox?"Песочница":"Лист заказа",rail+15,top+26,220,43,23,0xffffff,2);
        Panel(rail+15,top+72,220,1,focusColor,.58f);
        Checklist(rail+15,top+80,221,33);
        if(done)Key(game.Manual||game.resale?"В гараж":"К выдаче",rail+12,top+214,226,52,()=>Go(game.Manual||game.resale?Page.Room:Page.Bench),okGreen,0xffffff,true,20,1,radius);
    }
    public const int OfficeStep=104, OfficeTop=9, TaskbarTop=562;
    public static int OfficeRowY(int cell)=>OfficeTop+(cell>=8?4:cell%4)*OfficeStep;
    void Taskbar(int current){
        float y=top+TaskbarTop;
        int fg=Modern?pen:0xffffff;
        int bar=Modern?paperBase:Aero?0x123965:Version==8?0x005779:0x0a1324;
        Panel(left,y,span,68,bar,Aero?.77f:.91f);
        if(Aero)Panel(left,y+2,span,29,snow,.12f);
        Panel(left,y,span,1,snow,Modern||Aero?.95f:.32f);
        float x=Modern?W/2-(current>=4?198.5f:166):left+8;
        HitArea("Пуск",x,y,68,66,()=>{startOpen=!startOpen;Draw();},!OS.Busy);
        if(Aero){
            Surface(Panel(x+6,y+5,57,57,accent),0x026bce,1,29,.28f,11,0x83ddff);
            Pill(x+14,y+9,41,20,snow,.29f);
        }else if(startOpen)Card(x+4,y+6,59,56,fg,.16f,radius);
        Logo(x+20,y+19,29,Modern?accent:0xffffff);
        x+=72;
        for(int p=0;p<(current>=4?5:4);p++){
            int id=p==4?current:p;
            bool active=current==id;
            float w=active&&!Modern?192:65;
            if(active){
                if(Modern){
                    Card(x+4,y+5,w-8,56,paperCard,.94f,13,0x9acaef);
                    Pill(x+24,y+55,17,5,accent);
                }else{
                    if(Aero)Card(x+2,y+7,w-4,54,0x32649b,.85f,12,0x8bddff);
                    else Panel(x+2,y+3,w-4,62,0x83b8ed,.17f);
                    if(!Aero)Panel(x+3,y+63,w-6,4,cyan);
                    Txt(game.localPC&&id==1?"Почта":namesOS[id],x+57,y,w-63,66,18,fg,1);
                }
            }
            AppIcon(id,x+12,y+11,42);
            HitArea("Вкладка "+namesOS[id],x,y,w,68,()=>{
                startOpen=false;
                if(active){minimized=!minimized;Draw();}
                else OpenApp(apps[id]);
            },active||!OS.Busy);
            x+=w;
        }
        float tray=left+span-315;
        if(OS.usb){
            HitArea("Извлечь USB",tray-19,y,85,68,Eject,!OS.Busy);
            Icon(Symbol.Usb,tray-13,y+18,30,fg);Txt("USB",tray+18,y,44,66,16,fg,1);
        }
        Icon(Symbol.Wifi,tray+79,y+19,30,fg);
        Icon(sound?Symbol.Sound:Symbol.Mute,tray+137,y+19,30,fg);
        HitArea("Звук ОС",tray+119,y,63,68,()=>{sound=!sound;Save();Draw();});
        Pill(tray+191,y+5,120,58,Modern?paperCard:0x0b223f,Modern?.84f:.58f);
        clockHud=Txt((home??game).WorkTime,tray+194,y+3,115,30,19,fg,1,A.MiddleCenter,DynamicHud());
        Txt(game.Calendar,tray+194,y+31,115,32,17,fg,1,A.MiddleCenter);
    }
    void StartMenu(){
        bool tiles=Version==8;
        float w=tiles?606:Modern?522:444,x=Modern?W/2-w/2:left+3,y=top+145;
        int bg=Aero?0x14487a:tiles?0x092e58:Modern?0xe8f2ff:0x18202d,fg=Modern?pen:0xffffff;
        Card(x,y,w,414,bg,.98f,radius);
        Key("TuneX",x+15,y+8,160,48,()=>OpenApp(OSPage.Tune),appColor[6],snow,true,19,1,radius).name="Пуск TuneX";
        AppIcon(6,x+22,y+15,33);
        for(int i=0;i<4;i++){
            int id=i;
            float px=x+15+(tiles?i%2*292:0),py=y+65+(tiles?i/2*112:i*57);
            float width=tiles?282:w-30,height=tiles?103:54;
            Key("",px,py,width,height,()=>OpenApp(apps[id]),tiles?appColor[i]:fg,fg,true,19,tiles?1:.06f,radius).name="Пуск "+namesOS[i];
            if(tiles)AppIcon(i,px+18,py+27,49);
            else AppIcon(i,px+12,py+8,37);
            Txt(namesOS[i],px+(tiles?84:66),py,width-90,height,21,fg,1);
        }
        Key("Персонализация",x+w-219,y+8,204,48,()=>OpenApp(OSPage.Personalize),fg,fg,true,18,.12f,radius);
        Panel(x+16,y+305,w-32,1,fg,.28f);
        void Command(string name,Symbol symbol,float xx,float width,Action run){
            HitArea(name,xx,y+314,width,94,()=>{startOpen=false;run();});
            Icon(symbol,xx+width/2-15,y+323,30,fg);
            Txt(name,xx,y+358,width,39,17,fg,1,A.MiddleCenter);
        }
        Command("Перезагрузка в BIOS",Symbol.Chip,x,w*.42f,EnterBios);
        Command("Перезагрузка",Symbol.Turn,x+w*.42f,w*.30f,()=>OSChange(PowerOn));
        Command("Выключить",Symbol.Power,x+w*.72f,w*.28f,ShutdownOS);
    }
    void WindowOS(int i){
        float x=wx,y=wy;
        bool utility=apps[i] is OSPage.Tune or OSPage.RGB or OSPage.Bench or OSPage.Shield;
        int bar=utility?toolPanel:Aero?0xb7dcfb:Version==8?accent:paperCard;
        int fg=utility||Version==8?snow:pen;
        int body=utility?(theme==2?0x130f24:0x0b1528):paperBase;
        Surface(Panel(x,y,ww,498,bar),bar,Aero?.94f:.985f,radius,.066f,19);
        if(Aero)Panel(x+9,y+2,ww-18,1,snow,.85f);
        AppIcon(i,x+13,y+6,36);
        Txt(namesOS[i],x+59,y,ww-192,48,21,fg,2);
        float right=x+ww-10;
        var min=Key("",right-98,y+5,46,38,()=>{minimized=true;Draw();},utility?toolKey:paperTint);
        min.name="Свернуть";
        ActionFace(min,utility?toolKey:paperTint,false,false,Aero?6:9);
        Pill(14,22,18,3,utility?snow:pen,1,min.transform);
        var close=Key("",right-46,y+5,46,38,()=>OpenApp(OSPage.Desktop),stopRed,snow,!OS.Busy);
        close.name="Закрыть окно";
        ActionFace(close,stopRed,false,true,Aero?6:9);
        Icon(Symbol.Close,12,8,22,0xffffff,close.transform);
        int inset=Aero?5:1;
        Surface(Panel(x+inset,y+48,ww-inset*2,450-inset,body),body,1,radius-1,.018f,0);
        wx+=20;ww-=40;wy+=62;
        if(apps[i]==OSPage.RGB){RgbUI();return;}
        switch(i){
            case 0:PropertiesUI();break;
            case 1:if(game.localPC)MailUI();else SetupUI();break;
            case 2:if(game.localPC)BusinessUI();else ShieldUI();break;
            case 7:StoreUI();break;
            case 8:MarketUI();break;
            case 3:BenchmarkUI();break;
            case 6:TuneUI();break;
            case 5:BackgroundsUI();break;
            case 4:
                if(!OS.emptied){TrashUI();break;}
                AppIcon(4,wx+ww/2-42,wy+110,84);
                Txt("Корзина пуста",wx,wy+218,ww,54,26,pen,1,A.MiddleCenter);
                if(game.Cleanup)Key(OS.cleanupPassed?"Проверка пройдена":!OS.AllConnected?"Подключите все кабели":"Проверить систему",wx+ww/2-147,wy+298,294,54,
                    ()=>OSChange(()=>OS.VerifyCleanup()),OS.cleanupPassed?okGreen:accent,snow,!OS.cleanupPassed&&OS.AllConnected,20,1,radius);
                break;
        }
    }
    void TrashUI(){
        string[] files={"Временные файлы","Кэш установщика","Журналы обновления"};
        Txt("3 объекта   /   "+OS.JunkMB+" МБ",wx,wy+5,ww,53,24,pen,1);
        for(int i=0;i<files.Length;i++){
            float y=wy+72+i*69;
            Card(wx,y+3,ww,62,paperCard);
            Icon(Symbol.Document,wx+8,y+18,31,secondary);
            Txt(files[i],wx+56,y,ww-200,68,22,pen,1);
            Txt(VirtualOS.JunkSizes[i]+" МБ",wx+ww-140,y,130,68,21,secondary,1,A.MiddleRight);
        }
        Key("Очистить корзину",wx+ww-214,wy+348,214,44,()=>OSChange(()=>OS.EmptyTrash()),accent,0xffffff,true,18,1,Modern?6:0);
    }
    void BackgroundsUI(){
        string[] names={"Классика","Лагуна","Закат","Сумерки"};
        for(int i=0;i<4;i++){
            int id=i;
            float w=ww/2-12,x=wx+i%2*(w+24),y=wy+i/2*207;
            Key("",x,y,w,194,()=>OSChange(()=>OS.SetWallpaper(id)),OS.wallpaper==id?accent:secondary,0xffffff,true,20,1,radius).name=names[i];
            var preview=Element(names[i],x+4,y+4,w-8,144).gameObject.AddComponent<RawImage>();
            preview.texture=Background(id);preview.raycastTarget=false;
            Txt(names[i],x,y+148,w,46,20,0xffffff,1,A.MiddleCenter);
            if(OS.wallpaper==id)Icon(Symbol.Check,x+15,y+157,27,0xffffff);
        }
    }
    void PropertiesUI(){
        Logo(wx+8,wy+14,43,accent);
        Txt("WinOS "+Version+"   /   Свойства системы",wx+72,wy,ww-78,69,26,pen,1);
        int[] slots={1,3,6,4,7};
        for(int i=0;i<5;i++){
            float y=wy+76+i*53;
            var p=game.Selected(slots[i]);
            Card(wx,y+2,ww,48,paperCard);
            Txt(new[]{"CPU","RAM","GPU","Диск","БП"}[i],wx+6,y,83,53,19,secondary,1);
            Txt(i==1?(game.localPC?p.name:game.RamTitle(game.choice[3]))+" · "+game.Channel:p.Title,wx+100,y,ww-358,53,21,pen,1);
            Txt(i==1&&!(game.localPC&&game.Personal.Original(3))?game.RamSpec(game.choice[3]):p.specLine,wx+ww-252,y,246,53,19,Modern?0x20344c:secondary,Modern?1:0,A.MiddleRight);
        }
        Txt("CPU   "+OS.CpuTemp(game)+" °C       •       "+OS.Rpm(game)+" RPM",wx+6,wy+351,ww-257,54,22,game.Hot?0xac2929:okGreen,1);
        RGBButton(wx+ww-236,wy+350,236,true);
    }
    void SetupUI(){
        int[] mb={125,870,548,216,1480};
        Symbol[] symbols={Symbol.Wifi,Symbol.Document,Symbol.Gpu,Symbol.Shield,Symbol.Play};
        Txt("Программа",wx+6,wy,ww-350,38,18,secondary,1);
        Txt("Размер",wx+ww-322,wy,125,38,18,secondary,1);
        Txt("Состояние",wx+ww-180,wy,180,38,18,secondary,1,A.MiddleCenter);
        for(int i=0;i<5;i++){
            int id=i;
            bool need=game.job==2&&i<3,installed=OS.Has(i),running=OS.Installing==i;
            float y=wy+40+i*61;
            Card(wx,y+2,ww,56,paperCard);
            Box(wx+4,y+11,39,39,appColor[i],1,radius);
            Icon(symbols[i],wx+10,y+17,27,0xffffff);
            Txt(VirtualOS.Programs[i],wx+57,y,ww-520,60,21,pen,1);
            if(need)Txt("По заказу",wx+ww-452,y,116,60,17,accent,1);
            Txt(mb[i]+" МБ",wx+ww-322,y,120,60,19,secondary);
            Key(installed?"Установлено":running?"Установка…":"Установить",wx+ww-165,y+11,152,39,
                ()=>OSChange(()=>OS.Start(OSOperation.Program,id)),installed?0xd4f2e5:OS.Busy?0xdce5f1:Aero?0x0055c3:accent,
                installed?okGreen:OS.Busy?secondary:0xffffff,!installed&&!OS.Busy,17,1,Modern?6:0).name="Setup "+i;
        }
        if(OS.Busy)Progress(wx,wy+352,ww,OS.TaskName,pen,accent);
        else Txt(game.job==2?"По заказу установлено   "+OS.RequiredCount+" из 3":"Выберите программу для установки",wx+5,wy+352,ww-10,52,20,game.job==2&&OS.RequiredCount==3?okGreen:secondary,1);
    }
    void ShieldUI(){
        bool found=OS.scanned&&OS.infected&&!OS.Busy;
        int color=found?stopRed:OS.Clean&&!OS.Busy?0x34d399:focusColor;
        Card(wx,wy,ww,95,toolPanel);
        AppIcon(2,wx+9,wy+14,68);
        Txt(OS.Busy?"Проверка файлов":found?"Угрозы найдены":OS.Clean?"Система защищена":"Проверка системы",
            wx+93,wy+5,ww-108,91,26,color,2);
        if(OS.Busy){Progress(wx,wy+200,ww,"",snow,accent);return;}
        if(found){
            Txt("Объект",wx+10,wy+109,ww-222,42,18,slate,1);
            Txt("Уровень риска",wx+ww-194,wy+109,186,42,18,slate,1);
            for(int i=0;i<VirtualOS.Threats.Length;i++){
                float y=wy+153+i*53;
                Card(wx,y+2,ww,48,toolPanel);
                Txt(VirtualOS.Threats[i],wx+10,y,ww-218,52,20,snow);
                Txt(i==2?"Средний":"Высокий",wx+ww-194,y,185,52,19,i==2?amber:color,1);
            }
            Key("Очистить",wx+ww-164,wy+348,164,43,()=>OSChange(()=>OS.CleanThreats()),color,0xffffff,true,18,1,Modern?6:0);
        }else{
            Icon(OS.Clean?Symbol.Check:Symbol.Target,wx+ww/2-49,wy+136,98,color);
            Txt(OS.Clean?"Активных угроз нет":"Запустите полную проверку диска C:",wx,wy+246,ww,51,22,snow,1,A.MiddleCenter);
            Key("Сканировать",wx+ww/2-93,wy+345,186,44,()=>OSChange(()=>OS.Start(OSOperation.Scan)),accent,0xffffff,true,18,1,Modern?6:0);
        }
    }
    void UpdateDump(){
        if(dumpPercent)dumpPercent.text=(Version<10?dumpLegacy:dumpModern)[Mathf.FloorToInt(OS.progress*100)];
    }
    void CrashUI(){
        bool legacy=Version<10;
        Panel(left,top,span,630,legacy?0x000086:0x0067b9);
        float x=left+105,w=span-210;
        if(legacy){
            if(!biosFont)biosFont=Font.CreateDynamicFontFromOSFont(new[]{"Consolas","Courier New","monospace"},22);
            var dump=Txt("WinOS   /   KERNEL STOP\n\nA problem has been detected and WinOS has been shut down.\n\n*** STOP: "+OS.stopCode+
                "\n\nTechnical information:\n    0x00000000  0xFFFFF800  0x00000001\n\nBeginning dump of physical memory...",x,top+42,w,375,23,snow,0);
            if(biosFont)dump.font=biosFont;
        }else{
            Txt(":(",x,top+27,w,161,114,snow);
            Txt("На вашем ПК возникла проблема.\nПосле сбора данных он перезагрузится.",x,top+190,w,115,31,snow);
            if(OS.stopCode=="WHEA_UNCORRECTABLE_ERROR")Icon(Symbol.Chip,x,top+410,89,snow);
            else Slice("QR_"+OS.stopCode,x,top+410,99,99);
            Txt("Код остановки",x+123,top+415,w-130,36,19,snow);
            Txt(OS.stopCode,x+123,top+451,w-130,43,23,snow);
        }
        dumpPercent=Txt("",x,top+(legacy?418:310),w,63,25,snow);
        UpdateDump();
        Txt("Нажмите для перезагрузки",x,top+536,w,55,20,snow);
        // Use a plain rectangular raycast surface right up to all four corners.
        var restart=Panel(left,top,span,630,0,0);
        restart.name="Перезапустить ПК";restart.raycastTarget=true;
        var hit=restart.gameObject.AddComponent<Button>();
        hit.transition=Selectable.Transition.None;
        hit.onClick.AddListener(()=>OSChange(()=>{if(OS.Reboot(game))PostFeedback();}));
    }
    void BenchmarkUI(){
        float w=Mathf.Min(ww,732),h=w*9/16,x=wx+(ww-w)/2;
        Card(wx,wy,ww,412,toolPanel);
        if(OS.Busy){
            PrepareBenchText();
            benchScene??=new BenchScene();
            benchScene.Render(game,true);
            var image=Element("Orbit",x,wy,w,h).gameObject.AddComponent<RawImage>();
            image.texture=benchScene.Texture;image.raycastTarget=false;
            artifacts=Element("Signal loss",x,wy,w,h).gameObject;
            for(int i=0;i<11;i++)Panel(i%4*w*.13f,24+i*24,w*(.23f+i%3*.15f),3+i%5,i%2==0?0xff2976:0x21ffce,.8f,artifacts.transform);
            Box(x+12,wy+12,158,135,0x050c1b,.8f,10);
            Panel(x+12,wy+24,3,111,focusColor);
            Card(x+12,wy+153,529,41,0x050c1b,.91f,9).name="Bench telemetry";
            Pill(x+25,wy+126,130,9,snow,.24f);
            var hud=DynamicHud();
            metricFps=Txt("",x+25,wy+18,138,39,26,focusColor,2,A.MiddleLeft,hud);
            metricCpu=Txt("",x+25,wy+57,138,32,18,snow,1,A.MiddleLeft,hud);
            metricGpu=Txt("",x+25,wy+87,138,32,18,snow,1,A.MiddleLeft,hud);
            metricWatts=Txt("",x+25,wy+155,506,36,18,focusColor,1,A.MiddleLeft,hud);
            progressWidth=130;
            taskBar=Pill(x+25,wy+126,0,9,focusColor,1,hud);
            taskPercent=Txt("",x+w-100,wy+14,81,39,20,snow,1,A.MiddleRight,hud);
            Txt("ORBIT    /    "+game.Selected(6).Title,x+20,wy+h-48,w-40,41,18,snow,1);
            RefreshTask();
            return;
        }
        AppIcon(3,wx+ww/2-48,wy+28,96);
        string status=OS.overheated?"Перегрев CPU":OS.score>0?OS.score+" pts":game.targetScore>0?"Цель   "+game.targetScore+" pts":"Готов к запуску";
        Txt(status,wx,wy+136,ww,54,30,OS.overheated?coral:focusColor,2,A.MiddleCenter);
        string info=game.Selected(6).Title+"   /   "+game.Channel+(game.Dual?" +12%":"");
        Txt(info,wx,wy+184,ww,34,18,sky,1,A.MiddleCenter);
        Txt(DeltaText(OS.Measure(game,1,default,default,false),OS.Measure(game,1)),wx+6,wy+215,ww-12,35,17,0x6ee7b7,1,A.MiddleCenter);
        float load=OS.score>0?1:0;
        Txt((OS.score>0?OS.Fps(game,1)+" FPS      ":"")+"CPU   "+OS.CpuTemp(game,load)+" °C       GPU   "+OS.GpuTemp(game,load)+" °C",
            wx,wy+240,ww,50,21,snow,1,A.MiddleCenter);
        var s=OS.Measure(game,load);
        Txt(s.watts+" Вт   /   "+s.noise+" дБА   /   "+s.rpm+" RPM   /   VRM "+s.vrm+" °C"+(s.Throttled?"   Троттлинг":""),
            wx,wy+287,ww,35,19,s.Throttled?coral:sky,1,A.MiddleCenter);
        Key("Запустить тест",wx+ww/2-107,wy+338,214,54,()=>OSChange(()=>OS.Start(OSOperation.Benchmark)),accent,0xffffff,true,20,1,radius);
    }
}

public partial class PCGame
{
    void OfficeHeader(string caption){
        Txt(caption,wx+6,wy,ww-200,48,23,pen,1);
        Txt(Money(home.balance),wx+ww-190,wy,184,48,22,home.balance<0?0xb91c1c:okGreen,1,A.MiddleRight);
        Panel(wx,wy+49,ww,2,accent);
    }
    void MailCheck(float x,float y,float width,string text,bool done=false){
        Tile(x,y+7,17,17,done?okGreen:0x7790ae,1,null,4);
        Tile(x+1.6f,y+8.6f,13.8f,13.8f,done?okGreen:paperCard,1,null,2.5f);
        if(done)Icon(Symbol.Check,x+1,y+8,15,snow);
        Txt(text,x+26,y,width-26,31,17,done?okGreen:secondary,1);
    }
    void DetectiveCard(float y){
        float x=wx+3,w=ww-26;
        Card(x,y+2,w,123,paperCard);
        Pill(x+1,y+11,5,105,electric);
        Pill(x+17,y+10,183,31,paperTint);
        Icon(Symbol.Target,x+27,y+14,23,electric);
        Txt("Диагностика",x+56,y+8,139,35,18,pen,2);
        Pill(x+211,y+10,291,31,paperBase);
        Txt("Лимит на детали: до "+Money(home.Budget(7)),x+217,y+8,279,35,17,secondary,1,A.MiddleCenter);
        Txt(home.Complaint,x+20,y+41,w-246,45,20,pen,2);
        MailCheck(x+20,y+85,174,"Найти причину");
        MailCheck(x+199,y+85,213,"Устранить поломку");
        MailCheck(x+417,y+85,w-638,"POST и Bench3D");
        Txt("Чистая оплата работы",x+w-222,y+6,203,26,16,secondary,1,A.MiddleCenter);
        Txt("+"+Money(home.Labor(7)),x+w-222,y+29,203,38,28,okGreen,2,A.MiddleCenter);
        Key("Взять заказ",x+w-215,y+69,190,46,()=>{
            home.StartJob(7);
            if(Delivered(home.Detective)){Save();Go(Page.Room);}
            else {notice="Освободите стол приёмки";Draw();}
        },accent,snow,true,18,1,8).name="Принять 7";
    }
    void MailUI(){
        bool generated=home.job<0&&home.PrepareCases();
        if(generated||home.mailReadDay!=home.day){home.mailReadDay=home.day;SaveNow();}
        OfficeHeader("Входящие    /    "+home.Calendar);
        RatingBadge(wx+ww-316,wy+5);
        if(home.job>=0){
            Card(wx-4,wy+66,ww+8,345,paperCard);
            Txt("В работе    •    "+home.JobTitle+(home.Vip?"   /   "+home.VipName:""),wx+6,wy+76,ww-12,54,24,pen,1);
            Txt(Garage.Objective(home),wx+6,wy+136,ww-12,45,20,secondary);
            if(!home.resale&&!home.legacyOrder){
                if(home.Tuning){
                    float y=wy+187;
                    home.TuningChecklist((label,met)=>{
                        MailCheck(wx+8,y,ww-16,label,met);y+=40;
                    });
                    Txt("Работа   "+Money(home.Labor(home.job))+"     /     Лимит на детали   "+Money(home.Budget(home.job)),wx+6,wy+354,ww-12,45,20,okGreen,1);
                    return;
                }
                Txt((home.Detective?"Лимит на детали: до ":"Бюджет на детали   ")+Money(home.Budget(home.job))+"     /     Расходы   "+Money(home.MailExpenses),wx+6,wy+199,ww-12,45,21,pen,1);
                Txt("Чистая оплата работы   "+Money(home.Labor(home.job))+"     /     Бонус   "+Money(home.Bonus),wx+6,wy+254,ww-12,45,21,okGreen,1);
                if(home.NeedsRepairHelp){
                    RepairHelp(home,wx+12,wy+312,ww-24);
                    return;
                }
                Txt(home.Detective?"Клиент компенсирует только замену неисправной детали.":"Превышение бюджета оплачивает мастерская.",wx+6,wy+317,ww-12,44,19,secondary);
            }
            return;
        }
        string[] first={"Сборка · "+home.Default(0,false).socket,"Убрать ≥ 95% пыли","Установить 3 программы","Проверить диск","Установить "+home.Default(6,home.Premium).name,home.Symptom,"Очистить корзину"};
        string[] last={"POST и WinOS с USB","Закрыть корпус","Проверить запуск","Удалить угрозы","Проверить POST","Ремонт и Bench3D","Тест после очистки"};
        Symbol[] icons={Symbol.Case,Symbol.Dust,Symbol.Download,Symbol.Shield,Symbol.Gpu,Symbol.Tools,Symbol.Bin,Symbol.Target,Symbol.Chip,Symbol.Sound};
        bool vip=home.VipOffer;
        int pinned=vip?264:132;
        OfficeList(vip?"Заказы VIP":"Заказы",wx,wy+60,ww,notice==""?355:326,pinned+(Workshop.Jobs.Length-1)*112,()=>{
            if(vip)VipCard(wy+60);
            DetectiveCard(wy+60+(vip?132:0));
            for(int row=0;row<Workshop.Jobs.Length-1;row++){
                int id=home.MailJob(row),target=home.TargetFor(id);
                float y=wy+60+pinned+row*112;
                int stripe=id switch {0=>emerald,8=>0xf97316,9=>0x06afdc,_=>0x8555df};
                Card(wx+3,y,ww-26,104,paperCard);
                Pill(wx+4,y+9,5,86,stripe);
                Pill(wx+20,y+10,40,40,stripe);
                Icon(icons[id],wx+27,y+17,26,snow);
                Txt(Workshop.Jobs[id],wx+73,y+3,ww-330,32,21,pen,2);
                Pill(wx+72,y+36,id==9?370:265,28,paperBase);
                Txt(id>=8?"Bench3D ≥ "+home.MailTarget(id)+"    /    ≤ "+home.HeatLimit(id)+" °C"+(id==9?"    /    ≤ "+home.NoiseLimit+" дБА":""):"Бюджет на детали   "+Money(home.Budget(id)),wx+85,y+35,ww-345,30,17,secondary,1);
                string requirement=id>=8?"Тест без BSOD и отключения питания":target>0?"Pro · Bench3D ≥ "+target:last[id];
                MailCheck(wx+23,y+66,ww-265,(id>=8?"BIOS + TuneX":first[id])+"   /   "+requirement);
                Txt("Чистая оплата работы",wx+ww-245,y+2,203,24,16,secondary,1,A.MiddleCenter);
                Txt("+"+Money(home.Labor(id)),wx+ww-245,y+21,203,33,26,okGreen,2,A.MiddleCenter);
                Key("Взять заказ",wx+ww-238,y+55,190,43,()=>{
                    home.StartJob(id);
                    if(Delivered(home.job==id)){Save();Go(Page.Room);}
                    else {notice="Освободите стол приёмки";Draw();}
                },accent,snow,true,18,1,8).name="Принять "+id;
            }
        });
        if(notice!="")Txt(notice,wx,wy+390,ww,32,16,0xba3530);
    }
    void BusinessUI(){
        OfficeHeader("Моя мастерская");
        RatingBadge(wx+228,wy+5);
        Key(decorTab?"Управление":"Достижения и декор",wx+ww-424,wy,241,44,()=>{decorTab=!decorTab;Draw();},accent,snow,true,18,1,9);
        if(decorTab){DecorUI();return;}
        void Row(int index,Symbol icon,string name,string detail,string label,bool active,Action action){
            float y=wy+52+index*82;
            Slab(wx,y+7,ww,76,paperCard,11);
            float width=ww-(index==2&&home.debt>0?482:315);
            Icon(icon,wx+15,y+27,36,accent);
            Txt(name,wx+68,y+10,width,39,22,pen,1);
            Txt(detail,wx+68,y+46,width,31,index==1?16:19,secondary);
            Key(label,wx+ww-231,y+22,220,48,()=>OSChange(action),accent,snow,active,18,1,radius);

        }
        int price=home.room<3?Workshop.Investment[home.room]:0;
        Row(0,Symbol.House,Workshop.Rooms[home.room],"Аренда за день   "+Money(home.RentToday),price>0?"Расширить   "+Money(price):"Максимум",price>0&&home.balance>=price,()=>home.Invest());
        Row(1,Symbol.User,"Сотрудники   "+home.workers+" / "+home.room,StaffDetails,"Нанять   •   "+Money(home.Wage)+" / день",home.workers<home.room,()=>home.Hire());
        string interest=Money(home.Interest)+" / день";
        Row(2,Symbol.Bank,"Банк    /    Долг   "+Money(home.debt),home.debt>0?"Списание по займу   "+interest:"Нет активного долга · при займе "+interest,
            home.debt>0?"Погасить долг":"Взять кредит   $1000",home.debt==0||home.balance>=home.debt,()=>home.Credit());
        if(home.debt>0){
            int payment=System.Math.Min(250,System.Math.Min(home.debt-1,home.balance));
            if(payment>0)Key("Внести "+Money(payment),wx+ww-393,wy+238,154,48,()=>OSChange(()=>home.Repay(payment)),accent,snow,true,17,1,radius);
        }
        if(home.Catalog){EraRow();return;}
        Txt("Расходы за день   "+Money(home.Daily),wx+6,wy+360,ww-12,49,21,pen,1);
    }
    void PeripheralsUI(){
        string[] names={"Монитор","Клавиатура","Мышь"};
        string[] office={"18″  ·  широкая рамка","Мембранная  ·  104 клавиши","Оптическая  ·  USB"};
        string[] proLine={"31″  ·  тонкая рамка","Механика  ·  RGB","Игровая  ·  RGB"};
        float card=(ww-20)/3;
        for(int i=0;i<3;i++){
            float x=wx+i*(card+10);
            Txt(names[i],x+4,wy+132,card-8,32,19,pen,1,A.MiddleCenter);
            for(int tier=0;tier<2;tier++){
                int sku=tier*3+i;
                int cost=home.sandbox?0:Hands.Prices[sku];
                float y=wy+166+tier*102;
                Card(x,y,card,96,paperCard);
                var id=Hands.Catalog[sku];
                string model=Carryable.Models[Carryable.Base(id)];
                PreviewImage(Resources.Load<Texture2D>("Icons/"+model),x+6,y+3,68,host);
                Txt(tier==0?"Офис  /  2008":i==0?"Игровой  /  Pro":"Игровая  /  Pro",x+79,y+3,card-84,29,17,0x172b43,1);
                int qty=home.Layout.Owned(id)?home.Layout.additional[sku]+1:0;
                if(qty>0)Txt("×"+qty,x+card-49,y+33,44,32,17,okGreen,1,A.MiddleCenter);
                Key(Money(cost),x+79,y+33,card-134,32,()=>OSChange(()=>{
                    notice=Delivered(home.Layout.Buy(home,sku))?names[sku%3]+" • Доставлено на приёмку":"Освободите место на приёмке";
                }),tier==0?0x365370:accent,snow,home.balance>=cost,17,1,6).name="Периферия "+sku;
                Txt(tier==0?office[i]:proLine[i],x+5,y+65,card-10,30,17,0x081521,2,A.MiddleCenter);
            }
        }
        Txt(notice!=""?notice:"Выберите цену для покупки. Доставка на стол приёмки.",wx+6,wy+369,ww-12,38,18,pen);
    }
    void StoreUI(){
        OfficeHeader(storeSlot==10?"Магазин    /    Периферия":"Магазин    /    Склад деталей");
        string[] categories={"Плата","CPU","Паста","ОЗУ","Диски","Кулер","GPU","БП","Кабели","Корпус"};
        float tab=(ww-144)/5;
        for(int i=0;i<categories.Length;i++){
            int id=i;
            bool selected=storeSlot==i;
            Key(categories[i],wx+(i%5)*tab,wy+58+(i/5)*37,tab-5,33,()=>{storeSlot=id;storeScroll=1;notice="";Draw();},
                selected?accent:paperCard,selected?snow:pen,true,17,1,6).name="Категория "+i;
        }
        Key("Периферия",wx+ww-144,wy+58,144,70,()=>{storeSlot=10;notice="";Draw();},
            storeSlot==10?accent:paperCard,storeSlot==10?snow:pen,true,17,1,6);
        if(storeSlot==10){PeripheralsUI();return;}
        if(home.Catalog&&(storeSlot==9||LoosePart.Supported(storeSlot))){CatalogStore();return;}
        if(storeSlot==9){
            Icon(Symbol.Case,wx+28,wy+157,108,accent);
            Txt("Orion   /   Пустой корпус",wx+167,wy+147,ww-395,48,23,pen,1);
            Txt("Соберите ПК из деталей со склада и продайте на Барахолке.",wx+167,wy+201,ww-410,83,19,secondary);
            Key("Купить   "+Money(Workshop.CasePrice),wx+ww-195,wy+172,192,53,()=>OSChange(()=>{
                notice=Delivered(home.BuyCase())?"Корпус доставлен на приёмку":"Освободите место на приёмке";
            }),accent,snow,home.job<0&&!home.sandbox&&home.balance>=Workshop.CasePrice,19,1,radius).name="Купить корпус";
            Txt(notice!=""?notice:home.job>=0?"Сначала завершите текущую работу":"Для сборки нужны все девять категорий, включая пасту и кабели.",wx+17,wy+323,ww-36,65,19,secondary);
            return;
        }
        for(int i=0;i<2;i++){
            bool high=i==1;
            if(high&&!PartCatalog.HasPro(storeSlot))break;
            var part=PartCatalog.Get(storeSlot,high);
            float y=wy+133+i*116;
            Card(wx,y+3,ww,110,paperCard);
            PreviewImage(part.Icon,wx+5,y+12,92,host);
            Txt(part.Title,wx+110,y+12,ww-322,36,21,pen,1);
            Txt(part.specLine,wx+110,y+48,ww-322,30,18,secondary);
            Txt("На складе    × "+home.Personal.Available(storeSlot,high),wx+110,y+77,ww-322,28,17,okGreen,1);
            int price=home.sandbox?0:home.Catalog?home.Consumable(storeSlot):part.price;
            Key("Купить   "+Money(price),wx+ww-196,y+31,187,51,()=>OSChange(()=>notice=Delivered(home.Personal.Buy(home,storeSlot,high))?"Коробка доставлена на стол приёмки":"Освободите место на приёмке"),
                accent,snow,home.balance>=price,19,1,radius).name="Купить "+i;
        }
        Txt(notice!=""?notice:home.resale?"Распакуйте покупку у верстака, чтобы установить её в ПК на продажу.":storeSlot<2?"Плата и процессор устанавливаются вместе. Выберите один сокет.":"Для замены перенесите личный ПК на верстак.",wx+6,wy+366,ww-12,43,18,secondary);
    }
}
