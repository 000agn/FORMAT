using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// London Line uses the street transform for lanes and station-local coordinates below the platform.
internal sealed class StationDefence
{
    const float CaptureSeconds = 9, HackSeconds = 14;
    static readonly string[] Names = {"A  Entrance","B  Ticket hall","C  Platform"};
    readonly Transform street;
    readonly GameObject shutter;
    readonly GameObject[] zones = new GameObject[3];
    readonly Material signal, purple, armour;
    readonly Vector3[] holds = { new(0,0,3), new(0,-1.62f,-22), new(0,-8.1f,-72) };
    readonly List<Upload> drones = new();
    readonly Vector3[] flight;
    readonly GruntController[] defenders;
    float hack, captured, empty, nextDrone;
    bool locked;
    internal int Stage { get; private set; }
    internal bool Lost { get; private set; }
    internal bool Sweeping => drones.Count > 0;
    internal string Status { get; private set; }
    internal bool Holding(Vector3 world) => Stage < 3 && Contains(world);

    bool Contains(Vector3 world)
    {
        Vector3 d = street.InverseTransformPoint(world) - holds[Stage];
        return Mathf.Abs(d.y) < 3 && Mathf.Abs(d.x) <= 4 && Mathf.Abs(d.z) <= 3;
    }

    internal StationDefence(Transform street, System.Action<Object> own)
    {
        this.street = street;
        defenders = Object.FindObjectsByType<GruntController>(FindObjectsSortMode.None);
        Material Surface(Color tint, bool unlit)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/" + (unlit ? "Unlit" : "Lit")));
            mat.color = tint;
            own(mat);
            return mat;
        }
        armour = Surface(new Color(.12f,.17f,.2f),false);
        purple = Surface(Color.magenta,true);
        signal = Surface(Color.cyan,true);
        shutter = Piece(street,"A • security shutter",new(0,1.38f,.62f),new(6.78f,2.76f,.21f),armour,true);
        for (int i=0;i<10;i++)
            Piece(shutter.transform,"Slat",new(0,i*.095f-.43f,0),new(.999f,.016f,1.18f),i==4 ? signal : armour);
        shutter.SetActive(false);
        for (int i=0;i<3;i++)
        {
            var zone = zones[i] = new GameObject("Hold " + "ABC"[i]);
            zone.transform.SetParent(street,false);
            zone.transform.localPosition = holds[i];
            foreach (int side in new[]{-1,1})
            {
                Piece(zone.transform,"Zone",new(4*side,.036f,0),new(.07f,.018f,6),signal);
                Piece(zone.transform,"Zone",new(0,.036f,3*side),new(8,.018f,.07f),signal);
            }
            zone.SetActive(i==0);
        }
        var foliage = Surface(new Color(.14f,.29f,.09f),false);
        foreach (int side in new[]{-1,1})
        {
            Piece(street,"Shrubs",new(5.8f*side,1.2f,7),new(2.5f,.25f,1f),foliage);
            Piece(street,"Forecourt planter",new(5.8f*side,.53f,7),new(2.65f,1.06f,1.15f),armour,true);
            Piece(street,"Planter rim",new(5.8f*side,1.05f,7),new(2.72f,.09f,1.23f),armour);
        }
        var station = street.parent.parent;
        Vector3 Node(float x,float y,float z) => station.TransformPoint(x,y,z);
        flight = new[] { Node(0,2.25f,57), Node(0,2.25f,24), Node(-9.3f,2.25f,24),
            Node(-9.3f,2.25f,16.75f), Node(0,2.25f,16.75f), Node(0,1.35f,10.5f), Node(0,1.35f,2.3f) };
    }

    static GameObject Piece(Transform parent,string name,Vector3 point,Vector3 size,Material material,bool solid=false)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent,false);
        part.transform.localPosition = point;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
        part.GetComponent<Collider>().enabled = solid;
        return part;
    }

    internal bool TryLock()
    {
        if (Stage != 0 || locked || Physics.CheckBox(street.TransformPoint(0,1.35f,.62f),
            new Vector3(3.34f,1.31f,.16f),street.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            return false;
        locked = true;
        shutter.SetActive(true);
        CombatAudio.Play(CombatAudio.Cue.Alert);
        return true;
    }

    internal void Step(bool occupied, bool finalClear, GruntController player, float dt)
    {
        if (Stage == 3)
        {
            AdvanceUploads(finalClear,dt);
            return;
        }
        bool contested = false;
        foreach (var defender in defenders)
            if (defender && defender.isActiveAndEnabled && defender.Health > 0 && Contains(defender.transform.position))
                contested = true;
        Vector3 p = street.InverseTransformPoint(player.transform.position);
        bool near = Stage == 0 && Mathf.Abs(p.x)<5.7f && Mathf.Abs(p.z)<5 && Mathf.Abs(p.y)<2;
        if (near && player.HasGameplayControl && Keyboard.current?.lKey.wasPressedThisFrame == true)
            TryLock();
        if (occupied)
        {
            empty = 0;
            if (!contested)
            {
                if (locked) hack += dt;
                else captured += dt;
            }
        }
        else if ((empty += dt) > 5)
        {
            captured = Mathf.Max(0,captured-dt*.5f);
            hack = Mathf.Max(0,hack-dt*.5f);
        }
        if (hack >= HackSeconds)
        {
            locked = false;
            shutter.SetActive(false);
            captured = CaptureSeconds;
            CombatAudio.Play(CombatAudio.Cue.Boom);
        }
        if (captured >= CaptureSeconds)
        {
            zones[Stage++].SetActive(false);
            captured = empty = hack = 0;
            CombatAudio.Play(CombatAudio.Cue.Alert);
            if (Stage == 3) { AdvanceUploads(finalClear,dt); return; }
            zones[Stage].SetActive(true);
        }
        signal.color = occupied ? new Color(1,.23f,.05f) : new Color(.15f,.8f,.95f);
        if (locked)
        {
            int seconds = Mathf.CeilToInt(HackSeconds - hack);
            Status = !occupied ? "Point A   ·   Lockdown active" :
                contested ? $"Point A   ·   Hack paused   ·   {seconds}s left" :
                $"Point A   ·   Robots hacking   ·   {seconds}s left";
            return;
        }
        float fraction = captured / CaptureSeconds;
        string action = occupied && contested ? "CONTESTED" : "Capture";
        Status = $"{Names[Stage]}   ·   {action} {fraction:P0}";
        if (near && Stage == 0) Status += Mathf.Abs(p.z-.62f)<.8f ? "   ·   Clear doorway" : "   ·   [L] Lock Down Entrance";
    }

    sealed class Upload
    {
        internal StationRobot robot;
        internal int node;
        internal float seconds;
    }

    void AdvanceUploads(bool finalClear,float dt)
    {
        purple.color = Color.Lerp(new Color(.33f,.03f,.74f),new Color(1,.32f,1),Mathf.PingPong(Time.time*3,1));
        if (!finalClear && (nextDrone -= dt)<=0)
        {
            nextDrone = 12;
            var body = new GameObject("Uplink Drone");
            body.transform.SetParent(street,false);
            body.transform.position = flight[0];
            Piece(body.transform,"Upload core",Vector3.zero,new(.46f,.32f,.48f),purple);
            foreach (int side in new[]{-1,1})
            {
                Piece(body.transform,"Engine",new(side*.32f,0,0),new(.19f,.23f,.69f),armour);
                Piece(body.transform,"Beacon",new(side*.32f,0,.34f),new(.17f,.2f,.06f),purple);
            }
            var robot = body.AddComponent<StationRobot>();
            robot.ConfigureUpload();
            drones.Add(new Upload{robot=robot,node=1});
            CombatAudio.Play(CombatAudio.Cue.Alert);
        }
        float longest = 0;
        for (int i=drones.Count-1;i>=0;i--)
        {
            var drone = drones[i];
            if (!drone.robot || drone.robot.Destroyed) { drones.RemoveAt(i); continue; }
            if (drone.node < flight.Length)
            {
                var t = drone.robot.transform;
                t.position = Vector3.MoveTowards(t.position,flight[drone.node],dt*8);
                if (t.position == flight[drone.node]) drone.node++;
            }
            else longest = Mathf.Max(longest, drone.seconds += dt);
        }
        Lost = longest >= 10;
        Status = Lost ? "UPLOAD COMPLETE" : longest > 0 ? $"VAULT UPLOAD   {longest/10:P0}   ·   Destroy uplink" :
            finalClear ? Sweeping ? "FINAL SWEEP   ·   Destroy uplinks" : "Vault secure" : "OVERRUN   ·   Defend the vault";
    }
}
