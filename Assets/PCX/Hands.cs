using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[Serializable]
public sealed partial class Hands
{
    static readonly Placement[] initial={
        new(-9.72f,.28f),new(14,-.38f),new(-16.72f,1.51f),default,
        new(-16.5f,-1.62f),default,new(-13.35f,-1.62f),default
    };
    public Placement[] items=(Placement[])initial.Clone();
    public static Placement DeskGuide(int port)=>initial[port*2];
    public void Restore(Workshop w){
        EnsureStorage();
        // Move only the unchanged 0.5.0 desk pair if the extra plug clearance is free.
        if(items[0].Equals(new Placement(-9.85f,.54f))&&items[2].Equals(new Placement(-16.13f,1.13f))&&
           Valid(Item.PersonalPC,initial[0],w)&&Valid(Item.Display,initial[2],w)){
            items[0]=initial[0];items[2]=initial[2];
        }
        SyncPorts(w,true);
    }
    // The eight original placement indices and all sixteen parcel IDs stay stable in JSON.
    public Placement[] pro=new Placement[3];
    public int purchases;
    public static readonly Item[] Catalog={Item.TestDisplay,Item.TestKeyboard,Item.TestMouse,
        Item.ProDisplay,Item.ProKeyboard,Item.ProMouse};
    public static readonly int[] Prices={85,25,18,260,115,75};
    public bool Owned(Item id){
        if(IsLoose(id))return loose[Index(id)].exists;
        if(id>=Item.Copies){
            int index=(int)id-(int)Item.Copies;
            return index/6<additional[index%6];
        }
        int sku=Array.IndexOf(Catalog,id);
        return sku<0||(purchases&(1<<sku))!=0;
    }
    void Store(Item id,Placement p){
        if(id>=Item.Copies)copies[(int)id-(int)Item.Copies]=p;
        else if(IsLoose(id))loose[Index(id)].position=p;
        else if(IsBox(id))boxes[(int)id-8].position=p;
        else if(id>=Item.ProDisplay)pro[(int)id-(int)Item.ProDisplay]=p;
        else items[(int)id]=p;
    }
    public bool Buy(Workshop w,int sku){
        if(sku<0||sku>=Catalog.Length||Carrying)return false;
        int cost=w.sandbox?0:Prices[sku];
        var id=Catalog[sku];
        if(w.balance<cost)return false;
        if(Owned(id))id=(Item)((int)Item.Copies+6*additional[sku]+sku);
        var size=Carryable.Size(id);
        for(float z=3.45f-size.z/2;z>=-3.4f+size.z/2;z-=.25f)
            for(float x=7.48f+size.x/2;x<=20.6f-size.x/2;x+=.25f){
                var p=new Placement(x,z);
                if(!Valid(id,p,w))continue;
                if(id>=Item.Copies){
                    additional[sku]++;
                    if((int)id>=Count)Array.Resize(ref copies,copies.Length+6);
                }
                Store(id,p);
                purchases|=1<<sku;
                w.balance-=cost;
                return true;
            }
        return false;
    }
    [NonSerialized] int held;
    [NonSerialized] public int rotation;
    public bool Carrying=>held!=0;
    public Item Held=>(Item)(held-1);
    public Placement At(Item id)=>id>=Item.Copies?copies[(int)id-(int)Item.Copies]:
        IsLoose(id)?Part(id).position:IsBox(id)?boxes[(int)id-8].position:
        id>=Item.ProDisplay?pro[(int)id-(int)Item.ProDisplay]:items[(int)id];
    public bool Present(Item id,Workshop w)=>id!=Held&&(int)id>=0&&(int)id<Count&&
        (IsBox(id)?boxes[(int)id-8].packed:Owned(id)&&(id!=Item.ClientPC||w?.job>=0));
    public int Computer(int table,Workshop w)=>On(Item.PersonalPC,table,w)?0:On(Item.ClientPC,table,w)?1:-1;
    public Item Nearest(Workshop w,int pc,int port){
        if(pc<0||pc>1||port<1||port>3||!Present((Item)pc,w))return Item.Count;
        var tower=items[pc];
        if(tower.Table>1)return Item.Count;
        float best=float.MaxValue;
        Item result=Item.Count;
        for(int i=2;i<Count;i++){
            var id=(Item)i;
            if(Carryable.Port(id)!=port||!On(id,tower.Table,w))continue;
            float d=(At(id).Position-tower.Position).sqrMagnitude;
            if(d<best){best=d;result=id;}
        }
        return result;
    }
    public bool MissingKit(Workshop w,int pc){
        for(int port=1;port<=3;port++)if(Nearest(w,pc,port)==Item.Count)return true;
        return false;
    }
    public void SyncPorts(Workshop w,bool auto=false){
        for(int pc=0;pc<2;pc++){
            if(!Present((Item)pc,w))continue;
            var disk=pc==0?w.Personal.disk:w.os;
            if(disk==null)continue;
            if(items[pc].Table>1){disk.unplugged=15;continue;}
            if(auto&&!w.Manual)disk.ConnectAll();
            for(int port=1;port<4;port++)
                if(Nearest(w,pc,port)==Item.Count)disk.unplugged|=1<<port;
        }
    }
    public bool On(Item id,int desk,Workshop w)=>Present(id,w)&&At(id).Table==desk;
    public int Bench(Workshop w)=>On(Item.PersonalPC,1,w)?0:On(Item.ClientPC,1,w)?1:-1;
    public bool Office(Workshop w)=>On(Item.PersonalPC,0,w)&&Nearest(w,0,1)!=Item.Count;
    public bool Take(Item id,Workshop w){
        if(Carrying||!Present(id,w))return false;
        if((int)id<2){
            var disk=id==Item.PersonalPC?w.Personal.disk:w.os;
            if(id==Item.ClientPC)w.checkedForTransport=w.CheckedPC;
            disk.Disconnect();
        }
        int port=Carryable.Port(id);
        if(port!=0)for(int pc=0;pc<2;pc++){
            if(Nearest(w,pc,port)!=id)continue;
            var disk=pc==0?w.Personal.disk:w.os;
            if(disk!=null)disk.unplugged|=1<<port;
        }
        heldPart=IsLoose(id)?Index(id)+1:0;
        held=(int)id+1;rotation=At(id).turn;
        return true;
    }
    public void Return(){if(heldPart==0)held=0;}
    public void Rotate()=>rotation=(rotation+1)%4;
    public bool Valid(Item id,Placement p,Workshop w){
        var box=BoundsFor(id,p);
        var min=box.min;var max=box.max;
        if(p.shelf<0||p.shelf>4)return false;
        if(p.shelf>0){
            if(min.x<23.4f||max.x>36||min.z<.25f||max.z>4.25f||box.size.y>5.6f)return false;
        }else{
            float center=Garage.Stations[p.Table].x;
            if(min.x<center-6.6f||max.x>center+6.6f||min.z< -3.4f||max.z>3.52f)return false;
            if(p.Table==1&&max.z>2.25f)return false; // rear tool rail
        }
        for(int i=0;i<Count;i++){
            var other=(Item)i;
            if(id==other||!Present(other,w))continue;
            if(p.Table<2&&i<2&&(int)id<2&&items[i].Table==p.Table)return false;
            if(box.Intersects(BoundsFor(other,At(other))))return false;
        }
        return true;
    }
    public bool Place(Workshop w,float x,float z,int shelf=0){
        var p=new Placement(x,z,rotation,shelf);
        if(!Carrying||!Valid(Held,p,w))return false;
        Store(Held,p);
        if(Held==Item.ClientPC&&p.Table==1)w.checkedForTransport=false;
        bool connect=!IsBox(Held)&&!IsLoose(Held)&&p.Table<2;
        heldPart=0;
        Return();
        if(connect)SyncPorts(w,true);
        return true;
    }
    public bool Receive(Workshop w){
        if(Carrying||w.job>=0)return false;
        if(w.sandbox&&Valid(Item.ClientPC,new Placement(3.55f,0),w)){
            items[1]=new Placement(3.55f,0);return true;
        }
        for(int j=0;j<=16;j++)for(int k=0;k<=36;k++){
            var p=new Placement(14+(k%2==0?1:-1)*((k+1)/2)*.25f,.9f-j*.2f);
            if(!Valid(Item.ClientPC,p,w))continue;
            items[1]=p;return true;
        }
        return false;
    }
}

