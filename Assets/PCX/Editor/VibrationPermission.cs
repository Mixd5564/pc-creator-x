#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

public sealed class VibrationPermission : IPostGenerateGradleAndroidProject
{
    public int callbackOrder=>0;
    public void OnPostGenerateGradleAndroidProject(string path){
        string folder=Path.Combine(path,"src","main","java","com","pccreatormobile","pccreatorx");
        Directory.CreateDirectory(folder);
        File.Copy(Path.GetFullPath("Tools/Android/PcxDevice.java"),Path.Combine(folder,"PcxDevice.java"),true);
        string manifest=Path.Combine(path,"src","main","AndroidManifest.xml");
        var doc=XDocument.Load(manifest);
        XName name=XNamespace.Get("http://schemas.android.com/apk/res/android")+"name";
        const string permission="android.permission.VIBRATE";
        if(doc.Root.Elements("uses-permission").Any(e=>(string)e.Attribute(name)==permission))return;
        doc.Root.AddFirst(new XElement("uses-permission",new XAttribute(name,permission)));
        doc.Save(manifest);
    }
}
#endif
