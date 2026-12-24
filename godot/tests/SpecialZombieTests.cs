using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>v0.19: bölgeye göre tür dağılımı, Koşucu, Ağır, Çığlıkçı ve eski kayıt uyumu.</summary>
public partial class WorldTests
{
    private static void SpecialKinds(County w)
    {
        var map = new WorldMap(w);
        var clear = new[] { CellCenter(w.Start), CellCenter(w.Start + new Vector2I(2, 0)), CellCenter(Battle.JeepCell(map, w.Start, w.Start + new Vector2I(2, 0))) };   // oyundaki kurulumla aynı
        var pop = ZombiePopulation.Generate(map, w.Seed, clear);
        var copy = ZombiePopulation.Generate(map, w.Seed, clear);
        var ids = Enumerable.Range(0, pop.Count).ToArray();
        Check(ids.All(i => pop.KindOf(i) == copy.KindOf(i) && pop.HpOf(i) == ZombiePopulation.Stats(pop.KindOf(i)).Hp), "kind replay");

        // Pay: bölge ve başlangıca uzaklık
        (int N, double Runner, double Brute, double Screamer) Mix(Func<int, Vector2I, bool> where)
        {
            var g = ids.Where(i => where(i, WorldToCell(pop.PositionOf(i)))).Select(pop.KindOf).ToList();
            double Part(ZombieKind k) => g.Count(x => x == k) / (double)Math.Max(1, g.Count);
            return (g.Count, Part(ZombieKind.Runner), Part(ZombieKind.Tank), Part(ZombieKind.Screamer));
        }
        bool Danger(House h) => h is House.Hospital or House.Clinic or House.Laboratory or House.Police or House.Barracks or House.Gate or House.Watch;
        var guarded = w.Buildings.Where(b => Danger(b.Type)).Select(b => b.Lot.Grow(SpecialZombies.DangerMargin)).ToList();
        bool Near(Vector2I c) => guarded.Any(r => r.HasPoint(c));
        District Zone(Vector2I c) => w.Zones[w.Index(c.X, c.Y)];
        var suburb = Mix((_, c) => Zone(c) == District.Suburb && !Near(c));
        var start = Mix((_, c) => (c - w.Start).Length() < SpecialZombies.CalmStartCells - 1);
        double Special((int N, double R, double B, double S) m) => m.R + m.B + m.S;
        Check(suburb.N > 200 && Special(suburb) < 0.05, $"suburb is not calm {suburb}");
        Check(start.N > 0 && Special(start) < 0.10, $"start is not calm {start}");
        var report = new List<string> { $"Suburb={Special(suburb):P0}" };
        foreach (var d in new[] { District.Downtown, District.Industry, District.Medical, District.Military })
        {
            var m = Mix((_, c) => Zone(c) == d && (c - w.Start).Length() > SpecialZombies.CalmStartCells + 1);
            if (m.N < 100) continue;
            report.Add($"{d}={Special(m):P0}");
            Check(Special(m) > 5 * Special(suburb) && Special(m) > 0.2 && m.Brute > 0.03, $"{d} not dangerous {m}");
        }
        var station = Mix((_, c) => Zone(c) == District.Suburb && Near(c) && (c - w.Start).Length() > SpecialZombies.CalmStartCells + 1);
        Check(station.N > 20 && Special(station) > 4 * Special(suburb), $"dangerous building ignored {station}");
        var care = w.Buildings.Where(b => b.Type is House.Hospital or House.Clinic or House.Laboratory).Select(b => b.Lot.Grow(SpecialZombies.DangerMargin)).ToList();
        var hospital = Mix((_, c) => care.Any(r => r.HasPoint(c)));
        Check(hospital.N > 20 && Special(hospital) > 0.2, $"hospital not dangerous {hospital}");
        report.Add($"hospital={Special(hospital):P0} police-in-suburb={Special(station):P0}");
        Check(report.Count >= 4, "danger districts missing");
        GD.Print($"special mix seed={w.Seed} total={pop.Count} normal={pop.CountOf(ZombieKind.Normal)} runner={pop.CountOf(ZombieKind.Runner)} brute={pop.CountOf(ZombieKind.Tank)} screamer={pop.CountOf(ZombieKind.Screamer)} | {string.Join(" ", report)}");

        // İstatistikler
        ZombieStats normal = ZombiePopulation.Stats(ZombieKind.Normal), runner = ZombiePopulation.Stats(ZombieKind.Runner),
            brute = ZombiePopulation.Stats(ZombieKind.Tank), screamer = ZombiePopulation.Stats(ZombieKind.Screamer);
        Check(runner.Speed > 1.5f * normal.Speed && runner.Speed > 120f && runner.Hp < normal.Hp, "runner stats");
        Check(brute.Speed < normal.Speed && brute.Hp > 5f * normal.Hp && brute.Dps > 2f * normal.Dps && screamer.Hp <= 95f, "brute or screamer stats");

        Vector2I mid = OpenYard(map, w, 20, 2);
        Vector2 At(float x) => CellCenter(mid) + new Vector2((x - 18f) * T, 0);
        Battle Game(float squad)
        {
            var b = new Battle(map, mid, mid + new Vector2I(0, 2), w.Seed);
            foreach (var s in b.Soldiers) { Place(s, At(squad)); s.FireCooldown = 1e6f; s.Hp = 1e6f; }
            Place(b.Heal, At(-1));
            return b;
        }

        // Koşucu aynı sürede belirgin biçimde daha çok yol alır
        float Closed(ZombieKind kind)
        {
            var b = Game(0);
            var z = AddZombie(b, At(9), Mathf.Pi, 6, kind);
            for (int t = 0; t < 150; t++) b.Step();
            Check(z.Mind == ZombieMind.Chase, kind + " did not chase");
            return At(9).X - z.Position.X;
        }
        float slow = Closed(ZombieKind.Tank), usual = Closed(ZombieKind.Normal), fast = Closed(ZombieKind.Runner);
        Check(fast > 1.6f * usual && usual > 1.4f * slow, $"speeds {slow} {usual} {fast}");

        // Ağır: piyade mermisinin yarısı geçer, pompalı ve keskin nişancı tam vurur
        float Shot(SoldierRole role, ZombieKind kind)
        {
            var b = Game(-1);
            var s = b.Soldiers.First(x => x.Role == role);
            b.Soldiers.RemoveAll(x => x != s);
            Place(s, At(0));
            s.FireCooldown = 0f;
            s.Facing = 0f;
            var z = AddZombie(b, At(1.5f), 0f, 5, kind);
            float hp = z.Hp;
            for (int t = 0; t < 20; t++) { b.Step(); if (z.Hp < hp) break; }
            return hp - z.Hp;
        }
        float rifle = RoleStats.For(SoldierRole.Rifleman).Damage, sniper = RoleStats.For(SoldierRole.Sniper).Damage, pellet = RoleStats.For(SoldierRole.Shotgunner).Damage;
        Check(Shot(SoldierRole.Rifleman, ZombieKind.Normal) == rifle && Shot(SoldierRole.Rifleman, ZombieKind.Tank) == rifle * 0.5f, "brute rifle armor");
        Check(Shot(SoldierRole.Sniper, ZombieKind.Tank) == sniper && Shot(SoldierRole.Shotgunner, ZombieKind.Tank) >= pellet * 3, $"brute shotgun or sniper damage {Shot(SoldierRole.Shotgunner, ZombieKind.Tank)}");

        // Ağır araca normalden çok daha fazla hasar verir
        float Bite(ZombieKind kind)
        {
            var b = Game(36);
            var jeep = b.AddJeep(mid);
            Check(b.Embark(b.Soldiers[0], jeep), "bite crew");
            Place(jeep, At(4));
            AddZombie(b, At(4) + new Vector2(jeep.Body + 3f, 0), Mathf.Pi, 6, kind);
            for (int t = 0; t < 120; t++) b.Step();
            return jeep.MaxHp - jeep.Hp;
        }
        float light = Bite(ZombieKind.Normal), heavy = Bite(ZombieKind.Tank);
        Check(light > 0f && heavy > 4f * light, $"brute vehicle damage {light} {heavy}");

        // Keskin nişancı yakın Ağır yerine Çığlıkçıyı seçer
        {
            var b = Game(-1);
            var s = b.Soldiers.First(x => x.Role == SoldierRole.Sniper);
            b.Soldiers.RemoveAll(x => x != s);
            Place(s, At(0));
            s.FireCooldown = 0f;
            var tank = AddZombie(b, At(2) + new Vector2(0, T), 0f, 5, ZombieKind.Tank);
            var loud = AddZombie(b, At(7), 0f, 6, ZombieKind.Screamer);
            for (int t = 0; t < 10; t++) b.Step();
            Check(!loud.Alive && tank.Hp == tank.MaxHp, "sniper ignored the screamer");
        }

        // Çığlık: 12 karoya kadar çeker (normal sürü 5), dışını çekmez; çekilenler zinciri sürdürmez
        foreach (var kind in new[] { ZombieKind.Normal, ZombieKind.Screamer })
        {
            var b = Game(0);
            var leader = AddZombie(b, At(9), Mathf.Pi, 6, kind);
            var row = new[] { 13f, 17f, 20.5f, 22.5f, 27f }.Select((x, k) => AddZombie(b, At(x), 0f, 12 + 6 * k)).ToArray();
            for (int t = 0; t < Battle.SenseInterval; t++) b.Step();
            string pulled = string.Concat(row.Select(z => z.Mind == ZombieMind.Investigate ? '1' : '0'));
            Check(leader.Mind == ZombieMind.Chase && pulled == (kind == ZombieKind.Screamer ? "11100" : "10000"), $"{kind} pull {pulled}");
        }

        // Soğuma: hedefi görmeye devam eden Çığlıkçı tam 10 sn'de bir bağırır; olay ve ses kaydı eşleşir
        {
            var b = Game(0);
            var z = AddZombie(b, At(9), Mathf.Pi, 6, ZombieKind.Screamer);
            var ticks = new List<long>();
            for (int t = 0; t < 1500; t++)
            {
                Place(z, At(9));
                z.Facing = Mathf.Pi;
                b.Step();
                bool cry = b.Events.Any(e => e.Kind == BattleEventKind.Scream && e.Strength == Battle.ScreamRadius);
                Check(cry == b.Noises.Any(n => n.Kind == NoiseKind.Scream && n.Radius == Battle.ScreamRadius), "scream event and noise differ");
                if (cry) ticks.Add(b.Tick);
            }
            Check(ticks.Count == 3 && ticks[1] - ticks[0] == Battle.ScreamCooldownTicks && ticks[2] - ticks[1] == Battle.ScreamCooldownTicks, "scream cooldown " + string.Join(",", ticks));
        }
        // Komşusunun çektiği Çığlıkçı hedefi kendisi görünce beklemeden bağırır
        {
            var b = Game(0);
            AddZombie(b, At(9), Mathf.Pi, 6);
            var z = AddZombie(b, At(12), 0f, 12, ZombieKind.Screamer);
            bool early = false, cry = false;
            for (int t = 0; t < 300 && !cry; t++)
            {
                b.Step();
                cry = b.Events.Any(e => e.Kind == BattleEventKind.Scream);
                early |= cry && z.Mind != ZombieMind.Chase;
            }
            Check(cry && !early && z.Position.DistanceTo(b.Soldiers[0].Position) <= Battle.VisionScreamer + T, "pulled screamer stayed silent");
        }
        // Ses duymak bağırtmaz; mürettebatlı aracı görmek bağırtır, boş araç bağırtmaz
        foreach (string cause in new[] { "noise", "crewed", "empty" })
        {
            var b = Game(36);
            var jeep = b.AddJeep(mid);
            if (cause == "crewed") Check(b.Embark(b.Soldiers[0], jeep), "scream crew");
            Place(jeep, cause == "noise" ? At(37) : At(0));
            AddZombie(b, At(7), Mathf.Pi, 6, ZombieKind.Screamer);
            if (cause == "noise") b.MakeNoise(At(4), 5 * T, NoiseKind.Rifle);
            int cries = 0;
            for (int t = 0; t < 60; t++) { b.Step(); cries += b.Events.Count(e => e.Kind == BattleEventKind.Scream); }
            Check(cries == (cause == "crewed" ? 1 : 0), $"scream on {cause}: {cries}");
        }

        // Arena: dalga istatistikleri ve türleri aynı, Çığlıkçı ve zırh yok
        var waves = new WaveDirector();
        Check(waves.StatsFor(ZombieKind.Normal) == new ZombieStats(60f, 72f, 14f, 1f) && waves.StatsFor(ZombieKind.Runner) == new ZombieStats(30f, 118f, 10f, 0.78f)
              && waves.StatsFor(ZombieKind.Tank) == new ZombieStats(220f, 44f, 32f, 1.45f), "arena stats changed");
        for (int wave = 1; wave < 12; wave++)
        {
            while (waves.Wave < wave) waves.Update(1f, 0, () => true);
            var rng = new SimRandom(wave);
            Check(Enumerable.Range(0, 500).All(_ => waves.PickKind(rng) != ZombieKind.Screamer), "screamer in arena");
        }
        GD.Print("PASS special zombies: danger mix, runner speed, brute armor and vehicle damage, sniper priority, scream radius and cooldown, arena");
    }

