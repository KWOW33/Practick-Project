using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates the competition display scene from the supplied FBX models on first import.
/// The same menu item can rebuild scenes after adding a new model.
/// </summary>
[InitializeOnLoad]
public static class BuildCompetitionDemo
{
    private const string Root = "Assets/All";
    private const string MainScene = Root + "/CompetitionDemo.unity";
    // Build after both the core and cumulative update assets have finished importing.
    private static readonly string[] CoreModels =
    {
        "ConcreteFrame", "ApartmentModule", "SiteOfficeCabin", "FormworkStorageYard",
        "WheelLoader", "KrazMixer", "KrazDumpTruck", "AsphaltPaver", "TowerCraneKB403"
    };
    private static readonly List<Item> Items = new List<Item>
    {
        new Item("Monolith", "ConcreteFrame", "Монолитный каркас", 14f, -27f, 17f, 12f, true),
        new Item("Monolith", "ApartmentModule", "Жилой корпус", 13f, -42f, 29f, 180f, true),
        new Item("Camp", "SiteOfficeCabin", "Прорабская", 7f, 22f, 24f, 90f, true),
        new Item("Camp", "QCLabCabin", "Лаборатория", 7f, 34f, 24f, 90f, true),
        new Item("Storage", "FormworkStorageYard", "Склад под навесом", 11f, -27f, -16f, 0f, true),
        new Item("Storage", "FormworkPanelStack", "Щиты опалубки", 3f, -16f, -16f, 0f, true),
        new Item("Vehicles", "WheelLoader", "Погрузчик", 6f, -18f, 2f, 35f, true),
        new Item("Vehicles", "KrazMixer", "Автобетоносмеситель КрАЗ", 8f, 5f, -13f, 0f, true),
        new Item("Vehicles", "KrazDumpTruck", "Самосвал КрАЗ", 8f, 5f, 8f, 0f, true),
        new Item("Roadworks", "AsphaltPaver", "Асфальтоукладчик", 6f, 29f, -13f, 90f, true),
        new Item("Monolith", "TowerCraneKB403", "Башенный кран КБ-403", 35f, -11f, 20f, 0f, true),
        // Additional sources are catalogued in zone showcase scenes. The generated mixer
        // is heavier than the separate-part KrAZ; the checkpoint has a detached barrier.
        new Item("Vehicles", "ConcreteMixerGenerated", "Миксер, вариант генерации", 8f, 0f, 0f, 0f, false),
        new Item("SiteAccess", "SecurityCheckpoint", "Пост охраны", 6f, 0f, 0f, 0f, false),
        new Item("SiteAccess", "SiteEntranceCheckpoint", "КПП, исходный вариант", 7f, 0f, 0f, 0f, false),
    };

    [Serializable] private sealed class MaterialDescription { public string name; public string albedo; public string color; }
    [Serializable] private sealed class MaterialDescriptions { public MaterialDescription[] materials; }
    [Serializable] private sealed class PropDescription
    { public string zone, name, label; public float length, x, z, yaw; public bool inMain; }
    [Serializable] private sealed class PropDescriptions { public PropDescription[] items; }
    private static bool propsLoaded;

    private sealed class Item
    {
        public readonly string zone, name, label;
        public readonly float length, x, z, yaw;
        public readonly bool inMain;
        public Item(string zone, string name, string label, float length, float x, float z, float yaw, bool inMain)
        { this.zone = zone; this.name = name; this.label = label; this.length = length; this.x = x; this.z = z; this.yaw = yaw; this.inMain = inMain; }
        public string ModelPath => Root + "/" + zone + "/Models/" + name + "/" + name + ".fbx";
        public string PrefabPath => Root + "/" + zone + "/Prefabs/" + name + ".prefab";
        public string TexturePath => Root + "/" + zone + "/Textures/" + name + "/";
    }

