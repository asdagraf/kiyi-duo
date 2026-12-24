using System;
using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

public enum FortKind : byte { Barricade, Mine }

/// <summary>Yerleştirme denetiminin sonucu; önizleme rengi ve HUD uyarısı bundan üretilir.</summary>
public enum FortCheck : byte { Ok, NoStock, NoBuilder, TooFar, Blocked, Occupied }

/// <summary>Bir karoyu kaplayan alçak siper: asker, zombi ve aracı durdurur; asker arkasından ateş eder.</summary>
public sealed class Barricade
{
    public const float MaxHp = 400f;
    public readonly Vector2I Cell;
    public Vector2 Position => CellCenter(Cell);
    public float Hp = MaxHp;
    /// <summary>Son vuruş olayının adımı (olay aralığı ve parlama için).</summary>
    public long HitTick = -9999;

    public Barricade(Vector2I cell) => Cell = cell;
}

/// <summary>Kurulduktan sonra <see cref="ArmTick"/> adımında etkinleşen, yalnızca zombinin tetiklediği mayın.</summary>
public sealed class Mine
{
    public readonly Vector2I Cell;
    public readonly long ArmTick;
    public Vector2 Position => CellCenter(Cell);

    public Mine(Vector2I cell, long armTick)
    {
        Cell = cell;
        ArmTick = armTick;
    }
}

/// <summary>
/// v0.20 açık dünya tahkimatı. Barikat haritaya yazılmaz: harita paylaşılan ve tohumdan gelen veridir. Asker, zombi ve
/// araç hareketi barikat karolarını ayrıca denetler, ateş ve görüş hattı denetlemez (alçak siper). Arenada kurulamaz.
/// </summary>
public sealed partial class Battle
{
    public const int StartBarricades = 3, StartMines = 3, MaxFortStock = 8, FortsPerCache = 2;
    public const float BuildRange = 3f * T;              // asker ile karo merkezi arası
    public const int MineArmTicks = SimulationClock.Hz;  // 1 sn
    public const float MineTriggerRadius = 0.6f * T;
    public const float MineRadius = 2.2f * T;
    public const float MineDamage = 320f;                // merkezde; kenarda %40
    private const int BarricadeHitInterval = 27;         // vuruş olayı en sık 0,45 sn'de bir
    // Rotada barikat karosunun ek maliyeti (yol karosu 10, çayır 13). Zombi yaklaşık 20 karodan uzun dolanmak yerine kırar;
    // asker ve araç ancak çok uzun dolanma yerine barikatın önünde durur. Sonlu maliyet, kapalı geçitte tüm haritanın taranmasını önler.
    private const int ZombieBreakCost = 240, BarricadeDetourCost = 2000;

    private readonly List<Barricade> _barricades = new();
    private readonly Dictionary<int, Barricade> _barricadeCells = new();
    private readonly List<Mine> _mines = new();
    public IReadOnlyList<Barricade> Barricades => _barricades;
    public IReadOnlyList<Mine> Mines => _mines;
    public int BarricadeStock { get; internal set; }
    public int MineStock { get; internal set; }

    public void UseFortifications()
    {
        BarricadeStock = StartBarricades;
        MineStock = StartMines;
    }

    public int FortStock(FortKind kind) => kind == FortKind.Barricade ? BarricadeStock : MineStock;
    public bool Armed(Mine m) => Tick >= m.ArmTick;

    private int CellKey(Vector2I c) => c.X + c.Y * Map.Size;

    public Barricade? BarricadeAt(Vector2I cell) =>
        _barricadeCells.Count > 0 && Map.InMap(cell) && _barricadeCells.TryGetValue(CellKey(cell), out var b) ? b : null;

    // ---------- Yerleştirme ----------

