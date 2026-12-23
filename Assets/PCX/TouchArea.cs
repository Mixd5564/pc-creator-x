using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Keep ownership of one finger until it lifts, even if it leaves the original region.
public sealed class TouchArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
{
    public Action<Vector2> onPosition,onDelta;
    public Action onRelease;
    int? finger;
    public void OnInitializePotentialDrag(PointerEventData e){e.useDragThreshold=false;}
    public void OnPointerDown(PointerEventData e){
        if(finger.HasValue)return;
        finger=e.pointerId;onPosition?.Invoke(e.position);
    }
    public void OnDrag(PointerEventData e){
        if(finger!=e.pointerId)return;
        onPosition?.Invoke(e.position);onDelta?.Invoke(e.delta);
    }
    public void OnPointerUp(PointerEventData e){
        if(finger==e.pointerId)Release();
    }
    public void Release(){finger=null;onRelease?.Invoke();}
    void OnDisable(){finger=null;}
}
