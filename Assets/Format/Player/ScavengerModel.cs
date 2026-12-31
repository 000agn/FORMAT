using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

internal static class ScavengerModel
{
    internal static void Apply(Transform[] sockets, Material template, List<Object> owned)
    {
        TextAsset asset = Resources.Load<TextAsset>("ScavengerV6");
        using Stream stream = asset != null ? new MemoryStream(asset.bytes) :
            Assembly.GetExecutingAssembly().GetManifestResourceStream("ScavengerV6");
        if (stream == null)
            return;

        using var reader = new BinaryReader(stream);
        if (reader.ReadInt32() != sockets.Length)
            return;
        for (int joint = 0; joint < sockets.Length; joint++)
        {
            Transform socket = sockets[joint];
            foreach (Transform child in socket)
            {
                if (child.name == "Closed glove")
                    continue;
                foreach (Renderer part in child.GetComponentsInChildren<Renderer>(true))
                    part.enabled = false;
            }

            Transform model = new GameObject("Scavenger v6 geometry").transform;
            model.SetParent(socket, false);
            if (joint == 1) model.localPosition = new Vector3(0f, -.13f, 0f);
            if (joint == 2) model.localPosition = new Vector3(0f, .097f, 0f);
            if (joint >= 3 && joint <= 8)
                model.localRotation = Quaternion.Euler(0, 0, joint % 2 == 0 ? 90 : -90);
            if (joint >= 13) model.localPosition = new Vector3(0f, -.055f, 0f);

            int groups = reader.ReadInt32();
            for (int section = 0; section < groups; section++)
            {
                var color = new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                int count = reader.ReadInt32();
                var vertices = new Vector3[count];
                var triangles = new int[count];
                for (int i = 0; i < count; i++)
                {
                    vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    triangles[i] = i;
                }
                var mesh = new Mesh { name = "Scavenger v6" };
                mesh.vertices = vertices;
                mesh.triangles = triangles;
                mesh.RecalculateNormals();
                owned.Add(mesh);

                var material = new Material(template) { name = "Scavenger v6 finish" };
                material.SetTexture("_BaseMap", Texture2D.whiteTexture);
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", .18f);
                owned.Add(material);
                var partObject = new GameObject("Surface");
                partObject.transform.SetParent(model, false);
                partObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                partObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
        }
        Debug.Log("Scavenger v6 fitted to the operator rig.");
    }
}
