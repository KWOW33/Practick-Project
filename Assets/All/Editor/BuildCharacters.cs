using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public sealed class WorkerHumanoidImport : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.EndsWith("/Characters/Models/ConstructionWorker_Rigged.fbx", StringComparison.Ordinal)) return;
        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
    }
}

public static class BuildCharacters
{
    private const string Root = "Assets/All/Characters";
    private const string Model = Root + "/Models/ConstructionWorker_Rigged.fbx";
    private static readonly (string role, Vector3 pos, float yaw, float patrol)[] Roles =
    {
        ("01_Прораб", new Vector3(21f,0f,24f), 90f, 1.5f),
        ("02_Бригадир", new Vector3(-34f,0f,14f), 35f, 1.2f),
        ("03_Арматурщик", new Vector3(-22f,0f,2f), 180f, 1.4f),
        ("04_Стропальщик", new Vector3(-7f,0f,16f), 50f, 1.4f),
        ("05_Геодезист", new Vector3(-12f,0f,13f), 135f, 1.1f),
        ("06_Охранник", new Vector3(-8f,0f,-40f), 0f, .7f),
        ("07_Рабочий", new Vector3(18f,0f,-13f), 270f, 2.2f)
    };
    private static void Folder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(Root, path.Substring(Root.Length + 1));
    }
    public static void Build(Dictionary<string, Transform> groups)
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        if (model==null) { Debug.LogWarning("Worker FBX not imported yet: " + Model); return; }
        Folder(Root + "/Materials");
        Folder(Root + "/Controllers");
        Folder(Root + "/Prefabs");
        var matPath=Root + "/Materials/Worker_PBR.mat";
        var workerMat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (workerMat==null)
        {
            workerMat=new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            AssetDatabase.CreateAsset(workerMat,matPath);
        }
        var image=AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/construction-worker-rigged_basecolor.png");
        workerMat.SetTexture("_BaseMap",image);
        workerMat.SetTexture("_MainTex",image);
        EditorUtility.SetDirty(workerMat);

        AnimationClip walk=null;
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(Model))
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__",StringComparison.Ordinal) &&
                clip.name.ToLowerInvariant().Contains("walk")) { walk=clip; break; }
        AnimatorController controller=null;
        if (walk!=null)
        {
            var path=Root + "/Controllers/Worker_Walk.controller";
            controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller==null)
            {
                controller=AnimatorController.CreateAnimatorControllerAtPath(path);
                controller.layers[0].stateMachine.AddState("Walk").motion=walk;
            }
        }
        foreach(var entry in Roles)
        {
            var root=new GameObject(entry.role);
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(model);
            visual.transform.SetParent(root.transform,false);
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name=="Cube") { renderer.enabled=false; continue; }
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++) materials[i]=workerMat;
                renderer.sharedMaterials=materials;
            }
            var animator=visual.GetComponentInChildren<Animator>(true);
            if(animator!=null && controller!=null)
            {
                animator.runtimeAnimatorController=controller;
                animator.applyRootMotion=false;
            }
            var collider=root.AddComponent<CapsuleCollider>();
            collider.center=new Vector3(0f,.9f,0f);
            collider.height=1.8f;
            collider.radius=.25f;
            var patrol=root.AddComponent<DemoNpcPatrol>();
            patrol.travel=entry.patrol;
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/"+entry.role+".prefab");
            UnityEngine.Object.DestroyImmediate(root);
            if(prefab==null) continue;
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(groups["Characters"]);
            instance.transform.SetPositionAndRotation(entry.pos,Quaternion.Euler(0f,entry.yaw,0f));
        }
    }
}
