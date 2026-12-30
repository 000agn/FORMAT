using UnityEngine;

public sealed class EscalatorLane : MonoBehaviour
{
    [SerializeField] private float width = 1.9f;
    [SerializeField] private float length = 13.6f;
    [SerializeField] private float rise = 6.48f;
    [SerializeField] private float speed = 0.75f;

    public Vector3 GetMotion(Vector3 feetPosition)
    {
        Vector3 local = transform.InverseTransformPoint(feetPosition);
        if (Mathf.Abs(local.x) > width / 2f || local.z < 0f || local.z > length)
            return Vector3.zero;

        float treadHeight = local.z / length * rise;
        if (Mathf.Abs(local.y - treadHeight) > 0.24f)
            return Vector3.zero;

        return transform.forward * speed;
    }
}
