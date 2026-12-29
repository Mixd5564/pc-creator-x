using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using U = UnityEngine.UI;
using A = UnityEngine.TextAnchor;

public partial class PCGame : MonoBehaviour
{
    // Tech slate, daylight and violet. Each row has its own contrast pair for actions.
    static readonly int[,] colors={
        {0xf1f5f9,0x090f1d,0x111b2e,0x1d2c44,0xaabbd3,0x2563eb,0x38bdf8,0x303f58,0xffffff,0x73bcff},
        {0x162239,0xedf2f8,0xffffff,0xdbe6f5,0x52667d,0x265bdb,0x075fa8,0xc0cfe2,0xffffff,0x214fc1},
        {0xf7f3ff,0x100c21,0x1f1835,0x332650,0xc1b8dc,0x6eeded,0xe7a1ff,0x493961,0x10142a,0x6eeded}};
    static readonly string[] ThemeNames={"Техно-сланец","Светлая","Неон"};
    // Saved Graphite uses index 0. Keep existing light and neon selections intact.
    public static int ReadTheme(string key="theme")=>PlayerPrefs.GetInt(key,0) switch {1=>1,2=>2,_=>0};
    int theme;
    int white=>colors[theme,0]; int ink=>colors[theme,1]; int dark=>colors[theme,2];
    int mid=>colors[theme,3]; int muted=>colors[theme,4]; int gold=>colors[theme,5];
    int blue=>colors[theme,6]; int line=>colors[theme,7]; int onAccent=>colors[theme,8];
    int accentText=>colors[theme,9];
    Sprite corner,disc;
    static Sprite Shape(int size,float radius){
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
        tex.wrapMode=TextureWrapMode.Clamp;
        for(int i=0;i<size;i++)for(int j=0;j<size;j++){
            float dx=Mathf.Max(0,Mathf.Abs(i+.5f-size*.5f)-size*.5f+radius);
            float dy=Mathf.Max(0,Mathf.Abs(j+.5f-size*.5f)-size*.5f+radius);
            tex.SetPixel(i,j,new Color(1,1,1,Mathf.Clamp01(radius-Mathf.Sqrt(dx*dx+dy*dy)+.5f)));
        }
        tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,
            radius==size*.5f?Vector4.zero:Vector4.one*(radius+1));
    }
    void Tint(){
        for(int i=0;i<128;i++)gradient.SetPixel(i,0,C(ink,1-Mathf.SmoothStep(0,1,(i-52)/75f)));
        gradient.Apply();gradient.wrapMode=TextureWrapMode.Clamp;
    }
    Font plain,bold,heavy,desktopFont;
    Canvas canvas;
    RectTransform host;
    float W,H,S,L,R,Y;
    Texture2D gradient;
    static Color C(int rgb,float alpha=1) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)(255*alpha));
    void InitUI(){
        plain=Resources.Load<Font>("Exo500");bold=Resources.Load<Font>("Exo700");heavy=Resources.Load<Font>("Exo900");
        desktopFont=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Roboto","Arial","sans-serif"},20);
        canvas=new GameObject("PCX",typeof(Canvas),typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        if(!EventSystem.current)new GameObject("Controls",typeof(EventSystem),typeof(InputSystemUIInputModule));
        gradient=new Texture2D(128,1,TextureFormat.RGBA32,false);
        theme=ReadTheme();
        corner=Shape(64,20);disc=Shape(128,64);surfaceMask=SurfaceImage.CreateMask();Tint();
    }
    void RetirePage(){
        if(host){
            host.gameObject.SetActive(false);
            ParkRows();
            if(Application.isPlaying)Destroy(host.gameObject);else DestroyImmediate(host.gameObject);
            host=null;
        }
    }
    void Layout(){
        RetirePage();
        int sw=cam.pixelWidth,sh=cam.pixelHeight;
        var safe=cam.targetTexture?new Rect(0,0,sw,sh):Screen.safeArea;
#if UNITY_EDITOR
        if(cam.targetTexture&&insetPreview)safe=new Rect(82,27,sw-113,sh-40);
#endif
        if(safe.width<1||safe.height<1) safe=new Rect(0,0,sw,sh);
        float header=showFps&&rig?.photo!=true&&page!=Page.Bench?42:0;
        S=Mathf.Min(safe.width/1280,safe.height/(720+header));
        fpsTop=(sh-safe.yMax)/S+10;
        W=sw/S;H=sh/S;
#if UNITY_EDITOR
        PreviewSafe=new Rect(safe.x/S,safe.y/S,safe.width/S,safe.height/S);
#endif
        L=safe.xMin/S+38;R=safe.xMax/S-38;
        Y=(H-720+header)*.5f+(sh-safe.center.y*2)/S*.5f;
        canvas.scaleFactor=S;
        host=new GameObject("Page",typeof(RectTransform)).GetComponent<RectTransform>();
        host.SetParent(canvas.transform,false);
        host.anchorMin=Vector2.zero;host.anchorMax=Vector2.one;host.sizeDelta=Vector2.zero;
    }
    RectTransform DynamicHud(){
        var section=Element("HUD",0,0,W,H);
        section.gameObject.AddComponent<Canvas>();
        return section;
    }
    RectTransform Element(string name,float x,float y,float w,float h,Transform parent=null){
        var r=binding!=null?RowWidget(name):new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent?parent:host,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
        r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
    }
    Image Panel(float x,float y,float w,float h,int color,float alpha=1,Transform parent=null){
        var v=Widget<SurfaceImage>(Element("Panel",x,y,w,h,parent));
        v.color=C(color,alpha);v.raycastTarget=false;return v;
    }
    Text Txt(string str,float x,float y,float w,float h,int size,int color=-1,int weight=0,A align=A.MiddleLeft,Transform parent=null){
        var t=Widget<Text>(Element("Label",x,y,w,h,parent));
        t.font=weight==0?plain:weight==1?bold:heavy;
        if(page==Page.Monitor&&desktopFont&&OS.page>=OSPage.Desktop){
            t.font=desktopFont;
            t.alignByGeometry=true;
            t.fontStyle=weight>1?FontStyle.Bold:FontStyle.Normal;
        }
        t.fontSize=size;t.alignment=align;t.color=C(color<0?white:color);t.text=str;
        t.supportRichText=false;t.raycastTarget=false;
        t.resizeTextForBestFit=true;t.resizeTextMinSize=Mathf.Min(17,size);t.resizeTextMaxSize=size;
        return t;
    }
    RawImage PreviewImage(Texture2D icon,float x,float y,float size,Transform parent){
        var image=Widget<RawImage>(Element("Part preview",x,y,size,size,parent));
        image.texture=icon;image.raycastTarget=false;
        return image;
    }
    readonly System.Collections.Generic.Dictionary<string,Sprite> kit=new();
    Sprite UiSprite(string id){
        if(!kit.TryGetValue(id,out var sprite))kit[id]=sprite=Resources.Load<Sprite>("UI/"+id);
        return sprite;
    }
    Image Skin(Image image,string id,int tint=0xffffff,float opacity=1){
        image.sprite=UiSprite(id);
        image.type=image.sprite.border==Vector4.zero?Image.Type.Simple:Image.Type.Sliced;
        image.pixelsPerUnitMultiplier=1;
        image.color=C(tint,opacity);
        return image;
    }
    Image Slice(string id,float x,float y,float width,float height,Transform parent=null)=>
        Skin(Panel(x,y,width,height,0xffffff,1,parent),id);
    Image Tile(float x,float y,float w,float h,int c,float opacity=1,Transform parent=null,float radius=12){
        if(h>=40&&w>=48&&opacity>.65f)
            return Card(x,y,w,h,c==ink&&page!=Page.Monitor?dark:c,opacity,radius,-1,parent);
        var img=Panel(x,y,w,h,c,opacity,parent);
        img.sprite=corner;img.type=Image.Type.Sliced;img.pixelsPerUnitMultiplier=20/radius;
        return img;
    }
    Image Circle(float x,float y,float size,int c,float opacity=1,Transform parent=null){
        var img=Panel(x,y,size,size,c,opacity,parent);img.sprite=disc;return img;
    }
    Glyph Icon(Symbol shape,float x,float y,float size,int color,Transform parent=null){
        var g=Widget<Glyph>(Element(shape.ToString(),x,y,size,size,parent));
        if(binding!=null)g.SetVerticesDirty();
        g.symbol=shape;g.color=C(color);g.raycastTarget=false;return g;
    }
    Button ActionIcon(string name,Symbol symbol,float x,float y,float w,Action action,bool primary=false,bool enabled=true){
        var b=Btn("",x,y,w,w,action,primary,enabled);b.name=name;
        Icon(symbol,w*.26f,w*.26f,w*.48f,!enabled?muted:primary?onAccent:white,b.transform);
        return b;
    }
    Button Btn(string str,float x,float y,float w,float h,Action fn,bool primary=false,bool enabled=true,int size=23,string skin=null){
        var bg=Panel(x,y,w,h,mid);
        bg.name=str;bg.raycastTarget=true;
        var btn=Widget<Button>(bg.rectTransform);
        if(binding!=null)officeActions.Add(btn);
        btn.targetGraphic=bg;
        Widget<ButtonFeel>(bg.rectTransform);
        int fill=!enabled?dark:skin=="Danger"?stopRed:skin=="Success"?0x078259:primary?gold:mid;
        ActionFace(btn,fill,false,enabled&&(primary||skin is "Danger" or "Success"));
        var colors=btn.colors;colors.pressedColor=new Color(.77f,.81f,.89f);
        colors.highlightedColor=colors.selectedColor=Color.white;
        colors.disabledColor=new Color(.76f,.81f,.89f,.68f);colors.fadeDuration=.07f;btn.colors=colors;
        btn.navigation=new Navigation{mode=Navigation.Mode.None};
        btn.interactable=enabled;
        btn.onClick.AddListener(()=>{if(busy)return;if(fn!=Finish&&page!=Page.Options)fx.Play("ui_click");fn();});
        int fg=!enabled?muted:primary?onAccent:white;
        if(enabled&&skin is "Success" or "Danger")fg=0xffffff;
        if(str.Length>0)Txt(str,8,0,w-16,h,size,fg,1,A.MiddleCenter,bg.transform);
        return btn;
    }
    void Fade(float width){
        var v=Element("Shade",0,0,width,H).gameObject.AddComponent<RawImage>();
        v.texture=gradient;v.raycastTarget=false;
    }
    void MainChoice(string title,string detail,Symbol glyph,float x,float y,Action fn,bool active){
        var b=Btn("",x,y,486,104,fn,active);b.name=title;
        var t=b.transform;int fg=active?snow:white;
        if(active)BlueFace(b,17);else Tone((Image)b.targetGraphic,dark,mid,17,6);
        Tone(Panel(18,19,66,66,0,1,t),active?snow:blue,-1,15,0,false,.14f);
        Icon(glyph,34,35,34,active?fg:blue,t);
        Txt(title,103,12,321,44,30,fg,1,A.MiddleLeft,t);
        Txt(detail,104,55,327,35,20,active?fg:muted,0,A.MiddleLeft,t);
        Icon(Symbol.Next,434,37,30,fg,t);
    }
    void Menu(){
        Fade(W*.69f);
        float x=L+37;
        for(int i=0;i<3;i++){
            var slash=Panel(x+5+i*12,Y+81,7,23,blue,1-.22f*i);
            slash.transform.localRotation=Quaternion.Euler(0,0,-18);
        }
        Txt("СИМУЛЯТОР МАСТЕРСКОЙ",x+56,Y+72,423,40,19,muted,1);
        var title=Txt("PC CREATOR",x-6,Y+117,461,100,82,white,2);
        title.fontStyle=FontStyle.Italic;
        var cross=Txt("X",x+466,Y+110,94,110,94,blue,2);cross.fontStyle=FontStyle.Italic;
        bool started=career.Started;
        string summary=started?Workshop.Rooms[career.room]+"   /   "+career.Calendar+"   /   "+Money(career.balance):"От первого заказа до своей компании";
        MainChoice(started?"Продолжить карьеру":"Начать карьеру",summary,Symbol.Case,x,Y+264,()=>{if(started)Play(false);else NewCareer();},true);
        MainChoice(sandboxSlot.Blocked?"Новая песочница":"Песочница",sandboxSlot.Blocked?"Заменить повреждённую песочницу":"Свободная сборка без бюджета",Symbol.Cube,x,Y+382,()=>Play(true),false);
        var settings=Btn("",x,Y+507,235,74,()=>OpenSettings(Page.Menu));settings.name="Настройки";
        Tone((Image)settings.targetGraphic,mid);
        Icon(Symbol.Tools,22,22,30,blue,settings.transform);
        Txt("Настройки",69,0,157,74,23,white,1,A.MiddleLeft,settings.transform);
        var guide=Btn("",x+249,Y+507,237,74,()=>Go(Page.Help));guide.name="Как играть";
        Tone((Image)guide.targetGraphic,mid);
        Icon(Symbol.Book,22,22,30,blue,guide.transform);
        Txt("Как играть",69,0,156,74,23,white,1,A.MiddleLeft,guide.transform);
        Txt("PCX    /    v"+Application.version,x,Y+632,210,44,18,muted,1);
        if(updateBanner&&string.IsNullOrEmpty(saveWarning)){
            updateBanner=false;
            PlayerPrefs.SetInt("news080",1);PlayerPrefs.Save();
            var news=Slab(R-540,Y+599,540,84,dark,16);
            Icon(Symbol.Star,16,24,34,amber,news.transform);
            Txt("Новое в v0.8.0",66,6,456,34,21,white,2,A.MiddleLeft,news.transform);
            Txt("Рейтинг, VIP-заказы и фото • Настройки → Игра",66,38,456,37,17,muted,1,A.MiddleLeft,news.transform);
            Destroy(news.gameObject,8);
        }
        if(started)Tone((Image)Btn("Новая карьера",x+249,Y+616,237,62,NewCareer,false,true,21).targetGraphic,mid);
        Tone((Image)ActionIcon("Звук",sound?Symbol.Sound:Symbol.Mute,R-66,Y+32,66,()=>{sound=!sound;Save();Draw();}).targetGraphic,mid);
    }
    void BarSurface(float y,float height){
        Surface(Panel(-2,y,W+4,height,dark),dark,.96f,1,.04f,4);
    }
    void Top(string name){
        BarSurface(0,Y+95);
        Panel(0,Y+94,W,1,line);
        ActionIcon("Назад",Symbol.Back,L,Y+15,64,Back);
        Txt(name,L+88,Y+9,499,75,35,white,2);
        if(game!=null&&page!=Page.Options&&page!=Page.Help&&page!=Page.Create){
            if(!game.sandbox){
                Icon(Symbol.Day,R-412,Y+33,28,muted);
                Txt(game.Calendar,R-370,Y+11,137,69,24,white,1);
                Tile(R-222,Y+17,222,60,good,.12f);
                Icon(Symbol.Wallet,R-201,Y+33,28,good);
                Txt(Money(game.balance),R-165,Y+11,144,70,26,game.balance<0?danger:good,1,A.MiddleRight);
            }else Txt("Песочница",R-236,Y+13,236,63,23,blue,1,A.MiddleRight);
        }
    }
    void Heading(string label){
        Panel(0,0,W,H,ink,.986f);Top(label);
    }
    Page settingsOrigin;
    void OpenSettings(Page from){settingsOrigin=from;settingsTab=0;confirmReset=false;Go(Page.Options);}
    void Help(){
        Panel(0,0,W,H,ink);Top("Как играть");
        string[] titles={"Прогулка","Приём заказов","Сборка ПК","Развитие"};
        Symbol[] symbols={Symbol.Arrows,Symbol.Board,Symbol.Chip,Symbol.House};
        string[] details={"Двигайте джойстик слева и ведите пальцем по правой части экрана для обзора. На ПК используйте WASD и перетаскивание мышью.",
            "Возьмите заказ в Почте на личном ПК. Перенесите корпус и коробки с приёмки на верстак. В Аркаде доступна общая распаковка.",
            "Выберите деталь и коснитесь зелёного слота. Подключите задние кабели перед запуском. В Аркаде они подключаются автоматически.",
            "За каждые три заказа списываются аренда, зарплаты и проценты. На личном ПК доступны «Моя мастерская» и магазин. Перенесите свой ПК на верстак для апгрейда."};
        for(int i=0;i<4;i++){
            float w=(R-L-20)*.5f,x=L+i%2*(w+20),y=Y+118+i/2*242;
            Slab(x,y,w,222,dark,19);Slab(x+23,y+17,50,50,raised);
            Icon(symbols[i],x+33,y+27,30,blue);
            Txt(titles[i],x+91,y+16,w-117,52,29,white,1);
            Txt(details[i],x+26,y+77,w-55,125,21,white,0,A.UpperLeft);
        }
        Txt("В песочнице можно собирать бесплатно. Сохранения карьеры и песочницы разделены.",L,Y+617,R-L,64,22,muted);
    }
}
