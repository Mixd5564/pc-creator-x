using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

public static class Garage
{
    // Walk and the rig share decimetres, relative to the centre of the worktop.
    public static readonly V[] Stations={new V(-14,2,-.8f),new V(0,2,-.7f),new V(14,2,-.8f)};
    public static readonly string[] Names={"Заказы","Верстак","Управление"};

    public static int Goal(Workshop w)=>w.job<0?0:1;
    public static string Objective(Workshop w)=>Goal(w)==0?"Возьмите заявку на терминале заказов":"Выполните заказ на верстаке";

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
        usb.localPosition=new V(-3.14f,.105f,-1.89f);
        usb.localRotation=Quaternion.Euler(90,0,0);
        Place("desk_terminal",Stations[0].x);
        var business=Place("desk_terminal",Stations[2].x);
        business.Find("Screen").GetComponent<Renderer>().sharedMaterial=Resources.Load<Material>("Models/Workshop/Business");
        Place("shelf_parts",21.83f,-22);
        Place("shelf_parts",-21.83f,-22).localRotation=Quaternion.Euler(0,180,0);
        return room;
    }
}
