using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector3;

public sealed class Kitchen
{
    public enum Target { None, Kettle, Mug, Oven }
    readonly Transform cup,plate,clock;
    readonly Material diode,liner;
    readonly GameObject[] hours=new GameObject[22];
    readonly ParticleSystem steam,aroma;
    float boil,heat;
    public bool Boiling=>boil>0;
    public bool Heating=>heat>0;
    public bool Ready=>cup.gameObject.activeSelf;
    public int Hour{get;private set;}
    public Kitchen(Transform room){
        var galley=room.Find("living");
        clock=room.Find("wall_clock");
        cup=galley.Find("Coffee");
        cup.gameObject.SetActive(false);
        plate=galley.Find("Plate");
        var pool=room.GetComponent<WorkshopMaterials>();
        diode=pool.Bind(galley.Find("KettleLED").GetComponent<Renderer>(),0,"kettle");
        liner=pool.Bind(galley.Find("OvenLight").GetComponent<Renderer>(),0,"oven");
        InitClock(pool);
        steam=Vapor(galley,new V(-34.35f,3.18f,-22.55f),10);
        aroma=Vapor(cup,new V(-32.6f,1.63f,-25.74f),6);
        Lights();
        SetHour(9);
    }
    static ParticleSystem Vapor(Transform parent,V point,int count){
        var ps=new GameObject("Steam").AddComponent<ParticleSystem>();
        ps.transform.SetParent(parent,false);
        ps.transform.position=point;
        ps.transform.rotation=Quaternion.LookRotation(V.up);
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;
        main.playOnAwake=false;
        main.startSize=.32f;main.maxParticles=count;main.startLifetime=1.2f;
        main.startSpeed=new ParticleSystem.MinMaxCurve(.86f,1.42f);
        main.startColor=new Color(.9f,.95f,1,.54f);
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.07f;shape.angle=13;
        var rate=ps.emission;rate.rateOverTime=count*.8f;
        var size=ps.sizeOverLifetime;size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.52f,1,2.4f));
        var fade=ps.colorOverLifetime;fade.enabled=true;
        var colors=new Gradient();
        colors.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(.85f,0),new GradientAlphaKey(0,1)});
        fade.color=colors;
        var r=ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=Resources.Load<Material>("Models/Workshop/Dust");
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }
    static void Glow(Material block,Color color){
        block.SetColor("_EmissionColor",color);
        block.SetColor("_BaseColor",color*.22f);
    }
    void Lights(){
        Glow(diode,Boiling?new Color(5,.25f,.015f):Color.black);
        Glow(liner,Heating?new Color(1.77f,.68f,.096f):new Color(.013f,.017f,.022f));
    }
    void InitClock(WorkshopMaterials pool){
        var digits=pool.Get(Resources.Load<Material>("Models/PC/RGB"),"clock");
        digits.SetColor("_EmissionColor",new Color(.14f,1.8f,1.32f));
        digits.SetColor("_BaseColor",new Color(.08f,.8f,.55f));
        foreach(Transform existing in clock){
            var r=existing.GetComponent<Renderer>();
            var slots=r.sharedMaterials;
            for(int i=0;i<slots.Length;i++)if(slots[i].name=="RGB")slots[i]=digits;
            r.sharedMaterials=slots;
            if(existing.name=="Body")continue;
            hours[int.Parse(existing.name.Substring(4))]=existing.gameObject;
            existing.gameObject.SetActive(false);
        }
        // Match the imported seven-segment face (millimetres, 38% scale, 10 world units/m).
        // The minute pair and colon already belong to Body. Only build missing hour pairs.
        int[] masks={63,6,91,79,102,109,125,7,127,111};
        for(int h=9;h<=21;h++){
            if(hours[h])continue;
            var bars=new Metal();
            void Digit(int x,int value){
                void Bar(int bit,int dx,int y){
                    if((masks[value]&(1<<bit))==0)return;
                    bars.Box(x+dx,y,-34,dx==0?81:17,dx==0?16:62,1,0xffffff);
                }
                Bar(0,0,76);Bar(1,46,38);Bar(2,46,-38);Bar(3,0,-76);
                Bar(4,-46,-38);Bar(5,-46,38);Bar(6,0,0);
            }
            Digit(-245,h/10);Digit(-101,h%10);
            var pair=bars.Bake("Hour"+h,clock,digits);
            pair.localScale=V.one*(.0038f/clock.lossyScale.x);
            hours[h]=pair.gameObject;
            hours[h].SetActive(false);
        }
    }
    public void SetHour(int hour){
        hour=Mathf.Clamp(hour,9,21);
        if(Hour==hour)return;
        if(hours[Hour])hours[Hour].SetActive(false);
        Hour=hour;
        hours[hour].SetActive(true);
    }
    public Target Aim(Ray ray){
        bool Hit(V p,V size)=>new Bounds(p,size).IntersectRay(ray,out float d)&&d<17;
        if(Ready&&Hit(new V(-32.6f,1.19f,-25.74f),new V(1.85f,1.68f,1.75f)))return Target.Mug;
        if(Hit(new V(-34.35f,1.97f,-23.43f),new V(2.5f,3,2.74f)))return Target.Kettle;
        if(Hit(new V(-34,2.37f,-37.24f),new V(4.9f,3.6f,5.55f)))return Target.Oven;
        return Target.None;
    }
    public bool Use(Target target,Workshop w,SoundFX sound){
        switch(target){
            case Target.Kettle when !Boiling:
                boil=2.5f;steam.Play();sound?.Play("kettle_boil");break;
            case Target.Mug when Ready:
                cup.gameObject.SetActive(false);w.Drink();sound?.Play("coffee_sip");break;
            case Target.Oven when !Heating:
                heat=3;sound?.Play("microwave_hum");break;
            default:return false;
        }
        Lights();
        return true;
    }
    public void Tick(float dt,SoundFX sound){
        if(Boiling&&(boil-=dt)<=0){
            steam.Stop();
            cup.gameObject.SetActive(true);aroma.Play();Lights();
        }
        if(!Heating)return;
        plate.Rotate(V.up,Mathf.Min(dt,heat)*84);
        if((heat-=dt)<=0){Lights();sound?.Play("microwave_ding");}
    }
    public void Reset(){
        heat=boil=0;cup.gameObject.SetActive(false);
        steam.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        Lights();
    }
}

