using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal sealed class EquipmentPortraits : IDisposable
{
    private readonly GameObject stage = new("Equipment portrait stage");
    private readonly GameObject[] kits = new GameObject[2];
    private readonly RenderTexture[] textures = new RenderTexture[4];

    public EquipmentPortraits(PlayerClassSelect.Kit standard, PlayerClassSelect.Kit trooper, GameObject pistol)
    {
        stage.transform.position = new Vector3(0, -1020, 0);
        kits[0] = BuildKit(standard, pistol);
        kits[1] = BuildKit(trooper);
        for (int i = 0; i < textures.Length; i++)
        {
            var camera = new GameObject("Equipment portrait camera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            camera.transform.localPosition = new Vector3(i * 12f, 0.15f, 3f);
            camera.transform.LookAt(stage.transform.position + Vector3.right * (i * 12f));
            camera.orthographic = true;
            camera.orthographicSize = 0.51f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.083f, 0.117f, 0.12f);
            camera.allowHDR = false;
            camera.useOcclusionCulling = false;
            textures[i] = new RenderTexture(460, 180, 24) { name = "Equipment tile" };
            camera.targetTexture = textures[i];

            Light lamp = new GameObject("Equipment portrait lamp").AddComponent<Light>();
            lamp.transform.SetParent(stage.transform, false);
            lamp.transform.localPosition = new Vector3(i * 12f - 0.45f, 1.1f, 1.8f);
            lamp.type = LightType.Point;
            lamp.color = new Color(0.92f, 0.96f, 1f);
            lamp.range = 4f;
            lamp.intensity = 22f;
        }
    }

    public RenderTexture this[int index] => textures[index];

    public void RefreshSockets(int primary, RifleAttachments attachments)
    {
        var model = kits[primary].transform.GetChild(0).GetChild(0);
        if (attachments.ReceiverMesh) model.GetComponent<MeshFilter>().sharedMesh = attachments.ReceiverMesh;
        for (int i = 0; i < RifleAttachments.Slots.Length; i++)
            model.Find("Socket " + RifleAttachments.Slots[i]).gameObject.SetActive(attachments.Has(i));
    }

    public void Show(int primary, int utility, int melee)
    {
        stage.SetActive(true);
        for (int kit = 0; kit < kits.Length; kit++)
        {
            kits[kit].SetActive(true);
            kits[kit].transform.GetChild(0).gameObject.SetActive(primary == kit);
            kits[kit].transform.GetChild(1).gameObject.SetActive(utility == kit);
            kits[kit].transform.GetChild(2).gameObject.SetActive(melee == kit);
        }
    }

    public void Hide() => stage.SetActive(false);

    public void Dispose()
    {
        Object.Destroy(stage);
        foreach (RenderTexture texture in textures)
        {
            texture.Release();
            Object.Destroy(texture);
        }
    }

    private GameObject BuildKit(PlayerClassSelect.Kit kit, GameObject pistol = null)
    {
        var row = new GameObject("Equipment preview kit");
        row.transform.SetParent(stage.transform, false);
        AddProp(kit.rifle.PortraitModel, 0, new Vector3(0, 88, -6));
        AddProp(kit.utility.gameObject, 1, new Vector3(5, -18, 0));
        AddProp(kit.knife.gameObject, 2, new Vector3(0, 80, -12));
        if (pistol) AddProp(pistol, 3, new Vector3(0, 88, -4));
        return row;

        void AddProp(GameObject source, int index, Vector3 rotation)
        {
            var mount = new GameObject("Equipment preview mount").transform;
            mount.SetParent(row.transform, false);
            Quaternion baseRotation = index == 1 ? Quaternion.identity : Quaternion.Euler(rotation);
            mount.localRotation = baseRotation;
            var model = Object.Instantiate(source, mount, false);
            if (index == 0)
                model.transform.localPosition = Vector3.zero;
            else
                model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            model.SetActive(true);

            var parts = model.GetComponentsInChildren<Renderer>();
            foreach (Renderer part in parts)
                part.shadowCastingMode = ShadowCastingMode.Off;
            if (parts.Length == 0)
                return;

            Bounds bounds = parts[0].bounds;
            foreach (Renderer part in parts)
                bounds.Encapsulate(part.bounds);
            if (index == 2 && bounds.size.z > bounds.size.x * 1.30f)
            {
                mount.Rotate(0f, 90f, 0f, Space.World);
                bounds = parts[0].bounds;
                foreach (Renderer part in parts)
                    bounds.Encapsulate(part.bounds);
            }
            float width = index == 1 ? 1.12f : 2.12f;
            float scale = Mathf.Min(width / Mathf.Max(bounds.size.x, 0.04f), 0.83f / Mathf.Max(bounds.size.y, 0.04f));
            Vector3 offset = bounds.center - mount.position;
            mount.localScale = Vector3.one * scale;
            mount.localPosition = Vector3.right * (index * 12f) - offset * scale;
        }
    }
}
