using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(30)]
public sealed partial class PlayerClassSelect : MonoBehaviour
{
    [Serializable]
    public sealed class Kit
    {
        public GameObject character;
        public GruntRifle rifle;
        public Transform utility;
        public Transform knife;
    }

    [SerializeField] private GruntController movement;
    [SerializeField] private Camera view;
    [SerializeField] private Kit grunt;
    [SerializeField] private Kit trooper;

    private InputAction aim;
    private InputAction rifleKey;
    private InputAction utilityKey;
    private InputAction knifeKey;
    private InputAction menuKey;
    private Kit activeKit;
    private int slot;
    private float baseFov;
    private float zoomFov;
    private float selectionDraw = 1f;
    private Vector3 propRest;
    private int selected;
    private Kit[] roster;
    private LoadoutPortrait portrait;
    private RamSalvage salvage;
    private LondonLineWaves waves;
    private EquipmentPortraits equipmentPortraits;
    private OperatorPistol pistol;
    private GUIStyle heading;
    private static readonly Color Accent = new(0.95f, 0.67f, 0.36f);
    private static readonly Color Muted = new(0.80f, 0.88f, 0.89f);
    private static readonly string[] ClassNames = { "Grunt", "Trooper", "Doc", "Scavenger", "Wrecker", "Patch" };
    private GUIStyle description;
    private bool customize;

    private void Start()
    {
        baseFov = view.fieldOfView;
        zoomFov = 2f * Mathf.Atan(Mathf.Tan(baseFov * Mathf.Deg2Rad / 2f) / 1.17f) * Mathf.Rad2Deg;
        aim = movement.FindGameplayAction("Aim");
        useTool = movement.FindGameplayAction("Fire");
        rifleKey = movement.FindGameplayAction("EquipRifle");
        utilityKey = movement.FindGameplayAction("EquipUtility");
        knifeKey = movement.FindGameplayAction("EquipKnife");
        menuKey = movement.FindGameplayAction("ClassMenu");
        ShowKit(grunt, false);
        ShowKit(trooper, false);
        StoreBodySources();
        GameObject doc = Operator(grunt.character, "Doc", 13, GetBody(2));

        GameObject scavenger = Operator(trooper.character, "Scavenger", 23, GetBody(3));
        GameObject wrecker = Operator(grunt.character, "Wrecker", 37, GetBody(4));
        GameObject patch = Operator(trooper.character, "Patch", 47, GetBody(5));
        Uniform(grunt.character, 7, GetBody(0));
        Uniform(trooper.character, 11, GetBody(1));
        roster = new[] { grunt, trooper, DefaultKit(doc), DefaultKit(scavenger), DefaultKit(wrecker), DefaultKit(patch) };
        LoadArmoryChoices();
        salvage = new RamSalvage(movement, view, scavenger.GetComponent<OperatorUniform>());
        waves = FindAnyObjectByType<LondonLineWaves>();
        portrait = new LoadoutPortrait(Array.ConvertAll(roster, kit => kit.character));

        pistol = new OperatorPistol(view, movement, grunt.rifle.PortraitModel.GetComponentInChildren<MeshRenderer>(true).sharedMaterial);
        grunt.rifle.PrepareRifle("AR_W");
        trooper.rifle.PrepareRifle("AR_X");
        equipmentPortraits = new EquipmentPortraits(grunt, trooper, pistol.Model.gameObject);
        grunt.rifle.UseRiggedGlove();
        trooper.rifle.UseRiggedGlove();
        SelectClass(0);
        movement.SetClassSelection(true);
    }

    private bool gunsmith;
    private void Update()
    {
        if (movement.Health == 0)
        {
            if (Keyboard.current?.enterKey.wasPressedThisFrame == true)
                UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex);
            return;
        }
        if (movement.SelectingClass)
            UpdateClassMenu();
        else if (menuKey.WasPressedThisFrame() || (salvage.AtBench && Keyboard.current?.bKey.wasPressedThisFrame == true))
        {
            Equip(0);
            ShowKit(activeKit, false);
            movement.SetClassSelection(true);
            SelectClass(Array.FindIndex(roster, entry => entry.character == activeKit.character));
            gunsmith = salvage.AtBench;
            if (gunsmith)
            {
                OpenAppearance(true);
                appearanceSlot = ArmoryStart;
            }
        }
        else if (movement.HasGameplayControl)
        {
            if (activeKit != null)
                salvage.Update(activeKit.rifle, PackRamLimit, Mathf.Max(0, AmmoLimit - CarriedRounds));
            if (rifleKey.WasPressedThisFrame())
                Equip(0);
            else if (utilityKey.WasPressedThisFrame())
                Equip(3);
            else if (knifeKey.WasPressedThisFrame())
                Equip(2);
            else if (Keyboard.current?.digit4Key.wasPressedThisFrame == true)
                Equip(1);
            if (slot == 3) pistol.Update(aim.IsPressed());
            else UseHeldItem();
        }

