using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class PartInfo
{
    public string id,slot,name,brand,tier,socket,specLine,modelKey,iconKey;
    public int year,price,wattage,tdp,minPsu,score;
    public string Title=>brand+" "+name;
    public int Watts=>wattage>0?wattage:tdp;
    public Texture2D Icon=>Resources.Load<Texture2D>("Icons/"+iconKey);
}

public static class PartCatalog
{
    // Stable slot order and tier mapping preserve Workshop.choice in previous saves.
    static readonly string[] Slots={"MB","CPU","Paste","RAM","SSD","Cooler","GPU","PSU","Cables"};
    [Serializable] sealed class Data { public PartInfo[] parts=Array.Empty<PartInfo>(); }
    static PartInfo[,] entries;
    static void Load(){
        var file=Resources.Load<TextAsset>("parts");
        if(!file)throw new InvalidOperationException("Missing parts.json");
        var data=JsonUtility.FromJson<Data>(file.text);
        var map=new PartInfo[Slots.Length,2];
        var ids=new HashSet<string>();
        foreach(var p in data.parts){
            int index=Array.IndexOf(Slots,p.slot);
            int tier=p.tier=="Base"?0:p.tier=="Pro"?1:-1;
            if(index<0||tier<0||map[index,tier]!=null||string.IsNullOrEmpty(p.id)||!ids.Add(p.id)||
               string.IsNullOrEmpty(p.name)||string.IsNullOrEmpty(p.brand)||string.IsNullOrEmpty(p.specLine)||
               string.IsNullOrEmpty(p.modelKey)||string.IsNullOrEmpty(p.iconKey)||p.price<0||p.year<=0||
               (index<2&&string.IsNullOrEmpty(p.socket))||(index==7&&p.wattage<=0)||
               ((index==1||index==3||index==6)&&p.score<=0)||(index==6&&p.minPsu<=0)||((index==1||index==6)&&p.tdp<=0))
                throw new InvalidOperationException("Invalid catalog entry "+p.id);
            map[index,tier]=p;
        }
        for(int i=0;i<Slots.Length;i++)
            if(map[i,0]==null)throw new InvalidOperationException("Missing base part "+Slots[i]);
        entries=map;
    }
    public static PartInfo Get(int slot,bool pro=false){
        if(entries==null)Load();
        return entries[slot,pro?1:0]??entries[slot,0];
    }
    public static bool HasPro(int slot)=>Get(slot)!=Get(slot,true);
}
