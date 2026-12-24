using System;
using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// Çatışma simülasyonu: 4 kişilik manga, dalgalarla gelen zombiler, otomatik ateş, hasar ve
/// sürülebilir ambulans (binme/inme, A* sürüş, mobil tedavi, çarpma). Çizim içermez; efekt ve ses
/// için her adımda <see cref="Events"/> listesini doldurur.
/// </summary>
public sealed partial class Battle
{
    // Denge
    public const float SoldierHp = 100f;
    public const float SoldierSpeed = 120f;        // dünya birimi / sn
    public const float FormationGap = 22f;         // 2×2 dizilimde askerler arası
    // Silah değerleri role göre: bkz. RoleStats

    // El bombası
    public const float GrenadeRange = 320f;
    public const float GrenadeRadius = 95f;
    public const float GrenadeDamage = 110f;       // merkezde; kenarda %40'a düşer
    public const float GrenadeCooldown = 10f;
    private const float GrenadeKnockback = 240f;
    public const float FriendlyFireFactor = 0.4f;  // dışarıdaki askerler zombi hasarının %40'ını alır
    private const float FriendlyPush = 14f;        // askerlere anlık hafif itme (merkezde)

    // İkmal sandıkları
    public const int MaxCrates = 2;
    public const float CratePickupRadius = 1.2f * T;
    public const float MedicalCrateStock = 100f;
    public const float OverdriveTime = 12f;
    public const float OverdriveFireRate = 1.35f;  // +%35 ateş hızı
    private const float CrateMinDistance = 5f * T; // mangadan uzaklık aralığı
    private const float CrateMaxDistance = 10f * T;
    public const int ZombieCap = 40;               // aynı anda haritada en fazla
    public const float SpawnSafeDistance = 6 * T;  // askerlere en yakın doğma mesafesi
    public const float HitFlashTime = 0.1f;

    // Ambulans çarpması
    public const float RamMinSpeed = 90f;          // bu hızın üstünde çarpma hasar verir
    public const float RamDamageMin = 35f;         // RamMinSpeed'de
    public const float RamDamageMax = 55f;         // DriveSpeed'de
    public const float RamCooldown = 0.35f;        // aynı zombiye tekrar hasar için
    private const float RamKnockback = 260f;       // fırlatma hızı (boyut 1.0, en yüksek şiddet)
    private const float KnockbackDamping = 7f;     // 1/sn
    private const float StunSpeed = 45f;           // bu fırlatma hızının üstünde zombi sersemler

    private const float SoldierSeparationRadius = 15f;   // yalnızca tam üst üste binmeyi önler
    private const float SoldierSeparationSpeed = 45f;    // yumuşak ayrışma hızı (dünya birimi / sn)
    private const float ZombieSpacing = 17f;             // boyut 1.0 için
    private const float PathSkipDistance = 0.4f * T;     // yolun ilk noktası bu kadar yakınsa atlanır
    private const float DragMinMove = 0.5f * T;          // sürüklerken hedef bu kadar kayınca güncellenir
    private const float DragInterval = 0.1f;             // ya da en az bu aralıkla (küçük hareketlerde)
    private const float DragMinMoveSlow = 0.1f * T;
    private const float SettleDistance = 1.5f * T;       // sürüklerken hedefe bu kadar yaklaşınca 2×2 oturur

    /// <summary>Manga: 2 piyade, 1 pompalı, 1 keskin nişancı.</summary>
    public static readonly SoldierRole[] SquadRoles =
        { SoldierRole.Rifleman, SoldierRole.Rifleman, SoldierRole.Shotgunner, SoldierRole.Sniper };

    private static readonly Vector2[] Slots =
    {
        new(-FormationGap / 2, -FormationGap / 2), new(FormationGap / 2, -FormationGap / 2),
        new(-FormationGap / 2, FormationGap / 2), new(FormationGap / 2, FormationGap / 2),
    };

    public readonly WorldMap Map;
    public readonly List<Soldier> Soldiers = new();
    public readonly List<Zombie> Zombies = new();
    public readonly List<Tracer> Tracers = new();
    public readonly List<SupplyCrate> Crates = new();
    public readonly List<Grenade> Grenades = new();
    /// <summary>El bombası bekleme süresi; 0 ise hazır.</summary>
    public float GrenadeCooldownLeft { get; private set; }
    public bool GrenadeReady => GrenadeCooldownLeft <= 0f && !SquadDown && Soldiers.Count > 0 && GrenadeStock != 0;
    /// <summary>Overdrive (mühimmat sandığı) kalan süresi; 0 ise etkin değil.</summary>
    public float OverdriveLeft { get; private set; }
    public readonly WaveDirector Waves = new();
    public readonly HealStation Heal;
    public int Kills { get; private set; }
    /// <summary>Son tick olayları. Tüketici sonraki tick öncesi okumalı.</summary>
    public readonly List<BattleEvent> Events = new();
    /// <summary>Manga düşene kadar geçen süre (sn).</summary>
    public double SurvivalTime => Tick / (double)SimulationClock.Hz;
    public long Tick { get; private set; }
    public int Seed { get; }
    public CommandQueue Commands { get; } = new();

    public void Queue(BattleOrder order, long? atTick = null)
    {
        if (SquadDown) return;
        long tick = atTick ?? Tick + 1;
        if (tick <= Tick) throw new ArgumentOutOfRangeException(nameof(atTick));
        Commands.Enqueue(tick, order);
    }
    /// <summary>Bir araca binmek için yürüyen ilk asker (yoksa null).</summary>
    public Soldier? Boarding => Soldiers.Find(s => s.BoardTarget != null);
    /// <summary>Ambulans (0) ve açık dünyada Jeep (1). Sıra kararlıdır, seçim ve emirler bu kimliği kullanır.</summary>
    public readonly List<Vehicle> Vehicles = new();
    public Jeep? Jeep { get; private set; }
    /// <summary>Yaşayan toplam asker (araçlardaki mürettebat dahil).</summary>
    public int SoldierCount
    {
        get
        {
            int n = Soldiers.Count;
            foreach (var v in Vehicles) n += v.Crew.Count;
            return n;
        }
    }
    public bool AnyCrew => Vehicles.Exists(v => v.HasDriver);
    /// <summary>Açık dünyada kalıcı nüfus (v0.12); arenada null.</summary>
    public ZombiePopulation? Population { get; private set; }
    /// <summary>Açık dünyanın kalıcı ikmal noktaları (v0.15); arenada null.</summary>
    public LootCaches? Loot { get; private set; }
    public void AttachLoot(LootCaches loot) => Loot = loot;

