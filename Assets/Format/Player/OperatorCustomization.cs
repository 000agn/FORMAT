using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class OperatorCustomization
{
    internal static readonly string[] Slots = { "Helmet", "Plate carrier", "Shirt", "Trousers", "Boots", "Gloves", "Back gear", "Uniform preset",
        "Face covering", "Eyewear", "Headset", "Belt", "Wrist" };
    internal static readonly string[][] Options = {
        new[] { "Class default", "High-cut + headset", "Triple NVG", "Bare head", "Ballistic + visor", "Scout + goggles", "Welder / EOD", "Medic helmet" },
        new[] { "Class default", "Light carrier", "Heavy MOLLE", "No carrier", "Recon harness", "Assault radio rig", "Juggernaut / EOD", "Medic rig" },
        new[] { "Class default", "Olive", "Sand", "Charcoal", "Forest", "Slate", "Navy" },
        new[] { "Class default", "Blue denim", "Sand", "Charcoal", "Forest", "Grey", "Navy" },
        new[] { "Class default", "Dark combat", "Tan combat", "Brown combat" },
        new[] { "Class default", "Dark", "Tan", "Purple", "Black" },
        new[] { "Class default", "Assault pack", "Salvage bat", "No back gear", "Rucksack + bedroll", "Comms pack", "Hydration pack", "Medic backpack" },
        new[] { "Custom / class default", "Scavenger", "Trooper", "Grunt", "Wrecker", "Doc", "Patch" },
        new[] { "Class default", "Black neck gaiter", "Olive face wrap" },
        new[] { "Class default", "Amber goggles", "Smoke goggles" },
        new[] { "Class default", "Radio headset" },
        new[] { "Class default", "Utility belt", "Medic belt" },
        new[] { "Class default", "Field watch", "Signal band" }
    };
    private static readonly int[] Helmets = { -1, 100, 102, 2, 101, 103, 104, 105 };
    private static readonly int[] Carriers = { -1, 106, 107, -1, 108, 109, 110, 111 };
    private static readonly int[] Packs = { -1, 112, 116, -1, 113, 114, 115, 117 };
    private static readonly Color32[] ShirtColors = {
        new(93,102,75,255), new(158,139,108,255), new(52,55,60,255), new(60,73,53,255),
        new(70,80,92,255), new(37,46,61,255) };
    private static readonly Color32[] TrouserColors = {
        new(53,73,99,255), new(163,143,110,255), new(40,44,50,255), new(58,68,50,255),
        new(74,79,86,255), new(40,51,66,255) };
    private static readonly Color32[] GloveColors = {
        new(38,44,52,255), new(125,108,80,255), DocGloves.Purple, new(23,25,29,255) };
    private static readonly int[] PresetShirt = { 0, 1, 2, 4, 3, 5, 6 };
    private static readonly int[] PresetTrousers = { 0, 1, 2, 4, 5, 5, 6 };

    private readonly int[] selection = new int[Slots.Length];
    private readonly Transform[] joints;
    private readonly Transform carrier;
    private readonly Transform pack;
    private readonly Material template;
    private readonly List<Object> owned;
    private readonly Transform[][] accessories;
    private readonly Dictionary<int, GameObject> modules = new();
    private readonly string preference;
    private readonly bool medic;
    private readonly List<Renderer>[] tintTargets = { new(), new(), new() };
    private readonly MaterialPropertyBlock properties = new();
    private Transform importedCarrier;
    private Transform importedBack;

    internal OperatorCustomization(int seed, int body, Transform[] joints, Transform carrier, Transform pack,
        Material template, List<Object> owned, Transform[][] accessories)
    {
        this.joints = joints;
        this.carrier = carrier;
        this.pack = pack;
        this.template = template;
        this.owned = owned;
        this.accessories = accessories;
        preference = "FORMAT.outfit." + seed + ".";
        medic = seed == 13;
        if (body == 1 || (body == 0 && seed == 23))
            InstallBody("OperatorV9_scavenger");
        else if (body == 2 || (body == 0 && seed == 11))
            InstallBody("OperatorV9_trooper");
        CacheTintTargets();
        for (int slot = 0; slot < Slots.Length; slot++)
            Set(slot, Mathf.Clamp(PlayerPrefs.GetInt(preference + slot), 0, Options[slot].Length - 1), false);
    }

    internal string Value(int slot) => Options[slot][selection[slot]];
    internal int Selection(int slot) => selection[slot];
    internal void Pick(int slot, int option) => Set(slot, option, true);

    internal void Cycle(int slot, int step) =>
        Set(slot, (selection[slot] + step + Options[slot].Length) % Options[slot].Length, true);

    internal void Reset()
    {
        for (int slot = 0; slot < Slots.Length; slot++)
            Set(slot, 0, true);
    }

    private void Set(int slot, int option, bool save)
    {
        selection[slot] = option;
        switch (slot)
        {
            case 0:
                SwitchVisual(joints[2], option, Helmets, true);
                break;
            case 1:
                carrier.gameObject.SetActive(option == 0);
                if (importedCarrier != null) importedCarrier.gameObject.SetActive(option == 0);
                ToggleModules(joints[1], option, Carriers, true);
                break;
            case 2:
                ApplyTint(0, option, ShirtColors);
                break;
            case 3:
                ApplyTint(1, option, TrouserColors);
                break;
            case 4:
                ToggleBoots(option);
                break;
            case 5:
                ApplyTint(2, option, GloveColors);
                break;
            case 6:
                pack.gameObject.SetActive(option == 0);
                if (importedBack != null) importedBack.gameObject.SetActive(option == 0);
                ToggleModules(joints[1], option, Packs, true);
                break;
            case 7 when save:
                Set(2, PresetShirt[option], true);
                Set(3, PresetTrousers[option], true);
                selection[7] = option;
                break;
            case >= 8:
                Transform[] choices = accessories[slot - 8];
                for (int i = 0; i < choices.Length; i++)
                    choices[i].gameObject.SetActive(option == i + 1);
                break;
        }
        if (save)
        {
            PlayerPrefs.SetInt(preference + slot, option);
            if (slot == 2 || slot == 3)
            {
                selection[7] = 0;
                PlayerPrefs.SetInt(preference + 7, 0);
            }
        }
    }

    private void CacheTintTargets()
    {
        foreach (int index in new[] { 1, 3, 4, 5, 6 })
        foreach (var renderer in joints[index].GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.enabled && !renderer.transform.IsChildOf(carrier) && !renderer.transform.IsChildOf(pack)
                && (importedCarrier == null || !renderer.transform.IsChildOf(importedCarrier))
                && (importedBack == null || !renderer.transform.IsChildOf(importedBack)))
                tintTargets[0].Add(renderer);
        }
        foreach (int index in new[] { 0, 9, 10, 11, 12 })
        foreach (var renderer in joints[index].GetComponentsInChildren<MeshRenderer>(true))
            if (renderer.enabled && (renderer.name.Contains("Trouser") || renderer.name == "Calf" ||
                renderer.name == "Seat" || renderer.name.StartsWith("V9 fabric")))
                tintTargets[1].Add(renderer);
        foreach (int index in new[] { 7, 8 })
        foreach (var renderer in joints[index].GetComponentsInChildren<MeshRenderer>(true))
            if (renderer.enabled)
                tintTargets[2].Add(renderer);
    }

    private void ApplyTint(int target, int option, Color32[] palette)
    {
        properties.Clear();
        if (option != 0)
            properties.SetColor("_BaseColor", palette[option - 1]);
        else if (target == 2 && medic)
            properties.SetColor("_BaseColor", DocGloves.Purple);
        foreach (var renderer in tintTargets[target])
            renderer.SetPropertyBlock(properties.isEmpty ? null : properties);
    }

    private void SwitchVisual(Transform socket, int option, int[] keys, bool shadows)
    {
        foreach (Transform child in socket)
            if (!child.name.StartsWith("Module ") && !child.name.StartsWith("Accessory "))
                child.gameObject.SetActive(option == 0);
        ToggleModules(socket, option, keys, shadows);
    }

    private void ToggleModules(Transform socket, int option, int[] keys, bool shadows)
    {
        for (int i = 1; i < keys.Length; i++)
        {
            int key = keys[i];
            if (key < 0) continue;
            if (option == i && !modules.ContainsKey(key))
            {
                Vector3 offset = socket == joints[2] ? new Vector3(0, .095f, 0) : new Vector3(0, -.13f, 0);
                modules[key] = LoadModule(key, socket, offset, shadows);
            }
            if (modules.TryGetValue(key, out GameObject part) && part != null)
                part.SetActive(option == i);
        }
    }

    private void ToggleBoots(int option)
    {
        for (int side = 0; side < 2; side++)
        {
            Transform foot = joints[13 + side];
            foreach (Transform child in foot)
                if (!child.name.StartsWith("Module "))
                    child.gameObject.SetActive(option == 0);
            for (int style = 0; style < 3; style++)
            {
                int key = 118 + style * 2 + side;
                if (option == style + 1 && !modules.ContainsKey(key))
                    modules[key] = LoadModule(key, foot, new Vector3(0, -.06f, 0), false);
                if (modules.TryGetValue(key, out GameObject part) && part != null)
                    part.SetActive(option == style + 1);
            }
        }
    }

    private GameObject LoadModule(int key, Transform socket, Vector3 offset, bool shadows)
    {
        int index = key >= 100 ? key - 100 : key;
        using BinaryReader data = Open(key >= 100 ? "OperatorKitV11" : "OperatorModules");
        if (data == null || index >= data.ReadInt32())
            return null;
        for (int i = 0; i < index; i++)
            SkipGroup(data);
        var part = ReadGroup(data, socket, "Module " + key, offset, shadows);
        if (key >= 106 && key <= 117)
            part.transform.localScale = new Vector3(1.20f, 1.13f, 1.45f);
        return part;
    }

    private void InstallBody(string name)
    {
        using BinaryReader data = Open(name);
        if (data == null || data.ReadInt32() != joints.Length + 2)
            return;
        for (int index = 0; index < joints.Length; index++)
        {
            foreach (Transform child in joints[index])
                if (child.name != "Closed glove" && child != carrier && child != pack &&
                    !child.name.StartsWith("Accessory "))
                    foreach (Renderer part in child.GetComponentsInChildren<Renderer>(true))
                        part.enabled = false;
            Vector3 offset = index == 1 ? new Vector3(0, -.12f, 0) :
                index == 2 ? new Vector3(0, .095f, 0) :
                index >= 13 ? new Vector3(0, -.055f, 0) : Vector3.zero;
            var partRoot = ReadGroup(data, joints[index], "V9 body", offset, index == 1 || index == 2);
            if (index >= 3 && index <= 8)
                partRoot.transform.localRotation = Quaternion.Euler(0, 0, index % 2 == 0 ? 90 : -90);
        }
        foreach (var renderer in carrier.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
        foreach (var renderer in pack.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
        importedCarrier = ReadGroup(data, joints[1], "V9 carrier", new Vector3(0, -.12f, 0), true).transform;
        importedBack = ReadGroup(data, joints[1], "V9 back gear", new Vector3(0, -.12f, 0), true).transform;
        if (importedBack.childCount == 0)
            foreach (var renderer in pack.GetComponentsInChildren<Renderer>(true)) renderer.enabled = true;
    }

    private GameObject ReadGroup(BinaryReader data, Transform socket, string name, Vector3 offset, bool shadows)
    {
        var root = new GameObject(name);
        root.transform.SetParent(socket, false);
        root.transform.localPosition = offset;
        int sections = data.ReadInt32();
        for (int section = 0; section < sections; section++)
        {
            var color = new Color(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
            int count = data.ReadInt32();
            Vector3[] vertices = ReadVectors(data, count);
            Vector3[] normals = ReadVectors(data, count);
            var triangles = new int[count];
            for (int i = 0; i < count; i++) triangles[i] = i;
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            owned.Add(mesh);
            var material = new Material(template);
            material.SetTexture("_BaseMap", Texture2D.whiteTexture);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", .18f);
            owned.Add(material);
            bool fabric = color.b >= color.r * .95f || color.r > .33f;
            var part = new GameObject(fabric ? "V9 fabric surface" : "Surface");
            part.transform.SetParent(root.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var render = part.AddComponent<MeshRenderer>();
            render.sharedMaterial = material;
            if (shadows) render.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
        return root;
    }

    private static BinaryReader Open(string name)
    {
        TextAsset asset = Resources.Load<TextAsset>(name);
        Stream stream = asset != null ? new MemoryStream(asset.bytes) :
            Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream == null)
            return null;
        using var compressed = new GZipStream(stream, CompressionMode.Decompress);
        var expanded = new MemoryStream();
        compressed.CopyTo(expanded);
        expanded.Position = 0;
        return new BinaryReader(expanded);
    }

    private static void SkipGroup(BinaryReader data)
    {
        int sections = data.ReadInt32();
        for (int i = 0; i < sections; i++)
        {
            data.BaseStream.Seek(3 * sizeof(float), SeekOrigin.Current);
            int count = data.ReadInt32();
            data.BaseStream.Seek(count * 6L * sizeof(float), SeekOrigin.Current);
        }
    }

    private static Vector3[] ReadVectors(BinaryReader data, int count)
    {
        var values = new Vector3[count];
        for (int i = 0; i < count; i++) values[i] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
        return values;
    }
}
