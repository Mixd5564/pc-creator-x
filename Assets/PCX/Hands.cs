using System;
using UnityEngine;

[Serializable]
public sealed partial class Hands
{
    public Placement[] items={
        new(-9.85f,.54f),new(14,-.38f),new(-16.13f,1.13f),new(-4.06f,-.58f),
        new(-16.5f,-1.62f),new(-4.87f,-2.36f),new(-13.35f,-1.62f),new(-2.66f,-2.36f)
    };
    [NonSerialized] int held;
    [NonSerialized] public int rotation;
    public bool Carrying=>held!=0;
    public Item Held=>(Item)(held-1);
    public Placement At(Item id)=>IsBox(id)?boxes[(int)id-8].position:items[(int)id];
    public bool Present(Item id,Workshop w)=>id!=Held&&(IsBox(id)?boxes[(int)id-8].packed:(int)id>=0&&(int)id<8&&(id!=Item.ClientPC||w.job>=0));
    public bool On(Item id,int desk,Workshop w)=>Present(id,w)&&At(id).Table==desk;
    public int Bench(Workshop w)=>On(Item.PersonalPC,1,w)?0:On(Item.ClientPC,1,w)?1:-1;
    public bool Office(Workshop w)=>On(Item.PersonalPC,0,w)&&(On(Item.Display,0,w)||On(Item.TestDisplay,0,w));
    public bool Take(Item id,Workshop w){
        if(Carrying||!Present(id,w))return false;
        if((int)id<2){
            var disk=id==Item.PersonalPC?w.Personal.disk:w.os;
            if(id==Item.ClientPC)w.checkedForTransport=w.CheckedPC;
            disk.Disconnect();
        }
        held=(int)id+1;rotation=At(id).turn;
        return true;
    }
    public void Return()=>held=0;
    public void Rotate()=>rotation=(rotation+1)%4;
    public bool Valid(Item id,Placement p,Workshop w){
        var box=Carryable.Footprint(id,p);
        var min=box.min;var max=box.max;
        float center=Garage.Stations[p.Table].x;
        if(min.x<center-6.6f||max.x>center+6.6f||min.z< -3.4f||max.z>3.52f)return false;
        if(p.Table==1){
            // Fixed soldering station, air can, lamp, parts tray and USB drive.
            if(max.x>2.83f&&min.z<-.48f||max.x>4.18f&&max.z>.75f||
                max.x>1.65f&&max.z>2.16f||min.x< -2.91f&&max.z>.35f||
                min.x< -6.03f&&max.x> -6.52f&&min.z<.35f&&max.z>-.3f)return false;
        }
        for(int i=0;i<Count;i++){
            var other=(Item)i;
            if(id==other||!Present(other,w))continue;
            if(p.Table==1&&i<2&&(int)id<2&&items[i].Table==1)return false;
            if(box.Intersects(Carryable.Footprint(other,At(other))))return false;
        }
        return true;
    }
    public bool Place(Workshop w,float x,float z){
        var p=new Placement(x,z,rotation);
        if(!Carrying||!Valid(Held,p,w))return false;
        if(IsBox(Held))boxes[(int)Held-8].position=p;
        else items[(int)Held]=p;
        if(Held==Item.ClientPC&&p.Table==1)w.checkedForTransport=false;
        if((int)Held<2&&p.Table!=2&&!w.Manual)(Held==Item.PersonalPC?w.Personal.disk:w.os).ConnectAll();
        Return();return true;
    }
    public bool Receive(Workshop w){
        if(Carrying||w.job>=0)return false;
        if(w.sandbox&&Valid(Item.ClientPC,new Placement(0,0),w)){
            items[1]=new Placement(0,0);return true;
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
    UnityEngine.UI.Button pick,place,turn;
    UnityEngine.UI.Text placementNote;
    int aimed=-1;
    Placement candidate;
    bool validDrop;
    void TakeItem(){
        if(aimed<0||!game.Layout.Take((Item)aimed,game))return;
        fx.Play("slot_snap");
        Save();Draw();
    }
    void PutItem(){
        if(!validDrop||!game.Layout.Place(game,candidate.x,candidate.z))return;
        fx.Play("slot_snap");Save();Draw();
    }
    void CarryHud(){
        float x=W/2,y=H-Y-111;
        bool box=game.Layout.IsBox(game.Layout.Held);
        unpack=Btn("Распаковать",box?x-101:x-160,y,202,67,OpenBox,true,true,20);
        pick=Btn("Взять",x+56,y,177,71,TakeItem,true);
        place=Btn("Поставить",box?x-313:x-233,y,box?200:218,67,PutItem,!box);
        turn=Btn("Повернуть 90°",box?x+113:x,y,box?200:233,67,()=>game.Layout.Rotate(),false,true,21);
        float width=game.Layout.Carrying?249:344;
        var note=Tile(x-width/2,y-53,width,40,ink,.92f);
        placementNote=Txt("",0,0,width,40,17,white,1,TextAnchor.MiddleCenter,note.transform);
    }
    void Aim(float dt){
        var h=game.Layout;
        var ray=new Ray(cam.transform.position,cam.transform.forward);
        int hit=-1;
        float nearest=16;
        if(!h.Carrying)for(int i=0;i<h.Count;i++){
            var id=(Item)i;
            if(!h.Present(id,game))continue;
            var bounds=Carryable.Footprint(id,h.At(id));
            bounds.Expand(.12f);
            if(bounds.IntersectRay(ray,out float d)&&d<nearest){hit=i;nearest=d;}
        }
        bool changed=hit!=aimed;
        aimed=hit;
        unpack.gameObject.SetActive(NearBench&&(h.Carrying?h.IsBox(h.Held):hit>=8&&h.At((Item)hit).Table==1));
        pick.gameObject.SetActive(hit>=0);
        place.gameObject.SetActive(h.Carrying);turn.gameObject.SetActive(h.Carrying);
        placementNote.transform.parent.gameObject.SetActive(h.Carrying||hit>=0);
        if(h.Carrying){
            use.gameObject.SetActive(false);
            float d=ray.direction.y<-.01f?-ray.origin.y/ray.direction.y:100;
            var pt=ray.GetPoint(d);
            candidate=new Placement(pt.x,pt.z,h.rotation);
            bool shown=d<17&&Mathf.Abs(pt.x)<22&&pt.z>=-4.4f&&pt.z<=4.2f;
            validDrop=shown&&h.Valid(h.Held,candidate,game);
            place.interactable=validDrop;
            placementNote.text=!shown?"Наведите на стол":validDrop?"Можно поставить":"Занято или край стола";
            placementNote.color=C(!shown?white:validDrop?0x63ffb7:0xff8989);
            rig.Carry(h,candidate,shown,validDrop,Mathf.Sin(stride*2)*velocity.magnitude*.047f,dt);
            return;
        }
        if(changed&&hit>=0)placementNote.text=hit==1&&game.resale?"ПК на продажу":h.Label((Item)hit);
        int desk=hit>=0?h.At((Item)hit).Table:closest;
        bool usable=hit<0||hit<=3;
        use.gameObject.SetActive(usable&&(desk==0&&h.Office(game)||desk==1&&h.Bench(game)>=0));
        actionLabel.text=hit>=0?"Использовать":desk==0?"Рабочий ПК":"К верстаку";
    }
    void UseTarget(){
        if(use.gameObject.activeSelf)Visit(aimed>=0?game.Layout.At((Item)aimed).Table:closest);
    }
}
