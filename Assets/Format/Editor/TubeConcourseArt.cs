using UnityEngine;
using static SafeHousePreview;
using static TubeStationPreview;

internal static class TubeConcourseArt
{
    private const float HallLength = 34f;
    private const float HallWidth = 60f;
    private const float StreetZ = 39.2f;
    private const float StreetHeight = 1.62f;
    private const float SideExitZ = 24.80f;
    private const float SideExitHalfWidth = 2.05f;
    private const float SideExitStreetX = 56.4f;

    public static void Create(Transform station, float originY, float originZ,
        Material tiles, Material steel, Material dark, Material floor, Material yellow, Material light)
    {
        var hall = new GameObject("Station B — ticket hall and street entrance").transform;
        hall.SetParent(station, false);
        hall.localPosition = new Vector3(0, originY, originZ);
        Material blue = MakeMaterial("Concourse blue enamel", new Color32(32, 61, 108, 255), folder: Art);
        Material glass = MakeMaterial("Concourse glazing", new Color32(65, 105, 118, 255), folder: Art);
        Material stone = MakeMaterial("Street facade stone", new Color32(177, 166, 146, 255), folder: Art);
        Material brick = MakeMaterial("Street brick", new Color32(123, 80, 67, 255), folder: Art);
        Material red = MakeMaterial("Gate red lamp", new Color32(229, 75, 67, 255), true, Art);
        Material green = MakeMaterial("Gate green lamp", new Color32(81, 216, 146, 255), true, Art);

        BuildLobby(hall, tiles, steel, dark, floor, yellow, light, blue, glass, red, green);
        BuildConcourseFittings(hall, steel, dark, blue, glass, light, stone, brick);
        BuildStreetExit(hall, stone, tiles, steel, dark, floor, light, yellow);
        PelhamStreetArt.Create(hall, StreetZ, StreetHeight, SideExitStreetX, SideExitZ - StreetZ, stone, brick, dark, blue, glass);
        BuildSideExit(hall, stone, tiles, steel, dark, floor, light, yellow, blue);

        var daylight = new GameObject("Overcast street daylight").AddComponent<Light>();
        daylight.transform.SetParent(hall, false);
        daylight.transform.rotation = Quaternion.Euler(54, -32, 0);
        daylight.type = LightType.Directional;
        daylight.color = new Color32(217, 227, 248, 255);
        daylight.intensity = 0.67f;
        daylight.shadows = LightShadows.Hard;
        Camera.main.backgroundColor = new Color32(158, 177, 191, 255);
    }

