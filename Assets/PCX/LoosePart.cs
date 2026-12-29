using System;
using UnityEngine;
using V=UnityEngine.Vector3;

[Serializable]
public struct LoosePart
{
    public const int Limit=32,DetailBudget=29000;
    public static readonly int[] Slots={0,1,3,4,5,6,7};
    public int slot,sticks;
    public bool exists,high,client,faulty,original,issued,uncheckedPart;
    public Placement position;
    public string partId;
    public PartInfo Info=>PartCatalog.Find(partId)??PartCatalog.Get(slot,high);
    public string Model=>Info.modelKey;
    public string Label=>(PartCatalog.Find(partId)?.Title??Workshop.Parts[slot])+(uncheckedPart?" · осмотрите":client?" · заказ":faulty?" · неисправна":original?" · личная":high?" · улучшенная серия":"");
    public static bool Supported(int slot)=>slot>=0&&slot<8&&slot!=2;
    public Quaternion Rest=>slot switch {
        6=>Quaternion.Euler(180,0,0),3=>Quaternion.Euler(0,0,90),
        5 or 7=>Quaternion.identity, _=>Quaternion.Euler(90,0,0)
    };
    public V Size=>slot switch {
        0=>new V(2.68f,.48f,2.94f),1=>new V(.40f,.08f,.40f),
        3=>new V(1.41f,.14f,.5f),4=>Model=="drive_hdd"?new V(1.1f,1.22f,.87f):Model=="drive_sata"?new V(1.1f,1.22f,.72f):new V(1.1f,.18f,.25f),
        5=>Model.StartsWith("aio")?new V(Model=="aio_360"?3.72f:2.52f,1.95f,1.36f):new V(1.15f,1.02f,1.22f),
        6=>new V(Model=="gpu_flagship"?3.36f:Model=="gpu_wide"?2.9f:high?3.29f:2.63f,.67f,1.36f),
        _=>new V(2.04f,.73f,1.74f)
    };
}

