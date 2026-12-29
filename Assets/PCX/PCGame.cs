using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using A=UnityEngine.TextAnchor;

public partial class PCGame : MonoBehaviour
{
    enum Page {Menu,Options,Help,Bench,Receipt,Room,Pause,Create,Monitor,NoSignal}
    Page page;
    Workshop career,free,game;
    bool busy,pending,pro;
    readonly Haptics vibration=new Haptics();
    int width,height,profit,finished,paid,charges,expense;
    string notice="";
    Rig rig;
    Camera cam;
    Image bar;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){
        if(SceneManager.GetActiveScene().name=="Workshop")new GameObject("PC Creator X").AddComponent<PCGame>().Init();
    }
    public static Workshop Load(string key)=>new SaveSlot(key).Read();
    void Init(){
#if UNITY_EDITOR
        synchronousPreview=Application.isBatchMode&&UnityEditor.SessionState.GetBool("PCX.capture",false);
#endif
        cam=Camera.main;InitUI();Layout();
        BeginLoad(LoadTarget.Startup);
    }
    void LoadState(){
        vibration.Load();
        mix.Load();
        difficulty=(AssemblyDifficulty)Mathf.Clamp(PlayerPrefs.GetInt("difficulty",PlayerPrefs.GetInt("manual",1)),0,2);
        career=careerSlot.Read();free=sandboxSlot.Read();free.sandbox=true;CheckSlots();
        updateBanner=Persistent&&careerSlot.UpgradingFromSeven&&!PlayerPrefs.HasKey("news080");
        progress=new CareerProgress();progress.Record(career);
        career.SetDifficulty(difficulty);free.SetDifficulty(difficulty);
        sensitivity=Mathf.Clamp(PlayerPrefs.GetInt("lookPercent",50*Mathf.Clamp(PlayerPrefs.GetInt("speed",1),0,2)),0,100);
    }
    void Play(bool sandbox){
        BeginLoad(sandbox?LoadTarget.Sandbox:LoadTarget.Career);
    }
    void EnterWorkshop(bool sandbox){
        catalogFilter=0;storeScroll=1;compatibleOnly=false;
        if(sandbox&&sandboxSlot.Blocked){sandboxSlot.ConfirmReplacement();free=new Workshop{sandbox=true}.EnableCatalog();}
        game=sandbox?free:career;
        if(sandbox&&game.job<0)game.StartJob(0);
        rig.living.kitchen.Reset();
        SpawnPlayer();Go(Page.Room);
    }
    void Go(Page p){
        if(p!=Page.NoSignal)signalReason=null;
        if(p==Page.Menu&&page!=Page.Menu)SaveNow();
        thermal=false;
        if(page==Page.Monitor&&p!=Page.Monitor&&game?.os?.page==OSPage.Bios)OS.Boot();
        if(page==Page.Room&&p!=Page.Room&&game!=null&&!game.localPC)game.Layout.Return();
        if(p!=Page.Bench)rearMode=deskMode=false;
        if(home!=null&&p!=Page.Monitor&&p!=Page.Bench){
            game.os.Shutdown();game=home;home=null;caseOpen=false;
        }
        bool switchView=(page==Page.Room||p==Page.Room||page==Page.Menu||p==Page.Menu)&&page!=p;
        movement=velocity=Vector2.zero;confirmCancel=false;startOpen=minimized=false;
        inspected=-1;pending=false;notice="";page=p;rig.ResetCamera(p==Page.Bench);orderOpen=false;
        componentList=summaryOpen=false;
        Draw();
        if(switchView&&!Application.isBatchMode&&!loading){
            var shade=Panel(0,0,W,H,0x080a11,.8f);
            shade.CrossFadeAlpha(0,.19f,true);
            Destroy(shade.gameObject,.24f);
        }
    }
    void Back(){
        if(busy||loading)return;
        if(importOpen){importOpen=false;Draw();return;}
        if(page==Page.Menu&&ReleaseVisible){Later();return;}
        if(rig.photo){ExitPhoto();return;}
        if(showNews){showNews=false;Draw();return;}
        if(page==Page.Options&&confirmReset){confirmReset=false;Draw();return;}
        if(page==Page.Monitor&&OS.page==OSPage.Bios){ExitFirmware();return;}
        if(page==Page.Monitor&&startOpen){startOpen=false;Draw();return;}
        if(thermal){ThermalSwitch();return;}
        if(page==Page.Bench&&rearMode&&!deskMode){rearMode=false;rig.QuickView(0);Draw();return;}
        if(page==Page.Bench&&pending&&!confirmCancel){pending=false;game.pick=null;notice="";Draw();return;}
        if(inspecting){EndInspection();return;}
        if(confirmRest){confirmRest=false;Draw();return;}
        if(confirmCancel){confirmCancel=false;Draw();return;}
        switch(page){
            case Page.Monitor:Go(game.localPC?Page.Room:Page.Bench);break;
            case Page.Menu:Application.Quit();break;
            case Page.Options:Save();Go(settingsOrigin);break;
            case Page.Room:Go(Page.Pause);break;
            case Page.Pause:case Page.Receipt:case Page.Bench:case Page.NoSignal:Go(Page.Room);break;
            default:Go(Page.Menu);break;
        }
    }
    float Center=>page==Page.Menu?.7f:page==Page.Bench?(L+R)*.5f/W:.5f;
    Text clockHud;
    int clockHour;
    void Draw(){
        clockHud=null;
        rig.StopThermal();
        if(benchScene!=null&&(page!=Page.Monitor||minimized||game?.os?.operation!=OSOperation.Benchmark))
            benchScene.Stop();
        movement=Vector2.zero;
        width=Screen.width;height=Screen.height;bar=null;StopSpray();SyncAudio();
        applying=false;assemblyTouch=null;
        Layout();
        bool walking=page==Page.Room||page==Page.Pause;
        cam.enabled=!loading&&page!=Page.Monitor;
        rig.EnterGarage(walking,page!=Page.Bench&&page!=Page.Monitor&&!walking);
        objective.gameObject.SetActive(page==Page.Room);
        bool atPC=(walking||page==Page.Bench||page==Page.Monitor)&&game!=null&&game.job>=0;
        rig.running=!atPC||game.os.Powered;
        rig.Monitor(atPC?game.os:null,page==Page.Bench&&!thermal&&!game.localPC&&!game.Cleaning&&(game.Ready||game.Service||game.Repair&&!game.Working),atPC&&!game.os.NoVideo?Wallpaper:null);
        var owner=home??game;
        if(owner!=null)rig.switches[0].SetHour(rig.photo?hours[photoPhase]:owner.SkyHour);
        if(owner!=null&&rearMode)owner.Layout.SyncPorts(owner);
        bool inWorkshop=walking||page==Page.Bench||page==Page.Monitor;
        rig.Arrange(inWorkshop?owner:null,walking,page==Page.Bench||page==Page.Monitor,
            inWorkshop?Background(owner.Personal.disk.wallpaper):null,(page==Page.Bench||page==Page.Monitor)&&game.localPC);
        rig.RouteCords(inWorkshop?owner:null,rearMode);
        if(atPC)ShowOrder();else rig.Show(9);
        if(atPC&&game.Cleaning)rig.DisplayDust(game);
        if(rig.photo){
            rig.Controls(game,false,false,false,upgradeSlot);
            if(game.localPC||game.openClient)rig.OpenPersonal(game.localPC?caseOpen:true);
            rig.PreviewPart(null,upgradeSlot,pro);
            rig.PostIndicator(null);
            fpsLabel=null;
            PhotoUI();
            rig.Tick(Center,false);
            return;
        }
        switch(page){
            case Page.Room:if(inspecting)InspectHud();else {Room();WalkFrame(0);}break;
            case Page.Pause:WalkFrame(0);Pause();break;
            case Page.Menu:Menu();RecoveryNotice();UpdatePanel();break;
            case Page.Create:CareerSetup();break;
            case Page.Options:Options();break;
            case Page.Help:Help();break;
            case Page.Bench:if(thermal)ThermalHud();else if(rearMode)RearUI();else if(game.localPC)PersonalBench();else Bench();break;
            case Page.Monitor:MonitorUI();break;
            case Page.NoSignal:SignalUI();break;
            case Page.Receipt:Receipt();break;
        }
        clockHour=owner?.DisplayHour??9;
        FpsOverlay();AmbientHud();
        bool bench=page==Page.Bench&&!confirmCancel;
        rig.benchView=page==Page.Bench;
        rig.Controls(atPC?game:null,bench&&!rearMode&&!thermal,pending,notice!="",upgradeSlot);
        if(bench&&game.localPC)rig.OpenPersonal(caseOpen&&!rearMode);
        if(bench&&!game.localPC&&game.openClient)rig.OpenPersonal(true);
        if(bench&&!rearMode&&!thermal){
            PhotoButton();
            DiagnosticTools();
            BuildSummary();
            if(!pending&&!orderOpen&&!game.Working&&!game.Cleaning&&!summaryOpen)ComponentMenu(owner);
        }
        rig.PanelState(bench&&!rearMode&&(game.localPC?caseOpen:game.openClient||!game.GlassOn));
        rig.PreviewPart(bench&&pending&&!rearMode?game:null,upgradeSlot,pro);
        rig.PostIndicator(bench&&!thermal&&!rearMode&&!game.localPC&&!game.Working?game:null);
        rig.Tick(Center,page==Page.Menu,walking);TrackPorts();
        if(thermal){rig.StartThermal(game);ThermalFrame();}
        if(confirmCancel)CancelPrompt(owner);else ToolTip();
        MusicToast();
    }
    void Update(){
        if(loading){AdvanceLoad(Time.unscaledDeltaTime);return;}
        if(rig==null)return;
        fx.Tick(Time.unscaledDeltaTime);
        TickMusicToast(Time.unscaledDeltaTime);
        Flush();
        MeasureFps();
        if(game?.os?.Powered==true)fx.UpdateFan(game,Time.unscaledDeltaTime);
        if((width!=Screen.width||height!=Screen.height)&&!busy)Draw();
        var keyboard=Keyboard.current;
        if(keyboard!=null){
            if(page==Page.Monitor&&OS.Starting&&(keyboard.f2Key.wasPressedThisFrame||keyboard.deleteKey.wasPressedThisFrame))EnterBios();
            else if(page==Page.Monitor&&OS.page==OSPage.Bios&&keyboard.f10Key.wasPressedThisFrame)SaveFirmware();
            else if(keyboard.escapeKey.wasPressedThisFrame)Back();
        }
        if(rig.photo){rig.Tick(Center,false);return;}
        if(page==Page.Pause||page==Page.Room&&(confirmRest||busy))return;
        if(page==Page.Room||page==Page.Bench||page==Page.Monitor){
            var owner=home??game;
            owner.AdvanceSky(Time.unscaledDeltaTime);
            rig.switches[0].SetHour(owner.SkyHour);
            if(clockHud&&clockHour!=owner.DisplayHour){
                clockHour=owner.DisplayHour;
                clockHud.text=owner.WorkTime;
            }
            fx.Atmosphere(Time.unscaledDeltaTime,owner.SkyHour,page==Page.Bench,page==Page.Monitor,cam.transform.position.magnitude);
            owner.SpendEnergy(Time.unscaledDeltaTime);
            if(game.localPC)game.energySeconds=owner.energySeconds;
            EnergyTimer(owner);
            rig.living.kitchen.Tick(Time.unscaledDeltaTime,fx);
        }
        if(game?.os!=null&&(game.os.Starting||game.os.Busy||game.os.TimedBios(game)))AdvanceOS(Time.unscaledDeltaTime);
        if(page==Page.Room){
            if(inspecting)return;
            rig.Tick(Center,false,true);WalkFrame(Time.unscaledDeltaTime);return;
        }
        if(page==Page.Bench&&!busy&&!confirmCancel){
            rig.MoveCamera(Time.unscaledDeltaTime);
            ApplyPaste(Time.unscaledDeltaTime);
            if(airGesture)Spray(Time.unscaledDeltaTime);
        }
        if(page==Page.Monitor)return;
        rig.Tick(Center,page==Page.Menu);TrackPorts();
        if(thermal)ThermalFrame();
    }
    static string Money(int sum)=>sum<0?"−$"+(-sum):"$"+sum;
    void Choose(bool high){
        inspected=-1;pro=high;
        notice="";
        if(game.Part!=8&&game.Part!=2){pending=true;Draw();}else Apply();
    }
    void Apply(){
        bool pasteStep=game.job==0&&game.Part==2;
        if(!game.Fit(pro)){fx.Play("ui_error");notice=game.Problem(pro);Draw();return;}
        if(!pasteStep)vibration.Pulse(15);
        fx.Play(pasteStep?"paste_apply":"part_snap");Changed();
    }
    bool confirmCancel;
    void ShowOrder(){
        int j=game.job;
        rig.Show(j==0?game.step:9,j==4&&game.step==0&&!game.originalGpu,game.choice,game);
    }
    bool orderOpen;
    float guideWidth;
    float ShelfTop=>Y+(rig.shelf?524:610);
    void Views(){
        string[] labels={"Спереди","Сзади","Крупно","Кабели"};
        Symbol[] symbols={Symbol.Cube,Symbol.Turn,Symbol.Zoom,Symbol.Usb};
        for(int i=0;i<4;i++){
            int id=i;
            bool cables=id==3;
            if(cables&&(game.Working||pending||orderOpen))continue;
            var view=Btn("",L,Y+94+i*70,110,62,()=>{
                if(cables){rearMode=true;notice="";rig.QuickView(1);}
                else if(id==0&&rig.preset<0)rig.ResetCamera(true);
                else rig.QuickView(id);
                inspected=-1;Draw();
            });
            view.name=cables?"Задние кабели":labels[i];
            bool selected=rig.preset==i;
            ActionFace(view,selected?primary:dark,selected,selected,12,.96f);
            int tint=selected?0xffffff:cables&&!OS.AllConnected?accentText:white;
            Icon(symbols[i],42,5,26,tint,view.transform);
            Txt(labels[i],2,31,106,27,17,tint,1,A.MiddleCenter,view.transform);
        }
    }
    void Bench(){
        rig.shelf=game.Hardware&&!game.Ready&&game.action==AssemblyAction.Select;
        float bottom=ShelfTop;
        rig.viewCenter=(Y+76+bottom)/(2*H);
        rig.viewSpan=(bottom-Y-76)/H;
        if(!confirmCancel)BenchInput(bottom);
        BarSurface(0,Y+76);
        ActionIcon("Назад",Symbol.Back,L,Y+9,57,Back);
        Txt(game.JobTitle,L+74,Y+6,221,62,21,white,1).resizeTextMinSize=16;
        if(game.Hardware){
            BuildProgress();
        }else{
            Panel(L+311,Y+19,1,38,muted,.4f);
            Icon(Symbol.Day,L+341,Y+24,26,accentText);
            Txt(game.Calendar,L+378,Y+6,200,62,21,white,1);
        }
        if(game.sandbox&&game.Catalog&&!pending){
            Btn(game.CurrentYear+"   ›",R-399,Y+10,146,55,()=>{
                game.SetSandboxYear(PartCatalog.Years[(game.EraIndex+1)%6]);Changed();
            }).name="Эпоха сборки";
        }
        if(!game.sandbox){
            Surface(Panel(R-417,Y+14,167,48,0x06372f),0x06372f,.81f,24,.02f,0,0x20966a).name="Баланс";
            Icon(Symbol.Wallet,R-404,Y+24,28,0x5ce0ae);
            Txt(Money(game.balance),R-362,Y+7,120,62,24,game.balance<0?0xff9999:0x9ae9c6,1);
        }
        var badge=Btn("",R-235,Y+10,235,55,()=>{orderOpen=!orderOpen;summaryOpen=componentList=false;Draw();});
        badge.name="Заказ";
        ActionFace(badge,mid,orderOpen);
        Icon(Symbol.Board,13,13,28,accentText,badge.transform);
        Txt(game.resale?"На продажу":game.sandbox?"Песочница":"Работа  "+Money(game.Catalog&&!game.legacyOrder?game.Labor(game.job):game.Fee(game.job)),50,0,144,55,20,white,1,A.MiddleLeft,badge.transform);
        Icon(orderOpen?Symbol.Up:Symbol.Down,197,17,21,accentText,badge.transform);

        Views();
        if(game.Hardware){
            var undo=Btn("",L,bottom-89,109,69,()=>{game.Undo();vibration.Pulse(15);Changed();},false,game.CanUndo);
            undo.name="Снять";
            Icon(Symbol.Undo,11,22,25,game.CanUndo?white:muted,undo.transform);
            Txt("Снять",42,0,62,69,17,game.CanUndo?white:muted,1,A.MiddleLeft,undo.transform);
        }
        if(!game.Cleaning&&!game.Working&&!pending&&!summaryOpen&&!componentList&&!orderOpen){
            if(OS.Powered&&!orderOpen&&!pending)RGBButton(R-211,bottom-155,211,false);
            var power=Btn("",R-211,bottom-86,211,65,PowerMonitor,game.os.Powered);
            power.name="Питание / Монитор";
            Icon(Symbol.Power,15,17,31,game.os.Powered?onAccent:blue,power.transform);
            Txt("Монитор",57,0,140,65,23,game.os.Powered?onAccent:white,1,A.MiddleLeft,power.transform);
        }
        BarSurface(bottom,H-bottom);
        Panel(0,bottom,W,2,line);
        if(rig.shelf){
            if(game.Part==3)RamControls(bottom);
            else if(game.Part==8)CableButton(L,bottom+62,221);
            else {
                Txt(pending?"ВЫБРАНО":"ВЫБОР ДЕТАЛИ",L,bottom+23,224,32,17,accentText,1);
                Txt(Workshop.Parts[game.Part],L,bottom+57,221,77,26,white,2);
                Txt(game.sandbox?"Без ограничений":"Потрачено  "+Money(game.spent),L,bottom+134,224,37,18,muted,1);
            }
            PartOptions(bottom);
        }else if(game.Broken&&!game.Working)RepairBar(bottom);
        else Guide(bottom);
        if(game.job==0&&game.Layout.Waiting(game.Part)&&!orderOpen){
            if(game.Manual)Txt("Принесите коробку на верстак",W/2-230,Y+77,460,53,21,warning,1,A.MiddleCenter);
            else Btn("Распаковать все на верстак",W/2-178,Y+86,356,58,OpenBundle,true,true,19);
        }
        if(notice!=""||game.Hot&&!game.Repair){
            Tile(W/2-235,Y+85,470,52,0x752d2c);
            Txt(notice!=""?notice:"Риск перегрева! Проверьте пасту.",W/2-227,Y+85,454,52,notice==Garage.KitHint?16:20,0xffffff,1,A.MiddleCenter);
        }
        if(orderOpen){
            float x=R-321,y=Y+87;
            if(game.job==9&&game.spent==0&&game.BetterCooler is {} cooler)
                Btn("Улучшить кулер  ·  "+Money(cooler.price),x,y+319,321,57,()=>{
                    if(game.ImproveCooling())Changed();
                },true,game.balance>=cooler.price&&game.missing==0&&!OS.Busy,19);
            bool help=game.NeedsRepairHelp;
            Tile(x,y,321,help?(game.debt==0?413:342):312,ink,1).raycastTarget=true;
            Checklist(x+19,y+10,291,39);
            Panel(x+17,y+173,287,1,line);
            int net=game.Net;
            Txt(game.resale?"Затраты   "+Money(game.spent):game.sandbox?"Свободная сборка":"Прибыль   "+Money(net),x+19,y+182,282,48,22,net<0?danger:good,1);
            if(help)RepairHelp(game,x+15,y+234,291);
            if(!help||game.debt==0)Btn(game.sandbox||game.resale?"Разобрать ПК":"Отменить заказ",x+15,y+(help?340:238),291,58,()=>{orderOpen=false;confirmCancel=true;Draw();},false,true,20,"Danger");
        }
        if(game.Hardware&&inspected>=0&&!confirmCancel)InstalledInfo();
    }
    void CancelPrompt(Workshop owner){
        Panel(0,0,W,H,0x040608,.72f).raycastTarget=true;
        float left=W/2-302;
        Tile(left,Y+207,604,302,dark);
        Txt(owner.sandbox||owner.resale?"Разобрать ПК?":"Отменить заказ?",left+35,Y+230,534,67,34,white,2);
        Txt(owner.resale?"Детали вернутся на склад, стоимость корпуса вернётся на баланс.":owner.sandbox?"Все детали будут сняты. В корпусе можно будет собрать новый компьютер.":"Вернётся "+Money(owner.spent)+". Выполненные этапы будут сброшены.",left+35,Y+302,537,70,23,muted);
        Btn("Продолжить",left+35,Y+400,254,72,()=>{confirmCancel=false;Draw();},true);
        Btn(owner.sandbox||owner.resale?"Разобрать":"Отменить",left+303,Y+400,265,72,()=>{
            owner.Cancel();if(owner.sandbox)owner.StartJob(0);
            Save();Go(Page.Room);
        },skin:"Danger");
    }
    void Guide(float y){
        bool dust=game.Cleaning,pasteStep=game.action==AssemblyAction.Paste;
        bool disassemble=game.sandbox&&OS.installed&&OS.postPassed;
        bool cable=!game.Repair&&(game.Wiring||game.Ready&&!dust||game.job==0&&game.step>=9);
        guideWidth=R-L-(cable?555:315);
        if(cable)CableButton(R-534,y+24,230);
        string hint=game.action!=AssemblyAction.Select?Instruction():
            Garage.ToIntake(game)||game.CanList?Garage.Objective(game):
            game.resale&&game.Ready&&!OS.AllConnected?"Подключите все задние кабели":
            game.resale&&OS.installed&&OS.score==0?"Пройдите тест Bench3D":
            game.Cleanup&&!OS.AllConnected?"Подключите все задние кабели":
            game.Cleanup&&!game.Ready?"Очистите Корзину и проверьте систему":
            game.UnsafeHeat?"Перегрев · проверьте охлаждение и разгон":game.CanDeliver?"Все требования выполнены":dust?"Ведите по пыли, удерживая палец":
            game.Service?game.job==2?"Установите программы по заказу":"Проверьте систему в ShieldScan":
            game.Tuning&&!game.PassedBench?"Настройте BIOS и TuneX, пройдите Bench3D":
            game.Repair&&!game.PassedBench?"Проверьте ПК в Bench3D":
            !OS.postPassed?"Включите монитор для проверки POST":!OS.installed?"Установите WinOS с флешки":
            game.targetScore>0&&!game.PassedBench?"Запустите Bench3D  •  Цель "+game.targetScore+" pts":"Проверка завершена";
        Icon(dust?Symbol.Dust:game.CanDeliver?Symbol.Check:game.Screwing?Symbol.Tools:Symbol.Chip,L,y+23,37,blue);
        Txt(hint,L+52,y+5,guideWidth-54,70,23,white,1);
        Panel(L,y+83,guideWidth,8,line);
        float fraction=game.Screwing?game.ScrewProgress/(float)game.ScrewCount:game.Wiring?(game.wire*2+(game.portSelected?1:0))/6f:
            pasteStep?0:(float)game.CompletedSteps/game.Steps;
        var hud=DynamicHud();
        bar=Panel(L,y+83,guideWidth*fraction,8,blue,1,hud);
        if(dust){
            dustLabel=Txt("",L+guideWidth-218,y+12,218,58,21,blue,1,A.MiddleRight,hud);
            UpdateDustBar();
        }
        if(game.CanHandOver)Btn("Выдать клиенту",R-282,y+19,282,72,Finish,true,true,23,"Success");
        else if(game.CheckedPC)Btn("В гараж",R-282,y+19,282,72,()=>Go(Page.Room),true);
        else if(disassemble)Btn("Начать разборку",R-282,y+19,282,72,()=>{game.Undo();vibration.Pulse(15);Changed();},false,true,21);
        else if(pasteStep)pasteLabel=Txt("0%   /   Оптимум 60–95%",R-294,y+13,294,74,20,blue,1,A.MiddleRight,hud);
        else Txt(dust?"Баллончик сжатого воздуха":game.Service||game.Ready?"Питание / Монитор":"Коснитесь метки",
            R-286,y+13,286,74,20,muted,1,A.MiddleRight);
    }
    readonly List<string> receiptItems=new List<string>();
    void Finish(){
        if(!game.CanHandOver)return;
        receiptItems.Clear();
        Requirements((label,done)=>{if(done)receiptItems.Add(label);});
        finished=game.job;paid=game.Fee(finished);expense=game.TotalCosts;charges=game.Upkeep;
        profit=game.Complete();progress.Record(game);Save();vibration.Pulse(30);fx.Play("cash_register");Go(Page.Receipt);
    }
    void Receipt(){
        Panel(0,0,W,H,0x060b13,.77f).raycastTarget=true;
        if(finished>=0&&game.lastReview!=null){OrderReceipt(game.lastReview);return;}
        float x=W/2-388,y=Y+44;
        Tile(x,y,776,632,dark,1,null,26).name="Чек заказа";
        Circle(x+31,y+29,59,blue,.17f);
        Icon(Symbol.Check,x+45,y+43,31,blue);
        Txt(finished<0?"ПРОДАЖА ЗАВЕРШЕНА":"ЗАКАЗ ВЫПОЛНЕН",x+109,y+19,475,36,17,blue,1);
        Txt(finished<0?"Барахолка":Workshop.Jobs[finished],x+109,y+53,546,51,30,white,2);
        if(finished>=0)Txt("№ "+game.done,x+601,y+30,140,47,22,muted,1,A.MiddleRight);
        for(int i=0;i<receiptItems.Count;i++){
            float a=x+33+i%2*358,b=y+124+i/2*42;
            Icon(Symbol.Check,a,b+7,23,blue);
            Txt(receiptItems[i],a+34,b,315,38,20,white,1);
        }
        string[] labels={finished<0?"Цена продажи":"Оплата клиента",finished<0?"Корпус и детали":"Расходы на детали","Расходы за день","Чистая прибыль","Итоговый баланс"};
        int[] values={paid,-expense,-charges,profit,game.balance};
        for(int i=0;i<5;i++){
            float b=y+223+i*57;
            if(i==0||i==3)Panel(x+33,b,710,1,line);
            int color=i==3?(profit<0?danger:good):white;
            Txt(labels[i],x+33,b,424,57,i>=3?24:21,i>=3?white:muted,1);
            Txt((i==3&&profit>=0?"+":"")+Money(values[i]),x+464,b,276,57,i>=3?28:23,color,2,A.MiddleRight);
        }
        Btn("Продолжить",x+32,y+536,712,68,()=>Go(Page.Room),true,true,24,"Success");
    }
}
