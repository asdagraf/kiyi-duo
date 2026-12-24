using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>v0.21: kişisel envanter, düşen ekipman, ilk yardım kiti, ambulans tedavisi, kayıt uyumu ve arena.</summary>
public partial class WorldTests
{
    private static readonly ItemKind[] Items = { ItemKind.Medkit, ItemKind.Grenade, ItemKind.Barricade, ItemKind.Mine };

    /// <summary>Boş alanda, ateş etmeyen, elle doldurulmuş manga. Araçlar kenarda.</summary>
    private static (Battle B, Func<float, float, Vector2> At) Yard(WorldMap map, County w)
    {
        Vector2I mid = OpenYard(map, w, 12, 8);
        var b = new Battle(map, mid, mid + new Vector2I(-11, -7), w.Seed);
        b.UseLimitedGrenades();
        b.UseFortifications();
        b.UseMedkits();
        Vector2 At(float x, float y) => CellCenter(mid) + new Vector2(x, y) * T;
        foreach (var s in b.Soldiers) { Place(s, At(3 * s.Id - 4, 0)); s.FireCooldown = 1e6f; }
        return (b, At);
    }

    private static void PersonalGear(County w)
    {
        var map = new WorldMap(w);
        // Başlangıç: herkese 1 kit, 1 barikat, 1 mayın; bombalar iki piyadede
        {
            var (b, _) = Yard(map, w);
            Check(b.Soldiers.All(s => s.Items[ItemKind.Medkit] == 1 && s.Items[ItemKind.Barricade] == 1 && s.Items[ItemKind.Mine] == 1)
                  && b.Soldiers.Select(s => s.Items[ItemKind.Grenade]).SequenceEqual(new[] { 1, 1, 0, 0 }), "start gear");
        }

        // Toplama: yalnızca en yakın, yeri olan asker; dolu asker kutuyu harcamaz, sığmayan kısım kutuda kalır
        var clear = new[] { CellCenter(w.Start), CellCenter(w.Start + new Vector2I(2, 0)) };
        foreach (var kind in new[] { CacheKind.Medkit, CacheKind.Grenade, CacheKind.Fort, CacheKind.Mine })
        {
            var (b, _) = Yard(map, w);
            var loot = LootCaches.Generate(map, w.Seed, clear);
            b.AttachLoot(loot);
            ItemKind item = Battle.ItemOf(kind)!.Value;
            int cap = Inventory.Capacity / ItemCatalog.Of(item).Size;   // yalnızca bu eşyayla dolu çanta
            Soldier s0 = b.Soldiers[0], s1 = b.Soldiers[1];
            var c = loot.Open.First(x => x.Kind == kind);
            int full = c.Amount;
            foreach (var s in b.Soldiers) s.Items.Load(null);
            s0.Items[item] = cap;
            Place(s0, c.Position);
            for (int t = 0; t < 5; t++) b.Step();
            Check(!c.Taken && c.Amount == full && s0.Items[item] == cap && b.TotalOf(item) == cap, $"{kind}: full soldier used a cache");
            // Dolu asker daha yakın: yeri olan ikinci asker alır, diğerleri değişmez
            Place(s1, c.Position + new Vector2(T, 0));
            b.Step();
            Check(c.Taken && s1.Items[item] == full && s0.Items[item] == cap && b.Soldiers.Skip(2).All(s => s.Items[item] == 0)
                  && b.Events.Count(e => e.Kind == BattleEventKind.LootPicked && (int)e.Direction.X == full) == 1, $"{kind}: collector only");
            if (full < 2) continue;
            // Tek boş yer: biri alınır, biri kutuda kalır; sonra başkası bitirir
            var half = loot.Open.First(x => x.Kind == kind);
            Place(s1, clear[0]);
            s0.Items[item] = cap - 1;
            Place(s0, half.Position);
            for (int t = 0; t < 5; t++) b.Step();
            Check(!half.Taken && half.Amount == full - 1 && s0.Items[item] == cap, $"{kind}: partial cache");
            Place(b.Soldiers[2], half.Position);
            b.Step();
            Check(half.Taken && b.Soldiers[2].Items[item] == full - 1, $"{kind}: rest of the cache");
        }

        // Ortak kapasite: tek türden çok sayıda; karışık yükte kalan birim eşyanın boyutuna göre denetlenir
        {
            var (b, _) = Yard(map, w);
            var loot = LootCaches.Generate(map, w.Seed, clear);
            b.AttachLoot(loot);
            var s = b.Soldiers[0];
            Check(Inventory.Capacity == 10 && s.Items.Used == 6 && ItemCatalog.All.Select(d => d.Size).SequenceEqual(new[] { 1, 1, 2, 2 }), "bag sizes");
            LootCache Visit(CacheKind kind) { var c = loot.Open.First(x => x.Kind == kind && x.Amount == LootCache.FullAmount(kind)); Place(s, c.Position); b.Step(); b.Step(); return c; }
            s.Items.Load(null);
            for (int i = 0; i < 5; i++) Check(Visit(CacheKind.Medkit).Taken, "kit pickup");
            Check(s.Items[ItemKind.Medkit] == 5 && s.Items.Free == 5, "five kits");
            s.Items.Load(null);
            for (int i = 0; i < 3; i++) Check(Visit(CacheKind.Grenade).Taken, "grenade pickup");
            Check(s.Items[ItemKind.Grenade] == 6 && s.Items.Used == 6 && s.Items.Room(ItemKind.Mine) == 2, "six grenades");
            Check(Visit(CacheKind.Mine).Taken && s.Items.Free == 0, "mines fill the bag");
            Check(new[] { CacheKind.Mine, CacheKind.Medkit, CacheKind.Grenade, CacheKind.Fort }.All(k => Visit(k) is { Taken: false } c && c.Amount == LootCache.FullAmount(k)) && s.Items.Used == 10, "full bag took a box");
            // 1 birim boş: 2 birimlik eşya sığmaz, 1 birimlik sığar. Mermi çantadan yer almaz
            s.Items[ItemKind.Grenade] = 5;
            Check(!Visit(CacheKind.Fort).Taken && s.Items.Used == 9, "two units into one");
            Check(Visit(CacheKind.Medkit).Taken && s.Items.Used == 10, "one unit into one");
            s.Ammo = 0;
            Check(Visit(CacheKind.Ammo).Taken && s.Ammo == 90 && s.Items.Used == 10, "ammo used bag space");
        }

        // Harcama: yalnızca emri alan asker. Diğeri daha yakın ve dolu olsa da kullanılmaz
        {
            var (b, At) = Yard(map, w);
            Soldier s0 = b.Soldiers[0], s1 = b.Soldiers[1], s2 = b.Soldiers[2];
            b.Queue(BattleOrder.Throw(new[] { s0.Id }, s1.Position + new Vector2(2 * T, -3 * T)));
            b.Step();
            Check(s0.Items[ItemKind.Grenade] == 0 && s1.Items[ItemKind.Grenade] == 1 && b.Grenades.Count == 1 && b.Grenades[0].From == s0.Position, "selected thrower");
            for (int t = 0; t < 60 * (int)Battle.GrenadeCooldown + 5; t++) b.Step();
            b.Queue(BattleOrder.Throw(new[] { s0.Id, s2.Id }, s0.Position + new Vector2(0, -4 * T)));
            b.Step();
            Check(b.Grenades.Count == 0 && b.GrenadeCooldownLeft == 0f && s1.Items[ItemKind.Grenade] == 1, "threw another soldier's grenade");
            foreach (var kind in new[] { FortKind.Barricade, FortKind.Mine })
            {
                ItemKind item = Battle.ItemOf(kind);
                Vector2 near1 = At(kind == FortKind.Barricade ? -2 : -1, 2);   // s0 (-4) ve s1 (-1) erişir, s1 daha yakın
                Vector2 spot = CellCenter(WorldToCell(near1));
                b.Queue(BattleOrder.Fortify(kind, new[] { s1.Id }, spot));
                b.Step();
                Check(s1.Items[item] == 0 && s0.Items[item] == 1 && s2.Items[item] == 1, $"{kind} from the builder");
                Vector2 next = spot + new Vector2(0, T);
                Place(s0, spot + new Vector2(-2 * T, T));
                Check(b.CheckFort(kind, new[] { s1.Id }, next, out _, out _) == FortCheck.NoStock
                      && b.CheckFort(kind, new[] { s0.Id, s1.Id }, next, out _, out var who) == FortCheck.Ok && who == s0
                      && b.CheckFort(kind, new[] { s0.Id, s1.Id }, next, out _, out _, new[] { s0.Id }) == FortCheck.NoStock
                      && b.CheckFort(kind, Array.Empty<int>(), next, out _, out _) == FortCheck.NoBuilder, $"{kind} carrier check");
            }
        }

        // Ölüm: ekipman düştüğü yerde kalır, yakına gelen alır, sığmayan çantada kalır
        {
            var (b, At) = Yard(map, w);
            Soldier dead = b.Soldiers[0], heir = b.Soldiers[1], third = b.Soldiers[2];
            int[] load = { 2, 3, 1, 1 };   // 9 birim; mirasçıda 4, üçüncüde 5 birim boş
            foreach (var k in Items) { dead.Items[k] = load[(int)k]; heir.Items[k] = 1; }
            Vector2 fell = dead.Position;
            Place(heir, At(4, 4));
            dead.Hp = 0f;
            b.Step();
            Check(!b.Soldiers.Contains(dead) && b.Bags.Count == 1 && b.Bags[0].Position == fell && Items.All(k => b.Bags[0].Items[k] == load[(int)k])
                  && b.Events.Any(e => e.Kind == BattleEventKind.GearDropped), "gear dropped");
            for (int t = 0; t < 120; t++) b.Step();
            Check(b.Bags.Count == 1 && Items.All(k => heir.Items[k] == 1), "gear moved by itself");
            Place(heir, fell + new Vector2(T, 0));
            b.Step();
            Check(heir.Items.ToArray().SequenceEqual(new[] { 3, 3, 1, 1 }) && heir.Items.Free == 0
                  && b.Bags.Count == 1 && b.Bags[0].Items.ToArray().SequenceEqual(new[] { 0, 1, 1, 1 }), "heir takes what fits");
            Place(third, fell);
            b.Step();
            Check(b.Bags.Count == 0 && third.Items.ToArray().SequenceEqual(new[] { 1, 1, 2, 2 }) && third.Items.Free == 0, "bag emptied");
            // Boş askerden çanta düşmez; araçta ölenin çantası aracın yanında alınabilir
            foreach (var k in Items) { third.Items[k] = 0; heir.Items[k] = 0; }
            third.Hp = 0f;
            b.Step();
            Check(b.Bags.Count == 0, "empty bag");
            var last = b.Soldiers.First(s => s.Id == 3);
            Check(b.Embark(last, b.Heal), "embark");
            last.Hp = 0f;
            b.Step();
            Check(b.Bags.Count == 1 && b.Bags[0].Position == b.Heal.Position && b.Heal.Crew.Count == 0, "gear from a vehicle");
            Place(heir, b.Heal.Position + new Vector2(b.Heal.Body + 5f, 0));
            b.Step();
            Check(b.Bags.Count == 0 && heir.Items[ItemKind.Medkit] == 1, "gear beside a vehicle");
        }
        // Tohumdan ilk yardım noktaları: en sonda, eskiler yerinde, sağlık ve konut kapılarında
        {
            var loot = LootCaches.Generate(map, w.Seed, clear);
            int kits = loot.CountOf(CacheKind.Medkit), old = loot.All.Count - kits;
            bool At(LootCache c, Func<House, bool> type) => w.Buildings.Any(b => type(b.Type) && (WorldToCell(c.Position) - b.Door).Abs() is var d && d.X <= 3 && d.Y <= 3);
            var added = loot.All.Skip(old).ToList();
            int care = added.Count(c => At(c, h => h is House.Hospital or House.Clinic or House.Pharmacy or House.Laboratory or House.Fire));
            int home = added.Count(c => At(c, h => h is House.Cottage or House.Colonial or House.Villa or House.Apartments or House.Trailer or House.Farmhouse or House.Cabin));
            GD.Print($"medkit supplies={kits} care={care} home={home} total={loot.All.Count}");
            Check(kits is >= 30 and <= 160 && added.All(c => c.Kind == CacheKind.Medkit) && care > 5 && home > 5 && (w.Seed != 42 || old == 719), "medkit supplies");
            var again = LootCaches.Generate(map, w.Seed, clear);
            Check(again.All.Select(c => (c.Id, c.Position, c.Kind)).SequenceEqual(loot.All.Select(c => (c.Id, c.Position, c.Kind))), "medkit seed replay");
        }
        // Arena: sınırsız bomba, boş envanter, çanta yok
        var arena = new Battle(new WorldMap(), new(11, 12), new(12, 14), 42);
        arena.Queue(BattleOrder.Medkit(new[] { 0, 1, 2, 3 }));
        arena.Soldiers[0].Items[ItemKind.Medkit] = 1;
        arena.Soldiers[0].Hp = 50f;
        arena.Soldiers[1].Items[ItemKind.Mine] = 1;
        arena.Soldiers[1].Hp = 0f;
        arena.Step();
        Check(arena.GrenadeStock == -1 && arena.Bags.Count == 0 && arena.Soldiers[0].Hp == 50f && arena.Soldiers[0].Items[ItemKind.Medkit] == 1, "arena gear");
        GD.Print("PASS personal gear: start, collector, capacity, partial caches, spending, drop and recovery, supplies, arena");
    }

