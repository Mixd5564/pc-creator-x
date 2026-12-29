using System;
using System.Collections.Generic;
using UnityEngine;
using A=UnityEngine.TextAnchor;

public enum RgbEffect { Static, Breathe, Wave, Temperature }

[Serializable]
public struct RgbZone
{
    public RGBMode color;
    public RgbEffect effect;
    public int dimming;
    public Color Tint(float time,int cpu){
        if(color==RGBMode.Off||dimming==100)return Color.black;
        Color tint=VirtualOS.LightColor(color,time);
        if(effect==RgbEffect.Breathe)tint*=.59f+.41f*Mathf.Sin(time*2.35f);
        if(effect==RgbEffect.Wave)tint=VirtualOS.LightColor(RGBMode.Rainbow,time);
        if(effect==RgbEffect.Temperature){
            float hue=Mathf.Lerp(.54f,0,Mathf.InverseLerp(51,86,cpu));
            tint=Color.HSVToRGB(hue,.98f,1);
        }
        return tint*(1-dimming*.01f);
    }
}

public partial class Workshop
{
    public RgbZone garageRgb;
    // 0 independent, 1 personal desktop, 2 current work order.
    public int linkedPc;
    public void SetRgb(VirtualOS disk,RgbZone zone,bool garage){
        bool linked=linkedPc==(disk==os?2:1);
        if(!garage||linked)disk.Zone=zone;
        if(garage||linked){
            garageRgb=zone;
            if(!linked)linkedPc=0;
        }
    }
}

internal sealed partial class Rig
{
    sealed class LedSlots
    {
        WorkshopMaterials pool;
        Material shared;
        string zone;
        Vector4 previous;
        bool initialized;
        static readonly int emission=Shader.PropertyToID("_EmissionColor"),surface=Shader.PropertyToID("_BaseColor");
        public void Init(WorkshopMaterials owner,string id){pool=owner;zone=id;}
        public Material Use(Material source){
            if(!shared)shared=pool.Get(source,zone);
            return shared;
        }
        public void Find(Transform parent,string name){
            foreach(var renderer in parent.GetComponentsInChildren<MeshRenderer>(true)){
                var mats=renderer.sharedMaterials;
                bool changed=false;
                for(int i=0;i<mats.Length;i++)if(mats[i]&&mats[i]!=shared&&mats[i].name==name){
                    mats[i]=Use(mats[i]);changed=true;
                }
                if(changed)renderer.sharedMaterials=mats;
            }
        }
        public void Set(Color tint,float power){
            Vector4 next=tint*power;
            if(!shared||initialized&&previous==next)return;
            initialized=true;previous=next;
            shared.SetVector(emission,next);
            shared.SetVector(surface,next*.07f);
        }
    }
    readonly LedSlots caseLights=new(),stripLights=new();
    readonly LedSlots[] towerLights={new(),new()};
    readonly bool[] awakeTower=new bool[2];
    Workshop rgbOwner,rgbPc;
    internal void UpdateRGB(float time,bool walking){
        var pc=rgbPc;
        var disk=pc?.os;
        var zone=photoRgb??disk?.Zone??default;
        var garage=rgbOwner?.garageRgb??default;
        int temp=35;
        if(disk!=null&&disk.Powered&&(zone.effect==RgbEffect.Temperature||garage.effect==RgbEffect.Temperature))
            temp=disk.CpuTemp(pc,disk.Stress);
        if(!walking&&originals.Count==0)caseLights.Set(zone.Tint(time,temp),photoRgb.HasValue?3:power*3);
        if(rgbOwner==null)return;
        foreach(var control in switches)
            if(control.ControlsStrip)stripLights.Set(garage.Tint(time,temp),control.On?1.8f:0);
        for(int i=0;i<2;i++){
            var tower=i==0?rgbOwner.Personal.disk:rgbOwner.os;
            if(tower!=null)towerLights[i].Set(tower.Zone.Tint(time,i==0?35:temp),awakeTower[i]?1.7f:0);
        }
    }
}

