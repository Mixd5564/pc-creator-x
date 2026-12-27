using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class PartInfo
{
    public string id,slot,name,brand,tier,socket,specLine,modelKey,iconKey;
    public int year,price,wattage,tdp,minPsu,score,cores,mhz,vram,gb,capacity,ddr,pcie,radiator;
    public bool m2;
    public int Index=>Array.IndexOf(PartCatalog.Slots,slot);
    public int RadiatorSize=>modelKey=="aio_240"?240:modelKey=="aio_360"?360:0;
    public bool Pro=>tier=="Pro";
    public string Title=>brand+" "+name;
    public int Watts=>wattage>0?wattage:tdp;
    public Texture2D Icon=>Resources.Load<Texture2D>("Icons/"+iconKey);
}

public static class PartCatalog
{
    // Stable slot order and tier mapping preserve Workshop.choice in previous saves.
    internal static readonly string[] Slots={"MB","CPU","Paste","RAM","SSD","Cooler","GPU","PSU","Cables","Case"};
    [Serializable] sealed class Data { public PartInfo[] parts=Array.Empty<PartInfo>(); }
    public static readonly int[] Years={2008,2012,2016,2020,2023,2026};
    static readonly Dictionary<string,PartInfo> byId=new();
    static PartInfo[] all;
    public static PartInfo[] All{
        get{
            if(all!=null)return all;
            var rows=JsonUtility.FromJson<Data>(Resources.Load<TextAsset>("Data/parts_catalog").text).parts;
            foreach(var p in rows){
                if(p.Index<0||p.price<=0||!Array.Exists(Years,y=>y==p.year))throw new InvalidOperationException(p.id);
                p.tier=Array.Exists(rows,x=>x.year==p.year&&x.slot==p.slot&&x.price<p.price)?"Pro":"Base";
                byId.Add(p.id,p);
            }
            return all=rows;
        }
    }
    public static PartInfo Find(string id){
        if(string.IsNullOrEmpty(id))return null;
        _=All;
        return byId.TryGetValue(id,out var p)?p:null;
    }
    public static PartInfo Legacy(int slot,bool high){
        var old=Get(slot,high);
        return Find(old.id switch {"i5_14400"=>"13600k","ak400"=>"cool2016_0","ak620"=>"cool2020_0",_=>old.id})??old;
    }
    public static int Era(int year)=>Array.FindLast(Years,y=>y<=Math.Max(2008,year));
    static PartInfo[,] entries;
    static void Load(){
        var file=Resources.Load<TextAsset>("parts");
        if(!file)throw new InvalidOperationException("Missing parts.json");
        var data=JsonUtility.FromJson<Data>(file.text);
        var map=new PartInfo[9,2];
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
        for(int i=0;i<9;i++)
            if(map[i,0]==null)throw new InvalidOperationException("Missing base part "+Slots[i]);
        entries=map;
    }
    public static PartInfo Get(int slot,bool pro=false){
        if(entries==null)Load();
        return entries[slot,pro?1:0]??entries[slot,0];
    }
    public static bool HasPro(int slot)=>Get(slot)!=Get(slot,true);
}