    private static void BuildLobby(Transform hall, Material tiles, Material steel, Material dark, Material floor,
        Material yellow, Material light, Material blue, Material glass, Material red, Material green)
    {
        Block(hall, "Concourse floor", 0, -0.21f, HallLength / 2, HallWidth, 0.42f, HallLength, floor, true);
        const float ceilingY = 7.18f;
        Block(hall, "Concourse ceiling", 0, ceilingY, HallLength / 2, HallWidth + 0.25f, 0.25f, HallLength, tiles, true);
        const float windowStart = 4.1f;
        const float windowEnd = 9.35f;
        for (int side = -1; side <= 1; side += 2)
        {
            float openingStart = side < 0 ? windowStart : SideExitZ - SideExitHalfWidth;
            float openingEnd = side < 0 ? windowEnd : SideExitZ + SideExitHalfWidth;
            Block(hall, "Concourse side wall south", side * HallWidth / 2, ceilingY / 2, openingStart / 2,
                0.30f, ceilingY, openingStart, tiles, true);
            Block(hall, "Concourse side wall north", side * HallWidth / 2, ceilingY / 2, (openingEnd + HallLength) / 2,
                0.30f, ceilingY, HallLength - openingEnd, tiles, true);
            Block(hall, "Side opening lintel", side * HallWidth / 2, 3.28f + (ceilingY - 3.28f) / 2f,
                (openingEnd + openingStart) / 2, 0.30f, ceilingY - 3.28f, openingEnd - openingStart, tiles, true);
            Block(hall, "Concourse skirting south", side * 29.79f, 0.19f, openingStart / 2, 0.12f, 0.38f, openingStart, dark);
            Block(hall, "Concourse skirting north", side * 29.79f, 0.19f, (openingEnd + HallLength) / 2,
                0.12f, 0.38f, HallLength - openingEnd, dark);
            Block(hall, "Escalator shoulder wall", side * 21.88f, ceilingY / 2, 0.06f, 16.24f, ceilingY, 0.24f, tiles, true);
            Block(hall, "Blue guide band", side * 29.79f, 3.42f, HallLength / 2, 0.11f, 0.20f, HallLength, blue);
            for (int bay = 0; bay < 4; bay++)
            {
                float z = 5.1f + bay * 8f;
                Block(hall, "Tiled concourse column", side * 17.1f, ceilingY * 0.5f, z, 1.11f, ceilingY, 1.15f, tiles, true);
                Block(hall, "Concourse column base", side * 17.1f, 0.27f, z, 1.24f, 0.54f, 1.28f, dark);
                Block(hall, "Column enamel trim", side * 17.1f, 3.88f, z, 1.16f, 0.22f, 1.20f, blue);
            }
        }
        for (int bay = 1; bay <= 16; bay++)
        {
            float z = 2f * bay;
            Block(hall, "Ceiling rib", 0, ceilingY - 0.19f, z, HallWidth - 0.07f, 0.12f, 0.095f, steel);
            Block(hall, "Floor slab joint", 0, 0.005f, z, HallWidth - 0.12f, 0.01f, 0.016f, dark);
            foreach (float x in new[] { -25f, -16f, -7.6f, 7.6f, 16f, 25f })
            {
                Block(hall, "Linear ceiling fixture", x, ceilingY - 0.32f, z - 0.73f, 0.18f, 0.07f, 1.27f, light);
                if (bay % 2 != 0)
                    LightAt(hall, "Concourse lighting", new Vector3(x, ceilingY - 0.63f, z),
                        new Color32(232, 228, 209, 255), 5.6f, 13f);
            }
        }

        float[] posts = { -24.5f, -22.2f, -19.9f, -17.6f, -15.3f, -13f, -10.7f, -8.4f, -6.1f, -4.5f, 4.5f, 6.1f, 8.4f, 10.7f, 13f, 15.3f, 17.6f, 19.9f, 22.2f, 24.5f };
        const int centralGate = 9;
        for (int i = 0; i < posts.Length; i++)
        {
            float x = posts[i];
            Block(hall, "Stainless ticket barrier", x, 0.53f, 10.25f, 0.38f, 1.06f, 1.13f, steel, true);
            Block(hall, "Barrier cap", x, 1.088f, 10.25f, 0.42f, 0.089f, 1.19f, dark);
            Block(hall, "Card reader", x, 1.144f, 10.53f, 0.19f, 0.043f, 0.16f, yellow);
            Block(hall, "Gate status", x, 0.89f, 9.67f, 0.13f, 0.12f, 0.022f,
                i == centralGate || i == centralGate + 1 ? green : red);
            if (i != centralGate && i != posts.Length - 1)
            {
                float lane = posts[i + 1] - x;
                Block(hall, "Rubber barrier flap", x + lane / 2, 0.63f, 10.30f, lane - 0.39f, 0.71f, 0.13f, dark, true);
            }
        }
        foreach (float x in new[] { -27.06f, 27.06f })
            Block(hall, "Gate bank side rail", x, 0.51f, 10.3f, 5.0f, 1.02f, 0.19f, steel, true);
        Block(hall, "Accessible lane floor stripe", 0, 0.013f, 10.25f, 8.47f, 0.026f, 0.17f, yellow);
        TubeStationDetails.HangingSign(hall, "WAY OUT", 0, 3.25f, 9.52f, ceilingY, dark, steel);
        TubeStationDetails.HangingSign(hall, "LONDON LINE", 0, 3.45f, 18.97f, ceilingY, blue, steel);
        TubeStationDetails.HangingSign(hall, "THURLOE STREET  >", 24f, 3.45f, SideExitZ - 1.51f, ceilingY, blue, steel);

        float officeZ = (windowStart + windowEnd) / 2f;
        Block(hall, "Recessed ticket office rear", -31.8f, 1.64f, officeZ, 0.20f, 3.28f, windowEnd - windowStart, blue, true);
        Block(hall, "Ticket office sill wall", -30.11f, 0.55f, officeZ, 0.26f, 1.1f, windowEnd - windowStart, blue, true);
        Block(hall, "Brushed ticket counter", -29.86f, 1.08f, officeZ, 0.67f, 0.12f, windowEnd - windowStart - 0.20f, steel, true);
        Block(hall, "Ticket office transom", -30.11f, 2.69f, officeZ, 0.27f, 1.18f, windowEnd - windowStart, blue, true);
        for (int pane = -1; pane <= 1; pane++)
        {
            float z = officeZ + pane * 1.66f;
            Block(hall, "Recessed service glazing", -30.24f, 1.76f, z, 0.11f, 0.83f, 1.58f, glass, true);
            Block(hall, "Ticket pass slot", -30.23f, 1.15f, z, 0.21f, 0.15f, 0.59f, dark);
            Block(hall, "Mullion", -30.10f, 1.60f, z + 0.80f, 0.22f, 1.05f, 0.075f, steel);
        }
        foreach (float z in new[] { windowStart, windowEnd })
            Block(hall, "Ticket office side return", -30.9f, 1.63f, z, 2.0f, 3.26f, 0.21f, tiles, true);
        Sign(hall, "TICKET OFFICE", -29.88f, 2.61f, officeZ, dark).localRotation = Quaternion.Euler(0, -90, 0);
        for (int i = 0; i < 3; i++)
        {
            float z = 5.16f + i * 1.27f;
            Block(hall, "Ticket machine cabinet", 29.28f, 0.97f, z, 0.97f, 1.94f, 0.94f, steel, true);
            Block(hall, "Ticket machine fascia", 28.78f, 1.06f, z, 0.036f, 1.56f, 0.78f, blue);
            Block(hall, "Ticket machine screen", 28.75f, 1.40f, z, 0.021f, 0.52f, 0.54f, glass);
            Block(hall, "Card pad", 28.734f, 0.97f, z, 0.026f, 0.134f, 0.15f, yellow);
        }
        Sign(hall, "TICKETS", 28.63f, 2.45f, 6.45f, blue).localRotation = Quaternion.Euler(0, 90, 0);
    }

