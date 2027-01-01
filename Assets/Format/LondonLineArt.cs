using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Shared by the saved Pelham scene and TubeStationPreview. Batch small trim by
// material and area so the repeated joints don't become thousands of renderers.
public sealed partial class LondonLineArt : MonoBehaviour
{
    readonly List<Object> owned = new();
    readonly Dictionary<Material, List<CombineInstance>> parts = new();
    Mesh cube, cylinder;
    Transform label, area;
    Material navy, red, stone, iron, steel, glass, lamp, gold, concrete, tile, clear;
    static readonly int[] Sides = { -1, 1 };

    T Own<T>(T value) where T : Object { owned.Add(value); return value; }
    void OnDestroy()
    {
        if (previousReflections.HasValue) QualitySettings.realtimeReflectionProbes = previousReflections.Value;
        foreach (var item in owned) Destroy(item);
    }

    Material Finish(Material source, string title, Color color, float gloss)
    {
        var m = Own(new Material(source) { name = title, color = color });
        m.SetFloat("_Smoothness", gloss);
        return m;
    }

    Material Aggregate(string title, Color tint, float grain, float polish)
    {
        var m = Finish(stone, title, tint, polish);
        var map = Own(new Texture2D(256, 256, TextureFormat.RGBA32, true));
        var rng = new System.Random(74);
        var pixels = new Color32[256 * 256];
        for (int i = 0; i < pixels.Length; i++)
        {
            float v = 1f - grain * (float)rng.NextDouble();
            pixels[i] = new Color(v, v, v);
        }
        map.SetPixels32(pixels);
        map.Apply(true, true);
        m.SetTexture("_BaseMap", map);
        return m;
    }

    void Awake()
    {
        var hall = transform.Find("Station B — ticket hall and street entrance");
        var street = hall.Find("Pelham Street, Thurloe Street and the Bullnose");
        var desk = hall.Find("Circular glass-block help desk");
        cube = hall.Find("Concourse floor").GetComponent<MeshFilter>().sharedMesh;
        cylinder = desk.Find("Help desk canopy").GetComponent<MeshFilter>().sharedMesh;
        label = hall.Find("LONDON LINE sign");
        Material Surface(Transform parent, string path) => parent.Find(path).GetComponent<Renderer>().sharedMaterial;
        stone = Surface(street, "Limestone street portal pier");
        iron = Surface(hall, "Barrier cap");
        steel = Surface(hall, "Stainless ticket barrier");
        glass = Surface(street, "Station side glazing");
        lamp = Surface(hall, "Linear ceiling fixture");
        gold = Surface(hall, "Card reader");
        navy = Finish(stone, "Cobalt enamel", new Color32(24,46,114,255), .65f);
        red = Finish(stone, "Oxblood faience", new Color32(153,51,38,255), .73f);
        tile = Finish(stone, "Ivory porcelain", new Color32(237,218,186,255), .58f);
        concrete = Aggregate("Cast concrete", new Color32(190,181,167,255), .19f, .28f);
        clear = Finish(glass, "Stair glass", new Color(.49f,.74f,.8f,.26f), .86f);
        clear.SetFloat("_Surface", 1);
        clear.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        clear.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        clear.SetFloat("_ZWrite", 0);
        clear.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        clear.SetOverrideTag("RenderType", "Transparent");
        clear.renderQueue = 3000;

        PlatformMaterials();
        Concourse(hall, desk);
        Exterior(street);
        Atmosphere(street);
        foreach (Transform t in transform)
            if (t.name.EndsWith("single track vault")) Platform(t, t.name.StartsWith("Platform 1"));
    }

    void Box(Material m, float x, float y, float z, float w, float h, float d,
        float pitch = 0, float yaw = 0, float roll = 0, bool round = false, Mesh model = null)
    {
        if (!parts.TryGetValue(m, out var list)) parts[m] = list = new List<CombineInstance>();
        list.Add(new CombineInstance {
            mesh = model ?? (round ? cylinder : cube),
            transform = Matrix4x4.TRS(new Vector3(x,y,z), Quaternion.Euler(pitch,yaw,roll),
                new Vector3(w, round ? h/2 : h,d))
        });
    }

    void Disc(Material m, float x, float y, float z, float diameter, float height) =>
        Box(m,x,y,z,diameter,height,diameter,round:true);

