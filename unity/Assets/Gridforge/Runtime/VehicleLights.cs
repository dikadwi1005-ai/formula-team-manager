using System;
using System.Collections.Generic;
using UnityEngine;
namespace Gridforge.UnityApp {
public sealed class VehicleLights {
    struct Slot {public Renderer renderer;public int slot;public bool amber;}
    readonly List<Slot> slots=new List<Slot>();readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
    static Material material;float previousRear=-1,previousAmber=-1;
    public int Count=>slots.Count;
    public VehicleLights(Transform root){
        if(!material){material=Resources.Load<Material>("Gridforge/SafetyLens");if(!material)throw new InvalidOperationException("Safety lens material missing");}
        foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
            var m=r.sharedMaterials;bool changed=false;
            for(int i=0;i<m.Length;i++){if(!m[i])continue;string n=m[i].name;
                bool amber=n.IndexOf("light_amber",StringComparison.OrdinalIgnoreCase)>=0;
                if(!amber&&n.IndexOf("light_red",StringComparison.OrdinalIgnoreCase)<0)continue;
                slots.Add(new Slot{renderer=r,slot=i,amber=amber});m[i]=material;changed=true;
            }
            if(changed)r.sharedMaterials=m;
        }
        if(slots.Count<2)throw new InvalidOperationException("Both rear and lateral safety lens submeshes are required");
        Set(0,0);
    }
    public void Set(float rear,float amber){
        if(Mathf.Abs(previousRear-rear)<.01f&&Mathf.Abs(previousAmber-amber)<.01f)return;
        previousRear=rear;previousAmber=amber;
        foreach(var s in slots){block.Clear();block.SetColor("_Color",s.amber?new Color(1,.43f,.035f):new Color(1,.025f,.035f));block.SetFloat("_Level",s.amber?amber:rear);s.renderer.SetPropertyBlock(block,s.slot);}
    }
}
}
