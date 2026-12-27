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
    static readonly string[] stations={"Выкл","Лоу-фай","Синтвейв"};
    static readonly string[] levels={"Общая громкость","Звуки и интерфейс","Радио и музыка","Окружение"};

    Image Flat(float x,float y,float w,float h,int color,Transform parent=null,float r=14){
        var panel=Panel(x,y,w,h,color,1,parent);
        panel.sprite=corner;panel.type=Image.Type.Sliced;panel.pixelsPerUnitMultiplier=20/r;
        return panel;
    }
    void CardFrame(float x,float y,float w,float h){
        Flat(x,y,w,h,line,null,19);
        Flat(x+1.5f,y+1.5f,w-3,h-3,dark,null,18);
    }
    Button SettingButton(string name,float x,float y,float w,float h,bool active,Action action){
        var b=Btn("",x,y,w,h,()=>{fx.Play("ui_tab");action();});
        b.name=name;
        var image=b.GetComponent<Image>();
        image.sprite=corner;image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=1.35f;
        image.color=C(active?blue:line);
        Flat(2,2,w-4,h-4,active?mid:dark,b.transform,13);
        return b;
    }
    void SettingSwitch(string label,Symbol icon,float x,float y,float w,float h,bool active,Action change){
        var b=Btn("",x,y,w,h,()=>{fx.Play("ui_click");change();Save();Draw();});
        b.name=label;
        b.targetGraphic.color=Color.clear;
        Icon(icon,21,(h-30)/2,30,active?blue:muted,b.transform);
        Txt(label,66,0,w-161,h,22,white,1,A.MiddleLeft,b.transform);
        Flat(w-85,h/2-18,64,36,active?blue:line,b.transform,18);
        Circle(w-(active?53:81),h/2-14,28,active?ink:white,1,b.transform);
    }
    void Percent(string label,Symbol icon,float x,float y,float w,int value,Action<int> change){
        Icon(icon,x,y+7,30,blue);
        Txt(label,x+46,y,w-154,43,23,white,1);
        Flat(x+w-91,y+2,91,39,mid,null,10);
        var text=Txt(value+"%",x+w-91,y+2,91,39,21,blue,1,A.MiddleCenter);
        var hit=Panel(x,y+40,w,57,ink,0);
        hit.raycastTarget=true;
        var control=hit.gameObject.AddComponent<Slider>();
        control.name="Уровень "+label;
        control.minValue=0;control.maxValue=100;control.wholeNumbers=true;
        control.navigation=new Navigation{mode=Navigation.Mode.None};
        Flat(17,24,w-34,9,line,hit.transform,4);
        var bar=Flat(17,24,(w-34)*value/100f,9,blue,hit.transform,4);
        var rail=Element("Ход",17,11,w-34,35,hit.transform);
        var knob=Circle(0,0,35,white,1,rail);
        knob.rectTransform.pivot=Vector2.one*.5f;
        knob.rectTransform.sizeDelta=new Vector2(35,0);
        knob.rectTransform.anchoredPosition=Vector2.zero;
        Circle(9,9,17,blue,1,knob.transform);
        control.handleRect=knob.rectTransform;
        control.targetGraphic=knob;
        control.SetValueWithoutNotify(value);
        control.onValueChanged.AddListener(v=>{
            int n=(int)v;
            text.text=n+"%";
            bar.rectTransform.sizeDelta=new Vector2((w-34)*v/100,9);
            change(n);
        });
    }
    void Options(){
        Panel(0,0,W,H,ink);
        ActionIcon("Назад",Symbol.Back,L,Y+21,62,Back);
        Txt("Настройки",L+83,Y+12,345,80,36,white,2);
        var saved=Txt("Автоматическое сохранение",R-301,Y+26,301,53,18,muted,1,A.MiddleRight);
        Icon(Symbol.Check,R-saved.preferredWidth-30,Y+42,21,good);
        float w=R-L,tab=(w-28)/3;
        Symbol[] icons={Symbol.Sound,Symbol.Screen,Symbol.Gamepad};
        for(int i=0;i<3;i++){
            int id=i;
            bool selected=i==settingsTab;
            var button=Btn("",L+i*(tab+14),Y+103,tab,67,()=>{
                settingsTab=id;fx.Play("ui_tab");Draw();
            });
            button.name=tabs[id];
            button.targetGraphic.color=Color.clear;
            Flat(0,0,tab,67,selected?gold:mid,button.transform);
            int fg=selected?onAccent:white;
            float offset=i==1?79:64;
            Icon(icons[i],tab/2-offset,18,31,fg,button.transform);
            Txt(tabs[i],tab/2-offset+44,0,tab/2,67,24,fg,1,A.MiddleLeft,button.transform);
        }
        if(settingsTab==0)AudioTab(w);
        else if(settingsTab==1)GraphicsTab(w);
        else GameTab(w);
        if(confirmReset)ResetDialog();
    }
    void AudioTab(float width){
        float x=L+width*.62f,y=Y+192,w=R-x;
        CardFrame(L,y,x-L-20,489);
        Symbol[] icons={Symbol.Sound,Symbol.Tools,Symbol.Play,Symbol.House};
        for(int i=0;i<4;i++){
            int id=i;
            Percent(levels[i],icons[i],L+30,y+22+i*117,x-L-80,mix[i],n=>{
                mix[id]=n;SyncAudio();
                if(id<2&&Time.unscaledTime>=nextPreviewSound){
                    nextPreviewSound=Time.unscaledTime+.095f;
                    fx.Play("ui_click");
                }
            });
            if(i<3)Panel(L+30,y+128+i*117,x-L-80,1,line);
        }
        CardFrame(x,y,w,84);
        SettingSwitch("Без звука",Symbol.Mute,x,y,w,84,!sound,()=>sound=!sound);
        CardFrame(x,y+101,w,294);
        Txt("Радиостанция",x+23,y+112,w-48,52,24,white,1);
        for(int i=0;i<3;i++){
            int id=i;
            bool active=(radio?mix.station:0)==i;
            var b=SettingButton(stations[i],x+19,y+170+i*70,w-38,60,active,()=>{
                radio=id!=0;
                if(radio)mix.station=id;
                Save();Draw();
            });
            Circle(18,18,24,active?blue:line,1,b.transform);
            Circle(21,21,18,active?mid:dark,1,b.transform);
            if(active)Circle(25,25,10,blue,1,b.transform);
            Txt(stations[i],59,0,w-194,60,21,active?accentText:white,1,A.MiddleLeft,b.transform);
            if(i==0)Icon(Symbol.Mute,w-92,16,28,muted,b.transform);
            else for(int j=0;j<9;j++){
                float h=6+Mathf.Abs(Mathf.Sin(j*1.93f+i))*((j>1&&j<7)?22:11);
                Flat(w-126+j*7,(60-h)/2,4,h,active?blue:line,b.transform,2);
            }
        }
        var test=Btn("",x,y+413,w,76,()=>fx.Play("ui_click"),true,sound);
        test.name="Проверить звук";
        int fg=sound?onAccent:muted;
        Icon(Symbol.Play,w/2-112,23,29,fg,test.transform);
        Txt(test.name,w/2-71,0,198,76,22,fg,1,A.MiddleLeft,test.transform);
    }
    void ChoiceCards(bool graphics,float w){
        string[] labels=graphics?Presets:new[]{"Аркадный","Стандартный","Реалистичный"};
        string[] details=graphics?new[]{"Чёткие тени · без MSAA\nSSAO и Bloom выключены",
            "Чёткие тени · MSAA 2×\nSSAO ½ · Bloom","Мягкие тени · MSAA 4×\nПолный SSAO · Bloom"}:Description;
        float step=(w+16)/3;
        Txt(graphics?"Качество графики":"Режим сборки",L,Y+187,w,46,24,white,1);
        for(int i=0;i<3;i++){
            int id=i;
            bool active=i==(graphics?graphicsLevel:(int)difficulty);
            var b=SettingButton(labels[i],L+step*i,Y+243,step-16,164,active,()=>{
                if(graphics)ChooseGraphics(id);else SetMode((AssemblyDifficulty)id);
            });
            var t=b.transform;
            int color=active?accentText:white;
            if(graphics){
                for(int j=0;j<3;j++)Flat(24+j*12,56-j*9,8,11+j*9,j<=i?blue:line,t,3);
            }else Icon(i==0?Symbol.Cube:i==1?Symbol.Board:Symbol.Tools,22,29,36,blue,t);
            Txt(labels[i],74,20,step-162,57,24,color,1,A.MiddleLeft,t);
            if(active){
                Circle(step-78,30,34,gold,1,t);
                Icon(Symbol.Check,step-72,36,22,onAccent,t);
            }
            Txt(details[i],23,81,step-61,65,19,muted,1,A.MiddleLeft,t);
        }
    }
    void GraphicsTab(float w){
        ChoiceCards(true,w);
        CardFrame(L,Y+425,w,86);
        SettingSwitch("Счётчик FPS",Symbol.Screen,L,Y+425,w,86,showFps,()=>showFps=!showFps);
        Txt("Тема интерфейса",L,Y+526,w,44,24,white,1);
        float step=(w+16)/3;
        for(int i=0;i<3;i++){
            int id=i;
            var t=SettingButton(ThemeNames[i],L+i*step,Y+580,step-16,100,theme==i,()=>{
                theme=id;Tint();Save();Draw();
            }).transform;
            Flat(20,19,97,62,colors[i,1],t,11);
            Flat(30,31,75,7,colors[i,4],t,3);
            Flat(30,50,43,19,colors[i,5],t,5);
            Flat(79,50,26,19,colors[i,6],t,5);
            Txt(ThemeNames[i],129,0,step-204,100,23,white,1,A.MiddleLeft,t);
            if(theme==i)Icon(Symbol.Check,step-73,35,29,blue,t);
        }
    }
    void GameTab(float w){
        ChoiceCards(false,w);
        CardFrame(L,Y+426,w,133);
        Percent("Чувствительность камеры",Symbol.Arrows,L+29,Y+444,w-58,sensitivity,n=>sensitivity=n);
        CardFrame(L,Y+580,w*.59f,100);
        SettingSwitch("Вибрация",Symbol.Vibrate,L,Y+580,w*.59f,100,vibration.Enabled,()=>{
            vibration.Enabled=!vibration.Enabled;vibration.Pulse(25);
        });
        var reset=Btn("",L+w*.59f+18,Y+580,w*.41f-18,100,()=>{confirmReset=true;Draw();});
        reset.name="Сбросить настройки";
        Icon(Symbol.Undo,29,34,32,accentText,reset.transform);
        Txt(reset.name,81,0,w*.41f-124,100,22,white,1,A.MiddleLeft,reset.transform);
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
            theme=0;Tint();showFps=false;SetGraphics(2);
            PlayerPrefs.SetInt("graphics",2);
            SetMode(AssemblyDifficulty.Standard);
        },true);
    }
}
