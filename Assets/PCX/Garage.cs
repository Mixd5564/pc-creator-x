using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

public static class Garage
{
    // Walk and the rig share decimetres, relative to the centre of the worktop.
    public static readonly V[] Stations={new V(-14,2,-.8f),new V(0,2,-.7f),new V(14,2,-.8f)};
    public static readonly string[] Names={"Личный ПК","Верстак","Приёмка"};

    public static int Goal(Workshop w)=>w.CanList?0:w.CheckedPC&&w.Manual?2:w.Layout.Carrying?1:w.Layout.At(w.job<0?Item.PersonalPC:Item.ClientPC).Table;
    public static string Objective(Workshop w)=>w.CanList?"Откройте Барахолку на личном ПК":
        w.CanHandOver&&w.OnIntake?"Выдайте ПК клиенту на приёмке":
        w.CheckedPC&&w.Manual?"Перенесите готовый ПК на приёмку":
        w.Layout.Carrying&&w.resale&&w.Layout.Held==Item.ClientPC?"В руках · ПК на продажу":
        w.Layout.Carrying?"В руках · "+w.Layout.Label(w.Layout.Held):
        w.job<0?(w.Layout.Office(w)?"Откройте Почту на рабочем ПК":"Верните ПК и монитор на личный стол"):
        Goal(w)==1&&w.Layout.Waiting(-1)?"Распакуйте детали на верстаке":
        Goal(w)==1&&w.resale?"Соберите ПК на продажу":
        Goal(w)==1?"Выполните заказ на верстаке":"Перенесите ПК на верстак";

    public static Renderer CreateRim(Transform parent,int index){
        var mesh=new Metal();
        mesh.Box(0,0,0,index==1?13.5f:11.6f,.094f,.052f,0xffffff);
        var mat=new Material(Resources.Load<Material>("Models/PC/RGB"));
        mat.SetColor("_BaseColor",new Color(.02f,.08f,.1f));
        var edge=mesh.Bake("Station light",parent,mat);
        edge.localPosition=new V(Stations[index].x,-.31f,-3.56f);
        var r=edge.GetComponent<Renderer>();
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.enabled=false;
        return r;
    }

    public static Renderer IntakeGlow(Transform parent){
        var mask=new Texture2D(64,32,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int y=0;y<32;y++)for(int x=0;x<64;x++){
            float edge=Mathf.Min(Mathf.Min(x,63-x),Mathf.Min(y,31-y));
            mask.SetPixel(x,y,new Color(1,1,1,Mathf.SmoothStep(0,1,edge/4)*(.38f+.62f*Mathf.Exp(-Mathf.Abs(edge-4)*.52f))));
        }
        mask.Apply(false,true);
        var mat=new Material(Resources.Load<Material>("Models/PC/Glass"));
        mat.SetTexture("_BaseMap",mask);
        mat.SetColor("_BaseColor",new Color(.06f,.96f,.71f,.55f));
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor",new Color(.02f,.88f,.54f));
        var zone=new GameObject("Intake glow",typeof(MeshFilter),typeof(MeshRenderer));
        zone.transform.SetParent(parent,false);
        zone.transform.localPosition=new V(Stations[2].x,.075f,0);
        zone.transform.localRotation=Quaternion.Euler(90,0,0);
        zone.transform.localScale=new V(13,6.6f,1);
        zone.GetComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var r=zone.GetComponent<Renderer>();
        r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.enabled=false;
        return r;
    }

    public static Transform CreateMarker(Transform parent){
        var mesh=new Metal();
        foreach(int side in new[]{-1,1}){
            mesh.origin=new V(.39f*side,0,0);
            mesh.rotation=Quaternion.Euler(0,0,side*36);
            mesh.Box(0,0,0,1.12f,.29f,.19f,0xff9638);
        }
        var mat=new Material(Resources.Load<Material>("Models/PC/RGB"));
        mat.SetColor("_BaseColor",new Color(.72f,.24f,.02f));
        mat.SetColor("_EmissionColor",new Color(2,.52f,.04f));
        var marker=mesh.Bake("Station objective",parent,mat);
        marker.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        return marker;
    }
    public static GameObject Build(){
        var room=new GameObject("Garage");
        Transform Place(string id,float x=0,float z=0){
            var obj=Object.Instantiate(Resources.Load<GameObject>("Models/Workshop/"+id),room.transform,false);
            obj.name=id;
            obj.transform.localScale*=10;
            obj.transform.localPosition=new V(x,0,z);
            return obj.transform;
        }
        // Keep the roof and walls from occluding the single directional light.
        foreach(var r in Place("room_garage").GetComponentsInChildren<Renderer>())
            r.shadowCastingMode=ShadowCastingMode.Off;
        Place("workbench");
        var usb=Place("usb_drive");
        usb.localPosition=new V(-6.34f,.16f,0);
        usb.localRotation=Quaternion.Euler(90,0,0);
        Place("desk_terminal",Stations[0].x);
        Place("desk_terminal",Stations[2].x);
        Place("intake",Stations[2].x);
        var defaults=new Hands();
        for(int i=0;i<defaults.items.Length;i++){
            var model=Place(Carryable.Models[i]);
            var item=model.gameObject.AddComponent<Carryable>();
            item.item=(Item)i;
            model.name=item.item.ToString();
            item.Place(defaults.items[i]);
            if(item.item==Item.ClientPC)model.gameObject.SetActive(false);
            if(item.item==Item.PersonalPC)
                foreach(string id in new[]{"GPUPro","CoolerPro","DIMM2","DIMM3"})model.Find(id).gameObject.SetActive(false);
        }
        Place("shelf_parts",21.83f,-22);
        Place("shelf_parts",-21.83f,-22).localRotation=Quaternion.Euler(0,180,0);
        return room;
    }
}
