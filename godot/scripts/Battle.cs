using System;
using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// Çatışma simülasyonu: 4 kişilik manga, zombi doğması/takibi, otomatik ateş ve hasar. Çizim içermez.
/// </summary>
public sealed class Battle
{
    // Denge
    public const float SoldierHp = 100f;
    public const float SoldierSpeed = 120f;        // dünya birimi / sn
    public const float FormationGap = 22f;         // 2×2 dizilimde askerler arası
    public const float FireRange = 230f;
    public const float FireInterval = 0.9f;        // asker başına sn
    public const float BulletDamage = 25f;
    public const float ZombieHp = 60f;
    public const float ZombieSpeed = 72f;
    public const float ZombieDps = 14f;            // menzildeyken saniyede hasar
    public const float ZombieReach = 24f;
    public const int InitialZombies = 6;
    public const float SpawnInterval = 4f;
    public const int ZombiesPerWave = 2;
    public const int ZombieCap = 40;
    public const float SpawnSafeDistance = 6 * T;  // askerlere en yakın doğma mesafesi
    public const float TracerLife = 0.09f;

    private const float SoldierSeparationRadius = 15f;   // yalnızca tam üst üste binmeyi önler
    private const float SoldierSeparationSpeed = 45f;    // yumuşak ayrışma hızı (dünya birimi / sn)
    private const float ZombieSpacing = 17f;
    private const float PathSkipDistance = 0.4f * T;     // yolun ilk noktası bu kadar yakınsa atlanır
    private const float DragMinMove = 0.5f * T;          // sürüklerken hedef bu kadar kayınca güncellenir
    private const float DragInterval = 0.1f;             // ya da en az bu aralıkla (küçük hareketlerde)
    private const float DragMinMoveSlow = 0.1f * T;
    private const float SettleDistance = 1.5f * T;       // sürüklerken hedefe bu kadar yaklaşınca 2×2 oturur

    private static readonly Vector2[] Slots =
    {
        new(-FormationGap / 2, -FormationGap / 2), new(FormationGap / 2, -FormationGap / 2),
        new(-FormationGap / 2, FormationGap / 2), new(FormationGap / 2, FormationGap / 2),
    };

    public readonly WorldMap Map;
    public readonly List<Soldier> Soldiers = new();
    public readonly List<Zombie> Zombies = new();
    public readonly List<Tracer> Tracers = new();
    public int Kills { get; private set; }
    public bool SquadDown => Soldiers.Count == 0;

    private readonly Random _rng;
    private float _spawnTimer = SpawnInterval;
    private Vector2 _destPoint;
    private float _time;
    private bool _dragging;
    private bool _formationSet = true;
    private Vector2 _lastDragTarget = new(-9999, -9999);
    private float _lastDragTime = -1f;

    public Battle(WorldMap map, Vector2I startCell, int seed)
    {
        Map = map;
        _rng = new Random(seed);
        Vector2 c = CellCenter(startCell);
        foreach (Vector2 o in Slots) Soldiers.Add(new Soldier(c + o, o, SoldierHp));
        for (int i = 0; i < InitialZombies; i++) SpawnZombie();
    }

    public Vector2 SquadCenter()
    {
        if (Soldiers.Count == 0) return Vector2.Zero;
        Vector2 sum = Vector2.Zero;
        foreach (var s in Soldiers) sum += s.Position;
        return sum / Soldiers.Count;
    }

    /// <summary>Lider askerin (ilk yaşayan) kalan ara yolu ve mangının hedef merkezi (çizim için).</summary>
    public IEnumerable<Vector2> SquadPath()
    {
        if (Soldiers.Count == 0) yield break;
        List<Vector2> wps = Soldiers[0].Waypoints;
        if (wps.Count == 0) yield break;
        for (int i = 0; i < wps.Count - 1; i++) yield return wps[i];
        yield return _destPoint;
    }

    // ---------- Manga emri ----------
    //
    // Tık (CommandMove): slotlar en kısa toplam mesafeyle atanır, her asker kendi karosundan kendi slotuna A* yürür.
    // Basılı sürükleme (DragTo): kısıtlanmış güncelleme; askerler kendi karolarından ofsetsiz olarak doğrudan hedefe
    // akar (slot karıştırma yok). 2×2 dizilim yalnızca hedefe yaklaşınca ya da tuş bırakılınca (EndDrag) oturur.

