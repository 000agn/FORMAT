using System.Collections.Generic;
using UnityEngine;

// Squads follow the street approaches, then pursue the player through the station.
internal sealed class LondonLineWaves : MonoBehaviour
{
    enum Unit { Hound, Skirmisher, Assault, Spore, Lens, Sentinel, Vesper, Mite }
    enum Approach { Cromwell, West, Thurloe }

    readonly struct Squad
    {
        internal readonly Approach approach;
        internal readonly Unit[] units;

        internal Squad(Approach approach, params Unit[] units)
        {
            this.approach = approach;
            this.units = units;
        }
    }

    static readonly Squad[][] Waves =
    {
        new[] {
            new Squad(Approach.Thurloe, Unit.Hound, Unit.Hound, Unit.Skirmisher, Unit.Skirmisher)
        },
        new[] {
            new Squad(Approach.Cromwell, Unit.Skirmisher, Unit.Skirmisher, Unit.Assault, Unit.Assault),
            new Squad(Approach.Thurloe, Unit.Hound, Unit.Hound)
        },
        new[] {
            new Squad(Approach.Cromwell, Unit.Hound, Unit.Skirmisher, Unit.Assault, Unit.Lens),
            new Squad(Approach.West, Unit.Hound, Unit.Hound, Unit.Skirmisher, Unit.Spore)
        },
        new[] {
            new Squad(Approach.Cromwell, Unit.Assault, Unit.Assault, Unit.Sentinel, Unit.Vesper),
            new Squad(Approach.West, Unit.Hound, Unit.Skirmisher, Unit.Skirmisher, Unit.Mite),
            new Squad(Approach.Thurloe, Unit.Hound, Unit.Skirmisher)
        },
        new[] {
            new Squad(Approach.Cromwell, Unit.Assault, Unit.Assault, Unit.Sentinel, Unit.Lens),
            new Squad(Approach.West, Unit.Hound, Unit.Hound, Unit.Assault, Unit.Vesper),
            new Squad(Approach.Thurloe, Unit.Hound, Unit.Hound, Unit.Skirmisher, Unit.Skirmisher)
        }
    };

    const float RowInterval = 1.25f;
    const float BetweenWaves = 5.0f;
    readonly Dictionary<Unit, GameObject> models = new();
    readonly List<Runner> active = new();
    GruntController player;
    readonly List<Vector3> trail = new();
    int wave;
    float elapsed;
    float nextStart;
    int waveSize;
    bool warned;
    internal bool Incoming => active.Count == 0 && warned && wave < Waves.Length;
    internal string Approaches => wave >= Waves.Length ? "" :
        string.Join(" / ", System.Array.ConvertAll(Waves[wave], squad =>
            squad.approach == Approach.West ? "WEST STREET" : squad.approach == Approach.Thurloe ? "THURLOE" : "CROMWELL"));
    internal int Wave => wave;
    internal int WaveCount => Waves.Length;
    internal int Remaining => active.Count;
    internal int WaveSize => waveSize;
    internal bool UnderPursuit => active.Exists(runner => runner.Pursuing);

    internal void Initialize(Mesh cube, System.Action<Object> own)
    {
        var templates = new GameObject("Wave models").transform;
        templates.SetParent(transform, false);
        templates.gameObject.SetActive(false);
        var robots = new StreetRobotModels(cube, own);
        AddGround(Unit.Hound, robots.BuildDogBot());
        AddGround(Unit.Skirmisher, InstallStoreRobot(robots.BuildLightBattleDroid(), "Paperman", "CompactCarbine", 1.73f));
        AddGround(Unit.Assault, InstallStoreRobot(new BattleDroidDisplay(cube, own).Build(), "Catherine", "Rifle_Ref3", 2.03f));
        RobotComparisonDisplay.Build(transform, templates, own);
        foreach (var type in new[] { Unit.Spore, Unit.Lens, Unit.Sentinel, Unit.Vesper, Unit.Mite })
        {
            var model = templates.Find(type + " comparison model");
            if (model) models.Add(type, model.gameObject);
        }

        void AddGround(Unit type, GameObject model)
        {
            float bottom = float.PositiveInfinity;
            foreach (var surface in model.GetComponentsInChildren<Renderer>())
                bottom = Mathf.Min(bottom, surface.bounds.min.y);
            model.transform.SetParent(templates, false);
            model.transform.localPosition = Vector3.up * -bottom;
            models.Add(type, model);
        }
    }

