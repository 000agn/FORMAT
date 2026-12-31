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

    const float RowInterval = 2f;
    const float BetweenWaves = 7f;
    readonly Dictionary<Unit, GameObject> models = new();
    readonly List<Runner> active = new();
    GruntController player;
    readonly List<Vector3> trail = new();
    int wave;
    float elapsed;
    float nextStart;
    int waveSize;
    internal int Wave => wave;
    internal int WaveCount => Waves.Length;
    internal int Remaining => active.Count;
    internal int WaveSize => waveSize;

    internal void Initialize(Mesh cube, System.Action<Object> own)
    {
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
            foreach (var surface in model.GetComponentsInChildren<MeshRenderer>())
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
        if (wave == 0)
        {
            var local = transform.InverseTransformPoint(position);
            if (local.y < -.5f || (local.z < 1f && local.z > -43.5f && local.x < 56f)) return;
        }

        elapsed += Time.deltaTime;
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
            wave++;
            waveSize = active.Count;
            elapsed = 0;
            Debug.Log($"London Line wave {wave}/{Waves.Length} scheduled {active.Count} robots.");
        }

        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (!active[i].Advance(elapsed, player, trail)) continue;
            active.RemoveAt(i);
            nextStart = elapsed + BetweenWaves;
        }
    }

    void Schedule(Approach approach, Unit type, int index)
    {
        int row = index / 2;
        float side = index % 2 == 0 ? -1 : 1;
        float lane = side * .68f;
        float x = approach == Approach.West ? -1.25f + lane : 1.25f + lane;
        float delay = row * RowInterval;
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
        path.Add(new Vector3(x, clearance, -11.8f));
        path.Add(new Vector3(x, -1.62f + clearance, -18.5f));

        if (!models.TryGetValue(type, out var model))
        {
            Debug.LogError($"Missing {type} wave model.");
            return;
        }
        float speed = approach == Approach.West ? 7f : 6f;
        active.Add(new Runner(transform, model, path.ToArray(), delay, speed, (int)type >= (int)Unit.Spore));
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
        Vector3 pursuit;
        Transform[] legs;

        internal Runner(Transform street, GameObject model, Vector3[] route, float delay, float speed, bool flying)
        {
            this.street = street;
            this.model = model;
            this.route = route;
            this.delay = delay;
            this.speed = speed;
            this.flying = flying;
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
                robot = body.gameObject.AddComponent<StationRobot>();
                robot.Configure(visual, flying);
                pursuit = body.position;
                var joints = new List<Transform>();
                foreach (var joint in visual.GetComponentsInChildren<Transform>())
                    if (joint.name.StartsWith("Thigh_") || joint.name.EndsWith("_Upper"))
                        joints.Add(joint);
                legs = joints.ToArray();
            }

            if (!robot || robot.Destroyed) return true;
            if (robot.TryAttack(player)) return false;

            Vector3 target = player.transform.position;
            bool direct = (target - robot.Position).sqrMagnitude < 17f * 17f && robot.CanReach(target, player.transform);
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
                legs[i].localRotation = Quaternion.Euler(opposite ? -swing : swing, 0, 0);
            }
            return false;
        }
    }
}
