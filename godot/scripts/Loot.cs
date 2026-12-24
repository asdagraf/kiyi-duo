using System;
using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

public enum CacheKind : byte { Ammo, Medical, Grenade, Fuel, Repair, Fort, Mine, Medkit }

/// <summary>Kalıcı ikmal noktası. Alınınca Taken olur ve bir daha doğmaz.</summary>
public sealed class LootCache
{
    public readonly int Id;
    public readonly Vector2 Position;
    public readonly CacheKind Kind;
    public bool Taken;
    /// <summary>Mermi kutusu birimi: 100 = bir askerin tam yükü. 5’in altında keskin nişancıya bir mermi bile çıkmaz.</summary>
    public const int FullLoad = 100, MinLoad = 5;
    /// <summary>Kişisel eşya kutusunda kalan adet, mermi kutusunda kalan birim; diğer türlerde 0.</summary>
    public int Amount;
    public static int FullAmount(CacheKind kind) => kind == CacheKind.Ammo ? FullLoad : ItemCatalog.From(kind)?.BoxAmount ?? 0;

    public LootCache(int id, Vector2 position, CacheKind kind)
    {
        Id = id;
        Position = position;
        Kind = kind;
        Amount = FullAmount(kind);
    }
}

/// <summary>
/// Redwood County ikmal noktaları (v0.15). Tohumdan, bina türü ve bölgeye göre kapı önlerine yerleşir:
/// mermi polis / askerî / şehir merkezi / banliyö, sağlık hastane / klinik / eczane / şehir merkezi ağırlıklı,
/// el bombası seyrek ve askerî ağırlıklı, yakıt ve tamir kiti (v0.18) istasyon / garaj / sanayi / yol kenarı ağırlıklı,
/// barikat ve mayın (v0.20) askerî / polis / sanayi ağırlıklı, ilk yardım kiti (v0.21) hastane / klinik / eczane
/// ve konut ağırlıklı. Su, engel ve başlangıçtan ulaşılamayan karolar dışlanır.
/// Zamanla yeni ikmal oluşmaz (bkz. DECISIONS ve ROADMAP "kalıcı ikmal seferi").
/// </summary>
public sealed class LootCaches
{
    public const float PickupRadius = 1.75f * T;     // dışarıdaki asker bu mesafede otomatik toplar
    public const int StartClearanceCells = 10;       // başlangıç güvenli alanında ikmal yok
    public const int SpacingCells = 4;               // iki ikmal arasında en az bu kadar karo
    public const float MedicalStock = 100f;          // ambulansın ortak tedavi stoğuna

    public readonly int Seed;
    public readonly List<LootCache> All = new();
    private readonly List<LootCache> _open = new();
    public IReadOnlyList<LootCache> Open => _open;
    public int Remaining => _open.Count;

    private LootCaches(int seed) => Seed = seed;

    public int CountOf(CacheKind kind)
    {
        int n = 0;
        foreach (var c in All) if (c.Kind == kind) n++;
        return n;
    }

    internal void Take(LootCache c)
    {
        c.Taken = true;
        _open.Remove(c);
    }

    // Bina başına (mermi, sağlık, bomba) olasılığı; 1'in üstü iki nokta denemesi demektir.
    private static (float Ammo, float Medical, float Grenade) Odds(House type) => type switch
    {
        House.Police => (0.5f, 0.08f, 0.1f),
        House.Barracks => (1.2f, 0.2f, 0.5f),
        House.Gate or House.Watch => (0.6f, 0.05f, 0.3f),
        House.Hospital => (0.1f, 2.5f, 0f),
        House.Clinic => (0.05f, 1f, 0f),
        House.Pharmacy => (0f, 0.3f, 0f),
        House.Laboratory => (0f, 0.45f, 0f),
        House.Fire => (0.04f, 0.2f, 0f),
        House.Mall => (0.6f, 0.6f, 0.03f),
        House.Market => (0.15f, 0.15f, 0f),
        House.Fuel or House.Diner or House.Motel or House.Office or House.Garage => (0.05f, 0.04f, 0f),
        House.University or House.Terminal or House.Hangar => (0.12f, 0.12f, 0.02f),
        House.Cottage or House.Colonial or House.Villa or House.Apartments => (0.012f, 0.008f, 0f),
        House.Trailer or House.Farmhouse or House.Cabin => (0.01f, 0.005f, 0f),
        House.Ruin or House.Burnt => (0.006f, 0.003f, 0f),
        _ => (0.01f, 0.003f, 0f),
    };

