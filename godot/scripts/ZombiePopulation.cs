using System;
using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>Kalıcı zombinin simülasyon katmanı.</summary>
public enum ZombieTier : byte { Dormant, Roaming, Active, Dead }

/// <summary>
/// Redwood County'nin kalıcı zombi nüfusu (v0.12). Tohumdan, bölge yoğunluğuna göre üretilir; ölen zombi
/// kalıcı olarak silinir, yeni doğum yoktur. Kayıtlar 16×16 karoluk kovalardan oluşan bir ızgarada tutulur.
/// Uzaklık katmanları (mangaya ve sürülen ambulansa göre):
/// <list type="bullet">
/// <item>Active: Battle.Zombies içinde tam simülasyon (takip, saldırı, ayrışma, ateş, bomba, çizim).</item>
/// <item>Roaming: seyrek güncelleme. Her adım ucuz doğrusal yürüyüş, karar (yön / bekleme) 5 Hz.</item>
/// <item>Dormant: yalnızca kayıt (konum, can, tür). Hiç işlem yapılmaz, çizilmez.</item>
/// </list>
/// Katman geçişleri her <see cref="TierInterval"/> adımda bir, histerezisli yarıçaplarla yapılır.
/// Tüm sıra kimliğe göre olduğundan aynı tohum ve emirler aynı sonucu verir.
/// </summary>
public sealed class ZombiePopulation
{
    // Yol haritası: 5.000–10.000 kalıcı zombi. Tam sayı tohumdan seçilir.
    public const int MinCount = 5000, MaxCount = 10000;
    public const int SpawnClearanceCells = 40;           // başlangıç ve ambulans çevresinde boş yarıçap
    public const int BucketCells = 16;                    // mekânsal ızgara kovası (karo)
    public const float ActiveEnter = 20 * T, ActiveExit = 26 * T;
    public const float RoamEnter = 48 * T, RoamExit = 56 * T;
    public const int MaxActive = 160;                     // tam simülasyondaki en çok zombi
    public const int TierInterval = 15;                   // adım (0,25 sn)
    public const int RoamInterval = 12;                   // adım (5 Hz karar)
    public const float RoamSpeedScale = 0.3f;             // gezinme hızı / koşu hızı

    private readonly WorldMap _map;
    private readonly County _county;
    private readonly SimRandom _rng;
    private readonly int _cols;
    private readonly List<int>[] _buckets;
    private Vector2[] _pos = Array.Empty<Vector2>();
    private float[] _hp = Array.Empty<float>();
    private float[] _lean = Array.Empty<float>();
    private float[] _heading = Array.Empty<float>();
    private bool[] _walking = Array.Empty<bool>();
    private int[] _bucket = Array.Empty<int>();
    private int[] _seen = Array.Empty<int>();
    private int _pass;
    private ZombieKind[] _kind = Array.Empty<ZombieKind>();
    private ZombieKind[] _legacyKind = Array.Empty<ZombieKind>();
    /// <summary>v0.18 veya daha eski bir kayıttan süren dünya: eski tür dağılımı ve istatistikler korunur.</summary>
    public bool LegacyKinds { get; private set; }
    private ZombieTier[] _tier = Array.Empty<ZombieTier>();
    private Zombie?[] _body = Array.Empty<Zombie?>();
    /// <summary>En az bir kez uyanan (veya ölen) zombi: kayıt yalnızca bunları yazar, diğerleri tohumdan aynen gelir.</summary>
    private bool[] _touched = Array.Empty<bool>();
    private readonly List<int> _scratch = new();
    private readonly List<Vector2> _anchors = new();

    /// <summary>Kimliğe göre sıralı seyrek katman gövdeleri (Battle.Zombies'te değiller).</summary>
    public readonly List<Zombie> Roaming = new();
    public int Count { get; private set; }
    public int Alive { get; private set; }
    public int ActiveCount { get; private set; }
    public int DormantCount => Alive - ActiveCount - Roaming.Count;

    private ZombiePopulation(WorldMap map, int seed)
    {
        _map = map;
        _county = map.County ?? throw new ArgumentException("Kalıcı nüfus açık dünya ister.");
        _rng = new SimRandom(unchecked(seed * 7919 + 0x5EED));
        _cols = (_county.Size + BucketCells - 1) / BucketCells;
        _buckets = new List<int>[_cols * _cols];
        for (int i = 0; i < _buckets.Length; i++) _buckets[i] = new List<int>();
    }

