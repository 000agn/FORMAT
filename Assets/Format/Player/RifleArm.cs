using UnityEngine;

internal sealed class RifleArm
{
    private readonly int side;
    private readonly Transform upper;
    private readonly Transform forearm;
    private readonly Transform glove;
    private readonly Transform closedGlove;
    private readonly Pose upperRest;
    private readonly Vector3 upperScale;
    private readonly Vector3 forearmScale;
    private bool holding;

    internal RifleArm(int side, Transform upper, Transform forearm, Transform glove, Transform closedGlove)
    {
        this.side = side;
        this.upper = upper;
        this.forearm = forearm;
        this.glove = glove;
        this.closedGlove = closedGlove;
        upperRest = LocalPose(upper);
        upperScale = upper.localScale;
        forearmScale = forearm.localScale;
    }

    internal void Pose(Vector3 contact, Vector3 rifleUp, Transform frame)
    {
        Vector3 shoulder = upper.parent.TransformPoint(upperRest.position);
        Vector3 wrist = contact - (contact - shoulder).normalized * .034f;
        Vector3 reach = wrist - shoulder;
        float distance = Mathf.Max(.02f, reach.magnitude);
        Vector3 direction = reach.normalized;
        Vector3 bend = Vector3.ProjectOnPlane(frame.right * (side * .50f) - frame.up, direction).normalized;
        float halfReach = distance * .5f;
        float elbowOffset = Mathf.Sqrt(Mathf.Max(.012f, .265f * .265f - halfReach * halfReach));
        Vector3 elbow = shoulder + direction * halfReach + bend * elbowOffset;
        Fit(upper, shoulder, elbow, .25f, upperScale, frame.up);
        Fit(forearm, elbow, wrist, .225f, forearmScale, frame.up);
        glove.SetPositionAndRotation(contact, Align(side * frame.right, rifleUp));
        if (!holding)
            SetHolding(true);
    }

    internal void Relax(Transform frame)
    {
        Vector3 shoulder = upper.parent.TransformPoint(upperRest.position);
        Vector3 elbow = shoulder + frame.TransformVector(new Vector3(side * .085f, -.24f, -.024f));
        Vector3 wrist = elbow + frame.TransformVector(new Vector3(side * .016f, -.214f, .064f));
        Fit(upper, shoulder, elbow, .25f, upperScale, frame.forward);
        Fit(forearm, elbow, wrist, .225f, forearmScale, frame.forward);
        glove.SetPositionAndRotation(wrist, forearm.rotation);
        if (holding)
            SetHolding(false);
    }

    private void SetHolding(bool value)
    {
        holding = value;
        foreach (Transform piece in glove)
            piece.gameObject.SetActive(piece == closedGlove ? value : !value);
    }

    private void Fit(Transform part, Vector3 start, Vector3 end, float length, Vector3 scale, Vector3 up)
    {
        Vector3 segment = end - start;
        part.SetPositionAndRotation(start, Align(side * segment.normalized, up));
        scale.x *= segment.magnitude / length;
        part.localScale = scale;
    }

    private static Quaternion Align(Vector3 right, Vector3 up)
    {
        Vector3 forward = Vector3.Cross(right, up);
        if (forward.sqrMagnitude < .001f)
            forward = Vector3.Cross(right, Vector3.forward);
        return Quaternion.LookRotation(forward, Vector3.Cross(forward, right));
    }

    private static Pose LocalPose(Transform part) => new(part.localPosition, part.localRotation);
}
