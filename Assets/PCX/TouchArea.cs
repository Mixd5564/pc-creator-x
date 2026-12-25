using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Keep ownership of one finger until it lifts, even if it leaves the original region.
public sealed class TouchArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
{
    public Action<Vector2> onPosition,onDelta;
    public Action onRelease;
    public Func<bool> captured;
    public Action<Vector2> onTap,onSwipe;
    Vector2 start;
    bool swiped;
    public Action<float> onPinch;
    int? finger,second;
    Vector2 primary,other;
    bool pinched;
    public void OnInitializePotentialDrag(PointerEventData e){e.useDragThreshold=false;}
    public void OnPointerDown(PointerEventData e){
        if(finger.HasValue){
            if(onPinch!=null&&!second.HasValue&&captured?.Invoke()!=true){
                second=e.pointerId;other=e.position;pinched=true;
            }
            return;
        }
        pinched=false;primary=e.position;
        finger=e.pointerId;start=e.position;swiped=false;onPosition?.Invoke(e.position);
    }
    public void OnDrag(PointerEventData e){
        if(pinched){
            if(second.HasValue&&(finger==e.pointerId||second==e.pointerId)){
                float before=Vector2.Distance(primary,other);
                if(finger==e.pointerId)primary=e.position;else other=e.position;
                if(before>8)onPinch(Vector2.Distance(primary,other)/before);
            }
            return;
        }
        if(finger!=e.pointerId)return;
        primary=e.position;
        onPosition?.Invoke(e.position);onDelta?.Invoke(e.delta);
        if((e.position-start).sqrMagnitude>=144)swiped=true;
        if(swiped&&captured?.Invoke()!=true)onSwipe?.Invoke(e.delta);
    }
    public void OnPointerUp(PointerEventData e){
        if(second==e.pointerId){second=null;return;}
        if(finger!=e.pointerId)return;
        bool tap=!pinched&&captured?.Invoke()!=true&&!swiped&&(e.position-start).sqrMagnitude<144;
        Release();
        if(tap)onTap?.Invoke(e.position);
    }
    public void Release(){second=finger=null;onRelease?.Invoke();}
    void OnDisable(){second=finger=null;}
}