    // ---------- Üretim ----------

    /// <summary>Bölgeye göre yoğunluk ağırlığı (karo başına göreli). Su ve engeller ayrıca dışlanır.</summary>
    public static float DistrictWeight(District d) => d switch
    {
        District.Downtown => 6f,
        District.Medical => 6f,
        District.Suburb => 2.5f,
        District.Village => 2.2f,
        District.Industry => 1.8f,
        District.Military => 1.8f,
        District.Airport => 1.2f,
        District.Farm => 0.45f,
        District.Prairie => 0.35f,
        District.Lake => 0.25f,
        District.Forest => 0.2f,
        _ => 0.3f,
    };

    private static bool Hotspot(House h) => h is House.Mall or House.Hospital or House.Clinic or House.Market or House.Terminal;
    public const float HotspotBoost = 3f;                 // AVM, hastane ve benzerlerinin 8 karo çevresi
    private const int HotspotMargin = 8;

    /// <summary>Haritadaki kalıcı nüfusu tohumdan üretir. clear: çevresinde hiç zombi olmayacak noktalar (dünya).</summary>
    public static ZombiePopulation Generate(WorldMap map, int seed, IReadOnlyList<Vector2> clear)
    {
        var p = new ZombiePopulation(map, seed);
        County w = p._county;
        int n = w.Size * w.Size;

        var boost = new bool[n];
        foreach (var b in w.Buildings)
        {
            if (!Hotspot(b.Type)) continue;
            Rect2I r = b.Lot.Grow(HotspotMargin);
            for (int y = Math.Max(0, r.Position.Y); y < Math.Min(w.Size, r.End.Y); y++)
            for (int x = Math.Max(0, r.Position.X); x < Math.Min(w.Size, r.End.X); x++)
                boost[w.Index(x, y)] = true;
        }

        float clearSq = SpawnClearanceCells * SpawnClearanceCells;
        var cumulative = new double[n];
        double total = 0;
        for (int y = 0; y < w.Size; y++)
        for (int x = 0; x < w.Size; x++)
        {
            int i = w.Index(x, y);
            cumulative[i] = total += CellWeight(w, i, x, y, boost[i], clear, clearSq);
        }

        // Tür payı karoya göre değişir (v0.19). Akışın sırası aynı kaldığı için konumlar v0.18 ile birebir aynıdır.
        var shares = SpecialZombies.Map(w);
        int count = p._rng.Next(MinCount, MaxCount + 1);
        p.Allocate(count);
        for (int id = 0; id < count; id++)
        {
            double r = p._rng.NextDouble() * total;
            int cell = Array.BinarySearch(cumulative, r);
            if (cell < 0) cell = ~cell;
            cell = Math.Min(cell, n - 1);
            // Sıfır ağırlıklı karoya düşmeyi önle (eşit kümülatif değerler)
            while (cell < n - 1 && (cell == 0 ? cumulative[0] : cumulative[cell] - cumulative[cell - 1]) <= 0) cell++;
            int cx = cell % w.Size, cy = cell / w.Size;
            Vector2 pos = CellCenter(new Vector2I(cx, cy)) + new Vector2(
                ((float)p._rng.NextDouble() - 0.5f) * T * 0.7f, ((float)p._rng.NextDouble() - 0.5f) * T * 0.7f);
            double k = p._rng.NextDouble();
            ZombieKind kind = shares(cx, cy).Pick(k);
            p._legacyKind[id] = SpecialZombies.LegacyShares.Pick(k);
            p._pos[id] = pos;
            p._kind[id] = kind;
            p._hp[id] = Stats(kind).Hp;
            p._lean[id] = ((float)p._rng.NextDouble() - 0.5f) * 2f;
            p._heading[id] = (float)p._rng.NextDouble() * Mathf.Tau;
            p.Insert(id);
        }
        p.Count = p.Alive = count;
        return p;
    }

