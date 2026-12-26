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
    static Vector3 Spawn=>new Vector3(-4.2f,7.3f,-26.8f);
    void SpawnPlayer(){
        eye=Spawn;yaw=9;pitch=10;stride=0;movement=velocity=Vector2.zero;
    }
    static Vector3 LimitPosition(Vector3 p){
        // The entire bench spans the north wall. Both side racks occupy the same interval.
        p.z=Mathf.Clamp(p.z,-34.2f,-6.25f);
        p.x=Mathf.Clamp(p.x,-21.5f,21.5f);
        if(p.x>19.5f)p.z=Mathf.Min(p.z,-6.8f); // intake bin
        if(p.z< -13&&p.z> -31)p.x=Mathf.Clamp(p.x,-17.35f,17.35f);
        return p;
    }
    void MovePlayer(Vector2 axes,float dt){
        velocity=Vector2.MoveTowards(velocity,Vector2.ClampMagnitude(axes,1),dt*8);
        var step=Quaternion.Euler(0,yaw,0)*new Vector3(velocity.x,0,velocity.y)*(dt*16.5f);
        var next=LimitPosition(eye+step);
        if(Mathf.Abs(next.x-eye.x)>Mathf.Abs(step.x)+.05f){
            next=LimitPosition(new Vector3(eye.x+step.x,eye.y,eye.z));
        }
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
        cam.transform.SetPositionAndRotation(eye+Vector3.up*(Mathf.Sin(stride*2)*velocity.magnitude*.063f),Quaternion.Euler(pitch,yaw,0));
        if(page!=Page.Room)return;
        var goal=Garage.Stations[Garage.Goal(game)];
        if(!game.Layout.Carrying&&!(game.CheckedPC&&game.Manual&&!game.OnIntake))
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
        Aim(dt);
        if(keyboard!=null&&keyboard.eKey.wasPressedThisFrame){
            if(game.Layout.Carrying)PutItem();
            else if(use.gameObject.activeSelf)UseTarget();
            else TakeItem();
        }
    }
    void Visit(int station){
        if(game.Layout.Carrying)return;
        if(station==0)OpenPersonal(false);
        if(station!=1)return;
        if(game.Layout.Bench(game)==0)OpenPersonal(true);
        else if(game.Layout.Bench(game)==1)Go(Page.Bench);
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
        Txt(Garage.Objective(game),start+56,Y+26,width-65,66,21,white,1);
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
        use=Btn("",W/2-233,H-Y-111,273,71,UseTarget);
        use.name="Использовать";
        Icon(Symbol.Target,15,20,30,blue,use.transform);
        actionLabel=Txt("",53,0,209,71,21,white,1,A.MiddleLeft,use.transform);
        CarryHud();
        var hint=Tile(R-300,H-Y-106,300,69,ink,.78f);
        swipeHint=hint.gameObject.AddComponent<CanvasGroup>();hintTime=5;
        Icon(Symbol.Arrows,17,19,30,white,hint.transform);
        Txt("Проведите для обзора",60,0,230,69,19,white,1,A.MiddleLeft,hint.transform);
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
