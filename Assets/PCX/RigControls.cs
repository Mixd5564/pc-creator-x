using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Rig
{
    // Mounts in mm, matching the Blender assembly. The last four attach the glass.
    static readonly V[] Mounts={
        new V(-182,126,54),new V(68,126,54),new V(-182,395,54),new V(68,395,54),
        new V(-17,205,34),new V(-183,145,-94),new V(-183,171,-94),
        new V(-209,39,-74),new V(-209,39,64),new V(-209,91,-74),new V(-209,91,64),
        new V(-201,25,-109),new V(201,25,-109),new V(-201,439,-109),new V(201,439,-109),
        new V(-115,238,-65),new V(-13,238,-65),new V(-115,338,-65),new V(-13,338,-65)
    };
    static readonly V[] Ports={
        new V(-74,55,-95),new V(65,296,34),new V(-56,75,-95),
        new V(-148,394,36),new V(-38,55,-95),new V(54,176,-74)
    };
    static readonly int[] Groups={0,0,0,0,4,6,6,7,7,7,7,9,9,9,9,5,5,5,5};
    readonly Transform[] screws=new Transform[Groups.Length],leads=new Transform[3];
    readonly SphereCollider[] targets=new SphereCollider[4];
    readonly Renderer[] glow=new Renderer[4];
    Transform latch;
    Material teal,green,red;
    int targetCount;
    bool slot,glassScrews,rearView;
    float savedAngle;
    static Quaternion ScrewRotation(int i)=>Groups[i]==7?Quaternion.Euler(0,90,0):Quaternion.identity;

    void BuildControls(){
        for(int i=0;i<screws.Length;i++)screws[i]=Load("screw",root,Mounts[i]);
        latch=Load("socket_latch",root,new V(-24,322,37));
        var cables=parts[8].GetChild(0);
        leads[0]=cables.Find("ATX");leads[1]=cables.Find("EPS");leads[2]=cables.Find("PCIe");
        Material Light(Color color){
            var m=new Material(rgb);
            m.SetColor("_EmissionColor",color*2);
            return m;
        }
        teal=Light(new Color(.01f,.85f,.95f));
        green=Light(new Color(.07f,1,.28f));
        red=Light(new Color(1,.02f,.01f));
        for(int i=0;i<targets.Length;i++){
            var hit=new GameObject("Assembly target").AddComponent<SphereCollider>();
            hit.transform.SetParent(root,false);
            hit.isTrigger=true;hit.radius=.45f;
            targets[i]=hit;
            var dot=Load("paste",hit.transform,V.zero);
            glow[i]=dot.GetComponentInChildren<Renderer>();
            glow[i].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            hit.gameObject.SetActive(false);
        }
    }
    public void Paste(float progress){
        parts[2].gameObject.SetActive(progress>0);
        float radius=2.45f*Mathf.Sqrt(progress);
        parts[2].GetChild(0).localScale=new V(radius,radius,1)*10;
        if(targetCount>0)glow[0].enabled=progress==0;
    }
    V driveScrew=Mounts[4];
    V Fastener(int index)=>index==4?driveScrew:Mounts[index];
    public void Controls(Workshop w,bool interactive,bool pending,bool error,int upgradeSlot){
        var drive=w?.Catalog==true?(w.pick?.Index==4?w.pick:w.Selected(4)):null;
        bool sata=drive!=null&&!drive.m2;
        drivePoint=sata?new V(1.37f,2.2f,-.55f):Slots[4];
        driveScrew=!sata?Mounts[4]:drive.modelKey=="drive_hdd"?new V(181,252,-52):new V(176,244,-42);
        if(sata){drivePoint+=DriveMount(drive)*.01f;driveScrew+=DriveMount(drive);}
        foreach(var hit in targets)hit.gameObject.SetActive(false);
        targetCount=0;
        bool glassView=interactive&&w!=null&&w.Screwing&&w.fastenerPart==Workshop.Glass;
        if(glassView!=glassScrews&&preset==0){
            angle=glassView?0:13;
            elapsed=1;
        }
        glassScrews=glassView;
        bool rear=interactive&&w!=null&&w.Screwing&&w.fastenerPart==7;
        if(rear&&!rearView){savedAngle=angle;Adjust(0,1);angle=-55;}
        if(!rear&&rearView&&interactive)angle=savedAngle;
        rearView=rear;
        bool hardware=w!=null&&(w.Hardware||w.Cleaning||w.Repair);
        bool real=hardware&&w.Real;
        if(hardware)glass.SetActive(w.GlassOn);
        glass.transform.localPosition=V.zero;
        bool Visible(int part)=>parts[part].gameObject.activeSelf||(upgrades[part]&&upgrades[part].gameObject.activeSelf);
        latch.gameObject.SetActive(Visible(0));
        latch.localRotation=Quaternion.Euler(hardware&&w.LatchOpen?95:0,0,0);
        for(int i=0;i<screws.Length;i++){
            int group=Groups[i];
            if(group==5&&(!real||!w.Repair)){screws[i].gameObject.SetActive(false);continue;}
            bool fitted=group==Workshop.Glass?glass.activeSelf:Visible(group);
            if(real&&w.Screwing&&group==w.fastenerPart)
                fitted=w.Loosening!=((w.screwMask&(1<<(i-System.Array.IndexOf(Groups,group))))!=0);
            screws[i].gameObject.SetActive(fitted);
            screws[i].localPosition=Fastener(i)*.01f;
            screws[i].localRotation=ScrewRotation(i);
        }
        bool wiring=real&&w.Wiring;
        if(wiring||w?.job==4)parts[8].gameObject.SetActive(true);
        for(int i=0;i<3;i++)
            leads[i].gameObject.SetActive(wiring?i<w.wire||(i==w.wire&&w.action==AssemblyAction.Disconnect):
                w?.job!=4||i<2||w.originalGpu||w.step>0&&w.action!=AssemblyAction.Tighten);
        if(w!=null&&w.Working&&!wiring&&(w.RepairPart==6||w.RepairPart==7)&&w.Real&&
            (w.Screwing&&w.fastenerPart!=Workshop.Glass||w.action==AssemblyAction.Detach||w.action==AssemblyAction.Replace)){
            for(int i=w.RepairPart==6?2:0;i<3;i++)leads[i].gameObject.SetActive(false);
        }
        float size=hardware&&(w.job==0&&w.step>=3||w.Repair)?w.paste:.78f;
        Paste(Visible(2)?size:0);
        if(!interactive||!hardware||!pending&&(w.Ready||!w.Manual&&!w.Repair))return;
        slot=pending||w.action==AssemblyAction.Paste;
        if(w.Repair&&!w.Working){
            if(w.Hint)Point(0,RepairPoint(w.Suspect));
            else if(w.Broken&&!w.Detective)Point(0,RepairPoint(w.repairIndex));
            UpdateLights();return;
        }
        void Point(int i,V p){
            targetCount=Mathf.Max(targetCount,i+1);
            targets[i].transform.localPosition=p;
            targets[i].gameObject.SetActive(true);
            glow[i].enabled=true;
            glow[i].sharedMaterial=error?red:slot?green:teal;
        }
        if(w.Screwing){
            int start=System.Array.IndexOf(Groups,w.fastenerPart);
            for(int i=0;i<w.ScrewCount;i++)
                if((w.screwMask&(1<<i))==0)Point(i,Fastener(start+i)*.01f);
        }else if(wiring){
            int port=2*w.wire+(w.portSelected?1:0);
            Point(0,Ports[port]*.01f+(port==5?leads[2].localPosition*10:V.zero));
        }
        else if(slot)Point(0,SlotPoint(w.localPC?upgradeSlot:w.Repair?2:w.Part));
        else if(w.Repair&&(w.action==AssemblyAction.Detach||w.action==AssemblyAction.Replace||
            w.action==AssemblyAction.UnlockRam||w.action==AssemblyAction.LockRam))
            Point(0,RepairPoint(w.repairIndex)+(w.action==AssemblyAction.UnlockRam||w.action==AssemblyAction.LockRam?V.up*.74f:V.zero));
        else if(w.action==AssemblyAction.InstallGlass||w.action==AssemblyAction.RemoveGlass)
            Point(0,new V(1.65f,2.4f,-1.1f));
        else if(w.action!=AssemblyAction.Select)Point(0,latch.localPosition);
        UpdateLights();
    }
    // Keep low power connectors and the top fasteners clear of the HUD at maximum zoom.
    void FrameControls(){
        if(targetCount==0)return;
        float lower=float.NegativeInfinity,upper=float.PositiveInfinity;
        float tan=Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
        for(int i=0;i<targetCount;i++){
            if(!targets[i].gameObject.activeSelf)continue;
            var p=cam.transform.InverseTransformPoint(targets[i].transform.position);
            float middle=p.z*tan*(1-2*viewCenter);
            float margin=p.z*tan*(viewSpan-.10f);
            p.y-=middle;
            lower=Mathf.Max(lower,p.y-margin);
            upper=Mathf.Min(upper,p.y+margin);
        }
        cam.transform.position+=cam.transform.up*(lower>upper?(lower+upper)*.5f:Mathf.Clamp(0,lower,upper));
    }
    V RepairPoint(int index)=>index switch {
        0=>Slots[7],1=>new V(.15f,2.96f,.02f),2=>new V(.47f,2.96f,.02f),3=>Slots[6],5=>drivePoint,6=>Slots[0],_=>Slots[5]
    };
    void UpdateLights(){
        for(int i=0;i<targetCount;i++){
            if(!targets[i].gameObject.activeSelf)continue;
            // Keep the indicator on the viewing ray, ahead of any occluding hardware.
            var dot=glow[i].transform;
            dot.position=V.Lerp(targets[i].transform.position,cam.transform.position,.21f);
            dot.rotation=cam.transform.rotation;
            dot.localScale=V.one*(slot?14:10)*(1+.065f*Mathf.Sin(Time.unscaledTime*4));
        }
    }
    public int Hit(Vector2 pos){
        int best=-1;
        float distance=float.MaxValue;
        for(int i=0;i<targetCount;i++){
            var hit=targets[i];
            if(!hit.gameObject.activeSelf)continue;
            Vector2 point=cam.WorldToScreenPoint(hit.transform.position);
            float d=Vector2.Distance(pos,point);
            float radius=Vector2.Distance(point,cam.WorldToScreenPoint(hit.transform.position+cam.transform.right*hit.radius));
            if(d<=Mathf.Max(radius,cam.pixelHeight*.053f)&&d<distance){best=i;distance=d;}
        }
        return best;
    }
    public IEnumerator Animate(Workshop w,int index){
        if(!w.Screwing&&w.action!=AssemblyAction.RemoveGlass&&w.action!=AssemblyAction.InstallGlass&&
           w.action!=AssemblyAction.OpenLatch&&w.action!=AssemblyAction.ReleaseCpu&&w.action!=AssemblyAction.CloseLatch)yield break;
        targets[index].gameObject.SetActive(false);
        manualPanel=w.action==AssemblyAction.RemoveGlass||w.action==AssemblyAction.InstallGlass;
        float speed=manualPanel?2.35f:w.Screwing?2.85f*w.ScrewSpeed:4;
        for(float t=0;;t+=Time.unscaledDeltaTime*speed){
            float f=Mathf.SmoothStep(0,1,t);
            if(w.Screwing){
                int n=System.Array.IndexOf(Groups,w.fastenerPart)+index;
                var screw=screws[n];
                screw.gameObject.SetActive(true);
                float travel=w.Loosening?f:1-f;
                screw.localRotation=ScrewRotation(n)*Quaternion.Euler(0,0,travel*720);
                screw.localPosition=Fastener(n)*.01f-ScrewRotation(n)*V.forward*(travel*.23f);
                DriverAt(screw);
            }else if(w.action==AssemblyAction.RemoveGlass||w.action==AssemblyAction.InstallGlass){
                panelTravel=w.action==AssemblyAction.RemoveGlass?f:1-f;
                ParkPanel(panelTravel);
            }else latch.localRotation=Quaternion.Euler(95*(w.action==AssemblyAction.CloseLatch?1-f:f),0,0);
            if(t>=1)break;
            yield return null;
        }
        manualPanel=false;
        if(driver)driver.gameObject.SetActive(false);
    }
}

