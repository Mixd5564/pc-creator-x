using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class LivingProps:MonoBehaviour
{
    static readonly string[] channels={"Закат / Лоу-фай","Техно-канал / Железо","Ночной город"};
    static readonly string[] images={"dusk","hardware","night"};
    public const string PowerKey="garage.tv.on",ChannelKey="garage.tv.channel";
    public bool On{get;private set;}
    public int Channel{get;private set;}
    public string Caption=>On?channels[Channel]:"Выкл";
    Renderer screen,led;
    int slot;
    public Kitchen kitchen{get;private set;}
    public void Connect(bool load){
        kitchen=new Kitchen(transform.parent);
        led=transform.Find("Standby").GetComponent<Renderer>();
        foreach(var r in GetComponentsInChildren<Renderer>()){
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++)if(mats[i].name=="Sunset"){screen=r;slot=i;}
        }
        On=load&&PlayerPrefs.GetInt(PowerKey)==1;
        Channel=load?Mathf.Clamp(PlayerPrefs.GetInt(ChannelKey),0,images.Length-1):0;
        Apply(false);
    }
    public void Power(bool save){On=!On;Apply(save);}
    public void Next(bool save){
        if(!On)return;
        Channel=(Channel+1)%images.Length;
        Apply(save);
    }
    void Apply(bool save){
        var block=new MaterialPropertyBlock();
        if(On){
            var image=Resources.Load<Texture2D>("Textures/TV/"+images[Channel]);
            block.SetTexture("_BaseMap",image);
            block.SetTexture("_EmissionMap",image);
        }
        block.SetColor("_BaseColor",On?Color.gray:Color.black);
        block.SetColor("_EmissionColor",On?Color.white*1.65f:Color.black);
        screen.SetPropertyBlock(block,slot);
        block.Clear();
        Color light=On?new Color(.05f,1,.2f):new Color(1,.26f,.015f);
        block.SetColor("_BaseColor",light);
        block.SetColor("_EmissionColor",light*3);
        led.SetPropertyBlock(block,0);
        if(!save)return;
        PlayerPrefs.SetInt(PowerKey,On?1:0);
        PlayerPrefs.SetInt(ChannelKey,Channel);
        PlayerPrefs.Save();
    }
    public bool AtScreen(Ray ray)=>ray.origin.z<transform.position.z-.35f&&
        new Bounds(transform.position+new Vector3(0,4.1f,-.35f),new Vector3(12,7,.35f)).IntersectRay(ray,out float d)&&d<24;
    public bool AtCouch(Ray ray)=>ray.origin.z<transform.position.z&&
        new Bounds(new Vector3(-12,-3.6f,-53.5f),new Vector3(21.9f,10.15f,9.8f)).IntersectRay(ray,out float d)&&d<24;
}

public partial class PCGame
{
    bool atTV,atCouch,confirmRest;
    Button channel;
    void LivingAim(Ray ray){
        bool available=!game.Layout.Carrying&&!aimedSwitch&&aimed<0;
        atTV=available&&rig.living.AtScreen(ray);
        bool sofa=available&&!atTV&&rig.living.AtCouch(ray);
        if(sofa!=atCouch){
            atCouch=sofa;
            ((RectTransform)use.transform).sizeDelta=new Vector2(sofa?355:273,71);
            actionLabel.rectTransform.sizeDelta=new Vector2(sofa?291:209,71);
        }
        appliance=available?rig.living.kitchen.Aim(ray):Kitchen.Target.None;
        channel.gameObject.SetActive(atTV&&rig.living.On);
        if(appliance!=Kitchen.Target.None){
            swipeHint.alpha=0;
            use.gameObject.SetActive(true);
            actionLabel.text=appliance switch {
                Kitchen.Target.Kettle=>rig.living.kitchen.Boiling?"Вода закипает…":"Вскипятить воду",
                Kitchen.Target.Oven=>rig.living.kitchen.Heating?"Разогрев…":"Разогреть",
                _=>"Выпить кофе"
            };
            return;
        }
        if(!atTV&&!atCouch)return;
        swipeHint.alpha=0;
        use.gameObject.SetActive(true);
        actionLabel.text=atCouch?"Отдохнуть (новый день)":rig.living.On?"Выключить":"Включить";
        if(atTV){
            placementNote.transform.parent.gameObject.SetActive(true);
            placementNote.text=rig.living.Caption;
        }
    }
    bool UseLiving(){
        if(appliance!=Kitchen.Target.None){
            if(rig.living.kitchen.Use(appliance,game,fx)&&appliance==Kitchen.Target.Mug){Save();Draw();}
            return true;
        }
        if(atCouch){
            confirmRest=true;
            velocity=Vector2.zero;
            Draw();
        }else if(atTV){
            rig.living.Power(!Application.isBatchMode);
            fx.Play("light_switch");
            LivingAim(new Ray(eye,cam.transform.forward));
        }else return false;
        return true;
    }
    void LivingHud(){
        atCouch=false;
        channel=Btn("Канал",(L+R)/2+56,Y+603,205,84,()=>{
            rig.living.Next(!Application.isBatchMode);
            placementNote.text=rig.living.Caption;
            fx.Play("ui_tab");
        },true);
        if(!confirmRest)return;
        Panel(0,0,W,H,ink,.68f).raycastTarget=true;
        float x=W/2-270,y=H/2-130;
        Tile(x-30,y-20,600,300,dark);
        Txt("Начать новый день?",x,y,540,70,32,white,2,TextAnchor.MiddleCenter);
        Txt(game.sandbox?"Утро начнётся в 09:00":"Расходы за день   "+Money(game.Daily)+"   ·   Заказы сохранятся",
            x,y+75,540,58,21,muted,1,TextAnchor.MiddleCenter);
        Btn("Отмена",x,y+161,255,76,()=>{confirmRest=false;Draw();});
        Btn("Отдохнуть",x+285,y+161,255,76,()=>StartCoroutine(RestNight()),true);
    }
    IEnumerator RestNight(){
        busy=true;
        confirmRest=false;
        if(!Application.isBatchMode){
            var shade=Panel(0,0,W,H,0x000000);
            shade.raycastTarget=true;
            shade.canvasRenderer.SetAlpha(0);
            shade.CrossFadeAlpha(1,.8f,true);
            yield return new WaitForSecondsRealtime(.8f);
        }
        game.Rest();
        Save();Draw();
        var note=Tile(W/2-210,Y+114,420,65,ink,.94f);
        Txt("Доброе утро · Новый день",0,0,420,65,23,accentText,1,TextAnchor.MiddleCenter,note.transform);
        Destroy(note.gameObject,3.4f);
        if(!Application.isBatchMode){
            var shade=Panel(0,0,W,H,0x000000);
            shade.raycastTarget=true;
            shade.CrossFadeAlpha(0,.42f,true);
            yield return new WaitForSecondsRealtime(.42f);
            Destroy(shade.gameObject);
        }
        busy=false;
    }
}
