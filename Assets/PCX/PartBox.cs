using System;
using UnityEngine;

[Serializable]
public struct PartBox
{
    public const int Limit=16;
    public bool packed,issued,high,used,faulty;
    public int slot;
    public string partId;
    public Placement position;
    public string Label=>PartCatalog.Find(partId)?.Title??Workshop.Parts[slot]+(issued?" · Заказ":high?" · Улучшенная":" · Базовая");
}

public partial class Hands
{
    public PartBox[] boxes=new PartBox[PartBox.Limit];
    public int Count=>(int)Item.Copies+copies.Length;
    public bool IsBox(Item item)=>(int)item>=8&&(int)item<8+boxes.Length;
    public string Label(Item id)=>IsLoose(id)?Part(id).Label:IsBox(id)?boxes[(int)id-8].Label:Carryable.Labels[Carryable.Base(id)]+(Carryable.Kind(id)>=Item.ProDisplay?" · игровая серия":"");
    public bool Waiting(int slot){
        foreach(var b in boxes)if(b.packed&&b.issued&&(slot<0||b.slot==slot))return true;
        return false;
    }
    public void ClearIssued(){
        for(int i=0;i<boxes.Length;i++)if(boxes[i].issued)boxes[i]=default;
    }
    public bool Deliver(Workshop w,int slot,bool high,bool issued=false,string partId=null,bool used=false,bool faulty=false){
        int i=Array.FindIndex(boxes,b=>!b.packed);
        if(i<0)return false;
        // Leave the central lane clear for a chassis and fill the outer lanes first.
        foreach(float dx in new[]{-5.45f,5.45f,-3.56f,3.56f,-1.7f,1.7f,0})
            for(int row=0;row<5;row++){
                var p=new Placement(14+dx,2.52f-row*1.35f);
                if(!Valid((Item)(i+8),p,w))continue;
                boxes[i]=new PartBox{used=used,faulty=faulty,partId=partId,slot=slot,packed=true,position=p,high=high,issued=issued};
                return true;
            }
        return false;
    }
    public bool Supply(Workshop w){
        foreach(int slot in LoosePart.Slots){
            var part=w.Catalog?w.Default(slot,w.Premium&&(slot==3||slot==6||slot==7)):null;
            if(!Deliver(w,slot,part?.Pro==true,true,part?.id)){ClearIssued();return false;}
        }
        return true;
    }
    public bool Unpack(Workshop w,Item id,bool atBench){
        if(!IsBox(id)||!atBench||!(Held==id||On(id,1,w)))return false;
        ref var b=ref boxes[(int)id-8];
        if(!b.packed)return false;
        if(b.used)return Unbox(id);
        if(!b.issued&&!string.IsNullOrEmpty(b.partId))w.Personal.shelf.Add(b.partId);
        else if(!b.issued)w.Personal.stock[b.slot*2+(b.high?1:0)]++;
        b=default;
        if(Held==id)Return();
        return true;
    }
    public bool UnpackAll(Workshop w){
        if(w.Manual||Carrying||!Waiting(-1))return false;
        ClearIssued();return true;
    }
}

public partial class PCGame
{
    UnityEngine.UI.Button unpack;
    bool NearBench=>Mathf.Abs(eye.x)<7.5f&&eye.z>=-13;
    void OpenBox(){
        var h=game.Layout;
        if(h.Unpack(game,h.Carrying?h.Held:(Item)aimed,NearBench)){
            fx.Play("box_open");vibration.Pulse(15);Save();Draw();
        }
    }
    void OpenBundle(){
        if(game.Layout.UnpackAll(game)){fx.Play("box_open");Save();Draw();}
    }
}