    public const int StartGrenades = 2;            // açık dünya başlangıç el bombası
    public const int MaxGrenades = 6;
    public const int GrenadesPerCache = 2;
    /// <summary>Kalan el bombası; -1 sınırsız (arena, yalnız bekleme süresi).</summary>
    public int GrenadeStock { get; private set; } = -1;
    public void UseLimitedGrenades() => GrenadeStock = StartGrenades;
    /// <summary>Arenada aktif dalgada kalan zombi (doğmamış + haritadaki); açık dünyada yaşayan kalıcı nüfus.</summary>
    public int ZombiesRemaining => Population?.Alive ?? Waves.ToSpawn + Zombies.Count;

    /// <summary>Kalıcı nüfusu bağlar ve ilk katman geçişini hemen yapar.</summary>
    public void AttachPopulation(ZombiePopulation population)
    {
        Population = population;
        population.Refresh(this);
    }
    public bool SquadDown => Soldiers.Count == 0 && !AnyCrew;

    public const float BoardInstantDistance = 3f * T;   // bu mesafedeki asker anında biner
    private const float BoardReach = 1.2f * T;           // yürüyen asker bu mesafede biner

    private readonly SimRandom _rng;
    private Vector2 _destPoint;
    private bool _dragging;
    private bool _formationSet = true;
    private Vector2 _lastDragTarget = new(-9999, -9999);
    private double _lastDragTime = -1f;
    private readonly List<Soldier> _members = new();     // manga emirlerine uyan askerler (biniş yürüyüşü hariç)
    private float _soldierHitSoundCooldown;

    public Battle(WorldMap map, Vector2I startCell, Vector2I healCell, int seed)
    {
        Map = map;
        Seed = seed;
        _rng = new SimRandom(seed);
        Heal = new HealStation(CellCenter(healCell));
        Vehicles.Add(Heal);
        Vector2 c = CellCenter(startCell);
        for (int i = 0; i < Slots.Length; i++)
            Soldiers.Add(new Soldier(i, c + Slots[i], Slots[i], SoldierHp, SquadRoles[i]));
    }

    /// <summary>Açık dünya başlangıcına 4 kişilik Jeep ekler.</summary>
    public Jeep AddJeep(Vector2I cell)
    {
        Jeep = new Jeep(Vehicles.Count, CellCenter(cell));
        Vehicles.Add(Jeep);
        return Jeep;
    }

    private void RefreshMembers()
    {
        _members.Clear();
        foreach (var s in Soldiers) if (s.BoardTarget == null) _members.Add(s);
    }

    public Vector2 SquadCenter()
    {
        RefreshMembers();
        if (_members.Count == 0) return Vector2.Zero;
        Vector2 sum = Vector2.Zero;
        foreach (var s in _members) sum += s.Position;
        return sum / _members.Count;
    }

    /// <summary>Lider askerin (ilk yaşayan) kalan ara yolu ve mangının hedef merkezi (çizim için).</summary>
    public IEnumerable<Vector2> SquadPath()
    {
        RefreshMembers();
        if (_members.Count == 0) yield break;
        List<Vector2> wps = _members[0].Waypoints;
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
        return OffBarricade(w, ref cell, ref final);
    }

    /// <summary>Tek tık: engel üstüne tıklanırsa en yakın yürünebilir karo; yol yoksa mevcut yol korunur.</summary>
    public bool CommandMove(Vector2 w)
    {
        RefreshMembers();
        if (_members.Count == 0 || !ResolveTarget(w, out Vector2I cell, out Vector2 final)) return false;
        AssignSlots(_members, final);
        bool any = false;
        foreach (var s in _members) any |= RouteSoldier(s, cell, SlotTarget(final, s.SlotOffset));
        if (!any) return false;
        _dragging = false;
        _formationSet = true;
        _destPoint = final;
        _lastDragTarget = w;
        _lastDragTime = SurvivalTime;
        return true;
    }

    /// <summary>
    /// Seçili askerlere hareket emri. Tek asker tam tıklanan noktaya gider; birden fazla asker 2×2 slotlara en kısa
    /// toplam mesafeyle dağılır (üst üste binmez). Ambulansa yürüyen asker ve sürücü (Soldiers'ta değil) katılmaz.
    /// </summary>
    public bool CommandUnits(IReadOnlyCollection<int> ids, Vector2 w, bool attack = false)
    {
        var group = new List<Soldier>();
        foreach (var s in Soldiers)
            if (s.Alive && s.BoardTarget == null && Contains(ids, s.Id)) group.Add(s);
        if (group.Count == 0 || !ResolveTarget(w, out Vector2I cell, out Vector2 final)) return false;

        bool any = false;
        if (group.Count == 1)
            any = RouteSoldier(group[0], cell, final);
        else
        {
            AssignSlots(group, final);
            foreach (var s in group) any |= RouteSoldier(s, cell, SlotTarget(final, s.SlotOffset));
        }
        if (!any) return false;
        foreach (var s in group) s.AttackMove = attack && s.Waypoints.Count > 0;
        _dragging = false;
        _formationSet = true;
        _destPoint = final;
        return true;
    }

    /// <summary>Dur: askerler yolunu (ve biniş yürüyüşünü) bırakır, araçlar rotasını siler. Ateş kuralı değişmez.</summary>
    public void StopUnits(IReadOnlyCollection<int> soldierIds, IReadOnlyCollection<int> vehicleIds)
    {
        foreach (var s in Soldiers)
        {
            if (!Contains(soldierIds, s.Id)) continue;
            s.Waypoints.Clear();
            s.AttackMove = false;
            s.BoardTarget = null;
        }
        foreach (int id in vehicleIds)
            if (id >= 0 && id < Vehicles.Count) Vehicles[id].Stop();
        if (soldierIds.Count > 0) _dragging = false;
    }

    public void SetStance(IReadOnlyCollection<int> soldierIds, FireStance stance)
    {
        foreach (var s in Soldiers) if (Contains(soldierIds, s.Id)) s.Stance = stance;
        foreach (var v in Vehicles)
            foreach (var c in v.Crew) if (Contains(soldierIds, c.Id)) c.Stance = stance;
    }

    /// <summary>Açık dünya: her askere rolüne göre sınırlı mermi verir (arenada mermi sınırsız kalır).</summary>
    public void UseLimitedAmmo()
    {
        foreach (var s in Soldiers) s.Ammo = RoleStats.StartAmmo(s.Role);
        foreach (var v in Vehicles)
            foreach (var c in v.Crew) c.Ammo = RoleStats.StartAmmo(c.Role);
    }

    private static bool Contains(IReadOnlyCollection<int> ids, int id)
    {
        foreach (int i in ids) if (i == id) return true;
        return false;
    }

    public Soldier? SoldierById(int id)
    {
        foreach (var s in Soldiers) if (s.Id == id) return s;
        return null;
    }