    void Flush(string title)
    {
        foreach (var entry in parts)
        {
            var mesh = Own(new Mesh { name = title, indexFormat = IndexFormat.UInt32 });
            mesh.CombineMeshes(entry.Value.ToArray());
            var go = new GameObject(title + " / " + entry.Key.name);
            go.transform.SetParent(area,false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = entry.Key;
            if (entry.Key == clear) renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        parts.Clear();
    }

    TextMesh Sign(string caption, float x, float y, float z, float width, float height, float yaw = 180, Material board = null)
    {
        var face = Instantiate(label.Find("LONDON LINE"), area, false);
        face.name = caption;
        face.SetLocalPositionAndRotation(new Vector3(x,y,z) + Quaternion.Euler(0,yaw,0)*Vector3.back*.065f,
            Quaternion.Euler(0,yaw,0));
        var text = face.GetComponent<TextMesh>();
        text.text = caption;
        text.characterSize = Mathf.Min(height*.125f, width*.158f/caption.Length);
        if (board == darkSteel) text.color = new Color32(255, 192, 59, 255);
        Box(board ?? navy,x,y,z,width,height,.10f,yaw:yaw);
        return text;
    }

    void Spill(float x, float y, float z, float range)
    {
        var light = new GameObject("Warm station spill").AddComponent<Light>();
        light.transform.SetParent(area,false);
        light.transform.localPosition = new Vector3(x,y,z);
        light.type = LightType.Point;
        light.range = range;
        light.intensity = 3.2f;
        light.color = new Color32(255,207,152,255);
    }

    void Exterior(Transform street)
    {
        area = street;
        var sun = street.parent.Find("Overcast street daylight").GetComponent<Light>();
        sun.color = new Color32(255,225,191,255);
        sun.intensity = 1.48f;
        sun.transform.rotation = Quaternion.Euler(38,151,0);
        Camera.main.backgroundColor = new Color32(149,195,236,255);
        street.Find("PELHAM STREET sign").gameObject.SetActive(false);
        street.Find("Upper station red masonry").GetComponent<Renderer>().sharedMaterial = stone;
        // Face the player approaching down local +Z. The existing pier colliders stay in place.
        Box(stone,0,5.17f,.62f,12.18f,2.55f,.44f);
        foreach (float y in new[]{3.98f,4.18f,6.24f,6.52f})
            Box(tile,0,y,.88f,12.36f,.13f,.25f);
        for (int i=-5;i<=5;i++) Box(concrete,i*1.08f,5.2f,.85f,.018f,1.9f,.02f);
        var roundel = street.Find("Main entrance roundel");
        roundel.localPosition = new Vector3(0,5.78f,1.16f);
        roundel.localScale = Vector3.one*1.65f;
        foreach (Transform t in roundel)
            if (t.name == "Roundel enamel") t.GetComponent<Renderer>().sharedMaterial = red;
        Box(iron,0,3.14f,1.52f,12,.24f,2.65f);
        Sign("LONDON LINE STATION",0,3.34f,2.88f,11.96f,.68f);
        Box(steel,0,3.72f,2.87f,12.1f,.09f,.22f);
        for (int i=-8;i<=8;i++) Box(tile,i*.69f,3.01f,1.58f,.63f,.035f,2.28f);
        foreach (int s in Sides)
        {
            Disc(stone,s*3.86f,1.5f,.45f,.86f,3);
            foreach(float y in new[]{.24f,2.78f,2.94f}) Disc(tile,s*3.86f,y,.45f,1.04f,.16f);
            Disc(lamp,s*5.18f,2.66f,.45f,.4f,.24f);
            Spill(s*3.1f,2.42f,1.45f,6);
        }
        Flush("Portland stone entrance");
        var terracotta = Own(new Material(red));
        terracotta.SetTexture("_BaseMap",porcelain.GetTexture("_BaseMap"));
        terracotta.SetTextureScale("_BaseMap",new Vector2(1.45f,2.16f));
        for(int bay=0;bay<4;bay++)
        {
            float x = -8.5f-5*bay;
            Box(terracotta,x,3.4f,.56f,5,6.8f,.29f);
            Box(red,x,6.85f,.63f,5,.19f,.64f);
            Box(red,x+2.42f,3.24f,.76f,.26f,6.46f,.26f);
            Box(brass,x,6.21f,.81f,5,.08f,.19f);
            Box(glass,x,1.88f,.75f,3.72f,3.44f,.12f);
            Box(glass,x,3.6f,.76f,3.72f,.12f,3.72f,pitch:90,round:true);
            for(int i=0;i<24;i++)
            {
                float a=(i+.5f)*Mathf.PI/24;
                Box(red,x+2*Mathf.Cos(a),3.6f+2*Mathf.Sin(a),.9f,.34f,.255f,.24f,roll:a*Mathf.Rad2Deg);
            }
            for(int i=-4;i<=4;i++)
            {
                float rise = Mathf.Sqrt(3.46f-i*i*.16f);
                Box(iron,x+i*.4f,1.9f+rise/2,.86f,.055f,3.4f+rise,.07f);
            }
            foreach(float y in new[]{.45f,1.8f,3.6f,6.48f})
                Box(y>6?tile:iron,x,y,.91f,y>6?5:3.76f,.12f,.14f);
        }
        Flush("Glazed arcade");
        Forecourt(street);
        Streets();
    }

    void Streets()
    {
        // Rail-mounted Sheffield stands sit against the existing fence.
        for(int i=0;i<5;i++)
        {
            float x=-12-i*1.6f;
            foreach(int s in Sides) Disc(steel,x+s*.49f,.42f,11.42f,.064f,.84f);
            Box(steel,x,.84f,11.42f,1.04f,.065f,.065f);
        }
        Flush("Forecourt");
        // Swept bus lane from Pelham onto Thurloe, tangent to both roads.
        for(int i=0;i<36;i++)
        {
            float a=(i+.5f)*Mathf.PI/72;
            foreach(float r in new[]{9.2f,9.45f,13.8f})
                if(r<10 || i%4<2)
                    Box(r<10?gold:tile,56+r*Mathf.Sin(a),-.101f,4+r*Mathf.Cos(a),
                        r*.044f,.012f,.085f,yaw:a*Mathf.Rad2Deg);
        }
        Sign("BUS STOP",33,2.6f,11.1f,1.65f,.41f);
        Disc(iron,33,1.27f,11.1f,.085f,2.54f);
        var scrim=Finish(stone,"Scaffold green",new Color32(39,85,70,255),.1f);
        for(int j=0;j<5;j++)
        {
            float y=j*2.35f+2.75f;
            Box(steel,83.1f,y,-8,1.28f,.1f,15);
            Box(scrim,82.68f,y+.92f,-8,.06f,1.64f,15);
            Box(steel,82.45f,y+1.12f,-8,.065f,.065f,15);
            for(int k=0;k<6;k++)
                Box(steel,82.41f,y+1.17f,-1.75f-k*2.5f,.067f,.067f,3.42f,k%2==0?43:-43);
        }
        for(int k=0;k<=6;k++) Disc(steel,82.45f,7.25f,-.5f-k*2.5f,.085f,14.5f);
        Flush("Thurloe junction");
        var bus = new GameObject("Pelham double decker").transform;
        bus.SetParent(area,false);
        bus.SetLocalPositionAndRotation(new Vector3(53,-.12f,20.25f), Quaternion.identity);
        area=bus;
        Box(red,0,2.34f,0,10.7f,4.05f,2.46f);
        Box(iron,0,.52f,0,10.79f,.22f,2.5f);
        foreach(int s in Sides)
        {
            for(int i=-3;i<=3;i++)
            foreach(float y in new[]{1.69f,3.47f})
                Box(glass,i*1.49f,y,s*1.24f,1.4f,1.22f,.055f);
            foreach(float x in new[]{-3.38f,3.38f})
            {
                Box(iron,x,.54f,s*1.21f,1.08f,.25f,1.08f,90,round:true);
                Box(steel,x,.54f,s*1.34f,.55f,.05f,.55f,90,round:true);
            }
            Box(glass,s*5.37f,1.72f,0,.065f,1.46f,2.27f);
            Box(glass,s*5.37f,3.66f,0,.065f,1.02f,2.27f);
            Sign("49   PELHAM",s*5.42f,2.8f,0,2.3f,.45f,-90*s);
        }
        var body=bus.gameObject.AddComponent<BoxCollider>();
        body.center=Vector3.up*2.18f;
        body.size=new Vector3(10.8f,4.36f,2.5f);
        Flush("Route 49");
        RoadClosures(bus.parent,bus);
    }

    void Platform(Transform bore, bool first)
    {
        area=bore;
        PlatformShell(bore, first);
        if(!first) return;

        // Keep the track crossings at x=0 and 15.6 clear. The wreck is on
        // the far side of the eastern link, entirely inside the rail bed.
        var water=Finish(glass,"Floodwater",new Color32(40,83,86,255),.98f);
        Box(water,40,.49f,0,40,.04f,3.38f);
        Flush("Flooded track");
        var car=new GameObject("Derailed carriage").transform;
        car.SetParent(bore,false);
        car.SetLocalPositionAndRotation(new Vector3(32,2.03f,0),Quaternion.Euler(4,1,0));
        area=car;
        Box(tile,0,0,0,14,2.74f,2.48f);
        Box(navy,0,-1.16f,0,14.06f,.42f,2.51f);
        Box(steel,0,1.43f,0,14.1f,.17f,2.54f);
        foreach(int s in Sides)
        {
            Box(red,s*6.94f,0,0,.23f,2.78f,2.55f);
            Box(glass,s*7.08f,.46f,0,.06f,1.13f,2.14f);
            foreach(int k in Sides)
            {
                Box(lamp,s*7.09f,-.48f,k*.82f,.1f,.16f,.22f);
                Box(red,k*4.42f,0,s*1.26f,1.92f,2.67f,.08f);
                Box(iron,k*4.42f,0,s*1.31f,.05f,2.64f,.04f);
            }
            for(int i=-5;i<=5;i++)
                Box(glass,i*1.21f,.44f,s*1.32f,1.04f,1.05f,.05f);
        }
        car.gameObject.AddComponent<BoxCollider>().size=new Vector3(14.12f,2.86f,2.64f);
        Flush("Rolling stock");
        Spill(-7.8f,1,0,5);
    }
}
