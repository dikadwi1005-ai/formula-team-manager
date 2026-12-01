#if UNITY_ANDROID
using System.IO;
using System.Xml.Linq;
using System.Linq;
using UnityEditor.Android;
namespace Gridforge.Editor {
public sealed class AndroidUpdateManifest : IPostGenerateGradleAndroidProject {
    public int callbackOrder=>100;
    public void OnPostGenerateGradleAndroidProject(string path){
        var file=Path.Combine(path,"src/main/AndroidManifest.xml");
        var doc=XDocument.Load(file);XNamespace a="http://schemas.android.com/apk/res/android";
        var root=doc.Root;
        foreach(string p in new[]{"android.permission.INTERNET","android.permission.REQUEST_INSTALL_PACKAGES"}){
            if(!root.Elements("uses-permission").Any(x=>(string)x.Attribute(a+"name")==p))root.AddFirst(new XElement("uses-permission",new XAttribute(a+"name",p)));
        }
        var app=root.Element("application");
        string receiver="com.gridforge.update.GridforgeUpdate$InstallResult";
        if(!app.Elements("receiver").Any(x=>(string)x.Attribute(a+"name")==receiver))app.Add(new XElement("receiver",new XAttribute(a+"name",receiver),new XAttribute(a+"exported","false")));
        doc.Save(file);
    }
}
}
#endif
