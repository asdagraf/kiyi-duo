using System;
using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// Kişisel çanta: bütün eşyalar ortak <see cref="Capacity"/> birimi paylaşır, tür başına sınır yoktur. Eşyanın kapladığı yer
/// <see cref="ItemCatalog"/> içindedir. Mermi çantada yer kaplamaz.
/// </summary>
public sealed class Inventory
{
    /// <summary>Bir askerin toplam çanta kapasitesi (birim).</summary>
    public const int Capacity = 10;
    public static int Kinds => ItemCatalog.All.Count;
    private readonly int[] _count = new int[Kinds];

    public int this[ItemKind kind]
    {
        get => _count[(int)kind];
        set => _count[(int)kind] = Math.Max(0, value);
    }

    /// <summary>Dolu birim.</summary>
    public int Used
    {
        get
        {
            int n = 0;
            foreach (var d in ItemCatalog.All) n += _count[(int)d.Kind] * d.Size;
            return n;
        }
    }
    public int Free => Math.Max(0, Capacity - Used);
    /// <summary>Bu eşyadan daha kaç tane sığar.</summary>
    public int Room(ItemKind kind) => Free / ItemCatalog.Of(kind).Size;
    public bool Empty => Array.TrueForAll(_count, n => n == 0);

    internal int[] ToArray() => (int[])_count.Clone();
    internal void Load(int[]? counts)
    {
        for (int i = 0; i < Kinds; i++) _count[i] = counts != null && i < counts.Length ? Math.Max(0, counts[i]) : 0;
    }
}

/// <summary>Düşen askerin yerde kalan ekipmanı; yakına gelen askerler boş yerleri kadar alır.</summary>
public sealed class GearBag
{
    public readonly Vector2 Position;
    public readonly Inventory Items = new();
    public GearBag(Vector2 position) => Position = position;
}

/// <summary>
/// v0.21 açık dünya kişisel envanteri. Bomba, barikat, mayın ve ilk yardım kiti askerin üzerindedir; yalnızca emri alan
/// askerlerden düşer. İkmali en yakın, yeri olan asker alır, sığmayan yerde kalır. Ölen askerin eşyası yere düşer.
/// </summary>
public sealed partial class Battle
{
    /// <summary>Açık dünya başlangıcında mangadaki toplam bomba (iki piyadede birer).</summary>
    public const int StartGrenades = 2;
    /// <summary>Başlangıçta asker başına barikat, mayın ve ilk yardım kiti.</summary>
    public const int StartBarricades = 1, StartMines = 1, StartMedkits = 1;

    private readonly List<GearBag> _bags = new();
    public IReadOnlyList<GearBag> Bags => _bags;

    /// <summary>Arenada bomba sınırsızdır (yalnız bekleme süresi).</summary>
    private bool _limitedGrenades;
    /// <summary>Mangadaki toplam bomba; -1 sınırsız (arena).</summary>
    public int GrenadeStock => _limitedGrenades ? TotalOf(ItemKind.Grenade) : -1;

    public void UseLimitedGrenades()
    {
        _limitedGrenades = true;
        Distribute(ItemKind.Grenade, StartGrenades);
    }

    /// <summary>Yaşayan askerler (araçtakiler dahil), kimlik sırasıyla.</summary>
    private List<Soldier> Living()
    {
        var all = new List<Soldier>();
        foreach (var s in Soldiers) if (s.Alive) all.Add(s);
        foreach (var v in Vehicles) foreach (var c in v.Crew) if (c.Alive) all.Add(c);
        all.Sort((a, b) => a.Id.CompareTo(b.Id));
        return all;
    }

    /// <summary>Yaşayan askerlerin (araçtakiler dahil) üzerindeki toplam.</summary>
    public int TotalOf(ItemKind kind)
    {
        int n = 0;
        foreach (var s in Soldiers) if (s.Alive) n += s.Items[kind];
        foreach (var v in Vehicles) foreach (var c in v.Crew) if (c.Alive) n += c.Items[kind];
        return n;
    }

    private void GiveEach(ItemKind kind, int count)
    {
        foreach (var s in Living()) s.Items[kind] = count;
    }

    /// <summary>Toplamı yaşayanlara kimlik sırasıyla birer birer dağıtır. Fazlası <see cref="SpillOverflow"/> ile yere iner.</summary>
    private void Distribute(ItemKind kind, int total)
    {
        var living = Living();
        foreach (var s in living) s.Items[kind] = 0;
        for (int i = 0; i < total && living.Count > 0; i++) living[i % living.Count].Items[kind]++;
    }