public partial class Hands
{
    public LoosePart[] loose=new LoosePart[LoosePart.Limit];
    public Placement[] copies=Array.Empty<Placement>();
    public int[] additional=new int[6];
    public static bool IsLoose(Item id)=>id>=Item.Loose&&id<Item.Copies;
    public static int Index(Item id)=>(int)id-(int)Item.Loose;
    public LoosePart Part(Item id)=>loose[Index(id)];
    public Bounds BoundsFor(Item id,Placement p)=>Carryable.Footprint(id,p,IsLoose(id)?Part(id).Size:Carryable.Size(id));
    public void EnsureStorage(){
        if(loose==null||loose.Length<LoosePart.Limit)Array.Resize(ref loose,LoosePart.Limit);
        copies??=Array.Empty<Placement>();
        if(additional==null||additional.Length!=6)Array.Resize(ref additional,6);
        if(heldPart>0&&heldPart<=loose.Length&&loose[heldPart-1].exists)held=(int)Item.Loose+heldPart;
    }
    // Held components have no previous surface after unpacking or extraction.
    [SerializeField] int heldPart;
    bool ReceivePart(LoosePart p){
        int i=Array.FindIndex(loose,a=>!a.exists);
        if(i<0)return false;
        p.exists=true;
        loose[i]=p;
        heldPart=i+1;held=(int)Item.Loose+heldPart;rotation=0;
        return true;
    }
    public bool Unbox(Item id){
        if(!IsBox(id)||Carrying&&Held!=id)return false;
        ref var box=ref boxes[(int)id-8];
        if(!box.packed||!LoosePart.Supported(box.slot))return false;
        if(!ReceivePart(new LoosePart{uncheckedPart=box.used,faulty=box.faulty,partId=box.partId,slot=box.slot,high=box.high,issued=box.issued,client=box.issued,sticks=2}))return false;
        box=default;
        return true;
    }
    void Consume(){
        loose[Index(Held)]=default;
        heldPart=held=0;
    }
    public bool Stow(Workshop w){
        if(!IsLoose(Held))return false;
        var p=Part(Held);
        if(p.issued){Consume();return true;}
        if(p.client||p.original||p.faulty||p.uncheckedPart)return false;
        if(!string.IsNullOrEmpty(p.partId)){w.Personal.shelf.Add(p.partId);if(p.sticks==4)w.Personal.shelf.Add(p.partId);}
        else w.Personal.stock[p.slot*2+(p.high?1:0)]+=p.sticks==4?2:1;
        Consume();return true;
    }
    public void ClearClient(){
        if(IsLoose(Held)&&Part(Held).client)Consume();
        for(int i=0;i<loose.Length;i++)if(loose[i].client)loose[i]=default;
    }
    public bool Issued(int slot)=>Array.Exists(loose,p=>p.exists&&p.issued&&p.slot==slot);
    public bool Extract(Workshop w,int pc,int slot){
        if(Carrying||!LoosePart.Supported(slot)||Bench(w)!=pc||!w.Opened(pc)||!w.InstalledAt(pc,slot))return false;
        var p=new LoosePart{partId=w.Catalog?(pc==0?w.Personal.Installed(slot):w.Selected(slot)).id:null,slot=slot,client=pc==1,high=pc==0?w.Personal.parts[slot]:w.choice[slot],
            original=pc==0&&w.Personal.Original(slot),sticks=slot==3?(pc==0?w.Personal.sticks:w.RamCount):0,
            faulty=pc==1&&w.Broken&&Workshop.FaultSlot(w.Fault)==slot&&(!w.Detective||w.Fault==FaultType.BlownVRM)};
        if(!ReceivePart(p))return false;
        if(pc==0)w.Personal.missing|=1<<slot;
        else {w.missing|=1<<slot;w.checkedForTransport=false;}
        (pc==0?w.Personal.disk:w.os).HardwareChanged();
        return true;
    }
    public string InstallProblem(Workshop w,int pc){
        if(!IsLoose(Held)||pc<0||pc>1||Bench(w)!=pc)return "Нужен ПК на верстаке";
        var p=Part(Held);
        int s=p.slot,bit=1<<s;
        if(p.uncheckedPart)return "Осмотрите деталь";
        if(p.faulty&&!p.client)return "Деталь сгорела";
        if(pc==0&&p.client)return p.faulty?"Неисправная деталь клиента":"Деталь принадлежит клиенту";
        if(!w.Opened(pc))return "Сначала откройте корпус";
        if(pc==1&&p.client&&!p.issued)return (w.missing&bit)!=0?"":"Деталь уже установлена";
        if(pc==1){
            if(w.missing!=0)return "Сначала верните деталь клиента";
            if(!w.Hardware||w.Ready||w.Part!=s||w.action!=AssemblyAction.Select)return "Сейчас нужен другой слот";
            if(!p.issued&&(w.Layout.Waiting(s)||Issued(s)))return "Используйте деталь заказа";
            if(p.original)return "Несовместимая платформа";
            if(s==3&&p.sticks!=w.RamCount)return "Выберите такое же число модулей";
            if(w.Catalog){
                var problem=w.Incompatible(p.Info);
                if(problem!="")return problem;
                if(w.Premium&&!p.high&&(s==3||s==6))return "Нужна Pro";
                return p.issued&&!w.sandbox&&(w.legacyOrder?w.Price(p.high):w.UnitPrice(p.Info))>w.balance?"Недостаточно средств":"";
            }
            if(s==1&&w.Selected(0).socket!=PartCatalog.Get(1,p.high).socket)return "Нужен "+w.Selected(0).socket;
            if(w.Premium&&!p.high&&(s==3||s==6))return "Нужна Pro";
            if(s==7&&PartCatalog.Get(7,p.high).wattage<w.Selected(6).minPsu)return "Недостаточно мощности БП";
            if(s==6&&w.job==4&&w.Selected(7).wattage<PartCatalog.Get(6,p.high).minPsu)return "Недостаточно мощности БП";
            if(p.issued&&w.Cost(p.high)>w.balance)return "Недостаточно средств";
        }else{
            var rig=w.Personal;
            if((rig.missing&bit)==0)return "Сначала снимите установленную деталь";
            if(w.Catalog&&p.Info.RadiatorSize>w.Default(9,false).radiator)return "Нет места для СЖО";
            if(w.Catalog)return rig.Conflict(p.Info,rig.missing);
            if(s<=1&&(rig.missing&(1<<(1-s)))==0){
                string socket=p.original?"775":PartCatalog.Get(s,p.high).socket;
                if(socket!=rig.Installed(1-s).socket)return "Несовместимый сокет";
            }
            if(s==3&&rig.Original(0)!=p.original)return "Несовместимая память";
            if(s==6&&rig.Installed(7).wattage<PartCatalog.Get(6,p.high).minPsu)return "Сначала замените БП";
            if(s==7&&PartCatalog.Get(7,p.high).wattage<rig.Installed(6).minPsu)return "Недостаточно мощности БП";
        }
        return "";
    }
    public bool Install(Workshop w,int pc){
        if(InstallProblem(w,pc)!="")return false;
        var p=Part(Held);
        int s=p.slot,bit=1<<s;
        if(pc==0){
            var rig=w.Personal;
            rig.missing&=~bit;
            if(w.Catalog)rig.installed[s]=p.Info.id;
            rig.parts[s]=p.high;
            rig.original=p.original?rig.original|bit:rig.original&~bit;
            if(s==3)rig.sticks=p.sticks;
            rig.disk.HardwareChanged();
        }else if(p.client&&!p.issued){
            w.missing&=~bit;w.os.HardwareChanged();
        }else w.FitPhysical(p);
        Consume();return true;
    }
}

