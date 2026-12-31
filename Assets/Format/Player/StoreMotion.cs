using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

internal sealed class StoreMotion : MonoBehaviour
{
    private PlayableGraph graph;
    private AnimationClipPlayable clip;
    private Animator rig;
    private AvatarMask mask;
    private AnimationLayerMixerPlayable mixer;

    internal static float BlendWalk(float current, float speed, float fullSpeed = 1.4f, float rate = 6f) =>
        Mathf.MoveTowards(current, Mathf.InverseLerp(.18f, fullSpeed, speed), Time.deltaTime * rate);

    internal void SetWalk(float speed)
    {
        mixer.SetInputWeight(1, BlendWalk(mixer.GetInputWeight(1), speed));
        clip.SetSpeed(Mathf.Clamp(speed / 2.6f, .45f, 1.7f));
    }

    internal static StoreMotion Attach(Animator animator, string name, bool legsOnly = false)
    {
        if (!animator || !animator.isHuman) return null;
        AnimationClip motion = Array.Find(Resources.LoadAll<AnimationClip>("LocalStore/Motion/MCU_am_" + name),
            candidate => candidate && candidate.humanMotion);
        if (!motion || !motion.humanMotion) return null;
        var driver = animator.gameObject.AddComponent<StoreMotion>();
        driver.rig = animator;
        driver.rig.applyRootMotion = false;
        driver.rig.enabled = true;
        driver.graph = PlayableGraph.Create(name);
        driver.clip = AnimationClipPlayable.Create(driver.graph, motion);
        driver.clip.SetApplyFootIK(false);
        var output = AnimationPlayableOutput.Create(driver.graph, "Humanoid", animator);
        if (legsOnly)
        {
            driver.mask = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                driver.mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            driver.mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, true);
            driver.mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, true);
            driver.mixer = AnimationLayerMixerPlayable.Create(driver.graph, 2);
            driver.graph.Connect(driver.clip, 0, driver.mixer, 1);
            driver.mixer.SetLayerMaskFromAvatarMask(1, driver.mask);
            output.SetSourcePlayable(driver.mixer);
        }
        else output.SetSourcePlayable(driver.clip);
        driver.graph.Play();
        Debug.Log("Loaded MoCap Central clip: " + motion.name);
        return driver;
    }

    private void OnEnable()
    {
        if (graph.IsValid()) graph.Play();
    }

    private void OnDisable()
    {
        if (graph.IsValid()) graph.Stop();
    }

    private void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
        if (mask) Destroy(mask);
    }
}

internal static class StoreSights
{
    private static readonly Func<float, float, float, float> Smooth = FindSmoother();

    private static Func<float, float, float, float> FindSmoother()
    {
        var method = typeof(StoreSights).Assembly.GetType("Kinemation.SightsAligner.AnimToolkitLib")
            ?.GetMethod("GlerpLayer", new[] { typeof(float), typeof(float), typeof(float) });
        if (method != null) return (Func<float, float, float, float>)method.CreateDelegate(typeof(Func<float, float, float, float>));
        return (a, b, speed) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-speed * Time.deltaTime));
    }

    internal static void Align(Transform weapon, Transform view, Vector3 sight, bool aim, ref float weight, float speed = 15f)
    {
        weight = Smooth(weight, aim ? 1f : 0f, speed);
        Quaternion rotation = view.rotation;
        Vector3 position = view.TransformPoint(new Vector3(0, 0, .31f)) -
            rotation * Vector3.Scale(sight, weapon.lossyScale);
        weapon.SetPositionAndRotation(Vector3.Lerp(weapon.position, position, weight),
            Quaternion.Slerp(weapon.rotation, rotation, weight));
    }
}
