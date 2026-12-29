public enum FaultType { DeadPSU, BadRAM, FaultyGPU, DeadStorage, ThermalOverheat, WeakPSU, BlownVRM }
public enum PostTone { Silent, Short, ThreeShort, LongTwoShort }

// Keep the old enum and serialized field for existing repair contracts.
public enum Breakdown { DeadPSU, FaultyRAM, FaultyGPU, OverheatCPU }

public partial class Workshop
{
    public bool Detective=>job==7;
    public bool Repair=>job==5||Detective;
    public FaultType faultType;
    public bool videoNoPost;
    public FaultType Fault=>Detective?faultType:LegacyFault(breakdown);
    static FaultType LegacyFault(Breakdown b)=>b switch {
        Breakdown.DeadPSU=>FaultType.DeadPSU,Breakdown.FaultyRAM=>FaultType.BadRAM,
        Breakdown.FaultyGPU=>FaultType.FaultyGPU,_=>FaultType.ThermalOverheat
    };
    public bool HasFault(FaultType type)=>Broken&&Fault==type;
    public bool VideoBlocked=>HasFault(FaultType.FaultyGPU)&&Detective&&videoNoPost;
    [UnityEngine.SerializeField] int[] cases;
    [UnityEngine.SerializeField] int nextIndex,previousIssue;
    [UnityEngine.SerializeField] bool pendingVideo;
    public bool PrepareCases(){
        if(cases?.Length==7&&(uint)nextIndex<7){
            int mask=0;
            foreach(int n in cases)if((uint)n<7)mask|=1<<n;
            if(mask==127)return false;
        }
        cases=new[]{0,1,2,3,4,5,6};
        for(int i=6;i>0;i--){
            int j=UnityEngine.Random.Range(0,i+1);
            (cases[i],cases[j])=(cases[j],cases[i]);
        }
        if(cases[0]+1==previousIssue){
            int j=UnityEngine.Random.Range(1,7);
            (cases[0],cases[j])=(cases[j],cases[0]);
        }
        nextIndex=0;
        pendingVideo=UnityEngine.Random.Range(0,2)==1;
        return true;
    }
    public FaultType NextCase{get{PrepareCases();return (FaultType)cases[nextIndex];}}
    public void RestoreCases(){
        if(Detective&&previousIssue==0)previousIssue=(int)faultType+1;
    }
#if UNITY_EDITOR
    public void FixtureCase(FaultType issue,bool noPost=false){
        PrepareCases();
        int i=System.Array.IndexOf(cases,(int)issue);
        (cases[i],cases[nextIndex])=(cases[nextIndex],cases[i]);
        pendingVideo=noPost;
    }
#endif
    public string Complaint{
        get{
            var issue=Detective?faultType:NextCase;
            return issue switch {
                FaultType.DeadPSU=>"Нажимаю кнопку, а в ответ тишина. Даже подсветка не загорается.",
                FaultType.BadRAM=>"Кулеры крутятся, экран чёрный. Слышу три коротких писка.",
                FaultType.FaultyGPU=>(Detective?videoNoPost:pendingVideo)?
                    "Экран не загорается. Сначала длинный писк, потом два коротких.":
                    "Вчера вылетела игра. Теперь на экране цветные полосы.",
                FaultType.DeadStorage=>"После грозы вижу заставку, но до рабочего стола дело не доходит.",
                FaultType.ThermalOverheat=>"Через минуту в игре начинает выть вентилятор, потом всё зависает.",
                FaultType.WeakPSU=>"Почта работает. Запускаю игру — щелчок, и всё гаснет.",
                _=>"После скачка напряжения нет ни картинки, ни привычного писка."
            };
        }
    }
    public static int FaultSlot(FaultType fault)=>fault switch {
        FaultType.BadRAM=>3,FaultType.FaultyGPU=>6,FaultType.DeadStorage=>4,
        FaultType.ThermalOverheat=>5,FaultType.BlownVRM=>0,_=>7
    };
    public int OptionCount=>Detective?Components.Length:5;
    public int ReplacementCost=>RepairPart==5?Consumable(2):Selected(RepairPart).price;
    public bool CleanCooler(){
        if(!Detective||!Broken||Working||os.Busy||missing!=0||RepairPart!=5)return false;
        os.HardwareChanged();
        if(HasFault(FaultType.ThermalOverheat)){paste=.78f;diagnosed=true;step=1;}
        return true;
    }
    public Breakdown breakdown;
    public int badStick,repairIndex,clientTray;
    public bool diagnosed,removed;
    public bool Broken=>Repair&&step==0;
    public bool Failed(Breakdown type)=>HasFault(LegacyFault(type));
    public Breakdown NextFault=>(Breakdown)(done%4);
    static readonly string[] Symptoms={"Нет реакции на кнопку питания","Три сигнала, загрузки нет",
        "Цветные полосы и сбой в играх","Выключается под нагрузкой"};
    public string Symptom=>Detective?Complaint:Symptoms[(int)(Repair?breakdown:NextFault)];
    public static readonly string[] Components={"Блок питания","ОЗУ A2","ОЗУ B2","Видеокарта","Кулер CPU","Накопитель","Материнская плата"};
    public int Suspect=>FaultSlot(Fault) switch {3=>1+badStick,6=>3,5=>4,4=>5,0=>6,_=>0};
    public int RepairPart=>repairIndex switch {0=>7,1 or 2=>3,3=>6,5=>4,6=>0,_=>5};
    public bool Working=>Repair&&action!=AssemblyAction.Select;
    public bool Hint=>Broken&&diagnosed&&!Manual;
    public void Observe(){
        if(!Broken)return;
        diagnosed=true;
        if(!Manual)repairIndex=Suspect;
    }
    void InitRepair(){
        breakdown=NextFault;badStick=(done/4+1)%2;
        if(Detective){
            faultType=NextCase;videoNoPost=pendingVideo;
            previousIssue=(int)faultType+1;
            nextIndex++;
        }
        clientTray=repairIndex=0;diagnosed=removed=false;
        paste=Fault==FaultType.ThermalOverheat?.1f:.78f;
    }
    public bool BeginRepair(int index){
        if(missing!=0)return false;
        if(!Broken||Working||os.Busy||index<0||index>=OptionCount)return false;
        os.HardwareChanged();repairIndex=index;removed=false;openClient=false;
        if(Real)Screws(AssemblyAction.UnscrewGlass,Glass);
        else if(Manual)action=AssemblyAction.RemoveGlass;
        else action=AssemblyAction.Detach;
        return true;
    }
    // A replacement is committed only once the case is closed.
    void CloseRepair(){
        if(repairIndex==Suspect&&(RepairPart!=5||paste>=.4f&&paste<=.98f)){step=1;diagnosed=true;}
        else if(Detective){
            repairMistake=true;wrongReplacements++;
            int price=ReplacementCost;
            balance-=price;extraParts+=price;
            // The removed original stays in the client tray until handover.
            if(RepairPart!=5)clientTray|=1<<RepairPart;
        }
        else if(Catalog&&!legacyOrder){
            repairMistake=true;wrongReplacements++;
            int loss=Real?35:Manual?20:10;
            balance-=loss;extraParts+=loss;
        }
        action=AssemblyAction.Select;
        removed=false;
    }
    void SealRepair(){
        if(Manual)action=AssemblyAction.InstallGlass;
        else CloseRepair();
    }
    bool RepairAction(){
        switch(action){
            case AssemblyAction.UnscrewGlass:action=AssemblyAction.RemoveGlass;break;
            case AssemblyAction.RemoveGlass:
                if(!Real)action=AssemblyAction.Detach;
                else if(RepairPart==7||RepairPart==6)BeginWires(true);
                else if(RepairPart!=3)Screws(AssemblyAction.Loosen,RepairPart);
                else action=AssemblyAction.UnlockRam;
                break;
            case AssemblyAction.Disconnect:
                if(RepairPart==6||--wire<0)Screws(AssemblyAction.Loosen,RepairPart);
                break;
            case AssemblyAction.UnlockRam:
            case AssemblyAction.Loosen:action=AssemblyAction.Detach;break;
            case AssemblyAction.Detach:
                removed=true;clientTray|=1<<RepairPart;
                if(RepairPart==5){
                    paste=0;action=AssemblyAction.Paste;
                }else action=AssemblyAction.Replace;
                break;
            case AssemblyAction.Replace:
                removed=false;
                if(!Real)SealRepair();
                else if(RepairPart==3)action=AssemblyAction.LockRam;
                else Screws(AssemblyAction.Tighten,RepairPart);
                break;
            case AssemblyAction.Tighten:
                if(RepairPart is 5 or 4 or 0)SealRepair();
                else {BeginWires(false);if(RepairPart==6)wire=2;}
                break;
            case AssemblyAction.Connect:if(++wire==3)SealRepair();break;
            case AssemblyAction.LockRam:SealRepair();break;
            case AssemblyAction.InstallGlass:
                if(Real)Screws(AssemblyAction.SecureGlass,Glass);
                else CloseRepair();
                break;
            case AssemblyAction.SecureGlass:CloseRepair();break;
            default:return false;
        }
        return true;
    }
}
