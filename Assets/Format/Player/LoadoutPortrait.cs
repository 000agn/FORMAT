using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal sealed class LoadoutPortrait : IDisposable
{
    private readonly GameObject stage;
    private readonly GameObject[] models;
    private readonly Camera camera;
    private readonly List<Fragment> fragments = new();
    private GameObject kitLayout;
    private int visibleIndex;
    private sealed class Fragment
    {
        public Transform Part;
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 Spin;
    }
    public RenderTexture Texture { get; }

    public LoadoutPortrait(params GameObject[] characters)
    {
        stage = new GameObject("Loadout portrait stage");
        stage.transform.position = new Vector3(0, -1000, 0);
        Texture = new RenderTexture(840, 975, 24) { name = "Selected class portrait" };

        camera = new GameObject("Portrait camera").AddComponent<Camera>();
        camera.transform.SetParent(stage.transform, false);
        camera.transform.localPosition = new Vector3(0, 1.22f, 3.6f);
        camera.transform.LookAt(stage.transform.position + Vector3.up * 0.96f);
        camera.orthographic = true;
        camera.orthographicSize = 1.06f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 8;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.087f, 0.125f, 0.125f);
        camera.targetTexture = Texture;
        camera.allowHDR = false;
        camera.useOcclusionCulling = false;

        Lamp(new Vector3(1.8f, 2.7f, 2.8f), new Color(1f, 0.87f, 0.70f), 34f);
        Lamp(new Vector3(-1.6f, 1.8f, -1f), new Color(0.49f, 0.83f, 1f), 31f);
        Lamp(new Vector3(-1.1f, 1.3f, 2f), new Color(0.70f, 0.86f, 1f), 10f);
        models = Array.ConvertAll(characters, Clone);
    }

    public void Show(int index)
    {
        ClearKitLayout();
        visibleIndex = index;
        stage.SetActive(true);
        for (int i = 0; i < models.Length; i++)
            models[i].SetActive(i == index);
    }

    public void Rotate(int index, float degrees)
    {
        models[index].transform.Rotate(Vector3.up, degrees, Space.Self);
    }

    public void Zoom(float wheel)
    {
        camera.orthographicSize = Mathf.Clamp(camera.orthographicSize - wheel * .0012f, .56f, 1.14f);
    }

    public void Refresh(int index, GameObject character)
    {
        ClearKitLayout();
        ClearFragments();
        GameObject previous = models[index];
        GameObject replacement = Clone(character);
        replacement.transform.localRotation = previous.transform.localRotation;
        replacement.SetActive(index == visibleIndex);
        previous.SetActive(false);
        Object.Destroy(previous);
        models[index] = replacement;
    }

    public void BreakApart(int index)
    {
        Show(index);
        foreach (var part in models[index].GetComponentsInChildren<MeshRenderer>())
            Detach(part);
    }

    public void DetachAt(int index, Vector2 viewport)
    {
        if (kitLayout != null)
            return;
        Ray ray = camera.ViewportPointToRay(viewport);
        MeshRenderer selected = null;
        float nearest = float.PositiveInfinity;
        foreach (var part in models[index].GetComponentsInChildren<MeshRenderer>())
        {
            if (!part.enabled || !part.bounds.IntersectRay(ray, out float distance) || distance >= nearest)
                continue;
            selected = part;
            nearest = distance;
        }
        if (selected != null)
            Detach(selected);
    }

    public void LayOutKit(int index)
    {
        Show(index);
        ClearFragments();
        kitLayout = new GameObject("Equipped kit layout");
        kitLayout.transform.SetParent(stage.transform, false);
        var buckets = new List<MeshRenderer>[6];
        for (int i = 0; i < buckets.Length; i++) buckets[i] = new List<MeshRenderer>();
        foreach (var part in models[index].GetComponentsInChildren<MeshRenderer>())
        {
            if (!part.enabled) continue;
            int slot = KitSlot(part.transform, models[index].transform);
            if (slot >= 0) buckets[slot].Add(part);
        }
        for (int slot = 0; slot < buckets.Length; slot++)
        {
            var parts = buckets[slot];
            if (parts.Count == 0) continue;
            Bounds bounds = parts[0].bounds;
            foreach (var part in parts) bounds.Encapsulate(part.bounds);
            float size = Mathf.Max(.05f, Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z));
            float scale = .55f / size;
            Vector3 center = stage.transform.position + new Vector3((slot % 2 - .5f) * .83f, 1.65f - slot / 2 * .62f, 0);
            foreach (var part in parts)
            {
                if (!part.TryGetComponent(out MeshFilter filter)) continue;
                var copy = new GameObject(part.name);
                copy.transform.SetParent(kitLayout.transform, false);
                copy.transform.SetPositionAndRotation(center + (part.transform.position - bounds.center) * scale, part.transform.rotation);
                copy.transform.localScale = part.transform.lossyScale * scale;
                copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var renderer = copy.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = part.sharedMaterials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var overrides = new MaterialPropertyBlock();
                part.GetPropertyBlock(overrides);
                renderer.SetPropertyBlock(overrides);
            }
        }
        foreach (var model in models)
            model.SetActive(false);
    }

    private static int KitSlot(Transform part, Transform root)
    {
        for (Transform node = part; node != null && node != root; node = node.parent)
        {
            string name = node.name;
            if (name.StartsWith("Module ") && int.TryParse(name.Substring(7), out int id))
            {
                if (id == 2 || (id >= 100 && id <= 105) || id >= 200) return 0;
                if (id <= 111) return 1;
                if (id <= 117) return 2;
                return 4;
            }
            if (name == "Head assembly") return 0;
            if (name == "Plate carrier" || name == "V9 carrier") return 1;
            if (name == "Backpack" || name == "V9 back gear") return 2;
            if (name == "Glove") return 3;
            if (name == "Boot") return 4;
            if (name == "Knee guard") return 5;
        }
        return -1;
    }

    private void ClearKitLayout()
    {
        if (kitLayout == null) return;
        kitLayout.SetActive(false);
        Object.Destroy(kitLayout);
        kitLayout = null;
    }

    private void Detach(MeshRenderer part)
    {
        if (!part.enabled || !part.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
            return;
        var piece = new GameObject("Preview fragment");
        piece.transform.SetParent(stage.transform, false);
        piece.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation);
        piece.transform.localScale = part.transform.lossyScale;
        piece.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
        var renderer = piece.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = part.sharedMaterials;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        var overrides = new MaterialPropertyBlock();
        part.GetPropertyBlock(overrides);
        if (!overrides.isEmpty)
            renderer.SetPropertyBlock(overrides);
        part.enabled = false;
        Vector3 direction = part.bounds.center - (stage.transform.position + Vector3.up);
        fragments.Add(new Fragment
        {
            Part = piece.transform,
            Position = piece.transform.localPosition,
            Velocity = direction.normalized * .8f + UnityEngine.Random.insideUnitSphere * .62f + Vector3.up,
            Spin = UnityEngine.Random.insideUnitSphere * 210f
        });
    }

    public void UpdateFragments(float delta)
    {
        foreach (var item in fragments)
        {
            item.Velocity += Vector3.down * (4.5f * delta);
            item.Position += item.Velocity * delta;
            if (item.Position.y < .06f)
            {
                item.Position.y = .06f;
                item.Velocity = new Vector3(item.Velocity.x * .8f, Mathf.Max(0, -item.Velocity.y * .25f), item.Velocity.z * .8f);
                item.Spin *= .75f;
            }
            item.Part.localPosition = item.Position;
            item.Part.Rotate(item.Spin * delta);
        }
    }

    private void ClearFragments()
    {
        foreach (var fragment in fragments)
            Object.Destroy(fragment.Part.gameObject);
        fragments.Clear();
    }

    public void Hide()
    {
        ClearKitLayout();
        ClearFragments();
        stage.SetActive(false);
    }

    internal void ShowRam(int index, int count)
    {
        var rack = Array.Find(models[index].GetComponentsInChildren<Transform>(true), part => part.name == "RAM rack");
        if (!rack) return;
        for (int i = 0; i < rack.childCount - 1; i++)
            rack.GetChild(i + 1).gameObject.SetActive(i < count);
    }

    public void Dispose()
    {
        Object.Destroy(stage);
        Texture.Release();
        Object.Destroy(Texture);
    }

    private void Lamp(Vector3 position, Color tint, float intensity)
    {
        Light light = new GameObject("Portrait light").AddComponent<Light>();
        light.transform.SetParent(stage.transform, false);
        light.transform.localPosition = position;
        light.type = LightType.Point;
        light.color = tint;
        light.intensity = intensity;
        light.range = 6f;
    }

    private GameObject Clone(GameObject original)
    {
        var turntable = new GameObject(original.name + " preview");
        turntable.transform.SetParent(stage.transform, false);
        turntable.transform.localRotation = Quaternion.Euler(0, -19f, 0);
        GameObject model = Object.Instantiate(original, turntable.transform, false);
        Renderer[] sourceRenderers = original.GetComponentsInChildren<Renderer>(true);
        Renderer[] previewRenderers = model.GetComponentsInChildren<Renderer>(true);
        var properties = new MaterialPropertyBlock();
        for (int i = 0; i < previewRenderers.Length; i++)
        {
            Renderer part = previewRenderers[i];
            sourceRenderers[i].GetPropertyBlock(properties);
            if (!properties.isEmpty)
                part.SetPropertyBlock(properties);
            for (int slot = 0; slot < part.sharedMaterials.Length; slot++)
            {
                sourceRenderers[i].GetPropertyBlock(properties, slot);
                if (!properties.isEmpty)
                    part.SetPropertyBlock(properties, slot);
            }
            part.shadowCastingMode = ShadowCastingMode.Off;
            if (part is SkinnedMeshRenderer skin)
                skin.updateWhenOffscreen = true;
        }
        model.SetActive(true);
        Animator rig = model.GetComponentInChildren<Animator>();
        if (rig != null && rig.isHuman && !StoreMotion.Attach(rig, "Stand_Idle_03_LookAround"))
        {
            rig.enabled = false;
            LowerArm(rig, turntable.transform, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm);
            LowerArm(rig, turntable.transform, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm);
        }
        return turntable;
    }

    private static void LowerArm(Animator rig, Transform facing, HumanBodyBones upper, HumanBodyBones lower)
    {
        Transform shoulder = rig.GetBoneTransform(upper);
        Transform elbow = rig.GetBoneTransform(lower);
        if (shoulder == null || elbow == null)
            return;

        Vector3 current = elbow.position - shoulder.position;
        float side = Mathf.Sign(Vector3.Dot(current, facing.right));
        Vector3 rest = facing.right * (0.24f * side) - facing.up + facing.forward * 0.09f;
        shoulder.rotation = Quaternion.FromToRotation(current, rest) * shoulder.rotation;
    }
}
