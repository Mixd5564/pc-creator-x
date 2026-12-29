using System.Collections.Generic;
using UnityEngine;

public sealed class LightSwitch : MonoBehaviour
{
    readonly List<(Material lamp,Color emission,Color dim)> bulbs=new();
    Material glass;
    Kitchen clock;
    string turnOn,turnOff;
    Light[] lamps;
    public LightShaft shaft;
    internal System.Action changed;
    Transform rocker;
    Quaternion rest;
    string key;
    float tilt,daylight=-1;
    ReflectionProbe probe;
    bool main;
    static Texture2D sky;
    static Texture2D Sky(){
        if(sky)return sky;
        // Bilinear interpolation along U blends four horizon-to-zenith gradients.
        sky=new Texture2D(4,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        Color[] low={new(1,.89f,.73f),new(.68f,.9f,1),new(1,.54f,.16f),new(.15f,.21f,.4f)};
        Color[] high={new(.46f,.77f,1),new(.12f,.58f,1),new(.86f,.36f,.25f),new(.018f,.04f,.16f)};
        for(int i=0;i<128;i++)for(int j=0;j<4;j++){
            float y=i/127f;
            var c=Color.Lerp(low[j],high[j],y);
            if(j==2)c=Color.Lerp(c,new Color(1,.72f,.28f),.61f*Mathf.Exp(-35*(y-.38f)*(y-.38f)));
            sky.SetPixel(j,i,c);
        }
        sky.Apply(false,true);
        return sky;
    }
    public float Hour{get;private set;}=12;
    public static float Phase(float hour)=>hour<12?Mathf.InverseLerp(9,12,hour):
        hour<15?1+Mathf.SmoothStep(0,1,Mathf.InverseLerp(13,15,hour)):2+Mathf.SmoothStep(0,1,Mathf.InverseLerp(18,20,hour));
    public void SetHour(float hour){
        if(!main)return;
        if(Mathf.Abs(hour-Hour)<.002f&&clock.Hour==Mathf.FloorToInt(hour))return;
        Hour=hour;
        clock.SetHour(Mathf.FloorToInt(hour));
        ApplySky();
    }
    void ApplySky(){
        float p=Phase(Hour),sunset=Mathf.Max(0,1-Mathf.Abs(p-2)),night=Mathf.Clamp01(p-2);
        float brightness=p<1?Mathf.Lerp(.72f,1,p):p<2?Mathf.Lerp(1,.52f,p-1):Mathf.Lerp(.52f,.075f,night);
        float lit=Mathf.SmoothStep(0,1,daylight);
        float fill=Mathf.Lerp(.02f,.72f+.28f*brightness,lit);
        Garage.Ambient(fill,probe,(sunset*.32f+.12f*Mathf.Clamp01(1-p))*lit);
        if(lamps.Length>0)lamps[0].intensity=lit*440;
        if(shaft)shaft.Daylight(brightness,sunset);
        if(!glass)return;
        glass.SetTextureOffset("_BaseMap",new Vector2((p+.5f)*.25f,-.37f));
        glass.SetVector("_EmissionColor",Vector4.one*Mathf.Lerp(1.48f,.88f,night));
    }

    public bool On {get;private set;}
    public bool ControlsStrip {get;private set;}
    public string Caption=>On?turnOff:turnOn;

    public void Connect(string id,string label,bool load,params Light[] sources){
        key="garage.light."+id;
        turnOn=label+" · Включить";turnOff=label+" · Выключить";
        main=id=="main";ControlsStrip=id=="cozy";
        if(main)probe=Object.FindAnyObjectByType<ReflectionProbe>();
        lamps=sources;
        var pool=transform.parent.GetComponent<WorkshopMaterials>();
        if(main)clock=transform.parent.GetComponentInChildren<LivingProps>().kitchen;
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
                if(cover||r.transform==rocker&&m.name=="RGB"){
                    var lamp=pool.Bind(r,i,key);
                    bulbs.Add((lamp,m.GetColor("_EmissionColor"),cover?Color.black:new Color(.6f,.075f,.012f)));
                }else if(main&&m.name=="LED"&&r.transform.IsChildOf(transform.parent.Find("room_garage"))){
                    glass=pool.Bind(r,i,"sky");
                    glass.SetTexture("_EmissionMap",Sky());
                    glass.SetTextureScale("_BaseMap",new Vector2(0,.935f));
                    glass.SetVector("_BaseColor",Vector4.zero);
                }
            }
        }
        Set(!load||PlayerPrefs.GetInt(key,1)!=0);
        Animate(1);
    }

    public void Set(bool on,bool save=false){
        bool transition=On!=on;
        On=on;
        if(shaft)shaft.Switch(on);
        foreach(var lamp in lamps)lamp.enabled=on;
        foreach(var bulb in bulbs)bulb.lamp.SetColor("_EmissionColor",on?bulb.emission:bulb.dim);
        if(transition)changed?.Invoke();
        if(save){
            PlayerPrefs.SetInt(key,on?1:0);
        }
    }

    public void Animate(float dt){
        if(main&&daylight!=(On?1:0)){
            daylight=Mathf.MoveTowards(Mathf.Max(0,daylight),On?1:0,dt/.35f);
            ApplySky();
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