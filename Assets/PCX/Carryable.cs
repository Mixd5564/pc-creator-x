using UnityEngine;

public enum Item { PersonalPC, ClientPC, Display, TestDisplay, Keyboard, TestKeyboard, Mouse, TestMouse }

[System.Serializable]
public struct Placement
{
    public float x,z;
    public int turn;
    public Placement(float x,float z,int turn=0){this.x=x;this.z=z;this.turn=turn;}
    public int Table=>x< -7?0:x>7?2:1;
    public Vector3 Position=>new Vector3(x,Table==0?0:.06f,z);
    public Quaternion Rotation=>Quaternion.Euler(0,90*turn,0);
}

public sealed class Carryable : MonoBehaviour
{
    public Item item;
    public static readonly string[] Models={"tower","tower","personal_monitor","test_monitor","keyboard","keyboard","mouse","mouse"};
    public static readonly string[] Labels={"Личный ПК","ПК клиента","Монитор","Тестовый монитор","Клавиатура","Клавиатура","Мышь","Мышь"};
    public static float Scale(Item id)=>id==Item.TestKeyboard?.68f:1;
    public static Vector3 Size(Item id)=>id switch {
        Item.PersonalPC or Item.ClientPC=>new Vector3(4.56f,4.54f,2.24f),
        Item.Display=>new Vector3(7.14f,5.46f,2.28f),
        Item.TestDisplay=>new Vector3(3.18f,2.96f,1.08f),
        Item.Keyboard or Item.TestKeyboard=>new Vector3(4.66f,.4f,1.62f)*Scale(id),
        Item.Mouse or Item.TestMouse=>new Vector3(.8f,.46f,1.22f),
        _=>new Vector3(1.7f,1.25f,1.24f)
    };
    public static Bounds Footprint(Item item,Placement p){
        var s=Size(item);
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
    readonly Carryable[] objects=new Carryable[8+PartBox.Limit];
    readonly Material[] labels=new Material[9];
    readonly Material previewMat=new Material(Resources.Load<Material>("Models/PC/Glass"));
    readonly Material homeScreen=new Material(Resources.Load<Material>("Models/Workshop/TestDisplay"));
    readonly Material[] towerLights={new(Resources.Load<Material>("Models/PC/RGB")),new(Resources.Load<Material>("Models/PC/RGB"))};
    readonly Hands defaults=new Hands();
    Transform ghost;
    Item ghostId;
    Renderer personalDisplay;
    bool testAtBench;
    public void InitHands(){
        foreach(var obj in room.GetComponentsInChildren<Carryable>(true))objects[(int)obj.item]=obj;
        personalDisplay=objects[2].transform.Find("Screen").GetComponent<Renderer>();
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
    void Populate(Transform tower,Workshop w,bool client){
        var config=client?w.choice:w.Personal.parts;
        int n=client&&w.job==0?w.step:9;
        bool gpu=n>6&&!(client&&w.job==4&&w.step==0&&!w.originalGpu);
        bool Installed(int slot)=>slot<n&&!(client&&w.Working&&w.removed&&w.RepairPart==slot);
        void Set(string key,bool enabled)=>tower.Find(key).gameObject.SetActive(enabled);
        Set("Board",Installed(0));Set("CPU",Installed(1));Set("SSD",Installed(4));
        Set("Cooler",Installed(5));Set("CoolerPro",Installed(5)&&config[5]);
        Set("GPU",gpu&&Installed(6));Set("GPUPro",gpu&&Installed(6)&&config[6]);
        Set("PSU",Installed(7));Set("Leads",Installed(8)&&gpu);
        for(int i=0;i<4;i++)Set("DIMM"+i,Installed(3)&&i<(client?w.RamCount:w.Personal.sticks));
        Set("GlassPanel",n==9&&w.Layout.Held!=(client?Item.ClientPC:Item.PersonalPC));

    }
    public void Arrange(Workshop owner,bool walking,bool bench,Texture2D wallpaper,bool personalDesk=false){
        root.gameObject.SetActive(!walking);
        if(ghost)ghost.gameObject.SetActive(false);
        var layout=owner?.Layout??defaults;
        var active=personalDesk?0:bench?layout.Bench(owner):-1;
        for(int i=0;i<objects.Length;i++){
            var obj=objects[i];
            bool show=i!=active&&(i!=1||owner!=null&&owner.job>=0);
            if(i>=8){
                var box=layout.boxes[i-8];
                show=box.packed;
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
        root.position=active<0?Vector3.up*.056f:layout.items[active].Position;
        testAtBench=true;
        intakeGlow.enabled=walking&&owner!=null&&owner.NeedsIntake;
        foreach(var led in leds)led.sharedMaterial=ledMaterials[0];
        if(owner==null)return;
        homeScreen.SetTexture("_BaseMap",wallpaper);
        homeScreen.SetTexture("_EmissionMap",wallpaper);
        personalDisplay.sharedMaterial=testScreen.sharedMaterial=screenOff;
        for(int pc=0;pc<2;pc++){
            towerLights[pc].SetColor("_EmissionColor",Color.black);
            var tower=(Item)pc;
            if(!layout.Present(tower,owner))continue;
            int desk=layout.At(tower).Table;
            if(desk==2)continue;
            var disk=pc==0?owner.Personal.disk:owner.os;
            // The personal desktop stays awake in the room between visits.
            bool awake=pc==0&&desk==0&&active!=pc;
            var powerState=disk.Indicator(false,awake);
            leds[active==pc?4:pc].sharedMaterial=ledMaterials[(int)powerState];
            if(powerState==PowerLed.Green)
                towerLights[pc].SetColor("_EmissionColor",VirtualOS.LightColor(disk.rgbMode,Time.time)*1.6f);
            var monitor=desk==0?Item.Display:Item.TestDisplay;
            if(!layout.On(monitor,desk,owner))monitor=desk==0?Item.TestDisplay:Item.Display;
            if(!layout.On(monitor,desk,owner))continue;
            var state=disk.Indicator(true,awake);
            leds[(int)monitor].sharedMaterial=ledMaterials[(int)state];
            if(state==PowerLed.Green)
                (monitor==Item.Display?personalDisplay:testScreen).sharedMaterial=pc==0?homeScreen:screenOn;
        }
        testAtBench=layout.On(Item.TestDisplay,1,owner);
        if(walking&&layout.Carrying){
            if(ghost)Object.Destroy(ghost.gameObject);
            ghostId=layout.Held;
            ghost=Object.Instantiate(objects[(int)ghostId].transform,room);
            ghost.name="Placement preview";
            Object.Destroy(ghost.GetComponent<Carryable>());
            var pane=ghost.Find("GlassPanel");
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
        var obj=objects[(int)hands.Held].transform;
        var s=Carryable.Size(hands.Held);
        float scale=Mathf.Min(.96f,1.34f/Mathf.Max(s.x,s.y,s.z));
        float right=Mathf.Min(2.34f,cam.aspect*2.08f-1.11f);
        var target=cam.transform.TransformPoint(new Vector3(right,-.69f-s.y*scale*.44f+bob,3.55f));
        float a=dt<=0?1:1-Mathf.Exp(-dt*17);
        obj.position=Vector3.Lerp(obj.position,target,a);
        var look=Quaternion.LookRotation(target-cam.transform.position,cam.transform.up);
        obj.rotation=Quaternion.Slerp(obj.rotation,look*Quaternion.Euler(-13,26,-4),a);
        obj.localScale=Vector3.one*(10*scale*Carryable.Scale(hands.Held));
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