    private static void GearTransfer(County w)
    {
        var map = new WorldMap(w);
        ItemKind[] all = [.. Items, ItemKind.Ammo];
        void Set(Soldier s, ItemKind k, int n) { if (k == ItemKind.Ammo) s.Ammo = n; else s.Items[k] = n; }

        // Yakın aktarım, dolu alıcı, boş veren, uyumsuz mermi, menzil sınırı
        {
            var (b, At) = Yard(map, w);
            b.UseLimitedAmmo();
            Soldier a = b.Soldiers[0], c = b.Soldiers[1], pump = b.Soldiers[2];
            Place(c, a.Position + new Vector2(3 * T, 0));
            Place(pump, a.Position + new Vector2(0, T));
            foreach (var k in all)
            {
                a.Items.Load(null);
                c.Items.Load(null);
                int cap = k == ItemKind.Ammo ? 90 : Inventory.Capacity / ItemCatalog.Of(k).Size, one = k == ItemKind.Ammo ? 30 : 1;
                Set(a, k, cap);
                Set(c, k, 0);
                b.Queue(BattleOrder.Give(a.Id, c.Id, k));
                b.Step();
                Check(Battle.GearCount(a, k) == cap - one && Battle.GearCount(c, k) == one
                      && b.Events.Count(e => e.Kind == BattleEventKind.GearGiven && (int)e.Strength == (int)k && (int)e.Direction.X == one) == 1, $"{k} transfer");
                // Tek boş yer: yalnızca sığan kadar; dolu alıcıya hiç
                Set(a, k, cap);
                Set(c, k, cap - 1);
                for (int i = 0; i < 3; i++) b.Queue(BattleOrder.Give(a.Id, c.Id, k));
                b.Step();
                Check(Battle.GearCount(a, k) == cap - 1 && Battle.GearCount(c, k) == cap && b.CheckTransfer(a.Id, c.Id, k, out int none) == TransferCheck.Full && none == 0, $"{k} full receiver");
                Set(a, k, 0);
                Set(c, k, 0);
                b.Queue(BattleOrder.Give(a.Id, c.Id, k));
                b.Step();
                Check(Battle.GearCount(c, k) == 0 && b.CheckTransfer(a.Id, c.Id, k, out _) == TransferCheck.Empty, $"{k} empty giver");
                // Menzil dışı
                Set(a, k, cap);
                Vector2 close = c.Position;
                Place(c, a.Position + new Vector2(3.1f * T, 0));
                b.Queue(BattleOrder.Give(a.Id, c.Id, k));
                b.Step();
                Check(Battle.GearCount(a, k) == cap && Battle.GearCount(c, k) == 0 && b.CheckTransfer(a.Id, c.Id, k, out _) == TransferCheck.Far, $"{k} far transfer");
                Place(c, close);
            }
            // Karışık çanta: 1 birim boşken mayın sığmaz, bomba sığar; dolunca mermi yine aktarılır
            a.Items.Load(new[] { 0, 2, 0, 2 });
            c.Items.Load(new[] { 3, 2, 1, 1 });
            a.Ammo = 90; c.Ammo = 0;
            foreach (var k in new[] { ItemKind.Mine, ItemKind.Grenade, ItemKind.Grenade, ItemKind.Ammo }) b.Queue(BattleOrder.Give(a.Id, c.Id, k));
            b.Step();
            Check(a.Items.ToArray().SequenceEqual(new[] { 0, 1, 0, 2 }) && c.Items.ToArray().SequenceEqual(new[] { 3, 3, 1, 1 }) && c.Items.Used == 10 && c.Ammo == 30
                  && b.CheckTransfer(a.Id, c.Id, ItemKind.Grenade, out _) == TransferCheck.Full, "shared bag transfer");
            // Son mermiler: şarjörden azı da verilir; farklı silaha mermi verilmez
            a.Ammo = 7; c.Ammo = 0; pump.Ammo = 0;
            b.Queue(BattleOrder.Give(a.Id, pump.Id, ItemKind.Ammo));
            b.Queue(BattleOrder.Give(a.Id, c.Id, ItemKind.Ammo));
            b.Queue(BattleOrder.Give(a.Id, a.Id, ItemKind.Mine));
            b.Queue(new BattleOrder(OrderKind.GiveItem, default, new[] { a.Id, c.Id }, null, 9));
            b.Step();
            Check(a.Ammo == 0 && c.Ammo == 7 && pump.Ammo == 0 && b.CheckTransfer(a.Id, pump.Id, ItemKind.Ammo, out _) == TransferCheck.WrongAmmo, "ammo compatibility");
            // Ölü asker veremez ve alamaz
            c.Items.Load(null);
            c.Hp = 0f;
            b.Queue(BattleOrder.Give(a.Id, c.Id, ItemKind.Mine));
            b.Step();
            int mines = a.Items[ItemKind.Mine];
            b.Queue(BattleOrder.Give(a.Id, c.Id, ItemKind.Mine));
            b.Step();
            Check(b.CheckTransfer(a.Id, c.Id, ItemKind.Mine, out _) == TransferCheck.NoSoldier && a.Items[ItemKind.Mine] == mines, "transfer to the dead");
        }
        // Kişisel sahiplik: mermisi biten asker yanındakinin mermisiyle ateş edemez, aktarımdan sonra eder
        {
            var (b, At) = Yard(map, w);
            b.UseLimitedAmmo();
            Soldier a = b.Soldiers[0], c = b.Soldiers[1];
            Place(c, a.Position + new Vector2(T, 0));
            a.FireCooldown = 0f;
            a.Ammo = 0;
            AddZombie(b, a.Position + new Vector2(-3 * T, 0), 0f, 0);
            for (int t = 0; t < 30; t++) b.Step();
            Check(a.Ammo == 0 && c.Ammo == 90 && !b.Events.Any(e => e.Kind == BattleEventKind.LootPicked), "fired with another soldier's ammo");
            b.Queue(BattleOrder.Give(c.Id, a.Id, ItemKind.Ammo));
            for (int t = 0; t < 30; t++) b.Step();
            Check(c.Ammo == 60 && a.Ammo is > 0 and < 30, $"ammo after transfer {a.Ammo}/{c.Ammo}");
        }
        // Mermi kutusu: tek kişi, sınır aşılmaz, kalan sonraki askere kalır (sınıfına göre)
        {
            var (b, _) = Yard(map, w);
            b.UseLimitedAmmo();
            var loot = LootCaches.Generate(map, w.Seed, new[] { CellCenter(w.Start) });
            b.AttachLoot(loot);
            var box = loot.Open.First(x => x.Kind == CacheKind.Ammo);
            Soldier a = b.Soldiers[0], pump = b.Soldiers[2];
            a.Ammo = 45; pump.Ammo = 0;
            Place(a, box.Position);
            b.Step();
            Check(!box.Taken && box.Amount == 50 && a.Ammo == 90 && pump.Ammo == 0, "half ammo box");
            for (int t = 0; t < 10; t++) b.Step();
            Check(box.Amount == 50 && a.Ammo == 90, "full soldier drained the ammo box");
            Place(pump, box.Position);
            b.Step();
            Check(box.Taken && pump.Ammo == 16, $"ammo box rest {pump.Ammo}");
        }
        // Aynı araç: mesafesiz; araç içi ile dışı ve farklı araçlar arasında yok
        {
            var (b, At) = Yard(map, w);
            Soldier a = b.Soldiers[0], c = b.Soldiers[1], d = b.Soldiers[2];
            foreach (var s in b.Soldiers) s.Items[ItemKind.Mine] = 1;
            Check(b.Embark(a, b.Heal) && b.Embark(c, b.Heal), "crew");
            Place(d, b.Heal.Position + new Vector2(b.Heal.Body + 5f, 0));
            b.Queue(BattleOrder.Give(a.Id, c.Id, ItemKind.Mine));
            b.Queue(BattleOrder.Give(d.Id, c.Id, ItemKind.Mine));
            b.Step();
            Check(a.Items[ItemKind.Mine] == 0 && c.Items[ItemKind.Mine] == 2 && d.Items[ItemKind.Mine] == 1 && b.CheckTransfer(d.Id, a.Id, ItemKind.Mine, out _) == TransferCheck.Far, "same vehicle only");
            var jeep = b.AddJeep(WorldToCell(b.Heal.Position) + new Vector2I(3, 3));
            Check(b.Embark(d, jeep) && !b.CanReach(d.Id, a.Id), "different vehicles");
        }
        // Kayıt: bekleyen aktarımlar ve yarım mermi kutusu; iki koşu birebir aynı
        {
            var a = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
            var box = a.Loot!.Open.First(x => x.Kind == CacheKind.Ammo);
            Vector2 home = a.Soldiers[0].Position;
            a.Soldiers[0].Ammo = 60;
            Place(a.Soldiers[0], box.Position);
            a.Step();
            Place(a.Soldiers[0], home);
            a.Soldiers[1].Ammo = 20;
            a.Queue(BattleOrder.Give(0, 1, ItemKind.Ammo));
            a.Queue(BattleOrder.Give(0, 1, ItemKind.Mine));
            string json = a.SaveJson();
            var b = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
            b.Restore(Battle.ParseSave(json));
            Check(b.SaveJson() == json && b.Commands.Count == 2 && b.Loot!.All[box.Id].Amount == box.Amount && box.Amount is > 0 and < 100, "transfer round trip");
            for (int t = 0; t < 300; t++) { a.Step(); b.Step(); Check(a.Events.SequenceEqual(b.Events), "transfer events diverged"); }
            Check(a.SaveJson() == b.SaveJson() && b.SoldierById(0)!.Items[ItemKind.Mine] == 0 && b.SoldierById(1)!.Items[ItemKind.Mine] == 2
                  && b.SoldierById(1)!.Ammo is > 20 and <= 50, "transfer after load");
        }
        // Arena
        var arena = new Battle(new WorldMap(), new(11, 12), new(12, 14), 42);
        arena.Soldiers[0].Items[ItemKind.Mine] = 1;
        arena.Queue(BattleOrder.Give(0, 1, ItemKind.Mine));
        arena.Queue(BattleOrder.Give(0, 1, ItemKind.Ammo));
        arena.Step();
        Check(arena.Soldiers[0].Items[ItemKind.Mine] == 1 && arena.Soldiers.All(s => s.Ammo == -1), "arena transfer");
        GD.Print("PASS gear transfer: five kinds, 3 tiles, same vehicle, capacity, ammo type and ownership, save, arena");
    }