    /// <summary>Fare basılıyken her adımda çağrılır; hedef yalnızca fare yeterince hareket ettiyse güncellenir.</summary>
    public void DragTo(Vector2 w)
    {
        RefreshMembers();
        if (_members.Count == 0) return;
        float moved = w.DistanceTo(_lastDragTarget);
        bool due = moved >= DragMinMove || (SurvivalTime - _lastDragTime >= DragInterval && moved >= DragMinMoveSlow);
        if (!due || !ResolveTarget(w, out Vector2I cell, out Vector2 final)) return;

        _lastDragTarget = w;
        _lastDragTime = SurvivalTime;
        bool any = false;
        foreach (var s in _members) any |= RouteSoldier(s, cell, final);
        if (!any) return;
        _dragging = true;
        _formationSet = false;
        _destPoint = final;
    }

    /// <summary>Fare bırakıldı: son konumu uygula ve 2×2 dizilimi en yakın eşleşmeyle oturt.</summary>
    public void EndDrag(Vector2 w)
    {
        RefreshMembers();
        if (!_dragging) return;
        if (w.DistanceTo(_lastDragTarget) > 1f && ResolveTarget(w, out Vector2I cell, out Vector2 final))
        {
            bool any = false;
            foreach (var s in _members) any |= RouteSoldier(s, cell, final);
            if (any) { _destPoint = final; _formationSet = false; }
        }
        _dragging = false;
        SettleFormation();
    }

    private void SettleFormation()
    {
        RefreshMembers();
        if (_formationSet || _members.Count == 0) return;
        AssignSlots(_members, _destPoint);
        foreach (var s in _members)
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
        s.AttackMove = false;   // her yeni yol düz yürüyüştür; CommandUnits(attack) bayrağı sonra koyar
        // Barikat varken son noktanın kendi karosuna gidilir: dizilim noktası komşu karodaysa son adım köşeden geçmez
        if (_barricadeCells.Count > 0 && Passable(finalPoint)) destCell = WorldToCell(finalPoint);
        Vector2 end = finalPoint;
        List<Vector2I> path = UnitPath(Map.WalkableCellOf(s.Position), destCell, null, ref end);
        if (path.Count == 0) return false;
        if (end != finalPoint) finalPoint = end + s.SlotOffset;   // yol kapalı: barikatın önünde dizilimle bekler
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
        return Passable(p) && Map.LineOfSight(final, p) ? p : final;
    }

