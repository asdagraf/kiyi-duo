using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// Sağ alt köşedeki taktik minimap. Harita, ekranla aynı yönde duran bir karo (eşkenar dörtgen) olarak
/// çizilir: binalar, askerler, ambulans, sandıklar, zombiler ve kameranın gördüğü alan.
/// </summary>
public partial class Minimap : Control
{
    private static readonly Color Panel = new(0.06f, 0.065f, 0.055f, 0.62f);
    private static readonly Color Border = new(0.851f, 0.827f, 0.761f, 0.45f);
    private static readonly Color Ground = new(0.33f, 0.36f, 0.27f, 0.55f);
    private static readonly Color Building = new(0.20f, 0.20f, 0.20f, 0.95f);
    private static readonly Color SoldierDot = new(0.55f, 0.80f, 1f);
    private static readonly Color ZombieDot = new(0.92f, 0.28f, 0.24f);
    private static readonly Color AmbWhite = new(0.95f, 0.95f, 0.92f);
    private static readonly Color AmbRed = new(0.85f, 0.25f, 0.22f);
    private static readonly Color MedDot = new(0.45f, 0.88f, 0.48f);
    private static readonly Color AmmoDot = new(1f, 0.66f, 0.22f);
    private static readonly Color GrenadeDot = new(1f, 0.38f, 0.16f);
    private static readonly Color ViewFrame = new(1f, 1f, 1f, 0.55f);

    public ImageTexture? CountyMap { get; set; }
    private Battle? _battle;
    private WorldMap? _map;
    private CanvasItem? _world;

