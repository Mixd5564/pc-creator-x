using System.Collections.Generic;
using UnityEngine;

public sealed class LightSwitch : MonoBehaviour
{
    readonly List<(Renderer renderer,int slot,Color emission,Color dim)> bulbs=new();
    MaterialPropertyBlock block;
    Light[] lamps;
    Transform rocker;
    Quaternion rest;
    string title,key;
    float tilt,daylight=-1;
    ReflectionProbe probe;
    bool main;
    static Texture2D sky;
    static Texture2D Sky(){
        if(sky)return sky;
        sky=new Texture2D(1,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int i=0;i<128;i++)sky.SetPixel(0,i,Color.Lerp(new Color(1,.89f,.72f),new Color(.29f,.65f,1),i/127f));
        sky.Apply(false,true);
        return sky;
    }

    public bool On {get;private set;}
    public string Caption=>title+" · "+(On?"Выключить":"Включить");

    public void Connect(string id,string label,bool load,params Light[] sources){
        key="garage.light."+id;
        title=label;
        main=id=="main";
        if(main)probe=Object.FindAnyObjectByType<ReflectionProbe>();
        lamps=sources;
        block=new MaterialPropertyBlock();
        rocker=transform.Find("Rocker");
        rest=rocker.localRotation;
        foreach(var r in transform.parent.GetComponentsInChildren<Renderer>()){
            var materials=r.sharedMaterials;
            for(int i=0;i<materials.Length;i++){
                var m=materials[i];
                bool cover=id switch {
                    "main"=>m.name=="Ceiling",
                    "bench"=>m.name=="Warm"||m.name=="TaskBulb",
                    _=>m.name=="Neon"||m.name=="Shade"
                };
                if(cover)bulbs.Add((r,i,m.GetColor("_EmissionColor"),Color.black));
                else if(main&&m.name=="LED"&&r.transform.IsChildOf(transform.parent.Find("room_garage")))
                    // Keep the window below the bloom threshold even during the day.
                    bulbs.Add((r,i,new Color(.79f,.91f,1.02f),new Color(.045f,.11f,.26f)));
                else if(r.transform==rocker&&m.name=="RGB")
                    bulbs.Add((r,i,m.GetColor("_EmissionColor"),new Color(.6f,.075f,.012f)));
            }
        }
        Set(!load||PlayerPrefs.GetInt(key,1)!=0);
        Animate(1);
    }

    public void Set(bool on,bool save=false){
        On=on;
        foreach(var lamp in lamps)lamp.enabled=on;
        foreach(var bulb in bulbs){
            block.Clear();
            if(main&&bulb.renderer.sharedMaterials[bulb.slot].name=="LED"){
                block.SetTexture("_EmissionMap",Sky());
                block.SetVector("_BaseMap_ST",new Vector4(1,.935f,0,-.37f));
            }
            block.SetColor("_EmissionColor",on?bulb.emission:bulb.dim);
            bulb.renderer.SetPropertyBlock(block,bulb.slot);
        }

        if(save){
            PlayerPrefs.SetInt(key,on?1:0);
            PlayerPrefs.Save();
        }
    }

    public void Animate(float dt){
        if(main&&daylight!=(On?1:0)){
            daylight=Mathf.MoveTowards(Mathf.Max(0,daylight),On?1:0,dt/.35f);
            Garage.Ambient(Mathf.SmoothStep(0,1,daylight),probe);
        }
        float target=On?11:-11;
        if(tilt==target)return;
        tilt=Mathf.MoveTowards(tilt,target,dt*195);
        rocker.localRotation=rest*Quaternion.Euler(tilt,0,0);
    }

    public bool Aimed(Ray ray){
        var offset=transform.position-ray.origin;
        float depth=Vector3.Dot(ray.direction,offset);
        return depth>0&&depth<16&&Vector3.Dot(transform.forward,ray.direction)>.25f&&
            (ray.GetPoint(depth)-transform.position).sqrMagnitude<1.38f;
    }
}