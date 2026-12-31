using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal sealed class RobotComparisonDisplay : MonoBehaviour
{
    private Vector3 anchor;
    private float phase;

    internal static void Place(Transform street, Action<Object> own)
    {
        TextAsset asset = Resources.Load<TextAsset>("ComparisonFleet");
        using Stream stream = asset != null ? new MemoryStream(asset.bytes) :
            Assembly.GetExecutingAssembly().GetManifestResourceStream("ComparisonFleet");
        if (stream == null)
            return;

        using var reader = new BinaryReader(stream);
        float[] columns = { -4.8f, -2.4f, 0f, 2.4f, 4.8f };
        int displayed = 0;
        int units = reader.ReadInt32();
        for (int index = 0; index < units; index++)
        {
            string name = Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32()));
            if (name == "Hive Tender" || name == "Hound")
            {
                SkipModel(reader);
                continue;
            }

            Transform display = new GameObject(name + " comparison model").transform;
            display.SetParent(street, false);
            bool landed = name == "Dropship";
            display.SetLocalPositionAndRotation(
                landed ? new Vector3(12.1f, 0f, 75.8f) : new Vector3(columns[displayed], 2.8f, 75f),
                Quaternion.Euler(0, landed ? 152f : 180f, 0));

            int groups = reader.ReadInt32();
            float bottom = float.PositiveInfinity;
            for (int section = 0; section < groups; section++)
            {
                var color = new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                float metallic = reader.ReadSingle();
                float roughness = reader.ReadSingle();
                bool emissive = reader.ReadInt32() != 0;
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.color = emissive ? Color.red : color;
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Smoothness", 1f - roughness);
                if (emissive)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", Color.red * 2f);
                }
                own(material);

                int count = reader.ReadInt32();
                Vector3[] vertices = ReadVectors(reader, count);
                Vector3[] normals = ReadVectors(reader, count);
                int[] triangles = new int[reader.ReadInt32()];
                for (int i = 0; i < triangles.Length; i++)
                    triangles[i] = reader.ReadInt32();
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.vertices = vertices;
                mesh.normals = normals;
                mesh.triangles = triangles;
                bottom = Mathf.Min(bottom, mesh.bounds.min.y);
                own(mesh);

                var part = new GameObject("Surface " + section);
                part.transform.SetParent(display, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            if (landed)
            {
                display.localPosition += Vector3.up * (-.11f - bottom);
                Debug.Log("Cromwell Place dropship spawned on its landing gear.");
                continue;
            }
            var hover = display.gameObject.AddComponent<RobotComparisonDisplay>();
            hover.anchor = display.localPosition;
            hover.phase = displayed++ * 1.4f;
        }
        Debug.Log("Cromwell Place hovering drones spawned: " + displayed);
    }

    private static void SkipModel(BinaryReader reader)
    {
        int groups = reader.ReadInt32();
        for (int section = 0; section < groups; section++)
        {
            reader.BaseStream.Seek(6 * sizeof(float), SeekOrigin.Current);
            int vertices = reader.ReadInt32();
            reader.BaseStream.Seek(vertices * 6L * sizeof(float), SeekOrigin.Current);
            int indices = reader.ReadInt32();
            reader.BaseStream.Seek(indices * (long)sizeof(int), SeekOrigin.Current);
        }
    }

    private static Vector3[] ReadVectors(BinaryReader reader, int count)
    {
        var result = new Vector3[count];
        for (int i = 0; i < count; i++)
            result[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        return result;
    }

    private void Update()
    {
        transform.localPosition = anchor + Vector3.up * (.14f * Mathf.Sin(Time.time * 1.8f + phase));
    }
}