public partial class PCGame
{
    UnityEngine.UI.Button pick,place,turn,unbox,install;
    string carryError="";
    UnityEngine.UI.Text placementNote;
    int aimed=-1;
    Placement candidate;
    bool validDrop;
    void TakeItem(){
        if(aimed<0||!game.Layout.Take((Item)aimed,game))return;
        fx.Play("item_pickup");
        Save();Draw();
    }
    void PutItem(){
        if(!validDrop||!game.Layout.Place(game,candidate.x,candidate.z,candidate.shelf))return;
        rig.ReleaseGrip(candidate);
        fx.Play("item_place");Save();Draw();
    }
    void CarryHud(){
        float x=(L+R)/2,y=Y+609;
        var hands=game.Layout;
        bool box=hands.IsBox(hands.Held);
        carryError="";
        unbox=Btn("В руки",R-210,y-201,210,56,()=>{
            if(hands.Unbox(hands.Carrying?hands.Held:(Item)aimed)){
                fx.Play("box_open");Save();Draw();
            }else carryError="Нет свободного места";
        },true);
        install=Btn("Установить",R-210,y-201,210,56,InstallFromHands,true);
        if(Hands.IsLoose(hands.Held)){
            var part=hands.Part(hands.Held);
            PartActions();
            if((!part.client||part.issued)&&!part.original&&!part.uncheckedPart&&!part.faulty)Btn(part.issued?"На полку":"На склад",R-210,y-336,210,60,()=>{
                if(hands.Stow(game)){Save();Draw();}
            });
        }
        unpack=Btn("Распаковать",box?R-210:x-160,box?y-275:y,202,67,OpenBox,true,true,20);
        pick=Btn("Взять",x+56,y-6,205,84,TakeItem,true);
        place=Btn("Поставить",R-210,y,210,67,PutItem,!box);
        turn=Btn("Повернуть 90°",R-210,y-78,210,67,()=>game.Layout.Rotate(),false,true,21);
        float width=hands.Carrying?260:505;
        var note=Tile(hands.Carrying?R-width:x-width/2,hands.Carrying?y-129:y-57,width,40,ink,.92f);
        placementNote=Txt("",0,0,width,40,17,white,1,TextAnchor.MiddleCenter,note.transform);
    }
    static readonly string[] DropLabels={"Можно поставить","Можно поставить · 1","Можно поставить · 2","Можно поставить · 3","Можно поставить · 4"};
    string Aim(float dt){
        var h=game.Layout;
        var ray=new Ray(cam.transform.position,cam.transform.forward);
        int hit=-1;
        float nearest=20;
        if(!h.Carrying)for(int i=0;i<h.Count;i++){
            var id=(Item)i;
            if(!h.Present(id,game))continue;
            var bounds=h.BoundsFor(id,h.At(id));
            bounds.Expand(.12f);
            if(bounds.IntersectRay(ray,out float d)&&d<nearest&&(d<16||h.At(id).shelf>0)){hit=i;nearest=d;}
        }
        bool changed=hit!=aimed;
        aimed=hit;
        unpack.gameObject.SetActive(NearBench&&(h.Carrying?h.IsBox(h.Held):h.IsBox((Item)hit)&&h.At((Item)hit).Table==1));
        var parcel=h.Carrying?h.Held:(Item)hit;
        unbox.gameObject.SetActive(h.IsBox(parcel)&&LoosePart.Supported(h.boxes[(int)parcel-8].slot));
        int target=h.Bench(game);
        bool inReach=target>=0&&h.BoundsFor((Item)target,h.At((Item)target)).IntersectRay(ray,out float dist)&&dist<18;
        install.gameObject.SetActive(Hands.IsLoose(h.Held)&&inReach);
        if(!inReach)carryError="";
        pick.gameObject.SetActive(hit>=0);
        place.gameObject.SetActive(h.Carrying);turn.gameObject.SetActive(h.Carrying);
        if(h.Carrying){
            float d=ray.direction.y<-.01f?-ray.origin.y/ray.direction.y:100;
            var pt=ray.GetPoint(d);
            candidate=new Placement(pt.x,pt.z,h.rotation);
            bool shown=d<17&&Mathf.Abs(pt.x)<22&&pt.z>=-4.4f&&pt.z<=4.2f;
            if(ray.direction.z>.01f){
                float reach=(.25f-ray.origin.z)/ray.direction.z;
                var front=ray.GetPoint(reach);
                if(reach>0&&reach<20&&front.x>=22.85f&&front.x<=36.55f&&front.y>=-8.6f&&front.y<16){
                    int level=Mathf.Clamp(1+Mathf.FloorToInt((front.y+8.45f)/6),1,4);
                    float half=h.BoundsFor(h.Held,candidate).extents.x;
                    candidate=new Placement(Mathf.Clamp(front.x,23.41f+half,35.99f-half),2.25f,h.rotation,level);
                    shown=true;
                }
            }
            // Aiming at the middle of either desk leaves space for a complete set.
            if(shown&&candidate.Table<2&&h.rotation==0&&!h.IsBox(h.Held)&&!Hands.IsLoose(h.Held)){
                int port=Carryable.Port(h.Held);
                var guide=candidate.Table==0?Hands.DeskGuide(port):port switch {
                    1=>new Placement(-2.95f,.95f),
                    2=>new Placement(-3.1f,-2.14f),
                    3=>new Placement(.3f,-2.14f),
                    _=>new Placement(3.55f,0)
                };
                float center=Garage.Stations[candidate.Table].x;
                if(Mathf.Abs(pt.x-center)<1.2f&&h.Valid(h.Held,guide,game))candidate=guide;
            }
            validDrop=shown&&h.Valid(h.Held,candidate,game);
            place.interactable=validDrop;
            if(Hands.IsLoose(h.Held)){
                recycle.gameObject.SetActive(h.CanDiscard&&AtBin);
                sell.gameObject.SetActive(validDrop&&candidate.Table==2&&h.OfferUsed(game)>0);
            }
            placementNote.text=carryError!=""?carryError:!shown?"Наведите на стол или полку":validDrop?DropLabels[candidate.shelf]:"Занято";
            placementNote.color=C(carryError!=""?danger:!shown?white:validDrop?good:danger);
            rig.Carry(h,candidate,shown,validDrop,Mathf.Sin(stride*2)*velocity.magnitude*.047f,dt);
            return null;
        }
        if(hit>=0&&(changed||placementNote.text=="")){
            placementNote.text=hit==1&&game.resale?"ПК на продажу":h.Label((Item)hit);
            var pill=(RectTransform)placementNote.transform.parent;
            float width=Mathf.Clamp(placementNote.preferredWidth+46,125,505);
            pill.sizeDelta=new Vector2(width,40);
            pill.anchoredPosition=new Vector2((L+R-width)/2,pill.anchoredPosition.y);
            placementNote.rectTransform.sizeDelta=new Vector2(width,40);
        }
        int desk=hit>=0?h.At((Item)hit).Table:closest;
        bool display=hit>=0&&Carryable.Port((Item)hit)==1;
        bool usable=hit<2&&desk<2&&desk>=0&&h.Computer(desk,game)>=0;
        if(!display&&!usable)return null;
        return hit>=0?"Использовать":desk==0?"Рабочий ПК":"К верстаку";
    }
    void UseTarget(){
        if(UseLiving())return;
        if(aimedSwitch&&!game.Layout.Carrying){
            aimedSwitch.Set(!aimedSwitch.On,!Application.isBatchMode);vibration.Pulse(15);Save();
            actionLabel.text=aimedSwitch.Caption;
            fx.Play("light_switch");
            return;
        }
        if(aimed>=0&&Carryable.Port((Item)aimed)==1){
            UseDisplay((Item)aimed);
            return;
        }
        if(use.gameObject.activeSelf)Visit(aimed>=0?game.Layout.At((Item)aimed).Table:closest);
    }
}

