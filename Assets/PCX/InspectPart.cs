using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector3;

internal sealed partial class Rig
{
    Material soot;
    Transform backdrop;
    int sceneMask;
    static Transform Quad(string name,Transform parent,Material surface){
        var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        obj.transform.SetParent(parent,false);
        obj.GetComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var r=obj.GetComponent<Renderer>();
        r.sharedMaterial=surface;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return obj.transform;
    }
    void Damage(Transform item,Bounds bounds,int slot){
        if(!soot){
            soot=new Material(Resources.Load<Material>("Models/Workshop/Dust"));
            soot.SetTexture("_BaseMap",Resources.Load<Texture2D>("Textures/scorch"));
            soot.SetColor("_BaseColor",Color.white);
            soot.SetFloat("_Cull",2);
        }
        var mark=Quad("Прогар",item,soot);
        var size=bounds.size;
        float width=Mathf.Min(size.z*.89f,size.x*.74f);
        mark.localScale=new V(width,width,1);
        mark.localRotation=Quaternion.Euler(90,0,0);
        mark.localPosition=new V(size.x*(slot==6?-.255f:-.09f),size.y+.00045f,size.z*.035f);
    }
    public void Inspect(LoosePart part,Quaternion rotation){
        if(!backdrop){
            backdrop=Quad("Inspection background",cam.transform,Resources.Load<Material>("Models/Workshop/Ink"));
            backdrop.gameObject.layer=GripLayer;
            backdrop.GetComponent<Renderer>().receiveShadows=false;
            backdrop.localPosition=V.forward*16;
            backdrop.localScale=V.one*64;
        }
        if(!backdrop.gameObject.activeSelf||handsCamera.enabled){
            sceneMask=cam.cullingMask;
            handsCamera.enabled=false;
            cam.cullingMask=(1<<GripLayer)|(1<<5);
        }
        backdrop.gameObject.SetActive(true);
        grip.gameObject.SetActive(false);
        ghost.gameObject.SetActive(false);
        // Fit all eight corners, including foreshortening when rotated edge-on.
        float distance=0;
        float tan=Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
        for(int i=0;i<8;i++){
            var p=rotation*V.Scale(part.Size*.5f,new V((i&1)==0?1:-1,(i&2)==0?1:-1,(i&4)==0?1:-1));
            distance=Mathf.Max(distance,Mathf.Max(Mathf.Abs(p.y)/.68f,Mathf.Abs(p.x)/(.78f*cam.aspect))/tan-p.z);
        }
        distance=Mathf.Max(distance,part.Size.magnitude*.68f,.48f);
        var q=cam.transform.rotation*rotation;
        carried.SetPositionAndRotation(cam.transform.position+cam.transform.forward*distance-q*V.up*(part.Size.y*.5f),q);
        carried.localScale=V.one*10;
    }
}

public partial class PCGame
{
    bool inspecting;
    Quaternion partAngle;
    void InspectHud(){
        var part=game.Layout.Part(game.Layout.Held);
        var input=Panel(0,0,W,H,ink,0);
        input.raycastTarget=true;
        var swipe=input.gameObject.AddComponent<TouchArea>();
        swipe.onDelta=delta=>{
            partAngle=Quaternion.Euler(delta.y*.36f/S,-delta.x*.36f/S,0)*partAngle;
            rig.Inspect(part,partAngle);
        };
        Btn("Назад",L,Y+25,156,62,EndInspection);
        Txt(Workshop.Parts[part.slot],W/2-300,Y+21,600,68,31,white,2,TextAnchor.MiddleCenter);
        Icon(Symbol.Turn,W/2-175,H-Y-76,38,accentText);
        Txt("Проведите для вращения",W/2-122,H-Y-89,326,64,22,white,1);
        foreach(var ui in canvas.GetComponentsInChildren<Transform>(true))ui.gameObject.layer=5;
        rig.Inspect(part,partAngle);
    }
    void StartInspection(){
        if(!Hands.IsLoose(game.Layout.Held))return;
        inspecting=true;
        movement=velocity=Vector2.zero;
        partAngle=Quaternion.Euler(-71,12,-7);
        Draw();
    }
    void EndInspection(){
        inspecting=false;
        Draw();
    }
    Button recycle,sell;
    bool AtBin=>new Bounds(new V(-35.2f,-6.5f,-1.56f),new V(3.35f,4.6f,3.35f))
        .IntersectRay(new Ray(eye,cam.transform.forward),out float distance)&&distance<17;
    void PartActions(){
        var h=game.Layout;
        if(!Hands.IsLoose(h.Held))return;
        Btn("Осмотреть",L,Y+180,209,59,StartInspection);
        recycle=Btn("Выбросить",W/2-117,H-Y-111,234,67,()=>{
            if(AtBin&&h.Discard()){fx.Play("discard");Save();Draw();}
        },true);
        int price=h.OfferUsed(game);
        sell=Btn("Продать за "+Money(price),W/2-148,H-Y-111,296,67,()=>{
            if(validDrop&&candidate.Table==2&&h.SellHeld(game)){fx.Play("order_done");Save();Draw();}
        },true);
    }
}
