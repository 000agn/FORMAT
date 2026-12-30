using UnityEngine;
using static SafeHousePreview;

internal static class PelhamStreetArt
{
    private const float West = -76f;
    private const float East = 84f;
    private const float JunctionInner = 64f;
    private const float JunctionOuter = 74f;
    private const float PlazaEdge = 12f;
    private const float PelhamFarKerb = 22f;

    internal static void Create(Transform hall, float z, float y, float exitX, float exitZ,
        Material stone, Material brick, Material iron, Material enamel, Material glass)
    {
        var street = new GameObject("Pelham Street, Thurloe Street and the Bullnose").transform;
        street.SetParent(hall, false);
        street.localPosition = new Vector3(0, y, z);
        const string art = TubeStationPreview.Art;
        Material asphalt = MakeMaterial("District asphalt", new Color32(62, 65, 67, 255), folder: art);
        Material paving = MakeMaterial("Yorkstone paving", new Color32(158, 151, 134, 255), folder: art);
        Material cream = MakeMaterial("Portland stone", new Color32(202, 192, 173, 255), folder: art);
        Material red = MakeMaterial("Oxide red facade", new Color32(119, 50, 43, 255), folder: art);
        Material darkGlass = MakeMaterial("Recessed charcoal glazing", new Color32(46, 58, 62, 255), folder: art);
        Material green = MakeMaterial("Thurloe garden planting", new Color32(68, 91, 53, 255), folder: art);
        Material mark = MakeMaterial("Road markings ivory", new Color32(214, 208, 183, 255), folder: art);

        Slab(street, "Pelham Street carriageway", West, East, PlazaEdge, PelhamFarKerb, -0.12f, asphalt);
        Slab(street, "Pelham station forecourt paving", West, JunctionInner, 0, PlazaEdge, 0, paving);
        Slab(street, "Pelham east corner pavement", JunctionOuter, East, 0, PlazaEdge, 0, paving);
        Slab(street, "Pelham cross street", JunctionInner, JunctionOuter, -49, PlazaEdge, -0.12f, asphalt);
        Slab(street, "Thurloe Street station pavement", exitX, JunctionInner, -49, 0, 0, paving);
        Slab(street, "Thurloe outside pavement", JunctionOuter, East, -49, 0, 0, paving);
        Slab(street, "Bullnose arcade pavement", 35.5f, exitX, -11f, 0, 0, paving);
        Slab(street, "Thurloe Place pavement return", 43f, exitX, -49f, -32f, 0, paving);
        Slab(street, "Thurloe Square garden base", 32f, 43f, -49, -32, 0, paving);
        Slab(street, "Thurloe Square side street return", 32f, JunctionOuter, -58, -49, -0.12f, asphalt);
        Slab(street, "Thurloe landscaped island", 33f, 41.5f, -48, -34, 0.16f, green);

        foreach (int side in new[] { -1, 1 })
        {
            float min = side < 0 ? West : 7f;
            float max = side < 0 ? -7f : East;
            Slab(street, "Opposite Pelham pavement", min, max, PelhamFarKerb, 28f, 0, paving);
            Slab(street, "Forecourt approach pavement", side < 0 ? -12f : 7f, side < 0 ? -7f : 12f, 28, 73, 0, paving);
            Slab(street, "Forecourt parking court", side < 0 ? -29f : 12f, side < 0 ? -12f : 29f, 53, 73, -0.12f, asphalt);
        }
        Slab(street, "Road from the station to the next block", -7, 7, PelhamFarKerb, 73, -0.12f, asphalt);
        Slab(street, "Cross street beyond the forecourt", -29, 29, 73, 83, -0.12f, asphalt);
        Slab(street, "Far pavement", -29, 29, 83, 89, 0, paving);

        for (int stripe = 0; stripe < 10; stripe++)
        {
            Block(street, "Pelham zebra crossing", 0, -0.108f, 12.43f + stripe * 0.93f, 4.05f, 0.014f, 0.47f, mark);
            Block(street, "Forecourt lane dash", 0, -0.11f, 25 + stripe * 4.8f, 0.09f, 0.012f, 1.95f, mark);
        }
        for (int i = -17; i <= 18; i++)
        {
            float x = i * 4.35f;
            if (Mathf.Abs(x) > 5)
                Block(street, "Pelham road dash", x, -0.11f, 17.3f, 1.74f, 0.012f, 0.08f, mark);
        }
        for (int i = 0; i <= 11; i++)
            Block(street, "Thurloe lane dash", 69f, -0.11f, -46 + i * 4.35f, 0.08f, 0.012f, 1.60f, mark);
        foreach (int side in new[] { -1, 1 })
        for (int i = 0; i <= 5; i++)
            Block(street, "Parking bay line", side * 21.4f, -0.11f, 54.2f + i * 3.2f, 6.3f, 0.012f, 0.065f, mark);

        Entrance(street, cream, red, iron, enamel, darkGlass);
        Bullnose(street, red, cream, darkGlass);
        Row(street, "Pelham station-side terraces", new Vector3(-76, 0, 0), 0, 14, 5f, brick, cream, darkGlass);
        Row(street, "Long Pelham Street frontage", new Vector3(6, 0, 0), 0, 6, 5f, red, cream, darkGlass, true);
        Row(street, "Pelham houses west of the crossing", new Vector3(-76, 0, 28), 0, 13, 5.30f, brick, cream, darkGlass, reverse: true);
        Row(street, "Pelham houses east of the crossing", new Vector3(7, 0, 28), 0, 15, 5.13f, brick, cream, darkGlass, reverse: true);
        Row(street, "Thurloe Street opposite terraces", new Vector3(East, 0, -49), -90, 10, 4.9f, brick, cream, darkGlass);
        Row(street, "Thurloe Street station wing", new Vector3(exitX, 0, -12f), 90, 6, 4.70f, stone, cream, darkGlass, true, skippedBay: 0);
        Row(street, "Approach west building returns", new Vector3(-12, 0, 53.05f), 90, 5, 5f, brick, cream, darkGlass);
        Row(street, "Approach east building returns", new Vector3(12, 0, 28.05f), -90, 5, 5f, stone, cream, darkGlass);
        Row(street, "Thurloe Square west houses", new Vector3(31.8f, 0, -31.8f), 90, 6, 4.45f, brick, cream, darkGlass);
        Row(street, "Thurloe Square south-facing terraces", new Vector3(32, 0, -58.2f), 0, 11, 4.75f, stone, cream, darkGlass);
        Row(street, "Forecourt buildings", new Vector3(-29, 0, 89), 0, 12, 4.84f, brick, cream, darkGlass, reverse: true);

        // Physical street edges sit behind curbs, buildings and access gates.
        Edge(street, West, 0, West, 28, iron, cream);
        Edge(street, East, 0, East, 28, iron, cream);
        Edge(street, 32, -58, East, -58, iron, brick);
        Edge(street, 32, -58, 32, -32, iron, brick);
        Edge(street, 32, -32, exitX, -32, iron, brick);
        Edge(street, East, -58, East, 0, iron, brick);
        Edge(street, -29, 53, -21, 53, iron, brick);
        Edge(street, 21, 53, 29, 53, iron, brick);
        Edge(street, -29, 53, -29, 89, iron, brick);
        Edge(street, 29, 53, 29, 89, iron, brick);
        Edge(street, 35.5f, -11, exitX, -11, iron, cream);
        Edge(street, 35.5f, -11, 35.5f, 0, iron, cream);
        Edge(street, JunctionOuter, -49, East, -49, iron, cream);
        Edge(street, -28, PlazaEdge - 0.35f, -10, PlazaEdge - 0.35f, iron, null);
        Edge(street, 10, PlazaEdge - 0.35f, 29, PlazaEdge - 0.35f, iron, null);
        Edge(street, exitX, exitZ - 2.24f, exitX, exitZ - 5.0f, iron, null);
        Edge(street, exitX, exitZ + 2.22f, exitX, -11, iron, null);

        for (int i = 0; i < 7; i++)
        {
            float x = 11f + 6f * i;
            Tree(street, x, 8.4f, green, brick, stone);
            if (i < 4)
                Lamp(street, x - 4f, 11.10f, iron, mark);
            Lamp(street, 75.8f, -4f - i * 6.2f, iron, mark);
        }
        for (int i = 0; i < 3; i++)
        {
            Tree(street, 37f, -36f - i * 4.4f, green, brick, stone);
            Tree(street, -25.5f, 55f + i * 6.7f, green, brick, stone);
        }
        Label(street, "PELHAM STREET", 0, 3.35f, 0.46f, enamel, 180);
        Label(street, "THURLOE STREET", exitX + 0.04f, 2.62f, exitZ + 2.78f, enamel, -90);
        Label(street, "STATION APPROACH", -7.25f, 2.35f, 28.05f, enamel, 180);
    }

