using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
namespace Gridforge.Core {
// Data only. The file cannot nominate a CLR type or instantiate arbitrary objects.
[Serializable] public sealed class CheckpointNode {
    public bool isNull;
    public string name,value;
    public int[] shape;
    public CheckpointNode[] children;
}
[Serializable] public class CheckpointHeader {
    public int schema=1,team,year,round,venue,laps,completed,camera,focus;
    public bool careerMode,weather,activeSession,hasRace,hasFormation;
    public long seed;
    public float lights=-1,release;
    public string venueKey,rosterKey,configuration;
}
[Serializable] public sealed class SessionCheckpoint : CheckpointHeader {
    public CheckpointNode weekend,flow,race,formation;
}
// Flat wire format avoids recursive fields in Unity's serializer.
[Serializable] public sealed class CheckpointRecord {
    public bool isNull;public string name,value;public int[] shape,children;
}
[Serializable] public sealed class CheckpointWire {
    public CheckpointHeader header;
    public CheckpointRecord[] nodes;
    public int weekend,flow,race,formation;
    static CheckpointHeader Header(CheckpointHeader from,CheckpointHeader to){foreach(var f in typeof(CheckpointHeader).GetFields())f.SetValue(to,f.GetValue(from));return to;}
    public static CheckpointWire Pack(SessionCheckpoint source){
        var list=new List<CheckpointRecord>();
        int Add(CheckpointNode n){if(n==null)return -1;int id=list.Count;var item=new CheckpointRecord{isNull=n.isNull,name=n.name,value=n.value,shape=n.shape};list.Add(item);if(n.children!=null)item.children=n.children.Select(Add).ToArray();return id;}
        var wire=new CheckpointWire{header=Header(source,new CheckpointHeader()),weekend=Add(source.weekend),flow=Add(source.flow),race=Add(source.race),formation=Add(source.formation)};wire.nodes=list.ToArray();return wire;
    }
    public SessionCheckpoint Unpack(){
        if(header==null||header.schema!=1||nodes==null||nodes.Length>200000)throw new ArgumentException("Unsupported checkpoint wire format");
        var visited=new HashSet<int>();
        CheckpointNode Read(int id,int depth){
            if(id==-1)return null;
            if(id<0||id>=nodes.Length||depth>12||!visited.Add(id)||nodes[id]==null)throw new ArgumentException("Invalid checkpoint node reference");
            var n=nodes[id];return new CheckpointNode{isNull=n.isNull,name=n.name,value=n.value,shape=n.shape,children=n.children?.Select(i=>Read(i,depth+1)).ToArray()};
        }
        var result=(SessionCheckpoint)Header(header,new SessionCheckpoint());result.weekend=Read(weekend,0);result.flow=Read(flow,0);result.race=Read(race,0);result.formation=Read(formation,0);
        if(visited.Count!=nodes.Length)throw new ArgumentException("Unused checkpoint nodes");return result;
    }
}
/// <summary>Copy explicit allowed simulation objects into a data-only tree.
/// Constructors recreate immutable context; readonly fields are checked or copied
/// in place. Unknown/missing fields fail closed rather than partially restoring.</summary>
public static class CheckpointState {
    static readonly HashSet<Type> Allowed=new HashSet<Type>{typeof(Weekend),typeof(Weekend.Driver),typeof(WeekendFlow),typeof(WeekendFlow.Session),typeof(WeekendFlow.Car),typeof(RaceSim),typeof(RaceSim.Car),typeof(RaceControl),typeof(SafetyCarProcedure),typeof(RedFlagProcedure),typeof(RaceDynamics),typeof(TransponderClock),typeof(FormationLap),typeof(JavaRandom)};
    static readonly Dictionary<Type,FieldInfo[]> Fields=new Dictionary<Type,FieldInfo[]>();
    static bool Scalar(Type t)=>t==typeof(string)||t==typeof(bool)||t==typeof(int)||t==typeof(long)||t==typeof(float)||t==typeof(double)||t.IsEnum;
    static bool Supported(Type t)=>Scalar(t)||Allowed.Contains(t)||(t.IsArray&&Supported(t.GetElementType()))||t==typeof(List<RaceControl.Event>);
    static FieldInfo[] Members(Type t){
        if(!Allowed.Contains(t))throw new ArgumentException("Unsupported checkpoint object");
        if(Fields.TryGetValue(t,out var fields))return fields;
        return Fields[t]=t.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)
            .Where(f=>Supported(f.FieldType)&&f.Name!="<Active>k__BackingField"&&f.Name!="weekend"&&f.Name!="race")
            .OrderBy(f=>f.Name,StringComparer.Ordinal).ToArray();
    }
    static string Text(object v,Type t)=>t==typeof(float)?((float)v).ToString("R",CultureInfo.InvariantCulture):t==typeof(double)?((double)v).ToString("R",CultureInfo.InvariantCulture):t.IsEnum?Convert.ToInt32(v).ToString(CultureInfo.InvariantCulture):Convert.ToString(v,CultureInfo.InvariantCulture);
    public static CheckpointNode Capture(object value)=>CaptureValue(value,value.GetType(),0);
    static CheckpointNode CaptureValue(object v,Type t,int depth){
        if(depth>12)throw new ArgumentException("Checkpoint too deep");
        var n=new CheckpointNode();if(v==null){n.isNull=true;return n;}
        if(Scalar(t)){n.value=Text(v,t);return n;}
        if(t.IsArray){var a=(Array)v;n.shape=Enumerable.Range(0,a.Rank).Select(a.GetLength).ToArray();n.children=new CheckpointNode[a.Length];int k=0;foreach(var x in a)n.children[k++]=CaptureValue(x,t.GetElementType(),depth+1);return n;}
        if(t==typeof(List<RaceControl.Event>)){
            n.children=((List<RaceControl.Event>)v).Select(e=>new CheckpointNode{children=new[]{new CheckpointNode{value=Text(e.time,typeof(float))},new CheckpointNode{value=e.lap.ToString(CultureInfo.InvariantCulture)},new CheckpointNode{value=e.car.ToString(CultureInfo.InvariantCulture)},new CheckpointNode{value=e.type},new CheckpointNode{value=e.text}}}).ToArray();return n;
        }
        n.children=Members(t).Select(f=>{var child=CaptureValue(f.GetValue(v),f.FieldType,depth+1);child.name=f.Name;return child;}).ToArray();return n;
    }
    public static void Restore(object target,CheckpointNode node){int budget=200000;RestoreValue(target,target.GetType(),node,0,ref budget);}
    static object RestoreValue(object target,Type t,CheckpointNode n,int depth,ref int budget){
        if(n==null||depth>12||--budget<0)throw new ArgumentException("Invalid checkpoint tree");
        if(n.isNull&&!t.IsValueType)return null;
        if(Scalar(t))return t.IsEnum?Enum.ToObject(t,int.Parse(n.value,CultureInfo.InvariantCulture)):Convert.ChangeType(n.value,t,CultureInfo.InvariantCulture);
        if(t.IsArray){
            if(n.shape==null||n.shape.Length!=t.GetArrayRank()||n.shape.Any(x=>x<0||x>20000)||n.children==null)throw new ArgumentException("Invalid checkpoint array");
            long length=1;foreach(int size in n.shape)length*=size;
            if(length!=n.children.Length||length>100000)throw new ArgumentException("Checkpoint array bound");
            var a=target as Array;
            if(a==null)a=Array.CreateInstance(t.GetElementType(),n.shape);
            if(a.Rank!=n.shape.Length||Enumerable.Range(0,a.Rank).Any(i=>a.GetLength(i)!=n.shape[i]))throw new ArgumentException("Checkpoint array shape changed");
            var at=new int[a.Rank];
            for(int k=0;k<a.Length;k++){int x=k;for(int j=at.Length-1;j>=0;j--){at[j]=x%n.shape[j];x/=n.shape[j];}a.SetValue(RestoreValue(a.GetValue(at),t.GetElementType(),n.children[k],depth+1,ref budget),at);}return a;
        }
        if(t==typeof(List<RaceControl.Event>)){
            if(n.children==null||n.children.Length>160)throw new ArgumentException("Checkpoint event bound");
            var events=(List<RaceControl.Event>)target;events.Clear();
            foreach(var e in n.children){if(e.children==null||e.children.Length!=5)throw new ArgumentException("Invalid event");var c=e.children;events.Add(new RaceControl.Event(float.Parse(c[0].value,CultureInfo.InvariantCulture),int.Parse(c[1].value,CultureInfo.InvariantCulture),int.Parse(c[2].value,CultureInfo.InvariantCulture),c[3].value,c[4].value));}return events;
        }
        if(target==null)throw new ArgumentException("Checkpoint object context missing");
        var fields=Members(t);if(n.children==null||fields.Length!=n.children.Length)throw new ArgumentException("Checkpoint schema changed");
        for(int i=0;i<fields.Length;i++){
            var f=fields[i];if(n.children[i].name!=f.Name)throw new ArgumentException("Checkpoint field changed");
            var before=f.GetValue(target);var restored=RestoreValue(before,f.FieldType,n.children[i],depth+1,ref budget);
            if(f.IsInitOnly){if(!Equals(before,restored))throw new ArgumentException("Checkpoint context mismatch: "+f.Name);}
            else f.SetValue(target,restored);
        }
        return target;
    }
}
}
