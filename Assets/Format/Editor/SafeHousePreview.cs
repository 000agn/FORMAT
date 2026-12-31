using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class SafeHousePreview
{
    private const string Greybox = "Assets/Format/Scenes/LondonStreet.unity";
    private const string ScenePath = "Assets/Format/Scenes/SafeHouse.unity";
    private const string Art = "Assets/Format/Scenes/SafeHouseArt";

    public static void BuildWindows()
    {
        if (!File.Exists(ScenePath))
            CreateRoom();
        SetLabelFont();
        StreetPrototype.Build(ScenePath, "Builds/FormatSafeHouse/Format.exe");
    }

    private static void SetLabelFont()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            throw new InvalidOperationException("Unity's built-in sign font is unavailable.");
        bool changed = false;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (TextMesh label in root.GetComponentsInChildren<TextMesh>(true))
            {
                if (label.font != null)
                    continue;
                label.font = font;
                label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                changed = true;
            }
        }
        if (changed && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the Safe House signs.");
    }

    private static void CreateRoom()
    {
        Directory.CreateDirectory(Art);
        AssetDatabase.Refresh();
        var source = EditorSceneManager.OpenScene(Greybox);
        GameObject originalPlayer = GameObject.Find("Grunt");
        if (originalPlayer == null)
            throw new InvalidOperationException("The movement test scene needs its Grunt player.");

        var room = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        EditorSceneManager.SetActiveScene(room);
        GameObject player = UnityEngine.Object.Instantiate(originalPlayer);
        player.name = "Grunt";
        player.transform.SetPositionAndRotation(new Vector3(-3.2f, 0.05f, -6.25f), Quaternion.Euler(0, 18, 0));
        EditorSceneManager.CloseScene(source, true);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.41f, 0.46f, 0.55f);
        var root = new GameObject("Safe House").transform;
        var concrete = MakeMaterial("Blue concrete", new Color32(77, 93, 105, 255));
        var panel = MakeMaterial("Painted panels", new Color32(107, 122, 121, 255));
        var floor = MakeMaterial("Service floor", new Color32(69, 77, 80, 255));
        var steel = MakeMaterial("Dark steel", new Color32(37, 47, 53, 255));
        var olive = MakeMaterial("Olive field kit", new Color32(71, 77, 61, 255));
        var wood = MakeMaterial("Workbench top", new Color32(116, 82, 58, 255));
        var skin = MakeMaterial("Trader skin", new Color32(148, 106, 81, 255));
        var amber = MakeMaterial("Amber work lights", new Color32(255, 175, 81, 255), true);
        var cyan = MakeMaterial("Vault status lights", new Color32(72, 232, 241, 255), true);
        var red = MakeMaterial("Access warning lights", new Color32(249, 82, 51, 255), true);

        // The two entry openings end a few metres beyond the playable room.
        Block(root, "Floor", 0, -0.24f, 0, 16.5f, 0.48f, 16.5f, floor, true);
        Block(root, "Ceiling", 0, 4.7f, 0, 16.5f, 0.45f, 16.5f, concrete, true);
        Block(root, "South wall", 0, 2.2f, -8, 16.5f, 4.4f, 0.45f, concrete, true);
        Block(root, "West wall", -8, 2.2f, 0, 0.45f, 4.4f, 16.5f, concrete, true);
        Block(root, "East wall south", 8, 2.2f, -2.25f, 0.45f, 4.4f, 11.5f, concrete, true);
        Block(root, "East wall north", 8, 2.2f, 6.75f, 0.45f, 4.4f, 2.5f, concrete, true);
        Block(root, "North wall west", -4.9f, 2.2f, 8, 6.2f, 4.4f, 0.45f, concrete, true);
        Block(root, "North wall east", 4.9f, 2.2f, 8, 6.2f, 4.4f, 0.45f, concrete, true);
        Block(root, "Maintenance lintel", 0, 3.65f, 8, 3.6f, 1.5f, 0.55f, steel, true);
        Block(root, "Vestibule floor", 0, -0.24f, 9.65f, 3.65f, 0.48f, 3.3f, floor, true);
        Block(root, "Vestibule roof", 0, 3.16f, 9.65f, 3.65f, 0.4f, 3.3f, concrete, true);
        Block(root, "Vestibule left", -1.81f, 1.5f, 9.65f, 0.34f, 3, 3.3f, concrete, true);
        Block(root, "Vestibule right", 1.81f, 1.5f, 9.65f, 0.34f, 3, 3.3f, concrete, true);
        Block(root, "Maintenance shutter", 0, 1.5f, 11.25f, 3.4f, 3, 0.24f, steel, true);
        for (int i = 0; i < 8; i++)
            Block(root, "Shutter rib", 0, 0.25f + i * 0.33f, 11.11f, 3.3f, 0.055f, 0.045f, panel);
        Block(root, "Duct lintel", 8, 3.04f, 4.5f, 0.5f, 2.72f, 2.02f, steel, true);
        Block(root, "Duct floor", 9, -0.22f, 4.5f, 2.45f, 0.44f, 2, floor, true);
        Block(root, "Duct roof", 9, 1.65f, 4.5f, 2.45f, 0.32f, 2, steel, true);
        Block(root, "Duct rear", 10.18f, 0.85f, 4.5f, 0.24f, 1.7f, 2, steel, true);
        Block(root, "Duct side", 9, 0.85f, 3.51f, 2.45f, 1.7f, 0.22f, steel, true);
        Block(root, "Duct side", 9, 0.85f, 5.49f, 2.45f, 1.7f, 0.22f, steel, true);

        for (int i = 0; i < 7; i++)
        {
            float z = -6 + i * 2;
            Block(root, "Wall cladding", -7.75f, 1.32f, z, 0.12f, 2.34f, 1.89f, panel);
            Block(root, "Ceiling crossbeam", 0, 4.19f, z, 16, 0.33f, 0.22f, steel);
            Block(root, "Floor joint", 0, 0.004f, z, 16, 0.008f, 0.025f, steel);
        }
        Block(root, "Cable trunk", -4.5f, 4.0f, 0, 0.40f, 0.26f, 16, steel);
        Block(root, "Cable trunk", 4.5f, 4.0f, 0, 0.40f, 0.26f, 16, steel);
        Block(root, "Main approach stripe left", -1.75f, 0.009f, 5.7f, 0.075f, 0.015f, 4.5f, amber);
        Block(root, "Main approach stripe right", 1.75f, 0.009f, 5.7f, 0.075f, 0.015f, 4.5f, amber);
        Block(root, "Duct warning strip", 7.75f, 1.87f, 4.5f, 0.06f, 0.14f, 1.9f, red);
        Block(root, "Maintenance warning strip", 0, 3.18f, 7.69f, 3.5f, 0.10f, 0.08f, red);

        // A central island leaves walkable routes on all four sides.
        Block(root, "Vault plinth", 0, 0.08f, 0.40f, 3.6f, 0.16f, 2.7f, steel, true);
        Block(root, "Vault plinth light", 0, 0.115f, -0.97f, 3.4f, 0.09f, 0.04f, cyan);
        for (int rack = -1; rack <= 1; rack++)
        {
            float x = rack * 1.04f;
            Block(root, "Memory Vault rack", x, 1.26f, 0.40f, 0.96f, 2.22f, 1.03f, steel, true);
            Block(root, "Rear rack panel", x, 1.26f, 0.93f, 0.83f, 2.05f, 0.05f, panel);
            for (int slot = 0; slot < 8; slot++)
            {
                float y = 0.39f + slot * 0.229f;
                Block(root, "Server module", x, y, -0.137f, 0.81f, 0.17f, 0.055f, panel);
                Block(root, "Module lights", x - 0.25f, y, -0.173f, 0.21f, 0.038f, 0.018f, cyan);
            }
        }
        Block(root, "Vault header", 0, 2.43f, 0.40f, 3.12f, 0.30f, 1.11f, steel);
        Block(root, "Vault uplink screen", 0, 1.20f, 1.05f, 0.62f, 0.46f, 0.12f, cyan);
        Label(root, "MEMORY VAULT", 0, 2.45f, -0.178f, 0.18f);

        Workbench(root, -5.4f, 0.8f, steel, wood, olive, amber);
        Workbench(root, -5.4f, 3.0f, steel, wood, olive, amber);
        Label(root, "WORKBENCHES", -5.4f, 2.28f, 0.39f, 0.18f);
        Workbench(root, 5.15f, 0.9f, steel, panel, olive, amber);
        Block(root, "Upgrade display case", 5.15f, 1.69f, 0.94f, 1.05f, 0.66f, 0.25f, steel);
        Block(root, "Upgrade display", 5.15f, 1.69f, 0.799f, 0.88f, 0.45f, 0.04f, cyan);
        Label(root, "UPGRADES", 5.15f, 2.29f, 0.41f, 0.18f);
        Workbench(root, 4.75f, -3.85f, steel, wood, olive, amber);
        Label(root, "RAM TRADE", 4.75f, 2.27f, -4.28f, 0.18f);
        MakeTrader(root, 4.75f, -2.92f, olive, steel, skin);
        for (int i = 0; i < 4; i++)
        {
            Block(root, "RAM module tray", 4.10f + i * 0.15f, 1.20f, -4.03f, 0.12f, 0.044f, 0.25f, olive);
            Block(root, "RAM gold contacts", 4.10f + i * 0.15f, 1.225f, -4.12f, 0.12f, 0.010f, 0.045f, amber);
        }
        Block(root, "Left cover crate", -3.2f, 0.48f, 5.2f, 1.32f, 0.96f, 0.9f, olive, true);
        Block(root, "Right cover crate", 3.2f, 0.48f, 5.2f, 1.32f, 0.96f, 0.9f, olive, true);
        Label(root, "MAINTENANCE ACCESS", 0, 3.52f, 7.68f, 0.18f);
        // This sign faces the interior of the room, west of the duct.
        Label(root, "SERVICE DUCT", 7.72f, 2.22f, 4.5f, 0.16f).localRotation = Quaternion.Euler(0, 90, 0);

        LightAt(root, "Vault overhead", new Vector3(0, 3.92f, 0.5f), new Color32(157, 218, 255, 255), 6.8f, 11);
        LightAt(root, "Start bay overhead", new Vector3(-3.1f, 3.85f, -4.8f), new Color32(255, 222, 169, 255), 4.2f, 9);
        LightAt(root, "Workbench pool", new Vector3(-5.4f, 3.25f, 1.9f), new Color32(255, 182, 98, 255), 5.5f, 8);
        LightAt(root, "Armoury pool", new Vector3(4.9f, 3.31f, -1.1f), new Color32(255, 181, 103, 255), 5.5f, 8);
        LightAt(root, "North corridor light", new Vector3(0, 2.67f, 9.4f), new Color32(255, 114, 84, 255), 4.5f, 7);
        LightAt(root, "Duct light", new Vector3(8.1f, 1.32f, 4.5f), new Color32(235, 104, 77, 255), 2.6f, 4);

        root.gameObject.AddComponent<SafeHouseStronghold>();
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(room, ScenePath))
            throw new InvalidOperationException($"Could not save {ScenePath}.");
    }

    private static void Workbench(Transform parent, float x, float z, Material steel, Material top, Material kit, Material amber)
    {
        Block(parent, "Workbench top", x, 1.10f, z, 2.56f, 0.14f, 0.86f, top, true);
        Block(parent, "Workbench chassis", x, 0.52f, z, 2.26f, 1.02f, 0.69f, steel, true);
        Block(parent, "Drawer face", x, 0.79f, z - 0.36f, 2.07f, 0.25f, 0.05f, kit);
        Block(parent, "Drawer handle", x, 0.81f, z - 0.41f, 0.40f, 0.046f, 0.08f, top);
        Block(parent, "Spares case", x + 0.86f, 1.31f, z + 0.01f, 0.48f, 0.25f, 0.42f, kit);
        Block(parent, "Case label", x + 0.86f, 1.33f, z - 0.212f, 0.22f, 0.08f, 0.025f, amber);
    }

    private static void MakeTrader(Transform parent, float x, float z, Material olive, Material steel, Material skin)
    {
        var figure = new GameObject("RAM trader — static").transform;
        figure.SetParent(parent, false);
        figure.localPosition = new Vector3(x, 0, z);
        Block(figure, "Jacket", 0, 1.20f, 0, 0.55f, 0.60f, 0.30f, olive);
        Block(figure, "Field vest", 0, 1.20f, -0.16f, 0.46f, 0.44f, 0.16f, steel);
        Block(figure, "Head", 0, 1.65f, -0.015f, 0.27f, 0.32f, 0.25f, skin);
        Block(figure, "Knit cap", 0, 1.78f, -0.015f, 0.30f, 0.15f, 0.28f, olive);
        for (int side = -1; side <= 1; side += 2)
        {
            Block(figure, "Trouser leg", side * 0.13f, 0.47f, 0, 0.22f, 0.87f, 0.24f, steel);
            Block(figure, "Sleeve", side * 0.32f, 1.20f, -0.025f, 0.15f, 0.42f, 0.18f, olive)
                .localRotation = Quaternion.Euler(18, 0, side * 9);
            Block(figure, "Glove", side * 0.34f, 1.02f, -0.15f, 0.12f, 0.14f, 0.13f, steel);
        }
    }

    private static Transform Label(Transform parent, string caption, float x, float y, float z, float size)
    {
        var label = new GameObject(caption).AddComponent<TextMesh>();
        label.transform.SetParent(parent, false);
        label.transform.localPosition = new Vector3(x, y, z);
        label.text = caption;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontSize = 64;
        label.characterSize = size / 6.4f;
        label.color = new Color32(239, 240, 219, 255);
        return label.transform;
    }

    internal static void LightAt(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = position;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }

    internal static Material MakeMaterial(string name, Color color, bool glowing = false, string folder = Art)
    {
        string path = $"{folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        material.SetFloat("_Smoothness", 0.27f);
        if (glowing)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.38f);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    internal static Transform Block(Transform parent, string name, float x, float y, float z, float width,
        float height, float depth, Material material, bool solid = false)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.localPosition = new Vector3(x, y, z);
        block.transform.localScale = new Vector3(width, height, depth);
        block.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!solid)
            UnityEngine.Object.DestroyImmediate(block.GetComponent<BoxCollider>());
        return block.transform;
    }
}
