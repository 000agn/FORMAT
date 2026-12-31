using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Both rifles are static meshes with palette UVs and separate matte/gloss slots.
internal sealed class RifleFacets : AssetPostprocessor
{
    void OnPostprocessModel(GameObject root)
    {
        if (assetPath != "Assets/Format/GruntArt/SAS_Rifle.fbx" &&
            assetPath != "Assets/Format/TrooperArt/Trooper_BattleRifle.fbx")
            return;

        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = filter.sharedMesh;
            if (!mesh || !mesh.isReadable) continue;
            var positions = mesh.vertices;
            var palette = mesh.uv;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var sections = new int[mesh.subMeshCount][];
            for (int i = 0; i < sections.Length; i++)
            {
                var indices = sections[i] = mesh.GetTriangles(i);
                for (int j = 0; j < indices.Length; j++)
                {
                    int source = indices[j];
                    indices[j] = vertices.Count;
                    vertices.Add(positions[source]);
                    if (palette.Length > 0) uv.Add(palette[source]);
                }
            }
            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = sections.Length;
            for (int i = 0; i < sections.Length; i++)
                mesh.SetTriangles(sections[i], i);
            mesh.RecalculateNormals();
            if (uv.Count > 0) mesh.RecalculateTangents();
        }
    }
}
