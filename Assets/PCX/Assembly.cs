using System;
using UnityEngine;

public enum AssemblyDifficulty { Arcade, Standard, Realistic }
public enum AssemblyAction {
    Select, UnscrewGlass, RemoveGlass, Tighten, OpenLatch, CloseLatch, Paste,
    Connect, InstallGlass, SecureGlass, Loosen, ReleaseCpu, Disconnect, Detach, Replace, UnlockRam, LockRam
}

public partial class Workshop
{
    public const int FirstYear=2008,LastStartYear=2026,DaysPerYear=12;
    static readonly string[] Months={"Янв","Фев","Мар","Апр","Май","Июн","Июл","Авг","Сен","Окт","Ноя","Дек"};
    public int startYear=FirstYear;
    public bool started;
    public int CurrentYear=>PartCatalog.Era(startYear);
    public string Calendar=>Months[(day-1)%DaysPerYear*12/DaysPerYear]+" "+CurrentYear;
    public bool Started=>started||job>=0||done>0||room>0||debt>0||balance!=1300;

    public AssemblyDifficulty difficulty;
    public AssemblyAction action;
    public int screwMask,wire,fastenerPart;
    public bool portSelected,removing,originalGpu;
    public float paste;
    public static readonly string[] Sleeves={"Чёрный","Белый","Красный","Бирюзовый"};
    public int cableColor;
    [SerializeField] int sticks;
    // A missing count represents the original two-stick kit.
    public int RamCount=>sticks==1||sticks==4?sticks:2;
    public bool Dual=>RamCount>=2;
    public string Channel=>Dual?"Двухканал":"Одноканал";
    PartInfo RamKit(bool high)=>localPC||step>3?Selected(3):Candidate(3,high);
    public string RamSpec(bool high)=>Catalog?RamKit(high).specLine:RamCount+" × "+(high?16:8)+" ГБ · DDR5";
    public string RamTitle(bool high)=>Catalog?RamKit(high).name:RamCount*(high?16:8)+" ГБ"+(high?" RGB":"");
    public string RamInfo=>Catalog?Selected(3).specLine+" · "+Channel:localPC&&Personal.Original(3)?"2 × 2 ГБ DDR2 · Двухканал":RamCount+" × "+(choice[3]?16:8)+" ГБ · "+Channel;
    public void CycleCable()=>cableColor=(cableColor+1)%Sleeves.Length;
    public void CycleRam(){
        if(job==0&&step==3&&action==AssemblyAction.Select)sticks=RamCount==1?2:RamCount==2?4:1;
    }
    public bool Real=>difficulty==AssemblyDifficulty.Realistic;
    public bool Manual=>difficulty!=AssemblyDifficulty.Arcade;
    public bool Hot=>Failed(Breakdown.OverheatCPU)||Real&&(paste<.4f||paste>.98f)&&job==0&&step>=3;
    public bool GlassOn=>Repair&&!Working||action==AssemblyAction.UnscrewGlass||action==AssemblyAction.RemoveGlass||
        action==AssemblyAction.SecureGlass||(Cleaning?sealedCase:Ready);
    public bool LatchOpen=>job==0&&Real&&(action==AssemblyAction.CloseLatch||
        (step==1&&action==AssemblyAction.Select));
    public int ScrewCount=>fastenerPart==4?1:fastenerPart==6?2:4;
    public int ScrewProgress {
        get {int n=0;for(int mask=screwMask;mask>0;mask>>=1)n+=mask&1;return n;}
    }
    public bool Screwing=>action==AssemblyAction.UnscrewGlass||action==AssemblyAction.SecureGlass||
        action==AssemblyAction.Tighten||action==AssemblyAction.Loosen;
    public bool Loosening=>action==AssemblyAction.UnscrewGlass||action==AssemblyAction.Loosen;
    public bool Wiring=>action==AssemblyAction.Connect||action==AssemblyAction.Disconnect;
    public bool CanUndo=>missing==0&&Hardware&&step>0&&!removing&&(action==AssemblyAction.Select||
        action==AssemblyAction.InstallGlass||action==AssemblyAction.OpenLatch||
        action==AssemblyAction.Paste||action==AssemblyAction.Connect);
    public const int Glass=9;
    public static readonly string[] Leads={"ATX 24-pin","CPU 8-pin","GPU PCIe"};

