using System.Collections.Generic;
using Godot;

namespace AshesOfOrder;

/// <summary>
/// v0.4 · İzometrik dünya: 24×24 karo harita, geçilemeyen bloklar, derinlik sıralı çizim,
/// AStarGrid2D ile yol bulma ve kameradan bağımsız HUD.
/// Dünya koordinatı (x, y) -> kanvas: (x - y, (x + y) / 2). Kaydırma ve zoom Camera2D'de.
/// </summary>
public partial class Main : Node2D
{
    private const int N = 24;                 // karo sayısı (N × N)
    private const float T = 50f;              // karo boyu (dünya birimi)
    private const float MapSize = N * T;
    private const float WalkSpeed = 170f;     // dünya birimi / sn
    private const string Hint = "Sol tık: Yürü · WASD/Orta tık: Kamera · Tekerlek: Zoom";

    private static readonly Color Background = new(0.098f, 0.106f, 0.094f);
    private static readonly Color GroundA = new(0.349f, 0.376f, 0.290f);
    private static readonly Color GroundB = new(0.329f, 0.357f, 0.271f);
    private static readonly Color SlabLeft = new(0.231f, 0.247f, 0.192f);
    private static readonly Color SlabRight = new(0.188f, 0.204f, 0.165f);
    private static readonly Color GridLine = new(0.118f, 0.133f, 0.094f, 0.35f);
    private static readonly Color Edge = new(0.10f, 0.10f, 0.09f, 0.55f);
    private static readonly Color Window = new(0.17f, 0.19f, 0.20f);
    private static readonly Color Body = new(0.275f, 0.373f, 0.294f);
    private static readonly Color BodyDark = new(0.184f, 0.259f, 0.204f);
    private static readonly Color BodyEdge = new(0.702f, 0.749f, 0.635f);
    private static readonly Color Skin = new(0.710f, 0.612f, 0.502f);
    private static readonly Color PathColor = new(0.851f, 0.827f, 0.761f, 0.75f);
    private static readonly Color Shadow = new(0f, 0f, 0f, 0.32f);

    private static readonly Color Stone = new(0.55f, 0.52f, 0.46f);
    private static readonly Color Brick = new(0.52f, 0.42f, 0.36f);
    private static readonly Color Concrete = new(0.47f, 0.47f, 0.43f);

    // Engeller: karo cinsinden (x, y, genişlik, derinlik), yükseklik, renk, pencereli mi
    private static readonly (int X, int Y, int W, int D, float Height, Color Color, bool Windows)[] Obstacles =
    {
        (4, 4, 3, 3, 84f, Stone, true),
        (14, 3, 4, 2, 64f, Brick, true),
        (9, 10, 1, 7, 36f, Concrete, false),    // dikey duvar
        (10, 16, 6, 1, 36f, Concrete, false),   // yatay duvar
        (17, 11, 3, 4, 100f, Stone, true),
        (3, 15, 4, 3, 58f, Brick, true),
        (13, 7, 1, 1, 28f, Concrete, false),
        (20, 19, 2, 2, 70f, Brick, true),
    };

    private readonly AStarGrid2D _astar = new();
    private readonly float[,] _height = new float[N, N];
    private readonly Color[,] _blockColor = new Color[N, N];
    private readonly bool[,] _windows = new bool[N, N];
    private readonly List<Vector2> _waypoints = new();
    private readonly List<(float Depth, int X, int Y)> _drawList = new();

    private CameraController _camera = null!;
    private Label _info = null!;
    private string _infoHeader = "";
    private Vector2 _pos;                       // karakter (dünya)
    private Vector2I _destCell = new(-1, -1);
    private bool _following;
    private float _markerTime = 1f;

    public override void _Ready()
    {
        RenderingServer.SetDefaultClearColor(Background);
        _camera = GetNode<CameraController>("Camera");
        _info = GetNode<Label>("HUD/Info");

        _astar.Region = new Rect2I(0, 0, N, N);
        _astar.CellSize = Vector2.One;
        _astar.DiagonalMode = AStarGrid2D.DiagonalModeEnum.OnlyIfNoObstacles;
        _astar.Update();
        foreach (var o in Obstacles)
        {
            for (int x = o.X; x < o.X + o.W; x++)
            for (int y = o.Y; y < o.Y + o.D; y++)
            {
                _height[x, y] = o.Height;
                _blockColor[x, y] = o.Color;
                _windows[x, y] = o.Windows;
                _astar.SetPointSolid(new Vector2I(x, y), true);
            }
        }

        _pos = CellCenter(new Vector2I(11, 12));
        _camera.Position = Iso(new Vector2(MapSize / 2, MapSize / 2));
        _camera.Bounds = new Rect2(-MapSize, -150f, 2 * MapSize, MapSize + 300f);
        _infoHeader = $"OS: {OS.GetName()}  ·  Godot {Engine.GetVersionInfo()["string"].AsString()}  ·  .NET {System.Environment.Version}";
    }

