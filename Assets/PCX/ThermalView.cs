using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector3;

internal sealed partial class Rig
{
    // The only transient property blocks in the player belong to the sensors.
    Material heat;
    readonly List<(Renderer renderer,Material[] slots,int channel)> originals=new();
    readonly int[] readings=new int[10];
    readonly MaterialPropertyBlock[] infrared=new MaterialPropertyBlock[10];
    public static Color HeatColor(int value){
        Color stop(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        Color Band(int low,int high,int a,int b)=>Color.Lerp(stop(a),stop(b),Mathf.InverseLerp(low,high,value));
        if(value<=35)return Band(24,35,0x3534ab,0x226cfb);
        if(value<=48)return Band(35,48,0x226cfb,0x04e0cc);
        if(value<=65)return Band(48,65,0x04e0cc,0xc0ef25);
        if(value<=80)return Band(65,80,0xc0ef25,0xff880e);
        if(value<=95)return Band(80,95,0xff880e,0xff130b);
        if(value<=101)return Band(95,101,0xff130b,0xff0100);
        return Band(101,110,0xff0100,0xfff7c4);
    }
    public void StartThermal(Workshop w){
        if(originals.Count!=0)return;
        glass.SetActive(false);
        if(!heat)heat=new Material(Resources.Load<Shader>("Thermal")){name="Thermal sensors"};
        for(int i=0;i<readings.Length;i++){
            infrared[i]??=new MaterialPropertyBlock();
            readings[i]=-1;
        }
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
            if(!r.enabled||r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)continue;
            int channel=8;
            for(int i=0;i<8;i++)
                if(r.transform.IsChildOf(parts[i])||upgrades[i]&&r.transform.IsChildOf(upgrades[i])){channel=i;break;}
            if(channel==5&&(r.name.StartsWith("Radiator")||r.name.StartsWith("Hose")||r.name.Contains("_Rad")))channel=9;
            var slots=r.sharedMaterials;
            var tint=new Material[slots.Length];
            for(int i=0;i<tint.Length;i++)tint[i]=heat;
            originals.Add((r,slots,channel));
            r.sharedMaterials=tint;
        }
        RefreshThermal(w);
    }
    public void RefreshThermal(Workshop w){
        var vrm=ProbePoint(0);
        int changed=1;
        for(int i=0;i<readings.Length;i++){
            int t=i==8?27:i==9?Mathf.Max(24,readings[5]-17):w.os.Sensor(w,i);
            if(t==readings[i])continue;
            readings[i]=t;
            changed|=1<<i;
            var color=HeatColor(t).linear;
            // Keep the red end bright through the garage ACES shoulder.
            color.r*=1+.55f*Mathf.InverseLerp(85,101,t);
            var block=infrared[i];
            block.SetVector("_EmissionColor",color*.97f);
            block.SetVector("_BaseColor",color*.03f);
        }
        infrared[0].SetVector("_Vrm",new Vector4(vrm.x,vrm.y,vrm.z,1));
        foreach(var pair in originals)
            if((changed&(1<<pair.channel))!=0)
                for(int i=0;i<pair.slots.Length;i++)pair.renderer.SetPropertyBlock(infrared[pair.channel],i);
    }
    public void StopThermal(){
        foreach(var pair in originals)if(pair.renderer){
            pair.renderer.sharedMaterials=pair.slots;
            for(int i=0;i<pair.slots.Length;i++)pair.renderer.SetPropertyBlock(null,i);
            pair.renderer.SetPropertyBlock(null);
        }
        originals.Clear();
    }
    public void DisposeSensors(){
        StopThermal();
        if(heat)Object.Destroy(heat);
        if(postSurface)Object.Destroy(postSurface);
        if(postTexture)Object.Destroy(postTexture);
    }
    public V ProbePoint(int slot)=>slot==0?root.TransformPoint(new V(-1.43f,3.21f,.31f)):Target(slot==1?5:slot,false);
}

public partial class PCGame
{
    bool thermal;
    static readonly int[] sensors={0,1,7,3,4,6};
    static readonly string[] sensorNames={"VRM","CPU","БП","ОЗУ","Диск","GPU"};
    Text thermalFan,thermalNoise;
    int lastThermalRpm,lastThermalNoise;
    readonly Text[] badges=new Text[6];
    readonly Image[] traces=new Image[6],pins=new Image[6];
    readonly int[] shownHeat=new int[6];