    /// <summary>Hedef karoya, verilen dışarıdaki askerlerden en yakını kurabilir mi. Önizleme ve emir aynı denetimi kullanır.</summary>
    public FortCheck CheckFort(FortKind kind, IReadOnlyCollection<int> soldiers, Vector2 target, out Vector2I cell, out Soldier? builder)
    {
        cell = WorldToCell(target);
        builder = null;
        if (!OpenWorld || FortStock(kind) <= 0) return FortCheck.NoStock;
        Vector2 center = CellCenter(cell);
        float best = float.MaxValue;
        foreach (var s in Soldiers)
        {
            float d = s.Position.DistanceSquaredTo(center);
            if (s.Alive && Contains(soldiers, s.Id) && d < best) { best = d; builder = s; }
        }
        if (builder == null) return FortCheck.NoBuilder;
        if (!Map.Walkable(cell)) return FortCheck.Blocked;
        if (best > BuildRange * BuildRange) return FortCheck.TooFar;
        if (!Map.ClearSight(builder.Position, center)) return FortCheck.Blocked;
        if (BarricadeAt(cell) != null) return FortCheck.Occupied;
        foreach (var m in _mines) if (m.Cell == cell) return FortCheck.Occupied;
        foreach (var v in Vehicles)
        {
            Vector2 gap = (v.Position - center).Abs() - new Vector2(T / 2, T / 2);
            if (new Vector2(Mathf.Max(0f, gap.X), Mathf.Max(0f, gap.Y)).Length() < v.Body) return FortCheck.Occupied;
        }
        if (kind == FortKind.Mine) return FortCheck.Ok;
        // Barikat kimsenin üstüne kurulmaz
        foreach (var s in Soldiers) if (s.Alive && WorldToCell(s.Position) == cell) return FortCheck.Occupied;
        foreach (var z in Zombies) if (z.Alive && WorldToCell(z.Position) == cell) return FortCheck.Occupied;
        if (Population != null)
            foreach (var z in Population.Roaming) if (WorldToCell(z.Position) == cell) return FortCheck.Occupied;
        return FortCheck.Ok;
    }

    internal bool PlaceFort(FortKind kind, IReadOnlyCollection<int> soldiers, Vector2 target)
    {
        if (CheckFort(kind, soldiers, target, out Vector2I cell, out Soldier? builder) != FortCheck.Ok) return false;
        Vector2 delta = CellCenter(cell) - builder!.Position;
        if (delta.LengthSquared() > 0.01f) builder.Facing = Mathf.Atan2(delta.Y, delta.X);
        if (kind == FortKind.Barricade)
        {
            BarricadeStock--;
            AddBarricade(new Barricade(cell));
        }
        else
        {
            MineStock--;
            AddMine(new Mine(cell, Tick + MineArmTicks));
        }
        Events.Add(new BattleEvent(BattleEventKind.FortPlaced, CellCenter(cell), Vector2.Zero, (float)kind));
        return true;
    }

    internal void AddBarricade(Barricade b)
    {
        _barricades.Add(b);
        _barricadeCells[CellKey(b.Cell)] = b;
    }

    internal void AddMine(Mine m) => _mines.Add(m);

    /// <summary>İkmal: stoğa en çok 2 ekler; stok doluysa 0 döner ve kutu yerinde kalır.</summary>
    private int AddFortStock(FortKind kind)
    {
        int n = Math.Min(FortsPerCache, MaxFortStock - FortStock(kind));
        if (n <= 0) return 0;
        if (kind == FortKind.Barricade) BarricadeStock += n; else MineStock += n;
        return n;
    }

    // ---------- Barikat: hareket ----------

    /// <summary>Birim itilerek bu noktaya gidebilir mi. Bir barikatın içinde kalmış birim o karodan çıkabilir.</summary>
    private bool Fits(Unit u, Vector2 p) =>
        Map.Walkable(p) && (BarricadeAt(WorldToCell(p)) is not Barricade b || b == BarricadeAt(WorldToCell(u.Position)));

    /// <summary>Asker, zombi ve araç merkezi için geçilebilir nokta.</summary>
    internal bool Passable(Vector2 p) => Map.Walkable(p) && BarricadeAt(WorldToCell(p)) == null;

    /// <summary>Doğru parçası bir barikat karosundan geçiyor mu (köşe teması dahil).</summary>
    private bool BarricadeBetween(Vector2 a, Vector2 b)
    {
        foreach (var w in _barricades)
            if (HitsBox(a - w.Position, b - a, new Vector2(T / 2 + 0.5f, T / 2 + 0.5f))) return true;
        return false;
    }

    /// <summary>Zombi rotası: barikatın çevresinden; dolanma çok uzunsa ya da geçit kapalıysa barikatın içinden.</summary>
    private List<Vector2I> ZombiePath(Vector2I from, Vector2I to) =>
        _barricadeCells.Count == 0 ? Map.FindPath(from, to) : Map.FindPath(from, to, null, _barricadeCells, ZombieBreakCost);

