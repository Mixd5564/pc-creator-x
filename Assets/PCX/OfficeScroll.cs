using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class PCGame
{
    float storeScroll=1;
    bool compatibleOnly;

    // Each list has a fixed row layout. Rebind the existing widgets in row order,
    // keeping unused rows under an inactive parent outside the disposable page.
    readonly Dictionary<string,List<RectTransform>> officePools=new();
    readonly List<Button> officeActions=new();
    RectTransform parking,visibleRows;
    List<RectTransform> binding;
    int widget;
    RectTransform RowWidget(string name){
        RectTransform r;
        if(widget<binding.Count){
            r=binding[widget];
            r.name=name;
        }else{
            r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            binding.Add(r);
        }
        widget++;
        return r;
    }
    void ParkRows(){
        if(!visibleRows)return;
        if(!parking){
            parking=new GameObject("WinOS pool",typeof(RectTransform)).GetComponent<RectTransform>();
            parking.gameObject.SetActive(false);
            parking.SetParent(canvas.transform,false);
        }
        foreach(var button in officeActions)button.onClick.RemoveAllListeners();
        officeActions.Clear();
        for(int i=visibleRows.childCount-1;i>=0;i--)visibleRows.GetChild(i).SetParent(parking,false);
        visibleRows=null;
    }
    T Widget<T>(RectTransform r) where T:Component=>
        binding!=null&&r.TryGetComponent<T>(out var existing)?existing:r.gameObject.AddComponent<T>();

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
        if(length>0){
            if(!officePools.TryGetValue(name,out binding))officePools.Add(name,binding=new());
            widget=0;
            visibleRows=scroll.content;
        }
        try{rows();}finally{binding=null;}
        while(host.childCount>start){
            var child=(RectTransform)host.GetChild(start);
            child.SetParent(scroll.content,false);
            child.anchoredPosition+=new Vector2(-x,y);
        }
        if(length<=height)return;
        var rail=Tile(x+width-9,y,7,height,secondary,.14f,null,3.5f);
        rail.raycastTarget=true;
        var slider=rail.gameObject.AddComponent<Scrollbar>();
        var handle=Tile(0,0,0,0,secondary,.67f,rail.transform,3.5f);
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
