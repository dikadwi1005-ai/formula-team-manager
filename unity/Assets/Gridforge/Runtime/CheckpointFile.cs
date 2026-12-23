using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
public static class CheckpointFile {
    [Serializable] sealed class Envelope {public string sha256,payload;}
    static Task writer;static readonly object Gate=new object();static string failure,recoveredPath;
    public static bool Busy=>writer!=null&&!writer.IsCompleted;
    public static string Failure {get{lock(Gate)return failure;}}
    static string PathFor(int team)=>Path.Combine(Application.persistentDataPath,"weekend-"+team+".json.gz");
    public static string Digest(string text){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","");}
    public static bool Exists(int team)=>!File.Exists(PathFor(team)+".closed")&&(File.Exists(PathFor(team))||File.Exists(PathFor(team)+".bak"));
    public static void Complete(int team){File.WriteAllText(PathFor(team)+".closed","Completed");}
    public static void Open(int team){string marker=PathFor(team)+".closed";if(File.Exists(marker))File.Delete(marker);}
    public static bool Save(SessionCheckpoint snapshot){
        if(Busy)return false;
        string path=PathFor(snapshot.team);bool recovered;lock(Gate){failure=null;recovered=recoveredPath==path;}
        // The tree is detached from live simulation before it reaches this worker.
        writer=Task.Run(()=>{try{
            string payload=JsonUtility.ToJson(CheckpointWire.Pack(snapshot)),json=JsonUtility.ToJson(new Envelope{payload=payload,sha256=Digest(payload)});
            byte[] bytes=Encoding.UTF8.GetBytes(json);if(bytes.Length>24*1024*1024)throw new IOException("Weekend checkpoint exceeds size limit");
            string tmp=path+".new";
            using(var file=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){
                using(var zip=new GZipStream(file,System.IO.Compression.CompressionLevel.Fastest,true))zip.Write(bytes,0,bytes.Length);
                file.Flush(true);
            }
            if(File.Exists(path))File.Replace(tmp,path,recovered?null:path+".bak");else File.Move(tmp,path);
            lock(Gate){if(recoveredPath==path)recoveredPath=null;}
        }catch(Exception e){lock(Gate)failure=e.Message;}});return true;
    }
    static SessionCheckpoint Read(string path){
        if(new FileInfo(path).Length>8*1024*1024)throw new IOException("Weekend file too large");
        using(var file=File.OpenRead(path))using(var zip=new GZipStream(file,CompressionMode.Decompress))using(var data=new MemoryStream()){
            var buffer=new byte[65536];int n;
            while((n=zip.Read(buffer,0,buffer.Length))>0){if(data.Length+n>24*1024*1024)throw new IOException("Weekend data too large");data.Write(buffer,0,n);}
            var envelope=JsonUtility.FromJson<Envelope>(Encoding.UTF8.GetString(data.ToArray()));
            if(envelope==null||envelope.payload==null||Digest(envelope.payload)!=envelope.sha256)throw new IOException("Weekend checksum mismatch");
            var snapshot=JsonUtility.FromJson<CheckpointWire>(envelope.payload)?.Unpack();
            if(snapshot==null||snapshot.schema!=1)throw new IOException("Unsupported weekend checkpoint");return snapshot;
        }
    }
    public static SessionCheckpoint Load(int team){
        var path=PathFor(team);try{return Read(path);}catch(Exception e) when(e is IOException||e is ArgumentException){
            if(!File.Exists(path+".bak"))throw;var snapshot=Read(path+".bak");lock(Gate)recoveredPath=path;return snapshot;
        }
    }
}
}
