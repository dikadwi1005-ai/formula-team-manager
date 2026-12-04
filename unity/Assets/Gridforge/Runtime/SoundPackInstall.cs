using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
    public static class SoundPackInstall {
        public const string CatalogResource="Gridforge/soundpack-mobile";
        public static string Root=>Path.Combine(Application.persistentDataPath,"gridforge-sounds-v2");
        public static string LegacyRoot=>Path.Combine(Application.persistentDataPath,"gridforge-sounds-v1");
        public static string Inbox=>Path.Combine(Application.persistentDataPath,"soundpack-inbox.zip");
        public static string PickerStatus=>Path.Combine(Application.persistentDataPath,"soundpack-picker.txt");
        public static bool Ready {
            get {
                if(Interlocked.CompareExchange(ref installing,1,0)!=0)return false;
                try{
                    string target=Root,backup=target+".previous";
                    // Recover if the process stopped between the two directory moves.
                    if(!Directory.Exists(target)&&File.Exists(Path.Combine(backup,"complete.v2")))Directory.Move(backup,target);
                    return File.Exists(Path.Combine(target,"complete.v2"));
                }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
                finally{Volatile.Write(ref installing,0);}
            }
        }
        public static bool LegacyReady=>File.Exists(Path.Combine(LegacyRoot,"complete.v1"));
        static MobileSoundCatalog cached;
        static int installed,installing;
        public static int InstalledCount=>Volatile.Read(ref installed);
        public static MobileSoundCatalog Catalog(){
            if(cached!=null)return cached;
            var asset=Resources.Load<TextAsset>(CatalogResource);
            if(!asset)throw new InvalidOperationException("Mobile sound index missing");
            var catalog=JsonUtility.FromJson<MobileSoundCatalog>(asset.text);catalog.Validate();return cached=catalog;
        }
        public static SoundPackCatalog OriginalCatalog(){
            var asset=Resources.Load<TextAsset>("Gridforge/soundpack-2026");
            if(!asset)throw new InvalidOperationException("Original sound inventory missing");
            var catalog=JsonUtility.FromJson<SoundPackCatalog>(asset.text);catalog.Validate();return catalog;
        }
        public static Task Install(string zip){
            string target=Root;var catalog=Catalog();
            if(Interlocked.CompareExchange(ref installing,1,0)!=0)throw new InvalidOperationException("Sound pack import already running");
            try{
                Volatile.Write(ref installed,0);
                return Task.Run(()=>{try{Extract(zip,target,catalog);}finally{Volatile.Write(ref installing,0);}});
            }catch{Volatile.Write(ref installing,0);throw;}
        }
        static void Extract(string zip,string target,MobileSoundCatalog catalog){
            string stage=target+".pending",backup=target+".previous";
            if(Directory.Exists(stage))Directory.Delete(stage,true);
            Directory.CreateDirectory(stage);
            var buffer=new byte[65536];
            try{
                if(new FileInfo(zip).Length>8*1024*1024)throw new InvalidDataException("Mobile sound archive exceeds 8 MiB");
                using(var input=File.OpenRead(zip))
                using(var archive=new ZipArchive(input,ZipArchiveMode.Read))
                using(var sha=SHA256.Create()){
                    if(archive.Entries.Count!=catalog.samples.Length)throw new InvalidDataException("Unexpected mobile archive entries");
                    var expected=archive.Entries.ToLookup(e=>e.FullName,StringComparer.Ordinal);
                    foreach(var item in catalog.samples){
                        var match=expected[item.path].ToArray();
                        if(match.Length!=1||match[0].Length!=item.bytes)throw new InvalidDataException("Choose GRIDFORGE-Mobile-Sound-Pack-v2.zip (missing "+item.path+")");
                        string path=Path.Combine(stage,item.path);Directory.CreateDirectory(Path.GetDirectoryName(path));
                        sha.Initialize();
                        using(var source=match[0].Open())using(var dest=File.Create(path)){
                            int read,total=0;
                            while((read=source.Read(buffer,0,buffer.Length))>0){
                                total+=read;if(total>item.bytes)throw new InvalidDataException("Oversized recording");
                                dest.Write(buffer,0,read);sha.TransformBlock(buffer,0,read,buffer,0);
                            }
                            if(total!=item.bytes)throw new InvalidDataException("Truncated recording");
                        }
                        sha.TransformFinalBlock(Array.Empty<byte>(),0,0);
                        string digest=BitConverter.ToString(sha.Hash).Replace("-","").ToLowerInvariant();
                        if(!string.Equals(digest,item.sha256,StringComparison.Ordinal))throw new InvalidDataException("Recording checksum mismatch: "+item.path);
                        Interlocked.Increment(ref installed);
                    }
                }
                File.WriteAllText(Path.Combine(stage,"complete.v2"),catalog.samples.Length.ToString());
                // Recover a previous interrupted directory swap before replacing it.
                if(!Directory.Exists(target)&&Directory.Exists(backup))Directory.Move(backup,target);
                if(Directory.Exists(backup))Directory.Delete(backup,true);
                if(Directory.Exists(target))Directory.Move(target,backup);
                try{Directory.Move(stage,target);}catch{if(Directory.Exists(backup)&&!Directory.Exists(target))Directory.Move(backup,target);throw;}
                if(Directory.Exists(backup))Directory.Delete(backup,true);
            }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
        }
    }
}
