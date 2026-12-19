using Godot;

namespace AshesOfOrder;

/// <summary>
/// v0.3 test sahnesi: izometrik elmas zemin, sol tıkla düz çizgide yürüyen bir karakter
/// ve sol üstte işletim sistemi / Godot sürümü etiketi.
/// Dünya koordinatı (x, y) -> ekran: (x - y, (x + y) / 2) * Scale + origin
/// </summary>
public partial class Main : Node2D
{
    private const float MapSize = 600f;     // dünya birimi (kare harita)
    private const float Tile = 50f;         // ızgara aralığı
    private const float WalkSpeed = 140f;   // dünya birimi / sn

    private static readonly Color Background = new(0.098f, 0.106f, 0.094f);
    private static readonly Color Ground = new(0.349f, 0.376f, 0.290f);
    private static readonly Color GroundEdgeLeft = new(0.231f, 0.247f, 0.192f);
    private static readonly Color GroundEdgeRight = new(0.188f, 0.204f, 0.165f);
    private static readonly Color GridLine = new(0.118f, 0.133f, 0.094f, 0.35f);
    private static readonly Color Body = new(0.275f, 0.373f, 0.294f);
    private static readonly Color BodyEdge = new(0.702f, 0.749f, 0.635f);
    private static readonly Color Skin = new(0.710f, 0.612f, 0.502f);
    private static readonly Color TargetColor = new(0.851f, 0.827f, 0.761f, 0.8f);

    private float _scale = 1f;
    private Vector2 _origin;
    private Vector2 _pos = new(MapSize / 2, MapSize / 2);  // dünya
    private Vector2 _target = new(MapSize / 2, MapSize / 2);
    private float _markerTime = 1f;
    private bool _following;   // basılı tutma haritanın üstünde başladıysa fareyi takip et

    public override void _Ready()
    {
        RenderingServer.SetDefaultClearColor(Background);

        var layer = new CanvasLayer();
        AddChild(layer);
        var info = new Label
        {
            Position = new Vector2(12, 8),
            Text = $"OS: {OS.GetName()}  ·  Godot {Engine.GetVersionInfo()["string"].AsString()}  ·  .NET {System.Environment.Version}"
        };
        info.AddThemeColorOverride("font_color", new Color(0.851f, 0.827f, 0.761f));
        info.AddThemeFontSizeOverride("font_size", 14);
        layer.AddChild(info);

        var hint = new Label
        {
            Position = new Vector2(12, 30),
            Text = "Sol tık: karakteri yürüt · basılı tut: fareyi takip et"
        };
        hint.AddThemeColorOverride("font_color", new Color(0.557f, 0.541f, 0.486f));
        hint.AddThemeFontSizeOverride("font_size", 12);
        layer.AddChild(hint);

        GetViewport().SizeChanged += Layout;
        Layout();
    }

    private void Layout()
    {
        Vector2 size = GetViewportRect().Size;
        // Elmas genişliği 2*MapSize, yüksekliği MapSize (+ kenar kalınlığı ve üst pay)
        _scale = Mathf.Min((size.X - 80) / (2 * MapSize), (size.Y - 140) / (MapSize + 20));
        _origin = new Vector2(size.X / 2, (size.Y - (MapSize + 20) * _scale) / 2 + 30);
        QueueRedraw();
    }

    private Vector2 WorldToScreen(Vector2 w) =>
        _origin + new Vector2(w.X - w.Y, (w.X + w.Y) * 0.5f) * _scale;

    private Vector2 ScreenToWorld(Vector2 s)
    {
        float a = (s.X - _origin.X) / _scale;       // x - y
        float b = (s.Y - _origin.Y) / _scale * 2f;  // x + y
        return new Vector2((a + b) / 2f, (b - a) / 2f);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            Vector2 w = ScreenToWorld(GetGlobalMousePosition());
            if (w.X < 0 || w.Y < 0 || w.X > MapSize || w.Y > MapSize) return;
            _target = w;
            _markerTime = 0f;
            _following = true;
        }
    }

    private static Vector2 ClampToMap(Vector2 w) =>
        new(Mathf.Clamp(w.X, 0f, MapSize), Mathf.Clamp(w.Y, 0f, MapSize));

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        // Sol tık basılı tutulduğu sürece hedef her karede farenin izometrik konumuna güncellenir
        if (Input.IsMouseButtonPressed(MouseButton.Left))
        {
            if (_following) _target = ClampToMap(ScreenToWorld(GetGlobalMousePosition()));
        }
        else
        {
            _following = false;
        }
        _pos = _pos.MoveToward(_target, WalkSpeed * dt);
        if (_markerTime < 1f) _markerTime += dt;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 top = WorldToScreen(new Vector2(0, 0));
        Vector2 right = WorldToScreen(new Vector2(MapSize, 0));
        Vector2 bottom = WorldToScreen(new Vector2(MapSize, MapSize));
        Vector2 left = WorldToScreen(new Vector2(0, MapSize));
        var slab = new Vector2(0, 16 * _scale);

        // Kenar kalınlığı ve zemin elması
        DrawColoredPolygon(new[] { left, bottom, bottom + slab, left + slab }, GroundEdgeLeft);
        DrawColoredPolygon(new[] { bottom, right, right + slab, bottom + slab }, GroundEdgeRight);
        DrawColoredPolygon(new[] { top, right, bottom, left }, Ground);

        // Izgara
        for (float t = Tile; t < MapSize; t += Tile)
        {
            DrawLine(WorldToScreen(new Vector2(t, 0)), WorldToScreen(new Vector2(t, MapSize)), GridLine, 1f);
            DrawLine(WorldToScreen(new Vector2(0, t)), WorldToScreen(new Vector2(MapSize, t)), GridLine, 1f);
        }

        // Hedef göstergesi (zemine yatık elips)
        if (_markerTime < 0.6f)
        {
            float k = _markerTime / 0.6f;
            var c = TargetColor with { A = TargetColor.A * (1 - k) };
            DrawIsoEllipse(WorldToScreen(_target), (18 - 12 * k) * _scale * 1.414f, c, filled: false);
        }

        // Karakter: gölge + gövde + baş
        Vector2 p = WorldToScreen(_pos);
        float s = _scale * 1.6f;
        DrawIsoEllipse(p, 9 * s, new Color(0, 0, 0, 0.32f), filled: true);
        var bodyRect = new Rect2(p.X - 5 * s, p.Y - 20 * s, 10 * s, 18 * s);
        DrawRect(bodyRect, Body);
        DrawRect(bodyRect, BodyEdge, filled: false, width: 1.5f);
        DrawCircle(new Vector2(p.X, p.Y - 24 * s), 4.2f * s, Skin);
    }

    // Zemin düzlemindeki çember: yatayda r, dikeyde r/2 (2:1 izometrik)
    private void DrawIsoEllipse(Vector2 center, float r, Color color, bool filled)
    {
        DrawSetTransform(center, 0f, new Vector2(1f, 0.5f));
        if (filled) DrawCircle(Vector2.Zero, r, color);
        else DrawArc(Vector2.Zero, r, 0f, Mathf.Tau, 48, color, 3f);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