    private bool ResolveTarget(Vector2 w, out Vector2I cell, out Vector2 final)
    {
        cell = WorldToCell(w);
        bool exact = Map.Walkable(cell);
        final = w;
        if (!exact && !Map.TryNearestWalkable(w, out cell)) return false;
        if (!exact) final = CellCenter(cell);
        return true;
    }

    /// <summary>Tek tık: engel üstüne tıklanırsa en yakın yürünebilir karo; yol yoksa mevcut yol korunur.</summary>
    public bool CommandMove(Vector2 w)
    {
        if (SquadDown || !ResolveTarget(w, out Vector2I cell, out Vector2 final)) return false;
        AssignSlots(final);
        bool any = false;
        foreach (var s in Soldiers) any |= RouteSoldier(s, cell, SlotTarget(final, s.SlotOffset));
        if (!any) return false;
        _dragging = false;
        _formationSet = true;
        _destPoint = final;
        _lastDragTarget = w;
        _lastDragTime = _time;
        return true;
    }

    /// <summary>Fare basılıyken her karede çağrılır; hedef yalnızca fare yeterince hareket ettiyse güncellenir.</summary>
    public void DragTo(Vector2 w)
    {
        if (SquadDown) return;
        float moved = w.DistanceTo(_lastDragTarget);
        bool due = moved >= DragMinMove || (_time - _lastDragTime >= DragInterval && moved >= DragMinMoveSlow);
        if (!due || !ResolveTarget(w, out Vector2I cell, out Vector2 final)) return;

        _lastDragTarget = w;
        _lastDragTime = _time;
        bool any = false;
        foreach (var s in Soldiers) any |= RouteSoldier(s, cell, final);
        if (!any) return;
        _dragging = true;
        _formationSet = false;
        _destPoint = final;
    }

    /// <summary>Fare bırakıldı: son konumu uygula ve 2×2 dizilimi en yakın eşleşmeyle oturt.</summary>
    public void EndDrag(Vector2 w)
    {
        if (!_dragging) return;
        if (w.DistanceTo(_lastDragTarget) > 1f && ResolveTarget(w, out Vector2I cell, out Vector2 final))
        {
            bool any = false;
            foreach (var s in Soldiers) any |= RouteSoldier(s, cell, final);
            if (any) { _destPoint = final; _formationSet = false; }
        }
        _dragging = false;
        SettleFormation();
    }

    private void SettleFormation()
    {
        if (_formationSet || SquadDown) return;
        AssignSlots(_destPoint);
        foreach (var s in Soldiers)
        {
            Vector2 target = SlotTarget(_destPoint, s.SlotOffset);
            if (s.Waypoints.Count > 0) s.Waypoints[^1] = target;
            else s.Waypoints.Add(target);
        }
        _formationSet = true;
    }

    /// <summary>
    /// Askerin kendi karosundan hedef karoya A* yolu. Kendi karosunun merkezi eklenmez (geri çekilme yok),
    /// ara noktalar ofsetsizdir; son nokta 'finalPoint'. Yol yoksa askerin mevcut yolu korunur.
    /// </summary>
    private bool RouteSoldier(Soldier s, Vector2I destCell, Vector2 finalPoint)
    {
        List<Vector2I> path = Map.FindPath(Map.WalkableCellOf(s.Position), destCell);
        if (path.Count == 0) return false;
        s.Waypoints.Clear();
        for (int k = 1; k < path.Count - 1; k++) s.Waypoints.Add(CellCenter(path[k]));
        s.Waypoints.Add(finalPoint);
        TrimStart(s);
        return true;
    }

    /// <summary>Slot hedefi engel üstüne (veya haritadan dışarı) düşüyorsa merkez hedefe düşer.</summary>
    private Vector2 SlotTarget(Vector2 final, Vector2 offset)
    {
        Vector2 p = final + offset;
        return Map.Walkable(p) && Map.LineOfSight(final, p) ? p : final;
    }

    /// <summary>
    /// 2×2 slotlarını toplam yürüme mesafesi en kısa olacak şekilde askerlere dağıtır
    /// (en fazla 4 asker × 4 slot: tüm eşleşmeler denenir). 180° dönüşte askerler çaprazlamaz.
    /// </summary>
    private void AssignSlots(Vector2 final)
    {
        int n = Soldiers.Count;
        var targets = new Vector2[Slots.Length];
        for (int i = 0; i < Slots.Length; i++) targets[i] = SlotTarget(final, Slots[i]);

        var used = new bool[Slots.Length];
        var current = new int[n];
        var best = new int[n];
        float bestCost = float.MaxValue;

        void Search(int i, float cost)
        {
            if (cost >= bestCost) return;
            if (i == n) { bestCost = cost; current.CopyTo(best, 0); return; }
            for (int slot = 0; slot < Slots.Length; slot++)
            {
                if (used[slot]) continue;
                used[slot] = true; current[i] = slot;
                Search(i + 1, cost + Soldiers[i].Position.DistanceTo(targets[slot]));
                used[slot] = false;
            }
        }
        Search(0, 0f);

        for (int i = 0; i < n; i++) Soldiers[i].SlotOffset = Slots[best[i]];
    }

