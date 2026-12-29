using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using A=UnityEngine.TextAnchor;

public partial class PCGame
{
    enum LoadTarget {Startup,Career,Sandbox,Menu}
    static readonly string[] tips={
        "Тепловизор покажет, какой компонент перегревается под нагрузкой.",
        "При чёрном экране проверьте POST-код на плате и послушайте спикер.",
        "Нажмите F2 или Delete при запуске ПК, чтобы открыть BIOS.",
        "В Legacy BIOS и UEFI проверьте порядок загрузки перед установкой системы.",
        "Профиль XMP меняет частоту памяти. Проверьте стабильность в Bench3D.",
        "Снижайте напряжение в TuneX понемногу и проверяйте ПК после каждого шага.",
        "У VIP-заказов есть особые условия. Сверьтесь с письмом перед сдачей ПК.",
        "В фоторежиме коснитесь кадра, чтобы скрыть панель управления.",
        "Свет в гараже и над верстаком включается отдельными выключателями.",
        "Для тихой сборки проверьте кривую вентиляторов и шум под нагрузкой.",
        "Включите «Карточку ПК» в фоторежиме, чтобы сохранить характеристики на снимке.",
        "Перед апгрейдом видеокарты проверьте запас мощности блока питания."
    };
    LoadTarget destination;
    const float MinimumLoad=2f,FadeIn=.18f,FadeOut=.28f;
    bool loading,isReady,synchronousPreview;
    int tipIndex=-1;
    float elapsedLoad,loadProgress,tipAge,fadeAge;
    CanvasGroup curtain;
    Text loadStatus,tipLine,loadPercent;
    RectTransform loadFill,glint;
#if UNITY_EDITOR
    public bool Loading=>loading;
    public float LoadTime=>elapsedLoad;
    public int Unloads {get;private set;}
    public bool ViewReady(bool menu)=>!loading&&cam.enabled&&rig.ShowcaseActive==menu&&rig.GarageActive!=menu&&
        objective.gameObject.activeSelf!=menu&&page==(menu?Page.Menu:Page.Room);
    public void PreviewReturn()=>BeginLoad(LoadTarget.Menu);
#endif
    void BeginLoad(LoadTarget target,bool simulate=false){
        if(loading)return;
        loading=true;isReady=false;destination=target;
        elapsedLoad=fadeAge=loadProgress=tipAge=0;
        float c=(L+R)/2,y=Y;
        var cover=Panel(0,0,W,H,0xffffff,1,canvas.transform);
        cover.rectTransform.anchorMin=Vector2.zero;cover.rectTransform.anchorMax=Vector2.one;
        cover.rectTransform.offsetMin=cover.rectTransform.offsetMax=Vector2.zero;
        cover.sprite=Resources.Load<Sprite>("LoadingGrid");
        cover.name="Загрузка";cover.raycastTarget=true;
        curtain=cover.gameObject.AddComponent<CanvasGroup>();
        curtain.alpha=0;
        var root=cover.transform;
        for(int i=0;i<3;i++)Panel(c-177+i*12,y+148,7,23,0x52dbff,1-.21f*i,root).transform.localRotation=Quaternion.Euler(0,0,-18);
        Txt("СИМУЛЯТОР МАСТЕРСКОЙ",c-125,y+139,320,40,19,0xbce7ff,1,A.MiddleLeft,root);
        Txt("PC CREATOR",c-348,y+192,510,118,92,0xf6fbff,2,A.MiddleLeft,root).fontStyle=FontStyle.Italic;
        Txt("X",c+176,y+182,84,133,104,0x40dbff,2,A.MiddleLeft,root).fontStyle=FontStyle.Italic;
        Slab(c+269,y+231,93,37,0x193e6b,18,root);
        Txt("v"+Application.version,c+269,y+231,93,37,18,0xa0eeff,1,A.MiddleCenter,root);
        loadStatus=Txt(target==LoadTarget.Startup?"Загрузка каталога…":target==LoadTarget.Menu?"Возврат в меню…":"Подготовка мастерской…",
            c-370,y+358,607,52,22,0xe2e8f0,1,A.MiddleLeft,root);
        loadPercent=Txt("0%",c+242,y+350,128,63,34,0x74e8ff,2,A.MiddleRight,root);
        Slab(c-374,y+420,748,24,0x061124,12,root);
        Slab(c-370,y+424,740,16,0x1d3858,8,root);
        loadFill=Tone(Panel(c-370,y+424,1,16,cyan,1,root),0x197ae8,0x4fe9ff,8,7,true).rectTransform;
        glint=Slab(0,2,1,12,0x83f3ff,6,loadFill).rectTransform;
        var spark=Tone(Panel(0,0,1,1,snow,1,glint),0xbfffff,0xffffff,4,8,true).rectTransform;
        spark.anchorMin=new Vector2(.31f,.22f);spark.anchorMax=new Vector2(.69f,.78f);
        spark.offsetMin=spark.offsetMax=Vector2.zero;
        var hint=Tone(Panel(c-370,y+510,740,108,0,1,root),0x0d1a30,0x122640,16,6);
        Slab(0,14,4,80,0x36d5ff,2,hint.transform);
        Slab(24,25,57,57,0x123859,15,hint.transform);
        Icon(Symbol.Chip,35,36,35,0x64e4ff,hint.transform);
        Txt("СОВЕТ",102,12,480,29,16,0x65dcff,1,A.MiddleLeft,hint.transform);
        if(tipIndex<0)tipIndex=Random.Range(0,tips.Length);
        tipLine=Txt(tips[tipIndex],102,39,610,54,20,0xe8f2ff,0,A.MiddleLeft,hint.transform);
        tipIndex=(tipIndex+1)%tips.Length;
        if(!synchronousPreview)StartCoroutine(Prepare());
        else{
            // The screenshot runner advances the same clock inside one editor callback.
            var steps=Prepare();
            while(steps.MoveNext())AdvanceLoad(.02f);
            if(!simulate){
                for(int i=0;i<160&&loading;i++)AdvanceLoad(.02f);
                if(loading)throw new System.TimeoutException("Loading");
            }
        }
    }

