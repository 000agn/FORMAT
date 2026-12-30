using UnityEngine;

[RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
public sealed class WorldSignFont : MonoBehaviour
{
    private TextMesh label;
    private Material signMaterial;

    private void OnEnable()
    {
        label = GetComponent<TextMesh>();
        signMaterial = GetComponent<MeshRenderer>().sharedMaterial;
        if (label.font == null || signMaterial == null)
            return;

        Font.textureRebuilt += UpdateAtlas;
        UpdateAtlas(label.font);
    }

    private void OnDisable()
    {
        Font.textureRebuilt -= UpdateAtlas;
    }

    private void UpdateAtlas(Font font)
    {
        if (font == label.font)
            signMaterial.mainTexture = font.material.mainTexture;
    }
}
