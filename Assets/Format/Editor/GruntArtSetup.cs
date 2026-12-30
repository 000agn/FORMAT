using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal static class GruntArtSetup
{
    private const string Art = "Assets/Format/GruntArt";

    public static void Equip(GameObject grunt)
    {
        var textureImporter = (TextureImporter)AssetImporter.GetAtPath(Art + "/SAS_Palette.png");
        if (textureImporter.filterMode != FilterMode.Point ||
            textureImporter.textureCompression != TextureImporterCompression.Uncompressed)
        {
            textureImporter.filterMode = FilterMode.Point;
            textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
            textureImporter.mipmapEnabled = false;
            textureImporter.SaveAndReimport();
        }
        var rigImporter = (ModelImporter)AssetImporter.GetAtPath(Art + "/SAS_Soldier.fbx");
        if (rigImporter.animationType != ModelImporterAnimationType.Human)
        {
            rigImporter.animationType = ModelImporterAnimationType.Human;
            rigImporter.SaveAndReimport();
        }

        Texture2D palette = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/SAS_Palette.png");
        Material matte = PaletteMaterial("SAS Matte", palette, 0.21f);
        Material gloss = PaletteMaterial("SAS Gloss", palette, 0.67f);
        GameObject soldier = ImportModel("SAS_Soldier", matte, gloss);
        soldier.name = "Grunt character art";
        FitSoldier(soldier.transform);
        const string prefabPath = Art + "/Grunt Character Art.prefab";
        PrefabUtility.SaveAsPrefabAsset(soldier, prefabPath);
        soldier.transform.SetParent(grunt.transform, false);
        foreach (Renderer renderer in soldier.GetComponentsInChildren<Renderer>(true))
            renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;

        SaveProp("SAS_Grenade", "Grunt Grenade Art", matte, gloss);
        SaveProp("SAS_Bayonet", "Grunt Bayonet Art", matte, gloss);
        var movement = grunt.GetComponent<GruntController>();
        Camera view = grunt.GetComponentInChildren<Camera>();
        const string carbinePath = "Assets/Format/Scenes/LondonArt/Grunt Carbine.asset";
        RifleSettings carbine = AssetDatabase.LoadAssetAtPath<RifleSettings>(carbinePath);
        var gruntRifle = EquipRifle(view, movement, "SAS_Rifle", Art, matte, gloss, carbine);

        const string trooperArt = "Assets/Format/TrooperArt";
        var trooperTexture = (TextureImporter)AssetImporter.GetAtPath(trooperArt + "/Trooper_Texture.png");
        if (trooperTexture.textureCompression != TextureImporterCompression.Uncompressed)
        {
            trooperTexture.textureCompression = TextureImporterCompression.Uncompressed;
            trooperTexture.SaveAndReimport();
        }
        var trooperRig = (ModelImporter)AssetImporter.GetAtPath(trooperArt + "/Trooper_Soldier.fbx");
        if (trooperRig.animationType != ModelImporterAnimationType.Human)
        {
            trooperRig.animationType = ModelImporterAnimationType.Human;
            trooperRig.SaveAndReimport();
        }
        Texture2D trooperPalette = AssetDatabase.LoadAssetAtPath<Texture2D>(trooperArt + "/Trooper_Texture.png");
        Material trooperMatte = PaletteMaterial("Trooper Matte", trooperPalette, 0.24f, trooperArt);
        Material trooperGloss = PaletteMaterial("Trooper Gloss", trooperPalette, 0.62f, trooperArt);
        GameObject trooper = ImportModel("Trooper_Soldier", trooperMatte, trooperGloss, trooperArt);
        trooper.name = "Trooper character art";
        FitSoldier(trooper.transform);
        trooper.transform.SetParent(grunt.transform, false);
        foreach (Renderer renderer in trooper.GetComponentsInChildren<Renderer>(true))
            renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;

        RifleSettings battleRifle = AssetDatabase.LoadAssetAtPath<RifleSettings>(trooperArt + "/Trooper Battle Rifle.asset");
        if (battleRifle == null)
        {
            battleRifle = ScriptableObject.CreateInstance<RifleSettings>();
            battleRifle.magazineSize = 32;
            battleRifle.startingReserve = 128;
            battleRifle.burstSize = 4;
            battleRifle.burstRecovery = 0.19f;
            battleRifle.roundsPerMinute = 780;
            battleRifle.reloadSeconds = 1.55f;
            battleRifle.pitchKick = 0.23f;
            battleRifle.range = 105f;
            battleRifle.modelKick = 0.030f;
            AssetDatabase.CreateAsset(battleRifle, trooperArt + "/Trooper Battle Rifle.asset");
        }
        var trooperRifle = EquipRifle(view, movement, "Trooper_BattleRifle", trooperArt, trooperMatte, trooperGloss, battleRifle);
        var selector = grunt.AddComponent<PlayerClassSelect>();
        var classData = new SerializedObject(selector);
        classData.FindProperty("movement").objectReferenceValue = movement;
        classData.FindProperty("view").objectReferenceValue = view;

        SetKit(classData.FindProperty("grunt"), soldier, gruntRifle,
            ViewProp("SAS_Grenade", Art, matte, gloss, view, false),
            ViewProp("SAS_Bayonet", Art, matte, gloss, view, true));
        SetKit(classData.FindProperty("trooper"), trooper, trooperRifle,
            ViewProp("Trooper_Medkit", trooperArt, trooperMatte, trooperGloss, view, false),
            ViewProp("Trooper_Bayonet", trooperArt, trooperMatte, trooperGloss, view, true));
        classData.ApplyModifiedPropertiesWithoutUndo();
        var trooperAnimator = trooper.GetComponentInChildren<Animator>();
        Debug.Log($"Trooper art equipped. Humanoid avatar valid: {trooperAnimator != null && trooperAnimator.avatar != null && trooperAnimator.avatar.isValid && trooperAnimator.avatar.isHuman}.");

        var animator = soldier.GetComponentInChildren<Animator>();
        Debug.Log($"Grunt art equipped. Humanoid avatar valid: {animator != null && animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman}.");
    }

    private static void FitSoldier(Transform soldier)
    {
        Bounds bounds = ModelBounds(soldier);
        float scale = 1.79f / bounds.size.y;
        soldier.localScale *= scale;
        soldier.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * scale;
    }

    private static void SetKit(SerializedProperty kit, GameObject character, GruntRifle rifle,
        Transform utility, Transform knife)
    {
        kit.FindPropertyRelative("character").objectReferenceValue = character;
        kit.FindPropertyRelative("rifle").objectReferenceValue = rifle;
        kit.FindPropertyRelative("utility").objectReferenceValue = utility;
        kit.FindPropertyRelative("knife").objectReferenceValue = knife;
    }

    private static Transform ViewProp(string file, string folder, Material matte, Material gloss, Camera view, bool knife)
    {
        GameObject prop = ImportModel(file, matte, gloss, folder);
        Bounds bounds = ModelBounds(prop.transform);
        float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        float scale = (knife ? 0.34f : 0.22f) / longest;
        var holder = new GameObject(file + " first-person holder").transform;
        holder.SetParent(view.transform, false);
        holder.localPosition = new Vector3(0.235f, -0.245f, 0.49f);
        Quaternion angle = knife
            ? Quaternion.Euler(-19f, bounds.size.x > bounds.size.z ? -52f : 18f, -31f)
            : Quaternion.Euler(-12f, -22f, -8f);
        prop.transform.SetParent(holder, false);
        prop.transform.SetLocalPositionAndRotation(angle * (-bounds.center * scale), angle);
        prop.transform.localScale *= scale;
        holder.gameObject.SetActive(false);
        return holder;
    }

    private static GruntRifle EquipRifle(Camera view, GruntController grunt, string file, string folder,
        Material matte, Material gloss, RifleSettings settings)
    {

        var holder = new GameObject(file + " first-person rifle").transform;
        holder.SetParent(view.transform, false);
        holder.SetLocalPositionAndRotation(new Vector3(0.265f, -0.267f, 0.49f), Quaternion.Euler(-3, -7, 0));

        GameObject rifle = ImportModel(file, matte, gloss, folder);
        Transform muzzle = FindNode(rifle, "Muzzle");
        if (muzzle == null)
            throw new InvalidOperationException("The supplied rifle is missing its Muzzle marker.");
        NormalizeRifle(rifle.transform, muzzle, holder);
        Transform magazine = FindNode(rifle, "Magazine");

        Material effects = AssetDatabase.LoadAssetAtPath<Material>("Assets/Format/Scenes/LondonArt/Short muzzle flash.mat");
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "Reusable muzzle flash";
        flash.transform.SetParent(holder, false);
        flash.transform.position = muzzle.position + holder.forward * 0.055f;
        flash.transform.localScale = new Vector3(0.07f, 0.07f, 0.17f);
        Object.DestroyImmediate(flash.GetComponent<Collider>());
        flash.GetComponent<MeshRenderer>().sharedMaterial = effects;
        flash.SetActive(false);

        var sparks = new GameObject("Grunt rifle impact sparks").AddComponent<ParticleSystem>();
        var main = sparks.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;
        var emission = sparks.emission;
        emission.enabled = false;
        var shape = sparks.shape;
        shape.enabled = false;
        var renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = flash.GetComponent<MeshFilter>().sharedMesh;
        renderer.sharedMaterial = effects;

        Material reloadMaterial = SafeHousePreview.MakeMaterial("Viewmodel reload prop",
            new Color32(42, 47, 52, 255), folder: TubeStationPreview.Art);
        var reloadProp = new GameObject("Reload magazine and support glove").transform;
        reloadProp.SetParent(holder, false);
        SafeHousePreview.Block(reloadProp, "Spare magazine", 0, 0.032f, 0, 0.056f, 0.17f, 0.072f, reloadMaterial);
        SafeHousePreview.Block(reloadProp, "Support glove", -0.037f, -0.025f, -0.009f, 0.079f, 0.067f, 0.092f, reloadMaterial);
        SafeHousePreview.Block(reloadProp, "Sleeve", -0.085f, -0.083f, -0.030f, 0.071f, 0.145f, 0.079f, reloadMaterial)
            .localRotation = Quaternion.Euler(0, 0, -33f);
        reloadProp.gameObject.SetActive(false);

        GruntRifle controller = holder.gameObject.AddComponent<GruntRifle>();
        var data = new SerializedObject(controller);
        data.FindProperty("model").objectReferenceValue = rifle;
        data.FindProperty("reloadMagazine").objectReferenceValue = reloadProp;
        data.FindProperty("settings").objectReferenceValue = settings;
        data.FindProperty("player").objectReferenceValue = grunt;
        data.FindProperty("muzzleFlash").objectReferenceValue = flash;
        data.FindProperty("magazine").objectReferenceValue = magazine;
        data.FindProperty("impacts").objectReferenceValue = sparks;
        data.FindProperty("loadedRounds").intValue = settings.magazineSize;
        data.FindProperty("reserveRounds").intValue = settings.startingReserve;
        data.ApplyModifiedPropertiesWithoutUndo();
        return controller;
    }

    private static void NormalizeRifle(Transform rifle, Transform muzzle, Transform holder)
    {
        Bounds bounds = ModelBounds(rifle);
        Vector3 muzzleOffset = muzzle.position - bounds.center;
        bool isXAxis = bounds.size.x > bounds.size.z;
        Vector3 forward = isXAxis ? Vector3.right * Mathf.Sign(muzzleOffset.x) : Vector3.forward * Mathf.Sign(muzzleOffset.z);
        Quaternion rotation = Quaternion.Inverse(Quaternion.LookRotation(forward, Vector3.up));
        float size = isXAxis ? bounds.size.x : bounds.size.z;
        float scale = 0.78f / size;
        rifle.SetParent(holder, false);
        rifle.SetLocalPositionAndRotation(rotation * (-bounds.center * scale), rotation);
        rifle.localScale *= scale;
    }

    private static GameObject ImportModel(string file, Material matte, Material gloss, string folder = Art)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{file}.fbx");
        if (asset == null)
            throw new InvalidOperationException($"Missing imported Grunt asset {file}.");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
                slots[i] = slots[i] != null && slots[i].name.Contains("Gloss", StringComparison.OrdinalIgnoreCase)
                    ? gloss : matte;
            renderer.sharedMaterials = slots;
        }
        return model;
    }

    private static void SaveProp(string source, string name, Material matte, Material gloss)
    {
        GameObject model = ImportModel(source, matte, gloss);
        model.name = name;
        PrefabUtility.SaveAsPrefabAsset(model, $"{Art}/{name}.prefab");
        Object.DestroyImmediate(model);
    }

    private static Bounds ModelBounds(Transform model)
    {
        Renderer[] parts = model.GetComponentsInChildren<Renderer>(true);
        if (parts.Length == 0)
            throw new InvalidOperationException($"No meshes were imported for {model.name}.");
        Bounds bounds = parts[0].bounds;
        foreach (Renderer part in parts)
            bounds.Encapsulate(part.bounds);
        return bounds;
    }

    private static Transform FindNode(GameObject model, string name)
    {
        return Array.Find(model.GetComponentsInChildren<Transform>(true),
            node => node.name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private static Material PaletteMaterial(string name, Texture2D palette, float smoothness, string folder = Art)
    {
        string path = $"{folder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", palette);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }
}
