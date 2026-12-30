using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SafeHousePreview;

public static class RailCrossingPreview
{
    private const string SafeHouseScene = "Assets/Format/Scenes/SafeHouse.unity";
    private const string CrossingScene = "Assets/Format/Scenes/SafeHouseRailCrossing.unity";
    private const string CrossingArt = "Assets/Format/Scenes/RailCrossingArt";

    public static void BuildWindows()
    {
        if (!File.Exists(CrossingScene))
            CreateCrossing();
        StreetPrototype.Build(CrossingScene, "Builds/FormatRailCrossing/Format.exe");
    }

    private static void CreateCrossing()
    {
        Directory.CreateDirectory(CrossingArt);
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene(SafeHouseScene);
        Transform safeHouse = GameObject.Find("Safe House").transform;
        Transform shutter = safeHouse.Find("Maintenance shutter");
        if (shutter == null)
            throw new InvalidOperationException("The Safe House maintenance exit could not be located.");
        shutter.gameObject.SetActive(false);
        foreach (Transform part in safeHouse)
        {
            if (part.name == "Shutter rib")
                part.gameObject.SetActive(false);
        }

        var railway = new GameObject("Railway crossing").transform;
        Material concrete = MakeMaterial("Tunnel concrete", new Color32(91, 103, 108, 255), folder: CrossingArt);
        Material cladding = MakeMaterial("Blue tunnel panels", new Color32(64, 80, 90, 255), folder: CrossingArt);
        Material ballast = MakeMaterial("Ballast", new Color32(55, 55, 55, 255), folder: CrossingArt);
        Material sleepers = MakeMaterial("Concrete sleepers", new Color32(106, 102, 94, 255), folder: CrossingArt);
        Material steel = MakeMaterial("Rail steel", new Color32(113, 123, 128, 255), folder: CrossingArt);
        steel.SetFloat("_Smoothness", 0.60f);
        Material dark = MakeMaterial("Rail fixings", new Color32(38, 44, 50, 255), folder: CrossingArt);
        Material walkway = MakeMaterial("Crossing deck", new Color32(105, 112, 114, 255), folder: CrossingArt);
        Material stripe = MakeMaterial("Crossing yellow", new Color32(228, 184, 72, 255), folder: CrossingArt);
        Material whiteLight = MakeMaterial("Crossing strip light", new Color32(174, 224, 245, 255), true, CrossingArt);
        Material redLight = MakeMaterial("Signal red", new Color32(241, 74, 56, 255), true, CrossingArt);

        const float nearTrack = 15.0f;
        const float farTrack = 19.4f;
        Block(railway, "Rail bed", 0, -0.43f, 17.2f, 36, 0.44f, 8.40f, ballast, true);
        Block(railway, "Near service platform", 0, -0.23f, 12.16f, 36, 0.46f, 1.9f, concrete, true);
        Block(railway, "Far service platform", 0, -0.23f, 22.70f, 36, 0.46f, 2.60f, concrete, true);
        Block(railway, "Doorway threshold", 0, -0.15f, 11.28f, 3.6f, 0.3f, 0.45f, walkway, true);
        Block(railway, "North retaining wall", 0, 2.1f, 24.03f, 36, 4.2f, 0.38f, concrete, true);
        Block(railway, "South retaining wall west", -9.95f, 2.1f, 11.13f, 16.1f, 4.2f, 0.34f, concrete, true);
        Block(railway, "South retaining wall east", 9.95f, 2.1f, 11.13f, 16.1f, 4.2f, 0.34f, concrete, true);
        Block(railway, "Tunnel roof", 0, 4.55f, 17.55f, 36, 0.62f, 13.2f, concrete, true);
        Block(railway, "North bevel", 0, 4.05f, 23.35f, 36, 0.55f, 1.6f, cladding)
            .localRotation = Quaternion.Euler(-32, 0, 0);
        Block(railway, "South bevel", 0, 4.05f, 11.75f, 36, 0.55f, 1.6f, cladding)
            .localRotation = Quaternion.Euler(32, 0, 0);

        for (int bay = -3; bay <= 3; bay++)
        {
            float x = bay * 4.8f;
            Block(railway, "Overhead rib", x, 4.06f, 17.56f, 0.25f, 0.31f, 12.55f, cladding);
            Block(railway, "Far wall panel", x, 1.05f, 23.80f, 4.60f, 1.54f, 0.11f, cladding);
            if (bay != 0)
                Block(railway, "Near wall panel", x, 1.05f, 11.34f, 4.60f, 1.54f, 0.11f, cladding);
        }
        Block(railway, "North cable tray", 0, 2.85f, 23.74f, 35.8f, 0.16f, 0.18f, dark);
        Block(railway, "North cable run", 0, 2.72f, 23.68f, 35.8f, 0.055f, 0.06f, steel);
        Block(railway, "Near platform edge stripe", 0, 0.008f, 12.98f, 35.8f, 0.018f, 0.09f, stripe);
        Block(railway, "Far platform edge stripe", 0, 0.008f, 21.50f, 35.8f, 0.018f, 0.09f, stripe);

        // Rails follow the Underground twin running rails plus two conductor rails.
        BuildTrack(railway, "Track 1", nearTrack, 1, steel, dark, sleepers);
        BuildTrack(railway, "Track 2", farTrack, -1, steel, dark, sleepers);

        Block(railway, "Crossing walking surface", 0, -0.105f, 17.2f, 2.9f, 0.21f, 8.6f, walkway, true);
        for (int plank = 0; plank < 21; plank++)
        {
            float z = 13.05f + plank * 0.41f;
            Block(railway, "Crossing deck joint", 0, 0.005f, z, 2.86f, 0.01f, 0.026f, dark);
        }
        Block(railway, "Crossing left edge", -1.42f, 0.014f, 17.2f, 0.08f, 0.025f, 8.64f, stripe);
        Block(railway, "Crossing right edge", 1.42f, 0.014f, 17.2f, 0.08f, 0.025f, 8.64f, stripe);
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 16.9f;
            Block(railway, "Dark tunnel end", side * 17.92f, 1.98f, 17.55f, 0.3f, 4.4f, 13.0f, dark, true);
            Block(railway, "Tunnel centre pier", x, 1.92f, 17.22f, 0.52f, 3.84f, 1.0f, cladding);
            Block(railway, "Tunnel opening header", x, 3.79f, 17.22f, 0.60f, 0.56f, 8.9f, cladding);
            Block(railway, "Signal mast", side * 4.7f, 1.02f, 17.22f, 0.13f, 2.10f, 0.16f, dark);
            Block(railway, "Signal housing", side * 4.7f, 2.06f, 17.22f, 0.32f, 0.48f, 0.27f, dark);
            Block(railway, "Signal aspect", side * 4.7f, 2.12f, 17.066f, 0.16f, 0.15f, 0.03f, redLight);
            Block(railway, "Track strip fixture", side * 7.2f, 4.02f, 17.3f, 2.05f, 0.055f, 0.17f, whiteLight);
            LightAt(railway, "Track working light", new Vector3(side * 7.2f, 3.70f, 17.3f),
                new Color32(164, 205, 239, 255), 5, 11);
        }
        Block(railway, "Crossing fixture", 0, 3.97f, 17.3f, 2.3f, 0.08f, 0.20f, whiteLight);
        LightAt(railway, "Crossing working light", new Vector3(0, 3.7f, 17.3f),
            new Color32(199, 230, 255, 255), 7.5f, 10);
        LightAt(railway, "Safe House threshold light", new Vector3(0, 2.6f, 12.1f),
            new Color32(255, 187, 111, 255), 3.5f, 5.5f);

        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, CrossingScene))
            throw new InvalidOperationException($"Could not save {CrossingScene}.");
    }

    internal static void BuildTrack(Transform parent, string name, float centre, float side, Material steel,
        Material dark, Material sleepers, bool hasCrossing = true, float railLength = 35.6f)
    {
        var track = new GameObject(name).transform;
        track.SetParent(parent, false);
        int lastSleeper = Mathf.FloorToInt(railLength / 2f / 0.72f);
        for (int i = -lastSleeper; i <= lastSleeper; i++)
        {
            float x = i * 0.72f;
            if (hasCrossing && Mathf.Abs(x) < 1.55f)
                continue;
            Block(track, "Sleeper", x, -0.16f, centre + side * 0.11f, 0.25f, 0.10f, 2.79f, sleepers);
            Block(track, "Left rail seat", x, -0.103f, centre - 0.718f, 0.25f, 0.038f, 0.24f, dark);
            Block(track, "Right rail seat", x, -0.103f, centre + 0.718f, 0.25f, 0.038f, 0.24f, dark);
        }
        foreach (float offset in new[] { -0.718f, 0.718f })
        {
            float z = centre + offset;
            Block(track, "Running rail web", 0, -0.056f, z, railLength, 0.11f, 0.045f, dark);
            Block(track, "Running rail head", 0, 0.007f, z, railLength, 0.039f, 0.073f, steel);
        }
        foreach (float offset in new[] { 0f, side * 1.24f })
        {
            if (hasCrossing)
            {
                Block(track, "West conductor rail", -9.80f, 0.045f, centre + offset, 15.8f, 0.073f, 0.082f, dark);
                Block(track, "East conductor rail", 9.80f, 0.045f, centre + offset, 15.8f, 0.073f, 0.082f, dark);
            }
            else
            {
                Block(track, "Conductor rail", 0, 0.045f, centre + offset, railLength, 0.073f, 0.082f, dark);
            }
        }
    }
}
