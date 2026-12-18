using UnityEngine;
public sealed class LoaderLinkage : MonoBehaviour
{
    Transform arm,bucket,player;
    float lift,tilt,orientation;
    bool raised,tipped;
    public void Setup(Transform visitor)
    {
        player=visitor;
        var src=GetComponentInChildren<MeshRenderer>();
        var model=Resources.Load<GameObject>("LoaderRig");
        if(!src||!model)return;
        var rig=Instantiate(model,transform,false);
        MeshRenderer scoop=null,boom=null;
        Bounds bounds=new Bounds();bool init=false;
        foreach(var r in rig.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterial=src.sharedMaterial;
            if(r.name=="Scoop")scoop=r;
            if(r.name=="Boom")boom=r;
            if(!init){bounds=r.bounds;init=true;}else bounds.Encapsulate(r.bounds);
        }
        if(!scoop||!boom){Destroy(rig);return;}
        rig.transform.localScale*=src.bounds.size.magnitude/bounds.size.magnitude;
        bounds=scoop.bounds;
        foreach(var r in rig.GetComponentsInChildren<MeshRenderer>())bounds.Encapsulate(r.bounds);
        rig.transform.position+=src.bounds.center-bounds.center;
        orientation=Mathf.Sign(transform.InverseTransformDirection(scoop.bounds.center-src.bounds.center).x);
        var centre=src.bounds.center;
        arm=Pivot("Ось стрелы",transform,centre+transform.right*orientation*.34f+Vector3.up*.23f);
        bucket=Pivot("Шарнир ковша",arm,centre+transform.right*orientation*1.94f-Vector3.up*.84f);
        boom.transform.SetParent(arm,true);
        scoop.transform.SetParent(bucket,true);
        src.enabled=false;
        foreach(var c in GetComponents<BoxCollider>()){
            var s=c.size;s.x*=.79f;c.size=s;
            c.center-=Vector3.right*orientation*.1f*s.x;
        }
        bucket.gameObject.AddComponent<BoxCollider>().size=new Vector3(.88f,.65f,2.1f);
    }
    Transform Pivot(string n,Transform p,Vector3 pos){
        var t=new GameObject(n).transform;t.SetParent(p,false);t.position=pos;return t;
    }
    bool Near()=>arm&&player&&(player.position-transform.position).sqrMagnitude<36;
    void Update(){
        if(!arm)return;
        if(Near()){
            if(Input.GetKeyDown(KeyCode.F))raised=!raised;
            if(Input.GetKeyDown(KeyCode.G))tipped=!tipped;
        }
        lift=Mathf.MoveTowards(lift,raised?39:0,Time.deltaTime*22);
        tilt=Mathf.MoveTowards(tilt,tipped?Mathf.Min(48,lift*1.35f):0,Time.deltaTime*55);
        arm.localRotation=Quaternion.Euler(0,0,orientation*lift);
        bucket.localRotation=Quaternion.Euler(0,0,-orientation*(lift+tilt));
    }
    void OnGUI(){if(Near())GUI.Label(new Rect(16,146,610,26),"Погрузчик     F  поднять / опустить стрелу      G  наклон ковша");}
}
