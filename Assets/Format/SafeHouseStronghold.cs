using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The standalone preview and the Pelham map share the same Safe House root.
public sealed class SafeHouseStronghold : MonoBehaviour
{
    readonly List<Object> resources = new();
    readonly Dictionary<Material, List<CombineInstance>> batches = new();
    Mesh cube;
    Material concrete, steel, wood, olive, brass, white, green, black;
    Transform section;
    readonly System.Random random = new(14);

    T Own<T>(T item) where T : Object
    {
        resources.Add(item);
        return item;
    }

    void OnDestroy()
    {
        foreach (var item in resources) Destroy(item);
    }

    Material Surface(string name) => transform.Find(name).GetComponent<Renderer>().sharedMaterial;

    Material Finish(string name, Color tint, float gloss, float brightness = 0)
    {
        var result = Own(new Material(steel) { name = name, color = tint });
        result.SetFloat("_Smoothness", gloss);
        if (brightness > 0)
        {
            result.EnableKeyword("_EMISSION");
            result.SetColor("_EmissionColor", tint * brightness);
        }
        return result;
    }

    void Awake()
    {
        cube = transform.Find("Floor").GetComponent<MeshFilter>().sharedMesh;
        steel = Surface("Memory Vault rack");
        wood = Surface("Workbench top");
        olive = Surface("Left cover crate");
        black = Finish("Powder coat", new Color32(27, 32, 32, 255), .38f);
        brass = Finish("Brass", new Color32(209, 141, 70, 255), .58f);
        green = Finish("Status green", new Color32(106, 255, 158, 255), .4f, 2);
        white = Finish("Fluorescent", new Color32(255, 241, 206, 255), .3f, 2.5f);
        concrete = Finish("Cast concrete", new Color32(129, 124, 106, 255), .18f);
        var grain = Own(new Texture2D(256, 256, TextureFormat.RGB24, true));
        var pixels = new Color32[256 * 256];
        for (int i = 0; i < pixels.Length; i++)
        {
            byte value = (byte)random.Next(158, 255);
            pixels[i] = new Color32(value, value, value, 255);
        }
        grain.SetPixels32(pixels);
        grain.Apply(true, true);
        concrete.SetTexture("_BaseMap", grain);
        concrete.SetTextureScale("_BaseMap", new Vector2(4, 2));

        var original = new List<Transform>();
        foreach (Transform child in transform) original.Add(child);
        foreach (var child in original)
        {
            switch (child.name)
            {
                case "Ceiling crossbeam":
                case "Cable trunk":
                case "Wall cladding":
                case "Upgrade display":
                case "Upgrade display case":
                case "UPGRADES":
                case "East wall south":
                    child.gameObject.SetActive(false);
                    break;
                case "Ceiling":
                    child.GetComponent<Renderer>().enabled = false;
                    break;
                case "Vault overhead":
                    child.GetComponent<Light>().color = new Color32(132, 245, 193, 255);
                    child.GetComponent<Light>().intensity = 3.8f;
                    break;
                case "Armoury pool":
                    child.localPosition = new Vector3(9.6f, 3.1f, .2f);
                    break;
                case "Module lights":
                case "Vault plinth light":
                    child.GetComponent<Renderer>().sharedMaterial = green;
                    break;
                case "Floor":
                case "West wall":
                case "South wall":
                case "North wall west":
                case "North wall east":
                case "East wall north":
                    child.GetComponent<Renderer>().sharedMaterial = concrete;
                    break;
            }
        }
        Begin("Stronghold");
        Roof();
        Operations();
        Flush();

        Begin("Armoury workshop");
        Workshop(original);
        Flush();
    }

    void Begin(string title)
    {
        section = new GameObject(title).transform;
        section.SetParent(transform, false);
    }

    void Block(Material material, float x, float y, float z, float width, float height, float depth,
        float roll = 0, bool solid = false)
    {
        if (!batches.TryGetValue(material, out var pieces))
            batches[material] = pieces = new List<CombineInstance>();
        var center = new Vector3(x, y, z);
        var size = new Vector3(width, height, depth);
        pieces.Add(new CombineInstance {
            mesh = cube, transform = Matrix4x4.TRS(center, Quaternion.Euler(0, 0, roll), size)
        });
        if (solid)
        {
            var collider = section.gameObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }
    }

    void Flush()
    {
        foreach (var pair in batches)
        {
            var mesh = Own(new Mesh { name = pair.Key.name, indexFormat = IndexFormat.UInt32 });
            mesh.CombineMeshes(pair.Value.ToArray());
            var model = new GameObject(pair.Key.name);
            model.transform.SetParent(section, false);
            model.AddComponent<MeshFilter>().sharedMesh = mesh;
            model.AddComponent<MeshRenderer>().sharedMaterial = pair.Key;
        }
        batches.Clear();
    }

