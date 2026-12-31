using System.Collections.Generic;
using UnityEngine;

internal sealed class StationRobot : MonoBehaviour
{
    private CharacterController hull;
    private int health = 5;
    private float gravity;
    private float nextAttack;
    private float leapUntil;
    private float leapVelocity;
    private bool hound, heavy, locked;
    private float blockedTime;
    private int shotsFired;
    private Transform muzzle;
    private float nextRecoveryHop;
    private readonly List<Renderer> indicators = new();
    private MaterialPropertyBlock lamp;
    private Material tracerMaterial;
    private bool flying;
    private float flightHeight;
    private readonly RaycastHit[] sightHits = new RaycastHit[20];
    internal bool Destroyed => health <= 0;
    internal Vector3 Position => transform.position;

    internal void Configure(GameObject visual, bool isFlying, bool isHound, bool isHeavy)
    {
        foreach (Transform joint in visual.GetComponentsInChildren<Transform>())
            if (joint.name == "ShotOrigin") { muzzle = joint; break; }
        flying = isFlying;
        hound = isHound;
        heavy = isHeavy;
        health = hound ? 3 : heavy ? 9 : 5;
        foreach (var part in visual.GetComponentsInChildren<Renderer>())
            if (part.sharedMaterial && part.sharedMaterial.IsKeywordEnabled("_EMISSION"))
                indicators.Add(part);
        lamp = new MaterialPropertyBlock();
        SetLock(false);
        hull = gameObject.AddComponent<CharacterController>();
        if (flying)
        {
            flightHeight = 3.35f;
            hull.height = .72f;
            hull.radius = .35f;
            hull.center = Vector3.up * flightHeight;
            hull.stepOffset = 0;
            var sound = gameObject.AddComponent<AudioSource>();
            sound.clip = CombatAudio.Clip(CombatAudio.Cue.Drone);
            sound.loop = true;
            sound.spatialBlend = 1;
            sound.maxDistance = 20;
            sound.volume = .16f;
            sound.pitch = Random.Range(.88f, 1.14f);
            sound.Play();
        }
        else
        {
            Bounds bounds = new(transform.position, Vector3.zero);
            foreach (var part in visual.GetComponentsInChildren<Renderer>())
                bounds.Encapsulate(part.bounds);
            hull.height = Mathf.Clamp(bounds.size.y, .7f, 2.24f);
            hull.radius = Mathf.Clamp(bounds.size.x * .32f, .23f, .41f);
            hull.center = Vector3.up * (hull.height * .5f);
            hull.stepOffset = .37f;
            hull.slopeLimit = 52f;
        }
        hull.skinWidth = .035f;
        hull.minMoveDistance = 0;
    }

    internal void SetLock(bool active)
    {
        if (active && !locked) CombatAudio.At(CombatAudio.Cue.Alert, transform.position, .24f);
        locked = active;
        Color tint = !active ? Color.white : Color.red * (Mathf.PingPong(Time.time * 5, 1) * .95f + .72f);
        lamp.SetColor("_BaseColor", active ? Color.red : Color.white);
        lamp.SetColor("_EmissionColor", tint);
        foreach (var light in indicators) light.SetPropertyBlock(lamp);
    }

    internal bool CanReach(Vector3 destination, Transform player)
    {
        Vector3 from = muzzle ? muzzle.position : transform.position + Vector3.up * (flying ? flightHeight : .64f);
        Vector3 to = destination + Vector3.up * .66f;
        Vector3 travel = to - from;
        int count = Physics.RaycastNonAlloc(from, travel.normalized, sightHits, travel.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Transform obstacle = sightHits[i].collider.transform;
            if (obstacle.IsChildOf(transform) || obstacle.IsChildOf(player) ||
                obstacle.GetComponentInParent<StationRobot>() != null)
                continue;
            return false;
        }
        return true;
    }

