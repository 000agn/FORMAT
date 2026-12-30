using UnityEngine;

[CreateAssetMenu(fileName = "Rifle Settings", menuName = "Format/Rifle Settings")]
public sealed class RifleSettings : ScriptableObject
{
    [Min(1)] public int magazineSize = 30;
    [Min(0)] public int startingReserve = 120;
    [Min(1)] public int burstSize = 1;
    [Min(0f)] public float burstRecovery;
    [Min(1f)] public float roundsPerMinute = 660f;
    [Min(0.1f)] public float reloadSeconds = 1.35f;
    [Min(1f)] public float range = 85f;
    [Min(0f)] public float pitchKick = 0.42f;
    [Min(0f)] public float modelKick = 0.045f;
}
