using System;
using UnityEngine;
using UnityEngine.UI;
using A=UnityEngine.TextAnchor;

public partial class PCGame
{
    VirtualOS OS=>game.os;
    const int sky=0x75ccff,mint=0x68e4c4,snow=0xf2f7ff,slate=0x9eb3ce,
              coral=0xff9578;

    Text taskPercent,metricFps,metricCpu,metricGpu;
    Image taskBar;
    BenchScene benchScene;
    Text dumpPercent;
    GameObject artifacts;
    int tuneCpu,tuneGpu,tuneVolts;
    int lastSample;

    void Requirements(Action<string,bool> Row){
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
    void Checklist(float x,float y,float width,float height){
        bool monitor=page==Page.Monitor;
        void Row(string caption,bool done){
            int color=done?(monitor?mint:blue):(monitor?snow:muted);
            if(done)Icon(Symbol.Check,x,y+(height-24)/2,24,color);
            else Circle(x+6,y+(height-12)/2,12,color,.6f);
            Txt(caption,x+35,y,width-36,height,monitor?18:20,color,1);
            y+=height;
        }
        Requirements(Row);
    }

    void PostFeedback(){
        fx.Play(OS.postPassed?"post_beep":"ui_error");
        if(!OS.postPassed)vibration.Pulse(25,true);
    }
    void PowerOn(){startOpen=minimized=false;fx.Play("power_btn");OS.Power(game);if(OS.Powered)PostFeedback();else fx.Play("ui_error");}
    void UseDisplay(Item id){
        var h=game.Layout;
        int table=h.At(id).Table;
        int pc=table<2?h.Computer(table,game):-1;
        if(pc<0||h.Nearest(game,pc,1)!=id||!(pc==0?game.Personal.disk:game.os).Signal){
            Go(Page.NoSignal);
            return;
        }
        if(pc==0&&game.Personal.missing!=0){Go(Page.NoSignal);return;}
        if(pc==0)OpenPersonal(false);
        else if(game.Working||game.Cleaning)Go(Page.Bench);
        else OpenMonitor(true);
    }
    void SignalUI(){
        var shade=Panel(0,0,W,H,0x030508,.98f);
        shade.raycastTarget=true;
        Txt("Монитор",W/2-210,H/2-120,420,48,22,slate,1,A.MiddleCenter);
        Txt("Нет сигнала",W/2-210,H/2-58,420,66,34,snow,1,A.MiddleCenter);
        Txt("Проверьте питание и подключение HDMI/DP",W/2-305,H/2+12,610,44,21,slate,1,A.MiddleCenter);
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
            if(!OS.Powered){notice=OS.Connected(0)?"Нет питания":PowerHint;Draw();return;}
        }
        Go(Page.Monitor);
    }
    void OSChange(Action action){
        action();Save();Draw();
    }
    void AdvanceOS(float seconds){
        bool reboot=OS.operation==OSOperation.Install;
        if(OS.Advance(game,seconds)){
            Save();if(reboot)PostFeedback();
            if(page==Page.Monitor||page==Page.Bench)Draw();
        }else if(page==Page.Monitor&&OS.Signal){
            if(OS.Starting)UpdateStartup();
            else if(OS.Crashed)UpdateDump();
            else if(!minimized){
                if(OS.operation==OSOperation.Benchmark)benchScene?.Render(game,true);
                RefreshTask();
            }
        }
    }
    // The sandbox override belongs to the view, never to the saved disk or calendar.
    public static int WinVersion(int year)=>year<2012?7:year<2015?8:year<2021?10:11;
    int previewVersion;
    int Version=>game.sandbox&&previewVersion!=0?previewVersion:WinVersion(game.CurrentYear);
    bool Aero=>Version==7;
    bool Modern=>Version==11;
    int accent=>Aero?0x1568a5:Version==8?0x007e98:Modern?0x135fc7:0x006cc4;
    int radius=>Modern?15:Aero?8:0;
    const int paper=0xf8fafc,pen=0x17263b,secondary=0x455b70,okGreen=0x087849;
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
    static readonly OSPage[] clientApps={OSPage.Properties,OSPage.Setup,OSPage.Shield,OSPage.Bench,OSPage.Trash,OSPage.Personalize,OSPage.Tune};
    static readonly string[] clientNames={"Этот ПК","Установщик","ShieldScan","Bench3D","Корзина","Персонализация","TuneX"};
    static readonly OSPage[] officeApps={OSPage.Properties,OSPage.Mail,OSPage.Business,OSPage.Bench,OSPage.Trash,OSPage.Personalize,OSPage.Tune,OSPage.Store,OSPage.Market};
    static readonly string[] officeNames={"Этот ПК","Почта / Заказы","Моя мастерская","Bench3D","Корзина","Персонализация","TuneX","Магазин","Барахолка"};
    OSPage[] apps=>game.localPC?officeApps:clientApps;
    string[] namesOS=>game.localPC?officeNames:clientNames;
    static readonly int[] appColor={0x1862ab,0x7142ba,0x00845e,0xc55019,0x496b8c,0x6453a0,0x016d81};

