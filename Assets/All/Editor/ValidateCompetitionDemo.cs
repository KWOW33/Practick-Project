using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ValidateCompetitionDemo
{
    private const string Root = "Assets/All";
    private static readonly string[] CriticalModels =
    {
        "Monolith/Models/ConcreteFrame/ConcreteFrame.fbx",
        "Monolith/Models/TowerCraneKB403/TowerCraneKB403.fbx",
        "Vehicles/Models/WheelLoader/WheelLoader.fbx",
        "Vehicles/Models/KrazMixer/KrazMixer.fbx",
        "Characters/Models/ConstructionWorker_Rigged.fbx"
    };
    private static readonly string[] Effects =
    {
        "VFX_Concrete_Bubbles_Slump", "VFX_Laser_Level_Beam", "VFX_Wheel_Wash_Sprays",
        "VFX_Dust_Construction_Wind", "VFX_Grinding_Metal_Sparks"
    };
    private static readonly string[] Ambience =
    {
        "AMB_Construction_Site_Exterior", "AMB_Site_Office_Interior", "AMB_Rebar_Workshop"
    };
    private static readonly string[] Sfx =
    {
        "SFX_Hammer_Metal_Hit", "SFX_Plastic_Rebar_Clip_Snap", "SFX_Concrete_Mixer_Drum_Loop",
        "SFX_Concrete_Chute_Slide_Loop", "SFX_Vibrator_Motor_Loop", "SFX_Concrete_Squelch",
        "SFX_Schmidt_Hammer_Click", "SFX_Truck_Reverse_Beep_Loop",
        "SFX_High_Pressure_Washer_Loop", "SFX_Printer_Printing"
    };
    [MenuItem("Tools/Competition Demo/Validate Project")]
    public static void Run()
    {
        var problems = new List<string>();
        var warnings = new List<string>();
        foreach(var path in CriticalModels)
            if(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/" + path) == null)
                problems.Add("FBX missing or failed import: " + path);
        foreach(var name in Effects)
            if(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/ParticleSystem/Prefabs/" + name + ".prefab") == null)
                problems.Add("VFX prefab missing: " + name);
        foreach(var name in Ambience)
            if(AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Sounds/Ambient/" + name + ".wav") == null)
                problems.Add("Ambient missing: " + name);
        foreach(var name in Sfx)
            if(AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Sounds/SFX/" + name + ".wav") == null)
                problems.Add("SFX missing: " + name);
        foreach(var name in new[]{ "01_Прораб", "02_Бригадир", "03_Арматурщик", "04_Стропальщик",
                     "05_Геодезист", "06_Охранник", "07_Рабочий" })
            if(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Characters/Prefabs/" + name + ".prefab") == null)
                problems.Add("NPC prefab missing: " + name);
        var scenePath = Root + "/CompetitionDemo.unity";
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            problems.Add("Main scene not saved. Run Tools > Competition Demo > Build Scenes From Assets.");
        if(SceneManager.GetActiveScene().path == scenePath)
        {
            foreach(var group in new[] { "Monolith", "Storage", "Workshop", "Camp", "SiteAccess",
                     "Infrastructure", "Vehicles", "Characters", "Tools", "Roadworks" })
                if(GameObject.Find(group) == null) problems.Add("Zone missing from open scene: " + group);
            if(GameObject.Find("Player - walkthrough") == null)
                problems.Add("Walkthrough player missing from open scene.");
        }
        else warnings.Add("Open CompetitionDemo.unity to inspect scene objects and Play Mode.");
        var workerPath = Root + "/Characters/Models/ConstructionWorker_Rigged.fbx";
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(workerPath);
        if(model!=null)
        {
            var animator=model.GetComponentInChildren<Animator>(true);
            if(animator==null || animator.avatar==null || !animator.avatar.isValid || !animator.avatar.isHuman)
                problems.Add("Worker Avatar is not a valid Unity Humanoid. Check FBX Rig import settings.");
            int clips=0;
            foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(workerPath))
                if(asset is AnimationClip clip && !clip.name.StartsWith("__preview__")) clips++;
            if(clips<2) warnings.Add("Worker FBX has fewer than two imported animation clips.");
        }
        if(problems.Count == 0)
            Debug.Log("Competition demo asset checks passed. Verify Console, Play Mode, visuals, sound and interactions manually. " +
                      string.Join(" ", warnings));
        else Debug.LogError("Competition demo checks found " + problems.Count + " problem(s):\n" +
                            string.Join("\n", problems) + "\n" + string.Join("\n", warnings));
    }
}