    private static void FieldMedicine(County w)
    {
        var map = new WorldMap(w);
        void Run(Battle b, int ticks) { for (int t = 0; t < ticks; t++) b.Step(); }

        // Kendini iyileştirme: 2 sn'de 50 can, bir kit; bekleme bitmeden ikinci kit kullanılmaz
        {
            var (b, At) = Yard(map, w);
            var s = b.Soldiers[0];
            s.Items[ItemKind.Medkit] = 2;
            s.Hp = 20f;
            b.Queue(BattleOrder.Medkit(new[] { s.Id }));
            b.Queue(BattleOrder.Medkit(new[] { s.Id }));
            Run(b, 60);
            Check(s.Items[ItemKind.Medkit] == 1 && Math.Abs(s.Hp - 45f) < 0.1f && s.HealGlow > 0f, $"medkit halfway {s.Hp}");
            Run(b, 70);
            Check(Math.Abs(s.Hp - 70f) < 0.1f && s.TreatLeft == 0f, $"medkit total {s.Hp}");
            b.Queue(BattleOrder.Medkit(new[] { s.Id }));
            b.Step();
            Check(s.Items[ItemKind.Medkit] == 1, "medkit cooldown");
            Run(b, Battle.MedkitCooldownTicks - 130);
            b.Queue(BattleOrder.Medkit(new[] { s.Id }));
            Run(b, 200);
            Check(s.Items[ItemKind.Medkit] == 0 && s.Hp == s.MaxHp && s.TreatLeft == 0f, $"second medkit {s.Hp}");
        }
        // Tam canlıyken harcanmaz; tam canlı asker yanındaki en yaralıyı iyileştirir; uzaktaki ve kiti olmayan seçilmez
        {
            var (b, At) = Yard(map, w);
            var (medic, a, c, far) = (b.Soldiers[0], b.Soldiers[1], b.Soldiers[2], b.Soldiers[3]);
            var plan = new List<(Soldier, Soldier)>();
            b.Queue(BattleOrder.Medkit(new[] { 0, 1, 2, 3 }));
            Run(b, 5);
            Check(b.Soldiers.All(s => s.Items[ItemKind.Medkit] == 1 && s.Hp == 100f) && b.PlanMedkits(new[] { 0 }, plan) == MedkitCheck.NoPatient, "medkit wasted at full health");
            Place(a, medic.Position + new Vector2(T, 0));
            Place(c, medic.Position + new Vector2(0, T));
            a.Hp = 60f; c.Hp = 30f; far.Hp = 5f;
            Place(far, medic.Position + new Vector2(0, -2 * T));
            Check(b.PlanMedkits(Array.Empty<int>(), plan) == MedkitCheck.NoMedic, "medkit without a soldier");
            b.Queue(BattleOrder.Medkit(new[] { medic.Id }));
            Run(b, 130);
            Check(medic.Items[ItemKind.Medkit] == 0 && Math.Abs(c.Hp - 80f) < 0.1f && a.Hp == 60f && far.Hp == 5f && c.Items[ItemKind.Medkit] == 1, "treat the worst neighbour");
            Check(b.PlanMedkits(new[] { medic.Id }, plan) == MedkitCheck.NoKit, "no kit left");
            // Çoklu seçim: yaralı kendini iyileştirir, aynı kişiye iki kit gitmez
            Run(b, 400);
            medic.Items[ItemKind.Medkit] = 1; c.Hp = 100f; a.Hp = 40f; a.Items[ItemKind.Medkit] = 0;
            b.Queue(BattleOrder.Medkit(new[] { 0, 1, 2 }));
            Run(b, 130);
            Check(Math.Abs(a.Hp - 90f) < 0.1f && medic.Items[ItemKind.Medkit] == 0 && c.Items[ItemKind.Medkit] == 1, "one kit per patient");
        }
        // Ölü dirilmez
        {
            var (b, _) = Yard(map, w);
            var s = b.Soldiers[0];
            s.Hp = 10f;
            b.Queue(BattleOrder.Medkit(new[] { s.Id }));
            b.Step();
            s.Hp = 0f;
            Run(b, 5);
            Check(!s.Alive && !b.Soldiers.Contains(s), "treatment revived the dead");
        }

        // Ambulans: tek yaralı bile içeride iyileşir (15/sn, stoktan), dışarıda daha yavaş (8/sn)
        float Rate(int crew, bool inside, float stock, float hull, bool drive, out Battle game, out Soldier hurt)
        {
            var (b, At) = Yard(map, w);
            game = b;
            Place(b.Heal, At(0, 4));
            b.Heal.Stock = stock;
            b.Heal.Hp = hull;
            hurt = b.Soldiers[0];
            var all = b.Soldiers.ToArray();
            for (int i = 0; i < crew; i++) Check(b.Embark(all[inside ? i : i + 1], b.Heal), "crew");
            if (!inside) Place(hurt, b.Heal.Position + new Vector2(b.Heal.Body + 10f, 0));
            hurt.Hp = 20f;
            if (drive) { b.Queue(BattleOrder.DriveVehicles(new[] { 0 }, At(8, 4))); Run(b, 20); }
            float hp = hurt.Hp;
            Run(b, 60);
            return hurt.Hp - hp;
        }
        void Near(float value, float want, string what) => Check(Math.Abs(value - want) < 0.1f, $"{what}: {value} HP/s, want {want}");
        Near(Rate(1, true, 250f, 400f, false, out var g1, out _), 15f, "alone inside");
        Check(g1.Heal.CrewHealing && Math.Abs(g1.Heal.Stock - 235f) < 0.1f, "inside healing uses stock");
        Near(Rate(2, true, 250f, 400f, false, out _, out _), 25f, "attended inside");
        Near(Rate(1, true, 250f, 400f, true, out var g2, out _), 15f, "alone while driving");
        Check(g2.Heal.Moving, "ambulance did not move");
        Near(Rate(1, true, 0f, 400f, false, out _, out _), 2f, "inside without stock");
        Near(Rate(2, true, 250f, 0f, false, out var g3, out _), 0f, "broken ambulance");
        Check(!g3.Heal.CrewHealing && g3.Heal.Stock == 250f, "broken ambulance used stock");
        Near(Rate(0, false, 250f, 400f, false, out var g4, out _), 8f, "beside");
        Check(g4.Heal.Active && !g4.Heal.CrewHealing, "outside flag");
        Near(Rate(0, false, 0f, 400f, false, out _, out _), 0f, "beside without stock");
        Near(Rate(0, false, 250f, 0f, false, out _, out _), 0f, "beside a broken ambulance");
        // Üç yaralı birlikte iyileşir, tam canda durur; Jeep iyileştirmez
        {
            var (b, _) = Yard(map, w);
            var crew = b.Soldiers.Take(3).ToArray();
            foreach (var s in crew) { b.Embark(s, b.Heal); s.Hp = 70f; }
            crew[1].Hp = 40f;
            Run(b, 60);
            Check(crew[0].Hp > 80f && crew[1].Hp > 60f && crew[2].Hp > 80f && b.Heal.Patient == crew[1], "whole crew heals");
            Run(b, 300);
            float stock = b.Heal.Stock;
            Run(b, 60);
            Check(crew.All(s => s.Hp == s.MaxHp) && b.Heal.Stock == stock && Math.Abs(250f - stock - 120f) < 0.5f && !b.Heal.CrewHealing, $"healing stops at full, stock {stock}");
            var jeep = b.AddJeep(WorldToCell(b.Soldiers[0].Position) + new Vector2I(3, 3));
            var rider = b.Soldiers[0];
            b.Embark(rider, jeep);
            rider.Hp = 50f;
            Run(b, 60);
            Check(rider.Hp == 50f, "jeep healed");
        }
        GD.Print("PASS field medicine: self, neighbour, cooldown, no waste, ambulance inside 15/25, no stock 2, beside 8, broken 0");
    }