    void RefreshTask(){
        if(!taskBar)return;
        float t=OS.progress;
        taskBar.rectTransform.sizeDelta=new Vector2(progressWidth*t,9);
        taskPercent.text=Mathf.FloorToInt(t*100)+"%";
        int n=Mathf.FloorToInt(t*60);
        if(n==lastSample)return;
        lastSample=n;
        if(OS.operation==OSOperation.Install)
            liveInfo.text=t<.51f?"1 / 3    Копирование файлов":t<.87f?"2 / 3    Настройка драйверов":"3 / 3    Перезагрузка";
        if(OS.operation==OSOperation.Scan)
            liveInfo.text=@"C:\WinOS\System32\"+new[]{"shell","core","net","drivers","audio","kernel"}[n%6]+(120+n)+".dll";
        if(OS.operation!=OSOperation.Benchmark)return;
        metricFps.text=OS.Fps(game,t)+" FPS";
        metricCpu.text="CPU   "+OS.CpuTemp(game,t)+" °C";
        metricGpu.text="GPU   "+OS.GpuTemp(game,t)+" °C";
        artifacts.SetActive(OS.Glitch(game));
    }
    void Progress(float x,float y,float width,string label,int fg,int fill){
        liveInfo=Txt(label,x,y,width-89,37,20,fg,1);
        taskPercent=Txt("",x+width-89,y,89,37,21,fg,1,A.MiddleRight);
        Panel(x,y+41,width,9,fg,.19f);
        progressWidth=width;taskBar=Panel(x,y+41,0,9,fill);
        RefreshTask();
    }
    Image Box(float x,float y,float w,float h,int color,float alpha=1,int round=0)=>
        round==0?Panel(x,y,w,h,color,alpha):Tile(x,y,w,h,color,alpha,null,round);
    Button Key(string label,float x,float y,float w,float h,Action action,int bg,int fg=0xffffff,
        bool active=true,int size=20,float alpha=1,int round=0){
        var b=Btn("",x,y,w,h,action,false,active);
        var img=b.GetComponent<Image>();
        if(round==0){img.type=Image.Type.Simple;img.sprite=null;}
        else img.pixelsPerUnitMultiplier=20f/round;
        img.color=C(bg,alpha);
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
        Circle(left+15,Y+34,10,OS.Signal?0x38bdf8:OS.Connected(0)?0xf59e0b:0x34404c);
        Txt(OS.Signal?"WinOS "+Version:"Монитор",left+40,Y+14,155,50,24,snow,1);
        Txt(!OS.Signal?"Нет сигнала":OS.Crashed?"Системная ошибка":OS.page>=OSPage.Desktop?"Рабочий стол":"Загрузка системы",left+186,Y+14,250,50,18,slate);
        if(game.sandbox&&OS.Signal)Key("Эпоха  •  "+(game.Catalog?game.CurrentYear:Version)+"   ›",W/2-98,Y+14,196,50,SwitchVersion,0x284058,snow,true,20,1,9).name="Сменить эпоху";
        Key(game.localPC?"В гараж":"К корпусу",left+span-181,Y+14,176,50,()=>Go(game.localPC?Page.Room:Page.Bench),0x2563eb,snow,true,21,1,8);
        if(!OS.Signal){
            Panel(left,top,span,630,0x030508);
            float x=left+span/2-256,y=top+219;
            Box(x,y,512,192,0x59748b,1,13);
            Box(x+2,y+2,508,188,0x111b28,1,11);
            Icon(Symbol.Screen,x+25,y+17,30,sky);
            Txt("ВХОД    /    HDMI  •  DP",x+69,y+11,391,42,18,sky,1);
            Panel(x+22,y+62,468,1,0x405366);
            Txt("Нет сигнала",x,y+73,512,57,32,snow,1,A.MiddleCenter);
            Txt("Проверьте видеокабель на задней панели",x,y+131,512,38,19,slate,0,A.MiddleCenter);
            return;
        }
        if(!OS.InputReady){
            Panel(left,top,span,630,0x030508);
            Txt("Подключите клавиатуру и мышь",W/2-350,top+249,700,82,27,snow,1,A.MiddleCenter);
            return;
        }
        if(OS.Starting)StartupUI();
        else if(OS.Crashed)CrashUI();
        else if(OS.page>=OSPage.Desktop)DesktopUI();
        else if(OS.page==OSPage.Bios)BiosUI();
        else BootUI();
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
    bool firmwareTune;
    readonly Image[] bootDots=new Image[12];
    RectTransform bootLine;
    void EnterBios(){
        firmwareTune=false;
        OSChange(()=>OS.Bios());
    }
    void LoadTune(){
        tuneCpu=OS.cpuBoost;tuneGpu=OS.gpuBoost;tuneVolts=OS.voltage;
    }
    void ToggleFirmware(){
        firmwareTune=!firmwareTune;
        if(firmwareTune)LoadTune();
        Draw();
    }
    void SaveFirmware(){
        if(firmwareTune)OS.Tune(tuneCpu,tuneGpu,tuneVolts);
        firmwareTune=false;
        OSChange(()=>OS.Boot());
    }
    void UpdateStartup(){
        int phase=(int)(OS.progress*64);
        for(int i=0;i<bootDots.Length;i++){
            int age=(phase-i+12)%12;
            bootDots[i].color=C(Modern?0x77caff:snow,Mathf.Max(.08f,1-age*.14f));
        }
        bootLine.sizeDelta=new Vector2((span-96)*OS.progress,3);
    }
    void StartupUI(){
        bool bootable=OS.installed&&!(OS.usbFirst&&OS.usb);
        float cx=left+span/2;
        Panel(left,top,span,630,Aero?0x061021:0x03070e);
        Txt("PCX   /   "+(Aero?"BIOS":"UEFI"),left+47,top+18,350,48,18,slate,1);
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
        Key("BIOS",left+48,top+532,170,68,EnterBios,0x1471bd,snow,true,25,1,8);
        Txt("F2  /  Del    ·    Разгон и загрузка",left+240,top+532,470,68,20,slate,1);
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
            Txt("PCX   /   "+(Aero?"BIOS":"UEFI")+"     •     Power-On Self-Test",x,y,812,56,24,slate,1);
            Panel(x,y+69,812,2,slate,.5f);
            Txt(ok?"POST OK":OS.fault,x,y+109,812,90,54,ok?mint:coral,1);
            Txt(game.PostReason,x,y+214,812,58,25,snow);
            Key("Вернуться к сборке",x,y+318,423,70,ShutdownOS,0x923939);
        }else{
            Logo(x,y+23,61,snow);
            Txt("Установка WinOS "+Version,x+93,y,720,98,41,snow,1);
            Txt(game.Selected(4).Title+"   •   "+game.Selected(4).specLine,x,y+139,810,50,23,snow);
            if(OS.Busy)Progress(x,y+268,812,"",snow,mint);
            else{
                Txt(OS.usb?"USB Boot":"No Bootable Device",x,y+203,812,60,29,snow,1);
                Key(OS.usb?"Установить ОС":"Вставить USB-флешку",x,y+313,423,70,()=>OSChange(()=>{
                    OS.usb=true;OS.Start(OSOperation.Install);
                }),paper,accent,true,22,1,radius);
            }
        }
        if(!OS.Busy){
            if(ok)Key("BIOS",x,top+523,145,60,EnterBios,0x263d5a);
            if(OS.usb)Key("Извлечь USB",x+157,top+523,185,60,Eject,0x263d5a);
            Key("Перезагрузка",x+392,top+523,216,60,()=>OSChange(PowerOn),0x263d5a);
            Key("Выключить",x+620,top+523,192,60,ShutdownOS,0x263d5a);
        }
    }
    const int biosBg=0x091426,biosPanel=0x152640,biosMint=0x5ce8d3,biosLilac=0xb3a4ff,biosRadius=12;
    void UefiHeader(){
        Panel(left,top,span,630,biosBg);
        float x=left+30;
        Icon(Symbol.Chip,x,top+22,39,biosMint);
        Txt("PCX   /   UEFI BIOS",x+53,top+8,295,66,26,snow,1);
        for(int i=0;i<2;i++){
            bool active=firmwareTune==(i==1);
            float pos=x+342+i*183;
            Key(i==0?"Обзор BIOS":"Разгон",pos,top+16,172,51,()=>{if(!active)ToggleFirmware();},
                active?biosLilac:biosPanel,active?biosBg:snow,true,20,1,biosRadius);
        }
        Txt(game.Calendar+"      •      POST OK",left+span-386,top+8,356,66,20,biosMint,1,A.MiddleRight);
        Key("Сохранить и загрузить",left+span-430,top+540,400,65,SaveFirmware,biosMint,biosBg,true,21,1,biosRadius);
    }
    void UefiUI(){
        UefiHeader();
        const int bg=biosBg,section=biosPanel,highlight=biosLilac,curve=biosRadius;
        float x=left+30,y=top+87,w=span-60,col=w*.54f,sx=x+col+18,sw=w-col-18;
        Box(x,y,col,290,section,.95f,curve);
        Box(sx,y,sw,290,section,.95f,curve);
        Txt("Оборудование",x+21,y+7,col-42,55,24,highlight,1);
        Txt("Мониторинг",sx+21,y+7,sw-42,55,24,highlight,1);
        int[] slots={1,3,6,4};
        for(int i=0;i<4;i++){
            float r=y+62+i*54;
            Panel(x+21,r,col-42,1,slate,.24f);
            Txt(new[]{"CPU","RAM","GPU","SSD"}[i],x+21,r,82,52,19,slate,1);
            Txt(i==1?game.RamInfo:game.Selected(slots[i]).Title,x+111,r,col-130,52,22,snow,1);
        }
        void Gauge(float cx,string label,string value,float load,int color){
            float gy=y+64;
            Circle(cx-74,gy,148,0x354459);
            var arc=Circle(cx-74,gy,148,color);
            arc.type=Image.Type.Filled;arc.fillMethod=Image.FillMethod.Radial360;
            arc.fillOrigin=(int)Image.Origin360.Top;arc.fillAmount=Mathf.Clamp01(load);
            Circle(cx-63,gy+11,126,section);
            Txt(value,cx-62,gy+42,124,62,24,snow,1,A.MiddleCenter);
            Txt(label,cx-sw/4,gy+153,sw/2,50,19,color,1,A.MiddleCenter);
        }
        Gauge(sx+sw*.25f,game.Hot?"Перегрев":"Процессор",OS.CpuTemp(game)+" °C",OS.CpuTemp(game)/100f,game.Hot?coral:highlight);
        Gauge(sx+sw*.75f,"Кулер CPU",OS.Rpm(game)+" RPM",OS.Rpm(game)/2700f,mint);
        y+=308;
        Box(x,y,col,125,section,1,curve);
        Txt("Порядок загрузки",x+21,y+3,col-42,45,21,slate,1);
        for(int i=0;i<2;i++){
            bool usb=OS.usbFirst==(i==0);
            float xx=x+18+i*(col-27)*.5f;
            Box(xx,y+49,col*.5f-25,59,i==0?highlight:0x354b62,1,curve);
            Icon(usb?Symbol.Usb:Symbol.Board,xx+14,y+62,33,i==0?bg:snow);
            Txt((i+1)+(usb?". USB":". SSD"),xx+61,y+49,col*.5f-100,59,23,i==0?bg:snow,1);
        }
        HitArea(OS.usbFirst?"1. USB   /   2. SSD":"1. SSD   /   2. USB",x,y,col,125,()=>OSChange(()=>OS.usbFirst=!OS.usbFirst));
        Box(sx,y,sw,125,section,1,curve);
        Txt("Профиль памяти",sx+21,y+3,sw-42,45,21,slate,1);
        Txt("XMP     "+(OS.xmp?"Вкл":"Выкл"),sx+21,y+47,sw-177,59,24,snow,1);
        Tile(sx+sw-128,y+51,101,49,OS.xmp?okGreen:0x455975,1,null,24);
        Circle(sx+sw-(OS.xmp?71:123),y+56,39,snow);
        HitArea(OS.xmp?"XMP   Вкл":"XMP   Выкл",sx,y,sw,125,()=>OSChange(()=>OS.SetXmp(!OS.xmp)));
        Txt("CPU  "+CpuMHz(OS.cpuBoost)+" MHz     GPU  "+GpuMHz(OS.gpuBoost)+" MHz     F10",x,top+539,col,68,19,slate,1);
    }
    void BiosUI(){
        if(firmwareTune){FirmwareTuning();return;}
        if(!Aero){UefiUI();return;}
        const int bg=0x000086,edge=0xc6c7cb,hot=0xffef59;
        if(!biosFont)biosFont=Font.CreateDynamicFontFromOSFont(new[]{"Consolas","Courier New","Droid Sans Mono","monospace"},22);
        Text Firmware(string s,float x,float y,float w,float h,int color,int size=22,A align=A.MiddleLeft){
            var t=Txt(s,x,y,w,h,size,color,1,align);
            if(biosFont)t.font=biosFont;
            return t;
        }
        Panel(left,top,span,630,bg);
        float x=left+28,y=top+80,w=span-56,split=w*.64f;
        Panel(left,top,span,39,edge);
        Firmware("PCX BIOS SETUP UTILITY     /     CMOS",x,top,w,39,bg,23,A.MiddleCenter);
        Firmware("Main",x+8,top+39,121,40,hot,19);
        Key("Advanced",x+136,top+39,152,40,ToggleFirmware,bg,snow,true,19);
        Firmware("Hardware Monitor",x+split+23,top+39,w-split-35,40,snow,19);
        Panel(x,y,w,3,edge);Panel(x,y+426,w,3,edge);
        foreach(float a in new[]{0,split,w-3})Panel(x+a,y,3,428,edge);
        Firmware("СИСТЕМА",x+24,y+9,split-40,53,hot);
        Firmware("МОНИТОРИНГ",x+split+23,y+9,w-split-35,53,hot);
        var slots=new[]{1,3,6,4};
        for(int i=0;i<4;i++){
            float r=y+63+i*54;
            Firmware(new[]{"CPU","RAM","GPU","SSD"}[i],x+24,r,76,51,snow);
            Firmware(i==1?game.RamInfo:game.Selected(slots[i]).Title,x+111,r,split-130,51,hot);
        }
        float sx=x+split+25,sw=w-split-46;
        Firmware("CPU      "+OS.CpuTemp(game)+" °C",sx,y+77,sw,53,game.Hot?coral:snow,26);
        Firmware("FAN      "+OS.Rpm(game)+" RPM",sx,y+135,sw,53,snow,26);
        Firmware(game.Hot?"Внимание! Перегрев":"POST    [ OK ]",sx,y+201,sw,50,hot);
        Firmware("CPU  "+CpuMHz(OS.cpuBoost)+" MHz   GPU  "+GpuMHz(OS.gpuBoost)+" MHz",sx,y+271,sw,52,snow,18);
        Key("Разгон",sx,y+338,sw-14,58,ToggleFirmware,edge,bg,true,22);
        void Setting(string name,string label,float row,Action change){
            var b=Key("",x+12,row,split-22,58,()=>OSChange(change),0xe0e4eb);
            b.name=name;
            Firmware(label,x+24,row,split*.4f,58,0x000035);
            Firmware("[ "+name+" ]",x+split*.4f,row,split*.6f-23,58,0x000035,21,A.MiddleRight);
        }
        Setting(OS.usbFirst?"1. USB   /   2. SSD":"1. SSD   /   2. USB","Загрузка",y+290,()=>OS.usbFirst=!OS.usbFirst);
        Setting(OS.xmp?"XMP   Вкл":"XMP   Выкл","Память",y+355,()=>OS.SetXmp(!OS.xmp));
        Firmware("F10   /   Сохранить настройки",x,top+532,w-480,70,hot);
        Key("Сохранить и загрузить",x+w-432,top+532,432,70,SaveFirmware,hot,bg,true,22);
    }
    static readonly string[] appImages={"IconComputer","IconInstaller","IconShield","IconBench","IconBinFull","IconBackdrop","IconTune"};
    void AppIcon(int i,float x,float y,float s){
        string icon=game.localPC&&i==1?"IconMail":game.localPC&&i==2?"IconWorkshop":i==7?"IconStore":i==8?"IconMarket":
            i==4&&OS.emptied?"IconBinEmpty":appImages[i];
        Slice(icon,x,y,s,s);
    }
    void OpenApp(OSPage id){
        if(!OS.Open(id))return;
        notice="";
        if(id==OSPage.Tune)LoadTune();
        startOpen=minimized=false;Draw();
    }
    void DesktopUI(){
        Wall();
        ww=Mathf.Min(894,span-502);
        wx=left+234+(span-502-ww)*.5f;wy=top+30;
        if(game.localPC){ww=Mathf.Min(950,span-323);wx=left+306+(span-323-ww)*.5f;}
        int current=Array.IndexOf(apps,OS.page);
        for(int cell=0;cell<(game.localPC?9:6);cell++){
            int i=game.localPC?cell:cell==5?6:cell;
            float x=left+4+cell/3*109,y=top+20+cell%3*125;
            float width=game.localPC?142:109;
            if(game.localPC){x=left+4+(cell<4||cell==8?0:width);y=top+OfficeRowY(cell);}
            HitArea(namesOS[i],x,y,width,game.localPC?OfficeStep:108,()=>OpenApp(apps[i]),!OS.Busy);
            if(startOpen&&Version==8)continue;
            AppIcon(i,x+(width-61)*.5f,y+3,61);
            var label=Txt(namesOS[i],x+2,y+65,width-4,game.localPC?36:40,game.localPC?(i==5?15:16):18,0xffffff,0,A.MiddleCenter);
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
    }
    void OrderRail(){
        float rail=left+span-267;
        bool done=game.CheckedPC;
        Box(rail,top+18,250,done?259:203,0x081b34,.8f,radius);
        Txt(game.resale?"На продажу":game.sandbox?"Песочница":"Лист заказа",rail+15,top+26,220,43,23,0xffffff,1);
        Panel(rail+15,top+72,220,1,snow,.36f);
        Checklist(rail+15,top+80,221,33);
        if(done)Key(game.Manual||game.resale?"В гараж":"К выдаче",rail+12,top+214,226,52,()=>Go(game.Manual||game.resale?Page.Room:Page.Bench),okGreen,0xffffff,true,20,1,radius);
    }
    public const int OfficeStep=104, OfficeTop=9, TaskbarTop=562;
    public static int OfficeRowY(int cell)=>OfficeTop+(cell==8?4:cell%4)*OfficeStep;
    void Taskbar(int current){
        float y=top+TaskbarTop;
        int fg=Modern?pen:0xffffff;
        if(Aero)Slice("AeroBar",left,y,span,70);
        else Panel(left,y,span,68,Modern?0xe7eef9:Version==8?0x006377:0x151619,Modern?.96f:1);
        float x=Modern?W/2-(current>=4?198.5f:166):left+8;
        HitArea("Пуск",x,y,68,66,()=>{startOpen=!startOpen;Draw();},!OS.Busy);
        if(Aero){
            Circle(x+6,y+5,57,0xddfaff);
            Circle(x+8,y+7,53,0x006cb8);
            Circle(x+13,y+13,42,0x009b85);
            Circle(x+17,y+9,33,snow,.26f);
        }else if(startOpen)Box(x+4,y+6,59,56,fg,.16f,radius);
        Logo(x+20,y+19,29,Modern?0x0868ca:0xffffff);
        x+=72;
        for(int i=0;i<4;i++){
            int id=i;
            float w=current==i&&!Modern?192:65;
            if(current==i){
                Box(x+2,y+6,w-4,56,Modern?0xffffff:0x94cfff,Modern?.8f:.24f,radius);
                Panel(x+8,y+62,w-16,4,Modern?accent:0x65d3ff);
                if(!Modern)Txt(game.localPC&&i==1?"Почта":namesOS[i],x+57,y,w-63,66,19,fg,1);
            }
            AppIcon(i,x+14,y+14,38);
            HitArea("Вкладка "+namesOS[i],x,y,w,68,()=>{
                startOpen=false;
                if(current==id){minimized=!minimized;Draw();}
                else OpenApp(apps[id]);
            },current==i||!OS.Busy);
            x+=w;
        }
        if(current>=4){
            Box(x+3,y+6,58,56,Modern?0xffffff:0x94cfff,Modern?.8f:.24f,radius);
            Panel(x+17,y+61,31,4,Modern?accent:0x65d3ff);
            AppIcon(current,x+14,y+14,38);
            HitArea("Вкладка "+namesOS[current],x,y,65,68,()=>{minimized=!minimized;Draw();});
        }
        float tray=left+span-315;
        if(OS.usb){
            HitArea("Извлечь USB",tray-19,y,85,68,Eject,!OS.Busy);
            Icon(Symbol.Usb,tray-13,y+18,30,fg);Txt("USB",tray+18,y,44,66,16,fg,1);
        }
        Icon(Symbol.Wifi,tray+79,y+19,30,fg);
        Icon(sound?Symbol.Sound:Symbol.Mute,tray+137,y+19,30,fg);
        HitArea("Звук ОС",tray+119,y,63,68,()=>{sound=!sound;Save();Draw();});
        Panel(tray+187,y+12,1,44,fg,.33f);
        Txt(game.WorkTime,tray+194,y+3,115,30,19,fg,1,A.MiddleCenter);
        Txt(game.Calendar,tray+194,y+31,115,32,17,fg,1,A.MiddleCenter);
    }
    void StartMenu(){
        bool tiles=Version==8;
        float w=tiles?606:Modern?522:444,x=Modern?W/2-w/2:left+3,y=top+145;
        int bg=Aero?0x14487a:tiles?0x092e58:Modern?0xe8f2ff:0x18202d,fg=Modern?pen:0xffffff;
        Box(x,y,w,414,bg,1,radius);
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
        Command("BIOS",Symbol.Chip,x,w*.24f,EnterBios);
        Command("Перезагрузка",Symbol.Turn,x+w*.24f,w*.4f,()=>OSChange(PowerOn));
        Command("Выключить",Symbol.Power,x+w*.64f,w*.36f,ShutdownOS);
    }
    void WindowOS(int i){
        float x=wx,y=wy;
        Slice("Shadow",x-16,y-10,ww+32,530);
        Slice(Aero?"Aero":Modern?"Mica":Version==8?"Metro":"Ten",x,y,ww,498);
        if(Aero){
            Panel(x+3,y+1,ww-6,1,0xffffff,.82f);
            Panel(x+5,y+42,ww-10,1,0xffffff,.83f);
        }
        AppIcon(i,x+12,y+7,29);
        Txt(namesOS[i],x+50,y,ww-165,43,19,Version==8?0xffffff:pen,1);
        float right=x+ww-(Aero?8:1);
        HitArea("Свернуть",right-96,y,45,43,()=>{minimized=true;Draw();});
        if(Aero)Slice("AeroMin",right-96,y,45,32);
        Panel(right-80,y+(Aero?20:22),14,2,Aero||Version==8?0xffffff:pen);
        var close=Key("",right-51,y+1,50,40,()=>OpenApp(OSPage.Desktop),0xd92336,snow,!OS.Busy,18,
            Version==8?1:0);
        close.name="Закрыть окно";
        if(Aero)Slice("AeroClose",-1,0,52,32,close.transform);
        if(!Aero&&Version!=8){
            var image=close.GetComponent<Image>();
            image.color=Color.white;
            var palette=close.colors;
            palette.normalColor=palette.selectedColor=palette.disabledColor=Color.clear;
            palette.highlightedColor=C(0xff8e96);palette.pressedColor=C(0xe64248);
            palette.fadeDuration=0;close.colors=palette;
        }
        Icon(Symbol.Close,15,Aero?5:10,21,Aero||Version==8?0xffffff:pen,close.transform);
        int inset=Aero?6:Version==8?2:1;
        Box(x+inset,y+44,ww-inset*2,454-inset,i==3?0x08121f:Modern?0xf9fbfe:0xffffff,1,Modern?10:0);
        wx+=20;ww-=40;wy+=62;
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
            Panel(wx,y,ww,1,0xd1dde9);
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
            Panel(wx,y,ww,1,0xd1dde9);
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
            Panel(wx,y,ww,1,0xd4deea);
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
        int color=found?0xb32434:OS.Clean&&!OS.Busy?okGreen:accent;
        Panel(wx,wy+97,ww,1,0xd3dfeb);
        AppIcon(2,wx+9,wy+14,68);
        Txt(OS.Busy?"Проверка файлов":found?"Угрозы найдены":OS.Clean?"Система защищена":"Проверка системы",
            wx+93,wy+5,ww-108,91,26,color,2);
        if(OS.Busy){Progress(wx,wy+200,ww,"",pen,accent);return;}
        if(found){
            Txt("Объект",wx+10,wy+109,ww-222,42,18,secondary,1);
            Txt("Уровень риска",wx+ww-194,wy+109,186,42,18,secondary,1);
            for(int i=0;i<VirtualOS.Threats.Length;i++){
                float y=wy+153+i*53;
                Panel(wx,y,ww,1,0xcfdae6);
                Txt(VirtualOS.Threats[i],wx+10,y,ww-218,52,20,pen);
                Txt(i==2?"Средний":"Высокий",wx+ww-194,y,185,52,19,i==2?0xa35a00:color,1);
            }
            Key("Очистить",wx+ww-164,wy+348,164,43,()=>OSChange(()=>OS.CleanThreats()),color,0xffffff,true,18,1,Modern?6:0);
        }else{
            Icon(OS.Clean?Symbol.Check:Symbol.Target,wx+ww/2-49,wy+136,98,color);
            Txt(OS.Clean?"Активных угроз нет":"Запустите полную проверку диска C:",wx,wy+246,ww,51,22,pen,1,A.MiddleCenter);
            Key("Сканировать",wx+ww/2-93,wy+345,186,44,()=>OSChange(()=>OS.Start(OSOperation.Scan)),accent,0xffffff,true,18,1,Modern?6:0);
        }
    }
    int CpuMHz(int percent)=>(game.localPC&&game.Personal.Original(1)?2500:game.choice[1]?2500:3800)*(100+percent)/100;
    int GpuMHz(int percent)=>(game.localPC&&game.Personal.Original(6)?540:game.choice[6]?2200:1800)*(100+percent)/100;
    void FirmwareTuning(){
        int bg=Aero?0x000086:biosBg,fg=Aero?0xffef59:biosLilac;
        float x=left+30,w=span-60;
        if(Aero){
            Panel(left,top,span,630,bg);
            Txt("PCX BIOS SETUP UTILITY   /   Advanced",x,top+10,w,61,26,snow,1);
            Key("Обзор BIOS",x+w-218,top+14,218,54,ToggleFirmware,fg,bg,true,20);
            Key("Сохранить и загрузить",x+w-390,top+540,390,65,SaveFirmware,fg,bg,true,22);
        }else UefiHeader();
        wx=x+22;wy=top+99;ww=w*.67f-44;
        Box(x,top+87,w*.67f,433,Aero?0x000070:biosPanel,1,Aero?0:biosRadius);
        TuneUI(true);
        float sx=x+w*.67f+38,sw=w*.33f-58;
        if(!Aero)Box(sx-20,top+87,sw+40,433,biosPanel,1,biosRadius);
        Txt("МОНИТОРИНГ",sx,top+91,sw,57,20,fg,1);
        string[] labels={"CPU","GPU","CPU FAN","VCORE","XMP"};
        string[] values={CpuMHz(OS.cpuBoost)+" MHz",GpuMHz(OS.gpuBoost)+" MHz",OS.Rpm(game)+" RPM",
            (1.2f+.05f*OS.voltage).ToString("F2")+" V",OS.xmp?"Вкл":"Выкл"};
        for(int i=0;i<labels.Length;i++){
            float y=top+154+i*67;
            Panel(sx,y,sw,1,slate,.32f);
            Txt(labels[i],sx,y,sw*.42f,65,19,slate,1);
            Txt(values[i],sx+sw*.42f,y,sw*.58f,65,21,snow,1,A.MiddleRight);
        }
        Txt("Esc   /   Обзор         F10   /   Сохранить и выйти",x,top+541,w-421,63,20,fg,1);
        if(Aero&&biosFont)foreach(var label in host.GetComponentsInChildren<Text>())if(label.text!="−")label.font=biosFont;
    }
    void TuneUI(bool firmware=false){
        int text=firmware?snow:pen,sub=firmware?slate:secondary;
        int track=firmware?0x314765:0xd9e1eb,button=firmware?0x2a405f:0xe8eff6;
        int curve=firmware&&!Aero?biosRadius:Modern?6:0;
        Txt(firmware?"РАЗГОН   /   CPU & GPU":"Частоты и питание",wx,wy,ww,43,23,firmware?biosLilac:pen,2);
        var status=Txt("",wx,wy+265,ww*.49f,46,19,text,1);
        var temps=Txt("",wx+ww*.49f,wy+265,ww*.51f,46,19,sub,1,A.MiddleRight);
        Panel(wx,wy+317,ww,5,track);
        var meter=Panel(wx,wy+317,1,5,okGreen);
        void UpdateRisk(){
            bool risk=VirtualOS.Risk(tuneCpu,tuneGpu,tuneVolts)||game.Hot;
            int heat=Mathf.Max(OS.CpuTemp(game),OS.GpuTemp(game,0));
            int level=Mathf.Max(tuneCpu,tuneGpu);
            int color=risk?0xeb475a:level>=15?0xf8af32:0x14bd91;
            if(!game.Real){
                status.text=risk?"Высокий риск сбоя":"Стабильный режим";
                status.color=C(risk?(firmware?coral:0xb4243d):(firmware?mint:okGreen));
            }else status.text="Температура";
            temps.text="CPU  "+OS.CpuTemp(game)+" °C     GPU  "+OS.GpuTemp(game,0)+" °C";
            meter.color=C(game.Real?(heat>85?coral:mint):color);
            meter.rectTransform.sizeDelta=new Vector2(ww*Mathf.Clamp01(game.Real?heat/100f:risk?1:.22f+level*.025f),5);
        }
        void Row(int index,string name,Func<string> value,int current,int min,int max,Action<int> change){
            float y=wy+45+index*73;
            Txt(name,wx,y,ww*.5f,30,18,sub,1);
            var readout=Txt(value(),wx+ww*.5f,y,ww*.5f,30,19,text,1,A.MiddleRight);
            float width=ww-108;
            var hit=Panel(wx+54,y+29,width,40,0,0);
            hit.raycastTarget=true;
            var slider=hit.gameObject.AddComponent<Slider>();
            slider.name="Slider "+name;
            slider.minValue=min;slider.maxValue=max;slider.wholeNumbers=true;
            slider.navigation=new Navigation{mode=Navigation.Mode.None};
            var rail=Tile(0,16,width,8,track,1,hit.transform,4);
            var fill=Tile(0,0,0,0,0xffffff,1,rail.transform,4);
            var area=Element("Thumb",0,8,width,24,hit.transform);
            var knob=Circle(0,0,24,0xffffff,1,area);
            knob.rectTransform.pivot=Vector2.one*.5f;
            knob.rectTransform.sizeDelta=new Vector2(24,0);
            knob.rectTransform.anchoredPosition=Vector2.zero;
            Circle(6,6,12,firmware?biosBg:0xffffff,1,knob.transform);
            slider.fillRect=fill.rectTransform;slider.handleRect=knob.rectTransform;
            slider.targetGraphic=knob;
            slider.SetValueWithoutNotify(current);
            var minus=Key("−",wx,y+30,39,37,()=>slider.value--,button,text,true,23,1,curve);
            var plus=Key("+",wx+ww-39,y+30,39,37,()=>slider.value++,button,text,true,22,1,curve);
            minus.name=name+" −";plus.name=name+" +";
            void ChangedValue(float raw){
                int n=(int)raw;
                change(n);
                readout.text=value();
                minus.interactable=n>min;plus.interactable=n<max;
                float stress=index==2?Mathf.Abs(n)*.5f:n/5f;
                fill.color=knob.color=C(stress>=.8f?0xe84a58:stress>=.5f?0xf6ad30:0x15bc92);
                UpdateRisk();
            }
            slider.onValueChanged.AddListener(ChangedValue);
            ChangedValue(current);
        }
        Row(0,"CPU +MHz",()=>CpuMHz(tuneCpu)+" MHz   +"+tuneCpu+"%",tuneCpu/5,0,5,n=>tuneCpu=n*5);
        Row(1,"GPU +MHz",()=>GpuMHz(tuneGpu)+" MHz   +"+tuneGpu+"%",tuneGpu/5,0,5,n=>tuneGpu=n*5);
        Row(2,"Напряжение (V)",()=>tuneVolts==0?"Авто  1,20 V":(1.2f+.05f*tuneVolts).ToString("F2")+" V",tuneVolts,-2,2,n=>tuneVolts=n);
        Key("Сброс",wx,wy+354,122,46,()=>OSChange(()=>{tuneCpu=tuneGpu=tuneVolts=0;OS.Tune(0,0,0);}),button,text,true,19,1,curve);
        Key("Применить",wx+ww-166,wy+354,166,46,()=>OSChange(()=>OS.Tune(tuneCpu,tuneGpu,tuneVolts)),firmware?biosMint:accent,firmware?biosBg:0xffffff,true,19,1,curve);
    }
    void UpdateDump(){
        if(dumpPercent)dumpPercent.text=(Version<10?"Dumping physical memory: ":"Сбор данных   ")+Mathf.FloorToInt(OS.progress*100)+"%";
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
            Slice("QR_"+OS.stopCode,x,top+410,99,99);
            Txt("Код остановки",x+123,top+415,w-130,36,19,snow);
            Txt(OS.stopCode,x+123,top+451,w-130,43,23,snow);
        }
        dumpPercent=Txt("",x,top+(legacy?418:310),w,63,25,snow);
        UpdateDump();
        Txt("Нажмите для перезагрузки",x,top+536,w,55,20,snow);
        HitArea("Перезапустить ПК",left,top,span,630,()=>OSChange(()=>OS.Reboot(game)));
    }
    void BenchmarkUI(){
        float w=Mathf.Min(ww,732),h=w*9/16,x=wx+(ww-w)/2;
        Panel(wx,wy,ww,412,0x061124);
        if(OS.Busy){
            benchScene??=new BenchScene();
            benchScene.Render(game,true);
            var image=Element("Orbit",x,wy,w,h).gameObject.AddComponent<RawImage>();
            image.texture=benchScene.Texture;image.raycastTarget=false;
            artifacts=Element("Signal loss",x,wy,w,h).gameObject;
            for(int i=0;i<11;i++)Panel(i%4*w*.13f,24+i*24,w*(.23f+i%3*.15f),3+i%5,i%2==0?0xff2976:0x21ffce,.8f,artifacts.transform);
            Box(x+12,wy+12,158,135,0x050c1b,.8f,10);
            Panel(x+12,wy+24,3,111,mint);
            metricFps=Txt("",x+25,wy+18,138,39,26,mint,2);
            metricCpu=Txt("",x+25,wy+57,138,32,18,snow,1);
            metricGpu=Txt("",x+25,wy+87,138,32,18,snow,1);
            progressWidth=130;
            Panel(x+25,wy+126,130,6,snow,.24f);
            taskBar=Panel(x+25,wy+126,0,6,mint);
            taskPercent=Txt("",x+w-100,wy+14,81,39,20,snow,1,A.MiddleRight);
            Txt("ORBIT    /    "+game.Selected(6).Title,x+20,wy+h-48,w-40,41,18,snow,1);
            RefreshTask();
            return;
        }
        AppIcon(3,wx+ww/2-48,wy+28,96);
        string status=OS.overheated?"Перегрев CPU":OS.score>0?OS.score+" pts":game.targetScore>0?"Цель   "+game.targetScore+" pts":"Готов к запуску";
        Txt(status,wx,wy+136,ww,54,30,OS.overheated?coral:mint,2,A.MiddleCenter);
        string info=game.Selected(6).Title+"   /   "+game.Channel+(game.Dual?" +12%":"");
        Txt(info,wx,wy+192,ww,42,19,sky,1,A.MiddleCenter);
        float load=OS.score>0?1:0;
        Txt((OS.score>0?OS.Fps(game,1)+" FPS      ":"")+"CPU   "+OS.CpuTemp(game,load)+" °C       GPU   "+OS.GpuTemp(game,load)+" °C",
            wx,wy+240,ww,50,21,snow,1,A.MiddleCenter);
        Key("Запустить тест",wx+ww/2-107,wy+320,214,54,()=>OSChange(()=>OS.Start(OSOperation.Benchmark)),accent,0xffffff,true,20,1,radius);
    }
}

