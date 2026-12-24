using System;
using Godot;

namespace AshesOfOrder;

/// <summary>Zaman denetimleri normal UI saatinde çalışır, klavye odağını almaz.</summary>
public partial class TimeHud : PanelContainer
{
    private readonly Label _state = new();
    private readonly Label _elapsed = new();
    private readonly Label _notice = new();
    private string _flash = "";
    internal string NoticeText => _notice.Visible ? _notice.Text : "";
    private ulong _flashUntil;
    private Color _flashColor;
    private readonly Button[] _speeds = new Button[4];
    private Button _pause = null!;
    private bool? _lastPaused;
    private static readonly Color Ink = new("19201e");
    private static readonly Color Sand = new("e5e5d8");
    private static readonly Color Mint = new("a9d3b1");
    private static readonly Color Amber = new("f2c578");

    private static StyleBoxFlat Box(Color color)
    {
        var style = new StyleBoxFlat { BgColor = color };
        style.SetCornerRadiusAll(4);
        return style;
    }

    private static Button AddControl(HBoxContainer row, string text, string hint, int width)
    {
        var button = new Button
        {
            Text = text, TooltipText = hint, CustomMinimumSize = new Vector2(width, 30),
            FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand,
            ToggleMode = true, ActionMode = BaseButton.ActionModeEnum.Press
        };
        button.AddThemeFontSizeOverride("font_size", 14);
        button.AddThemeStyleboxOverride("normal", Box(new Color("35413e")));
        button.AddThemeStyleboxOverride("hover", Box(new Color("4c5c55")));
        button.AddThemeStyleboxOverride("pressed", Box(Mint));
        button.AddThemeStyleboxOverride("hover_pressed", Box(Mint.Lightened(0.12f)));
        button.AddThemeStyleboxOverride("disabled", Box(new Color("2b3432")));
        button.AddThemeColorOverride("font_color", Sand);
        button.AddThemeColorOverride("font_pressed_color", Ink);
        button.AddThemeColorOverride("font_hover_pressed_color", Ink);
        row.AddChild(button);
        return button;
    }

    public void Setup(SimulationClock clock, Action toggle)
    {
        var panel = Box(new Color("141b1af5"));
        panel.SetContentMarginAll(12);
        AddThemeStyleboxOverride("panel", panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        AddChild(column);
        var header = new HBoxContainer();
        column.AddChild(header);
        _state.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _state.AddThemeFontSizeOverride("font_size", 13);
        _elapsed.AddThemeFontSizeOverride("font_size", 14);
        _elapsed.AddThemeColorOverride("font_color", Sand);
        header.AddChild(_state);
        header.AddChild(_elapsed);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 5);
        column.AddChild(row);
        _pause = AddControl(row, "Duraklat", "Space  ·  Taktiksel duraklatma", 90);
        _pause.AddThemeStyleboxOverride("pressed", Box(Amber));
        _pause.AddThemeStyleboxOverride("hover_pressed", Box(Amber.Lightened(0.1f)));
        _pause.Pressed += toggle;
        for (int i = 0; i < _speeds.Length; i++)
        {
            int speed = 1 << i;
            Button button = AddControl(row, $"{speed}×", $"{i + 1}  ·  {speed}× hız", 46);
            button.Pressed += () => clock.SetSpeed(speed);
            _speeds[i] = button;
        }
        _notice.AddThemeColorOverride("font_color", Amber);
        _notice.AddThemeFontSizeOverride("font_size", 12);
        column.AddChild(_notice);
    }

    public void Refresh(SimulationClock clock, Battle battle)
    {
        _state.Text = clock.Finished ? "MANGA DÜŞTÜ" : clock.MenuOpen ? "MENÜ" :
            clock.TacticalPause ? "TAKTİKSEL DURAKLATMA" : "ZAMAN";
        if (_lastPaused != clock.Paused)
        {
            _state.AddThemeColorOverride("font_color", clock.Paused ? Amber : Mint);
            _lastPaused = clock.Paused;
        }
        if (battle.DayNight)
        {
            // Açık dünya: oyun saati ve evresi (ör. Gün 1 · 07:30 · Gündüz)
            float h = battle.Hour;
            int hh = (int)h, mm = (int)((h - hh) * 60f);
            _elapsed.Text = $"Gün {battle.Day} · {hh:00}:{mm:00} · {Battle.PhaseName(battle.Phase)}";
        }
        else _elapsed.Text = TimeSpan.FromSeconds(battle.SurvivalTime).ToString(@"hh\:mm\:ss");
        _pause.Text = clock.TacticalPause ? "Devam" : "Duraklat";
        _pause.SetPressedNoSignal(clock.TacticalPause);
        _pause.Disabled = !clock.CanOrder;
        for (int i = 0; i < _speeds.Length; i++)
        {
            _speeds[i].SetPressedNoSignal(clock.Speed == (1 << i));
            _speeds[i].Disabled = !clock.CanOrder;
        }

        string note = clock.TacticalPause && !clock.MenuOpen
            ? (battle.Commands.Count == 0 ? "Emir verebilirsin" : $"Bekleyen emir   {battle.Commands.Count}")
            : "";
        if (clock.Backlog > 0) note += $"   ·   Gecikme {clock.Backlog}";
        if (clock.DiscardedTicks > 0) note += $"   ·   Kırpılan {clock.DiscardedTicks}";
        bool flashing = _flash.Length > 0 && Time.GetTicksMsec() < _flashUntil;
        if (flashing) note = _flash + note;
        _notice.AddThemeColorOverride("font_color", flashing ? _flashColor : Amber);
        _notice.Text = note.Length == 0 ? "" : note.TrimStart(' ', '·');
        _notice.Visible = note.Length != 0;
    }

    /// <summary>Kısa süreli bildirim (Kaydedildi, Yüklendi, Kayıt yok).</summary>
    public void Flash(string text, Color color, float seconds = 2.5f)
    {
        _flash = text;
        _flashColor = color;
        _flashUntil = Time.GetTicksMsec() + (ulong)(seconds * 1000f);
    }
}
