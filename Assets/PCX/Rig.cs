using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

internal sealed partial class Rig
{
    readonly Transform root=new GameObject("PC • Orion").transform;
    readonly Transform[] parts=new Transform[9];
    readonly Transform[] upgrades=new Transform[9];
    readonly List<(Transform rotor,V axis)> fans=new List<(Transform,V)>();
    readonly Material rgb=new Material(Resources.Load<Material>("Models/PC/RGB"));
    readonly GameObject glass;
    readonly Transform usb,room;
    readonly V usbRest;
    bool overview;
    readonly Renderer testScreen;
    readonly Material screenOff,screenOn;
    readonly Material material=new Material(Resources.Load<Shader>("Workshop"));
    float power=1;
    public static readonly V[] Slots={
        new V(-.57f,2.61f,.54f),new V(-.64f,2.88f,.4f),new V(-.64f,2.88f,.34f),
        new V(.31f,2.96f,.15f),new V(-.68f,2.05f,.36f),new V(-.64f,2.88f,-.53f),
        new V(-.2f,1.52f,-.94f),new V(-1,.65f,-.89f),new V(.53f,1.6f,-.99f)
    };
    public V Target(int index,bool clean) => root.TransformPoint(clean?Dirt[index]:Slots[index]);
    readonly Camera cam;
    public float angle=33, zoom=1;
    public bool benchView,shelf;
    public float viewCenter=.5f,viewSpan=.75f;
    float startYaw,startZoom,startFocus,endYaw,endZoom,endFocus,elapsed=1,focus;
    public int preset=-1;
    public void ResetCamera(bool bench){
        angle=bench?13:44;zoom=1;focus=0;elapsed=1;preset=bench?0:-1;
    }
    public void QuickView(int id){
        startYaw=angle;startZoom=zoom;startFocus=focus;
        endYaw=id==1?-67:id==2?5:13;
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
    }
    public bool running;
    RGBMode lighting;
    public Rig(Camera camera){
        cam=camera;
        cam.fieldOfView=29;
        cam.nearClipPlane=.1f;
        cam.farClipPlane=90;
        room=Garage.Build().transform;
        usb=room.Find("usb_drive");
        usbRest=usb.localPosition;
        testScreen=room.Find("workbench/TestScreen").GetComponent<Renderer>();
        screenOff=testScreen.sharedMaterial;
        screenOn=new Material(Resources.Load<Material>("Models/Workshop/TestDisplay"));
        root.position=V.up*.056f;
        glass=Load("case_mid",root,V.zero).Find("GlassPanel").gameObject;
        Module(0,new V(-57,261,60));
        Module(1,new V(-64,288,44));
        Module(2,new V(-64,288,34));
        Module(3,new V(15,296,40));
        Module(4,new V(-122,205,42));
        Module(5,new V(-64,288,32));
        Module(6,new V(-94,165,38));
        Module(7,new V(-193,31,-5));
        Module(8,V.zero);
        BuildControls();
        BuildDust();
    }
    Transform Load(string name,Transform parent,V mount){
        var model=Object.Instantiate(Resources.Load<GameObject>("Models/PC/"+name),parent,false).transform;
        // Mounts use millimetres, meshes use metres, the workshop uses decimetres.
        model.localPosition=mount*.01f;
        model.localScale*=10;
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>()){
            var t=r.transform;
            if(t.name.StartsWith("FanBlade")){
                V axis=name==PartCatalog.Get(6).modelKey||name==PartCatalog.Get(6,true).modelKey?V.up:V.right;
                fans.Add((t,axis));
            }
            var slots=r.sharedMaterials;
            for(int i=0;i<slots.Length;i++)if(slots[i].name=="RGB")slots[i]=rgb;
            r.sharedMaterials=slots;
        }
        return model;
    }
    void Module(int index,V mount){
        Transform Group(string id){
            var group=new GameObject(id).transform;
            group.SetParent(root,false);
            Load(id,group,mount);
            if(index==3)Load(id,group,mount+V.right*32);
            return group;
        }
        var basic=PartCatalog.Get(index);
        var high=PartCatalog.Get(index,true);
        parts[index]=Group(basic.modelKey);
        if(high.modelKey!=basic.modelKey)upgrades[index]=Group(high.modelKey);
    }
    // Test in mesh space so the rotating chassis does not enlarge the hit boxes.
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
                if(mesh.sharedMesh.bounds.IntersectRay(local,out float d)&&d/dir.magnitude<nearest){
                    hit=i;nearest=d/dir.magnitude;
                }
            }
        }
        return hit;
    }
    public bool OnScreen(Vector2 point)=>testScreen.bounds.IntersectRay(cam.ScreenPointToRay(point));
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
        testScreen.sharedMaterial=os!=null&&os.Powered?screenOn:screenOff;
    }
    public void EnterGarage(bool walk){
        cam.fieldOfView=walk?61:29;
    }
    public void Show(int count,bool gpuRemoved=false,bool[] choice=null){
        glass.SetActive(count==9&&!gpuRemoved);
        for(int i=0;i<9;i++){
            bool installed=i<count&&!(gpuRemoved&&(i==6||i==8));
            bool pro=upgrades[i]&&(choice==null||choice[i]);
            parts[i].gameObject.SetActive(installed&&!pro);
            if(upgrades[i])upgrades[i].gameObject.SetActive(installed&&pro);
        }
        DisplayDust(null);
    }
    public void Tick(float center,bool menu,bool walk=false){
        power=Mathf.MoveTowards(power,running?1:0,Time.deltaTime*3);
        material.SetFloat("_Power",power);
        rgb.SetColor("_EmissionColor",VirtualOS.LightColor(lighting,Time.time)*(running?power*3:0));
        if(power>0)foreach(var f in fans)if(f.rotor.gameObject.activeInHierarchy)
            f.rotor.Rotate(f.axis,Time.deltaTime*power*320);
        root.localRotation=Quaternion.Euler(0,walk?26:angle+(menu?Mathf.Sin(Time.time*.31f)*4:0),0);
        if(dusty)Shader.SetGlobalMatrix("_PCXWorldToCase",root.worldToLocalMatrix);
        if(walk)return;
        float h=(menu?6.48f:6.89f)*Mathf.Max(1,1.76f/cam.aspect)/zoom;
        if(benchView){
            h=(shelf?7.77f:6.58f)*Mathf.Max(1,1.76f/cam.aspect)/zoom;
            if(glassScrews)h=Mathf.Max(h,7.3f);
            if(overview)h*=1.13f;
        }
        cam.transform.rotation=Quaternion.Euler(menu?10:7,0,0);
        V anchor=V.up*2.31f;
        if(benchView){
            anchor+=new V(-.26f,.62f,0)*focus;
            if(overview)anchor.x-=1.95f*(1-focus);
            anchor+=cam.transform.up*((viewCenter-.5f)*h);
        }
        cam.transform.position=anchor-cam.transform.forward*(h*.5f/Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f))+V.right*(.5f-center)*h*cam.aspect;
        FrameControls();
        UpdateLights();
    }
}
