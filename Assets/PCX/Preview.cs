#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

public partial class PCGame
{
    bool insetPreview;
    public Rect PreviewSafe {get;private set;}
    public bool PreviewDeskClear=>aimed==(int)Item.Display&&deskLeads&&!deskLeads.gameObject.activeSelf&&
        objective.localScale.x<.01f&&!Array.Exists(signs,t=>t&&t.gameObject.activeSelf);
    public BenchScene PreviewScene=>benchScene;
    public void Preview(Action<string,RectTransform> verify=null){
        Directory.CreateDirectory("Builds");
        var rt=new RenderTexture(1440,810,24);
        cam.targetTexture=rt;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;
        canvas.worldCamera=cam;
        canvas.planeDistance=1;
        // In the player the overlay is drawn after ACES. Render the same pass into the resolved target.
        var overlay=new GameObject("Preview UI").AddComponent<Camera>();
        overlay.enabled=false;overlay.clearFlags=CameraClearFlags.SolidColor;overlay.cullingMask=1<<5;
        overlay.allowHDR=false;overlay.allowMSAA=false;
        overlay.GetUniversalAdditionalCameraData().SetRenderer(2);
        string hiddenControls="";
        long dayLuma=0;
        void Shot(string name){
            canvas.planeDistance=inspecting?.15f:1;
            Canvas.ForceUpdateCanvases();
            verify?.Invoke(name,host);
            foreach(var icon in host.GetComponentsInChildren<Glyph>())
                if(!icon.canvasRenderer||!icon.canvasRenderer.cull&&(icon.canvasRenderer.GetMesh()==null||icon.canvasRenderer.GetMesh().vertexCount<4))
                    throw new Exception("No graphic for "+icon.symbol);
            bool hd=name.StartsWith("V7_");
            bool separate=name.StartsWith("V7_Final_")||name.StartsWith("V7_Settings_");
            if(separate)canvas.enabled=false;
            if(hd){
                cam.targetTexture=new RenderTexture(rt.width,rt.height,24,RenderTextureFormat.DefaultHDR){antiAliasing=4};
            }
            cam.Render();cam.Render();
            if(hd){
                // Keep HDR highlights through Bloom and ACES, then resolve into the sRGB target.
                var capture=cam.targetTexture;
                Graphics.Blit(capture,rt);
                cam.targetTexture=rt;
                capture.Release();
                Destroy(capture);
            }
            if(separate){
                // URP base cameras clear their target, so keep the scene as the bottom canvas layer.
                var scene=RenderTexture.GetTemporary(rt.width,rt.height,0,RenderTextureFormat.Default);
                Graphics.Blit(rt,scene);
                var backdrop=Element("Captured scene",0,0,W,H).gameObject.AddComponent<RawImage>();
                backdrop.texture=scene;backdrop.transform.SetAsFirstSibling();
                overlay.targetTexture=rt;
                foreach(var ui in canvas.GetComponentsInChildren<Transform>())ui.gameObject.layer=5;
                canvas.worldCamera=overlay;canvas.enabled=true;Canvas.ForceUpdateCanvases();
                overlay.Render();
                DestroyImmediate(backdrop.gameObject);
                RenderTexture.ReleaseTemporary(scene);
                canvas.worldCamera=cam;overlay.targetTexture=null;Canvas.ForceUpdateCanvases();
            }
            RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            tex.Apply();
            if(name is "V7_Final_GarageHUD" or "V7_Final_WorkbenchHUD" or "V7_Final_MainMenu"){
                int detail=0;
                for(int y=rt.height/3;y<rt.height*2/3;y+=4)
                    for(int x=rt.width/2;x<rt.width*2/3;x+=4)
                        if(Mathf.Abs(tex.GetPixel(x,y).b-tex.GetPixel(x+3,y).b)>.035f)detail++;
                if(detail<25)throw new Exception("Missing 3D view "+name);
            }
            if(name=="V7_Final_Settings"){
                var bg=(Color32)tex.GetPixel(2,2);
                if(ThemeNames[theme]!="Техно-сланец"||ink!=0x0b1120||gold!=0x2563eb||blue!=0x38bdf8||
                    Math.Abs(bg.r-11)>5||Math.Abs(bg.g-17)>5||Math.Abs(bg.b-32)>5||
                    !host.Find("Игра/Gamepad")||!host.Find("Вибрация/Vibrate"))throw new Exception("Slate colors or icons "+bg);
            }
            File.WriteAllBytes("Builds/"+name+".png",tex.EncodeToPNG());
            if(name=="V7_NightFixed"||name=="V7_PC_Era2026_AIO"){
                // Normalized top-left bounds of the blue strip and the GPU backplate in the fixed views.
                var crop=name=="V7_NightFixed"?new Rect(.38f,.13f,.60f,.12f):new Rect(.30f,.55f,.34f,.10f);
                var pixels=tex.GetPixels32();
                int clipped=0,total=0;
                for(int y=(int)(crop.y*rt.height);y<crop.yMax*rt.height;y++)
                    for(int x=(int)(crop.x*rt.width);x<crop.xMax*rt.width;x++){
                        var c=pixels[(rt.height-1-y)*rt.width+x];
                        if(c.r>242&&c.g>242&&c.b>242)clipped++;
                        total++;
                    }
                Debug.Log($"Near-white pixels {name} {clipped}/{total}");
                if(clipped*200>total)throw new Exception("Excessive bloom "+name);
            }
            if(name=="V7_GarageDayHD"||name=="V7_GarageNightBloom"){
                long luma=0;
                foreach(var c in tex.GetPixels32())luma+=3*c.r+6*c.g+c.b;
                if(name=="V7_GarageDayHD")dayLuma=luma;
                else{
                    Debug.Log($"Night/day brightness {(double)luma/dayLuma:P1}");
                    if(dayLuma<rt.width*rt.height*300L||luma==0||luma<dayLuma*.33||luma>dayLuma*.45)throw new Exception("Night brightness outside 33–45%");
                }
            }
            if(name.StartsWith("HandsV6_")){
                // Check the actual joystick centre and the free end of the blue drop button.
                bool Visible(float x,float y){
                    var color=tex.GetPixel(Mathf.RoundToInt(x*S),rt.height-Mathf.RoundToInt(y*S));
                    return color.b>color.g+.07f&&color.g>color.r+.13f&&color.b>.6f;
                }
                float button=H-Y-(name=="HandsV6_Box"?343:78);
                if(!Visible(L+126,H-Y-145)||!Visible(L+152,H-Y-124)||!Visible(R-24,button)||!Visible(R-187,button))
                    hiddenControls+=" "+name;
            }
            RenderTexture.active=null;
            Destroy(tex);
        }
        career=new Workshop();free=new Workshop{sandbox=true};difficulty=AssemblyDifficulty.Arcade;
        mix=new AudioLevels();sensitivity=50;vibration.Enabled=true;
        void Click(string caption){
            foreach(var b in host.GetComponentsInChildren<Button>()){
                if(b.name!=caption||!b.interactable)continue;
                b.onClick.Invoke();
                return;
            }
            throw new Exception("Missing enabled button: "+caption);
        }
        SetGraphics(2);showFps=false;
        theme=0;Tint();
        Go(Page.Menu);
        Shot("Menu");Shot("V7_Final_MainMenu");
        var feel=host.Find("Настройки").GetComponent<ButtonFeel>();
        var press=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        var origin=feel.transform.localPosition;
        feel.OnPointerDown(press);
        if(!Mathf.Approximately(feel.transform.localScale.x,.97f))throw new Exception("Press scale");
        feel.OnPointerUp(press);
        if(feel.transform.localScale!=Vector3.one||Vector3.Distance(feel.transform.localPosition,origin)>.001f)
            throw new Exception("Release transform");
        Click("Настройки");
        if(host.Find("Экспорт JSON"))throw new Exception("Technical export visible");
        Click("Графика");
        foreach(string preset in Presets)
            if(!host.Find(preset))throw new Exception("Main menu graphics "+preset);
        Click("Назад");
        var pc=GameObject.Find("PC • Orion").transform;
        void CheckBuild(int expectedFans){
            int fans=0;
            foreach(var f in pc.GetComponentsInChildren<MeshFilter>()){
                if(f.name.StartsWith("FanBlade"))fans++;
                if(f.transform.IsChildOf(pc.Find("case_mid(Clone)"))||f.transform.parent.name=="case_office(Clone)"||f.name=="Nameplate")continue;
                bool rear=f.name=="RearIO";
                bool screw=f.name.StartsWith("screw");
                bool glassScrew=screw&&f.transform.localPosition.z< -1.05f;
                bool rearScrew=screw&&f.transform.localPosition.x< -2.05f;
                var m=pc.worldToLocalMatrix*f.transform.localToWorldMatrix;
                var b=f.sharedMesh.bounds;
                for(int i=0;i<8;i++){
                    var p=m.MultiplyPoint3x4(new Vector3((i&1)==0?b.min.x:b.max.x,
                        (i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z));
                    if(f.name=="Rear I/O"||f.name=="USB and video"){
                        if(p.x< -2.26f||p.x> -2.06f||p.y<1.35f||p.y>3.79f||Mathf.Abs(p.z)>.82f)
                            throw new Exception("Rear port outside I/O panel "+p);
                        continue;
                    }
                    if(glassScrew){
                        if(Mathf.Abs(p.x)>2.07f||p.z< -1.14f)throw new Exception("Glass screw "+p);
                        continue;
                    }
                    if(rear||rearScrew){
                        if(p.x< -2.161f||p.x> -1.92f||p.y<.30f||p.y>1.0f||p.z< -.86f||p.z>.76f)
                            throw new Exception("Rear PSU frame "+p);
                        continue;
                    }
                    if(Mathf.Abs(p.x)>1.951f||p.y<.299f||p.y>4.341f||p.z< -1.051f||p.z>.781f)
                        throw new Exception("Outside case: "+f.name+" "+p);
                }
            }
            if(fans!=expectedFans)throw new Exception("Unexpected rotor count "+fans);
        }
        void MoveKit(bool toBench,bool capture=false){
            var h=game.Layout;
            foreach(var id in new[]{Item.Display,Item.Keyboard,Item.Mouse}){
                if(h.On(id,toBench?1:0,game))continue;
                var p=toBench?id switch {
                    Item.Display=>new Placement(-2.95f,.95f),
                    Item.Keyboard=>new Placement(-3.1f,-2.14f),
                    _=>new Placement(.3f,-2.14f)
                }:new Hands().At(id);
                if(capture){
                    var old=h.At(id);
                    AimAt(old.x,Carryable.Size(id).y*.54f,old.z);
                    if(aimed!=(int)id)throw new Exception("Peripheral aim "+id);
                    Click("Взять");AimAt(p.x,0,p.z);
                    for(int i=0;i<16;i++)WalkFrame(.02f);
                    Shot("HandsV6_"+id);
                    if(id==Item.Keyboard)Shot("HandsCarryPeriph");
                    Click("Поставить");
                    for(int i=0;i<12;i++)WalkFrame(.02f);
                }else if(!h.Take(id,game)||!h.Place(game,p.x,p.z))throw new Exception("Kit move "+id);
            }
        }
        void BenchFixture(){
            var h=game.Layout;
            if(!h.On(Item.ClientPC,1,game)||h.At(Item.ClientPC).x<3)
                if(!h.Take(Item.ClientPC,game)||!h.Place(game,3.55f,0))throw new Exception("Unavailable bench");
            MoveKit(true);
            if(game.Manual)for(int i=0;i<4;i++)if(!game.os.Connected(i))game.os.TogglePort(i);
            if(h.Waiting(-1)&&!h.UnpackAll(game))throw new Exception("Fixture unpack");
            Go(Page.Bench);
        }
        void PlaceSelected(string card,bool shot=false){
            Click(card);
            if(!pending)return;
            if(shot){Shot("HandInsertSlot");Shot("HandInsertV2");}
            var point=(Vector2)cam.WorldToScreenPoint(rig.Target(game.localPC?upgradeSlot:game.Part,false));
            if(rig.Hit(point)!=0||!GameObject.Find("Part in hand")||!GameObject.Find("Slot silhouette"))
                throw new Exception("Missing insert preview");
            Canvas.ForceUpdateCanvases();cam.Render();
            CheckSurface(point,assemblyTouch);
            assemblyTouch.onTap(point);
            if(pending||busy)throw new Exception("Insert failed "+card);
        }
        void OpenDesk(){
            AimAt(-16.13f,3,1.13f);
            if(aimed!=(int)Item.Display)throw new Exception("Missing monitor target");
            Click("Использовать");
        }
        void CarryClient(bool shot=false){
            var loc=game.Layout.At(Item.ClientPC);
            if(loc.Table!=2||objective.position.x!=loc.x)throw new Exception("Intake marker");
            eye=new Vector3(loc.x,7.3f,-10);yaw=0;pitch=26;WalkFrame(0);
            Click("Взять");
            eye=new Vector3(0,7.3f,-10);pitch=Mathf.Atan2(7.3f,10)*Mathf.Rad2Deg;WalkFrame(0);
            if(!validDrop)throw new Exception("Invalid ghost");
            if(shot){
                for(int i=0;i<16;i++)WalkFrame(.02f);
                Shot("CarryMode");
            }
            Click("Поставить");
            for(int i=0;i<12;i++)WalkFrame(.02f);
            MoveKit(true,shot);
            if(!shot)Draw();
            if(game.Layout.Waiting(-1))Click("Распаковать все на верстак");
            Click("К верстаку");
        }
        CheckBuild(8);
        Click("Начать карьеру");Shot("Career");
        Click("Следующий год");Shot("CareerNext");
        if(selectedYear!=2012)throw new Exception("Year forward");
        foreach(var b in host.GetComponentsInChildren<Button>())
            if(b.name=="Начать в 2012"&&b.interactable!=progress.Unlocked(2012))throw new Exception("Year lock");
        Click("Предыдущий год");Click("Начать в 2008");
        for(int i=0;i<3;i++){
            eye=new Vector3(Garage.Stations[i].x,7.3f,-8);
            yaw=0;pitch=24;WalkFrame(0);
            if(Array.FindAll(signs,t=>t&&t.gameObject.activeSelf).Length!=(aimed>=0?0:1))throw new Exception("Station labels");
            if(closest!=i)throw new Exception("Unreachable station "+i);
        }
        sound=true;radio=true;Draw();
        var music=Array.Find(GetComponents<AudioSource>(),s=>s.clip&&s.clip.name=="radio_lofi");
        if(!music||music.mute)throw new Exception("Garage music");
        bool beforeRadio=radio;
        Click("Радио");
        if(radio==beforeRadio||music.isPlaying)throw new Exception("Radio toggle");
        Click("Радио");
        eye=new Vector3(0,7.3f,-13);yaw=0;pitch=14;WalkFrame(0);
        Shot("WorkshopV5");
        foreach(var button in rig.switches){
            eye=button.transform.position-button.transform.forward*12;
            eye.y=7.3f;
            yaw=button.transform.eulerAngles.y;
            pitch=Mathf.Atan2(eye.y-button.transform.position.y,12)*Mathf.Rad2Deg;
            WalkFrame(0);
            if(aimedSwitch!=button||!use.gameObject.activeSelf||actionLabel.text!=button.Caption)
                throw new Exception("Switch aim "+button.Caption);
            look.onTap(new Vector2(rt.width,rt.height)*.5f);
            if(button.On)throw new Exception("Switch tap");
            use.onClick.Invoke();
            if(!button.On)throw new Exception("Switch button");
        }
        Debug.Log("PASS first-person switch aim and tap");
        void View(string name,Vector3 position,Vector3 target,float fov){
            cam.fieldOfView=fov;
            cam.transform.position=position;
            cam.transform.LookAt(target);
            Shot(name);
        }
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        objective.gameObject.SetActive(false);
        rig.Highlight(-1,0);
        var fixes=new Texture2D(rt.width*2,rt.height*2,TextureFormat.RGB24,false);
        void Detail(int x,int y,Vector3 position,Vector3 target,float fov){
            cam.fieldOfView=fov;cam.transform.position=position;cam.transform.LookAt(target);
            cam.Render();cam.Render();
            RenderTexture.active=rt;
            fixes.ReadPixels(new Rect(0,0,rt.width,rt.height),x*rt.width,y*rt.height);
            RenderTexture.active=null;
        }
        Detail(0,1,new Vector3(14,7,-24),new Vector3(23,2,1),53);
        Detail(1,1,new Vector3(16,6,-42),new Vector3(-13,3,-44),58);
        Detail(0,0,new Vector3(-31,6,-10),new Vector3(-23,4,3),52);
        Detail(1,0,new Vector3(3,5,-10),new Vector3(1,4,2),45);
        fixes.Apply();
        File.WriteAllBytes("Builds/GarageV6_Fixes.png",fixes.EncodeToPNG());
        Destroy(fixes);
        View("GarageV6_Living",new Vector3(12,5,-42),new Vector3(-13,2,-44),61);
        void GarageHD(string name)=>View(name,new Vector3(5,5.6f,-29),new Vector3(-9,2.05f,0),55);
        GarageHD("V7_GarageDayHD");
        View("GarageV6_Work",new Vector3(2,6,-34),new Vector3(5,3,0),58);
        View("PeripheralsHD",new Vector3(-13.6f,4.8f,-8.3f),new Vector3(-15.85f,2.02f,.15f),49);
        rig.switches[0].Set(false);rig.switches[0].Animate(.36f);
        rig.BlinkMail(0);
        GarageHD("V7_GarageNightBloom");GarageHD("V7_NightFixed");
        View("GarageDarkMoodV2",new Vector3(-17.5f,7.3f,-19),new Vector3(-19,7.1f,2),47);
        View("GarageV6_LightsOff",new Vector3(22,9,-30),new Vector3(-20,3,-18),63);
        rig.switches[0].Set(true);rig.switches[0].Animate(.36f);
        cam.fieldOfView=61;
        objective.gameObject.SetActive(true);
        canvas.renderMode=RenderMode.ScreenSpaceCamera;
        canvas.worldCamera=cam;
        canvas.planeDistance=1;
        void Face(Vector3 position,Vector3 target){
            eye=position;
            var angles=Quaternion.LookRotation(target-eye).eulerAngles;
            yaw=angles.y;pitch=angles.x;WalkFrame(0);
        }
        game=new Workshop();Draw();
        var kitchen=rig.living.kitchen;
        var kitchenEye=new Vector3(-23,7.3f,-30);
        var kettle=new Vector3(-34.35f,2,-23.43f);
        Face(kitchenEye,kettle);
        Click("Использовать");kitchen.Tick(2.6f,fx);
        if(!kitchen.Ready)throw new Exception("No coffee");
        Face(kitchenEye,new Vector3(-32,2.4f,-37.4f));Click("Использовать");
        Face(kitchenEye,kettle);Click("Использовать");
        if(!kitchen.Heating||!kitchen.Boiling)throw new Exception("Appliance interaction");
        kitchen.Tick(1.25f,fx);
        foreach(var ps in rig.living.transform.parent.GetComponentsInChildren<ParticleSystem>())
            if(ps.name=="Steam")ps.Simulate(1,true,true);
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        View("KitchenInteractive",new Vector3(-20.9f,5.68f,-30.5f),new Vector3(-33,2.62f,-30.45f),52);
        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=1;
        cam.fieldOfView=61;
        Face(kitchenEye,new Vector3(-32.6f,1.19f,-25.74f));Click("Использовать");
        if(kitchen.Ready||game.energySeconds!=300)throw new Exception("Drink coffee");
        Shot("KitchenBuff");kitchen.Tick(3,fx);kitchen.Reset();
        game=new Workshop();Draw();
        Face(new Vector3(-11,7.3f,-45),new Vector3(-12,4,-30));
        Click("Использовать");Click("Канал");Click("Канал");Click("Канал");
        if(!rig.living.On||rig.living.Channel!=0)throw new Exception("TV controls");
        Shot("LivingTV_On");
        Face(new Vector3(15,7.3f,-45),new Vector3(-3,.5f,-49));
        cam.fieldOfView=72;
        Shot("LivingTV_Couch");
        Click("Использовать");Click("Отмена");
        if(game.day!=1)throw new Exception("Rest cancellation");
        Click("Использовать");Click("Отдохнуть");
        if(game.day!=2||game.balance!=1280)throw new Exception("Rest confirmation");
        Shot("LivingMorning");
        rig.living.Power(false);
        game=career;cam.fieldOfView=61;Draw();
        SpawnPlayer();WalkFrame(0);Shot("Room");Shot("GarageV5_Layout");Shot("GarageV5_Clean");Shot("GarageV5_Final");
        if(!objective.gameObject.activeSelf||objective.position.x!=game.Layout.At(Item.PersonalPC).x)throw new Exception("Orders marker");
        if(page!=Page.Room||game!=career)throw new Exception("Garage missing");
        void CheckSurface(Vector2 point,TouchArea expected){
            var e=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=point};
            var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            canvas.GetComponent<GraphicRaycaster>().Raycast(e,hits);
            if(hits.Count==0||hits[0].gameObject!=expected.gameObject)
                throw new Exception("Touch region blocked: "+expected.name+" "+point+" hits "+hits.Count);
        }
        CheckSurface(new Vector2((L+126)*S,(Y+145)*S),stick);
        CheckSurface(new Vector2(rt.width*.78f,rt.height*.41f),look);
        var start=eye;
        var left=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
            pointerId=1,position=new Vector2((L+126)*S,(Y+218)*S)};
        stick.OnPointerDown(left);
        var right=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
            pointerId=2,delta=new Vector2(26,0)};
        look.OnPointerDown(right);look.OnDrag(right);
        for(int i=0;i<50;i++)WalkFrame(.02f);
        if(eye.z<start.z+5||yaw<1||movement.y<.5f||closest!=1)throw new Exception("Multitouch");
        look.OnPointerUp(right);stick.OnPointerUp(left);
        if(movement.sqrMagnitude>.001f)throw new Exception("Stick stuck");
        for(int i=0;i<80;i++)MovePlayer(Vector2.up,.033f);
        if(eye.z> -6.249f)throw new Exception("Bench collision");
        Debug.Log("PASS worktop collision and three reachable stations");
        eye=new Vector3(0,7.3f,-11);yaw=180;pitch=9;WalkFrame(0);Shot("Doors");
        eye=new Vector3(-14,7.3f,-30);yaw=32;pitch=11;WalkFrame(0);Shot("Side");
        SpawnPlayer();WalkFrame(0);
        Click("Пауза");Shot("Pause");Click("Настройки");
        Shot("V7_Settings_Audio");
        Click("Выкл");if(radio)throw new Exception("Settings radio off");
        Click("Синтвейв");if(!radio||music.clip.name!="radio_synthwave")throw new Exception("Station switch");
        Click("Лоу-фай");Click("Проверить звук");
        var master=host.Find("Уровень Общая громкость").GetComponent<Slider>();
        master.value=0;
        foreach(var source in GetComponentsInChildren<AudioSource>())if(source.volume!=0)throw new Exception("Master zero");
        master.value=85;
        Click("Без звука");if(!music.mute||music.isPlaying)throw new Exception("Master mute");
        Click("Без звука");Click("Графика");
        foreach(int id in new[]{0,1,2}){
            Click(Presets[id]);cam.Render();verify?.Invoke("Preset"+id,host);
            if(graphicsLevel!=id||!Mathf.Approximately(mobile.renderScale,new[]{.75f,.9f,1f}[id])||
                RenderSettings.sun.shadows!=(id==2?LightShadows.Soft:LightShadows.Hard)||bloom.active!=(id>0)||
                QualitySettings.renderPipeline!=mobile)throw new Exception("Graphics "+id);
        }
        Click("Счётчик FPS");if(!fpsLabel)throw new Exception("FPS on");
        Click("Счётчик FPS");if(fpsLabel)throw new Exception("FPS off");
        Shot("V7_Settings_Graphics");Shot("Options");Shot("V7_GraphicsSettings");
        Click("Светлая");Shot("Daylight");Click("Неон");Shot("Neon");Click("Техно-сланец");
        Click("Игра");Shot("V7_Settings_Game");Shot("V7_Final_Settings");
        Click("Вибрация");if(vibration.Enabled)throw new Exception("Haptics off");
        Click("Вибрация");if(!vibration.Enabled)throw new Exception("Haptics on");
        var lookSpeed=host.Find("Уровень Чувствительность камеры").GetComponent<Slider>();
        lookSpeed.value=77;
        Click("Сбросить настройки");Click("Отмена");
        if(sensitivity!=77)throw new Exception("Reset cancelled");
        Click("Сбросить настройки");Click("Сбросить");
        if(sensitivity!=50||difficulty!=AssemblyDifficulty.Standard)throw new Exception("Reset settings");
        Click("Аркадный");
        Click("Назад");Click("Продолжить");
        game=new Workshop{difficulty=AssemblyDifficulty.Standard,balance=550}.EnableCatalog();
        theme=0;Tint();game.Drink();Go(Page.Room);
        AimAt(-16.13f,3,1.13f);WalkFrame(.02f);Shot("V7_HUD_Garage");Shot("V7_HUD_Garage_Clean");Shot("V7_Final_GarageHUD");
        OpenDesk();Click("Почта / Заказы");Shot("V7_WinOS_MailOrders");Shot("V7_Final_MailEconomy");Click("Закрыть окно");
        home.done=6;home.room=1;home.balance=8400;
        Click("Моя мастерская");Shot("V7_EraProgressUI");
        foreach(int next in new[]{2012,2016,2020,2023,2026}){
            Click("Перейти в "+next);
            if(home.CurrentYear!=next)throw new Exception("Era button "+next);
            home.done+=6;Draw();
        }
        Click("Закрыть окно");Click("Магазин");Click("Категория 6");Click("Год 2026");
        Shot("V7_ShopCatalog120");
        Click("Год 0");
        int shown=0;
        foreach(int slot in new[]{0,1,3,4,5,6,7,9}){
            Click("Категория "+slot);
            var list=host.Find("Каталог").GetComponent<ScrollRect>();
            Canvas.ForceUpdateCanvases();
            list.verticalNormalizedPosition=0;
            Canvas.ForceUpdateCanvases();
            if(list.content.anchoredPosition.y<list.content.rect.height-list.viewport.rect.height-1)throw new Exception("Scroll "+slot);
            foreach(Transform row in list.content)if(row.name.StartsWith("SKU "))shown++;
        }
        if(shown!=120)throw new Exception("Visible catalog count "+shown);
        Click("Категория 6");Click("Год 2026");Click("Купить 3");
        if(home.Layout.boxes[0].partId!="rtx5090")throw new Exception("Catalog purchase");
        Click("В гараж");
        game=new Workshop{sandbox=true,startYear=2026}.EnableCatalog();game.StartJob(0);
        game.caseId="case2026_1";
        for(int s=0;s<9;s++){
            game.pick=s==0?PartCatalog.Find("x870e20262"):LoosePart.Supported(s)?game.Default(s,true):null;
            if(!game.Fit(game.pick?.Pro==true))throw new Exception("AIO fit "+s);
        }
        BenchFixture();canvas.enabled=false;
        rig.running=true;
        rig.PanelState(true);
        for(int i=0;i<60;i++)rig.Tick(Center,false);
        View("V7_PC_Era2026_AIO",pc.TransformPoint(2.4f,3.4f,-8.7f),pc.TransformPoint(0,2.2f,0),33);
        Shot("V7_PC_Era2026_Fixed");
        rig.PanelState(false);canvas.enabled=true;
        game.sandbox=false;game.balance=8200;game.job=4;game.step=0;game.originalGpu=true;
        game.installed[6]="rtx5080";game.installed[7]="rm850";
        Go(Page.Bench);Click("Сводка ПК");rig.Tick(Center,false);
        Shot("V7_HUD_Workbench");Shot("V7_Final_WorkbenchHUD");
        Click("Узел 3");rig.MoveCamera(.35f);
        if(rig.zoom<1.4f)throw new Exception("RAM focus");
        Click("Спереди");if(rig.zoom!=1)throw new Exception("Reset view");
        MoveKit(false);Go(Page.Room);OpenDesk();Click("Магазин");Click("Категория 6");Click("Год 2026");Click("Совместимые с ПК");
        if(host.Find("Каталог/Карточки/SKU rtx5090"))throw new Exception("Shop PSU filter");
        Click("Год 0");
        var filtered=host.Find("Каталог").GetComponent<ScrollRect>();
        Canvas.ForceUpdateCanvases();filtered.verticalNormalizedPosition=0;
        filtered.verticalScrollbar.SetValueWithoutNotify(0);
        Shot("V7_WinOS_ShopScroll");
        Click("Совместимые с ПК");Click("Год 0");Click("В гараж");
        void LayoutPass(bool wide){
            insetPreview=wide;
            string suffix=wide?"20x9":"16x9";
            void Validate(string category){
                Canvas.ForceUpdateCanvases();
                verify?.Invoke("Layout "+category+" "+suffix,host);
            }
            game=new Workshop{startYear=2026,balance=5000}.EnableCatalog();
            game.Drink();Go(Page.Room);AimAt(-16.13f,3,1.13f);Validate("Garage");
            for(int style=1;style<=2;style++){
                theme=style;Tint();Draw();AimAt(-16.13f,3,1.13f);Validate(ThemeNames[style]);
            }
            theme=0;Tint();Draw();
            Click("Пауза");Click("Настройки");
            foreach(string tab in tabs){Click(tab);Validate("Settings "+tab);}
            Click("Назад");Click("Продолжить");
            OpenDesk();
            foreach(string app in new[]{"Почта / Заказы","Моя мастерская","Магазин","Барахолка","TuneX","Bench3D"}){
                Click(app);Validate(app);
                if(app=="Барахолка")Click("Б/у rtx5070");
                if(app=="Моя мастерская"){
                    Click("Взять кредит   $1000");Validate("Debt");Click("Внести $250");
                    if(home.debt!=750)throw new Exception("Partial repayment");
                    Click("Погасить долг");
                }
                Click("Закрыть окно");
            }
            Click("В гараж");
            if(!game.Layout.boxes[0].used||!game.Layout.Unbox((Item)8))throw new Exception("Used purchase");
            Draw();Click("Осмотреть");Click("Назад");
            if(!game.Layout.Part(game.Layout.Held).uncheckedPart)throw new Exception("Skipped inspection");
            Click("Осмотреть");
            var swipe=host.Find("Осмотр детали").GetComponent<TouchArea>();
            for(int i=0;i<30;i++)swipe.onDelta(new Vector2(36*S,0));
            Click("Назад");
            if(game.Layout.Part(game.Layout.Held).uncheckedPart)throw new Exception("Used inspection");
            if(!game.Layout.Stow(game)&&!game.Layout.Discard())throw new Exception("Used part disposition");
            game.StartJob(4);BenchFixture();Click("Этапы сборки");Validate("Bench");
            Go(Page.Room);
            insetPreview=false;
        }
        LayoutPass(false);
        game=career;Go(Page.Room);OpenDesk();Click("Моя мастерская");Shot("Finance");Click("Закрыть окно");
        theme=0;Tint();Draw();
        Click("Почта / Заказы");Shot("PersonalWinOS");Shot("PersonalMailShop");
        Shot("RepairOrder");Shot("Orders");Shot("OrdersV4");
        Click("Принять 0");CarryClient(true);
        foreach(var (label,angle,zoom) in new[]{("Сзади",-67f,1f),("Крупно",5f,1.54f),("Спереди",13f,1f)}){
            float old=rig.angle;
            Click(label);rig.MoveCamera(.1f);
            if(Mathf.Approximately(rig.angle,old)||Mathf.Approximately(rig.angle,angle))throw new Exception("Camera lerp");
            rig.MoveCamera(.3f);rig.Tick(Center,false);
            if(Mathf.Abs(rig.angle-angle)>.01f||Mathf.Abs(rig.zoom-zoom)>.01f)throw new Exception(label);
        }
        var p1=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
            position=new Vector2(570,400),pointerId=81};
        var p2=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
            position=new Vector2(770,400),pointerId=82};
        assemblyTouch.OnPointerDown(p1);assemblyTouch.OnPointerDown(p2);
        p2.position+=Vector2.right*60;assemblyTouch.OnDrag(p2);
        assemblyTouch.OnPointerUp(p2);assemblyTouch.OnPointerUp(p1);
        if(Mathf.Abs(rig.zoom-1.3f)>.01f||game.step!=0)throw new Exception("Pinch");
        Click("Спереди");rig.MoveCamera(.3f);rig.Tick(Center,false);
        Debug.Log("PASS mobile presets, FPS, pinch and three interpolated views");
        void CheckCards(){
            Canvas.ForceUpdateCanvases();
            var shelf=host.GetComponentInChildren<ScrollRect>();
            if(!shelf||!shelf.horizontal||shelf.vertical||ShelfTop/H<.70f||ShelfTop/H>.75f)
                throw new Exception("Shelf layout "+W);
            if(game.Catalog&&LoosePart.Supported(game.Part)){
                var first=shelf.content.GetChild(0).GetComponent<Button>();
                if(!first||!first.GetComponentInChildren<RawImage>().texture)throw new Exception("Catalog card");
                return;
            }
            int found=0;
            foreach(var button in host.GetComponentsInChildren<Button>()){
                if(!button.name.StartsWith("Деталь "))continue;
                found++;
                bool high=button.name=="Деталь 2";
                var item=PartCatalog.Get(game.Part,high);
                var icon=button.GetComponentInChildren<RawImage>();
                if(!icon||icon.texture!=item.Icon||button.interactable!= (game.Real||game.Problem(high)==""))
                    throw new Exception("Card state "+item.id);
                bool title=false,spec=false,badge=false,year=false,price=false;
                string reason=game.Problem(high);
                foreach(var label in button.GetComponentsInChildren<Text>()){
                    title|=label.text==item.Title;
                    spec|=label.text==item.specLine;
                    year|=label.text==item.year+" г.";
                    price|=label.text==Money(game.Price(high));
                    badge|=label.text==(reason==""?"Подходит":reason);
                    if(label.cachedTextGenerator.lineCount>1)throw new Exception("Card line wraps "+label.text);
                }
                if(!title||!spec||year||!price||badge==game.Real)throw new Exception("Card fields "+item.id);
            }
            if(found!=(game.HasOption?2:1))throw new Exception("Card count "+found);
        }
        for(int i=0;i<9;i++){
            if(i==6){
                Shot("Cards");Shot("WorkbenchV4");
                Click("Крупно");rig.MoveCamera(.31f);rig.Tick(Center,false);Shot("CloseV4");
                Click("Спереди");rig.MoveCamera(.31f);rig.Tick(Center,false);
            }
            if(i==1)Shot("Socket");
            if(i==3){
                foreach(int count in new[]{4,1,2}){
                    Click("ОЗУ  × "+game.RamCount+"   ›");
                    PlaceSelected("Деталь 1");
                    int visible=0;
                    foreach(Transform stick in pc.Find("HD ram_bare"))if(stick.name!="Nameplate"&&stick.gameObject.activeInHierarchy)visible++;
                    if(visible!=count)throw new Exception("Visible sticks "+visible);
                    Click("Снять");
                }
            }
            if(i==8){Click("Оплётка");Click("Оплётка");}
            CheckCards();
            PlaceSelected("Деталь 1",i==6);
            if(i==6){
                Shot("Bench");
                var tap=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
                    position=cam.WorldToScreenPoint(rig.Target(6,false)),pointerId=41};
                assemblyTouch.OnPointerDown(tap);
                assemblyTouch.OnPointerUp(tap);
                if(inspected!=6)throw new Exception("Installed GPU details "+inspected);
                Shot("Installed");
                Click("Установлено");
            }
            if(game.step!=i+1)throw new Exception("Assembly did not advance");
        }
        var atx=pc.Find("cables").GetComponentInChildren<Renderer>();
        var colors=new System.Collections.Generic.HashSet<Color>();
        for(int i=0;i<4;i++){
            foreach(var mat in atx.sharedMaterials)if(mat.name.StartsWith("Carbon"))colors.Add(mat.GetColor("_BaseColor"));
            Click("Оплётка");
        }
        if(colors.Count!=4)throw new Exception("Cable material colors");
        Click("Крупно");rig.MoveCamera(.31f);rig.Tick(Center,false);
        canvas.enabled=false;
        cam.transform.SetPositionAndRotation(pc.TransformPoint(new Vector3(.65f,3.38f,-4.55f)),
            pc.rotation*Quaternion.Euler(8,-10,0));
        Shot("TexturesV5");
        canvas.enabled=true;
        Click("Питание / Монитор");Shot("Post");
        Click("BIOS");Shot("BIOS");Shot("BIOS_2008");
        Click("Разгон");Shot("BIOS_OC_2008");Click("Обзор BIOS");
        Click("XMP   Выкл");Click("Сохранить и загрузить");
        Shot("NoBoot");
        Click("Вставить USB-флешку");AdvanceOS(1.6f);Shot("InstallOS");AdvanceOS(1.6f);
        if(OS.page!=OSPage.Desktop||!game.CanDeliver)throw new Exception("USB boot");
        Shot("DesktopOS");
        Click("Корзина");Shot("RecycleBin");Click("Очистить корзину");
        if(OS.JunkMB!=0)throw new Exception("Bin not empty");
        Click("Закрыть окно");
        Click("Пуск");Click("Персонализация");
        foreach(string name in new[]{"Закат","Лагуна","Сумерки","Классика"}){
            Click(name);
            var screen=GameObject.Find("Garage/Display/Screen").GetComponent<Renderer>();
            if(!Wallpaper||screen.sharedMaterial.GetTexture("_BaseMap")!=Wallpaper)throw new Exception(name);
        }
        Click("Закрыть окно");
        Click("Этот ПК");Click("RGB");Click("Закрыть окно");
        Click("К корпусу");
        rig.MoveCamera(.35f);rig.Tick(Center,false);
        canvas.enabled=false;
        rig.PanelState(true);rig.Tick(Center,false);
        View("V7_PC_Era2008",pc.TransformPoint(-.95f,3.15f,-8.7f),pc.TransformPoint(0,2.2f,0),33);
        Shot("V7_PC_Era2008_Fixed");Shot("V7_PC_Era2008_NoGlare");
        View("V7_PCCloseUpPBR",pc.TransformPoint(3.55f,4.1f,-8.75f),pc.TransformPoint(-.16f,2.08f,0),32.7f);
        rig.PanelState(false);rig.Tick(Center,false);
        View("WorkbenchDynamicCables",new Vector3(-6,11,-11),new Vector3(.1f,1.3f,.6f),39);
        cam.fieldOfView=29;canvas.enabled=true;rig.Tick(Center,false);
        if(OS.rgbMode!=RGBMode.Orange)throw new Exception("RGB in properties");
        Click("RGB");if(OS.rgbMode!=RGBMode.Purple)throw new Exception("RGB at bench");
        Shot("RGB");Shot("UsbBench");
        if(!pc.Find("usb_drive"))throw new Exception("USB missing on case");
        var display=GameObject.Find("Garage/Display/Screen").GetComponent<Renderer>();
        var monitorTap=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
            position=cam.WorldToScreenPoint(display.bounds.center),pointerId=21};
        CheckSurface(monitorTap.position,assemblyTouch);
        assemblyTouch.OnPointerDown(monitorTap);assemblyTouch.OnPointerUp(monitorTap);
        if(page!=Page.Monitor||OS.page!=OSPage.Desktop)throw new Exception("Physical monitor tap");
        Click("Bench3D");Click("Запустить тест");
        AdvanceOS(1.4f);Shot("BenchLive3D");
        Click("Свернуть");if(benchScene.Active)throw new Exception("Hidden render");
        Click("Вкладка Bench3D");AdvanceOS(.55f);Shot("BenchmarkLive");AdvanceOS(1.1f);Shot("BenchmarkBase");
        if(OS.score<=0)throw new Exception("Benchmark");
        Click("Извлечь USB");Click("К корпусу");Shot("Ready");CheckBuild(3);
        Click("Выдать клиенту");
        if(career.done!=1||career.balance!=893)throw new Exception("Incorrect receipt "+career.balance);
        Shot("Receipt");Shot("ReceiptV4");
        if(!host.Find("Чек заказа")||receiptItems.Count!=3||profit!=143||expense!=385||charges!=0)
            throw new Exception("Receipt totals");
        Click("Продолжить");
        game.Cancel();game.StartJob(1);BenchFixture();
        MoveKit(false);Draw();
        Click("Заказ");Click("Отменить заказ");Shot("Cancel");Click("Продолжить");
        Click("Назад");Shot("BenchGoal");
        if(!objective.gameObject.activeSelf||objective.position.x!=game.Layout.At(Item.ClientPC).x)throw new Exception("Bench marker");
        Click("К верстаку");
        if(objective.gameObject.activeSelf)throw new Exception("Marker over UI");
        if(game.job!=1)throw new Exception("Lost job");
        Shot("DustBefore");
        rig.angle=37;rig.Tick(Center,false);Shot("DustSide");
        rig.angle=13;rig.Tick(Center,false);
        for(int i=0;i<Workshop.Zones;i++){
            Vector2 point=cam.WorldToScreenPoint(rig.Target(i,true));
            CheckSurface(point,assemblyTouch);
            var e=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
                position=point,pointerId=47};
            float angle=rig.angle;
            assemblyTouch.OnPointerDown(e);
            e.delta=Vector2.right*14;e.position+=e.delta;
            assemblyTouch.OnDrag(e);
            if(!airGesture||rig.angle!=angle)throw new Exception("Air gesture "+i);
            Spray(.32f);
            if(!spraying||game.dust[i]>=1)throw new Exception("Air hit "+i);
            if(i==6){
                var jet=GameObject.Find("Air jet").GetComponent<ParticleSystem>();
                jet.Simulate(.13f,true,false);
                if(rig.CanAtRest||jet.particleCount<1||jet.main.maxParticles>40)throw new Exception("Dust plume");
                Shot("DustSpray");Shot("HandToolAction");
            }
            if(i==9)Shot("DustFloor");
            Spray(.37f);
            if(!airGesture)throw new Exception("Air interrupted "+i);
            Spray(.08f);
            assemblyTouch.OnPointerUp(e);
        }
        if(!game.CanDeliver||game.DustProgress<1||spraying||!rig.CanAtRest)throw new Exception("Dust");
        Shot("DustClean");
        Debug.Log("PASS ten dust hit regions, camera lock and release");
        game.Cancel();
        var client=career;
        foreach(int year in new[]{2008,2012,2016,2023}){
            game=new Workshop{startYear=year};
            Go(Page.Room);OpenDesk();
            var market=(RectTransform)host.Find("Барахолка");
            var startButton=(RectTransform)host.Find("Пуск");
            if(Version!=WinVersion(year)||market.anchoredPosition.y-market.rect.height-startButton.anchoredPosition.y<30)
                throw new Exception("Market shortcut clearance "+year);
            Click("В гараж");
        }
        Debug.Log("PASS WinOS 7/8/10/11 market shortcut clearance");
        // Use the same buttons, ray casts, grips and slot animation as a player.
        game=new Workshop{balance=8000,startYear=2024};
        deliveryUntil=0;
        game.done=2;
        game.StartJob(5);
        var broken=game.Layout;
        if(!broken.Take(Item.ClientPC,game)||!broken.Place(game,3.55f,0))throw new Exception("Repair bench");
        Go(Page.Bench);Click("Детали ПК");Click("Открыть корпус");Click("Извлечь 6");
        Click("Осмотреть");
        var spin=host.GetComponentInChildren<TouchArea>();
        var beforeTurn=partAngle;
        spin.onDelta(new Vector2(740,19)*S);
        if(Quaternion.Angle(beforeTurn,partAngle)<25)throw new Exception("Inspect rotation");
        spin.onDelta(new Vector2(260,-19)*S);
        Shot("InspectBurnedPart");
        Click("Назад");
        if(!broken.Carrying||inspecting||broken.Discard()||broken.SellHeld(game))throw new Exception("Repair part protection");
        AimAt(3.55f,2,0);Click("Установить");
        if(game.missing!=0)throw new Exception("Return after inspection");
        game.Cancel();
        game=new Workshop{balance=8000,startYear=2024};
        game.Layout.loose[0]=new LoosePart{exists=true,faulty=true,slot=7,position=new Placement(25.2f,2.25f,0,1)};
        if(!game.Layout.Take(Item.Loose,game))throw new Exception("Scrap pickup");
        Go(Page.Room);
        Face(new Vector3(-32,7.3f,-8),new Vector3(-35.2f,-5,-1.56f));
        Click("Выбросить");
        if(game.Layout.Carrying||game.Layout.loose[0].exists)throw new Exception("Bin disposal");
        game.Layout.loose[0]=new LoosePart{exists=true,slot=4,position=new Placement(25.2f,2.25f,0,1)};
        if(!game.Layout.Take(Item.Loose,game))throw new Exception("Spare pickup");
        SpawnPlayer();Draw();AimAt(14,0,0);
        int quote=game.Layout.OfferUsed(game);
        Click("Продать за "+Money(quote));
        if(game.balance!=8000+quote||game.Layout.Carrying)throw new Exception("Intake sale");
        game.balance=8000;
        var world=game.Layout;
        game.StartJob(2);
        if(!world.Take(Item.ClientPC,game)||!world.Place(game,3.55f,0))throw new Exception("Loose bench");
        Go(Page.Bench);Click("Детали ПК");Click("Открыть корпус");Click("Извлечь 6");
        if(!world.Carrying||!world.Part(world.Held).client)throw new Exception("Extract GPU");
        AimAt(3.55f,2,0);Click("Установить");
        if(page!=Page.Bench||game.missing!=0||world.Carrying)throw new Exception("Direct slot");
        Click("Назад");game.Cancel();
        void Physical(int slot,float x,float z,string shot=null){
            if(!world.Deliver(game,slot,PartCatalog.HasPro(slot)))throw new Exception("Parcel "+slot);
            Go(Page.Room);
            var position=world.boxes[0].position;
            AimAt(position.x,.6f,position.z);
            Click("Взять");Click("В руки");
            if(!Hands.IsLoose(world.Held)||world.Part(world.Held).slot!=slot)throw new Exception("Wrong part");
            AimAt(x,0,z);
            for(int i=0;i<18;i++)WalkFrame(.02f);
            if(!validDrop)throw new Exception("Loose placement "+slot);
            if(shot!=null)Shot(shot);
            if(slot==6)Shot("HandsV6_Final_GPU");
            if(slot==1)Shot("HandsV6_Final_CPU");
            Click("Поставить");
            for(int i=0;i<12;i++)WalkFrame(.02f);
        }
        Physical(6,-1.47f,-.5f,"HandsV6_GPU");
        Physical(1,.79f,-.37f,"HandsV6_CPU");
        Physical(4,.91f,-1.24f,"HandsV6_SSD");
        Physical(3,-1.06f,-1.74f,"HandsV6_RAM");
        Physical(5,2.38f,-.48f,"HandsV6_Cooler");
        Physical(7,4.52f,-.3f,"HandsV6_PSU");
        Physical(0,-4.76f,-.67f,"HandsV6_MB");
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        objective.gameObject.SetActive(false);
        View("LoosePartsTable",new Vector3(.2f,6.99f,-6.8f),new Vector3(0,0,-.58f),50);
        canvas.renderMode=RenderMode.ScreenSpaceCamera;
        canvas.worldCamera=cam;canvas.planeDistance=1;
        Debug.Log("PASS HD loose parts, client removal and direct insertion");

        game=new Workshop{startYear=2024,difficulty=AssemblyDifficulty.Standard};
        Go(Page.Room);
        OpenDesk();Click("Магазин");Click("Периферия");Click("Периферия 3");Click("Периферия 3");Click("В гараж");
        if(game.balance!=780||!game.Layout.On((Item)((int)Item.Copies+3),2,game)||!game.Layout.On(Item.ProDisplay,2,game))throw new Exception("Peripheral purchase");
        var delivery=game.Layout.At(Item.ProDisplay);
        AimAt(delivery.x,3,delivery.z);Click("Использовать");
        if(page!=Page.NoSignal)throw new Exception("Loose display signal");
        Click("В гараж");AimAt(delivery.x,3,delivery.z);Click("Взять");
        var pickedMonitor=game.Layout.Held;
        if(Carryable.Kind(pickedMonitor)!=Item.ProDisplay)throw new Exception("Pick delivered monitor");
        AimAt(29.7f,6,.25f);
        if(!validDrop||candidate.shelf!=3)throw new Exception("Rack aim");
        for(int i=0;i<16;i++)WalkFrame(.02f);
        Shot("MonitorGrip");
        Click("Поставить");
        for(int i=0;i<12;i++)WalkFrame(.02f);
        AimAt(29.7f,6.6f,2.25f);Click("Взять");
        if(game.Layout.Held!=pickedMonitor)throw new Exception("Rack pickup");
        AimAt(-2.95f,0,.95f);Click("Поставить");
        game.StartJob(2);
        if(!game.Layout.Take(Item.ClientPC,game)||!game.Layout.Place(game,3.55f,0))throw new Exception("Client desk");
        Go(Page.Bench);Click("Задние кабели");Click("Порт 2");
        if(OS.Connected(2)||notice!=missingPort[2])throw new Exception("Absent keyboard port enabled");
        Click("Порт 0");Click("Порт 1");Click("Готово");Click("Питание / Монитор");
        if(page!=Page.Bench||notice!=Garage.KitHint)throw new Exception("Missing kit prompt");
        Click("Назад");
        AimAt(-2.95f,3,.95f);Click("Использовать");
        if(page!=Page.Monitor||!OS.Signal||OS.InputReady)throw new Exception("HDMI without USB");
        Click("К корпусу");Click("Назад");
        foreach(var device in new[]{Item.Keyboard,Item.Mouse})
            if(!game.Layout.Take(device,game)||!game.Layout.Place(game,device==Item.Mouse?.3f:-3.1f,-2.14f))
                throw new Exception("Physical input transfer");
        Go(Page.Bench);Click("Задние кабели");Click("Порт 2");Click("Порт 3");Click("Готово");Click("Назад");
        AimAt(-2.95f,3,.95f);Click("Использовать");Click("Продолжить загрузку");
        if(page!=Page.Monitor||game.localPC||OS.page!=OSPage.Desktop)throw new Exception("Wrong HDMI owner");
        Debug.Log("PASS shop, shelf aim, rear port guards and client display");
        // Exercise the real renderers with both purchased tiers and an active placement ghost.
        game=new Workshop{balance=8000,startYear=2026}.EnableCatalog();
        var loaded=game.Layout;
        game.StartJob(2);
        if(!loaded.Take(Item.ClientPC,game)||!loaded.Place(game,3.55f,0))throw new Exception("Stress case");
        for(int i=0;i<6;i++)if(!loaded.Buy(game,i))throw new Exception("Stress purchase "+i);
        if(!loaded.Take(Item.ProDisplay,game)||!loaded.Place(game,-2.95f,.95f)||
           !loaded.Take(Item.ProMouse,game)||!loaded.Place(game,.3f,-2.14f)||
           !loaded.Take(Item.ProKeyboard,game)||!loaded.Place(game,-3.1f,-2.14f))
            throw new Exception("Pro set");
        for(int i=0;i<7;i++){
            if(!loaded.Deliver(game,6,true)||!loaded.Unbox((Item)8)||
               !loaded.Place(game,25.25f+(i%3)*3.54f,2.25f,2+i/3))
                throw new Exception("Stress shelf "+i);
        }
        for(int i=0;i<PartBox.Limit;i++)if(!loaded.Deliver(game,0,false))throw new Exception("Stress intake "+i);
        JsonUtility.FromJsonOverwrite("{\"sticks\":4}",game);
        game.Personal.sticks=4;
        foreach(int slot in new[]{0,1,3,5,6,7})game.choice[slot]=game.Personal.parts[slot]=true;
        game.installed[0]="x870e20262";game.installed[1]="9950x3d";
        game.installed[6]="rtx5090";game.installed[5]="cool2026_0";
        game.Personal.installed=(string[])game.installed.Clone();
        Go(Page.Bench);verify?.Invoke("FullBench",host);Go(Page.Room);
        AimAt(-3.1f,.2f,-2.14f);Click("Взять");AimAt(-3.1f,0,-2.14f);
        for(int i=0;i<15;i++)WalkFrame(.02f);
        if(!validDrop||!GameObject.Find("Placement preview"))throw new Exception("Full inventory ghost");
        verify?.Invoke("FullGarage",host);
        Click("Поставить");
        for(int i=0;i<12;i++)WalkFrame(.02f);
        AimAt(25.25f,4.35f,2.25f);Click("Взять");AimAt(25.25f,6,.25f);
        for(int i=0;i<16;i++)WalkFrame(.02f);
        if(!Hands.IsLoose(loaded.Held)||!validDrop||!GameObject.Find("Distant part"))throw new Exception("Loaded HD inventory");
        verify?.Invoke("FullInventory",host);
        Click("Поставить");
        for(int i=0;i<12;i++)WalkFrame(.02f);
        AimAt(.3f,.21f,-2.14f);Click("Взять");AimAt(.3f,0,-2.14f);
        for(int i=0;i<15;i++)WalkFrame(.02f);
        Shot("MouseGrip");Click("Поставить");
        var office=loaded.At(Item.PersonalPC);
        if(!loaded.Take(Item.PersonalPC,game)||!loaded.Place(game,29.7f,2.25f,1)||
           !loaded.Take(Item.ClientPC,game)||!loaded.Place(game,office.x,office.z)||
           !loaded.Take(Item.PersonalPC,game)||!loaded.Place(game,3.55f,0))
            throw new Exception("Swap PCs");
        Go(Page.Room);AimAt(-2.95f,3,.95f);Click("Использовать");
        if(page!=Page.Monitor||!game.localPC||OS.page!=OSPage.Desktop)throw new Exception("Personal PC on bench");
        Click("В гараж");OpenDesk();Click("Продолжить загрузку");
        if(page!=Page.Monitor||game.localPC||OS.page!=OSPage.Desktop)throw new Exception("Client PC at personal desk");
        Debug.Log("PASS swapped PCs with physical HDMI displays");
        game=new Workshop{startYear=2024,difficulty=AssemblyDifficulty.Standard};
        Go(Page.Room);
        if(pc.gameObject.activeSelf||GameObject.Find("Garage/ClientPC"))throw new Exception("Phantom PC");
        void AimAt(float x,float y,float z){
            eye=new Vector3(x,7.3f,-10);yaw=0;pitch=Mathf.Atan2(7.3f-y,10+z)*Mathf.Rad2Deg;
            WalkFrame(0);
        }
        void AimDeskTower(){
            var p=game.Layout.At(Item.PersonalPC);
            AimAt(p.x,2,p.z);
            if(!deskLeads||!deskLeads.gameObject.activeSelf||aimed!=(int)Item.PersonalPC)throw new Exception("Tower wiring");
            Click("Задние кабели");
        }
        foreach(var item in new[]{Item.Keyboard,Item.Mouse,Item.Display}){
            var p=game.Layout.At(item);
            float mid=Carryable.Size(item).y*.55f;
            AimAt(p.x,mid,p.z);
            if(aimed!=(int)item)throw new Exception("Peripheral target "+item);
            Click("Взять");AimAt(14,0,0);
            if(item==Item.Mouse){Click("Повернуть 90°");WalkFrame(0);}
            Click("Поставить");
            if(!game.Layout.On(item,2,game))throw new Exception("Peripheral storage "+item);
            AimAt(14,mid,0);Click("Взять");
            if(item==Item.Mouse)for(int turn=0;turn<3;turn++)Click("Повернуть 90°");
            AimAt(p.x,0,p.z);Click("Поставить");
        }
        AimDeskTower();
        for(int i=1;i<4;i++)Click("Порт "+i);
        Click("Готово");
        var original=game.Layout.At(Item.PersonalPC);
        AimAt(-16.13f,3,1.13f);
        if(aimed!=(int)Item.Display||!pick.gameObject.activeSelf)throw new Exception("Desk interaction");
        Click("Использовать");
        Click("Этот ПК");Shot("PersonalDDR2");
        if(!Array.Exists(host.GetComponentsInChildren<Text>(),t=>t.text.Contains("2 × 2 ГБ · DDR2")))
            throw new Exception("Starter DDR2 missing");
        Click("Закрыть окно");Click("Магазин");Click("Периферия");Shot("ShopPeripherals");Shot("ShopPeriphV2");Shot("ShopPeriphV3");Click("Категория 3");
        Shot("PersonalStore");Click("Купить 1");Click("В гараж");
        var parcel=game.Layout.boxes[0].position;
        AimAt(parcel.x,.61f,parcel.z);Click("Взять");AimAt(0,0,0);
        for(int i=0;i<16;i++)WalkFrame(.02f);
        Shot("HandsV6_Box");Shot("PartBoxUnpack");Shot("PartBoxV2");Click("Распаковать");
        if(game.Personal.Available(3,true)!=1)throw new Exception("Unpack RAM");
        AimAt(original.x,2,original.z);Click("Взять");
        AimAt(-16.72f,0,1.5f);
        if(validDrop||place.interactable)throw new Exception("Occupied placement enabled");
        AimAt(0,0,0);Shot("CarryGhostV5");Click("Поставить");Click("К верстаку");
        Click("Открыть корпус");Click("Следующая деталь");Click("Следующая деталь");
        PlaceSelected("Замена 1");Click("Оплётка");Shot("PersonalUpgrade");Click("Закрыть корпус");Click("Назад");
        AimAt(3.55f,2,0);Click("Взять");AimAt(original.x,0,original.z);Click("Поставить");
        AimDeskTower();
        if(!rearMode||OS.Connected(0))throw new Exception("Missing AC warning");
        Click("Порт 0");Click("Готово");OpenDesk();
        if(game.Personal.disk.Signal)throw new Exception("No signal");
        Shot("NoSignal");Shot("NoSignalV2");Click("В гараж");
        AimDeskTower();Click("Порт 1");Click("Готово");OpenDesk();
        if(OS.InputReady)throw new Exception("Missing USB warning");
        Shot("MissingUSB");Click("В гараж");
        AimDeskTower();Click("Порт 2");Click("Порт 3");
        rig.MoveCamera(.35f);rig.Tick(Center,false);TrackPorts();
        Shot("RearCables");Shot("RearCablesV2");
        for(int i=0;i<4;i++){
            var e=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=rig.PortScreen(i)};
            var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            canvas.GetComponent<GraphicRaycaster>().Raycast(e,hits);
            if(hits.Count==0||hits[0].gameObject.GetComponentInParent<Button>()!=portTargets[i].GetComponent<Button>())
                throw new Exception("Unreachable rear port "+i);
        }
        Click("Готово");
        OpenDesk();Click("Этот ПК");Shot("PersonalSpecs");
        if(game.Selected(3)!=PartCatalog.Get(3,true)||game.cableColor!=1||
           !Array.Exists(host.GetComponentsInChildren<UnityEngine.UI.Text>(),t=>t.text.Contains("32 ГБ RGB")))
            throw new Exception("Personal computer properties");
        Click("В гараж");
        Debug.Log("PASS personal monitor, shop, RAM swap, return and WinOS properties");
        game=new Workshop{startYear=2024,balance=3000};
        Go(Page.Room);OpenDesk();Click("Магазин");Click("Категория 9");Shot("MarketCase");Click("Купить корпус");
        for(int i=0;i<9;i++){
            Click("Категория "+i);Click(i==3||i==6||i==7?"Купить 1":"Купить 0");
        }
        Click("В гараж");
        if(!game.resale)throw new Exception("No retail project");
        for(int i=0;i<9;i++){
            var parcelId=(Item)(8+i);
            if(!game.Layout.Take(parcelId,game)||!game.Layout.Unpack(game,parcelId,true))
                throw new Exception("Missing purchase "+i);
        }
        CarryClient();
        for(int i=0;i<9;i++)PlaceSelected(i==3||i==6||i==7?"Деталь 2":"Деталь 1");
        Click("Питание / Монитор");Click("Продолжить загрузку");Click("Вставить USB-флешку");AdvanceOS(3.1f);
        Click("Извлечь USB");Click("Bench3D");Click("Запустить тест");AdvanceOS(3.1f);
        Click("В гараж");
        if(!game.Layout.Take(Item.ClientPC,game)||!game.Layout.Place(game,14,0))throw new Exception("Retail return");
        MoveKit(false);Draw();OpenDesk();Click("Барахолка");Shot("BazaarV5");
        Click("Продать 2");Shot("MarketReceipt");
        if(page!=Page.Receipt||profit<=0||game.balance!=3000+profit||game.job>=0)throw new Exception("Sale receipt");
        game=new Workshop{difficulty=AssemblyDifficulty.Standard};
        Go(Page.Room);OpenDesk();Click("Почта / Заказы");Click("Принять 6");CarryClient();
        Click("Задние кабели");
        for(int i=0;i<4;i++)Click("Порт "+i);
        Click("Готово");Click("Питание / Монитор");Click("Продолжить загрузку");Click("Корзина");
        Click("Очистить корзину");Click("Проверить систему");Shot("CleanupVerified");Click("В гараж");
        var zone=GameObject.Find("Garage/Intake glow").GetComponent<Renderer>();
        if(!zone.enabled||!zone.GetComponent<MeshFilter>().sharedMesh)throw new Exception("Missing intake highlight");
        AimAt(3.55f,2,0);Click("Взять");AimAt(14,0,0);
        if(!zone.enabled)throw new Exception("Lost intake highlight");
        for(int i=0;i<16;i++)WalkFrame(.02f);
        var carriedCase=GameObject.Find("Garage/ClientPC").transform;
        var predicted=GameObject.Find("Placement preview").transform;
        if(carriedCase.lossyScale!=predicted.lossyScale||Mathf.Abs(carriedCase.lossyScale.x-10)>.001f)
            throw new Exception("Case grip is not 1:1");
        Shot("HandsCarryPC");Shot("HandsV6_PC");Shot("HandsV6_Final_PC");
        Shot("IntakeGlow");
        Click("Поставить");
        if(zone.enabled)throw new Exception("Stale intake highlight");
        Click("Выдать клиенту");
        if(page!=Page.Receipt||profit!=155)throw new Exception("Intake receipt");
        Debug.Log("PASS retail UI, Bazaar, cleanup and physical handover");
        void DeliverUI(){
            if(!game.CanDeliver)throw new Exception("Incomplete WinOS job "+game.job);
            int done=game.done;
            Click("К выдаче");Click("Выдать клиенту");
            if(page!=Page.Receipt||game.done!=done+1)throw new Exception("WinOS receipt");
        }
        game=new Workshop();game.StartJob(2);BenchFixture();
        Click("Питание / Монитор");Click("Продолжить загрузку");Click("Установщик");Shot("Setup");
        Click("Свернуть");if(!minimized)throw new Exception("Minimize");
        Click("Вкладка Установщик");if(minimized)throw new Exception("Restore");
        for(int i=0;i<3;i++){
            if(i==1)Shot("WinOS_2008");
            Click("Setup "+i);AdvanceOS(.62f);
            AdvanceOS(.68f);
        }
        DeliverUI();
        game=new Workshop{startYear=2013};game.StartJob(3);BenchFixture();
        Click("Питание / Монитор");Click("BIOS");Shot("UEFI_2013");Click("Сохранить и загрузить");
        Click("Пуск");if(!startOpen)throw new Exception("Start menu");Shot("WinOS_2013");
        Click("Пуск ShieldScan");Click("Сканировать");AdvanceOS(1);Shot("ScanLive");
        AdvanceOS(1.1f);Shot("ShieldScan");Click("Очистить");Shot("Protected");DeliverUI();
        game=new Workshop{balance=4200,startYear=2016,day=2};
        game.StartJob(4);BenchFixture();PlaceSelected("Деталь 2");
        Click("Питание / Монитор");Click("BIOS");Shot("UEFI_2018");Click("Сохранить и загрузить");Click("Bench3D");
        Click("Запустить тест");AdvanceOS(2.1f);Shot("GamingLive");Shot("WinOS_2018");
        AdvanceOS(1);Shot("Benchmark");DeliverUI();
        game=new Workshop{startYear=2023,day=2,balance=5000};
        game.StartJob(0);BenchFixture();
        for(int i=0;i<9;i++)PlaceSelected(i==3||i==6||i==7?"Деталь 2":"Деталь 1");
        Click("Питание / Монитор");Click("Продолжить загрузку");Click("Вставить USB-флешку");
        AdvanceOS(3.1f);
        if(game.CanDeliver)throw new Exception("Gaming build skipped benchmark");
        Click("Извлечь USB");Click("Bench3D");Click("Запустить тест");AdvanceOS(3.1f);DeliverUI();
        Debug.Log("PASS complete gaming assembly through WinOS");
        game=new Workshop{startYear=2023,day=1};game.StartJob(2);BenchFixture();
        Click("Питание / Монитор");AdvanceOS(1.7f);Shot("Boot_2024");
        Click("BIOS");Click("Разгон");Click("CPU +MHz +");Click("GPU +MHz +");Click("Применить");
        Shot("UEFI_OC_2024");Click("Сохранить и загрузить");
        if(OS.cpuBoost!=5||OS.gpuBoost!=5||OS.page!=OSPage.Desktop)throw new Exception("Firmware overclock");
        Click("TuneX");Click("Сброс");Click("Закрыть окно");
        Click("Пуск");Click("BIOS");Click("XMP   Выкл");Click("1. SSD   /   2. USB");
        if(!OS.xmp||!OS.usbFirst)throw new Exception("UEFI toggles");
        Shot("UEFI_2024");Click("Сохранить и загрузить");
        foreach(string app in namesOS){
            if(app=="Персонализация")Click("Пуск");
            Click(app);
            if(OS.page==OSPage.Desktop)throw new Exception("Window "+app);
            if(app=="Этот ПК")Shot("WinOS_2024");
            Click("Закрыть окно");
            if(OS.page!=OSPage.Desktop)throw new Exception("Window close "+app);
        }
        Shot("Desktop11");
        Click("Пуск");Click("Пуск TuneX");
        Click("CPU +MHz +");Click("CPU +MHz +");Click("GPU +MHz +");Click("Применить");
        Shot("Overclock");
        var cpuSlider=host.Find("Slider CPU +MHz").GetComponent<Slider>();
        var eventSystem=UnityEngine.EventSystems.EventSystem.current;
        var drag=new UnityEngine.EventSystems.PointerEventData(eventSystem){
            pointerPressRaycast=new UnityEngine.EventSystems.RaycastResult{module=canvas.GetComponent<GraphicRaycaster>()}
        };
        var rail=(RectTransform)cpuSlider.transform;
        drag.position=cam.WorldToScreenPoint(rail.TransformPoint(rail.rect.center));
        cpuSlider.OnPointerDown(drag);
        drag.position=cam.WorldToScreenPoint(rail.TransformPoint(new Vector3(rail.rect.xMax-1,rail.rect.center.y)));
        cpuSlider.OnDrag(drag);
        cpuSlider.OnPointerUp(drag);
        if(tuneCpu!=25||OS.cpuBoost!=10)throw new Exception("Slider preview");
        cpuSlider.value=2;
        Click("CPU +MHz +");Click("CPU +MHz +");Click("Применить");Click("Закрыть окно");
        Click("Bench3D");Click("Запустить тест");AdvanceOS(1.9f);
        if(!artifacts.activeSelf)throw new Exception("Missing artifacts");
        AdvanceOS(.36f);AdvanceOS(.95f);Shot("BSOD_2024");
        Click("Перезапустить ПК");Click("Продолжить загрузку");
        Click("Пуск");Click("Перезагрузка");Click("Продолжить загрузку");Click("Пуск");Click("Выключить");
        if(OS.Powered||page!=Page.Bench)throw new Exception("Shutdown");
        Debug.Log("PASS WinOS Start, windows, setup, scan, gaming delivery and shutdown");
        game=new Workshop();Go(Page.Room);OpenDesk();Click("Почта / Заказы");Click("Принять 5");CarryClient();
        Click("Питание / Монитор");
        if(OS.Powered||!game.Hint)throw new Exception("Dead PSU feedback");
        Click("Снять");
        if(!game.Interact()||!game.removed)throw new Exception("PSU removal");
        Changed();
        if(!game.Interact())throw new Exception("PSU install");
        Changed();
        Click("Питание / Монитор");Click("Продолжить загрузку");Click("Bench3D");
        Click("Запустить тест");AdvanceOS(3.1f);DeliverUI();
        for(int fault=0;fault<4;fault++){
            game=new Workshop{done=fault,difficulty=AssemblyDifficulty.Realistic};
            game.StartJob(5);BenchFixture();
            if(fault==2){
                Click("Питание / Монитор");AdvanceOS(4.1f);Click("Bench3D");Click("Запустить тест");
                AdvanceOS(2.4f);Shot("BSOD_2008");AdvanceOS(2.6f);Click("К корпусу");
            }
            for(int i=0;i<game.Suspect;i++)Click("Следующая деталь");
            Click("Снять");
            for(int step=0;game.Working&&step<50;step++){
                var target=pc.GetComponentInChildren<SphereCollider>();
                if(!target)throw new Exception("Missing repair target "+game.action);
                Vector2 pos=cam.WorldToScreenPoint(target.transform.position);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                try{CheckSurface(pos,assemblyTouch);}
                catch(Exception e){throw new Exception(game.breakdown+" "+game.action+" "+game.ScrewProgress,e);}
                int hit=rig.Hit(pos);
                if(hit<0)throw new Exception("Repair touch "+game.action);
                if(game.action==AssemblyAction.Paste){
                    var e=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=pos,pointerId=77};
                    assemblyTouch.OnPointerDown(e);ApplyPaste(1.25f);assemblyTouch.OnPointerUp(e);
                }else{
                    var op=Operate(hit);
                    while(op.MoveNext())if(op.Current is System.Collections.IEnumerator anim)while(anim.MoveNext()){}
                }
            }
            if(!game.Ready)throw new Exception("Repair stalled "+game.action);
        }
        Debug.Log("PASS realistic repair targets and repaste");
        client.StartJob(3);
        game=client;BenchFixture();
        Go(Page.Menu);Click("Как играть");Shot("Help");
        Play(true);Click("К верстаку");PlaceSelected("Деталь 1");
        Shot("Free");
        theme=1;Tint();Go(Page.Menu);Shot("LightMenu");
        theme=2;Tint();Go(Page.Menu);Shot("NightMenu");
        rt.Release();rt=new RenderTexture(1600,720,24);cam.targetTexture=rt;
        LayoutPass(true);
        game=new Workshop{sandbox=true};game.StartJob(0);
        for(int i=0;i<9;i++)if(!game.Fit())throw new Exception("Sandbox fixture");
        BenchFixture();Click("Питание / Монитор");Click("Продолжить загрузку");
        Click("Вставить USB-флешку");AdvanceOS(3.1f);
        foreach(int version in new[]{8,10,11,7}){
            Click("Сменить эпоху");
            if(Version!=version||game.CurrentYear!=2008||OS.page!=OSPage.Desktop||
               display.sharedMaterial.GetTexture("_BaseMap")!=Wallpaper)throw new Exception("Sandbox era "+version);
            Click("Установщик");Shot("WinOSWide"+version);Click("Закрыть окно");
        }
        previewVersion=0;
        Debug.Log("PASS sandbox era switch, TestScreen and 20:9 desktop");
        theme=0;Tint();Play(true);Click("К верстаку");Shot("CardsWide");CheckCards();
        var savedFree=free;
        free=new Workshop{sandbox=true};
        Play(true);
        for(int i=0;i<7;i++)if(!free.Fit(i==6))throw new Exception("PSU fixture");
        free.SetDifficulty(AssemblyDifficulty.Standard);
        BenchFixture();
        if(game.Problem(false)!="БП < "+game.Selected(6).minPsu+" Вт")throw new Exception("PSU rating");
        Shot("PowerCards");CheckCards();
        free=savedFree;
        Play(false);Shot("WideRoom");
        Click("К верстаку");Shot("WideBench");
        rt.Release();rt=new RenderTexture(1024,768,24);cam.targetTexture=rt;
        Go(Page.Menu);Shot("Tablet");
        Play(false);Shot("TabletRoom");
        if(free.step!=1||career.done!=1)throw new Exception("Sandbox state");
        rt.Release();rt=new RenderTexture(1440,810,24);cam.targetTexture=rt;
        objective.gameObject.SetActive(false);canvas.enabled=false;
        cam.transform.SetPositionAndRotation(new Vector3(-12,7.8f,-33),Quaternion.Euler(9,24,0));
        Shot("Workshop");
        canvas.enabled=true;
        // Exercise the same hit regions used on phones, including the extreme camera angles.
        free=new Workshop{sandbox=true,difficulty=AssemblyDifficulty.Realistic};
        Play(true);Click("К верстаку");
        Shot("Glass");
        void DriverView(int screw,string name){
            var driverTurn=rig.Animate(game,screw);
            if(!driverTurn.MoveNext())throw new Exception("No screwdriver");
            Shot(name);
            var start=rig.CheckDriver(screw);
            bool rotated=false;
            while(driverTurn.MoveNext())
                rotated|=Quaternion.Angle(start,rig.CheckDriver(screw))>1;
            if(!rotated||rig.DriverVisible)throw new Exception(name+" animation");
            Debug.Log("PASS "+name+" bit on screw, axial rotation and release");
            Draw();
        }
        DriverView(0,"HandDriverLowerLeft");
        DriverView(1,"HandDriverLowerRight");
        DriverView(2,"HandDriverLeft");
        DriverView(3,"HandDriver");
        var first=pc.GetComponentInChildren<SphereCollider>();
        Vector2 startPoint=cam.WorldToScreenPoint(first.transform.position);
        var swipe=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
            position=startPoint,pointerId=9,delta=new Vector2(12,0)};
        float initialAngle=rig.angle;
        assemblyTouch.OnPointerDown(swipe);
        swipe.position+=swipe.delta;
        assemblyTouch.OnDrag(swipe);
        assemblyTouch.OnPointerUp(swipe);
        if(busy||rig.angle==initialAngle||game.screwMask!=0)throw new Exception("Swipe threshold");
        int budget=60;
        while(!game.Ready){
            if(--budget<0)throw new Exception("Stalled at "+game.action);
            if(game.action==AssemblyAction.Select){
                CheckCards();
                Click("Деталь 1");
                if(game.Part==0){Click("Деталь 1");if(!comparing)throw new Exception("Comparison");}
            }
            if(game.Screwing&&game.fastenerPart==7&&game.ScrewProgress==0)Shot("RearPSU");
            var hit=pc.GetComponentInChildren<SphereCollider>();
            if(!hit||!hit.isTrigger||hit.radius<.35f)throw new Exception("Missing touch target "+game.action);
            rig.zoom=1.16f;
            foreach(float view in new[]{-43f,59f,13f}){
                rig.angle=view;rig.Tick(Center,false);
                foreach(var active in pc.GetComponentsInChildren<SphereCollider>()){
                    Vector2 point=cam.WorldToScreenPoint(active.transform.position);
                    if(rig.Hit(point)<0||H-point.y/S<Y+76||H-point.y/S>ShelfTop||point.x/S>R||point.x/S<L)
                        throw new Exception("Unreachable "+game.action+" "+point+" angle "+view);
                }
            }
            Vector2 pos=cam.WorldToScreenPoint(hit.transform.position);
            var e=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=pos,pointerId=7};
            Canvas.ForceUpdateCanvases();
            cam.Render();
            CheckSurface(pos,assemblyTouch);
            if(pending||game.action==AssemblyAction.Paste){
                assemblyTouch.OnPointerDown(e);
                if(applying){ApplyPaste(1.25f);Shot("Paste");}
                e.position+=new Vector2(11,0);
                assemblyTouch.OnPointerUp(e);
            }else{
                if(game.action==AssemblyAction.Connect&&game.wire==0&&game.portSelected)Shot("Ports");
                var routine=Operate(rig.Hit(pos));
                while(routine.MoveNext()){
                    if(routine.Current is System.Collections.IEnumerator animation)
                        while(animation.MoveNext()){}
                }
            }
        }
        if(game.Hot||Mathf.Abs(game.paste-.75f)>.001f)throw new Exception("Paste hold");
        Debug.Log("PASS component cards, compatibility, installed details, 16:9 and 20:9");
        Debug.Log("PASS realistic bench targets, zoom, paste and cable pairs");
        cam.targetTexture=null;rt.Release();
        Destroy(overlay.gameObject);
        if(hiddenControls!="")throw new Exception("Carry controls occluded"+hiddenControls);
    }
}
internal sealed partial class Rig
{
    public bool DriverVisible=>driver&&driver.gameObject.activeInHierarchy;
    public Quaternion CheckDriver(int index){
        var screw=screws[Array.IndexOf(Groups,Workshop.Glass)+index];
        if(!DriverVisible||Vector3.Distance(driver.position,screw.position)>.001f||
           Vector3.Dot(driver.up,-screw.forward)<.99999f||Vector3.Dot(driver.right,screw.right)<.99999f)
            throw new Exception("Driver alignment "+index);
        float capY=cam.WorldToViewportPoint(driver.TransformPoint(Vector3.up*.219f)).y;
        if(capY<.19f||capY>.86f)throw new Exception($"Driver behind HUD {index}: {capY}");
        return driver.rotation;
    }
    public bool CanAtRest=>can.localPosition==rest&&can.localScale==canScale&&can.localRotation==Quaternion.identity;
}
#endif