    void Screws(AssemblyAction next,int part){
        action=next;fastenerPart=part;screwMask=0;
    }
    public void SetDifficulty(AssemblyDifficulty mode){
        if(difficulty==mode)return;
        difficulty=mode;
        // Rebuild pending gestures at the last paid component boundary.
        if(Working){ResetAssembly();removed=false;paste=Failed(Breakdown.OverheatCPU)?.1f:.78f;}
        if(Hardware){os.HardwareChanged();ResetAssembly();}
        if(Cleaning)ResetDustPanel();
    }
    void ResetAssembly(){
        action=AssemblyAction.Select;
        wire=screwMask=0;
        removing=portSelected=originalGpu=false;
        if(step<3)paste=0;
        else if(paste==0)paste=.78f;
        if(!Manual||!Hardware||step>=Steps)return;
        if(step==0){
            originalGpu=job==4;
            if(Real)Screws(AssemblyAction.UnscrewGlass,Glass);
            else action=AssemblyAction.RemoveGlass;
        }else NextAction();
    }
    void NextAction(){
        action=AssemblyAction.Select;
        if(!Manual)return;
        if(step>=Steps)action=AssemblyAction.InstallGlass;
        else if(job==0){
            if(step==1&&Real)action=AssemblyAction.OpenLatch;
            if(step==2){action=AssemblyAction.Paste;paste=0;}
            if(step==8&&Real)BeginWires(false);
        }
    }
    void BeginWires(bool reverse){
        action=reverse?AssemblyAction.Disconnect:AssemblyAction.Connect;
        wire=reverse||job==4?2:0;
        portSelected=false;
    }
    void Installed(int part){
        if(Real&&(part==0||part==4||part==6||part==7))Screws(AssemblyAction.Tighten,part);
        else if(Real&&part==1)action=AssemblyAction.CloseLatch;
        else NextAction();
    }
    public bool FinishPaste(float amount){
        if(action!=AssemblyAction.Paste||amount<=0)return false;
        if(Repair){
            paste=Mathf.Clamp01(amount);action=AssemblyAction.Replace;
            return true;
        }
        if(Problem(false)!="")return false;
        paste=Mathf.Clamp01(amount);
        action=AssemblyAction.Select;
        return Fit();
    }
    public bool Interact(int index=0){
        if(Screwing){
            if(index<0||index>=ScrewCount||(screwMask&(1<<index))!=0)return false;
            screwMask|=1<<index;
            if(ScrewProgress<ScrewCount)return true;
        }else if(Wiring){
            if(index!=wire*2+(portSelected?1:0))return false;
            portSelected=!portSelected;
            if(portSelected)return true;
        }else if(index!=0)return false;
        if(Repair)return RepairAction();
        if(os.Powered)os.HardwareChanged();
        switch(action){
            case AssemblyAction.UnscrewGlass:action=AssemblyAction.RemoveGlass;break;
            case AssemblyAction.RemoveGlass:
                if(Cleaning&&Real&&DustProgress>=.95f)action=AssemblyAction.InstallGlass;
                else if(removing)BeginRemoval();
                else if(originalGpu&&Real)BeginWires(true);
                else {if(originalGpu)clientTray|=1<<6;originalGpu=false;action=AssemblyAction.Select;}
                break;
            case AssemblyAction.InstallGlass:
                if(Real)Screws(AssemblyAction.SecureGlass,Glass);
                else action=AssemblyAction.Select;
                break;
            case AssemblyAction.SecureGlass:if(Cleaning)sealedCase=true;action=AssemblyAction.Select;break;
            case AssemblyAction.OpenLatch:action=AssemblyAction.Select;break;
            case AssemblyAction.CloseLatch:NextAction();break;
            case AssemblyAction.Tighten:
                if(job==4)BeginWires(false);
                else NextAction();
                break;
            case AssemblyAction.Connect:
                if(++wire==3){
                    action=AssemblyAction.Select;
                    if(job==4)NextAction();else return Fit();
                }
                break;
            case AssemblyAction.Disconnect:
                if(job==4)Screws(AssemblyAction.Loosen,6);
                else if(--wire<0)RemovePaidPart();
                break;
            case AssemblyAction.Loosen:
                if(originalGpu){originalGpu=false;clientTray|=1<<6;action=AssemblyAction.Select;}
                else RemovePaidPart();
                break;
            case AssemblyAction.ReleaseCpu:RemovePaidPart();break;
            default:return false;
        }
        return true;
    }
    public void Undo(){
        if(!CanUndo)return;
        os.HardwareChanged();
        removing=true;
        if(Manual&&Ready){
            if(Real)Screws(AssemblyAction.UnscrewGlass,Glass);
            else action=AssemblyAction.RemoveGlass;
        }else BeginRemoval();
    }
    void BeginRemoval(){
        int part=job==4?6:step-1;
        if(Real&&(part==8||job==4))BeginWires(true);
        else if(Real&&(part==0||part==4||part==6||part==7))Screws(AssemblyAction.Loosen,part);
        else if(Real&&part==1)action=AssemblyAction.ReleaseCpu;
        else RemovePaidPart();
    }
    void RemovePaidPart(){
        step--;
        if(job==0&&step==4){
            // Replacing a disk clears WinOS, but the firmware and lighting belong to the PC.
            os=new VirtualOS{initialized=true,unplugged=os.unplugged,xmp=os.xmp,usbFirst=os.usbFirst,
                fans=os.fans,Zone=os.Zone,siliconSeed=os.siliconSeed};
        }
        int price=Catalog&&!legacyOrder&&LoosePart.Supported(Part)?(sandbox?0:UnitPrice(Selected(Part))):Cost(choice[Part]);
        if((fromStock&(1<<Part))!=0)ReturnStock(Part);
        else if(resale)MoveStock(Part,choice[Part],1);
        else {balance+=price;spent-=price;}
        choice[Part]=false;
        removing=false;
        if(step<3)paste=0;
        if(step==1||step==0)action=AssemblyAction.Select;
        else NextAction();
    }
}

public sealed class CareerProgress
{
    readonly string key;
    public int MaxUnlockedYear {get;private set;}
    public CareerProgress(string key="MaxUnlockedYear"){
        this.key=key;
        MaxUnlockedYear=Math.Max(Workshop.FirstYear,PlayerPrefs.GetInt(key,Workshop.FirstYear));
    }
    public void Record(Workshop career){
        if(!career.sandbox)MaxUnlockedYear=Math.Max(MaxUnlockedYear,career.CurrentYear);
    }
    public void Save()=>PlayerPrefs.SetInt(key,MaxUnlockedYear);
    public bool Unlocked(int year)=>Array.IndexOf(PartCatalog.Years,year)>=0&&year<=MaxUnlockedYear;
    public Workshop Start(int year,AssemblyDifficulty mode){
        if(!Unlocked(year))throw new ArgumentOutOfRangeException(nameof(year));
        return new Workshop{started=true,startYear=year,difficulty=mode,balance=Workshop.Capital(mode)}.EnableCatalog();
    }
}
