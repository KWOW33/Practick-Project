using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Repairs the already saved scene without rebuilding or changing its layout.</summary>
public static class AttachSceneInteractions
{
    private static readonly Dictionary<string, GameObject> Objects = new Dictionary<string, GameObject>();
    private static int added;

    [MenuItem("Tools/Competition Demo/Attach Missing Interactions (Keep Layout)")]
    public static void Attach()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.path.EndsWith("/CompetitionDemo.unity"))
        {
            Debug.LogWarning("Открой Assets/All/CompetitionDemo.unity перед привязкой действий.");
            return;
        }
        Objects.Clear();
        added = 0;
        foreach (var root in scene.GetRootGameObjects()) Index(root.transform);

        var visitor = Find("Player - walkthrough");
        if (visitor != null && visitor.GetComponent<DemoWalkController>() == null)
        {
            var controls = Undo.AddComponent<DemoWalkController>(visitor);
            if (Camera.main != null) controls.viewCamera = Camera.main.transform;
            added++;
        }

        var paver = Find("Асфальтоукладчик");
        if (paver != null)
        {
            if (paver.GetComponent<DemoPaverOperation>() == null)
            {
                Undo.AddComponent<DemoPaverOperation>(paver);
                added++;
            }
            var source = paver.GetComponent<AudioSource>();
            if (source == null) { source = Undo.AddComponent<AudioSource>(paver); added++; }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/All/Sounds/SFX/SFX_Asphalt_Paver_Engine_Loop.wav");
            if (clip != null && source.clip == null) source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.maxDistance = 20f;
            EditorUtility.SetDirty(source);
        }

        Pickup("Carpenter hammer - grip pivot", 1f);
        Pickup("Concrete immersion vibrator", 1f);
        Pickup("Optical level with adjustable tripod", .4f);
        Pickup("Telescopic geodetic staff 3-5 m", .4f);
        Pickup("Mechanical Schmidt rebound hammer", 1f);
        Pickup("5 metre steel tape", 1f);
        Pickup("Laser rangefinder", 1f);
        if (Find("5 metre steel tape") == null)
            Pickup("Steel measuring tape and laser distance meter", 1f);

        var barrier = Find("Animated barrier - press E nearby");
        if (barrier != null && barrier.GetComponent<DemoBarrier>() == null)
        {
            var component = Undo.AddComponent<DemoBarrier>(barrier);
            component.armPivot = Child(barrier.transform, "BarrierArm_Pivot");
            if (visitor != null) component.player = visitor.transform;
            component.effect = barrier.GetComponent<AudioSource>();
            added++;
        }

        var mixer = Find("Автобетоносмеситель КрАЗ");
        if (mixer != null && mixer.GetComponent<DemoMixerMotion>() == null)
        {
            var component = Undo.AddComponent<DemoMixerMotion>(mixer);
            component.drum = Child(mixer.transform, "mixer");
            component.chute = Child(mixer.transform, "chute");
            component.extension = Child(mixer.transform, "chute_extencion");
            component.chuteLoop = Clip("SFX_Concrete_Chute_Slide_Loop.wav");
            component.reverseBeep = Clip("SFX_Truck_Reverse_Beep_Loop.wav");
            added++;
        }

        var crane = Find("Башенный кран КБ-403");
        if (crane != null && crane.GetComponent<DemoCraneMotion>() == null)
        {
            var pivot = Child(crane.transform, "RotatingJibPivot");
            if (pivot != null)
            {
                Undo.AddComponent<DemoCraneMotion>(crane).rotatingJib = pivot;
                added++;
            }
        }

        Action("Hydraulic press - 100x100mm concrete cube", "Hydraulic piston", new Vector3(0f, -.19f, 0f), null);
        Action("Concrete immersion vibrator", null, Vector3.zero, "SFX_Concrete_Squelch.wav");
        Action("Mechanical Schmidt rebound hammer", "Spring plunger", new Vector3(0f, .09f, 0f), "SFX_Schmidt_Hammer_Click.wav");
        Action("Office laser printer - click to print", "Printed construction act - two pages", new Vector3(0f, 0f, -.14f), "SFX_Printer_Printing.wav");

        var star = Find("Rebar star spacer d12-16mm");
        if (star != null && star.GetComponent<DemoSnapSpacer>() == null)
        {
            var component = Undo.AddComponent<DemoSnapSpacer>(star);
            component.snapPoint = Child(star.transform, "SnapPoint_12_to_16mm_rod");
            var snapGroup = star.transform.parent;
            if (snapGroup != null) component.target = Child(snapGroup, "Vertical A500C demonstration rod");
            added++;
        }
        var wedge = Find("Wedge_Movable_Downward");
        if (wedge != null && wedge.GetComponent<DemoMovePart>() == null)
        {
            Undo.AddComponent<DemoMovePart>(wedge).localDisplacement = new Vector3(0f, -.22f, 0f);
            added++;
        }

        foreach (var pair in Objects)
        {
            if (!pair.Key.StartsWith("Levelling screw - independent pivot ")) continue;
            if (pair.Value.GetComponent<DemoSiteAction>() != null) continue;
            var component = Undo.AddComponent<DemoSiteAction>(pair.Value);
            component.movingPart = pair.Value.transform;
            component.localRotation = new Vector3(0f, 75f, 0f);
            component.toggle = true;
            added++;
        }
        foreach (var name in new[] { "Мойка колёс — E", "Резка арматуры — E",
            "Уплотнение бетона — E", "Пыль на стройке — E", "Лазер нивелира — E" })
        {
            var effect = Find(name);
            if (effect == null || effect.GetComponent<DemoEffectToggle>() != null) continue;
            var component = Undo.AddComponent<DemoEffectToggle>(effect);
            if (visitor != null) component.player = visitor.transform;
            component.systems = effect.GetComponentsInChildren<ParticleSystem>(true);
            component.prompt = name;
            added++;
        }

        if (added > 0) EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Привязка сцены: добавлено компонентов " + added +
            ". Асфальтоукладчик найден: " + (paver != null) +
            ". Старые компоненты и позиции не менялись. Проверь Play и сохрани Ctrl+S.");
    }

    private static void Action(string name, string movingName, Vector3 travel, string soundName)
    {
        var obj = Find(name);
        if (obj == null || obj.GetComponent<DemoSiteAction>() != null) return;
        var component = Undo.AddComponent<DemoSiteAction>(obj);
        if (movingName != null) component.movingPart = Child(obj.transform, movingName);
        component.localTravel = travel;
        if (soundName != null) component.startSound = Clip(soundName);
        if (name == "Concrete immersion vibrator")
        {
            component.toggle = true;
            component.loopSound = Clip("SFX_Vibrator_Motor_Loop.wav");
        }
        added++;
    }

    private static AudioClip Clip(string filename) => AssetDatabase.LoadAssetAtPath<AudioClip>(
        "Assets/All/Sounds/SFX/" + filename);

    private static void Pickup(string name, float scale)
    {
        var obj = Find(name);
        if (obj == null || obj.GetComponent<DemoPickup>() != null) return;
        Undo.AddComponent<DemoPickup>(obj).heldScale = scale;
        added++;
    }

    private static GameObject Find(string name)
    {
        GameObject obj;
        return Objects.TryGetValue(name, out obj) ? obj : null;
    }

    private static void Index(Transform current)
    {
        if (!Objects.ContainsKey(current.name)) Objects.Add(current.name, current.gameObject);
        foreach (Transform child in current) Index(child);
    }

    private static Transform Child(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            var found = Child(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