public partial class PCGame
{
    static readonly RGBMode[] swatches={RGBMode.Cyan,RGBMode.Blue,RGBMode.Purple,RGBMode.Red,RGBMode.Emerald,RGBMode.Orange,RGBMode.White,RGBMode.Off};
    static readonly string[] colorNames={"Циан","Синий","Неон-пурпур","Красный","Изумруд","Янтарь","Белый","Выкл"};
    static readonly string[] effects={"Статика","Дыхание","Радуга / Волна","По температуре CPU"};
    bool garageZone;
    Workshop RgbOwner=>home??game;
    int LinkId=>game.localPC?1:2;
    static string ZoneName(RgbZone zone)=>zone.color==RGBMode.Rainbow||zone.effect==RgbEffect.Wave?"Радуга":
        colorNames[Array.IndexOf(swatches,zone.color)];
    void QuickRgb(){
        OS.CycleRGB();
        RgbOwner.SetRgb(OS,OS.Zone,false);
    }
    void RgbUI(){
        var owner=RgbOwner;
        var zone=garageZone?owner.garageRgb:OS.Zone;
        if(zone.color==RGBMode.Rainbow){zone.color=RGBMode.Cyan;zone.effect=RgbEffect.Wave;}
        bool linked=owner.linkedPc==LinkId;
        int card=toolKey,focus=primary;
        Card(wx,wy,ww,418,toolPanel);
        float x=wx+18,w=ww-36;
        void Apply(){owner.SetRgb(OS,zone,garageZone);Save();Draw();}
        var pcTab=Key("Подсветка ПК",x,wy+14,w*.245f,49,()=>{garageZone=false;Draw();},garageZone?card:focus,snow,true,19,1,8);
        var garageTab=Key("LED-лента гаража",x+w*.26f,wy+14,w*.285f,49,()=>{garageZone=true;Draw();},garageZone?focus:card,snow,true,19,1,8);
        ActionFace(pcTab,garageZone?card:focus,!garageZone);
        ActionFace(garageTab,garageZone?focus:card,garageZone);
        var link=Key("",x+w*.57f,wy+14,w*.43f,49,()=>{
            owner.linkedPc=linked?0:LinkId;
            if(!linked)owner.garageRgb=OS.Zone;
            Save();Draw();
        },card,snow,true,19,1,8);
        link.name="Связать ПК и гараж";
        Txt(link.name,10,0,w*.43f-76,49,18,snow,1,A.MiddleCenter,link.transform);
        SwitchFace(link.transform,w*.43f-62,11,49,27,linked);
        int[] paint={0x38dffa,0x448aff,0xd157ff,0xff5366,0x21dba0,0xffae38,0xffffff,0x71819b};
        float cw=(w-30)/4;
        for(int i=0;i<8;i++){
            int n=i;
            var color=swatches[i];
            float xx=x+i%4*(cw+10),yy=wy+80+i/4*58;
            var b=Key("",xx,yy,cw,49,()=>{zone.color=swatches[n];Apply();},card,snow,true,19,1,8);
            b.name=colorNames[i];
            ActionFace(b,zone.color==color?0x182338:card,zone.color==color,false,10,1,paint[i]);
            Surface(Panel(13,13,23,23,paint[i],1,b.transform),paint[i],1,12,.18f,9,paint[i]);
            Txt(b.name,46,0,cw-49,49,18,snow,1,A.MiddleLeft,b.transform);
        }
        Txt("Яркость",x,wy+198,116,48,19,snow,1);
        var amount=Txt((100-zone.dimming)+"%",x+w-90,wy+198,90,48,20,focusColor,2,A.MiddleRight);
        Range("Яркость",x+123,wy+199,w-231,0,100,100-zone.dimming,n=>{
            zone.dimming=100-n;owner.SetRgb(OS,zone,garageZone);amount.text=percentText[n];
        },focusColor,0x405777,Save);
        Txt("Режим",x,wy+250,w,36,19,slate,1);
        for(int i=0;i<4;i++){
            var mode=(RgbEffect)i;
            var button=Key(effects[i],x+i%2*(w+10)*.5f,wy+290+i/2*58,(w-10)*.5f,50,()=>{
                zone.effect=mode;Apply();
            },zone.effect==mode?focus:card,snow,true,19,1,8);
            ActionFace(button,zone.effect==mode?focus:card,zone.effect==mode);
        }
    }
}