    private static void Slab(Transform parent, string name, float x0, float x1, float z0, float z1, float top, Material material)
    {
        Block(parent, name, (x0 + x1) / 2, top - 0.25f, (z0 + z1) / 2, x1 - x0, 0.50f, z1 - z0, material, true);
    }

    private static void Entrance(Transform street, Material cream, Material brick, Material iron, Material enamel, Material glass)
    {
        foreach (int side in new[] { -1, 1 })
        {
            Block(street, "Limestone street portal pier", side * 3.86f, 1.45f, -0.10f, 1.0f, 2.9f, 1.05f, cream, true);
            Block(street, "Portal plinth", side * 3.86f, 0.22f, -0.04f, 1.25f, 0.44f, 1.16f, cream);
            Block(street, "Main entrance side bay", side * 5.22f, 1.45f, -0.50f, 1.73f, 2.9f, 1.12f, brick, true);
            Block(street, "Station side glazing", side * 5.24f, 1.56f, 0.09f, 1.14f, 1.90f, 0.10f, glass);
        }
        Block(street, "Main doorway fascia support", 0, 3.42f, -0.18f, 12.2f, 0.96f, 1.16f, cream, true);
        Block(street, "Main doorway canopy", 0, 3.08f, 0.89f, 8.7f, 0.24f, 2.25f, iron);
        Block(street, "Main canopy front panel", 0, 3.08f, 2.03f, 8.7f, 0.24f, 0.09f, enamel);
        Block(street, "Upper station red masonry", 0, 5.15f, -0.54f, 12.15f, 2.50f, 1.64f, brick, true);
        Block(street, "Station parapet crown", 0, 6.48f, -0.48f, 12.28f, 0.27f, 1.83f, cream);
        for (int bay = -2; bay <= 2; bay++)
            Window(street, bay * 2.15f, 5.17f, 0.33f, 1.48f, 1.54f, cream, glass);
        var roundel = new GameObject("Main entrance roundel").transform;
        roundel.SetParent(street, false);
        roundel.localPosition = new Vector3(0, 4.35f, 0.31f);
        for (int i = 0; i < 32; i++)
        {
            float angle = i * Mathf.PI * 2 / 32;
            Block(roundel, "Roundel enamel", Mathf.Cos(angle) * 0.59f, Mathf.Sin(angle) * 0.59f, 0,
                0.15f, 0.15f, 0.10f, brick).localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg);
        }
        Label(roundel, "LONDON LINE", 0, 0, 0.08f, enamel, 180);
    }

    private static void Bullnose(Transform street, Material red, Material cream, Material glass)
    {
        var corner = new GameObject("Bullnose arcade").transform;
        corner.SetParent(street, false);
        corner.localPosition = new Vector3(42f, 0, -7f);
        const int bays = 16;
        const float radius = 10f;
        const float height = 13.5f;
        const float sweep = 1.95f;
        float first = -0.39f;
        Vector3 previous = Point(first, radius);
        var footprint = new Vector3[bays + 3];
        footprint[0] = new Vector3(-6.1f, 0, -4.3f);
        footprint[1] = new Vector3(0.4f, 0, -4.3f);
        footprint[2] = previous;
        for (int i = 1; i <= bays; i++)
        {
            Vector3 next = Point(first + i * sweep / bays, radius);
            footprint[i + 2] = next;
            Vector3 edge = next - previous;
            Vector3 middle = (previous + next) * 0.5f;
            var bay = new GameObject("Curved arcade facade bay").transform;
            bay.SetParent(corner, false);
            bay.SetLocalPositionAndRotation(middle, Quaternion.LookRotation(new Vector3(edge.z, 0, -edge.x)));
            float width = edge.magnitude;
            for (int storey = 0; storey < 4; storey++)
            {
                Window(bay, 0, 1.65f + 3.3f * storey, 0.08f, width * 0.70f, 2.52f, cream, glass);
                Block(bay, "Continuous arcade stringcourse", 0, 3.3f * (storey + 1), 0.07f, width + 0.026f, 0.16f, 0.27f, cream);
            }
            Block(bay, "Terracotta pilaster", -width / 2, height / 2, 0.11f, 0.15f, height, 0.23f, red);
            previous = next;
        }
        Prism(corner, "Solid curved arcade shell", footprint, height, red);
        Prism(corner, "Arcade crown", footprint, 0.32f, cream).localPosition = Vector3.up * height;
    }

    private static Vector3 Point(float angle, float radius)
    {
        return new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
    }

    private static Transform Prism(Transform parent, string name, Vector3[] outline, float height, Material material)
    {
        var part = new GameObject(name);
        part.transform.SetParent(parent, false);
        int count = outline.Length;
        var vertices = new Vector3[count * 2];
        var indices = new System.Collections.Generic.List<int>();
        for (int i = 0; i < count; i++)
        {
            vertices[i] = outline[i];
            vertices[count + i] = outline[i] + Vector3.up * height;
            int next = (i + 1) % count;
            indices.AddRange(new[] { i, count + i, next, next, count + i, count + next });
        }
        for (int i = 1; i < count - 1; i++)
            indices.AddRange(new[] { 0, i, i + 1, count, count + i + 1, count + i });
        var mesh = new Mesh { name = name, vertices = vertices, triangles = indices.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        string path = TubeStationPreview.Art + "/" + name + ".asset";
        var saved = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved == null)
        {
            UnityEditor.AssetDatabase.CreateAsset(mesh, path);
            saved = mesh;
        }
        else
        {
            UnityEditor.EditorUtility.CopySerialized(mesh, saved);
            Object.DestroyImmediate(mesh);
        }
        part.AddComponent<MeshFilter>().sharedMesh = saved;
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
        part.AddComponent<MeshCollider>().sharedMesh = saved;
        return part.transform;
    }

    private static void Row(Transform street, string name, Vector3 start, float angle, int count, float width,
        Material brick, Material stone, Material glass, bool modern = false, bool reverse = false, int skippedBay = -1)
    {
        var row = new GameObject(name).transform;
        row.SetParent(street, false);
        row.SetLocalPositionAndRotation(start, Quaternion.Euler(0, angle + (reverse ? 180 : 0), 0));
        for (int i = 0; i < count; i++)
        {
            if (i == skippedBay)
                continue;
            float x = (i + 0.5f) * width * (reverse ? -1 : 1);
            int pattern = i / 3 % 3;
            int levels = modern ? 3 + (pattern == 1 ? 1 : 0) : 3 + pattern;
            float floor = modern ? 3.07f : 2.63f;
            float height = 3.0f + levels * floor;
            Material wall = pattern == 1 ? stone : brick;
            Block(row, "Building mass", x, height / 2, -4.5f, width + 0.02f, height, 9f, wall, true);
            Block(row, "Parapet and cornice", x, height + 0.11f, -4.34f, width + 0.02f, 0.26f, 9.02f, stone);
            Block(row, "Shopfront plinth", x, 0.35f, 0.05f, width, 0.7f, 0.16f, stone);
            Window(row, x, 1.65f, 0.12f, width * 0.83f, 2.28f, stone, glass);
            Block(row, "Shopfront transom", x, 2.92f, 0.13f, width, 0.31f, 0.31f, wall);
            if (modern)
                Block(row, "Modern vertical facade fin", x - width / 2, height / 2, 0.12f, 0.23f, height, 0.6f, stone);
            for (int level = 0; level < levels; level++)
            {
                float y = 3.0f + floor * (level + 0.5f);
                int panes = modern ? 1 : 2;
                for (int pane = 0; pane < panes; pane++)
                    Window(row, x + (pane - (panes - 1) / 2f) * 1.67f, y, 0.09f,
                        modern ? width * 0.67f : pattern == 2 ? 1.14f : 1.43f, modern ? 2.43f : 1.63f, stone, glass);
                if (!modern)
                    Block(row, "Terrace stone belt", x, y - 0.92f, 0.07f, width, 0.13f, 0.24f, stone);
            }
            if (!modern)
                Block(row, "Terrace chimney", x + 1.05f, height + 0.69f, -5.4f, 0.82f, 1.12f, 0.64f, brick);
        }
    }

    private static void Window(Transform parent, float x, float y, float z, float width, float height, Material stone, Material glass)
    {
        Block(parent, "Window stone surround", x, y, z, width, height, 0.17f, stone);
        Block(parent, "Recess shadow and glazing", x, y, z + 0.094f, width - 0.18f, height - 0.17f, 0.035f, glass);
        Block(parent, "Window mullion", x, y, z + 0.121f, 0.045f, height - 0.17f, 0.032f, stone);
        Block(parent, "Window sash", x, y - height * 0.06f, z + 0.121f, width - 0.18f, 0.048f, 0.032f, stone);
        Block(parent, "Projecting stone sill", x, y - height / 2, z + 0.10f, width + 0.10f, 0.09f, 0.29f, stone);
    }

    private static void Edge(Transform parent, float x0, float z0, float x1, float z1, Material iron, Material wall)
    {
        Vector3 from = new Vector3(x0, 0, z0);
        Vector3 to = new Vector3(x1, 0, z1);
        var edge = new GameObject(wall == null ? "Pavement guard rail" : "Street boundary ironwork").transform;
        edge.SetParent(parent, false);
        edge.SetLocalPositionAndRotation((from + to) / 2, Quaternion.LookRotation(to - from) * Quaternion.Euler(0, 90, 0));
        float length = Vector3.Distance(from, to);
        float baseY = wall == null ? 0f : 0.45f;
        if (wall != null)
            Block(edge, "Masonry plinth", 0, 0.18f, 0, length, 0.54f, 0.35f, wall, true);
        var rail = Block(edge, "Continuous iron rail", 0, baseY + 0.95f, 0, length, 0.067f, 0.10f, iron, true);
        rail.GetComponent<BoxCollider>().size = new Vector3(1f, wall == null ? 13f : 58f, 1f);
        Block(edge, "Lower iron rail", 0, baseY + 0.14f, 0, length, 0.048f, 0.063f, iron);
        int posts = Mathf.CeilToInt(length / 0.48f);
        for (int i = 0; i <= posts; i++)
            Block(edge, "Iron railing upright", -length / 2 + length * i / posts, baseY + 0.51f, 0,
                i % 5 == 0 ? 0.095f : 0.037f, 1.02f, 0.059f, iron);
    }

    private static void Tree(Transform parent, float x, float z, Material leaves, Material bark, Material rim)
    {
        Block(parent, "Tree pit edge", x, 0.07f, z, 1.45f, 0.14f, 1.45f, rim);
        Block(parent, "Tree trunk", x, 1.25f, z, 0.20f, 2.5f, 0.20f, bark, true);
        for (int i = 0; i < 4; i++)
        {
            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Tree canopy";
            crown.transform.SetParent(parent, false);
            float angle = i * Mathf.PI * 0.5f;
            crown.transform.localPosition = new Vector3(x + Mathf.Cos(angle) * 0.55f, 3.0f + i * 0.20f, z + Mathf.Sin(angle) * 0.55f);
            crown.transform.localScale = new Vector3(2.3f, 2.55f, 2.15f);
            crown.GetComponent<Renderer>().sharedMaterial = leaves;
            Object.DestroyImmediate(crown.GetComponent<Collider>());
        }
    }

    private static void Lamp(Transform parent, float x, float z, Material iron, Material lens)
    {
        Block(parent, "Street lamp", x, 2.23f, z, 0.13f, 4.46f, 0.14f, iron, true);
        Block(parent, "Lamp arm", x, 4.37f, z + 0.29f, 0.13f, 0.12f, 0.68f, iron);
        Block(parent, "Lamp lens", x, 4.25f, z + 0.58f, 0.27f, 0.083f, 0.32f, lens);
    }

    private static void Label(Transform parent, string caption, float x, float y, float z, Material material, float angle)
    {
        TubeStationPreview.Sign(parent, caption, x, y, z, material).localRotation = Quaternion.Euler(0, angle, 0);
    }
}
