using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using U = UnityEngine.UI;
using A = UnityEngine.TextAnchor;

public partial class PCGame : MonoBehaviour
{
    const int white=0xf5f8fc, ink=0x0b121d, dark=0x111d2a, mid=0x213144, muted=0xabbccc,
              gold=0xff813e, blue=0x64e2e8, line=0x374555;
    Font plain,bold,heavy;
    Canvas canvas;
    RectTransform host;
    float W,H,S,L,R,Y;
    Texture2D gradient;
    static Color C(int rgb,float alpha=1) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)(255*alpha));
    void InitUI(){
        plain=Resources.Load<Font>("Exo500");bold=Resources.Load<Font>("Exo700");heavy=Resources.Load<Font>("Exo900");
        canvas=new GameObject("PCX",typeof(Canvas),typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        if(!EventSystem.current)new GameObject("Controls",typeof(EventSystem),typeof(InputSystemUIInputModule));
        gradient=new Texture2D(128,1,TextureFormat.RGBA32,false);
        for(int i=0;i<128;i++)gradient.SetPixel(i,0,C(ink,.99f*(1-Mathf.SmoothStep(0,1,(i-49)/76f))));
        gradient.Apply();gradient.wrapMode=TextureWrapMode.Clamp;
    }
    void Layout(){
        if(host){
            host.gameObject.SetActive(false);
            if(Application.isPlaying)Destroy(host.gameObject);else DestroyImmediate(host.gameObject);
        }
        int sw=cam.pixelWidth,sh=cam.pixelHeight;
        var safe=cam.targetTexture?new Rect(0,0,sw,sh):Screen.safeArea;
        if(safe.width<1||safe.height<1) safe=new Rect(0,0,sw,sh);
        S=Mathf.Min(safe.width/1280,safe.height/720);
        W=sw/S;H=sh/S;
        L=safe.xMin/S+38;R=safe.xMax/S-38;
        Y=(H-720)*.5f+(sh-safe.center.y*2)/S*.5f;
        canvas.scaleFactor=S;
        host=new GameObject("Page",typeof(RectTransform)).GetComponent<RectTransform>();
        host.SetParent(canvas.transform,false);
        host.anchorMin=Vector2.zero;host.anchorMax=Vector2.one;host.sizeDelta=Vector2.zero;
    }
    RectTransform Element(string name,float x,float y,float w,float h,Transform parent=null){
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent?parent:host,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
        r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
    }
    Image Panel(float x,float y,float w,float h,int color,float alpha=1,Transform parent=null){
        var v=Element("Panel",x,y,w,h,parent).gameObject.AddComponent<Image>();
        v.color=C(color,alpha);v.raycastTarget=false;return v;
    }
    Text Txt(string str,float x,float y,float w,float h,int size,int color=white,int weight=0,A align=A.MiddleLeft,Transform parent=null){
        var t=Element("Label",x,y,w,h,parent).gameObject.AddComponent<Text>();
        t.font=weight==0?plain:weight==1?bold:heavy;
        t.fontSize=size;t.alignment=align;t.color=C(color);t.text=str;
        t.supportRichText=false;t.raycastTarget=false;
        t.resizeTextForBestFit=true;t.resizeTextMinSize=Mathf.Min(17,size);t.resizeTextMaxSize=size;
        return t;
    }
    Button Btn(string str,float x,float y,float w,float h,Action fn,bool primary=false,bool enabled=true,int size=23){
        var bg=Panel(x,y,w,h,enabled?(primary?gold:mid):dark);
        bg.name=str;bg.raycastTarget=true;
        var btn=bg.gameObject.AddComponent<Button>();
        btn.targetGraphic=bg;
        var colors=btn.colors;colors.pressedColor=new Color(.65f,.7f,.78f);colors.fadeDuration=.07f;btn.colors=colors;
        btn.navigation=new Navigation{mode=Navigation.Mode.None};
        btn.interactable=enabled;
        btn.onClick.AddListener(()=>{if(busy)return;Beep(480,.045f);fn();});
        Txt(str,8,0,w-16,h,size,!enabled?muted:primary?ink:white,1,A.MiddleCenter,bg.transform);
        return btn;
    }
    void Fade(float width){
        var v=Element("Shade",0,0,width,H).gameObject.AddComponent<RawImage>();
        v.texture=gradient;v.raycastTarget=false;
    }
    void Logo(float x,float y,float scale){
        var text=Txt("PC CREATOR",x,y,460*scale,110*scale,Mathf.RoundToInt(80*scale),white,2);
        text.fontStyle=FontStyle.Italic;
        var cross=Txt("X",x+460*scale,y,98*scale,110*scale,Mathf.RoundToInt(95*scale),gold,2);
        cross.fontStyle=FontStyle.Italic;
    }
    void Menu(){
        Fade(W*.64f);
        float x=L+37;
        Panel(x,Y+112,48,5,gold);
        Txt("МАСТЕРСКАЯ   /   01",x+65,Y+95,440,36,19,muted,1);
        Logo(x-5,Y+137,1);
        Txt("Собирай ПК и развивай свой сервис",x,Y+255,545,44,26,muted);
        Btn(career.done>0||career.job>=0?"Продолжить карьеру":"Начать карьеру",x,Y+349,402,82,()=>Play(false),true,true,29);
        Btn("Песочница",x,Y+446,402,76,()=>Play(true),false,true,27);
        Btn("Настройки",x,Y+538,196,62,()=>Go(Page.Options),false,true,21);
        Btn("Об игре",x+206,Y+538,196,62,()=>Go(Page.Help),false,true,21);
        Txt("v0.1.0    /    ANDROID",x,Y+642,440,36,16,muted,1);
    }
    void Top(string name){
        Panel(0,0,W,Y+88,ink,.96f);
        Panel(0,Y+87,W,1,line);
        Btn("Меню",L,Y+14,127,59,()=>Go(Page.Menu));
        Txt(name,L+149,Y+10,399,66,29,white,2);
        if(!game.sandbox){
            Txt(Workshop.Rooms[game.room]+"    /    День "+game.day,R-590,Y+12,359,63,22,muted,1,A.MiddleRight);
            Txt(Money(game.balance),R-218,Y+11,218,64,32,blue,2,A.MiddleRight);
        }else Txt("Без бюджета",R-236,Y+13,236,63,23,blue,1,A.MiddleRight);
    }
    void Heading(string label){
        Panel(0,0,W,H,ink,.9f);
        Btn("Назад",L,Y+25,134,59,Back);
        Txt(label,L+160,Y+17,720,75,35,white,2);
        Panel(L,Y+108,R-L,2,line);
    }
    void Options(){
        Heading("Настройки");
        float a=L+10,b=R-420;
        Txt("Сборка ПК",a,Y+141,480,45,29,white,1);
        Txt(manual?"Выберите деталь и коснитесь метки на корпусе.":"Детали устанавливаются сразу после выбора.",a,Y+186,695,44,22,muted);
        Btn(manual?"Ручная":"Упрощённая",b,Y+150,420,74,()=>{manual=!manual;Save();Draw();},true);
        Txt("Звуковые эффекты",a,Y+278,600,70,29,white,1);
        Btn(sound?"Включены":"Выключены",b,Y+277,420,74,()=>{sound=!sound;Save();Draw();});
        Txt("Названия производителей",a,Y+405,658,50,29,white,1);
        Txt("Экспорт таблицы с оригинальными брендами.",a,Y+455,700,44,22,muted);
        Btn("Экспорт JSON",b,Y+414,420,74,()=>{try{notice=Names.Export();}catch(Exception){notice="Не удалось записать файл";}Draw();});
        Txt(notice,a,Y+525,R-a,92,22,blue,1);
        Txt("Прогресс обоих режимов сохраняется на устройстве.",a,Y+631,1030,48,21,muted);
    }
    void Help(){
        Heading("PC Creator X");
        string[] titles={"Карьера","Верстак","Баланс","Песочница"};
        string[] details={"Выберите заказ. Цена деталей списывается сразу. После проверки выдайте ПК клиенту.",
            "Проведите по корпусу, чтобы повернуть его. В ручном режиме нажимайте на метку после выбора детали.",
            "Каждые три заказа заканчивается день. Из выручки вычитаются аренда, зарплаты и проценты по кредиту.",
            "Детали бесплатны. Используйте кнопку «Снять», чтобы изменить конфигурацию. Прогресс карьеры хранится отдельно."};
        for(int i=0;i<4;i++){
            Txt(titles[i],L,Y+133+i*118,243,92,29,gold,1);
            Txt(details[i],L+255,Y+133+i*118,R-L-260,92,25);
        }
        Txt("Версия 0.1.0     /     Шрифт Exo 2, SIL Open Font License",L,Y+638,990,44,18,muted);
    }
}
