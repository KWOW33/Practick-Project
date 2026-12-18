using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BuildDemoVfx
{
    private const string Root = "Assets/All/ParticleSystem";
    private static Material soft;

    private static void Folder(string path)
    {
        var parts = path.Split('/');
        var current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            var next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static Material SoftMaterial()
    {
        Folder(Root + "/Materials");
        var path = Root + "/Materials/SoftParticle.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
        mat = new Material(shader) { name = "SoftParticle" };
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/SoftParticle.png");
        mat.SetTexture("_BaseMap", tex);
        mat.SetTexture("_MainTex", tex);
        mat.SetFloat("_Surface", 1f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static ParticleSystem Particles(string name, Transform parent, Color color,
        float rate, float minLife, float maxLife, float minSpeed, float maxSpeed,
        float minSize, float maxSize, float angle, float radius, Vector3 localPosition, Vector3 localEuler)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localEulerAngles = localEuler;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = color;
        main.maxParticles = 220;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = angle;
        shape.radius = radius;
        var lifetime = ps.colorOverLifetime;
        lifetime.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.8f, .18f), new GradientAlphaKey(0f, 1f) });
        lifetime.color = new ParticleSystem.MinMaxGradient(gradient);
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = SoftMaterial();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return ps;
    }

    private static void Save(GameObject root)
    {
        Folder(Root + "/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/" + root.name + ".prefab");
        Object.DestroyImmediate(root);
    }

    public static void Build()
    {
        var bubbles = new GameObject("VFX_Concrete_Bubbles_Slump");
        Particles("Concrete bubbles", bubbles.transform, new Color(.68f, .68f, .62f),
            12f, .25f, .75f, .08f, .4f, .05f, .13f, 60f, .8f, Vector3.zero, new Vector3(-90f, 0f, 0f));
        Save(bubbles);

        var laser = new GameObject("VFX_Laser_Level_Beam");
        var line = laser.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = false;
        line.SetPosition(0, Vector3.zero);
        line.SetPosition(1, new Vector3(0f, 0f, 4f));
        line.startWidth = .018f;
        line.endWidth = .018f;
        var lineShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        var linePath = Root + "/Materials/LaserRed.mat";
        Folder(Root + "/Materials");
        var red = AssetDatabase.LoadAssetAtPath<Material>(linePath);
        if (red == null) { red = new Material(lineShader); AssetDatabase.CreateAsset(red, linePath); }
        red.SetColor("_BaseColor", new Color(1f, .015f, .006f));
        line.sharedMaterial = red;
        Save(laser);

        var wash = new GameObject("VFX_Wheel_Wash_Sprays");
        Particles("Left water jets", wash.transform, new Color(.75f, .9f, 1f),
            56f, .18f, .65f, 3f, 5f, .04f, .11f, 9f, .05f,
            new Vector3(-2.1f, .45f, 0f), new Vector3(0f, 72f, 0f));
        Particles("Right water jets", wash.transform, new Color(.75f, .9f, 1f),
            56f, .18f, .65f, 3f, 5f, .04f, .11f, 9f, .05f,
            new Vector3(2.1f, .45f, 0f), new Vector3(0f, -72f, 0f));
        Save(wash);

        var dust = new GameObject("VFX_Dust_Construction_Wind");
        Particles("Wind blown cement dust", dust.transform, new Color(.68f, .64f, .54f),
            15f, 2f, 4f, .3f, .9f, .4f, 1.15f, 45f, 1.5f,
            Vector3.zero, new Vector3(0f, 90f, 0f));
        Save(dust);

        var sparks = new GameObject("VFX_Grinding_Metal_Sparks");
        Particles("Grinding sparks", sparks.transform, new Color(1f, .34f, .04f),
            70f, .12f, .48f, 2f, 6f, .018f, .048f, 24f, .05f,
            Vector3.zero, new Vector3(-15f, 0f, 0f));
        Save(sparks);
    }
}
