using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class LondonLineArt
{
    void Forecourt(Transform street)
    {
        area = street;
        var sky = Shader.Find("Skybox/Procedural");
        if (sky != null)
        {
            var skybox = Own(new Material(sky));
            skybox.SetColor("_SkyTint",new Color32(179,183,191,255));
            skybox.SetFloat("_AtmosphereThickness",1.23f);
            skybox.SetFloat("_Exposure",1.44f);
            skybox.SetFloat("_SunSize",.028f);
            RenderSettings.skybox = skybox;
            Camera.main.clearFlags = CameraClearFlags.Skybox;
        }
        var flags = Masonry("Yorkstone",new Color32(220,204,174,255),8,8,.21f,true);
        var road = Aggregate("Tarmac",new Color32(79,81,88,255),.17f,.22f);
        foreach (Transform part in street)
        {
            if (part.name == "Tree canopy") part.GetComponent<Renderer>().enabled = false;
            if (part.name == "Tree trunk")
                Poplar(part.localPosition.x,part.localPosition.z);
            if (part.name == "Tree pit edge") part.GetComponent<Renderer>().sharedMaterial = darkSteel;
            if (part.name == "Pelham station forecourt paving" || part.name == "Opposite Pelham pavement")
            {
                var stoneFlags = Own(new Material(flags));
                stoneFlags.SetTextureScale("_BaseMap",new Vector2(part.localScale.x/6.4f,part.localScale.z/4.8f));
                part.GetComponent<Renderer>().sharedMaterial = stoneFlags;
            }
            if (part.name == "Pelham Street carriageway" || part.name == "Road from the station to the next block")
            {
                var asphalt = Own(new Material(road));
                asphalt.SetTextureScale("_BaseMap",new Vector2(part.localScale.x/5,part.localScale.z/5));
                part.GetComponent<Renderer>().sharedMaterial = asphalt;
            }
        }
        for (int i=-38; i<42; i++)
        {
            float x = 2*i+1;
            if (Mathf.Abs(x)<3 || x>63 && x<74) continue;
            Box(stone,x,-.058f,12,1.99f,.13f,.23f);
            Box(gold,x,-.107f,12.28f,1.98f,.01f,.062f);
            Box(gold,x,-.107f,12.45f,1.98f,.01f,.062f);
        }
        for (int i=-13;i<=13;i++)
        {
            float x = i*4.35f;
            if (Mathf.Abs(x)<5) continue;
            Box(tile,x,-.105f,19.8f,1.82f,.01f,.09f);
        }
        for (int i=0;i<5;i++)
        {
            float x = -12-i*1.6f;
            if (i%2==0) Bicycle(x,10.92f);
        }
        AdvertisingColumn(7.9f,10.15f);
        foreach(float x in new[]{-26f,-33f,-40f})
        {
            Poplar(x,9.3f);
            Box(darkSteel,x,.035f,9.3f,1.32f,.07f,1.32f);
            Box(timber,x,1.3f,9.3f,.22f,2.6f,.22f);
            var trunk = new GameObject("Street tree");
            trunk.transform.SetParent(street,false);
            trunk.transform.localPosition = new Vector3(x,1.3f,9.3f);
            var collider = trunk.AddComponent<CapsuleCollider>();
            collider.radius = .13f;
            collider.height = 2.6f;
        }
        for (int i=0;i<2;i++)
        {
            float x = -12.4f-i*4.3f;
            Umbrella(x,3.8f,i==0 ? red : navy);
            var table = new GameObject("Cafe table").transform;
            table.SetParent(street,false);
            table.localPosition = new Vector3(x,0,3.8f);
            var collider = table.gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up*.42f;
            collider.size = new Vector3(1.36f,.84f,1.36f);
        }
        foreach (int side in Sides)
        {
            float x = side*3.72f;
            Disc(steel,x,2.56f,11.53f,.13f,5.12f);
            Box(darkSteel,x,3.24f,11.78f,.37f,1.08f,.38f);
            for (int i=0;i<3;i++)
            {
                float y = 3.59f-i*.35f;
                Box(i==0 ? gateRed : iron,x,y,11.99f,.21f,.052f,.21f,pitch:90,round:true);
                Box(iron,x,y+.12f,12.07f,.29f,.05f,.21f);
            }
            Box(brass,x,1.21f,11.66f,.19f,.32f,.16f);
        }
        Flush("Pelham forecourt");
        Shopfronts();
        Terraces(street.Find("Pelham houses west of the crossing"));
        Terraces(street.Find("Pelham houses east of the crossing"));
        Terraces(street.Find("Pelham station-side terraces"));
        area = street;
        CromwellPlace(street);
        ExpandDistrict(street);
        Car(-24,14.5f);
        Car(31,20.8f);
        Flush("Pelham traffic");
    }

    void Poplar(float x, float z)
    {
        var tree = new GameObject("Lombardy poplar");
        tree.transform.SetParent(area,false);
        tree.transform.localPosition = new Vector3(x,0,z);
        var rng = new System.Random((int)(x*90+z*3));
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        for (int i=0; i<2400; i++)
        {
            float t = (float)rng.NextDouble();
            float a = (float)rng.NextDouble()*Mathf.PI*2;
            float radius = (.35f+1.21f*Mathf.Sin(Mathf.PI*t))*(.56f+.44f*(float)rng.NextDouble());
            var axis = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var center = axis*radius+Vector3.up*(2.45f+t*7.9f);
            var across = Vector3.Cross(axis,Vector3.up)*(.11f+.12f*(float)rng.NextDouble());
            var up = Vector3.up*(.13f+.15f*(float)rng.NextDouble());
            var shade = new Vector2((float)rng.NextDouble(),(float)rng.NextDouble());
            int n = vertices.Count;
            vertices.AddRange(new[] {center-across,center+up,center+across,center-up});
            for (int j=0; j<4; j++)
            {
                normals.Add((axis+Vector3.up*.48f).normalized);
                uv.Add(shade);
            }
            triangles.AddRange(new[] {n,n+1,n+2,n,n+2,n+3});
        }
        var mesh = Own(new Mesh { name = "Poplar foliage" });
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles,0);
        mesh.SetNormals(normals);
        mesh.SetUVs(0,uv);
        var leaves = Aggregate("Poplar leaves",new Color32(116,149,56,255),.55f,.12f);
        leaves.SetFloat("_Cull",0);
        tree.AddComponent<MeshFilter>().sharedMesh = mesh;
        tree.AddComponent<MeshRenderer>().sharedMaterial = leaves;
        Box(timber,x,3.8f,z,.17f,3.45f,.17f);
        for (int i=0;i<8;i++)
        {
            float a = i * Mathf.PI/4;
            Box(timber,x+Mathf.Cos(a)*.38f,3.12f+i*.28f,z+Mathf.Sin(a)*.38f,.088f,1.84f,.088f,
                yaw:-a*Mathf.Rad2Deg,roll:-24);
        }
    }

    void AdvertisingColumn(float x, float z)
    {
        var column = new GameObject("Pelham advertising column");
        column.transform.SetParent(area,false);
        column.transform.localPosition = new Vector3(x,0,z);
        var collider = column.AddComponent<CapsuleCollider>();
        collider.center = Vector3.up*1.65f;
        collider.height = 3.3f;
        collider.radius = .71f;
        Disc(darkSteel,x,1.6f,z,1.35f,3.2f);
        foreach (float y in new[]{.1f,.24f,3.09f,3.27f})
            Disc(iron,x,y,z,y>3 ? 1.83f : 1.56f,.17f);
        foreach (float y in new[]{.32f,3.01f,3.44f})
            Disc(brass,x,y,z,1.52f,.047f);
        Box(darkSteel,x,3.67f,z,1.48f,.54f,1.48f,model:globe);
        Disc(iron,x,4.03f,z,.11f,.41f);
        Disc(brass,x,4.26f,z,.2f,.13f);
        for (int i=0;i<24;i++)
        {
            float angle=i*Mathf.PI/12;
            float dx=Mathf.Sin(angle), dz=Mathf.Cos(angle);
            Box(i<8?red:i<16?navy:timber,x+.684f*dx,1.69f,z+.684f*dz,.185f,2.6f,.03f,yaw:i*15);
            Box(brass,x+.84f*dx,3.36f,z+.84f*dz,.074f,.17f,.074f);
            if (i%8==0) Disc(iron,x+.715f*dx,1.69f,z+.715f*dz,.078f,2.72f);
        }
        foreach (int side in Sides)
        {
            float yaw = side == 1 ? 180 : 0;
            Sign("LONDON",x,2.14f,z+side*.74f,1.02f,.31f,yaw);
            Sign("THEATRE",x,1.75f,z+side*.74f,1.02f,.27f,yaw);
            Box(brass,x,1.16f,z+side*.7f,.7f,.06f,.045f);
        }
        foreach (int side in Sides)
        {
            Sign("LIVE",x+side*.74f,2.2f,z,.95f,.35f,-side*90);
            Sign("MUSIC",x+side*.74f,1.82f,z,.95f,.31f,-side*90);
        }
        Disc(iron,x,4.38f,z,.07f,.26f);
        Box(brass,x,4.52f,z,.13f,.15f,.13f,model:globe);
    }

    void Umbrella(float x, float z, Material cloth)
    {
        Disc(brushed,x,1.46f,z,.067f,2.92f);
        Disc(timber,x,.78f,z,1.3f,.09f);
        Disc(iron,x,.09f,z,.59f,.18f);
        for (int i=0;i<8;i++)
        {
            float a = i*Mathf.PI/4;
            Box(cloth,x+.81f*Mathf.Sin(a),2.63f,z+.81f*Mathf.Cos(a),1.35f,.055f,1.65f,17,i*45);
            Box(cloth,x+1.58f*Mathf.Sin(a),2.3f,z+1.58f*Mathf.Cos(a),1.32f,.19f,.05f,yaw:i*45);
        }
        foreach (int side in Sides)
        {
            float chair = x+side*.94f;
            Box(timber,chair,.46f,z,.43f,.07f,.46f);
            Box(timber,chair+side*.19f,.71f,z,.05f,.51f,.48f);
            foreach (int k in Sides)
                Box(iron,chair,.23f,z+k*.17f,.28f,.46f,.045f);
        }
    }

    void Bicycle(float x, float z)
    {
        foreach (int side in Sides)
        {
            float wheel = x+side*.55f;
            for (int i=0;i<16;i++)
            {
                float angle = i*Mathf.PI/8;
                Box(iron,wheel+.32f*Mathf.Cos(angle),.34f+.32f*Mathf.Sin(angle),z,.13f,.04f,.04f,
                    roll:angle*Mathf.Rad2Deg);
            }
            Box(steel,wheel,.34f,z,.08f,.08f,.08f);
            Box(red,x+side*.27f,.53f,z,.68f,.042f,.045f,roll:side*-34);
        }
        Box(red,x,.71f,z,.66f,.045f,.045f);
        Box(steel,x+.31f,.78f,z,.042f,.4f,.04f);
        Box(iron,x+.31f,.98f,z,.06f,.05f,.36f);
        Box(iron,x-.31f,.82f,z,.24f,.06f,.09f);
    }

    void Shopfronts()
    {
        var teal = Finish(stone,"Teal canvas",new Color32(83,170,170,255),.23f);
        var scarlet = Finish(stone,"Red canvas",new Color32(198,43,34,255),.23f);
        var bottle = Finish(stone,"Bottle green",new Color32(35,65,54,255),.34f);
        string[] names = { "KENSINGTON BAKERY", "BREAD & CO", "FINLAY'S BOOKS", "THURLOE CAFE" };
        Material[] fascia = { scarlet, darkSteel, bottle, enamel };
        Material[] canvas = { scarlet, teal, bottle, red };
        for (int i=0;i<names.Length;i++)
        {
            float x = 8.5f+i*5;
            Box(fascia[i],x,3.27f,.43f,4.91f,1.15f,.27f);
            Sign(names[i],x,3.28f,.59f,4.75f,.72f,180,fascia[i]);
            Box(canvas[i],x,2.49f,1.2f,4.8f,.095f,1.42f,20);
            Box(canvas[i],x,2.15f,1.86f,4.8f,.24f,.07f);
            Box(brass,x,3.88f,.45f,4.98f,.07f,.33f);
            Box(fascia[i],x,.36f,.39f,4.9f,.72f,.24f);
            for (int j=-2;j<=2;j++)
                Box(fascia[i],x+j,1.69f,.39f,.085f,2.05f,.13f);
            Box(steel,x,1.99f,.39f,4.62f,.065f,.13f);
            for (int j=-5;j<=5;j++)
                Box(j%2==0 ? timber : brass,x+j*.34f,.87f,.36f,.23f,.22f,.07f);
            Spill(x,2.12f,1.17f,4.5f);
        }
        Flush("Shopfronts");
    }

    void Terraces(Transform row)
    {
        area = row;
        var walls = Own(new Material(brickwork));
        walls.SetTextureScale("_BaseMap",new Vector2(1.42f,5));
        foreach (Transform part in row)
        {
            if (row.localPosition.z>20 && Mathf.Abs(part.position.x)<23) continue;
            var p = part.localPosition;
            var size = part.localScale;
            if (part.name == "Building mass")
            {
                if (Mathf.Abs(part.position.x)>48) continue;
                part.GetComponent<Renderer>().sharedMaterial = walls;
                Box(stone,p.x+size.x*.5f,p.y,.18f,.29f,size.y,.39f);
                Box(tile,p.x,size.y+.23f,.17f,size.x,.27f,.54f);
                Box(stone,p.x,size.y-.13f,.12f,size.x,.14f,.36f);
                Box(iron,p.x,size.y+.43f,-.08f,size.x,.18f,.43f);
                Box(stone,p.x,3.14f,.24f,size.x,.24f,.41f);
                if (row.localPosition.z>20) OppositeShop(p.x,size.x);
            }
            if (part.name == "Window stone surround" && p.y>3 && Mathf.Abs(part.position.x)<48)
            {
                Box(tile,p.x,p.y+size.y*.5f+.1f,.24f,size.x+.21f,.16f,.26f);
                Box(tile,p.x,p.y-size.y*.5f,.29f,size.x+.23f,.12f,.32f);
                foreach (int side in Sides)
                    Box(stone,p.x+side*size.x*.43f,p.y,.21f,.095f,size.y,.1f);
            }
        }
        Flush("Terrace facades");
    }

    void OppositeShop(float x, float width)
    {
        var board = Mathf.Abs(x)<13f ? enamel : darkSteel;
        Box(board,x,2.92f,.34f,width-.26f,.5f,.23f);
        Box(brass,x,3.19f,.37f,width-.22f,.06f,.26f);
        Box(board,x,.35f,.25f,width-.21f,.65f,.24f);
        for (int j=-2;j<=2;j++)
            Box(steel,x+j*width*.19f,1.71f,.32f,.07f,2.09f,.1f);
        Box(steel,x,2.2f,.32f,width-.34f,.08f,.09f);
        Box(timber,x,1.07f,.29f,width-.55f,.21f,.07f);
        if (Mathf.Abs(x)>16) return;
        string name = Mathf.Abs(x)<8 ? "PELHAM CAFE" : Mathf.Abs(x)<13 ? "THE CORNER SHOP" : "NEWS & BOOKS";
        Sign(name,x,2.92f,.49f,width-.39f,.43f,180,board);
        Box(board,x,2.55f,.88f,width-.43f,.08f,1.08f,16);
        Box(board,x,2.32f,1.36f,width-.43f,.19f,.06f);
        Spill(x,1.77f,.61f,3.45f);
    }

    void Car(float x, float z, Material colour = null)
    {
        var vehicle = new GameObject("Pelham saloon").transform;
        vehicle.SetParent(area,false);
        vehicle.localPosition = new Vector3(x,-.12f,z);
        var body = vehicle.gameObject.AddComponent<BoxCollider>();
        body.size = new Vector3(4.45f,1.36f,1.78f);
        body.center = Vector3.up*.68f;
        var paint = colour ?? Finish(steel,"Blue lacquer",new Color32(34,106,180,255),.65f);
        Box(paint,x,.63f,z,4.45f,.64f,1.77f);
        Box(glass,x-.15f,1.15f,z,2.25f,.48f,1.56f);
        Box(paint,x-.15f,1.42f,z,2.31f,.08f,1.6f);
        foreach (int side in Sides)
        {
            Box(iron,x-.15f,1.14f,z+side*.79f,.11f,.46f,.04f);
            Box(steel,x+side*2.19f,.53f,z,.11f,.11f,1.75f);
            foreach (int end in Sides)
            {
                Box(iron,x+end*1.41f,.36f,z+side*.82f,.71f,.19f,.71f,pitch:90,round:true);
                Box(brushed,x+end*1.41f,.36f,z+side*.93f,.43f,.05f,.43f,pitch:90,round:true);
                Box(end==1?opal:gateRed,x+end*2.23f,.77f,z+side*.6f,.054f,.16f,.41f);
            }
        }
    }
}
