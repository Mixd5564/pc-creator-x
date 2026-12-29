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
    public static void Ambient(float day,ReflectionProbe probe,float warmth=0){
        if(RenderSettings.sun){
            RenderSettings.sun.intensity=Mathf.Lerp(.43f,1.12f,day);
            RenderSettings.sun.color=Color.Lerp(new Color(.61f,.73f,1),new Color(.92f,.96f,1),day);
        }
        if(RenderSettings.sun&&warmth>0)
            RenderSettings.sun.color=Color.Lerp(RenderSettings.sun.color,new Color(1,.58f,.33f),warmth);
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientIntensity=Mathf.Lerp(.18f,1,day);
        RenderSettings.ambientSkyColor=Color.Lerp(new Color(.43f,.48f,.6f),new Color(.89f,.94f,1f),day);
        RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.29f,.34f,.45f),new Color(.73f,.78f,.85f),day);
        RenderSettings.ambientGroundColor=Color.Lerp(new Color(.118f,.129f,.19f),new Color(.58f,.52f,.47f),day);
        if(warmth>0){
            RenderSettings.ambientSkyColor=Color.Lerp(RenderSettings.ambientSkyColor,new Color(.63f,.44f,.56f),warmth);
            RenderSettings.ambientEquatorColor=Color.Lerp(RenderSettings.ambientEquatorColor,new Color(.48f,.29f,.22f),warmth);
        }
        RenderSettings.reflectionIntensity=Mathf.Lerp(.035f,.72f,day);
        if(probe)probe.intensity=Mathf.Lerp(.065f,1,day);
    }

    public static float ShadowDistance(Transform room){
        var walls=room.Find("room_garage").GetComponentsInChildren<Renderer>(true);
        var bounds=walls[0].bounds;
        foreach(var wall in walls)bounds.Encapsulate(wall.bounds);
        // Reserve the last 20% for URP cascade blending and round up to 8 decimetres.
        float distance=8*Mathf.Ceil(bounds.size.magnitude*1.25f/8);
        Debug.Log($"Garage bounds {bounds.size}, diagonal {bounds.size.magnitude:F2}, shadows {distance}");
        return distance;
    }
    public static void Combine(Transform room){
        var fixedObjects=new System.Collections.Generic.List<GameObject>();
        foreach(Transform model in room){
            if(!StaticModel(model.name))continue;
            foreach(var r in model.GetComponentsInChildren<MeshRenderer>()){
                // Moving tools, appliances and switchable props keep independent transforms.
                if(r.name is "Body" or "Outer" or "ESDMat"||r.transform==model)
                    fixedObjects.Add(r.gameObject);
            }
        }
        StaticBatchingUtility.Combine(fixedObjects.ToArray(),room.gameObject);
    }
    public static void NoCast(Transform model){
        foreach(var r in model.GetComponentsInChildren<Renderer>(true))r.shadowCastingMode=ShadowCastingMode.Off;
    }
    // Casters follow their parent in metres. Only the shell plates shadow the open interior.
    public static void Caster(Transform model,string id){
        var mesh=new Metal();
        void Box(float x,float y,float z,float w,float h,float d)=>mesh.Box(x,y,z,w,h,d,0xffffff);
        switch(id){
            case "tower":
                Box(0,.232f,.086f,.41f,.414f,.016f);
                Box(0,.442f,0,.424f,.016f,.208f);
                Box(0,.022f,0,.424f,.016f,.208f);
                Box(.202f,.232f,0,.014f,.41f,.196f);
                break;
            case "monitor":Box(0,.334f,0,.694f,.412f,.04f);break;
            case "test_monitor":Box(0,.2f,0,.318f,.19f,.04f);break;
            case "workbench":case "desk_terminal":
                Box(0,-.054f,.041f,1.33f,.108f,.79f);
                Box(0,.908f,.328f,1.25f,.332f,.205f);
                for(int s=-1;s<=1;s+=2)for(int z=-1;z<=1;z+=2)Box(.607f*s,-.482f,.037f+z*.323f,.072f,.748f,.072f);
                if(id=="desk_terminal")Box(-.46f,-.453f,.03f,.30f,.68f,.6f);
                break;
            case "shelf_parts":
                for(int i=0;i<4;i++)Box(0,-.811f+.6f*i,0,.4f,.036f,1.37f);
                break;
            case "living":
                Box(-1.2f,-.58f,-5.38f,2.19f,.43f,.88f);
                Box(-1.2f,-.25f,-5.73f,2.19f,.81f,.22f);
                Box(-3.46f,-.43f,-3.07f,.55f,.86f,1.93f);
                break;
            default:return;
        }
        var caster=mesh.Bake("Shadow hull",model,Resources.Load<Material>("Models/PC/Powder")).GetComponent<Renderer>();
        caster.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
        caster.receiveShadows=false;
    }

    public static bool StaticModel(string id)=>id is "room_garage" or "workbench" or "desk_terminal" or "living" or "intake" or "shelf_parts";

    public static GameObject Build(bool loadLights=true){
        var room=new GameObject("Garage",typeof(WorkshopMaterials));
        Transform Place(string id,float x=0,float z=0){
            var obj=Object.Instantiate(Resources.Load<GameObject>("Models/Workshop/"+id),room.transform,false);
            obj.name=id;
            obj.transform.localScale*=10;
            obj.transform.localPosition=new V(x,0,z);
            NoCast(obj.transform);
            Caster(obj.transform,id);
            return obj.transform;
        }
        Place("room_garage");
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

        Light Lamp(string name,V position,Color tint,float range,float intensity,float kelvin=0){
            var lamp=new GameObject(name,typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(room.transform,false);
            lamp.transform.localPosition=position;
            lamp.type=LightType.Point;
            lamp.range=range;
            lamp.intensity=intensity;
            lamp.color=tint;
            if(kelvin>0){
                lamp.useColorTemperature=true;
                lamp.colorTemperature=kelvin;
            }
            lamp.shadows=LightShadows.None;
            return lamp;
        }
        Lamp("Moonlight",new V(-31,5,-10),new Color(.52f,.68f,1),36,107,8000);
        var overhead=Lamp("Overhead",new V(-4,15,-32),new Color(.98f,.99f,1),61,440,5400);
        var task=Lamp("Task",new V(1.28f,5.13f,2.75f),new Color(1,.94f,.84f),14,80,3200);
        task.type=LightType.Spot;
        task.shadowBias=.08f;
        task.shadowNormalBias=.18f;
        task.spotAngle=108;
        task.innerSpotAngle=64;
        task.transform.rotation=Quaternion.LookRotation(new V(-1.28f,-5.13f,-3.5f));
        var floor=Lamp("Reading",new V(-26.2f,5,-52.3f),new Color(1,.91f,.8f),30,177,3200);
        var strip=Lamp("Neon",new V(-2,10.8f,-3.2f),new Color(.13f,.58f,1),36,123);
        void Switch(string id,string label,float x,float z,float yaw,params Light[] lamps){
            var t=Place("light_switch",x,z);
            t.localPosition+=V.up*5.7f;
            t.localScale*=.62f;
            t.localRotation=Quaternion.Euler(0,yaw,0);
            var control=t.gameObject.AddComponent<LightSwitch>();
            if(id=="main")control.shaft=LightShaft.Create(room.transform,new V(-36.5f,9.7f,-4),
                new V(-10,-8.6f,-14),new Vector2(17,14),.76f,new Color(.73f,.85f,1,.38f));
            if(id=="bench")control.shaft=LightShaft.Create(room.transform,task.transform.localPosition,
                new V(0,.05f,-.7f),new Vector2(7,6),.21f,new Color(1,.53f,.21f,.31f));
            control.Connect(id,label,loadLights,lamps);
        }
        Switch("main","Основной свет",-26,4.55f,0,overhead);
        Switch("bench","Лампа верстака",-23.5f,4.55f,0,task);
        Switch("cozy","Уют и неон",-37.95f,-12,-90,floor,strip);
        return room;
    }
}
