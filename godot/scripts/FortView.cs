using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>v0.20 tahkimat sunumu: yerleştirme modu (B / T), karo önizlemesi, barikat ve mayın çizimi, HUD satırı.</summary>
public partial class Main
{
    private static readonly Color LootFort = new(0.86f, 0.72f, 0.48f), LootMine = new(0.98f, 0.36f, 0.42f);
    private static readonly Color FortGood = new(0.45f, 0.95f, 0.55f), FortBad = new(1f, 0.33f, 0.27f);
    private static readonly Color Plank = new(0.55f, 0.41f, 0.25f), Sandbag = new(0.66f, 0.58f, 0.41f), MineSteel = new(0.27f, 0.30f, 0.25f);
    private const float BarricadeHeight = 15f;

    private Label? _fortInfo;
    /// <summary>Etkin yerleştirme modu; null ise kapalı.</summary>
    internal FortKind? Placing { get; private set; }
    internal string FortText => _fortInfo?.Text ?? "";
    // Duraklatmada verilen, henüz işlenmemiş kurma emirleri: önizlemede dolu sayılır ve stoktan düşülür
    private readonly List<(FortKind Kind, Vector2I Cell)> _fortOrders = new();

    private static string FortName(FortKind kind) => kind == FortKind.Barricade ? "Barikat" : "Mayın";

    private int FortLeft(FortKind kind)
    {
        int n = _battle.FortStock(kind);
        foreach (var o in _fortOrders) if (o.Kind == kind) n--;
        return n;
    }

    private void TogglePlacing(FortKind kind)
    {
        _attackArmed = false;
        if (Placing == kind) { Placing = null; return; }
        Placing = null;
        if (_selection.SelectedSoldierIds.Count == 0) { _timeHud.Flash("Önce dışarıdaki bir askeri seç", SaveWarn); return; }
        if (FortLeft(kind) <= 0) { _timeHud.Flash($"{FortName(kind)} kalmadı", SaveWarn); return; }
        Placing = kind;
    }

    private FortCheck CheckPlacing(FortKind kind, Vector2 at, out Vector2I cell, out Soldier? builder)
    {
        FortCheck check = _battle.CheckFort(kind, _selection.SelectedSoldierIds, at, out cell, out builder);
        if (check != FortCheck.Ok) return check;
        if (FortLeft(kind) <= 0) return FortCheck.NoStock;
        foreach (var o in _fortOrders) if (o.Cell == cell) return FortCheck.Occupied;
        return FortCheck.Ok;
    }

    /// <summary>Sol tık: geçerli karoya kurma emri verir. Mod, stok bitene veya kapatılana kadar açık kalır.</summary>
    private void PlaceAt(Vector2 at)
    {
        if (Placing is not FortKind kind) return;
        FortCheck check = CheckPlacing(kind, at, out Vector2I cell, out _);
        if (check != FortCheck.Ok) { _timeHud.Flash(FortReason(check), SaveWarn); return; }
        _battle.Queue(BattleOrder.Fortify(kind, _selection.SelectedSoldierIds, CellCenter(cell)));
        _fortOrders.Add((kind, cell));
        if (FortLeft(kind) <= 0) Placing = null;
    }

    private static string FortReason(FortCheck check) => check switch
    {
        FortCheck.NoStock => "Stok kalmadı",
        FortCheck.NoBuilder => "Önce dışarıdaki bir askeri seç",
        FortCheck.TooFar => "Asker çok uzak (3 karo)",
        FortCheck.Occupied => "Karo dolu",
        _ => "Buraya kurulamaz",
    };

    private void UpdateFortInfo()
    {
        if (_fortInfo == null) return;
        if (Placing != null && _selection.SelectedSoldierIds.Count == 0) Placing = null;   // seçim kalktı veya asker bindi
        string stock = $"Barikat {FortLeft(FortKind.Barricade)} (B)    ·    Mayın {FortLeft(FortKind.Mine)} (T)";
        _fortInfo.Text = Placing is FortKind kind ? $"{stock}    ·    YERLEŞTİR: {(kind == FortKind.Barricade ? "BARİKAT" : "MAYIN")}  (sol tık kur, sağ tık / Esc bitir)" : stock;
        _fortInfo.Modulate = Placing != null ? FortGood.Lightened(0.3f) : Colors.White;
    }

    // ---------- Çizim ----------

