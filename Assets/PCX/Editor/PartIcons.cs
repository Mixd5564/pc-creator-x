using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

public static class PartIcons
{
    const string Folder="Assets/PCX/Resources/Icons/";

    [MenuItem("PC Creator X/Render component icons")]
    public static void Render(){
        Directory.CreateDirectory(Folder);
        var previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,Application.isBatchMode?NewSceneMode.Single:NewSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
        var old=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(512,512,24,RenderTextureFormat.ARGB32);
        var small=RenderTexture.GetTemporary(128,128,0,RenderTextureFormat.ARGB32);
        var image=new Texture2D(128,128,TextureFormat.RGBA32,false);
        try{
            const int layer=30;
            var cam=new GameObject("Icon studio",typeof(Camera)).GetComponent<Camera>();
            cam.enabled=false;
            cam.cullingMask=1<<layer;
            cam.orthographic=true;
            cam.nearClipPlane=.01f;
            cam.farClipPlane=10;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=Color.clear;
            cam.targetTexture=rt;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            var key=new GameObject("Softbox",typeof(Light)).GetComponent<Light>();
            key.type=LightType.Directional;
            key.cullingMask=1<<layer;
            key.intensity=2.1f;
            RenderSettings.sun=key;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.73f,.8f,.93f);
            var models=new System.Collections.Generic.List<GameObject>(Resources.LoadAll<GameObject>("Models/PC"));
            foreach(var id in Hands.Catalog)models.Add(Resources.Load<GameObject>("Models/Workshop/"+Carryable.Models[Carryable.Base(id)]));
            var badges=new Texture2D(2,2);
            badges.LoadImage(File.ReadAllBytes("Tools/BlenderGen/icon_labels.png"));
            var catalog=PartCatalog.All;
            for(int n=-models.Count;n<catalog.Length;n++){
                var part=n<0?null:catalog[n];
                var prefab=n<0?models[n+models.Count]:Resources.Load<GameObject>("Models/PC/"+part.modelKey);
                var obj=Object.Instantiate(prefab);
                string id=prefab.name;
                foreach(var t in obj.GetComponentsInChildren<Transform>())t.gameObject.layer=layer;
                // Present the broad face and connectors, including the underside of GPUs.
                var view=Quaternion.Euler(24,-32,0);
                if(id.Contains("keyboard"))view=Quaternion.Euler(53,-18,0);
                if(id.Contains("mouse"))view=Quaternion.Euler(48,-29,0);
                if(id.Contains("monitor"))view=Quaternion.Euler(12,-23,0);
                if(id.StartsWith("gpu"))view=Quaternion.Euler(-60,-22,0);
                if(id.StartsWith("ram"))view=Quaternion.Euler(10,-63,68);
                if(id.StartsWith("psu"))view=Quaternion.Euler(23,36,0);
                if(id=="ssd_m2"||id=="cpu")view=Quaternion.Euler(28,-16,-23);
                if(id=="socket_latch")view=Quaternion.Euler(18,-30,45);
                if(part!=null){
                    view*=Quaternion.Euler(0,n%3*7-7,(n%5-2)*4);
                    Color tint=part.brand switch {
                        "AMD"=>new Color(.98f,.15f,.11f),"Intel"=>new Color(.19f,.53f,1),
                        "NVIDIA"=>new Color(.48f,.83f,.15f),_=>Color.HSVToRGB(n*.177f%1,.68f,.9f)
                    };
                    foreach(var r in obj.GetComponentsInChildren<MeshRenderer>()){
                        var materials=r.sharedMaterials;
                        for(int i=0;i<materials.Length;i++){
                            string mat=materials[i].name.Split('_')[0];
                            if(mat=="Glass"||mat=="Copper"||mat=="Gold"||mat=="Ink"||mat=="PSULabel"||mat=="DriveLabel")continue;
                            var properties=new MaterialPropertyBlock();
                            properties.SetColor("_BaseColor",mat=="Alloy"||mat=="IHS"?Color.Lerp(tint,Color.white,.58f):
                                mat=="Carbon"?Color.Lerp(tint,Color.black,.72f):tint);
                            if(mat=="RGB")properties.SetColor("_EmissionColor",tint*2);
                            r.SetPropertyBlock(properties,i);
                        }
                    }
                }
                cam.transform.rotation=view;
                key.transform.rotation=view*Quaternion.Euler(26,24,0);
                var bounds=new Bounds();
                bool first=true;
                foreach(var f in obj.GetComponentsInChildren<MeshFilter>()){
                    var m=Matrix4x4.Rotate(Quaternion.Inverse(view))*f.transform.localToWorldMatrix;
                    var mesh=f.sharedMesh.bounds;
                    for(int i=0;i<8;i++){
                        var p=m.MultiplyPoint3x4(new Vector3((i&1)==0?mesh.min.x:mesh.max.x,
                            (i&2)==0?mesh.min.y:mesh.max.y,(i&4)==0?mesh.min.z:mesh.max.z));
                        if(first)bounds=new Bounds(p,Vector3.zero);
                        else bounds.Encapsulate(p);
                        first=false;
                    }
                }
                cam.transform.position=view*(bounds.center-Vector3.forward*2);
                cam.orthographicSize=Mathf.Max(bounds.extents.x,bounds.extents.y)*1.09f;
                cam.Render();
                Graphics.Blit(rt,small);
                RenderTexture.active=small;
                image.ReadPixels(new Rect(0,0,128,128),0,0);
                if(part!=null){
                    var pix=image.GetPixels32();
                    for(int y=127;y>=0;y--)for(int x=0;x<128;x++){
                        int u=(int)((x-64)*1.32f+64),v=(int)((y-77)*1.32f+64);
                        image.SetPixel(x,y,y<32?badges.GetPixel(n%8*128+x,480-n/8*32+y):
                            u>=0&&u<128&&v>=0&&v<128?pix[v*128+u]:Color.clear);
                    }
                    id=part.iconKey;
                }
                image.Apply();
                string path=Folder+id+".png";
                File.WriteAllBytes(path,image.EncodeToPNG());
                Object.DestroyImmediate(obj);
                AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency=true;
                importer.mipmapEnabled=false;
                importer.wrapMode=TextureWrapMode.Clamp;
                importer.anisoLevel=0;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                Debug.Log("Rendered icon "+id);
            }
            Object.DestroyImmediate(badges);
            cam.targetTexture=null;
        }finally{
            RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);
            RenderTexture.ReleaseTemporary(small);
            Object.DestroyImmediate(image);
            if(previous.IsValid()){
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
