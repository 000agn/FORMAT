using UnityEngine;

public sealed partial class LondonLineArt
{
    Material stucco, moulding, sash, slate, balcony;

    void CromwellPlace(Transform street)
    {
        stucco = Finish(stone,"Ivory stucco",new Color32(241,233,214,255),.21f);
        moulding = Finish(stone,"Chalk mouldings",new Color32(255,251,239,255),.24f);
        foreach (var finish in new[]{stucco,moulding})
        {
            finish.EnableKeyword("_EMISSION");
            finish.SetColor("_EmissionColor",new Color(.205f,.19f,.17f));
        }
        sash = Finish(glass,"Sash glazing",new Color32(107,133,150,255),.55f);
        slate = Finish(steel,"Mansard slate",new Color32(65,68,76,255),.3f);
        balcony = Finish(iron,"Balcony iron",new Color32(46,49,50,255),.42f);
        foreach (int side in Sides)
        {
            string name = side < 0 ? "Pelham houses east of the crossing" : "Pelham houses west of the crossing";
            var row = street.Find(name);
            foreach (Transform part in row)
            {
                if (Mathf.Abs(part.position.x)>22.95f) continue;
                if (part.name=="Building mass")
                {
                    // Keep the full-depth wall behind the new street façade.
                    part.GetComponent<Renderer>().sharedMaterial = stucco;
                    var size = part.localScale;
                    size.y = 15.1f;
                    if (Mathf.Abs(part.position.x)<10)
                    {
                        size.z -= side<0 ? 5.1f : 2.1f;
                        part.localPosition += Vector3.back*(side<0 ? 2.55f : 1.05f);
                    }
                    part.localScale = size;
                    var center = part.localPosition;
                    center.y = size.y/2;
                    part.localPosition = center;
                }
                else part.gameObject.SetActive(false);
            }
            var returnRow = street.Find(side < 0 ? "Approach west building returns" : "Approach east building returns");
            foreach (Transform part in returnRow)
            {
                if (part.name == "Building mass")
                    part.GetComponent<Renderer>().sharedMaterial = stucco;
                if (part.position.z < street.position.z+53.1f && part.name!="Building mass")
                    part.gameObject.SetActive(false);
            }
            area = street;
            float radius = side<0 ? 5.15f : 2.1f;
            float edge = side<0 ? 22.39f : 22.9f;
            float corner = 7+radius;
            float front = 27.72f;
            float length = edge-corner;
            for (int i=0;i<4;i++)
                FacadeBay(side*(corner+length*(i+.5f)/4),front,length/4,180,side<0,i);
            int segments = side<0 ? 5 : 2;
            float step = Mathf.PI/(2*segments);
            for (int i=0;i<segments;i++)
            {
                float a = (i+.5f)*step;
                float x = side*(corner-radius*Mathf.Sin(a));
                float z = front+radius*(1-Mathf.Cos(a));
                FacadeBay(x,z,2*radius*Mathf.Tan(step/2),180+side*a*Mathf.Rad2Deg,side<0,i);
            }
            float run = 38-front-radius;
            for (int i=0;i<3;i++)
                FacadeBay(side*7,front+radius+(i+.5f)*run/3,run/3,-side*90,side<0,i);
            Flush("Cromwell Place corner");
            for (int i=0;i<5;i++)
                FacadeBay(side*11.79f,39.5f+i*3f,3f,-side*90,side<0,i,true);
            if (side>0) BankEntrance();
            else HarringtonEntrance();
            Flush("Cromwell Place terrace");
        }
        area = street;
        street.Find("STATION APPROACH sign").gameObject.SetActive(false);
        Junction();
        HarringtonStreet();
        Flush("Cromwell Place junction");
        var flankers = new StreetRobotModels(cube, asset => Own(asset));
        PlaceGroundRobot(new BattleDroidDisplay(cube, asset => Own(asset)).Build(), street, 7.1f, 75f, 192f);
        PlaceGroundRobot(flankers.BuildDogBot(), street, -7.1f, 75f, 168f);
        PlaceGroundRobot(flankers.BuildLightBattleDroid(), street, -9.15f, 75f, 165f);
        RobotComparisonDisplay.Place(street, asset => Own(asset));
        Debug.Log("Cromwell Place lineup spawned: five new drones, original Hound, Skirmisher and assault droid.");
    }

