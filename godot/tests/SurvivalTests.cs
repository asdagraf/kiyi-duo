using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>v0.18: sürü tetiklemesi, araç yakıtı ve gövdesi, yakıt / tamir ikmali, kayıt.</summary>
public partial class WorldTests
{
    /// <summary>Verilen boyutta, engelsiz ve görüşü açık dikdörtgenin merkez karosu.</summary>
    private static Vector2I OpenYard(WorldMap map, County w, int hx, int hy)
    {
        for (int y = hy; y < w.Size - hy; y += 3)
        for (int x = hx; x < w.Size - hx; x += 3)
        {
            bool ok = true;
            for (int j = -hy; j <= hy && ok; j++)
            for (int i = -hx; i <= hx && ok; i++) ok = map.Walkable(new Vector2I(x + i, y + j)) && !map.BlocksSight(x + i, y + j);
            if (ok) return new Vector2I(x, y);
        }
        throw new InvalidOperationException("no open yard");
    }

    private static void Place(Unit u, Vector2 p) { u.Position = u.PreviousPosition = p; u.Waypoints.Clear(); }

    private static void Place(Vehicle v, Vector2 p) { v.Position = v.PreviousPosition = p; v.Waypoints.Clear(); }

    private static Zombie AddZombie(Battle b, Vector2 p, float facing, int id, ZombieKind kind = ZombieKind.Normal)
    {
        var z = new Zombie(p, kind, ZombiePopulation.Stats(kind), 0) { PopulationId = id, Facing = facing, Home = p, Goal = p, MindTimer = 99f };
        b.Zombies.Add(z);
        return z;
    }

