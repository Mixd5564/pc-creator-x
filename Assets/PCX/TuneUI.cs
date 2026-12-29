using UnityEngine;
using A=UnityEngine.TextAnchor;

public partial class PCGame
{
    void LoadTune(){draftTune=OS.tune;gpuTab=false;}
    public static string DeltaText(PcSample stock,PcSample after){
        string Delta(int value)=>value.ToString("+0;−0;0");
        int d=after.points-stock.points;
        string percent=(100f*d/Mathf.Max(1,stock.points)).ToString("+0.0;−0.0;0.0",System.Globalization.CultureInfo.InvariantCulture);
        return "От стока    Bench3D "+Delta(d)+" / "+percent+"%    CPU "+Delta(after.cpu-stock.cpu)+
            " °C    Питание "+Delta(after.watts-stock.watts)+" Вт    Шум "+Delta(after.noise-stock.noise)+" дБА";
    }
    void TuneUI(){
        var metrics=new UnityEngine.UI.Text[6];
        string[] labels={"CPU","GPU","VRM","Питание","Шум","RPM"};
        float unit=(ww-40)/6.44f;
        for(int i=0;i<6;i++){
            float x=wx+i*(unit+8)+(i>3?.44f*unit:0),tile=i==3?unit*1.44f:unit;
            Card(x,wy,tile,64,toolPanel);
            Txt(labels[i],x+4,wy+3,tile-8,25,16,slate,1,A.MiddleCenter);
            metrics[i]=Txt("",x+3,wy+25,tile-6,36,i==3?19:22,snow,2,A.MiddleCenter);
        }
        var points=Txt("",wx+2,wy+65,ww-172,39,16,0xc3d4ec,1);
        var badge=Pill(wx+ww-165,wy+70,165,30,toolKey);
        var status=Txt("",0,0,165,30,18,focusColor,2,A.MiddleCenter,badge.transform);
        var stock=OS.Measure(game,1,default,default,false);
        var before=Txt("",wx+229,wy+103,ww-230,29,16,sky,1,A.MiddleRight);
        void Forecast(){
            var s=OS.Measure(game,1,draftTune,OS.fans,OS.xmp);
            bool unsafePower=s.watts>game.SupplyWatts;
            metrics[0].text=s.cpu+" °C";metrics[1].text=s.gpu+" °C";metrics[2].text=s.vrm+" °C";
            metrics[3].text=s.watts+" / "+game.SupplyWatts+" Вт";metrics[4].text=s.noise+" дБА";metrics[5].text=s.rpm.ToString();
            metrics[3].color=C(unsafePower?stopRed:focusColor);
            points.text=DeltaText(stock,s);
            int last=OS.lastScore>0?OS.lastScore:OS.score;
            before.text="До / После    "+(last>0?"Замер "+last:"Сток "+stock.points)+"   →   Прогноз "+s.points+" pts";
            status.text=unsafePower?"Перегрузка БП":s.Unstable?"Риск сбоя":s.Throttled?"Троттлинг":s.Borderline?"Погранично":"Норма";
            bool risk=unsafePower||s.Unstable;
            status.color=C(risk?stopRed:s.Borderline?amber:0x6ee7b7);
            badge.color=C(risk?0x451b2b:s.Borderline?0x453222:0x0b4139);
        }
        Forecast();
        for(int i=0;i<2;i++){
            bool gpu=i==1,on=gpuTab==gpu;
            var tab=Key(gpu?"GPU":"CPU",wx+i*115,wy+108,106,46,()=>{gpuTab=gpu;Draw();},
                on?primary:toolKey,snow,true,19,1,10);
            ActionFace(tab,on?primary:toolKey,on);
        }
        Txt(game.Selected(gpuTab?6:1).Title,wx+239,wy+130,ww-240,27,18,snow,2,A.MiddleRight);
        void Control(int index,string name,string unit,int value,int min,int max,int step,System.Action<int> set){
            float y=wy+(gpuTab?161+index*50:175+index*75);
            string Format(int n)=>(n>0&&min<0?"+":"")+n+" "+unit;
            Txt(name,wx,y,162,46,18,snow,1);
            var amount=Txt(Format(value),wx+ww-117,y,117,46,19,focusColor,2,A.MiddleRight);
            void UpdateValue(int n){value=n;set(n);amount.text=Format(n);Forecast();}
            Range(name,wx+226,y,ww-410,min/step,max/step,value/step,n=>UpdateValue(n*step),focusColor,0x354968);
            void Increment(int delta){
                UpdateValue(Mathf.Clamp(value+delta,min,max));Draw();
            }
            Key("−",wx+163,y,42,44,()=>Increment(-step),toolKey,snow,true,22,1,8).name=name+" −";
            Key("+",wx+ww-163,y,42,44,()=>Increment(step),toolKey,snow,true,22,1,8).name=name+" +";
        }
        if(!gpuTab){
            Control(0,"Частота CPU","МГц",draftTune.cpuMHz,-200,TuneProfile.CpuMax(game),25,n=>draftTune.cpuMHz=n);
            Control(1,"Напряжение","мВ",draftTune.cpuMV,-150,150,10,n=>draftTune.cpuMV=n);
            Txt("Значения рассчитаны под нагрузкой. Для проверки запустите тест.",wx,wy+307,ww,42,18,slate,1);
        }else{
            Control(0,"Частота ядра","МГц",draftTune.gpuMHz,-150,250,10,n=>draftTune.gpuMHz=n);
            Control(1,"Частота памяти","МГц",draftTune.memoryMHz,0,800,25,n=>draftTune.memoryMHz=n);
            Control(2,"Power Limit","%",draftTune.PowerLimit,70,120,1,n=>draftTune.powerOffset=n-100);
            Control(3,"Напряжение","мВ",draftTune.gpuMV,-100,100,10,n=>draftTune.gpuMV=n);
        }
        Key("Сбросить",wx,wy+369,ww*.23f,48,()=>OSChange(()=>{draftTune=default;OS.ApplyTune(game,draftTune);}),toolKey,snow,true,19,1,8);
        Key("Тест в Bench3D",wx+ww*.28f,wy+369,ww*.37f,48,()=>OSChange(()=>{
            OS.ApplyTune(game,draftTune);
            if(OS.Open(OSPage.Bench))OS.Start(OSOperation.Benchmark);
        }),toolKey,snow,true,19,1,8);
        Key("Применить",wx+ww*.70f,wy+369,ww*.30f,48,()=>OSChange(()=>OS.ApplyTune(game,draftTune)),primary,snow,true,19,1,8);
    }
}