    public static ItemKind? ItemOf(CacheKind kind) => ItemCatalog.From(kind)?.Kind;

    /// <summary>
    /// Noktaya 1,75 karo içindeki, çantasında bu eşyaya yeri olan en yakın dışarıdaki asker (eşitlikte küçük kimlik) sığdığı kadar alır.
    /// Alınan miktarı döndürür.
    /// </summary>
    private int Collect(Vector2 at, ItemKind item, int available)
    {
        Soldier? taker = null;
        float best = LootCaches.PickupRadius * LootCaches.PickupRadius;
        foreach (var s in Soldiers)
        {
            if (!s.Alive || s.Items.Room(item) == 0) continue;
            float d = s.Position.DistanceSquaredTo(at);
            if (d < best || (d == best && (taker == null || s.Id < taker.Id))) { best = d; taker = s; }
        }
        if (taker == null) return 0;
        int n = Math.Min(available, taker.Items.Room(item));
        taker.Items[item] += n;
        return n;
    }

    private void UpdateBags()
    {
        for (int i = 0; i < _bags.Count; i++)
        {
            GearBag bag = _bags[i];
            for (int k = 0; k < Inventory.Kinds; k++)
            {
                var item = (ItemKind)k;
                if (bag.Items[item] == 0) continue;
                int n = Collect(bag.Position, item, bag.Items[item]);
                if (n == 0) continue;
                bag.Items[item] -= n;
                Events.Add(new BattleEvent(BattleEventKind.LootPicked, bag.Position, new Vector2(n, 0), (float)ItemCatalog.Of(item).Cache));
            }
            if (bag.Items.Empty) _bags.RemoveAt(i--);
        }
    }

    /// <summary>Bu adımda ölenlerin eşyası öldükleri yere düşer (araçta ölenlerinki aracın yanına).</summary>
    private void DropGear()
    {
        if (!OpenWorld) return;
        foreach (var s in Soldiers) Drop(s);
        foreach (var v in Vehicles) foreach (var c in v.Crew) Drop(c);

        void Drop(Soldier s)
        {
            if (s.Alive || s.Items.Empty) return;
            var bag = new GearBag(s.Position);
            bag.Items.Load(s.Items.ToArray());
            s.Items.Load(null);
            _bags.Add(bag);
            Events.Add(new BattleEvent(BattleEventKind.GearDropped, bag.Position, Vector2.Zero, s.Id));
        }
    }

    // ---------- Kayıt ----------

    private SaveBag[] CaptureBags()
    {
        var bags = new SaveBag[_bags.Count];
        for (int i = 0; i < bags.Length; i++) bags[i] = new SaveBag { Pos = SaveData.V(_bags[i].Position), Items = _bags[i].Items.ToArray() };
        return bags;
    }

    /// <summary>
    /// Şema 5 kişisel envanteri okur. Öncesinde ortak stok yaşayan askerlere kimlik sırasıyla birer birer dağıtılır;
    /// o sürümde olmayan eşya (şema 4 öncesi tahkimat, şema 5 öncesi ilk yardım kiti) başlangıç miktarıyla verilir.
    /// </summary>
    private void RestoreInventories(SaveData data, Dictionary<int, Soldier> byId)
    {
        _limitedGrenades = true;
        _bags.Clear();
        if (data.SchemaVersion >= 5)
        {
            foreach (var d in data.Soldiers) byId[d.Id].Items.Load(d.Items);
            foreach (var d in data.Bags)
            {
                var bag = new GearBag(SaveData.V(d.Pos));
                bag.Items.Load(d.Items);
                _bags.Add(bag);
            }
            foreach (var d in data.LootLeft) Loot!.All[d.Id].Amount = d.Amount;
            SpillOverflow();
            return;
        }
        GiveEach(ItemKind.Medkit, StartMedkits);
        Distribute(ItemKind.Grenade, data.Squad.GrenadeStock);
        if (data.SchemaVersion >= 4 && data.Forts != null)
        {
            Distribute(ItemKind.Barricade, data.Forts.BarricadeStock);
            Distribute(ItemKind.Mine, data.Forts.MineStock);
        }
        else UseFortifications();
        SpillOverflow();
    }
}
