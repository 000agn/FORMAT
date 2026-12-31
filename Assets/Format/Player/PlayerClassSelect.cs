using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(30)]
public sealed class PlayerClassSelect : MonoBehaviour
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
    private GUIStyle interaction;
    private EquipmentPortraits equipmentPortraits;
    private GUIStyle eyebrow;
    private GUIStyle heading;
    private static readonly Color Accent = new(0.95f, 0.67f, 0.36f);
    private static readonly Color Muted = new(0.80f, 0.88f, 0.89f);
    private static readonly string[] ClassNames = { "Grunt", "Trooper", "Doc", "Scavenger", "Wrecker", "Patch" };
    private GUIStyle description;
    private GUIStyle ammo;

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
        GameObject doc = Operator(grunt.character, "Doc", 13);

        GameObject scavenger = Operator(trooper.character, "Scavenger", 23);
        GameObject wrecker = Operator(grunt.character, "Wrecker", 37);
        GameObject patch = Operator(trooper.character, "Patch", 47);
        Uniform(grunt.character, 7);
        Uniform(trooper.character, 11);
        roster = new[] { grunt, trooper, DefaultKit(doc), DefaultKit(scavenger), DefaultKit(wrecker), DefaultKit(patch) };
        salvage = new RamSalvage(movement, view, scavenger.GetComponent<OperatorUniform>());
        portrait = new LoadoutPortrait(Array.ConvertAll(roster, kit => kit.character));
        equipmentPortraits = new EquipmentPortraits(grunt, trooper);
        grunt.rifle.UseRiggedGlove();
        trooper.rifle.UseRiggedGlove();
        SelectClass(0);
        movement.SetClassSelection(true);
    }

    private void Update()
    {
        if (movement.SelectingClass)
            UpdateClassMenu();
        else if (menuKey.WasPressedThisFrame())
        {
            Equip(0);
            ShowKit(activeKit, false);
            movement.SetClassSelection(true);
            SelectClass(Array.IndexOf(roster, activeKit));
        }
        else if (movement.HasGameplayControl)
        {
            if (activeKit == roster[3])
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
    }

    private void SelectClass(int index)
    {
        selected = index;
        portrait.Show(index);
        if (index == 3)
            portrait.ShowRam(index, salvage.Count);
        equipmentPortraits.Show(roster[index] == trooper);
    }

    private void UpdateClassMenu()
    {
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
        if (Mouse.current?.leftButton.wasPressedThisFrame == true)
        {
            Vector2 point = Mouse.current.position.ReadValue();
            point = new Vector2(point.x, Screen.height - point.y) / MenuScale;
            for (int i = 0; i < ClassNames.Length; i++)
            {
                if (ClassRow(i).Contains(point))
                    SelectClass(i);
            }
            confirm |= DeployButton.Contains(point);
        }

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
        portrait.Hide();
        equipmentPortraits.Hide();
        activeKit = kit;
        ShowKit(kit, true);
        kit.rifle.SetReloadGloveColor(selected == 2 ? DocGloves.Purple : null);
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

    private static GameObject Operator(GameObject source, string name, int seed)
    {
        GameObject model = Instantiate(source, source.transform.parent, false);
        model.name = name;
        Uniform(model, seed);
        return model;
    }

    private static void Uniform(GameObject model, int seed)
    {
        model.AddComponent<OperatorUniform>().Apply(seed);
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
    private static Rect ClassRow(int index) => new(54, 167 + index * 44, 238, 39);
    private static Rect DeployButton => new(MenuWidth - 330, MenuHeight - 105, 276, 48);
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

        if (!movement.HasGameplayControl || activeKit == null)
            return;

        float x = Mathf.Floor(Screen.width / 2f);
        float y = Mathf.Floor(Screen.height / 2f);
        Paint(new Rect(x - 7, y, 4, 1), Color.white);
        Paint(new Rect(x + 4, y, 4, 1), Color.white);
        Paint(new Rect(x, y - 7, 1, 4), Color.white);
        Paint(new Rect(x, y + 4, 1, 4), Color.white);
        if (activeKit == roster[3])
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

    private void DrawMenu()
    {
        eyebrow ??= new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold };
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(MenuScale, MenuScale, 1));

        float right = MenuWidth - 330;
        float previewX = 310;
        float previewWidth = right - previewX - 22;
        bool usesTrooperKit = roster[selected] == trooper;
        string outfit = selected switch
        {
            1 => "Mid-range specialist",
            2 => "Combat medic · purple gloves",
            3 => "Collect RAM with E. Trade it or upgrade your rifle at the Safe House.",
            4 => "Demolition specialist · black armour",
            5 => "Field technician · electronics pack",
            _ => "Close-range assault"
        };
        Rect preview = new(previewX, 106, previewWidth, MenuHeight - 198);
        Paint(new Rect(0, 0, MenuWidth, MenuHeight), new Color(0.043f, 0.063f, 0.068f));
        Paint(new Rect(54, 81, MenuWidth - 108, 1), new Color(0.22f, 0.31f, 0.32f));
        Text(new Rect(54, 28, 190, 34), "FORMAT", heading, Accent);
        Text(new Rect(MenuWidth - 245, 34, 191, 26), "LONDON LINE", eyebrow, Muted);
        Paint(preview, new Color(0.087f, 0.125f, 0.125f));
        GUI.DrawTexture(preview, portrait.Texture, ScaleMode.ScaleToFit);
        Text(new Rect(preview.center.x - 61, preview.yMax + 7, 180, 25), "Q / E  Rotate", description, Muted);

        Text(new Rect(54, 107, 242, 60), "Choose operator", heading, Color.white);
        for (int i = 0; i < ClassNames.Length; i++)
        {
            Rect row = ClassRow(i);
            bool current = selected == i;
            Paint(row, current ? new Color(0.24f, 0.23f, 0.18f) : new Color(0.09f, 0.133f, 0.139f));
            if (current)
                Paint(new Rect(row.x, row.y, 4, row.height), Accent);
            Text(new Rect(row.x + 15, row.y + 7, 22, 26), (i + 1).ToString(), eyebrow, current ? Accent : Muted);
            Text(new Rect(row.x + 44, row.y + 4, row.width - 55, 39), ClassNames[i], description, Color.white);
        }
        Text(new Rect(54, 453, 239, 62), outfit, description, Muted);
        Text(new Rect(54, MenuHeight - 90, 250, 25), "↑ / ↓  Browse    ·    1–6  Select", description, Muted);

        Text(new Rect(right, 111, 276, 23), usesTrooperKit ? "TROOPER KIT" : "STANDARD KIT", eyebrow, Accent);
        Text(new Rect(right, 136, 276, 61), ClassNames[selected], heading, Color.white);
        Equipment(right, 188, "PRIMARY", 0);
        Equipment(right, 307, "UTILITY", 1);
        Equipment(right, 426, "MELEE", 2);
        Rect deploy = DeployButton;
        Paint(deploy, Accent);
        Text(new Rect(deploy.x + 13, deploy.y + 7, 156, 32), activeKit == null ? "Deploy" : "Confirm class", description, new Color(0.10f, 0.073f, 0.04f));
        Text(new Rect(deploy.xMax - 70, deploy.y + 14, 62, 24), "ENTER", eyebrow, new Color(0.10f, 0.073f, 0.04f));
        GUI.matrix = old;
    }

    private void Equipment(float x, float y, string category, int index)
    {
        var tile = new Rect(x, y, 276, 105);
        Paint(tile, new Color(0.11f, 0.16f, 0.17f));
        GUI.DrawTexture(new Rect(x + 1, y + 21, 274, 83), equipmentPortraits[index], ScaleMode.ScaleToFit);
        Text(new Rect(x + 10, y + 3, 193, 20), category, eyebrow, Muted);
        Text(new Rect(x + 249, y + 3, 23, 20), (index + 1).ToString(), eyebrow, Accent);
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
