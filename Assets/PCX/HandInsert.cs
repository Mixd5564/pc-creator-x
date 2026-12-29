using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Rig
{
    Transform handPart,slotPart;
    V partPivot;
    float partSpan;
    Quaternion displayAngle;
    bool inserting;
    readonly Material slotMaterial=new Material(Resources.Load<Material>("Models/PC/Glass"));
    public void PreviewPart(Workshop w,int upgradeSlot,bool high,int forcedSlot=-1,PartInfo physical=null){
        foreach(var old in new[]{handPart,slotPart})if(old){
            old.gameObject.SetActive(false);Object.Destroy(old.gameObject);
        }
        handPart=slotPart=null;
        if(w==null)return;
        int n=forcedSlot>=0?forcedSlot:w.localPC?upgradeSlot:w.Part;
        displayAngle=n switch {
            6=>Quaternion.Euler(69,-9,-11),
            3=>Quaternion.Euler(-10,65,-23),
            5=>Quaternion.Euler(-18,50,0),
            _=>Quaternion.Euler(-12,21,-8)
        };
        var picked=physical??w.pick;
        var source=w.Catalog&&picked!=null&&picked.Index==n?Variant(picked):high&&upgrades[n]?upgrades[n]:parts[n];
        if(w.Catalog&&source!=parts[n])source.gameObject.SetActive(false);
        slotPart=Object.Instantiate(source,root,false);
        slotPart.name="Slot silhouette";
        slotPart.gameObject.SetActive(true);
        handPart=Object.Instantiate(slotPart,room,false);
        handPart.name="Part in hand";
        handPart.SetPositionAndRotation(V.zero,Quaternion.identity);
        var meshes=handPart.GetComponentsInChildren<Renderer>();
        Bounds bounds=meshes[0].bounds;
        foreach(var r in meshes)bounds.Encapsulate(r.bounds);
        partPivot=bounds.center;
        partSpan=Mathf.Max(.12f,bounds.size.x,bounds.size.y,bounds.size.z);
        if(w.localPC||forcedSlot>=0){
            parts[n].gameObject.SetActive(false);
            if(upgrades[n])upgrades[n].gameObject.SetActive(false);
        }
        if(forcedSlot==1){
            parts[2].gameObject.SetActive(false);
            parts[5].gameObject.SetActive(false);upgrades[5].gameObject.SetActive(false);
        }
        slotMaterial.SetColor("_BaseColor",new Color(.12f,1,.54f,.53f));
        foreach(var r in slotPart.GetComponentsInChildren<Renderer>()){
            var materials=r.sharedMaterials;
            for(int j=0;j<materials.Length;j++)materials[j]=slotMaterial;
            r.sharedMaterials=materials;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    void FramePart(){
        if(!handPart||inserting)return;
        float z=4;
        float scale=2*z*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*.284f/partSpan;
        var rot=cam.transform.rotation*Quaternion.Euler(3,8,-4)*displayAngle;
        var centre=cam.ViewportToWorldPoint(new V(.807f,.449f,z));
        handPart.localScale=V.one*scale;
        handPart.SetPositionAndRotation(centre-rot*(partPivot*scale),rot);
    }
    public IEnumerator Insert(){
        inserting=true;
        var rotation=handPart.rotation;
        var scale=handPart.localScale.x;
        V start=handPart.TransformPoint(partPivot);
        V end=root.TransformPoint(partPivot);
        slotPart.gameObject.SetActive(false);
        glow[0].enabled=false;
        for(float t=0;;t+=Mathf.Max(.001f,Time.unscaledDeltaTime)/.3f){
            float a=Mathf.SmoothStep(0,1,t);
            var rot=Quaternion.Slerp(rotation,root.rotation,a);
            float size=Mathf.Lerp(scale,1,a);
            var p=V.Lerp(start,end,a)-root.forward*(Mathf.Sin(Mathf.PI*a)*.48f);
            handPart.localScale=V.one*size;
            handPart.SetPositionAndRotation(p-rot*(size*partPivot),rot);
            if(t>=1)break;
            yield return null;
        }
        inserting=false;
    }
}

public partial class PCGame
{
    void InsertSelected(){
        if(!pending||busy)return;
        if(!game.localPC&&game.Problem(pro)!=""){fx.Play("ui_error");notice=game.Problem(pro);Draw();return;}
        busy=true;
        var animation=rig.Insert();
#if UNITY_EDITOR
        if(Application.isBatchMode){
            while(animation.MoveNext()){}
            Snap();return;
        }
#endif
        StartCoroutine(AnimatePart(animation));
    }
    IEnumerator AnimatePart(IEnumerator animation){
        yield return animation;
        Snap();
    }
    void Snap(){
        busy=false;
        if(!game.localPC){Apply();return;}
        if(caseOpen&&(game.pick!=null?home.Personal.Replace(home,game.pick):home.Personal.Swap(home,upgradeSlot,pro))){
            fx.Play("part_snap");vibration.Pulse(15);
        }
        Changed();
    }
}