    static void PlaceGroundRobot(GameObject droid, Transform street, float x, float z, float yaw)
    {
        droid.transform.SetParent(street, false);
        droid.transform.SetLocalPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0));
        float footHeight = float.PositiveInfinity;
        foreach (var piece in droid.GetComponentsInChildren<MeshRenderer>())
            footHeight = Mathf.Min(footHeight, piece.bounds.min.y);
        droid.transform.position += Vector3.up * (street.TransformPoint(new Vector3(0, -.11f, 0)).y - footHeight);
    }

    void FacadeBay(float x, float z, float width, float yaw, bool curved, int index, bool extension = false)
    {
        var origin = new Vector3(x,0,z);
        var rotation = Quaternion.Euler(0,yaw,0);
        void Panel(Material material, float u, float y, float depth, float w, float h, float thickness,
            float pitch=0, float roll=0)
        {
            Vector3 p = origin+rotation*new Vector3(u,y,depth);
            Box(material,p.x,p.y,p.z,w,h,thickness,pitch,yaw,roll);
        }
        var wall = curved ? stucco : moulding;
        if (extension && curved)
        {
            wall = Own(new Material(brickwork));
            wall.color = index < 2 ? new Color32(210,173,113,255) : new Color32(178,92,64,255);
            wall.SetTextureScale("_BaseMap",new Vector2(.8f,5.9f));
        }
        Panel(wall,0,7.7f,-.12f,width+.065f,15.4f,.36f);
        if (curved) Panel(slate,0,16.21f,-.48f,width+.11f,1.86f,1.23f,-19);
        Panel(moulding,0,15.22f,.08f,width+.09f,.28f,.57f);
        Panel(wall,0,14.91f,.11f,width+.1f,.19f,.41f);
        Panel(moulding,0,11.52f,.07f,width+.06f,.24f,.47f);
        Panel(moulding,0,8.87f,.07f,width+.06f,.17f,.35f);
        Panel(moulding,0,4.22f,.21f,width+.08f,.34f,.94f);
        Panel(wall,0,3.97f,.15f,width+.08f,.21f,.64f);
        Panel(moulding,0,.33f,.14f,width+.09f,.66f,.4f);
        Panel(sash,0,2.07f,.12f,width-.55f,2.85f,.1f);
        var fascia = index%2==0 ? timber : darkSteel;
        Panel(fascia,0,3.38f,.2f,width-.46f,.53f,.17f);
        if (width > 2.3f || (curved && width>1.5f))
        {
            var face = origin + rotation*new Vector3(0,3.38f,.31f);
            string title = extension ? (index == 0 ? "POST" : index == 1 ? "CAFE" : index == 2 ? "FLOWERS" : index == 3 ? "GALLERY" : "DELI") : curved ? (index==0 ? "BAKERY" : index==1 ? "CAFE" : index==2 ? "BOOKS" : "FLORIST")
                : (index==0 ? "BANK" : index==1 ? "GALLERY" : index==2 ? "NEWS" : "OPTICIANS");
            Sign(title,face.x,face.y,face.z,width-.5f,.43f,yaw+180,fascia);
            Panel(iron,0,1.04f,.2f,width-.57f,.14f,.11f);
            if (curved && index%2==0)
            {
                Panel(enamel,0,2.99f,.81f,width-.38f,.09f,1.11f,17);
                Panel(enamel,0,2.75f,1.33f,width-.38f,.19f,.07f);
            }
        }
        foreach (int side in Sides)
        {
            Panel(moulding,side*(width/2-.12f),2.03f,.28f,.24f,3.82f,.38f);
            Panel(moulding,side*(width/2-.12f),3.77f,.28f,.36f,.19f,.46f);
            Panel(moulding,side*(width/2-.12f),.56f,.28f,.32f,.26f,.44f);
            Panel(steel,side*width*.22f,1.85f,.21f,.075f,2.25f,.09f);
        }
        Panel(brushed,0,2.64f,.22f,width-.48f,.085f,.08f);
        Panel(moulding,0,4.94f,.55f,width+.055f,.09f,.11f);
        if (curved) Panel(moulding,0,4.42f,.54f,width+.07f,.12f,.21f);
        Panel(moulding,0,4.48f,.55f,width+.055f,.09f,.11f);
        int divisions = Mathf.CeilToInt(width/.24f);
        for (int i=0;i<divisions;i++)
        {
            float offset = width*((i+.5f)/divisions-.5f);
            Panel(curved?moulding:balcony,offset,4.7f,.55f,.055f,.47f,.07f);
            if (!curved) Panel(balcony,offset,15.62f,.12f,.045f,.61f,.054f);
        }
        for (int level=0;level<4;level++)
        {
            float y = 5.98f+level*2.54f;
            float w = Mathf.Min(1.55f,width*.57f);
            float h = level==0?2.13f:1.76f;
            Panel(stucco,0,y,.09f,w+.31f,h+.24f,.23f);
            Panel(sash,0,y,.22f,w,h,.08f);
            Panel(moulding,0,y,.29f,.064f,h,.065f);
            Panel(moulding,0,y+.11f,.29f,w,.073f,.067f);
            foreach (int side in Sides)
                Panel(moulding,side*w*.5f,y,.25f,.125f,h+.1f,.15f);
            Panel(moulding,0,y-h*.5f-.08f,.27f,w+.43f,.14f,.35f);
            Panel(moulding,0,y+h*.5f+.12f,.21f,w+.33f,.15f,.28f);
            if (level==0 && curved)
            {
                for (int i=0;i<9;i++)
                {
                    float a = (i+.5f)*Mathf.PI/9;
                    Panel(moulding,w*.65f*Mathf.Cos(a),y+1.2f+.33f*Mathf.Sin(a),.26f,
                        w*.25f,.12f,.23f,0,Mathf.Atan2(.33f*Mathf.Cos(a),-w*.65f*Mathf.Sin(a))*Mathf.Rad2Deg);
                }
            }
            else if (level==0)
                foreach (int side in Sides)
                    Panel(moulding,side*w*.28f,y+1.35f,.26f,w*.67f,.13f,.23f,0,-side*18);
        }
        if (!curved)
        {
            Panel(balcony,0,15.9f,.12f,width+.07f,.068f,.08f);
            Panel(moulding,0,15.31f,.04f,width+.09f,.18f,.53f);
            if (index%2==0)
            {
                Panel(stucco,width*.44f,16.06f,-.66f,.51f,1.67f,1.18f);
                Panel(moulding,width*.44f,16.91f,-.66f,.61f,.13f,1.29f);
            }
            return;
        }
        Panel(moulding,0,16.19f,.2f,1.28f,1.48f,.65f);
        Panel(sash,0,16.13f,.56f,.95f,1.14f,.12f);
        Panel(moulding,0,16.13f,.64f,.075f,1.15f,.05f);
        Panel(moulding,0,16.25f,.64f,.95f,.067f,.05f);
        for (int i=0;i<10;i++)
        {
            float a = (i+.5f)*Mathf.PI/10;
            Panel(moulding,.68f*Mathf.Cos(a),16.74f+.36f*Mathf.Sin(a),.56f,.24f,.13f,.21f,0,
                Mathf.Atan2(.36f*Mathf.Cos(a),-.68f*Mathf.Sin(a))*Mathf.Rad2Deg);
        }
    }

    void BankEntrance()
    {
        // A projecting portico on the white corner, facing the crossing.
        float x = 9.85f;
        float z = 26.88f;
        for (int i=0;i<4;i++)
        {
            float top = .14f*(i+1);
            float depth = 2.13f-.34f*i;
            Box(stucco,x,top/2,27.62f-depth/2,3.85f-.25f*i,top,depth);
            Box(brass,x,top,27.62f-depth,3.85f-.25f*i,.035f,.055f);
        }
        Box(moulding,x,4.15f,z,3.9f,.32f,1.9f);
        Box(stucco,x,4.42f,z,3.93f,.24f,1.94f);
        Box(timber,x,1.94f,27.53f,1.78f,2.83f,.23f);
        Box(sash,x,2.35f,27.38f,1.47f,1.71f,.09f);
        Box(timber,x,1.94f,27.31f,.13f,2.83f,.09f);
        foreach (int side in Sides)
        {
            float px = x+side*1.51f;
            Disc(moulding,px,1.98f,26.24f,.37f,3.96f);
            Box(balcony,px,1.02f,26.62f,.055f,.07f,1.88f,-16);
            Disc(moulding,px,.2f,26.24f,.54f,.4f);
            Disc(moulding,px,3.86f,26.24f,.56f,.23f);
        }
        for (int i=-9;i<=9;i++)
        {
            float a=i*Mathf.PI/18;
            float px=x+1.92f*Mathf.Sin(a);
            float pz=26.85f-.91f*Mathf.Cos(a);
            Disc(moulding,px,4.76f,pz,.095f,.53f);
            Box(moulding,px,5.05f,pz,.35f,.13f,.19f,yaw:a*Mathf.Rad2Deg);
        }
    }

    void HarringtonEntrance()
    {
        const float x = -7.02f, z = 35.12f;
        Box(timber,x+.15f,1.95f,z,.23f,3.38f,1.86f);
        Box(glass,x+.29f,2.13f,z,.11f,2.48f,1.52f);
        Box(moulding,x+.62f,3.89f,z,1.43f,.29f,3.05f);
        for (int i=0;i<3;i++)
        {
            float top=.13f*(i+1);
            float width=1.56f-i*.37f;
            Box(stucco,x+width/2,top/2,z,width,top,2.93f);
        }
        foreach(int side in Sides)
        {
            Disc(timber,x+1.1f,1.9f,z+side*1.26f,.31f,3.8f);
            Disc(moulding,x+1.1f,.31f,z+side*1.26f,.48f,.62f);
            Disc(moulding,x+1.1f,3.6f,z+side*1.26f,.49f,.23f);
        }
    }

    void HarringtonStreet()
    {
        for (int i=0;i<5;i++)
        {
            float z=40.1f+i*1.6f;
            foreach (int side in Sides)
                Disc(brushed,-7.91f,.42f,z+side*.46f,.055f,.84f);
            Box(brushed,-7.91f,.84f,z,.055f,.058f,1.01f);
            if (i%2==0)
            {
                var cycle = new GameObject("Harrington bicycle").transform;
                cycle.SetParent(area,false);
                cycle.SetLocalPositionAndRotation(new Vector3(-8.04f,0,z),Quaternion.Euler(0,90,0));
                area=cycle;
                Bicycle(0,0);
                Flush("Harrington cycle");
                area=cycle.parent;
            }
        }
        for(int i=0;i<6;i++)
        {
            float x=-16.5f-1.35f*i;
            Disc(brushed,x,.48f,23.66f,.08f,.96f);
            if(i%2==0) Bicycle(x,24.1f);
        }
        for(int i=0;i<3;i++)
        {
            float x=15.6f+i*1.8f;
            Box(balcony,x,.65f,25.72f,1.77f,.06f,.07f);
            for(int j=-4;j<=4;j++) Disc(balcony,x+j*.2f,.37f,25.72f,.036f,.74f);
        }
        foreach (int side in Sides)
        {
            for (int i=0;i<12;i++)
            {
                float z=29.6f+i*2;
                Box(gold,side*6.82f,-.105f,z,.058f,.014f,1.98f);
                Box(gold,side*6.68f,-.105f,z,.058f,.014f,1.98f);
            }
            Box(iron,side*9.4f,.56f,48.7f,.58f,1.12f,.61f);
            Box(brass,side*9.4f,.77f,48.36f,.37f,.084f,.065f);
        }
        Car(-13,20.2f);
        Car(24,15.5f);
    }

    void Junction()
    {
        foreach (Transform item in area)
        {
            if (item.name == "Pelham zebra crossing") item.GetComponent<Renderer>().enabled = false;
            if (item.name == "Forecourt lane dash" && item.localPosition.z<35)
                item.GetComponent<Renderer>().enabled = false;
        }
        for (int i=0;i<17;i++)
        {
            float z=12.49f+i*.56f;
            foreach (int side in Sides)
                Box(moulding,side*2.13f,-.106f,z,.15f,.014f,.16f);
        }
        foreach (int side in Sides)
        {
            float x=side*4.4f;
            Box(stone,x,-.088f,21.3f,3.76f,.095f,1.58f);
            Box(moulding,x,-.037f,21.3f,3.5f,.04f,1.32f);
            var refuge = new GameObject("Crossing island").transform;
            refuge.SetParent(area,false);
            refuge.localPosition = new Vector3(x,-.088f,21.3f);
            var curb = refuge.gameObject.AddComponent<BoxCollider>();
            curb.size = new Vector3(3.76f,.095f,1.58f);
            var signalPost = refuge.gameObject.AddComponent<CapsuleCollider>();
            signalPost.center = Vector3.up*1.69f;
            signalPost.radius = .11f;
            signalPost.height = 3.38f;
            Disc(darkSteel,x,1.67f,21.3f,.12f,3.4f);
            Box(iron,x,2.85f,21.07f,.35f,1.01f,.36f);
            for (int i=0;i<3;i++)
            {
                float y=3.17f-i*.32f;
                Box(i==0?gateRed:charcoal,x,y,20.87f,.2f,.04f,.2f,pitch:90,round:true);
                Box(charcoal,x,y+.12f,20.8f,.28f,.06f,.23f);
            }
            Box(brass,x,1.12f,21.19f,.2f,.31f,.16f);
            foreach (float offset in new[]{-1.32f,1.32f})
                Disc(brushed,x+offset,.48f,21.3f,.11f,.96f);
            for (int i=0;i<6;i++)
                Box(moulding,side*3.7f,-.108f,25.5f+i*3.3f,.1f,.014f,1.46f);
            for (int i=0;i<2;i++)
            {
                float lampX=side*9.2f;
                float lampZ=25.5f+i*13.8f;
                Disc(steel,lampX,3.23f,lampZ,.12f,6.46f);
                Box(steel,lampX,6.37f,lampZ,2.54f,.08f,.07f);
                foreach (int k in Sides)
                {
                    Disc(steel,lampX+k*1.25f,6.34f,lampZ,.64f,.11f);
                    Disc(opal,lampX+k*1.25f,6.27f,lampZ,.43f,.055f);
                }
            }
        }
        foreach (float x in new[]{7.6f,13.5f})
            Box(moulding,x,-.105f,17.5f,.1f,.016f,7.7f);
        Box(moulding,10.55f,-.104f,21.4f,5.99f,.016f,.1f);
        foreach (int side in Sides)
        {
            float x=10.55f+side*.75f;
            for (int i=0;i<24;i++)
            {
                float a = i*Mathf.PI/12;
                Box(moulding,x+.49f*Mathf.Cos(a),-.102f,17.4f+.49f*Mathf.Sin(a),
                    .14f,.018f,.06f,yaw:-a*Mathf.Rad2Deg);
            }
            Box(moulding,10.55f+side*.37f,-.101f,17.75f,.99f,.021f,.065f,yaw:-side*42);
        }
        Box(moulding,10.55f,-.101f,18.06f,.92f,.018f,.07f);
        Box(moulding,10.28f,-.101f,17.48f,.27f,.018f,1.17f,yaw:-22);
        DeliveryVan(4.9f,36.4f);
        DeliveryVan(-4.9f,45.5f);
    }

    void DeliveryVan(float x, float z)
    {
        var van = new GameObject("Delivery van");
        van.transform.SetParent(area,false);
        van.transform.localPosition = new Vector3(x,-.12f,z);
        var body = van.AddComponent<BoxCollider>();
        body.center = Vector3.up*1.1f;
        body.size = new Vector3(2.06f,2.2f,4.72f);
        Box(moulding,x,1.25f,z+.49f,2.04f,2.08f,3.63f);
        Box(moulding,x,.81f,z-1.81f,2.03f,1.1f,1.17f);
        Box(sash,x,1.65f,z-1.53f,1.92f,.71f,.11f,-14);
        Box(iron,x,.41f,z-2.42f,2.1f,.2f,.12f);
        Box(iron,x,.84f,z-2.4f,1.04f,.34f,.08f);
        foreach (int side in Sides)
        {
            Box(opal,x+side*.77f,.87f,z-2.42f,.34f,.22f,.06f);
            Box(sash,x+side*1.04f,1.61f,z-1.02f,.06f,.62f,1.03f);
            Box(iron,x+side*1.12f,1.53f,z-1.44f,.19f,.22f,.19f);
            Box(steel,x+side*1.02f,.53f,z,.04f,.13f,4.51f);
            foreach (int end in Sides)
            {
                Box(charcoal,x+side*.93f,.38f,z+end*1.46f,.73f,.25f,.73f,roll:90,round:true);
                Box(brushed,x+side*1.06f,.38f,z+end*1.46f,.44f,.06f,.44f,roll:90,round:true);
            }
        }
    }
}