    private static float CellWeight(County w, int i, int x, int y, bool boosted, IReadOnlyList<Vector2> clear, float clearSq)
    {
        if (w.Blocked[i] || w.Tiles[i] == Land.Water) return 0f;
        foreach (Vector2 c in clear)
        {
            float dx = x + 0.5f - c.X / T, dy = y + 0.5f - c.Y / T;
            if (dx * dx + dy * dy < clearSq) return 0f;
        }
        float weight = DistrictWeight(w.Zones[i]);
        if (County.IsRoad(w.Tiles[i]) || w.Tiles[i] is Land.Parking or Land.Pavement) weight *= 1.3f;
        if (boosted) weight *= HotspotBoost;
        return weight;
    }

    private void Allocate(int count)
    {
        _pos = new Vector2[count];
        _hp = new float[count];
        _lean = new float[count];
        _heading = new float[count];
        _walking = new bool[count];
        _bucket = new int[count];
        _seen = new int[count];
        _kind = new ZombieKind[count];
        _legacyKind = new ZombieKind[count];
        _tier = new ZombieTier[count];
        _body = new Zombie?[count];
        _touched = new bool[count];
    }

    /// <summary>Kalıcı nüfus dalga ölçeklemesi kullanmaz (bkz. SpecialZombies).</summary>
    public static ZombieStats Stats(ZombieKind kind) => SpecialZombies.Stats(kind);
    private ZombieStats StatsOf(int id) => LegacyKinds ? SpecialZombies.LegacyStats(_kind[id]) : Stats(_kind[id]);

    /// <summary>Tüm kayıtları v0.18 türlerine ve canına çevirir. Yalnızca deltası uygulanmamış nüfusta çağrılır.</summary>
    private void UseLegacyKinds()
    {
        LegacyKinds = true;
        _legacyKind.CopyTo(_kind, 0);
        for (int id = 0; id < Count; id++) _hp[id] = StatsOf(id).Hp;
    }

    public int CountOf(ZombieKind kind)
    {
        int n = 0;
        foreach (var k in _kind) if (k == kind) n++;
        return n;
    }

    // ---------- Sorgular ----------

    public ZombieTier TierOf(int id) => _tier[id];
    public ZombieKind KindOf(int id) => _kind[id];
    public float HpOf(int id) => _body[id]?.Hp ?? _hp[id];
    public Vector2 PositionOf(int id) => _body[id]?.Position ?? _pos[id];
    /// <summary>Aktif veya seyrek zombinin gövdesi; uyuyan veya ölü için null.</summary>
    public Zombie? BodyOf(int id) => _body[id];

    private int BucketOf(Vector2 w)
    {
        int bx = Math.Clamp((int)(w.X / T) / BucketCells, 0, _cols - 1);
        int by = Math.Clamp((int)(w.Y / T) / BucketCells, 0, _cols - 1);
        return bx + by * _cols;
    }

    private void Insert(int id)
    {
        int b = BucketOf(_pos[id]);
        _bucket[id] = b;
        _buckets[b].Add(id);
    }

    private void Rebucket(int id)
    {
        int b = BucketOf(_pos[id]);
        if (b == _bucket[id]) return;
        _buckets[_bucket[id]].Remove(id);
        _bucket[id] = b;
        _buckets[b].Add(id);
    }

    /// <summary>Merkezden yarıçap içindeki yaşayan zombi kimlikleri (artan sırada). Yalnızca örtüşen kovalar taranır.</summary>
    public void Query(Vector2 center, float radius, List<int> result)
    {
        result.Clear();
        _pass++;
        Collect(center, radius, result);
        result.Sort();
    }

    private void Collect(Vector2 center, float radius, List<int> result)
    {
        float span = BucketCells * T;
        int x0 = Math.Max(0, (int)((center.X - radius) / span)), x1 = Math.Min(_cols - 1, (int)((center.X + radius) / span));
        int y0 = Math.Max(0, (int)((center.Y - radius) / span)), y1 = Math.Min(_cols - 1, (int)((center.Y + radius) / span));
        float rr = radius * radius;
        for (int by = y0; by <= y1; by++)
        for (int bx = x0; bx <= x1; bx++)
            foreach (int id in _buckets[bx + by * _cols])
            {
                if (_seen[id] == _pass || PositionOf(id).DistanceSquaredTo(center) > rr) continue;
                _seen[id] = _pass;
                result.Add(id);
            }
    }

