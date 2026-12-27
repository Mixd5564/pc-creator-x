using UnityEngine;

public enum Item { PersonalPC, ClientPC, Display, TestDisplay, Keyboard, TestKeyboard, Mouse, TestMouse,
    ProDisplay=8+PartBox.Limit, ProKeyboard, ProMouse, Loose, Copies=Loose+LoosePart.Limit, Count=int.MaxValue }

[System.Serializable]
public struct Placement
{
    public float x,z;
    public int turn,shelf;
    public Placement(float x,float z,int turn=0,int shelf=0){this.x=x;this.z=z;this.turn=turn;this.shelf=shelf;}
    public int Table=>shelf>0?3:x< -7?0:x>7?2:1;
    public Vector3 Position=>new Vector3(x,shelf>0?ShelfHeight(shelf):Table==0?0:.06f,z);
    public static float ShelfHeight(int level)=>-7.93f+6*(level-1);
    public Quaternion Rotation=>Quaternion.Euler(0,90*turn,0);
}

public sealed class Carryable : MonoBehaviour
{
    public Item item;
    public string module;
    public int triangles;
    public bool damaged;
    public static readonly string[] Models={"tower","tower","monitor","test_monitor","keyboard","office_keyboard","mouse","office_mouse"};
    public static readonly string[] Labels={"Личный ПК","ПК клиента","Монитор","Монитор · Офис","Клавиатура","Клавиатура · Офис","Мышь","Мышь · Офис"};
    public static Item Kind(Item id)=>id>=Item.Copies&&id<Item.Count?Hands.Catalog[((int)id-(int)Item.Copies)%6]:id;
    public static int Base(Item id)=>Kind(id) switch {
        Item.ProDisplay=>2,Item.ProKeyboard=>4,Item.ProMouse=>6,_=>(int)Kind(id)
    };
    public static int Port(Item id)=>Base(id) switch {2 or 3=>1,4 or 5=>2,6 or 7=>3,_=>0};
    public static float Scale(Item id)=>Kind(id)==Item.TestDisplay?1.35f:Kind(id)==Item.TestKeyboard?.85f:1;
    public static Vector3 Size(Item id)=>Base(id) switch {
        0 or 1=>new Vector3(4.56f,4.54f,2.24f),
        2=>new Vector3(7.14f,5.46f,2.28f),
        3=>new Vector3(3.35f,3.04f,1.26f)*Scale(id),
        4 or 5=>new Vector3(4.66f,.4f,1.62f)*Scale(id),
        6 or 7=>new Vector3(.8f,.46f,1.22f),
        _=>new Vector3(1.7f,1.25f,1.24f)
    };
    public static Bounds Footprint(Item item,Placement p,Vector3 s){
        if(p.turn%2!=0)s=new Vector3(s.z,s.y,s.x);
        return new Bounds(p.Position+Vector3.up*s.y/2,s);
    }
    public void Place(Placement p){
        transform.SetPositionAndRotation(p.Position,p.Rotation);
        transform.localScale=Vector3.one*(10*Scale(item));
    }
}