    private static GameObject InstallStoreRobot(GameObject previous, string modelName, string weaponName, float height)
    {
        GameObject prefab = Resources.Load<GameObject>("LocalStore/Robots/" + modelName);
        if (!prefab) return previous;
        GameObject model = Instantiate(prefab);
        Renderer[] surfaces = model.GetComponentsInChildren<Renderer>();
        if (surfaces.Length == 0) { Destroy(model); return previous; }
        var root = new GameObject(previous.name);
        Bounds body = surfaces[0].bounds;
        foreach (Renderer surface in surfaces) body.Encapsulate(surface.bounds);
        float scale = height / Mathf.Max(body.size.y, .01f);
        model.transform.SetParent(root.transform, false);
        model.transform.localScale *= scale;
        model.transform.position -= new Vector3(body.center.x, body.min.y, body.center.z) * scale;
        foreach (Collider collider in model.GetComponentsInChildren<Collider>()) collider.enabled = false;

        Transform weapon = System.Array.Find(previous.GetComponentsInChildren<Transform>(), joint => joint.name == weaponName);
        if (weapon)
        {
            weapon.SetParent(root.transform, true);
            weapon.localPosition = new Vector3(.15f, height * .71f, .28f);
            weapon.localRotation = Quaternion.Euler(3f, -10f, 0);
            Transform[] bones = model.GetComponentsInChildren<Transform>();
            SeatArm(".R", new Vector3(0, -.10f, -.10f));
            SeatArm(".L", new Vector3(0, -.10f, weaponName == "CompactCarbine" ? .23f : .37f));

            void SeatArm(string side, Vector3 grip)
            {
                Transform shoulder = System.Array.Find(bones, joint => joint.name == "Arm0" + side);
                Transform forearm = System.Array.Find(bones, joint => joint.name == "Arm1" + side);
                Transform hand = System.Array.Find(bones, joint => joint.name == "Hand" + side || joint.name == "Arm2" + side);
                if (!shoulder || !forearm || !hand) return;
                Vector3 goal = weapon.TransformPoint(grip);
                shoulder.rotation = Quaternion.FromToRotation(forearm.position - shoulder.position,
                    goal - shoulder.position + Vector3.down * .18f) * shoulder.rotation;
                forearm.rotation = Quaternion.FromToRotation(hand.position - forearm.position,
                    goal - forearm.position) * forearm.rotation;
            }
        }
        Destroy(previous);
        Debug.Log("Loaded wave robot model: " + modelName);
        return root;
    }

    void Start()
    {
        var grunt = GameObject.Find("Grunt");
        if (grunt) player = grunt.GetComponent<GruntController>();
    }

