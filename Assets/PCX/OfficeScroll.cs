using System;
using UnityEngine;
using UnityEngine.UI;

public partial class PCGame
{
    float storeScroll=1;
    bool compatibleOnly;

    // Existing WinOS widgets use page coordinates. Move each row to the clipped content
    // once, keeping the header, tabs and footer outside the scrollable area.
    void OfficeList(string name,float x,float y,float width,float height,float length,Action rows){
        var viewport=Panel(x,y,width-16,height,0xffffff,0);
        viewport.name=name;
        viewport.raycastTarget=true;
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal=false;scroll.vertical=true;
        scroll.movementType=ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity=32;
        scroll.viewport=viewport.rectTransform;
        scroll.content=Element("Карточки",0,0,width-16,Mathf.Max(height,length),scroll.viewport);
        int start=host.childCount;
        rows();
        while(host.childCount>start){
            var child=(RectTransform)host.GetChild(start);
            child.SetParent(scroll.content,false);
            child.anchoredPosition+=new Vector2(-x,y);
        }
        if(length<=height)return;
        var rail=Tile(x+width-12,y,12,height,0xd7e3ef,1,null,6);
        rail.raycastTarget=true;
        var slider=rail.gameObject.AddComponent<Scrollbar>();
        var handle=Tile(0,0,0,0,accent,1,rail.transform,6);
        handle.raycastTarget=true;
        handle.rectTransform.anchorMin=Vector2.zero;
        handle.rectTransform.anchorMax=Vector2.one;
        handle.rectTransform.offsetMin=handle.rectTransform.offsetMax=Vector2.zero;
        slider.direction=Scrollbar.Direction.BottomToTop;
        slider.handleRect=handle.rectTransform;
        slider.targetGraphic=handle;
        slider.navigation=new Navigation{mode=Navigation.Mode.None};
        scroll.verticalScrollbar=slider;
        if(name=="Каталог"){
            scroll.content.anchoredPosition=new Vector2(0,(1-storeScroll)*(length-height));
            scroll.onValueChanged.AddListener(v=>storeScroll=Mathf.Clamp01(v.y));
        }
    }
    string Tags(PartInfo p)=>p.Index switch {
        1=>p.socket+" · "+p.cores+"C · "+p.mhz+" МГц · "+p.tdp+" Вт",
        4 when p.m2=>"M.2 · "+p.specLine,
        6=>p.specLine+" · БП "+p.minPsu+" Вт",
        _=>p.specLine
    };
}
