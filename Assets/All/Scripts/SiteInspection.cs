using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Profiling;
using Unity.Profiling;

public sealed class SiteInspection:MonoBehaviour
{
    static SiteInspection current;
    string folder,log;
    int errors;
    bool batch;
    ProfilerRecorder calls;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch(){
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-siteAudit")>=0)Begin();
    }
    public static void Begin(){
        if(current)return;
        current=new GameObject("Проверка площадки").AddComponent<SiteInspection>();
        DontDestroyOnLoad(current.gameObject);
    }
    void Note(string s){File.AppendAllText(log,s+System.Environment.NewLine);}
    void OnMessage(string message,string trace,LogType type){
        if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){errors++;Note(message+"\n"+trace);}
    }
    void Test(bool ok,string s){if(!ok)errors++;Note((ok?"OK  ":"FAIL  ")+s);}
    IEnumerator Shot(Camera cam,string name,Vector3 eye,Vector3 target){
        cam.transform.position=eye;cam.transform.LookAt(target);
        yield return new WaitForEndOfFrame();
        var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());Destroy(tex);
    }
    IEnumerator Start(){
        batch=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-siteAudit")>=0;
        folder=Path.Combine(Application.persistentDataPath,"Inspection",System.DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(folder);log=Path.Combine(folder,"result.txt");
        Debug.Log("Проверка • "+folder);Application.logMessageReceived+=OnMessage;
        calls=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
        string initial=SceneManager.GetActiveScene().name;
        foreach(string scene in new[]{"MonolithMain","CompetitionDemo"}){
            if(!Application.CanStreamedLevelBeLoaded(scene)){Test(false,scene);continue;}
            yield return SceneManager.LoadSceneAsync(scene);yield return null;
            var cam=Camera.main;var walk=FindFirstObjectByType<DemoWalkController>();
            Test(cam&&walk,scene+" • камера и игрок");
            if(!cam||!walk)continue;
            Test((Terrain.activeTerrain!=null)==(scene=="MonolithMain"),"Terrain");
            var detail=FindFirstObjectByType<SiteDetails>();
            Test(detail&&detail.Assigned==766,"Назначение 766 детализированных сеток");
            var gate=FindFirstObjectByType<DemoBarrier>();
            Test(gate&&gate.armPivot&&gate.player,"Ссылки шлагбаума");
            Test(FindFirstObjectByType<ScaleDisplay>()!=null,"Платформа весовой");
            var mix=FindFirstObjectByType<DemoMixerMotion>();
            var pave=FindFirstObjectByType<DemoPaverOperation>();
            var crane=FindFirstObjectByType<DemoCraneMotion>();
            var pit=FindFirstObjectByType<CurbPour>();
            Test(mix&&mix.drum&&mix.chute&&mix.extension&&pit&&pave&&crane&&crane.CanCycle,"Ссылки техники");
            if(!mix||!pit||!pave||!crane||!mix.drum)continue;
            walk.enabled=false;walk.GetComponent<SiteDirector>().enabled=false;
            cam.transform.SetParent(null,true);
            Test(FindObjectsByType<DemoSnapSpacer>(FindObjectsSortMode.None).Length==2,"Два фиксатора");
            Test(FindObjectsByType<DemoEffectToggle>(FindObjectsSortMode.None).Length==5,"Пять эффектов");
            Test(FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length==1,"Один слушатель");
            yield return Shot(cam,scene+"-01",new Vector3(-18,22,-36),new Vector3(-5,1,9));
            Quaternion before=mix.drum.rotation;
            var bucket=GameObject.Find("Concrete placing bucket with lever gate");
            Vector3 home=bucket?bucket.transform.position:Vector3.zero;
            float peak=0;
            mix.BeginInspection();crane.StartCycle();pave.SetRun(true);
            yield return new WaitForSeconds(1.7f);
            Test(Quaternion.Angle(before,mix.drum.rotation)>5,"Поворот барабана");
            Test(mix.StartPour(),"Открытие подачи");
            yield return new WaitForSeconds(.45f);
            Test(pit.FlowVisible&&pit.Fraction>0&&pit.Fraction<.15f,"Начало потока и рост заполнения");
            Test(pave.IsPaving&&pave.Laid>.1f&&pave.Laid<2,"Начало движения");
            yield return Shot(cam,scene+"-02",new Vector3(17,4,-10),new Vector3(12.6f,.8f,-4.2f));
            float started=Time.realtimeSinceStartup;int frames=0;
            bool lifted=false,paved=false,half=false;
            float lastDepth=0,lastDistance=0;
            bool progressive=true;
            while(Time.realtimeSinceStartup-started<31){
                progressive &= pit.Fraction>=lastDepth && pave.Laid>=lastDistance;
                lastDepth=pit.Fraction;lastDistance=pave.Laid;
                if(!half&&pit.Fraction>=.48f){
                    half=true;
                    yield return Shot(cam,scene+"-06",new Vector3(14.55f,1.9f,-7.6f),new Vector3(12.45f,.13f,-6.1f));
                }
                if(bucket){
                    peak=Mathf.Max(peak,bucket.transform.position.y-home.y);
                    if(!lifted&&peak>4){lifted=true;yield return Shot(cam,scene+"-03",new Vector3(6,7,10),bucket.transform.position+Vector3.up);}
                }
                if(!paved&&pave.Laid>8){
                    paved=true;yield return Shot(cam,scene+"-04",pave.transform.position+new Vector3(-8,4,-5),pave.transform.position+Vector3.left*2);
                }
                frames++;yield return null;
            }
            Note("FPS "+(frames/(Time.realtimeSinceStartup-started)).ToString("F1")+" • Unity allocated MiB "+Profiler.GetTotalAllocatedMemoryLong()/1048576+" • draw calls "+(calls.Valid&&calls.Count>0?calls.LastValue.ToString():"нет данных"));
            Test(progressive&&half&&paved,"Постепенное заполнение и укладка");
            Test(!pit.FlowVisible&&!pave.IsPaving,"Остановка после завершения");
            Test(pit.Full,"Заливка до конца");Test(pave.Laid>=14.99f,"Укладка 15 м");
            Test(bucket&&peak>4&&!crane.InCycle&&Vector3.Distance(home,bucket.transform.position)<.05f,"Подъём и возврат");
            yield return Shot(cam,scene+"-05",new Vector3(14,2,-8),new Vector3(12.45f,0,-6.1f));
            mix.Demonstrate();pave.Replay();
            Test(pit.Fraction==0&&pave.Laid==0,"Сброс обеих операций");
            yield return new WaitForSeconds(2.5f);
            Test(pit.FlowVisible&&pit.Fraction>0&&pave.IsPaving&&pave.Laid>.2f,"Повторный запуск");
            pave.SetRun(false);float stopped=pave.Laid;
            yield return new WaitForSeconds(.5f);Test(pave.Laid==stopped,"Пауза");
            pave.SetRun(true);
            yield return new WaitForSeconds(29);
            Test(pit.Full&&!pit.FlowVisible&&pave.Laid>=14.99f&&!pave.IsPaving,"Повторный проход и полная заливка");
        }
        Note("Ошибок "+errors);Debug.Log("Проверка окончена • "+folder);
        if(errors==0)Debug.Log("SITE_AUDIT_OK "+folder);
        if(batch&&!Application.isEditor)Application.Quit(errors==0?0:1);
        else {yield return SceneManager.LoadSceneAsync(initial);Destroy(gameObject);}
    }
    void OnDestroy(){Application.logMessageReceived-=OnMessage;calls.Dispose();current=null;}
}