    static BuildCompetitionDemo()
    {
        if (!File.Exists(MainScene)) EditorApplication.update += BuildWhenImported;
    }

    private static bool EnsurePropItems()
    {
        if (propsLoaded) return true;
        var path = Root + "/Shared/prop_manifest.json";
        var manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
        if (manifest == null) return !File.Exists(path);
        if (manifest != null)
        {
            var parsed = JsonUtility.FromJson<PropDescriptions>(manifest.text);
            if (parsed != null && parsed.items != null)
                foreach (var p in parsed.items)
                    Items.Add(new Item(p.zone, p.name, p.label, p.length, p.x, p.z, p.yaw, p.inMain));
        }
        propsLoaded = true;
        return true;
    }

    private static void BuildWhenImported()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!EnsurePropItems()) return;
        foreach (var name in CoreModels)
        {
            var item = Items.Find(candidate => candidate.name == name);
            if (item == null || AssetDatabase.LoadAssetAtPath<GameObject>(item.ModelPath) == null) return;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Characters/Models/ConstructionWorker_Rigged.fbx") == null) return;
        if (File.Exists(Root + "/Monolith/Models/ConcreteBucket/ConcreteBucket.fbx") &&
            AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Monolith/Models/ConcreteBucket/ConcreteBucket.fbx") == null) return;
        foreach (var item in Items)
            if (File.Exists(item.ModelPath) && AssetDatabase.LoadAssetAtPath<GameObject>(item.ModelPath) == null) return;
        EditorApplication.update -= BuildWhenImported;
        try { Build(); }
        catch (Exception ex) { Debug.LogError("Competition demo setup failed: " + ex); }
    }

    [MenuItem("Tools/Competition Demo/Legacy/Rebuild original demo")]
    public static void Build()
    {
        if(File.Exists(MainScene) && !EditorUtility.DisplayDialog("Исходная демосцена","Пересоздание заменит доработанную демосцену и префабы исходными версиями. Продолжить?", "Пересоздать", "Отмена")) return;
        EnsurePropItems();
        var stale = Root + "/Monolith/Prefabs/ModularTowerCrane.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(stale) != null) AssetDatabase.DeleteAsset(stale);
        var prefabs = new Dictionary<string, GameObject>();
        foreach (var item in Items)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(item.ModelPath);
            if (model == null) { Debug.LogWarning("Model not imported: " + item.ModelPath); continue; }
            prefabs[item.name] = MakePrefab(item, model);
        }
        BuildDemoVfx.Build();
        foreach (var zone in new[] { "Monolith", "Camp", "Storage", "Vehicles", "Roadworks", "SiteAccess", "Workshop", "Tools", "Infrastructure" })
            MakeZoneScene(zone, prefabs);
        MakeMainScene(prefabs);
        if(!File.Exists(Root+"/MonolithMain.unity")) EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
        AssetDatabase.SaveAssets();
        ValidateCompetitionDemo.Run();
        Debug.Log("Competition demo created: " + MainScene);
    }

    private static GameObject MakePrefab(Item item, GameObject model)
    {
        var root = new GameObject(item.label);
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
        visual.transform.SetParent(root.transform, false);
        var renderers = visual.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) { UnityEngine.Object.DestroyImmediate(root); return null; }

        if (item.name.StartsWith("Kraz", StringComparison.Ordinal) || item.name == "TowerCraneKB403") ApplyTruckMaterials(item, renderers);
        else
        {
            var material = item.name.StartsWith("CP_", StringComparison.Ordinal) ? MakePropsMaterial() : MakeGeneratedMaterial(item);
            foreach (var renderer in renderers)
            {
                var originals = renderer.sharedMaterials;
                var replacements = new Material[originals.Length];
                for (int i = 0; i < replacements.Length; ++i) replacements[i] = material;
                renderer.sharedMaterials = replacements;
            }
        }

        var bounds = GetBounds(renderers);
        var longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (longest > 0.001f) visual.transform.localScale *= item.length / longest;
        bounds = GetBounds(renderers);
        visual.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        bounds = GetBounds(renderers);
        var box = root.AddComponent<BoxCollider>();
        box.center = item.name == "TowerCraneKB403" ? new Vector3(0f, 1f, 0f) : bounds.center;
        box.size = item.name == "TowerCraneKB403" ? new Vector3(4f, 2f, 4f) : bounds.size;
        if (item.name == "TowerCraneKB403")
        {
            var pivot = FindChild(visual.transform, "RotatingJibPivot");
            if (pivot != null) root.AddComponent<DemoCraneMotion>().rotatingJib = pivot;
            else Debug.LogWarning("Crane rotating pivot missing in " + item.ModelPath);
        }
        if (item.name == "KrazMixer")
        {
            var mixer = root.AddComponent<DemoMixerMotion>();
            mixer.drum = FindChild(visual.transform, "mixer");
            mixer.chute = FindChild(visual.transform, "chute");
            mixer.extension = FindChild(visual.transform, "chute_extencion");
            mixer.chuteLoop = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Sounds/SFX/SFX_Concrete_Chute_Slide_Loop.wav");
            mixer.reverseBeep = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Sounds/SFX/SFX_Truck_Reverse_Beep_Loop.wav");
            var sound = root.AddComponent<AudioSource>();
            sound.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Sounds/SFX/SFX_Concrete_Mixer_Drum_Loop.wav");
            sound.playOnAwake = false;
            sound.loop = true;
            sound.spatialBlend = 1f;
            sound.maxDistance = 20f;
        }

        var folder = Root + "/" + item.zone + "/Prefabs";
        EnsureFolder(folder);
        var saved = PrefabUtility.SaveAsPrefabAsset(root, item.PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static Bounds GetBounds(Renderer[] renderers)
    {
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; ++i) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static Transform FindChild(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            var found = FindChild(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private static Shader SceneShader() => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

    private static Material MakeGeneratedMaterial(Item item)
    {
        var folder = Root + "/" + item.zone + "/Materials";
        EnsureFolder(folder);
        var path = folder + "/" + item.name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(SceneShader()) { name = item.name }; AssetDatabase.CreateAsset(material, path); }
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(item.TexturePath + "Albedo.jpg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(item.TexturePath + "Normal.jpg");
        var metallic = AssetDatabase.LoadAssetAtPath<Texture2D>(item.TexturePath + "MetallicSmoothness.png");
        var ao = AssetDatabase.LoadAssetAtPath<Texture2D>(item.TexturePath + "Occlusion.png");
        if (albedo != null) { material.SetTexture("_BaseMap", albedo); material.SetTexture("_MainTex", albedo); }
        if (normal != null) { material.SetTexture("_BumpMap", normal); material.EnableKeyword("_NORMALMAP"); }
        if (metallic != null) { material.SetTexture("_MetallicGlossMap", metallic); material.EnableKeyword("_METALLICGLOSSMAP"); }
        if (ao != null) material.SetTexture("_OcclusionMap", ao);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material MakePropsMaterial()
    {
        var folder = Root + "/Shared";
        EnsureFolder(folder);
        var path = folder + "/ConstructionProps.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(SceneShader()) { name = "ConstructionProps" }; AssetDatabase.CreateAsset(mat, path); }
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/ConstructionPack_2k.png");
        if (atlas != null) { mat.SetTexture("_BaseMap", atlas); mat.SetTexture("_MainTex", atlas); }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void ApplyTruckMaterials(Item item, Renderer[] renderers)
    {
        var jsonPath = Root + "/" + item.zone + "/Models/" + item.name + "/" + item.name + ".materials.json";
        var text = AssetDatabase.LoadAssetAtPath<TextAsset>(jsonPath);
        if (text == null) return;
        var map = JsonUtility.FromJson<MaterialDescriptions>(text.text);
        if (map == null || map.materials == null) return;
        var materials = new Dictionary<string, Material>();
        var folder = Root + "/" + item.zone + "/Materials/" + item.name;
        EnsureFolder(folder);
        foreach (var data in map.materials)
        {
            var safeName = data.name.Replace('/', '_').Replace('\\', '_');
            var path = folder + "/" + safeName + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(SceneShader()) { name = data.name }; AssetDatabase.CreateAsset(material, path); }
            if (!string.IsNullOrEmpty(data.albedo))
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(item.TexturePath + data.albedo);
                if (texture != null) { material.SetTexture("_BaseMap", texture); material.SetTexture("_MainTex", texture); }
            }
            if (!string.IsNullOrEmpty(data.color) && ColorUtility.TryParseHtmlString(data.color, out var baseColor))
                material.SetColor("_BaseColor", baseColor);
            if (data.name == "Blank_Unmarked_Plate") material.SetColor("_BaseColor", new Color(.31f, .34f, .36f));
            EditorUtility.SetDirty(material);
            materials[data.name] = material;
        }
        foreach (var renderer in renderers)
        {
            var originals = renderer.sharedMaterials;
            var replacements = new Material[originals.Length];
            for (int i = 0; i < originals.Length; i++)
            {
                var key = originals[i] == null ? "" : originals[i].name;
                replacements[i] = materials.TryGetValue(key, out var found) ? found : originals[i];
            }
            renderer.sharedMaterials = replacements;
        }
    }

    private static Material PlainMaterial(string name, Color color, float smoothness)
    {
        var folder = Root + "/SceneMaterials";
        EnsureFolder(folder);
        var path = folder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(SceneShader()) { name = name }; AssetDatabase.CreateAsset(mat, path); }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject Group(string name) => new GameObject(name);

    private static void EnsureFolder(string assetPath)
    {
        var parts = assetPath.Split('/');
        var current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            var next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent);
        cube.transform.position = position;
        cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        return cube;
    }

    private static GameObject Beam(string name, Vector3 start, Vector3 end, float thickness, Material material, Transform parent)
    {
        var go = Cube(name, (start + end) * .5f,
            new Vector3(thickness, Vector3.Distance(start, end), thickness), material, parent);
        go.transform.rotation = Quaternion.FromToRotation(Vector3.up, end - start);
        return go;
    }

    private static void Mound(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        var mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mound.name = name;
        mound.transform.SetParent(parent);
        mound.transform.position = position;
        mound.transform.localScale = scale;
        mound.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static GameObject MakeWorkerAvatar(Transform player)
    {
        var avatar = Group("Worker avatar - third person view");
        avatar.transform.SetParent(player, false);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Characters/Models/ConstructionWorker_Rigged.fbx");
        if (model == null)
        {
            Debug.LogWarning("Third-person worker FBX is missing; inspect Characters/Models.");
            avatar.SetActive(false);
            return avatar;
        }
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
        visual.transform.SetParent(avatar.transform, false);
        var folder = Root + "/Characters/Materials";
        EnsureFolder(folder);
        var path = folder + "/Worker_PBR.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(SceneShader()) { name = "Worker_PBR" };
            AssetDatabase.CreateAsset(material, path);
        }
        var image = AssetDatabase.LoadAssetAtPath<Texture2D>(Root +
            "/Characters/Textures/construction-worker-rigged_basecolor.png");
        if (image != null)
        {
            material.SetTexture("_BaseMap", image);
            material.SetTexture("_MainTex", image);
            EditorUtility.SetDirty(material);
        }
        foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.name == "Cube") { renderer.enabled = false; continue; }
            var slots = renderer.sharedMaterials;
            for (var i = 0; i < slots.Length; i++) slots[i] = material;
            renderer.sharedMaterials = slots;
        }
        foreach (var collider in visual.GetComponentsInChildren<Collider>(true))
            UnityEngine.Object.DestroyImmediate(collider);
        avatar.SetActive(false);
        return avatar;
    }

    private static void SetStage(bool main)
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.58f, .68f, .77f);
        RenderSettings.ambientEquatorColor = new Color(.53f, .54f, .50f);
        RenderSettings.ambientGroundColor = new Color(.27f, .25f, .22f);
        var sun = new GameObject("Sun - warm afternoon").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.3f;
        sun.color = new Color(1f, .91f, .78f);
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48f, -34f, 0f);
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.position = main ? new Vector3(-6f, 1.7f, -35f) : new Vector3(27f, 24f, -36f);
        if (!main) camera.transform.LookAt(new Vector3(0f, 2f, 10f));
        camera.fieldOfView = main ? 68f : 55f;
        camera.farClipPlane = 300f;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.gameObject.AddComponent<AudioListener>();
        if (main)
        {
            var player = new GameObject("Player - walkthrough");
            player.transform.position = new Vector3(-6f, .1f, -35f);
            var capsule = player.AddComponent<CharacterController>();
            capsule.height = 1.8f;
            capsule.radius = .32f;
            capsule.center = new Vector3(0f, .9f, 0f);
            var controls = player.AddComponent<DemoWalkController>();
            controls.viewCamera = camera.transform;
            controls.avatar = MakeWorkerAvatar(player.transform);
            var sound = new GameObject("Site ambience - loop").AddComponent<AudioSource>();
            sound.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Sounds/Ambient/AMB_Construction_Site_Exterior.wav");
            sound.loop = true;
            sound.playOnAwake = true;
            sound.volume = .2f;
        }
        var surroundings = Group("00_Territory_and_light");
        var mud = PlainMaterial("ClayGround", new Color(.39f, .35f, .27f), .1f);
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/SceneMaterials/MudAlbedo.png");
        if (texture != null) { mud.SetTexture("_BaseMap", texture); mud.SetTextureScale("_BaseMap", new Vector2(main ? 16 : 6, main ? 16 : 6)); }
        Cube("Compacted clay", new Vector3(0f, -.22f, 0f), main ? new Vector3(112f, .4f, 92f) : new Vector3(60f, .4f, 80f), mud, surroundings.transform);
    }

    private static void Place(GameObject prefab, string name, float x, float z, float yaw, Transform parent)
    {
        if (prefab == null) return;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = name;
        instance.transform.SetParent(parent);
        instance.transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
    }

    private static void MakeSiteInfrastructure(Dictionary<string, Transform> groups)
    {
        var clay = PlainMaterial("ClayGround", new Color(.39f, .35f, .27f), .1f);
        var gravel = PlainMaterial("GravelTrack", new Color(.43f, .41f, .35f), .07f);
        var ruts = PlainMaterial("WheelRuts", new Color(.23f, .21f, .17f), .12f);
        var steel = PlainMaterial("IndustrialSteel", new Color(.28f, .31f, .32f), .38f);
        var fence = PlainMaterial("BlueGreyFence", new Color(.18f, .29f, .37f), .28f);
        var blue = PlainMaterial("SiteBlue", new Color(.1f, .28f, .46f), .3f);
        var orange = PlainMaterial("SafetyOrange", new Color(.96f, .35f, .07f), .21f);
        var white = PlainMaterial("SafetyWhite", new Color(.84f, .84f, .75f), .24f);
        var dark = PlainMaterial("CabinGlass", new Color(.08f, .14f, .17f), .74f);
        var concrete = PlainMaterial("Concrete", new Color(.58f, .56f, .51f), .17f);

        var access = Group("01_Entrance / fenced perimeter / checkpoint");
        access.transform.SetParent(groups["SiteAccess"]);
        var track = Group("02_Compacted dirt and vehicle tracks");
        track.transform.SetParent(groups["SiteAccess"]);
        Cube("Main graded construction route", new Vector3(1.5f, -.004f, 0f),
            new Vector3(12f, .03f, 87f), gravel, track.transform);
        Cube("Branch to repair zone", new Vector3(22f, -.003f, -13f),
            new Vector3(40f, .03f, 10f), gravel, track.transform);
        for (int i = -1; i <= 1; i += 2)
        {
            Cube("Main vehicle rut " + i, new Vector3(1.5f + i * 2.3f, .013f, -2f),
                new Vector3(.6f, .012f, 79f), ruts, track.transform);
            Cube("Repair branch rut " + i, new Vector3(22f, .014f, -13f + i * 2f),
                new Vector3(38f, .012f, .55f), ruts, track.transform);
        }
        // Fence panels are individual pieces so the entrance is genuinely passable.
        for (int x = -54; x <= 54; x += 6)
        {
            FenceSegment(new Vector3(x, 1.35f, 44f), new Vector3(5.8f, 2.7f, .08f), steel, fence, access.transform);
            if (x < -9 || x > 9)
                FenceSegment(new Vector3(x, 1.35f, -44f), new Vector3(5.8f, 2.7f, .08f), steel, fence, access.transform);
        }
        for (int z = -42; z <= 42; z += 6)
        {
            FenceSegment(new Vector3(-55f, 1.35f, z), new Vector3(.08f, 2.7f, 5.8f), steel, fence, access.transform);
            FenceSegment(new Vector3(55f, 1.35f, z), new Vector3(.08f, 2.7f, 5.8f), steel, fence, access.transform);
        }
        var gate = Group("Animated barrier - press E nearby");
        gate.transform.SetParent(access.transform);
        gate.transform.position = new Vector3(-5.4f, 0f, -40.8f);
        Cube("Control column", new Vector3(-5.4f, .85f, -40.8f), new Vector3(.7f, 1.7f, .7f), steel, gate.transform);
        var pivot = Group("BarrierArm_Pivot");
        pivot.transform.SetParent(gate.transform);
        pivot.transform.position = new Vector3(-5.4f, 1.55f, -40.8f);
        Cube("White barrier arm", new Vector3(-.95f, 1.55f, -40.8f), new Vector3(8.8f, .19f, .18f), white, pivot.transform);
        for (int i = 0; i < 6; i++)
            Cube("Orange marking " + i, new Vector3(-4.7f + i * 1.45f, 1.55f, -40.69f),
                new Vector3(.48f, .2f, .012f), orange, pivot.transform);
        var barrier = gate.AddComponent<DemoBarrier>();
        barrier.armPivot = pivot.transform;
        barrier.player = GameObject.Find("Player - walkthrough").transform;
        barrier.effect = gate.AddComponent<AudioSource>();
        barrier.effect.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Sounds/SFX/BarrierBeep.wav");
        barrier.effect.spatialBlend = .5f;
        barrier.effect.playOnAwake = false;
        EnsureFolder(Root + "/SiteAccess/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(gate, Root + "/SiteAccess/Prefabs/AnimatedBarrier.prefab");

        var storage = Group("Storage hardstand / earth and material piles");
        storage.transform.SetParent(groups["Storage"]);
        Cube("Compacted store pad", new Vector3(-27f, -.005f, -16f), new Vector3(33f, .025f, 21f), gravel, storage.transform);
        for (int i = 0; i < 4; i++)
            Cube("Timber pallet " + i, new Vector3(-34f + i * 2f, .17f, -27f),
                new Vector3(1.6f, .33f, 1.3f), steel, storage.transform);
        Mound("Sand pile", new Vector3(-46f, .53f, -13f), new Vector3(7f, 1.1f, 5f), clay, storage.transform);
        Mound("Gravel pile", new Vector3(-45f, .65f, -21f), new Vector3(6f, 1.35f, 5.5f), gravel, storage.transform);

        var monolith = Group("Foundation / concrete slabs / temporary tower crane");
        monolith.transform.SetParent(groups["Monolith"]);
        Cube("Foundation excavation", new Vector3(-28f, -.001f, 17f), new Vector3(21f, .03f, 19f), ruts, monolith.transform);
        for (int i = 0; i < 4; i++)
            Cube("Stacked concrete slab " + i, new Vector3(-42f, .15f + i * .25f, 5f),
                new Vector3(5f, .2f, 2.2f), concrete, monolith.transform);
        // A separate licensed FBX now supplies the rail-mounted crane and rotating jib.

        var camp = Group("Camp footpaths / service areas");
        camp.transform.SetParent(groups["Camp"]);
        Cube("Compacted camp courtyard", new Vector3(28f, -.005f, 25f), new Vector3(29f, .03f, 22f), gravel, camp.transform);
        for (int i = 0; i < 3; i++)
            Cube("Service crate " + i, new Vector3(17f + i * 1.6f, .42f, 16f),
                new Vector3(1.2f, .8f, 1.15f), blue, camp.transform);

        var repair = Group("Road repair / safety barriers and cones");
        repair.transform.SetParent(groups["Roadworks"]);
        Cube("Repair cut", new Vector3(30f, .016f, -13f), new Vector3(15f, .023f, 6f), ruts, repair.transform);

        var wash = Group("Wheel wash - fixed platform, ramps, jets and settling pit");
        wash.transform.SetParent(groups["Infrastructure"]);
        const float washZ = -29f;
        Cube("Shallow concrete wash basin", new Vector3(1.5f, .10f, washZ),
            new Vector3(6f, .20f, 10f), concrete, wash.transform);
        Cube("Open settling pit", new Vector3(5.1f, .07f, washZ + 3f),
            new Vector3(1.2f, .14f, 2f), ruts, wash.transform);
        for (int i = 0; i < 2; i++)
        {
            var x = -.6f + i * 4.2f;
            Cube("Steel ramp and grating lane " + i, new Vector3(x, .23f, washZ),
                new Vector3(1.5f, .1f, 11f), steel, wash.transform);
            for (int j = 0; j < 12; j++)
                Cube("Drain grate " + i + "-" + j, new Vector3(x, .295f, washZ - 4.5f + j * .82f),
                    new Vector3(1.55f, .025f, .045f), white, wash.transform);
        }
        for (int i = -1; i <= 1; i += 2)
        {
            var x = 1.5f + i * 2.8f;
            Beam("Spray pipe " + i, new Vector3(x, .15f, washZ - 3.8f),
                new Vector3(x, .9f, washZ + 3.8f), .065f, blue, wash.transform);
            for (int j = 0; j < 4; j++)
                Beam("Spray nozzle " + i + "-" + j,
                    new Vector3(x, .65f, washZ - 2.8f + j * 1.8f),
                    new Vector3(x - i * .3f, .65f, washZ - 2.8f + j * 1.8f), .045f, steel, wash.transform);
        }
        var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tank.name = "Closed recycling water tank";
        tank.transform.SetParent(wash.transform);
        tank.transform.position = new Vector3(6.7f, .8f, washZ - 2.5f);
        tank.transform.localScale = new Vector3(1.1f, .8f, 1.1f);
        tank.GetComponent<Renderer>().sharedMaterial = blue;

    }

    private static void FenceSegment(Vector3 position, Vector3 size, Material post, Material panel, Transform parent)
    {
        Cube("Corrugated fence panel", position, size, panel, parent);
        Cube("Fence post", position - Vector3.right * (size.x > size.z ? size.x * .5f : 0f)
            - Vector3.forward * (size.z > size.x ? size.z * .5f : 0f),
            size.x > size.z ? new Vector3(.12f, 3f, .15f) : new Vector3(.15f, 3f, .12f), post, parent);
    }

    private static void MakeMainScene(Dictionary<string, GameObject> prefabs)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetStage(true);
        var groups = new Dictionary<string, Transform>();
        foreach (var zone in new[] { "Monolith", "Camp", "Storage", "Vehicles", "Roadworks", "SiteAccess", "Workshop", "Tools", "Infrastructure", "Characters" })
            groups[zone] = Group(zone).transform;
        MakeSiteInfrastructure(groups);
        BuildRequirementProps.Build(groups);
        BuildCharacters.Build(groups);
        foreach (var item in Items)
            if (item.inMain && prefabs.TryGetValue(item.name, out var prefab))
                Place(prefab, item.label, item.x, item.z, item.yaw, groups[item.zone]);
        if (prefabs.TryGetValue("FormworkStorageYard", out var workshopCanopy))
            Place(workshopCanopy, "Навес участка заготовки арматуры", -23f, 0f, 0f, groups["Workshop"]);
        if (prefabs.TryGetValue("CP_Roadworks_Traffic_Cone", out var cone))
            for (int i = 0; i < 6; i++)
                Place(cone, "Конус " + (i + 1), 17f + i * 4.3f, -20f, 0f, groups["Roadworks"]);
        PutEffect("VFX_Wheel_Wash_Sprays", "Мойка колёс — E", 1.5f, -29f, groups["Infrastructure"]);
        PutEffect("VFX_Grinding_Metal_Sparks", "Резка арматуры — E", -23f, 0f, groups["Workshop"]);
        PutEffect("VFX_Concrete_Bubbles_Slump", "Уплотнение бетона — E", 14f, -27f, groups["Monolith"]);
        PutEffect("VFX_Dust_Construction_Wind", "Пыль на стройке — E", 15f, -25f, groups["Monolith"]);
        PutEffect("VFX_Laser_Level_Beam", "Лазер нивелира — E", -13f, 14.2f, groups["Tools"]);
        EditorSceneManager.SaveScene(scene, MainScene);
    }

    private static void PutEffect(string prefabName, string label, float x, float z, Transform parent)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/ParticleSystem/Prefabs/" + prefabName + ".prefab");
        if (asset == null) return;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        instance.name = label;
        instance.transform.SetParent(parent);
        instance.transform.position = new Vector3(x, prefabName == "VFX_Laser_Level_Beam" ? 1.5f : .3f, z);
        if (prefabName == "VFX_Laser_Level_Beam") instance.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        foreach (var line in instance.GetComponentsInChildren<LineRenderer>()) line.enabled = false;
        var toggle = instance.AddComponent<DemoEffectToggle>();
        toggle.player = GameObject.Find("Player - walkthrough").transform;
        toggle.systems = instance.GetComponentsInChildren<ParticleSystem>();
        toggle.prompt = label;
        var soundFile = prefabName == "VFX_Wheel_Wash_Sprays" ? "SFX_High_Pressure_Washer_Loop.wav" :
            prefabName == "VFX_Concrete_Bubbles_Slump" ? "SFX_Concrete_Squelch.wav" : null;
        if (soundFile != null)
        {
            var audio = instance.AddComponent<AudioSource>();
            audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Sounds/SFX/" + soundFile);
            audio.playOnAwake = false;
            audio.loop = soundFile != "SFX_Concrete_Squelch.wav";
            audio.spatialBlend = 1f;
            audio.maxDistance = 18f;
        }
    }

    private static void MakeZoneScene(string zone, Dictionary<string, GameObject> prefabs)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetStage(false);
        var display = Group(zone + "_Models_and_Prefabs");
        var index = 0;
        foreach (var item in Items)
        {
            if (item.zone != zone || !prefabs.TryGetValue(item.name, out var prefab)) continue;
            Place(prefab, item.label, -12f + (index % 3) * 12f, -5f + (index / 3) * 14f, 0f, display.transform);
            index++;
        }
        EditorSceneManager.SaveScene(scene, Root + "/" + zone + "/DemoScene.unity");
    }
}
