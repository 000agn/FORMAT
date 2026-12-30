using UnityEngine;

[CreateAssetMenu(fileName = "Grunt Movement", menuName = "Format/Grunt Movement Settings")]
public sealed class GruntMovementSettings : ScriptableObject
{
    [Header("Speed and acceleration")]
    [Min(0f)] public float moveSpeed = 9f;
    [Min(0f)] public float sprintSpeed = 12f;
    [Min(0f)] public float groundAcceleration = 180f;
    [Min(0f)] public float groundDeceleration = 220f;
    [Min(0f)] public float airAcceleration = 45f;

    [Header("Jump")]
    [Min(0.1f)] public float jumpHeight = 1.25f;
    [Min(0.1f)] public float gravity = 32f;
}