internal sealed partial class Rig
{
    Transform grip,leftHand,rightHand,carried;
    Item gripId;
    float lift,release;
    Placement landing;
    Vector3 releaseStart,releaseScale;
    Quaternion releaseAngle;

    const int GripLayer=28;
    Camera handsCamera;
    SkinnedMeshRenderer[] palms;
    int lastPose=-1;
    void InitGrip(){
        // A depth-only overlay prevents the desk cutting through a full-scale case.
        handsCamera=new GameObject("First person").AddComponent<Camera>();
        handsCamera.transform.SetParent(cam.transform,false);
        handsCamera.enabled=false;
        handsCamera.cullingMask=1<<GripLayer;
        handsCamera.nearClipPlane=.04f;
        handsCamera.farClipPlane=20;
        var overlay=handsCamera.GetUniversalAdditionalCameraData();
        overlay.renderType=CameraRenderType.Overlay;
        overlay.renderShadows=false;
        overlay.SetRenderer(2);
        cam.cullingMask&=~(1<<GripLayer);
        cam.GetUniversalAdditionalCameraData().cameraStack.Add(handsCamera);
        grip=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Models/Workshop/hands_fp"),cam.transform,false).transform;
        leftHand=grip.Find("Left");
        rightHand=grip.Find("Right");
        palms=grip.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach(var palm in palms){
            palm.localBounds=new Bounds(Vector3.zero,Vector3.one*1.6f);
            palm.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        SetLayer(grip,GripLayer);
        grip.gameObject.SetActive(false);
    }
    static void SetLayer(Transform obj,int layer){
        foreach(var t in obj.GetComponentsInChildren<Transform>(true))t.gameObject.layer=layer;
    }
    void HideGrip(){
        if(release>0)return;
        if(backdrop&&backdrop.gameObject.activeSelf){backdrop.gameObject.SetActive(false);cam.cullingMask=sceneMask;}
        if(carried)SetLayer(carried,0);
        handsCamera.enabled=false;
        grip.gameObject.SetActive(false);
        carried=null;
    }
    void BeginGrip(Item item){
        if(release>0)objects[(int)gripId].Place(landing);
        release=lift=0;
        HideGrip();
        gripId=item;
        carried=objects[(int)item].transform;
        SetLayer(carried,GripLayer);
        handsCamera.enabled=true;
        handsCamera.fieldOfView=cam.fieldOfView;
        grip.gameObject.SetActive(true);
    }
    void Hold(Hands h,float bob,float dt){
        var id=h.Held;
        lift=Mathf.Min(1,lift+dt*4.8f);
        float eased=Mathf.SmoothStep(0,1,lift);
        int port=Carryable.Port(id);
        bool tower=(int)id<2;
        int slot=Hands.IsLoose(id)?h.Part(id).slot:-1;
        bool pinch=slot==1||slot==3||slot==4;
        bool flat=slot==0||slot==6;
        leftHand.gameObject.SetActive(port!=3&&!pinch);
        var size=slot>=0?h.Part(id).Size:Carryable.Size(id);
        float reach=slot switch {
            0=>6.65f,1=>2.72f,3=>2.94f,4=>2.63f,5=>4.04f,6=>5.88f,7=>4.6f,
            _=>port switch {1=>11.8f,2=>7.42f,3=>3.8f,_=>tower?10.2f:4.15f}
        };
        float tilt=slot switch {6=>-79,0=>-78,1=>-78,3=>-75,4=>-77,5=>-6,7=>-32,
            _=>port switch {1=>-5,2=>-27,3=>-24,_=>tower?-5:-17}};
        var angle=Quaternion.Euler(tilt,slot==5?90:flat?2:pinch?-12:slot>=0?12:port==3?-18:tower?12:0,
            slot>=0?slot==1?-9:flat?2:6:bob*6);
        float x=pinch?slot==1?-.3f:-.5f:port==3?.59f:0;
        float y=reach*(slot>=0?-.175f:port==2?-.24f:-.274f);
        grip.localPosition=new Vector3(x,y+bob-(1-eased)*reach*.61f,reach);
        grip.localRotation=Quaternion.Euler(0,0,bob*6);
        grip.localScale=Vector3.one;
        carried.SetPositionAndRotation(grip.position-grip.rotation*angle*Vector3.up*(size.y*.5f),grip.rotation*angle);
        carried.localScale=Vector3.one*(10*Carryable.Scale(id));
        float half=size.x*.5f;
        void Pose(Transform hand,int side){
            var frame=angle;
            Vector3 offset=new Vector3(side*half,tower?-.92f:port==1?-.82f:0,-size.z*.5f);
            if(flat){
                frame=angle*Quaternion.Euler(90,0,0);
                offset=new Vector3(side*(half+.014f),slot==6?-.19f:-.27f,-size.y*.48f);
            }else if(pinch){
                frame=angle*Quaternion.Euler(90,0,0);
                offset=new Vector3(half+.43f,slot==1?-.29f:-.35f,0);
            }else if(port==1){
                offset.z=-.29f;
            }else if(port==2){
                frame=Quaternion.Euler(21,0,side*-15);
                offset=new Vector3(side*half,-.10f,-.48f);
            }else if(port==3){
                frame=Quaternion.Euler(6,-15,-10);
                offset=new Vector3(.33f,-.19f,-.46f);
            }else if(slot==5){
                frame=angle*Quaternion.Euler(0,-90,0);
                offset=new Vector3(side*.57f,-.12f,-.48f);
            }
            hand.localPosition=frame*offset;
            hand.localRotation=frame;
            hand.localScale=Vector3.one*10;
        }
        int pose=pinch?2:port==3?3:port==2||port==1?4:flat?1:0;
        if(lastPose!=pose){
            foreach(var palm in palms)for(int i=0;i<palm.sharedMesh.blendShapeCount;i++)palm.SetBlendShapeWeight(i,i==pose-1?100:0);
            lastPose=pose;
        }
        Pose(leftHand,-1);Pose(rightHand,1);
    }
    public void ReleaseGrip(Placement p){
        if(!carried)return;
        landing=p;
        releaseStart=carried.position;
        releaseAngle=carried.rotation;
        releaseScale=carried.localScale;
        release=1;
    }
    public void UpdateRelease(float dt){
        if(release<=0)return;
        release=Mathf.Max(0,release-dt*5);
        float t=Mathf.SmoothStep(0,1,1-release);
        carried.SetPositionAndRotation(Vector3.Lerp(releaseStart,landing.Position,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.38f),
            Quaternion.Slerp(releaseAngle,landing.Rotation,t));
        carried.localScale=Vector3.Lerp(releaseScale,Vector3.one*(10*Carryable.Scale(gripId)),t);
        grip.localPosition+=Vector3.down*(dt*5);
        if(release==0)HideGrip();
    }
}
