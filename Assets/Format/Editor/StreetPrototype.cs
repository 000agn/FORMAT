using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class StreetPrototype
{
    private const string ScenePath = "Assets/Format/Scenes/LondonStreet.unity";
    private const string MaterialsPath = "Assets/Format/Scenes/Materials";

    public static void BuildWindows()
    {
        if (!File.Exists(ScenePath))
            CreateScene();

        Build(ScenePath, "Builds/Format/Format.exe");
    }

    internal static void Build(string scenePath, string outputPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = outputPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Format build ended with {report.summary.result}.");
    }

    private static void CreateScene()
    {
        Directory.CreateDirectory(MaterialsPath);
        AssetDatabase.Refresh();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.53f, 0.60f, 0.69f);

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(45, -35, 0);

        var street = new GameObject("London Street Greybox").transform;
        Material road = MakeMaterial("Road", new Color32(80, 93, 108, 255));
        Material pavement = MakeMaterial("Pavement", new Color32(153, 167, 177, 255));
        Material brick = MakeMaterial("Brick", new Color32(142, 101, 99, 255));
        Material stone = MakeMaterial("Stone", new Color32(133, 147, 165, 255));
        Material red = MakeMaterial("Bus Red", new Color32(204, 59, 69, 255));
        Material blue = MakeMaterial("Bus Windows", new Color32(41, 70, 88, 255));
        Material paint = MakeMaterial("Road Paint", new Color32(248, 214, 135, 255));

        Box(street, "Road", new Vector3(0, -0.25f, 16), new Vector3(26, 0.5f, 60), road);
        Box(street, "West pavement", new Vector3(-7, 0.08f, 16), new Vector3(2.8f, 0.16f, 60), pavement);
        Box(street, "East pavement", new Vector3(7, 0.08f, 16), new Vector3(2.8f, 0.16f, 60), pavement);
        Box(street, "South boundary", new Vector3(0, 2, -13), new Vector3(26, 4, 1), stone);
        Box(street, "Road closure", new Vector3(0, 2, 45), new Vector3(26, 4, 1), stone);
        for (int i = 0; i < 7; i++)
        {
            float z = -8 + i * 8;
            Box(street, "West terrace", new Vector3(-11, 3, z), new Vector3(5, 6, 7.8f), brick);
            Box(street, "East terrace", new Vector3(11, 3.5f, z), new Vector3(5, 7, 7.8f), stone);
            Box(street, "Lane dash", new Vector3(0, 0.012f, z + 2), new Vector3(0.16f, 0.02f, 2), paint, collidable: false);
        }

        Box(street, "Bus body", new Vector3(3.2f, 1.9f, 18), new Vector3(2.5f, 3.8f, 8), red);
        Box(street, "Bus window band", new Vector3(3.2f, 2.85f, 18), new Vector3(2.52f, 0.74f, 7.4f), blue, collidable: false);
        Box(street, "Jump block", new Vector3(-3.5f, 0.4f, 8), new Vector3(2, 0.8f, 2), stone);
        Box(street, "Landing block", new Vector3(-3.5f, 0.4f, 12), new Vector3(2, 0.8f, 2), stone);
        Box(street, "Road barrier", new Vector3(-2.5f, 0.55f, 25), new Vector3(4, 1.1f, 0.75f), paint);

        var player = new GameObject("Grunt");
        player.transform.position = new Vector3(0, 0.05f, -5);
        var movement = player.AddComponent<GruntController>();
        var capsule = player.GetComponent<CharacterController>();
        capsule.height = 1.8f;
        capsule.radius = 0.35f;
        capsule.center = new Vector3(0, 0.9f, 0);
        capsule.stepOffset = 0.25f;
        capsule.slopeLimit = 45;
        capsule.skinWidth = 0.04f;
        capsule.minMoveDistance = 0;

        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.gameObject.AddComponent<AudioListener>();
        camera.transform.SetParent(player.transform, false);
        camera.transform.localPosition = new Vector3(0, 1.65f, 0);
        camera.fieldOfView = 90;
        camera.nearClipPlane = 0.06f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(142, 184, 206, 255);

        var settings = ScriptableObject.CreateInstance<GruntMovementSettings>();
        AssetDatabase.CreateAsset(settings, "Assets/Format/Scenes/Grunt Movement.asset");
        var serialized = new SerializedObject(movement);
        serialized.FindProperty("settings").objectReferenceValue = settings;
        serialized.FindProperty("viewCamera").objectReferenceValue = camera;
        serialized.FindProperty("inputActions").objectReferenceValue =
            AssetDatabase.LoadMainAssetAtPath("Assets/Format/Input/GruntControls.inputactions");
        if (serialized.FindProperty("inputActions").objectReferenceValue == null)
            throw new InvalidOperationException("GruntControls did not import as an input asset.");
        serialized.ApplyModifiedPropertiesWithoutUndo();

        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException($"Could not save {ScenePath}.");
    }

    private static Material MakeMaterial(string name, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new InvalidOperationException("The URP Lit shader is unavailable.");
        var material = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(material, $"{MaterialsPath}/{name}.mat");
        return material;
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 scale,
        Material material, bool collidable = true)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = scale;
        cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!collidable)
            UnityEngine.Object.DestroyImmediate(cube.GetComponent<BoxCollider>());
    }
}
