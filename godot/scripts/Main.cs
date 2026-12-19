using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// v0.5 · Manga ve zombi çatışması: girdi, derinlik sıralı çizim ve HUD.
/// Oyun mantığı Battle'da, harita ve yol bulma WorldMap'te.
/// </summary>
public partial class Main : Node2D
{
    private const string Hint = "Sol tık: Yürü · WASD/Orta tık: Kamera · Tekerlek: Zoom · R: Yeniden başlat";

    private static readonly Color Background = new(0.098f, 0.106f, 0.094f);
    private static readonly Color GroundA = new(0.349f, 0.376f, 0.290f);
    private static readonly Color GroundB = new(0.329f, 0.357f, 0.271f);
    private static readonly Color SlabLeft = new(0.231f, 0.247f, 0.192f);
    private static readonly Color SlabRight = new(0.188f, 0.204f, 0.165f);
    private static readonly Color GridLine = new(0.118f, 0.133f, 0.094f, 0.35f);
    private static readonly Color Edge = new(0.10f, 0.10f, 0.09f, 0.55f);
    private static readonly Color WindowColor = new(0.17f, 0.19f, 0.20f);
    private static readonly Color Body = new(0.275f, 0.373f, 0.294f);
    private static readonly Color BodyDark = new(0.184f, 0.259f, 0.204f);
    private static readonly Color BodyEdge = new(0.702f, 0.749f, 0.635f);
    private static readonly Color Skin = new(0.710f, 0.612f, 0.502f);
    private static readonly Color ZombieBody = new(0.44f, 0.42f, 0.36f);
    private static readonly Color ZombieDark = new(0.30f, 0.28f, 0.24f);
    private static readonly Color ZombieSkin = new(0.56f, 0.58f, 0.47f);
    private static readonly Color PathColor = new(0.851f, 0.827f, 0.761f, 0.75f);
    private static readonly Color Shadow = new(0f, 0f, 0f, 0.32f);
    private static readonly Color HpGood = new(0.56f, 0.64f, 0.48f);
    private static readonly Color HpLow = new(0.69f, 0.44f, 0.31f);
    private static readonly Color TracerColor = new(0.93f, 0.87f, 0.67f);

    private static readonly Vector2I StartCell = new(11, 12);

    private readonly WorldMap _map = new();
    private Battle _battle = null!;
    private readonly List<(float Depth, int Kind, int Index)> _drawList = new();

    private CameraController _camera = null!;
    private Label _info = null!;
    private Label _gameOver = null!;
    private string _infoHeader = "";
    private bool _following;
    private float _markerTime = 1f;

    public override void _Ready()
    {
        RenderingServer.SetDefaultClearColor(Background);
        _camera = GetNode<CameraController>("Camera");
        _info = GetNode<Label>("HUD/Info");
        _gameOver = GetNode<Label>("HUD/GameOver");

        _battle = new Battle(_map, StartCell, (int)Time.GetTicksUsec());
        _camera.Position = Iso(CellCenter(StartCell));
        _camera.Bounds = new Rect2(-MapSize, -150f, 2 * MapSize, MapSize + 300f);
        _infoHeader = $"OS: {OS.GetName()}  ·  Godot {Engine.GetVersionInfo()["string"].AsString()}  ·  .NET {System.Environment.Version}";
    }

