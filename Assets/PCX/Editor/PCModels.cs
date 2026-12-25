using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class PCModels
{
    const string Folder="Assets/PCX/Resources/Models/PC/";

    const string Room="Assets/PCX/Resources/Models/Workshop/";
    const string Maps="Assets/PCX/Resources/Textures/";

    static void ImportMaps(){
        foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{Maps.TrimEnd('/')})){
            var path=AssetDatabase.GUIDToAssetPath(guid);
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            bool wallpaper=path.Contains("/OS/");
            bool normal=path.EndsWith("_normal.png");
            t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            t.sRGBTexture=!normal;
            t.mipmapEnabled=true;
            t.wrapMode=wallpaper?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
            if(wallpaper)t.npotScale=TextureImporterNPOTScale.None;
            var android=t.GetPlatformTextureSettings("Android");
            android.overridden=true;
            android.maxTextureSize=wallpaper?512:256;
            android.format=wallpaper?TextureImporterFormat.ETC2_RGB4:TextureImporterFormat.ETC2_RGBA8;
            t.SetPlatformTextureSettings(android);
            t.SaveAndReimport();
        }
    }

    [MenuItem("PC Creator X/Prepare PC models")]
    public static void Prepare(){
        ImportMaps();
        foreach(var name in SoundFX.Names){
            var audio=(AudioImporter)AssetImporter.GetAtPath("Assets/PCX/Resources/Audio/"+name+".wav");
            var settings=audio.defaultSampleSettings;
            settings.compressionFormat=AudioCompressionFormat.PCM;
            settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            audio.defaultSampleSettings=settings;
            audio.SaveAndReimport();
        }
        string folder=Folder;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        Material Surface(string name,int rgb,float metal,float smooth,string albedo=null,string normal=null){
            string path=folder+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){
                m=new Material(shader);
                AssetDatabase.CreateAsset(m,path);
            }
            m.SetColor("_BaseColor",new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);
            if(albedo!=null)m.SetTexture("_BaseMap",Resources.Load<Texture2D>("Textures/"+albedo));
            if(normal!=null){
                m.SetTexture("_BumpMap",Resources.Load<Texture2D>("Textures/"+normal));
                m.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(m);
            return m;
        }
        Surface("Carbon",0x283345,.42f,.38f,null,"carbon_normal");
        Surface("PCB",0xffffff,.04f,.19f,"pcb_albedo","pcb_normal");
        Surface("Alloy",0xaebed2,.64f,.46f,null,"brushed_metal_normal");
        Surface("Copper",0xd79853,.53f,.45f);
        var rgb=Surface("RGB",0x18394a,0,.32f);
        rgb.EnableKeyword("_EMISSION");
        rgb.SetColor("_EmissionColor",new Color(.06f,1.8f,3));
        rgb.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
        var glass=Surface("Glass",0x73a3bf,.19f,.86f);
        glass.SetColor("_BaseColor",new Color32(62,110,148,34));
        glass.SetFloat("_Surface",1);
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glass.SetOverrideTag("RenderType","Transparent");
        glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
        glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite",0);
        glass.SetShaderPassEnabled("ShadowCaster",false);
        glass.renderQueue=(int)RenderQueue.Transparent;
        Surface("Compound",0xdce9ee,0,.13f);
        Surface("Amber",0xff7822,.16f,.36f);
        folder=Room;
        Surface("Ink",0x18202d,.24f,.32f);
        Surface("Steel",0x4c6076,.35f,.4f);
        Surface("Teal",0x225465,.18f,.31f);
        Surface("Paper",0xcbd6d6,0,.2f);
        Surface("Oak",0xffffff,0,.33f,"wood_top");
        Surface("Mat",0xffffff,0,.18f,"esd_mat");
        Surface("Floor",0xffffff,0,.22f,"concrete_floor");
        Surface("Wall",0xffffff,0,.13f,"painted_wall");
        Surface("Peg",0xffffff,.25f,.31f,"pegboard");
        void Glow(string id,Color emission,string image=null){
            var m=Surface(id,0x354153,0,.25f,image);
            m.SetColor("_EmissionColor",emission);
            m.SetTexture("_EmissionMap",m.GetTexture("_BaseMap"));
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            m.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
        }
        Glow("Warm",new Color(3.2f,1.48f,.44f));
        Surface("Schematic",0xffffff,0,.2f,"assembly_chart");
        foreach(string kind in new[]{"GPU","MB","PSU","CASE"})
            Surface("Print"+kind,0xffffff,0,.27f,"pack_"+kind.ToLowerInvariant());
        var dust=Surface("Dust",0xffffff,0,0,"dust_mote");
        dust.shader=Shader.Find("Universal Render Pipeline/Unlit");
        dust.SetFloat("_Surface",1);
        dust.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        dust.SetOverrideTag("RenderType","Transparent");
        dust.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
        dust.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        dust.SetFloat("_ZWrite",0);
        dust.SetShaderPassEnabled("ShadowCaster",false);
        dust.renderQueue=(int)RenderQueue.Transparent;
        Glow("LED",new Color(1.7f,2.1f,2.4f));
        Glow("ScreenBlue",Color.white*1.65f,"orders");
        Glow("TestDisplay",Color.white*1.35f,"OS/win7");
        Glow("Business",Color.white*1.65f,"business");
        AssetDatabase.SaveAssets();
        foreach(var guid in AssetDatabase.FindAssets("t:Model",new[]{Folder.TrimEnd('/'),Room.TrimEnd('/')})){
            string path=AssetDatabase.GUIDToAssetPath(guid);
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.importAnimation=false;
            importer.importTangents=ModelImporterTangents.CalculateMikk;
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach(var r in model.GetComponentsInChildren<MeshRenderer>())
                foreach(var m in r.sharedMaterials){
                    var target=AssetDatabase.LoadAssetAtPath<Material>(Folder+m.name+".mat");
                    if(!target)target=AssetDatabase.LoadAssetAtPath<Material>(Room+m.name+".mat");
                    if(!target)throw new Exception(path+" unknown slot "+m.name);
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),m.name),target);
                }
            importer.SaveAndReimport();
        }
        Validate();
        ValidateRoom();
    }

    public static void ValidateRoom(){
        foreach(string name in new[]{"ScreenBlue","Business","LED","TestDisplay"}){
            var surface=Resources.Load<Material>("Models/Workshop/"+name);
            if(!surface||!surface.IsKeywordEnabled("_EMISSION"))throw new Exception(name+" emission");
        }
        var counts=new System.Collections.Generic.Dictionary<string,int>();
        foreach(var model in Resources.LoadAll<GameObject>("Models/Workshop")){
            int triangles=0;
            foreach(var f in model.GetComponentsInChildren<MeshFilter>()){
                var mesh=f.sharedMesh;
                if(!mesh.HasVertexAttribute(VertexAttribute.TexCoord0))throw new Exception(model.name+" UV");
                for(int s=0;s<mesh.subMeshCount;s++)triangles+=(int)mesh.GetIndexCount(s)/3;
                foreach(var m in f.GetComponent<Renderer>().sharedMaterials){
                    if(!m||m.shader.name!="Universal Render Pipeline/Lit")throw new Exception(model.name+" material");
                    if((m.name=="Oak"||m.name=="Mat"||m.name=="Floor"||m.name=="Wall")&&!m.GetTexture("_BaseMap"))
                        throw new Exception(m.name+" albedo");
                }
            }
            counts.Add(model.name,triangles);
            if(model.name=="workbench"){
                int monitor=0;
                foreach(string node in new[]{"TestMonitor","TestScreen"}){
                    var mesh=model.transform.Find(node).GetComponent<MeshFilter>().sharedMesh;
                    for(int i=0;i<mesh.subMeshCount;i++)monitor+=(int)mesh.GetIndexCount(i)/3;
                }
                if(monitor>600)throw new Exception("Test monitor triangle budget");
                Debug.Log($"Test monitor triangles {monitor}");
            }
            Debug.Log($"Workshop triangles {model.name} {triangles}");
        }
        if(counts["usb_drive"]>100)throw new Exception("USB triangle budget");
        int total=counts["usb_drive"]+counts["room_garage"]+counts["workbench"]+2*(counts["shelf_parts"]+counts["desk_terminal"]);
        if(total>18000)throw new Exception("Workshop triangle limit exceeded");
        Debug.Log($"PASS workshop materials, UV and triangle budget {total}/18000");
    }

    public static void Validate(){
        var counts=new System.Collections.Generic.Dictionary<string,int>();
        foreach(var model in Resources.LoadAll<GameObject>("Models/PC")){
            int triangles=0;
            foreach(var f in model.GetComponentsInChildren<MeshFilter>()){
                var mesh=f.sharedMesh;
                for(int s=0;s<mesh.subMeshCount;s++)triangles+=(int)mesh.GetIndexCount(s)/3;
                foreach(var m in f.GetComponent<Renderer>().sharedMaterials)
                    if(!m||m.shader.name!="Universal Render Pipeline/Lit")throw new Exception(model.name+" material");
                if(!mesh.HasVertexAttribute(VertexAttribute.TexCoord0)||!mesh.HasVertexAttribute(VertexAttribute.Tangent))
                    throw new Exception(model.name+" normal map coordinates");
                if(model.name.StartsWith("cooler_")&&f.name=="FanBlade"&&
                   (f.transform.localPosition.x<=0||mesh.bounds.size.x>=mesh.bounds.size.z))
                    throw new Exception(model.name+" cooler axis");
                if(f.name.StartsWith("FanBlade")&&mesh.bounds.center.magnitude>.002f)
                    throw new Exception(model.name+" rotor pivot");
            }
            counts.Add(model.name,triangles);
            Debug.Log($"PC triangles {model.name} {triangles}");
        }
        int total=counts["case_mid"];
        for(int slot=0;slot<Workshop.Parts.Length;slot++){
            int basic=counts[PartCatalog.Get(slot).modelKey],pro=counts[PartCatalog.Get(slot,true).modelKey];
            total+=Math.Max(basic,pro)*(slot==3?2:1);
        }
        if(counts["screw"]>80||counts["socket_latch"]>120)throw new Exception("Hardware triangle budget");
        total+=15*counts["screw"]+counts["socket_latch"];
        if(total>20000)throw new Exception("PC triangle limit exceeded");
        Debug.Log($"PASS PC materials, pivots and triangle budget {total}/20000");
    }
}
