using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Rig
{
    readonly Dictionary<string,Transform> variants=new();
    readonly Dictionary<Transform,PartInfo> painted=new();
    readonly V[] mounts=new V[9];
    readonly Transform[] originalModels=new Transform[9];
    Transform shell;
    readonly Material plates=Resources.Load<Material>("Models/Workshop/Paper");

    // The closed chassis has a lower drive bay below the ATX cable return.
    V DriveMount(PartInfo p)=>p.Index==4&&!p.m2&&shell.name.StartsWith("case_office")?V.down*32:V.zero;
    Transform Variant(PartInfo p){
        if(!variants.TryGetValue(p.modelKey,out var group)){
            int i=p.Index;
            group=new GameObject("HD "+p.modelKey).transform;
            group.SetParent(root,false);
            Load(p.modelKey,group,mounts[i]);
            if(i==3)foreach(int d in new[]{32,-16,16})Load(p.modelKey,group,mounts[i]+V.right*d);
            variants.Add(p.modelKey,group);
        }
        if(p.Index==4)group.GetChild(0).localPosition=(mounts[4]+DriveMount(p))*.01f;
        Paint(group,p);
        return group;
    }
    void Paint(Transform group,PartInfo p){
        if(painted.TryGetValue(group,out var current)&&current==p)return;
        int n=System.Array.IndexOf(PartCatalog.All,p);
        if(n<0)return;
        painted[group]=p;
        foreach(var r in group.GetComponentsInChildren<MeshRenderer>(true)){
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++){
                string name=mats[i].name.Split('_')[0];
                if(p.modelKey=="drive_hdd"&&name!="Paper"&&name!="Ink"&&name!="DriveLabel"){
                    mats[i]=Matte(mats[i],name=="Alloy"?new Color(.44f,.49f,.56f):new Color(.09f,.12f,.16f));
                    continue;
                }
                if(name!="PCB"&&name!="Powder"&&name!="Steel"&&name!="Carbon"&&!(p.Index==6&&name=="Alloy"))continue;
                Color tone=name=="PCB"?
                    p.year<=2012?new Color(.76f,1.25f,.76f):
                    new Color(.94f,.74f,.79f):
                    Color.HSVToRGB(n*.173f%1,.28f,.23f+.037f*(n%4));
                if(name=="Alloy")tone=new Color(.53f,.61f,.69f);
                if(name=="Powder"&&p.year>=2023&&n%3==0)tone=new Color(.8f,.86f,.91f);
                mats[i]=materialPool.Get(mats[i],"catalog",tone);
                mats[i].SetColor("_BaseColor",tone);
            }
            r.sharedMaterials=mats;
        }
        if(p.Index==9)group=group.Find("Body");
        var plate=group.Find("Nameplate");
        if(!plate){
            plate=new GameObject("Nameplate",typeof(MeshFilter),typeof(MeshRenderer)).transform;
            plate.SetParent(group,false);
            plate.GetComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            plate.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        bool aio=p.modelKey.StartsWith("aio");
        V pos=p.Index switch {
            0=>new V(-106,58,-49),1=>new V(0,0,-12),3=>new V(0,0,-48),
            4=>p.m2?new V(54,0,-17):new V(259,15,-97),
            5=>new V(0,0,aio?-48:p.modelKey=="air_box"?-49:p.modelKey=="air_twin"?-117:-105),
            6=>new V(32,-15,-130),7=>new V(67,34,-91),_=>new V(114,23,-108)
        };
        float size=p.Index switch {0=>40,1=>38,3=>81,4=>82,5=>aio?51:72,6=>128,7=>113,_=>94};
        plate.localPosition=p.Index==9?pos*.001f:(mounts[p.Index]+DriveMount(p)+pos)*.01f;
        plate.localScale=new V(size,size/8,1)*(p.Index==9?.001f:.01f);
        if(p.Index==3)plate.localRotation=Quaternion.Euler(0,0,90);
        var printed=materialPool.Get(plates,p.id);
        printed.SetTexture("_BaseMap",Resources.Load<Texture2D>("Data/plates"));
        printed.SetColor("_BaseColor",Color.white);
        printed.SetTextureScale("_BaseMap",new Vector2(.25f,1f/32));
        printed.SetTextureOffset("_BaseMap",new Vector2(n%4*.25f,1-(n/4+1)/32f));
        plate.GetComponent<MeshRenderer>().sharedMaterial=printed;
    }
    Material Matte(Material source,Color tone){
        var matte=materialPool.Get(source,"matte",tone);
        matte.SetColor("_BaseColor",tone);
        matte.SetFloat("_Smoothness",.09f);
        matte.SetFloat("_Metallic",.08f);
        matte.SetColor("_EmissionColor",Color.black);
        return matte;
    }
    void ConfigureModels(Workshop w){
        var chassis=w?.Catalog==true?w.Case:null;
        string key=chassis?.modelKey??"case_mid";
        if(!variants.TryGetValue(key,out var model)){
            variants[key]=model=Load(key,root,V.zero);
        }
        if(shell!=model){
            shell.gameObject.SetActive(false);
            shell=model;shell.gameObject.SetActive(true);
            glass=shell.Find("GlassPanel").gameObject;
            leds[4].transform.SetParent(shell,false);
        }
        if(chassis!=null)Paint(shell,chassis);
        for(int i=0;i<8;i++){
            if(!LoosePart.Supported(i))continue;
            parts[i].gameObject.SetActive(false);
            parts[i]=w?.Catalog==true?Variant(w.Selected(i)):originalModels[i];
        }
    }
}
