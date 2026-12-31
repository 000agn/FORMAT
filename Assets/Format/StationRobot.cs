using System.Collections.Generic;
using UnityEngine;

internal sealed class StationRobot : MonoBehaviour
{
    private CharacterController hull;
    private int health = 5;
    private float gravity;
    private float nextAttack;
    private bool flying;
    private float flightHeight;
    private readonly RaycastHit[] sightHits = new RaycastHit[20];
    internal bool Destroyed => health <= 0;
    internal Vector3 Position => transform.position;

    internal void Configure(GameObject visual, bool isFlying)
    {
        flying = isFlying;
        hull = gameObject.AddComponent<CharacterController>();
        if (flying)
        {
            flightHeight = 2.8f;
            hull.height = .72f;
            hull.radius = .35f;
            hull.center = Vector3.up * flightHeight;
            hull.stepOffset = 0;
        }
        else
        {
            Bounds bounds = new(transform.position, Vector3.zero);
            foreach (var part in visual.GetComponentsInChildren<MeshRenderer>())
                bounds.Encapsulate(part.bounds);
            hull.height = Mathf.Clamp(bounds.size.y, .7f, 2.24f);
            hull.radius = Mathf.Clamp(bounds.size.x * .32f, .23f, .41f);
            hull.center = Vector3.up * (hull.height * .5f);
            hull.stepOffset = .29f;
            hull.slopeLimit = 52f;
        }
        hull.skinWidth = .035f;
        hull.minMoveDistance = 0;
    }

    internal bool CanReach(Vector3 destination, Transform player)
    {
        Vector3 from = transform.position + Vector3.up * (flying ? flightHeight : .64f);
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
        Vector3 velocity = Vector3.ClampMagnitude(planar / Mathf.Max(Time.deltaTime, .001f), speed);
        if (flying)
            velocity.y = Mathf.Clamp((destination.y - transform.position.y) * 3, -4, 4);
        else
        {
            gravity = hull.isGrounded ? -2 : Mathf.Max(gravity - 22f * Time.deltaTime, -24f);
            velocity.y = gravity;
        }
        hull.Move(velocity * Time.deltaTime);
    }

    internal bool TryAttack(GruntController player)
    {
        Vector3 playerPosition = player.transform.position;
        float reach = flying ? 4.0f : 1.45f;
        if ((Position - playerPosition).sqrMagnitude > reach * reach || !CanReach(playerPosition, player.transform))
            return false;
        if (Time.time >= nextAttack)
        {
            nextAttack = Time.time + (flying ? 1.45f : 1.15f);
            player.TakeRobotDamage(flying ? 8 : 12);
        }
        return true;
    }

    internal void Hit(Vector3 impact)
    {
        if (Destroyed || --health > 0)
            return;
        hull.enabled = false;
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
