using System;
using System.Collections;

namespace Gridforge.Core {
/// <summary>Drives staged startup and captures errors before a pending race can become live.</summary>
public sealed class RaceLoadGate : IDisposable {
    readonly IEnumerator steps;
    bool disposed;
    public bool Ready { get; private set; }
    public Exception Error { get; private set; }
    public bool Finished { get; private set; }
    public object Current { get; private set; }
    public RaceLoadGate(IEnumerator steps){this.steps=steps??throw new ArgumentNullException(nameof(steps));}
    public bool Advance(){
        if(Finished||disposed)return false;
        try{
            if(steps.MoveNext()){Current=steps.Current;return true;}
            Ready=true;
        }catch(Exception e){Error=e;}
        Finished=true;Current=null;return false;
    }
    public void Dispose(){
        if(disposed)return;disposed=true;
        if(steps is IDisposable d)d.Dispose();
    }
}
}
