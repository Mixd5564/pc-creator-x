using UnityEngine;
using V=UnityEngine.Vector3;

public enum PowerLed { Off, Standby, Green }

public sealed partial class VirtualOS
{
    // Zero is also the value read from a pre-cables save.
    public int unplugged;
    public bool Connected(int port)=>(unplugged&(1<<port))==0;
    public bool AllConnected=>unplugged==0;
    public bool Signal=>Connected(0)&&Connected(1);
    public PowerLed Indicator(bool monitor,bool awake=false)=>!Connected(0)?PowerLed.Off:
        (Powered||awake)&&(!monitor||Signal)?PowerLed.Green:PowerLed.Standby;
    public bool InputReady=>Connected(2)&&Connected(3);
    public void Disconnect(){Shutdown();unplugged=15;postPassed=false;}
    public void ConnectAll()=>unplugged=0;
    public void TogglePort(int port){
        if(port<0||port>3)return;
        unplugged^=1<<port;
        if(!Connected(0)){Shutdown();postPassed=false;}
    }
}

internal sealed partial class Rig
{
    readonly LineRenderer[] cords=new LineRenderer[8];
    readonly Transform[] plugs=new Transform[8];
    readonly Material cordMat=new Material(Resources.Load<Material>("Models/PC/Carbon"));
    void BuildRearPanel(){
        for(int desk=0;desk<2;desk++){
            var strip=new Metal();
            strip.Box(Garage.Stations[desk].x,-1.62f,4.52f,1.66f,.55f,.13f,0x263346);
            strip.Bake("AC strip",room,Resources.Load<Material>("Models/Workshop/Steel"));
        }
        var plate=new Metal();
        plate.Box(-2.105f,2.95f,.48f,.05f,1.66f,.66f,0x414754);
        plate.Box(-2.105f,1.58f,0,.05f,.44f,1.54f,0x414754);
        for(int i=1;i<4;i++){
            var p=CableRoute.Ports[i];
            plate.Box(-2.16f,p.y,p.z,.12f,.19f,.38f,0x414754);
            for(int j=0;j<4;j++)plate.Box(-2.16f,p.y-.15f,p.z-.14f+.09f*j,.03f,.032f,.048f,0x414754);
        }
        plate.Bake("Rear I/O",root,Resources.Load<Material>("Models/PC/Alloy"));
        var sockets=new Metal();
        for(int i=1;i<4;i++)sockets.Box(-2.226f,CableRoute.Ports[i].y,CableRoute.Ports[i].z,.05f,.123f,.322f,0x0b121a);
        for(int i=0;i<7;i++)sockets.Box(-2.1f,2.62f+i*.11f,-.43f,.04f,.04f,.61f,0x0b121a);
        sockets.Bake("USB and video",root,Resources.Load<Material>("Models/Workshop/Ink"));
    }
    Transform activeCase;
    bool rearPanel;
    public Vector2 PortScreen(int index)=>cam.WorldToScreenPoint(root.TransformPoint(CableRoute.Ports[index]));
    public void RouteCords(Workshop owner,bool editing){
        activeCase=null;rearPanel=editing;
        screenCount=0;
        if(owner!=null&&screens.Length<owner.Layout.Count)System.Array.Resize(ref screens,owner.Layout.Count);
        if(owner!=null)for(int j=2;j<owner.Layout.Count;j++){
            if(Carryable.Port((Item)j)!=1)continue;
            var id=(Item)j;
            if(owner.Layout.Present(id,owner))screens[screenCount++]=CableRoute.Screen(owner.Layout.At(id),id);
        }
        for(int i=0;i<8;i++){
            int pc=i/4,port=i%4;
            bool available=owner!=null&&(pc==0||owner.job>=0)&&owner.Layout.Present((Item)pc,owner);
            if(!available){
                if(cords[i])cords[i].gameObject.SetActive(false);
                continue;
            }
            var h=owner.Layout;
            int desk=h.At((Item)pc).Table;
            var disk=pc==0?owner.Personal.disk:owner.os;
            bool detail=!objects[pc].gameObject.activeSelf&&desk<2;
            if(detail)activeCase=root;
            var device=port==0?(Item)pc:h.Nearest(owner,pc,port);
            bool on=desk<2&&device!=Item.Count&&disk.Connected(port);
            if(!on&&!(editing&&detail)){
                if(cords[i])cords[i].gameObject.SetActive(false);
                continue;
            }
            if(!cords[i]){
                var go=new GameObject("Rear cable "+i);
                go.transform.SetParent(room,false);
                var line=cords[i]=go.AddComponent<LineRenderer>();
                line.useWorldSpace=true;line.positionCount=15;
                line.sharedMaterial=cordMat;line.generateLightingData=true;
                line.startWidth=line.endWidth=port<2?.085f:.05f;
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var mesh=new Metal();
                mesh.Box(-.2f,0,0,.44f,.153f,port==0?.33f:.266f,0x15181c);
                mesh.Box(-.47f,0,0,.14f,.114f,.126f,0x15181c);
                plugs[i]=mesh.Bake("Plug",go.transform,cordMat);
                plugs[i].localScale=V.one*.6f;
            }
            var cord=cords[i];
            cord.gameObject.SetActive(true);cord.enabled=on;
            plugs[i].GetComponent<Renderer>().sharedMaterial=on?cordMat:teal;
            endpoints[i]=port==0?new Placement(Garage.Stations[desk].x,0):
                device==Item.Count?default:h.At(device);
            devices[i]=device;
            Bend(i,detail?root:objects[pc].transform);
        }
    }
    readonly Placement[] endpoints=new Placement[8];
    readonly Item[] devices=new Item[8];
    readonly V[] path=new V[15];
    Bounds[] screens=new Bounds[3];
    int screenCount;
    void Bend(int index,Transform tower){
        var line=cords[index];
        V start=tower.position+tower.rotation*CableRoute.Ports[index%4];
        plugs[index].SetPositionAndRotation(start,tower.rotation);
        if(!line.enabled)return;
        CableRoute.Trace(path,index%4,start,tower.right,endpoints[index],devices[index]);
        for(int i=0;i<screenCount;i++)CableRoute.ClearScreen(path,screens[i]);
        line.SetPositions(path);
    }
    void UpdateCords(){
        if(!activeCase)return;
        for(int i=0;i<8;i++)
            if(cords[i]&&cords[i].gameObject.activeSelf&&!objects[i/4].gameObject.activeSelf)Bend(i,root);
    }
}