    /// <summary>
    /// Bu adımda barikata giren zombi önceki yerinde kalır. Rotası barikatın içinden geçiyorsa saldırır; yalnızca köşesine
    /// sürtündüyse (itilme) rotasını yeniler.
    /// </summary>
    private void HoldAtBarricade(Zombie z, Vector2 before, float dt)
    {
        if (BarricadeAt(WorldToCell(z.Position)) is not Barricade b) return;
        z.Position = before;
        if (z.Waypoints.Count == 0 || WorldToCell(z.Waypoints[0]) != b.Cell) { z.RepathTimer = 0f; return; }
        b.Hp -= z.Stats.Dps * z.Stats.BarricadeScale * dt;
        if (b.Hp <= 0f)
        {
            _barricades.Remove(b);
            _barricadeCells.Remove(CellKey(b.Cell));
            Events.Add(new BattleEvent(BattleEventKind.BarricadeBroken, b.Position, Vector2.Zero, 1f));
        }
        else if (Tick - b.HitTick >= BarricadeHitInterval)
        {
            b.HitTick = Tick;
            Events.Add(new BattleEvent(BattleEventKind.BarricadeHit, b.Position, (b.Position - z.Position).Normalized(), z.Stats.Size));
        }
    }

    /// <summary>Asker ve araç rotası. Tek yol barikattan geçiyorsa rota barikatın önündeki karoda biter ve final oraya çekilir.</summary>
    private List<Vector2I> UnitPath(Vector2I from, Vector2I to, IReadOnlyList<PathObstacle>? avoid, ref Vector2 final)
    {
        if (_barricadeCells.Count == 0) return avoid == null ? Map.FindPath(from, to) : Map.FindPathAround(from, to, avoid);
        List<Vector2I> path = Map.FindPath(from, to, avoid, _barricadeCells, BarricadeDetourCost);
        int wall = path.FindIndex(1 <= path.Count ? 1 : 0, c => BarricadeAt(c) != null);
        if (wall < 0) return path;
        path.RemoveRange(wall, path.Count - wall);
        final = CellCenter(path[^1]);
        return path;
    }

    /// <summary>
    /// Barikata değen asker (rota çizildikten sonra kurulan barikat, itilme veya dizilim noktası) önceki yerinde kalır ve
    /// aynı hedefe yeni rota arar; saldırarak ilerleme sürer.
    /// </summary>
    private void HoldAtBarricade(Soldier s, Vector2 before)
    {
        if (BarricadeAt(WorldToCell(s.Position)) is not Barricade b || b == BarricadeAt(WorldToCell(before))) return;
        s.Position = before;
        if (s.Waypoints.Count == 0) return;
        Vector2 final = s.Waypoints[^1];
        bool attack = s.AttackMove;
        if (!RouteSoldier(s, Map.WalkableCellOf(final), final)) s.Waypoints.Clear();
        s.AttackMove = attack && s.Waypoints.Count > 0;
    }

    /// <summary>Hedef barikat karosuysa tıklanan noktaya en yakın boş karoya çekilir.</summary>
    private bool OffBarricade(Vector2 w, ref Vector2I cell, ref Vector2 final)
    {
        if (BarricadeAt(cell) == null) return true;
        Vector2I center = cell;
        float best = float.MaxValue;
        for (int r = 1; r <= 4 && best == float.MaxValue; r++)
            for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
            {
                Vector2I c = center + new Vector2I(x, y);
                float d = CellCenter(c).DistanceSquaredTo(w);
                if (d < best && Passable(CellCenter(c))) { best = d; cell = c; }
            }
        final = CellCenter(cell);
        return best < float.MaxValue;
    }

    /// <summary>Rotası çizildikten sonra kurulan barikata değen araç durur ve çevresinden yeni rota arar.</summary>
    private void HoldAtBarricade(Vehicle v, Vector2 before)
    {
        if (BarricadeAt(WorldToCell(v.Position)) == null) return;
        v.Position = before;
        v.CurrentSpeed = 0f;
        if (v.Waypoints.Count == 0) return;
        Vector2 final = v.Waypoints[^1];
        if (!RouteAround(v, final) && !RouteDirect(v, Map.WalkableCellOf(final), final)) Halt(v);
    }

    // ---------- Mayın ----------

    private void UpdateMines()
    {
        for (int i = 0; i < _mines.Count; i++)
        {
            Mine m = _mines[i];
            if (!Armed(m) || !Triggered(m.Position)) continue;
            _mines.RemoveAt(i--);
            Detonate(m.Position);
        }
    }