    /// <summary>
    /// 2×2 slotlarını toplam yürüme mesafesi en kısa olacak şekilde askerlere dağıtır
    /// (en fazla 4 asker × 4 slot: tüm eşleşmeler denenir). 180° dönüşte askerler çaprazlamaz.
    /// </summary>
    private void AssignSlots(List<Soldier> group, Vector2 final)
    {
        int n = Mathf.Min(group.Count, Slots.Length);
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
                Search(i + 1, cost + group[i].Position.DistanceTo(targets[slot]));
                used[slot] = false;
            }
        }
        Search(0, 0f);

        for (int i = 0; i < n; i++) group[i].SlotOffset = Slots[best[i]];
    }

    /// <summary>Yolun ilk noktası birime çok yakınsa atlanır: yön değiştirirken geri dönme/titreme olmaz.</summary>
    private static void TrimStart(Unit u)
    {
        while (u.Waypoints.Count > 1 && u.Position.DistanceTo(u.Waypoints[0]) < PathSkipDistance)
            u.Waypoints.RemoveAt(0);
    }

    // ---------- Ambulans: binme / inme / sürüş ----------

    /// <summary>
    /// E tuşu (arena ve eski emir): ambulansta mürettebat varsa hepsi iner. Yoksa en yakın yaşayan asker
    /// yakınsa anında biner, uzaksa ambulansa yürür (yeniden basmak yürüyüşü iptal eder).
    /// </summary>
    public void ToggleBoard()
    {
        if (Heal.HasDriver) { Unload(Heal); return; }
        if (Boarding != null) { CancelBoarding(); return; }

        Soldier? nearest = null;
        float best = float.MaxValue;
        foreach (var s in Soldiers)
        {
            float d = s.Position.DistanceTo(Heal.Position);
            if (s.Alive && d < best) { best = d; nearest = s; }
        }
        if (nearest == null) return;
        if (best <= BoardInstantDistance) { Embark(nearest, Heal); return; }
        StartBoarding(nearest, Heal);
    }

    /// <summary>
    /// E (açık dünya): seçili araçlardan mürettebatı olanlar boşalır. Yoksa seçili askerler (seçim yoksa bir araca
    /// 3 karodan yakın olanlar) kimlik sırasıyla en yakın boş koltuğa biner: yakınsa anında, uzaksa yürüyerek.
    /// Hepsi zaten yürüyorsa yürüyüş iptal edilir.
    /// </summary>
    public void BoardUnits(IReadOnlyCollection<int> soldierIds, IReadOnlyCollection<int> vehicleIds)
    {
        bool unloaded = false;
        foreach (int id in vehicleIds)
            if (id >= 0 && id < Vehicles.Count && Vehicles[id].HasDriver) { Unload(Vehicles[id]); unloaded = true; }
        if (unloaded) return;

        var group = new List<Soldier>();
        foreach (var s in Soldiers)
        {
            if (!s.Alive) continue;
            if (soldierIds.Count > 0 ? Contains(soldierIds, s.Id) : Vehicles.Exists(v => v.Position.DistanceTo(s.Position) <= BoardInstantDistance))
                group.Add(s);
        }
        if (group.Count == 0) return;
        if (group.TrueForAll(s => s.BoardTarget != null))
        {
            foreach (var s in group) { s.BoardTarget = null; s.Waypoints.Clear(); }
            return;
        }
        group.Sort((x, y) => x.Id.CompareTo(y.Id));
        foreach (var s in group)
        {
            if (s.BoardTarget != null) continue;
            Vehicle? best = null;
            float bestD = float.MaxValue;
            foreach (var v in Vehicles)
            {
                if (FreeSeats(v) <= 0) continue;
                float d = v.Position.DistanceTo(s.Position);
                if (d < bestD) { bestD = d; best = v; }
            }
            if (best == null) break;
            if (bestD <= BoardInstantDistance) Embark(s, best);
            else StartBoarding(s, best);
        }
    }

    private int FreeSeats(Vehicle v)
    {
        int walking = 0;
        foreach (var s in Soldiers) if (s.BoardTarget == v) walking++;
        return Vehicle.Capacity - v.Crew.Count - walking;
    }

    /// <summary>Askeri araca alır; araç doluysa false.</summary>
    internal bool Embark(Soldier s, Vehicle v)
    {
        if (v.Full || s.Riding != null) return false;
        Soldiers.Remove(s);
        s.Waypoints.Clear();
        s.BoardTarget = null;
        s.Riding = v;
        v.Crew.Add(s);
        s.Position = s.PreviousPosition = v.Position;
        return true;
    }

    private void CancelBoarding()
    {
        foreach (var s in Soldiers)
            if (s.BoardTarget != null) { s.BoardTarget = null; s.Waypoints.Clear(); }
    }

    /// <summary>Tüm mürettebat aracın yan kapısı tarafındaki farklı yürünebilir noktalara iner (sürücü önce).</summary>
    private void Unload(Vehicle v)
    {
        v.Stop();
        Vector2 side = v.Position + new Vector2(-Mathf.Sin(v.Facing), Mathf.Cos(v.Facing)) * (v.Body + 14f);
        Vector2I own = WorldToCell(v.Position);
        var spots = new List<(float D, Vector2 P)>();
        for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
            var c = new Vector2I(own.X + dx, own.Y + dy);
            Vector2 p = CellCenter(c);
            if (!Passable(p)) continue;
            if (p.DistanceTo(v.Position) < v.Body) continue;
            spots.Add((p.DistanceTo(side), p));
        }
        spots.Sort((a, b) => a.D != b.D ? a.D.CompareTo(b.D) : a.P.X != b.P.X ? a.P.X.CompareTo(b.P.X) : a.P.Y.CompareTo(b.P.Y));
        if (spots.Count == 0) spots.Add((0f, Passable(side) ? side : v.Position));
        for (int i = 0; i < v.Crew.Count; i++)
        {
            Soldier s = v.Crew[i];
            Vector2 spot = spots[i % spots.Count].P;
            if (i >= spots.Count)
            {
                Vector2 nudge = spot + Slots[i % Slots.Length];
                if (Passable(nudge)) spot = nudge;
            }
            s.Position = s.PreviousPosition = spot;
            s.Waypoints.Clear();
            s.Riding = null;
            Soldiers.Add(s);
        }
        v.Crew.Clear();
    }

    private void StartBoarding(Soldier s, Vehicle v)
    {
        s.BoardTarget = v;
        RouteBoarding(s);
    }

    private void RouteBoarding(Soldier s)
    {
        if (s.BoardTarget is not Vehicle v) return;
        Vector2I cell = Map.WalkableCellOf(v.Position);
        if (!RouteSoldier(s, cell, v.Position)) { s.BoardTarget = null; return; }
        // Araca giden yol barikatla kapalı: önüne kadar yürür, biniş iptal olur
        if (s.Waypoints[^1] != v.Position) { s.BoardTarget = null; return; }
        s.BoardRepath = 0.5f;
    }

    /// <summary>Eski tek araç emri: ambulansı sürer.</summary>
    public bool DriveAmbulance(Vector2 w, bool force) => DriveVehicle(Heal, w, force);

    /// <summary>Sağ tık: seçili mürettebatlı araçları sürer (null = ambulans). Birden fazla araç hedef çevresine yayılır.</summary>
    public void DriveVehicles(IReadOnlyList<int>? ids, Vector2 w, bool force)
    {
        if (ids == null) { DriveVehicle(Heal, w, force); return; }
        int k = 0;
        foreach (int id in ids)
        {
            if (id < 0 || id >= Vehicles.Count || !Vehicles[id].HasDriver) continue;
            Vector2 offset = k == 0 ? Vector2.Zero : new Vector2(1.6f * T, -1.6f * T) * ((k + 1) / 2) * (k % 2 == 1 ? 1 : -1);
            DriveVehicle(Vehicles[id], w + offset, force);
            k++;
        }
    }

    /// <summary>Sürücü varsa aracı A* ile hedefe sürer.</summary>
    public bool DriveVehicle(Vehicle v, Vector2 w, bool force)
    {
        if (!v.HasDriver || (OpenWorld && !v.CanMove)) return false;
        float moved = w.DistanceTo(v.LastDriveTarget);
        bool due = force || moved >= DragMinMove || (SurvivalTime - v.LastDriveTime >= DragInterval && moved >= DragMinMoveSlow);
        if (!due || !ResolveTarget(w, out Vector2I cell, out Vector2 final)) return false;
        // Açık dünyada duran diğer araçların çevresinden; o yol yoksa düz rota (temasta durur)
        if (OpenWorld && RouteAround(v, final))
        {
            v.LastDriveTarget = w;
            v.LastDriveTime = SurvivalTime;
            v.BlockedTicks = 0;
            return true;
        }
        if (!RouteDirect(v, cell, final)) return false;
        v.LastDriveTarget = w;
        v.LastDriveTime = SurvivalTime;
        v.BlockedTicks = 0;
        return true;
    }

    /// <summary>Diğer araçları saymayan düz A* rotası; yol yoksa mevcut rota korunur.</summary>
    private bool RouteDirect(Vehicle v, Vector2I cell, Vector2 final)
    {
        List<Vector2I> path = UnitPath(Map.WalkableCellOf(v.Position), cell, null, ref final);
        if (path.Count == 0) return false;
        v.Waypoints.Clear();
        for (int k = 1; k < path.Count - 1; k++) v.Waypoints.Add(CellCenter(path[k]));
        v.Waypoints.Add(final);
        while (v.Waypoints.Count > 1 && v.Position.DistanceTo(v.Waypoints[0]) < PathSkipDistance)
            v.Waypoints.RemoveAt(0);
        return true;
    }

    private void UpdateBoarding(float dt)
    {
        for (int i = Soldiers.Count - 1; i >= 0; i--)
        {
            Soldier s = Soldiers[i];
            if (s.BoardTarget is not Vehicle v) continue;
            if (!s.Alive) { s.BoardTarget = null; continue; }
            if (s.Position.DistanceTo(v.Position) <= BoardReach)
            {
                if (!Embark(s, v)) { s.BoardTarget = null; s.Waypoints.Clear(); }
                continue;
            }
            s.BoardRepath -= dt;
            if (s.BoardRepath <= 0f || s.Waypoints.Count == 0) RouteBoarding(s);
        }
    }

    /// <summary>Askerin bindiği araç ya da dışarıda null.</summary>
    private static Vehicle? VehicleOf(Soldier s) => s.Riding;

    /// <summary>Konuma en yakın mürettebatlı araç.</summary>
    private Vehicle? NearestCrewed(Vector2 p, out float distSq)
    {
        Vehicle? best = null;
        distSq = float.MaxValue;
        foreach (var v in Vehicles)
        {
            if (v.Driver is not { Alive: true }) continue;
            float d = p.DistanceSquaredTo(v.Position);
            if (d < distSq) { distSq = d; best = v; }
        }
        return best;
    }

    // ---------- Simülasyon ----------

    public bool Step()
    {
        if (SquadDown) return false;
        const float dt = SimulationClock.StepSeconds;
        Tick++;
        Events.Clear();
        Noises.Clear();
        Commands.Apply(Tick, this);
        foreach (var s in Soldiers) s.PreviousPosition = s.Position;
        foreach (var z in Zombies) z.PreviousPosition = z.Position;
        foreach (var v in Vehicles)
        {
            v.PreviousPosition = v.Position;
            Vector2 before = v.Position;
            if (!Immobile(v) && !YieldsNow(v)) v.UpdateMovement(dt);
            HoldAtBarricade(v, before);
            if (OpenWorld && v.HasDriver) ResolveVehicleMove(v, before, dt);
            BurnFuel(v, before);
            foreach (var c in v.Crew) c.Position = v.Position;
        }
        foreach (var v in Vehicles) UpdateRamming(v);
        UpdateBoarding(dt);
        if (Tick % EngineNoiseInterval == 0)
            foreach (var v in Vehicles)
                if (v.HasDriver && v.Moving) MakeNoise(v.Position, NoiseEngine, NoiseKind.Engine);
        Population?.Step(this, dt);

        foreach (var s in Soldiers)
        {
            // Saldırarak ilerle: ateş edebileceği hedef varken yürümez; yol bitince bayrak düşer
            bool engaged = s.AttackMove && s.CanFire && PickTarget(s, s.Weapon) != null;
            Vector2 before = s.Position;
            if (!engaged) s.FollowWaypoints(SoldierSpeed, dt);
            HoldAtBarricade(s, before);
            if (s.Waypoints.Count == 0) s.AttackMove = false;
            if (s.HitFlash > 0) s.HitFlash = Mathf.Max(0, s.HitFlash - dt);
            if (s.FlashGap > 0) s.FlashGap = Mathf.Max(0, s.FlashGap - dt);
        }
        if (_dragging && !_formationSet && SquadCenter().DistanceTo(_destPoint) <= SettleDistance) SettleFormation();

        UpdateZombies(dt);
        Separate(dt);
        UpdateFire(dt);
        UpdateGrenades(dt);
        UpdateMines();
        RemoveDeadZombies();
        Heal.UpdateHealing(dt, Soldiers);
        if (Map.County == null) Waves.AdvanceArena(dt, this);
        UpdateCrates(dt);
        UpdateLoot();
        if (OverdriveLeft > 0f) OverdriveLeft = Mathf.Max(0f, OverdriveLeft - dt);
        AgeTracers(dt);

        Soldiers.RemoveAll(s => !s.Alive);
        foreach (var v in Vehicles)
        {
            if (v.Crew.RemoveAll(c => !c.Alive) == 0) continue;
            if (!v.HasDriver) v.Stop();
        }
        if (SquadDown) Commands.Clear();
        return !SquadDown;
    }

    private void UpdateZombies(float dt)
    {
        _soldierHitSoundCooldown -= dt;
        foreach (var z in Zombies)
        {
            if (z.HitFlash > 0) z.HitFlash = Mathf.Max(0, z.HitFlash - dt);
            if (z.RamCooldown > 0) z.RamCooldown = Mathf.Max(0, z.RamCooldown - dt);

            // Fırlatma: sönümlenen hız uygulanır; güçlüyken zombi sersemler (saldırmaz, yürümez)
            if (z.Knockback != Vector2.Zero)
            {
                SoftMove(z, z.Knockback * dt);
                z.Knockback *= Mathf.Exp(-KnockbackDamping * dt);
                bool stunned = z.Knockback.Length() > StunSpeed;
                if (z.Knockback.Length() < 4f) z.Knockback = Vector2.Zero;
                if (stunned) { z.Waypoints.Clear(); continue; }
            }
            if (OpenWorld) { UpdateMind(z, dt); continue; }

            // En yakın yaşayan asker
            Soldier? target = null;
            float best = float.MaxValue;
            foreach (var s in Soldiers)
            {
                if (!s.Alive) continue;
                float d = z.Position.DistanceSquaredTo(s.Position);
                if (d < best) { best = d; target = s; }
            }
            // Dışarıda asker kalmazsa hareketli ambulansa yaklaş, gövde sınırından sürücüye saldır.
            if (target == null && NearestCrewed(z.Position, out float vd) is Vehicle crewed)
            {
                target = crewed.Driver!;
                best = vd;
            }
            if (target == null) { z.Target = null; continue; }
            bool retarget = target != z.Target;
            z.Target = target;
            Engage(z, target, Mathf.Sqrt(best), dt, retarget);
        }
    }

    /// <summary>Hedefe yaklaşma ve yakın dövüş (arena takibi ve açık dünya Chase durumu ortak).</summary>
    private void Engage(Zombie z, Soldier target, float dist, float dt, bool retarget)
    {
        float reach = VehicleOf(target) is Vehicle riding
            ? riding.Body + z.Stats.Reach * 0.5f
            : z.Stats.Reach;
        if (dist <= reach)
        {
            // Açık dünyada sağlam gövde mürettebatı korur; araç bozulunca sürücü hasar alır
            if (OpenWorld && target.Riding is Vehicle { Broken: false } hull)
            {
                DamageVehicle(hull, z.Stats.Dps * z.Stats.VehicleScale * VehicleBiteFactor * dt);
                if (_soldierHitSoundCooldown <= 0f)
                {
                    _soldierHitSoundCooldown = 0.45f;
                    Events.Add(new BattleEvent(BattleEventKind.VehicleHit, hull.Position, (hull.Position - z.Position).Normalized(), 0f));
                }
                z.Waypoints.Clear();
                return;
            }
            target.Hp -= z.Stats.Dps * dt;
            if (target.FlashGap <= 0f) { target.HitFlash = HitFlashTime; target.FlashGap = 0.35f; }
            if (_soldierHitSoundCooldown <= 0f)
            {
                _soldierHitSoundCooldown = 0.45f;
                Events.Add(new BattleEvent(BattleEventKind.SoldierHit, target.Position, Vector2.Zero, 1f));
            }
            z.Waypoints.Clear();
            return;
        }

        Vector2 before = z.Position;
        if (dist < 2.5f * T && Map.LineOfSight(z.Position, target.Position) && !BarricadeBetween(z.Position, target.Position))
        {
            z.Waypoints.Clear();
            z.MoveToward(target.Position, reach - 2f, z.Stats.Speed, dt);
        }
        else
        {
            z.RepathTimer -= dt;
            if (retarget || z.RepathTimer <= 0f || z.Waypoints.Count == 0)
            {
                z.RepathTimer = 0.5f + (float)_rng.NextDouble() * 0.4f;
                RepathZombie(z, target);
            }
            z.FollowWaypoints(z.Stats.Speed, dt);
        }
        HoldAtBarricade(z, before, dt);
        if (!Map.Walkable(z.Position)) z.Position = before;
    }

    private void RepathZombie(Zombie z, Soldier target)
    {
        Vector2I from = Map.WalkableCellOf(z.Position);
        Vector2I to = Map.WalkableCellOf(target.Position);
        List<Vector2I> path = ZombiePath(from, to);
        z.Waypoints.Clear();
        // İlk nokta kendi karomuz. Merkeze geri yürümek arkadaki zombiyle
        // karşılıklı itişe girer. A* köşe kesmeyen ilk komşuyu zaten doğruladı.
        for (int i = 1; i < path.Count; i++) z.Waypoints.Add(CellCenter(path[i]));
    }

    // Zombiler birbirini ve askerleri yumuşakça iter (askerler zombilerle bloklanmaz).
    // Askerler arasında sert çarpışma yok: yalnızca tam üst üste binmeyi önleyen yumuşak ayrışma.
    private void Separate(float dt)
    {
        for (int i = 0; i < Zombies.Count; i++)
        {
            float si = Zombies[i].Stats.Size;
            for (int j = i + 1; j < Zombies.Count; j++)
                Push(Zombies[i], Zombies[j], ZombieSpacing * (si + Zombies[j].Stats.Size) / 2f, 0.5f);
            foreach (var s in Soldiers) Push(s, Zombies[i], ZombieSpacing * (1f + si) / 2f, 0f);
        }

        // Araç gövdelerine kimse giremez (yalnızca birim itilir, araç değil)
        foreach (var v in Vehicles)
        {
            foreach (var s in Soldiers) PushOutOf(v, s);
            foreach (var z in Zombies) PushOutOf(v, z);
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

    private void PushOutOf(Vehicle v, Unit u)
    {
        Vector2 delta = u.Position - v.Position;
        float d = delta.Length();
        if (d >= v.Body) return;
        Vector2 n = d > 0.001f ? delta / d : new Vector2(0, 1);
        SoftMove(u, n * (v.Body - d));
    }

    /// <summary>İtmeyi uygular; solid engele sokacaksa eksenlerden birini dener, olmazsa vazgeçer.</summary>
    private void SoftMove(Unit u, Vector2 step)
    {
        Vector2 p = u.Position;
        if (Fits(u, p + step)) u.Position = p + step;
        else if (Fits(u, p + new Vector2(step.X, 0))) u.Position = p + new Vector2(step.X, 0);
        else if (Fits(u, p + new Vector2(0, step.Y))) u.Position = p + new Vector2(0, step.Y);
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
        if (Fits(a, pa)) a.Position = pa;
        if (Fits(b, pb)) b.Position = pb;
    }

    private void UpdateFire(float dt)
    {
        float rate = OverdriveLeft > 0f ? OverdriveFireRate : 1f;
        foreach (var s in Soldiers)
        {
            s.FireCooldown = Mathf.Max(0f, s.FireCooldown - dt * rate);
            if (!s.Alive || s.FireCooldown > 0f || !s.CanFire) continue;
            RoleStats w = s.Weapon;
            Zombie? target = PickTarget(s, w);
            if (target == null) continue;

            s.FireCooldown = w.Interval;
            if (s.Ammo > 0) s.Ammo--;
            Vector2 aim = (target.Position - s.Position).Normalized();
            s.Facing = Mathf.Atan2(aim.Y, aim.X);
            Events.Add(new BattleEvent(BattleEventKind.Shot, s.Position, aim, (float)s.Role));
            MakeNoise(s.Position, NoiseRadius(s.Role), (NoiseKind)(int)s.Role);

            if (w.Pellets <= 1)
            {
                Hit(s, target, w.Damage, aim, target.Position, w);
                continue;
            }
            // Saçma: koniye eşit aralıklı + küçük rastgele sapma; her saçma ışın boyunca ilk zombiye isabet eder
            for (int p = 0; p < w.Pellets; p++)
            {
                float t = w.Pellets == 1 ? 0f : p / (float)(w.Pellets - 1) - 0.5f;
                float angle = t * w.Spread + ((float)_rng.NextDouble() - 0.5f) * 0.06f;
                Vector2 dir = aim.Rotated(angle);
                Zombie? victim = RayHit(s.Position, dir, w.Range, out Vector2 at);
                if (victim != null) Hit(s, victim, w.Damage, dir, at, w);
                else Tracers.Add(new Tracer { From = s.Position, To = at, Life = w.TracerLife, Role = s.Role });
            }
        }
    }

    /// <summary>
    /// Hedef seçimi: keskin nişancı menzildeki en "değerli" hedefi (Çığlıkçı, sonra Tank, sonra en yüksek can) seçer;
    /// diğer roller en yakın görünür zombiyi.
    /// </summary>
    private Zombie? PickTarget(Soldier s, RoleStats w)
    {
        Zombie? target = null;
        float bestScore = float.MinValue;
        float range2 = w.Range * w.Range;
        foreach (var z in Zombies)
        {
            if (!z.Alive) continue;
            float d2 = s.Position.DistanceSquaredTo(z.Position);
            if (d2 > range2) continue;
            float score = s.Role == SoldierRole.Sniper
                ? (z.Kind == ZombieKind.Screamer ? 200000f : z.Kind == ZombieKind.Tank ? 100000f : 0f) + z.Hp * 10f - Mathf.Sqrt(d2) * 0.01f
                : -d2;
            if (score <= bestScore || !Map.LineOfSight(s.Position, z.Position) || VehicleBlocks(s.Position, z.Position)) continue;
            bestScore = score;
            target = z;
        }
        return target;
    }

    /// <summary>Işın boyunca (menzil ve görüş içinde) ilk zombiyi bulur; 'at' isabet ya da bitiş noktası.</summary>
    private Zombie? RayHit(Vector2 from, Vector2 dir, float range, out Vector2 at)
    {
        Zombie? best = null;
        float bestT = range;
        foreach (var z in Zombies)
        {
            if (!z.Alive) continue;
            Vector2 rel = z.Position - from;
            float along = rel.Dot(dir);
            if (along <= 0f || along > bestT) continue;
            float radius = 7f + 5f * z.Stats.Size;
            if ((rel - dir * along).LengthSquared() > radius * radius) continue;
            if (!Map.LineOfSight(from, z.Position) || VehicleBlocks(from, from + dir * along)) continue;
            bestT = along;
            best = z;
        }
        at = from + dir * bestT;
        if (best == null)
        {
            // Saçma duvarda veya araçta biter
            for (float t = 8f; t < range; t += 8f)
                if (!Map.Walkable(from + dir * t) || VehicleBlocks(from, from + dir * t)) { at = from + dir * t; break; }
        }
        return best;
    }

    private void Hit(Soldier s, Zombie z, float damage, Vector2 dir, Vector2 at, RoleStats w)
    {
        z.Hp -= s.Role == SoldierRole.Rifleman ? damage * z.Stats.RifleScale : damage;
        z.HitFlash = HitFlashTime;
        Tracers.Add(new Tracer { From = s.Position, To = at, Life = w.TracerLife, Role = s.Role });
        Events.Add(new BattleEvent(BattleEventKind.BulletHit, z.Position, dir, (float)s.Role));
    }

    /// <summary>
    /// Ambulans RamMinSpeed üstündeyken temas ettiği zombiye hızla orantılı hasar verir ve onu
    /// ileri/yana fırlatır. Her zombi için RamCooldown süresince tekrar hasar verilmez.
    /// </summary>
    private void UpdateRamming(Vehicle v)
    {
        float speed = v.CurrentSpeed;
        if (!v.HasDriver || speed <= RamMinSpeed) return;
        float power = Mathf.Clamp((speed - RamMinSpeed) / (v.Speed - RamMinSpeed), 0f, 1f);
        float damage = Mathf.Lerp(RamDamageMin, RamDamageMax, power);
        var forward = new Vector2(Mathf.Cos(v.Facing), Mathf.Sin(v.Facing));
        foreach (var z in Zombies)
        {
            if (!z.Alive || z.RamCooldown > 0f) continue;
            Vector2 delta = z.Position - v.Position;
            float d = delta.Length();
            if (d > v.Body + 5f * z.Stats.Size) continue;
            Vector2 side = d > 0.001f ? delta / d : forward;
            if (side.Dot(forward) < -0.5f) continue;   // arkadan temas çarpma sayılmaz

            z.Hp -= damage;
            z.HitFlash = HitFlashTime;
            z.RamCooldown = RamCooldown;
            Vector2 dir = (forward * 0.65f + side * 0.85f).Normalized();
            z.Knockback = dir * RamKnockback * (0.6f + 0.4f * power) / Mathf.Sqrt(z.Stats.Size);
            z.Waypoints.Clear();
            Events.Add(new BattleEvent(BattleEventKind.Ram, v.Position + side * v.Body, dir, power));
            DamageVehicle(v, Mathf.Lerp(RamWearMin, RamWearMax, power) * z.Stats.Size);
            if (OpenWorld && v.Broken) return;
        }
    }

    // ---------- El bombası ----------

    public Vector2? PreviewGrenade(Vector2 target) =>
        ResolveThrow(ref target) == null ? null : target;

    private Soldier? ResolveThrow(ref Vector2 target)
    {
        target = Map.ClampToMap(target);
        Soldier? thrower = null;
        float best = float.MaxValue;
        foreach (var s in Soldiers)
        {
            float d = s.Position.DistanceSquaredTo(target);
            if (s.Alive && d < best) { best = d; thrower = s; }
        }
        if (thrower != null) target = thrower.Position + (target - thrower.Position).LimitLength(GrenadeRange);
        return thrower;
    }

    internal bool ThrowGrenade(Vector2 target)
    {
        if (!GrenadeReady || ResolveThrow(ref target) is not Soldier thrower) return false;
        Vector2 delta = target - thrower.Position;
        if (delta.LengthSquared() > 0.01f) thrower.Facing = Mathf.Atan2(delta.Y, delta.X);
        Grenades.Add(new Grenade(thrower.Position, target));
        GrenadeCooldownLeft = GrenadeCooldown;
        if (GrenadeStock > 0) GrenadeStock--;
        Events.Add(new BattleEvent(BattleEventKind.GrenadeThrown, thrower.Position, delta.Normalized(), 0f));
        return true;
    }

    private void UpdateGrenades(float dt)
    {
        if (GrenadeCooldownLeft > 0f) GrenadeCooldownLeft = Mathf.Max(0f, GrenadeCooldownLeft - dt);
        for (int i = Grenades.Count - 1; i >= 0; i--)
        {
            Grenade g = Grenades[i];
            g.Age += dt;
            if (!g.Landed) continue;
            Grenades.RemoveAt(i);
            Explode(g.To);
        }
    }

    /// <summary>
    /// Alan hasarı (kenara doğru azalan) ve dışa doğru fırlatma. Dost ateşi: yarıçaptaki dışarıdaki askerler
    /// aynı mesafe hasarının %40'ını alır ve hafifçe itilir; ambulanstaki sürücü (Soldiers'ta değil) korunur.
    /// </summary>
    private void Explode(Vector2 at)
    {
        bool friendlyHit = false;
        foreach (var s in Soldiers)
        {
            if (!s.Alive) continue;
            Vector2 delta = s.Position - at;
            float d = delta.Length();
            if (d > GrenadeRadius) continue;
            float k = d / GrenadeRadius;
            s.Hp -= GrenadeDamage * Mathf.Lerp(1f, 0.4f, k) * FriendlyFireFactor;
            s.HitFlash = HitFlashTime;
            s.FlashGap = 0.35f;
            Vector2 dir = d > 0.001f ? delta / d : Vector2.Right.Rotated((float)_rng.NextDouble() * Mathf.Tau);
            SoftMove(s, dir * FriendlyPush * (1f - 0.5f * k));
            friendlyHit = true;
        }
        if (friendlyHit) Events.Add(new BattleEvent(BattleEventKind.SoldierHit, at, Vector2.Zero, 1f));

        int hits = 0;
        foreach (var z in Zombies)
        {
            if (!z.Alive) continue;
            Vector2 delta = z.Position - at;
            float d = delta.Length();
            if (d > GrenadeRadius) continue;
            float k = d / GrenadeRadius;
            z.Hp -= GrenadeDamage * Mathf.Lerp(1f, 0.4f, k);
            z.HitFlash = HitFlashTime;
            Vector2 dir = d > 0.001f ? delta / d : Vector2.Right.Rotated((float)_rng.NextDouble() * Mathf.Tau);
            z.Knockback = dir * GrenadeKnockback * (1f - 0.5f * k) / Mathf.Sqrt(z.Stats.Size);
            z.Waypoints.Clear();
            hits++;
        }
        Events.Add(new BattleEvent(BattleEventKind.GrenadeExploded, at, Vector2.Zero, hits));
        MakeNoise(at, NoiseGrenade, NoiseKind.Grenade);
    }

    // ---------- İkmal sandıkları ----------

    /// <summary>Mangadan 5–10 karo uzakta, yürünebilir bir noktaya sandık düşürür (en fazla MaxCrates).</summary>
    public bool TryDropCrate(CrateKind? forced = null)
    {
        if (Crates.Count >= MaxCrates) return false;
        Vector2 squad = Soldiers.Count > 0 ? SquadCenter() : Heal.Position;
        CrateKind kind = forced ?? (_rng.Next(2) == 0 ? CrateKind.Medical : CrateKind.Ammo);
        for (int pass = 0; pass < 2; pass++)
        {
            float minD = pass == 0 ? CrateMinDistance : 3f * T, maxD = pass == 0 ? CrateMaxDistance : 99f * T;
            for (int tries = 0; tries < 80; tries++)
            {
                var cell = new Vector2I(_rng.Next(Map.Size), _rng.Next(Map.Size));
                if (!Map.Walkable(cell)) continue;
                Vector2 p = CellCenter(cell);
                float d = p.DistanceTo(squad);
                if (d < minD || d > maxD || p.DistanceTo(Heal.Position) < 2f * T) continue;
                if (Crates.Exists(c => c.Position.DistanceTo(p) < 3f * T)) continue;
                Crates.Add(new SupplyCrate(p, kind));
                Events.Add(new BattleEvent(BattleEventKind.CrateDropped, p, Vector2.Zero, (float)kind));
                return true;
            }
        }
        return false;
    }

    private void UpdateCrates(float dt)
    {
        for (int i = Crates.Count - 1; i >= 0; i--)
        {
            SupplyCrate c = Crates[i];
            c.Age += dt;
            bool picked = Soldiers.Exists(s => s.Alive && s.Position.DistanceTo(c.Position) <= CratePickupRadius)
                          || Vehicles.Exists(v => v.HasDriver && v.Position.DistanceTo(c.Position) <= CratePickupRadius);
            if (!picked) continue;
            Crates.RemoveAt(i);
            if (c.Kind == CrateKind.Medical) Heal.AddStock(MedicalCrateStock);
            else OverdriveLeft = OverdriveTime;
            Events.Add(new BattleEvent(BattleEventKind.CratePicked, c.Position, Vector2.Zero, (float)c.Kind));
        }
    }

    /// <summary>
    /// Kalıcı ikmal: dışarıdaki yaşayan asker (araçtakiler değil) 1,75 karoya gelince otomatik alır. Kimlik sırasıyla.
    /// Mermi kutusu 3 karo içindeki askerleri sınıf kapasitesine doldurur; sağlık ambulans stoğuna 100 ekler;
    /// bomba kutusu stoğa 2 ekler (en çok 6); yakıt bidonu ve tamir kiti 10 karodaki en muhtaç araca yarar;
    /// tahkimat ve mayın kutusu ilgili stoğa 2 ekler (en çok 8). İşe yaramayacaksa (mermiler, bomba stoğu veya araçlar dolu) kutu yerinde kalır.
    /// </summary>
    private void UpdateLoot()
    {
        if (Loot == null || Soldiers.Count == 0) return;
        const float reach = LootCaches.PickupRadius * LootCaches.PickupRadius;
        List<LootCache>? taken = null;
        foreach (var c in Loot.Open)
        {
            bool near = false;
            foreach (var s in Soldiers)
                if (s.Alive && s.Position.DistanceSquaredTo(c.Position) <= reach) { near = true; break; }
            if (!near) continue;
            int amount = ApplyLoot(c);
            if (amount <= 0) continue;
            (taken ??= new()).Add(c);
            Events.Add(new BattleEvent(BattleEventKind.LootPicked, c.Position, new Vector2(amount, 0), (float)c.Kind));
        }
        if (taken != null) foreach (var c in taken) Loot.Take(c);
    }

    private int ApplyLoot(LootCache c)
    {
        switch (c.Kind)
        {
            case CacheKind.Ammo:
                int added = 0;
                const float share = LootCaches.AmmoShareRadius * LootCaches.AmmoShareRadius;
                foreach (var s in Soldiers)
                {
                    if (!s.Alive || !s.LimitedAmmo || s.Position.DistanceSquaredTo(c.Position) > share) continue;
                    int cap = RoleStats.StartAmmo(s.Role);
                    if (s.Ammo >= cap) continue;
                    added += cap - s.Ammo;
                    s.Ammo = cap;
                }
                return added;
            case CacheKind.Medical:
                Heal.AddStock(LootCaches.MedicalStock);
                return (int)LootCaches.MedicalStock;
            case CacheKind.Fuel or CacheKind.Repair:
                return ServiceVehicle(c);
            case CacheKind.Fort:
                return AddFortStock(FortKind.Barricade);
            case CacheKind.Mine:
                return AddFortStock(FortKind.Mine);
            default:
                if (GrenadeStock < 0 || GrenadeStock >= MaxGrenades) return 0;
                int n = Math.Min(GrenadesPerCache, MaxGrenades - GrenadeStock);
                GrenadeStock += n;
                return n;
        }
    }

    private void RemoveDeadZombies()
    {
        for (int i = Zombies.Count - 1; i >= 0; i--)
        {
            Zombie z = Zombies[i];
            if (z.Alive) continue;
            Events.Add(new BattleEvent(BattleEventKind.ZombieDied, z.Position,
                new Vector2(Mathf.Cos(z.Facing), Mathf.Sin(z.Facing)), z.Stats.Size));
            Zombies.RemoveAt(i);
            Population?.Kill(z);
            Kills++;
        }
    }

    /// <summary>Dalga için kenardaki yürünebilir bir karoda zombi doğurur; yer yoksa false.</summary>
    internal bool TrySpawnZombie()
    {
        if (Zombies.Count >= ZombieCap || Map.EdgeCells.Count == 0) return false;
        for (int tries = 0; tries < 20; tries++)
        {
            Vector2I cell = Map.EdgeCells[_rng.Next(Map.EdgeCells.Count)];
            Vector2 p = CellCenter(cell) + new Vector2(
                ((float)_rng.NextDouble() - 0.5f) * T * 0.6f, ((float)_rng.NextDouble() - 0.5f) * T * 0.6f);
            if (Soldiers.Exists(s => s.Position.DistanceTo(p) < SpawnSafeDistance)) continue;
            ZombieKind kind = Waves.PickKind(_rng);
            var z = new Zombie(p, kind, Waves.StatsFor(kind), ((float)_rng.NextDouble() - 0.5f) * 2f)
            {
                RepathTimer = (float)_rng.NextDouble() * 0.5f
            };
            Zombies.Add(z);
            return true;
        }
        return false;
    }

    private void AgeTracers(float dt)
    {
        for (int i = Tracers.Count - 1; i >= 0; i--)
        {
            Tracer t = Tracers[i];
            t.Age += dt;
            if (t.Age >= t.Life) Tracers.RemoveAt(i);
            else Tracers[i] = t;
        }
    }
}