    // ---------- Koordinatlar ----------
    private static Vector2 Iso(Vector2 w) => new(w.X - w.Y, (w.X + w.Y) * 0.5f);
    private static Vector2 Iso(float x, float y) => new(x - y, (x + y) * 0.5f);

    /// <summary>Kanvas (GetGlobalMousePosition) -> dünya. Kamera kaydırma/zoom kanvas dönüşümünde olduğundan doğrudan tersidir.</summary>
    private static Vector2 ScreenToWorld(Vector2 c) => new(c.X / 2f + c.Y, c.Y - c.X / 2f);

    private static Vector2I WorldToCell(Vector2 w) => new(Mathf.FloorToInt(w.X / T), Mathf.FloorToInt(w.Y / T));
    private static Vector2 CellCenter(Vector2I c) => new((c.X + 0.5f) * T, (c.Y + 0.5f) * T);
    private static bool InMap(Vector2I c) => c.X >= 0 && c.Y >= 0 && c.X < N && c.Y < N;
    private static bool InsideMap(Vector2 w) => w.X >= 0 && w.Y >= 0 && w.X < MapSize && w.Y < MapSize;
    private static Vector2 ClampToMap(Vector2 w) =>
        new(Mathf.Clamp(w.X, 0.01f, MapSize - 0.01f), Mathf.Clamp(w.Y, 0.01f, MapSize - 0.01f));

    private bool Solid(int x, int y) => InMap(new Vector2I(x, y)) && _height[x, y] > 0;

    private bool TryNearestWalkable(Vector2 w, out Vector2I best)
    {
        best = new Vector2I(-1, -1);
        float bestD = float.MaxValue;
        for (int x = 0; x < N; x++)
        for (int y = 0; y < N; y++)
        {
            if (_height[x, y] > 0) continue;
            float d = CellCenter(new Vector2I(x, y)).DistanceSquaredTo(w);
            if (d < bestD) { bestD = d; best = new Vector2I(x, y); }
        }
        return best.X >= 0;
    }

    /// <summary>A* yolunu hesaplar. Engel üstüne tıklanırsa en yakın yürünebilir karo; yol yoksa mevcut yol korunur.</summary>
    private bool SetDestination(Vector2 w)
    {
        Vector2I cell = WorldToCell(w);
        bool exact = InMap(cell) && !_astar.IsPointSolid(cell);
        if (!exact && !TryNearestWalkable(w, out cell)) return false;
        Vector2 final = exact ? w : CellCenter(cell);

        if (cell == _destCell && _waypoints.Count > 0)
        {
            _waypoints[^1] = final;
            return true;
        }

        Vector2I from = WorldToCell(_pos);
        if (!InMap(from) || _astar.IsPointSolid(from))
        {
            if (!TryNearestWalkable(_pos, out from)) return false;
        }

        var ids = _astar.GetIdPath(from, cell);
        if (ids.Count == 0) return false;

        _waypoints.Clear();
        for (int k = 1; k < ids.Count; k++) _waypoints.Add(CellCenter(ids[k]));
        if (_waypoints.Count == 0) _waypoints.Add(final);
        else _waypoints[^1] = final;
        _destCell = cell;
        return true;
    }

    // ---------- Girdi ve güncelleme ----------
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            Vector2 w = ScreenToWorld(GetGlobalMousePosition());
            if (!InsideMap(w)) return;
            if (SetDestination(w)) _markerTime = 0f;
            _following = true;
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        // Sol tık basılıyken hedef her karede farenin izometrik konumuna güncellenir (A* üzerinden)
        if (Input.IsMouseButtonPressed(MouseButton.Left))
        {
            if (_following) SetDestination(ClampToMap(ScreenToWorld(GetGlobalMousePosition())));
        }
        else
        {
            _following = false;
        }

        float remaining = WalkSpeed * dt;
        while (remaining > 0f && _waypoints.Count > 0)
        {
            Vector2 t = _waypoints[0];
            float d = _pos.DistanceTo(t);
            if (d <= remaining) { _pos = t; remaining -= d; _waypoints.RemoveAt(0); }
            else { _pos += (t - _pos) / d * remaining; remaining = 0f; }
        }
        if (_waypoints.Count == 0) _destCell = new Vector2I(-1, -1);

