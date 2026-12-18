using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

[DefaultExecutionOrder(-80)]
public sealed class SiteDirector : MonoBehaviour
{
    public AudioClip office;
    public GameObject worker;
    static readonly Dictionary<Color,Material> palette=new Dictionary<Color,Material>();
    AudioSource inside,outside;
    float exterior;
    Transform cutter;
    DemoEffectToggle grinding;
    bool map;
    int index;
    readonly string[] zones={"КПП и весовая","Мойка колёс","КрАЗ • смеситель","Погрузчик","Арматурный цех","Склад","Захватка","Строповка","Инструменты","Прорабская","Лаборатория","Ремонт дороги"};
    readonly Vector3[] points={new(-5,0,-41),new(1.5f,0,-29),new(12.45f,0,-6.1f),new(-14,0,-1),new(-23,0,0),new(-27,0,-16),new(-33.7f,0,5.44f),new(-4,0,17),new(-11,0,12),new(23,0,26),new(40,0,28),new(25.5f,0,-13)};
    readonly Vector3[] stops={new(-5,0,-37),new(-2,0,-29),new(9.15f,0,-4.6f),new(-10,0,-3),new(-23,0,-3),new(-20,0,-16),new(-33.7f,0,.25f),new(-4,0,14),new(-11,0,10),new(23,0,29.6f),new(40,0,24),new(24,0,-16.9f)};
    public static Material Paint(Color c){
        if(!palette.TryGetValue(c,out var m)||!m){
            m=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=c,enableInstancing=true};
            palette[c]=m;
        }
        return m;
    }
    public static Transform Detail(Transform parent,string title,PrimitiveType shape,Vector3 p,Vector3 scale,Color color){
        var obj=GameObject.CreatePrimitive(shape);
        obj.name=title;SiteDetails.Finish(obj,shape);obj.transform.SetParent(parent,false);obj.transform.localPosition=p;
        obj.transform.localScale=scale;obj.GetComponent<Renderer>().sharedMaterial=Paint(color);
        var col=obj.GetComponent<Collider>();col.enabled=false;Destroy(col);
        return obj.transform;
    }
    void Awake(){
        SiteLod.Add("Прорабская","SiteOfficeCabin");
        SiteLod.Add("Монолитный каркас","ConcreteFrame");
        SiteLod.Add("Жилой корпус","ApartmentModule");
        SiteLod.Add("Склад под навесом","FormworkStorageYard");
        SiteLod.Add("Навес участка заготовки арматуры","FormworkStorageYard");
        SiteLod.Add("Асфальтоукладчик","AsphaltPaver");
        map=SceneManager.GetActiveScene().name=="CompetitionDemo";
        var deck=GameObject.Find("Truck platform scale");
        if(deck&&deck.TryGetComponent<BoxCollider>(out var sensor)){
            var panel=deck.AddComponent<ScaleDisplay>();
            panel.platform=sensor;panel.visitor=transform;
        }
        var loader=GameObject.Find("Погрузчик");
        if(loader)loader.AddComponent<LoaderLinkage>().Setup(transform);
        var officeRoot=GameObject.Find("Camp_SiteOfficeFurniture");
        if(officeRoot&&office){
            inside=officeRoot.AddComponent<AudioSource>();inside.clip=office;inside.loop=true;inside.volume=0;inside.Play();
            outside=GameObject.Find("Site ambience - loop")?.GetComponent<AudioSource>();
            if(outside)exterior=outside.volume;
        }
        var bender=GameObject.Find("Hydraulic rebar bending machine");
        if(bender){
            var handle=bender.transform.Find("Operating lever");
            if(handle){
                var action=bender.AddComponent<DemoSiteAction>();action.movingPart=handle;
                action.localRotation=Vector3.forward*45;action.toggle=true;
            }
        }
        var chair=GameObject.Find("Horizontal rebar chair");
        var star=GameObject.Find("Rebar star spacer d12-16mm");
        if(chair&&star){
            var clip=star.GetComponent<AudioSource>();
            if(clip){var a=chair.AddComponent<AudioSource>();a.clip=clip.clip;a.spatialBlend=1;a.playOnAwake=false;}
        }
        var smith=GameObject.Find("03_Арматурщик");
        if(smith){smith.transform.SetParent(null,true);smith.transform.SetPositionAndRotation(new Vector3(-21.2f,0,1.04f),Quaternion.Euler(0,180,0));}
        var level=GameObject.Find("Optical level with adjustable tripod");
        var survey=GameObject.Find("05_Геодезист");
        if(survey&&level)survey.transform.SetPositionAndRotation(level.transform.position+Vector3.back*.62f,Quaternion.identity);
        var supervisor=GameObject.Find("01_Прораб");
        if(supervisor)supervisor.transform.position=new Vector3(23,.065f,25.8f);
        if(worker){
            var operatorNpc=Instantiate(worker,new Vector3(-6.56f,0,12.02f),Quaternion.Euler(0,180,0));
            operatorNpc.name="08_Бетонщик";
            for(int i=0;i<3;i++){
                var npc=Instantiate(worker,new Vector3(-17+i*14,0,i==0?-12:5),Quaternion.Euler(0,90,0));
                npc.name="07_Рабочий "+(i+1);
                if(npc.TryGetComponent<DemoNpcPatrol>(out var patrol))patrol.travel=1.2f+i*.4f;
            }
        }
        cutter=GameObject.Find("Guarded cutter disc")?.transform;
        foreach(var fx in FindObjectsByType<DemoEffectToggle>(FindObjectsSortMode.None)){
            if(!string.IsNullOrEmpty(fx.prompt)&&fx.prompt.Contains("Резка")&&cutter){grinding=fx;fx.transform.position=cutter.position+new Vector3(0,-.1f,-.12f);}
            if(!string.IsNullOrEmpty(fx.prompt)&&fx.prompt.Contains("Уплотнение")){
                var poker=GameObject.Find("Steel cylindrical vibrating poker");
                if(poker){
                    fx.transform.position=poker.transform.position+Vector3.down*.06f;
                    var act=poker.GetComponentInParent<DemoSiteAction>();
                    if(act){act.linked=fx;fx.linked=true;}
                }
            }
            if(!string.IsNullOrEmpty(fx.prompt)&&fx.prompt.Contains("Лазер")){
                var line=fx.GetComponentInChildren<LineRenderer>();
                var dest=GameObject.Find("Staff body");
                if(line&&dest){
                    line.useWorldSpace=true;line.positionCount=2;
                    line.SetPosition(0,fx.transform.position);line.SetPosition(1,dest.transform.position+new Vector3(0,-.2f,-.03f));
                    line.widthMultiplier=.006f;line.enabled=false;
                }
            }
        }
        foreach(var f in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
            if(f.name=="Roof rib"||f.name.StartsWith("Centimetre")||f.name=="Bitumen joint"||f.name.StartsWith("Drain grate"))
                f.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    void Update(){
        if(inside){
            float v=1-Mathf.InverseLerp(2,5,Vector3.Distance(transform.position,inside.transform.position));
            inside.volume=Mathf.MoveTowards(inside.volume,.53f*v,Time.deltaTime);
            if(outside)outside.volume=exterior*(1-.75f*v);
        }
        if(cutter&&grinding&&grinding.Active)cutter.Rotate(Vector3.up,Time.deltaTime*930);
        if(Input.GetKeyDown(KeyCode.F5)){
            map=false;Visit(2);
            var mixer=FindFirstObjectByType<DemoMixerMotion>();
            if(mixer)mixer.Demonstrate();else Debug.LogError("КрАЗ не найден");
        }
        if(Input.GetKeyDown(KeyCode.F6)){
            map=false;Visit(11);
            var machine=FindFirstObjectByType<DemoPaverOperation>();
            if(machine){machine.Replay();GetComponent<DemoWalkController>()?.Observe(machine.transform);}else Debug.LogError("Асфальтоукладчик не найден");
        }
        if(Input.GetKeyDown(KeyCode.F9)){SiteInspection.Begin();return;}
        if(Input.GetKeyDown(KeyCode.F2)){
            var scene=SceneManager.GetActiveScene().name=="MonolithMain"?"CompetitionDemo":"MonolithMain";
            if(Application.CanStreamedLevelBeLoaded(scene))SceneManager.LoadScene(scene);
        }
        if(Input.GetKeyDown(KeyCode.Tab))map=!map;
        if(map){
            if(Input.GetKeyDown(KeyCode.DownArrow))index=(index+1)%zones.Length;
            if(Input.GetKeyDown(KeyCode.UpArrow))index=(index+zones.Length-1)%zones.Length;
            if(Input.GetKeyDown(KeyCode.Return)){Visit(index);map=false;}
        }
        if(transform.position.y < -3 || Input.GetKeyDown(KeyCode.Home))Visit(0);
    }
    void Visit(int n){
        var cc=GetComponent<CharacterController>();
        cc.enabled=false;
        for(int i=0;i<25;i++){
            Vector3 p=stops[n]+new Vector3(Mathf.Sin(i*2.4f),0,Mathf.Cos(i*2.4f))*(i*.16f);
            if(!Physics.Raycast(p+Vector3.up*1.6f,Vector3.down,out var hit,2.2f)||hit.normal.y<.8f)continue;
            p=hit.point+Vector3.up*.06f;
            if(Physics.CheckCapsule(p+Vector3.up*.36f,p+Vector3.up*1.55f,.32f,~0,QueryTriggerInteraction.Ignore))continue;
            GetComponent<DemoWalkController>()?.ResetAfterVisit(n==2?22:n==11?11:0);
            transform.position=p;transform.LookAt(new Vector3(points[n].x,p.y,points[n].z));break;
        }
        cc.enabled=true;
    }
    void OnGUI(){
        GUI.Box(new Rect(14,Screen.height-42,650,30),"Tab   Участки      F2   Смена сцены      Home   КПП     F5   Бетон     F6   Асфальт");
        if(!map)return;
        var x=Screen.width-330;
        GUI.Box(new Rect(x,30,316,402),"УЧАСТКИ     ↑ ↓     Enter — перейти");
        for(int i=0;i<zones.Length;i++){
            var old=GUI.color;if(index==i)GUI.color=new Color(1,.79f,.26f);
            GUI.Label(new Rect(x+16,66+i*27,212,25),(index==i?"▶  ":"    ")+zones[i]);
            GUI.Label(new Rect(x+241,66+i*27,65,25),Mathf.RoundToInt(Vector3.Distance(points[i],transform.position))+" м");
            GUI.color=old;
        }
    }
    void OnDestroy(){foreach(var m in palette.Values)if(m)Destroy(m);palette.Clear();}
}