    /// <summary>Doğrudan tarama ile aynı sorgu (testlerde ızgarayı doğrulamak için).</summary>
    public void QueryBruteForce(Vector2 center, float radius, List<int> result)
    {
        result.Clear();
        for (int id = 0; id < Count; id++)
            if (_tier[id] != ZombieTier.Dead && PositionOf(id).DistanceSquaredTo(center) <= radius * radius) result.Add(id);
    }

    // ---------- Adım ----------

    /// <summary>Battle.Step içinde, emirlerden ve önceki konum kaydından sonra çağrılır.</summary>
    internal void Step(Battle battle, float dt)
    {
        long tick = battle.Tick;
        foreach (Zombie z in Roaming)
        {
            z.PreviousPosition = z.Position;
            int id = z.PopulationId;
            if (z.Mind != ZombieMind.Wander)
            {
                // v0.13: sesi duyan seyrek zombi kaynağa düz yürür; varınca ya da süre dolunca gezinmeye döner
                z.MindTimer -= dt;
                Vector2 to = z.Goal - z.Position;
                if (to.Length() < 0.7f * T || z.MindTimer <= 0f) { z.Mind = ZombieMind.Wander; z.Target = null; continue; }
                Vector2 step = to.Normalized() * z.Stats.Speed * Battle.InvestigateSpeedScale * dt;
                if (battle.Passable(z.Position + step)) { z.Position += step; z.Facing = Mathf.Atan2(to.Y, to.X); }
                else z.MindTimer = Mathf.Min(z.MindTimer, 2f);
                if ((id + tick) % RoamInterval == 0) { _pos[id] = z.Position; Rebucket(id); }
                continue;
            }
            if ((id + tick) % RoamInterval == 0)
            {
                // Karar: üçte bir bekle, aksi halde yönü biraz ya da tamamen değiştir
                double r = _rng.NextDouble();
                _walking[id] = r >= 0.33;
                if (r > 0.8) _heading[id] = (float)_rng.NextDouble() * Mathf.Tau;
                else _heading[id] += ((float)_rng.NextDouble() - 0.5f) * 1.2f;
                _pos[id] = z.Position;
                Rebucket(id);
            }
            if (!_walking[id]) continue;
            Vector2 dir = new(Mathf.Cos(_heading[id]), Mathf.Sin(_heading[id]));
            Vector2 next = z.Position + dir * z.Stats.Speed * RoamSpeedScale * dt;
            if (battle.Passable(next)) { z.Position = next; z.Facing = _heading[id]; }
            else _walking[id] = false;
        }
        if (tick % TierInterval == 0) Refresh(battle);
    }

    /// <summary>Katman geçişleri. Ölçüt: canlı askerlere ve sürülen ambulansa en kısa uzaklık.</summary>
    public void Refresh(Battle battle)
    {
        _anchors.Clear();
        foreach (var s in battle.Soldiers) if (s.Alive) _anchors.Add(s.Position);
        foreach (var v in battle.Vehicles) if (v.HasDriver) _anchors.Add(v.Position);

        // Hareket eden gövdelerin kayıt ve kovalarını eşitle
        foreach (Zombie z in battle.Zombies) if (z.PopulationId >= 0) Sync(z);
        foreach (Zombie z in Roaming) Sync(z);

        // Uzaklaşanları indir (anchor yoksa herkes uyur)
        for (int i = battle.Zombies.Count - 1; i >= 0; i--)
        {
            Zombie z = battle.Zombies[i];
            if (z.PopulationId < 0 || !z.Alive || Nearest(z.Position) <= ActiveExit) continue;
            battle.Zombies.RemoveAt(i);
            ToRoaming(z);
        }
        for (int i = Roaming.Count - 1; i >= 0; i--)
        {
            Zombie z = Roaming[i];
            if (Nearest(z.Position) <= RoamExit) continue;
            Roaming.RemoveAt(i);
            int id = z.PopulationId;
            _pos[id] = z.Position;
            _hp[id] = z.Hp;
            _body[id] = null;
            _tier[id] = ZombieTier.Dormant;
        }

        // Yaklaşanları uyandır
        _scratch.Clear();
        _pass++;
        foreach (Vector2 a in _anchors) Collect(a, RoamEnter, _scratch);
        _scratch.Sort();
        foreach (int id in _scratch)
        {
            if (_tier[id] != ZombieTier.Dormant) continue;
            WakeBody(id);
        }

        // En yakınları tam simülasyona al (uzaklık, sonra kimlik sırası; üst sınır MaxActive)
        int active = 0;
        foreach (Zombie z in battle.Zombies) if (z.PopulationId >= 0) active++;
        if (active < MaxActive)
        {
            var candidates = new List<(float D, int Id, Zombie Z)>();
            foreach (Zombie z in Roaming)
            {
                float d = Nearest(z.Position);
                if (d <= ActiveEnter) candidates.Add((d, z.PopulationId, z));
            }
            candidates.Sort((a, b) => a.D != b.D ? a.D.CompareTo(b.D) : a.Id.CompareTo(b.Id));
            foreach (var c in candidates)
            {
                if (active >= MaxActive) break;
                Roaming.Remove(c.Z);
                if (c.Z.Mind == ZombieMind.Wander) { c.Z.Home = c.Z.Position; c.Z.Goal = c.Z.Position; c.Z.MindTimer = 0f; }
                _tier[c.Id] = ZombieTier.Active;
                battle.Zombies.Add(c.Z);
                active++;
            }
        }
        ActiveCount = active;
    }

