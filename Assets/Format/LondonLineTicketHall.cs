using UnityEngine;

public sealed partial class LondonLineArt
{
    Material brushed, charcoal, gateGreen, gateRed, brass;

    Material HallStone(string name, int shade, float gloss, Vector2 repeat)
    {
        const int size = 256;
        var texture = Own(new Texture2D(size, size, TextureFormat.RGB24, true));
        var tiles = new Color32[size * size];
        var rng = new System.Random(18);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int value = shade + rng.Next(-6, 7);
            if (x < 2 || y < 2) value = shade - 36;
            tiles[y*size+x] = new Color32((byte)value, (byte)(value+1), (byte)(value+3), 255);
        }
        texture.SetPixels32(tiles);
        texture.Apply(true, true);
        var floor = Finish(stone, name, Color.white, gloss);
        floor.SetTexture("_BaseMap", texture);
        floor.SetTextureScale("_BaseMap", repeat);
        floor.EnableKeyword("_EMISSION");
        floor.SetColor("_EmissionColor", new Color(.13f,.132f,.135f));
        return floor;
    }

    void Concourse(Transform hall, Transform desk)
    {
        area = hall;
        brushed = Finish(steel, "Satin stainless", new Color32(183, 181, 166, 255), .55f);
        brushed.SetFloat("_Metallic", .31f);
        charcoal = Finish(iron, "Gate rubber", new Color32(32, 33, 34, 255), .2f);
        brass = Finish(steel, "Brass trim", new Color32(201, 156, 87, 255), .52f);
        gateGreen = Finish(opal, "Proceed", new Color32(64,255,124,255), .25f);
        gateGreen.SetColor("_EmissionColor", gateGreen.color * 2);
        gateRed = Finish(opal, "Closed", new Color32(255,65,39,255), .25f);
        gateRed.SetColor("_EmissionColor", gateRed.color * 2);
        var floor = HallStone("Light grey limestone", 207, .32f, new Vector2(96,68));
        var flags = HallStone("Stair stone", 169, .24f, new Vector2(17,1));
        var ceiling = Finish(stone, "White ceiling panels", new Color32(240,241,240,255), .16f);
        ceiling.EnableKeyword("_EMISSION");
        ceiling.SetColor("_EmissionColor", new Color(.11f,.115f,.12f));
        var walls = HallStone("Light granite cladding", 198, .19f, new Vector2(29,10));
        var bands = Finish(iron, "Graphite banding", new Color32(38,43,48,255), .39f);
        foreach (Transform item in hall)
        {
            var p = item.localPosition;
            switch (item.name)
            {
                case "Canopy fluorescent":
                case "Linear ceiling fixture":
                case "Ceiling rib":
                case "Concourse column base":
                case "Column enamel trim":
                case "Floor slab joint":
                case "Blue guide band":
                case "Gate status":
                case "Barrier cap":
                case "Card reader":
                    item.GetComponent<Renderer>().enabled = false;
                    break;
                case "LONDON LINE sign":
                case "WAY OUT sign":
                case "MAIN EXIT sign":
                    item.gameObject.SetActive(false);
                    break;
                case "Tiled concourse column":
                    item.GetComponent<Renderer>().enabled = false;
                    Box(bands,p.x,2.23f,p.z,1.33f,4.46f,1.39f);

                    Box(brushed,p.x,1.6f,p.z,1.36f,.21f,1.42f);
                    Box(charcoal,p.x,.18f,p.z,1.42f,.36f,1.48f);
                    break;
                case "Concourse ceiling":
                    item.GetComponent<Renderer>().sharedMaterial = ceiling;
                    break;
                case "Concourse floor":
                    item.GetComponent<Renderer>().sharedMaterial = floor;
                    break;
                case "Exit stair":
                case "Exit stair nosing":
                case "Street stair retaining wall":
                case "Street stair trim":
                case "Exit canopy ceiling":
                case "Main door upper partition":
                    item.gameObject.SetActive(false);
                    break;
                case "Concourse side wall south":
                case "Concourse side wall north":
                case "Escalator shoulder wall":
                    item.GetComponent<Renderer>().sharedMaterial = walls;
                    break;
                case "Concourse lighting":
                    var light = item.GetComponent<Light>();
                    light.color = new Color32(255,250,244,255);
                    light.intensity = 3.3f;
                    light.range = 12;
                    item.localPosition = new Vector3(p.x,3.9f,p.z);
                    break;
                case "Stainless ticket barrier":
                    item.GetComponent<Renderer>().enabled = false;
                    TicketGate(p.x);
                    break;
                case "Rubber barrier flap":
                    item.GetComponent<Renderer>().enabled = false;
                    GateLeaves(p.x,item.localScale.x);
                    break;
                case "Lobby exit wall":
                    item.GetComponent<Renderer>().sharedMaterial = bands;
                    break;
            }
        }
        for (int i=0; i<110; i++)
        {
            float z = .1f+i*.2f;
            Box(ceiling,0,4.49f,z,60,.13f,.14f);
        }
        Box(bands,0,4.65f,11,60,.13f,22);
        for (int i=-6;i<=6;i++)
        for (int j=0;j<5;j++)
        {
            float x=i*4.5f, z=2.2f+j*4.4f;
            Disc(bands,x,4.27f,z,.32f,.36f);
            Disc(opal,x,4.08f,z,.26f,.055f);
        }
        foreach (int side in Sides)
        {
            Box(bands,side*29.66f,2.22f,10.9f,.15f,4.44f,21.8f);
            Box(brushed,side*29.56f,4.32f,10.9f,.15f,.17f,21.8f);
            for (int i=0;i<14;i++)
                Box(charcoal,side*29.57f,2.16f,.8f+i*1.6f,.04f,4.32f,.018f);
            Box(charcoal,side*29.57f,2.25f,10.9f,.04f,.025f,21.8f);
            Box(brushed,side*1.56f,3.84f,9.62f,.05f,1.25f,.05f);
        }
        Sign("PLATFORMS  1  &  2",0,3.31f,9.68f,3.74f,.43f);
        Sign("WAY OUT",0,3.31f,9.56f,3.74f,.43f,0,darkSteel);
        for (int i=0;i<3;i++)
        {
            float z=5.16f+i*1.27f;
            Box(brushed,28.69f,1.02f,z,.18f,1.98f,1.07f);
            Box(iron,28.56f,1.43f,z,.14f,.66f,.71f);
            Box(navy,28.54f,2.06f,z,.09f,.24f,1.05f);
            Box(opal,28.47f,1.43f,z,.05f,.45f,.54f);
            Box(charcoal,28.51f,.89f,z,.11f,.24f,.48f);
            Box(gold,28.45f,.91f,z+.14f,.035f,.12f,.12f);
        }
        RecessStreetFrontages(hall);
        StreetPortal(hall, flags, walls, bands, ceiling);
        Flush("Ticket hall");
        CoffeeShop(hall.Find("Platform Coffee kiosk"));
        AssistanceDesk(desk);
        EscalatorThreshold();
    }

    void TicketGate(float x)
    {
        bool open = Mathf.Abs(x) < 5;
        Box(brushed,x,.18f,10.25f,.36f,.36f,1.23f);
        Box(brushed,x,.65f,10.25f,.31f,.95f,1.09f);
        Box(clear,x,.75f,10.25f,.36f,.6f,.76f);
        Box(steel,x,.66f,10.25f,.32f,.62f,.77f);
        Box(charcoal,x,1.04f,10.25f,.38f,.08f,1.11f);
        foreach (int side in Sides)
        {
            float end = 10.25f + side*.48f;
            Disc(brushed,x,.53f,end,.34f,1.06f);
            Box(brushed,x,1.07f,end,.36f,.17f,.32f,side*18);
            Box(charcoal,x,1.12f,end,.29f,.08f,.24f,side*18);
            Disc(gold,x,1.18f,end,.19f,.05f);
            Disc(brass,x,1.16f,end,.23f,.05f);
            float panel = 10.25f + side*.675f;
            Box(charcoal,x,.86f,panel,.26f,.32f,.045f);
            Box(navy,x,.57f,panel,.21f,.13f,.05f);
            Box(brushed,x,.6f,panel+side*.03f,.14f,.02f,.01f);
            foreach (int k in Sides)
                Box(open ? gateGreen : gateRed,x+(open ? k*.04f : 0),.87f,panel+side*.026f,.033f,open ? .14f : .21f,.014f,roll:k*42);
            if (open)
                Box(gateGreen,x,.91f,panel+side*.03f,.035f,.12f,.014f);
        }
    }

    void GateLeaves(float x, float width)
    {
        foreach (int side in Sides)
        {
            float mid = x + side*width*.255f;
            float span = width*.45f;
            Box(charcoal,mid,.72f,10.3f,span,.59f,.09f);
            Box(charcoal,mid,.73f,10.3f,span*.5f,.94f,.09f);
            foreach (int end in Sides)
                Box(charcoal,mid,.73f+end*.45f,10.3f,span*.5f,.09f,span*.5f,pitch:90,round:true);
            Box(brushed,x+side*width*.46f,.74f,10.3f,.08f,.73f,.14f);
        }
    }

    void RecessStreetFrontages(Transform hall)
    {
        // Keep the street faces at z=39.2 and stop the rear walls at the
        // ticket hall boundary. The original nine-metre blocks crossed it.
        var street = hall.Find("Pelham Street, Thurloe Street and the Bullnose");
        foreach (Transform part in street.Find("Thurloe Square west houses"))
        {
            if (part.name != "Building mass" && part.name != "Parapet and cornice") continue;
            var position = part.localPosition;
            var size = part.localScale;
            float depth = 1.56f;
            position.z += (size.z-depth)/2;
            size.z = depth;
            part.localPosition = position;
            part.localScale = size;
        }
        foreach (string name in new[] { "Pelham station-side terraces", "Long Pelham Street frontage" })
        foreach (Transform part in street.Find(name))
        {
            if (part.name != "Building mass" && part.name != "Parapet and cornice") continue;
            if (Mathf.Abs(part.TransformPoint(Vector3.zero).x) > 33) continue;
            var size = part.localScale;
            var position = part.localPosition;
            float depth = part.name == "Building mass" ? 5.04f : 5.06f;
            position.z += (size.z-depth)/2;
            size.z = depth;
            part.localPosition = position;
            part.localScale = size;
        }
    }

    void StreetPortal(Transform hall, Material flags, Material walls, Material bands, Material ceiling)
    {
        const float start = 21.6f;
        const float run = 5.4f;
        const float rise = 1.62f;
        const float width = 10.8f;
        const int steps = 10;
        float tread = run/steps;
        float end = start+run;
        var stair = new GameObject("Main street stairs").transform;
        stair.SetParent(hall,false);
        void Solid(Material material, float x, float y, float z, float w, float h, float d)
        {
            Box(material,x,y,z,w,h,d);
            var collider = stair.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(x,y,z);
            collider.size = new Vector3(w,h,d);
        }
        for (int i=0;i<steps;i++)
        {
            float top = rise*(i+1)/steps;
            float z = start+(i+.5f)*tread;
            Solid(flags,0,top/2,z,width,top,tread+.003f);
            Box(charcoal,0,top+.006f,z-tread/2+.04f,width,.014f,.08f);
            Box(brushed,0,top-.033f,z-tread/2-.01f,width,.049f,.023f);
        }
        Solid(flags,0,rise-.2f,33.1f,width,.4f,12.2f);
        foreach (int side in Sides)
        {
            float x = side*5.52f;
            Solid(bands,x,2.59f,27.85f,.24f,5.18f,12.5f);
            Solid(walls,side*3.37f,3.06f,36.6f,.28f,2.88f,5.2f);
            Solid(walls,side*4.45f,1.32f,36.6f,2.12f,2.62f,5.2f);
            Box(brushed,x-side*.14f,2.06f,27.7f,.065f,.055f,12.17f);
            for (int i=0;i<8;i++)
                Box(charcoal,x-side*.14f,2.51f,start+i*1.6f,.06f,5.03f,.022f);
            Solid(bands,side*17.7f,2.32f,22.1f,24.25f,4.64f,.17f);
            Box(brushed,side*17.7f,4.49f,21.97f,24.25f,.23f,.14f);
            for (int i=0;i<12;i++)
                Box(charcoal,side*(6.1f+i*2),2.25f,21.99f,.025f,4.5f,.07f);
            for (int i=0;i<3;i++)
            {
                float px = side*(7.3f+i*2.05f);
                Box(charcoal,px,2.06f,21.94f,1.68f,2.18f,.12f);
                Box(tile,px,2.06f,21.84f,1.53f,2.04f,.09f);
                Box(navy,px,2.92f,21.77f,1.52f,.27f,.06f);
                for (int j=0;j<7;j++)
                    Box(j%3==0?navy:steel,px,1.27f+j*.22f,21.77f,1.22f,.025f,.05f);
            }
            Box(brushed,side*3.13f,2.51f,36.6f,.11f,.13f,5.22f);
            for (int i=0;i<3;i++)
                Box(opal,side*4.8f,4.69f,28.1f+i*1.87f,.16f,.08f,1.66f);
        }
        foreach (float x in new[]{-5.19f,-2.73f,2.73f,5.19f})
        {
            float slope = Mathf.Atan2(rise,run)*Mathf.Rad2Deg;
            float length = Mathf.Sqrt(run*run+rise*rise);
            foreach (float h in new[]{.65f,.99f})
                Box(charcoal,x,h+rise/2,start+run/2,.075f,.075f,length,-slope);
            for (int i=0;i<=5;i++)
            {
                float t=i/5f;
                Disc(brushed,x,.5f+rise*t,start+run*t,.075f,1);
                Disc(steel,x,.07f+rise*t,start+run*t,.145f,.15f);
            }
            Box(charcoal,x,1.01f,start-.46f,.075f,.075f,.93f);
            Box(charcoal,x,rise+.99f,end+.56f,.075f,.075f,1.12f);
            var rail = new GameObject("Stair rail").transform;
            rail.SetParent(stair,false);
            rail.SetLocalPositionAndRotation(new Vector3(x,.58f+rise/2,start+run/2),Quaternion.Euler(-slope,0,0));
            rail.gameObject.AddComponent<BoxCollider>().size = new Vector3(.1f,.96f,length);
        }
        Box(ceiling,0,4.84f,33.1f,10.86f,.23f,12.2f);
        for (int i=0;i<5;i++)
        {
            float z = 27.6f+i*1.37f;
            Box(brushed,0,4.68f,z,10.75f,.09f,.23f);
            Box(opal,0,4.62f,z,6.62f,.055f,.12f);
        }
        foreach(int side in Sides)
        {
            Box(brushed,side*5.28f,2.58f,30.5f,.08f,.08f,7f);
            Box(brushed,side*3.13f,2.59f,36.6f,.08f,.09f,5.23f);
            for (int k=0;k<4;k++)
            {
                float z=27.2f+k*2.05f;
                Box(brushed,side*5.28f,2.11f,z,.08f,.95f,.085f);
            }
        }
        Box(ceiling,0,5.62f,22.1f,10.96f,2.8f,.35f);
        Box(brushed,0,4.33f,21.87f,11.06f,.22f,.41f);
        Sign("WAY OUT", -3.26f,3.7f,21.58f,2.47f,.5f,0,darkSteel);
        var directions = Sign("PELHAM STREET   /   BUSES",.83f,3.7f,21.58f,5.68f,.5f,0,ceiling);
        directions.color = new Color32(22,33,49,255);
        foreach (float x in new[]{-3.9f,3.3f})
            Box(steel,x,4.02f,21.58f,.04f,.34f,.05f);
        for(int i=0;i<4;i++)
            Box(opal,0,4.69f,34.75f+i*1.12f,4.8f,.055f,.13f);
        Spill(0,3.75f,25.96f,8);
        Spill(0,3.74f,30.6f,7);
    }

    void CoffeeShop(Transform shop)
    {
        area = shop;
        shop.localPosition = new Vector3(-23,0,29.4f);
        shop.Find("PLATFORM COFFEE sign").gameObject.SetActive(false);
        shop.Find("Coffee shop fascia").GetComponent<Renderer>().sharedMaterial = charcoal;
        shop.Find("Coffee service counter").GetComponent<Renderer>().sharedMaterial = brushed;
        shop.Find("Coffee kiosk rear wall").GetComponent<Renderer>().sharedMaterial = tile;
        var fascia = Finish(steel,"Cafe fascia",new Color32(57,62,69,255),.42f);
        Sign("PLATFORM COFFEE",0,2.76f,-1.23f,7.98f,.52f,0,fascia);
        Box(brass,0,3.04f,-1.2f,8.14f,.05f,.2f);
        Box(steel,0,2.46f,-1.19f,8.14f,.07f,.16f);
        Box(clear,0,1.79f,-1.16f,7.74f,1.3f,.04f);
        for (int i=-5; i<=5; i++)
            Box(steel,i*.76f,1.77f,-1.2f,.066f,1.38f,.08f);
        Box(steel,0,2.12f,-1.2f,7.78f,.06f,.06f);
        Box(opal,0,2.39f,-.65f,7.39f,.05f,.08f);
        for (int i=0; i<3; i++)
        {
            float y = 1.1f+i*.43f;
            Box(timber,0,y,1.59f,6.87f,.08f,.61f);
            for (int k=-7; k<=7; k++)
                Box(k%3==0 ? brass : tile,k*.42f,y+.15f,1.53f,.23f,.22f,.23f);
        }
        for (int i=-1; i<=1; i++) Spill(i*2.65f,2.08f,.26f,4.5f);
        Flush("Coffee shop");
    }

    void AssistanceDesk(Transform desk)
    {
        area = desk;
        desk.localPosition = new Vector3(20.4f,0,17.5f);
        foreach (var pane in desk.GetComponentsInChildren<Renderer>())
            if (pane.name=="Glass infill") pane.sharedMaterial = clear;
        foreach (Transform part in desk)
            if (part.name=="HELP DESK sign" || part.name=="Central support column" || part.name.StartsWith("Circular coffer"))
                part.gameObject.SetActive(false);
        foreach (int side in Sides)
        {
            Sign("ASSISTANCE",0,2.73f,side*1.98f,2.64f,.39f,side==1?180:0);
        }
        Disc(brushed,0,.43f,0,3.72f,.15f);
        Disc(navy,0,.81f,0,3.59f,.71f);
        Disc(brushed,0,1.17f,0,3.76f,.09f);
        Disc(opal,0,2.51f,0,3.64f,.065f);
        Box(iron,0,1.54f,.65f,.82f,.52f,.12f);
        Box(steel,0,1.27f,.65f,.11f,.24f,.11f);
        Spill(0,2.24f,0,4.3f);
        Flush("Assistance");
    }

    void EscalatorThreshold()
    {
        area = transform.Find("Three escalators — last area in this preview");
        // Close the view over the low access soffit where it meets the sloping vault.
        Box(tile, 0, 5.05f, 2.88f, 27.84f, 2.20f, .22f);
        var landing = HallStone("Upper landing stone", 207, .32f, new Vector2(44,5));
        area.Find("Upper landing").GetComponent<Renderer>().sharedMaterial = landing;
        Box(tile,0,11.98f,18.94f,27.65f,3.08f,.18f);
        Box(brushed,0,10.76f,18.8f,27.65f,.3f,.22f);
        Sign("LONDON LINE UNDERGROUND STATION",0,10.02f,18.87f,13.25f,.86f,0);
        Sign("PLATFORMS  1  &  2",0,10.02f,18.99f,13.25f,.86f,180);
        Box(brushed,0,10.51f,18.88f,13.39f,.1f,.21f);
        Box(brushed,0,9.57f,18.88f,13.39f,.08f,.21f);
        foreach (int side in Sides)
        {
            Box(brushed,side*5.8f,10.45f,18.88f,.07f,.38f,.07f);
            Box(opal,side*4.5f,10.37f,17.58f,.15f,.08f,2.01f);
        }
        // Cap the vault above the shaft and overlap both landing ceilings.
        Box(tile,0,11.84f,16.51f,27.84f,2.5f,.26f);
        Box(tile,0,12.11f,17.8f,27.84f,2.86f,2.6f);
        Box(tile,0,7.82f,9.61f,27.83f,.24f,15.76f,-25.48f);
        foreach (int side in Sides)
            Box(tile,side*13.78f,7.56f,9.55f,.24f,2.85f,16.1f,-25.48f);
        Flush("Escalator threshold");
    }
}