    /// <summary>Yolun ilk noktası birime çok yakınsa atlanır: yön değiştirirken geri dönme/titreme olmaz.</summary>
    private static void TrimStart(Unit u)
    {
        while (u.Waypoints.Count > 1 && u.Position.DistanceTo(u.Waypoints[0]) < PathSkipDistance)
            u.Waypoints.RemoveAt(0);
    }

    // ---------- Simülasyon ----------

    public void Update(float dt)
    {
        _time += dt;
        if (SquadDown) { AgeTracers(dt); return; }

        foreach (var s in Soldiers)
        {
            s.FollowWaypoints(SoldierSpeed, dt);
            if (s.HitFlash > 0) s.HitFlash = Mathf.Max(0, s.HitFlash - dt);
        }
        if (_dragging && !_formationSet && SquadCenter().DistanceTo(_destPoint) <= SettleDistance) SettleFormation();

        UpdateZombies(dt);
        Separate(dt);
        UpdateFire(dt);
        UpdateSpawns(dt);
        AgeTracers(dt);

        Soldiers.RemoveAll(s => !s.Alive);
    }

    private void UpdateZombies(float dt)
    {
        foreach (var z in Zombies)
        {
            if (z.HitFlash > 0) z.HitFlash = Mathf.Max(0, z.HitFlash - dt);

            // En yakın yaşayan asker
            Soldier? target = null;
            float best = float.MaxValue;
            foreach (var s in Soldiers)
            {
                if (!s.Alive) continue;
                float d = z.Position.DistanceSquaredTo(s.Position);
                if (d < best) { best = d; target = s; }
            }
            if (target == null) continue;
            bool retarget = target != z.Target;
            z.Target = target;
            float dist = Mathf.Sqrt(best);

            if (dist <= ZombieReach)
            {
                target.Hp -= ZombieDps * dt;
                target.HitFlash = 0.15f;
                z.Waypoints.Clear();
                continue;
            }

            Vector2 before = z.Position;
            if (dist < 2.5f * T && Map.LineOfSight(z.Position, target.Position))
            {
                z.Waypoints.Clear();
                z.MoveToward(target.Position, ZombieReach - 2f, ZombieSpeed, dt);
            }
            else
            {
                z.RepathTimer -= dt;
                if (retarget || z.RepathTimer <= 0f || z.Waypoints.Count == 0)
                {
                    z.RepathTimer = 0.5f + (float)_rng.NextDouble() * 0.4f;
                    RepathZombie(z, target);
                }
                z.FollowWaypoints(ZombieSpeed, dt);
            }
            if (!Map.Walkable(z.Position)) z.Position = before;
        }
    }

    private void RepathZombie(Zombie z, Soldier target)
    {
        Vector2I from = Map.WalkableCellOf(z.Position);
        Vector2I to = Map.WalkableCellOf(target.Position);
        List<Vector2I> path = Map.FindPath(from, to);
        z.Waypoints.Clear();
        foreach (Vector2I c in path) z.Waypoints.Add(CellCenter(c));
        TrimStart(z);
    }

    // Zombiler birbirini ve askerleri yumuşakça iter (askerler zombilerle bloklanmaz).
    // Askerler arasında sert çarpışma yok: yalnızca tam üst üste binmeyi önleyen yumuşak ayrışma.
    private void Separate(float dt)
    {
        for (int i = 0; i < Zombies.Count; i++)
        {
            for (int j = i + 1; j < Zombies.Count; j++)
                Push(Zombies[i], Zombies[j], ZombieSpacing, 0.5f);
            foreach (var s in Soldiers) Push(s, Zombies[i], ZombieSpacing, 0f);
        }

        int n = Soldiers.Count;
        if (n < 2) return;
        var push = new Vector2[n];
        for (int i = 0; i < n; i++)
        for (int j = i + 1; j < n; j++)
        {
            Vector2 delta = Soldiers[j].Position - Soldiers[i].Position;
            float d = delta.Length();
            if (d >= SoldierSeparationRadius) continue;
            // Tam çakışmada sabit, indekse bağlı bir yön seç
            Vector2 dir = d > 0.001f ? delta / d : Vector2.Right.Rotated(Mathf.Tau * (i * 4 + j) / 16f);
            float strength = (SoldierSeparationRadius - d) / SoldierSeparationRadius;
            push[i] -= dir * strength;
            push[j] += dir * strength;
        }
        for (int i = 0; i < n; i++)
        {
            if (push[i] == Vector2.Zero) continue;
            Vector2 step = push[i].LimitLength(1f) * SoldierSeparationSpeed * dt;
            SoftMove(Soldiers[i], step);
        }
    }

