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
    private GUIStyle interaction;
    private EquipmentPortraits equipmentPortraits;
    private GUIStyle heading;
    private static readonly Color Accent = new(0.95f, 0.67f, 0.36f);
    private static readonly Color Muted = new(0.80f, 0.88f, 0.89f);
    private static readonly string[] ClassNames = { "Grunt", "Trooper", "Doc", "Scavenger", "Wrecker", "Patch" };
    private GUIStyle description;
    private GUIStyle ammo;
    private bool customize;

    private void Start()
    {
        baseFov = view.fieldOfView;
        zoomFov = 2f * Mathf.Atan(Mathf.Tan(baseFov * Mathf.Deg2Rad / 2f) / 1.17f) * Mathf.Rad2Deg;
        aim = movement.FindGameplayAction("Aim");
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
        equipmentPortraits = new EquipmentPortraits(grunt, trooper);
        grunt.rifle.UseRiggedGlove();
        trooper.rifle.UseRiggedGlove();
        SelectClass(0);
        movement.SetClassSelection(true);
    }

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
        else if (menuKey.WasPressedThisFrame())
        {
            Equip(0);
            ShowKit(activeKit, false);
            movement.SetClassSelection(true);
            SelectClass(Array.FindIndex(roster, entry => entry.character == activeKit.character));
        }
        else if (movement.HasGameplayControl)
        {
            if (activeKit != null)
                salvage.Update(activeKit.rifle);
            if (rifleKey.WasPressedThisFrame())
                Equip(0);
            else if (utilityKey.WasPressedThisFrame())
                Equip(1);
            else if (knifeKey.WasPressedThisFrame())
                Equip(2);
        }

        bool zoom = movement.HasGameplayControl && activeKit != null && slot == 0 &&
            !movement.IsSprinting && aim.IsPressed();
        view.fieldOfView = Mathf.Lerp(view.fieldOfView, zoom ? zoomFov : baseFov,
            1f - Mathf.Exp(-15f * Time.deltaTime));

        if (movement.HasGameplayControl && slot != 0 && activeKit != null && selectionDraw < 1f)
        {
            selectionDraw = Mathf.MoveTowards(selectionDraw, 1f, Time.deltaTime * 5f);
            Transform prop = slot == 1 ? activeKit.utility : activeKit.knife;
            prop.localPosition = propRest - Vector3.up * (0.27f * (1f - Mathf.SmoothStep(0f, 1f, selectionDraw)));
        }
    }

    private void LateUpdate()
    {
        if (activeKit != null && !movement.SelectingClass)
            activeKit.character.GetComponent<OperatorUniform>().PosePlayer(
                slot == 0 ? activeKit.rifle : null, slot == 0 ? null : slot == 1 ? activeKit.utility : activeKit.knife);
    }

    private void OnDestroy()
    {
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
        salvage.BindRack(activeKit.character.GetComponent<OperatorUniform>());
        activeKit.rifle.SetReloadGloveColor(selected == 2 ? DocGloves.Purple : null);
        slot = 0;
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

        if (slot != 0)
        {
            Transform previous = slot == 1 ? activeKit.utility : activeKit.knife;
            previous.localPosition = propRest;
        }
        slot = next;
        activeKit.rifle.SetEquipped(slot == 0);
        activeKit.utility.gameObject.SetActive(slot == 1);
        activeKit.knife.gameObject.SetActive(slot == 2);
        if (slot != 0)
        {
            Transform prop = slot == 1 ? activeKit.utility : activeKit.knife;
            propRest = prop.localPosition;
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
        ammo ??= new GUIStyle(GUI.skin.label) { fontSize = 27, alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };

        if (movement.SelectingClass)
        {
            DrawMenu();
            return;
        }

        if (movement.Health == 0)
        {
            var message = new GUIStyle(description) { alignment = TextAnchor.MiddleCenter, fontSize = 23 };
            Paint(new Rect(0,0,Screen.width,Screen.height), new Color(0.075f,0.024f,0.026f,.71f));
            Text(new Rect(0,Screen.height*.37f,Screen.width,96), "Operator down  ·  Press Enter to restart", message, Color.white);
            return;
        }
        if (!movement.HasGameplayControl || activeKit == null)
            return;
        DrawWaveHud();

        float x = Mathf.Floor(Screen.width / 2f);
        float y = Mathf.Floor(Screen.height / 2f);
        Paint(new Rect(x - 7, y, 4, 1), Color.white);
        Paint(new Rect(x + 4, y, 4, 1), Color.white);
        Paint(new Rect(x, y - 7, 1, 4), Color.white);
        Paint(new Rect(x, y + 4, 1, 4), Color.white);
        if (activeKit != null)
        {
            interaction ??= new GUIStyle(description) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            var balance = new Rect(28, Screen.height - 73, 220, 43);
            Paint(balance, new Color(0.045f, 0.06f, 0.07f, 0.73f));
            Text(balance, salvage.Balance, interaction, Accent);
            if (!string.IsNullOrEmpty(salvage.Prompt))
            {
                float width = interaction.CalcSize(new GUIContent(salvage.Prompt)).x + 32;
                var prompt = new Rect(x - width / 2, y + 32, width, 36);
                Paint(prompt, new Color(0.045f, 0.06f, 0.07f, 0.88f));
                Text(prompt, salvage.Prompt, interaction, Color.white);
            }
        }
        if (slot == 0)
        {
            var panel = new Rect(Screen.width - 173, Screen.height - 73, 145, 43);
            Paint(panel, new Color(0.045f, 0.06f, 0.07f, 0.73f));
            var label = new Rect(panel.x + 3, panel.y, panel.width - 12, panel.height);
            string count = activeKit.rifle.IsReloading ? "Reloading" : $"{activeKit.rifle.LoadedRounds} / {activeKit.rifle.ReserveRounds}";
            GUI.Label(label, count, ammo);
        }
    }

    private void DrawWaveHud()
    {
        interaction ??= new GUIStyle(description) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
        var healthBar = new Rect(28, Screen.height - 115, 220, 30);
        Paint(healthBar, new Color(.04f,.055f,.06f,.89f));
        Paint(new Rect(healthBar.x, healthBar.yMax - 3, healthBar.width * movement.Health / 100f, 3),
            movement.Health > 35 ? Accent : new Color(.95f,.26f,.18f));
        Text(healthBar, $"{movement.Health} HEALTH", interaction, Color.white);
        if (!waves) return;
        var bar = new Rect(Screen.width / 2f - 150, 24, 300, 43);
        Paint(bar, new Color(.04f,.055f,.06f,.9f));
        if (waves.Wave == 0)
        {
            Text(bar, "WAVE 1   ·   Reach the street", interaction, Color.white);
            return;
        }
        int defeated = waves.WaveSize - waves.Remaining;
        string status = waves.Remaining == 0 ? (waves.Wave == waves.WaveCount ? "All waves cleared" : "Wave cleared") :
            $"WAVE {waves.Wave} / {waves.WaveCount}   ·   {defeated} / {waves.WaveSize} defeated";
        Text(bar, status, interaction, Color.white);
        Paint(new Rect(bar.x + 10, bar.yMax - 8, (bar.width - 20) * ((float)defeated / Mathf.Max(1, waves.WaveSize)), 3), Accent);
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
