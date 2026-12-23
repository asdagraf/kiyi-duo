using Godot;
using System.Diagnostics;

namespace AshesOfOrder;

public partial class Atlas : Control
{
    public bool Debug, Expanded;
    private County _world = null!;
    private ImageTexture _image = null!;
    private string _status = "";
    private double _next;
    private Vector2I _camera;
    private Vector2 _team;
    private Rect2 Chart
    {
        get
        {
            var size = Vector2.One * (Mathf.Min(Size.Y, Size.X) - 76);
            return new Rect2((Size - size) / 2, size);
        }
    }
    public void Setup(County w, ImageTexture image)
    {
        _world = w;
        _image = image;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }
    public bool Pick(Vector2 pos, out Vector2I cell)
    {
        cell = (Vector2I)((pos - Chart.Position) / Chart.Size * _world.Size);
        return Chart.HasPoint(pos);
    }
    internal void Refresh(Main main, Vector2I camera, Vector2I cursor, int site, double delta)
    {
        Visible = Debug;
        if (!Debug) return;
        _camera = camera;
        _team = main.CurrentBattle.Heal.Position / IsoMath.T;
        _next -= delta;
        if (_next <= 0)
        {
            _next = .2;
            string area = "—";
            if (_world.Has(cursor.X, cursor.Y))
            {
                int i = _world.Index(cursor.X, cursor.Y);
                area = $"{_world.Zones[i]} · {_world.Tiles[i]}";
                if (main.HoverBuilding is string name) area += " · " + name;
            }
            using var proc = Process.GetCurrentProcess();
            var battle = main.CurrentBattle;
            string zombies = battle.Population is ZombiePopulation pop
                ? $"Zombi {pop.Alive:N0}/{pop.Count:N0}     aktif {pop.ActiveCount}  seyrek {pop.Roaming.Count}  uyku {pop.DormantCount:N0}     öldürülen {battle.Kills}     adım {main.StepMs:F2} ms (tepe {main.StepPeakMs:F1})\n" +
                  $"Takip {Count(battle, ZombieMind.Chase)}  araştırma {Count(battle, ZombieMind.Investigate)}  gezinme {Count(battle, ZombieMind.Wander)}     ses {battle.Noises.Count}\n"
                : "";
            _status = $"Seed {_world.Seed}     {_world.Buildings.Count} bina     {main.VisibleChunks} chunk     {proc.WorkingSet64 >> 20} MiB\n" +
                    $"{Engine.GetFramesPerSecond():0} FPS    {delta * 1000:F1} ms     {camera.X} / {camera.Y}     {area}\n" +
                    zombies + $"Z X  {_world.Sites[site].Name}     G  Harita     N  Yeni seed     H  HUD";
        }
        QueueRedraw();
    }
    private static int Count(Battle battle, ZombieMind mind)
    {
        int n = 0;
        foreach (var z in battle.Zombies) if (z.Mind == mind) n++;
        return n;
    }

    public override void _Draw()
    {
        var bg = new Color("111c1bf0");
        var fg = new Color("e8e2ce");
        var font = ThemeDB.FallbackFont;
        if (!Expanded)
        {
            DrawRect(new Rect2(16, 94, 600, 118), bg);
            DrawMultilineString(font, new(30, 115), _status, HorizontalAlignment.Left, -1, 14, -1, fg);
            return;
        }
        DrawRect(new Rect2(Vector2.Zero, Size), bg);
        DrawTextureRect(_image, Chart, false);
        DrawRect(Chart, fg, false, 1);
        Vector2 Plot(Vector2 p) => Chart.Position + p / _world.Size * Chart.Size;
        for (int i = 0; i < _world.Sites.Count; i++)
        {
            var item = _world.Sites[i];
            var p = Plot(item.Cell);
            DrawCircle(p, 3, fg);
            if (i is 3 or 4 or >= 15) continue;
            DrawStringOutline(font, p + new Vector2(4, -5), item.Name, HorizontalAlignment.Left, -1, 13, 4, bg);
            DrawString(font, p + new Vector2(4, -5), item.Name, HorizontalAlignment.Left, -1, 13, fg);
        }
        DrawArc(Plot(_camera), 9, 0, Mathf.Tau, 32, Colors.White, 2);
        DrawCircle(Plot(_team), 5, Colors.Coral);
        DrawString(font, new(Chart.Position.X, 25), $"REDWOOD COUNTY    /    {_world.Seed}    /    {_world.Size} × {_world.Size}", HorizontalAlignment.Left, -1, 16, fg);
        DrawString(font, new(Chart.Position.X, Size.Y - 14), "Sol tık  Kamera     Sağ tık  Ekibi taşı (oyun akarken)     G  Kapat", HorizontalAlignment.Left, -1, 14, fg);
    }
}