        bool zoom = movement.HasGameplayControl && activeKit != null && ((slot == 0 && !activeKit.rifle.IsReloading) ||
            (slot == 3 && !pistol.IsReloading)) &&
            !movement.IsSprinting && aim.IsPressed();
        view.fieldOfView = Mathf.Lerp(view.fieldOfView, zoom ? zoomFov : baseFov,
            1f - Mathf.Exp(-15f * Time.deltaTime));

        if (movement.HasGameplayControl && (slot == 1 || slot == 2) && activeKit != null && selectionDraw < 1f)
        {
            selectionDraw = Mathf.MoveTowards(selectionDraw, 1f, Time.deltaTime * 5f);
            Transform prop = slot == 1 ? activeKit.utility : activeKit.knife;
            prop.localPosition = propRest - Vector3.up * (0.27f * (1f - Mathf.SmoothStep(0f, 1f, selectionDraw)));
        }
    }

    private void LateUpdate()
    {
        UpdateHud();
        if (activeKit != null && !movement.SelectingClass)
            activeKit.character.GetComponent<OperatorUniform>().PosePlayer(
                slot == 0 ? activeKit.rifle : null, slot == 0 ? null : slot == 1 ? activeKit.utility : slot == 2 ? activeKit.knife : pistol.Model,
                movement.MoveSpeed, slot == 2, view.transform, Time.time - salvage.PickupTime, slot == 3 ? pistol : null);
    }

    private void OnDestroy()
    {
        if (hud) Destroy(hud.gameObject);
        portrait?.Dispose();
        equipmentPortraits?.Dispose();
        if (screenFade != null) Destroy(screenFade);
        if (slotIcons != null) foreach (var icon in slotIcons) Destroy(icon);
    }

    private void SelectClass(int index)
    {
        if (selected != index)
            portrait.Refresh(selected, roster[selected].character);
        selected = index;
        appearanceSlot = -1;
        portrait.Show(index);
        ShowArmory();
        portrait.ShowRam(index, salvage.Count);
    }

    private void UpdateClassMenu()
    {
        portrait.UpdateFragments(Time.unscaledDeltaTime);
        var keys = Keyboard.current;
        if (keys != null)
        {
            float turn = keys.eKey.ReadValue() - keys.qKey.ReadValue();
            portrait.Rotate(selected, turn * 105f * Time.unscaledDeltaTime);
        }
        if (rifleKey.WasPressedThisFrame())
            SelectClass(0);
        else if (utilityKey.WasPressedThisFrame())
            SelectClass(1);
        else if (knifeKey.WasPressedThisFrame())
            SelectClass(2);
        else if (keys?.digit4Key.wasPressedThisFrame == true)
            SelectClass(3);
        else if (keys?.upArrowKey.wasPressedThisFrame == true)
            SelectClass((selected + roster.Length - 1) % roster.Length);
        else if (keys?.downArrowKey.wasPressedThisFrame == true)
            SelectClass((selected + 1) % roster.Length);

        bool confirm = keys?.enterKey.wasPressedThisFrame == true || keys?.numpadEnterKey.wasPressedThisFrame == true;
        confirm |= UpdateMenuPointer();

        if (keys != null)
        {
            for (int i = 4; i < roster.Length; i++)
            {
                if (keys[(Key)((int)Key.Digit5 + i - 4)].wasPressedThisFrame)
                    SelectClass(i);
            }
        }
        if (confirm)
            Choose(roster[selected]);
    }

    private void Choose(Kit kit)
    {
        PlayerPrefs.Save();
        customize = false;
        appearanceSlot = -1;
        portrait.Refresh(selected, kit.character);
        portrait.Hide();
        equipmentPortraits.Hide();
        activeKit = new Kit
        {
            character = kit.character,
            rifle = ArmoryChoice(0) == 0 ? grunt.rifle : trooper.rifle,
            utility = ArmoryChoice(1) == 0 ? grunt.utility : trooper.utility,
            knife = ArmoryChoice(2) == 0 ? grunt.knife : trooper.knife
        };
        ShowKit(activeKit, true);
        TrimAmmoToPack();
        salvage.BindRack(activeKit.character.GetComponent<OperatorUniform>());
        activeKit.rifle.SetReloadGloveColor(selected == 2 ? DocGloves.Purple : null);
        slot = 0;
        gunsmith = false;
        movement.SetClassSelection(false);
    }

    private Kit DefaultKit(GameObject character) => new()
    {
        character = character,
        rifle = grunt.rifle,
        utility = grunt.utility,
        knife = grunt.knife
    };

    private static GameObject Operator(GameObject source, string name, int seed, int body)
    {
        GameObject model = Instantiate(source, source.transform.parent, false);
        model.name = name;
        Uniform(model, seed, body);
        return model;
    }

    private static void Uniform(GameObject model, int seed, int body)
    {
        model.AddComponent<OperatorUniform>().Apply(seed, body);
    }
    private static void ShowKit(Kit kit, bool visible)
    {
        kit.character.SetActive(visible);
        kit.rifle.SetEquipped(visible);
        kit.utility.gameObject.SetActive(false);
        kit.knife.gameObject.SetActive(false);
    }

    private void Equip(int next)
    {
        if (next == slot)
            return;

        if (slot == 1 || slot == 2)
        {
            Transform previous = slot == 1 ? activeKit.utility : activeKit.knife;
            previous.localPosition = propRest;
            previous.localRotation = propRotation;
        }
        slot = next;
        actionStarted = -10f;
        actionApplied = false;
        activeKit.rifle.SetEquipped(slot == 0);
        pistol.SetVisible(slot == 3);
        activeKit.utility.gameObject.SetActive(slot == 1);
        activeKit.knife.gameObject.SetActive(slot == 2);
        if (slot == 1 || slot == 2)
        {
            Transform prop = slot == 1 ? activeKit.utility : activeKit.knife;
            propRest = prop.localPosition;
            propRotation = prop.localRotation;
            prop.localPosition -= Vector3.up * 0.27f;
            selectionDraw = 0f;
        }
    }

    private static float MenuScale => Mathf.Min(Screen.width / 1200f, Screen.height / 680f);
    private static float MenuWidth => Screen.width / MenuScale;
    private static float MenuHeight => Screen.height / MenuScale;
    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        heading ??= new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold };
        description ??= new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };

        if (movement.SelectingClass)
        {
            DrawMenu();
            return;
        }

        if (movement.Health == 0)
        {
            var message = new GUIStyle(description) { alignment = TextAnchor.MiddleCenter, fontSize = 23 };
            Paint(new Rect(0,0,Screen.width,Screen.height), new Color(0.075f,0.024f,0.026f,.71f));
            Text(new Rect(0,Screen.height*.37f,Screen.width,96), waves && waves.Defeated ? "Vault breached  ·  Press Enter to restart" : "Operator down  ·  Press Enter to restart", message, Color.white);
            return;
        }
        if (!movement.HasGameplayControl || activeKit == null)
            return;


        float x = Mathf.Floor(Screen.width / 2f);
        float y = Mathf.Floor(Screen.height / 2f);
        float hurtFade = 1f - Mathf.Clamp01((Time.time - movement.LastDamage) / .44f);
        if (hurtFade > 0)
        {
            var edge = new Color(.87f,.12f,.08f,hurtFade*.44f);
            Paint(new Rect(0,0,Screen.width,10), edge);
            Paint(new Rect(0,Screen.height-10,Screen.width,10), edge);
            Paint(new Rect(0,0,10,Screen.height), edge);
            Paint(new Rect(Screen.width-10,0,10,Screen.height), edge);
        }
        if (slot == 0 && activeKit.rifle.Aiming && activeKit.rifle.Attachments.Has(3))
            Paint(new Rect(x-1.5f,y-1.5f,3,3),new Color(1,.13f,.05f));
        else
        {
            Paint(new Rect(x - 7, y, 4, 1), Color.white);
            Paint(new Rect(x + 4, y, 4, 1), Color.white);
            Paint(new Rect(x, y - 7, 1, 4), Color.white);
            Paint(new Rect(x, y + 4, 1, 4), Color.white);
        }
        bool kill = StationRobot.LastHitKilled;
        float hitFade = Mathf.Clamp01(1.4f - (Time.time - StationRobot.LastPlayerHit) / (kill ? .18f : .10f));
        if (hitFade > 0)
        {
            var matrix = GUI.matrix;
            var center = new Vector2(x,y);
            var glow = kill ? new Color(1f, .35f, .12f, hitFade) : new Color(1f, 1f, 1f, hitFade);
            if (kill) GUIUtility.ScaleAroundPivot(Vector2.one * 1.35f, center);
            GUIUtility.RotateAroundPivot(45, center);
            Paint(new Rect(x-12,y-1,7,2), glow);
            Paint(new Rect(x+5,y-1,7,2), glow);
            Paint(new Rect(x-1,y-12,2,7), glow);
            Paint(new Rect(x-1,y+5,2,7), glow);
            GUI.matrix = matrix;
        }
    }

    private static void Text(Rect area, string content, GUIStyle style, Color color)
    {
        Color previous = GUI.contentColor;
        GUI.contentColor = color;
        GUI.Label(area, content, style);
        GUI.contentColor = previous;
    }
    private static void Paint(Rect box, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
