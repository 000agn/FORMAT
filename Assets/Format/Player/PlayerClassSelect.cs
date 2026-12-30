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
    private GUIStyle heading;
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
        movement.SetClassSelection(true);
    }

    private void Update()
    {
        if (movement.SelectingClass)
        {
            if (rifleKey.WasPressedThisFrame())
                Choose(grunt);
            else if (utilityKey.WasPressedThisFrame())
                Choose(trooper);
            else if (Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                Vector2 pointer = Mouse.current.position.ReadValue();
                pointer.y = Screen.height - pointer.y;
                if (Card(0).Contains(pointer))
                    Choose(grunt);
                else if (Card(1).Contains(pointer))
                    Choose(trooper);
            }
        }
        else if (menuKey.WasPressedThisFrame())
        {
            Equip(0);
            ShowKit(activeKit, false);
            movement.SetClassSelection(true);
        }
        else if (movement.HasGameplayControl)
        {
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

    private void Choose(Kit kit)
    {
        activeKit = kit;
        ShowKit(kit, true);
        slot = 0;
        movement.SetClassSelection(false);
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

    private static Rect Card(int index)
    {
        float width = Mathf.Min(325, (Screen.width - 56) / 2f);
        return new Rect(Screen.width / 2f - width - 7 + index * (width + 14),
            Screen.height / 2f - 52, width, 143);
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        heading ??= new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold };
        description ??= new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
        ammo ??= new GUIStyle(GUI.skin.label) { fontSize = 27, alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };

        if (movement.SelectingClass)
        {
            Paint(new Rect(0, 0, Screen.width, Screen.height), new Color(0.035f, 0.052f, 0.067f, 0.91f));
            GUI.Label(new Rect(Card(0).x, Card(0).y - 59, 420, 49), "Select a class", heading);
            DrawCard(0, "Grunt", "Close-range assault\nAutomatic rifle, grenade and bayonet");
            DrawCard(1, "Trooper", "Mid-range specialist\nFour-round burst rifle, medkit and knife");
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
        if (slot == 0)
        {
            var panel = new Rect(Screen.width - 173, Screen.height - 73, 145, 43);
            Paint(panel, new Color(0.045f, 0.06f, 0.07f, 0.73f));
            var label = new Rect(panel.x + 3, panel.y, panel.width - 12, panel.height);
            string count = activeKit.rifle.IsReloading ? "Reloading" : $"{activeKit.rifle.LoadedRounds} / {activeKit.rifle.ReserveRounds}";
            GUI.Label(label, count, ammo);
        }
    }

    private void DrawCard(int index, string title, string details)
    {
        Rect card = Card(index);
        bool hovered = card.Contains(Event.current.mousePosition);
        Paint(card, hovered ? new Color(0.17f, 0.25f, 0.30f, 1) : new Color(0.10f, 0.15f, 0.19f, 1));
        Paint(new Rect(card.x, card.y, card.width, 3), hovered ? new Color(0.92f, 0.75f, 0.44f) : new Color(0.44f, 0.55f, 0.60f));
        GUI.Label(new Rect(card.x + 17, card.y + 13, card.width - 34, 36), title, heading);
        GUI.Label(new Rect(card.x + 17, card.y + 52, card.width - 34, 65), details, description);
        GUI.Label(new Rect(card.x + 17, card.y + 111, card.width - 34, 24), $"[{index + 1}]", description);
    }

    private static void Paint(Rect box, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
