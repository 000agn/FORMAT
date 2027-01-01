using UnityEngine;
using UnityEngine.InputSystem;

[SelectionBase]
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
    private InputAction aim;
    private float aimWeight;
    private Vector3 triggerContact = new(.011f, -.061f, -.157f);
    private Vector3 gripContact = new(-.022f, -.019f, .125f);
    private Vector3 sightContact = new(0, .079f, -.06f);
    private Vector3 magazineRest;
    private bool castleBravoModel;
    [SerializeField] private GameObject model;
    [SerializeField] private Transform reloadMagazine;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private float sprintBlend;
    private int burstRemaining;
    private bool equipped = true;

    internal GameObject PortraitModel => model;
    internal Vector3 TriggerHandPoint => transform.TransformPoint(triggerContact);

    private Vector3 supportHand = new(-.022f, -.019f, .125f);
    private Vector3 magazineSeat;
    internal Vector3 SupportHandPoint => transform.TransformPoint(supportHand);
    public int LoadedRounds => loadedRounds;
    public int ReserveRounds => reserveRounds;
    public bool IsReloading => reloading;
    internal bool ExtendedMagazine { get; set; }
    internal bool FastReload { get; set; }
    internal int MagazineSize => settings.magazineSize + (ExtendedMagazine ? 10 : 0);
    private float reloadDuration;

    internal void SupplyAmmo(int rounds) => reserveRounds += rounds;

    public void SetReloadGloveColor(Color? color)
    {
        Renderer glove = reloadMagazine == null ? null : reloadMagazine.Find("Support glove")?.GetComponent<Renderer>();
        if (glove == null)
            return;

        if (color.HasValue)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color.Value);
            glove.SetPropertyBlock(properties);
        }
        else
            glove.SetPropertyBlock(null);
    }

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
        restPosition = transform.localPosition + new Vector3(-.146f, .047f, -.079f);
        restRotation = transform.localRotation * Quaternion.Euler(1f, 2.5f, 1.3f);
        magazineSeat = new Vector3(0f, -.115f, -.018f);
        if (magazine != null && magazine.GetComponentInChildren<Renderer>(true) is Renderer magazineRenderer)
            magazineSeat = transform.InverseTransformPoint(magazineRenderer.bounds.center);
        muzzleFlash.SetActive(false);
        impacts.Play();
    }

    readonly System.Collections.Generic.List<UnityEngine.Object> finishes = new();

    private void OnDestroy()
    {
        Attachments?.Release();
        foreach (var item in finishes) Destroy(item);
    }

    private void OnDisable()
    {
        if (muzzleFlash != null)
            muzzleFlash.SetActive(false);
    }

    [Header("Optional fitting prefabs · use a socket-relative root")]
    [SerializeField] GameObject brake, grip, extension, optic;
    internal bool Aiming => aimWeight > .85f;
    internal RifleAttachments Attachments { get; private set; }

    internal void PrepareRifle(string id)
    {
        UseCastleBravoModel(id);
        RifleFinish.Apply(model, finishes);
        var tip = CastleBravoWeapons.Part(model.transform,"MuzzleSocket");
        if (tip) muzzleFlash.transform.position = tip.position;
        var trigger = CastleBravoWeapons.Part(model.transform,"TriggerGrip");
        var support = CastleBravoWeapons.Part(model.transform,"SupportGrip");
        if (trigger) triggerContact = transform.InverseTransformPoint(trigger.position);
        if (support) supportHand = gripContact = transform.InverseTransformPoint(support.position);
        var marker = CastleBravoWeapons.Part(model.transform, "SightCenter");
        if (marker) sightContact = transform.InverseTransformPoint(marker.position);
        else
        {
            // Centre the aim line above solid sights. A hollow optic can supply
            // SightCenter at its optical axis instead of using this clearance.
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (part.transform.IsChildOf(muzzleFlash.transform)) continue;
                var box = part.localBounds;
                var relative = transform.worldToLocalMatrix * part.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i&1)==0 ? box.min.x : box.max.x,
                        (i&2)==0 ? box.min.y : box.max.y, (i&4)==0 ? box.min.z : box.max.z);
                    sightContact.y = Mathf.Max(sightContact.y, relative.MultiplyPoint3x4(corner).y + .006f);
                }
            }
        }
        Attachments = new RifleAttachments(id, model.transform, muzzleFlash.transform, gripContact, sightContact,
            new[] {brake,grip,extension,optic});
    }

    private void UseCastleBravoModel(string name)
    {
        Transform visual = CastleBravoWeapons.Mount(name, transform, new Vector3(0, -.018f, -.117f), .84f);
        if (!visual) return;

        Transform importedMagazine = CastleBravoWeapons.Part(visual, name + "_Mag");
        if (!importedMagazine)
        {
            Destroy(visual.gameObject);
            return;
        }

        bool visible = model.activeSelf;
        if (muzzleFlash.transform.IsChildOf(model.transform)) muzzleFlash.transform.SetParent(transform, true);
        model.SetActive(false);
        model = visual.gameObject;
        magazine = importedMagazine;
        magazineRest = magazine.localPosition;
        Renderer magazineSurface = magazine.GetComponentInChildren<Renderer>(true);
        magazineSeat = transform.InverseTransformPoint(magazineSurface ? magazineSurface.bounds.center : magazine.position);
        triggerContact = new Vector3(.01f, -.081f, -.161f);
        gripContact = new Vector3(-.02f, .004f, .162f);
        supportHand = gripContact;
        sightContact = new Vector3(0, name == "AR_W" ? .111f : .087f, -.104f);

        Transform barrel = CastleBravoWeapons.Part(visual, name + "_Barrel");
        if (barrel && barrel.GetComponentInChildren<Renderer>() is Renderer surface)
        {
            Vector3 axis = transform.forward;
            Vector3 extents = surface.bounds.extents;
            float length = Vector3.Dot(extents, new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z)));
            muzzleFlash.transform.position = surface.bounds.center + axis * length;
        }

        model.SetActive(visible);
        castleBravoModel = true;
    }

    internal void UseRiggedGlove()
    {
        if (reloadMagazine == null)
            return;

        foreach (string part in new[] { "Support glove", "Sleeve" })
        {
            Transform oldProp = reloadMagazine.Find(part);
            if (oldProp != null)
                oldProp.gameObject.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        float now = Time.time;
        if (muzzleFlash.activeSelf && now >= flashEndsAt)
            muzzleFlash.SetActive(false);

        if (reloading && now >= reloadEndsAt)
        {
            int roundsTransferred = Mathf.Min(MagazineSize - loadedRounds, reserveRounds);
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
            if (reload.WasPressedThisFrame() && reserveRounds > 0 && loadedRounds < MagazineSize)
            {
                burstRemaining = 0;
                reloading = true;
                reloadDuration = settings.reloadSeconds * (FastReload ? .75f : 1f);
                reloadEndsAt = now + reloadDuration;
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
        float phase = reloading ? Mathf.Clamp01(1f - (reloadEndsAt - now) / reloadDuration) : 0f;
        float reloadPose = Ease(phase, 0f, .19f) * (1f - Ease(phase, .78f, 1f));
        float sprintPose = Mathf.SmoothStep(0, 1, sprintBlend) * (1f - reloadPose);
        float seatKick = Ease(phase, .62f, .67f) * (1f - Ease(phase, .67f, .77f));
        float sway = Time.time * Mathf.Lerp(4.5f, 12f, sprintBlend);
        float motion = Mathf.Clamp01(player.MoveSpeed / 6f) * (1f - reloadPose);
        Vector3 bob = new Vector3(Mathf.Sin(sway) * .013f, -Mathf.Abs(Mathf.Cos(sway)) * .021f, 0) * motion;
        transform.localPosition = restPosition + new Vector3(.07f * sprintPose + .043f * reloadPose,
            -.245f * sprintPose - .045f * reloadPose + .023f * seatKick,
            -modelOffset - .05f * sprintPose + .044f * reloadPose) + bob;
        transform.localRotation = restRotation * Quaternion.Euler(29f * sprintPose - 26f * reloadPose - 3f * seatKick,
            -14f * reloadPose, -13f * sprintPose + 34f * reloadPose - 5f * seatKick);
        aim ??= player.FindGameplayAction("Aim");
        bool reflex = Attachments?.Has(3) == true;
        StoreSights.Align(transform, transform.parent, reflex ? Attachments.Sight : sightContact,
            equipped && player.HasGameplayControl && !reloading && !player.IsSprinting && aim.IsPressed(), ref aimWeight, reflex ? 18.75f : 15f);
        AnimateMagazine(phase);
    }

    private void AnimateMagazine(float phase)
    {
        Vector3 bottom = magazineSeat + new Vector3(-.025f, -.055f, 0f);
        Vector3 clear = bottom + new Vector3(-.18f, -.20f, -.035f);
        Vector3 receiver = new(-.047f, .060f, -.025f);
        float swap = Ease(phase, .37f, .66f);
        Vector3 insertion = Vector3.Lerp(clear, bottom, swap);
        supportHand = phase switch
        {
            < .22f => Vector3.Lerp(gripContact, bottom, Ease(phase, .06f, .22f)),
            < .37f => Vector3.Lerp(bottom, clear, Ease(phase, .22f, .37f)),
            < .66f => insertion,
            < .84f => Vector3.Lerp(bottom, receiver, Ease(phase, .69f, .81f)),
            _ => Vector3.Lerp(receiver, gripContact, Ease(phase, .84f, .99f))
        };
        if (magazine != null)
            magazine.gameObject.SetActive(!reloading || phase < .27f || phase >= .66f);
        if (castleBravoModel)
        {
            float outAmount = Ease(phase, .16f, .37f) * (1f - Ease(phase, .37f, .66f));
            magazine.gameObject.SetActive(true);
            magazine.localPosition = magazineRest + Vector3.down * (.24f * outAmount);
            if (reloadMagazine) reloadMagazine.gameObject.SetActive(false);
            return;
        }
        if (reloadMagazine != null)
        {
            bool visible = equipped && phase >= .37f && phase < .66f;
            reloadMagazine.gameObject.SetActive(visible);
            if (visible)
            {
                reloadMagazine.localPosition = insertion + new Vector3(.025f, .023f, 0f);
                reloadMagazine.localRotation = Quaternion.Euler(Mathf.Lerp(-28f, 0f, swap), 0, 0);
            }
        }
    }

    private static float Ease(float phase, float start, float end) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, phase));

    private void Fire(float now)
    {
        CombatAudio.Play(CombatAudio.Cue.Shot, .68f);
        loadedRounds--;
        nextShotAt = now + 60f / settings.roundsPerMinute;
        Transform view = transform.parent;
        float range = settings.range * (Attachments?.Has(2) == true ? 1.1f : 1f);
        if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var robot = hit.collider.GetComponentInParent<StationRobot>();
            if (robot) robot.Hit(hit.point);
            for (int i = 0; i < 5; i++)
            {
                var spark = new ParticleSystem.EmitParams
                {
                    startColor = robot ? new Color(1f,.54f,.11f) : Color.white,
                    position = hit.point + hit.normal * 0.035f,
                    velocity = hit.normal * 2.4f + Random.insideUnitSphere * 1.5f,
                    startLifetime = 0.13f,
                    startSize = 0.048f
                };
                impacts.Emit(spark, 1);
            }
        }
        Vector3 origin = muzzleFlash.transform.position;
        if (Attachments?.Has(2) == true) origin += transform.forward*.12f;
        else if (Attachments?.Has(0) == true) origin += transform.forward*.065f;
        player.ShotFeedback(origin,hit.collider ? hit.point : view.position+view.forward*range);
        player.AddPitchKick(settings.pitchKick * (Attachments?.Has(0) == true ? .85f : 1f));
        modelOffset = Mathf.Min(0.09f, modelOffset + settings.modelKick * (Attachments?.Has(1) == true ? .8f : 1f));
        // Reuse one flash instance for this muzzle.
        muzzleFlash.SetActive(true);
        flashEndsAt = now + FlashSeconds;
    }
}
