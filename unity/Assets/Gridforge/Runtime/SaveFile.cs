using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
public static class SaveFile {
 static string PathFor(string id)=>Path.Combine(Application.persistentDataPath,"career-"+id+".json");
 static readonly HashSet<string> recovered=new HashSet<string>();
 public static bool RecoveredBackup {get;private set;}
 public static bool HasCareer(TeamIdentity t)=>t!=null&&(File.Exists(PathFor(t.id))||File.Exists(PathFor(t.id)+".bak"));
 public static void Save(Career c){
    c.validate();var path=PathFor(c.roster.sourceTeam(c.team).id);var tmp=path+".new";
    byte[] data=Encoding.UTF8.GetBytes(JsonUtility.ToJson(CareerSnapshot.From(c),true));
    using(var file=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){file.Write(data,0,data.Length);file.Flush(true);}
    if(File.Exists(path)){
        // A corrupt primary must never replace the known-good recovery copy.
        if(!recovered.Contains(path))File.Copy(path,path+".bak",true);
        File.Replace(tmp,path,null);
    }else File.Move(tmp,path);
    recovered.Remove(path);
 }
 static Career Read(string path,SeasonRoster r,int rounds){
    if(new FileInfo(path).Length>4*1024*1024)throw new InvalidDataException("Career save too large");
    var snapshot=JsonUtility.FromJson<CareerSnapshot>(File.ReadAllText(path));
    if(snapshot==null)throw new InvalidDataException("Empty career save");
    return snapshot.Restore(r,rounds);
 }
 public static Career Load(SeasonRoster r,int rounds){
    var path=PathFor(r.sourceTeam(r.selectedSource).id);RecoveredBackup=false;
    if(!File.Exists(path)&&!File.Exists(path+".bak"))return new Career(r,rounds);
    try{var career=Read(path,r,rounds);recovered.Remove(path);return career;}
    catch(Exception ex) when(ex is IOException||ex is ArgumentException||ex is UnauthorizedAccessException){
        if(!File.Exists(path+".bak"))throw;
        var career=Read(path+".bak",r,rounds);recovered.Add(path);RecoveredBackup=true;return career;
    }
 }
 public static void SaveCustom(TeamIdentity t){string p=Path.Combine(Application.persistentDataPath,"custom-team.json");if(File.Exists(p))throw new InvalidOperationException("Team already created");File.WriteAllText(p,JsonUtility.ToJson(t,true));}
 public static TeamIdentity ReadCustom(){string p=Path.Combine(Application.persistentDataPath,"custom-team.json");return File.Exists(p)?JsonUtility.FromJson<TeamIdentity>(File.ReadAllText(p)):null;}
}
}