public partial class Workshop
{
    public float energySeconds;
    public void Drink()=>energySeconds=300;
    public void SpendEnergy(float dt)=>energySeconds=Mathf.Max(0,energySeconds-dt);
    public float ScrewSpeed=>energySeconds>0?1.3f:1;
    public float InstallSpeed=>energySeconds>0?1.25f:1;
    public int Hour=>9+Shift*3;
    // The shift determines billing. HUD, wall clock and sky share the visual hour.
    [SerializeField] float skyClock;
    [SerializeField] int skyDay;
    [SerializeField] bool clockSynced;
    public float SkyHour=>clockSynced&&skyDay==day&&skyClock>=Hour&&skyClock<=21?skyClock:Hour;
    public int DisplayHour=>Mathf.FloorToInt(SkyHour);
    public void AdvanceSky(float dt){
        skyClock=SkyHour;
        skyDay=day;clockSynced=true;
        skyClock=Mathf.Min(21,skyClock+dt/45);
    }
    public int mailReadDay;
    public bool Unread=>job<0&&mailReadDay!=day;
}

public partial class PCGame
{
    Kitchen.Target appliance;
    Text energyTimer;
    int secondsShown;
    float deliveryUntil;
    bool Delivered(bool success){
        if(success){
            if(OS.page==OSPage.Store||OS.page==OSPage.Market)fx.Play("cash_register");
            fx.Play("courier_bell");
            deliveryUntil=Time.unscaledTime+2.6f;
        }
        return success;
    }
    void AmbientHud(){
        energyTimer=null;
        if(page!=Page.Room&&page!=Page.Monitor&&page!=Page.Bench)return;
        if(page==Page.Room&&game.balance>=0&&deliveryUntil>Time.unscaledTime){
            var banner=Tile(W/2-195,Y+105,390,50,ink,.96f);
            Txt("Доставка на столе приёмки",0,0,390,50,20,accentText,1,TextAnchor.MiddleCenter,banner.transform);
            Destroy(banner.gameObject,deliveryUntil-Time.unscaledTime);
        }
        if(page!=Page.Room||(home??game).energySeconds<=0)return;
        var buff=Tile(R-229,Y+17,159,60,ink,.95f,DynamicHud());
        Icon(Symbol.Sun,13,16,28,warning,buff.transform);
        Txt("Бодрость",50,2,103,28,17,muted,1,TextAnchor.MiddleLeft,buff.transform);
        energyTimer=Txt("",50,26,103,31,21,warning,1,TextAnchor.MiddleLeft,buff.transform);
        secondsShown=-1;
        EnergyTimer(game);
    }
    void EnergyTimer(Workshop owner){
        if(!energyTimer)return;
        int seconds=Mathf.CeilToInt(owner.energySeconds);
        if(seconds==secondsShown)return;
        secondsShown=seconds;
        if(seconds==0)energyTimer.transform.parent.gameObject.SetActive(false);
        else energyTimer.text=energyText[Mathf.Min(seconds,energyText.Length-1)];
    }
}
