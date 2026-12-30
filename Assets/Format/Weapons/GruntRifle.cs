using UnityEngine;
using UnityEngine.InputSystem;

public sealed class GruntRifle : MonoBehaviour
{
    [SerializeField] private RifleSettings settings;
    [SerializeField] private GruntController player;
    [SerializeField] private GameObject muzzleFlash;
    [SerializeField] private Transform magazine;
    [SerializeField] private ParticleSystem impacts;
    [SerializeField] private int loadedRounds;
    [SerializeField] private int reserveRounds;

    private const float FlashSeconds = 0.035f;
    private InputAction fire;
    private InputAction reload;
    [SerializeField] private GameObject model;
    [SerializeField] private Transform reloadMagazine;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private float sprintBlend;
    private int burstRemaining;
    private bool equipped = true;

    public int LoadedRounds => loadedRounds;
    public int ReserveRounds => reserveRounds;
    public bool IsReloading => reloading;

    public void SetEquipped(bool value)
    {
        if (equipped == value)
            return;

        equipped = value;
        model.SetActive(value);
        waitForFireRelease = true;
        burstRemaining = 0;
        reloading = false;
        muzzleFlash.SetActive(false);
        reloadMagazine.gameObject.SetActive(false);
        if (magazine != null)
            magazine.gameObject.SetActive(true);
    }
    private float nextShotAt;
    private float reloadEndsAt;
    private float flashEndsAt;
    private float modelOffset;
    private bool reloading;
    private bool waitForFireRelease;

    private void Start()
    {
        if (settings == null || player == null || muzzleFlash == null || impacts == null)
        {
            Debug.LogError("Assign all GruntRifle scene references in the Inspector.", this);
            enabled = false;
            return;
        }

        fire = player.FindGameplayAction("Fire");
        reload = player.FindGameplayAction("Reload");
        if (fire == null || reload == null)
        {
            Debug.LogError("The Grunt Gameplay action map needs Fire and Reload actions.", this);
            enabled = false;
            return;
        }

        loadedRounds = settings.magazineSize;
        reserveRounds = settings.startingReserve;
        restPosition = transform.localPosition;
        restRotation = transform.localRotation;
        muzzleFlash.SetActive(false);
        impacts.Play();
    }

    private void OnDisable()
    {
        if (muzzleFlash != null)
            muzzleFlash.SetActive(false);
    }

    private void LateUpdate()
    {
        float now = Time.time;
        if (muzzleFlash.activeSelf && now >= flashEndsAt)
            muzzleFlash.SetActive(false);

        if (reloading && now >= reloadEndsAt)
        {
            int roundsTransferred = Mathf.Min(settings.magazineSize - loadedRounds, reserveRounds);
            loadedRounds += roundsTransferred;
            reserveRounds -= roundsTransferred;
            reloading = false;
            if (magazine != null)
                magazine.gameObject.SetActive(true);
        }

        if (!player.HasGameplayControl)
            waitForFireRelease = true;
        else if (waitForFireRelease && !fire.IsPressed())
            waitForFireRelease = false;

        if (!equipped || !player.HasGameplayControl || player.IsSprinting)
            burstRemaining = 0;

        if (equipped && player.HasGameplayControl && !player.IsSprinting && !reloading)
        {
            if (reload.WasPressedThisFrame() && reserveRounds > 0 && loadedRounds < settings.magazineSize)
            {
                burstRemaining = 0;
                reloading = true;
                reloadEndsAt = now + settings.reloadSeconds;
                if (magazine != null)
                    magazine.gameObject.SetActive(false);
            }
            else if (loadedRounds > 0 && now >= nextShotAt)
            {
                int burstSize = Mathf.Max(1, settings.burstSize);
                if (!waitForFireRelease && burstRemaining == 0 &&
                    (burstSize == 1 ? fire.IsPressed() : fire.WasPressedThisFrame()))
                    burstRemaining = burstSize;

                if (burstRemaining > 0)
                {
                    Fire(now);
                    if (--burstRemaining == 0)
                        nextShotAt += settings.burstRecovery;
                }
            }
        }

        modelOffset = Mathf.MoveTowards(modelOffset, 0f, 0.45f * Time.deltaTime);
        sprintBlend = Mathf.MoveTowards(sprintBlend, player.IsSprinting ? 1f : 0f, 6f * Time.deltaTime);
        float phase = reloading ? Mathf.Clamp01(1f - (reloadEndsAt - now) / settings.reloadSeconds) : 0f;
        float reloadPose = Mathf.SmoothStep(0, 1, Mathf.Min(phase / 0.20f, (1f - phase) / 0.25f));
        float sprintPose = Mathf.SmoothStep(0, 1, sprintBlend) * (1f - reloadPose);
        transform.localPosition = restPosition + new Vector3(0.07f * sprintPose - 0.105f * reloadPose,
            -0.245f * sprintPose - 0.115f * reloadPose, -modelOffset - 0.05f * sprintPose);
        transform.localRotation = restRotation * Quaternion.Euler(29f * sprintPose + 16f * reloadPose,
            -16f * reloadPose, -13f * sprintPose + 34f * reloadPose);

        if (reloadMagazine != null)
        {
            bool visible = equipped && phase > 0.25f && phase < 0.76f;
            reloadMagazine.gameObject.SetActive(visible);
            if (visible)
            {
                float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 0.69f, phase));
                reloadMagazine.localPosition = Vector3.Lerp(new Vector3(-0.21f, -0.33f, 0.03f),
                    new Vector3(0, -0.11f, 0.04f), travel);
                reloadMagazine.localRotation = Quaternion.Euler(Mathf.Lerp(-33f, 8f, travel), 0, 0);
            }
        }
    }

    private void Fire(float now)
    {
        loadedRounds--;
        nextShotAt = now + 60f / settings.roundsPerMinute;
        Transform view = transform.parent;
        if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, settings.range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            for (int i = 0; i < 5; i++)
            {
                var spark = new ParticleSystem.EmitParams
                {
                    position = hit.point + hit.normal * 0.035f,
                    velocity = hit.normal * 2.4f + Random.insideUnitSphere * 1.5f,
                    startLifetime = 0.13f,
                    startSize = 0.048f
                };
                impacts.Emit(spark, 1);
            }
        }
        player.AddPitchKick(settings.pitchKick);
        modelOffset = Mathf.Min(0.09f, modelOffset + settings.modelKick);
        // Reuse one flash instance for this muzzle.
        muzzleFlash.SetActive(true);
        flashEndsAt = now + FlashSeconds;
    }
}