    private static Vector2[] CellCorners(Vector2I c, float inset = 0f)
    {
        float x0 = c.X * T + inset, y0 = c.Y * T + inset, x1 = (c.X + 1) * T - inset, y1 = (c.Y + 1) * T - inset;
        return new[] { Iso(x0, y0), Iso(x1, y0), Iso(x1, y1), Iso(x0, y1) };
    }

    private void CollectForts(Rect2 cull)
    {
        for (int i = 0; i < _battle.Barricades.Count; i++)
            if (cull.HasPoint(Iso(_battle.Barricades[i].Position))) _drawList.Add((LayerDepth(_battle.Barricades[i].Position), 9, i));
    }

    /// <summary>Mayınlar yere gömülüdür: birimlerin altında kalmaları için derinlik listesine girmez.</summary>
    private void DrawMines(float px)
    {
        var cull = (GetCanvasTransform().AffineInverse() * GetViewportRect()).Grow(48);
        foreach (var m in _battle.Mines)
        {
            Vector2 g = Iso(m.Position);
            if (!cull.HasPoint(g)) continue;
            DrawIsoEllipse(g + new Vector2(0, 1.5f), 11f, Shadow, true, 1f);
            DrawIsoEllipse(g, 10f, MineSteel.Darkened(0.35f), true, 1f);
            DrawIsoEllipse(g - new Vector2(0, 2f), 9f, MineSteel, true, 1f);
            DrawIsoEllipse(g - new Vector2(0, 3f), 4f, MineSteel.Lightened(0.18f), true, 1f);
            DrawIsoEllipse(g, Battle.MineTriggerRadius, LootMine with { A = _battle.Armed(m) ? 0.45f : 0.15f }, false, 1.2f * px);
        }
    }

    /// <summary>Bir karoluk alçak siper: kum torbası gövde, önde çapraz kalaslar. Hasar arttıkça koyulaşır.</summary>
    private void DrawBarricade(Vector2I cell, float health, float flash, float alpha = 1f)
    {
        Vector2[] p = CellCorners(cell, 5f);
        var up = new Vector2(0, BarricadeHeight);
        Color bag = Flash(Sandbag.Darkened(0.35f * (1f - health)), flash) with { A = alpha };
        Color wood = Flash(Plank.Darkened(0.3f * (1f - health)), flash) with { A = alpha };
        Vector2[] shadow = CellCorners(cell, 2f);
        FillPolygon(this, new[] { shadow[3], shadow[2], shadow[1], shadow[1] + new Vector2(4, 4), shadow[2] + new Vector2(2, 6), shadow[3] + new Vector2(0, 4) }, new Color(0, 0, 0, 0.25f * alpha));
        FillPolygon(this, new[] { p[3], p[2], p[2] - up, p[3] - up }, bag.Darkened(0.10f));
        FillPolygon(this, new[] { p[1], p[2], p[2] - up, p[1] - up }, bag.Darkened(0.28f));
        FillPolygon(this, new[] { p[0] - up, p[1] - up, p[2] - up, p[3] - up }, bag.Lightened(0.08f));
        Color seam = new(0.12f, 0.10f, 0.07f, 0.5f * alpha);
        foreach (var (a, b) in new[] { (p[3], p[2]), (p[1], p[2]) })
        {
            DrawLine(a - up * 0.5f, b - up * 0.5f, seam, 1f);
            for (int k = 1; k < 4; k++)
            {
                Vector2 q = a.Lerp(b, k / 4f);
                DrawLine(q - up * (k % 2 == 0 ? 0f : 0.5f), q - up * (k % 2 == 0 ? 0.5f : 1f), seam, 1f);
            }
            DrawLine(a.Lerp(b, 0.08f) - up * 0.1f, a.Lerp(b, 0.92f) - up * 1.15f, wood, 3f);
            if (health > 0.5f) DrawLine(a.Lerp(b, 0.08f) - up * 1.15f, a.Lerp(b, 0.92f) - up * 0.1f, wood.Darkened(0.12f), 3f);
        }
        // Üstte torba araları: ateş mevzisi olduğu üstten de anlaşılır
        for (int k = 1; k < 3; k++) DrawLine(p[0].Lerp(p[1], k / 3f) - up, p[3].Lerp(p[2], k / 3f) - up, seam, 1f);
        DrawPolyline(new[] { p[0] - up, p[1] - up, p[2] - up, p[3] - up, p[0] - up }, Edge with { A = Edge.A * alpha }, -1f);
    }