    /// <summary>Uyuyan kayda gövde verip seyrek katmana alır.</summary>
    private Zombie WakeBody(int id)
    {
        var z = new Zombie(_pos[id], _kind[id], StatsOf(id), _lean[id])
        {
            PopulationId = id,
            Hp = _hp[id],
            Facing = _heading[id],
            RepathTimer = (id % 30) / 60f,
            Home = _pos[id],
            Goal = _pos[id],
        };
        _body[id] = z;
        _tier[id] = ZombieTier.Roaming;
        _touched[id] = true;
        InsertRoaming(z);
        return z;
    }

    /// <summary>Sürü tetiklemesi için: gövdesi varsa onu, uyuyorsa uyandırılmış gövdesini, ölüyse null döner.</summary>
    internal Zombie? Wake(int id) => _tier[id] == ZombieTier.Dormant ? WakeBody(id) : _body[id];

    private void Sync(Zombie z)
    {
        int id = z.PopulationId;
        _pos[id] = z.Position;
        _hp[id] = z.Hp;
        Rebucket(id);
    }

    private void ToRoaming(Zombie z)
    {
        if (z.Mind == ZombieMind.Chase) { z.Mind = ZombieMind.Investigate; z.MindTimer = Battle.InvestigateTimeout; }
        z.Searching = false;
        z.Target = null;
        z.Waypoints.Clear();
        z.Knockback = Vector2.Zero;
        _tier[z.PopulationId] = ZombieTier.Roaming;
        _walking[z.PopulationId] = false;
        InsertRoaming(z);
    }

