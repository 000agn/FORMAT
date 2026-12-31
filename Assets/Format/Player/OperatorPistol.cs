using UnityEngine;
using UnityEngine.InputSystem;

internal sealed class OperatorPistol
{
    private readonly Transform model, eye, slide, magazine;
    private readonly GruntController player;
    private readonly InputAction fire, reload;
    private readonly Vector3 slideRest, magazineRest;
    private readonly float visualScale = 1f;
    private readonly Vector3 aimSight = new(0,.070f,-.01f);
    private readonly Vector3 rest = new(.115f,-.192f,.395f);
    private float nextShot, ready, recoil, aimWeight;
    private bool waitingRelease, emptyReload;
    private float reloadStart, reloadDuration, previousPhase;
    internal Vector3 SupportPoint { get; private set; }
    internal int Loaded { get; private set; } = 12;
    internal int Reserve { get; private set; } = 48;
    internal bool IsReloading => ready > 0;
    internal Transform Model => model;

    internal OperatorPistol(Camera camera, GruntController player, Material template)
    {
        this.player = player;
        eye = camera.transform;
        fire = player.FindGameplayAction("Fire");
        reload = player.FindGameplayAction("Reload");
        model = new GameObject("Shared pistol").transform;
        model.SetParent(eye, false);
        model.localPosition = rest;
        Transform imported = CastleBravoWeapons.Mount("Pistol_R", model, new Vector3(0, .003f, .002f), .73f);
        if (imported)
        {
            slide = CastleBravoWeapons.Part(imported, "Pistol_R_Bolt");
            magazine = CastleBravoWeapons.Part(imported, "Pistol_R_Mag");
            if (slide && magazine)
            {
                slideRest = slide.localPosition;
                magazineRest = magazine.localPosition;
                visualScale = .73f;
                Transform marker = CastleBravoWeapons.Part(imported,"SightCenter");
                aimSight = marker ? model.InverseTransformPoint(marker.position) : new Vector3(0, .061f, -.025f);
                SetVisible(false);
                return;
            }
            imported.gameObject.SetActive(false);
            Object.Destroy(imported.gameObject);
        }
        var steel = new Material(template);
        steel.SetTexture("_BaseMap", Texture2D.whiteTexture);
        steel.SetColor("_BaseColor", new Color(.22f,.25f,.28f));
        var polymer = new Material(steel);
        polymer.SetColor("_BaseColor", new Color(.075f,.085f,.095f));
        var owner = model.gameObject.AddComponent<PistolMaterialOwner>();
        owner.Materials = new[] { steel, polymer };
        owner.Profile = BuildBeveledProfile();
        slide = Block("Slide", new(0,.035f,.043f),new(.038f,.034f,.168f),steel);
        Block("Frame", new(0,.006f,.035f),new(.045f,.029f,.157f),polymer);
        Block("Grip", new(0,-.048f,-.018f),new(.046f,.108f,.056f),polymer, -13);
        magazine = Block("Magazine floor", new(0,-.102f,-.007f),new(.05f,.012f,.058f),steel);
        Block("Trigger guard", new(0,-.039f,.038f),new(.039f,.014f,.063f),polymer);
        Transform inset = Block("Muzzle inset", new(0,.037f,.128f),new(.022f,.019f,.004f),polymer);
        inset.SetParent(slide, true);
        for (int i = 0; i < 5; i++)
        {
            Transform serration = Block("Slide serration", new(0,.035f,-.027f+i*.006f),new(.039f,.019f,.002f),polymer, -12f);
            serration.SetParent(slide, true);
        }
        Block("Guard front", new(0,-.022f,.066f),new(.036f,.036f,.012f),polymer, -16f);
        Block("Front sight", new(0,.057f,.107f),new(.012f,.012f,.016f),polymer);
        Block("Rear sight", new(0,.056f,-.011f),new(.030f,.013f,.011f),polymer);
        slideRest = slide.localPosition;
        magazineRest = magazine.localPosition;
        SetVisible(false);

        Transform Block(string name, Vector3 center, Vector3 size, Material material, float pitch = 0)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(model, false);
            part.transform.SetLocalPositionAndRotation(center, Quaternion.Euler(pitch,0,0));
            part.transform.localScale = size;
            part.GetComponent<Collider>().enabled = false;
            part.GetComponent<MeshFilter>().sharedMesh = owner.Profile;
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part.transform;
        }
    }

    private static Mesh BuildBeveledProfile()
    {
        Vector2[] outline = { new(-.5f,-.29f), new(-.31f,-.5f), new(.31f,-.5f), new(.5f,-.29f),
            new(.5f,.29f), new(.31f,.5f), new(-.31f,.5f), new(-.5f,.29f) };
        var vertices = new System.Collections.Generic.List<Vector3>();
        Vector3 Point(int index, float depth) => new(outline[index].x, outline[index].y, depth);
        for (int i = 0; i < outline.Length; i++)
        {
            int next = (i + 1) % outline.Length;
            Vector3 a = Point(i,-.5f), b = Point(next,-.5f), c = Point(next,.5f), d = Point(i,.5f);
            vertices.AddRange(new[] { a,b,c, a,c,d, new Vector3(0,0,-.5f),b,a, new Vector3(0,0,.5f),d,c });
        }
        var mesh = new Mesh { name = "Sidearm beveled profile" };
        mesh.SetVertices(vertices);
        var indices = new int[vertices.Count];
        for (int i = 0; i < indices.Length; i++) indices[i] = i;
        mesh.triangles = indices;
        mesh.RecalculateNormals();
        return mesh;
    }

    internal void SetVisible(bool visible)
    {
        model.gameObject.SetActive(visible);
        SupportPoint = model.TransformPoint(new Vector3(-.025f, -.053f, .005f));
        waitingRelease = true;
        ready = 0;
    }

    internal void Transfer(int rounds) => Reserve = Mathf.Max(0, Reserve + rounds);

    internal void Update(bool aim)
    {
        float now = Time.time;
        if (!fire.IsPressed()) waitingRelease = false;
        if (ready > 0 && now >= ready)
        {
            int rounds = Mathf.Min(12 - Loaded, Reserve);
            Loaded += rounds;
            Reserve -= rounds;
            ready = 0;
        }
        if (!player.IsSprinting && ready == 0)
        {
            if (reload.WasPressedThisFrame() && Loaded < 12 && Reserve > 0)
            {
                emptyReload = Loaded == 0;
                reloadStart = now;
                reloadDuration = emptyReload ? 1.43f : 1.12f;
                ready = now + reloadDuration;
                previousPhase = 0;
            }
            else if (fire.WasPressedThisFrame() && !waitingRelease && Loaded > 0 && now >= nextShot)
                Fire(now);
        }
        recoil = Mathf.MoveTowards(recoil, 0, Time.deltaTime * 10);
        float progress = ready == 0 ? 0f : Mathf.Clamp01((now - reloadStart) / reloadDuration);
        float phase = Mathf.SmoothStep(0, 1, (progress - .10f) / .23f) *
            (1f - Mathf.SmoothStep(0, 1, (progress - .67f) / .26f));
        float initialDip = Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress / .26f));
        float magTravel = Mathf.SmoothStep(0, 1, (progress - .16f) / .15f) *
            (1f - Mathf.SmoothStep(0, 1, (progress - .43f) / .23f));
        magazine.localPosition = magazineRest - Vector3.up * (magTravel * .22f / visualScale);
        bool slideReleased = progress >= .82f;
        slide.localPosition = slideRest - Vector3.forward * ((Loaded == 0 && !slideReleased ? .035f : recoil * .024f) / visualScale);
        if (ready > 0)
        {
            if (previousPhase < .22f && progress >= .22f) CombatAudio.Play(CombatAudio.Cue.MagazineClick, .29f);
            if (previousPhase < .66f && progress >= .66f) CombatAudio.Play(CombatAudio.Cue.MagazineClick, .48f);
            if (emptyReload && previousPhase < .82f && slideReleased) CombatAudio.Play(CombatAudio.Cue.SlideClick, .43f);
            previousPhase = progress;
        }
        float sprint = player.IsSprinting ? 1f : 0f;
        model.localPosition = rest + new Vector3(.08f*phase + .019f*sprint, .025f*phase - .075f*initialDip - .12f*sprint, -.052f*recoil - .04f*phase);
        model.localRotation = Quaternion.Euler(-3f - 15f*recoil - 52f*phase + 23f*sprint + 20f*initialDip, -5f - 23f*phase, -4f + 19f*phase);
        Vector3 brace = new(-.025f, -.053f, .005f);
        Vector3 swap = model.InverseTransformPoint(magazine.position) + new Vector3(-.034f, -.04f, .018f);
        float handDrop = Mathf.SmoothStep(0, 1, (progress - .19f) / .13f) *
            (1f - Mathf.SmoothStep(0, 1, (progress - .43f) / .13f));
        float grab = Mathf.SmoothStep(0, 1, progress / .13f) *
            (1f - Mathf.SmoothStep(0, 1, (progress - .67f) / .15f));
        Vector3 feed = Vector3.Lerp(model.TransformPoint(swap),
            eye.TransformPoint(new Vector3(-.15f,-.64f,.27f)), handDrop);
        StoreSights.Align(model, eye, aimSight, aim && !IsReloading && !player.IsSprinting, ref aimWeight);
        if (!IsReloading) feed = model.TransformPoint(swap);
        SupportPoint = Vector3.Lerp(model.TransformPoint(brace), feed, grab);
    }

    private void Fire(float now)
    {
        Loaded--;
        nextShot = now + .23f;
        recoil = 1;
        CombatAudio.Play(CombatAudio.Cue.Shot, .43f);
        if (Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, 62f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            hit.collider.GetComponentInParent<StationRobot>()?.Hit(hit.point);
        player.ShotFeedback(model.TransformPoint(0,.037f,.13f),hit.collider ? hit.point : eye.position+eye.forward*62);
        player.AddPitchKick(.35f);
    }
}

internal sealed class PistolMaterialOwner : MonoBehaviour
{
    internal Material[] Materials;
    internal Mesh Profile;
    private void OnDestroy()
    {
        if (Materials == null) return;
        foreach (var material in Materials) Destroy(material);
        Destroy(Profile);
    }
}