    /// <summary>Karanlığın üstünde: hasarlı barikatın can çubuğu ve mayın ışığı (kurulurken hızlı sarı, etkinken yavaş kırmızı).</summary>
    private void DrawFortStatus()
    {
        var cull = (GetCanvasTransform().AffineInverse() * GetViewportRect()).Grow(48);
        foreach (var b in _battle.Barricades)
        {
            if (b.Hp >= Barricade.MaxHp || !cull.HasPoint(Iso(b.Position))) continue;
            float share = b.Hp / Barricade.MaxHp;
            Vector2 at = Iso(b.Position) - new Vector2(17f, 34f);
            DrawRect(new Rect2(at - Vector2.One, new Vector2(36f, 6f)), new Color(0.05f, 0.05f, 0.05f, 0.8f));
            DrawRect(new Rect2(at, new Vector2(34f * share, 4f)), share < 0.3f ? WarnColor : LootFort);
        }
        foreach (var m in _battle.Mines)
        {
            Vector2 g = Iso(m.Position) - new Vector2(0, 4f);
            if (!cull.HasPoint(g)) continue;
            bool armed = _battle.Armed(m);
            float blink = 0.5f + 0.5f * Mathf.Sin(_clock * (armed ? 4f : 22f));
            Color light = armed ? WarnColor : LootAmmo;
            DrawCircle(g, 4.5f, light with { A = 0.28f * blink });
            DrawCircle(g, 1.8f, light with { A = 0.35f + 0.65f * blink });
        }
    }

    /// <summary>Yerleştirme modu: imlecin karosu yeşil / kırmızı, seçili askerin erişimi ve mayının etki alanı.</summary>
    private void DrawPlacing(float px)
    {
        foreach (var o in _fortOrders) Tile(o.Cell, FortGood with { A = 0.7f });
        if (Placing is not FortKind kind || !_time.CanOrder) return;
        Vector2 at = CanvasToWorld(GetGlobalMousePosition());
        if (!_map.InsideMap(at)) return;
        FortCheck check = CheckPlacing(kind, at, out Vector2I cell, out Soldier? builder);
        Color c = check == FortCheck.Ok ? FortGood : FortBad;
        if (builder != null)
        {
            Vector2 from = Iso(RenderPosition(builder));
            DrawIsoEllipse(from, Battle.BuildRange, FortGood with { A = 0.35f }, false, 1.4f * px);
            DrawDashedLine(from, Iso(CellCenter(cell)), c with { A = 0.6f }, 1.4f * px, 6f * px);
        }
        if (kind == FortKind.Barricade) DrawBarricade(cell, 1f, 0f, check == FortCheck.Ok ? 0.55f : 0.25f);
        else
        {
            DrawIsoEllipse(Iso(CellCenter(cell)), 10f, MineSteel with { A = 0.7f }, true, 1f);
            DrawIsoEllipse(Iso(CellCenter(cell)), Battle.MineRadius, c with { A = 0.5f }, false, 1.4f * px);
        }
        Tile(cell, c);
        if (check == FortCheck.Ok) return;
        Vector2 q = Iso(CellCenter(cell)) - new Vector2(0, 26f);
        DrawLine(q + new Vector2(-6, -6), q + new Vector2(6, 6), FortBad, 3f);
        DrawLine(q + new Vector2(-6, 6), q + new Vector2(6, -6), FortBad, 3f);

        void Tile(Vector2I at, Color color)
        {
            Vector2[] p = CellCorners(at, 1f);
            FillPolygon(this, p, color with { A = 0.22f * color.A });
            DrawPolyline(new[] { p[0], p[1], p[2], p[3], p[0] }, color, 2f * px);
        }
    }

    private void DrawFortLoot(LootCache c, Vector2 top, Vector2 front, Vector2 side, Vector2 up)
    {
        if (c.Kind == CacheKind.Fort)
        {
            // Sandığa bağlı çapraz kalaslar
            DrawLine(top + new Vector2(-8f, 2f), top + new Vector2(8f, -4f), Plank.Lightened(0.15f), 3f);
            DrawLine(top + new Vector2(-8f, -4f), top + new Vector2(8f, 2f), Plank, 3f);
            return;
        }
        FillPolygon(this, new[] { front - up * 0.35f, side - up * 0.35f, side - up * 0.65f, front - up * 0.65f }, LootMine);
        DrawIsoEllipse(top - new Vector2(0, 1f), 6f, MineSteel, true, 1f);
        DrawCircle(top - new Vector2(0, 2f), 1.7f, LootMine);
    }
}
