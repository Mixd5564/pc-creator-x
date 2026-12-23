#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public partial class PCGame
{
    public void Preview(){
        Directory.CreateDirectory("Builds");
        var rt=new RenderTexture(1440,810,24);
        cam.targetTexture=rt;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;
        canvas.worldCamera=cam;
        canvas.planeDistance=1;
        void Shot(string name){
            Canvas.ForceUpdateCanvases();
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
        career=new Workshop();free=new Workshop{sandbox=true};manual=true;
        void Click(string caption){
            foreach(var b in host.GetComponentsInChildren<Button>()){
                if(b.name!=caption||!b.interactable)continue;
                b.onClick.Invoke();
                return;
            }
            throw new Exception("Missing enabled button: "+caption);
        }
        theme=0;Tint();
        Go(Page.Menu);
        Shot("Menu");
        Click("Начать карьеру");
        Shot("Room");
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
        if(LimitPosition(new Vector3(22,0,-24)).x>17.36f)throw new Exception("Shelf collision");
        eye=new Vector3(0,7.3f,-11);yaw=180;pitch=9;WalkFrame(0);Shot("Doors");
        eye=new Vector3(-14,7.3f,-30);yaw=32;pitch=11;WalkFrame(0);Shot("Side");
        SpawnPlayer();WalkFrame(0);
        Click("Пауза");Shot("Pause");Click("Настройки");Shot("Options");
        Click("Светлая");Shot("Daylight");Click("Неон");Shot("Neon");
        Click("Назад");Click("Продолжить");
        Click("Финансы");Shot("Finance");Click("Назад");
        theme=0;Tint();Draw();
        Click("Открыть заказы");
        Shot("Orders");
        Click("Принять 0");
        for(int i=0;i<9;i++){
            Click("Деталь 1");
            if(i==6)Shot("Bench");
            Click("+");
            if(game.step!=i+1)throw new Exception("Assembly did not advance");
        }
        verified=true;Draw();Shot("Ready");
        Click("Выдать клиенту");
        if(career.done!=1||career.balance!=1637)throw new Exception("Incorrect receipt "+career.balance);
        Shot("Receipt");
        Click("К заказам");
        game.Cancel();game.StartJob(1);Go(Page.Bench);Shot("Cleaning");
        Click("Отменить заказ");Shot("Cancel");Click("Продолжить");
        Click("Назад");Click("К верстаку");
        if(game.job!=1)throw new Exception("Lost job");
        for(int i=0;i<3;i++)Click("Продуть");
        if(!game.Ready)throw new Exception("Dust");
        Go(Page.Menu);Click("Как играть");Shot("Help");
        manual=false;Play(true);Click("К верстаку");Click("Деталь 1");
        Shot("Free");
        theme=1;Tint();Go(Page.Menu);Shot("LightMenu");
        theme=2;Tint();Go(Page.Menu);Shot("NightMenu");
        rt.Release();rt=new RenderTexture(1600,720,24);cam.targetTexture=rt;
        theme=0;Tint();Play(false);Shot("WideRoom");
        Click("К верстаку");Shot("WideBench");
        rt.Release();rt=new RenderTexture(1024,768,24);cam.targetTexture=rt;
        Go(Page.Menu);Shot("Tablet");
        Play(false);Shot("TabletRoom");
        if(free.step!=1||career.done!=1)throw new Exception("Sandbox state");
        cam.targetTexture=null;rt.Release();
    }
}
#endif