public partial class Workshop
{
    public int missing,fromStock;
    public bool openClient;
    public bool Opened(int pc)=>pc==0?Personal.open:!removing&&action==AssemblyAction.Select&&(openClient||Hardware&&!GlassOn);
    public bool InstalledAt(int pc,int s){
        if(((pc==0?Personal.missing:missing)&(1<<s))!=0)return false;
        return pc==0||job>=0&&(job!=0||step>s)&&(s!=6||job!=4||step>0||originalGpu);
    }
    internal void FitPhysical(LoosePart p){
        int s=p.slot;
        os.HardwareChanged();
        if(Catalog){installed[s]=p.Info.id;pick=p.Info;}
        choice[s]=p.high;
        if(p.issued){int price=Cost(p.high);spent+=price;balance-=price;}
        else if(resale)spent+=StockCost(s,p.high);
        else fromStock|=1<<s;
        step++;
        Installed(s);
    }
    void ReturnStock(int s){
        if(Catalog){for(int i=0;i<Units(s);i++)Personal.shelf.Add(installed[s]);}
        else Personal.stock[s*2+(choice[s]?1:0)]+=Units(s);
        fromStock&=~(1<<s);
    }
}


internal sealed partial class Rig
{
    readonly System.Collections.Generic.List<Carryable> details=new();
    readonly System.Collections.Generic.Dictionary<Item,Transform> proxies=new();
    readonly System.Collections.Generic.Dictionary<string,Material> proxyLabels=new();
    Hands detailLayout;
    V detailEye;
    int detailBudget,detailCost;
    void BeginDetails(Hands layout,bool walking){
        foreach(var proxy in proxies.Values)proxy.gameObject.SetActive(false);
        details.Clear();detailLayout=layout;detailCost=0;
        // Reserve room for the articulated case, an insertion preview or the largest GPU ghost.
        detailBudget=walking?LoosePart.DetailBudget:11500;
    }
    Carryable PhysicalObject(Hands h,Item id){
        bool loose=Hands.IsLoose(id);
        var obj=objects[(int)id];
        string key=loose?h.Part(id).Model:Carryable.Models[Carryable.Base(id)];
        bool damaged=loose&&h.Part(id).faulty;
        if(obj&&(obj.module!=key||obj.damaged!=damaged)){
            obj.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(obj.gameObject);
            obj=null;
        }
        if(!obj){
            var prefab=Resources.Load<GameObject>("Models/"+(loose?"PC/":"Workshop/")+key);
            var model=UnityEngine.Object.Instantiate(prefab,room,false).transform;
            Garage.NoCast(model);
            if(!loose)Garage.Caster(model,key);
            if(loose){
                var wrapper=new GameObject("Loose "+key).transform;
                wrapper.SetParent(room,false);
                model.SetParent(wrapper,false);
                model.localRotation=h.Part(id).Rest;
                // The socket preview uses an enlarged 61 mm board. Loose CPUs are 39 mm in both views.
                if(h.Part(id).slot==1)model.localScale*=39f/61f;
                var renderers=model.GetComponentsInChildren<Renderer>();
                var bounds=renderers[0].bounds;
                foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                model.localPosition=wrapper.position-bounds.center+V.up*bounds.extents.y;
                if(damaged)Damage(wrapper,bounds,h.Part(id).slot);
                model=wrapper;
            }else if(Carryable.Port(id)==1){
                displays[(int)id]=model.Find(Carryable.Kind(id)==Item.TestDisplay?"TestScreen":"Screen").GetComponent<Renderer>();
            }
            obj=objects[(int)id]=model.gameObject.AddComponent<Carryable>();
            obj.module=key;obj.item=id;obj.damaged=damaged;
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>()){
                var mesh=filter.sharedMesh;
                for(int s=0;s<mesh.subMeshCount;s++)obj.triangles+=(int)mesh.GetIndexCount(s)/3;
            }
        }
        details.Add(obj);detailCost+=obj.triangles;
        return obj;
    }
    // A distant item keeps its footprint, identity and hit target even in a full warehouse.
    Transform Proxy(Carryable obj){
        if(!proxies.TryGetValue(obj.item,out var proxy)){
            proxy=new GameObject("Distant part").transform;
            proxy.SetParent(room,false);
            var mesh=new Metal();
            mesh.Box(0,.5f,0,1,1,1,0x263244);
            mesh.Bake("Body",proxy,Resources.Load<Material>("Models/Workshop/Steel"));
            var top=new GameObject("Label",typeof(MeshFilter),typeof(MeshRenderer));
            top.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            top.GetComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            top.transform.SetParent(proxy,false);
            top.transform.localPosition=V.up*1.01f;
            top.transform.localRotation=Quaternion.Euler(90,0,0);
            proxies[obj.item]=proxy;
        }
        if(!proxyLabels.TryGetValue(obj.module,out var label)){
            label=new Material(Resources.Load<Material>("Models/PC/Glass"));
            label.SetColor("_BaseColor",Color.white);
            label.SetTexture("_BaseMap",Resources.Load<Texture2D>("Icons/"+obj.module));
            proxyLabels[obj.module]=label;
        }
        proxy.Find("Label").GetComponent<Renderer>().sharedMaterial=label;
        proxy.localScale=Hands.IsLoose(obj.item)?detailLayout.Part(obj.item).Size:Carryable.Size(obj.item);
        var p=detailLayout.At(obj.item);
        proxy.SetPositionAndRotation(p.Position,p.Rotation);
        return proxy;
    }
    public void RefreshDetails(V eye){
        if(detailCost>detailBudget&&(eye-detailEye).sqrMagnitude>2.25f)UpdateDetails();
    }
    Comparison<Carryable> detailOrder;
    int CompareDetail(Carryable a,Carryable b){
        float Distance(Carryable item)=>item.item==detailLayout.Held?-1:(detailLayout.At(item.item).Position-detailEye).sqrMagnitude;
        return Distance(a).CompareTo(Distance(b));
    }
    void UpdateDetails(){
        if(detailCost<=detailBudget)return;
        detailEye=cam.transform.position;
        details.Sort(detailOrder??=CompareDetail);
        int budget=detailBudget;
        foreach(var obj in details){
            bool hd=obj.triangles<=budget;
            obj.gameObject.SetActive(hd);
            if(hd){
                budget-=obj.triangles;
                if(proxies.TryGetValue(obj.item,out var proxy))proxy.gameObject.SetActive(false);
            }else Proxy(obj).gameObject.SetActive(true);
        }
    }
}


