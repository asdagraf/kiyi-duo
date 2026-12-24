using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// Izgara, geçilemeyen bloklar ve AStarGrid2D yol bulma. Çizim içermez.
/// </summary>
public sealed class WorldMap
{
    public static readonly Color Stone = new(0.55f, 0.52f, 0.46f);
    public static readonly Color Brick = new(0.52f, 0.42f, 0.36f);
    public static readonly Color Concrete = new(0.47f, 0.47f, 0.43f);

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
    private readonly Color[,] _color = new Color[N, N];
    private readonly bool[,] _windows = new bool[N, N];

    /// <summary>Haritanın kenarındaki yürünebilir karolar (zombi doğma noktaları).</summary>
    public IReadOnlyList<Vector2I> EdgeCells { get; }

    public County? County { get; }
    public int Size => County?.Size ?? N;
    private readonly CountyPaths? _paths;

    public WorldMap(County county)
    {
        County = county;
        _paths = new CountyPaths(county);
        EdgeCells = System.Array.Empty<Vector2I>();
    }

    public WorldMap()
    {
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
                    _color[x, y] = o.Color;
                    _windows[x, y] = o.Windows;
                    _astar.SetPointSolid(new Vector2I(x, y), true);
                }
        }

        var edges = new List<Vector2I>();
        for (int x = 0; x < N; x++)
            for (int y = 0; y < N; y++)
            {
                bool edge = x == 0 || y == 0 || x == N - 1 || y == N - 1;
                if (edge && _height[x, y] <= 0) edges.Add(new Vector2I(x, y));
            }
        EdgeCells = edges;
    }

    public bool InMap(Vector2I c) => c.X >= 0 && c.Y >= 0 && c.X < Size && c.Y < Size;
    public bool InsideMap(Vector2 w) => w.X >= 0 && w.Y >= 0 && w.X < Size * T && w.Y < Size * T;
    public Vector2 ClampToMap(Vector2 w) =>
        new(Mathf.Clamp(w.X, 0.01f, Size * T - 0.01f), Mathf.Clamp(w.Y, 0.01f, Size * T - 0.01f));

    public bool Solid(int x, int y) => InMap(new Vector2I(x, y)) && !Walkable(new Vector2I(x, y));
    public bool Walkable(Vector2I c) => InMap(c) && (County != null ? !County.Blocked[County.Index(c.X, c.Y)] : _height[c.X, c.Y] <= 0);
    public bool Walkable(Vector2 w) => Walkable(WorldToCell(w));

    public float Height(int x, int y) => _height[x, y];
    public Color BlockColor(int x, int y) => _color[x, y];
    public bool HasWindows(int x, int y) => _windows[x, y];

    public bool TryNearestWalkable(Vector2 w, out Vector2I best)
    {
        best = new Vector2I(-1, -1);
        float bestD = float.MaxValue;
        if (County != null)
        {
            var center = WorldToCell(ClampToMap(w));
            for (int r = 0; r < Size; r++)
            {
                for (int y = -r; y <= r; y++)
                    for (int x = -r; x <= r; x += Mathf.Abs(y) == r ? 1 : 2 * r)
                    {
                        var cell = center + new Vector2I(x, y);
                        if (!Walkable(cell)) continue;
                        float distance = CellCenter(cell).DistanceSquaredTo(w);
                        if (distance < bestD) { bestD = distance; best = cell; }
                    }
                if (bestD <= r * T * r * T) return true;
            }
            return best.X >= 0;
        }
        for (int x = 0; x < N; x++)
            for (int y = 0; y < N; y++)
            {
                if (_height[x, y] > 0) continue;
                float d = CellCenter(new Vector2I(x, y)).DistanceSquaredTo(w);
                if (d < bestD) { bestD = d; best = new Vector2I(x, y); }
            }
        return best.X >= 0;
    }

    /// <summary>Konumun karosu engelliyse en yakın yürünebilir karoyu verir.</summary>
    public Vector2I WalkableCellOf(Vector2 w)
    {
        Vector2I c = WorldToCell(w);
        if (Walkable(c)) return c;
        return TryNearestWalkable(w, out Vector2I n) ? n : c;
    }

    /// <summary>Barikatları ek maliyetli karo sayan yol: dolanmak bu maliyetten ucuzsa çevrelerinden geçer.</summary>
    /// <param name="barricades">Açık dünyada ek maliyetle geçilebilen karolar (anahtar x + y × Size).</param>
    public List<Vector2I> FindPath(Vector2I from, Vector2I to, IReadOnlyList<PathObstacle>? avoid,
        IReadOnlyDictionary<int, Barricade> barricades, int barricadeCost) =>
        _paths == null ? FindPath(from, to) : Walkable(from) && Walkable(to) ? _paths.Find(from, to, avoid, barricades, barricadeCost) : new List<Vector2I>();

    /// <summary>A* karo yolu (başlangıç dahil). Yol yoksa boş liste.</summary>
    public List<Vector2I> FindPath(Vector2I from, Vector2I to)
    {
        var result = new List<Vector2I>();
        if (!Walkable(from) || !Walkable(to)) return result;
        if (_paths != null) return _paths.Find(from, to);
        foreach (Vector2I c in _astar.GetIdPath(from, to)) result.Add(c);
        return result;
    }

    /// <summary>Açık dünyada geçici daire engellerin çevresinden dolaşan yol; yoksa boş liste.</summary>
    public List<Vector2I> FindPathAround(Vector2I from, Vector2I to, IReadOnlyList<PathObstacle> avoid) =>
        _paths == null ? FindPath(from, to) : Walkable(from) && Walkable(to) ? _paths.Find(from, to, avoid) : new List<Vector2I>();

    /// <summary>Karo görüşü keser mi: bina ve engeller evet, su (geçilmez ama alçak) hayır.</summary>
    public bool BlocksSight(int x, int y)
    {
        var c = new Vector2I(x, y);
        if (!InMap(c)) return true;
        if (County != null) { int i = County.Index(x, y); return County.Blocked[i] && County.Tiles[i] != Land.Water; }
        return _height[x, y] > 0;
    }

    /// <summary>
    /// Izgara DDA ışını (Amanatides–Woo): a'dan b'ye geçilen her karo sırayla denetlenir, başlangıç ve bitiş karosu hariç.
    /// Örneklemeli LineOfSight'tan farklı olarak ince köşeleri atlamaz ve ışın uzunluğuyla doğrusal çalışır.
    /// </summary>
    public bool ClearSight(Vector2 a, Vector2 b)
    {
        Vector2 pa = a / T, pb = b / T;
        int x = Mathf.FloorToInt(pa.X), y = Mathf.FloorToInt(pa.Y);
        int ex = Mathf.FloorToInt(pb.X), ey = Mathf.FloorToInt(pb.Y);
        Vector2 d = pb - pa;
        int sx = d.X > 0 ? 1 : -1, sy = d.Y > 0 ? 1 : -1;
        float tdx = d.X != 0 ? Mathf.Abs(1f / d.X) : float.MaxValue;
        float tdy = d.Y != 0 ? Mathf.Abs(1f / d.Y) : float.MaxValue;
        float tx = d.X != 0 ? ((sx > 0 ? x + 1 - pa.X : pa.X - x) * tdx) : float.MaxValue;
        float ty = d.Y != 0 ? ((sy > 0 ? y + 1 - pa.Y : pa.Y - y) * tdy) : float.MaxValue;
        int guard = Mathf.Abs(ex - x) + Mathf.Abs(ey - y) + 2;
        while ((x != ex || y != ey) && guard-- > 0)
        {
            if (tx < ty) { x += sx; tx += tdx; } else { y += sy; ty += tdy; }
            if ((x != ex || y != ey) && BlocksSight(x, y)) return false;
        }
        return true;
    }

    /// <summary>İki dünya noktası arasında engel var mı (karo örneklemesiyle).</summary>
    public bool LineOfSight(Vector2 a, Vector2 b)
    {
        float dist = a.DistanceTo(b);
        int steps = Mathf.Max(1, Mathf.CeilToInt(dist / 8f));
        for (int i = 1; i < steps; i++)
        {
            Vector2I c = WorldToCell(a.Lerp(b, (float)i / steps));
            if (!Walkable(c)) return false;
        }
        return true;
    }
}
