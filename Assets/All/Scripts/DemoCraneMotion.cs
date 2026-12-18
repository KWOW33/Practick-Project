using UnityEngine;

public sealed class DemoCraneMotion : MonoBehaviour
{
    public Transform rotatingJib;
    public float degreesPerSecond=1.7f;
    Transform trolley,hook,visitor;
    readonly Transform[] lines=new Transform[2];
    Vector3 pivot,direction;
    float distance=10,drop=14;
    bool automatic=true;
    Transform cargo,sling,ring;
    Vector3 pickup,ringOffset;
    float homeDistance,homeDrop,travelDrop;
    enum Step { Manual, Align, Lower, Hoist, Transfer, Hold, Return, Land, Clear }
    Step step;
    bool rigged;
    public bool CanCycle=>cargo&&sling&&ring&&rotatingJib;
    public bool InCycle=>step!=Step.Manual;
    public void StartCycle(){
        if(!CanCycle||InCycle)return;
        pickup=cargo.position;
        var to=Vector3.ProjectOnPlane(pickup-pivot,Vector3.up);
        if(to.magnitude<2||to.magnitude>22)return;
        homeDistance=to.magnitude;

        homeDrop=pivot.y-pickup.y-3.05f;
        if(homeDrop<6)return;
        travelDrop=homeDrop-5;
        automatic=false;step=Step.Align;
    }
    void Turn(float degrees){
        rotatingJib.RotateAround(pivot,Vector3.up,degrees);
        direction=(Quaternion.AngleAxis(degrees,Vector3.up)*direction).normalized;
    }
    bool Winch(float value){
        drop=Mathf.MoveTowards(drop,value,Time.deltaTime*4);
        return Mathf.Approximately(drop,value);
    }
    bool Slew(float angle,float radius){
        float delta=Vector3.SignedAngle(direction,Quaternion.AngleAxis(angle,Vector3.up)*Vector3.ProjectOnPlane(pickup-pivot,Vector3.up),Vector3.up);
        Turn(Mathf.Clamp(delta,-22*Time.deltaTime,22*Time.deltaTime));
        distance=Mathf.MoveTowards(distance,radius,Time.deltaTime*3);
        return Mathf.Abs(delta)<.04f&&Mathf.Approximately(distance,radius);
    }
    float until;
    void Cycle(){
        switch(step){
            case Step.Align: if(Winch(Mathf.Min(drop,travelDrop))&&Slew(0,homeDistance))step=Step.Lower;break;
            case Step.Lower: if(Winch(homeDrop)){rigged=true;step=Step.Hoist;}break;
            case Step.Hoist: if(Winch(travelDrop))step=Step.Transfer;break;
            case Step.Transfer: if(Slew(24,Mathf.Min(20,homeDistance+2))){until=Time.time+2;step=Step.Hold;}break;
            case Step.Hold: if(Time.time>=until)step=Step.Return;break;
            case Step.Return: if(Slew(0,homeDistance))step=Step.Land;break;
            case Step.Land: if(Winch(homeDrop)){rigged=false;cargo.position=pickup;step=Step.Clear;}break;
            case Step.Clear: if(Winch(Mathf.Min(14,travelDrop)))step=Step.Manual;break;
        }
    }
    bool Near=>visitor&&(visitor.position-transform.position).sqrMagnitude<144;
    void Start(){
        if(!rotatingJib)return;
        visitor=GameObject.Find("Player - walkthrough")?.transform;
        pivot=rotatingJib.position;
        var mesh=rotatingJib.GetComponentInChildren<Renderer>();
        if(mesh){
            direction=Vector3.ProjectOnPlane(mesh.bounds.center-pivot,Vector3.up).normalized;
            pivot.y=mesh.bounds.min.y-.18f;
        }else{
            direction=-transform.forward;
            pivot.y=transform.position.y+28.25f;
        }
        if(direction.sqrMagnitude<.9f)direction=-transform.forward;
        var col=GetComponent<BoxCollider>();
        if(col){
            var foot=transform.InverseTransformPoint(pivot);
            col.center=new Vector3(foot.x,1,foot.z);
        }
        cargo=GameObject.Find("Concrete placing bucket with lever gate")?.transform;
        sling=GameObject.Find("Four-leg wire rope lifting sling")?.transform;
        ring=GameObject.Find("Central lifting ring")?.transform;
        if(CanCycle){
            ringOffset=sling.position-ring.position;
            sling.position=cargo.position+Vector3.up*2.67f+ringOffset;
        }
        Color orange=new Color(.97f,.52f,.04f);
        trolley=SiteDirector.Detail(transform,"Грузовая тележка",PrimitiveType.Cube,Vector3.zero,new Vector3(1.12f,.38f,1.54f),orange);
        hook=SiteDirector.Detail(transform,"Крюковая обойма",PrimitiveType.Cube,Vector3.zero,new Vector3(.55f,.63f,.32f),orange);
        for(int i=0;i<2;i++)lines[i]=SiteDirector.Detail(transform,"Канат",PrimitiveType.Cylinder,Vector3.zero,Vector3.one,Color.black);
        for(int i=0;i<17;i++){
            float a=i*.29f;
            var piece=SiteDirector.Detail(hook,"Крюк",PrimitiveType.Cylinder,new Vector3(.32f*Mathf.Sin(a),-.8f+.3f*Mathf.Cos(a),0),new Vector3(.115f,.063f,.2f),Color.black);
            piece.localRotation=Quaternion.Euler(0,0,90-a*Mathf.Rad2Deg);
        }
    }
    float Axis(KeyCode negative,KeyCode positive)=>(Input.GetKey(positive)?1:0)-(Input.GetKey(negative)?1:0);
    void Update(){
        if(!rotatingJib||!trolley)return;
        float turn=0;
        if(Near && Input.GetKeyDown(KeyCode.Y))StartCycle();
        if(InCycle)Cycle();
        else if(Near){
            if(Input.GetKeyDown(KeyCode.K))automatic=!automatic;
            turn=Axis(KeyCode.J,KeyCode.L)*8;
            if(turn!=0)automatic=false;
            distance=Mathf.Clamp(distance+Axis(KeyCode.U,KeyCode.O)*Time.deltaTime*3,3,21);
            drop=Mathf.Clamp(drop+Axis(KeyCode.I,KeyCode.M)*Time.deltaTime*3,2,25);
        }
        float da=(automatic?degreesPerSecond:turn)*Time.deltaTime;
        if(da!=0)Turn(da);
        trolley.position=pivot+direction*distance;
        hook.position=trolley.position-Vector3.up*drop;
        if(rigged&&cargo)cargo.position=hook.position-Vector3.up*3.05f;
        if(CanCycle)sling.position=cargo.position+Vector3.up*2.67f+ringOffset;
        trolley.rotation=hook.rotation=Quaternion.LookRotation(direction);
        for(int i=0;i<2;i++){
            lines[i].position=(trolley.position+hook.position)*.5f+trolley.right*(i==0?-.18f:.18f);
            lines[i].localScale=new Vector3(.028f,drop*.5f,.028f);
        }
    }
    void OnGUI(){if(Near&&CanCycle)GUI.Label(new Rect(16,230,720,27),InCycle?"Кран • цикл переноса бункера":"Y   Поднять бункер, перенести и вернуть");if(Near)GUI.Label(new Rect(16,204,780,26),"Кран     J / L   поворот     K   автоповорот     U / O   тележка     I / M   крюк");}
}
