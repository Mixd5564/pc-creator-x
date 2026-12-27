using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

internal sealed partial class Rig
{
    readonly Transform root=new GameObject("PC • Orion").transform;
    readonly Transform[] parts=new Transform[9];
    readonly Transform[] upgrades=new Transform[9];
    readonly List<(Transform rotor,V axis)> fans=new List<(Transform,V)>();
    readonly Material braid=new Material(Resources.Load<Material>("Models/PC/Carbon"));
    static readonly Color32[] sleeveColors={new(25,28,36,255),new(245,245,242,255),new(236,39,47,255),new(12,224,205,255)};
    readonly Material rgb=new Material(Resources.Load<Material>("Models/PC/RGB"));
    GameObject glass;
    readonly Light fanLight;
    readonly Transform usb,room;
    public readonly LightSwitch[] switches;
    readonly Transform[] distant;
    readonly V usbRest;
    bool overview;
    readonly Renderer[] leds=new Renderer[6];
    readonly Renderer intakeGlow;
    readonly Material[] ledMaterials=new Material[3];
    readonly Material screenOff,screenOn;
    readonly Material material=new Material(Resources.Load<Shader>("Workshop"));
    float power=1;
    public static readonly V[] Slots={
        new V(-.57f,2.61f,.54f),new V(-.64f,2.88f,.4f),new V(-.64f,2.88f,.34f),
        new V(.31f,2.96f,.15f),new V(-.68f,2.05f,.36f),new V(-.64f,2.88f,-.53f),
        new V(-.2f,1.52f,-.94f),new V(-1,.65f,-.89f),new V(.53f,1.6f,-.99f)
    };
    V drivePoint=Slots[4];
    V SlotPoint(int index)=>index==4?drivePoint:Slots[index];
    public V Target(int index,bool clean) => root.TransformPoint(clean?Dirt[index]:SlotPoint(index));
    readonly Camera cam;
    public float angle=33, zoom=1;
    public bool benchView,shelf;
    public float viewCenter=.5f,viewSpan=.75f;
    V focalOffset=new V(-.26f,.62f,0),fromOffset,toOffset;
    public void FocusSlot(int index){
        QuickView(2);
        toOffset=SlotPoint(index)-V.up*2.31f;
        toOffset.z=0;
        endZoom=1.48f;
        preset=-1;
    }
    float startYaw,startZoom,startFocus,endYaw,endZoom,endFocus,elapsed=1,focus;
    public int preset=-1;
    public void ResetCamera(bool bench){
        angle=bench?13:44;zoom=1;focus=0;elapsed=1;preset=bench?0:-1;
    }
    public void QuickView(int id){
        fromOffset=focalOffset;toOffset=new V(-.26f,.62f,0);
        startYaw=angle;startZoom=zoom;startFocus=focus;
        endYaw=id==1?-67:id==2?5:glassScrews?0:13;
        endZoom=id==2?1.54f:1;
        endFocus=id==2?1:0;
        preset=id;elapsed=0;
    }
    public void Adjust(float rotation,float scale){
        elapsed=1;preset=-1;
        angle=Mathf.Clamp(angle+rotation,-74,74);
        zoom=Mathf.Clamp(zoom*scale,.82f,1.67f);
        focus=Mathf.Clamp01((zoom-1)/.54f);
    }
    public void MoveCamera(float delta){
        if(elapsed>=1)return;
        elapsed=Mathf.Min(1,elapsed+delta/.29f);
        float t=Mathf.SmoothStep(0,1,elapsed);
        angle=Mathf.Lerp(startYaw,endYaw,t);
        zoom=Mathf.Lerp(startZoom,endZoom,t);
        focus=Mathf.Lerp(startFocus,endFocus,t);
        focalOffset=V.Lerp(fromOffset,toOffset,t);
    }
    public bool running;
    RGBMode lighting;
    public readonly LivingProps living;
    public Rig(Camera camera){
        cam=camera;
        cam.fieldOfView=29;
        cam.nearClipPlane=.1f;
        cam.farClipPlane=110;
        room=Garage.Build(!Application.isBatchMode).transform;
        living=room.GetComponentInChildren<LivingProps>();
        switches=room.GetComponentsInChildren<LightSwitch>();
        distant=new[]{room.Find("living"),room.Find("television"),room.Find("shelf_parts")};
        for(int i=0;i<3;i++)rims[i]=Garage.CreateRim(room,i);
        InitHands();
        usb=room.Find("usb_drive");
        usbRest=usb.localPosition;
        screenOff=Resources.Load<Material>("Models/Workshop/Ink");
        screenOn=new Material(Resources.Load<Material>("Models/Workshop/TestDisplay"));
        root.position=V.up*.056f;
        var chassis=shell=variants["case_mid"]=Load("case_mid",root,V.zero);
        glass=chassis.Find("GlassPanel").gameObject;
        fanLight=new GameObject("Intake RGB",typeof(Light)).GetComponent<Light>();
        fanLight.transform.SetParent(root,false);
        fanLight.transform.localPosition=new V(1.42f,2.72f,-.58f);
        fanLight.type=LightType.Point;
        fanLight.shadows=LightShadows.None;
        fanLight.range=3.65f;
        intakeGlow=Garage.IntakeGlow(room);
        InitIndicators(chassis);
        Module(0,new V(-57,261,60));
        Module(1,new V(-64,288,44));
        Module(2,new V(-64,288,34));
        Module(3,new V(15,296,40));
        Module(4,new V(-122,205,42));
        Module(5,new V(-64,288,32));
        Module(6,new V(-94,165,38));
        Module(7,new V(-193,31,-5));
        Module(8,V.zero);
        BuildControls();BuildRearPanel();
        BuildDust();
    }
    void InitIndicators(Transform chassis){
        var colors=new[]{Color.black,new Color(1.7f,.19f,.002f),new Color(.012f,1.8f,.08f)};
        for(int i=0;i<colors.Length;i++){
            var mat=ledMaterials[i]=new Material(Resources.Load<Material>("Models/PC/RGB"));
            mat.SetColor("_BaseColor",new Color(.025f,.03f,.035f));
            mat.SetColor("_EmissionColor",colors[i]);
        }
        for(int i=0;i<leds.Length;i++){
            var mesh=new Metal();
            if(i==2||i==5)mesh.Box(.298f,.133f,-.029f,.026f,.006f,.003f,0xffffff);
            else if(i==3)mesh.Box(.131f,.101f,-.031f,.016f,.005f,.002f,0xffffff);
            else{
                mesh.origin=new V(.174f,.451f,-.060f);
                mesh.rotation=Quaternion.Euler(90,0,0);
                mesh.Ring(V.zero,.0096f,.005f,.003f,0xffffff,count:12);
            }
            var parent=i==4?chassis:objects[i==5?(int)Item.ProDisplay:i].transform;
            leds[i]=mesh.Bake("Power LED",parent,ledMaterials[0]).GetComponent<Renderer>();
            leds[i].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    Transform Load(string name,Transform parent,V mount){
        var model=Object.Instantiate(Resources.Load<GameObject>("Models/PC/"+name),parent,false).transform;
        // Mounts use millimetres, meshes use metres, the workshop uses decimetres.
        model.localPosition=mount*.01f;
        model.localScale*=10;
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>()){
            var t=r.transform;
            if(t.name.StartsWith("FanBlade")){
                V axis=name.StartsWith("gpu_")||name.StartsWith("aio_")?V.up:name=="air_box"||t.name.Contains("_Side")?V.forward:V.right;
                fans.Add((t,axis));
            }
            var slots=r.sharedMaterials;
            for(int i=0;i<slots.Length;i++){
                if(slots[i].name=="RGB")slots[i]=rgb;
                else if(name=="cables"&&slots[i].name=="Carbon")slots[i]=braid;
            }
            r.sharedMaterials=slots;
        }
        return model;
    }
    void Module(int index,V mount){
        Transform Group(string id){
            var group=new GameObject(id).transform;
            group.SetParent(root,false);
            Load(id,group,mount);
            // Populate A2 and B2 first, then A1 and B1.
            if(index==3)foreach(int offset in new[]{32,-16,16})Load(id,group,mount+V.right*offset);
            if(index==7){
                var sticker=GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(sticker.GetComponent<Collider>());
                sticker.name="PSU label";
                sticker.transform.SetParent(group,false);
                sticker.transform.localPosition=(mount+new V(63,35,-86))*.01f;
                sticker.transform.localScale=new V(.67f,.42f,1);
                sticker.GetComponent<Renderer>().sharedMaterial=Resources.Load<Material>("Models/Workshop/PSULabel");
            }
            return group;
        }
        var basic=PartCatalog.Get(index);
        var high=PartCatalog.Get(index,true);
        mounts[index]=mount;
        originalModels[index]=parts[index]=Group(basic.modelKey);
        if(high.modelKey!=basic.modelKey)upgrades[index]=Group(high.modelKey);
    }
    // Test in mesh space so the rotating chassis does not enlarge the hit boxes.
    public int InspectedStick {get;private set;}
    public int Inspect(Vector2 position){
        var ray=cam.ScreenPointToRay(position);
        int hit=-1;
        float nearest=float.MaxValue;
        for(int i=0;i<parts.Length;i++){
            var active=parts[i].gameObject.activeSelf?parts[i]:upgrades[i];
            if(!active||!active.gameObject.activeSelf)continue;
            foreach(var mesh in active.GetComponentsInChildren<MeshFilter>()){
                var m=mesh.transform.worldToLocalMatrix;
                var dir=m.MultiplyVector(ray.direction);
                var local=new Ray(m.MultiplyPoint3x4(ray.origin),dir);
                var bounds=mesh.sharedMesh.bounds;
                if(i==3||i==4)bounds.Expand(.018f);
                if(bounds.IntersectRay(local,out float d)&&d/dir.magnitude<nearest){
                    hit=i;nearest=d/dir.magnitude;
                    if(i==3)InspectedStick=mesh.transform.IsChildOf(active.GetChild(1))?1:0;
                }
            }
        }
        return hit;
    }
    public bool OnScreen(Vector2 point)=>activeDisplay&&activeDisplay.bounds.IntersectRay(cam.ScreenPointToRay(point));
    public void Monitor(VirtualOS os,bool showBench,Texture2D wallpaper){
        if(wallpaper&&screenOn.GetTexture("_BaseMap")!=wallpaper){
            screenOn.SetTexture("_BaseMap",wallpaper);
            screenOn.SetTexture("_EmissionMap",wallpaper);
        }
        overview=showBench;
        lighting=os?.rgbMode??RGBMode.Cyan;
        bool inserted=os!=null&&os.usb;
        usb.SetParent(inserted?root:room,false);
        usb.localPosition=inserted?new V(1.74f,4.50f,-.21f):usbRest;
        usb.localRotation=inserted?Quaternion.identity:Quaternion.Euler(90,0,0);
    }
    readonly Renderer[] rims=new Renderer[3];
    readonly float[] intensity=new float[3];
    public void Highlight(int target,float dt){
        for(int i=0;i<3;i++){
            float goal=i==target?1:0;
            if(intensity[i]==goal)continue;
            intensity[i]=dt==0?goal:Mathf.MoveTowards(intensity[i],goal,dt*4);
            rims[i].enabled=intensity[i]>0;
            rims[i].sharedMaterial.SetColor("_EmissionColor",new Color(.14f,1.6f,2.4f)*intensity[i]);
        }
    }
    public void EnterGarage(bool walk){
        // The close inspection camera uses the detailed PC in place of the walking model.
        foreach(var prop in distant)prop.gameObject.SetActive(walk);
        if(!walk)Highlight(-1,0);
        cam.fieldOfView=walk?61:29;
    }
    public void Show(int count,bool gpuRemoved=false,bool[] choice=null,Workshop build=null){
        ConfigureModels(build);
        var sleeve=sleeveColors[build?.cableColor??0];
        braid.SetColor("_BaseColor",sleeve);
        var atx=leads[0].GetComponent<Renderer>();
        var mats=atx.sharedMaterials;
        for(int i=0;i<mats.Length;i++){
            if(build?.Case?.modelKey=="case_office")Matte(atx,i,mats[i]==braid?(Color)sleeve:new Color(.15f,.18f,.21f));
            else atx.SetPropertyBlock(null,i);
        }
        for(int i=0;i<4;i++){
            bool active=i<(build?.RamCount??2)&&!(build!=null&&build.Working&&build.removed&&build.repairIndex==1+i&&i<2);
            parts[3].GetChild(i).gameObject.SetActive(active);
            upgrades[3].GetChild(i).gameObject.SetActive(active);
        }
        glass.SetActive(count==9&&!gpuRemoved);
        for(int i=0;i<9;i++){
            bool installed=i<count&&!(gpuRemoved&&(i==6||i==8));
            if(build!=null){
                int removed=build.localPC?build.Personal.missing:build.missing;
                if((removed&(1<<i))!=0||i==2&&(removed&2)!=0)installed=false;
            }
            if(build!=null&&build.Working&&build.removed&&build.RepairPart!=3&&
                (i==build.RepairPart||i==2&&build.RepairPart==5&&build.paste==0))installed=false;
            bool pro=build?.Catalog!=true&&upgrades[i]&&(choice==null||choice[i]);
            parts[i].gameObject.SetActive(installed&&!pro);
            if(upgrades[i])upgrades[i].gameObject.SetActive(installed&&pro);
        }
        DisplayDust(null);
    }
    public void Tick(float center,bool menu,bool walk=false){
        power=running?Mathf.MoveTowards(power,1,Time.deltaTime*3):0;
        material.SetFloat("_Power",power);
        var tint=VirtualOS.LightColor(lighting,Time.time);
        rgb.SetColor("_EmissionColor",tint*(power*3));
        fanLight.enabled=!walk&&!shell.name.StartsWith("case_office")&&power>0&&tint.maxColorComponent>0;
        fanLight.color=tint;
        fanLight.intensity=power*2.35f;
        if(power>0)foreach(var f in fans)if(f.rotor.gameObject.activeInHierarchy)
            f.rotor.Rotate(f.axis,Time.deltaTime*power*320);
        root.localRotation=Quaternion.Euler(0,walk?26:angle+(menu?Mathf.Sin(Time.time*.31f)*4:0),0);
        if(dusty)Shader.SetGlobalMatrix("_PCXWorldToCase",root.worldToLocalMatrix);
        if(walk){BlinkMail(Time.time);return;}
        UpdatePanel();
        float h=(menu?6.48f:6.89f)*Mathf.Max(1,1.76f/cam.aspect)/zoom;
        if(benchView){
            h=(shelf?7.77f:6.58f)*Mathf.Max(1,1.76f/cam.aspect)/zoom;
            // Leave room for the handle projecting towards the camera at all four corners.
            if(glassScrews)h=Mathf.Max(h,8.85f);
            if(rearPanel)h=8.35f;
            if(overview&&!rearPanel)h*=1.13f;
        }
        cam.transform.rotation=Quaternion.Euler(menu?10:glassScrews?0:7,0,0);
        V anchor=V.up*2.31f+new V(root.position.x,0,root.position.z);
        if(benchView){
            anchor+=root.TransformVector(focalOffset)*focus;
            if(overview&&!rearPanel)anchor.x-=1.95f*(1-focus);
            anchor+=cam.transform.up*((viewCenter-.5f)*h);
        }
        cam.transform.position=anchor-cam.transform.forward*(h*.5f/Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f))+V.right*(.5f-center)*h*cam.aspect;
        FrameControls();
        UpdateLights();
        UpdateCords();
        FramePart();
    }
}
