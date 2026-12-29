using System.Collections.Generic;
using UnityEngine;

// A scene owns the variants. Keep the original PBR maps, shader keywords and names.
public sealed class WorkshopMaterials : MonoBehaviour
{
    readonly Dictionary<(Material,string,Color),Material> variants=new();
    readonly Dictionary<Material,Material> sources=new();
    public Material Source(Material m)=>sources.TryGetValue(m,out var source)?source:m;
    public Material Get(Material source,string zone,Color paint=default){
        source=Source(source);
        var key=(source,zone,paint);
        if(variants.TryGetValue(key,out var result))return result;
        result=new Material(source){name=source.name};
        variants.Add(key,result);
        sources.Add(result,source);
        return result;
    }
    public Material Bind(Renderer r,int index,string zone){
        var slots=r.sharedMaterials;
        var m=slots[index]=Get(slots[index],zone);
        r.sharedMaterials=slots;
        return m;
    }
    void OnDestroy(){
        foreach(var m in variants.Values){
            if(Application.isPlaying)Destroy(m);
            else DestroyImmediate(m);
        }
        variants.Clear();sources.Clear();
    }
}
