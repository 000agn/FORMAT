using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class LondonLineArt
{
    Material brickwork, paving, porcelain, darkSteel, opal, timber, enamel;
    Mesh globe;

    Material Masonry(string name, Color tint, int courses, int columns, float polish, bool stagger)
    {
        var material = Finish(stone, name, tint, polish);
        const int size = 512;
        var texture = Own(new Texture2D(size, size, TextureFormat.RGB24, true));
        var pixels = new Color32[size * size];
        var rng = new System.Random(93);
        var shades = new float[courses * columns];
        for (int i = 0; i < shades.Length; i++)
            shades[i] = .72f + (float)rng.NextDouble() * .28f;
        int height = size / courses, width = size / columns;
        for (int y = 0; y < size; y++)
        {
            int row = y / height;
            for (int x = 0; x < size; x++)
            {
                int u = (x + (stagger && row % 2 == 1 ? width / 2 : 0)) % size;
                float tone = shades[row * columns + u / width] * (.84f + .16f * (float)rng.NextDouble());
                if (u % width < 2 || y % height < 2) tone = .39f;
                else if (u % width == 2 || y % height == 2) tone *= .79f;
                pixels[y * size + x] = new Color(tone, tone, tone);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        material.SetTexture("_BaseMap", texture);
        Weather(material,size,width,height,stagger,name == "Grey paving flags" || name == "Yorkstone");
        return material;
    }

    void PlatformMaterials()
    {
        brickwork = Masonry("London stock brick", new Color32(176, 145, 103, 255), 32, 16, .26f, true);
        porcelain = Masonry("Glazed cream tiles", new Color32(245, 222, 185, 255), 16, 16, .56f, false);
        paving = Masonry("Stone flags", new Color32(192, 175, 156, 255), 8, 8, .39f, true);
        darkSteel = Finish(iron, "Blackened iron", new Color32(39, 38, 36, 255), .48f);
        enamel = Finish(steel, "Claret steel", new Color32(111, 28, 34, 255), .46f);
        timber = Finish(stone, "Varnished teak", new Color32(116, 62, 36, 255), .53f);
        opal = Finish(lamp, "Opal glass", new Color32(255, 247, 222, 255), .42f);
        opal.EnableKeyword("_EMISSION");
        opal.SetColor("_EmissionColor", opal.color * 1.6f);

        globe = transform.Find("Station B — ticket hall and street entrance")
            .Find("Pelham Street, Thurloe Street and the Bullnose/Tree canopy").GetComponent<MeshFilter>().sharedMesh;
    }

    // The curved lining is built in sections so the recessed wells have real
    // side returns and the platform lights can be culled in smaller groups.
    void VaultSection(float start, float end, bool wells)
    {
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var indices = new List<int>();
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float v)
        {
            int n = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            uv.AddRange(new[] { Vector2.zero, new Vector2(u,0), new Vector2(u,v), new Vector2(0,v) });
            indices.AddRange(new[] { n,n+1,n+2,n,n+2,n+3 });
        }
        Vector3 Point(float x, float angle, float depth = 0)
        {
            return new Vector3(x, 5.03f + (2.85f + depth) * Mathf.Cos(angle),
                (8.5f + depth) * Mathf.Sin(angle));
        }
        const int segments = 48;
        float step = Mathf.PI / segments;
        for (int i = -24; i < 24; i++)
        {
            float a = i * step, b = a + step;
            bool recess = wells && Mathf.Abs(i + .5f) > 13;
            float inset = recess ? 1.48f : 0;
            var p = Point(start,a);
            var q = Point(end,a);
            var r = Point(end,b);
            var t = Point(start,b);
            float v = Vector3.Distance(p,t) / 2.56f;
            if (!recess)
            {
                Quad(p,q,r,t,(end-start)/3.84f,v);
                continue;
            }
            var left = Point(start+inset,a);
            var right = Point(end-inset,a);
            var upperLeft = Point(start+inset,b);
            var upperRight = Point(end-inset,b);
            Quad(p,left,upperLeft,t,inset/3.84f,v);
            Quad(right,q,r,upperRight,inset/3.84f,v);
            var innerLeft = Point(start+inset,a,.48f);
            var innerRight = Point(end-inset,a,.48f);
            var innerTopLeft = Point(start+inset,b,.48f);
            var innerTopRight = Point(end-inset,b,.48f);
            Quad(left,innerLeft,innerTopLeft,upperLeft,.14f,v);
            Quad(innerRight,right,upperRight,innerTopRight,.14f,v);
            if (i == 13) Quad(left,right,innerRight,innerLeft,.85f,.15f);
            if (i == -14) Quad(innerTopLeft,innerTopRight,upperRight,upperLeft,.85f,.15f);

        }
        var roof = Own(new Mesh { name = "Brick vault" });
        roof.SetVertices(vertices);
        roof.SetUVs(0,uv);
        roof.SetTriangles(indices,0);
        roof.RecalculateNormals();
        var lining = new GameObject("Vault lining");
        lining.transform.SetParent(area,false);
        lining.AddComponent<MeshFilter>().sharedMesh = roof;
        var renderer = lining.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = brickwork;
        renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
        if (!wells) return;
        foreach (int side in Sides)
        {
            float x = (start+end)/2;
            for (int i = 13; i < 24; i++)
            {
                Vector3 p = Point(x,side*i*step,.44f);
                Vector3 q = Point(x,side*(i+1)*step,.44f);
                var center = (p+q)/2;
                float angle = Mathf.Atan2(p.y-q.y, q.z-p.z)*Mathf.Rad2Deg;
                float span = Vector3.Distance(p,q);
                Box(opal,x,center.y,center.z,end-start-2.95f,.06f,span+.012f,angle);
                for (int k = -5; k <= 5; k++)
                    Box(steel,x+k*.3f,center.y-.04f,center.z,.018f,.035f,span+.01f,angle);
                Box(steel,x,p.y-.04f,p.z,end-start-2.95f,.035f,.024f,angle);
            }
        }
    }

    void PlatformShell(Transform bore, bool first)
    {
        var floor = Own(new Material(paving));
        floor.SetTextureScale("_BaseMap", new Vector2(39, 2.125f));
        var pier = Own(new Material(first ? brickwork : porcelain));
        pier.SetTextureScale("_BaseMap", new Vector2(1,1.5f));
        foreach (Transform item in bore)
        {
            switch (item.name)
            {
                case "Curved enamel ceiling":
                case "Ceiling rib":
                case "Paving joint":
                case "Light channel":
                case "Tile joint":
                case "Tile upright joint":
                case "Enamel band":
                    item.GetComponent<Renderer>().enabled = false;
                    break;
                case "Concrete platform":
                    item.GetComponent<Renderer>().sharedMaterial = floor;
                    break;
                case "Wall left of arch":
                case "Wall right of arch":
                    var wall = Own(new Material(pier));
                    wall.SetTextureScale("_BaseMap", new Vector2(item.localScale.x / 3.84f,1.5f));
                    item.GetComponent<Renderer>().sharedMaterial = wall;
                    break;
                case "Arch infill":
                    item.GetComponent<Renderer>().sharedMaterial = pier;
                    break;
                case "Curved arch trim":
                case "Left arch jamb":
                case "Right arch jamb":
                    item.GetComponent<Renderer>().sharedMaterial = enamel;
                    break;
                case "Bench seat":
                case "Bench back":
                    item.GetComponent<Renderer>().sharedMaterial = timber;
                    break;
                case "Platform fluorescent spill":
                    var light = item.GetComponent<Light>();
                    light.color = first ? new Color32(255, 240, 216, 255) : new Color32(255, 216, 171, 255);
                    light.intensity = first ? 4.7f : 5.3f;
                    light.range = 11;
                    item.localPosition += Vector3.down * .64f;
                    break;
                case "WAY OUT sign":
                case "Framed fictional advert":
                    item.gameObject.SetActive(false);
                    break;
            }
        }
        foreach (int side in Sides)
        {
            float z = side * 1.7f;
            Box(tile,0,1.097f,z+side*.055f,155.9f,.033f,.11f);
            Box(darkSteel,0,1.093f,z+side*.61f,155.9f,.022f,.5f);
            for (int j = 0; j < 4; j++)
                Box(steel,0,1.108f,z+side*(.42f+j*.12f),155.9f,.016f,.018f);
            for (int i = -778; i <= 778; i++)
                for (int j = 0; j < 4; j++)
                    Box(steel,i*.1f,1.111f,z+side*(.91f+j*.1f),.052f,.021f,.052f);
            Box(darkSteel,0,.62f,z-side*.017f,156,.9f,.035f);
            Box(steel,0,1.04f,z-side*.035f,156,.07f,.07f);
        }
        Flush("Platform edges");

        for (int i = -12; i <= 12; i++)
        {
            float x = i * 6.24f;
            VaultSection(x-3.12f,x+3.12f,first);
            foreach (int side in Sides)
            {
                bool entrance = side > 0 && !first && Mathf.Abs(x) < 17;
                bool link = (first && side > 0 || !first && side < 0)
                    && (Mathf.Abs(x) < 6 || Mathf.Abs(x-15.6f) < 6);
                bool staff = first && side < 0 && Mathf.Abs(x+9.3f) < 5;
                if (!entrance && !link && !staff) WallBay(x,side,pier,i);
                if (first) Pendant(x,side);
                else Canopy(x,side);
            }
            if (i % 4 == 0) Flush("Station bays");
        }
        Flush("Station bays");
        foreach (int side in Sides)
        {
            float x = side * 8;
            float z = side * 4.6f;
            foreach (int direction in Sides)
            {
                float yaw = direction * 90;
                Sign(first ? "STATION C   /   PLATFORM 1" : "STATION C   /   PLATFORM 2",
                    x-direction*.055f,4.66f,z,3.76f,.48f,yaw);
                Sign(first ? "PLATFORM 2   /   WAY OUT" : "WAY OUT   /   TICKET HALL",
                    x-direction*.055f,4.16f,z,3.76f,.42f,yaw,darkSteel);
            }
            foreach (int k in Sides)
                Box(darkSteel,x,5.48f,z+k*1.68f,.05f,2.3f,.05f);
        }
        Flush("Station wayfinding");
        if (!first) EscalatorLanding();
    }

    void EscalatorLanding()
    {
        var walkway = transform.Find("Way Out walkway and barred tunnel branches");
        var floor = Own(new Material(paving));
        floor.SetTextureScale("_BaseMap", new Vector2(7, 3.35f));
        walkway.Find("Public walkway floor").GetComponent<Renderer>().sharedMaterial = floor;
        walkway.Find("Platform entrance header").GetComponent<Renderer>().sharedMaterial = enamel;
        area = walkway;
        for (int i = -6; i <= 6; i++)
        {
            float x = i * 2.08f;
            Box(enamel,x,3.7f,5.35f,.15f,.22f,10.7f);
            Box(steel,x,3.53f,5.35f,.32f,.13f,10.7f);
            Box(opal,x,3.43f,5.35f,.1f,.06f,9.94f);
        }
        foreach (int s in Sides)
        {
            float x = s * 12.85f;
            Box(porcelain,x,1.77f,.35f,.87f,3.54f,.86f);
            Box(enamel,x,.39f,.35f,.93f,.78f,.93f);
            Box(steel,x,3.48f,.35f,1.04f,.18f,1.04f);
        }
        Sign("WAY OUT   /   TICKET HALL",0,3.19f,-.29f,4.25f,.46f,0,darkSteel);
        Flush("Escalator landing");
    }

    void WallBay(float x, int side, Material pier, int index)
    {
        float z = side * 8.1f;
        float yaw = side == 1 ? 0 : 180;
        Box(pier,x+3.06f,3.05f,z,.86f,3.94f,.65f);
        Box(enamel,x+3.06f,1.48f,z,.92f,.8f,.72f);
        Box(darkSteel,x+3.06f,4.89f,z,.94f,.19f,.72f);
        Box(darkSteel,x,1.3f,side*8.34f,5.38f,.42f,.08f);
        Box(steel,x,4.54f,side*8.24f,4.6f,.51f,.2f);
        Sign("LONDON LINE",x,4.54f,side*8.09f,4.42f,.44f,yaw);
        Box(opal,x,4.26f,side*8.09f,3.32f,.055f,.09f);
        if (index % 2 == 0)
        {
            Box(tile,x,3.04f,side*8.29f,1.31f,.11f,1.31f,pitch:90,round:true);
            for (int j = 0; j < 32; j++)
            {
                float a = j * Mathf.PI / 16;
                Box(red,x+.68f*Mathf.Cos(a),3.04f+.68f*Mathf.Sin(a),side*8.19f,
                    .19f,.18f,.09f,roll:a*Mathf.Rad2Deg);
            }
            Sign("STATION C",x,3.04f,side*8.08f,1.99f,.36f,yaw);
        }
        else
        {
            Box(darkSteel,x,3.14f,side*8.29f,2.2f,1.89f,.14f);
            Box(tile,x,3.14f,side*8.19f,2.08f,1.78f,.06f);
            Box(navy,x,3.85f,side*8.15f,2.08f,.32f,.025f);
            for (int i = -3; i <= 3; i++)
            {
                Box(i % 2 == 0 ? red : navy,x+i*.21f,3.17f,side*8.14f,.38f,.04f,.03f,roll:i*14);
                Box(darkSteel,x+i*.21f,2.65f,side*8.14f,.12f,.025f,.025f);
            }
            if (side > 0)
            {
                for (int i = 0; i < 4; i++)
                    Box(timber,x,1.57f,side*(7.56f+i*.13f),2.56f,.075f,.11f);
                for (int i = 0; i < 3; i++)
                    Box(timber,x,1.75f+i*.14f,side*8.01f,2.56f,.1f,.08f);
                foreach (int k in Sides)
                    Box(darkSteel,x+k,1.33f,side*7.81f,.1f,.5f,.46f);
                var seat = area.gameObject.AddComponent<BoxCollider>();
                seat.center = new Vector3(x,1.55f,side*7.79f);
                seat.size = new Vector3(2.56f,.13f,.56f);
            }
        }
    }

    void Pendant(float x, int side)
    {
        float z = side * 5.4f;
        Box(darkSteel,x,5.89f,z,.055f,1.77f,.055f);
        Box(darkSteel,x,5.03f,z,.38f,.19f,.38f,round:true);
        Box(opal,x,4.81f,z,.46f,.46f,.46f,model:globe);
        Box(darkSteel,x,4.81f,z,.49f,.053f,.49f,round:true);
        foreach (int k in Sides)
            Box(darkSteel,x+k*.13f,5.25f,z,.035f,.63f,.035f,roll:k*24);
    }

    void Canopy(float x, int side)
    {
        float z = side * 5.45f;
        Box(enamel,x,5.31f,z,6.24f,.23f,5.85f);
        Box(enamel,x,5.09f,z,.21f,.29f,5.92f);
        Box(darkSteel,x,4.87f,side*3.16f,6.24f,.21f,.58f);
        Box(opal,x,4.72f,side*3.16f,5.91f,.09f,.13f);
        for (int i = 0; i < 6; i++)
            Box(i == 2 ? enamel : steel,x,4.83f,side*(4.2f+i*.14f),6.24f,.085f,.08f);
        for (int i = 0; i < 4; i++)
            Box(steel,x-2.34f+i*1.56f,4.72f,side*4.54f,.08f,.09f,1.04f);
    }
}