    private bool Triggered(Vector2 at)
    {
        const float rr = MineTriggerRadius * MineTriggerRadius;
        foreach (var z in Zombies) if (z.Alive && z.Position.DistanceSquaredTo(at) <= rr) return true;
        if (Population == null) return false;
        // Mangadan uzaktaki seyrek zombiler de mayına basar
        Population.Query(at, MineTriggerRadius, _heard);
        foreach (int id in _heard) if (Population.TierOf(id) == ZombieTier.Roaming) return true;
        return false;
    }

    /// <summary>
    /// Alan hasarı ve fırlatma. Dışarıdaki askerler el bombasındaki dost ateşi kadar hasar alır, araçlar almaz.
    /// Paylaşılan rastgele akış kullanılmaz.
    /// </summary>
    private void Detonate(Vector2 at)
    {
        bool friendly = false;
        foreach (var s in Soldiers)
        {
            float d = s.Position.DistanceTo(at);
            if (!s.Alive || d > MineRadius) continue;
            s.Hp -= GrenadeDamage * Mathf.Lerp(1f, 0.4f, d / MineRadius) * FriendlyFireFactor;
            s.HitFlash = HitFlashTime;
            s.FlashGap = 0.35f;
            friendly = true;
        }
        if (friendly) Events.Add(new BattleEvent(BattleEventKind.SoldierHit, at, Vector2.Zero, 1f));

        int hits = 0;
        foreach (var z in Zombies)
        {
            Vector2 delta = z.Position - at;
            float d = delta.Length();
            if (!z.Alive || d > MineRadius) continue;
            Blast(z, d);
            z.Knockback = (d > 0.001f ? delta / d : Vector2.Right) * GrenadeKnockback * (1f - 0.5f * d / MineRadius) / Mathf.Sqrt(z.Stats.Size);
            z.Waypoints.Clear();
            hits++;
        }
        if (Population != null)
        {
            Population.Query(at, MineRadius, _heard);
            foreach (int id in _heard)
            {
                if (Population.TierOf(id) == ZombieTier.Active || Population.Wake(id) is not Zombie z) continue;
                Blast(z, z.Position.DistanceTo(at));
                hits++;
                if (z.Alive) continue;
                // Aktif ölüler RemoveDeadZombies ile, seyrek ölüler burada düşer
                Events.Add(new BattleEvent(BattleEventKind.ZombieDied, z.Position, new Vector2(Mathf.Cos(z.Facing), Mathf.Sin(z.Facing)), z.Stats.Size));
                Population.Kill(z);
                Kills++;
            }
        }
        Events.Add(new BattleEvent(BattleEventKind.MineExploded, at, Vector2.Zero, hits));
        MakeNoise(at, NoiseGrenade, NoiseKind.Mine);

        static void Blast(Zombie z, float d)
        {
            z.Hp -= MineDamage * Mathf.Lerp(1f, 0.4f, d / MineRadius) * z.Stats.BlastScale;
            z.HitFlash = HitFlashTime;
        }
    }

    // ---------- Kayıt ----------

    private SaveForts CaptureForts()
    {
        var data = new SaveForts { BarricadeStock = BarricadeStock, MineStock = MineStock, Barricades = new SaveBarricade[_barricades.Count], Mines = new SaveMine[_mines.Count] };
        for (int i = 0; i < _barricades.Count; i++)
            data.Barricades[i] = new SaveBarricade { X = _barricades[i].Cell.X, Y = _barricades[i].Cell.Y, Hp = _barricades[i].Hp, HitTick = _barricades[i].HitTick };
        for (int i = 0; i < _mines.Count; i++)
            data.Mines[i] = new SaveMine { X = _mines[i].Cell.X, Y = _mines[i].Cell.Y, ArmTick = _mines[i].ArmTick };
        return data;
    }

    /// <summary>Şema 3 ve öncesinde tahkimat yoktur: manga başlangıç stoğuyla sürer.</summary>
    private void RestoreForts(SaveForts? data)
    {
        _barricades.Clear();
        _barricadeCells.Clear();
        _mines.Clear();
        if (data == null) { UseFortifications(); return; }
        BarricadeStock = data.BarricadeStock;
        MineStock = data.MineStock;
        foreach (var b in data.Barricades) AddBarricade(new Barricade(new Vector2I(b.X, b.Y)) { Hp = b.Hp, HitTick = b.HitTick });
        foreach (var m in data.Mines) _mines.Add(new Mine(new Vector2I(m.X, m.Y), m.ArmTick));
    }
}
