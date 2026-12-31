using System.Collections.Generic;
using UnityEngine;

// Street-local waypoints. Each squad advances in two files and holds at the
// entrance until its short preview ends. No combat or player targeting here.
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
            new Squad(Approach.Cromwell, Unit.Hound, Unit.Hound, Unit.Skirmisher, Unit.Skirmisher)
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
            new Squad(Approach.Thurloe, Unit.Skirmisher, Unit.Skirmisher, Unit.Mite, Unit.Spore)
        }
    };

    const float RowInterval = 2f;
    const float EntranceHold = 4f;
    const float BetweenWaves = 7f;
    readonly Dictionary<Unit, GameObject> models = new();
    readonly List<Runner> active = new();
    Transform player;
    int wave;
    float elapsed;
    float nextStart;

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
        if (grunt) player = grunt.transform;
    }

    void Update()
    {
        if (!player) return;
        if (wave == 0)
        {
            var position = transform.InverseTransformPoint(player.position);
            if (position.y < -.5f || (position.z < 1f && position.x < 56.4f)) return;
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
            elapsed = 0;
            Debug.Log($"London Line wave {wave}/{Waves.Length} scheduled {active.Count} robots.");
        }

        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (!active[i].Advance(elapsed)) continue;
            active.RemoveAt(i);
            nextStart = elapsed + BetweenWaves;
        }
    }

    void Schedule(Approach approach, Unit type, int index)
    {
        int row = index / 2;
        float side = index % 2 == 0 ? -1 : 1;
        float x = (approach == Approach.West ? -1.2f : 1.2f) + side * .6f;
        float stop = 2f + row * 2f;
        Vector3[] route;
        float delay = row * RowInterval;
        switch (approach)
        {
            case Approach.Thurloe:
                float z = -14.4f + side * .7f;
                route = new[] {
                    new Vector3(69f + side, -.12f, -42f),
                    new Vector3(69f + side, -.12f, z),
                    new Vector3(64f, 0, z),
                    new Vector3(56.4f + stop, 0, z)
                };
                delay += 3f;
                break;
            case Approach.West:
                float crossing = 78f + side;
                route = new[] {
                    new Vector3(-63f, -.12f, 104f + side * 2f),
                    new Vector3(-63f, -.12f, crossing),
                    new Vector3(x, -.12f, crossing),
                    new Vector3(x, -.12f, 12f),
                    new Vector3(x, 0, stop)
                };
                break;
            default:
                route = new[] {
                    new Vector3(x, -.12f, 54f),
                    new Vector3(x, -.12f, 12f),
                    new Vector3(x, 0, stop)
                };
                break;
        }

        if (!models.TryGetValue(type, out var model))
        {
            Debug.LogError($"Missing {type} wave model.");
            return;
        }
        float speed = approach == Approach.West ? 6f : 4f;
        active.Add(new Runner(transform, model, route, delay, speed));
    }

    sealed class Runner
    {
        readonly Transform street;
        readonly GameObject model;
        readonly Vector3[] route;
        readonly float delay, speed;
        Transform body;
        int leg = 1;
        float distance;
        float arrival;
        Transform[] legs;

        internal Runner(Transform street, GameObject model, Vector3[] route, float delay, float speed)
        {
            this.street = street;
            this.model = model;
            this.route = route;
            this.delay = delay;
            this.speed = speed;
        }

        internal bool Advance(float time)
        {
            if (time < delay) return false;
            if (!body)
            {
                body = new GameObject(model.name).transform;
                body.SetParent(street, false);
                var visual = Instantiate(model, body, false);
                var joints = new List<Transform>();
                foreach (var joint in visual.GetComponentsInChildren<Transform>())
                    if (joint.name.StartsWith("Thigh_") || joint.name.EndsWith("_Upper"))
                        joints.Add(joint);
                legs = joints.ToArray();
            }

            float travelled = (time - delay) * speed;
            while (leg < route.Length)
            {
                var direction = route[leg] - route[leg - 1];
                float length = direction.magnitude;
                if (travelled < distance + length)
                {
                    body.localPosition = route[leg - 1] + direction.normalized * (travelled - distance);
                    body.localRotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z));
                    for (int i = 0; i < legs.Length; i++)
                    {
                        bool opposite = i == 1 || i == 2;
                        float swing = Mathf.Sin(travelled * 4f) * 25f;
                        legs[i].localRotation = Quaternion.Euler(opposite ? -swing : swing, 0, 0);
                    }
                    return false;
                }
                distance += length;
                leg++;
            }

            if (arrival == 0)
            {
                body.localPosition = route[route.Length - 1];
                foreach (var joint in legs) joint.localRotation = Quaternion.identity;
                arrival = time;
            }
            if (time < arrival + EntranceHold) return false;
            Destroy(body.gameObject);
            return true;
        }
    }
}
