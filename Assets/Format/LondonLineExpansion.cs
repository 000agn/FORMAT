using UnityEngine;

public sealed partial class LondonLineArt
{
    Transform district;
    Material asphalt, sidewalk, lawn;

    void ExpandDistrict(Transform street)
    {
        district = new GameObject("London Line street extension").transform;
        district.SetParent(street, false);
        area = district;
        asphalt = Aggregate("Road surface",new Color32(82,85,90,255),.15f,.17f);
        sidewalk = Masonry("Grey paving flags",new Color32(192,187,178,255),8,8,.2f,true);
        lawn = Aggregate("Garden lawn",new Color32(82,118,54,255),.25f,.09f);
        foreach (Transform part in street)
        {
            var p = part.localPosition;
            if (part.name == "Forecourt buildings" || part.name == "Approach west building returns" || part.name == "Approach east building returns" ||
                part.name == "Street boundary ironwork" && (p.z > 52 || p.x == 32 && p.z == -45 || p.z == -32 || p.z == -11 && p.x < 50 || p.x == 35.5f))
                part.gameObject.SetActive(false);
            if (part.name == "Forecourt parking court" || part.name == "Parking bay line")
                part.gameObject.SetActive(false);
        }
        var terrace = street.Find("Pelham houses west of the crossing");
        foreach (Transform part in terrace)
            if (part.position.x < -52 && part.position.x > -72)
                part.gameObject.SetActive(false);
        // Leave a continuous street from Pelham to the far end of the loop.
        Slab(asphalt,-69,-57,28,152,-.12f);
        Slab(asphalt,-69,7,152,167,-.12f);
        Slab(asphalt,-7,7,89,152,-.12f);
        Slab(asphalt,-57,-29,73,83,-.12f);
        Slab(sidewalk,-76,-69,28,167);
        Slab(sidewalk,-57,-52,28,73);
        Slab(sidewalk,-57,-52,83,152);
        Slab(sidewalk,-52,-12,37,73);
        Slab(sidewalk,-52,-12,83,152);
        Slab(sidewalk,-12,-7,89,152);
        Slab(sidewalk,-76,7,167,172);
        Slab(sidewalk,7,12,89,167);
        Slab(sidewalk,12,85,83,89);
        Slab(sidewalk,12,85,37,73);
        Slab(asphalt,29,85,73,83,-.12f);
        Slab(sidewalk,7,85,167,172);
        for(int i=0;i<25;i++)
        {
            float z=31+i*5;
            Box(tile,-63,-.105f,z,.11f,.014f,2.2f);
            if(z>89) Box(tile,0,-.105f,z,.11f,.014f,2.2f);
        }
        for(int i=0;i<15;i++) Box(tile,-66+i*5,-.105f,159.5f,2.3f,.014f,.11f);
        for(int i=0;i<28;i++)
            if(i<10 || i>13) Box(tile,-54+i*5,-.105f,78,2.1f,.014f,.1f);
        Flush("New streets");
        TerraceRow(-76,30,0,1,24,90);
        TerraceRow(-52,38,0,1,7,-90);
        TerraceRow(-52,85,0,1,13,-90);
        TerraceRow(-12,90,0,1,12,90);
        TerraceRow(-51,149,1,0,8,0);
        TerraceRow(-51,69,1,0,8,0);
        TerraceRow(-51,87,1,0,8,180);
        TerraceRow(15,69,1,0,14,0);
        TerraceRow(15,40,1,0,14,180);
        TerraceRow(12,40,0,1,6,-90);
        TerraceRow(-12,40,0,1,6,90);
        StreetDetails();
        Park();
        Courtyard(street);
        Flush("Courtyard");
        area = street;
    }

    void SolidBlock(Material m, float x, float y, float z, float width, float height, float depth)
    {
        Box(m,x,y,z,width,height,depth);
        var collider = area.gameObject.AddComponent<BoxCollider>();
        collider.center = new Vector3(x,y,z);
        collider.size = new Vector3(width,height,depth);
    }

    void Slab(Material m, float x0,float x1,float z0,float z1,float top=0)
    {
        var material = Own(new Material(m));
        material.SetTextureScale("_BaseMap",new Vector2((x1-x0)/5,(z1-z0)/5));
        SolidBlock(material,(x0+x1)/2,top-.24f,(z0+z1)/2,x1-x0,.48f,z1-z0);
    }

