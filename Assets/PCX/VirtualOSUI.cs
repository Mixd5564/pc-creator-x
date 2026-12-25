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
    readonly Image[] samples=new Image[36];
    int lastSample;

    void Requirements(Action<string,bool> Row){
        if(game.Cleaning){
            Row("Снять стекло",!game.GlassOn||game.sealedCase||game.action==AssemblyAction.SecureGlass);
            Row("Удалить 95% пыли",game.DustProgress>=.95f);
            if(game.Real)Row("Закрепить стекло",game.sealedCase);
            return;
        }
        if(game.Hardware)Row(game.job==4?"Заменить видеокарту":"Собрать ПК",game.Ready);
        Row("Пройти POST",OS.postPassed);
        if(game.job==0)Row("Установить ОС",OS.installed);
        if(game.job==2)for(int i=0;i<3;i++)Row(VirtualOS.Programs[i],OS.Has(i));
        if(game.job==3){Row("Сканирование",OS.scanned);Row("Удалить угрозы",OS.Clean);}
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
        fx.Play(OS.postPassed?"post_ok":"post_err");
        if(!OS.postPassed)vibration.Pulse(25,true);
    }
    void PowerOn(){startOpen=minimized=false;OS.Power(game);PostFeedback();}
    void PowerMonitor(){
        if(!OS.Powered){PowerOn();Save();}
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
        }else if(page==Page.Monitor)RefreshTask();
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
    Texture2D Wallpaper=>wallpapers[Version]?wallpapers[Version]:wallpapers[Version]=Resources.Load<Texture2D>("Textures/OS/win"+Version);
    bool startOpen,minimized;
    float left,top,span,wx,wy,ww,progressWidth;
    Text liveInfo;
    Font biosFont;
    static readonly OSPage[] apps={OSPage.Properties,OSPage.Setup,OSPage.Shield,OSPage.Bench,OSPage.Trash};
    static readonly string[] namesOS={"Этот ПК","Установщик","ShieldScan","Bench3D","Корзина"};
    static readonly Symbol[] appGlyph={Symbol.Screen,Symbol.Download,Symbol.Shield,Symbol.Gpu,Symbol.Bin};
    static readonly int[] appColor={0x1862ab,0x7142ba,0x00845e,0xc55019,0x496b8c};

    void RefreshTask(){
        if(!taskBar)return;
        float t=OS.progress;
        taskBar.rectTransform.sizeDelta=new Vector2(progressWidth*t,9);
        taskPercent.text=Mathf.FloorToInt(t*100)+"%";
        int n=Mathf.FloorToInt(t*samples.Length);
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
        for(int i=0;i<samples.Length;i++)samples[i].enabled=i<=n;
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
        if(label!="")Txt(label,x+5,y,w-10,h,size,fg,1,A.MiddleCenter);
        return b;
    }
    void HitArea(string id,float x,float y,float w,float h,Action run,bool active=true){
        Key("",x,y,w,h,run,0,0,active,20,0).name=id;
    }
    void SwitchVersion(){
        previewVersion=Version==7?8:Version==8?10:Version==10?11:7;
        Draw();
    }
    void MonitorUI(){
        left=L-14;top=Y+72;span=R-L+28;
        taskBar=null;lastSample=-1;
        Panel(0,0,W,H,0x03070b);
        Tile(left-9,Y+6,span+18,706,0x26303b,1,null,17);
        Tile(left-7,Y+8,span+14,702,0x0d131b,1,null,16);
        Circle(left+15,Y+34,10,0x7af1d1);
        Txt("WinOS "+Version,left+40,Y+14,155,50,24,snow,1);
        Txt(OS.page>=OSPage.Desktop?"Рабочий стол":"Загрузка системы",left+186,Y+14,250,50,18,slate);
        if(game.sandbox)Key("Эпоха  •  "+Version+"   ›",W/2-98,Y+14,196,50,SwitchVersion,0x284058,snow,true,20,1,9).name="Сменить эпоху";
        Key("К корпусу",left+span-181,Y+14,176,50,()=>Go(Page.Bench),0x293646,snow,true,21,1,8);
        if(OS.page>=OSPage.Desktop)DesktopUI();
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
    void ShutdownOS(){OS.Shutdown();Save();Go(Page.Bench);}
    void Eject(){
        OSChange(()=>{OS.usb=false;if(OS.installed&&OS.page==OSPage.NoBoot)OS.Boot();});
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
            if(ok)Key("Продолжить загрузку",x,y+318,423,70,()=>OSChange(()=>OS.Boot()),accent);
            else Key("Вернуться к сборке",x,y+318,423,70,ShutdownOS,0x923939);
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
            if(ok)Key("BIOS",x,top+523,145,60,()=>OSChange(()=>OS.Bios()),0x263d5a);
            if(OS.usb)Key("Извлечь USB",x+157,top+523,185,60,Eject,0x263d5a);
            Key("Перезагрузка",x+392,top+523,216,60,()=>OSChange(PowerOn),0x263d5a);
            Key("Выключить",x+620,top+523,192,60,ShutdownOS,0x263d5a);
        }
    }
    void UefiUI(){
        bool early=Version==8;
        int bg=early?0x193955:Modern?0x0d1023:0x101822;
        int section=early?0x203e5c:Modern?0x1e2240:0x1b2835;
        int highlight=early?0x62e3ff:Modern?0xb5abff:0x68dbe2;
        int curve=Modern?15:0;
        Panel(left,top,span,630,bg);
        if(early){
            for(int i=0;i<span;i+=30)Panel(left+i,top,1,630,highlight,.14f);
            for(int i=0;i<630;i+=30)Panel(left,top+i,span,1,highlight,.14f);
        }
        float x=left+30,y=top+87,w=span-60,col=w*.54f,sx=x+col+18,sw=w-col-18;
        Icon(Symbol.Chip,x,top+22,40,highlight);
        Txt("PCX   /   UEFI BIOS",x+56,top+8,416,66,29,snow,1);
        Txt(game.Calendar+"      •      POST OK",sx,top+8,sw,66,21,mint,1,A.MiddleRight);
        Box(x,y,col,290,section,.95f,curve);
        Box(sx,y,sw,290,section,.95f,curve);
        Txt("Оборудование",x+21,y+7,col-42,55,24,highlight,1);
        Txt("Мониторинг",sx+21,y+7,sw-42,55,24,highlight,1);
        int[] slots={1,3,6,4};
        for(int i=0;i<4;i++){
            float r=y+62+i*54;
            Panel(x+21,r,col-42,1,slate,.24f);
            Txt(new[]{"CPU","RAM","GPU","SSD"}[i],x+21,r,82,52,19,slate,1);
            Txt(game.Selected(slots[i]).Title,x+111,r,col-130,52,22,snow,1);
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
        Txt("Коснитесь диска, чтобы изменить приоритет",x,top+539,col,68,19,slate);
        Key("Сохранить и загрузить",sx,top+539,sw,68,()=>OSChange(()=>OS.Boot()),highlight,bg,true,22,1,curve);
    }
    void BiosUI(){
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
        Firmware("PCX BIOS SETUP UTILITY   •   CMOS",
            x,top+7,w,62,snow,27,A.MiddleCenter);
        Panel(x,y,w,3,edge);Panel(x,y+426,w,3,edge);
        foreach(float a in new[]{0,split,w-3})Panel(x+a,y,3,428,edge);
        Firmware("СИСТЕМА",x+24,y+9,split-40,53,hot);
        Firmware("МОНИТОРИНГ",x+split+23,y+9,w-split-35,53,hot);
        var slots=new[]{1,3,6,4};
        for(int i=0;i<4;i++){
            float r=y+63+i*54;
            Firmware(new[]{"CPU","RAM","GPU","SSD"}[i],x+24,r,76,51,snow);
            Firmware(game.Selected(slots[i]).Title,x+111,r,split-130,51,hot);
        }
        float sx=x+split+25,sw=w-split-46;
        Firmware("CPU      "+OS.CpuTemp(game)+" °C",sx,y+77,sw,53,game.Hot?coral:snow,26);
        Firmware("FAN      "+OS.Rpm(game)+" RPM",sx,y+135,sw,53,snow,26);
        Firmware(game.Hot?"Внимание! Перегрев":"POST    [ OK ]",sx,y+201,sw,50,hot);
        Firmware("Нажмите на параметр,\nчтобы изменить значение.",sx,y+294,sw,106,snow,19);
        void Setting(string name,string label,float row,Action change){
            var b=Key("",x+12,row,split-22,58,()=>OSChange(change),0xe0e4eb);
            b.name=name;
            Firmware(label,x+24,row,split*.4f,58,0x000035);
            Firmware("[ "+name+" ]",x+split*.4f,row,split*.6f-23,58,0x000035,21,A.MiddleRight);
        }
        Setting(OS.usbFirst?"1. USB   /   2. SSD":"1. SSD   /   2. USB","Загрузка",y+290,()=>OS.usbFirst=!OS.usbFirst);
        Setting(OS.xmp?"XMP   Вкл":"XMP   Выкл","Память",y+355,()=>OS.SetXmp(!OS.xmp));
        Firmware("F10   /   Сохранить настройки",x,top+532,w-480,70,hot);
        Key("Сохранить и загрузить",x+w-432,top+532,432,70,()=>OSChange(()=>OS.Boot()),hot,bg,true,22);
    }
    void AppIcon(int i,float x,float y,float s){
        int c=appColor[i];
        if(Aero){
            Circle(x,y+2,s,0x0d2447,.6f);
            Circle(x,y,s,0xe2faff);
            Circle(x+2,y+2,s-4,c);
            Circle(x+s*.18f,y+s*.06f,s*.53f,0xffffff,.18f);
        }else Box(x,y,s,s,c,1,Modern?10:0);
        Icon(appGlyph[i],x+s*.15f,y+s*.15f,s*.7f,0xffffff);
    }
    void OpenApp(OSPage id){
        if(!OS.Open(id))return;
        startOpen=minimized=false;Draw();
    }
    void DesktopUI(){
        Wall();
        wx=left+151;ww=Mathf.Min(894,span-438);
        wx+=(span-438-ww)*.5f;wy=top+30;
        int current=Array.IndexOf(apps,OS.page);
        for(int i=0;i<apps.Length;i++){
            int id=i;
            float x=left+4,y=top+10+i*109;
            HitArea(namesOS[i],x,y,140,104,()=>OpenApp(apps[id]),!OS.Busy);
            if(startOpen&&Version==8)continue;
            AppIcon(i,x+42,y+4,56);
            var label=Txt(namesOS[i],x,y+62,140,35,19,0xffffff,1,A.MiddleCenter);
            var shadow=label.gameObject.AddComponent<Shadow>();
            shadow.effectDistance=new Vector2(1,-2);shadow.effectColor=new Color(0,0,0,.92f);
        }
        if(current>=0&&!minimized)WindowOS(current);
        float rail=left+span-267;
        bool done=game.CanDeliver;
        Box(rail,top+18,250,done?259:203,0x081b34,.8f,radius);
        Txt(game.sandbox?"Песочница":"Лист заказа",rail+15,top+26,220,43,23,0xffffff,1);
        Panel(rail+15,top+72,220,1,snow,.36f);
        Checklist(rail+15,top+80,221,33);
        if(done)Key("К выдаче",rail+12,top+214,226,52,()=>Go(Page.Bench),okGreen,0xffffff,true,20,1,radius);
        if(startOpen){
            if(Version==8)Panel(left,top,span,562,0x02091b,.49f);
            HitArea("Скрыть меню",left,top,span,562,()=>{startOpen=false;Draw();});
            StartMenu();
        }
        Taskbar(current);
    }
    void Taskbar(int current){
        float y=top+562;
        int fg=Modern?pen:0xffffff;
        Panel(left,y,span,68,Aero?0x063975:Modern?0xe4eeff:Version==8?0x005f7e:0x101419,Modern?.94f:Aero?.79f:.98f);
        if(Aero){Panel(left,y,span,2,snow,.85f);Panel(left,y+2,span,27,0xebffff,.22f);}
        float x=Modern?W/2-(current==4?198.5f:166):left+8;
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
                if(!Modern)Txt(namesOS[i],x+57,y,w-63,66,19,fg,1);
            }
            AppIcon(i,x+14,y+14,38);
            HitArea("Вкладка "+namesOS[i],x,y,w,68,()=>{
                startOpen=false;
                if(current==id){minimized=!minimized;Draw();}
                else OpenApp(apps[id]);
            },current==i||!OS.Busy);
            x+=w;
        }
        if(current==4){
            AppIcon(4,x+14,y+14,38);
            HitArea("Вкладка Корзина",x,y,65,68,()=>{minimized=!minimized;Draw();});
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
        Txt(tiles?"Пуск":"Программы",x+22,y+6,w-44,53,25,fg,1);
        for(int i=0;i<4;i++){
            int id=i;
            float px=x+15+(tiles?i%2*292:0),py=y+65+(tiles?i/2*112:i*57);
            float width=tiles?282:w-30,height=tiles?103:54;
            Key("",px,py,width,height,()=>OpenApp(apps[id]),tiles?appColor[i]:fg,fg,true,19,tiles?1:.06f,radius).name="Пуск "+namesOS[i];
            if(tiles)Icon(appGlyph[i],px+18,py+27,49,fg);
            else AppIcon(i,px+12,py+8,37);
            Txt(namesOS[i],px+(tiles?84:66),py,width-90,height,21,fg,1);
        }
        Panel(x+16,y+305,w-32,1,fg,.28f);
        void Command(string name,Symbol symbol,float xx,float width,Action run){
            HitArea(name,xx,y+314,width,94,()=>{startOpen=false;run();});
            Icon(symbol,xx+width/2-15,y+323,30,fg);
            Txt(name,xx,y+358,width,39,17,fg,1,A.MiddleCenter);
        }
        Command("BIOS",Symbol.Chip,x,w*.24f,()=>OSChange(()=>OS.Bios()));
        Command("Перезагрузка",Symbol.Turn,x+w*.24f,w*.4f,()=>OSChange(PowerOn));
        Command("Выключить",Symbol.Power,x+w*.64f,w*.36f,ShutdownOS);
    }
    void WindowOS(int i){
        float x=wx,y=wy;
        bool night=Version==10&&i==3;
        int frame=night?0x101419:Aero?0x99d1f6:Modern?0xe1ecfc:Version==8?0x00a5b8:0xffffff;
        int edge=Aero?0xd4f2ff:Modern?0xb7d2ef:accent;
        Box(x+3,y+7,ww,498,0x021128,.3f,radius);
        Box(x,y,ww,498,edge,1,radius);
        Box(x+2,y+2,ww-4,494,frame,Modern?.94f:.97f,radius);
        if(Aero){
            Panel(x+3,y+4,ww-6,19,0xffffff,.36f);
            Panel(x+3,y+23,ww-6,7,0xffffff,.19f);
            Panel(x+3,y+54,ww-6,2,0x376795,.42f);
        }
        AppIcon(i,x+15,y+11,34);
        Txt(namesOS[i],x+62,y,ww-211,56,23,Version==8||night?0xffffff:pen,1);
        Key("−",x+ww-140,y+4,61,46,()=>{minimized=true;Draw();},0x243b59,Version==8||night?0xffffff:pen,true,26,.1f,radius).name="Свернуть";
        Key("",x+ww-74,y+4,69,46,()=>OpenApp(OSPage.Desktop),Aero?0xc32315:OS.Busy?0x748298:0xc23839,0xffffff,!OS.Busy,19,1,radius).name="Закрыть окно";
        Icon(Symbol.Close,x+ww-53,y+14,26,0xffffff);
        Box(x+4,y+56,ww-8,438,i==3?0x101c2a:Modern?0xffffff:paper,1,Modern?12:0);
        wx+=23;ww-=46;wy+=68;
        switch(i){
            case 0:PropertiesUI();break;
            case 1:SetupUI();break;
            case 2:ShieldUI();break;
            case 3:BenchmarkUI();break;
            case 4:
                Icon(Symbol.Bin,wx+ww/2-42,wy+110,84,secondary);
                Txt("Корзина пуста",wx,wy+218,ww,54,26,pen,1,A.MiddleCenter);break;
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
            Txt(new[]{"CPU","RAM","GPU","SSD","БП"}[i],wx+6,y,83,53,19,secondary,1);
            Txt(p.Title,wx+100,y,ww-358,53,21,pen,1);
            Txt(p.specLine,wx+ww-252,y,246,53,19,Modern?0x20344c:secondary,Modern?1:0,A.MiddleRight);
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
            Key(installed?"Установлено":running?"Установка…":"Установить",wx+ww-180,y+5,180,51,
                ()=>OSChange(()=>OS.Start(OSOperation.Program,id)),installed?0xd4f2e5:OS.Busy?0xdce5f1:Aero?0x0055c3:accent,
                installed?okGreen:OS.Busy?secondary:0xffffff,!installed&&!OS.Busy,18,1,radius).name="Setup "+i;
        }
        if(OS.Busy)Progress(wx,wy+352,ww,OS.TaskName,pen,accent);
        else Txt(game.job==2?"По заказу установлено   "+OS.RequiredCount+" из 3":"Выберите программу для установки",wx+5,wy+352,ww-10,52,20,game.job==2&&OS.RequiredCount==3?okGreen:secondary,1);
    }
    void ShieldUI(){
        bool found=OS.scanned&&OS.infected&&!OS.Busy;
        int color=found?0xb32434:OS.Clean&&!OS.Busy?okGreen:accent;
        Box(wx,wy+5,ww,93,color,1,radius);
        Icon(Symbol.Shield,wx+20,wy+25,52,0xffffff);
        Txt(OS.Busy?"Проверка файлов":found?"Угрозы найдены":OS.Clean?"Система защищена":"Проверка системы",
            wx+93,wy+5,ww-108,91,28,0xffffff,1);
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
            Key("Очистить",wx+ww-244,wy+340,244,61,()=>OSChange(()=>OS.CleanThreats()),color,0xffffff,true,21,1,radius);
        }else{
            Icon(OS.Clean?Symbol.Check:Symbol.Target,wx+ww/2-49,wy+136,98,color);
            Txt(OS.Clean?"Активных угроз нет":"Запустите полную проверку диска C:",wx,wy+246,ww,51,22,pen,1,A.MiddleCenter);
            Key("Сканировать",wx+ww/2-148,wy+339,296,62,()=>OSChange(()=>OS.Start(OSOperation.Scan)),accent,0xffffff,true,22,1,radius);
        }
    }
    void BenchmarkUI(){
        bool result=OS.score>0||OS.overheated;
        Txt("ГРАФИЧЕСКИЙ ТЕСТ",wx+5,wy,ww*.42f,47,19,sky,1);
        Txt(game.Selected(6).Title,wx+ww*.42f,wy,ww*.57f,47,20,snow,1,A.MiddleRight);
        Panel(wx,wy+51,ww,182,0x07121f);
        for(int i=1;i<=5;i++)Panel(wx,wy+51+i*30,ww,1,0x294158);
        float pitch=ww/samples.Length;
        for(int i=0;i<samples.Length;i++){
            float t=(float)i/samples.Length;
            float h=OS.Busy||result?Mathf.Clamp(OS.Fps(game,t)*.85f,18,154):9;
            samples[i]=Panel(wx+i*pitch+3,wy+227-h,pitch-5,h,OS.overheated?coral:i%4==0?mint:sky);
        }
        float load=result?1:0;
        metricFps=Txt(result?OS.Fps(game,1)+" FPS":"— FPS",wx+4,wy+242,ww/3,63,26,mint,1);
        metricCpu=Txt("CPU   "+OS.CpuTemp(game,load)+" °C",wx+ww/3,wy+242,ww/3,63,24,game.Hot?coral:snow,1,A.MiddleCenter);
        metricGpu=Txt("GPU   "+OS.GpuTemp(game,load)+" °C",wx+ww*2/3,wy+242,ww/3-6,63,24,snow,1,A.MiddleRight);
        if(OS.Busy){Progress(wx,wy+338,ww,"Тест производительности",snow,mint);return;}
        Box(wx,wy+328,ww-248,71,0x20344c,1,radius);
        Txt(OS.overheated?"Перегрев CPU":OS.score>0?OS.score+" pts":game.targetScore>0?"Цель   "+game.targetScore+" pts":"Готов к запуску",
            wx+18,wy+328,ww-275,71,26,OS.overheated?coral:mint,1);
        Key("Запустить тест",wx+ww-231,wy+328,231,71,()=>OSChange(()=>OS.Start(OSOperation.Benchmark)),accent,0xffffff,true,21,1,radius);
    }
}
