using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static SafeHousePreview;

public static class TubeStationPreview
{
    private const string SafeHouse = "Assets/Format/Scenes/SafeHouse.unity";
    private const string ScenePath = "Assets/Format/Scenes/LondonLinePelham.unity";
    internal const string Art = "Assets/Format/Scenes/TubeDistrictArt";
    private const float Platform = 1.08f;
    private const float FirstTrack = 29.80f;
    private const float TrackWestEnd = -78f;
    private const float TrackEastEnd = 78f;
    private const float TrackLength = TrackEastEnd - TrackWestEnd;
    private const float SecondTrack = 51.90f;
    private const float HalfVault = 8.50f;
    private const float Gap = 3.40f;
    private const float RouteX = 0f;
    private const float StaffAccessX = -9.3f;
    private const float EastLinkX = 15.60f;
    private const float WayOutRun = 10.70f;
    private const float EscalatorHalfWidth = 13.80f;
    private const float ScreenZ = 18.79f;
    private const float ScreenDepth = 1.24f;
    private const float ServiceTurnZ = 16.75f;

    public static void BuildWindows()
    {
        if (!File.Exists(ScenePath) || Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "-regeneratePelham"))
            CreateStation();
        RepairAndCheckServiceAccess();
        CheckStreetRoutes();
        StreetPrototype.Build(ScenePath, "Builds/FormatPelham/Format.exe");
    }

    private static void CheckStreetRoutes()
    {
        var street = GameObject.Find("Pelham Street, Thurloe Street and the Bullnose").transform;
        var route = new[]
        {
            new Vector2(0, 0.15f), new Vector2(0, 6.5f), new Vector2(54.9f, 6.5f),
            new Vector2(60.5f, 4.0f), new Vector2(60.5f, -14.4f), new Vector2(56.6f, -14.4f)
        };
        Check(route);
        Check(new[] { new Vector2(0, 1.0f), new Vector2(0, 77f), new Vector2(24f, 77f) });
        Check(new[] { new Vector2(69, 10f), new Vector2(69, -53f), new Vector2(36f, -53f) });
        Debug.Log("Verified the street-level loop between both station entrances, the forecourt approach and the Thurloe return.");

        void Check(Vector2[] path)
        {
            for (int leg = 1; leg < path.Length; leg++)
            {
                int samples = Mathf.CeilToInt(Vector2.Distance(path[leg - 1], path[leg]) / 0.18f);
                for (int i = 0; i <= samples; i++)
                {
                    Vector2 sample = Vector2.Lerp(path[leg - 1], path[leg], (float)i / samples);
                    Vector3 point = street.TransformPoint(new Vector3(sample.x, 0, sample.y));
                    if (!Physics.Raycast(point + Vector3.up * 0.51f, Vector3.down, out RaycastHit ground,
                        0.75f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        throw new InvalidOperationException($"Street route has a gap at {sample}.");
                    const float radius = 0.28f;
                    Collider[] overlaps = Physics.OverlapCapsule(ground.point + Vector3.up * 0.44f,
                        ground.point + Vector3.up * 1.59f, radius, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore);
                    if (overlaps.Length > 0)
                        throw new InvalidOperationException($"Street route blocked at {sample} by {overlaps[0].name}.");
                }
            }
        }
    }

    private static void RepairAndCheckServiceAccess()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var route = GameObject.Find("Tucked-away service stair").transform;
        Transform screen = route.Find("Service security screen");
        Vector3 position = screen.localPosition;
        Vector3 size = screen.localScale;
        position.z = ScreenZ;
        size.z = ScreenDepth;
        screen.localPosition = position;
        screen.localScale = size;

        if (route.Find("PLATFORM ACCESS  < sign") == null)
        {
            Sign(route, "PLATFORM ACCESS  <", 0, Platform + 1.66f, ScreenZ - ScreenDepth / 2f - 0.07f,
                AssetDatabase.LoadAssetAtPath<Material>(Art + "/Claret trim.mat"));
            ApplyDepthTestedSignMaterials(scene);
        }

        Physics.SyncTransforms();
        var capsule = GameObject.Find("Grunt").GetComponent<CharacterController>();
        float radius = capsule.radius - 0.01f;
        float headHeight = capsule.height - radius;
        const float stairStart = 11.26f;
        const float stairEnd = 15.50f;
        var checks = new[]
        {
            new Vector3(0, 0, 6.1f),
            new Vector3(0, 0, 8.1f),
            new Vector3(0, 0, 10.85f),
            new Vector3(0, Platform, 15.96f),
            new Vector3(0, Platform, ServiceTurnZ),
            new Vector3(StaffAccessX, Platform, ServiceTurnZ),
            new Vector3(StaffAccessX, Platform, FirstTrack - HalfVault + 0.85f)
        };
        for (int step = 1; step <= 6; step++)
        {
            float z = Mathf.Lerp(stairStart, stairEnd, (step - 0.5f) / 6);
            Check(new Vector3(0, Platform * step / 6, z));
        }
        for (int segment = 1; segment < checks.Length; segment++)
        {
            Vector3 from = checks[segment - 1];
            Vector3 to = checks[segment];
            if (!Mathf.Approximately(from.y, to.y))
                continue;
            int count = Mathf.CeilToInt(Vector3.Distance(from, to) / 0.15f);
            for (int sample = 0; sample <= count; sample++)
                Check(Vector3.Lerp(from, to, (float)sample / count));
        }
        Debug.Log("Verified Grunt capsule clearance from the Safe House stairs through the staff gate.");
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the repaired service access.");

        void Check(Vector3 feet)
        {
            Vector3 low = feet + Vector3.up * (radius + 0.027f);
            Vector3 high = feet + Vector3.up * headHeight;
            Collider[] obstacles = Physics.OverlapCapsule(low, high, radius, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            if (obstacles.Length != 0)
                throw new InvalidOperationException($"Safe House route blocked at {feet} by {obstacles[0].name}.");
        }
    }

    private static void CreateStation()
    {
        Directory.CreateDirectory(Art);
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene(SafeHouse);
        Transform safeHouse = GameObject.Find("Safe House").transform;
        safeHouse.Find("Maintenance shutter").gameObject.SetActive(false);
        foreach (Transform child in safeHouse)
        {
            if (child.name == "Shutter rib")
                child.gameObject.SetActive(false);
        }

        var station = new GameObject("London Line — lower station").transform;
        Material tiles = MakeMaterial("Cream tile", new Color32(191, 184, 159, 255), folder: Art);
        Material panel = MakeMaterial("Worn tile", new Color32(161, 159, 145, 255), folder: Art);
        Material trim = MakeMaterial("Claret trim", new Color32(97, 53, 54, 255), folder: Art);
        Material blue = MakeMaterial("Blue enamel", new Color32(32, 64, 100, 255), folder: Art);
        Material floor = MakeMaterial("Platform concrete", new Color32(100, 106, 104, 255), folder: Art);
        Material dark = MakeMaterial("Track bed", new Color32(43, 45, 47, 255), folder: Art);
        Material steel = MakeMaterial("Rail and escalator steel", new Color32(116, 130, 140, 255), folder: Art);
        Material yellow = MakeMaterial("Tactile warning yellow", new Color32(216, 182, 84, 255), folder: Art);
        Material light = MakeMaterial("Tube light", new Color32(219, 228, 215, 255), true, Art);
        Material amber = MakeMaterial("Service light", new Color32(255, 187, 104, 255), true, Art);
        light.SetColor("_EmissionColor", light.color * 0.65f);
        steel.SetFloat("_Smoothness", 0.57f);

        MakeServiceAccess(station, panel, floor, steel, amber, trim);
        MakeBore(station, "Platform 1", FirstTrack, trim, tiles, panel, floor, dark, steel, yellow, light);
        MakeBore(station, "Platform 2", SecondTrack, blue, tiles, panel, floor, dark, steel, yellow, light);
        MakeLink(station, RouteX, 2.55f, tiles, trim, floor, light);
        MakeLink(station, EastLinkX, 2.55f, tiles, blue, floor, light);
        MakeWayOutWalkway(station, tiles, blue, floor, dark, steel, light);
        MakeEscalators(station, tiles, steel, dark, floor, yellow, light);
        station.gameObject.AddComponent<LondonLineArt>();
        GruntArtSetup.Equip(GameObject.Find("Grunt"));
        ApplyDepthTestedSignMaterials(scene);

        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException($"Could not save {ScenePath}.");
    }

    private static void MakeServiceAccess(Transform root, Material wall, Material floor, Material steel, Material amber, Material trim)
    {
        var route = new GameObject("Tucked-away service stair").transform;
        route.SetParent(root, false);
        const float start = 11.26f;
        const float end = 15.50f;
        float length = end - start;
        Block(route, "Vestibule threshold", 0, -0.14f, start, 3.35f, 0.28f, 0.22f, floor, true);
        for (int step = 1; step <= 6; step++)
        {
            float height = Platform * step / 6f;
            float z = start + length * (step - 0.5f) / 6f;
            Block(route, "Service stair tread", 0, height / 2, z, 3.30f, height, length / 6f + 0.006f, floor, true);
            Block(route, "Stair nosing", 0, height + 0.007f, z - length / 12f + 0.038f, 3.27f, 0.015f, 0.07f, steel);
        }
        Block(route, "Stair side west", -1.75f, 1.89f, (start + end) / 2, 0.22f, 3.78f, length, wall, true);
        Block(route, "Stair side east", 1.75f, 1.89f, (start + end) / 2, 0.22f, 3.78f, length, wall, true);
        Block(route, "Stair roof", 0, 4.16f, (start + end) / 2, 3.7f, 0.24f, length, wall, true);
        const float stationEntrance = FirstTrack - HalfVault;
        float doglegLength = stationEntrance - end;
        float doglegCentre = end + doglegLength / 2;
        const float westWall = -11.16f;
        const float eastWall = 1.72f;
        float serviceWidth = eastWall - westWall;
        float centreX = (eastWall + westWall) / 2f;
        Block(route, "Service access floor", centreX, Platform - 0.17f, doglegCentre, serviceWidth,
            0.34f, doglegLength + 0.02f, floor, true);
        Block(route, "South landing wall", (westWall - 1.75f) / 2f, 2.44f, end, -1.75f - westWall, 2.72f, 0.20f, wall, true);
        Block(route, "West landing wall", westWall, 2.44f, doglegCentre, 0.20f, 2.72f, doglegLength, wall, true);
        Block(route, "East landing wall", 1.72f, 2.44f, doglegCentre, 0.20f, 2.72f, doglegLength, wall, true);
        Block(route, "Dogleg roof", centreX, 4.16f, doglegCentre, serviceWidth + 0.20f, 0.24f, doglegLength, wall, true);
        Block(route, "Service security screen", -1.00f, 2.43f, ScreenZ, 5.40f, 2.71f, ScreenDepth, steel, true);
        Block(route, "Staff passage recess fill", -5.55f, 2.43f, 19.34f, 3.72f, 2.71f, 1.55f, wall, true);
        Block(route, "Service upper baffle", -9.24f, 3.45f, 19.32f, 3.63f, 0.56f, 0.26f, steel);
        Block(route, "Service access frame west", StaffAccessX - 1.39f, 2.37f, 20.74f, 0.17f, 2.58f, 0.23f, steel, true);
        Block(route, "Service access frame east", StaffAccessX + 1.39f, 2.37f, 20.74f, 0.17f, 2.58f, 0.23f, steel, true);
        Block(route, "Secured doorway header", StaffAccessX, 3.52f, 20.74f, 2.94f, 0.28f, 0.28f, steel, true);
        Block(route, "Open mesh gate spine", StaffAccessX + 1.32f, 2.26f, 20.06f, 0.095f, 2.36f, 0.075f, steel);
        for (int bar = 0; bar < 10; bar++)
            Block(route, "Gate upright", StaffAccessX + 1.32f, 2.26f, 19.40f + bar * 0.146f, 0.047f, 2.36f, 0.035f, steel);
        for (int bar = 0; bar < 15; bar++)
            Block(route, "Gate cross wire", StaffAccessX + 1.32f, 1.10f + bar * 0.161f, 20.06f, 0.043f, 0.030f, 1.35f, steel);
        Block(route, "Staff access lamp", StaffAccessX + 1.35f, 2.55f, 20.90f, 0.22f, 0.16f, 0.14f, amber);
        for (int pipe = 0; pipe < 4; pipe++)
            Block(route, "Exposed cable run", centreX, 3.26f + pipe * 0.10f, stationEntrance - 0.19f, serviceWidth - 0.42f,
                0.056f, 0.054f, steel);
        Block(route, "Amber service fixture", 0, 3.69f, 13.1f, 0.8f, 0.06f, 0.14f, amber);
        LightAt(route, "Service stair light", new Vector3(0, 3.49f, 13.5f), new Color32(255, 188, 112, 255), 4.4f, 6.5f);
        LightAt(route, "Concealed landing light", new Vector3(-3.7f, 3.42f, 17.5f), new Color32(255, 211, 156, 255), 3.6f, 6);
        LightAt(route, "Entrance spill", new Vector3(StaffAccessX, 3.25f, 19.5f), new Color32(255, 205, 138, 255), 3.6f, 5.5f);
        Transform staffSign = Sign(route, "STAFF ONLY", StaffAccessX, Platform + 2.46f, stationEntrance + 0.18f, trim);
        staffSign.localRotation = Quaternion.Euler(0, 180, 0);
    }

    private static void MakeBore(Transform root, string name, float centre, Material trim,
        Material tiles, Material panel, Material floor, Material dark, Material steel, Material yellow, Material light)
    {
        var bore = new GameObject(name + " — single track vault").transform;
        bore.SetParent(root, false);
        bore.localPosition = new Vector3(0, 0, centre);
        const float spring = Platform + 3.95f;
        Vault(bore, "Curved enamel ceiling", TrackLength, HalfVault, 2.85f, spring, tiles);
        for (int i = -15; i <= 15; i++)
        {
            Transform rib = Vault(bore, "Ceiling rib", 0.12f, HalfVault - 0.035f, 2.80f, spring, steel);
            rib.localPosition += Vector3.right * (i * 3.85f);
        }

        for (int side = -1; side <= 1; side += 2)
        {
            float edge = side * Gap / 2f;
            float wallZ = side * HalfVault;
            Block(bore, "Concrete platform", 0, Platform - 0.49f, (edge + wallZ) / 2f, TrackLength, 0.98f,
                HalfVault - Gap / 2f, floor, true);
            Block(bore, "Tactile paving", 0, Platform + 0.011f, edge + side * 0.17f, TrackLength - 0.2f, 0.023f, 0.24f, yellow);
            for (int slab = -58; slab <= 58; slab++)
                Block(bore, "Paving joint", slab * 1.04f, Platform + 0.004f, (edge + wallZ) / 2f, 0.018f, 0.009f,
                    HalfVault - Gap / 2f - 0.19f, panel);
            bool staffOpening = centre == FirstTrack && side == -1;
            bool dualLink = (centre == FirstTrack && side == 1) || (centre == SecondTrack && side == -1);
            float openingX = staffOpening ? StaffAccessX : RouteX;
            float halfOpening = centre == SecondTrack && side == 1 ? EscalatorHalfWidth : staffOpening ? 1.39f : 2.55f;
            if (dualLink)
            {
                const float wallSplit = 7.8f;
                ArchWall(bore, openingX, wallZ, halfOpening, Platform, spring, tiles, trim, TrackWestEnd, wallSplit);
                ArchWall(bore, EastLinkX, wallZ, 2.55f, Platform, spring, tiles, trim, wallSplit, TrackEastEnd);
            }
            else
                ArchWall(bore, openingX, wallZ, halfOpening, Platform, spring, tiles, trim, TrackWestEnd, TrackEastEnd);

            for (int bay = -19; bay <= 19; bay++)
            {
                float x = bay * 3.12f;
                if (Mathf.Abs(x - openingX) < halfOpening + 1.52f ||
                    (dualLink && Mathf.Abs(x - EastLinkX) < 4.07f))
                    continue;
                Block(bore, "Enamel band", x, Platform + 0.56f, wallZ - side * 0.15f, 3.085f, 0.23f, 0.035f, trim);
                if (Mathf.Abs(x) < 47f)
                    Block(bore, "Light channel", x, Platform + 3.41f, wallZ - side * 0.39f, 2.86f, 0.055f, 0.14f, light);
                for (int course = 0; course < 4; course++)
                    Block(bore, "Tile joint", x, Platform + 0.85f + course * 0.34f, wallZ - side * 0.13f,
                        3.09f, 0.014f, 0.012f, panel);
                for (int joint = -3; joint <= 3; joint++)
                    Block(bore, "Tile upright joint", x + joint * 0.45f, Platform + 1.39f, wallZ - side * 0.13f,
                        0.012f, 1.12f, 0.012f, panel);
                if (bay % 4 == 0)
                    TubeStationDetails.Poster(bore, x, Platform + 1.72f, wallZ - side * 0.14f, side, bay / 4, trim, steel, tiles);
            }
        }

        Material tunnelEnd = MakeMaterial("Unlit tunnel terminus", new Color32(13, 14, 16, 255), folder: Art);
        foreach (float end in new[] { TrackWestEnd, TrackEastEnd })
            Block(bore, "Dark straight tunnel end", end, 3.15f, 0, 0.24f, 9.2f, HalfVault * 2, tunnelEnd, true);
        foreach (float x in new[] { -32f, -19f, 22f, 35f })
            TubeConcourseArt.Bench(bore, x, Platform, -HalfVault + 0.60f, floor, steel);

        Block(bore, "Ballast", 0, -0.13f, 0, TrackLength, 0.46f, Gap, dark, true);
        var rails = new GameObject("Rail bed").transform;
        rails.SetParent(bore, false);
        rails.localPosition = new Vector3(0, 0.28f, 0);
        RailCrossingPreview.BuildTrack(rails, "Running and conductor rails", 0, 1, steel, dark, panel, false, TrackLength - 0.4f);
        for (int i = -6; i <= 6; i++)
        {
            float x = i * 6.7f;
            foreach (float z in new[] { -5.7f, 5.7f })
            {
                LightAt(bore, "Platform fluorescent spill", new Vector3(x, 5.02f, z),
                    new Color32(223, 228, 218, 255), 3.1f, 13.0f);
            }
        }
        TubeStationDetails.WallSign(bore, name.ToUpperInvariant(), -4.9f, Platform + 2.33f, HalfVault, trim, steel);
        if (centre == SecondTrack)
            TubeStationDetails.WallSign(bore, "WAY OUT", RouteX, Platform + 3.22f, HalfVault, trim, steel);
    }

    private static void MakeLink(Transform root, float x, float halfWidth, Material tiles, Material trim, Material floor, Material light)
    {
        const float length = SecondTrack - FirstTrack - HalfVault * 2;
        float z = (FirstTrack + SecondTrack) / 2f;
        Block(root, "Archway passage floor", x, Platform - 0.20f, z, halfWidth * 2 + 0.04f, 0.40f, length + 0.06f, floor, true);
        Block(root, "Passage left", x - halfWidth, Platform + 1.50f, z, 0.20f, 3.0f, length, tiles, true);
        Block(root, "Passage right", x + halfWidth, Platform + 1.50f, z, 0.20f, 3.0f, length, tiles, true);
        Block(root, "Blue enamel passage base", x - halfWidth + 0.11f, Platform + 0.66f, z, 0.03f, 1.05f, length, trim);
        Block(root, "Blue enamel passage base", x + halfWidth - 0.11f, Platform + 0.66f, z, 0.03f, 1.05f, length, trim);
        var roof = Vault(root, "Passage curved soffit", length + 0.14f, halfWidth + 0.02f, 0.83f, 0, tiles);
        roof.SetLocalPositionAndRotation(new Vector3(x, Platform + 2.94f, z), Quaternion.Euler(0, 90, 0));
        Block(root, "Passage lamp", x, Platform + 3.62f, z, 0.14f, 0.06f, 1.70f, light);
        LightAt(root, "Passage light", new Vector3(x, Platform + 3.45f, z), new Color32(224, 230, 213, 255), 4.2f, 9);
        TubeStationDetails.WallSign(root, "PLATFORM 2", x, Platform + 3.21f, FirstTrack + HalfVault, trim, trim);
    }

    private static void MakeWayOutWalkway(Transform root, Material tiles, Material trim, Material floor,
        Material dark, Material steel, Material light)
    {
        var walkway = new GameObject("Way Out walkway and barred tunnel branches").transform;
        walkway.SetParent(root, false);
        walkway.localPosition = new Vector3(RouteX, Platform, SecondTrack + HalfVault);
        float middle = WayOutRun / 2f;
        Block(walkway, "Public walkway floor", 0, -0.21f, middle, EscalatorHalfWidth * 2, 0.42f, WayOutRun + 0.04f, floor, true);
        var roof = Vault(walkway, "Arched public walkway ceiling", WayOutRun, EscalatorHalfWidth, 1.74f, 0, tiles);
        roof.SetLocalPositionAndRotation(new Vector3(0, 3.65f, middle), Quaternion.Euler(0, 90, 0));
        Block(walkway, "Platform entrance header", 0, 4.90f, 0.10f, EscalatorHalfWidth * 2, 3.00f, 0.23f, tiles, true);

        for (int side = -1; side <= 1; side += 2)
        {
            var branch = new GameObject("Closed interchange tunnel").transform;
            branch.SetParent(walkway, false);
            branch.SetLocalPositionAndRotation(new Vector3(side * EscalatorHalfWidth, 0, middle), Quaternion.Euler(0, side * 90, 0));
            ArchWall(branch, 0, 0, 1.62f, 0, 3.65f, tiles, trim, -middle, middle);
            Block(branch, "Closed spur floor", 0, -0.21f, 1.57f, 3.24f, 0.42f, 3.18f, floor, true);
            Block(branch, "Spur side wall", -1.65f, 1.31f, 1.57f, 0.22f, 2.62f, 3.18f, dark, true);
            Block(branch, "Spur side wall", 1.65f, 1.31f, 1.57f, 0.22f, 2.62f, 3.18f, dark, true);
            Block(branch, "Spur roof", 0, 2.69f, 1.57f, 3.45f, 0.17f, 3.2f, dark, true);
            Block(branch, "Spur end", 0, 1.35f, 3.12f, 3.46f, 2.70f, 0.21f, dark, true);
            for (int bar = -6; bar <= 6; bar++)
                Block(branch, "Locked gate bar", bar * 0.25f, 1.25f, 1.88f, 0.061f, 2.5f, 0.068f, steel);
            Transform crossbar = Block(branch, "Locked gate cross member", 0, 1.25f, 1.88f, 3.22f, 0.10f, 0.075f, steel, true);
            crossbar.GetComponent<BoxCollider>().size = new Vector3(1, 25, 1);
            Block(branch, "Locked gate header", 0, 2.45f, 1.88f, 3.22f, 0.11f, 0.075f, steel);
            LightAt(branch, "Closed tunnel marker light", new Vector3(0, 1.96f, 2.70f),
                new Color32(247, 130, 96, 255), 2.6f, 4.1f);
            TubeStationDetails.WallSign(branch, "PASSAGE CLOSED", 0, 2.72f, 0, trim, steel);
        }
        for (int i = 1; i <= 3; i++)
        {
            float z = WayOutRun * i / 4f;
            Block(walkway, "Walkway ceiling strip", 0, 5.24f, z, 0.24f, 0.075f, 1.42f, light);
            foreach (float x in new[] { -7f, 7f })
                LightAt(walkway, "Way Out light", new Vector3(x, 4.80f, z),
                    new Color32(210, 226, 239, 255), 4.4f, 12.8f);
        }
        TubeStationDetails.HangingSign(walkway, "WAY OUT", 0, 3.27f, WayOutRun - 0.8f, 5.36f, dark, steel);
    }

    private static void BuildHandrail(Transform bank, float x, float start, float run, float rise,
        Material steel, Material dark)
    {
        float end = start + run;
        var points = new[]
        {
            new Vector3(x, 0.32f, start - 0.94f),
            new Vector3(x, 0.59f, start - 0.93f),
            new Vector3(x, 0.81f, start - 0.73f),
            new Vector3(x, 0.90f, start - 0.40f),
            new Vector3(x, 0.95f, start),
            new Vector3(x, 1.20f, start + 0.55f),
            new Vector3(x, rise + 0.72f, end - 0.55f),
            new Vector3(x, rise + 0.95f, end),
            new Vector3(x, rise + 0.94f, end + 0.43f),
            new Vector3(x, rise + 0.79f, end + 0.75f),
            new Vector3(x, rise + 0.49f, end + 0.92f)
        };
        for (int i = 1; i < points.Length; i++)
            BarBetween(bank, "Curved rubber return", points[i - 1], points[i], 0.15f, dark);

        Block(bank, "Lower stainless newel", x, 0.38f, start - 0.46f, 0.33f, 0.76f, 0.82f, steel, true);
        Block(bank, "Upper stainless newel", x, rise + 0.37f, end + 0.46f, 0.33f, 0.74f, 0.82f, steel, true);
        BarBetween(bank, "Chrome newel trim", new Vector3(x, 0.40f, start - 0.84f),
            new Vector3(x, 0.40f, start - 0.14f), 0.35f, steel);
        BarBetween(bank, "Chrome newel trim", new Vector3(x, rise + 0.38f, end + 0.17f),
            new Vector3(x, rise + 0.38f, end + 0.82f), 0.35f, steel);
    }

    private static void BarBetween(Transform parent, string name, Vector3 a, Vector3 b, float diameter, Material material)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bar.name = name;
        bar.transform.SetParent(parent, false);
        bar.transform.SetLocalPositionAndRotation((a + b) / 2f, Quaternion.FromToRotation(Vector3.up, b - a));
        bar.transform.localScale = new Vector3(diameter, Vector3.Distance(a, b) * 0.5f + 0.015f, diameter);
        bar.GetComponent<MeshRenderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(bar.GetComponent<Collider>());
    }

    private static void ApplyDepthTestedSignMaterials(Scene scene)
    {
        const string materialPath = Art + "/World Sign Text.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Format/World Sign Text");
            if (shader == null)
                throw new InvalidOperationException("The world-space sign shader failed to import.");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }

        foreach (GameObject area in scene.GetRootGameObjects())
        foreach (TextMesh label in area.GetComponentsInChildren<TextMesh>(true))
        {
            label.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!label.TryGetComponent<WorldSignFont>(out _))
                label.gameObject.AddComponent<WorldSignFont>();
        }
    }

    private static void MakeEscalators(Transform root, Material tiles, Material steel, Material dark,
        Material floor, Material yellow, Material light)
    {
        var bank = new GameObject("Three escalators — last area in this preview").transform;
        bank.SetParent(root, false);
        bank.localPosition = new Vector3(RouteX, Platform, SecondTrack + HalfVault + WayOutRun);
        const float start = 2.9f;
        const float run = 13.6f;
        const float riser = 0.18f;
        const int steps = 36;
        const float rise = steps * riser;
        const float hallHalfWidth = EscalatorHalfWidth;
        float middle = start + run / 2f;
        float slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
        float slopeLength = Mathf.Sqrt(run * run + rise * rise);
        Block(bank, "Access floor", 0, -0.17f, 0.63f, hallHalfWidth * 2, 0.34f, 1.52f, floor, true);
        for (int side = -1; side <= 1; side += 2)
        {
            Block(bank, "Access passage wall", side * hallHalfWidth, 2.02f, 0.63f, 0.21f, 4.04f, 1.52f, tiles, true);
            Block(bank, "Lower escalator hall wall", side * hallHalfWidth, 2.00f, 2.13f, 0.23f, 4.0f, 1.56f, tiles, true);
            Block(bank, "Escalator shaft wall", side * hallHalfWidth, rise / 2 + 1.57f, middle, 0.23f, 5.4f, slopeLength + 0.28f, tiles, true)
                .localRotation = Quaternion.Euler(-slope, 0, 0);
            Block(bank, "Upper landing wall", side * hallHalfWidth, rise + 1.89f, start + run + 1.25f,
                0.23f, 4.47f, 2.5f, tiles, true);
        }
        Block(bank, "Access roof", 0, 4.09f, 1.42f, hallHalfWidth * 2 + 0.24f, 0.25f, 3.00f, tiles, true);
        Block(bank, "Lower escalator landing", 0, -0.20f, 2.13f, hallHalfWidth * 2, 0.40f, 1.61f, floor, true);
        Block(bank, "Comb plate", 0, 0.015f, 2.76f, 5.31f, 0.031f, 0.25f, yellow);
        // Opaque support under the treads closes the view into the void at the foot of the bank.
        Block(bank, "Continuous escalator support", 0, rise / 2 - 0.47f, middle + 0.12f,
            hallHalfWidth * 2 - 0.13f, 0.82f, slopeLength + 0.10f, dark, true)
            .localRotation = Quaternion.Euler(-slope, 0, 0);
        Block(bank, "Sealed escalator foot", 0, -0.224f, start + 0.04f, hallHalfWidth * 2 - 0.13f,
            0.42f, 0.56f, dark, true);
        var lanes = new EscalatorLane[2];
        float[] laneCentres = { -8.93f, -2.18f, 2.18f, 8.93f };
        for (int lane = 0; lane < 4; lane++)
        {
            bool isStair = lane == 0 || lane == 3;
            float x = laneCentres[lane];
            float width = isStair ? 9.10f : 4.04f;
            for (int step = 1; step <= steps; step++)
            {
                float top = step * riser;
                float z = start + (step - 0.5f) * run / steps;
                Block(bank, isStair ? "Fixed stair tread" : "Escalator tread", x, top - 0.16f, z,
                    width, 0.32f, run / steps + 0.008f, isStair ? floor : dark, true);
                Block(bank, "Tread edge", x, top + 0.005f, z - run / steps / 2f + 0.019f, width - 0.05f,
                    0.010f, isStair ? 0.065f : 0.027f, isStair ? tiles : steel);
            }
            if (!isStair)
            {
                EscalatorLane belt = new GameObject(lane == 1 ? "Up escalator" : "Down escalator").AddComponent<EscalatorLane>();
                belt.transform.SetParent(bank, false);
                belt.transform.localPosition = new Vector3(x, 0, start);
                var beltData = new SerializedObject(belt);
                beltData.FindProperty("width").floatValue = width;
                beltData.FindProperty("length").floatValue = run;
                beltData.FindProperty("rise").floatValue = rise;
                beltData.FindProperty("speed").floatValue = lane == 1 ? 0.80f : -0.80f;
                beltData.ApplyModifiedPropertiesWithoutUndo();
                lanes[lane - 1] = belt;
                TubeStationDetails.HangingSign(bank, lane == 1 ? "UP" : "DOWN", x, 2.97f, 1.79f, 3.97f, dark, steel);
            }
            else
                TubeStationDetails.HangingSign(bank, "STAIRS", x, 2.97f, 1.78f, 3.97f, dark, steel);
        }
        var movement = new SerializedObject(GameObject.Find("Grunt").GetComponent<GruntController>());
        var transports = movement.FindProperty("escalators");
        transports.arraySize = lanes.Length;
        for (int index = 0; index < lanes.Length; index++)
            transports.GetArrayElementAtIndex(index).objectReferenceValue = lanes[index];
        movement.ApplyModifiedPropertiesWithoutUndo();

        foreach (float x in new[] { -4.30f, 0f, 4.30f })
        {
            Block(bank, "Bright stainless balustrade", x, rise / 2 + 0.45f, middle, 0.32f, 0.84f, slopeLength,
                steel, true)
                .localRotation = Quaternion.Euler(-slope, 0, 0);
            BuildHandrail(bank, x, start, run, rise, steel, dark);
        }
        foreach (float x in new[] { -13.53f, 13.53f })
        {
            BarBetween(bank, "Wall-mounted stair rail", new Vector3(x, 0.91f, start),
                new Vector3(x, rise + 0.91f, start + run), 0.073f, dark);
            for (int i = 1; i < 8; i++)
            {
                float at = i / 8f;
                float z = start + run * at;
                Block(bank, "Stair rail wall bracket", x + Mathf.Sign(x) * 0.12f, rise * at + 0.87f, z,
                    0.24f, 0.052f, 0.058f, steel);
                Block(bank, "Framed escalator panel", x + Mathf.Sign(x) * 0.129f, rise * at + 1.95f, z,
                    0.14f, 0.83f, 0.62f, steel);
                Block(bank, "Escalator panel insert", x + Mathf.Sign(x) * 0.041f, rise * at + 1.95f, z,
                    0.035f, 0.71f, 0.51f, i % 3 == 0 ? tiles : floor);
            }
        }
        var shaft = new GameObject("Arched escalator roof").transform;
        shaft.SetParent(bank, false);
        shaft.SetLocalPositionAndRotation(new Vector3(0, rise / 2 + 4.40f, middle - 0.38f), Quaternion.Euler(-slope, 0, 0));
        var ceiling = Vault(shaft, "Enamel ceiling", slopeLength + 0.60f, hallHalfWidth + 0.08f, 1.70f, 0, tiles);
        ceiling.localRotation = Quaternion.Euler(0, 90, 0);
        for (int i = -3; i <= 3; i++)
        {
            var rib = Vault(shaft, "Shaft rib", 0.16f, hallHalfWidth + 0.04f, 1.65f, 0, steel);
            rib.SetLocalPositionAndRotation(new Vector3(0, 0, i * 1.95f), Quaternion.Euler(0, 90, 0));
            Block(shaft, "Ceiling light", 0, 1.53f, i * 1.95f, 0.13f, 0.08f, 0.78f, light);
        }
        for (int i = 0; i < 4; i++)
        foreach (float x in new[] { -9f, -2.6f, 2.6f, 9f })
            LightAt(bank, "Shielded escalator lighting", new Vector3(x, 4.02f + i * 1.76f, 2.8f + i * 4.23f),
                new Color32(202, 222, 235, 255), 3.1f, 10.0f);
        Block(bank, "Upper landing", 0, rise - 0.20f, start + run + 1.25f, hallHalfWidth * 2, 0.40f, 2.50f, floor, true);
        Block(bank, "Upper landing ceiling", 0, rise + 4.14f, start + run + 1.25f, hallHalfWidth * 2 + 0.24f, 0.26f, 2.50f, tiles, true);
        TubeStationDetails.HangingSign(bank, "WAY OUT", 0, 3.51f, 1.02f, 3.97f, dark, steel);
        TubeConcourseArt.Create(root, Platform + rise, SecondTrack + HalfVault + WayOutRun + start + run + 2.50f,
            tiles, steel, dark, floor, yellow, light);
    }

    private static void ArchWall(Transform parent, float x, float z, float halfDoor, float baseY,
        float top, Material wall, Material trim, float west = TrackWestEnd, float east = TrackEastEnd)
    {
        float left = x - halfDoor;
        float right = x + halfDoor;
        Block(parent, "Wall left of arch", (west + left) / 2f, (top + baseY) / 2f, z,
            left - west, top - baseY, 0.23f, wall, true);
        Block(parent, "Wall right of arch", (east + right) / 2f, (top + baseY) / 2f, z,
            east - right, top - baseY, 0.23f, wall, true);

        // A rounded opening built out of narrow wedge-like strips and matching trim.
        const int segments = 20;
        float spring = baseY + (halfDoor > 2f ? 2.64f : 1.87f);
        float piece = halfDoor * 2 / segments;
        for (int i = 0; i < segments; i++)
        {
            float lateral = -halfDoor + (i + 0.5f) * piece;
            float edgeY = spring + 0.52f * Mathf.Sqrt(1 - Mathf.Pow(lateral / halfDoor, 2));
            Block(parent, "Arch infill", x + lateral, (edgeY + top) / 2f, z,
                piece + 0.008f, top - edgeY, 0.23f, wall, true);
            Block(parent, "Curved arch trim", x + lateral, edgeY + 0.08f, z,
                piece + 0.012f, 0.17f, 0.45f, trim);
        }
        Block(parent, "Left arch jamb", left - 0.07f, (baseY + spring) / 2f, z, 0.15f, spring - baseY, 0.45f, trim);
        Block(parent, "Right arch jamb", right + 0.07f, (baseY + spring) / 2f, z, 0.15f, spring - baseY, 0.45f, trim);
    }

    internal static Transform Vault(Transform parent, string name, float length, float radius, float height,
        float baseY, Material lining)
    {
        var vault = new GameObject(name).transform;
        vault.SetParent(parent, false);
        vault.localPosition = Vector3.up * baseY;
        string path = $"{Art}/Vault {length:0.00} {radius:0.00} {height:0.00}.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            const int segments = 32;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float theta = Mathf.PI * i / segments;
                float y = height * Mathf.Sin(theta);
                float z = -radius * Mathf.Cos(theta);
                int vertex = i * 2;
                vertices[vertex] = new Vector3(-length / 2f, y, z);
                vertices[vertex + 1] = new Vector3(length / 2f, y, z);
                if (i == segments)
                    continue;
                int triangle = i * 6;
                triangles[triangle] = vertex;
                triangles[triangle + 1] = vertex + 1;
                triangles[triangle + 2] = vertex + 2;
                triangles[triangle + 3] = vertex + 2;
                triangles[triangle + 4] = vertex + 1;
                triangles[triangle + 5] = vertex + 3;
            }
            mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
        }
        vault.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = vault.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = lining;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        return vault;
    }

    internal static Transform Sign(Transform parent, string caption, float x, float y, float z, Material background)
    {
        Transform sign = new GameObject(caption + " sign").transform;
        sign.SetParent(parent, false);
        sign.localPosition = new Vector3(x, y, z);
        Block(sign, "Enamel sign board", 0, 0, 0.025f, caption.Length * 0.105f + 0.28f, 0.28f, 0.075f, background);
        var text = new GameObject(caption).AddComponent<TextMesh>();
        text.transform.SetParent(sign, false);
        text.transform.localPosition = new Vector3(0, 0, -0.029f);
        text.text = caption;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 64;
        text.characterSize = 0.026f;
        text.color = new Color32(249, 242, 211, 255);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
        return sign;
    }
}