    // ---------- Girdi ----------
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.R })
        {
            GetTree().ReloadCurrentScene();   // sahneyi her zaman tamamen sıfırlar
            return;
        }
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            Vector2 w = CanvasToWorld(GetGlobalMousePosition());
            if (!WorldMap.InsideMap(w)) return;
            if (_battle.CommandMove(w)) _markerTime = 0f;
            _following = true;
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        // Yönlendirme yalnızca sol tıkla: basış = tık emri, basılı tutma = sürükleme
        // (Battle hedefi kısıtlı aralıkla günceller), bırakma = 2×2 dizilimi oturt.
        if (_following)
        {
            Vector2 w = WorldMap.ClampToMap(CanvasToWorld(GetGlobalMousePosition()));
            if (Input.IsMouseButtonPressed(MouseButton.Left)) _battle.DragTo(w);
            else { _battle.EndDrag(w); _following = false; }
        }

        _battle.Update(dt);
        if (_markerTime < 1f) _markerTime += dt;

        _info.Text = $"{_infoHeader}\n" +
                     $"Asker {_battle.Soldiers.Count}/4   ·   Öldürülen zombi {_battle.Kills}   ·   Haritada {_battle.Zombies.Count}   ·   Zoom {_camera.Zoom.X:0.00}x\n" +
                     Hint;
        _gameOver.Visible = _battle.SquadDown;
        QueueRedraw();
    }

    // ---------- Çizim ----------
    public override void _Draw()
    {
        float px = 1f / _camera.Zoom.X; // ekranda ~1 piksel

        Vector2 right = Iso(MapSize, 0), bottom = Iso(MapSize, MapSize), left = Iso(0, MapSize);
        var slab = new Vector2(0, 18f);
        DrawColoredPolygon(new[] { left, bottom, bottom + slab, left + slab }, SlabLeft);
        DrawColoredPolygon(new[] { bottom, right, right + slab, bottom + slab }, SlabRight);

        for (int x = 0; x < N; x++)
        for (int y = 0; y < N; y++)
        {
            DrawColoredPolygon(new[]
            {
                Iso(x * T, y * T), Iso((x + 1) * T, y * T), Iso((x + 1) * T, (y + 1) * T), Iso(x * T, (y + 1) * T)
            }, ((x + y) & 1) == 0 ? GroundA : GroundB);
        }
        for (int k = 0; k <= N; k++)
        {
            DrawLine(Iso(k * T, 0), Iso(k * T, MapSize), GridLine, -1f);
            DrawLine(Iso(0, k * T), Iso(MapSize, k * T), GridLine, -1f);
        }

        DrawSquadPath(px);

        // Derinlik sıralaması: blok = gridX + gridY + 1 (karo merkezi), birim = (x + y) / T
        _drawList.Clear();
        for (int x = 0; x < N; x++)
        for (int y = 0; y < N; y++)
            if (_map.Height(x, y) > 0) _drawList.Add((x + y + 1f, 0, x * N + y));
        for (int i = 0; i < _battle.Soldiers.Count; i++) _drawList.Add((Depth(_battle.Soldiers[i].Position), 1, i));
        for (int i = 0; i < _battle.Zombies.Count; i++) _drawList.Add((Depth(_battle.Zombies[i].Position), 2, i));
        _drawList.Sort((a, b) => a.Depth.CompareTo(b.Depth));
        foreach (var item in _drawList)
        {
            switch (item.Kind)
            {
                case 0: DrawBlock(item.Index / N, item.Index % N); break;
                case 1: DrawSoldier(_battle.Soldiers[item.Index]); break;
                case 2: DrawZombie(_battle.Zombies[item.Index]); break;
            }
        }

        DrawTracers(px);
    }

    private void DrawSquadPath(float px)
    {
        if (_battle.SquadDown) return;
        Vector2 prev = Iso(_battle.SquadCenter());
        Vector2? last = null;
        int count = 0;
        foreach (Vector2 wp in _battle.SquadPath())
        {
            Vector2 cur = Iso(wp);
            DrawDashedLine(prev, cur, PathColor, 2f * px, 10f * px);
            DrawCircle(cur, 2.5f * px, PathColor);
            prev = cur;
            last = wp;
            count++;
        }
        if (last is Vector2 end && count > 0)
        {
            float k = Mathf.Min(1f, _markerTime / 0.6f);
            DrawIsoEllipse(Iso(end), 16f + 10f * (1f - k), PathColor, false, 2f * px);
        }
    }

    private void DrawTracers(float px)
    {
        foreach (Tracer t in _battle.Tracers)
        {
            float a = 1f - t.Age / Battle.TracerLife;
            Vector2 from = Iso(t.From) + new Vector2(0, -24f), to = Iso(t.To) + new Vector2(0, -20f);
            DrawLine(from, to, TracerColor with { A = 0.9f * a }, 1.6f * px);
            DrawCircle(from, 3f + 3f * a, TracerColor with { A = a });
        }
    }

    private void DrawBlock(int x, int y)
    {
        float h = _map.Height(x, y);
        Color c = _map.BlockColor(x, y);
        Vector2 a = Iso(x * T, y * T), b = Iso((x + 1) * T, y * T);
        Vector2 cc = Iso((x + 1) * T, (y + 1) * T), d = Iso(x * T, (y + 1) * T);
        var up = new Vector2(0, h);

        var sh = new Vector2(8f, 6f);
        DrawColoredPolygon(new[] { d + sh, cc + sh, b + sh, b, cc, d }, new Color(0, 0, 0, 0.18f));
        DrawColoredPolygon(new[] { d, cc, cc - up, d - up }, c.Darkened(0.12f));   // +y yüzü
        DrawColoredPolygon(new[] { b, cc, cc - up, b - up }, c.Darkened(0.32f));   // +x yüzü
        DrawColoredPolygon(new[] { a - up, b - up, cc - up, d - up }, c.Lightened(0.08f));

        bool openY = !_map.Solid(x, y + 1), openX = !_map.Solid(x + 1, y);
        if (_map.HasWindows(x, y) && h >= 50f)
        {
            int floors = (int)(h / 30f);
            for (int f = 0; f < floors; f++)
            {
                float h0 = f * 30f + 10f, h1 = h0 + 12f;
                if (openY) DrawColoredPolygon(FaceQuad(d, cc, 0.3f, 0.7f, h0, h1), WindowColor);
                if (openX) DrawColoredPolygon(FaceQuad(b, cc, 0.3f, 0.7f, h0, h1), WindowColor);
            }
        }

        if (openY) DrawLine(d - up, cc - up, Edge, -1f);
        if (openX) DrawLine(b - up, cc - up, Edge, -1f);
        if (!_map.Solid(x, y - 1)) DrawLine(a - up, b - up, Edge, -1f);
        if (!_map.Solid(x - 1, y)) DrawLine(a - up, d - up, Edge, -1f);
        if (openX && openY) DrawLine(cc, cc - up, Edge, -1f);
    }

    private static Vector2[] FaceQuad(Vector2 p0, Vector2 p1, float t0, float t1, float h0, float h1)
    {
        Vector2 q0 = p0.Lerp(p1, t0), q1 = p0.Lerp(p1, t1);
        return new[] { q0 - new Vector2(0, h0), q1 - new Vector2(0, h0), q1 - new Vector2(0, h1), q0 - new Vector2(0, h1) };
    }

    private void DrawSoldier(Soldier s)
    {
        Vector2 p = Iso(s.Position);
        DrawIsoEllipse(p, 8f, Shadow, true, 1f);
        DrawRect(new Rect2(p.X - 4.5f, p.Y - 9f, 3.4f, 9f), BodyDark);
        DrawRect(new Rect2(p.X + 1.1f, p.Y - 9f, 3.4f, 9f), BodyDark);
        var body = new Rect2(p.X - 6f, p.Y - 24f, 12f, 16f);
        DrawRect(body, Body);
        DrawRect(body, BodyEdge, false, 1.2f);

        Vector2 dir = IsoDir(s.Facing), chest = new(p.X, p.Y - 19f);
        DrawLine(chest - dir * 3f, chest + dir * 13f, new Color(0.14f, 0.15f, 0.12f), 2.2f);

        DrawCircle(new Vector2(p.X, p.Y - 29f), 5f, Skin);
        DrawColoredPolygon(new[]
        {
            new Vector2(p.X - 6f, p.Y - 30f), new Vector2(p.X - 4f, p.Y - 35f),
            new Vector2(p.X + 4f, p.Y - 35f), new Vector2(p.X + 6f, p.Y - 30f)
        }, BodyDark);
        if (s.HitFlash > 0f) DrawRect(new Rect2(p.X - 6f, p.Y - 35f, 12f, 35f), new Color(0.69f, 0.31f, 0.24f, 0.5f));

        float f = s.Hp / s.MaxHp;
        DrawRect(new Rect2(p.X - 11f, p.Y - 44f, 22f, 4f), new Color(0.08f, 0.08f, 0.06f, 0.8f));
        DrawRect(new Rect2(p.X - 10f, p.Y - 43f, 20f * Mathf.Clamp(f, 0f, 1f), 2f), f > 0.4f ? HpGood : HpLow);
    }

    private void DrawZombie(Zombie z)
    {
        Vector2 p = Iso(z.Position);
        Vector2 dir = IsoDir(z.Facing);
        float lean = 3f + z.Lean;
        DrawIsoEllipse(p, 8f, Shadow, true, 1f);
        DrawRect(new Rect2(p.X - 4.5f, p.Y - 8f, 3.2f, 8f), ZombieDark);
        DrawRect(new Rect2(p.X + 1.3f, p.Y - 8f, 3.2f, 8f), ZombieDark);
        Vector2 top = new(p.X + dir.X * lean, p.Y - 22f + dir.Y * lean * 0.5f);
        DrawColoredPolygon(new[]
        {
            new Vector2(p.X - 6f, p.Y - 8f), new Vector2(p.X + 6f, p.Y - 8f),
            new Vector2(top.X + 5f, top.Y), new Vector2(top.X - 5f, top.Y)
        }, ZombieBody);
        DrawLine(top + new Vector2(-3f, 3f), top + new Vector2(-3f, 4f) + dir * 11f, ZombieSkin, 2f);
        DrawLine(top + new Vector2(3f, 3f), top + new Vector2(3f, 4f) + dir * 11f, ZombieSkin, 2f);
        DrawCircle(top + new Vector2(dir.X * 1.5f, -4f), 4.6f, ZombieSkin);
        if (z.HitFlash > 0f) DrawCircle(top + new Vector2(0, 4f), 9f, new Color(1f, 0.96f, 0.86f, 0.7f));

        if (z.Hp < z.MaxHp)
        {
            float f = z.Hp / z.MaxHp;
            DrawRect(new Rect2(p.X - 9f, p.Y - 36f, 18f, 3f), new Color(0.08f, 0.08f, 0.06f, 0.8f));
            DrawRect(new Rect2(p.X - 9f, p.Y - 36f, 18f * Mathf.Clamp(f, 0f, 1f), 3f), HpLow);
        }
    }

    // Zemin düzlemindeki çember: yatayda r·√2, dikeyde yarısı (2:1 izometrik)
    private void DrawIsoEllipse(Vector2 center, float r, Color color, bool filled, float width)
    {
        float rr = r * 1.41421356f;
        DrawSetTransform(center, 0f, new Vector2(1f, 0.5f));
        if (filled) DrawCircle(Vector2.Zero, rr, color);
        else DrawArc(Vector2.Zero, rr, 0f, Mathf.Tau, 48, color, width * 2f);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
