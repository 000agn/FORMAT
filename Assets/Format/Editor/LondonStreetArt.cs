using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LondonStreetArt
{
    private const string Greybox = "Assets/Format/Scenes/LondonStreet.unity";
    private const string London = "Assets/Format/Scenes/LondonStreetArt.unity";
    private const string ArtFolder = "Assets/Format/Scenes/LondonArt";

    public static void BuildWindows()
    {
        if (!File.Exists(London))
            CreateScene();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(London, true),
            new EditorBuildSettingsScene(Greybox, true)
        };
        StreetPrototype.Build(London, "Builds/FormatLondon/Format.exe");
    }

    private static void CreateScene()
    {
        Directory.CreateDirectory(ArtFolder);
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene(Greybox);
        var art = new GameObject("London street art pass").transform;
        var sky = new Color32(92, 124, 149, 255);
        Camera.main.backgroundColor = sky;
        RenderSettings.ambientLight = new Color32(102, 128, 160, 255);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = sky;
        RenderSettings.fogDensity = 0.021f;
        var sun = GameObject.Find("Sun").GetComponent<Light>();
        sun.color = new Color32(188, 212, 255, 255);
        sun.intensity = 0.95f;
        sun.transform.rotation = Quaternion.Euler(33, -55, 0);

        var brick = Material("Weathered brick", new Color32(105, 65, 59, 255), 0.19f);
        var warmBrick = Material("Lighter brick", new Color32(136, 83, 69, 255), 0.19f);
        var trim = Material("Pale stone", new Color32(156, 154, 139, 255), 0.22f);
        var frame = Material("Station green", new Color32(25, 68, 62, 255), 0.34f);
        var glass = Material("Blue glazing", new Color32(31, 56, 72, 255), 0.63f);
        var black = Material("Dark rubber", new Color32(30, 33, 34, 255), 0.26f);
        var surface = Material("Damp asphalt", new Color32(49, 61, 70, 255), 0.48f);
        var red = Material("Weathered bus red", new Color32(167, 40, 39, 255), 0.38f);
        var lamp = Material("Amber fixture", new Color32(255, 192, 100, 255), 0.48f, true);
        var steel = Material("Carbine steel", new Color32(72, 78, 83, 255), 0.5f);
        var flash = Material("Short muzzle flash", new Color32(255, 203, 100, 255), 0.4f, true);

        Transform street = GameObject.Find("London Street Greybox").transform;
        street.Find("Road").GetComponent<MeshRenderer>().sharedMaterial = surface;
        street.Find("Bus body").GetComponent<MeshRenderer>().sharedMaterial = red;
        street.Find("Bus window band").gameObject.SetActive(false);
        foreach (Transform piece in street)
        {
            if (piece.name == "West terrace")
                piece.GetComponent<MeshRenderer>().sharedMaterial = brick;
        }

        DressShopfront(art, 0, brick, warmBrick, trim, frame, glass, lamp);
        DressShopfront(art, 8, brick, warmBrick, trim, frame, glass, lamp);
        DressBus(art, red, glass, black, steel, lamp);
        EquipRifle(Camera.main.transform, black, steel, flash);

        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, London))
            throw new InvalidOperationException($"Could not save {London}.");
    }

    private static void DressShopfront(Transform parent, float z, Material brick, Material warmBrick,
        Material trim, Material frame, Material glass, Material lamp)
    {
        for (int row = 0; row < 8; row++)
        {
            for (int column = 0; column < 14; column++)
            {
                float brickZ = z - 3.55f + column * 0.52f + (row % 2) * 0.24f;
                Part(parent, "Brick relief", new Vector3(-8.47f, 2.7f + row * 0.4f, brickZ),
                    new Vector3(0.10f, 0.35f, 0.47f), (column * 3 + row) % 5 == 0 ? warmBrick : brick);
            }
        }

        Part(parent, "Shop frame", new Vector3(-8.32f, 1.35f, z), new Vector3(0.36f, 2.4f, 6.2f), frame);
        Part(parent, "Stone fascia", new Vector3(-8.26f, 2.62f, z), new Vector3(0.55f, 0.25f, 6.6f), trim);
        Part(parent, "Cornice", new Vector3(-8.29f, 3.05f, z), new Vector3(0.5f, 0.17f, 7.3f), trim);
        for (int i = -1; i <= 1; i++)
        {
            float windowZ = z + i * 1.93f;
            Part(parent, "Shop glass", new Vector3(-8.125f, 1.41f, windowZ), new Vector3(0.04f, 1.65f, 1.57f), glass);
            Part(parent, "Window sill", new Vector3(-8.09f, 0.53f, windowZ), new Vector3(0.38f, 0.15f, 1.73f), trim);
            Part(parent, "Upper stone surround", new Vector3(-8.37f, 4.23f, windowZ), new Vector3(0.37f, 1.66f, 1.36f), trim);
            Part(parent, "Upper window", new Vector3(-8.17f, 4.24f, windowZ), new Vector3(0.13f, 1.27f, 0.99f), glass);
        }

        Part(parent, "Warm wall light", new Vector3(-7.96f, 2.46f, z + 2.88f), new Vector3(0.18f, 0.24f, 0.19f), lamp);
        var light = new GameObject("Shopfront light").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = new Vector3(-7.65f, 2.37f, z + 2.88f);
        light.type = LightType.Point;
        light.color = new Color32(255, 178, 93, 255);
        light.intensity = 4f;
        light.range = 5.2f;
    }

    private static void DressBus(Transform parent, Material red, Material glass, Material black, Material steel, Material lamp)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < 5; i++)
                    Part(parent, "Bus side window", new Vector3(3.2f + side * 1.27f, 1.78f + row * 1.33f, 15.0f + i * 1.45f),
                        new Vector3(0.045f, 0.82f, 1.17f), glass);
            }

            foreach (float z in new[] { 15.55f, 20.20f })
            {
                var tyre = Part(parent, "Bus tyre", new Vector3(3.2f + side * 1.24f, 0.48f, z),
                    new Vector3(0.96f, 0.16f, 0.96f), black, PrimitiveType.Cylinder);
                tyre.localRotation = Quaternion.Euler(0, 0, 90);
            }

            Part(parent, "Bus headlight", new Vector3(3.2f + side * 0.94f, 0.72f, 13.98f),
                new Vector3(0.27f, 0.17f, 0.06f), lamp);
        }

        Part(parent, "Front lower glazing", new Vector3(3.2f, 1.76f, 13.99f), new Vector3(2.16f, 0.88f, 0.06f), glass);
        Part(parent, "Front upper glazing", new Vector3(3.2f, 3.09f, 13.99f), new Vector3(2.16f, 0.88f, 0.06f), glass);
        Part(parent, "Bus bumper", new Vector3(3.2f, 0.37f, 13.93f), new Vector3(2.54f, 0.23f, 0.19f), steel);
        Part(parent, "Roof cap", new Vector3(3.2f, 3.82f, 18), new Vector3(2.58f, 0.10f, 8.06f), red);
    }

    private static void EquipRifle(Transform camera, Material polymer, Material steel, Material flashMaterial)
    {
        Transform rifle = new GameObject("Grunt — C8-inspired carbine").transform;
        rifle.SetParent(camera, false);
        rifle.localPosition = new Vector3(0.24f, -0.30f, 0.43f);
        rifle.localRotation = Quaternion.Euler(-4, -9, 0);
        Part(rifle, "Receiver", Vector3.zero, new Vector3(0.069f, 0.104f, 0.25f), steel);
        Part(rifle, "Handguard", new Vector3(0, 0.01f, 0.216f), new Vector3(0.071f, 0.071f, 0.204f), polymer);
        Part(rifle, "Stock", new Vector3(0, -0.005f, -0.207f), new Vector3(0.054f, 0.077f, 0.17f), polymer);
        Part(rifle, "Stock pad", new Vector3(0, -0.019f, -0.299f), new Vector3(0.065f, 0.126f, 0.028f), polymer);
        Part(rifle, "Grip", new Vector3(0, -0.089f, -0.076f), new Vector3(0.047f, 0.098f, 0.044f), polymer)
            .localRotation = Quaternion.Euler(17, 0, 0);
        Part(rifle, "Barrel", new Vector3(0, 0.016f, 0.354f), new Vector3(0.024f, 0.059f, 0.024f), steel, PrimitiveType.Cylinder)
            .localRotation = Quaternion.Euler(90, 0, 0);
        Part(rifle, "Iron front sight", new Vector3(0, 0.051f, 0.30f), new Vector3(0.027f, 0.067f, 0.024f), steel);
        Part(rifle, "Iron rear sight", new Vector3(0, 0.065f, -0.086f), new Vector3(0.039f, 0.031f, 0.025f), steel);

        Transform magazine = new GameObject("Magazine").transform;
        magazine.SetParent(rifle, false);
        magazine.localPosition = new Vector3(0, -0.088f, 0.062f);
        Part(magazine, "Upper magazine", Vector3.zero, new Vector3(0.039f, 0.085f, 0.068f), steel);
        Part(magazine, "Curved lower magazine", new Vector3(0, -0.06f, 0.009f), new Vector3(0.04f, 0.071f, 0.066f), steel)
            .localRotation = Quaternion.Euler(-15, 0, 0);

        Transform flash = Part(rifle, "Reusable muzzle flash", new Vector3(0, 0.016f, 0.455f),
            new Vector3(0.075f, 0.075f, 0.17f), flashMaterial, PrimitiveType.Sphere);
        flash.gameObject.SetActive(false);
        var sparks = new GameObject("Pooled impact sparks").AddComponent<ParticleSystem>();
        var main = sparks.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;
        var emission = sparks.emission;
        emission.enabled = false;
        var sparkShape = sparks.shape;
        sparkShape.enabled = false;
        var renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = flash.GetComponent<MeshFilter>().sharedMesh;
        renderer.sharedMaterial = flashMaterial;

        const string settingsPath = ArtFolder + "/Grunt Carbine.asset";
        var settings = AssetDatabase.LoadAssetAtPath<RifleSettings>(settingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<RifleSettings>();
            AssetDatabase.CreateAsset(settings, settingsPath);
        }

        var rifleComponent = rifle.gameObject.AddComponent<GruntRifle>();
        var serialized = new SerializedObject(rifleComponent);
        serialized.FindProperty("settings").objectReferenceValue = settings;
        serialized.FindProperty("player").objectReferenceValue = camera.GetComponentInParent<GruntController>();
        serialized.FindProperty("muzzleFlash").objectReferenceValue = flash.gameObject;
        serialized.FindProperty("magazine").objectReferenceValue = magazine;
        serialized.FindProperty("impacts").objectReferenceValue = sparks;
        serialized.FindProperty("loadedRounds").intValue = settings.magazineSize;
        serialized.FindProperty("reserveRounds").intValue = settings.startingReserve;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Material Material(string name, Color color, float smoothness, bool glowing = false)
    {
        string path = $"{ArtFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        material.SetFloat("_Smoothness", smoothness);
        if (glowing)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 2.7f);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Transform Part(Transform parent, string name, Vector3 position, Vector3 size,
        Material material, PrimitiveType shape = PrimitiveType.Cube)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
        return part.transform;
    }
}
