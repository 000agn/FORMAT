using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal sealed class LoadoutPortrait : IDisposable
{
    private readonly GameObject stage;
    private readonly GameObject[] models;
    public RenderTexture Texture { get; }

    public LoadoutPortrait(params GameObject[] characters)
    {
        stage = new GameObject("Loadout portrait stage");
        stage.transform.position = new Vector3(0, -1000, 0);
        Texture = new RenderTexture(840, 975, 24) { name = "Selected class portrait" };

        var camera = new GameObject("Portrait camera").AddComponent<Camera>();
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
        stage.SetActive(true);
        for (int i = 0; i < models.Length; i++)
            models[i].SetActive(i == index);
    }

    public void Rotate(int index, float degrees)
    {
        models[index].transform.Rotate(Vector3.up, degrees, Space.Self);
    }

    public void Hide() => stage.SetActive(false);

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
        if (rig != null && rig.isHuman)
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