    void Update()
    {
        if (!player || player.SelectingClass || player.Health == 0) return;
        Vector3 position = player.transform.position;
        if (trail.Count == 0 || (position - trail[trail.Count - 1]).sqrMagnitude >= 1.35f)
        {
            trail.Add(position);
            if (trail.Count > 120) trail.RemoveAt(0);
        }
        if (wave == 0)
        {
            var local = transform.InverseTransformPoint(position);
            if (local.y < -.5f || (local.z < 1f && local.z > -43.5f && local.x < 56f)) return;
        }

        elapsed += Time.deltaTime;
        if (wave == 0 && !warned)
        {
            warned = true;
            nextStart = elapsed + 2.3f;
        }
        if (active.Count == 0 && elapsed >= nextStart)
        {
            if (wave == Waves.Length)
            {
                enabled = false;
                return;
            }
            foreach (var squad in Waves[wave])
                for (int i = 0; i < squad.units.Length; i++)
                    Schedule(squad.approach, squad.units[i], i);
            Squad lead = Waves[wave][0];
            Schedule(lead.approach, Unit.Hound, lead.units.Length);
            Schedule(lead.approach, wave >= 2 ? Unit.Sentinel : Unit.Skirmisher, lead.units.Length + 1);
            wave++;
            CombatAudio.Play(CombatAudio.Cue.WaveStart, .36f);
            waveSize = active.Count;
            elapsed = 0;
            Debug.Log($"London Line wave {wave}/{Waves.Length} scheduled {active.Count} robots.");
        }

        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (!active[i].Advance(elapsed, player, trail)) continue;
            active.RemoveAt(i);
            nextStart = elapsed + BetweenWaves;
            if (active.Count == 0)
                CombatAudio.Play(CombatAudio.Cue.WaveClear, .35f);
        }
    }

    void Schedule(Approach approach, Unit type, int index)
    {
        int row = index / 2;
        float side = index % 2 == 0 ? -1 : 1;
        float lane = side * .68f + Random.Range(-.55f, .55f);
        float x = approach == Approach.West ? -1.25f + lane : 1.25f + lane;
        float delay = row * RowInterval + Random.Range(.05f, 1.0f);
        var path = new List<Vector3>();
        void Road(float u, float v) => path.Add(new Vector3(u, -.12f, v));

        switch (approach)
        {
            case Approach.Thurloe:
                Road(25, -53.5f + lane);
                Road(69 + lane, -53.5f + lane);
                Road(69 + lane, 17.6f + lane);
                Road(10, 17.6f + lane);
                x = lane;
                Road(x, 15 + lane);
                break;
            case Approach.West:
                if (index == 0)
                {
                    Road(-57, 159);
                    Road(x, 159);
                }
                else
                {
                    float turn = index switch { 1 => 114, 2 => 78, _ => 17 };
                    Road(-63 + (index-2)*1.35f, 153);
                    Road(-63 + lane, turn + lane);
                    Road(x, turn + lane);
                }
                break;
            default:
                Road(67, 78 + lane);
                Road(x, 78 + lane);
                break;
        }
        Road(x, 12);
        // Lower the flight path beneath the station canopy.
        float clearance = (int)type >= (int)Unit.Spore ? -.7f : 0;
        path.Add(new Vector3(x, clearance, 5));
        path.Add(new Vector3(x * .55f, clearance, -11.8f));
        path.Add(new Vector3(x, -1.62f + clearance, -18.5f));

        if (!models.TryGetValue(type, out var model))
        {
            Debug.LogError($"Missing {type} wave model.");
            return;
        }
        float speed = approach == Approach.West ? 8.2f : 7.4f;
        active.Add(new Runner(transform, model, path.ToArray(), delay, speed * Random.Range(.86f, 1.13f),
            (int)type >= (int)Unit.Spore, type == Unit.Hound, type == Unit.Assault));
    }

    sealed class Runner
    {
        readonly Transform street;
        readonly GameObject model;
        readonly Vector3[] route;
        readonly float delay, speed;
        StationRobot robot;
        int leg = 1;
        readonly bool flying;
        readonly bool hound, heavy;
        Vector3 pursuit;
        Transform[] legs;
        internal bool Pursuing { get; private set; }

        Quaternion[] legRest;

        internal Runner(Transform street, GameObject model, Vector3[] route, float delay, float speed, bool flying, bool hound, bool heavy)
        {
            this.street = street;
            this.model = model;
            this.route = route;
            this.delay = delay;
            this.speed = speed;
            this.flying = flying;
            this.hound = hound;
            this.heavy = heavy;
        }

        internal bool Advance(float time, GruntController player, List<Vector3> trail)
        {
            if (time < delay) return false;
            if (ReferenceEquals(robot, null))
            {
                Transform body = new GameObject(model.name).transform;
                body.SetParent(street, false);
                body.localPosition = route[0];
                var visual = Instantiate(model, body, false);
                visual.transform.localScale *= 1.10f;
                robot = body.gameObject.AddComponent<StationRobot>();
                robot.Configure(visual, flying, hound, heavy);
                pursuit = body.position;
                var joints = new List<Transform>();
                foreach (var joint in visual.GetComponentsInChildren<Transform>())
                    if (joint.name.StartsWith("Thigh_") || joint.name.EndsWith("_Upper") || joint.name.StartsWith("Leg0."))
                        joints.Add(joint);
                legs = joints.ToArray();
                legRest = System.Array.ConvertAll(legs, joint => joint.localRotation);
            }

            if (!robot || robot.Destroyed) return true;
            Vector3 target = player.transform.position;
            bool direct = (target - robot.Position).sqrMagnitude < 29f * 29f && robot.CanReach(target, player.transform);
            Pursuing = direct;
            robot.SetLock(direct);
            if (direct && robot.TryAttack(player)) return false;
            if (direct)
                pursuit = target;
            else if (leg < route.Length)
            {
                pursuit = street.TransformPoint(route[leg]);
                Vector3 delta = pursuit - robot.Position;
                delta.y = 0;
                if (delta.sqrMagnitude < .6f * .6f) leg++;
            }
            else
            {
                for (int i = trail.Count - 1; i >= 0; i--)
                {
                    if ((trail[i] - robot.Position).sqrMagnitude > 14f * 14f) continue;
                    if (robot.CanReach(trail[i], player.transform))
                    {
                        pursuit = trail[i];
                        break;
                    }
                }
            }
            robot.MoveTo(pursuit, speed);
            for (int i = 0; i < legs.Length; i++)
            {
                bool opposite = i == 1 || i == 2;
                float swing = Mathf.Sin(time * speed * 4f) * 25f;
                legs[i].localRotation = legRest[i] * Quaternion.Euler(opposite ? -swing : swing, 0, 0);
            }
            return false;
        }
    }
}