    private static void SpecialSave(County w)
    {
        // Tehlikeli bölgede çığlık ve soğuma sürerken kayıt; birebir devam
        var a = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
        var pop = a.Population!;
        Check(!pop.LegacyKinds, "new world is legacy");
        int id = Enumerable.Range(0, pop.Count).First(i => pop.KindOf(i) == ZombieKind.Screamer);
        Vector2 spot = CellCenter(a.Map.WalkableCellOf(pop.PositionOf(id) + new Vector2(2 * T, 0)));
        foreach (var s in a.Soldiers) { Place(s, spot + s.SlotOffset); s.FireCooldown = 5f; }
        int cries = 0;
        for (int t = 0; t < 240 && cries == 0; t++) { if (pop.BodyOf(id) is Zombie z) z.Facing = (spot - z.Position).Angle(); a.Step(); cries += a.Events.Count(e => e.Kind == BattleEventKind.Scream); }
        Check(cries > 0 && pop.BodyOf(id) != null, "no scream before save");
        string json = a.SaveJson();
        var b = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
        b.Restore(Battle.ParseSave(json));
        Check(b.SaveJson() == json && Enumerable.Range(0, pop.Count).All(i => pop.KindOf(i) == b.Population!.KindOf(i) && pop.HpOf(i) == b.Population.HpOf(i))
              && b.Population!.BodyOf(id)!.HerdReadyTick == pop.BodyOf(id)!.HerdReadyTick, "special round trip");
        for (int t = 0; t < 900; t++) { a.Step(); b.Step(); }
        Check(a.SaveJson() == b.SaveJson(), "special continuation diverged");

        // v0.18 koduyla yazılmış gerçek kayıt: eski türler ve canlar korunur, yeniden kaydedilince de öyle kalır
        if (w.Seed != 42) return;
        string old = FileAccess.GetFileAsString("res://tests/fixtures/save_v018.json");
        var data = Battle.ParseSave(old);
        Check(data.SchemaVersion == 2 && data.Zombies.Bodies!.Length > 0, "v0.18 fixture");
        var c = Battle.CreateOpenWorld(new WorldMap(w), data.Seed);
        c.Restore(data);
        var was = c.Population!;
        var tank = c.Zombies.First(z => z.Kind == ZombieKind.Tank);
        Check(was.LegacyKinds && was.CountOf(ZombieKind.Screamer) == 0 && tank.MaxHp == 220f && tank.Stats.RifleScale == 1f
              && c.Kills == data.Kills && was.Alive == data.ZombiesAlive && c.Jeep!.Hp == 200f, "v0.18 save world");
        string again = c.SaveJson();
        var d = Battle.CreateOpenWorld(new WorldMap(w), data.Seed);
        d.Restore(Battle.ParseSave(again));
        Check(d.Population!.LegacyKinds && d.SaveJson() == again, "v0.18 save resaved");
        for (int t = 0; t < 600; t++) { c.Step(); d.Step(); }
        Check(c.SaveJson() == d.SaveJson(), "v0.18 continuation diverged");
        GD.Print($"PASS special save: scream cooldown, 900-step continuation, real v0.18 save ({was.CountOf(ZombieKind.Tank)} old tanks)");
    }
}
