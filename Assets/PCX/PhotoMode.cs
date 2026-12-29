using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using A=UnityEngine.TextAnchor;

internal sealed partial class Rig
{
    internal bool photo;
    internal RgbZone? photoRgb;
    internal float orbit,tilt,photoZoom;
    internal void Pose(){
        // Stay in front of the rear wall, above the worktop and outside the chassis.
        var target=root.position+Vector3.up*2.15f;
        var rotation=Quaternion.Euler(tilt,orbit,0);
        float distance=13.8f*Mathf.Max(1,1.76f/cam.aspect)/photoZoom;
        cam.transform.SetPositionAndRotation(target-rotation*Vector3.forward*distance,rotation);
        UpdateCords();
    }
}

public partial class PCGame
{
    bool photoHidden,shooting,specCard;
    Transform stamp;
    int photoPhase,photoPreset;
    float oldHour;
    static readonly float[] hours={9,12,17,21};
    static readonly string[] skies={"Утро","День","Закат","Ночь"};
    void PhotoButton(){
        if(pending||orderOpen||summaryOpen||componentList||game.Working||game.Cleaning||
            game.Detective&&game.Broken&&game.RepairPart==5)return;
        var b=Btn("",L,Y+(game.localPC||!game.Fitted(0)?374:444),110,62,StartPhoto);
        b.name="Фото";
        ActionFace(b,dark,false,false,12,.96f);
        Icon(Symbol.Camera,42,5,26,accentText,b.transform);
        Txt("Фото",2,31,106,27,17,white,1,A.MiddleCenter,b.transform);
    }
    void StartPhoto(){
        if(busy)return;
        oldHour=rig.switches[0].Hour;
        photoPhase=Mathf.RoundToInt(LightSwitch.Phase(oldHour));
        photoPreset=-1;photoHidden=false;
        rig.orbit=-22;rig.tilt=10;rig.photoZoom=1;
        rig.photo=true;
        Draw();
    }
    void ExitPhoto(){
        if(shooting)return;
        rig.photo=false;rig.photoRgb=null;
        Draw();
        rig.switches[0].SetHour(oldHour);
    }
    void PhotoUI(){
        var view=Panel(0,0,W,H,ink,0);
        view.raycastTarget=true;view.name="Орбита";
        var gesture=assemblyTouch=view.gameObject.AddComponent<TouchArea>();
        gesture.onSwipe=d=>{
            rig.orbit=Mathf.Clamp(rig.orbit+d.x*.16f/S,-62,62);
            rig.tilt=Mathf.Clamp(rig.tilt+d.y*.12f/S,2,34);
        };
        gesture.onTap=_=>{if(!shooting){photoHidden=!photoHidden;Draw();}};
        Slider slider=null;
        gesture.onPinch=k=>{
            rig.photoZoom=Mathf.Clamp(rig.photoZoom*k,.88f,1.65f);
            if(slider)slider.SetValueWithoutNotify(Mathf.RoundToInt(100*rig.photoZoom));
        };
        stamp=specCard?PhotoStamp():null;
        if(photoHidden)return;
        float x=(L+R)/2-592,y=Y+628;
        Card(x,y,1184,75,0x081322,.94f,22);
        ActionIcon("Выйти из фото",Symbol.Back,x+12,y+10,55,ExitPhoto);
        Icon(Symbol.Zoom,x+92,y+24,26,white);
        Range("Зум фото",x+139,y+16,164,88,165,Mathf.RoundToInt(100*rig.photoZoom),n=>rig.photoZoom=n*.01f,cyan,0x395270);
        slider=host.Find("Slider Зум фото").GetComponent<Slider>();
        var rgb=Key(photoPreset<0?"RGB   ·   Свой":"RGB   ·   "+colorNames[photoPreset],x+332,y+11,239,53,()=>{
            if(++photoPreset==swatches.Length)photoPreset=-1;
            rig.photoRgb=photoPreset<0?null:new RgbZone{color=swatches[photoPreset]};Draw();
        },toolKey,snow,true,18,1,13);
        rgb.name="Цвет фото";
        var phase=Key(skies[photoPhase]+"    ›",x+584,y+11,170,53,()=>{
            photoPhase=(photoPhase+1)%4;Draw();
        },toolKey,snow,true,19,1,13);
        phase.name="Свет фото";
        var toggle=Key("Карточка ПК",x+767,y+11,186,53,()=>{specCard=!specCard;Draw();},
            specCard?0x075985:toolKey,specCard?0x9aeaff:snow,true,19,1,13);
        toggle.name="Карточка ПК";
        if(specCard)Panel(33,47,120,3,cyan,1,toggle.transform);
        var shot=Key("      Снимок",x+966,y+11,205,53,()=>{if(!shooting)StartCoroutine(CapturePhoto());},primary,snow,true,20,1,13);
        shot.name="Снимок";Icon(Symbol.Camera,33,12,29,snow,shot.transform);
        Txt("Тап по кадру скрывает панель",x,y-38,1184,30,16,white,1,A.MiddleCenter);
    }
    Transform PhotoStamp(){
        var t=Tone(Panel(L,Y+356,446,247,0),0x071429,0x10243d,16,6,false,.93f).transform;
        t.name="Характеристики ПК";
        Panel(0,14,4,219,cyan,1,t);
        Txt("PC CREATOR X  ·  v"+Application.version,23,11,270,37,22,snow,2,A.MiddleLeft,t);
        Panel(23,52,400,1,cyan,.31f,t);
        void Part(int row,string label,int slot){
            float y=60+row*31;
            Txt(label,23,y,64,31,17,0x7dd3fc,1,A.MiddleLeft,t);
            Txt(game.Fitted(slot)?game.Selected(slot)?.Title??"—":"—",99,y,324,31,18,snow,1,A.MiddleLeft,t);
        }
        Part(0,"CPU",1);Part(1,"GPU",6);Part(2,"ОЗУ",3);Part(3,"БП",7);
        bool ready=game.Fitted(1)&&game.Fitted(3)&&game.Fitted(5)&&game.Fitted(6)&&game.Fitted(7);
        var sample=ready?game.os.Measure(game,1):default;
        bool predicted=ready&&game.os.score<=0;
        if(predicted)Txt("Прогноз",300,11,123,37,17,0x9edbfc,1,A.MiddleRight,t);
        int points=predicted?sample.points:game.os.score;
        string score=ready?points.ToString("N0",System.Globalization.CultureInfo.InvariantCulture).Replace(',',' ')+" pts":"—";
        Panel(23,191,400,1,cyan,.31f,t);
        Txt("Bench3D",23,198,85,39,19,0xa5ecff,1,A.MiddleLeft,t);
        Txt(score,111,198,108,39,19,snow,1,A.MiddleLeft,t);
        Circle(222,215,5,cyan,1,t);Circle(319,215,5,cyan,1,t);
        Txt(ready?sample.Peak+" °C":"— °C",229,198,88,39,19,snow,1,A.MiddleCenter,t);
        Txt(ready?sample.noise+" дБА":"— дБА",326,198,97,39,19,snow,1,A.MiddleRight,t);
        return t;
    }
    void PhotoControls(bool visible){
        for(int i=0;i<host.childCount;i++){
            var item=host.GetChild(i);
            if(item!=stamp)item.gameObject.SetActive(visible);
        }
    }
    internal static void SavePng(Texture2D frame,string path){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path,frame.EncodeToPNG());
    }
    IEnumerator CapturePhoto(){
        shooting=true;
        PhotoControls(false);
        yield return new WaitForEndOfFrame();
        Texture2D frame=null;
        string message;
        try{
            frame=ScreenCapture.CaptureScreenshotAsTexture();
            var path=Path.Combine(Application.persistentDataPath,"Screenshots","PCX-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png");
            SavePng(frame,path);
            vibration.Pulse(30);
            message="Снимок сохранён\n"+path;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(vibration.Publish(path)){
                message="Снимок сохранён в Галерею (Pictures/PC Creator X)";
                try{File.Delete(path);}catch(System.Exception e){Debug.LogWarning(e.Message);}
            }
#endif
        }catch(System.Exception e){
            Debug.LogWarning(e.Message);
            message="Не удалось сохранить снимок. Проверьте свободное место.";
        }finally{
            if(frame)Destroy(frame);
            PhotoControls(true);
            shooting=false;
        }
        var toast=Card((L+R)/2-537,Y+22,1074,80,dark,.94f,16);
        Txt(message,12,0,1050,80,17,white,1,A.MiddleCenter,toast.transform);
        Destroy(toast.gameObject,4);
    }
}
