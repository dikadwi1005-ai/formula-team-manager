using System;
using System.IO;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
public static class SaveFile {
 static string PathFor(string id)=>Path.Combine(Application.persistentDataPath,"career-"+id+".json");
 public static bool HasCareer(TeamIdentity t)=>t!=null&&File.Exists(PathFor(t.id));
 public static void Save(Career c){c.validate();var path=PathFor(c.roster.sourceTeam(c.team).id);var tmp=path+".new";string data=JsonUtility.ToJson(CareerSnapshot.From(c),true);File.WriteAllText(tmp,data);if(File.Exists(path)){File.Copy(path,path+".bak",true);File.Replace(tmp,path,null);}else File.Move(tmp,path);}
 public static Career Load(SeasonRoster r,int rounds){var path=PathFor(r.sourceTeam(r.selectedSource).id);if(!File.Exists(path))return new Career(r,rounds);return JsonUtility.FromJson<CareerSnapshot>(File.ReadAllText(path)).Restore(r,rounds);}
 public static void SaveCustom(TeamIdentity t){string p=Path.Combine(Application.persistentDataPath,"custom-team.json");if(File.Exists(p))throw new InvalidOperationException("Team already created");File.WriteAllText(p,JsonUtility.ToJson(t,true));}
 public static TeamIdentity ReadCustom(){string p=Path.Combine(Application.persistentDataPath,"custom-team.json");return File.Exists(p)?JsonUtility.FromJson<TeamIdentity>(File.ReadAllText(p)):null;}
}
}
