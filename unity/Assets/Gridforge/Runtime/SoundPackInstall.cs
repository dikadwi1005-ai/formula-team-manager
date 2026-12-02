using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
    // The user-supplied pack is installed as data, outside Git and the APK.
    // Verify every expected sample before swapping directories; keep the old pack on failure.
    public static class SoundPackInstall {
        public const string CatalogResource="Gridforge/soundpack-2026";
        public static string Root=>Path.Combine(Application.persistentDataPath,"gridforge-sounds-v1");
        public static string Inbox=>Path.Combine(Application.persistentDataPath,"soundpack-inbox.zip");
        public static string PickerStatus=>Path.Combine(Application.persistentDataPath,"soundpack-picker.txt");
        public static bool Ready=>File.Exists(Path.Combine(Root,"complete.v1"));
        public static SoundPackCatalog Catalog(){
            var asset=Resources.Load<TextAsset>(CatalogResource);
            if(!asset)throw new InvalidOperationException("Sound pack index missing");
            var catalog=JsonUtility.FromJson<SoundPackCatalog>(asset.text);catalog.Validate();return catalog;
        }
        public static Task Install(string zip) {
            string target=Root;var catalog=Catalog();
            return Task.Run(()=>Extract(zip,target,catalog));
        }
        static void Extract(string zip,string target,SoundPackCatalog catalog){
            string stage=target+".pending",backup=target+".previous";
            if(Directory.Exists(stage))Directory.Delete(stage,true);
            Directory.CreateDirectory(stage);
            try {
                using(var input=File.OpenRead(zip))
                using(var archive=new ZipArchive(input,ZipArchiveMode.Read))
                using(var sha=SHA256.Create()){
                    var expected=archive.Entries.ToLookup(e=>e.FullName,StringComparer.Ordinal);
                    foreach(var item in catalog.samples){
                        var match=expected[item.path].ToArray();
                        if(match.Length!=1||match[0].Length!=item.bytes)throw new InvalidDataException("Missing or wrong sample: "+item.path);
                        string path=Path.Combine(stage,item.path);Directory.CreateDirectory(Path.GetDirectoryName(path));
                        using(var source=match[0].Open())using(var dest=File.Create(path))source.CopyTo(dest);
                        using(var check=File.OpenRead(path)){
                            string digest=BitConverter.ToString(sha.ComputeHash(check)).Replace("-","").ToLowerInvariant();
                            if(!string.Equals(digest,item.sha256,StringComparison.Ordinal))throw new InvalidDataException("Sample checksum mismatch: "+item.path);
                        }
                    }
                }
                File.WriteAllText(Path.Combine(stage,"complete.v1"),catalog.samples.Length.ToString());
                if(Directory.Exists(backup))Directory.Delete(backup,true);
                if(Directory.Exists(target))Directory.Move(target,backup);
                try{Directory.Move(stage,target);}catch{if(Directory.Exists(backup)&&!Directory.Exists(target))Directory.Move(backup,target);throw;}
                if(Directory.Exists(backup))Directory.Delete(backup,true);
            }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
        }
    }
}
