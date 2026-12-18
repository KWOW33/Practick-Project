using UnityEngine;

public sealed class DemoPaverOperation : MonoBehaviour
{
    public float interactionDistance=7f,passLength=15f,speed=.55f,asphaltWidth=4.2f,screedOffset=3f;
    public Light beacon;
    const int Rows=151,Cols=23;
    readonly Vector3[] verts=new Vector3[Rows*Cols];
    readonly Vector2[] uv=new Vector2[Rows*Cols];
    readonly int[] faces=new int[(Rows-1)*(Cols-1)*6];
    Mesh layer;
    MeshRenderer surface;
    Transform player,plate;
    AudioSource engine;
    ParticleSystem steam;
    BoxCollider pavement;
    Vector3 start,advance;
    float distance,velocity;
    int previousSegments=-1;
    bool moving,blocked;
    PaverTracks tracks;
    public bool IsPaving=>moving&&!blocked;
    public void Replay(){
        SetRun(false);distance=velocity=0;previousSegments=-1;
        surface.enabled=pavement.enabled=false;transform.position=start;
        steam.Clear();tracks.Pose(0);SetRun(true);
    }
    void Start(){
        player=GameObject.Find("Player - walkthrough")?.transform;
        engine=GetComponent<AudioSource>();
        passLength=15;speed=.55f;asphaltWidth=4.2f;screedOffset=3;
        start=transform.position;
        advance=-transform.forward;
        var cut=GameObject.Find("Repair cut")?.GetComponent<Renderer>();
        float level=cut?cut.bounds.max.y:.028f;
        if(cut){
            var bounds=cut.bounds;
            passLength=bounds.size.x;
            asphaltWidth=Mathf.Min(asphaltWidth,bounds.size.z-.15f);
            advance=Vector3.right;
            transform.rotation=Quaternion.LookRotation(-advance);
            start=bounds.center+advance*(screedOffset-passLength*.5f);
        }
        start.y=level;transform.position=start;
        tracks=gameObject.AddComponent<PaverTracks>();tracks.Prepare();
        var strip=new GameObject("Уложенный асфальтобетон");
        strip.transform.SetPositionAndRotation(start-advance*screedOffset,Quaternion.LookRotation(advance));
        surface=strip.AddComponent<MeshRenderer>();
        surface.sharedMaterial=Resources.Load<Material>("AsphaltMix");
        layer=new Mesh{name="Асфальт • 65 мм"};layer.MarkDynamic();
        strip.AddComponent<MeshFilter>().sharedMesh=layer;
        pavement=strip.AddComponent<BoxCollider>();
        surface.enabled=pavement.enabled=false;
        int t=0;
        for(int j=0;j<Rows-1;j++)for(int i=0;i<Cols-1;i++){
            int k=j*Cols+i;
            faces[t++]=k;faces[t++]=k+Cols;faces[t++]=k+1;
            faces[t++]=k+1;faces[t++]=k+Cols;faces[t++]=k+Cols+1;
        }
        var dark=new Color(.17f,.174f,.18f);
        var amber=new Color(.92f,.48f,.038f);
        plate=SiteDirector.Detail(transform,"Выглаживающая плита",PrimitiveType.Cube,new Vector3(0,.129f,2.84f),new Vector3(4.2f,.126f,.35f),dark);
        var edge=gameObject.AddComponent<BoxCollider>();
        edge.center=new Vector3(0,.204f,2.795f);
        edge.size=new Vector3(asphaltWidth+.08f,.365f,.63f);
        foreach(float side in new[]{-1f,1f}){
            SiteDirector.Detail(transform,"Боковой ограничитель",PrimitiveType.Cube,new Vector3(2.11f*side,.21f,2.75f),new Vector3(.055f,.35f,.68f),amber);
            SiteDirector.Detail(transform,"Расширитель",PrimitiveType.Cube,new Vector3(1.82f*side,.245f,2.74f),new Vector3(.51f,.128f,.21f),dark);
            for(int i=0;i<4;i++){
                var pin=SiteDirector.Detail(transform,"Стяжка",PrimitiveType.Cylinder,new Vector3((1.62f+i*.13f)*side,.245f,2.855f),new Vector3(.04f,.018f,.04f),Color.gray);
                pin.localRotation=Quaternion.Euler(90,0,0);
            }
        }
        if(!beacon){
            var lamp=new GameObject("Маяк");lamp.transform.SetParent(transform,false);
            lamp.transform.localPosition=Vector3.up*4.26f;
            beacon=lamp.AddComponent<Light>();beacon.color=amber;beacon.range=4;beacon.type=LightType.Point;
        }
        beacon.enabled=false;
        var emitter=new GameObject("Испарения над смесью");emitter.transform.SetParent(transform,false);
        emitter.transform.localPosition=new Vector3(0,.105f,3.12f);
        steam=emitter.AddComponent<ParticleSystem>();steam.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=steam.main;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.startLifetime=new ParticleSystem.MinMaxCurve(.75f,1.75f);
        main.startSize=new ParticleSystem.MinMaxCurve(.22f,.56f);
        main.startSpeed=0;main.startColor=new Color(.85f,.86f,.88f,.135f);
        var shape=steam.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(3.85f,.02f,.21f);
        var emission=steam.emission;emission.rateOverTime=30;
        var drift=steam.velocityOverLifetime;drift.enabled=true;drift.space=ParticleSystemSimulationSpace.World;
        drift.x=-.13f;drift.y=.37f;drift.z=.08f;
        var fade=steam.colorOverLifetime;fade.enabled=true;
        var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.15f),new GradientAlphaKey(0,1)});
        fade.color=gradient;
        steam.GetComponent<ParticleSystemRenderer>().sharedMaterial=Resources.Load<Material>("ScreedSteam");
    }
    public float Laid=>distance;
    public void SetRun(bool value){
        moving=value;blocked=false;beacon.enabled=value;
        if(!value)velocity=0;
        if(value)steam.Play();else steam.Stop(true,ParticleSystemStopBehavior.StopEmitting);
        if(engine&&engine.clip){if(value)engine.Play();else engine.Stop();}
    }
    bool Near()=>player && (player.position-transform.position).sqrMagnitude<interactionDistance*interactionDistance;
    void Update(){
        if(Near()&&Input.GetKeyDown(KeyCode.E)){
            if(distance>=passLength){
                Replay();return;
            }
            SetRun(!moving);
        }
        if(!moving)return;
        if(player){
            Vector3 local=transform.InverseTransformPoint(player.position);
            if(Mathf.Abs(local.x)<2.05f && local.z<0 && local.z>-3.85f && Mathf.Abs(local.y)<3){
                if(!blocked){blocked=true;velocity=0;steam.Stop(true,ParticleSystemStopBehavior.StopEmitting);if(engine)engine.Pause();}
                return;
            }
        }
        if(blocked){blocked=false;steam.Play();if(engine)engine.UnPause();}
        velocity=Mathf.MoveTowards(velocity,speed,Time.deltaTime*.44f);
        distance=Mathf.Min(passLength,distance+velocity*Time.deltaTime);
        transform.position=start+advance*distance;
        plate.localPosition=new Vector3(0,.129f+Mathf.Sin(Time.time*75)*.002f,2.84f);
        beacon.intensity=1.3f+Mathf.PingPong(Time.time*3.5f,1.4f);
        tracks.Pose(distance);Lay();
        if(distance>=passLength)SetRun(false);
    }
    void Lay(){
        int segments=Mathf.Clamp(Mathf.CeilToInt(distance*(Rows-1)/passLength),1,Rows-1);
        for(int j=Mathf.Max(0,previousSegments);j<=segments;j++){
            float z=Mathf.Min(distance,j*(passLength/(Rows-1)));
            for(int i=0;i<Cols;i++){
                int k=j*Cols+i;
                float u=Mathf.Clamp01((i-1f)/(Cols-3));
                float x=(u-.5f)*asphaltWidth;
                float ragged=(Mathf.PerlinNoise(13+u*7,z*7)-.5f)*.065f;
                if(i<2||i>Cols-3)x+=ragged;
                float top=.065f+.008f*(1-Mathf.Abs(2*u-1))+.003f*(Mathf.PerlinNoise(i*4.3f,z*9)-.5f);
                if(i==0||i==Cols-1){top=-.003f;x+=i==0?-.034f:.034f;}
                verts[k]=new Vector3(x,top,z);uv[k]=new Vector2(x*.92f,z*.92f);
            }
        }
        layer.vertices=verts;layer.uv=uv;
        if(previousSegments!=segments){
            layer.SetTriangles(faces,0,segments*(Cols-1)*6,0,false);
            previousSegments=segments;
            layer.RecalculateNormals();layer.RecalculateTangents();
        }
        layer.bounds=new Bounds(new Vector3(0,.04f,distance*.5f),new Vector3(asphaltWidth+.2f,.25f,distance+.05f));
        surface.enabled=pavement.enabled=distance>.012f;
        pavement.center=new Vector3(0,.0325f,distance*.5f);
        pavement.size=new Vector3(asphaltWidth,.065f,Mathf.Max(.01f,distance));
    }
    void OnGUI(){
        if(blocked)GUI.Box(new Rect(16,77,520,30),"Путь занят. Отойдите в сторону, чтобы продолжить укладку.");
        else if(Near())GUI.Box(new Rect(16,77,475,30),"Укладка   "+distance.ToString("0.0")+" / 15 м      E   "+(moving?"Пауза":distance>=passLength?"Повторить":distance>0?"Продолжить":"Начать"));
    }
    void OnDestroy(){if(layer)Destroy(layer);if(surface)Destroy(surface.gameObject);}
}