    private void InsertRoaming(Zombie z)
    {
        int lo = 0, hi = Roaming.Count;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (Roaming[mid].PopulationId < z.PopulationId) lo = mid + 1; else hi = mid;
        }
        Roaming.Insert(lo, z);
    }

    private float Nearest(Vector2 p)
    {
        float best = float.MaxValue;
        foreach (Vector2 a in _anchors) best = Mathf.Min(best, a.DistanceSquaredTo(p));
        return Mathf.Sqrt(best);
    }

    // ---------- Kayıt (v0.17) ----------

    public long RandomDraws => _rng.Draws;
    public int TouchedCount { get { int n = 0; foreach (bool t in _touched) n += t ? 1 : 0; return n; } }

    /// <summary>
    /// Nüfus deltası: ölü kimlikleri, dokunulmuş yaşayanların kaydı (id, x, y, can, yön, yürüyor), gövdeli zombiler
    /// (seyrek ve aktif) ve aktif listenin sırası. Hiç uyanmamış zombiler yazılmaz.
    /// </summary>
    internal SaveZombies Export(Battle battle)
    {
        var data = new SaveZombies { ActiveCount = ActiveCount, Draws = _rng.Draws, LegacyKinds = LegacyKinds };
        var dead = new List<int>();
        var records = new List<float>();
        var bodies = new List<SaveZombieBody>();
        for (int id = 0; id < Count; id++)
        {
            if (!_touched[id]) continue;
            if (_tier[id] == ZombieTier.Dead) { dead.Add(id); continue; }
            records.AddRange(new[] { id, _pos[id].X, _pos[id].Y, _hp[id], _heading[id], _walking[id] ? 1f : 0f });
        }
        foreach (Zombie z in Roaming) bodies.Add(SaveZombieBody.From(z, battle));
        var active = new List<int>();
        foreach (Zombie z in battle.Zombies)
        {
            if (z.PopulationId < 0) continue;
            active.Add(z.PopulationId);
            bodies.Add(SaveZombieBody.From(z, battle));
        }
        data.Dead = dead.ToArray();
        data.Records = records.ToArray();
        data.Bodies = bodies.ToArray();
        data.Active = active.ToArray();
        return data;
    }

    /// <summary>
    /// Tohumdan yeni üretilmiş (henüz adım atmamış) nüfusa deltayı uygular. Önce ilk katman geçişinin uyandırdıkları
    /// uykuya döner (değerleri üretimle aynıdır), sonra kayıtlar, ölüler ve gövdeler yazılır.
    /// </summary>
    internal void Import(Battle battle, SaveZombies data, Func<int, Soldier?> soldier)
    {
        foreach (Zombie z in Roaming) { _body[z.PopulationId] = null; _tier[z.PopulationId] = ZombieTier.Dormant; }
        Roaming.Clear();
        battle.Zombies.RemoveAll(z =>
        {
            if (z.PopulationId < 0) return false;
            _body[z.PopulationId] = null;
            _tier[z.PopulationId] = ZombieTier.Dormant;
            return true;
        });
        Array.Clear(_touched);
        if (data.LegacyKinds) UseLegacyKinds();

        float[] r = data.Records ?? Array.Empty<float>();
        for (int k = 0; k + 5 < r.Length; k += 6)
        {
            int id = (int)r[k];
            _pos[id] = new Vector2(r[k + 1], r[k + 2]);
            _hp[id] = r[k + 3];
            _heading[id] = r[k + 4];
            _walking[id] = r[k + 5] != 0f;
            _touched[id] = true;
            Rebucket(id);
        }
        int alive = Count;
        foreach (int id in data.Dead ?? Array.Empty<int>())
        {
            _buckets[_bucket[id]].Remove(id);
            _tier[id] = ZombieTier.Dead;
            _touched[id] = true;
            _hp[id] = 0f;
            alive--;
        }
        Alive = alive;

        var active = new Dictionary<int, Zombie>();
        var activeIds = new HashSet<int>(data.Active ?? Array.Empty<int>());
        foreach (var b in data.Bodies ?? Array.Empty<SaveZombieBody>())
        {
            var z = new Zombie(SaveData.V(b.Pos), _kind[b.Id], StatsOf(b.Id), _lean[b.Id]) { PopulationId = b.Id };
            b.ApplyTo(z, soldier);
            _body[b.Id] = z;
            if (activeIds.Contains(b.Id)) { _tier[b.Id] = ZombieTier.Active; active[b.Id] = z; }
            else { _tier[b.Id] = ZombieTier.Roaming; InsertRoaming(z); }
        }
        foreach (int id in data.Active ?? Array.Empty<int>()) battle.Zombies.Add(active[id]);
        ActiveCount = data.ActiveCount;
        _rng.Restore(data.Draws);
    }

    /// <summary>Tam simülasyonda ya da mayınla seyrek katmanda ölen zombi kalıcı olarak silinir.</summary>
    internal void Kill(Zombie z)
    {
        int id = z.PopulationId;
        if (id < 0 || _tier[id] == ZombieTier.Dead) return;
        bool active = _tier[id] == ZombieTier.Active;
        if (!active) Roaming.Remove(z);
        _buckets[_bucket[id]].Remove(id);
        _tier[id] = ZombieTier.Dead;
        _touched[id] = true;
        _body[id] = null;
        _hp[id] = 0f;
        Alive--;
        if (active) ActiveCount = Math.Max(0, ActiveCount - 1);
    }
}
