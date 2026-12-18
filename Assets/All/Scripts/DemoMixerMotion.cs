using UnityEngine;

/// <summary>Demonstrates the existing separated drum and two chute sections on the KrAZ.</summary>
public sealed class DemoMixerMotion : MonoBehaviour
{
    public Transform drum;
    public Transform chute;
    public Transform extension;
    public AudioClip chuteLoop;
    public AudioClip reverseBeep;
    public float radius = 5f;
    private Transform player;
    private AudioSource motor;
    private AudioSource chuteSound;
    private AudioSource reverseSound;
    private bool queued,autoCycle;
    private bool running;
    private bool deployed;
    private bool pouring;
    private bool reversing;
    private Vector3 chuteStart;
    private Vector3 extensionStart;
    private Quaternion chuteRotation,extensionRotation;
    private Vector3 axis, rear;
    private float aimAngle=25;
    private Transform lever, flow, guide;
    private float opening;
    private CurbPour pit;

    private void Start()
    {
        var playerObject = GameObject.Find("Player - walkthrough");
        if (playerObject != null) player = playerObject.transform;
        foreach(var part in GetComponentsInChildren<Transform>(true)){
            if(!drum&&part.name=="mixer")drum=part;
            if(!chute&&part.name=="chute")chute=part;
            if(!extension&&part.name=="chute_extencion")extension=part;
        }
        motor = GetComponent<AudioSource>();
        radius=8;
        if(chute && GameObject.Find("Trench bottom")){
            var face=Vector3.ProjectOnPlane(chute.position-transform.position,Vector3.up);
            if(face.sqrMagnitude>.01f)transform.rotation=Quaternion.FromToRotation(face.normalized,Vector3.back)*transform.rotation;
            pit=gameObject.AddComponent<CurbPour>();pit.Prepare();
        }
        chuteSound = AddLoop(chuteLoop);
        reverseSound = AddLoop(reverseBeep);
        if (chute != null) { chuteStart = chute.localPosition; chuteRotation = chute.localRotation; }
        if (extension != null) { extensionStart = extension.localPosition; extensionRotation=extension.localRotation; }
        if(drum && chute){
            rear=Vector3.ProjectOnPlane(chute.position-transform.position,Vector3.up).normalized;
            var head=chute.GetComponent<Renderer>();
            if(pit&&head){
                var outlet=Vector3.ProjectOnPlane(head.bounds.center-chute.position,Vector3.up);
                var target=Vector3.ProjectOnPlane(pit.Target-chute.position,Vector3.up);
                if(outlet.sqrMagnitude>.001f)aimAngle=Vector3.SignedAngle(outlet,target,Vector3.up);
            }
            axis=(rear*.9763f+Vector3.up*.2163f).normalized;
            var mount=new GameObject("Ось заслонки").transform;
            mount.SetParent(transform,false);
            mount.position=chute.position+Vector3.Cross(Vector3.up,rear)*.51f;
            lever=mount;
            SiteDirector.Detail(mount,"Тяга",PrimitiveType.Cylinder,new Vector3(0,.16f,0),new Vector3(.035f,.16f,.035f),Color.gray);
            SiteDirector.Detail(mount,"Рукоять",PrimitiveType.Sphere,new Vector3(0,.33f,0),Vector3.one*.092f,new Color(.92f,.14f,.03f));
            flow=SiteDirector.Detail(transform,"Бетон",PrimitiveType.Cylinder,Vector3.zero,Vector3.one, new Color(.39f,.375f,.34f));
            flow.gameObject.SetActive(false);
            guide=new GameObject("Поворотный желоб").transform;
            guide.SetParent(transform,false);
            SiteDirector.Detail(guide,"Днище",PrimitiveType.Cube,new Vector3(0,-.07f,.5f),new Vector3(.37f,.027f,1),Color.gray);
            for(int i=-1;i<=1;i+=2)SiteDirector.Detail(guide,"Борт",PrimitiveType.Cube,new Vector3(.18f*i,.012f,.5f),new Vector3(.025f,.17f,1),Color.gray);
            guide.gameObject.SetActive(false);
        }
        if(!extension||!chute||!drum)Debug.LogError("КрАЗ • проверьте узлы барабана и лотка",this);
        if (drum == null) Debug.LogWarning("Mixer drum mesh not found: " + name);
    }
    public void Demonstrate(){
        BeginInspection();queued=autoCycle=true;
    }
    void CloseGate(){
        queued=pouring=false;
        if(pit)pit.StopJet();
        if(flow)flow.gameObject.SetActive(false);
        if(chuteSound)chuteSound.Stop();
    }
    public void BeginInspection(){
        CloseGate();autoCycle=false;opening=0;
        if(pit)pit.ResetPour();
        running=deployed=true;
        if(motor&&motor.clip)motor.Play();
    }
    public bool StartPour(){
        if(!pit||!running||opening<1||!deployed||pit.Full)return false;
        pouring=true;if(chuteSound)chuteSound.Play();return true;
    }
    private void Update()
    {
        var nearby = player != null && Vector3.Distance(transform.position, player.position) <= radius;
        if (nearby && Input.GetKeyDown(KeyCode.E))
        {
            running = !running;
            if (motor != null && motor.clip != null)
            {
                if (running) motor.Play(); else motor.Stop();
            }
        }
        if (nearby && Input.GetKeyDown(KeyCode.F)) deployed = !deployed;
        if(nearby && Input.GetKeyDown(KeyCode.G) && (!pit||!pit.Full)){
            autoCycle=false;
            if(pouring||queued)CloseGate();
            else{
                running=deployed=queued=true;
                if(motor&&motor.clip&&!motor.isPlaying)motor.Play();
            }
        }
        if(nearby&&Input.GetKeyDown(KeyCode.B)&&pit&&!pouring){CloseGate();pit.ResetPour();}
        if((pouring||queued)&&(!deployed||!running||(pit&&pit.Full)))CloseGate();
        if (nearby && Input.GetKeyDown(KeyCode.R))
        {
            reversing = !reversing;
            if (reverseSound != null) { if (reversing) reverseSound.Play(); else reverseSound.Stop(); }
        }
        if (running && drum != null)
        {
            drum.Rotate(axis,Time.deltaTime*18f,Space.World);
        }
        if(!chute || !extension || !lever) return;
        opening=Mathf.MoveTowards(opening,deployed?1:0,Time.deltaTime*.85f);
        float k=Mathf.SmoothStep(0,1,opening);
        Quaternion swivel=Quaternion.AngleAxis(aimAngle*k,Vector3.up);
        chute.localRotation=chuteRotation;
        chute.rotation=swivel*chute.rotation;
        Vector3 path=(swivel*rear-Vector3.up*.38f).normalized;
        var hinge=chute.position-Vector3.up*.22f;
        var tipGoal=pit?pit.Target+Vector3.up*Mathf.Max(.42f,hinge.y-.58f):hinge+path*1.38f;
        if(pit)path=(tipGoal-hinge).normalized;
        if(pit){
            guide.gameObject.SetActive(opening>.01f);
            guide.SetPositionAndRotation(hinge+path*.57f,Quaternion.LookRotation(path));
            guide.localScale=new Vector3(1,1,Mathf.Max(.01f,(tipGoal-hinge).magnitude-1.42f)*k);
        }
        extension.localPosition=extensionStart;
        extension.localRotation=extensionRotation;
        Vector3 rest=extension.position;
        Quaternion aligned=Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up,path),path);
        extension.SetPositionAndRotation(Vector3.Lerp(rest,pit?tipGoal-path*.48f:hinge+path*.9f,k),
            Quaternion.Slerp(extension.rotation,aligned,k));
        lever.localRotation=Quaternion.Slerp(lever.localRotation,Quaternion.Euler(0,0,pouring?58:0),Time.deltaTime*7);
        if(queued&&opening>=1){
            queued=false;pouring=true;
            if(chuteSound)chuteSound.Play();
        }
        if(!pouring)return;
        var tip=extension.position+path*.48f;
        if(pit){
            if(player){
                var delta=player.position-pit.Target;
                if(Mathf.Abs(delta.x)<2.57f&&Mathf.Abs(delta.z)<.72f){
                    pit.StopJet();if(chuteSound&&chuteSound.isPlaying)chuteSound.Pause();return;
                }
                if(chuteSound&&!chuteSound.isPlaying)chuteSound.UnPause();
            }
            pit.AddMix();
            pit.Discharge(hinge,tip);
            if(pit.Full){
                CloseGate();
                if(autoCycle){running=deployed=autoCycle=false;if(motor)motor.Stop();}
            }
        }else{
            float h=Mathf.Max(.05f,tip.y-transform.position.y);
            flow.gameObject.SetActive(true);flow.position=tip-Vector3.up*h*.5f;
            flow.localScale=new Vector3(.113f,h*.5f,.12f);
        }
    }
    private void OnGUI()
    {
        if (!player || Vector3.Distance(transform.position, player.position)>radius)return;
        if(pit){
            GUI.Box(new Rect(16,109,442,52),"Основание бордюра     "+Mathf.FloorToInt(pit.Fraction*100)+" %    •    "+(pit.Full?"Готово   B — сброс":pouring?(pit.FlowVisible?"Заливка   G — пауза":"Отойдите от траншеи"):!running?"E — запустить барабан":!deployed?"F — разложить лоток":opening<1?"Лоток раскрывается":"G — подача"));
            GUI.Box(new Rect(26,139,420,10),"");
            var before=GUI.color;GUI.color=new Color(.98f,.65f,.13f);
            GUI.DrawTexture(new Rect(26,139,420*pit.Fraction,10),Texture2D.whiteTexture);GUI.color=before;
        }
        GUI.Label(new Rect(16, 72, 950, 28), "Миксер: E — барабан, F — лоток, G — подача при работе барабана, R — сигнал заднего хода");
    }

    private AudioSource AddLoop(AudioClip clip)
    {
        if (clip == null) return null;
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.maxDistance = 20f;
        return source;
    }
}
