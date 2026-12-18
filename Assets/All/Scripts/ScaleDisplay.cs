using UnityEngine;
using System.Collections.Generic;

public sealed class ScaleDisplay:MonoBehaviour
{
    public BoxCollider platform;
    public Transform visitor;
    readonly Collider[] hits=new Collider[32];
    readonly HashSet<Rigidbody> bodies=new HashSet<Rigidbody>();
    float next;
    string label;
    bool near;
    void Update(){
        near=visitor&&platform&&(visitor.position-transform.position).sqrMagnitude<72;
        if(!near||Time.time<next)return;
        next=Time.time+.2f;
        Bounds pad=platform.bounds;
        var half=pad.extents;
        half.y=.075f;
        var centre=pad.center;centre.y=pad.max.y+.065f;
        int count=Physics.OverlapBoxNonAlloc(centre,half,hits,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
        bodies.Clear();
        float kg=0;
        bool person=false;
        for(int i=0;i<count;i++){
            var hit=hits[i];
            if(hit==platform)continue;
            if(hit.transform.IsChildOf(visitor)){person=true;continue;}
            var rb=hit.attachedRigidbody;
            if(rb && bodies.Add(rb))kg+=rb.mass;
        }
        label=person?"На платформе человек":count==hits.Length?"Слишком много объектов":
            bodies.Count==0?"Платформа свободна":"Масса груза   "+kg.ToString("F0")+" кг";
    }
    void OnGUI(){
        if(near)GUI.Box(new Rect(16,164,420,28),"Весовая     "+label);
    }
}