    void TerraceRow(float x,float z,int dx,int dz,int count,int yaw)
    {
        var row = new GameObject("Terrace").transform;
        row.SetParent(district,false);
        row.SetLocalPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));
        area = row;
        var brick = Own(new Material(brickwork));
        brick.SetTextureScale("_BaseMap",new Vector2(1.25f,5.6f));
        int direction = yaw==0 || yaw==-90 ? 1 : -1;
        for(int i=0;i<count;i++)
        {
            float u=direction*i*5;
            Material wall = i%4==0 ? stucco : brick;
            SolidBlock(wall,u,7.17f,-4.5f,5,14.34f,9);
            Box(moulding,u,3.91f,.21f,5,.29f,.69f);
            Box(moulding,u,14.28f,.2f,5,.3f,.61f);
            Box(slate,u,15.24f,-2.5f,5,1.6f,5);
            Box(moulding,u-2.41f,7.16f,.12f,.19f,14.3f,.29f);
            Box(sash,u,1.89f,.11f,4.36f,3.19f,.13f);
            Box(iron,u,3.39f,.21f,4.47f,.57f,.18f);
            Box(iron,u,1.41f,.21f,.11f,2.82f,.14f);
            if(i%3==0)
            {
                Box(enamel,u,2.99f,.79f,4.25f,.09f,1.19f,15);
                Box(enamel,u,2.78f,1.37f,4.27f,.2f,.06f);
                Sign(i%2==0?"BROMPTON HOTEL":"CAFÉ",u,3.39f,.34f,4.35f,.46f,180,darkSteel);
            }
            else
            {
                Box(moulding,u,3.82f,.81f,4.55f,.21f,1.61f);
                foreach(int side in Sides)
                {
                    Disc(moulding,u+side*1.94f,1.87f,1.38f,.29f,3.74f);
                    Box(balcony,u+side*1.49f,.49f,1.48f,1.65f,.98f,.08f);
                }
            }
            for(int j=0;j<20;j++)
                Box(moulding,u-2.4f+j*.25f,4.31f,.48f,.065f,.57f,.07f);
            Box(moulding,u,4.64f,.5f,5,.11f,.15f);
            foreach(int side in Sides)
            {
                float px=u+side*1.14f;
                for(int level=0;level<3;level++)
                {
                    float y=5.94f+level*3.1f;
                    Box(moulding,px,y,.11f,1.69f,2.26f,.2f);
                    Box(sash,px,y,.23f,1.36f,1.94f,.09f);
                    Box(moulding,px,y,.29f,.075f,1.94f,.07f);
                    Box(moulding,px,y+.13f,.29f,1.36f,.085f,.07f);
                    Box(moulding,px,y-1.13f,.26f,1.85f,.13f,.36f);
                    Box(moulding,px,y+1.14f,.22f,1.83f,.16f,.34f);
                    if(level==0)
                        Box(moulding,px,y+1.35f,.21f,1.94f,.16f,.28f);
                }
                Box(moulding,px,15.31f,-.07f,1.31f,1.46f,.58f);
                Box(sash,px,15.31f,.26f,1.07f,1.1f,.12f);
                Box(moulding,px,16.08f,.11f,1.48f,.17f,.81f);
            }
            if(i%4==3) Flush("Terrace fronts");
        }
        Flush("Terrace fronts");
        area = district;
    }

    void StreetDetails()
    {
        var paint = Finish(steel,"Parked car paint",new Color32(49,62,74,255),.5f);
        for(int i=0;i<9;i++)
        {
            float z = 39+i*12;
            float x = i%2==0 ? -67.6f : -58.4f;
            if(z>69 && z<90) continue;
            var vehicle = new GameObject("Parked car").transform;
            vehicle.SetParent(district,false);
            vehicle.SetLocalPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,90,0));
            area = vehicle;
            Car(0,0,paint);
            Flush("Parked car");
        }
        area = district;
        for (int i=0;i<8;i++)
        {
            float z = 43+i*14;
            Disc(iron,-70,2.48f,z,.11f,4.96f);
            Box(iron,-69.43f,4.91f,z,1.25f,.085f,.08f);
            Disc(steel,-68.86f,4.85f,z,.48f,.14f);
            Disc(opal,-68.86f,4.77f,z,.37f,.07f);
        }
        for(int i=0;i<5;i++)
        {
            float z=95+i*12;
            Box(gold,6.77f,-.103f,z,.09f,.014f,11.96f);
            Box(gold,6.52f,-.103f,z,.09f,.014f,11.96f);
        }
        Flush("Street furniture");
    }

    void Park()
    {
        Slab(lawn,12,85,89,167);
        Slab(sidewalk,12,85,103,107,.018f);
        Slab(sidewalk,21,25,89,167,.018f);
        Slab(sidewalk,25,34,129,133,.018f);
        for(int i=0;i<13;i++)
        {
            float z=92+i*5.7f;
            if(i==2 || i==7) continue;
            GardenTree(16,z);
        }
        for(int i=0;i<8;i++) GardenTree(30+i*7,94);
        for(int i=0;i<4;i++)
        {
            float z=112+i*12;
            Box(timber,27,.49f,z,1.1f,.1f,2.3f);
            Box(timber,27.46f,.81f,z,.12f,.53f,2.3f);
            foreach (int k in Sides) Box(iron,27,.23f,z+k*.85f,.68f,.46f,.09f);
        }
        for(int i=0;i<155;i++)
        {
            float z=89+i*.5f;
            if(z>102 && z<108 || z>128 && z<134) continue;
            Box(balcony,12.4f,.59f,z,.045f,1.18f,.045f);
        }
        foreach(float z in new[]{95.5f,118f,150f})
            Box(balcony,12.4f,1.08f,z,.07f,.07f,z==150?33:13);
        Flush("Stanhope Gardens");
        SolidBlock(stucco,59,10.8f,141.5f,50,21.6f,51);
        var glazing = Finish(glass,"Green office windows",new Color32(54,87,82,255),.52f);
        for (int i=0;i<10;i++)
        {
            float x=36.5f+i*5;
            for(int level=0;level<7;level++)
            {
                float y=1.83f+level*3;
                Box(glazing,x,y,115.85f,3.72f,2.42f,.32f);
                Box(brushed,x,y,115.64f,.095f,2.43f,.11f);
                Box(moulding,x,y+1.26f,115.74f,4.15f,.25f,1.32f);
                Box(glazing,33.88f,y,118.5f+i*5,.26f,2.42f,3.8f);
                Box(moulding,33.7f,y+1.26f,118.5f+i*5,1.37f,.24f,4.1f);
            }
        }
        Sign("GARDENS HOUSE",47,3.62f,115.02f,9,.84f,0,enamel);
        Box(moulding,59,21.79f,141.5f,50.4f,.38f,51.6f);
        Flush("Office block");
        foreach (float x in new[]{-76f,85f})
            SolidBlock(iron,x,1.3f,104,.24f,2.6f,136);
        SolidBlock(iron,4,1.3f,172,162,2.6f,.2f);
        Flush("District boundary");
    }

    void GardenTree(float x,float z)
    {
        SolidBlock(timber,x,2.34f,z,.42f,4.68f,.42f);
        var crown = Aggregate("Garden foliage",new Color32(84,123,46,255),.45f,.12f);
        for(int i=0;i<7;i++)
        {
            float a=i*Mathf.PI*2/7;
            Box(crown,x+1.55f*Mathf.Cos(a),5.52f+i*.24f,z+1.55f*Mathf.Sin(a),
                3.18f,4.04f,3.59f,model:globe);
        }
        Box(crown,x,7.62f,z,3.8f,4.23f,3.62f,model:globe);
    }

    void Courtyard(Transform street)
    {
        Slab(sidewalk,8,32,-49,-32);
        Slab(sidewalk,2,8,-66,-32);
        Slab(sidewalk,8,12,-58.4f,-56);
        // The ticket hall roof sits above street datum under the courtyard block.
        // Preserve the roofline but start overlapping building masses above it.
        const float hallClearance = 5.86f;
        SolidBlock(brickwork,1,6.7f,-48.65f,2,13.4f,18.7f);
        SolidBlock(brickwork,1,(13.4f+hallClearance)/2,-35.65f,2,13.4f-hallClearance,7.3f);
        SolidBlock(brickwork,17,(12.4f+hallClearance)/2,-28,34,12.4f-hallClearance,8);
        SolidBlock(brickwork,22,6.2f,-62.4f,28,12.4f,8);
        SolidBlock(brickwork,58,6.2f,-62,44,12.4f,8);
        var hall = street.parent;
        street.Find("Thurloe Square west houses").gameObject.SetActive(false);
        foreach (Transform part in street)
        {
            if (part.localPosition.x >= 34 && part.localPosition.x < 39 && part.localPosition.z < -32 &&
                (part.name.StartsWith("Tree ") || part.name == "Lombardy poplar"))
                part.gameObject.SetActive(false);
        }
        foreach (Transform part in hall)
        {
            if (part.name != "Tiled stair well wall" || part.localPosition.z>24.8f) continue;
            part.gameObject.SetActive(false);
        }
        var wall = HallStone("Gallery tile",205,.21f,new Vector2(12,4));
        SolidBlock(wall,32,-.05f,-16.55f,4,3.1f,.2f);
        SolidBlock(wall,46.8f,-.05f,-16.55f,17.6f,3.1f,.2f);
        SolidBlock(wall,36,-1.81f,-17.15f,4,.38f,1.72f);
        SolidBlock(wall,36,4.46f,-40.5f,4,.36f,13);
        SolidBlock(wall,20,4.46f,-45,28,.36f,4);
        SolidBlock(wall,4,4.46f,-45,4,.36f,4);

        for(int i=0;i<35;i++)
        {
            float h = -1.62f+(i+1)*.18f;
            float z=-18-(i+.5f)*.46f;
            SolidBlock(wall,36,h-.11f,z,4,.22f,.463f);
            Box(iron,36,h+.005f,z+.19f,4,.012f,.062f);
        }
        for(int i=0;i<26;i++)
        {
            float h = 4.68f-(i+1)*.18f;
            float z=-47-(i+.5f)*.4f;
            SolidBlock(wall,4,h-.11f,z,4,.22f,.403f);
            Box(iron,4,h+.006f,z+.16f,4,.012f,.062f);
        }
        foreach(int side in Sides)
        {
            SolidBlock(wall,36+side*2.1f,3.04f,-29.75f,.2f,9.7f,26.5f);
            SolidBlock(wall,4+side*2.1f,3.75f,-52.1f,.2f,8.1f,10.1f);
            SolidBlock(wall,20,6.21f,-45+side*2.1f,28,3.1f,.2f);
            Box(navy,20,5.92f,-45+side*1.98f,28,.17f,.09f);
        }
        SolidBlock(wall,20,7.85f,-45,36,.21f,4.4f);
        SolidBlock(wall,36,7.85f,-29.8f,4.4f,.21f,26);
        SolidBlock(wall,4,7.85f,-52.1f,4.4f,.21f,10.1f);
        SolidBlock(wall,36,6.21f,-47.15f,4.4f,3.1f,.2f);

        for(int i=0;i<6;i++)
        {
            float x=7+i*5;
            Box(opal,x,7.72f,-45,3.3f,.07f,.16f);
            Spill(x,7.15f,-45,6);
        }
        for(int i=0;i<5;i++)
        {
            float z=-19-i*5;
            Box(opal,36,7.71f,z,.15f,.07f,3.4f);
            Spill(36,5.3f,z,8);
        }
        SolidBlock(wall,4,6.21f,-42.9f,4.4f,3.1f,.2f);
        SolidBlock(wall,1.9f,6.21f,-45,.2f,3.1f,4.3f);
        SolidBlock(wall,38.1f,6.21f,-45,.2f,3.1f,4.3f);
        Sign("COURTYARD EXIT",36,1.39f,-16.45f,3.82f,.42f,180);
        Sign("LONDON LINE",4,3.03f,-57.5f,3.82f,.56f,0);
        Box(navy,4,3.5f,-57.7f,4.26f,.19f,.44f);
        foreach(int side in Sides)
        {
            Box(steel,4+side*1.95f,1.54f,-57.55f,.12f,3.08f,.14f);
            Box(brushed,4+side*1.8f,3.19f,-52.2f,.075f,.08f,11.4f,24.2f);
            Box(brushed,36+side*1.8f,2.46f,-26.05f,.075f,.08f,17.31f,21.4f);
            for(int i=0;i<8;i++)
            {
                float t=i/7f;
                Box(brushed,4+side*1.8f,.5f+t*4.68f,-57.4f+t*10.4f,.065f,1,.065f);
                Box(brushed,36+side*1.8f,-1.12f+t*6.3f,-18-t*16.1f,.065f,1,.065f);
            }
        }
        Sign("TICKET HALL",4,6.84f,-43.08f,3.65f,.45f,0);
        Sign("WAY OUT",36,6.8f,-46.8f,3.62f,.45f,0,darkSteel);
        // Keep the square open to the side street.
        Slab(asphalt,8,32,-58,-49,-.12f);
        SolidBlock(brickwork,1,6.2f,-62,2,12.4f,8);
        SolidBlock(iron,5,1.3f,-66,6,2.6f,.2f);
        SolidBlock(iron,2,1.3f,-62,.2f,2.6f,8);
    }
}
