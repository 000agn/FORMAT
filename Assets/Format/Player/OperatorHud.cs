using UnityEngine;
using UnityEngine.UI;

public sealed partial class PlayerClassSelect
{
    Canvas hud;
    RectTransform safe;
    UnityEngine.UI.Text healthText, wallet, alert, objective, lockOn, ammunition, hint;
    Image healthFill, progress;

    void BuildHud()
    {
        var root = new GameObject("Operator HUD", typeof(Canvas), typeof(CanvasScaler));
        hud = root.GetComponent<Canvas>();
        hud.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        safe = new GameObject("Safe area",typeof(RectTransform)).GetComponent<RectTransform>();
        safe.SetParent(root.transform,false);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        UnityEngine.UI.Text Panel(string name, Vector2 anchor, float x, float y, float width, int size = 18)
        {
            var bg = new GameObject(name,typeof(Image)).GetComponent<Image>();
            var rect = bg.rectTransform;
            rect.SetParent(safe,false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = new Vector2(width,44);
            rect.anchoredPosition = new Vector2(x,y);
            bg.color = new Color(.04f,.055f,.06f,.88f);
            var label = new GameObject("Label",typeof(UnityEngine.UI.Text)).GetComponent<UnityEngine.UI.Text>();
            var r = label.rectTransform;
            r.SetParent(rect,false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(9,4);
            r.offsetMax = new Vector2(-9,-4);
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = size;
            return label;
        }
        Image Bar(UnityEngine.UI.Text label)
        {
            var line = new GameObject("Fill",typeof(Image)).GetComponent<Image>();
            var r = line.rectTransform;
            r.SetParent(label.transform.parent,false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.right;
            r.pivot = Vector2.zero;
            r.sizeDelta = new Vector2(0,3);
            r.anchoredPosition = Vector2.zero;
            line.color = Accent;
            return line;
        }
        healthText = Panel("Health",Vector2.zero,28,76,248);
        healthFill = Bar(healthText);
        wallet = Panel("Salvage",Vector2.zero,28,28,248);
        wallet.color = Accent;
        ammunition = Panel("Ammo",Vector2.right,-28,28,193,23);
        alert = Panel("Wave",new Vector2(.5f,1),0,-24,540);
        progress = Bar(alert);
        objective = Panel("Objective",new Vector2(.5f,1),0,-72,540,16);
        lockOn = Panel("Pursuit",new Vector2(.5f,1),0,-120,275);
        lockOn.text = "ROBOTS LOCKED ON";
        lockOn.color = new Color(1,.43f,.26f);
        hint = Panel("Use",Vector2.one*.5f,0,-64,660);
    }

    void UpdateHud()
    {
        if (!hud) BuildHud();
        hud.enabled = movement && movement.Health > 0 && movement.HasGameplayControl &&
            !movement.SelectingClass && activeKit != null;
        if (!hud.enabled) return;
        Rect bounds = Screen.safeArea;
        var screen = new Vector2(Screen.width,Screen.height);
        safe.anchorMin = bounds.min / screen;
        safe.anchorMax = bounds.max / screen;
        safe.offsetMin = safe.offsetMax = Vector2.zero;
        healthText.text = $"{movement.Health} HEALTH";
        healthFill.rectTransform.anchorMax = Vector2.right * Mathf.Clamp01(movement.Health / 100f);
        healthFill.color = movement.Health > 35 ? Accent : Color.red;
        wallet.text = salvage.Balance;
        hint.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(salvage.Prompt));
        hint.text = salvage.Prompt;
        var rifle = activeKit.rifle;
        ammunition.text = slot switch {
            0 => rifle.IsReloading ? "Reloading" : $"{rifle.LoadedRounds} / {rifle.ReserveRounds}",
            3 => pistol.IsReloading ? "Reloading" : $"{pistol.Loaded} / {pistol.Reserve}",
            2 => "Knife",
            _ => activeKit.utility == grunt.utility ? $"Frags  {grenades}" : $"Medkits  {medkits}"
        };
        alert.transform.parent.gameObject.SetActive(waves);
        lockOn.transform.parent.gameObject.SetActive(waves && waves.UnderPursuit);
        objective.transform.parent.gameObject.SetActive(waves && !string.IsNullOrEmpty(waves.Objective));
        if (!waves) return;
        objective.text = waves.Objective;
        int defeated = waves.WaveSize - waves.Remaining;
        alert.text = waves.Incoming ? $"INCOMING  {waves.Countdown}s   ·   {waves.Approaches}" :
            waves.Wave == 0 ? "WAVE 1   ·   Reach the street" :
            waves.Remaining == 0 && waves.Wave == waves.WaveCount && !waves.FinalSweep ? "All waves cleared" :
            $"WAVE {waves.Wave} / {waves.WaveCount}   ·   {defeated} / {waves.WaveSize} defeated";
        progress.rectTransform.anchorMax = Vector2.right * (defeated / (float)Mathf.Max(1,waves.WaveSize));
    }
    void OnDisable() { if (hud) hud.enabled = false; }
}
