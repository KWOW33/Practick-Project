using UnityEngine;

public static class SiteLod
{
    public static void Add(string name,string resource){
        var root=GameObject.Find(name);
        if(!root)return;
        var high=root.GetComponentInChildren<MeshRenderer>();
        var asset=Resources.Load<GameObject>(resource+"Far");
        if(!asset||!high||root.GetComponent<LODGroup>())return;
        var proxy=Object.Instantiate(asset,root.transform,false);
        var low=proxy.GetComponentInChildren<MeshRenderer>();
        if(!low||low.bounds.size.sqrMagnitude<.000001f){Object.Destroy(proxy);return;}
        proxy.transform.localScale*=high.bounds.size.magnitude/low.bounds.size.magnitude;
        proxy.transform.position+=high.bounds.center-low.bounds.center;
        if((high.bounds.size-low.bounds.size).magnitude>.09f*high.bounds.size.magnitude){
            Object.Destroy(proxy);return;
        }
        low.sharedMaterials=high.sharedMaterials;
        var group=root.AddComponent<LODGroup>();
        group.SetLODs(new[]{new LOD(.34f,new Renderer[]{high}),new LOD(.006f,new Renderer[]{low})});
        group.RecalculateBounds();
    }
}