internal sealed partial class Rig
{
    Transform driver;
    float panelTravel;
    bool panelOpen,manualPanel;
    public void PanelState(bool open){
        panelOpen=open;
        if(!benchView||Application.isBatchMode)panelTravel=open?1:0;
        if(!benchView){
            glass.transform.localRotation=Quaternion.identity;
            glass.transform.localPosition=V.zero;
        }
    }
    void ParkPanel(float t){
        glass.SetActive(true);
        var pane=glass.transform;
        PositionPanel(pane,root,t);
    }
    static void PositionPanel(Transform pane,Transform support,float t){
        var center=new V(0,2.32f,-1.07f);
        float side=support.position.x< -1?1:-1;
        V stand=new V(Mathf.Clamp(support.position.x+side*4.68f,-4.4f,4.4f),2.16f,2.62f);
        var q=Quaternion.Slerp(support.rotation,Quaternion.Euler(10,-side*12,0),t);
        V arc=new V(0,.6f,-2.16f)*Mathf.Sin(t*Mathf.PI);
        var at=V.Lerp(support.position+support.rotation*center,stand,t)+arc;
        pane.SetPositionAndRotation(at-q*center,q);
    }
    void UpdatePanel(){
        if(!benchView||manualPanel)return;
        panelTravel=Mathf.MoveTowards(panelTravel,panelOpen?1:0,Time.unscaledDeltaTime*2.35f);
        ParkPanel(Mathf.SmoothStep(0,1,panelTravel));
    }
    void DriverAt(Transform screw){
        if(!driver){
            driver=Object.Instantiate(Resources.Load<GameObject>("Models/Workshop/driver"),room,false).transform;
            Garage.NoCast(driver);
            driver.localScale=new V(8,14,8);
        }
        driver.gameObject.SetActive(true);
        // The FBX origin is the bit. Local +Y runs from the bit to the handle.
        driver.SetPositionAndRotation(screw.position,screw.rotation*Quaternion.Euler(-90,0,0));
    }
}
