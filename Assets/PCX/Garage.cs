using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

public static class Garage
{
    // Walk and the rig share decimetres, relative to the centre of the worktop.
    public static readonly V[] Stations={new V(-14,2,-.8f),new V(0,2,-.7f),new V(14,2,-.8f)};
    public static readonly string[] Names={"Личный ПК","Верстак","Приёмка"};

    public const string KitHint="Перенесите монитор, клавиатуру и мышь на верстак или купите их в Магазине";
    public static bool ToIntake(Workshop w)=>w.CheckedPC&&!w.OnIntake&&
        (w.Manual||w.CanList&&w.Layout.MissingKit(w,0));
    public static int Goal(Workshop w)=>ToIntake(w)?2:w.CanList?0:w.Layout.Carrying?1:
        Mathf.Min(2,w.Layout.At(w.job<0?Item.PersonalPC:Item.ClientPC).Table);
    public static string Objective(Workshop w)=>ToIntake(w)?"Перенесите готовый ПК на приёмку":
        w.CanList&&w.Layout.MissingKit(w,0)?"Верните комплект периферии на личный стол":
        w.CanList?"Откройте Барахолку на личном ПК":
        w.CanHandOver&&w.OnIntake?"Выдайте ПК клиенту на приёмке":
        w.Layout.Carrying&&w.resale&&w.Layout.Held==Item.ClientPC?"В руках · ПК на продажу":
        w.Layout.Carrying?"В руках · "+w.Layout.Label(w.Layout.Held):
        w.job>=0&&!w.Cleaning&&w.Layout.Bench(w)==1&&!w.CheckedPC&&w.Layout.MissingKit(w,1)?KitHint:
        w.job<0&&(!w.Layout.Office(w)||w.Layout.MissingKit(w,0))?"Верните ПК и периферию на личный стол":
        w.job<0?"Откройте Почту на рабочем ПК":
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
        var mask=new Texture2D(256,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int y=0;y<128;y++)for(int x=0;x<256;x++){
            float edge=Mathf.Min(Mathf.Min(x,255-x),Mathf.Min(y,127-y));
            float glow=Mathf.Exp(-Mathf.Abs(edge-4)*.36f);
            mask.SetPixel(x,y,new Color(glow,glow,glow,.018f+.84f*glow));
        }
        mask.Apply(false,true);
        var mat=new Material(Resources.Load<Material>("Models/PC/Glass"));
        mat.SetTexture("_BaseMap",mask);
        mat.SetColor("_BaseColor",new Color(.12f,.68f,.57f,.68f));
        mat.SetFloat("_Smoothness",0);
        mat.EnableKeyword("_EMISSION");
        mat.SetTexture("_EmissionMap",mask);
        mat.SetColor("_EmissionColor",new Color(.02f,.62f,.39f));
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
            mesh.Box(0,0,0,1.12f,.29f,.19f,0x38bdf8);
        }
        var mat=new Material(Resources.Load<Material>("Models/PC/RGB"));
        mat.SetColor("_BaseColor",new Color(.72f,.24f,.02f));
        mat.SetColor("_EmissionColor",new Color(2,.52f,.04f));
        var marker=mesh.Bake("Station objective",parent,mat);
        marker.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        return marker;
    }
    public static void Ambient(float day,ReflectionProbe probe){
        if(RenderSettings.sun){
            RenderSettings.sun.intensity=Mathf.Lerp(.36f,1.12f,day);
            RenderSettings.sun.color=Color.Lerp(new Color(.61f,.73f,1),new Color(.92f,.96f,1),day);
        }
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientIntensity=Mathf.Lerp(.18f,1,day);
        RenderSettings.ambientSkyColor=Color.Lerp(new Color(.21f,.27f,.41f),new Color(.55f,.65f,.79f),day);
        RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.11f,.15f,.23f),new Color(.42f,.48f,.55f),day);
        RenderSettings.ambientGroundColor=Color.Lerp(new Color(.029f,.025f,.055f),new Color(.33f,.28f,.25f),day);
        RenderSettings.reflectionIntensity=Mathf.Lerp(.035f,.72f,day);
        if(probe)probe.intensity=Mathf.Lerp(.065f,1,day);
    }

    public static GameObject Build(bool loadLights=true){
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
        usb.localPosition=new V(-6.34f,.16f,2.9f);
        usb.localRotation=Quaternion.Euler(90,0,0);
        Place("desk_terminal",Stations[0].x);
        Place("desk_terminal",Stations[2].x);
        Place("intake",Stations[2].x);
        var defaults=new Hands();
        for(int i=0;i<(int)Item.Loose;i++){
            if(defaults.IsBox((Item)i))continue;
            var model=Place(Carryable.Models[Carryable.Base((Item)i)]);
            var item=model.gameObject.AddComponent<Carryable>();
            item.item=(Item)i;
            model.name=item.item.ToString();
            item.Place(defaults.At(item.item));
            if(!defaults.Present(item.item,null))model.gameObject.SetActive(false);
            if(item.item==Item.PersonalPC)
                foreach(string id in new[]{"GPUPro","CoolerPro","DIMM2","DIMM3"})model.Find(id).gameObject.SetActive(false);
        }
        Place("shelf_parts",29.7f,2.25f).localRotation=Quaternion.Euler(0,-90,0);
        Place("living");
        Place("wall_clock",-31.7f,4.46f).localPosition+=V.up*14.46f;
        Place("television",-12,-30).gameObject.AddComponent<LivingProps>().Connect(loadLights);

        Light Lamp(string name,V position,Color tint,float range,float intensity){
            var lamp=new GameObject(name,typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(room.transform,false);
            lamp.transform.localPosition=position;
            lamp.type=LightType.Point;
            lamp.range=range;
            lamp.intensity=intensity;
            lamp.color=tint;
            lamp.shadows=LightShadows.None;
            return lamp;
        }
        Lamp("Moonlight",new V(-31,5,-10),new Color(.5f,.69f,1),36,107);
        var overhead=Lamp("Overhead",new V(0,14,-24),new Color(.83f,.92f,1),52,245);
        var task=Lamp("Task",new V(1.28f,5.13f,2.75f),new Color(1,.69f,.35f),14,84);
        task.type=LightType.Spot;
        task.spotAngle=108;
        task.innerSpotAngle=64;
        task.transform.rotation=Quaternion.LookRotation(new V(-1.28f,-5.13f,-3.5f));
        var floor=Lamp("Reading",new V(-26.2f,5,-52.3f),new Color(1,.65f,.33f),30,177);
        var strip=Lamp("Neon",new V(-2,10.8f,-3.2f),new Color(.13f,.58f,1),36,123);
        void Switch(string id,string label,float x,float z,float yaw,params Light[] lamps){
            var t=Place("light_switch",x,z);
            t.localPosition+=V.up*5.7f;
            t.localScale*=.62f;
            t.localRotation=Quaternion.Euler(0,yaw,0);
            t.gameObject.AddComponent<LightSwitch>().Connect(id,label,loadLights,lamps);
        }
        Switch("main","Основной свет",-26,4.55f,0,overhead);
        Switch("bench","Лампа верстака",-23.5f,4.55f,0,task);
        Switch("cozy","Уют и неон",-37.95f,-12,-90,floor,strip);
        return room;
    }
}