    internal static void Bench(Transform root, float x, float y, float z, Material seat, Material metal)
    {
        Block(root, "Bench seat", x, y + 0.47f, z, 2.72f, 0.12f, 0.57f, seat, true);
        Block(root, "Bench back", x, y + 0.77f, z - 0.24f, 2.72f, 0.43f, 0.11f, seat, true);
        foreach (float side in new[] { -1f, 1f })
            Block(root, "Bench foot", x + side * 0.99f, y + 0.22f, z, 0.10f, 0.44f, 0.51f, metal);
    }

    private static void BuildConcourseFittings(Transform hall, Material steel, Material dark, Material blue,
        Material glass, Material light, Material stone, Material brick)
    {
        var booth = new GameObject("Circular glass-block help desk").transform;
        booth.SetParent(hall, false);
        booth.localPosition = new Vector3(7.2f, 0, 15.4f);
        Disc(booth, "Help desk stone base", 0.22f, 3.66f, 0.44f, dark, true);
        Disc(booth, "Help desk enamel fascia", 2.74f, 3.70f, 0.28f, blue);
        Disc(booth, "Help desk canopy", 3.00f, 4.20f, 0.25f, steel);
        Disc(booth, "Circular coffer outer trim", 6.83f, 8.10f, 0.23f, steel);
        Disc(booth, "Circular coffer diffused annulus", 6.69f, 7.84f, 0.07f, light);
        Disc(booth, "Circular coffer inner ceiling", 6.64f, 7.52f, 0.13f, stone);
        Disc(booth, "Central support column", 4.83f, 0.35f, 3.53f, steel);
        for (int i = 0; i < 28; i++)
        {
            float angle = i * 360f / 28f;
            var pane = new GameObject("Glazed booth panel").transform;
            pane.SetParent(booth, false);
            var orientation = Quaternion.Euler(0, angle, 0);
            pane.SetLocalPositionAndRotation(orientation * (Vector3.forward * 1.71f), orientation);
            Block(pane, "Glass infill", 0, 1.58f, 0, 0.39f, 2.28f, 0.11f, glass, true);
            Block(pane, "Glass block vertical joint", -0.18f, 1.58f, 0.065f, 0.018f, 2.26f, 0.025f, steel);
            for (int joint = 0; joint < 9; joint++)
                Block(pane, "Glass block horizontal joint", 0, 0.56f + joint * 0.24f, 0.065f,
                    0.37f, 0.018f, 0.025f, steel);
        }
        Sign(booth, "HELP DESK", 0, 2.73f, -1.86f, blue);
        Sign(booth, "HELP DESK", 0, 2.73f, 1.86f, blue).localRotation = Quaternion.Euler(0, 180, 0);

        var shop = new GameObject("Platform Coffee kiosk").transform;
        shop.SetParent(hall, false);
        shop.localPosition = new Vector3(-23f, 0, 31.4f);
        Block(shop, "Coffee kiosk rear wall", 0, 1.60f, 2f, 7.8f, 3.2f, 0.28f, brick, true);
        Block(shop, "Coffee kiosk roof", 0, 3.08f, 0.64f, 8.2f, 0.28f, 3.54f, dark);
        Block(shop, "Coffee service counter", 0, 0.53f, -0.74f, 7.8f, 1.06f, 0.70f, brick, true);
        Block(shop, "Coffee service worktop", 0, 1.08f, -0.77f, 8.0f, 0.13f, 0.87f, stone);
        Block(shop, "Coffee shop fascia", 0, 2.72f, -1.06f, 8.0f, 0.45f, 0.23f, dark);
        Block(shop, "Coffee machine", -2.4f, 1.37f, -0.56f, 1.05f, 0.45f, 0.4f, steel);
        Block(shop, "Cake display", 2.23f, 1.40f, -0.72f, 1.52f, 0.47f, 0.55f, glass);
        foreach (float x in new[] { -3.78f, 3.78f })
            Block(shop, "Coffee shop side wall", x, 1.57f, 0.55f, 0.27f, 3.14f, 3.02f, brick, true);
        Sign(shop, "PLATFORM COFFEE", 0, 2.72f, -1.20f, dark);

        foreach (float x in new[] { -11.5f, -6.9f, 12f, 21f })
            Bench(hall, x, 0, 30.1f, blue, steel);
    }