internal sealed partial class Rig
{
    Carryable[] objects=new Carryable[(int)Item.Copies];
    readonly Material[] labels=new Material[9];
    readonly Material previewMat=new Material(Resources.Load<Material>("Models/PC/Glass"));
    readonly Material homeScreen=new Material(Resources.Load<Material>("Models/Workshop/TestDisplay"));
    readonly Material[] towerLights={new(Resources.Load<Material>("Models/PC/RGB")),new(Resources.Load<Material>("Models/PC/RGB"))};
    readonly Hands defaults=new Hands();
    Transform ghost;
    Item ghostId;
    Renderer[] displays=new Renderer[(int)Item.Copies];
    Renderer activeDisplay;
    public void InitHands(){
        foreach(var obj in room.GetComponentsInChildren<Carryable>(true))objects[(int)obj.item]=obj;
        foreach(var obj in objects)
            if(obj&&Carryable.Port(obj.item)==1)
                displays[(int)obj.item]=obj.transform.Find(obj.item==Item.TestDisplay?"TestScreen":"Screen").GetComponent<Renderer>();
        InitGrip();
        for(int pc=0;pc<2;pc++)foreach(var r in objects[pc].GetComponentsInChildren<Renderer>(true)){
            var mats=r.sharedMaterials;
            for(int j=0;j<mats.Length;j++)if(mats[j].name=="RGB")mats[j]=towerLights[pc];
            r.sharedMaterials=mats;
        }
    }
    Material Package(int i){
        if(!labels[i]){
            labels[i]=new Material(Resources.Load<Material>("Models/Workshop/Delivery"));
            if(i!=0)labels[i].SetTexture("_BaseMap",Resources.Load<Texture2D>("Textures/delivery"+i));
        }
        return labels[i];
    }
    // Keep the low-detail tower for small modules. Its shell, cooling and GPU
    // must match what the player installed, including during transport.
    Transform TowerModel(Transform tower,int pc,string slot,string key,Vector3 position){
        var previous=tower.Find(slot);
        if(previous){
            if(previous.GetChild(0).name==key)return previous.GetChild(0);
            previous.name="Retired";
            previous.gameObject.SetActive(false);
            Object.Destroy(previous.gameObject);
        }
        if(key==null)return null;
        var anchor=new GameObject(slot).transform;
        anchor.SetParent(tower,false);
        var obj=Object.Instantiate(Resources.Load<GameObject>("Models/PC/"+key),anchor,false).transform;
        obj.name=key;
        obj.localPosition=position*.001f;
        foreach(var r in obj.GetComponentsInChildren<Renderer>()){
            var materials=r.sharedMaterials;
            for(int j=0;j<materials.Length;j++)if(materials[j].name=="RGB")materials[j]=towerLights[pc];
            r.sharedMaterials=materials;
        }
        return obj;
    }
    void Populate(Transform tower,Workshop w,bool client){
        var config=client?w.choice:w.Personal.parts;
        int n=client&&w.job==0?w.step:9;
        bool gpu=n>6&&!(client&&w.job==4&&w.step==0&&!w.originalGpu);
        bool Installed(int slot)=>w.InstalledAt(client?1:0,slot)&&slot<n&&!(client&&w.Working&&w.removed&&w.RepairPart==slot);
        void Set(string key,bool enabled)=>tower.Find(key).gameObject.SetActive(enabled);
        Set("Board",Installed(0));Set("CPU",Installed(1));Set("SSD",Installed(4));
        Set("Cooler",Installed(5));Set("CoolerPro",Installed(5)&&config[5]);
        Set("GPU",gpu&&Installed(6));Set("GPUPro",gpu&&Installed(6)&&config[6]);
        Set("PSU",Installed(7));Set("Leads",Installed(8)&&gpu);
        for(int i=0;i<4;i++)Set("DIMM"+i,Installed(3)&&i<(client?w.RamCount:w.Personal.sticks));
        var id=client?Item.ClientPC:Item.PersonalPC;
        bool open=client?w.openClient||!w.GlassOn:w.Personal.open;
        var panel=tower.Find("GlassPanel");
        int pc=client?1:0;
        var chassis=w.Catalog?(client?w.Case:w.Default(9,false)):null;
        var body=TowerModel(tower,pc,"Shell",chassis?.modelKey,Vector3.zero);
        Set("Body",!body);
        if(body){
            panel.gameObject.SetActive(false);
            panel=body.Find("GlassPanel");
        }
        string ModuleKey(int s)=>w.Catalog&&Installed(s)?(client?w.Selected(s):w.Personal.Installed(s)).modelKey:null;
        if(TowerModel(tower,pc,"Drive",ModuleKey(4),mounts[4]) is Transform disk){
            Set("SSD",false);
            disk.localPosition=(mounts[4]+(chassis.modelKey=="case_office"&&disk.name.StartsWith("drive_")?Vector3.down*32:Vector3.zero))*.001f;
        }
        if(TowerModel(tower,pc,"Thermal",ModuleKey(5),mounts[5])){
            Set("Cooler",false);Set("CoolerPro",false);
        }
        if(TowerModel(tower,pc,"Video",gpu?ModuleKey(6):null,mounts[6])){
            Set("GPU",false);Set("GPUPro",false);
        }
        bool parked=open&&w.Layout.On(id,1,w);
        panel.gameObject.SetActive(parked||!open&&w.Layout.Held!=id);
        if(parked)PositionPanel(panel,tower,1);
        else panel.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);

    }
    public void Arrange(Workshop owner,bool walking,bool bench,Texture2D wallpaper,bool personalDesk=false){
        root.gameObject.SetActive(!walking);
        if(ghost)ghost.gameObject.SetActive(false);
        var layout=owner?.Layout??defaults;
        var active=personalDesk?0:bench?1:-1;
        activeDisplay=null;
        if(mailBadge)mailBadge.gameObject.SetActive(false);
        if(!walking){release=0;HideGrip();}
        else if(!layout.Carrying)HideGrip();
        if(layout.Count>objects.Length){
            System.Array.Resize(ref objects,layout.Count);
            System.Array.Resize(ref displays,layout.Count);
        }
        BeginDetails(layout,walking);
        for(int i=0;i<objects.Length;i++){
            var obj=objects[i];
            var id=(Item)i;
            bool show=i!=active&&(walking&&layout.Held==id||layout.Present(id,owner));
            // In close-up, skip parcels and spare peripherals outside the two powered desks.
            if(show&&!walking){
                int table=layout.At(id).Table,port=Carryable.Port(id);
                if(table>1)show=false;
                else if(owner!=null&&port!=0)
                    show=layout.Nearest(owner,layout.Computer(table,owner),port)==id;
            }
            if(id>=Item.Loose){
                if(!show){if(obj)obj.gameObject.SetActive(false);continue;}
                obj=PhysicalObject(layout,id);
            }
            if(layout.IsBox(id)){
                var box=layout.boxes[i-8];
                show&=box.packed;
                if(!show&&!obj)continue;
                if(!obj){
                    var model=Object.Instantiate(Resources.Load<GameObject>("Models/Workshop/part_box"),room);
                    obj=objects[i]=model.AddComponent<Carryable>();
                    obj.item=(Item)i;
                }
                if(show)obj.GetComponentInChildren<Renderer>(true).sharedMaterial=Package(box.slot);
            }
            obj.gameObject.SetActive(show);
            if(!show)continue;
            if(obj.item!=layout.Held)obj.Place(layout.At(obj.item));
            if(i<2&&owner!=null)Populate(obj.transform,owner,i==1);
        }
        UpdateDetails();
        root.position=active<0?Vector3.up*.056f:layout.items[active].Position;
        foreach(var screen in displays)if(screen)screen.sharedMaterial=screenOff;
        intakeGlow.enabled=walking&&owner!=null&&owner.NeedsIntake;
        foreach(var led in leds)led.sharedMaterial=ledMaterials[0];
        if(owner==null)return;
        living.kitchen.SetHour(owner.Hour);
        homeScreen.SetTexture("_BaseMap",wallpaper);
        homeScreen.SetTexture("_EmissionMap",wallpaper);
        for(int pc=0;pc<2;pc++){
            towerLights[pc].SetColor("_EmissionColor",Color.black);
            var tower=(Item)pc;
            if(!layout.Present(tower,owner))continue;
            int desk=layout.At(tower).Table;
            if(desk>1)continue;
            var disk=pc==0?owner.Personal.disk:owner.os;
            // The personal desktop stays awake in the room between visits.
            bool awake=pc==0&&desk==0&&active!=pc;
            var powerState=disk.Indicator(false,awake);
            leds[active==pc?4:pc].sharedMaterial=ledMaterials[(int)powerState];
            if(powerState==PowerLed.Green)
                towerLights[pc].SetColor("_EmissionColor",VirtualOS.LightColor(disk.rgbMode,Time.time)*1.6f);
            var monitor=layout.Nearest(owner,pc,1);
            if(monitor==Item.Count)continue;
            var state=disk.Indicator(true,awake);
            if(monitor<Item.Copies)leds[monitor==Item.ProDisplay?5:(int)monitor].sharedMaterial=ledMaterials[(int)state];
            var display=displays[(int)monitor];
            if(pc==active)activeDisplay=display;
            if(state==PowerLed.Green){
                display.sharedMaterial=pc==0?homeScreen:screenOn;
                if(pc==0&&walking&&owner.Unread)MailAt(display);
            }
        }
        if(walking&&layout.Carrying){
            if(ghost)Object.Destroy(ghost.gameObject);
            BeginGrip(layout.Held);
            ghostId=layout.Held;
            ghost=Object.Instantiate(objects[(int)ghostId].transform,room);
            SetLayer(ghost,0);
            ghost.name="Placement preview";
            Object.Destroy(ghost.GetComponent<Carryable>());
            var pane=ghost.Find("Shell")?ghost.Find("Shell").GetChild(0).Find("GlassPanel"):ghost.Find("GlassPanel");
            if(pane)pane.gameObject.SetActive(false);
            foreach(var r in ghost.GetComponentsInChildren<Renderer>(true)){
                var slots=r.sharedMaterials;
                for(int j=0;j<slots.Length;j++)slots[j]=previewMat;
                r.sharedMaterials=slots;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
    public void Carry(Hands hands,Placement p,bool visible,bool valid,float bob,float dt){
        Hold(hands,bob,dt);
        ghost.gameObject.SetActive(visible);
        if(!visible)return;
        ghost.SetPositionAndRotation(p.Position,p.Rotation);
        ghost.localScale=Vector3.one*(10*Carryable.Scale(hands.Held));
        previewMat.SetColor("_BaseColor",valid?new Color(.03f,1,.42f,.29f):new Color(1,.045f,.06f,.35f));
    }
    public void OpenPersonal(bool open){
        glass.SetActive(!open);
        for(int i=0;i<screws.Length;i++)if(Groups[i]==Workshop.Glass)screws[i].gameObject.SetActive(!open);
    }
}

internal sealed partial class Rig
{
    Transform mailBadge;
    Material envelope;
    void MailAt(Renderer display){
        if(!mailBadge){
            var plate=new Metal();
            plate.Box(0,0,0,.115f,.084f,.002f,0xffffff);
            mailBadge=plate.Bake("Новое письмо",room,Resources.Load<Material>("Models/Workshop/Ink"));
            var mail=new Metal();
            mail.Box(0,0,-.002f,.086f,.056f,.002f,0xffffff);
            envelope=new Material(Resources.Load<Material>("Models/PC/RGB"));
            mail.Bake("Конверт",mailBadge,envelope);
            var flap=new Metal();
            foreach(int side in new[]{-1,1}){
                flap.origin=new Vector3(.021f*side,.011f,-.004f);
                flap.rotation=Quaternion.Euler(0,0,side*35);
                flap.Box(0,0,0,.055f,.007f,.001f,0xffffff);
            }
            flap.Bake("Сгиб",mailBadge,Resources.Load<Material>("Models/Workshop/Ink"));
        }
        var b=display.GetComponent<MeshFilter>().sharedMesh.bounds;
        float scale=.65f*b.size.x/.678f;
        mailBadge.gameObject.SetActive(true);
        var corner=new Vector3(b.max.x-.079f*scale,b.max.y-.0635f*scale,b.min.z-.003f);
        mailBadge.SetPositionAndRotation(display.transform.TransformPoint(corner),display.transform.rotation);
        mailBadge.localScale=display.transform.lossyScale*scale;
        BlinkMail(0);
    }
    public void BlinkMail(float t){
        if(mailBadge&&mailBadge.gameObject.activeSelf)
            envelope.SetColor("_EmissionColor",new Color(2.1f,.76f,.06f)*(.66f+.48f*Mathf.Cos(t*4)));
    }
}