    private static float ZoneBoost(District z, CacheKind kind) => (z, kind) switch
    {
        (District.Downtown, _) => 1.4f,
        (District.Suburb, CacheKind.Ammo) => 1.3f,
        (District.Suburb, _) => 1.1f,
        (District.Military, CacheKind.Medical) => 1f,
        (District.Military, _) => 1.4f,
        (District.Medical, CacheKind.Medical) => 1.4f,
        (District.Farm or District.Forest or District.Prairie, _) => 0.7f,
        _ => 1f,
    };

    public static LootCaches Generate(WorldMap map, int seed, IReadOnlyList<Vector2> clear)
    {
        County w = map.County ?? throw new InvalidOperationException("Loot needs a county map");
        var loot = new LootCaches(seed);
        var rng = new Random(unchecked(seed * 7919 + 0x10A7));
        bool[] reach = Reachable(w, map.WalkableCellOf(clear.Count > 0 ? clear[0] : CellCenter(w.Start)));
        var used = new List<Vector2I>();
        float clearSq = StartClearanceCells * StartClearanceCells;

        foreach (var b in w.Buildings)
        {
            var (ammo, med, nade) = Odds(b.Type);
            Vector2I door = b.Door;
            District zone = w.Has(door.X, door.Y) ? w.Zones[w.Index(door.X, door.Y)] : District.Prairie;
            foreach (var (kind, odds) in new[] { (CacheKind.Ammo, ammo), (CacheKind.Medical, med), (CacheKind.Grenade, nade) })
            {
                float p = odds * ZoneBoost(zone, kind);
                for (; p > 0f; p -= 1f)
                {
                    // Her deneme rastgele sayı tüketir: sonuçtan bağımsız sıra tohumu sabit tutar
                    if (rng.NextDouble() >= Math.Min(p, 1f)) continue;
                    if (!Spot(w, reach, door, b.Lot, used, clear, clearSq, rng, out Vector2I cell)) continue;
                    used.Add(cell);
                    Vector2 jitter = new(((float)rng.NextDouble() - 0.5f) * T * 0.4f, ((float)rng.NextDouble() - 0.5f) * T * 0.4f);
                    loot.All.Add(new LootCache(loot.All.Count, CellCenter(cell) + jitter, kind));
                }
            }
        }
        AddVehicleSupplies(loot, w, seed, reach, used, clear, clearSq);
        AddFortSupplies(loot, w, seed, reach, used, clear, clearSq);
        AddMedkitSupplies(loot, w, seed, reach, used, clear, clearSq);
        loot._open.AddRange(loot.All);
        return loot;
    }

    // v0.18 · Bina başına (yakıt bidonu, tamir kiti) olasılığı: benzin istasyonu, garaj ve sanayi ağırlıklı.
    private static (float Fuel, float Repair) VehicleOdds(House type) => type switch
    {
        House.Fuel => (1.6f, 0.3f),
        House.Garage => (0.4f, 1f),
        House.Mill or House.Depot or House.Tank => (0.15f, 0.13f),
        House.Hangar or House.Terminal or House.Barracks => (0.1f, 0.1f),
        House.Fire => (0.08f, 0.12f),
        House.Barn or House.Farmhouse or House.Carport => (0.08f, 0.04f),
        House.Diner or House.Motel => (0.06f, 0.02f),
        _ => (0f, 0f),
    };
    private const int RoadsideAttempts = 40;         // bölge içi yol kenarı noktaları
    private const float RoadsideFuelShare = 0.6f;

