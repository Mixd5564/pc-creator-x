using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class ButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    RectTransform rect;
    Vector2 offset;
    Button button;
    bool pressed;
    void Awake()=>button=GetComponent<Button>();
    public void OnPointerDown(PointerEventData e){
        if(pressed||e.button!=PointerEventData.InputButton.Left||!button.IsInteractable())return;
        rect=(RectTransform)transform;
        offset=rect.rect.center*.03f;
        rect.anchoredPosition+=offset;
        rect.localScale=Vector3.one*.97f;
        pressed=true;
    }
    void Release(){
        if(!pressed)return;
        pressed=false;
        rect.localScale=Vector3.one;
        rect.anchoredPosition-=offset;
    }
    public void OnPointerUp(PointerEventData e)=>Release();
    public void OnPointerExit(PointerEventData e)=>Release();
    void OnDisable()=>Release();
}
