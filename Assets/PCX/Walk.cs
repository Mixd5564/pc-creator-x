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
    int sensitivity=50,closest=-1;
    float markerScale;
    TouchArea stick,look;
    readonly RectTransform[] signs=new RectTransform[3];
    RectTransform knob;
    CanvasGroup swipeHint;
    float hintTime;
    Button use,deskLeads;
    Text actionLabel;
    Glyph actionGlyph;
    CanvasGroup actionFade;
    Symbol lastGlyph;
    string lastAction;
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
        float speed=(sensitivity<=50?Mathf.Lerp(.108f,.17f,sensitivity/50f):Mathf.Lerp(.17f,.24f,(sensitivity-50)/50f))/S;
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
                signs[i].anchoredPosition=new Vector2(Mathf.Clamp(pos.x/S-105,L+330,R-454),-Mathf.Clamp(H-pos.y/S-26,Y+164,Y+258));
            }
        }
        rig.Highlight(target,dt);
        closest=target;
        rig.UpdateRelease(dt);
        Aim(dt);
        if(deskLeads)deskLeads.gameObject.SetActive(aimed==(int)Item.PersonalPC);
        if(aimed>=0&&target>=0&&signs[target])signs[target].gameObject.SetActive(false);
        bool focused=target==Garage.Goal(game)||aimed>=0&&game.Layout.At((Item)aimed).Table==Garage.Goal(game);
        float desired=focused?0:.48f;
        markerScale=dt==0?desired:Mathf.MoveTowards(markerScale,desired,dt*2.6f);
        objective.localScale=Vector3.one*Mathf.SmoothStep(0,.48f,markerScale/.48f);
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
        Symbol glyph=aimedSwitch?Symbol.Sun:atTV?Symbol.Screen:atCouch?Symbol.Day:
            appliance!=Kitchen.Target.None?Symbol.Power:aimed>=0?Symbol.Cube:closest==1?Symbol.Tools:Symbol.Board;
        if(!use.gameObject.activeSelf)actionFade.alpha=0;
        else{
            if(lastAction!=actionLabel.text||lastGlyph!=glyph){
                lastGlyph=actionGlyph.symbol=glyph;
                actionGlyph.SetVerticesDirty();
                lastAction=actionLabel.text;
                actionFade.alpha=.25f;
            }
            actionFade.alpha=dt==0?1:Mathf.MoveTowards(actionFade.alpha,1,dt*7);
        }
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
        float top=Y+17;
        ActionIcon("Пауза",Symbol.Pause,L,top,60,()=>Go(Page.Pause));
        var title=Tile(L+70,top,226,60,ink,.94f);
        Icon(Symbol.House,14,15,30,accentText,title.transform);
        Txt(game.sandbox?"Песочница":Workshop.Rooms[game.room],53,2,168,30,20,white,1,A.MiddleLeft,title.transform);
        Txt(game.Calendar+"  ·  "+game.WorkTime,53,30,170,26,16,muted,1,A.MiddleLeft,title.transform);
        bool energy=game.energySeconds>0;
        float right=R-70-(energy?169:0);
        if(!game.sandbox){
            right-=154;
            var funds=Tile(right,top,144,60,ink,.95f);
            Icon(Symbol.Wallet,12,17,26,good,funds.transform);
            Txt(Money(game.balance),42,0,89,60,22,game.balance<0?danger:good,1,A.MiddleRight,funds.transform);
        }
        ActionIcon("Радио",radio&&sound?Symbol.Sound:Symbol.Mute,R-60,top,60,()=>{
            radio=!radio;Save();Draw();
        },radio&&sound,sound);
        float start=L+306,width=right-start-10;
        var goal=Tile(start,top,width,60,ink,.95f);
        Icon(Symbol.Target,14,14,28,accentText,goal.transform);
        string goalText=!game.Layout.Carrying&&game.Catalog&&!game.sandbox&&game.CanAdvance?
            "Моя мастерская  ·  Доступен "+game.NextYear+" год":Garage.Objective(game);
        var hintText=Txt(goalText,51,0,width-67,53,19,white,1,A.MiddleLeft,goal.transform);
        hintText.resizeTextMinSize=14;
        Tile(52,52,width-71,4,line,1,goal.transform,2);
        float progress=game.job<0?0:Mathf.Clamp01((float)game.CompletedSteps/game.Steps);
        if(progress>0)Tile(52,52,(width-71)*progress,4,blue,1,goal.transform,2);
        if(!game.sandbox&&game.balance<0){
            var alert=Tile((L+R)/2-282,Y+90,564,60,dark,.94f);
            Icon(Symbol.Bank,16,15,30,warning,alert.transform);
            Txt(game.debt==0?"Минус на счёте · Возьмите кредит или продайте детали":"Минус на счёте · Продайте детали или возьмите сервисный заказ",
                56,0,492,60,18,warning,1,A.MiddleCenter,alert.transform);
        }
        if(!game.Layout.Carrying){
            if(game.CanHandOver&&game.OnIntake)Btn("Выдать клиенту",L,Y+111,254,64,Finish,true,true,22,"Success");
            else if(game.Layout.Bench(game)>=0)Btn("К верстаку",L,Y+111,254,64,()=>Visit(1));
            if(!game.Manual&&game.Layout.Waiting(-1))Btn("Распаковать все на верстак",L,Y+186,321,58,OpenBundle,true,true,19);
            if(game.Layout.On(Item.PersonalPC,0,game))
                deskLeads=Btn("Задние кабели",R-232,Y+103,232,58,RearDesk,!game.Personal.disk.AllConnected,true,19);
        }
        for(int i=0;i<3;i++){
            signs[i]=null;
            if(game.Layout.Carrying)continue;
            var mark=Tile(0,0,210,52,ink,.91f);
            mark.name="Зона "+i;
            CardSkin(mark.GetComponent<Image>(),.96f);
            Icon(i==0?Symbol.Board:i==1?Symbol.Chip:Symbol.Wallet,15,12,28,accentText,mark.transform);
            Txt(Garage.Names[i],54,0,145,52,21,white,1,A.MiddleLeft,mark.transform);
            Circle(99,60,12,blue,1,mark.transform);
            signs[i]=(RectTransform)mark.transform;
        }
        Circle(W/2-6,H/2-6,12,0x040608,.62f);
        Circle(W/2-3.5f,H/2-3.5f,7,0xffffff);
        float cx=L+126,cy=Y+575;
        var pad=Circle(cx-110,cy-110,220,ink,.48f);
        Circle(cx-104,cy-104,208,white,.16f);
        Circle(cx-100,cy-100,200,ink,.55f);
        for(int i=0;i<4;i++){
            float a=i*Mathf.PI/2;
            Circle(cx+Mathf.Cos(a)*84-4,cy+Mathf.Sin(a)*84-4,8,white,.7f);
        }
        knob=Circle(cx-45,cy-45,90,blue,.92f).rectTransform;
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
        use=Btn("",(L+R)/2-272,Y+603,316,84,UseTarget);
        actionFade=use.gameObject.AddComponent<CanvasGroup>();
        use.name="Использовать";
        actionGlyph=Icon(Symbol.Target,16,24,36,blue,use.transform);
        actionLabel=Txt("",64,0,239,84,23,white,1,A.MiddleLeft,use.transform);
        actionLabel.resizeTextForBestFit=true;
        actionLabel.resizeTextMinSize=15;
        actionLabel.resizeTextMaxSize=23;
        CarryHud();
        var hint=Tile(R-280,Y+613,280,69,ink,.78f);
        swipeHint=hint.gameObject.AddComponent<CanvasGroup>();hintTime=5;
        Icon(Symbol.Arrows,17,19,30,white,hint.transform);
        Txt("Проведите для обзора",60,0,212,69,19,white,1,A.MiddleLeft,hint.transform);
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