    public void Setup(Battle battle, WorldMap map, CanvasItem world)
    {
        _battle = battle;
        _map = map;
        _world = world;
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Dünya → minimap: 2:1 izometrik yerine 1:1 karo, ekran yönleriyle aynı.</summary>
    private Vector2 M(Vector2 w)
    {
        if (CountyMap != null) return w / (_map!.Size * T) * Size;
        float half = Size.X / 2f, k = Size.Y / 2f;
        return new Vector2(half + (w.X - w.Y) / MapSize * half, (w.X + w.Y) / MapSize * k);
    }

    public override void _Draw()
    {
        if (_battle == null || _map == null || _world == null) return;
        var rect = new Rect2(Vector2.Zero, Size);
        DrawRect(rect, Panel);

        if (CountyMap != null) DrawTextureRect(CountyMap, rect, false);
        else
        {
            DrawColoredPolygon(new[] { M(Vector2.Zero), M(new Vector2(MapSize, 0)), M(new Vector2(MapSize, MapSize)), M(new Vector2(0, MapSize)) }, Ground);

            // Binalar / engeller
            for (int x = 0; x < N; x++)
                for (int y = 0; y < N; y++)
                {
                    if (_map.Height(x, y) <= 0) continue;
                    DrawColoredPolygon(new[]
                    {
                    M(new Vector2(x * T, y * T)), M(new Vector2((x + 1) * T, y * T)),
                    M(new Vector2((x + 1) * T, (y + 1) * T)), M(new Vector2(x * T, (y + 1) * T))
                }, Building);
                }
        }

        // Bomba hedefleri
        foreach (Grenade g in _battle.Grenades)
            DrawArc(M(g.To), Battle.GrenadeRadius / (_map.Size * T) * Size.X / 2f * 1.4f, 0f, Mathf.Tau, 16, AmmoDot with { A = 0.8f }, 1f);

        // Sandıklar
        foreach (SupplyCrate c in _battle.Crates)
        {
            Vector2 p = M(c.Position);
            DrawRect(new Rect2(p.X - 2.5f, p.Y - 2.5f, 5f, 5f), c.Kind == CrateKind.Medical ? MedDot : AmmoDot);
        }

        // Kalıcı ikmal: mermi amber, sağlık yeşil, bomba turuncu, yakıt turkuaz, tamir leylak (küçük kare)
        if (_battle.Loot is LootCaches loot)
            foreach (LootCache c in loot.Open)
            {
                Vector2 p = M(c.Position);
                Color col = c.Kind switch { CacheKind.Ammo => AmmoDot, CacheKind.Medical => MedDot, CacheKind.Grenade => GrenadeDot, _ => Main.LootColor(c.Kind) };
                DrawRect(new Rect2(p.X - 1f, p.Y - 1f, 2f, 2f), col with { A = 0.9f });
            }
        // Kurulu barikat (kum rengi) ve mayın (kırmızı)
        foreach (var b in _battle.Barricades) DrawRect(new Rect2(M(b.Position) - Vector2.One, new Vector2(2.4f, 2.4f)), Main.LootColor(CacheKind.Fort));
        foreach (var m in _battle.Mines) DrawCircle(M(m.Position), 1.3f, Main.LootColor(CacheKind.Mine));
        foreach (var bag in _battle.Bags) DrawCircle(M(bag.Position), 1.8f, new Color(1f, 0.86f, 0.42f));
        // Zombiler (Tank daha büyük)
        if (_battle.Population is ZombiePopulation pop)
            foreach (Zombie z in pop.Roaming) DrawCircle(M(z.Position), 1.1f, ZombieDot with { A = 0.45f });
        foreach (Zombie z in _battle.Zombies)
            DrawCircle(M(z.Position), z.Kind == ZombieKind.Tank ? 2.6f : z.Kind == ZombieKind.Screamer ? 2.2f : 1.6f, z.Kind == ZombieKind.Screamer ? Main.ScreamerMark : ZombieDot);

        // Ambulans: yönüne dönük küçük beyaz dikdörtgen, ortası kırmızı
        HealStation h = _battle.Heal;
        Vector2 ap = M(h.Position);
        Vector2 fwd = (M(h.Position + new Vector2(Mathf.Cos(h.Facing), Mathf.Sin(h.Facing)) * 10f) - ap).Normalized();
        Vector2 side = fwd.Orthogonal();
        DrawColoredPolygon(new[] { ap + fwd * 4.5f + side * 2.5f, ap + fwd * 4.5f - side * 2.5f, ap - fwd * 4.5f - side * 2.5f, ap - fwd * 4.5f + side * 2.5f }, AmbWhite);
        DrawRect(new Rect2(ap.X - 1.2f, ap.Y - 1.2f, 2.4f, 2.4f), AmbRed);
        if (h.HasDriver) DrawArc(ap, 6.5f, 0f, Mathf.Tau, 16, AmbWhite with { A = 0.5f }, 1f);

        if (_battle.Jeep is Jeep jeep)
        {
            Vector2 jp = M(jeep.Position);
            DrawRect(new Rect2(jp.X - 2.5f, jp.Y - 2.5f, 5f, 5f), new Color(0.55f, 0.6f, 0.35f));
            if (jeep.HasDriver) DrawArc(jp, 6f, 0f, Mathf.Tau, 16, AmbWhite with { A = 0.5f }, 1f);
        }

        // Askerler
        foreach (Soldier s in _battle.Soldiers)
        {
            DrawCircle(M(s.Position), 2.4f, new Color(0.05f, 0.08f, 0.12f));
            DrawCircle(M(s.Position), 1.8f, SoldierDot);
        }

        // Kameranın gördüğü alan: ekran köşeleri → dünya → minimap
        Transform2D toCanvas = _world.GetCanvasTransform().AffineInverse();
        Vector2 vs = _world.GetViewportRect().Size;
        Vector2[] corners = { Vector2.Zero, new(vs.X, 0), vs, new(0, vs.Y) };
        var frame = new Vector2[5];
        for (int i = 0; i < 4; i++) frame[i] = M(CanvasToWorld(toCanvas * corners[i]));
        frame[4] = frame[0];
        DrawPolyline(frame, ViewFrame, 1f);

        DrawRect(rect, Border, false, 1f);
    }
}
