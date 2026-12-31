using UnityEngine;
using System.Collections.Generic;

internal sealed class DroneShowcaseModels
{
    readonly System.Action<Object> own;
    Material MatHull, MatPanel, MatDark, MatPatch, MatRotor, MatRed, MatAmber, MatViolet;
    readonly List<GameObject> models = new();

    internal DroneShowcaseModels(System.Action<Object> own) => this.own = own;

    internal List<GameObject> Build()
    {
        CreateMaterials();
        BuildLens();
        BuildSpore();
        BuildNettle();
        BuildMite();
        BuildBarb();
        return models;
    }

    Material MakeMat(string name, Color tint, float metal, float rough, Color? emission = null, float intensity = 4f)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = tint };
        material.SetFloat("_Metallic", metal);
        material.SetFloat("_Smoothness", 1f - rough);
        if (emission.HasValue)
        {
            material.color = Color.red;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.red * Mathf.Min(intensity, 2f));
        }
        own(material);
        return material;
    }
    void CreateMaterials()
    {
        MatHull   = MakeMat("Drone_Hull",   new Color(0.09f, 0.095f, 0.11f), 0.82f, 0.42f);
        MatPanel  = MakeMat("Drone_Panel",  new Color(0.13f, 0.14f, 0.16f), 0.78f, 0.50f);
        MatDark   = MakeMat("Drone_Dark",   new Color(0.045f, 0.05f, 0.06f), 0.90f, 0.35f);
        MatPatch  = MakeMat("Drone_Patch",  new Color(0.50f, 0.15f, 0.10f), 0.62f, 0.60f);
        MatRotor  = MakeMat("Drone_Rotor",  new Color(0.11f, 0.12f, 0.14f), 0.88f, 0.32f);
        MatRed    = MakeMat("Drone_VisorRed",   new Color(1f, 0.23f, 0.10f), 0f, 0.22f, new Color(1f, 0.23f, 0.10f), 4.5f);
        MatAmber  = MakeMat("Drone_Amber",      new Color(1f, 0.54f, 0.10f), 0f, 0.22f, new Color(1f, 0.54f, 0.10f), 3.8f);
        MatViolet = MakeMat("Drone_UplinkViolet", new Color(0.54f, 0.18f, 1f), 0f, 0.22f, new Color(0.54f, 0.18f, 1f), 5.0f);
    }

    Mesh TrackMesh(Mesh mesh) { own(mesh); return mesh; }

    // Simple procedural beveled-box / tapered-prism mesh builder
    Mesh MakeTaperedCapsuleMesh(string name, float w, float h, float d)
    {
        var mesh = new Mesh { name = name };
        float x = w * 0.5f, y = h * 0.5f, z = d * 0.5f;
        var v = new List<Vector3>();
        // Back face (z = -z)
        v.Add(new Vector3(-x*0.8f, -y*0.8f, -z)); //0
        v.Add(new Vector3( x*0.8f, -y*0.8f, -z)); //1
        v.Add(new Vector3( x*0.8f,  y*0.8f, -z)); //2
        v.Add(new Vector3(-x*0.8f,  y*0.8f, -z)); //3
        // Mid front-ish ring
        v.Add(new Vector3(-x, -y, 0.0f)); //4
        v.Add(new Vector3( x, -y, 0.0f)); //5
        v.Add(new Vector3( x,  y, 0.0f)); //6
        v.Add(new Vector3(-x,  y, 0.0f)); //7
        // Front face (z = +z)
        v.Add(new Vector3(-x*0.65f, -y*0.6f, z)); //8
        v.Add(new Vector3( x*0.65f, -y*0.6f, z)); //9
        v.Add(new Vector3( x*0.65f,  y*0.6f, z)); //10
        v.Add(new Vector3(-x*0.65f,  y*0.6f, z)); //11

        var tris = new List<int>();
        void Quad(int a,int b,int c,int dI){ tris.Add(a);tris.Add(b);tris.Add(c); tris.Add(a);tris.Add(c);tris.Add(dI); }
        // Connect rings
        Quad(0,1,5,4); Quad(1,2,6,5); Quad(2,3,7,6); Quad(3,0,4,7);
        Quad(4,5,9,8); Quad(5,6,10,9); Quad(6,7,11,10); Quad(7,4,8,11);
        // Caps
        Quad(3,2,1,0);
        Quad(8,9,10,11);

        mesh.SetVertices(v);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return TrackMesh(mesh);
    }

    Mesh MakeConeMesh(string name, float radius, float height, int segs = 10)
    {
        var mesh = new Mesh { name = name };
        var v = new List<Vector3>();
        var t = new List<int>();
        v.Add(new Vector3(0, -height*0.5f, 0)); // tip
        v.Add(new Vector3(0,  height*0.5f, 0)); // base center
        for (int i = 0; i <= segs; i++)
        {
            float a = (i / (float)segs) * Mathf.PI * 2f;
            v.Add(new Vector3(Mathf.Cos(a)*radius, height*0.5f, Mathf.Sin(a)*radius));
        }
        for (int i = 0; i < segs; i++)
        {
            int a = 2 + i, b = 2 + i + 1;
            t.Add(0); t.Add(b); t.Add(a);
            t.Add(1); t.Add(a); t.Add(b);
        }
        mesh.SetVertices(v); mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return TrackMesh(mesh);
    }

    GameObject MakePart(string name, Mesh mesh, Material mat, Transform parent, Vector3 pos, Vector3 scale, Vector3? euler = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return go;
    }

    Transform AddRotor(Transform parent, Mesh podMesh, Mesh spikeMesh, Mesh bladeMesh, Vector3 pos, float span, bool underSpike)
    {
        MakePart("Arm", podMesh, MatHull, parent, pos * 0.5f + Vector3.up * 0.02f, new Vector3(0.35f, 0.12f, 1f), new Vector3(0, Mathf.Atan2(pos.x, pos.z)*Mathf.Rad2Deg, 0));
        MakePart("MotorPod", podMesh, MatDark, parent, pos, new Vector3(1, 1, 1));
        if (underSpike)
            MakePart("UnderSpike", spikeMesh, MatDark, parent, pos + Vector3.down * 0.17f, new Vector3(1, 0.6f, 1));

        var pivot = new GameObject("Rotor").transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = pos + Vector3.up * 0.08f;

        for (int i = 0; i < 2; i++)
        {
            var b = MakePart("Blade", bladeMesh, MatRotor, pivot, Vector3.zero, new Vector3(span, 0.08f, 0.35f), new Vector3(0, i*90f, 0));
            b.transform.localPosition = Quaternion.Euler(0, i*90f, 0) * Vector3.right * (span * 0.22f);
        }
        return pivot;
    }

    GameObject CreateRoot(string name, float bodyW, float bodyH, float bodyD, out Transform bodyRoot)
    {
        var root = new GameObject(name);
        bodyRoot = new GameObject("Body").transform;
        bodyRoot.SetParent(root.transform, false);
        var bodyMesh = MakeTaperedCapsuleMesh(name + "_Hull", bodyW, bodyH, bodyD);
        MakePart("Hull", bodyMesh, MatHull, bodyRoot, Vector3.zero, Vector3.one);
        return root;
    }

    void BuildLens()
    {
        var root = CreateRoot("LENS", 0.34f, 0.32f, 0.72f, out var body);
        var box = CreateBoxMesh("LENS_Box");
        var pod = MakeConeMesh("LENS_Pod", 0.075f, 0.16f, 12);
        var spike = MakeConeMesh("LENS_Spike", 0.042f, 0.18f, 8);
        var blade = CreateBoxMesh("LENS_Blade");

        MakePart("SpinePlate1", box, MatPanel, body, new Vector3(0, 0.14f, 0.10f), new Vector3(0.20f, 0.05f, 0.26f));
        MakePart("SpinePlate2", box, MatPanel, body, new Vector3(0, 0.10f, -0.10f), new Vector3(0.24f, 0.05f, 0.22f));
        MakePart("Visor", box, MatRed, body, new Vector3(0, -0.01f, 0.37f), new Vector3(0.24f, 0.045f, 0.025f));

        AddRotor(body, pod, spike, blade, new Vector3( 0.44f, 0.05f, -0.16f), 0.38f, true);
        AddRotor(body, pod, spike, blade, new Vector3(-0.44f, 0.05f, -0.16f), 0.38f, true);
        AddRotor(body, pod, spike, blade, new Vector3( 0.00f, 0.07f,  0.50f), 0.36f, true);

        MakePart("SensorConeA", spike, MatRed, body, new Vector3(-0.08f, -0.26f, 0.12f), Vector3.one);
        MakePart("SensorConeB", spike, MatAmber, body, new Vector3(0.08f, -0.26f, 0.12f), Vector3.one);

        models.Add(root);
    }

    void BuildSpore()
    {
        var root = CreateRoot("SPORE", 0.26f, 0.24f, 0.44f, out var body);
        var box = CreateBoxMesh("SPORE_Box");
        var sphere = CreateSphereMesh("SPORE_Core", 0.115f);
        var pod = MakeConeMesh("SPORE_Pod", 0.07f, 0.14f, 12);
        var blade = CreateBoxMesh("SPORE_Blade");

        MakePart("UplinkCore", sphere, MatViolet, body, new Vector3(0, 0.01f, 0), Vector3.one);
        MakePart("Visor", box, MatViolet, body, new Vector3(0, -0.02f, 0.24f), new Vector3(0.14f, 0.045f, 0.025f));

        AddRotor(body, pod, pod, blade, new Vector3( 0.27f, 0.05f, 0), 0.20f, false);
        AddRotor(body, pod, pod, blade, new Vector3(-0.27f, 0.05f, 0), 0.20f, false);

        models.Add(root);
    }

    void BuildNettle()
    {
        var root = CreateRoot("NETTLE", 0.36f, 0.32f, 0.42f, out var body);
        var box = CreateBoxMesh("NETTLE_Box");
        var pod = MakeConeMesh("NETTLE_Pod", 0.075f, 0.16f, 12);
        var needle = MakeConeMesh("NETTLE_Needle", 0.024f, 0.30f, 8);
        var spike = MakeConeMesh("NETTLE_Spike", 0.042f, 0.16f, 8);
        var blade = CreateBoxMesh("NETTLE_Blade");

        MakePart("Visor", box, MatRed, body, new Vector3(0, 0, 0.23f), new Vector3(0.18f, 0.045f, 0.025f));
        AddRotor(body, pod, spike, blade, new Vector3( 0.32f, 0.04f, 0.02f), 0.26f, true);
        AddRotor(body, pod, spike, blade, new Vector3(-0.32f, 0.04f, 0.02f), 0.26f, true);

        foreach (var off in new[] { new Vector3(-0.10f, -0.32f, 0.05f), new Vector3(0, -0.32f, -0.08f), new Vector3(0.10f, -0.32f, 0.05f) })
            MakePart("NeedleProbe", needle, MatDark, body, off, Vector3.one);

        models.Add(root);
    }

    void BuildMite()
    {
        var root = CreateRoot("MITE", 0.17f, 0.15f, 0.24f, out var body);
        var box = CreateBoxMesh("MITE_Box");
        var pod = MakeConeMesh("MITE_Pod", 0.05f, 0.10f, 10);
        var blade = CreateBoxMesh("MITE_Blade");

        MakePart("Visor", box, MatRed, body, new Vector3(0, 0, 0.13f), new Vector3(0.085f, 0.035f, 0.02f));
        AddRotor(body, pod, pod, blade, new Vector3( 0.17f, 0.03f, 0), 0.17f, false);
        AddRotor(body, pod, pod, blade, new Vector3(-0.17f, 0.03f, 0), 0.17f, false);

        models.Add(root);
    }

    void BuildBarb()
    {
        var root = CreateRoot("BARB", 0.28f, 0.26f, 0.46f, out var body);
        var box = CreateBoxMesh("BARB_Box");
        var pod = MakeConeMesh("BARB_Pod", 0.075f, 0.15f, 12);
        var prong = MakeConeMesh("BARB_Prong", 0.052f, 0.42f, 10);
        var spike = MakeConeMesh("BARB_Spike", 0.04f, 0.16f, 8);
        var blade = CreateBoxMesh("BARB_Blade");

        MakePart("VisorRed", box, MatRed, body, new Vector3(0, -0.01f, 0.25f), new Vector3(0.16f, 0.045f, 0.025f));
        MakePart("VisorViolet", box, MatViolet, body, new Vector3(0.09f, -0.01f, 0.26f), new Vector3(0.05f, 0.045f, 0.025f));

        AddRotor(body, pod, spike, blade, new Vector3( 0.34f, 0.04f, 0), 0.27f, true);
        AddRotor(body, pod, spike, blade, new Vector3(-0.34f, 0.04f, 0), 0.27f, true);

        MakePart("VentralProng", prong, MatDark, body, new Vector3(0, -0.40f, 0), Vector3.one);
        var sphere = CreateSphereMesh("BARB_Tip", 0.028f);
        MakePart("ProngTip", sphere, MatViolet, body, new Vector3(0, -0.62f, 0), Vector3.one);

        models.Add(root);
    }

    Mesh CreateBoxMesh(string name)
    {
        var m = new Mesh { name = name };
        m.vertices = new[] {
            new Vector3(-0.5f,-0.5f,-0.5f), new Vector3( 0.5f,-0.5f,-0.5f),
            new Vector3( 0.5f, 0.5f,-0.5f), new Vector3(-0.5f, 0.5f,-0.5f),
            new Vector3(-0.5f,-0.5f, 0.5f), new Vector3( 0.5f,-0.5f, 0.5f),
            new Vector3( 0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f)
        };
        m.triangles = new[] {
            0,2,1, 0,3,2, 4,5,6, 4,6,7,
            0,1,5, 0,5,4, 2,3,7, 2,7,6,
            0,4,7, 0,7,3, 1,2,6, 1,6,5
        };
        m.RecalculateNormals();
        return TrackMesh(m);
    }

    Mesh CreateSphereMesh(string name, float radius)
    {
        var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var mesh = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
        temp.SetActive(false); Object.Destroy(temp);
        mesh.name = name;
        var verts = mesh.vertices;
        for (int i = 0; i < verts.Length; i++) verts[i] *= radius;
        mesh.vertices = verts;
        mesh.RecalculateBounds();
        return TrackMesh(mesh);
    }
}




