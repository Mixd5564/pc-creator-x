public enum Breakdown { DeadPSU, FaultyRAM, FaultyGPU, OverheatCPU }

public partial class Workshop
{
    public bool Repair=>job==5;
    public Breakdown breakdown;
    public int badStick,repairIndex;
    public bool diagnosed,removed;
    public bool Broken=>Repair&&step==0;
    public bool Failed(Breakdown type)=>Broken&&breakdown==type;
    public Breakdown NextFault=>(Breakdown)(done%4);
    static readonly string[] Symptoms={"Нет реакции на кнопку питания","Три сигнала, загрузки нет",
        "Цветные полосы и сбой в играх","Выключается под нагрузкой"};
    public string Symptom=>Symptoms[(int)(Repair?breakdown:NextFault)];
    public static readonly string[] Components={"Блок питания","ОЗУ A2","ОЗУ B2","Видеокарта","Кулер CPU"};
    public int Suspect=>breakdown==Breakdown.DeadPSU?0:breakdown==Breakdown.FaultyRAM?1+badStick:
        breakdown==Breakdown.FaultyGPU?3:4;
    public int RepairPart=>repairIndex switch {0=>7,1 or 2=>3,3=>6,_=>5};
    public bool Working=>Repair&&action!=AssemblyAction.Select;
    public bool Hint=>Broken&&diagnosed&&!Manual;
    public void Observe(){
        if(!Broken)return;
        diagnosed=true;
        if(!Manual)repairIndex=Suspect;
    }
    void InitRepair(){
        breakdown=NextFault;badStick=(done/4+1)%2;
        repairIndex=0;diagnosed=removed=false;
        paste=breakdown==Breakdown.OverheatCPU?.1f:.78f;
    }
    public bool BeginRepair(int index){
        if(missing!=0)return false;
        if(!Broken||Working||os.Busy||index<0||index>=Components.Length)return false;
        os.HardwareChanged();repairIndex=index;removed=false;
        if(Real)Screws(AssemblyAction.UnscrewGlass,Glass);
        else if(Manual)action=AssemblyAction.RemoveGlass;
        else action=AssemblyAction.Detach;
        return true;
    }
    // A replacement is committed only once the case is closed.
    void CloseRepair(){
        if(repairIndex==Suspect&&(RepairPart!=5||paste>=.4f&&paste<=.98f))step=1;
        else if(Catalog&&!legacyOrder){
            repairMistake=true;
            balance-=Real?35:Manual?20:10;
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
                else if(RepairPart==5)Screws(AssemblyAction.Loosen,5);
                else action=AssemblyAction.UnlockRam;
                break;
            case AssemblyAction.Disconnect:
                if(RepairPart==6||--wire<0)Screws(AssemblyAction.Loosen,RepairPart);
                break;
            case AssemblyAction.UnlockRam:
            case AssemblyAction.Loosen:action=AssemblyAction.Detach;break;
            case AssemblyAction.Detach:
                removed=true;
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
                if(RepairPart==5)SealRepair();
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
