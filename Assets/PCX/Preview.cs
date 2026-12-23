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
        Go(Page.Menu);
        Shot("Menu");
        Click("Начать карьеру");
        Shot("Orders");
        Click("Принять");
        for(int i=0;i<9;i++){
            Click("");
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
        Go(Page.Options);Shot("Options");
        manual=false;Play(true);Click("");
        if(free.step!=1||career.done!=1)throw new Exception("Sandbox state");
        cam.targetTexture=null;rt.Release();
    }
}
#endif
