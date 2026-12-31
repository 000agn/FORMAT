using System.Collections.Generic;
using UnityEngine;

internal sealed class DocGloves : MonoBehaviour
{
    internal static readonly Color Purple = new Color32(159, 104, 241, 255);
    private readonly List<Mesh> ownedMeshes = new();
    private Material gloves;

    internal void Apply()
    {
        Animator rig = GetComponentInChildren<Animator>(true);
        if (rig == null || !rig.isHuman)
            return;

        Transform left = rig.GetBoneTransform(HumanBodyBones.LeftHand);
        Transform right = rig.GetBoneTransform(HumanBodyBones.RightHand);
        if (left == null || right == null)
            return;

        int[] face = new int[3];
        foreach (SkinnedMeshRenderer skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Mesh original = skin.sharedMesh;
            if (original == null || !original.isReadable)
                continue;

            Transform[] bones = skin.bones;
            var handBones = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
                handBones[i] = bones[i] != null && (bones[i] == left || bones[i] == right ||
                    bones[i].IsChildOf(left) || bones[i].IsChildOf(right));

            var weights = original.boneWeights;
            var handVertices = new bool[weights.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                BoneWeight w = weights[i];
                handVertices[i] = Weight(w.boneIndex0, w.weight0) + Weight(w.boneIndex1, w.weight1) +
                    Weight(w.boneIndex2, w.weight2) + Weight(w.boneIndex3, w.weight3) >= 0.55f;
            }

            var gloveTriangles = new List<int>();
            var bodyTriangles = new List<int>[original.subMeshCount];
            for (int section = 0; section < original.subMeshCount; section++)
            {
                bodyTriangles[section] = new List<int>();
                int[] triangles = original.GetTriangles(section);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    face[0] = triangles[i];
                    face[1] = triangles[i + 1];
                    face[2] = triangles[i + 2];
                    int handCount = (handVertices[face[0]] ? 1 : 0) + (handVertices[face[1]] ? 1 : 0) +
                        (handVertices[face[2]] ? 1 : 0);
                    (handCount >= 2 ? gloveTriangles : bodyTriangles[section]).AddRange(face);
                }
            }
            if (gloveTriangles.Count == 0)
                continue;

            Material[] bodyMaterials = skin.sharedMaterials;
            if (gloves == null)
            {
                gloves = new Material(bodyMaterials[0]) { name = "Doc purple medical gloves" };
                gloves.SetTexture("_BaseMap", Texture2D.whiteTexture);
                gloves.SetColor("_BaseColor", Purple);
                gloves.SetFloat("_Smoothness", 0.35f);
            }
            Mesh mesh = Instantiate(original);
            mesh.name = "Doc with medical gloves";
            mesh.subMeshCount = bodyTriangles.Length + 1;
            var materials = new Material[mesh.subMeshCount];
            for (int i = 0; i < bodyTriangles.Length; i++)
            {
                mesh.SetTriangles(bodyTriangles[i], i, false);
                materials[i] = bodyMaterials[Mathf.Min(i, bodyMaterials.Length - 1)];
            }
            mesh.SetTriangles(gloveTriangles, bodyTriangles.Length, false);
            materials[bodyTriangles.Length] = gloves;
            skin.sharedMesh = mesh;
            skin.sharedMaterials = materials;
            ownedMeshes.Add(mesh);
            Debug.Log($"Doc glove material applied to {gloveTriangles.Count / 3} hand triangles.");

            float Weight(int bone, float value) => value > 0f && handBones[bone] ? value : 0f;
        }
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in ownedMeshes)
            Destroy(mesh);
        if (gloves != null)
            Destroy(gloves);
    }
}
