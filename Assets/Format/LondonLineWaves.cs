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
    StationDefence defence;
    internal bool Defeated => defence?.Lost == true;
    internal bool FinalSweep => defence?.Sweeping == true;
    internal string Objective => defence?.Status;
    internal int Countdown => Mathf.CeilToInt(Mathf.Max(0,nextStart-elapsed));
    readonly List<(Approach route, int stage, Light light)> beacons = new();
    static readonly string[] EntryNames = {"","FORECOURT","TICKET GATES","PLATFORM"};
    bool announcing;
    internal bool Incoming => active.Count == 0 && warned && wave < Waves.Length;
    internal string Approaches => wave >= Waves.Length ? "" :
        defence.Stage > 0 ? EntryNames[defence.Stage] :
        string.Join(" / ", System.Array.ConvertAll(Waves[wave], squad =>
            squad.approach == Approach.West ? "WEST STREET" : squad.approach == Approach.Thurloe ? "THURLOE" : "CROMWELL"));
    internal int Wave => wave;
    internal int WaveCount => Waves.Length;
    internal int Remaining => active.Count;
    internal int WaveSize => waveSize;
    internal bool UnderPursuit => active.Exists(runner => runner.Pursuing);

    internal void Initialize(Mesh cube, System.Action<Object> own)
    {
        defence = new StationDefence(transform,own);
        void Beacon(Approach route,float x,float z,int stage = 0,float floor = 0)
        {
            var lamp = new GameObject("Drop warning").AddComponent<Light>();
            lamp.transform.SetParent(transform,false);
            lamp.transform.localPosition = new Vector3(x,floor+2,z);
            lamp.range = 11;
            lamp.color = new Color(1,.14f,.03f);
            lamp.enabled = false;
            beacons.Add((route,stage,lamp));
        }
        Beacon(Approach.Thurloe,25,-53);
        Beacon(Approach.West,-60,155);
        Beacon(Approach.Cromwell,68,78);
        Beacon(Approach.Cromwell,0,-11.8f,1);
        Beacon(Approach.Cromwell,0,-32,2,-1.62f);
        Beacon(Approach.Cromwell,0,-64,3,-8.1f);
        var templates = new GameObject("Wave models").transform;
        templates.SetParent(transform, false);
        templates.gameObject.SetActive(false);
        var robots = new StreetRobotModels(cube, own);
        AddGround(Unit.Hound, robots.BuildDogBot());
        AddGround(Unit.Skirmisher, robots.BuildLightBattleDroid());
        AddGround(Unit.Assault, new BattleDroidDisplay(cube, own).Build());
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
        if (wave == 0 && !warned)
        {
            var local = transform.InverseTransformPoint(position);
            if (local.y < -.5f || (local.z < 1f && local.z > -43.5f && local.x < 56f)) return;
        }

        bool occupied = false;
        foreach (Runner runner in active)
            if (runner.OnPoint(defence)) { occupied = true; break; }
        defence.Step(occupied,wave==Waves.Length && active.Count==0,player,Time.deltaTime);
        if (Defeated)
        {
            player.EndMission();
            enabled = false;
            return;
        }
        elapsed += Time.deltaTime;
        if (wave == 0 && !warned)
        {
            warned = true;
            nextStart = elapsed + 2.3f;
        }
        if (Incoming && !announcing) CombatAudio.Play(CombatAudio.Cue.Alert,.35f);
        announcing = Incoming;
        foreach (var beacon in beacons)
        {
            beacon.light.enabled = Incoming && defence.Stage == beacon.stage &&
                (beacon.stage != 0 || System.Array.Exists(Waves[wave], squad => squad.approach == beacon.route));
            if (beacon.light.enabled) beacon.light.intensity = 4 + 19*Mathf.PingPong(elapsed*3,1);
        }
        if (active.Count == 0 && elapsed >= nextStart)
        {
            if (wave == Waves.Length)
            {
                if (!FinalSweep) enabled = false;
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
            if (!active[i].Advance(elapsed, player, trail, defence)) continue;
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
        float lane = side * (.7f + .12f * (row % 2));
        float x = approach == Approach.West ? -1.25f + lane : 1.25f + lane;
        float delay = row * RowInterval + Random.Range(.05f, .36f);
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
        float clearance = (int)type >= (int)Unit.Spore ? -1.32f : 0;
        path.Add(new Vector3(x, clearance, 5));
        path.Add(new Vector3(x * .55f, clearance, -11.8f));
        path.Add(new Vector3(x, -1.62f + clearance, -18.5f));

        if (!models.TryGetValue(type, out var model))
        {
            Debug.LogError($"Missing {type} wave model.");
            return;
        }
        float stair = side * (7 + row*.95f);
        path.Add(new Vector3(x,-1.62f+clearance,-26));
        path.Add(new Vector3(x,-1.62f+clearance,-32));
        path.Add(new Vector3(stair,-1.62f+clearance,-38));
        path.Add(new Vector3(stair,-1.62f+clearance,-41.7f));
        path.Add(new Vector3(stair,-8.1f+clearance,-55.3f));
        path.Add(new Vector3(stair,-8.1f+clearance,-57));
        path.Add(new Vector3(x,-8.1f+clearance,-64));
        path.Add(new Vector3(x,-8.1f+clearance,-72));
        if (defence.Stage > 0)
        {
            float forwardEntry = defence.Stage == 1 ? -11.8f : defence.Stage == 2 ? -32 : -64;
            path.RemoveRange(0,path.FindLastIndex(p => Mathf.Approximately(p.z,forwardEntry)));
            delay += (int)approach * .46f;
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
        float stride, walkWeight;

        void AnimateStride(float distance)
        {
            float speedNow = distance / Mathf.Max(.001f, Time.deltaTime);
            walkWeight = StoreMotion.BlendWalk(walkWeight, speedNow);
            stride += distance * 4;
            float swing = Mathf.Sin(stride) * walkWeight * 25;
            for (int i = 0; i < legs.Length; i++)
            {
                bool opposite = i == 1 || i == 2;
                legs[i].localRotation = legRest[i] * Quaternion.Euler(opposite ? -swing : swing, 0, 0);
            }
        }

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

        internal bool OnPoint(StationDefence defence) => robot && !robot.Destroyed && defence.Holding(robot.Position);

        internal bool Advance(float time, GruntController player, List<Vector3> trail, StationDefence defence)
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
            if (direct && robot.TryAttack(player))
            {
                AnimateStride(0);
                return false;
            }
            if (OnPoint(defence) && (!direct || !hound))
            {
                AnimateStride(0);
                return false;
            }
            if (direct && (defence.Stage == 3 || (target - robot.Position).sqrMagnitude < 36))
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
            Vector3 before = robot.Position;
            robot.MoveTo(pursuit, speed);
            AnimateStride(Vector3.Distance(robot.Position, before));
            return false;
        }
    }
}
