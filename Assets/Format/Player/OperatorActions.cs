using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class PlayerClassSelect
{
    private InputAction useTool;
    private float actionStarted = -10f;
    private bool actionApplied;
    private Quaternion propRotation;
    private int grenades = 3, medkits = 2;

    private void UseHeldItem()
    {
        if (slot == 0 || activeKit == null || selectionDraw < 1f) return;
        float duration = slot == 2 ? .38f : .53f;
        bool grenade = slot == 1 && activeKit.utility == grunt.utility;
        bool supply = slot == 2 || (grenade ? grenades > 0 : medkits > 0 && movement.Health < 100);
        if (useTool.WasPressedThisFrame() && Time.time >= actionStarted + duration && supply)
        {
            actionStarted = Time.time;
            actionApplied = false;
            CombatAudio.Play(CombatAudio.Cue.Swing, .32f);
        }
        float progress = (Time.time - actionStarted) / duration;
        if (progress < 0) return;
        Transform prop = slot == 1 ? activeKit.utility : activeKit.knife;
        float load = Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress / .50f));
        float follow = Mathf.Sin(Mathf.PI * Mathf.Clamp01((progress - .25f) / .75f));
        prop.localRotation = propRotation * (slot == 2
            ? Quaternion.Euler(-20*load+38*follow, 32*load-86*follow, -36*follow)
            : Quaternion.Euler(-43*load+29*follow, 18*load, 30*follow));
        prop.localPosition = propRest + (slot == 2
            ? new Vector3(.06f*load-.20f*follow,.09f*follow,.20f*follow)
            : new Vector3(.06f*load,.13f*follow,-.13f*load+.15f*follow));
        if (actionApplied || progress < .47f || progress > 1) return;
        actionApplied = true;
        if (slot == 2)
        {
            if (Physics.SphereCast(view.transform.position, .20f, view.transform.forward,
                out RaycastHit hit, 1.85f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                hit.collider.GetComponentInParent<StationRobot>()?.Hit(hit.point, 2);
        }
        else if (grenade)
        {
            grenades--;
            var skin = prop.GetComponentInChildren<MeshRenderer>();
            StationGrenade.Throw(view.transform, movement.gameObject, skin ? skin.sharedMaterial : null);
            Equip(0);
        }
        else
        {
            medkits--;
            movement.Heal(30);
            CombatAudio.Play(CombatAudio.Cue.Pickup, .32f);
            Equip(0);
        }
    }
}

internal sealed class StationGrenade : MonoBehaviour
{
    internal static void Throw(Transform eye, GameObject owner, Material material)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "Thrown grenade";
        obj.transform.SetPositionAndRotation(eye.position + eye.forward * .48f + eye.right * .12f, eye.rotation);
        obj.transform.localScale = Vector3.one * .16f;
        if (material) obj.GetComponent<Renderer>().sharedMaterial = material;
        var rb = obj.AddComponent<Rigidbody>();
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var collider = obj.GetComponent<Collider>();
        foreach (var player in owner.GetComponentsInChildren<Collider>())
            Physics.IgnoreCollision(collider, player);
        rb.linearVelocity = eye.forward * 12f + Vector3.up * 2.35f;
        rb.angularVelocity = new Vector3(5, 4, 2);
        obj.AddComponent<StationGrenade>().Invoke(nameof(Explode), 1.5f);
    }

    private void Explode()
    {
        GetComponent<Collider>().enabled = false;
        Vector3 center = transform.position;
        CombatAudio.At(CombatAudio.Cue.Boom, center, .95f);
        AudioListener listener = FindAnyObjectByType<AudioListener>();
        if (listener)
        {
            float distance = Vector3.Distance(center, listener.transform.position);
            if (distance < 28f) CombatAudio.Play(CombatAudio.Cue.Boom, .64f * (1f - distance / 28f));
        }
        var robots = new HashSet<StationRobot>();
        foreach (var collider in Physics.OverlapSphere(center, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            StationRobot robot = collider.GetComponentInParent<StationRobot>();
            if (!robot || !robots.Add(robot)) continue;
            Vector3 target = collider.bounds.center;
            if (Physics.Linecast(center, target, out RaycastHit obstruction, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && obstruction.collider != collider)
                continue;
            robot.Hit(center, Vector3.Distance(center, target) < 2f ? 7 : 4);
        }
        var flash = new GameObject("Grenade flash").AddComponent<Light>();
        flash.transform.position = center;
        flash.color = new Color(1f, .52f, .15f);
        flash.range = 7;
        flash.intensity = 22;
        Destroy(flash.gameObject, .14f);
        Destroy(gameObject);
    }
}
