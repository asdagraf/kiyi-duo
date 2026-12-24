using System;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>Aktarım denetiminin sonucu; panel uyarısı bundan üretilir.</summary>
public enum TransferCheck : byte { Ok, NoSoldier, Far, WrongAmmo, Empty, Full }

/// <summary>
/// v0.21 açık dünya: yakındaki iki asker arasında eşya aktarımı. Emir kuyruğundan geçer, rastgelelik yoktur. Panel ve emir
/// aynı denetimi kullanır; alıcının çantası ve mermi sınırı hiçbir zaman aşılmaz.
/// </summary>
public sealed partial class Battle
{
    public const float TransferReach = 3f * T;

    /// <summary>Tek aktarımda verilen mermi: tam yükün üçte biri (piyade 30, pompalı 10, keskin nişancı 8).</summary>
    public static int AmmoClip(SoldierRole role) => RoleStats.MaxAmmo(role) / 3;

    public static int GearCount(Soldier s, ItemKind kind) =>
        kind == ItemKind.Ammo ? Math.Max(0, s.Ammo) : s.Items[kind];

    /// <summary>Yaşayan asker (dışarıda veya araçta) ve bulunduğu araç.</summary>
    public Soldier? FindSoldier(int id, out Vehicle? vehicle)
    {
        vehicle = null;
        foreach (var s in Soldiers) if (s.Id == id) return s.Alive ? s : null;
        foreach (var v in Vehicles)
            foreach (var c in v.Crew)
                if (c.Id == id) { vehicle = v; return c.Alive ? c : null; }
        return null;
    }

    /// <summary>İkisi de dışarıda ve en çok 3 karo aralıklı ya da aynı araçta.</summary>
    public bool CanReach(int from, int to) =>
        from != to && FindSoldier(from, out var va) is Soldier a && FindSoldier(to, out var vb) is Soldier b
        && va == vb && (va != null || a.Position.DistanceTo(b.Position) <= TransferReach);

    /// <summary>
    /// Bir tıkta aktarılacak miktar (eşya 1, mermi bir şarjör; verenin elindeki ve alanın boş yeri kadar). Panel henüz
    /// işlenmemiş emirleri de katar: fromDelta verendeki adet farkı, toDelta alıcıdaki doluluk farkı (mermide adet, çantada birim).
    /// </summary>
    public TransferCheck CheckTransfer(int from, int to, ItemKind kind, out int amount, int fromDelta = 0, int toDelta = 0)
    {
        amount = 0;
        if (!OpenWorld || from == to || kind != ItemKind.Ammo && !ItemCatalog.Has(kind)) return TransferCheck.NoSoldier;
        if (FindSoldier(from, out _) is not Soldier a || FindSoldier(to, out _) is not Soldier b) return TransferCheck.NoSoldier;
        if (!CanReach(from, to)) return TransferCheck.Far;
        if (kind == ItemKind.Ammo && (a.Role != b.Role || !a.LimitedAmmo || !b.LimitedAmmo)) return TransferCheck.WrongAmmo;
        int have = GearCount(a, kind) + fromDelta, space = kind == ItemKind.Ammo
            ? RoleStats.MaxAmmo(b.Role) - b.Ammo - toDelta
            : (Inventory.Capacity - b.Items.Used - toDelta) / ItemCatalog.Of(kind).Size;
        if (have <= 0) return TransferCheck.Empty;
        if (space <= 0) return TransferCheck.Full;
        amount = Math.Min(kind == ItemKind.Ammo ? AmmoClip(a.Role) : 1, Math.Min(have, space));
        return TransferCheck.Ok;
    }

    internal bool Transfer(int from, int to, ItemKind kind)
    {
        if (CheckTransfer(from, to, kind, out int n) != TransferCheck.Ok) return false;
        Soldier a = FindSoldier(from, out _)!, b = FindSoldier(to, out _)!;
        if (kind == ItemKind.Ammo) { a.Ammo -= n; b.Ammo += n; }
        else { a.Items[kind] -= n; b.Items[kind] += n; }
        Events.Add(new BattleEvent(BattleEventKind.GearGiven, b.Position, new Vector2(n, 0), (float)kind));
        return true;
    }

    /// <summary>
    /// Mermi kutusu bir askerlik tam yüktür (100 birim). Yakındaki, mermisi eksik en yakın asker kendi türünden, sığdığı kadar
    /// alır; kalan kutuda kalır. Hiçbir sınıfa mermi çıkmayacak artık atılır. Alınan mermiyi döndürür.
    /// </summary>
    private int CollectAmmo(LootCache c)
    {
        Soldier? taker = null;
        float best = LootCaches.PickupRadius * LootCaches.PickupRadius;
        foreach (var s in Soldiers)
        {
            if (!s.Alive || !s.LimitedAmmo || AmmoFrom(c, s) == 0) continue;
            float d = s.Position.DistanceSquaredTo(c.Position);
            if (d < best || (d == best && (taker == null || s.Id < taker.Id))) { best = d; taker = s; }
        }
        if (taker == null) return 0;
        int cap = RoleStats.MaxAmmo(taker.Role), n = AmmoFrom(c, taker);
        taker.Ammo += n;
        c.Amount -= Math.Min(c.Amount, (n * LootCache.FullLoad + cap - 1) / cap);
        if (c.Amount < LootCache.MinLoad) c.Amount = 0;
        return n;
    }

    private static int AmmoFrom(LootCache c, Soldier s)
    {
        int cap = RoleStats.MaxAmmo(s.Role);
        return Math.Max(0, Math.Min(cap - s.Ammo, c.Amount * cap / LootCache.FullLoad));
    }

    /// <summary>
    /// Çantaya sığmayan yük (eski kayıttan dağıtılan stok) silinmez, askerin yanına düşer. Askerde kalanlar tanım sırasıyla
    /// yerleştirilir: önce ilk yardım kiti, sonra bomba, barikat, mayın.
    /// </summary>
    private void SpillOverflow()
    {
        foreach (var s in Living())
        {
            if (s.Items.Used <= Inventory.Capacity) continue;
            int[] load = s.Items.ToArray();
            var bag = new GearBag(s.Position);
            s.Items.Load(null);
            foreach (var d in ItemCatalog.All)
            {
                int keep = Math.Min(load[(int)d.Kind], s.Items.Room(d.Kind));
                s.Items[d.Kind] = keep;
                bag.Items[d.Kind] = load[(int)d.Kind] - keep;
            }
            _bags.Add(bag);
        }
    }
}