    /// <summary>İtmeyi uygular; solid engele sokacaksa eksenlerden birini dener, olmazsa vazgeçer.</summary>
    private void SoftMove(Unit u, Vector2 step)
    {
        Vector2 p = u.Position;
        if (Map.Walkable(p + step)) u.Position = p + step;
        else if (Map.Walkable(p + new Vector2(step.X, 0))) u.Position = p + new Vector2(step.X, 0);
        else if (Map.Walkable(p + new Vector2(0, step.Y))) u.Position = p + new Vector2(0, step.Y);
    }

    // share: a'nın aldığı itme payı (0 = yalnızca b itilir)
    private void Push(Unit a, Unit b, float minDist, float share)
    {
        Vector2 delta = b.Position - a.Position;
        float d = delta.Length();
        if (d >= minDist) return;
        Vector2 n = d > 0.001f ? delta / d : new Vector2(1, 0);
        float overlap = minDist - d;
        Vector2 pa = a.Position - n * overlap * share;
        Vector2 pb = b.Position + n * overlap * (1f - share);
        if (Map.Walkable(pa)) a.Position = pa;
        if (Map.Walkable(pb)) b.Position = pb;
    }

    private void UpdateFire(float dt)
    {
        foreach (var s in Soldiers)
        {
            s.FireCooldown = Mathf.Max(0f, s.FireCooldown - dt);
            if (!s.Alive || s.FireCooldown > 0f) continue;

            Zombie? target = null;
            float best = FireRange * FireRange;
            foreach (var z in Zombies)
            {
                if (!z.Alive) continue;
                float d = s.Position.DistanceSquaredTo(z.Position);
                if (d <= best && Map.LineOfSight(s.Position, z.Position)) { best = d; target = z; }
            }
            if (target == null) continue;

            s.FireCooldown = FireInterval;
            s.Facing = Mathf.Atan2(target.Position.Y - s.Position.Y, target.Position.X - s.Position.X);
            target.Hp -= BulletDamage;
            target.HitFlash = 0.12f;
            Tracers.Add(new Tracer { From = s.Position, To = target.Position, Age = 0f });
        }
        int before = Zombies.Count;
        Zombies.RemoveAll(z => !z.Alive);
        Kills += before - Zombies.Count;
    }

    private void UpdateSpawns(float dt)
    {
        _spawnTimer -= dt;
        while (_spawnTimer <= 0f)
        {
            _spawnTimer += SpawnInterval;
            for (int i = 0; i < ZombiesPerWave; i++) SpawnZombie();
        }
    }

    private void SpawnZombie()
    {
        if (Zombies.Count >= ZombieCap || Map.EdgeCells.Count == 0) return;
        for (int tries = 0; tries < 20; tries++)
        {
            Vector2I cell = Map.EdgeCells[_rng.Next(Map.EdgeCells.Count)];
            Vector2 p = CellCenter(cell) + new Vector2(
                ((float)_rng.NextDouble() - 0.5f) * T * 0.6f, ((float)_rng.NextDouble() - 0.5f) * T * 0.6f);
            if (Soldiers.Exists(s => s.Position.DistanceTo(p) < SpawnSafeDistance)) continue;
            var z = new Zombie(p, ZombieHp, ((float)_rng.NextDouble() - 0.5f) * 2f)
            {
                RepathTimer = (float)_rng.NextDouble() * 0.5f
            };
            Zombies.Add(z);
            return;
        }
    }

    private void AgeTracers(float dt)
    {
        for (int i = Tracers.Count - 1; i >= 0; i--)
        {
            Tracer t = Tracers[i];
            t.Age += dt;
            if (t.Age >= TracerLife) Tracers.RemoveAt(i);
            else Tracers[i] = t;
        }
    }
}
