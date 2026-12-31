using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal sealed class RobotComparisonDisplay : MonoBehaviour
{
    [SerializeField] private Vector3 anchor;
    [SerializeField] private float phase;

    internal static void Build(Transform street, Transform templates, Action<Object> own)
    {
        TextAsset asset = Resources.Load<TextAsset>("ComparisonFleet");
        using Stream stream = asset != null ? new MemoryStream(asset.bytes) :
            Assembly.GetExecutingAssembly().GetManifestResourceStream("ComparisonFleet");
        if (stream == null)
            return;

        using var reader = new BinaryReader(stream);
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
            bool landed = name == "Dropship";
            display.SetParent(landed ? street : templates, false);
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
                void Land(Transform ship, float x, float z, float yaw, float scale)
                {
                    ship.localScale = Vector3.one * scale;
                    ship.SetLocalPositionAndRotation(new Vector3(x, -.12f-bottom*scale, z), Quaternion.Euler(0,yaw,0));
                }
                Land(display, -63, 159, 135, 1);
                Land(Object.Instantiate(display,street,false), 73, 78, -90, 1);
                Land(Object.Instantiate(display,street,false), 22, -53.5f, 90, .56f);
                continue;
            }
            var hover = display.gameObject.AddComponent<RobotComparisonDisplay>();
            hover.anchor = Vector3.up * 3.35f;
            hover.phase = displayed++ * 1.4f;
        }
        Debug.Log("Wave drone models loaded: " + displayed);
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
