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
        // Replace the prototype road tiles as a set. Each intersection belongs to
        // one slab, so pavement cannot bridge a junction or flicker over asphalt.
        foreach (Transform part in street)
        {
            string name = part.name;
            if (name.StartsWith("Thurloe ") && name != "Thurloe lane dash" ||
                name.StartsWith("Approach ") || name.StartsWith("Forecourt ") && name != "Forecourt lane dash" ||
                name.StartsWith("Pelham houses") || name.StartsWith("THURLOE STREET") ||
                name is "Parking bay line" or "Street boundary ironwork" or "Opposite Pelham pavement"
                    or "Road from the station to the next block" or "Cross street beyond the forecourt"
                    or "Far pavement" or "Pelham Street carriageway" or "Pelham cross street"
                    or "Bullnose arcade pavement" or "Bullnose arcade" or "Pelham east corner pavement"
                    or "Pelham station-side terraces" or "Long Pelham Street frontage")
                part.gameObject.SetActive(false);
            if (name.StartsWith("Tree ") && (part.localPosition.z < -30 || part.localPosition.z > 50))
                part.gameObject.SetActive(false);
        }
        Flush("District base");
        void Road(float left, float right, float bottom, float top) =>
            Slab(asphalt, left, right, bottom, top, -.12f);
        Road(-80, 90, 12, 22);
        Road(-80, 90, 73, 83);
        Road(-69, 7, 152, 167);
        Road(-7, 7, 167, 178);
        Road(-57, -7, 110, 119);
        foreach (float center in new[] { -63f, 0f })
        {
            float half = center == 0 ? 7 : 6;
            Road(center-half, center+half, 22, 73);
            Road(center-half, center+half, 83, 152);
        }
        Road(64, 74, -49, 12);
        Road(16, 74, -58, -49);
        Slab(sidewalk, -76, -69, 22, 73);
        Slab(sidewalk, -76, -69, 83, 167);
        Slab(sidewalk, -57, -7, 22, 73);
        Slab(sidewalk, 7, 85, 22, 73);
        Slab(sidewalk, -57, -7, 83, 110);
        Slab(sidewalk, -57, -7, 119, 152);
        Slab(sidewalk, -76, -7, 167, 172);
        Slab(sidewalk, 7, 12, 89, 167);
        Slab(sidewalk, 12, 85, 83, 89);
        Slab(sidewalk, 7, 12, 83, 89);
        Slab(sidewalk, 7, 85, 167, 172);
        Slab(sidewalk, 74, 84, -58, 12);
        Slab(sidewalk, 56, 64, -39, 0);
        Slab(sidewalk, 16, 30.5f, -49, -39);
        Slab(sidewalk, 34.5f, 64, -49, -39);
        Slab(sidewalk, 30.5f, 34.5f, -49, -44);
        Slab(sidewalk, 16, 84, -64, -58);
        for (int i=0; i<25; i++)
        {
            float z=31+i*5;
            if (z < 71 || z > 84) Box(tile,-63,-.105f,z,.11f,.014f,2.2f);
            if (z>89) Box(tile,0,-.105f,z,.11f,.014f,2.2f);
        }
        for (int i=0; i<12; i++) Box(tile,-59+i*5, -.105f,159.5f,2.3f,.014f,.11f);
        for (int i=0; i<28; i++)
            if (i<10 || i>13) Box(tile,-54+i*5,-.105f,78,2.1f,.014f,.1f);
        for (int i=0; i<9; i++) Box(tile,23+i*5,-.105f,-53.5f,2,.012f,.1f);
        Flush("New streets");

        // Solid southern blocks, with the two historic corner façades retained.
        SolidBlock(stucco,-32,6,49,40,12,40);
        SolidBlock(stucco,48,6,49,72,12,40);
        foreach (int side in Sides)
        {
            SolidBlock(stucco,side*10,7.5f,35,5.9f,15,6.2f);
            SolidBlock(stucco,side*14,7.5f,31,5,15,5.8f);
        }
        Flush("Corner returns");
        Row(-52,28,180,29.61f,Style.Shops);
        Row(22.9f,28,180,61.1f,Style.Pub);
        Row(-52,28,-90,41,Style.Red);
        Row(84,28,90,41,Style.Modern);
        Row(-12,54.5f,90,14.5f,Style.Brown);
        Row(12,54.5f,-90,14.5f,Style.White);
        Row(-52,69,0,40,Style.Brown);
        Row(12,69,0,72,Style.Modern);
        Row(-76,0,90,12,Style.Brown);
        Row(-76,22,90,51,Style.Shops);
        Row(-76,83,90,89,Style.Red);
        Row(-76,172,180,69,Style.White);
        Row(7,172,180,78,Style.Brown);
        Row(85,83,-90,89,Style.Modern);
        // Two U-shaped terraces around an open pedestrian court.
        Row(-52,87,180,40,Style.White);
        Row(-52,148,0,40,Style.Red);
        foreach (float z in new[] { 87f, 123f })
        {
            float length = z == 87 ? 19 : 25;
            Row(-52,z,-90,length,Style.Brown);
            Row(-12,z,90,length,Style.White);
            Row(-43,z+ (z==87?9:0),90,length-9,Style.Shops,0);
            Row(-21,z+ (z==87?9:0),-90,length-9,Style.Pub,0);
        }
        Row(-43,96,0,22,Style.Brown,0);
        Row(-43,139,180,22,Style.White,0);
        Row(-52,106,0,9,Style.Shops,0);
        Row(-21,106,0,9,Style.Shops,0);
        Row(-52,123,180,9,Style.Pub,0);
        Row(-21,123,180,9,Style.Pub,0);
        Row(-76,0,0,50,Style.Brown);
        Row(26,0,0,30,Style.Shops);
        Row(56,-39,90,39,Style.Red);
        Row(84,-64,-90,76,Style.White);
        Row(16,-64,0,68,Style.Pub);
        Row(16,-64,90,25,Style.Brown,0);
        Row(16,-39.45f,180,14.5f,Style.White,0);
        Row(34.8f,-39,180,21.2f,Style.Shops);
        // Keep all mass over the ticket hall above its ceiling.
        SolidBlock(stucco,0,10,-23,60,8.4f,32);
        SolidBlock(stucco,45.3f,7,-20,21.4f,14,36);
        foreach (int side in Sides)
            {
                SolidBlock(stucco,side*16,6,-3.52f,20,12,7);
                Box(slate,side*16,12.37f,-3.52f,20,.74f,7);
                Box(concrete,side*16,11.96f,0,20,.28f,.58f);
                Box(concrete,side*16,6.66f,0,20,.19f,.42f);
                for (int i=0;i<7;i++)
                    for (int j=0;j<2;j++)
                        StationWindow(side*(7.48f+i*2.84f),7.91f+j*2.65f,0);
            }
        for (int i=-2;i<=2;i++)
            for (int j=0;j<2;j++)
                StationWindow(i*2.42f,9.17f+j*2.89f,-7);
        Box(concrete,0,14.16f,-7,12,.32f,.62f);
        Box(stucco,0,4.8f,-2.5f,12,3,5);
        for (int i=0; i<4; i++)
            Box(sash,8.5f+i*5,1.84f,.12f,4.96f,3.23f,.18f);
        SolidBlock(stucco,32.5f,8.4f,-19.5f,4.2f,11.2f,39);
        SolidBlock(stucco,32.5f,1.25f,-6.2f,4.2f,3.1f,12);
        Flush("Station block");
        StreetDetails();
        Park();
        RearEntrance(street.parent);
        area = street;
    }

    void StationWindow(float x,float y,float z)
    {
        Box(concrete,x,y,z,1.69f,2.12f,.18f);
        Box(sash,x,y,z+.13f,1.42f,1.92f,.1f);
        Box(stucco,x,y,z+.2f,.061f,1.92f,.05f);
        Box(stucco,x,y+.15f,z+.2f,1.42f,.072f,.05f);
        Box(stucco,x,y+1.08f,z+.12f,1.93f,.16f,.45f);
        Box(stucco,x,y-1.06f,z+.12f,1.8f,.11f,.39f);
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

    enum Style { White, Red, Brown, Modern, Shops, Pub }

    // Start at the lower coordinate on the street. Local +Z faces the pavement.
    void Row(float x, float z, int yaw, float length, Style style, float depth = 9)
    {
        area = new GameObject(style + " terrace").transform;
        area.SetParent(district, false);
        area.SetLocalPositionAndRotation(new Vector3(x,0,z), Quaternion.Euler(0,yaw,0));
        int count = Mathf.Max(1, Mathf.RoundToInt(length / 5.7f));
        float width = length / count;
        int direction = yaw == 0 || yaw == -90 ? 1 : -1;
        bool modern = style == Style.Modern;
        bool retail = style is Style.Shops or Style.Pub;
        bool redBrick = style == Style.Red;
        int floors = modern ? 5 : style == Style.Shops ? 2 : style == Style.White ? 4 : 3;
        float height = 4.1f + floors * 3.05f;
        Material wall = style switch
        {
            Style.White => stucco,
            Style.Modern => concrete,
            _ => Finish(brickwork, "Terrace brick", style switch
            {
                Style.Red or Style.Pub => new Color32(179,77,52,255),
                Style.Brown => new Color32(138,100,77,255),
                _ => new Color32(208,174,119,255)
            }, .22f)
        };
        if (wall != stucco && !modern)
            wall.SetTextureScale("_BaseMap", new Vector2(width/4, height/3));
        var trim = redBrick ? tile : moulding;
        string[] shops = { "THURLOE BOOKS", "BUTE COFFEE", "ART & PRINT", "MARKET", "FLOWERS", "DELI", "BAKERY" };
        for (int i=0; i<count; i++)
        {
            float u = direction*(i+.5f)*width;
            float thickness = Mathf.Max(depth,.2f);
            SolidBlock(wall,u,height/2,-thickness/2,width,height,thickness);
            Box(trim,u,height,.12f,width,.31f,.66f);
            Box(trim,u,3.95f,.16f,width,.22f,.63f);
            Box(slate,u,height+.82f,-2.02f,width,1.44f,4.04f);
            if (!modern)
            {
                Box(wall,u-width*.39f,height+1.54f,-2.4f,.71f,2.13f,.74f);
                foreach (int side in Sides) Disc(timber,u-width*.39f+side*.17f,height+2.78f,-2.4f,.22f,.43f);
                Box(trim,u,height+.85f,.03f,1.58f,1.42f,.46f);
                Box(sash,u,height+.82f,.28f,1.28f,1.13f,.09f);
                Box(trim,u,height+1.6f,.06f,1.83f,.16f,.71f);
            }
            if (retail)
            {
                bool pub = style == Style.Pub && i%5 < 2;
                var frame = pub ? darkSteel : i%3 == 0 ? enamel : i%3 == 1 ? timber : iron;
                Box(frame,u,1.92f,.1f,width,3.84f,.24f);
                Box(sash,u,1.67f,.24f,width-.53f,2.47f,.1f);
                for (int k=-1; k<=1; k++) Box(frame,u+k*width*.22f,1.69f,.33f,.095f,2.54f,.11f);
                Box(brass,u,.52f,.33f,width-.45f,.055f,.08f);
                Box(brass,u,2.85f,.33f,width-.45f,.055f,.08f);
                // Recessed-looking panel door, transom and brass pull.
                Box(frame,u,1.31f,.36f,1.36f,2.62f,.14f);
                Box(sash,u,1.61f,.45f,1.06f,1.52f,.07f);
                Box(brass,u+.48f,1.21f,.53f,.045f,.43f,.07f);
                Box(brass,u,.21f,.45f,1.11f,.19f,.04f);
                foreach (int side in Sides)
                {
                    float display = u+side*width*.325f;
                    Box(frame,display,2.36f,.35f,width*.29f,.065f,.09f);
                    Box(timber,display,.92f,.35f,width*.29f,.09f,.16f);
                    for (int k=-2;k<=2;k++)
                    {
                        float h=.24f+.09f*((i+k+2)%4);
                        Box(k==0?brass:k%2==0?enamel:timber,display+k*.31f,.96f+h/2,.34f,.24f,h,.08f);
                    }
                }
                Sign(pub ? "THE FOX & BELL" : shops[(i+Mathf.Abs((int)x))%shops.Length],u,3.42f,.32f,width-.21f,.66f,180,frame);
                if (!pub && i%3!=2)
                {
                    var canvas = i%2==0 ? red : enamel;
                    Box(canvas,u,2.87f,.91f,width-.28f,.095f,1.36f,18);
                    Box(canvas,u,2.57f,1.54f,width-.28f,.24f,.08f);
                }
                if (pub) Box(lawn,u,3.86f,.47f,width-.12f,.3f,.46f);
            }
            else
            {
                Box(trim,u,1.92f,.06f,width,3.84f,.14f);
                Box(iron,u,1.61f,.16f,1.4f,2.99f,.17f);
                Box(brass,u,1.32f,.26f,.43f,.08f,.045f);
                foreach (int side in Sides)
                {
                    Box(sash,u+side*width*.33f,1.92f,.16f,width*.23f,2.13f,.12f);
                    Box(trim,u+side*width*.33f,2,.24f,width*.24f,.085f,.06f);
                    if (!modern && depth > 0)
                        SolidBlock(trim,u+side*.97f,1.9f,.95f,.25f,3.8f,.25f);
                }
                if (!modern && depth > 0)
                {
                    Box(trim,u,3.78f,.72f,2.47f,.22f,1.54f);
                    for (int k=0;k<3;k++) SolidBlock(concrete,u,.07f+k*.14f,1.19f-k*.38f,1.7f,.14f,.38f);
                }
            }
            for (int level=0; level<floors; level++)
            {
                float y=5.58f+level*3.05f;
                if (modern) Box(steel,u,y+1.4f,.25f,width,.21f,.82f);
                foreach (int side in Sides)
                {
                    float px=u+side*width*.24f;
                    float w=modern ? width*.43f : Mathf.Min(width*.29f,1.43f);
                    float offset=redBrick && side==1 ? .53f : .09f;
                    // Limit each surround to the centre spacing so adjacent frames meet flush.
                    float surround = modern ? Mathf.Min(w+.28f, width*.48f) : w+.28f;
                    Box(trim,px,y,offset/2,surround,2.36f,offset+.14f);
                    Box(sash,px,y,offset+.11f,w,2.04f,.09f);
                    Box(trim,px,y,offset+.18f,.059f,2.05f,.06f);
                    Box(trim,px,y+.13f,offset+.183f,w,.073f,.06f);
                    Box(trim,px,y-1.14f,offset+.15f,w+.41f,.15f,.37f);
                    if (level==0 && !modern)
                        foreach (int k in Sides)
                            Box(trim,px+k*.46f,y+1.35f,offset+.1f,1.02f,.14f,.31f,roll:-k*19);
                }
            }
            if (style is Style.White or Style.Red or Style.Pub)
            {
                Box(trim,u,4,.48f,width,.18f,1.17f);
                Box(balcony,u,4.87f,1,width,.08f,.08f);
                for (int k=0;k<18;k++) Box(balcony,u+width*(k/18f-.5f),4.45f,1,.042f,.85f,.045f);
            }
            if (i%5==4) Flush("Street frontage");
        }
        Flush("Street frontage");
        area=district;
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
        // Leave the middle of the mews clear for the western approach.
        foreach (int side in Sides)
        {
            float x=-32+side*8.5f;
            foreach (float z in new[] { 99f,104f,127f,134f })
            {
                Disc(iron,x,.38f,z,.1f,.76f);
                Disc(timber,x,.77f,z,1.19f,.08f);
                foreach (int end in Sides)
                {
                    Box(iron,x,.21f,z+end*.88f,.36f,.42f,.35f);
                    Box(timber,x,.47f,z+end*.88f,.46f,.1f,.47f);
                    Box(timber,x,.73f,z+end*1.09f,.46f,.49f,.06f);
                }
                var seating=district.gameObject.AddComponent<BoxCollider>();
                seating.center=new Vector3(x,.39f,z);
                seating.size=new Vector3(1.1f,.78f,2.23f);
                SolidBlock(timber,x-side*1.7f,.31f,z,.83f,.62f,2.35f);
                Box(lawn,x-side*1.7f,.76f,z,.78f,.42f,2.23f);
            }
        }
        Flush("Street furniture");
    }

    void Park()
    {
        Slab(lawn,12,85,89,167);
        Slab(sidewalk,12,85,103,107,.018f);
        Slab(sidewalk,21,25,89,103,.018f);
        Slab(sidewalk,21,25,107,167,.018f);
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

    void RearEntrance(Transform hall)
    {
        foreach (Transform part in hall)
        {
            string n = part.name;
            if (n.StartsWith("Side exit") || n.StartsWith("Stair-well") ||
                n.StartsWith("Smaller entrance") || n is "Tiled stair well wall" or "Side stair handrail"
                or "Street entrance stone plinth" or "Secondary entrance sign beam" or "Thurloe Street entrance roundel")
                part.gameObject.SetActive(false);
        }
        area = district;
        // The hall door opens east into a turn, then south under the rear frontage.
        var walls = HallStone("Subway tiles",213,.25f,new Vector2(4,15));
        Slab(sidewalk,30,34.5f,-39,-12.35f,-1.62f);
        SolidBlock(walls,30.15f,.55f,-27.8f,.3f,4.34f,22.9f);
        SolidBlock(walls,34.65f,.55f,-25.6f,.3f,4.34f,26.9f);
        SolidBlock(walls,32.25f,.55f,-12.25f,4.5f,4.34f,.2f);
        SolidBlock(walls,32.25f,1.76f,-25.6f,4.5f,.27f,26.8f);
        for (int i=0;i<7;i++)
        {
            float z=-14.5f-i*3.8f;
            Box(opal,32.45f,1.59f,z,1.85f,.07f,.22f);
            if (i%2==0) Spill(32.45f,1.37f,z,5);
        }
        Sign("WAY OUT   /   THURLOE STREET",32.4f,1.24f,-17,3.6f,.46f,180,darkSteel);
        for (int i=0;i<9;i++)
        {
            float z=-39-(i+.5f)*5/9;
            float top=-1.62f+(i+1)*.18f;
            SolidBlock(concrete,32.5f,top-.15f,z,4,.3f,5f/9+.004f);
            Box(gold,32.5f,top+.007f,z+.23f,3.97f,.013f,.07f);
        }
        foreach (int side in Sides)
        {
            float x=32.5f+side*2.08f;
            SolidBlock(walls,x,-.71f,-41.5f,.18f,1.94f,5);
            Box(brass,x-side*.17f,.13f,-41.5f,.075f,.075f,5.26f,18);
            SolidBlock(iron,x,1.16f,-41.5f,.1f,.12f,5);
            var guard=area.gameObject.AddComponent<BoxCollider>();
            guard.center=new Vector3(x,.68f,-41.5f);
            guard.size=new Vector3(.13f,1.22f,5);
            for (int j=0;j<25;j++) Box(iron,x,.69f,-39-j*.2f,.051f,.93f,.051f);
            SolidBlock(iron,x,1.6f,-44,.14f,3.2f,.14f);
            Box(opal,x-side*.23f,.62f,-39.21f,.12f,1.4f,.14f);
        }
        Sign("LONDON LINE STATION",32.5f,1.94f,-39.16f,4,.51f,0);
        Box(iron,32.5f,3.19f,-44,4.36f,.57f,.16f);
        var ring=Own(new Material(gateRed));
        ring.SetColor("_EmissionColor",new Color(.72f,.003f,.009f));
        ring.color=new Color32(207,7,32,255);
        Box(ring,32.5f,3.19f,-44.11f,1.91f,.13f,1.91f,90,round:true);
        Box(opal,32.5f,3.19f,-44.19f,1.33f,.06f,1.33f,90,round:true);
        Sign("UNDERGROUND",32.5f,3.19f,-44.28f,2.65f,.48f,0);
        foreach (int side in Sides) Sign("SUBWAY",32.5f+side*1.73f,3.19f,-44.1f,.79f,.33f,0,iron);
        Flush("Thurloe subway");
    }

    void RoadClosures(Transform street, Transform bus)
    {
        area=district;
        // Each wreck sits across its road, with a continuous debris barrier to
        // the adjacent façades. The beyond-street skyline closes distant views.
        var soot = Scorch();
        void Crash(float x,float z,int yaw,float span)
        {
            var site = new GameObject("Road closure").transform;
            site.SetParent(district,false);
            site.SetLocalPositionAndRotation(new Vector3(x,0,z), Quaternion.Euler(0,yaw,0));
            area=site;
            var charred = Finish(iron,"Fire damaged bodywork",new Color32(43,39,36,255),.14f);
            var canvas = Finish(timber,"Hessian",new Color32(129,118,89,255),.09f);
            var debris = new System.Random((int)(x*37+z*71));
            var wreck=Instantiate(bus,site,false);
            wreck.SetLocalPositionAndRotation(new Vector3(-1,-.1f,0),Quaternion.Euler(4,12,-5));
            foreach (int side in Sides)
            {
                var car=new GameObject("Crashed car").transform;
                car.SetParent(site,false);
                car.SetLocalPositionAndRotation(new Vector3(side*6,.18f,1.4f),Quaternion.Euler(12,side*34,-side*9));
                area=car;
                Car(0,0,charred);
                Box(charred,-.15f,1.16f,0,2.26f,.45f,1.57f);
                for (int j=0;j<7;j++)
                    Box(iron,-1.52f+j*.15f,.97f,0,.05f,.05f,1.3f,roll:j*4);
                Flush("Damaged saloon");
            }
            area=site;
            Box(soot,0,-.114f,2.4f,8,.004f,5.6f);
            Box(soot,-1,.61f,-1.27f,4.8f,1.2f,.004f);
            SolidBlock(concrete,0,.56f,-1.7f,span,1.28f,.85f);
            // Keep bags inside the concrete barricade footprint.
            for (int row=0;row<2;row++)
                for (int j=0;j<4-row;j++)
                    Box(canvas,-1.2f+j*.8f+row*.4f,1.31f+row*.19f,-1.7f,.88f,.26f,.58f,
                        yaw:j*6-10,model:globe);
            for (int j=0;j<38;j++)
            {
                float chip = .07f+.22f*(float)debris.NextDouble();
                float u = ((float)debris.NextDouble()-.5f)*span;
                Box(j%3==0?brickwork:concrete,u,-.12f+chip*.21f,2.5f+(float)debris.NextDouble()*1.6f,
                    chip,chip*.55f,chip*.78f,12,j*37,9);
            }
            for (float u=-span/2+.35f;u<span/2;u+=.8f)
                Box(gold,u,.94f,-1.25f,.34f,.51f,.04f,roll:28);
            var limit=site.gameObject.AddComponent<BoxCollider>();
            limit.center=new Vector3(0,2,-1.7f);
            limit.size=new Vector3(span,4,.85f);
            Box(brickwork,0,7,-10,span+14,14,8);
            for(int i=-4;i<=4;i++)
                for(int j=0;j<3;j++) Box(sash,i*3,5+j*3,-5.9f,1.68f,2,.12f);
            Flush("Wreckage");
        }
        Crash(-74,17,90,18);
        Crash(-74,78,90,16);
        Crash(0,171,180,16);
        Crash(82,17,-90,18);
        Crash(82,78,-90,16);
        area=street;
    }
}