    /// <summary>
    /// Yakıt ve tamir ikmali ayrı bir rastgele akışla, eskilerin ardından eklenir: v0.15–v0.17 noktalarının kimliği ve yeri
    /// değişmez, eski kayıtlardaki toplanmış ikmal geçerli kalır.
    /// </summary>
    private static void AddVehicleSupplies(LootCaches loot, County w, int seed, bool[] reach, List<Vector2I> used, IReadOnlyList<Vector2> clear, float clearSq)
    {
        var rng = new Random(unchecked(seed * 7919 + 0xF0E1));
        void Add(Vector2I cell, CacheKind kind)
        {
            used.Add(cell);
            Vector2 jitter = new(((float)rng.NextDouble() - 0.5f) * T * 0.4f, ((float)rng.NextDouble() - 0.5f) * T * 0.4f);
            loot.All.Add(new LootCache(loot.All.Count, CellCenter(cell) + jitter, kind));
        }
        foreach (var b in w.Buildings)
        {
            var (fuel, repair) = VehicleOdds(b.Type);
            if (fuel <= 0f) continue;
            float boost = w.Has(b.Door.X, b.Door.Y) && w.Zones[w.Index(b.Door.X, b.Door.Y)] == District.Industry ? 1.5f : 1f;
            foreach (var (kind, odds) in new[] { (CacheKind.Fuel, fuel), (CacheKind.Repair, repair) })
                for (float p = odds * boost; p > 0f; p -= 1f)
                    if (rng.NextDouble() < Math.Min(p, 1f) && Spot(w, reach, b.Door, b.Lot, used, clear, clearSq, rng, out Vector2I cell)) Add(cell, kind);
        }
        // Yol kenarı: rastgele yol karosunun yanındaki boş karo
        Rect2I none = new(-1, -1, 0, 0);
        for (int k = 0; k < RoadsideAttempts; k++)
            for (int tries = 0; tries < 400; tries++)
            {
                var road = new Vector2I(rng.Next(w.Size), rng.Next(w.Size));
                if (!County.IsRoad(w.Tiles[w.Index(road.X, road.Y)])) continue;
                if (!Spot(w, reach, road, none, used, clear, clearSq, rng, out Vector2I cell) || County.IsRoad(w.Tiles[w.Index(cell.X, cell.Y)])) continue;
                Add(cell, rng.NextDouble() < RoadsideFuelShare ? CacheKind.Fuel : CacheKind.Repair);
                break;
            }
    }

    // v0.20 · Bina başına (barikat, mayın) olasılığı: askerî, polis ve sanayi ağırlıklı.
    private static (float Fort, float Mine) FortOdds(House type) => type switch
    {
        House.Barracks => (0.35f, 0.5f),
        House.Gate or House.Watch => (0.3f, 0.4f),
        House.Police => (0.15f, 0.12f),
        House.Mill or House.Depot => (0.15f, 0.03f),
        House.Garage => (0.2f, 0f),
        House.Fire => (0.05f, 0f),
        _ => (0f, 0f),
    };

    /// <summary>Tahkimat ikmali de ayrı akışla en sona eklenir: v0.15 ve v0.18 noktalarının kimliği ve yeri değişmez.</summary>
    private static void AddFortSupplies(LootCaches loot, County w, int seed, bool[] reach, List<Vector2I> used, IReadOnlyList<Vector2> clear, float clearSq)
    {
        var rng = new Random(unchecked(seed * 7919 + 0xF047));
        foreach (var b in w.Buildings)
        {
            var (fort, mine) = FortOdds(b.Type);
            foreach (var (kind, odds) in new[] { (CacheKind.Fort, fort), (CacheKind.Mine, mine) })
            {
                if (odds <= 0f || rng.NextDouble() >= odds || !Spot(w, reach, b.Door, b.Lot, used, clear, clearSq, rng, out Vector2I cell)) continue;
                used.Add(cell);
                loot.All.Add(new LootCache(loot.All.Count, CellCenter(cell), kind));
            }
        }
    }