    private static void Disc(Transform parent, string name, float y, float diameter, float height, Material material,
        bool solid = false)
    {
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = name;
        disc.transform.SetParent(parent, false);
        disc.transform.localPosition = Vector3.up * y;
        disc.transform.localScale = new Vector3(diameter, height / 2f, diameter);
        disc.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid)
            Object.DestroyImmediate(disc.GetComponent<Collider>());
    }

    private static void BuildStreetExit(Transform parent, Material stone, Material tiles, Material steel,
        Material dark, Material floor, Material light, Material yellow)
    {
        const float halfDoor = 3.24f;
        float wallWidth = HallWidth / 2 - halfDoor;
        for (int side = -1; side <= 1; side += 2)
        {
            Block(parent, "Lobby exit wall", side * (halfDoor + wallWidth / 2), 3.60f, HallLength, wallWidth,
                7.20f, 0.25f, tiles, true);
            Block(parent, "Street stair retaining wall", side * 3.40f, 2.36f, (HallLength + StreetZ) / 2,
                0.30f, 4.72f, StreetZ - HallLength, stone, true);
            Block(parent, "Street stair trim", side * 3.21f, 2.51f, (HallLength + StreetZ) / 2,
                0.10f, 0.08f, StreetZ - HallLength, steel);
        }
        Block(parent, "Exit canopy ceiling", 0, 4.88f, (HallLength + StreetZ) / 2, 6.91f, 0.29f,
            StreetZ - HallLength, tiles, true);
        Block(parent, "Street doorway lintel", 0, 4.51f, StreetZ + 0.02f, 6.8f, 0.36f, 0.37f, stone, true);
        Block(parent, "Main door upper partition", 0, 6.03f, HallLength, 6.52f, 2.34f, 0.25f, tiles, true);
        const int steps = 9;
        float tread = (StreetZ - HallLength) / steps;
        for (int i = 1; i <= steps; i++)
        {
            float y = i * StreetHeight / steps;
            float z = HallLength + tread * (i - 0.5f);
            Block(parent, "Exit stair", 0, y / 2f, z, 6.46f, y, tread + 0.01f, floor, true);
            Block(parent, "Exit stair nosing", 0, y + 0.007f, z - tread / 2f + 0.035f, 6.38f, 0.013f, 0.073f, yellow);
        }
        TubeStationDetails.HangingSign(parent, "MAIN EXIT", 0, 3.31f, HallLength - 0.31f, 7.18f, dark, steel);
        Block(parent, "Canopy fluorescent", 0, 4.69f, HallLength + 2.81f, 2.25f, 0.07f, 0.16f, light);
        LightAt(parent, "Entrance glow", new Vector3(0, 4.15f, HallLength + 3.30f), new Color32(230, 235, 241, 255), 4.6f, 9);
    }

    private static void BuildSideExit(Transform hall, Material stone, Material tiles, Material steel, Material dark,
        Material floor, Material light, Material yellow, Material blue)
    {
        const float stairStart = 48.9f;
        float innerX = HallWidth / 2;
        float stairLength = SideExitStreetX - stairStart;
        float corridorWidth = SideExitHalfWidth * 2;
        Block(hall, "Side exit lower landing", (innerX + stairStart) / 2f, -0.18f, SideExitZ, stairStart - innerX + 0.04f,
            0.36f, corridorWidth, floor, true);
        for (int step = 1; step <= 9; step++)
        {
            float y = StreetHeight * step / 9f;
            float x = stairStart + stairLength * (step - 0.5f) / 9f;
            Block(hall, "Side exit stairs", x, y / 2f, SideExitZ, stairLength / 9f + 0.009f, y, corridorWidth, floor, true);
            Block(hall, "Side exit tread edge", x - stairLength / 18f + 0.038f, y + 0.008f, SideExitZ, 0.065f,
                0.016f, corridorWidth - 0.13f, yellow);
        }
        float corridorRun = SideExitStreetX - innerX;
        foreach (int side in new[] { -1, 1 })
        {
            float z = SideExitZ + side * (SideExitHalfWidth + 0.10f);
            Block(hall, "Tiled stair well wall", innerX + corridorRun / 2, 2.11f, z,
                corridorRun, 4.22f, 0.21f, tiles, true);
            var handrail = Block(hall, "Side stair handrail", stairStart + stairLength / 2,
                StreetHeight / 2 + 0.90f, z - side * 0.18f, Mathf.Sqrt(stairLength * stairLength + StreetHeight * StreetHeight),
                0.07f, 0.09f, dark);
            handrail.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(StreetHeight, stairLength) * Mathf.Rad2Deg);
            for (int i = 1; i < 7; i++)
            {
                float x = stairStart + stairLength * i / 7;
                Block(hall, "Stair-well railing post", x, 3.03f, z, 0.065f, 0.58f, 0.067f, dark);
            }
            Block(hall, "Stair-well upper rail", stairStart + stairLength / 2, 3.40f, z,
                stairLength, 0.06f, 0.08f, dark);
        }
        Block(hall, "Side exit tunnel ceiling", 40.9f, 4.18f, SideExitZ, 21.8f, 0.21f, corridorWidth + 0.45f, tiles, true);
        Block(hall, "Side exit fluorescent", 34f, 4.03f, SideExitZ, 1.32f, 0.055f, 0.13f, light);
        LightAt(hall, "Side exit light", new Vector3(34f, 3.77f, SideExitZ), new Color32(255, 233, 194, 255), 4.8f, 9);
        LightAt(hall, "Side exit upper light", new Vector3(44.5f, 3.77f, SideExitZ), new Color32(255, 233, 194, 255), 4.8f, 11);

        const float signX = SideExitStreetX + 0.59f;
        for (int side = -1; side <= 1; side += 2)
        {
            float z = SideExitZ + side * 2.10f;
            Block(hall, "Street entrance stone plinth", signX, StreetHeight + 0.09f, z, 0.37f, 0.18f, 0.37f, stone, true);
            Block(hall, "Smaller entrance iron sign pedestal", signX, StreetHeight + 1.19f, z, 0.16f, 2.38f, 0.16f, dark, true);
            Block(hall, "Smaller entrance lantern", signX, StreetHeight + 2.48f, z, 0.24f, 0.27f, 0.24f, light);
        }
        Block(hall, "Secondary entrance sign beam", signX, StreetHeight + 2.27f, SideExitZ, 0.18f, 0.12f, 4.50f, dark);
        var face = new GameObject("Thurloe Street entrance roundel").transform;
        face.SetParent(hall, false);
        face.SetLocalPositionAndRotation(new Vector3(signX + 0.16f, StreetHeight + 2.57f, SideExitZ), Quaternion.Euler(0, -90, 0));
        Material ring = MakeMaterial("Station roundel red", new Color32(175, 39, 42, 255), folder: Art);
        for (int segment = 0; segment < 36; segment++)
        {
            float angle = segment * 10f;
            float radians = angle * Mathf.Deg2Rad;
            Block(face, "Enamel roundel arc", Mathf.Cos(radians) * 0.56f,
                Mathf.Sin(radians) * 0.56f, 0.016f, 0.19f, 0.115f, 0.08f, ring)
                .localRotation = Quaternion.Euler(0, 0, angle + 90f);
        }
        Sign(face, "LONDON LINE", 0, 0, -0.054f, blue);
    }


}
