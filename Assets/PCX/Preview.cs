#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public partial class PCGame
{
    public void Preview(Action<string,RectTransform> verify=null){
        Directory.CreateDirectory("Builds");
        var rt=new RenderTexture(1440,810,24);
        cam.targetTexture=rt;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;
        canvas.worldCamera=cam;
        canvas.planeDistance=1;
        void Shot(string name){
            Canvas.ForceUpdateCanvases();
            verify?.Invoke(name,host);
            foreach(var icon in host.GetComponentsInChildren<Glyph>())
                if(!icon.canvasRenderer||icon.canvasRenderer.GetMesh()==null||icon.canvasRenderer.GetMesh().vertexCount<4)
                    throw new Exception("No graphic for "+icon.symbol);
            cam.Render();cam.Render();
            RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            tex.Apply();
            File.WriteAllBytes("Builds/"+name+".png",tex.EncodeToPNG());
            RenderTexture.active=null;
            Destroy(tex);
        }
        career=new Workshop();free=new Workshop{sandbox=true};difficulty=AssemblyDifficulty.Arcade;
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
        Shot("Menu");
        var pc=GameObject.Find("PC • Orion").transform;
        void CheckBuild(int expectedFans){
            int fans=0;
            foreach(var f in pc.GetComponentsInChildren<MeshFilter>()){
                if(f.name.StartsWith("FanBlade"))fans++;
                if(f.transform.IsChildOf(pc.Find("case_mid(Clone)")))continue;
                bool rear=f.name=="RearIO";
                bool screw=f.name.StartsWith("screw");
                bool glassScrew=screw&&f.transform.localPosition.z< -1.05f;
                bool rearScrew=screw&&f.transform.localPosition.x< -2.05f;
                var m=pc.worldToLocalMatrix*f.transform.localToWorldMatrix;
                var b=f.sharedMesh.bounds;
                for(int i=0;i<8;i++){
                    var p=m.MultiplyPoint3x4(new Vector3((i&1)==0?b.min.x:b.max.x,
                        (i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z));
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
        CheckBuild(8);
        Click("Начать карьеру");Shot("Career");
        Click("Следующий год");Shot("CareerNext");
        if(selectedYear!=2009)throw new Exception("Year forward");
        foreach(var b in host.GetComponentsInChildren<Button>())
            if(b.name=="Начать в 2009"&&b.interactable!=progress.Unlocked(2009))throw new Exception("Year lock");
        Click("Предыдущий год");Click("Начать в 2008");
        for(int i=0;i<3;i++){
            eye=new Vector3(Garage.Stations[i].x,7.3f,-8);
            yaw=0;pitch=24;WalkFrame(0);
            if(closest!=i)throw new Exception("Unreachable station "+i);
        }
        SpawnPlayer();WalkFrame(0);Shot("Room");
        if(!objective.gameObject.activeSelf||objective.position.x!=Garage.Stations[0].x)throw new Exception("Orders marker");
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
        for(int side=-1;side<=1;side+=2){
            for(int z=-29;z<=-15;z++)
                if(Mathf.Abs(LimitPosition(new Vector3(side*22,0,z)).x)>17.36f)throw new Exception("Shelf collision");
            if(LimitPosition(new Vector3(side*22,0,0)).z> -6.24f)throw new Exception("Bench or bin collision");
        }
        Debug.Log("PASS both rack boundaries, bin, worktop and three reachable stations");
        eye=new Vector3(0,7.3f,-11);yaw=180;pitch=9;WalkFrame(0);Shot("Doors");
        eye=new Vector3(-14,7.3f,-30);yaw=32;pitch=11;WalkFrame(0);Shot("Side");
        SpawnPlayer();WalkFrame(0);
        Click("Пауза");Shot("Pause");Click("Настройки");
        foreach(int id in new[]{0,1,2}){
            Click(Presets[id]);verify?.Invoke("Preset"+id,host);
            if(graphicsLevel!=id||!Mathf.Approximately(mobile.renderScale,new[]{.75f,.9f,1f}[id])||
                RenderSettings.sun.shadows!=(LightShadows)id||bloom.active!=(id>0)||
                QualitySettings.renderPipeline!=mobile)throw new Exception("Graphics "+id);
        }
        Click("Выкл.");if(vibration.Enabled)throw new Exception("Haptics off");
        Click("Вкл.");if(!vibration.Enabled)throw new Exception("Haptics on");
        Click("Показать FPS");if(!fpsLabel)throw new Exception("FPS on");
        Click("Скрыть FPS");if(fpsLabel)throw new Exception("FPS off");
        Shot("Options");
        Click("Светлая");Shot("Daylight");Click("Неон");Shot("Neon");
        Click("Назад");Click("Продолжить");
        Click("Финансы");Shot("Finance");Click("Назад");
        theme=0;Tint();Draw();
        Click("Открыть заказы");
        Shot("Orders");Shot("OrdersV4");
        Click("Принять 0");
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
                    price|=label.text==Money(item.price);
                    badge|=label.text==(reason==""?"Подходит":reason);
                    if(label.cachedTextGenerator.lineCount>1)throw new Exception("Card line wraps "+label.text);
                }
                if(!title||!spec||!year||!price||badge==game.Real)throw new Exception("Card fields "+item.id);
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
            CheckCards();
            Click("Деталь 1");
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
        Click("Питание / Монитор");Shot("Post");
        Click("BIOS");Shot("BIOS");Shot("BIOS_2008");
        Click("XMP   Выкл");Click("Сохранить и загрузить");
        Shot("NoBoot");
        Click("Вставить USB-флешку");AdvanceOS(1.6f);Shot("InstallOS");AdvanceOS(1.6f);
        if(OS.page!=OSPage.Desktop||!game.CanDeliver)throw new Exception("USB boot");
        Shot("DesktopOS");
        Click("Этот ПК");Click("RGB");Click("Закрыть окно");
        Click("К корпусу");
        if(OS.rgbMode!=RGBMode.Orange)throw new Exception("RGB in properties");
        Click("RGB");if(OS.rgbMode!=RGBMode.Purple)throw new Exception("RGB at bench");
        Shot("RGB");Shot("UsbBench");
        if(!pc.Find("usb_drive"))throw new Exception("USB missing on case");
        var display=GameObject.Find("Garage/workbench/TestScreen").GetComponent<Renderer>();
        var monitorTap=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
            position=cam.WorldToScreenPoint(display.bounds.center),pointerId=21};
        CheckSurface(monitorTap.position,assemblyTouch);
        assemblyTouch.OnPointerDown(monitorTap);assemblyTouch.OnPointerUp(monitorTap);
        if(page!=Page.Monitor||OS.page!=OSPage.Desktop)throw new Exception("Physical monitor tap");
        Click("Bench3D");Click("Запустить тест");
        AdvanceOS(1.95f);Shot("BenchmarkLive");AdvanceOS(1.1f);Shot("BenchmarkBase");
        if(OS.score<=0)throw new Exception("Benchmark");
        Click("Извлечь USB");Click("К корпусу");Shot("Ready");CheckBuild(7);
        Click("Выдать клиенту");
        if(career.done!=1||career.balance!=1637)throw new Exception("Incorrect receipt "+career.balance);
        Shot("Receipt");Shot("ReceiptV4");
        if(!host.Find("Чек заказа")||receiptItems.Count!=3||profit!=337||expense!=813||charges!=0)
            throw new Exception("Receipt totals");
        Click("Продолжить");
        game.Cancel();game.StartJob(1);Go(Page.Bench);
        Click("Заказ");Click("Отменить заказ");Shot("Cancel");Click("Продолжить");
        Click("Назад");Shot("BenchGoal");
        if(!objective.gameObject.activeSelf||objective.position.x!=Garage.Stations[1].x)throw new Exception("Bench marker");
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
                if(jet.particleCount<1||jet.main.maxParticles>40)throw new Exception("Dust plume");
                Shot("DustSpray");
            }
            if(i==9)Shot("DustFloor");
            Spray(.37f);
            if(!airGesture)throw new Exception("Air interrupted "+i);
            Spray(.08f);
            assemblyTouch.OnPointerUp(e);
        }
        if(!game.CanDeliver||game.DustProgress<1||spraying)throw new Exception("Dust");
        Shot("DustClean");
        Debug.Log("PASS ten dust hit regions, camera lock and release");
        game.Cancel();
        var client=career;
        void DeliverUI(){
            if(!game.CanDeliver)throw new Exception("Incomplete WinOS job "+game.job);
            int done=game.done;
            Click("К выдаче");Click("Выдать клиенту");
            if(page!=Page.Receipt||game.done!=done+1)throw new Exception("WinOS receipt");
        }
        game=new Workshop();game.StartJob(2);Go(Page.Bench);
        Click("Питание / Монитор");Click("Продолжить загрузку");Click("Установщик");Shot("Setup");
        Click("Свернуть");if(!minimized)throw new Exception("Minimize");
        Click("Вкладка Установщик");if(minimized)throw new Exception("Restore");
        for(int i=0;i<3;i++){
            if(i==1)Shot("WinOS_2008");
            Click("Setup "+i);AdvanceOS(.62f);
            AdvanceOS(.68f);
        }
        DeliverUI();
        game=new Workshop{startYear=2013};game.StartJob(3);Go(Page.Bench);
        Click("Питание / Монитор");Click("BIOS");Shot("UEFI_2013");Click("Сохранить и загрузить");
        Click("Пуск");if(!startOpen)throw new Exception("Start menu");Shot("WinOS_2013");
        Click("Пуск ShieldScan");Click("Сканировать");AdvanceOS(1);Shot("ScanLive");
        AdvanceOS(1.1f);Shot("ShieldScan");Click("Очистить");Shot("Protected");DeliverUI();
        game=new Workshop{balance=4200,day=10*Workshop.DaysPerYear+2};
        game.StartJob(4);Go(Page.Bench);Click("Деталь 2");
        Click("Питание / Монитор");Click("BIOS");Shot("UEFI_2018");Click("Сохранить и загрузить");Click("Bench3D");
        Click("Запустить тест");AdvanceOS(2.1f);Shot("GamingLive");Shot("WinOS_2018");
        AdvanceOS(1);Shot("Benchmark");DeliverUI();
        game=new Workshop{day=16*Workshop.DaysPerYear+2,balance=5000};
        game.StartJob(0);Go(Page.Bench);
        for(int i=0;i<9;i++)Click(i==3||i==6||i==7?"Деталь 2":"Деталь 1");
        Click("Питание / Монитор");Click("Продолжить загрузку");Click("Вставить USB-флешку");
        AdvanceOS(3.1f);
        if(game.CanDeliver)throw new Exception("Gaming build skipped benchmark");
        Click("Извлечь USB");Click("Bench3D");Click("Запустить тест");AdvanceOS(3.1f);DeliverUI();
        Debug.Log("PASS complete gaming assembly through WinOS");
        game=new Workshop{day=16*Workshop.DaysPerYear+1};game.StartJob(2);Go(Page.Bench);
        Click("Питание / Монитор");Click("Продолжить загрузку");
        Click("Пуск");Click("BIOS");Click("XMP   Выкл");Click("1. SSD   /   2. USB");
        if(!OS.xmp||!OS.usbFirst)throw new Exception("UEFI toggles");
        Shot("UEFI_2024");Click("Сохранить и загрузить");
        foreach(string app in namesOS){
            Click(app);
            if(OS.page==OSPage.Desktop)throw new Exception("Window "+app);
            if(app=="Этот ПК")Shot("WinOS_2024");
            Click("Закрыть окно");
            if(OS.page!=OSPage.Desktop)throw new Exception("Window close "+app);
        }
        Shot("Desktop11");
        Click("Пуск");Click("Перезагрузка");Click("Продолжить загрузку");Click("Пуск");Click("Выключить");
        if(OS.Powered||page!=Page.Bench)throw new Exception("Shutdown");
        Debug.Log("PASS WinOS Start, windows, setup, scan, gaming delivery and shutdown");
        client.StartJob(3);
        game=client;
        Go(Page.Menu);Click("Как играть");Shot("Help");
        Play(true);Click("К верстаку");Click("Деталь 1");
        Shot("Free");
        theme=1;Tint();Go(Page.Menu);Shot("LightMenu");
        theme=2;Tint();Go(Page.Menu);Shot("NightMenu");
        rt.Release();rt=new RenderTexture(1600,720,24);cam.targetTexture=rt;
        game=new Workshop{sandbox=true};game.StartJob(0);
        for(int i=0;i<9;i++)if(!game.Fit())throw new Exception("Sandbox fixture");
        Go(Page.Bench);Click("Питание / Монитор");Click("Продолжить загрузку");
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
        Go(Page.Bench);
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
    }
}
#endif
