using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class PCModels
{
    const string Folder="Assets/PCX/Resources/Models/PC/";

    const string Room="Assets/PCX/Resources/Models/Workshop/";
    const string Maps="Assets/PCX/Resources/Textures/";

    const string Kit="Assets/PCX/Resources/UI/";
    public static Vector4 KitBorder(string name){
        if(name.StartsWith("Icon")||name.StartsWith("QR_"))return Vector4.zero;
        if(name=="Aero")return new Vector4(12,13,12,32);
        if(name=="AeroBar")return Vector4.one*6;
        if(name=="AeroClose"||name=="AeroMin")return Vector4.one*8;
        if(name=="Shadow")return Vector4.one*30;
        return Vector4.one*20;
    }
    static void ImportKit(){
        foreach(string path in System.IO.Directory.GetFiles(Kit,"*.png")){
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            string id=System.IO.Path.GetFileNameWithoutExtension(path);
            t.textureType=TextureImporterType.Sprite;
            t.spriteImportMode=SpriteImportMode.Single;
            t.spritePixelsPerUnit=100;
            t.spriteBorder=KitBorder(id);
            var settings=new TextureImporterSettings();
            t.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect;
            t.SetTextureSettings(settings);
            t.alphaIsTransparency=true;
            t.mipmapEnabled=false;
            t.isReadable=false;
            t.wrapMode=TextureWrapMode.Clamp;
            t.anisoLevel=0;
            t.filterMode=id.StartsWith("QR_")?FilterMode.Point:FilterMode.Bilinear;
            t.npotScale=TextureImporterNPOTScale.None;
            t.textureCompression=TextureImporterCompression.Uncompressed;
            t.SaveAndReimport();
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(!sprite||sprite.border!=KitBorder(id))throw new Exception("UI import "+id);
        }
    }

    internal static int MapAniso(string id)=>id is
        "pcb_albedo" or "pcb" or "brushed_metal" or "powder" or "vent" or "carbon" or "braid" or "rubber" or
        "ihs" or "drive_label" or "flash_label" or "psu" or "esd_mat"?4:id is "concrete_floor" or "painted_wall"?2:0;

    static void ImportMaps(){
        foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{Maps.TrimEnd('/')})){
            var path=AssetDatabase.GUIDToAssetPath(guid);
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            bool wallpaper=path.Contains("/OS/")||path.Contains("/TV/")||path.EndsWith("/scorch.png");
            // Android falls back to RGBA32 for the mipmapped 512 x 288 desktops.
            // Sample the entire resized map in the same 16:9 rectangle and monitor UVs.
            var npot=path.Contains("/OS/")?TextureImporterNPOTScale.ToLarger:TextureImporterNPOTScale.None;
            bool normal=path.EndsWith("_normal.png",StringComparison.OrdinalIgnoreCase);
            bool data=path.EndsWith("_Metallic.png")||path.EndsWith("_AO.png")||
                path.EndsWith("_MetallicSmoothness.png")||path.EndsWith("_Occlusion.png");
            t.GetSourceTextureWidthAndHeight(out int width,out _);
            var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            var wrap=wallpaper||path.EndsWith("_Occlusion.png")?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
            var android=t.GetPlatformTextureSettings("Android");
            string id=System.IO.Path.GetFileNameWithoutExtension(path).Replace("_normal","");
            bool compact=data||id is "braid" or "drive_label" or "flash_label" or "ihs" or "keycaps" or "psu" or "rubber" or "plastic";
            int size=compact?512:Mathf.Clamp(width,512,normal?1024:2048);
            var format=compact?TextureImporterFormat.ASTC_8x8:normal?TextureImporterFormat.ASTC_5x5:TextureImporterFormat.ASTC_6x6;
            int quality=normal?100:50;
            float bias=MapAniso(id)==4&&!normal?-.35f:0;
            if(t.textureType==type&&t.sRGBTexture==(!normal&&!data)&&t.mipmapEnabled&&!t.isReadable&&
                t.wrapMode==wrap&&(!wallpaper||t.npotScale==npot)&&
                t.anisoLevel==MapAniso(id)&&t.filterMode==FilterMode.Bilinear&&t.mipMapBias==bias&&
                android.overridden&&android.maxTextureSize==size&&
                android.format==format&&android.compressionQuality==quality)continue;
            t.textureType=type;
            t.sRGBTexture=!normal&&!data;
            t.anisoLevel=MapAniso(id);
            t.filterMode=FilterMode.Bilinear;
            t.mipMapBias=bias;
            t.mipmapEnabled=true;
            t.wrapMode=wrap;
            if(wallpaper)t.npotScale=npot;
            android.overridden=true;
            android.maxTextureSize=size;
            android.compressionQuality=quality;
            t.isReadable=false;
            android.format=format;
            t.SetPlatformTextureSettings(android);
            t.SaveAndReimport();
        }
    }

    [MenuItem("PC Creator X/Prepare PC models")]
    public static void Prepare(){
        ImportKit();
        ImportMaps();
        foreach(var name in SoundFX.Names){
            var audio=(AudioImporter)AssetImporter.GetAtPath("Assets/PCX/Resources/Audio/"+name+(name.StartsWith("radio_")?".ogg":".wav"));
            var settings=audio.defaultSampleSettings;
            bool stream=SoundFX.Stream(name);
            audio.forceToMono=!name.StartsWith("radio_");
            audio.loadInBackground=stream;
            settings.loadType=stream?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
            settings.preloadAudioData=!stream;
            settings.compressionFormat=AudioCompressionFormat.Vorbis;
            settings.quality=name.StartsWith("radio_")?.62f:stream?.5f:.55f;
            settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            audio.defaultSampleSettings=settings;
            audio.SetOverrideSampleSettings("Android",settings);
            audio.SaveAndReimport();
        }
        string folder=Folder;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        Material Surface(string name,int rgb,float metal,float smooth,string albedo=null,string normal=null,string set=null){
            string path=folder+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){
                m=new Material(shader);
                AssetDatabase.CreateAsset(m,path);
            }
            m.SetColor("_BaseColor",new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);
            if(name is "Wall" or "Floor" or "Ash" or "Linen" or "Throw"){
                m.SetFloat("_SpecularHighlights",0);m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                m.SetFloat("_EnvironmentReflections",0);m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            }
            if(name=="Wall"){
                m.SetTextureScale("_BaseMap",Vector2.one*.72f);
                m.SetFloat("_BumpScale",1.45f);
            }
            if(set!=null){
                albedo??=set;
                normal=set+"_normal";
                m.SetTexture("_MetallicGlossMap",Resources.Load<Texture2D>("Textures/"+set+"_Metallic"));
                m.SetTexture("_OcclusionMap",Resources.Load<Texture2D>("Textures/"+set+"_AO"));
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.EnableKeyword("_OCCLUSIONMAP");
                m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                m.SetFloat("_SmoothnessTextureChannel",0);
                m.SetFloat("_Smoothness",1);
                m.SetFloat("_OcclusionStrength",.78f);
            }
            if(albedo!=null)m.SetTexture("_BaseMap",Resources.Load<Texture2D>("Textures/"+albedo));
            if(normal!=null){
                m.SetTexture("_BumpMap",Resources.Load<Texture2D>("Textures/"+normal));
                m.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(m);
            return m;
        }
        Surface("Carbon",0x283345,.42f,.38f,set:"carbon");
        Surface("Powder",0x364355,.32f,.34f,set:"powder");
        Surface("Braid",0x293446,0,.26f,set:"braid");
        Surface("DriveLabel",0xffffff,0,.25f,set:"drive_label");
        Surface("Rubber",0xffffff,0,.17f,set:"rubber");
        Surface("Vent",0x495567,.5f,.32f,set:"vent");
        Surface("PCB",0xffffff,.04f,.19f,"pcb_albedo",set:"pcb");
        Surface("Alloy",0xaebed2,.64f,.46f,set:"brushed_metal");
        Surface("IHS",0xffffff,.48f,.36f,set:"ihs");
        Surface("Gold",0xffce65,.72f,.42f,set:"brushed_metal");
        Surface("FlashLabel",0xffffff,.08f,.23f,set:"flash_label");
        Surface("Copper",0xf89a58,.53f,.45f,set:"brushed_metal");
        var rgb=Surface("RGB",0x18394a,0,.32f);
        rgb.EnableKeyword("_EMISSION");
        rgb.SetColor("_EmissionColor",new Color(.06f,1.8f,3));
        rgb.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
        var glass=Surface("Glass",0x73a3bf,.19f,.86f,"glass_edge");
        glass.SetColor("_BaseColor",new Color32(67,100,119,255));
        glass.SetFloat("_Surface",1);
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glass.SetOverrideTag("RenderType","Transparent");
        // Lit premultiplies only diffuse, preserving Fresnel reflections at grazing angles.
        glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        glass.SetFloat("_BlendModePreserveSpecular",1);
        glass.SetFloat("_Metallic",0);
        glass.SetFloat("_Smoothness",.96f);
        glass.SetFloat("_SrcBlend",(float)BlendMode.One);
        glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite",0);
        glass.SetShaderPassEnabled("ShadowCaster",false);
        glass.renderQueue=(int)RenderQueue.Transparent;
        Surface("Compound",0xdce9ee,0,.13f);
        Surface("Amber",0xff7822,.16f,.36f);
        folder=Room;
        Surface("Ink",0x18202d,.24f,.32f,set:"plastic");
        Surface("Steel",0x4c6076,.35f,.4f,set:"plastic");
        Surface("Teal",0x225465,.18f,.31f,set:"powder");
        Surface("Paper",0xcbd6d6,0,.2f);
        Surface("PSULabel",0xffffff,0,.29f,set:"psu");
        var skin=Surface("Skin",0xffffff,0,.24f,"skin","skin_normal");
        skin.SetFloat("_SmoothnessTextureChannel",1);
        skin.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        Surface("Cuff",0x51677e,0,.14f,null,"linen_normal");
        Surface("Nail",0xe3a38b,0,.19f);
        Surface("Sleeve",0x33465a,0,.16f,null,"linen_normal");
        Surface("Landscape",0xffffff,0,.14f,"landscape");
        Surface("Keys",0xffffff,0,.32f,set:"keycaps");
        Surface("Linen",0xffffff,0,.14f,set:"linen");
        Surface("Ash",0xffffff,0,.36f,set:"ash");
        Surface("Enamel",0xffffff,.38f,.64f,set:"enamel");
        Surface("Throw",0xffffff,0,.15f,"throw",set:"linen");
        Surface("Sage",0x698f84,.12f,.31f,set:"enamel");
        Surface("Oak",0xffffff,0,.33f,set:"wood_top");
        Surface("Mat",0xffffff,0,.18f,set:"esd_mat");
        Surface("Floor",0xffffff,0,.22f,set:"concrete_floor");
        Surface("Wall",0xffffff,0,.13f,set:"painted_wall");
        Surface("Peg",0xffffff,.25f,.31f,set:"pegboard");
        void Glow(string id,Color emission,string image=null){
            var m=Surface(id,0x354153,0,.25f,image);
            m.SetColor("_EmissionColor",emission);
            m.SetTexture("_EmissionMap",m.GetTexture("_BaseMap"));
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            m.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
        }
        Glow("Ceiling",new Color(2.6f,3.1f,3.6f));
        Glow("Shade",new Color(3.2f,.78f,.21f));
        Glow("Neon",new Color(.016f,.49f,1.95f));
        Glow("Sunset",Color.white*1.25f,"sunset");
        Glow("TaskBulb",new Color(3.2f,1.35f,.48f));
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
        Surface("Delivery",0xffffff,0,.24f,"delivery");
        Glow("LED",new Color(1.7f,2.1f,2.4f));
        Glow("ScreenBlue",Color.white*1.65f,"orders");
        Glow("TestDisplay",Color.white*1.35f,"OS/win7");
        Glow("Business",Color.white*1.65f,"business");
        // A unique UV island on each receiver shares the base PBR material except for its BVH bake.
        foreach(string file in System.IO.Directory.GetFiles(Maps,"*_Occlusion.png")){
            string key=System.IO.Path.GetFileNameWithoutExtension(file).Replace("_Occlusion","");
            string id=key.Split('_')[0];
            string dir=id is "PCB" or "Alloy" or "Powder"?Folder:Room;
            var source=AssetDatabase.LoadAssetAtPath<Material>(dir+id+".mat");
            var target=AssetDatabase.LoadAssetAtPath<Material>(dir+key+".mat");
            if(!target){
                target=new Material(source);
                AssetDatabase.CreateAsset(target,dir+key+".mat");
            }
            target.CopyPropertiesFromMaterial(source);
            target.SetTexture("_OcclusionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(file));
            EditorUtility.SetDirty(target);
        }
        AssetDatabase.SaveAssets();
        foreach(var guid in AssetDatabase.FindAssets("t:Model",new[]{Folder.TrimEnd('/'),Room.TrimEnd('/'),"Assets/PCX/Resources/Models/LOD"})){
            string path=AssetDatabase.GUIDToAssetPath(guid);
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.importAnimation=false;
            importer.isReadable=path.StartsWith(Room)&&Garage.StaticModel(System.IO.Path.GetFileNameWithoutExtension(path));
            importer.importTangents=ModelImporterTangents.CalculateMikk;
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach(var r in model.GetComponentsInChildren<Renderer>())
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
            foreach(var f in model.GetComponentsInChildren<Renderer>()){
                var mesh=f is SkinnedMeshRenderer skin?skin.sharedMesh:f.GetComponent<MeshFilter>().sharedMesh;
                if(!mesh.HasVertexAttribute(VertexAttribute.TexCoord0))throw new Exception(model.name+" UV");
                for(int s=0;s<mesh.subMeshCount;s++)triangles+=(int)mesh.GetIndexCount(s)/3;
                foreach(var m in f.GetComponent<Renderer>().sharedMaterials){
                    if(!m||m.shader.name!="Universal Render Pipeline/Lit")throw new Exception(model.name+" material");
                    if((m.name=="Oak"||m.name=="Mat"||m.name=="Floor"||m.name=="Wall")&&!m.GetTexture("_BaseMap"))
                        throw new Exception(m.name+" albedo");
                }
            }
            counts.Add(model.name,triangles);
            if(model.name=="test_monitor"){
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
        if(counts["wall_clock"]>200)throw new Exception("Clock triangle limit");
        int total=counts["wall_clock"]+counts["usb_drive"]+counts["room_garage"]+counts["workbench"]+counts["intake"]+
            2*counts["monitor"]+counts["test_monitor"]+counts["office_keyboard"]+counts["office_mouse"]+
            counts["shelf_parts"]+counts["living"]+
            counts["television"]+3*counts["light_switch"]+2*(counts["desk_terminal"]+
            counts["tower"]+counts["keyboard"]+counts["mouse"])+60; // objective and three illuminated edges
        if(counts["part_box"]>120)throw new Exception("Box triangle limit exceeded");
        total+=PartBox.Limit*counts["part_box"]+560; // two sets of four external leads and plugs
        total+=2*96+3*12+2; // case rings, monitor LEDs and intake overlay
        int ghost=counts["part_box"];
        foreach(string model in Carryable.Models)ghost=Math.Max(ghost,counts[model]+(model=="tower"?96:0));
        int hands=counts["hands_fp"];
        if(hands>12000)throw new Exception("Hand mesh limit exceeded");
        foreach(var part in Resources.LoadAll<GameObject>("Models/PC")){
            if(part.name=="case_mid")continue;
            int tris=0;
            foreach(var filter in part.GetComponentsInChildren<MeshFilter>())
                for(int s=0;s<filter.sharedMesh.subMeshCount;s++)tris+=(int)filter.sharedMesh.GetIndexCount(s)/3;
            ghost=Math.Max(ghost,tris);
        }
        // 460 square decimetres / smallest mouse footprint, plus 32 loose components.
        int peak=total+ghost+hands+LoosePart.DetailBudget+504*14+256; // steam, mail glyph and damage overlay
        if(peak>200000)throw new Exception("Workshop triangle limit exceeded");
        Debug.Log($"PASS workshop materials, UV and triangle budget {total}/200000, with hands, ghost, HD inventory and distance meshes {peak}/200000");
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
        int total=counts["case_mid"]+96; // power LED
        for(int slot=0;slot<Workshop.Parts.Length;slot++){
            int basic=counts[PartCatalog.Get(slot).modelKey],pro=counts[PartCatalog.Get(slot,true).modelKey];
            total+=Math.Max(basic,pro)*(slot==3?4:1);
        }
        if(counts["screw"]>80||counts["socket_latch"]>120)throw new Exception("Hardware triangle budget");
        total+=15*counts["screw"]+counts["socket_latch"];
        if(total>55000)throw new Exception("PC triangle limit exceeded");
        Debug.Log($"PASS PC materials, pivots and triangle budget {total}/55000");
    }
}
