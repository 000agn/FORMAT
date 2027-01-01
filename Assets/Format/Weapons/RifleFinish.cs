using System.Collections.Generic;
using UnityEngine;

internal static class RifleFinish
{
    internal static void Apply(GameObject model, List<Object> owned)
    {
        var finishes = new Dictionary<Material, Material>();
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            var materials = renderer.sharedMaterials;
            for (int i=0;i<materials.Length;i++)
            {
                var source = materials[i];
                if (!source || !source.HasProperty("_Metallic")) continue;
                if (!finishes.TryGetValue(source,out var finish))
                {
                    string name = source.name.ToLowerInvariant();
                    bool metal = name.Contains("gloss") || name.Contains("steel") || name.Contains("metal");
                    finish = new Material(source);
                    finish.SetFloat("_Metallic",metal ? .78f : .04f);
                    finish.SetFloat("_Smoothness",metal ? .53f : .22f);
                    finishes.Add(source,finish);
                    owned.Add(finish);
                }
                materials[i] = finish;
            }
            renderer.sharedMaterials = materials;
            if (!renderer.TryGetComponent<MeshFilter>(out var filter)) continue;
            var mesh = filter.sharedMesh;
            if (!mesh || !mesh.isReadable || mesh.vertexCount>16000 || mesh.blendShapeCount>0) continue;
            var rounded = RoundEdges(mesh);
            if (!rounded) continue;
            owned.Add(rounded);
            filter.sharedMesh = rounded;
        }
    }

    // Inset each triangle, keeping the face normal across its interior.
    // Shared edge points use the same averaged normal across UV seams.
    static Mesh RoundEdges(Mesh source)
    {
        var positions = source.vertices;
        var normals = source.normals;
        var uv = source.uv;
        if (normals.Length != positions.Length || uv.Length != positions.Length) return null;
        var smooth = new Dictionary<Vector3,Vector3>();
        for (int i=0;i<positions.Length;i++)
        {
            smooth.TryGetValue(positions[i],out var sum);
            smooth[positions[i]] = sum + normals[i];
        }
        var verts = new List<Vector3>(positions);
        var directions = new List<Vector3>(normals);
        var coords = new List<Vector2>(uv);
        float radius = source.bounds.size.magnitude*.0008f;
        for (int i=0;i<positions.Length;i++)
        {
            var n = smooth[positions[i]].normalized;
            if (Vector3.Dot(n,normals[i]) < .3f) continue;
            directions[i] = n;
            if (Vector3.Dot(n,normals[i]) < .95f) verts[i] -= n*radius*.4f;
        }
        var faces = new List<int>[source.subMeshCount];
        for (int sub=0;sub<faces.Length;sub++)
        {
            if (source.GetTopology(sub)!=MeshTopology.Triangles) return null;
            var indices = source.GetTriangles(sub);
            var result = faces[sub] = new List<int>();
            for (int t=0;t<indices.Length;t+=3)
            {
                int start = verts.Count;
                for (int j=0;j<3;j++)
                {
                    int a=indices[t+j], b=indices[t+(j+1)%3], c=indices[t+(j+2)%3];
                    Vector3 edge = positions[b]-positions[a];
                    Vector3 other = positions[c]-positions[a];
                    float step = Mathf.Min(.12f,radius/Mathf.Max(.000001f,Mathf.Min(edge.magnitude,other.magnitude)));
                    verts.Add(positions[a]+(edge+other)*step);
                    coords.Add(uv[a]+(uv[b]+uv[c]-2*uv[a])*step);
                    directions.Add(normals[a]);
                    int inner=start+j, next=start+(j+1)%3;
                    result.Add(a); result.Add(b); result.Add(next);
                    result.Add(a); result.Add(next); result.Add(inner);
                }
                result.Add(start); result.Add(start+1); result.Add(start+2);
            }
        }
        var mesh = new Mesh {name=source.name+" bevel",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(verts);
        mesh.SetNormals(directions);
        mesh.SetUVs(0,coords);
        mesh.subMeshCount = faces.Length;
        for (int i=0;i<faces.Length;i++) mesh.SetTriangles(faces[i],i);
        mesh.RecalculateTangents();
        return mesh;
    }
}
