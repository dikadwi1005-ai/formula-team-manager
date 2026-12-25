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
        string[] permissions={
            "android.permission.INTERNET",
            "android.permission.REQUEST_INSTALL_PACKAGES",
            "android.permission.POST_NOTIFICATIONS",
            "android.permission.FOREGROUND_SERVICE",
            "android.permission.FOREGROUND_SERVICE_DATA_SYNC"
        };
        foreach(string p in permissions){
            if(!root.Elements("uses-permission").Any(x=>(string)x.Attribute(a+"name")==p))
                root.AddFirst(new XElement("uses-permission",new XAttribute(a+"name",p)));
        }
        var app=root.Element("application");
        string[] receivers={
            "com.gridforge.update.GridforgeUpdate$InstallResult",
            "com.gridforge.update.GridforgeUpdate$ReminderReceiver"
        };
        foreach(string receiver in receivers){
            if(!app.Elements("receiver").Any(x=>(string)x.Attribute(a+"name")==receiver))
                app.Add(new XElement("receiver",new XAttribute(a+"name",receiver),new XAttribute(a+"exported","false")));
        }
        string service="com.gridforge.update.GridforgeUpdate$DownloadService";
        if(!app.Elements("service").Any(x=>(string)x.Attribute(a+"name")==service)){
            app.Add(new XElement("service",
                new XAttribute(a+"name",service),
                new XAttribute(a+"exported","false"),
                new XAttribute(a+"foregroundServiceType","dataSync")));
        }
        string provider="com.gridforge.update.GridforgeUpdate$ApkProvider";
        if(!app.Elements("provider").Any(x=>(string)x.Attribute(a+"name")==provider)){
            app.Add(new XElement("provider",
                new XAttribute(a+"name",provider),
                new XAttribute(a+"authorities","com.gridforge.pitwall.unity.apkprovider"),
                new XAttribute(a+"exported","false"),
                new XAttribute(a+"grantUriPermissions","true")));
        }
        doc.Save(file);
    }
}
}
#endif
