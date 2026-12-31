using System;
using System.Collections.Generic;
using UnityEngine;

internal static class CastleBravoWeapons
{
    private static readonly Dictionary<Material, Material> convertedMaterials = new();

    internal static Transform Mount(string name, Transform parent, Vector3 offset, float scale)
    {
        GameObject source = Resources.Load<GameObject>("LocalStore/Weapons/" + name);
        if (!source) return null;

        Transform model = UnityEngine.Object.Instantiate(source, parent, false).transform;
        model.SetLocalPositionAndRotation(offset, Quaternion.identity);
        model.localScale = Vector3.one * scale;
        foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material original = materials[i];
                if (!lit || !original || !original.shader || original.shader.name != "Standard") continue;
                if (!convertedMaterials.TryGetValue(original, out Material converted) || !converted)
                {
                    converted = new Material(lit) { name = original.name + " (FORMAT)" };
                    converted.SetTexture("_BaseMap", original.mainTexture);
                    converted.SetColor("_BaseColor", original.color);
                    converted.SetFloat("_Smoothness", .24f);
                    convertedMaterials[original] = converted;
                }
                materials[i] = converted;
            }
            renderer.sharedMaterials = materials;
        }
        Debug.Log("Mounted Castle Bravo weapon: " + name);
        return model;
    }

    internal static Transform Part(Transform model, string name) =>
        Array.Find(model.GetComponentsInChildren<Transform>(true), part => part.name == name);
}