public partial class PCGame
{
    static readonly string[] portNames={"Питание 220В","Видео HDMI/DP","USB Клавиатура","USB Мышь"};
    const string PowerHint="Подключите кабель питания 220В сзади";
    bool rearMode,deskMode;
    readonly RectTransform[] portTargets=new RectTransform[4];
    void RearDesk(){
        if(!game.Layout.On(Item.PersonalPC,0,game)||game.Layout.Carrying)return;
        home=game;game=home.PersonalComputer();deskMode=rearMode=true;
        Go(Page.Bench);rig.QuickView(1);
    }
    void RearButton(float y){
        Btn("Задние кабели",R-211,y,211,55,()=>{
            rearMode=true;notice="";pending=false;rig.QuickView(1);Draw();
        },!OS.AllConnected,true,19);
    }
    static readonly string[] missingPort={"","Поставьте монитор на этот стол","Поставьте клавиатуру на этот стол","Поставьте мышь на этот стол"};
    void RearUI(){
        var owner=home??game;
        int pc=game.localPC?0:1;
        string missing="";
        rig.shelf=false;rig.viewSpan=.72f;rig.viewCenter=.46f;
        void Close(){
            if(deskMode){Go(Page.Room);return;}
            rearMode=false;notice="";rig.QuickView(0);Draw();
        }
        BarSurface(0,Y+76);
        ActionIcon("Назад",Symbol.Back,L,Y+9,57,Close);
        Txt("Задние кабели",L+76,Y+7,325,60,25,white,2);
        Txt(game.localPC?"Личный ПК":"ПК клиента",R-268,Y+7,260,60,21,blue,1,TextAnchor.MiddleRight);
        for(int i=0;i<4;i++){
            int id=i;
            bool plugged=OS.Connected(i);
            bool available=id==0||owner.Layout.Nearest(owner,pc,id)!=Item.Count;
            if(!available&&missing=="")missing=missingPort[id];
            void Toggle(){
                if(!available){notice=missingPort[id];Draw();return;}
                notice="";
                OS.TogglePort(id);fx.Play(OS.Connected(id)?"cable_plug":"slot_snap");vibration.Pulse(15);Save();Draw();}
            var target=ActionIcon("Порт "+i,plugged?Symbol.Check:Symbol.Plus,0,0,50,Toggle,!plugged);
            portTargets[i]=target.GetComponent<RectTransform>();
            Panel(53,24,51,2,plugged?blue:gold,.96f,target.transform);
            // Both the offset control and the socket itself accept taps.
            Panel(84,0,50,50,white,0,target.transform).raycastTarget=true;
            float y=Y+140+(3-i)*97;
            var b=Btn("",R-291,y,291,80,Toggle);
            b.name=portNames[i];
            Icon(plugged?Symbol.Check:Symbol.Plus,14,24,30,plugged?blue:gold,b.transform);
            Txt(portNames[i],56,6,221,36,21,white,1,TextAnchor.MiddleLeft,b.transform);
            Txt(!available?"Нет на столе":plugged?"Подключено":"Подключить",56,42,221,28,17,plugged?blue:gold,1,TextAnchor.MiddleLeft,b.transform);
        }
        BarSurface(Y+595,H-Y-595);
        Txt(notice!=""?notice:missing!=""?missing:!OS.Connected(0)?PowerHint:!OS.Signal?"Нет сигнала · Подключите HDMI/DP":
            !OS.InputReady?"Подключите клавиатуру и мышь":"Все кабели подключены",L,Y+615,R-L-293,70,23,white,1);
        Btn("Готово",R-245,Y+619,245,65,Close,true);
    }
    void TrackPorts(){
        if(!rearMode)return;
        for(int i=0;i<4;i++){
            Vector2 point=rig.PortScreen(i)/S;
            portTargets[i].anchoredPosition=new Vector2(point.x-109,point.y-H+25);
        }
    }
}
public static class CableRoute
{
    // Desk depth is 7.92 units, offset 0.41. The rear wall begins at 4.57.
    public static readonly V[] Ports={new(-2.16f,.65f,-.51f),new(-2.16f,1.58f,-.2f),
        new(-2.16f,2.52f,.48f),new(-2.16f,3.39f,.48f)};
    public const float Edge=4.37f;
    const float Back=4.48f;
    public static Bounds Screen(Placement placement,Item id){
        bool large=Carryable.Kind(id)!=Item.TestDisplay;
        V size=large?new V(7.1f,4.2f,.66f):new V(3.32f,2.14f,.5f)*Carryable.Scale(id);
        if(placement.turn%2!=0)size=new V(size.z,size.y,size.x);
        return new Bounds(placement.Position+V.up*(large?3.34f:1.95f*Carryable.Scale(id)),size);
    }
    public static void ClearScreen(V[] p,Bounds screen){
        // Keep the drop on the chassis side until it is below the movable display.
        screen.Expand(.10f);
        if(p[0].y<screen.min.y)return;
        var nearest=screen.ClosestPoint(p[0]);
        var delta=p[0]-nearest;
        int axis=Mathf.Abs(delta.x)>Mathf.Abs(delta.z)?0:2;
        if(Mathf.Abs(delta[axis])<.001f)return;
        for(int i=1;i<=4;i++){
            float side=Mathf.Sign(delta[axis]);
            if((p[i][axis]-nearest[axis])*side<0)p[i][axis]=nearest[axis];
        }
    }
    public static void Trace(V[] p,int port,V start,V right,Placement device,Item item){
        p[0]=start;p[1]=start-right*.295f;
        V drop=p[1];
        if(port==0){
            float x=p[1].x;
            for(int j=2;j<=8;j++)p[j]=V.Lerp(p[1],new V(x,.23f,Edge-.12f),(j-1)/7f);
            p[9]=new V(x,.16f,Back);
            p[10]=new V(x,-.38f,Back);
            p[11]=new V(x,-1.3f,Back);
            p[12]=new V(x,-1.58f,Back);
            p[13]=new V(Mathf.Lerp(x,device.x,.6f),-1.66f,Back);
            p[14]=new V(device.x,-1.62f,Back);
            return;
        }
        V rear=device.Rotation*V.forward;
        var socket=Carryable.Kind(item)==Item.TestDisplay?V.up*2.15f+rear*.42f:V.up*2.66f+rear*.66f;
        V end=device.Position+(port==1?socket:V.up*.13f+rear*(Carryable.Size(item).z*.49f));
        float low=port==1?.44f:.15f+.065f*(port-2);
        // Keep the entire desk crossing below the lower bezel. Rise only behind the stand.
        p[2]=drop+V.forward*.10f;
        p[3]=new V(drop.x,Mathf.Lerp(drop.y,low,.57f),drop.z+.24f);
        p[4]=new V(drop.x,low+.1f,drop.z+.51f);
        V lane=new V(drop.x,low,Mathf.Min(Back,drop.z+.83f));
        V approach=end+rear*(port==1?.51f:.38f);
        approach.y=low;
        // Bend once behind the tower, follow the back edge, then approach from behind the device.
        float back=Edge-.22f;
        p[5]=lane;
        p[6]=new V(lane.x,low,back-.28f);
        p[7]=new V(lane.x,low,back);
        for(int j=1;j<=3;j++)p[7+j]=new V(Mathf.Lerp(lane.x,approach.x,j/3f),low,back);
        p[11]=new V(approach.x,low,Mathf.Lerp(back,approach.z,.6f));
        p[12]=approach;
        p[13]=V.Lerp(approach,end,.5f)+rear*.09f;
        p[14]=end;
    }
}