    void ThermalSwitch(){
        thermal=!thermal;
        rig.ResetCamera(true);
        summaryOpen=componentList=orderOpen=false;
        notice="";
        Draw();
    }
    void ThermalHud(){
        PrepareSensorText();
        rig.viewCenter=.5f;rig.viewSpan=.77f;rig.shelf=false;
        var touch=Panel(0,Y+78,W,542,ink,0);
        touch.raycastTarget=true;
        var drag=touch.gameObject.AddComponent<TouchArea>();
        drag.onSwipe=d=>rig.Adjust(-d.x*.16f/S,1);
        Tile(L,Y+19,286,63,ink,.98f);
        Icon(Symbol.Target,L+15,Y+34,33,accentText);
        Txt("Тепловизор",L+61,Y+19,214,63,25,white,1);
        Btn("К верстаку",R-207,Y+19,207,63,ThermalSwitch,true);
        float y=Y+173;
        Tile(L,y,146,364,ink,.97f);
        Txt("ШКАЛА  °C",L+17,y+9,122,40,17,muted,1);
        int[] stops={110,95,80,65,50,35,24};
        for(int i=0;i<stops.Length;i++){
            float top=y+49+i*43;
            var color=Rig.HeatColor(stops[i]);
            Tile(L+19,top+6,28,28,white,1,null,7).color=color;
            Txt(stops[i]+(i==0?"+":""),L+60,top,76,40,22,white,1);
        }
        var hud=DynamicHud();
        for(int i=0;i<6;i++){
            shownHeat[i]=-1;
            var line=traces[i]=Panel(0,0,1,2,white,1,hud);
            line.rectTransform.pivot=new Vector2(0,.5f);
            pins[i]=Circle(0,0,11,white,1,hud);
            float x=W/2+(i<3?-394:238);
            float top=Y+new[]{175,284,492,204,362,449}[i];
            var bg=Card(x,top,156,48,0x0f172a,.98f,10,-1,hud);
            badges[i]=Txt("",9,0,138,48,20,white,1,TextAnchor.MiddleCenter,bg.transform);
        }
        string state=OS.relayTrip?"Защита сработала":OS.Crashed?OS.stopCode:!OS.Powered?"Питание выключено":
            OS.operation==OSOperation.Benchmark?"Bench3D   /   Под нагрузкой":OS.NoVideo?"Нет сигнала":OS.Starting?"POST":"Питание включено";
        Tile(L,Y+632,440,64,ink,.98f);
        Circle(L+19,Y+657,13,OS.Powered?good:warning);
        Txt(state,L+48,Y+632,380,64,21,white,1);
        bool test=OS.Powered&&OS.postPassed&&!OS.Busy&&!OS.diskError&&OS.installed;
        Btn(OS.Powered?"Выключить":"Включить ПК",R-438,Y+632,207,64,()=>{
            if(OS.Powered)OS.Shutdown();else PowerOn();
            Save();Draw();
        });
        bool running=OS.operation==OSOperation.Benchmark;
        Btn(running?"Стоп Bench3D":"Bench3D",R-215,Y+632,215,64,()=>{
            if(running){OS.StopTest();Save();Draw();return;}
            if(OS.Starting||OS.page==OSPage.Bios)OS.Boot();
            if(OS.Open(OSPage.Bench))OS.Start(OSOperation.Benchmark);
            Draw();
        },true,test||running,22,running?"Danger":null);
        lastThermalRpm=-1;
        if(OS.Powered){
            var panel=Card(L+300,Y+19,331,63,0x0f172a,.94f);
            panel.name="RPM";
            Icon(Symbol.Fan,L+317,Y+34,33,cyan);
            thermalFan=Txt("",L+357,Y+19,119,63,21,0xe2e8f0,1,TextAnchor.MiddleRight,hud);
            thermalNoise=Txt("",L+494,Y+19,123,63,21,0xe2e8f0,1,TextAnchor.MiddleLeft,hud);
            hud.SetAsLastSibling();
        }
    }
    void ThermalFrame(){
        rig.RefreshThermal(game);
        if(OS.Powered){
            var s=OS.Measure(game,OS.Stress);
            if(lastThermalRpm!=s.rpm||lastThermalNoise!=s.noise){
                lastThermalRpm=s.rpm;lastThermalNoise=s.noise;
                thermalFan.text=rpmText[s.rpm];thermalNoise.text=noiseText[s.noise];
            }
        }
        for(int i=0;i<6;i++){
            int t=OS.Sensor(game,sensors[i]);
            var badge=badges[i];
            var line=traces[i].rectTransform;
            if(shownHeat[i]!=t){
                var tint=Rig.HeatColor(t);
                pins[i].color=tint;traces[i].color=Color.Lerp(tint,Color.white,.45f);
                badge.color=Color.Lerp(tint,Color.white,.65f);
                badge.text=sensorText[i][t];shownHeat[i]=t;
            }
            var p=cam.WorldToScreenPoint(rig.ProbePoint(sensors[i]));
            Vector2 point=new Vector2(p.x/S,p.y/S-H);
            Vector2 start=((RectTransform)badge.transform.parent).anchoredPosition+new Vector2(i<3?156:0,-24);
            pins[i].rectTransform.anchoredPosition=point+new Vector2(-5.5f,5.5f);
            line.anchoredPosition=start;
            var delta=point-start;
            line.sizeDelta=new Vector2(delta.magnitude,2);
            line.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        }
    }
}
