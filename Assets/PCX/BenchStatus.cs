using UnityEngine;
using A=UnityEngine.TextAnchor;

public partial class PCGame
{
    bool summaryOpen;
    int warning=>theme==1?0x945100:0xf59e0b;
    int danger=>theme==1?0xb21625:0xef4444;
    int good=>theme==1?0x08725c:0x34d399;
    void ToggleSummary(){
        summaryOpen=!summaryOpen;
        orderOpen=componentList=false;
        inspected=-1;
        Draw();
    }
    void BuildSummary(){
        if(!game.Catalog||orderOpen||componentList||game.Cleaning||pending)return;
        float x=R-343,y=Y+92;
        int load=game.Ready&&game.missing==0?OS.Measure(game,1).watts:game.Consumption(),supply=game.SupplyWatts;
        int minimum=game.Fitted(6)?game.Selected(6).minPsu:0;
        bool overload=supply>0&&Mathf.Max(minimum,load)>supply;
        int color=supply==0?muted:overload?danger:load>=supply*.85f?warning:accentText;
        var toggle=Btn("",x,y,343,55,ToggleSummary);
        toggle.name="Сводка ПК";
        Icon(Symbol.Power,11,15,24,color,toggle.transform);
        ActionFace(toggle,dark,summaryOpen,false,12,.96f);
        Txt("Потребление: "+load+" Вт / БП "+(supply==0?"—":supply+" Вт"),40,16,264,23,16,color,1,A.MiddleLeft,toggle.transform).resizeTextMinSize=14;
        Icon(summaryOpen?Symbol.Up:Symbol.Down,307,16,23,accentText,toggle.transform);
        if(!summaryOpen)return;
        y+=61;
        Tile(x,y,343,344,ink,.98f).raycastTarget=true;
        Txt("СОСТАВ ПК",x+17,y+5,200,35,16,muted,1);
        Tile(x+17,y+42,309,5,line,1,null,2);
        if(supply>0&&load>0)Tile(x+17,y+42,309*Mathf.Min(1,(float)load/supply),5,color,1,null,2);
        string[] labels={"Плата","CPU","","ОЗУ","Диск","Кулер","GPU","БП"};
        int row=0;
        foreach(int s in LoosePart.Slots){
            float top=y+55+row++*34;
            bool present=game.Fitted(s);
            bool burnt=!game.Detective&&game.Failed(SlotFault(s))&&s is 3 or 5 or 6 or 7;
            var part=game.Selected(s);
            string reason=present?game.ConflictFor(part):"";
            bool conflict=reason!=""&&(reason!="Не хватит БП"||s==7||s==6);
            int dot=!present?line:burnt?danger:conflict?warning:good;
            var link=Btn("",x+9,top,325,33,()=>{
                rig.FocusSlot(s);inspected=-1;
                if(game.localPC&&caseOpen)upgradeSlot=s;
                Draw();
            });
            link.name="Узел "+s;
            link.targetGraphic.color=Color.clear;
            Circle(9,11,10,dot,1,link.transform);
            Txt(labels[s],27,0,66,33,16,muted,1,A.MiddleLeft,link.transform);
            Txt(!present?"Не установлен":burnt?s==5?"Перегрев":"Прогар":conflict?reason:part.name,
                94,0,222,33,17,present?(conflict||burnt?dot:white):muted,1,A.MiddleRight,link.transform);
        }
        bool cpu=game.Fitted(1),cooler=game.Fitted(5);
        int tdp=cpu?game.Selected(1).tdp:0,cap=cooler?game.Selected(5).capacity:0;
        string thermal=!cpu?"CPU не установлен":!cooler?"Требуется кулер · "+tdp+" Вт":
            (cap<tdp?"Перегрев":"Охлаждение")+"  "+cap+" Вт  /  CPU "+tdp+" Вт";
        Txt(overload?"Перегрузка · нужен БП от "+Mathf.Max(load,minimum)+" Вт":thermal,
            x+16,y+298,311,39,17,overload||cooler&&cap<tdp?danger:cpu&&!cooler?warning:blue,1);
    }
    static Breakdown SlotFault(int slot)=>slot switch {
        3=>Breakdown.FaultyRAM,5=>Breakdown.OverheatCPU,6=>Breakdown.FaultyGPU,_=>Breakdown.DeadPSU
    };
    void BuildProgress(){
        float x=L+301,w=R-x-426-(showFps?196:0);
        var steps=Btn("",x,Y+7,w,61,()=>{if(game.Catalog)ToggleSummary();else{orderOpen=!orderOpen;Draw();}});
        steps.targetGraphic.color=Color.clear;
        steps.name="Этапы сборки";
        int done=Mathf.Min(game.Steps,game.step);
        Txt(done==game.Steps?"Сборка завершена":Workshop.Parts[game.Part],4,0,w-129,35,19,white,1,A.MiddleLeft,steps.transform);
        Txt("Осталось "+(game.Steps-done),w-122,0,116,35,17,muted,1,A.MiddleRight,steps.transform);
        float width=w/game.Steps;
        for(int i=0;i<game.Steps;i++)
            Tile(i*width,41,width-5,8,i<done?gold:i==done?blue:line,1,steps.transform,4);
    }
}
