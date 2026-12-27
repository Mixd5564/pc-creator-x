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
        {0xf1f5f9,0x0b1120,0x131c31,0x1b263b,0x94a3b8,0x2563eb,0x38bdf8,0x303a50,0xffffff,0x60a5fa},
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
        corner=Shape(64,20);disc=Shape(128,64);Tint();
    }
    void Layout(){
        if(host){
            host.gameObject.SetActive(false);
            if(Application.isPlaying)Destroy(host.gameObject);else DestroyImmediate(host.gameObject);
        }
        int sw=cam.pixelWidth,sh=cam.pixelHeight;
        var safe=cam.targetTexture?new Rect(0,0,sw,sh):Screen.safeArea;
#if UNITY_EDITOR
        if(cam.targetTexture&&insetPreview)safe=new Rect(82,27,sw-113,sh-40);
#endif
        if(safe.width<1||safe.height<1) safe=new Rect(0,0,sw,sh);
        S=Mathf.Min(safe.width/1280,safe.height/720);
        W=sw/S;H=sh/S;
#if UNITY_EDITOR
        PreviewSafe=new Rect(safe.x/S,safe.y/S,safe.width/S,safe.height/S);
#endif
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
    Text Txt(string str,float x,float y,float w,float h,int size,int color=-1,int weight=0,A align=A.MiddleLeft,Transform parent=null){
        var t=Element("Label",x,y,w,h,parent).gameObject.AddComponent<Text>();
        t.font=weight==0?plain:weight==1?bold:heavy;
        if(page==Page.Monitor&&desktopFont&&OS.page>=OSPage.Desktop){
            t.font=desktopFont;
            t.fontStyle=weight>1?FontStyle.Bold:FontStyle.Normal;
        }
        t.fontSize=size;t.alignment=align;t.color=C(color<0?white:color);t.text=str;
        t.supportRichText=false;t.raycastTarget=false;
        t.resizeTextForBestFit=true;t.resizeTextMinSize=Mathf.Min(17,size);t.resizeTextMaxSize=size;
        return t;
    }
    RawImage PreviewImage(Texture2D icon,float x,float y,float size,Transform parent){
        var image=Element("Part preview",x,y,size,size,parent).gameObject.AddComponent<RawImage>();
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
    // Share the rounded edge and one-pixel highlight across all slate panels.
    readonly System.Collections.Generic.Dictionary<int,Sprite> surfaces=new();
    void Slate(Image image,int fill,float opacity){
        if(!surfaces.TryGetValue(fill,out var sprite)){
            const int size=64;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            Color body=C(fill),edge=fill==gold?C(0x60a5fa):Color.Lerp(body,C(0x94a3b8),.22f);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                var d=new Vector2(Mathf.Max(0,Mathf.Abs(x-31.5f)-16),Mathf.Max(0,Mathf.Abs(y-31.5f)-16));
                float inset=16-d.magnitude;
                var color=Color.Lerp(body,edge,Mathf.Clamp01(1.7f-Mathf.Min(inset,Mathf.Min(31.5f-Mathf.Abs(x-31.5f),31.5f-Mathf.Abs(y-31.5f)))));
                color.a=Mathf.Clamp01(inset+.5f);
                tex.SetPixel(x,y,color);
            }
            tex.Apply(false,true);
            surfaces[fill]=sprite=Sprite.Create(tex,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*18);
        }
        image.sprite=sprite;image.type=Image.Type.Sliced;image.color=C(0xffffff,opacity);
    }
    void CardSkin(Image image,float opacity=1){
        if(theme==0)Slate(image,dark,opacity);
        else Skin(image,"Neutral",dark,opacity);
    }
    Image Tile(float x,float y,float w,float h,int c,float opacity=1,Transform parent=null,float radius=16){
        var img=Panel(x,y,w,h,c,opacity,parent);
        if(page!=Page.Monitor&&h>=40&&w>=48&&opacity>.8f){
            if(theme==0&&(c==dark||c==ink||c==mid||c==gold))
                Slate(img,c==ink?dark:c,c==ink?Mathf.Min(.94f,opacity):opacity);
            else Skin(img,"Neutral",c,opacity);
            return img;
        }
        img.sprite=corner;img.type=Image.Type.Sliced;img.pixelsPerUnitMultiplier=20/radius;
        return img;
    }
    Image Circle(float x,float y,float size,int c,float opacity=1,Transform parent=null){
        var img=Panel(x,y,size,size,c,opacity,parent);img.sprite=disc;return img;
    }
    Glyph Icon(Symbol shape,float x,float y,float size,int color,Transform parent=null){
        var g=Element(shape.ToString(),x,y,size,size,parent).gameObject.AddComponent<Glyph>();
        g.symbol=shape;g.color=C(color);g.raycastTarget=false;return g;
    }
    Button ActionIcon(string name,Symbol symbol,float x,float y,float w,Action action,bool primary=false,bool enabled=true){
        var b=Btn("",x,y,w,w,action,primary,enabled);b.name=name;
        Icon(symbol,w*.26f,w*.26f,w*.48f,!enabled?muted:primary?onAccent:white,b.transform);
        return b;
    }
    Button Btn(string str,float x,float y,float w,float h,Action fn,bool primary=false,bool enabled=true,int size=23,string skin=null){
        var bg=Tile(x,y,w,h,enabled?(primary?gold:mid):dark);
        bg.name=str;bg.raycastTarget=true;
        var btn=bg.gameObject.AddComponent<Button>();
        btn.targetGraphic=bg;
        bg.gameObject.AddComponent<ButtonFeel>();
        if(skin=="Danger"&&enabled)Slate(bg,danger,1);
        var colors=btn.colors;colors.pressedColor=new Color(.83f,.83f,.86f);colors.fadeDuration=.07f;btn.colors=colors;
        btn.navigation=new Navigation{mode=Navigation.Mode.None};
        btn.interactable=enabled;
        btn.onClick.AddListener(()=>{if(busy)return;if(fn!=Finish&&page!=Page.Options)fx.Play("ui_click");fn();});
        int fg=!enabled?muted:primary?onAccent:white;
        if(enabled&&skin=="Success")fg=onAccent;
        if(enabled&&skin=="Danger")fg=0xffffff;
        if(str.Length>0)Txt(str,8,0,w-16,h,size,fg,1,A.MiddleCenter,bg.transform);
        return btn;
    }
    void Fade(float width){
        var v=Element("Shade",0,0,width,H).gameObject.AddComponent<RawImage>();
        v.texture=gradient;v.raycastTarget=false;
    }
    void MainChoice(string title,string detail,Symbol glyph,float x,float y,Action fn,bool active){
        var b=Btn("",x,y,486,104,fn,active);b.name=title;
        var t=b.transform;int fg=active?onAccent:white;
        Tile(18,19,66,66,active?onAccent:blue,active?.088f:.14f,t,15);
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
        var cross=Txt("X",x+451,Y+110,94,110,94,blue,2);cross.fontStyle=FontStyle.Italic;
        bool started=career.Started;
        string summary=started?Workshop.Rooms[career.room]+"   /   "+career.Calendar+"   /   "+Money(career.balance):"От первого заказа до своей компании";
        MainChoice(started?"Продолжить карьеру":"Начать карьеру",summary,Symbol.Case,x,Y+264,()=>{if(started)Play(false);else NewCareer();},true);
        MainChoice("Песочница","Свободная сборка без бюджета",Symbol.Cube,x,Y+382,()=>Play(true),false);
        var settings=Btn("",x,Y+507,235,74,()=>OpenSettings(Page.Menu));settings.name="Настройки";
        Icon(Symbol.Tools,22,22,30,white,settings.transform);
        Txt("Настройки",69,0,157,74,23,white,1,A.MiddleLeft,settings.transform);
        var guide=Btn("",x+249,Y+507,237,74,()=>Go(Page.Help));guide.name="Как играть";
        Icon(Symbol.Book,22,22,30,white,guide.transform);
        Txt("Как играть",69,0,156,74,23,white,1,A.MiddleLeft,guide.transform);
        Txt("PCX    /    v"+Application.version,x,Y+632,210,44,18,muted,1);
        if(started)Btn("Новая карьера",x+249,Y+616,237,62,NewCareer,false,true,21);
        ActionIcon("Звук",sound?Symbol.Sound:Symbol.Mute,R-66,Y+32,66,()=>{sound=!sound;Save();Draw();});
    }
    void BarSurface(float y,float height){
        Panel(0,y,W,height,ink,.98f);
        if(theme==0)Panel(0,y,W,height,dark,.72f);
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
        Heading("Как играть");
        string[] titles={"Прогулка","Приём заказов","Сборка ПК","Развитие"};
        Symbol[] symbols={Symbol.Arrows,Symbol.Board,Symbol.Chip,Symbol.House};
        string[] details={"Двигайте джойстик слева и ведите пальцем по правой части экрана для обзора. На ПК используйте WASD и перетаскивание мышью.",
            "Возьмите заказ в Почте на личном ПК. Перенесите корпус и коробки с приёмки на верстак. В Аркаде доступна общая распаковка.",
            "Выберите деталь и коснитесь зелёного слота. Подключите задние кабели перед запуском. В Аркаде они подключаются автоматически.",
            "За каждые три заказа списываются аренда, зарплаты и проценты. На личном ПК доступны «Моя мастерская» и магазин. Перенесите свой ПК на верстак для апгрейда."};
        for(int i=0;i<4;i++){
            float w=(R-L-20)*.5f,x=L+i%2*(w+20),y=Y+118+i/2*242;
            Tile(x,y,w,222,dark);Icon(symbols[i],x+26,y+25,34,accentText);
            Txt(titles[i],x+82,y+16,w-105,52,29,white,1);
            Txt(details[i],x+26,y+77,w-55,123,22,muted,0,A.UpperLeft);
        }
        Txt("В песочнице можно собирать бесплатно. Сохранения карьеры и песочницы разделены.",L,Y+617,R-L,64,22,muted);
    }
}