    // v0.21 · Bina başına ilk yardım kiti olasılığı: sağlık binaları ve (sayıca çok oldukları için düşük oranla) konutlar.
    private static float MedkitOdds(House type) => type switch
    {
        House.Hospital => 1f,
        House.Clinic => 0.6f,
        House.Pharmacy => 0.45f,
        House.Laboratory or House.Fire => 0.2f,
        House.Cottage or House.Colonial or House.Villa or House.Apartments => 0.035f,
        House.Trailer or House.Farmhouse or House.Cabin => 0.02f,
        _ => 0f,
    };

    /// <summary>İlk yardım kitleri ayrı akışla en sona eklenir: v0.15–v0.20 noktalarının kimliği ve yeri değişmez.</summary>
    private static void AddMedkitSupplies(LootCaches loot, County w, int seed, bool[] reach, List<Vector2I> used, IReadOnlyList<Vector2> clear, float clearSq)
    {
        var rng = new Random(unchecked(seed * 7919 + 0x3ED1));
        foreach (var b in w.Buildings)
        {
            float odds = MedkitOdds(b.Type);
            if (odds <= 0f || rng.NextDouble() >= odds || !Spot(w, reach, b.Door, b.Lot, used, clear, clearSq, rng, out Vector2I cell)) continue;
            used.Add(cell);
            loot.All.Add(new LootCache(loot.All.Count, CellCenter(cell), CacheKind.Medkit));
        }
    }

    /// <summary>Kapının çevresinde (3 karoya kadar), lot dışında, ulaşılabilir ve diğer ikmallerden uzak bir karo.</summary>
    private static bool Spot(County w, bool[] reach, Vector2I door, Rect2I lot, List<Vector2I> used,
        IReadOnlyList<Vector2> clear, float clearSq, Random rng, out Vector2I cell)
    {
        int start = rng.Next(8);
        for (int r = 1; r <= 3; r++)
        for (int k = 0; k < 8 * r; k++)
        {
            int step = (start * r + k) % (8 * r);
            Vector2I c = door + Ring(r, step);
            if (!w.Has(c.X, c.Y) || lot.HasPoint(c)) continue;
            int i = w.Index(c.X, c.Y);
            if (!reach[i] || w.Blocked[i] || w.Tiles[i] == Land.Water) continue;
            bool near = false;
            foreach (Vector2 p in clear)
            {
                float dx = c.X + 0.5f - p.X / T, dy = c.Y + 0.5f - p.Y / T;
                if (dx * dx + dy * dy < clearSq) { near = true; break; }
            }
            foreach (var u in used)
                if (Math.Abs(u.X - c.X) < SpacingCells && Math.Abs(u.Y - c.Y) < SpacingCells) { near = true; break; }
            if (near) continue;
            cell = c;
            return true;
        }
        cell = default;
        return false;
    }

    /// <summary>r yarıçaplı kare halkanın step'inci karosu (8r karo).</summary>
    private static Vector2I Ring(int r, int step)
    {
        int side = 2 * r;
        int s = step / side, t = step % side;
        return s switch
        {
            0 => new Vector2I(-r + t, -r),
            1 => new Vector2I(r, -r + t),
            2 => new Vector2I(r - t, r),
            _ => new Vector2I(-r, r - t),
        };
    }

    /// <summary>Başlangıçtan 4 yönlü taşma: ulaşılabilir yürünür karolar (A* 8 yönlü olduğu için güvenli alt küme).</summary>
    private static bool[] Reachable(County w, Vector2I from)
    {
        var seen = new bool[w.Size * w.Size];
        if (!w.Has(from.X, from.Y) || w.Blocked[w.Index(from.X, from.Y)]) return seen;
        var queue = new Queue<int>();
        int f = w.Index(from.X, from.Y);
        seen[f] = true;
        queue.Enqueue(f);
        while (queue.Count > 0)
        {
            int i = queue.Dequeue();
            int x = i % w.Size, y = i / w.Size;
            Visit(x + 1, y); Visit(x - 1, y); Visit(x, y + 1); Visit(x, y - 1);
        }
        return seen;

        void Visit(int x, int y)
        {
            if (!w.Has(x, y)) return;
            int j = w.Index(x, y);
            if (seen[j] || w.Blocked[j]) return;
            seen[j] = true;
            queue.Enqueue(j);
        }
    }
}
