using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using A=UnityEngine.TextAnchor;

public partial class PCGame
{
    Vector3 eye;
    Transform objective;
    Vector2 movement,velocity;
    float yaw,pitch,stride;
    int sensitivity=1,closest=-1;
    TouchArea stick,look;
    readonly RectTransform[] signs=new RectTransform[3];
    RectTransform knob;
    CanvasGroup swipeHint;
    float hintTime;
    Button use,deskLeads;
    Text actionLabel;
    static Vector3 Spawn=>new Vector3(-1.4f,7.3f,-24.6f);
    void SpawnPlayer(){
        eye=Spawn;yaw=3;pitch=10;stride=0;movement=velocity=Vector2.zero;
    }
    LightSwitch aimedSwitch;
    // Floor footprints expanded by the player's shoulder radius, in decimetres (X,Z).
    static readonly Rect[] furniture={
        Rect.MinMaxRect(-23.3f,-6.25f,23.3f,5), // desks
        Rect.MinMaxRect(-38,-6.1f,-31,5), // bin by the door
        Rect.MinMaxRect(20,-2.5f,38,5),         // rack
        Rect.MinMaxRect(-38,-43,-28.3f,-13),  // kitchen and fridge
        Rect.MinMaxRect(-25.6f,-60,1.7f,-46), // sofa
        Rect.MinMaxRect(-30.8f,-60,-21.6f,-47.7f), // lamp
        Rect.MinMaxRect(-18.5f,-43.6f,-1.7f,-33.1f), // coffee table
        Rect.MinMaxRect(-22,-34.9f,-2,-25.1f) // TV facing the sofa
    };
    public static Vector3 WalkStep(Vector3 from,Vector3 step){
        // Resolve axes separately so a diagonal swipe slides along the free edge.
        float x=Mathf.Clamp(from.x+step.x,-35,33.4f);
        foreach(var r in furniture){
            if(from.z<=r.yMin||from.z>=r.yMax)continue;
            if(from.x<=r.xMin)x=Mathf.Min(x,r.xMin);
            if(from.x>=r.xMax)x=Mathf.Max(x,r.xMax);
        }
        float z=Mathf.Clamp(from.z+step.z,-56.3f,1.75f);
        foreach(var r in furniture){
            if(x<=r.xMin||x>=r.xMax)continue;
            if(from.z<=r.yMin)z=Mathf.Min(z,r.yMin);
            if(from.z>=r.yMax)z=Mathf.Max(z,r.yMax);
        }
        return new Vector3(x,from.y,z);
    }
    void MovePlayer(Vector2 axes,float dt){
        velocity=Vector2.MoveTowards(velocity,Vector2.ClampMagnitude(axes,1),dt*8);
        var step=Quaternion.Euler(0,yaw,0)*new Vector3(velocity.x,0,velocity.y)*(dt*16.5f);
        var next=WalkStep(eye,step);
        stride+=Vector3.Distance(eye,next)*.57f;
        eye=next;
    }
    void RotateView(Vector2 delta){
        float speed=(sensitivity==0?.108f:sensitivity==1?.17f:.24f)/S;
        yaw=Mathf.Repeat(yaw+delta.x*speed,360);
        pitch=Mathf.Clamp(pitch-delta.y*speed,-68,74);
        hintTime=Mathf.Min(hintTime,.35f);
    }
    void WalkFrame(float dt){
        var keyboard=Keyboard.current;
        var axes=movement;
        if(keyboard!=null){
            if(keyboard.wKey.isPressed||keyboard.upArrowKey.isPressed)axes.y+=1;
            if(keyboard.sKey.isPressed||keyboard.downArrowKey.isPressed)axes.y-=1;
            if(keyboard.aKey.isPressed||keyboard.leftArrowKey.isPressed)axes.x-=1;
            if(keyboard.dKey.isPressed||keyboard.rightArrowKey.isPressed)axes.x+=1;
        }
        MovePlayer(axes,Mathf.Min(.075f,dt));
        rig.RefreshDetails(eye);
        cam.transform.SetPositionAndRotation(eye+Vector3.up*(Mathf.Sin(stride*2)*velocity.magnitude*.063f),Quaternion.Euler(pitch,yaw,0));
        if(page!=Page.Room)return;
        var goal=Garage.Stations[Garage.Goal(game)];
        if(!game.Layout.Carrying&&!Garage.ToIntake(game))
            goal=game.Layout.At(game.job<0||game.CanList?Item.PersonalPC:Item.ClientPC).Position;
        objective.position=goal+new Vector3(0,6.3f+.18f*Mathf.Sin(Time.unscaledTime*2.7f),0);
        objective.rotation=cam.transform.rotation;
        hintTime=Mathf.Max(0,hintTime-dt);
        swipeHint.alpha=game.Layout.Carrying||aimed>=0?0:Mathf.Clamp01(hintTime/.35f);
        int target=-1;
        float best=1.5f;
        for(int i=0;i<3;i++){
            Vector3 spot=Garage.Stations[i];
            Vector3 diff=spot-eye;
            float facing=Vector3.Dot(diff.normalized,cam.transform.forward);
            float score=1-facing+diff.magnitude*.009f;
            if(facing>.73f&&score<best&&diff.sqrMagnitude<204){
                target=i;best=score;
            }
        }
        if(game.Layout.Carrying)target=-1;
        for(int i=0;i<3;i++){
            if(!signs[i])continue;
            signs[i].gameObject.SetActive(target==i);
            if(i==target){
                var pos=cam.WorldToScreenPoint(Garage.Stations[i]+Vector3.up*4.4f);
                signs[i].anchoredPosition=new Vector2(Mathf.Clamp(pos.x/S-105,L,R-210),-Mathf.Clamp(H-pos.y/S-26,Y+105,Y+270));
            }
        }
        rig.Highlight(target,dt);
        closest=target;
        if(deskLeads)deskLeads.gameObject.SetActive(target==0||!game.Personal.disk.AllConnected);
        rig.UpdateRelease(dt);
        Aim(dt);
        aimedSwitch=null;
        var ray=new Ray(cam.transform.position,cam.transform.forward);
        foreach(var button in rig.switches){
            button.Animate(dt);
            if(!game.Layout.Carrying&&aimed<0&&button.Aimed(ray))aimedSwitch=button;
        }
        if(aimedSwitch){
            use.gameObject.SetActive(true);
            actionLabel.text=aimedSwitch.Caption;
            swipeHint.alpha=0;
        }
        LivingAim(ray);
        if(!confirmRest&&!busy&&keyboard!=null&&keyboard.eKey.wasPressedThisFrame){
            if(game.Layout.Carrying)PutItem();
            else if(use.gameObject.activeSelf)UseTarget();
            else TakeItem();
        }
    }
    void Visit(int station){
        if(game.Layout.Carrying)return;
        if(station<0||station>1)return;
        int pc=game.Layout.Computer(station,game);
        if(pc==0){
            if(station==0&&!game.Layout.Office(game)){RearDesk();return;}
            OpenPersonal(station==1);
        }else if(pc==1)Go(Page.Bench);
    }
    void OnApplicationFocus(bool focus){
        if(focus||rig==null)return;
        movement=velocity=Vector2.zero;applying=false;
        if(assemblyTouch)assemblyTouch.Release();
        if(stick)stick.Release();
        if(look)look.Release();
    }
    void Room(){
        deskLeads=null;
        var view=Panel(0,0,W,H,ink,0);
        view.raycastTarget=true;look=view.gameObject.AddComponent<TouchArea>();
        look.onDelta=RotateView;
        look.onTap=_=>{if(aimedSwitch)UseTarget();};
        ActionIcon("Пауза",Symbol.Pause,L,Y+25,68,()=>Go(Page.Pause));
        Tile(L+80,Y+25,game.sandbox?242:352,68,ink,.91f);
        Icon(Symbol.House,L+99,Y+43,31,accentText);
        Txt(game.sandbox?"Песочница":Workshop.Rooms[game.room]+"   /   "+game.Calendar,L+145,Y+27,game.sandbox?168:273,64,22,white,1);
        if(!game.sandbox){
            var funds=Tile(R-231,Y+25,231,68,ink,.94f);
            Icon(Symbol.Wallet,21,19,30,blue,funds.transform);
            Txt(Money(game.balance),64,0,141,68,25,blue,1,A.MiddleRight,funds.transform);
        }
        RadioButton(R-164,Y+117,164);
        float start=L+446,width=R-start-245;
        Tile(start,Y+25,width,68,ink,.91f);
        Icon(Symbol.Target,start+14,Y+44,30,accentText);
        var hintText=Txt(Garage.Objective(game),start+56,Y+26,width-65,66,21,white,1);
        hintText.resizeTextForBestFit=true;hintText.resizeTextMinSize=14;hintText.resizeTextMaxSize=21;
        if(!game.Layout.Carrying){
            if(game.CanHandOver&&game.OnIntake)Btn("Выдать клиенту",L,Y+111,254,64,Finish,true,true,22,"Success");
            else if(game.Layout.Bench(game)>=0)Btn("К верстаку",L,Y+111,254,64,()=>Visit(1));
            if(!game.Manual&&game.Layout.Waiting(-1))Btn("Распаковать все на верстак",L,Y+186,321,58,OpenBundle,true,true,19);
            if(game.Layout.On(Item.PersonalPC,0,game))
                deskLeads=Btn("Задние кабели",R-232,Y+186,232,58,RearDesk,!game.Personal.disk.AllConnected,true,19);
        }
        for(int i=0;i<3;i++){
            signs[i]=null;
            if(game.Layout.Carrying)continue;
            var mark=Tile(0,0,210,52,ink,.91f);
            mark.name="Зона "+i;
            CardSkin(mark.GetComponent<Image>(),.96f);
            Icon(i==0?Symbol.Board:i==1?Symbol.Chip:Symbol.Wallet,15,12,28,accentText,mark.transform);
            Txt(Garage.Names[i],54,0,145,52,21,white,1,A.MiddleLeft,mark.transform);
            Circle(99,60,12,gold,1,mark.transform);
            signs[i]=(RectTransform)mark.transform;
        }
        Circle(W/2-6,H/2-6,12,0x040608,.62f);
        Circle(W/2-3.5f,H/2-3.5f,7,0xffffff);
        float cx=L+126,cy=H-Y-145;
        var pad=Circle(cx-110,cy-110,220,ink,.48f);
        Circle(cx-104,cy-104,208,white,.16f);
        Circle(cx-100,cy-100,200,ink,.55f);
        for(int i=0;i<4;i++){
            float a=i*Mathf.PI/2;
            Circle(cx+Mathf.Cos(a)*84-4,cy+Mathf.Sin(a)*84-4,8,white,.7f);
        }
        knob=Circle(cx-45,cy-45,90,gold,.92f).rectTransform;
        var touch=Panel(cx-131,cy-131,262,262,ink,0);
        touch.raycastTarget=true;stick=touch.gameObject.AddComponent<TouchArea>();
        stick.onPosition=pos=>{
            movement=Vector2.ClampMagnitude((pos/S-new Vector2(cx,H-cy))/74,1);
            knob.anchoredPosition=new Vector2(cx-45,-cy+45)+movement*64;
        };
        stick.onRelease=()=>{movement=Vector2.zero;if(knob)knob.anchoredPosition=new Vector2(cx-45,-cy+45);};
        closest=-2;
        aimed=-2;
        aimedSwitch=null;
        use=Btn("",W/2-233,H-Y-111,273,71,UseTarget);
        use.name="Использовать";
        Icon(Symbol.Target,15,20,30,blue,use.transform);
        actionLabel=Txt("",53,0,209,71,21,white,1,A.MiddleLeft,use.transform);
        actionLabel.resizeTextForBestFit=true;
        actionLabel.resizeTextMinSize=15;
        actionLabel.resizeTextMaxSize=21;
        CarryHud();
        var hint=Tile(R-300,H-Y-106,300,69,ink,.78f);
        swipeHint=hint.gameObject.AddComponent<CanvasGroup>();hintTime=5;
        Icon(Symbol.Arrows,17,19,30,white,hint.transform);
        Txt("Проведите для обзора",60,0,230,69,19,white,1,A.MiddleLeft,hint.transform);
        LivingHud();
    }
    void Pause(){
        Panel(0,0,W,H,ink,.7f);
        float x=W/2-230;
        Tile(x-38,Y+87,536,546,dark);
        Txt("Пауза",x,Y+116,460,74,44,white,2,A.MiddleCenter);
        Btn("Продолжить",x,Y+220,460,84,()=>Go(Page.Room),true);
        Btn("Настройки",x,Y+318,460,80,()=>OpenSettings(Page.Pause));
        Btn("Главное меню",x,Y+412,460,80,()=>Go(Page.Menu));
        Txt("Прогресс сохранён на устройстве",x,Y+528,460,55,20,muted,1,A.MiddleCenter);
    }
}