    IEnumerator Prepare(){
        while(elapsedLoad<FadeIn)yield return null;
        cam.enabled=false;
        RetirePage();
        if(destination==LoadTarget.Startup){
            InitGraphics();_=PartCatalog.All;
            loadStatus.text="Настройка звука…";yield return null;
            fx=new SoundFX(gameObject);
            loadStatus.text="Чтение сохранения…";yield return null;
            LoadState();loadStatus.text="Подготовка мастерской…";yield return null;
            rig=new Rig(cam);ApplyRoomQuality();objective=Garage.CreateMarker(transform);
        }else{
            objective.gameObject.SetActive(false);
            rig.SuspendViews();
            benchScene?.Dispose();benchScene=null;
            if(parking)Destroy(parking.gameObject);
            parking=null;officePools.Clear();
            stick=look=assemblyTouch=null;
            yield return null; // Destroy is deferred to the end of the frame.
            if(!synchronousPreview){
                yield return Resources.UnloadUnusedAssets();
                System.GC.Collect();
#if UNITY_EDITOR
                Unloads++;
#endif
            }
        }
        bool menu=destination==LoadTarget.Startup||destination==LoadTarget.Menu;
        if(menu)Go(Page.Menu);else EnterWorkshop(destination==LoadTarget.Sandbox);
        curtain.transform.SetAsLastSibling();
        loadStatus.text=menu?"Подготовка главного меню…":"Подготовка мастерской…";
        // Draw has bound the destination lights, sources, HUD and pooled widgets.
        Canvas.ForceUpdateCanvases();
        yield return null;
        isReady=true;
    }
    void AdvanceLoad(float dt){
        if(!loading)return;
        // Don't count a scene-load stall or an Android resume as visible animation time.
        dt=Mathf.Min(.05f,dt);
        elapsedLoad+=dt;tipAge+=dt;
        fx?.Tick(dt);
        if(tipAge>4){
            tipAge=0;tipLine.text=tips[tipIndex];tipIndex=(tipIndex+1)%tips.Length;
        }
        float target=Mathf.Min(isReady?1:.94f,Mathf.SmoothStep(0,1,elapsedLoad/MinimumLoad));
        loadProgress=Mathf.MoveTowards(loadProgress,target,dt*1.6f);
        float width=Mathf.Max(1,740*loadProgress);
        loadFill.sizeDelta=new Vector2(width,16);
        float sweep=Mathf.Repeat(elapsedLoad*1.27f,1);
        float span=Mathf.Min(62,width)*Mathf.Sin(Mathf.PI*sweep);
        glint.sizeDelta=new Vector2(span,12);
        glint.anchoredPosition=new Vector2((width-span)*sweep,-2);
        loadPercent.text=percentText[loadProgress==1?100:Mathf.Min(99,Mathf.RoundToInt(100*loadProgress))];
        if(elapsedLoad<FadeIn){
            curtain.alpha=Mathf.SmoothStep(0,1,elapsedLoad/FadeIn);return;
        }
        if(!isReady||elapsedLoad<MinimumLoad||loadProgress<1){
            curtain.alpha=1;cam.enabled=false;return;
        }
        if(fadeAge==0)cam.enabled=page!=Page.Monitor;
        fadeAge+=dt;
        curtain.alpha=1-Mathf.SmoothStep(0,1,fadeAge/FadeOut);
        if(fadeAge<FadeOut)return;
        loading=false;
        curtain.gameObject.SetActive(false);
        Destroy(curtain.gameObject);
    }
}
