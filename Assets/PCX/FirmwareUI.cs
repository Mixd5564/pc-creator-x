using System;
using UnityEngine;
using UnityEngine.UI;
using A=UnityEngine.TextAnchor;

public partial class PCGame
{
    bool LegacyBios=>game.CurrentYear<=2012;
    bool draftXmp,draftUsb,gpuTab;
    FanCurve draftFan;
    TuneProfile draftTune;
    int biosTab;
    const int biosBg=0x091426,biosPanel=0x14283e,ice=cyan,railBlue=0x28455f;
    static readonly string[] biosTabs={"Память","Охлаждение","Загрузка"};
    static readonly string[] fanNames={"Сбалансированный","Тихий","Производительный","Ручной"};

    void EnterBios(){
        if(!OS.Starting&&!OS.Power(game)){Draw();return;}
        if(!OS.Bios())return;
        biosTab=0;draftXmp=OS.xmp;draftUsb=OS.usbFirst;draftFan=OS.fans;
        Draw();
    }
    void ExitFirmware()=>OSChange(()=>OS.Boot());
    void SaveFirmware(){
        OS.Configure(draftXmp,draftFan,draftUsb);
        ExitFirmware();
    }
    void ChooseFan(int n){
        if(n==3&&draftFan.low==0){
            draftFan.low=draftFan.Speed(0);draftFan.mid=draftFan.Speed(1);draftFan.high=draftFan.Speed(2);
        }
        if(draftFan.preset!=(FanPreset)n)vibration.Pulse(15);
        draftFan.preset=(FanPreset)n;
        Draw();
    }
    void BiosUI(){
        bool retro=LegacyBios;
        int bg=retro?0x00077e:biosBg,card=retro?0xc7ced8:biosPanel,fg=retro?0x071755:snow;
        int hot=retro?0xffeb68:ice,selected=retro?0x102e8d:primary,dim=retro?0x29427c:slate;
        int round=retro?0:10;
        float x=left+27,y=top,w=span-54,col=w*.62f,rx=x+col+18,rw=w-col-18;
        Panel(left,top,span,630,bg);
        Icon(Symbol.Chip,x,y+21,39,hot);
        Txt(retro?"PCX  /  LEGACY BIOS":"PCX  /  UEFI BIOS",x+53,y+6,310,68,26,snow,2);
        var ram=game.Selected(3);
        int mhz=VirtualOS.MemoryClock(ram,draftXmp);
        var header=Txt("",x+358,y+7,w-358,66,20,hot,1,A.MiddleRight);
        for(int i=0;i<3;i++){
            int n=i;
            bool active=i==biosTab;
            float xx=x+i*(w+10)/3,bw=(w-20)/3;
            var tab=Key(biosTabs[i],xx,y+82,bw,55,()=>{biosTab=n;Draw();},active?selected:retro?0x2138a6:card,snow,true,22,1,round);
            if(active){
                ActionFace(tab,selected,true,true,retro?3:10,1,hot);
                Pill(xx+15,y+132,bw-30,4,hot);
            }
        }
        void Frame(float xx,float width){
            if(retro){
                Panel(xx,y+155,width,366,snow);
                Panel(xx+2,y+157,width-4,362,bg);
                Panel(xx+5,y+160,width-10,356,snow);
                Panel(xx+7,y+162,width-14,352,card);
            }else Card(xx,y+155,width,366,card);
        }
        Frame(x,col);Frame(rx,rw);
        Txt(biosTab==0?"Профиль памяти":biosTab==1?"Кривая вентиляторов":"Приоритет загрузки",x+24,y+167,col-48,46,24,fg,2);
        Txt("КОНФИГУРАЦИЯ   /   "+game.CurrentYear,rx+23,y+167,rw-46,45,19,dim,1);
        Panel(rx+24,y+218,rw-48,1,dim,.4f);
        void Summary(int i,string title,string value){
            float yy=y+225+i*44;
            Txt(title,rx+24,yy,rw*.33f,42,18,dim,1);
            Txt(value,rx+rw*.36f,yy,rw*.64f-23,42,19,fg,1,A.MiddleRight);
        }
        Summary(0,"DDR"+(ram.ddr>0?ram.ddr:5),mhz+" МГц  /  "+(draftXmp?retro?"Повыш. профиль":"XMP / EXPO":"JEDEC"));
        Summary(1,"CPU FAN",fanNames[(int)draftFan.preset]);
        Summary(2,"Загрузка",draftUsb?"USB-флешка WinOS":"Накопитель ОС");
        Panel(rx+24,y+364,rw-48,1,dim,.4f);
        Txt("Прогноз под нагрузкой",rx+24,y+371,rw-48,36,18,dim,1);
        var temps=Txt("",rx+24,y+406,rw-48,44,21,fg,1);
        var speed=Txt("",rx+24,y+451,rw-48,45,21,fg,1);
        void Sample(){
            var idle=OS.Measure(game,0,OS.tune,draftFan,draftXmp);
            var peak=OS.Measure(game,1,OS.tune,draftFan,draftXmp);
            header.text="CPU  "+idle.cpu+" °C      RAM  "+mhz+" МГц      FAN  "+idle.rpm+" RPM      "+idle.noise+" дБА";
            temps.text="CPU  "+peak.cpu+" °C     GPU  "+peak.gpu+" °C     VRM  "+peak.vrm+" °C";
            speed.text=peak.rpm+" RPM     /     "+peak.noise+" дБА     /     "+peak.watts+" Вт";
        }
        Sample();
        void Option(string caption,int i,bool on,Action change){
            Key(caption,x+24,y+226+79*i,col-48,66,change,on?selected:retro?0xeef2f8:railBlue,on?snow:fg,true,22,1,round);
            if(on)Icon(Symbol.Check,x+43,y+245+i*79,28,hot);
        }
        if(biosTab==0){
            Option(retro?"Стандарт":"Стандарт (JEDEC)",0,!draftXmp,()=>{draftXmp=false;Draw();});
            Option(retro?"Повыш. профиль":"Профиль XMP / EXPO",1,draftXmp,()=>{draftXmp=true;Draw();});
            Txt("DDR"+(ram.ddr>0?ram.ddr:5)+"     "+VirtualOS.Jedec(ram)+"  →  "+VirtualOS.MemoryClock(ram,true)+" МГц",x+24,y+392,col-48,54,30,fg,2);
            Txt("При повышенном профиле ОЗУ нагревается на 4 °C.",x+24,y+450,col-48,46,19,dim,1);
        }else if(biosTab==2){
            Option("Накопитель ОС",0,!draftUsb,()=>{draftUsb=false;Draw();});
            Option("USB-флешка WinOS",1,draftUsb,()=>{draftUsb=true;Draw();});
            Txt(OS.diskError?"Диск недоступен":OS.installed?"WinOS установлена":"Диск без системы",x+24,y+390,col-48,55,25,fg,2);
            Txt(OS.usb?"USB подключён":"Вставьте флешку на экране установки WinOS.",x+24,y+451,col-48,44,19,dim,1);
        }else{
            float bw=(col-64)*.5f;
            for(int i=0;i<4;i++){
                int n=i==0?1:i==1?0:i;
                bool on=n==(int)draftFan.preset;
                var preset=Key(fanNames[n],x+24+i%2*(bw+16),y+219+i/2*55,bw,47,()=>ChooseFan(n),
                    on?selected:retro?0xeef2f8:railBlue,on?snow:fg,true,18,1,round);
                if(on)ActionFace(preset,selected,true,false,retro?3:10,1,hot);
            }
            float gx=x+col*.645f,gw=col*.31f;
            var dots=new RectTransform[3];
            var lines=new RectTransform[2];
            for(int i=0;i<4;i++)Panel(gx,y+352+i*38,gw,1,dim,.27f);
            for(int i=0;i<9;i++)Panel(gx+i*gw/8,y+352,1,114,dim,i%4==0?.42f:.15f);
            var area=Element("Fan plot",gx,y+352,gw,114).gameObject.AddComponent<FanPlot>();
            area.raycastTarget=false;area.color=C(retro?selected:ice);
            for(int i=0;i<3;i++){
                dots[i]=Circle(0,0,13,retro?selected:ice).rectTransform;
                if(i==2)continue;
                lines[i]=Panel(0,0,1,4,retro?selected:ice).rectTransform;
                lines[i].pivot=new Vector2(0,.5f);
            }
            void Plot(){
                area.Set(draftFan);
                Vector2 prev=default;
                for(int i=0;i<3;i++){
                    var point=new Vector2(gx+i*gw*.5f,-y-466+draftFan.Speed(i)*1.14f);
                    dots[i].anchoredPosition=point+new Vector2(-6.5f,6.5f);
                    if(i>0){
                        var d=point-prev;
                        var line=lines[i-1];
                        line.anchoredPosition=prev;line.sizeDelta=new Vector2(d.magnitude,4);
                        line.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                    }
                    prev=point;
                }
                Sample();
            }
            for(int i=0;i<3;i++){
                int n=i;
                string label=(i==0?"40":i==1?"65":"85")+" °C";
                float yy=y+334+i*56;
                Txt(label,x+24,yy,74,47,18,fg,1);
                var value=Txt(draftFan.Speed(i)+"%",gx-100,yy,69,47,19,fg,1,A.MiddleRight);
                if(draftFan.preset==FanPreset.Manual){
                    Range(label,x+104,yy,gx-x-214,15,100,draftFan.Speed(i),v=>{
                        if(n==0)draftFan.low=v;else if(n==1)draftFan.mid=v;else draftFan.high=v;
                        value.text=v+"%";Plot();
                    },retro?selected:ice,retro?0x8293af:railBlue);
                }else{
                    Pill(x+104,yy+20,gx-x-214,7,dim,.3f);
                    Pill(x+104,yy+20,(gx-x-214)*draftFan.Speed(i)/100,7,retro?selected:ice);
                }
            }
            Plot();
            for(int i=0;i<3;i++)Txt(i==0?"40":i==1?"65":"85 °C",gx+i*gw*.5f-31,y+469,62,34,17,dim,1,A.MiddleCenter);
        }
        float action=(w-28)/3;
        var save=Key("Сохранить и выйти (F10)",x,y+545,action,62,SaveFirmware,retro?hot:primary,retro?bg:snow,true,21,1,round);
        ActionFace(save,retro?hot:primary,false,true,retro?3:10);
        Key("Сбросить по умолчанию",x+action+14,y+545,action,62,()=>{draftXmp=draftUsb=false;draftFan=default;Draw();},
            retro?0x2138a6:railBlue,snow,true,20,1,round);
        Key("Выйти без сохранения",x+2*action+28,y+545,action,62,ExitFirmware,retro?0x2138a6:railBlue,snow,true,20,1,round);
    }

    void Range(string name,float x,float y,float width,int min,int max,int current,Action<int> change,int tint,int track,Action release=null){
        var hit=Panel(x,y,width,46,0,0);
        hit.raycastTarget=true;
        var slider=hit.gameObject.AddComponent<Slider>();
        slider.name="Slider "+name;
        slider.minValue=min;slider.maxValue=max;slider.wholeNumbers=true;
        slider.navigation=new Navigation{mode=Navigation.Mode.None};
        var rail=Pill(0,17,width,12,track,1,hit.transform);
        var fill=Pill(0,0,0,12,tint,1,rail.transform);
        fill.rectTransform.sizeDelta=Vector2.zero;
        var area=Element("Thumb",0,8,width,30,hit.transform);
        var knob=Thumb(area,30,tint);
        slider.fillRect=fill.rectTransform;slider.handleRect=knob.rectTransform;
        slider.targetGraphic=knob;
        slider.SetValueWithoutNotify(current);
        slider.onValueChanged.AddListener(v=>change((int)v));
        if(release!=null)hit.gameObject.AddComponent<TouchArea>().onRelease=release;
    }
}
