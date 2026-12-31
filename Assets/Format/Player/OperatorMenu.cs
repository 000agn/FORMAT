using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class PlayerClassSelect
{
    private const int ArmoryStart = 100;
    private int appearanceSlot = -1;
    private bool rotatingPreview;
    private Vector2 pointer;
    private readonly int[,] armory = new int[6, 3];
    private static readonly string[] ArmorySlots = { "PRIMARY", "UTILITY", "MELEE" };
    private static readonly string[][] ArmoryNames = {
        new[] { "Assault carbine", "Burst battle rifle" },
        new[] { "Frag grenade", "Medkit" },
        new[] { "Bayonet", "Combat knife" }
    };
    private static readonly int[] CardOrder = { 0,1,6,12, 2,3,4,5, 8,9,10,11, 7,13 };
    private static readonly Color Ink = new(.046f,.058f,.069f);
    private static readonly Color Panel = new(.079f,.098f,.111f);
    private static readonly Color Line = new(.16f,.192f,.21f);
    private static readonly Color Paper = new(.93f,.94f,.91f);
    private static readonly Color Soft = new(.57f,.65f,.67f);
    private GUIStyle menuTitle, menuLabel, menuText;
    private Texture2D screenFade;
    private Texture2D[] slotIcons;
    private Transform[] modelSources;
    private static readonly string[] BodyOptions = { "Slim field operator", "Slim tactical operator" };
    private static readonly int[] ClassSeeds = { 7, 11, 13, 23, 37, 47 };
    private static string BodyKey(int index) => $"FORMAT.slimBody.{index}";
    private static int GetBody(int index) => Mathf.Clamp(PlayerPrefs.GetInt(BodyKey(index), index == 1 ? 1 : 0), 0, 1);
    private int BodyChoice => GetBody(selected);

    private void StoreBodySources()
    {
        modelSources = new Transform[2];
        foreach (int i in new[] { 0, 1 })
        {
            GameObject source = i == 0 ? grunt.character : trooper.character;
            modelSources[i] = Instantiate(source.transform, source.transform.parent, false);
            modelSources[i].name = source.name + " source";
            modelSources[i].gameObject.SetActive(false);
        }
    }

    private void ChangeBody(int choice)
    {
        if (BodyChoice == choice) return;
        PlayerPrefs.SetInt(BodyKey(selected), choice);
        var source = modelSources[selected == 1 || selected == 3 || selected == 5 ? 1 : 0].gameObject;
        GameObject previous = roster[selected].character;
        roster[selected].character = Operator(source, ClassNames[selected], ClassSeeds[selected], choice);
        salvage.BindRack(roster[selected].character.GetComponent<OperatorUniform>());
        previous.SetActive(false);
        Destroy(previous);
    }

    private void LoadArmoryChoices()
    {
        for (int member = 0; member < roster.Length; member++)
            for (int group = 0; group < 3; group++)
                armory[member, group] = Mathf.Clamp(PlayerPrefs.GetInt(ArmoryKey(member, group), member == 1 ? 1 : 0), 0, 1);
    }

    private static string ArmoryKey(int member, int group) => $"FORMAT.armory.{member}.{group}";
    private int ArmoryChoice(int group) => armory[selected, group];
    private void ShowArmory() => equipmentPortraits.Show(ArmoryChoice(0), ArmoryChoice(1), ArmoryChoice(2));
    private OperatorCustomization CurrentAppearance => roster[selected].character.GetComponent<OperatorUniform>().Customization;

    private static Rect ModeButton => new(MenuWidth - 247, 24, 211, 37);
    private static Rect PortraitPanel => PreviewPanel(false);
    private static Rect CustomPortrait => PreviewPanel(true);
    private static Rect PreviewPanel(bool editor) => editor
        ? new Rect(36, 139, MenuWidth * .375f - 36, MenuHeight - 227)
        : new Rect(292, 103, MenuWidth - 624, MenuHeight - 191);
    private static Rect GearPanel => new(MenuWidth * .40f, 139, MenuWidth * .60f - 36, MenuHeight - 227);
    private static Rect ResetAppearance => new(GearPanel.x, MenuHeight - 70, 147, 37);
    private static Rect KitLayoutButton => new(36, MenuHeight - 70, 102, 37);
    private static Rect BreakButton => new(146, MenuHeight - 70, 102, 37);
    private static Rect RestoreButton => new(256, MenuHeight - 70, 108, 37);
    private static Rect PickerBack => new(GearPanel.xMax - 100, GearPanel.y + 14, 84, 30);
    private static Rect RosterRow(int index) => new(36, 164 + index * 43, 218, 37);
    private static Rect KitCard(int row) => new(MenuWidth - 300, 135 + row * 68, 264, 62);
    private static Rect ArmoryCard(int index) => KitCard(index == 0 ? 0 : index + 1);

    private static Rect GearCard(int index)
    {
        Rect panel = GearPanel;
        const float gap = 10;
        float width = (panel.width - 3 * gap) / 4;
        float height = (panel.height - 3 * gap) / 4;
        return new Rect(panel.x + index % 4 * (width + gap), panel.y + index / 4 * (height + gap), width, height);
    }

    private static Rect PickerOption(int index)
    {
        Rect panel = GearPanel;
        return new Rect(panel.x + 18, panel.y + 59 + index * 44, panel.width - 36, 39);
    }

    private RifleAttachments SelectedAttachments =>
        (ArmoryChoice(0) == 0 ? grunt : trooper).rifle.Attachments;

    private string[] PickerOptions() => appearanceSlot >= ArmoryStart
        ? ArmoryNames[appearanceSlot - ArmoryStart]
        : appearanceSlot == 13 ? BodyOptions : OperatorCustomization.Options[appearanceSlot];

    private bool UpdateMenuPointer()
    {
        Mouse mouse = Mouse.current;
        if (customize && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            if (appearanceSlot >= 0) appearanceSlot = -1;
            else OpenAppearance(false);
        }
        if (mouse == null)
            return false;
        Vector2 screen = mouse.position.ReadValue();
        pointer = new Vector2(screen.x, Screen.height - screen.y) / MenuScale;
        Rect viewRect = customize ? CustomPortrait : PortraitPanel;
        if (viewRect.Contains(pointer))
            portrait.Zoom(mouse.scroll.ReadValue().y);
        if (mouse.leftButton.wasPressedThisFrame)
            rotatingPreview = viewRect.Contains(pointer);
        if (rotatingPreview && mouse.leftButton.isPressed)
            portrait.Rotate(selected, -mouse.delta.ReadValue().x * .28f);
        if (mouse.leftButton.wasReleasedThisFrame)
            rotatingPreview = false;
        return mouse.leftButton.wasPressedThisFrame && HandleMenuClick(pointer);
    }

    private void OpenAppearance(bool open)
    {
        customize = open;
        appearanceSlot = -1;
        portrait.Refresh(selected, roster[selected].character);
    }

    private bool HandleMenuClick(Vector2 point)
    {
        if (ModeButton.Contains(point))
        {
            OpenAppearance(!customize);
            return false;
        }
        if (MenuDeploy.Contains(point))
            return true;
        if (!customize)
        {
            if (InventoryClick(point)) return false;
            for (int i = 0; i < roster.Length; i++)
                if (RosterRow(i).Contains(point)) SelectClass(i);
            for (int i = 0; i < 3; i++)
                if (ArmoryCard(i).Contains(point))
                {
                    OpenAppearance(true);
                    appearanceSlot = ArmoryStart + i;
                }
            return false;
        }
        if (ResetAppearance.Contains(point))
        {
            CurrentAppearance.Reset();
            ChangeBody(0);
            for (int i = 0; i < 3; i++) SetArmory(i, selected == 1 ? 1 : 0);
            SaveAppearance();
        }
        else if (RestoreButton.Contains(point))
            portrait.Refresh(selected, roster[selected].character);
        else if (BreakButton.Contains(point))
            portrait.BreakApart(selected);
        else if (KitLayoutButton.Contains(point))
        {
            portrait.Refresh(selected, roster[selected].character);
            portrait.LayOutKit(selected);
        }
        else if (appearanceSlot >= 0)
        {
            if (appearanceSlot == ArmoryStart)
                for (int i = 0; i < RifleAttachments.Labels.Length; i++)
                    if (PickerOption(3+i).Contains(point))
                    {
                        if (gunsmith || SelectedAttachments.Owns(i)) salvage.BuyOrEquip(SelectedAttachments, i);
                        equipmentPortraits.RefreshSockets(ArmoryChoice(0), SelectedAttachments);
                        PlayerPrefs.Save();
                        return false;
                    }
            if (PickerBack.Contains(point))
                appearanceSlot = -1;
            else for (int i = 0; i < PickerOptions().Length; i++)
            {
                if (!PickerOption(i).Contains(point)) continue;
                if (appearanceSlot >= ArmoryStart) SetArmory(appearanceSlot - ArmoryStart, i);
                else if (appearanceSlot == 13) ChangeBody(i);
                else CurrentAppearance.Pick(appearanceSlot, i);
                SaveAppearance();
                break;
            }
        }
        else
        {
            for (int i = 0; i < CardOrder.Length; i++)
                if (GearCard(i).Contains(point)) { appearanceSlot = CardOrder[i]; return false; }
            for (int i = 0; i < 3; i++)
                if (ArmoryTab(i).Contains(point)) appearanceSlot = ArmoryStart + i;
        }
        return false;
    }

    private void SetArmory(int group, int option)
    {
        armory[selected, group] = option;
        PlayerPrefs.SetInt(ArmoryKey(selected, group), option);
        ShowArmory();
    }

    private void SaveAppearance()
    {
        PlayerPrefs.Save();
        portrait.Refresh(selected, roster[selected].character);
    }

    private static Rect ArmoryTab(int index) => new(GearPanel.x + index * 100, 103, 92, 27);
    private static Rect MenuDeploy => new(MenuWidth - 247, MenuHeight - 70, 211, 37);

    private void DrawMenu()
    {
        menuTitle ??= LabelStyle(39, FontStyle.Bold);
        menuLabel ??= LabelStyle(11, FontStyle.Bold);
        menuText ??= LabelStyle(14, FontStyle.Normal);
        EnsureMenuArt();
        Matrix4x4 original = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(MenuScale, MenuScale, 1));
        GUI.DrawTexture(new Rect(0,0,MenuWidth,MenuHeight), screenFade, ScaleMode.StretchToFill);
        Paint(new Rect(0,0,MenuWidth,78), Ink);
        Paint(new Rect(36,24,4,37), Accent);
        Text(new Rect(52,15,265,52), "FORMAT", menuTitle, Paper);
        Text(new Rect(254,23,230,39), "LONDON LINE  /  OPERATORS", menuLabel, Soft);
        Button(ModeButton, customize ? "←   Return to roster" : "Customize appearance   ›", true);
        Paint(new Rect(36,77,MenuWidth-72,1), Line);
        DrawPortraitPanel(customize ? CustomPortrait : PortraitPanel);
        if (customize)
            DrawAppearancePanel();
        else
            DrawRoster();
        Paint(new Rect(0,MenuHeight-82,MenuWidth,82), Ink);
        Paint(new Rect(36,MenuHeight-82,MenuWidth-72,1), Line);
        if (customize)
        {
            Button(KitLayoutButton, "Lay out kit");
            Button(BreakButton, "Break apart");
            Button(RestoreButton, "Reassemble");
            Button(ResetAppearance, "Reset this class");
        }
        else Text(new Rect(36,MenuHeight-70,235,37), "↑ / ↓  Browse  ·  1–6  Select", menuText, Soft);
        Button(MenuDeploy, activeKit == null ? "Deploy   ↵" : "Confirm operator   ↵", true);
        GUI.matrix = original;
    }

    private static GUIStyle LabelStyle(int size, FontStyle weight)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = size, fontStyle = weight, clipping = TextClipping.Clip, alignment = TextAnchor.MiddleLeft
        };
        style.normal.textColor = Color.white;
        return style;
    }

    private void DrawPortraitPanel(Rect panel)
    {

        Paint(panel, Line);
        GUI.DrawTexture(new Rect(panel.x+1,panel.y+1,panel.width-2,panel.height-2), screenFade, ScaleMode.StretchToFill);
        GUI.DrawTexture(panel, portrait.Texture, ScaleMode.ScaleToFit);
        Paint(new Rect(panel.x + 1, panel.y + 1, 38, 2), Accent);
        Paint(new Rect(panel.x + 1, panel.y + 1, 2, 18), Accent);


    }

    private void DrawRoster()
    {
        Text(new Rect(36,104,220,33), "SELECT OPERATOR", menuLabel, Accent);
        for (int i = 0; i < roster.Length; i++)
        {
            Rect row = RosterRow(i);
            bool current = selected == i;
            Paint(row, current ? new Color(.22f,.21f,.16f) : row.Contains(pointer) ? Line : Panel);
            if (current) Paint(new Rect(row.x,row.y,3,row.height), Accent);

            Text(new Rect(row.x+15,row.y,160,row.height), ClassNames[i], menuText, Paper);
        }
        Text(new Rect(MenuWidth-300,104,264,33), "EQUIPPED KIT", menuLabel, Accent);
        for (int group = 0; group < 3; group++)
        {
            Rect r = ArmoryCard(group);
            Paint(r, r.Contains(pointer) ? Line : Panel);
            GUI.DrawTexture(new Rect(r.x+114,r.y+4,r.width-119,r.height-8), equipmentPortraits[group], ScaleMode.ScaleToFit);
            Text(new Rect(r.x+11,r.y+2,r.width-22,22), ArmorySlots[group], menuLabel, Soft);
            Text(new Rect(r.x+11,r.yMax-26,r.width-22,25), ArmoryNames[group][ArmoryChoice(group)] + "   ›", menuText, Paper);
        }
        Rect secondary = KitCard(1);
        Paint(secondary, Panel);
        GUI.DrawTexture(new Rect(secondary.x+114,secondary.y+4,145,54), equipmentPortraits[3], ScaleMode.ScaleToFit);
        Text(new Rect(secondary.x+11,secondary.y+2,100,22), "SECONDARY", menuLabel, Soft);
        Text(new Rect(secondary.x+11,secondary.yMax-26,100,25), "Pistol", menuText, Paper);
        DrawInventory();
    }

    private void DrawAppearancePanel()
    {
        if (appearanceSlot < 0)
        {
            for (int i = 0; i < 3; i++) Button(ArmoryTab(i), ArmorySlots[i]);
            for (int i = 0; i < CardOrder.Length; i++)
            {
                int slot = CardOrder[i];
                Rect card = GearCard(i);
                bool hover = card.Contains(pointer);
                Paint(card, hover ? Accent : Line);
                Paint(new Rect(card.x+1,card.y+1,card.width-2,card.height-2), hover ? new Color(.13f,.15f,.16f) : Panel);
                Text(new Rect(card.x+9,card.y+4,card.width-24,19), SlotLabel(slot).ToUpperInvariant(), menuLabel, hover ? Accent : Soft);
                Text(new Rect(card.xMax-15,card.y+3,13,20), "›", menuText, hover ? Accent : Soft);
                GUI.DrawTexture(new Rect(card.center.x-29,card.y+24,58,card.height-49), slotIcons[slot], ScaleMode.ScaleToFit);
                Paint(new Rect(card.x+1,card.yMax-24,card.width-2,23), Ink);
                Text(new Rect(card.x+9,card.yMax-24,card.width-17,23), SlotValue(slot), menuText, Paper);
            }
            return;
        }

        Rect panel = GearPanel;
        Paint(panel, Panel);
        Paint(new Rect(panel.x,panel.y,panel.width,2), Accent);
        bool weapon = appearanceSlot >= ArmoryStart;
        string category = weapon ? ArmorySlots[appearanceSlot-ArmoryStart] : SlotLabel(appearanceSlot);
        Text(new Rect(panel.x+18,panel.y+13,panel.width-125,30), category.ToUpperInvariant(), menuText, Paper);
        Button(PickerBack, "←  Gear");
        if (appearanceSlot == ArmoryStart)
        {
            Text(PickerOption(2), salvage.FittingNotice ?? (gunsmith ? $"SAFE HOUSE    /    {salvage.Credits} credits    /    One barrel fitting" : "ATTACHMENTS    /    Buy fittings at the Safe House weapons bench"), menuLabel, Soft);
            for (int i = 0; i < RifleAttachments.Labels.Length; i++)
            {
                string state = SelectedAttachments.Owns(i) ? (SelectedAttachments.Has(i) ? "REMOVE" : "EQUIP") :
                    !gunsmith ? "LOCKED" : (salvage.Credits >= RifleAttachments.Price(i) ? "BUY + FIT " : "NEED ") + RifleAttachments.Price(i) + " cr";
                Button(PickerOption(3+i), state + "     " + RifleAttachments.Labels[i], SelectedAttachments.Has(i));
            }
            GUI.DrawTexture(new Rect(GearPanel.x+18, PickerOption(7).y, GearPanel.width-36, 82), equipmentPortraits[0], ScaleMode.ScaleToFit);
        }
        string[] options = PickerOptions();
        int current = weapon ? ArmoryChoice(appearanceSlot-ArmoryStart) :
            appearanceSlot == 13 ? BodyChoice : CurrentAppearance.Selection(appearanceSlot);
        for (int i = 0; i < options.Length; i++)
        {
            Rect row = PickerOption(i);
            bool equipped = current == i;
            Paint(row, equipped ? new Color(.21f,.20f,.15f) : row.Contains(pointer) ? Line : Ink);
            Paint(new Rect(row.x,row.y,2,row.height), equipped ? Accent : Line);
            Text(new Rect(row.x+15,row.y,row.width-123,row.height), options[i], menuText, Paper);
            Text(new Rect(row.xMax-94,row.y,88,row.height), equipped ? "EQUIPPED" : "SELECT   ›", menuLabel, equipped ? Accent : Soft);
        }
    }

    private string SlotValue(int slot) => slot == 13 ? BodyOptions[BodyChoice] : CurrentAppearance.Value(slot);
    private static string SlotLabel(int slot) => slot == 13 ? "Body model" : OperatorCustomization.Slots[slot];

    private void Button(Rect r, string caption, bool primary = false)
    {
        bool hover = r.Contains(pointer);
        Paint(r, primary ? hover ? new Color(1f,.81f,.57f) : Accent : hover ? Line : Panel);
        Text(new Rect(r.x+11,r.y,r.width-17,r.height), caption, menuText, primary ? Ink : Paper);
    }

    private void EnsureMenuArt()
    {
        if (screenFade != null) return;
        const int size = 128;
        screenFade = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size*size];
        for (int y=0;y<size;y++)
        for (int x=0;x<size;x++)
        {
            float light = Mathf.Max(0, 1-Vector2.Distance(new Vector2(x/127f,y/127f),new Vector2(.34f,.58f))*1.45f);
            Color tone = Color.Lerp(Ink, new Color(.135f,.165f,.182f), light*.82f);
            if (x%8==0 || y%8==0) tone += new Color(.014f,.014f,.014f,0);
            pixels[x+y*size] = tone;
        }
        screenFade.SetPixels32(pixels);
        screenFade.Apply();
        slotIcons = OperatorCardArt.Build();
    }
}