    internal void MoveTo(Vector3 destination, float speed)
    {
        if (Destroyed) return;
        Vector3 planar = destination - transform.position;
        planar.y = 0;
        if (planar.sqrMagnitude > .0025f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(planar), Time.deltaTime * 430f);
        Vector3 velocity = Vector3.ClampMagnitude(planar / Mathf.Max(Time.deltaTime, .001f), Time.time < leapUntil ? 9.5f : speed);
        if (flying)
        {
            float heightOffset = locked ? .55f : 0f;
            velocity.y = Mathf.Clamp((destination.y + heightOffset - transform.position.y) * 3, -5, 5);
        }
        else
        {
            gravity = leapVelocity > 0 ? leapVelocity : hull.isGrounded && Time.time >= leapUntil ? -2 : Mathf.Max(gravity - 22f * Time.deltaTime, -24f);
            leapVelocity = 0;
            velocity.y = gravity;
        }
        Vector3 previous = transform.position;
        var flags = hull.Move(velocity * Time.deltaTime);
        Vector3 moved = transform.position - previous;
        moved.y = 0;
        if (!flying && planar.sqrMagnitude > .7f && moved.magnitude < new Vector2(velocity.x, velocity.z).magnitude * Time.deltaTime * .35f)
            blockedTime += Time.deltaTime;
        else
            blockedTime = Mathf.Max(0, blockedTime - Time.deltaTime * 3f);
        if (!flying && blockedTime > .38f && hull.isGrounded && Time.time >= nextRecoveryHop &&
            (flags & CollisionFlags.Sides) != 0)
        {
            Vector3 ahead = transform.position + planar.normalized * (hull.radius + .60f);
            float launchSpeed = hound ? 7.1f : 5.2f;
            if (Physics.Raycast(ahead + Vector3.up * 1.9f, Vector3.down, out RaycastHit ledge,
                    1.68f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                ledge.normal.y > .75f && !ledge.collider.GetComponentInParent<StationRobot>())
            {
                float rise = ledge.point.y - transform.position.y;
                launchSpeed = Mathf.Sqrt(44f * (rise + .45f));
            }
            leapVelocity = launchSpeed;
            leapUntil = Time.time + .42f;
            nextRecoveryHop = Time.time + 1.8f;
        }
    }

    internal bool TryAttack(GruntController player)
    {
        Vector3 playerPosition = player.transform.position;
        float distance = Vector3.Distance(Position, playerPosition);
        if (hound && distance < 4.2f && distance > 1.55f && Time.time >= nextAttack &&
            CanReach(playerPosition, player.transform))
        {
            leapVelocity = 3f;
            leapUntil = Time.time + .47f;
            nextAttack = Time.time + 1.4f;
            CombatAudio.At(CombatAudio.Cue.Alert, Position, .38f);
        }
        float reach = muzzle ? (heavy ? 14f : 10f) : flying ? 4.0f : 1.45f;
        if (distance > reach || !CanReach(playerPosition, player.transform))
            return false;
        if (hound)
        {
            player.TakeRobotDamage(30);
            CombatAudio.At(CombatAudio.Cue.Boom, Position, .85f);
            BreakApart(Position + Vector3.down);
            return true;
        }
        if (muzzle)
        {
            Vector3 turn = playerPosition - Position;
            turn.y = 0;
            if (turn.sqrMagnitude > .01f)
            {
                Quaternion facing = Quaternion.LookRotation(turn);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 400f * Time.deltaTime);
                if (Quaternion.Angle(transform.rotation, facing) > 15f) return true;
            }
        }
        if (Time.time >= nextAttack)
        {
            nextAttack = Time.time + (flying || (muzzle && !heavy) ? 1.45f : 1.15f);
            if (muzzle)
            {
                CombatAudio.At(CombatAudio.Cue.EnemyShot, Position, .72f);
                CombatAudio.Play(CombatAudio.Cue.EnemyShot, Mathf.Lerp(.38f, .16f, distance / reach));
                CombatAudio.Play(CombatAudio.Cue.Whiz, .19f);
                bool nearMiss = ++shotsFired % 3 == 0;
                Vector3 aim = playerPosition + Vector3.up * .85f;
                if (nearMiss)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, (aim - Position).normalized);
                    TraceShot(aim + side * .74f);
                    return true;
                }
                TraceShot(aim);
            }
            player.TakeRobotDamage(heavy ? 14 : muzzle ? 9 : flying ? 8 : 12, muzzle != null);
        }
        return true;
    }

    private void TraceShot(Vector3 target)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) return;
        if (!tracerMaterial)
        {
            tracerMaterial = new Material(shader);
            tracerMaterial.SetColor("_BaseColor", new Color(1,.31f,.06f));
        }
        var line = new GameObject("Assault droid tracer").AddComponent<LineRenderer>();
        line.sharedMaterial = tracerMaterial;
        line.widthMultiplier = .021f;
        line.SetPosition(0, muzzle.position);
        line.SetPosition(1, target);
        Destroy(line.gameObject, .085f);
    }

    private void OnDestroy()
    {
        if (tracerMaterial) Destroy(tracerMaterial, .12f);
    }

    internal void Hit(Vector3 impact, int damage = 1)
    {
        if (Destroyed) return;
        LastPlayerHit = Time.time;
        CombatAudio.Play(CombatAudio.Cue.Hit, .20f);
        health -= damage;
        if (health > 0) return;
        BreakApart(impact);
    }

    internal static float LastPlayerHit { get; private set; } = float.NegativeInfinity;

    private void BreakApart(Vector3 impact)
    {
        health = 0;
        hull.enabled = false;
        foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!skin.enabled || !skin.sharedMesh) continue;
            var wreck = new GameObject(skin.name + " wreck");
            wreck.layer = 2;
            wreck.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            wreck.transform.localScale = skin.transform.lossyScale;
            var mesh = new Mesh();
            skin.BakeMesh(mesh);
            wreck.AddComponent<MeshFilter>().sharedMesh = mesh;
            wreck.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
            var debris = wreck.AddComponent<RobotDebris>();
            debris.BakedMesh = mesh;
            debris.Velocity = (skin.bounds.center - impact).normalized * 1.5f + Vector3.up * 1.1f;
        }
        var fragments = new Dictionary<Transform, Transform>();
        foreach (MeshRenderer part in GetComponentsInChildren<MeshRenderer>())
        {
            if (!part.enabled || !part.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh)
                continue;
            Transform anchor = DebrisGroup(part.transform);
            if (!fragments.TryGetValue(anchor, out Transform chunk))
            {
                chunk = new GameObject(anchor.name + " debris").transform;
                chunk.gameObject.layer = 2;
                chunk.position = anchor == part.transform ? part.bounds.center : anchor.position;
                Vector3 away = chunk.position - impact;
                chunk.gameObject.AddComponent<RobotDebris>().Velocity =
                    away.normalized * 2.6f + Random.insideUnitSphere * 2.4f + Vector3.up * 2.2f;
                fragments.Add(anchor, chunk);
            }
            var fragment = new GameObject(part.name);
            fragment.layer = 2;
            fragment.transform.SetParent(chunk, false);
            fragment.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation);
            fragment.transform.localScale = part.transform.lossyScale;
            fragment.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            fragment.AddComponent<MeshRenderer>().sharedMaterials = part.sharedMaterials;
        }
        Destroy(gameObject);
    }

    private Transform DebrisGroup(Transform part)
    {
        for (Transform node = part; node != transform; node = node.parent)
        {
            string name = node.name;
            if (name == "Head" || name == "Torso" || name == "Body" || name == "Hips" ||
                name.StartsWith("Shoulder_") || name.StartsWith("Hip_") || name.EndsWith("_Hip") ||
                name == "CompactCarbine" || name == "Rifle_Ref3")
                return node;
        }
        return part;
    }
}

internal sealed class RobotDebris : MonoBehaviour
{
    internal Vector3 Velocity;
    internal Mesh BakedMesh;

    private void OnDestroy()
    {
        if (BakedMesh) Destroy(BakedMesh);
    }
    private float age;

    private void Update()
    {
        float delta = Time.deltaTime;
        age += delta;
        Velocity += Physics.gravity * delta;
        Vector3 motion = Velocity * delta;
        if (Physics.Raycast(transform.position, motion.normalized, out RaycastHit floor, motion.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.normal.y > .5f)
        {
            transform.position = floor.point + floor.normal * .03f;
            Velocity = Vector3.Reflect(Velocity, floor.normal) * .35f;
        }
        else
            transform.position += motion;
        transform.Rotate(new Vector3(115,80,165) * delta, Space.Self);
        if (age > 2.6f)
            Destroy(gameObject);
    }
}