public partial class PCGame
{
    void OfficeHeader(string caption){
        Txt(caption,wx+6,wy,ww-200,48,23,pen,1);
        Txt(Money(home.balance),wx+ww-190,wy,184,48,22,home.balance<0?0xb91c1c:okGreen,1,A.MiddleRight);
        Panel(wx,wy+49,ww,2,accent);
    }
    void MailUI(){
        if(home.mailReadDay!=home.day){home.mailReadDay=home.day;Save();}
        OfficeHeader("Входящие    /    "+home.Calendar);
        if(home.job>=0){
            Txt("В работе    •    "+home.JobTitle,wx+6,wy+76,ww-12,54,24,pen,1);
            Txt(Garage.Objective(home),wx+6,wy+136,ww-12,45,20,secondary);
            if(!home.resale&&!home.legacyOrder){
                Txt("Бюджет на детали   "+Money(home.Budget(home.job))+"     /     Расходы   "+Money(home.Expenses),wx+6,wy+199,ww-12,45,21,pen,1);
                Txt("Чистая оплата работы   "+Money(home.Labor(home.job))+"     /     Бонус   "+Money(home.Bonus),wx+6,wy+254,ww-12,45,21,okGreen,1);
                Txt("Превышение бюджета оплачивает мастерская.",wx+6,wy+317,ww-12,44,19,secondary);
            }
            return;
        }
        string[] first={"Сборка · "+home.Default(0,false).socket,"Убрать ≥ 95% пыли","Установить 3 программы","Проверить диск","Установить "+home.Default(6,home.Premium).name,home.Symptom,"Очистить корзину"};
        string[] last={"POST и WinOS с USB","Закрыть корпус","Проверить запуск","Удалить угрозы","Проверить POST","Ремонт и Bench3D","Тест после очистки"};
        Symbol[] icons={Symbol.Case,Symbol.Dust,Symbol.Download,Symbol.Shield,Symbol.Gpu,Symbol.Tools,Symbol.Bin};
        OfficeList("Заказы",wx,wy+60,ww,notice==""?355:326,Workshop.Jobs.Length*119,()=>{
            for(int row=0;row<Workshop.Jobs.Length;row++){
                int id=home.MailJob(row),target=home.TargetFor(id);
                float y=wy+60+row*119;
                Box(wx,y,ww-20,111,0xeaf1f9,1,10);
                Box(wx+12,y+13,45,45,0xd2e4fa,1,10);
                Icon(icons[id],wx+20,y+21,29,accent);
                Txt(Workshop.Jobs[id],wx+71,y+4,ww-350,34,22,pen,2);
                Txt("Бюджет на детали   "+Money(home.Budget(id)),wx+71,y+37,ww-330,30,19,secondary,1);
                string requirement=target>0?"Pro · Bench3D ≥ "+target:last[id];
                Txt(first[id]+"   /   "+requirement,wx+18,y+68,ww-245,35,18,pen,1);
                Txt("Чистая оплата работы",wx+ww-242,y+3,211,25,17,secondary,1,A.MiddleCenter);
                Txt("+"+Money(home.Labor(id)),wx+ww-242,y+25,211,33,25,okGreen,2,A.MiddleCenter);
                Key("Взять заказ",wx+ww-229,y+60,185,44,()=>{
                    home.StartJob(id);
                    if(Delivered(home.job==id)){Save();Go(Page.Room);}
                    else {notice="Освободите стол приёмки";Draw();}
                },accent,snow,true,18,1,8).name="Принять "+id;
            }
        });
        if(notice!="")Txt(notice,wx,wy+390,ww,32,16,0xba3530);
    }
    void BusinessUI(){
        OfficeHeader("Моя мастерская    /    "+Workshop.Rooms[home.room]);
        void Row(int index,Symbol icon,string name,string detail,string label,bool active,Action action){
            float y=wy+52+index*82;
            Icon(icon,wx+10,y+28,40,accent);
            Txt(name,wx+68,y+10,ww-310,39,22,pen,1);
            Txt(detail,wx+68,y+49,ww-310,36,19,secondary);
            Key(label,wx+ww-223,y+24,222,50,()=>OSChange(action),accent,snow,active,18,1,radius);
            Panel(wx,y+81,ww,1,0xd5dfec);
        }
        int price=home.room<3?Workshop.Investment[home.room]:0;
        Row(0,Symbol.House,"Помещение","Аренда за день   "+Money(home.RentToday),price>0?"Расширить   "+Money(price):"Максимум",price>0&&home.balance>=price,()=>home.Invest());
        Row(1,Symbol.User,"Сотрудники   "+home.workers+" / "+home.room,"Зарплата за день   "+Money(home.Salary),"Нанять   •   "+Money(home.Wage)+" / день",home.workers<home.room,()=>home.Hire());
        string interest=Money(home.Interest)+" / день";
        Row(2,Symbol.Bank,"Банк    /    Долг   "+Money(home.debt),home.debt>0?"Списание по займу   "+interest:"Нет активного долга · при займе "+interest,
            home.debt>0?"Погасить долг":"Взять кредит   $1000",home.debt==0||home.balance>=home.debt,()=>home.Credit());
        if(home.debt>0){
            int payment=System.Math.Min(250,System.Math.Min(home.debt-1,home.balance));
            if(payment>0)Key("Внести "+Money(payment),wx+ww-393,wy+240,154,50,()=>OSChange(()=>home.Repay(payment)),accent,snow,true,17,1,radius);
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
                Box(x,y,card,97,0xd4e0ed,1,8);
                Box(x+1,y+1,card-2,95,0xffffff,1,8);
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
                selected?accent:0xe6edf5,selected?snow:pen,true,17,1,6).name="Категория "+i;
        }
        Key("Периферия",wx+ww-144,wy+58,144,70,()=>{storeSlot=10;notice="";Draw();},
            storeSlot==10?accent:0xe6edf5,storeSlot==10?snow:pen,true,17,1,6);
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
            Panel(wx,y,ww,1,0xd5dfec);
            PreviewImage(part.Icon,wx+5,y+12,92,host);
            Txt(part.Title,wx+110,y+12,ww-322,36,21,pen,1);
            Txt(part.specLine,wx+110,y+48,ww-322,30,18,secondary);
            Txt("На складе    × "+home.Personal.Available(storeSlot,high),wx+110,y+77,ww-322,28,17,okGreen,1);
            int price=home.sandbox?0:home.Catalog?home.Consumable(storeSlot):part.price;
            Key("Купить   "+Money(price),wx+ww-196,y+31,196,51,()=>OSChange(()=>notice=Delivered(home.Personal.Buy(home,storeSlot,high))?"Коробка доставлена на стол приёмки":"Освободите место на приёмке"),
                accent,snow,home.balance>=price,19,1,radius).name="Купить "+i;
        }
        Txt(notice!=""?notice:home.resale?"Распакуйте покупку у верстака, чтобы установить её в ПК на продажу.":storeSlot<2?"Плата и процессор устанавливаются вместе. Выберите один сокет.":"Для замены перенесите личный ПК на верстак.",wx+6,wy+366,ww-12,43,18,secondary);
    }
}