public partial class PCGame
{
    bool componentList;
    void ComponentMenu(Workshop owner){
        int pc=game.localPC?0:1;
        if(owner.Layout.Bench(owner)!=pc||game.removing||game.action!=AssemblyAction.Select)return;
        float x=R-211,y=Y+(game.Catalog&&!componentList?157:90);
        Btn(componentList?"Свернуть":"Детали ПК",x,y,211,54,()=>{componentList=!componentList;Draw();});
        if(!componentList)return;
        var panel=Panel(R-386,y+58,386,366,ink,.99f);
        panel.raycastTarget=true;
        bool open=owner.Opened(pc);
        if(pc==1&&(!game.Hardware||game.GlassOn)){
            Btn(open?"Закрыть панель":"Открыть корпус",R-376,y+68,366,45,()=>{
                owner.openClient=!open;
                if(open)componentList=false;
                Save();Draw();
            },!open,true,19);
        }else Txt(open?"Снять деталь":"Откройте корпус",R-365,y+68,345,45,21,white,1);
        for(int i=0;i<LoosePart.Slots.Length;i++){
            int slot=LoosePart.Slots[i];
            float row=y+117+i*44;
            bool fitted=owner.InstalledAt(pc,slot);
            Txt(Workshop.Parts[slot],R-370,row,215,44,17,fitted?white:muted,1);
            Btn(fitted?pc==1?"Снять":"В руки":"Пусто",R-144,row,132,41,()=>{
                if(!owner.Layout.Extract(owner,pc,slot))return;
                vibration.Pulse(15);
                fx.Play("item_pickup");Save();Go(Page.Room);
            },false,open&&fitted,18).name="Извлечь "+slot;
        }
    }
    void InstallFromHands(){
        if(busy)return;
        var owner=game;
        var h=owner.Layout;
        int pc=h.Bench(owner);
        carryError=h.InstallProblem(owner,pc);
        if(carryError!=""){fx.Play("ui_error");return;}
        var part=h.Part(h.Held);
        if(pc==0){home=owner;game=owner.PersonalComputer();caseOpen=true;}
        Go(Page.Bench);
        busy=true;
        rig.QuickView(0);
        rig.PreviewPart(game,part.slot,part.high,part.slot,part.Info);
        rig.Tick(Center,false,false);
        var animation=rig.Insert();
        void Done(){
            if(h.Install(owner,pc)){
                fx.Play("part_snap");vibration.Pulse(15);
                if(pc==0)game=owner.PersonalComputer();
            }
            busy=false;Changed();
        }
#if UNITY_EDITOR
        if(Application.isBatchMode){
            while(animation.MoveNext()){}
            Done();return;
        }
#endif
        System.Collections.IEnumerator PlayInsertion(){
            yield return new WaitForSecondsRealtime(.24f);
            yield return animation;
            Done();
        }
        Panel(0,0,W,H,ink,0).raycastTarget=true;
        StartCoroutine(PlayInsertion());
    }
}