        if (_markerTime < 1f) _markerTime += dt;
        _info.Text = $"{_infoHeader}\n{Hint}   ·   Zoom {_camera.Zoom.X:0.00}x";
        QueueRedraw();
    }

    // ---------- Çizim ----------
    public override void _Draw()
    {
        float px = 1f / _camera.Zoom.X; // ekranda ~1 piksel

        // Harita kenar kalınlığı
        Vector2 right = Iso(MapSize, 0), bottom = Iso(MapSize, MapSize), left = Iso(0, MapSize);
        var slab = new Vector2(0, 18f);
        DrawColoredPolygon(new[] { left, bottom, bottom + slab, left + slab }, SlabLeft);
        DrawColoredPolygon(new[] { bottom, right, right + slab, bottom + slab }, SlabRight);

        // Zemin karoları ve ızgara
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

        DrawPath(px);

        // Derinliğe göre sıralı nesneler: blok derinliği = gridX + gridY + 1 (karo merkezi)
        _drawList.Clear();
        for (int x = 0; x < N; x++)
        for (int y = 0; y < N; y++)
            if (_height[x, y] > 0) _drawList.Add((x + y + 1f, x, y));
        _drawList.Add(((_pos.X + _pos.Y) / T, -1, -1));
        _drawList.Sort((a, b) => a.Depth.CompareTo(b.Depth));
        foreach (var item in _drawList)
        {
            if (item.X < 0) DrawCharacter();
            else DrawBlock(item.X, item.Y);
        }
    }

    private void DrawPath(float px)
    {
        if (_waypoints.Count == 0) return;
        Vector2 prev = Iso(_pos);
        foreach (Vector2 wp in _waypoints)
        {
            Vector2 cur = Iso(wp);
            DrawDashedLine(prev, cur, PathColor, 2f * px, 10f * px);
            prev = cur;
        }
        for (int i = 0; i < _waypoints.Count - 1; i++) DrawCircle(Iso(_waypoints[i]), 2.5f * px, PathColor);

        Vector2 end = Iso(_waypoints[^1]);
        float k = Mathf.Min(1f, _markerTime / 0.6f);
        DrawIsoEllipse(end, 12f + 10f * (1f - k), PathColor, false, 2f * px);
    }

    private void DrawBlock(int x, int y)
    {
        float h = _height[x, y];
        Color c = _blockColor[x, y];
        Vector2 a = Iso(x * T, y * T), b = Iso((x + 1) * T, y * T);
        Vector2 cc = Iso((x + 1) * T, (y + 1) * T), d = Iso(x * T, (y + 1) * T);
        var up = new Vector2(0, h);

        // Gölge
        var sh = new Vector2(8f, 6f);
        DrawColoredPolygon(new[] { d + sh, cc + sh, b + sh, b, cc, d }, new Color(0, 0, 0, 0.18f));

        DrawColoredPolygon(new[] { d, cc, cc - up, d - up }, c.Darkened(0.12f));   // +y yüzü
        DrawColoredPolygon(new[] { b, cc, cc - up, b - up }, c.Darkened(0.32f));   // +x yüzü
        DrawColoredPolygon(new[] { a - up, b - up, cc - up, d - up }, c.Lightened(0.08f));

        bool openY = !Solid(x, y + 1), openX = !Solid(x + 1, y);
        if (_windows[x, y] && h >= 50f)
        {
            int floors = (int)(h / 30f);
            for (int f = 0; f < floors; f++)
            {
                float h0 = f * 30f + 10f, h1 = h0 + 12f;
                if (openY) DrawColoredPolygon(FaceQuad(d, cc, 0.3f, 0.7f, h0, h1), Window);
                if (openX) DrawColoredPolygon(FaceQuad(b, cc, 0.3f, 0.7f, h0, h1), Window);
            }
        }

        // Yalnızca dış kenarlar
        if (openY) DrawLine(d - up, cc - up, Edge, -1f);
        if (openX) DrawLine(b - up, cc - up, Edge, -1f);
        if (!Solid(x, y - 1)) DrawLine(a - up, b - up, Edge, -1f);
        if (!Solid(x - 1, y)) DrawLine(a - up, d - up, Edge, -1f);
        if (openX && openY) DrawLine(cc, cc - up, Edge, -1f);
    }

    // Yüz üzerinde dörtgen: p0->p1 kenarı boyunca t0..t1, yerden h0..h1
    private static Vector2[] FaceQuad(Vector2 p0, Vector2 p1, float t0, float t1, float h0, float h1)
    {
        Vector2 q0 = p0.Lerp(p1, t0), q1 = p0.Lerp(p1, t1);
        return new[] { q0 - new Vector2(0, h0), q1 - new Vector2(0, h0), q1 - new Vector2(0, h1), q0 - new Vector2(0, h1) };
    }

    private void DrawCharacter()
    {
        Vector2 p = Iso(_pos);
        DrawIsoEllipse(p, 13f, Shadow, true, 1f);
        DrawRect(new Rect2(p.X - 6f, p.Y - 12f, 4.5f, 12f), BodyDark);
        DrawRect(new Rect2(p.X + 1.5f, p.Y - 12f, 4.5f, 12f), BodyDark);
        var body = new Rect2(p.X - 8f, p.Y - 31f, 16f, 20f);
        DrawRect(body, Body);
        DrawRect(body, BodyEdge, false, 1.5f);
        DrawCircle(new Vector2(p.X, p.Y - 37f), 6.5f, Skin);
        DrawColoredPolygon(new[]
        {
            new Vector2(p.X - 7.5f, p.Y - 38f), new Vector2(p.X - 5f, p.Y - 44f),
            new Vector2(p.X + 5f, p.Y - 44f), new Vector2(p.X + 7.5f, p.Y - 38f)
        }, BodyDark);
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