    private static void GearSave(County w)
    {
        // Süren tedavi, bekleyen kit ve bomba emirleri, yarım kutu, yerdeki çanta, ambulanstaki yaralı
        var a = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
        Check(a.Soldiers.Select(s => string.Join("", s.Items.ToArray())).SequenceEqual(new[] { "1111", "1111", "1011", "1011" }), "open world gear");
        var s = a.Soldiers.ToArray();
        var box = a.Loot!.Open.First(c => c.Kind == CacheKind.Grenade);
        s[0].Items[ItemKind.Grenade] = 4;   // 9/10: iki bombadan biri sığar
        Place(s[0], box.Position);
        a.Step();
        Check(!box.Taken && box.Amount == 1, "half box");
        Vector2 post = CellCenter(w.Start);
        for (int i = 0; i < 4; i++) Place(s[i], post + s[i].SlotOffset + new Vector2(-2 * T, 0));
        s[3].Hp = 0f;
        Place(s[3], post + new Vector2(-6 * T, 0));
        a.Step();
        Check(a.Bags.Count == 1, "bag before save");
        a.Embark(s[2], a.Heal);
        s[2].Hp = 30f; s[0].Hp = 40f; s[1].Hp = 25f;
        a.Queue(BattleOrder.Medkit(new[] { 0 }));
        for (int t = 0; t < 30; t++) a.Step();
        a.Queue(BattleOrder.Medkit(new[] { 0, 1 }));
        a.Queue(BattleOrder.Throw(new[] { 1 }, post + new Vector2(-9 * T, 0)));
        Check(s[0].TreatLeft > 0f && a.Heal.CrewHealing, "treatment running at save");
        string json = a.SaveJson();
        var data = Battle.ParseSave(json);
        Check(data.SchemaVersion == 5 && data.Bags.Length == 1 && data.LootLeft.Length == 1 && data.Orders.Length == 2 && data.Squad.GrenadeStock == 0 && data.Soldiers.Length == 3, "gear save fields");
        var b = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
        b.Restore(data);
        Check(b.SaveJson() == json && b.Loot!.All[box.Id].Amount == 1 && b.SoldierById(0)!.Items.ToArray().SequenceEqual(s[0].Items.ToArray()) && b.SoldierById(0)!.TreatLeft == s[0].TreatLeft, "gear round trip");
        for (int t = 0; t < 900; t++)
        {
            if (t == 300) foreach (var g in new[] { a, b }) g.Queue(BattleOrder.MoveUnits(new[] { 0, 1 }, a.Bags[0].Position));
            a.Step();
            b.Step();
            Check(a.Events.SequenceEqual(b.Events), $"gear events diverged at {t}");
        }
        Check(a.SaveJson() == b.SaveJson() && a.Bags.Count == 0 && b.Bags.Count == 0 && s[1].Items[ItemKind.Grenade] == 0 && s[2].Hp == s[2].MaxHp, "gear continuation");

        if (w.Seed != 42) return;
        // v0.20 koduyla yazılmış gerçek kayıt: ortak 6 bomba, 4 barikat, 4 mayın üç sağ askere (biri Jeep'te) dağılır
        string text = FileAccess.GetFileAsString("res://tests/fixtures/save_v020.json");
        var old = Battle.ParseSave(text);
        Check(old.SchemaVersion == 4 && old.Squad.GrenadeStock == 6 && old.Forts is { BarricadeStock: 4, MineStock: 4 } && old.Soldiers.Length == 3, "v0.20 fixture");
        Battle Load() { var g = Battle.CreateOpenWorld(new WorldMap(w), 42); g.Restore(Battle.ParseSave(text)); return g; }
        Battle e1 = Load(), e2 = Load();
        string Gear(Battle g) => string.Join(" ", g.Soldiers.Concat(g.Jeep!.Crew).OrderBy(x => x.Id).Select(x => x.Id + ":" + string.Join("", x.Items.ToArray())));
        Check(Gear(e1) == "0:1221 1:1211 3:1211" && Gear(e2) == Gear(e1) && e1.Bags.Count == 1 && e1.Bags[0].Items.ToArray().SequenceEqual(new[] { 0, 0, 0, 1 }) && e1.Barricades.Count == 1 && e1.Mines.Count == 1, "v0.20 stock split " + Gear(e1));
        // Tek sağ kalan: kapasite aşılmaz, sığmayan stok silinmeden yanına çanta olarak iner
        var lone = Battle.ParseSave(text);
        lone.Soldiers = lone.Soldiers.Where(x => x.Id == 3).ToArray();
        var solo = Battle.CreateOpenWorld(new WorldMap(w), 42);
        solo.Restore(lone);
        string Load1() => string.Join("", solo.Soldiers[0].Items.ToArray()) + "|" + string.Join("", solo.Bags[0].Items.ToArray());
        Check(solo.Soldiers.Count == 1 && solo.Bags.Count == 1 && Load1() == "1610|0034" && solo.Bags[0].Position == solo.Soldiers[0].Position, "v0.20 single survivor " + Load1());
        solo.Step();   // kayıttaki bekleyen bomba emri atılır, açılan 2 birime çantadan bir barikat gelir
        Check(Load1() == "1520|0024" && solo.Soldiers[0].Items.Used == Inventory.Capacity, "overflow picked above capacity " + Load1());
        solo.Soldiers[0].Items[ItemKind.Grenade] = 1;
        solo.Step();
        Check(Load1() == "1140|0004" && solo.Soldiers[0].Items.Used == Inventory.Capacity, "overflow recovered " + Load1());
        e2 = Battle.CreateOpenWorld(new WorldMap(w), 42);
        e2.Restore(Battle.ParseSave(e1.SaveJson()));
        for (int t = 0; t < 600; t++) { e1.Step(); e2.Step(); }
        Check(e1.SaveJson() == e2.SaveJson() && e1.GrenadeStock == 5, "v0.20 continuation");
        string? reference = OS.GetEnvironment("AOO_V020_REFERENCE");
        if (!string.IsNullOrEmpty(reference))
        {
            // Tek seferlik karşılaştırma: v0.20 kodunun aynı kayıttan ürettiği 600 adımlık sonuç, envanter alanları dışında
            var was = Battle.ParseSave(System.IO.File.ReadAllText(reference));
            var now = e1.Capture();
            Check(was.Squad.GrenadeStock == e1.GrenadeStock && was.Forts!.BarricadeStock == e1.TotalOf(ItemKind.Barricade) && was.Forts.MineStock == e1.TotalOf(ItemKind.Mine), "stock totals differ from v0.20 code");
            now.SchemaVersion = was.SchemaVersion;
            now.Squad.GrenadeStock = was.Squad.GrenadeStock;
            now.Forts!.BarricadeStock = was.Forts!.BarricadeStock;
            now.Forts!.MineStock = was.Forts!.MineStock;
            now.LootLeft = was.LootLeft;
            now.Bags = was.Bags;
            foreach (var x in now.Soldiers) { x.Items = null; x.TreatLeft = 0f; x.MedkitReady = 0; }
            Check(Battle.SaveText(now) == Battle.SaveText(was), "differs from v0.20 code");
            GD.Print("v0.20 reference identical");
        }
        GD.Print($"PASS gear save: {json.Length / 1024f:F1} KB, treatment, bag, half box, 900-step continuation, real v0.20 save");
    }
}