    private static void Herding(County w)
    {
        var map = new WorldMap(w);
        Vector2I mid = OpenYard(map, w, 20, 2);
        Vector2 At(float x) => CellCenter(mid) + new Vector2((x - 18f) * T, 0);
        Battle Game(float squad)
        {
            var b = new Battle(map, mid, mid + new Vector2I(0, 2), w.Seed);
            foreach (var s in b.Soldiers) { Place(s, At(squad)); s.FireCooldown = 1e6f; s.Hp = 1e6f; }
            return b;
        }

        // Yalnızca lider askeri görür. 4 karo arkasındaki çekilir, 8 / 12 / 16 karo arkadakiler zincirle uyanmaz
        var g = Game(0);
        var leader = AddZombie(g, At(10), Mathf.Pi, 1);
        var row = new[] { 14f, 18f, 22f, 26f }.Select((x, k) => AddZombie(g, At(x), 0f, 2 + k)).ToArray();
        for (int t = 0; t < Battle.SenseInterval; t++) g.Step();
        Check(leader.Mind == ZombieMind.Chase && row[0].Mind == ZombieMind.Investigate && row[0].Goal.DistanceTo(At(0)) < T, "herd neighbour not pulled");
        bool followed = false;
        for (int t = 0; t < 900; t++)
        {
            g.Step();
            followed |= row[0].Mind == ZombieMind.Chase;
            Check(row.Skip(1).All(z => z.Mind == ZombieMind.Wander), $"herd chained across the row at {t}");
        }
        Check(followed, "pulled zombie never saw the squad itself");

        // Bekleme süresi: lider hedefi yeniden fark etse de 6 sn dolmadan yeni sürü çekemez
        g = Game(0);
        leader = AddZombie(g, At(10), Mathf.Pi, 1);
        for (int t = 0; t < Battle.SenseInterval; t++) g.Step();
        long ready = leader.HerdReadyTick;
        var late = AddZombie(g, At(14), 0f, 2);
        Check(ready > g.Tick, "herd cooldown not started");
        while (late.Mind == ZombieMind.Wander && g.Tick < ready + 60)
        {
            Place(leader, At(10));
            leader.Mind = ZombieMind.Wander;
            leader.Facing = Mathf.Pi;
            leader.Goal = At(10);
            leader.MindTimer = 99f;
            g.Step();
        }
        Check(late.Mind == ZombieMind.Investigate && g.Tick >= ready && g.Tick <= ready + Battle.SenseInterval + 1, $"herd cooldown tick={g.Tick} ready={ready}");

        // Ses duyan ama kimseyi görmeyen zombi sürü çekmez
        g = Game(36);
        var ear = AddZombie(g, At(2), Mathf.Pi, 1);
        var calm = AddZombie(g, At(6), Mathf.Pi, 2);
        g.MakeNoise(At(1), 2.5f * T, NoiseKind.Rifle);
        for (int t = 0; t < 120; t++) g.Step();
        Check(ear.Mind != ZombieMind.Chase && ear.HerdReadyTick == 0 && calm.Mind == ZombieMind.Wander, "noise started a herd");

        // Dışarıda (uzakta) asker varken de görülen mürettebatlı araç kovalanır ve sürü çeker; boş araç çekmez
        foreach (bool crewed in new[] { true, false })
        {
            g = Game(36);
            var jeep = g.AddJeep(mid);
            if (crewed) Check(g.Embark(g.Soldiers[0], jeep), "herd crew");
            Place(g.Heal, At(36));
            Place(jeep, At(0));
            leader = AddZombie(g, At(8), Mathf.Pi, 1);
            late = AddZombie(g, At(12), 0f, 2);
            for (int t = 0; t < Battle.SenseInterval; t++) g.Step();
            Check(leader.Mind == (crewed ? ZombieMind.Chase : ZombieMind.Wander) && late.Mind == (crewed ? ZombieMind.Investigate : ZombieMind.Wander), $"herd on vehicle crewed={crewed}");
        }

        // Kalıcı nüfus: uyuyan kayıt uyanır, kalabalığın ortasında bile uzaktakiler sakin kalır
        var world = Battle.CreateOpenWorld(map, w.Seed);
        var pop = world.Population!;
        int sleeper = Enumerable.Range(0, pop.Count).First(i => pop.TierOf(i) == ZombieTier.Dormant);
        Check(pop.Wake(sleeper) is Zombie woken && woken.PopulationId == sleeper && pop.TierOf(sleeper) == ZombieTier.Roaming, "dormant wake");
        var list = new List<int>();
        int hub = Enumerable.Range(0, pop.Count).Where(i => i % 40 == 0).OrderByDescending(i => { pop.Query(pop.PositionOf(i), 15 * T, list); return list.Count; }).First();
        Vector2 center = CellCenter(map.WalkableCellOf(pop.PositionOf(hub)));
        foreach (var s in world.Soldiers) { Place(s, center); s.FireCooldown = 1e6f; s.Hp = 1e6f; }
        pop.Refresh(world);
        int most = 0;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int t = 0; t < 1200; t++)
        {
            world.Step();
            if (t % 60 != 0) continue;
            var alert = world.Zombies.Concat(pop.Roaming).Where(z => z.Mind != ZombieMind.Wander).ToList();
            most = Math.Max(most, alert.Count);
            Check(alert.All(z => z.Position.DistanceTo(center) < 26 * T), "herd woke distant zombies");
        }
        int calmBodies = pop.Roaming.Count(z => z.Mind == ZombieMind.Wander);
        Check(most > 3 && calmBodies > 0 && Enumerable.Range(0, pop.Count).Count(i => pop.TierOf(i) == ZombieTier.Dormant) > pop.Count / 2, $"herd spread alert={most} calm={calmBodies}");
        GD.Print($"PASS herding: one ring, cooldown, noise and empty vehicle ignored, crowd alert peak={most} calm={calmBodies}, {clock.Elapsed.TotalMilliseconds / 1200:F2} ms/step");
    }

    private static void VehicleSurvival(County w)
    {
        var map = new WorldMap(w);
        Vector2I mid = OpenYard(map, w, 9, 9);
        Vector2 At(float x, float y) => CellCenter(mid) + new Vector2(x, y) * T;
        (Battle B, Jeep Jeep) Game()
        {
            var b = new Battle(map, mid + new Vector2I(-8, 8), mid + new Vector2I(8, 8), w.Seed);
            var j = b.AddJeep(mid);
            Check(b.Embark(b.Soldiers[0], j), "survival crew");
            foreach (var s in b.Soldiers) s.FireCooldown = 1e6f;
            Place(j, At(-6, 0));
            return (b, j);
        }
        void Drive(Battle b, Vehicle v, Vector2 to) => b.Queue(BattleOrder.DriveVehicles(new[] { v.Index }, to));

        // Yakıt: dururken sabit, sürerken alınan yolla orantılı
        var (g, jeep) = Game();
        for (int t = 0; t < 120; t++) g.Step();
        Check(jeep.Fuel == jeep.MaxFuel && g.Heal.Fuel == g.Heal.MaxFuel, "idle vehicle burned fuel");
        Drive(g, jeep, At(6, 0));
        float path = 0f;
        for (int t = 0; t < 420; t++) { Vector2 p = jeep.Position; g.Step(); path += jeep.Position.DistanceTo(p); }
        Check(path > 10 * T && Mathf.Abs(jeep.MaxFuel - jeep.Fuel - path * jeep.FuelPerUnit) < 0.01f, $"fuel use {jeep.MaxFuel - jeep.Fuel} path={path}");

        // Depo biter: durur, emir almaz, mürettebat iner
        jeep.Fuel = 3f * T * jeep.FuelPerUnit;
        Vector2 from = jeep.Position;
        Drive(g, jeep, At(-6, 0));
        int empty = 0;
        for (int t = 0; t < 300; t++) { g.Step(); empty += g.Events.Count(e => e.Kind == BattleEventKind.VehicleEmpty); }
        Check(jeep.Fuel == 0f && empty == 1 && Mathf.Abs(jeep.Position.DistanceTo(from) - 3f * T) < 5f && jeep.CurrentSpeed == 0f && jeep.Waypoints.Count == 0, $"empty tank moved {jeep.Position.DistanceTo(from) / T}");
        Vector2 rest = jeep.Position;
        Drive(g, jeep, At(-6, 0));
        for (int t = 0; t < 60; t++) g.Step();
        Check(jeep.Position == rest, "vehicle drove without fuel");
        g.Queue(BattleOrder.Board(Array.Empty<int>(), new[] { jeep.Index }));
        g.Step(); g.Step();
        Check(!jeep.HasDriver && g.Soldiers.Count == 4, "crew stuck in an empty vehicle");

        // Çarpma gövdeyi yıpratır
        (g, jeep) = Game();
        AddZombie(g, At(0, 0), 0f, 1);
        Drive(g, jeep, At(6, 0));
        bool ram = false;
        for (int t = 0; t < 240; t++) { g.Step(); ram |= g.Events.Any(e => e.Kind == BattleEventKind.Ram); }
        Check(ram && jeep.Hp < jeep.MaxHp && jeep.Hp > jeep.MaxHp - 40f, $"ram wear hp={jeep.Hp}");

        // Isırık: sağlam gövde sürücüyü korur, bozulunca araç durur ve sürücü hasar alır
        (g, jeep) = Game();
        var biter = AddZombie(g, jeep.Position + new Vector2(jeep.Body + 4f, 0), Mathf.Pi, 1, ZombieKind.Tank);
        biter.Hp = 1e6f;
        var driver = jeep.Driver!;
        float hp = driver.Hp;
        for (int t = 0; t < 120; t++) g.Step();
        Check(jeep.Hp < jeep.MaxHp && !jeep.Broken && driver.Hp == hp, $"hull did not shield the driver hull={jeep.Hp} driver={driver.Hp}");
        jeep.Hp = 1f;
        int broken = 0;
        for (int t = 0; t < 120 && !jeep.Broken; t++) { g.Step(); broken += g.Events.Count(e => e.Kind == BattleEventKind.VehicleBroken); }
        rest = jeep.Position;
        Drive(g, jeep, At(6, 0));
        for (int t = 0; t < 30; t++) { g.Step(); broken += g.Events.Count(e => e.Kind == BattleEventKind.VehicleBroken); }
        Check(jeep.Broken && broken == 1 && jeep.Position == rest && driver.Hp < hp, $"broken vehicle broken={broken} driver={driver.Hp}");
        g.Queue(BattleOrder.Board(Array.Empty<int>(), new[] { jeep.Index }));
        g.Step(); g.Step();
        Check(!jeep.HasDriver && driver.Riding == null && g.Soldiers.Contains(driver), "crew stuck in a broken vehicle");

        // İkmal: dolu araçta kutu kalır, araç uzaktaysa kalır, aksi halde en muhtaç araç dolar ve yeniden yürür
        g = Battle.CreateOpenWorld(map, w.Seed);
        foreach (var s in g.Soldiers) s.FireCooldown = 1e6f;
        jeep = g.Jeep!;
        var man = g.Soldiers[0];
        foreach (var kind in new[] { CacheKind.Fuel, CacheKind.Repair })
        {
            var box = g.Loot!.Open.First(c => c.Kind == kind);
            void Level(Vehicle v, float share) { if (kind == CacheKind.Fuel) v.Fuel = v.MaxFuel * share; else v.Hp = v.MaxHp * share; }
            float Share(Vehicle v) => kind == CacheKind.Fuel ? v.Fuel / v.MaxFuel : v.Hp / v.MaxHp;
            Place(man, box.Position);
            Place(jeep, box.Position + new Vector2(3 * T, 0));
            Place(g.Heal, box.Position + new Vector2(-3 * T, 0));
            g.Step();
            Check(!box.Taken, kind + " wasted on full vehicles");
            Level(jeep, 0f);
            Level(g.Heal, 0.5f);
            Place(jeep, box.Position + new Vector2(12 * T, 0));
            Place(g.Heal, box.Position + new Vector2(-12 * T, 0));
            g.Step();
            Check(!box.Taken, kind + " used on a distant vehicle");
            Check(!jeep.CanMove, kind + " empty jeep can move");
            Place(jeep, box.Position + new Vector2(3 * T, 0));
            Place(g.Heal, box.Position + new Vector2(-3 * T, 0));
            Place(man, box.Position);
            g.Step();
            float gain = kind == CacheKind.Fuel ? Battle.FuelCanLitres / jeep.MaxFuel : Battle.RepairKitHp / jeep.MaxHp;
            Check(box.Taken && Mathf.Abs(Share(jeep) - gain) < 0.001f && Share(g.Heal) == 0.5f && jeep.CanMove, $"{kind} service jeep={Share(jeep)} van={Share(g.Heal)}");
            Level(jeep, 1f);
            Level(g.Heal, 1f);
        }

        // Arena: sınırsız yakıt, gövde yok, sürücü eskisi gibi doğrudan hasar alır
        var arena = new Battle(new WorldMap(), new(11, 12), new(12, 14), 42);
        while (arena.Soldiers.Count > 1) arena.Soldiers.RemoveAt(1);
        Check(arena.Embark(arena.Soldiers[0], arena.Heal), "arena crew");   // tek mürettebat: araç içi tedavi yok
        var guard = arena.Heal.Driver!;
        hp = guard.Hp;
        AddZombie(arena, arena.Heal.Position + new Vector2(arena.Heal.Body + 3f, 0), Mathf.Pi, -1);
        for (int t = 0; t < 30; t++) arena.Step();
        arena.Queue(new(OrderKind.Drive, CellCenter(new Vector2I(5, 12))));
        Vector2 parked = arena.Heal.Position;
        for (int t = 0; t < 120; t++) arena.Step();
        Check(guard.Hp < hp && arena.Heal.Position != parked && arena.Heal.Hp == arena.Heal.MaxHp && arena.Heal.Fuel == arena.Heal.MaxFuel, $"arena vehicle rules changed driver={guard.Hp}/{hp} moved={arena.Heal.Position.DistanceTo(parked)} hull={arena.Heal.Hp} fuel={arena.Heal.Fuel}");
        GD.Print("PASS vehicle survival: fuel by distance, empty stop, ram and bite wear, breakdown, fuel can, repair kit, arena");
    }

    private static void SurvivalSave(County w)
    {
        var a = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
        var jeep = a.Jeep!;
        var can = a.Loot!.Open.First(c => c.Kind == CacheKind.Fuel);
        var kit = a.Loot.Open.First(c => c.Kind == CacheKind.Repair);
        Vector2 home = a.Soldiers[0].Position;
        foreach (var c in new[] { can, kit })
        {
            jeep.Hp = jeep.Fuel = 10f;
            Vector2 parked = jeep.Position;
            Place(jeep, c.Position + new Vector2(2 * T, 0));
            Place(a.Soldiers[0], c.Position);
            a.Step();
            Check(c.Taken, "survival save pickup " + c.Kind);
            Place(jeep, parked);
        }
        Place(a.Soldiers[0], home);
        Check(a.Embark(a.Soldiers[1], jeep), "survival save crew");
        a.Heal.Hp = 0f;                                             // gerçek 0 korunmalı
        jeep.Hp = 77.5f;
        jeep.Fuel = 6f * T * jeep.FuelPerUnit;                      // yükledikten sonra yolda bitecek
        a.Queue(BattleOrder.DriveVehicles(new[] { jeep.Index }, jeep.Position + new Vector2(8 * T, 0)));
        for (int t = 0; t < 30; t++) a.Step();
        Check(jeep.Fuel > 0f && jeep.Moving && a.Zombies.Concat(a.Population!.Roaming).Any(), "survival save setup");
        var marked = a.Zombies.Concat(a.Population!.Roaming).First();
        marked.HerdReadyTick = a.Tick + 200;

        string json = a.SaveJson();
        var b = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
        b.Restore(Battle.ParseSave(json));
        var load = b.Jeep!;
        Check(b.SaveJson() == json, "survival round trip");
        Check(b.Heal.Broken && b.Heal.Fuel == a.Heal.Fuel && load.Hp == 77.5f && load.Fuel == jeep.Fuel
              && b.Loot!.All[can.Id].Taken && b.Loot.All[kit.Id].Taken && b.Population!.BodyOf(marked.PopulationId)!.HerdReadyTick == marked.HerdReadyTick, "survival fields lost");
        for (int t = 0; t < 600; t++) { a.Step(); b.Step(); }
        Check(a.SaveJson() == b.SaveJson() && load.Fuel == 0f && !load.CanMove, $"survival continuation fuel={load.Fuel}");

        // v0.17 kaydı (şema 1): alanlar yok, araçlar dolu yüklenir
        var old = Battle.ParseSave(json);
        old.SchemaVersion = 1;
        foreach (var v in old.Vehicles) v.Hp = v.Fuel = 0f;
        var c1 = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
        c1.Restore(old);
        Check(c1.Vehicles.All(v => v.Hp == v.MaxHp && v.Fuel == v.MaxFuel), "v0.17 save vehicles");
        GD.Print("PASS survival save: hull, fuel, supplies, herd cooldown, 600-step continuation, v0.17 save");
    }
}