    void LightAt(float x, float y, float z, Color tint, float strength, float range)
    {
        var light = new GameObject("Task light").AddComponent<Light>();
        light.transform.SetParent(section, false);
        light.transform.localPosition = new Vector3(x, y, z);
        light.type = LightType.Point;
        light.color = tint;
        light.intensity = strength;
        light.range = range;
    }

    void Sign(string title, float x, float y, float z, float yaw, float size)
    {
        var text = Instantiate(transform.Find("MEMORY VAULT"), section, false).GetComponent<TextMesh>();
        text.transform.SetLocalPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0));
        text.text = title;
        text.characterSize = size;
        text.color = new Color32(245, 231, 189, 255);
    }

    void Roof()
    {
        // A shallow barrel vault fits below the original ceiling collider.
        for (int i = -12; i <= 12; i++)
        {
            float x = i * .625f;
            float y = 4.34f - .025f * x * x;
            float angle = Mathf.Atan(-.05f * x) * Mathf.Rad2Deg;
            Block(concrete, x, y, 0, .69f, .16f, 15.65f, angle);
            for (int z = -6; z <= 6; z += 3)
                Block(steel, x, y - .09f, z, .69f, .13f, .14f, angle);
        }
        for (int i = -4; i <= 4; i++)
            Block(i == 2 ? brass : black, i * .105f, 4.07f, 0, .075f, .08f, 15.5f);
        foreach (float x in new[] { -5f, 5f })
        {
            for (int z = -6; z <= 6; z += 6)
            {
                Block(steel, x, 3.54f, z, .5f, .12f, 2.4f);
                foreach (float offset in new[] { -.12f, .12f })
                    Block(white, x + offset, 3.45f, z, .095f, .07f, 2.24f);
            }
        }
        for (int i = -7; i <= 7; i++)
            Block(steel, i, .005f, 0, .012f, .009f, 15.6f);
    }

    // Draw the operations displays from a small set of coastlines and telemetry.
    Material Display(bool world)
    {
        const int width = 512, height = 256;
        var texture = Own(new Texture2D(width, height, TextureFormat.RGB24, true));
        var data = new Color32[width * height];
        var dark = new Color32(4, 19, 18, 255);
        var grid = new Color32(13, 49, 37, 255);
        var bright = new Color32(121, 255, 176, 255);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                data[y * width + x] = x % 32 == 0 || y % 32 == 0 ? grid : dark;

        void Land(params int[] points)
        {
            for (int y = 0; y < height; y++)
            {
                var crossings = new List<int>();
                for (int i = 0; i < points.Length; i += 2)
                {
                    int j = (i + 2) % points.Length;
                    int a = points[i + 1], b = points[j + 1];
                    if ((a > y) != (b > y))
                        crossings.Add(points[i] + (points[j] - points[i]) * (y - a) / (b - a));
                }
                crossings.Sort();
                for (int i = 0; i < crossings.Count; i += 2)
                    for (int x = crossings[i]; x < crossings[i + 1]; x++)
                        data[y * width + x] = random.Next(6) == 0 ? grid : bright;
            }
        }

        if (world)
        {
            Land(29,189,65,213,125,223,177,196,148,172,123,168,106,145,128,123,111,125,86,150,75,177);
            Land(116,118,145,127,186,97,163,65,145,24,133,48,135,76,112,101);
            Land(162,221,213,238,222,217,198,191,180,199);
            Land(214,148,252,158,279,147,298,112,281,79,253,56,235,105,211,116);
            Land(234,164,246,184,282,203,312,192,352,221,416,219,478,199,443,183,424,147,392,131,384,103,363,133,341,112,322,145,303,126,282,160);
            Land(393,78,421,93,438,88,455,57,431,47,420,60,393,56);
            Land(376,99,411,106,428,91,395,92);
            for (int i = 0; i < 24; i++)
            {
                int x = 254 + i, y = 181 - i / 2;
                data[y * width + x] = new Color32(255, 156, 42, 255);
            }
        }
        for (int column = 0; column < (world ? 1 : 4); column++)
            for (int row = 0; row < 22; row++)
            {
                int left = 9 + column * 126;
                int length = random.Next(23, world ? 55 : 112);
                for (int x = 0; x < length; x++)
                    if (random.Next(5) > 0)
                        data[(16 + row * 10) * width + left + x] = bright;
            }
        texture.SetPixels32(data);
        texture.Apply(true, true);
        var monitor = Finish("Operations display", Color.white, .05f, world ? 1.05f : 2.1f);
        monitor.SetTexture("_BaseMap", texture);
        monitor.SetTexture("_EmissionMap", texture);
        return monitor;
    }

    void Operations()
    {
        var map = Display(true);
        var terminal = Display(false);
        Block(black, 0, 2.15f, -7.61f, 6.6f, 3.38f, .18f);
        Block(steel, 0, .29f, -7.56f, 6.6f, .38f, .34f);
        for (int i = -3; i <= 3; i++)
            Block(black, i * .93f, .29f, -7.37f, .86f, .26f, .04f);
        Block(map, 0, 2.15f, -7.5f, 6.35f, 3.15f, .04f);
        LightAt(0, 2.1f, -6.95f, new Color32(103, 255, 176, 255), 2.6f, 5);
        Block(steel, -4.8f, .47f, 7.18f, 5.4f, .94f, .8f, solid: true);
        Block(wood, -4.8f, .98f, 7.18f, 5.5f, .09f, .92f);
        for (int i = 0; i < 5; i++)
        {
            float x = -6.96f + i * 1.08f;
            Block(black, x, 1.59f, 7.46f, 1.01f, .68f, .14f);
            Block(terminal, x, 1.59f, 7.37f, .95f, .61f, .04f);
            Block(green, x + .42f, 1.28f, 7.37f, .04f, .018f, .03f);
            Block(steel, x, 1.15f, 7.46f, .09f, .23f, .09f);
            Block(black, x, 1.05f, 6.98f, .66f, .05f, .23f);
            for (int j = 0; j < 4; j++)
                Block(steel, x, 1.08f, 6.91f + j * .044f, .61f, .012f, .025f);
        }
        Sign("OPERATIONS", -4.8f, 2.37f, 7.53f, 0, .035f);
        LightAt(-4.8f, 1.72f, 6.8f, new Color32(105, 255, 178, 255), 2, 4);
        for (int rack = -1; rack <= 1; rack++)
        {
            float x = rack * 1.04f;
            for (int slot = 0; slot < 8; slot++)
            {
                float y = .39f + slot * .229f;
                Block(black, x + .1f, y, -.17f, .52f, .13f, .03f);
                for (int j = 0; j < 7; j++)
                    Block(j == 3 ? brass : steel, x - .1f + .06f * j, y, -.19f, .028f, .09f, .012f);
                Block(green, x + .34f, y, -.19f, .025f, .03f, .02f);
            }
        }
        for (int i = 0; i < 3; i++)
        {
            float x = -6.8f + i * 1.07f;
            Block(olive, x, .44f, -7.2f, 1, .88f, .88f, solid: true);
            Block(steel, x, .88f, -7.2f, 1.04f, .09f, .91f);
            Block(brass, x, .73f, -6.75f, .25f, .09f, .03f);
        }
    }

    void Workshop(List<Transform> original)
    {
        // The original east wall ran from z=-8 to 3.5. Retain the returns
        // either side of the new opening and the full duct entrance beyond it.
        Block(concrete, 8, 2.2f, -5.35f, .45f, 4.4f, 5.3f, solid: true);
        Block(concrete, 8, 2.2f, 3.3f, .45f, 4.4f, .4f, solid: true);
        Block(concrete, 8, 3.7f, .2f, .45f, 1.4f, 5.8f, solid: true);
        Block(concrete, 9.9f, -.24f, .2f, 3.8f, .48f, 6.2f, solid: true);
        Block(concrete, 9.9f, 3.67f, .2f, 3.8f, .34f, 6.2f, solid: true);
        Block(concrete, 11.8f, 1.75f, .2f, .35f, 3.5f, 6.2f, solid: true);
        foreach (float z in new[] { -2.8f, 3.2f })
        {
            Block(concrete, 9.9f, 1.75f, z, 3.8f, 3.5f, .2f, solid: true);
            Block(steel, 7.73f, 1.5f, z, .26f, 3, .23f);
        }
        Block(steel, 7.72f, 2.56f, .2f, .25f, .43f, 6.22f);
        Block(steel, 7.72f, 3.08f, .2f, .25f, .61f, 6.22f);
        Sign("ARMOURY   /   UPGRADES", 7.57f, 2.56f, .2f, 90, .031f);
        for (int i = 0; i < 24; i++)
            Block(i % 2 == 0 ? black : brass, 7.8f, .012f, -2.56f + i * .24f, .28f, .02f, .24f);

        // Rotate the original upgrade counter, including its existing colliders.
        var bench = new GameObject("Weapons bench").transform;
        bench.SetParent(section, false);
        bench.SetLocalPositionAndRotation(new Vector3(10.99f, 0, -1.16f), Quaternion.Euler(0, 90, 0));
        foreach (var item in original)
        {
            var point = item.localPosition;
            if (point.x < 4 || point.z < .45f || point.z > 1.35f) continue;
            switch (item.name)
            {
                case "Workbench top":
                case "Workbench chassis":
                case "Drawer face":
                case "Drawer handle":
                case "Spares case":
                case "Case label":
                    item.SetParent(bench, false);
                    item.localPosition = point - new Vector3(5.15f, 0, .9f);
                    break;
            }
        }
        Block(steel, 11, .52f, 1.56f, .72f, 1.04f, 2.26f, solid: true);
        Block(wood, 11, 1.1f, 1.56f, .86f, .14f, 2.56f);
        for (int i = 0; i < 3; i++)
        {
            float y = .21f + i * .29f;
            Block(olive, 10.62f, y, 1.56f, .05f, .27f, 2.16f);
            Block(steel, 10.57f, y, 1.56f, .07f, .05f, .47f);
        }
        foreach (float z in new[] { -1.16f, 1.56f })
        {
            Block(black, 11.54f, 1.96f, z, .14f, 1.57f, 2.6f);
            Block(steel, 11.42f, 2.9f, z, .24f, .32f, 2.58f);
            Block(white, 11.24f, 2.69f, z, .15f, .08f, 2.22f);
            LightAt(10.53f, 2.42f, z, new Color32(255, 218, 157, 255), 2.3f, 4);
        }
        Sign("WEAPONS", 11.28f, 2.9f, -1.16f, 90, .033f);
        Sign("ARMOUR", 11.28f, 2.9f, 1.56f, 90, .033f);
        for (int i = 0; i < 4; i++)
        {
            float z = -2.02f + .54f * i;
            Block(wood, 11.34f, 1.48f, z, .12f, .46f, .19f);
            Block(steel, 11.34f, 1.86f, z, .12f, .42f, .13f);
            Block(black, 11.34f, 2.3f, z, .07f, .52f, .07f);
            Block(olive, 11.33f, 1.72f, z + .1f, .09f, .23f, .09f);
            Block(steel, 11.31f, 1.24f, z, .3f, .06f, .32f);
        }
        foreach (float z in new[] { .85f, 1.56f, 2.27f })
        {
            Block(olive, 11.29f, 1.84f, z, .16f, .7f, .52f);
            Block(steel, 11.18f, 1.9f, z, .08f, .4f, .39f);
            foreach (float offset in new[] { -.16f, .16f })
                Block(olive, 11.28f, 2.28f, z + offset, .13f, .22f, .09f);
            for (int i = -1; i <= 1; i++)
                Block(black, 11.12f, 1.64f, z + .15f * i, .09f, .2f, .13f);
        }
        foreach (float side in new[] { -1f, 1f })
        {
            float z = .2f + side * 2.85f;
            Block(steel, 9.82f, .15f, z, 3.58f, .3f, .09f);
            for (int i = 0; i < 3; i++)
                Block(steel, 9.82f, 3.12f + .09f * i, z, 3.58f, .045f, .045f);
            for (int i = 0; i < 4; i++)
                Block(black, 8.4f + i * .95f, 3.21f, z, .09f, .33f, .09f);
        }
        // Spares and protective kit on the workshop side shelves.
        for (int i = 0; i < 4; i++)
        {
            float y = .32f + i * .63f;
            Block(steel, 9.18f, y, 2.82f, 1.68f, .07f, .45f);
            for (int j = 0; j < 3; j++)
            {
                float x = 8.66f + j * .52f;
                Block(i == 2 ? wood : olive, x, y + .23f, 2.82f, .43f, .38f, .39f);
                Block(brass, x, y + .25f, 2.61f, .14f, .06f, .025f);
            }
        }
        foreach (float x in new[] { 8.34f, 10.02f })
            Block(steel, x, 1.31f, 2.82f, .07f, 2.62f, .47f);
        var shelf = section.gameObject.AddComponent<BoxCollider>();
        shelf.center = new Vector3(9.18f, 1.31f, 2.82f);
        shelf.size = new Vector3(1.68f, 2.62f, .45f);
        Block(wood, 9.16f, 1.8f, -2.62f, 1.72f, 1.18f, .08f);
        for (int i = 0; i < 6; i++)
            Block(concrete, 8.57f + .23f * i, 1.85f, -2.55f, .17f, .57f, .03f);
        Block(olive, 10.97f, 1.2f, 1.52f, .55f, .06f, .85f);
        Block(steel, 10.94f, 1.26f, 1.52f, .39f, .08f, .61f);
        Block(black, 10.87f, 1.24f, -1.24f, .51f, .12f, .36f);
        foreach (float z in new[] { -1.4f, -1.08f })
            Block(steel, 10.87f, 1.35f, z, .48f, .14f, .07f);
    }
}
