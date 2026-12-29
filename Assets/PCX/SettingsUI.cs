using System;
using UnityEngine;
using UnityEngine.UI;
using A=UnityEngine.TextAnchor;

public partial class PCGame
{
    int settingsTab;
    bool confirmReset;
    float nextPreviewSound;
    static readonly string[] tabs={"Звук","Графика","Игра"};
    static readonly string[] stations={"Выкл","Lo-Fi Гараж","Night Synthwave","Focus Tech"};
    static readonly string[] levels={"Общая громкость","Звуки и интерфейс","Радио и музыка","Окружение"};
    int recess=>theme==1?0xdbe6f5:theme==2?0x160f2a:0x091224;
    int raised=>theme==1?0xcde1fc:theme==2?0x423460:0x21395e;
    void CardFrame(float x,float y,float w,float h)=>Slab(x,y,w,h,dark,20);
    Button SettingButton(string name,float x,float y,float w,float h,bool active,Action action){
        var b=Btn("",x,y,w,h,()=>{fx.Play("ui_tab");action();});
        b.name=name;
        if(active)BlueFace(b,11);
        else Tone(b.GetComponent<Image>(),0,-1,11,0,false,0);
        return b;
    }
    void SettingSwitch(string label,Symbol icon,float x,float y,float w,float h,bool active,Action change){
        var b=SettingButton(label,x,y,w,h,false,()=>{change();Save();Draw();});
        Icon(icon,21,(h-30)/2,30,active?blue:muted,b.transform);
        Txt(label,66,0,w-161,h,22,white,1,A.MiddleLeft,b.transform);
        SwitchFace(b.transform,w-88,h/2-18,66,36,active);
    }
    Text ValueChip(int n,float x,float y){
        Slab(x,y,81,35,raised,17);
        return Txt(percentText[n],x,y,81,35,20,blue,1,A.MiddleCenter);
    }
    void Percent(string label,Symbol icon,float x,float y,float w,int value,Action<int> change){
        Icon(icon,x,y+4,28,blue);
        Txt(label,x+43,y,w-146,36,22,white,1);
        var text=ValueChip(value,x+w-81,y);
        Range(label,x+13,y+40,w-26,0,100,value,n=>{text.text=percentText[n];change(n);},electric,line);
        host.Find("Slider "+label).name="Уровень "+label;
    }
    void Options(){
        Panel(0,0,W,H,ink);
        var back=ActionIcon("Назад",Symbol.Back,L,Y+16,57,Back);
        Tone(back.GetComponent<Image>(),mid);
        Txt("Настройки",L+78,Y+8,320,68,35,white,2);
        var saved=Txt("Автосохранение",R-236,Y+21,236,48,18,muted,1,A.MiddleRight);
        Icon(Symbol.Check,R-saved.preferredWidth-33,Y+33,23,good);
        float w=R-L,tab=(w-12)/3;
        Symbol[] icons={Symbol.Sound,Symbol.Screen,Symbol.Gamepad};
        Slab(L,Y+89,w,67,dark,18);
        for(int i=0;i<3;i++){
            int id=i;
            bool selected=i==settingsTab;
            var button=SettingButton(tabs[i],L+6+i*tab,Y+95,tab,55,selected,()=>{settingsTab=id;Draw();});
            int fg=selected?snow:muted;
            float offset=i==1?70:52;
            Icon(icons[i],tab/2-offset,13,29,fg,button.transform);
            Txt(tabs[i],tab/2-offset+41,0,tab/2,55,23,fg,1,A.MiddleLeft,button.transform);
        }
        if(settingsTab==0)AudioTab(w);
        else if(settingsTab==1)GraphicsTab(w);
        else GameTab(w);
        if(confirmReset)ResetDialog();
        if(showNews)News();
        if(importOpen)ImportDialog();
    }
    void AudioTab(float width){
        float x=L+width*.57f,w=R-x,y=Y+216;
        Txt("Микшер",L,Y+166,410,45,24,white,1);
        Txt("Радиостанция",x,Y+166,w,45,24,white,1);
        CardFrame(L,y,x-L-21,476);
        Symbol[] icons={Symbol.Sound,Symbol.Tools,Symbol.Play,Symbol.House};
        for(int i=0;i<4;i++){
            int id=i;
            Percent(levels[i],icons[i],L+29,y+21+i*115,x-L-79,mix[i],n=>{
                mix[id]=n;SyncAudio();
                if(id<2&&Time.unscaledTime>=nextPreviewSound){
                    nextPreviewSound=Time.unscaledTime+.095f;fx.Play("ui_click");
                }
            });
        }
        CardFrame(x,y,w,368);
        for(int i=0;i<stations.Length;i++){
            int id=i;
            bool active=(radio?mix.station:0)==i;
            var b=SettingButton(stations[i],x+13,y+12+i*85,w-26,81,active,()=>{
                radio=id!=0;
                if(radio)mix.station=id;
                Save();Draw();
            });
            var t=b.transform;
            int text=active?snow:white;
            int accent=active?snow:blue;
            Tone(Panel(14,13,55,55,0,1,t),active?snow:mid,-1,14,0,false,active?.16f:1);
            Icon(i==0?Symbol.Mute:active&&sound?Symbol.Sound:Symbol.Play,27,26,29,accent,t);
            Txt(stations[i],87,i==0?0:8,w-226,i==0?81:35,22,text,1,A.MiddleLeft,t);
            if(i!=0)Txt(trackTitles[i],87,42,w-214,28,18,active?0xe5f2ff:muted,0,A.MiddleLeft,t);
            if(active&&i!=0&&sound){
                for(int j=0;j<11;j++){
                    float h=6+Mathf.Abs(Mathf.Sin(j*1.93f+i))*((j>1&&j<9)?27:13);
                    Slab(w-131+j*7,(81-h)/2,4,h,snow,2,t);
                }
            }else if(active)Icon(Symbol.Check,w-93,26,29,snow,t);
        }
        float key=(w-14)/2;
        var mute=Btn("",x,y+386,key,90,()=>{sound=!sound;Save();Draw();});
        mute.name="Без звука";
        Tone(mute.GetComponent<Image>(),!sound?0x9f3248:raised,-1,16);
        Icon(sound?Symbol.Mute:Symbol.Sound,17,29,32,sound?blue:snow,mute.transform);
        Txt(sound?"Выкл. звук":"Вкл. звук",60,0,key-67,90,21,sound?white:snow,1,A.MiddleLeft,mute.transform);
        var test=Btn("",x+key+14,y+386,key,90,()=>{fx.Play("ui_click");if(radio)fx.Replay();},false,sound);
        test.name="Проверить звук";
        if(sound)BlueFace(test,16);
        Icon(Symbol.Play,15,30,30,sound?snow:muted,test.transform);
        Txt(radio?"С начала":"Проверить звук",53,0,key-61,90,21,sound?snow:muted,1,A.MiddleLeft,test.transform);
    }
    void ChoiceCards(bool graphics,float w){
        string[] labels=graphics?Presets:new[]{"Аркадный","Стандартный","Реалистичный"};
        string[] details=graphics?new[]{"58%  ·  Без теней\nБез постобработки",
            "68%  ·  Тени 512\nFXAA  ·  Bloom","76%  ·  Тени 1024\nFXAA · Bloom · Лучи",
            "84%  ·  Тени 1024\nFXAA · Bloom · Лучи и пыль"}:
            new[]{"Установка и снятие в одно касание","Винты и слоты с подсказками","Ручная сборка, кабели и термопаста"};
        float step=(w+16)/labels.Length;
        Txt(graphics?"Качество графики":"Режим сборки",L,Y+165,w,44,24,white,1);
        for(int i=0;i<labels.Length;i++){
            int id=i;
            bool active=i==(graphics?graphicsLevel:(int)difficulty)&&(!graphics||!custom);
            var b=SettingButton(labels[i],L+step*i,Y+215,step-16,128,active,()=>{
                if(graphics)ChooseGraphics(id);else SetMode((AssemblyDifficulty)id);
            });
            var t=b.transform;
            if(active)Tone(b.GetComponent<Image>(),theme==1?0xcfe8ff:theme==2?0x372565:0x123363,
                theme==1?0xe5f1ff:theme==2?0x553893:0x1d4b8e,17,8,true);
            else Tone(b.GetComponent<Image>(),dark,-1,17);
            if(graphics){
                for(int j=0;j<4;j++)Slab(20+j*9,37-j*6,6,9+j*6,j<=i?blue:line,3,t);
            }else Icon(i==0?Symbol.Cube:i==1?Symbol.Board:Symbol.Tools,20,15,34,blue,t);
            Txt(labels[i],67,8,step-143,46,graphics?23:24,white,1,A.MiddleLeft,t);
            if(active){
                var check=Element("Выбрано",step-65,17,31,31,t);
                Circle(0,0,31,electric,1,check);
                Icon(Symbol.Check,5,5,21,snow,check);
                Slab(84-step,106,step-54,4,blue,2,check);
                if(graphics)presetButton=b;
            }
            Txt(details[i],20,55,step-56,60,graphics?18:19,active?white:muted,0,A.MiddleLeft,t);
        }
    }
    bool expanded;
    Button presetButton;
    float graphicsScroll;
    void Segments(string title,float x,float y,float w,int value,Action<int> select,params string[] labels){
        Slab(x,y,w,55,recess,14);
        float span=(w-8)/labels.Length;
        for(int i=0;i<labels.Length;i++){
            int id=i;
            var b=SettingButton(title==""?labels[i]:title+" "+labels[i],x+4+span*i,y+4,span,47,value==i,()=>select(id));
            Txt(labels[i],2,0,span-4,47,18,value==i?snow:muted,1,A.MiddleCenter,b.transform);
        }
    }
    void GraphicsTab(float w){
        ChoiceCards(true,w);
        var badge=Slab(L+240,Y+170,96,34,electric,17);
        Txt("Своя",0,0,96,34,18,snow,1,A.MiddleCenter,badge.transform);
        badge.gameObject.SetActive(custom);
        float start=Y+353;
        w-=18;
        var viewport=Panel(L-5,start,w+10,352,ink,0);
        viewport.name="Параметры графики";viewport.raycastTarget=true;
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport=viewport.rectTransform;scroll.horizontal=false;
        scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=40;
        scroll.content=Element("Содержимое",0,0,w+10,expanded?534:352,scroll.viewport);
        scroll.content.anchoredPosition=Vector2.up*(expanded?graphicsScroll:0);
        scroll.onValueChanged.AddListener(_=>graphicsScroll=scroll.content.anchoredPosition.y);
        if(expanded){
            var rail=Slab(R-7,start+6,7,340,line,4);
            var thumb=Slab(0,0,0,0,blue,4,rail.transform);
            rail.raycastTarget=thumb.raycastTarget=true;
            var scrollbar=rail.gameObject.AddComponent<Scrollbar>();
            var handle=thumb.rectTransform;
            handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;
            handle.offsetMin=handle.offsetMax=Vector2.zero;
            scrollbar.direction=Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect=handle;scrollbar.targetGraphic=thumb;
            scrollbar.navigation=new Navigation{mode=Navigation.Mode.None};
            scroll.verticalScrollbar=scrollbar;
        }
        int first=host.childCount;
        var open=SettingButton("Тонкая настройка",L,start,w,58,false,()=>{expanded=!expanded;graphicsScroll=0;Draw();});
        if(!expanded)Tone(open.GetComponent<Image>(),raised);
        Icon(Symbol.Tune,expanded?0:18,14,30,blue,open.transform);
        Txt(open.name,expanded?43:62,0,w-150,58,23,white,1,A.MiddleLeft,open.transform);
        Icon(expanded?Symbol.Up:Symbol.Down,w-43,16,26,blue,open.transform);
        if(expanded)FineControls(w,start+60,badge);
        float y=start+(expanded?279:78);
        float half=w/2-8;
        CardFrame(L,y,w,70);
        SettingSwitch("Счётчик FPS",Symbol.Screen,L,y,half,70,showFps,()=>showFps=!showFps);
        Txt("Лимит FPS",L+half+34,y,189,70,20,white,1);
        Segments("",L+half+222,y+7,half-223,frameLimit==30?0:1,id=>{
            SetFrameLimit((id+1)*30,true);Draw();
        },"30 FPS","60 FPS");
        Txt("Тема интерфейса",L,y+84,w,47,23,white,1);
        float step=(w+16)/3;
        for(int i=0;i<3;i++){
            int id=i;
            var b=SettingButton(ThemeNames[i],L+i*step,y+140,step-16,110,theme==i,()=>{
                theme=id;Tint();Save();Draw();
            });
            var t=b.transform;
            if(theme!=i)Tone(b.GetComponent<Image>(),dark);
            Slab(18,23,92,64,colors[i,1],11,t);
            Slab(29,35,70,6,colors[i,4],3,t);
            Slab(29,52,40,22,colors[i,5],5,t);
            Slab(76,52,23,22,colors[i,6],5,t);
            Txt(ThemeNames[i],128,0,step-195,110,22,theme==i?snow:white,1,A.MiddleLeft,t);
            if(theme==i)Icon(Symbol.Check,step-64,41,28,snow,t);
        }
        while(host.childCount>first){
            var child=(RectTransform)host.GetChild(first);
            child.SetParent(scroll.content,false);
            child.anchoredPosition+=new Vector2(5-L,start);
        }
    }
    void FineControls(float w,float y,Image badge){
        float half=w/2-9,right=L+half+18;
        void Change(bool redraw){
            if(!custom){
                custom=true;badge.gameObject.SetActive(true);
                Tone(presetButton.GetComponent<Image>(),dark,-1,17);
                presetButton.transform.Find("Выбрано").gameObject.SetActive(false);
            }
            ApplyGraphics();SaveGraphics(DetailKey);
            if(redraw)Draw();
        }
        void Row(string title,float x,int row,int value,Action<int> change,params string[] labels){
            float top=y+5+row*68;
            Txt(title,x+19,top,174,56,19,white,1);
            Segments(title,x+197,top,half-211,value,id=>{change(id);Change(true);},labels);
        }
        CardFrame(L,y,half,202);CardFrame(right,y,half,202);
        Txt("Масштаб рендера",L+19,y+6,173,54,19,white,1);
        var text=ValueChip(detail.scale,L+half-96,y+16);
        Slider scale=null;
        Range("Масштаб рендера",L+207,y+10,half-329,55,100,detail.scale,n=>{
            int snapped=Mathf.RoundToInt(n/5f)*5;
            scale.SetValueWithoutNotify(snapped);
            if(detail.scale==snapped)return;
            detail.scale=snapped;text.text=percentText[snapped];Change(false);
        },electric,line);
        scale=host.Find("Slider Масштаб рендера").GetComponent<Slider>();
        Row("Качество теней",right,0,detail.shadow,n=>detail.shadow=n,"Выкл","512","1024","2048");
        Row("Сглаживание",L,1,detail.fxaa?1:0,n=>detail.fxaa=n!=0,"Выкл","FXAA");
        Row("Bloom",right,1,detail.glow?1:0,n=>detail.glow=n!=0,"Выкл","Вкл");
        Row("Лучи и пыль",L,2,detail.rays,n=>detail.rays=n,"Выкл","Только лучи","Лучи и пыль");
        Row("Анизотропия",right,2,detail.aniso,n=>detail.aniso=n,"Выкл","2×","4×");
    }
    void GameTab(float w){
        ChoiceCards(false,w);
        Txt("Управление и отклик",L,Y+355,w,45,24,white,1);
        float split=w*.65f;
        CardFrame(L,Y+408,split,103);
        Percent("Чувствительность камеры",Symbol.Arrows,L+26,Y+418,split-52,sensitivity,n=>sensitivity=n);
        CardFrame(L+split+17,Y+408,w-split-17,103);
        SettingSwitch("Вибрация",Symbol.Vibrate,L+split+17,Y+408,w-split-17,103,vibration.Enabled,()=>{
            vibration.Enabled=!vibration.Enabled;vibration.Pulse(15);
        });
        Txt("Система и сохранения",L,Y+525,408,45,24,white,1);
        Txt(checking?"Проверяем…":checkStatus??"Версия "+Application.version,R-519,Y+525,518,45,
            19,latest!=null?blue:muted,1,A.MiddleRight);
        float step=(w+14)/5;
        void ActionTile(int index,string name,Symbol symbol,Action action){
            var b=Btn("",L+index*step,Y+578,step-14,114,action,false,index!=1||!checking);
            b.name=name;
            int coral=theme==1?0xab2443:0xff9f9e;
            bool danger=index==4;
            int fill=danger?theme==1?0xffe6eb:0x402333:raised;
            Tone(b.GetComponent<Image>(),fill,danger?fill:theme==1?0xe0eeff:theme==2?0x51407c:0x294975,16,4);
            var t=b.transform;
            Icon(symbol,(step-50)/2,15,36,danger?coral:blue,t);
            Txt(name,4,59,step-22,43,20,danger?coral:white,1,A.MiddleCenter,t);
        }
        ActionTile(0,"Новое в v0.8.0",Symbol.Star,()=>{showNews=true;Draw();});
        ActionTile(1,"Проверить обновления",Symbol.Wifi,ManualUpdate);
        ActionTile(2,"Экспорт сейва",Symbol.Up,ExportBackup);
        ActionTile(3,"Импорт сейва",Symbol.Down,()=>{importOpen=true;Draw();});
        ActionTile(4,"Сбросить настройки",Symbol.Undo,()=>{confirmReset=true;Draw();});
    }
    void ResetDialog(){
        Panel(0,0,W,H,0x040608,.8f).raycastTarget=true;
        float x=(R+L)/2-315,y=Y+213;
        CardFrame(x,y,630,278);
        Txt("Сбросить настройки?",x+28,y+20,574,63,29,white,2);
        Txt("Прогресс карьеры и песочницы сохранится.",x+28,y+90,574,62,21,muted);
        Btn("Отмена",x+28,y+177,278,70,()=>{confirmReset=false;Draw();});
        Btn("Сбросить",x+324,y+177,278,70,()=>{
            confirmReset=false;mix=new AudioLevels();sensitivity=50;vibration.Enabled=true;
            theme=0;Tint();showFps=false;SetFrameLimit(60,true);SetGraphics(DefaultGraphics);
            SaveGraphics(DetailKey);
            SetMode(AssemblyDifficulty.Standard);
        },true);
    }
}
