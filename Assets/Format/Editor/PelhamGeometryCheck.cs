using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class PelhamGeometryCheck
{
    const string Scene = "Assets/Format/Scenes/LondonLinePelham.unity";
    const string Report = "Logs/PelhamGeometry.tsv";
    const float Tolerance = .001f;

    public static void Launch()
    {
        if (!Application.isBatchMode) return;
        EditorSceneManager.OpenScene(Scene);
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.update += Run;
        };
        EditorApplication.EnterPlaymode();
    }

    static void Run()
    {
        if (Time.frameCount < 4) return;
        EditorApplication.update -= Run;
        try { Scan(); EditorApplication.Exit(0); }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    [MenuItem("FORMAT/London Line/Scan street geometry", true)]
    static bool Available() => Application.isPlaying && UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == Scene;

    [MenuItem("FORMAT/London Line/Scan street geometry")]
    static void Scan()
    {
        var street = UnityEngine.Object.FindAnyObjectByType<LondonLineArt>().transform
            .Find("Station B — ticket hall and street entrance/Pelham Street, Thurloe Street and the Bullnose");
        var boxes = new List<(Bounds bounds, string name)>();
        var manual = new HashSet<string>();
        int count = 0;
        foreach (var renderer in street.GetComponentsInChildren<MeshRenderer>())
        {
            if (!renderer.enabled || !renderer.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) continue;
            count++;
            var mesh = filter.sharedMesh;
            var matrix = street.worldToLocalMatrix * renderer.localToWorldMatrix;
            string label = renderer.name.Replace("\n"," ");
            if (!mesh.isReadable || AssetDatabase.Contains(mesh) && mesh.name != "Cube")
            {
                manual.Add(label + " / " + mesh.name);
                continue;
            }
            // CombineMeshes keeps each primitive's triangle run contiguous.
            var vertices = mesh.vertices;
            var indices = mesh.triangles;
            for (int i = 0; i < indices.Length;)
            {
                int first = indices[i], last = first, start = i;
                // Each appended primitive has a new vertex range. Only accept
                // a closed 24-vertex Unity cube with eight distinct corners.
                if (i + 36 <= indices.Length)
                {
                    for (int k = i; k < i + 36; k++)
                    {
                        first = Math.Min(first, indices[k]);
                        last = Math.Max(last, indices[k]);
                    }
                    if (last - first == 23 && IsBox(vertices, matrix, first, out Bounds bounds))
                    {
                        boxes.Add((bounds,label));
                        i += 36;
                        continue;
                    }
                }
                manual.Add(label);
                i = start + 3;
            }
        }
        boxes.Sort((a,b) => a.bounds.min.x.CompareTo(b.bounds.min.x));
        Directory.CreateDirectory("Logs");
        using var output = new StreamWriter(Report);
        output.WriteLine("Issue\tStreet centre A\tObject A\tStreet centre B\tObject B\tSize A\tSize B");
        var counts = new Dictionary<string,int>();
        for (int i = 0; i < boxes.Count; i++)
        {
            var (a, left) = boxes[i];
            for (int j = i + 1; j < boxes.Count; j++)
            {
                var (b, right) = boxes[j];
                if (b.min.x > a.max.x + .05f) break;
                string issue = Compare(a,b);
                if (issue == null) continue;
                counts.TryGetValue(issue,out int total);
                counts[issue] = total + 1;
                output.WriteLine($"{issue}\t{a.center:F3}\t{left}\t{b.center:F3}\t{right}\t{a.size:F3}\t{b.size:F3}");
            }
        }
        foreach (string name in manual) output.WriteLine("Manual review\t\t" + name);
        Debug.Log($"PELHAM {count} renderers, {boxes.Count} boxes, {manual.Count} manual groups, camera near {Camera.main.nearClipPlane} m. " +
            string.Join(", ", counts.Select(pair => $"{pair.Key}: {pair.Value}")) + " — " + Report);
    }

    static bool IsBox(Vector3[] vertices, Matrix4x4 matrix, int first, out Bounds bounds)
    {
        bounds = new Bounds(matrix.MultiplyPoint3x4(vertices[first]), Vector3.zero);
        for (int i = first + 1; i < first + 24; i++) bounds.Encapsulate(matrix.MultiplyPoint3x4(vertices[i]));
        int corners = 0;
        for (int i = first; i < first + 24; i++)
        {
            Vector3 point = matrix.MultiplyPoint3x4(vertices[i]) - bounds.min;
            int corner = 0;
            for (int axis = 0; axis < 3; axis++)
            {
                if (point[axis] < .0001f) continue;
                if (bounds.size[axis] - point[axis] > .0001f) return false;
                corner |= 1 << axis;
            }
            corners |= 1 << corner;
        }
        return corners == 255;
    }

    static string Compare(Bounds a, Bounds b)
    {
        Vector3 overlap = Vector3.Min(a.max,b.max) - Vector3.Max(a.min,b.min);
        if (overlap.y < -.05f || overlap.z < -.05f) return null;
        if ((a.center-b.center).sqrMagnitude < .002f*.002f && (a.size-b.size).sqrMagnitude < .002f*.002f)
            return "Near duplicate";
        for (int axis = 0; axis < 3; axis++)
        {
            float u = overlap[(axis+1)%3], v = overlap[(axis+2)%3];
            if (u < .01f || v < .01f) continue;
            if (axis != 1 && overlap.y > 2 && Mathf.Min(a.size[axis],b.size[axis]) > 1 &&
                Mathf.Abs(overlap[axis]) > Tolerance && Mathf.Abs(overlap[axis]) <= .05f)
                return overlap[axis] < 0 ? "Building gap" : "Building overlap";
            if (Mathf.Abs(a.max[axis]-b.max[axis]) < Tolerance || Mathf.Abs(a.min[axis]-b.min[axis]) < Tolerance)
                return "Coplanar " + "XYZ"[axis];
        }
        return null;
    }
}
