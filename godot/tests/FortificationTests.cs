using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>v0.20: barikat ve mayın kurma, zombi / araç / ateş davranışı, ikmal, kayıt ve arena.</summary>
public partial class WorldTests
{
    private static readonly Vector2I[] Sides = { Vector2I.Right, Vector2I.Left, Vector2I.Up, Vector2I.Down };

    private static void Fortifications(County w)
    {
        var map = new WorldMap(w);
        Vector2I mid = OpenYard(map, w, 12, 8);
        Vector2 C(int x, int y) => CellCenter(mid + new Vector2I(x, y));
        // Askerler merkezde, araçlar alan kenarında; ateş ve ölüm kapalı
        Battle Game(bool stock = true)
        {
            var b = new Battle(map, mid, mid + new Vector2I(-11, -7), w.Seed);
            foreach (var s in b.Soldiers) { Place(s, C(0, 0)); s.FireCooldown = 1e6f; s.Hp = 1e6f; }
            if (stock) b.UseFortifications();
            return b;
        }
        Battle Lone(SoldierRole role = SoldierRole.Rifleman)
        {
            var b = Game();
            var s = b.Soldiers.First(x => x.Role == role);
            b.Soldiers.RemoveAll(x => x != s);
            return b;
        }
        void Wall(Battle b, params Vector2I[] cells) { foreach (var c in cells) b.AddBarricade(new Barricade(mid + c)); }
        bool Inside(Battle b, Vector2 p) => b.BarricadeAt(WorldToCell(p)) != null;
        int[] all = { 0, 1, 2, 3 };

        // ---------- Kurma ----------
        {
            var b = Game(stock: false);
            FortCheck Try(Battle g, FortKind k, int x, int y, int[]? ids = null) => g.CheckFort(k, ids ?? all, C(x, y), out _, out _);
            Check(Try(b, FortKind.Barricade, 1, 0) == FortCheck.NoStock && Try(b, FortKind.Mine, 1, 0) == FortCheck.NoStock, "no stock");
            b.UseFortifications();
            Place(b.Soldiers[3], C(6, 0));
            Check(Try(b, FortKind.Barricade, 3, 0) == FortCheck.Ok && Try(b, FortKind.Barricade, 4, 0) == FortCheck.Ok && Try(b, FortKind.Barricade, 4, 0, new[] { 0, 1 }) == FortCheck.TooFar, "build range follows the selection");
            Check(Try(b, FortKind.Barricade, 1, 0, Array.Empty<int>()) == FortCheck.NoBuilder && Try(b, FortKind.Barricade, 0, 0) == FortCheck.Occupied, "builder or occupied");
            var z = AddZombie(b, C(0, 2), 0f, 6);
            Check(Try(b, FortKind.Barricade, 0, 2) == FortCheck.Occupied && Try(b, FortKind.Mine, 0, 2) == FortCheck.Ok, "zombie in cell");
            b.Zombies.Remove(z);
            Place(b.Heal, C(2, 2));
            Check(Try(b, FortKind.Barricade, 2, 2) == FortCheck.Occupied && Try(b, FortKind.Mine, 2, 2) == FortCheck.Occupied, "vehicle in cell");
            Place(b.Heal, C(-11, -7));
            var lot = w.Buildings.First(x => map.Walkable(x.Lot.Position + new Vector2I(-1, 0)) && w.Blocked[w.Index(x.Lot.Position.X, x.Lot.Position.Y)]);
            Vector2I edge = lot.Lot.Position;
            Place(b.Soldiers[0], CellCenter(edge + new Vector2I(-1, 0)));
            Check(b.CheckFort(FortKind.Barricade, all, CellCenter(edge), out _, out _) == FortCheck.Blocked, "built on a building");
            Place(b.Soldiers[0], C(0, 0));
            // Emir kuyruğu: en yakın seçili asker kurar, stok düşer, aynı karo ikinci kez reddedilir
            b.Queue(BattleOrder.Fortify(FortKind.Barricade, all, C(2, 0)));
            b.Queue(BattleOrder.Fortify(FortKind.Mine, all, C(2, 0)));
            b.Queue(BattleOrder.Fortify(FortKind.Mine, all, C(0, 2)));
            b.Queue(BattleOrder.Fortify(FortKind.Barricade, all, C(9, 7)));
            b.Step();
            Check(b.Barricades.Count == 1 && b.Barricades[0].Cell == mid + new Vector2I(2, 0) && b.Barricades[0].Hp == Barricade.MaxHp && b.Mines.Count == 1
                  && b.BarricadeStock == Battle.StartBarricades - 1 && b.MineStock == Battle.StartMines - 1
                  && b.Events.Count(e => e.Kind == BattleEventKind.FortPlaced) == 2, "queued fort orders");
            // Araçtaki asker kuramaz
            var c = Lone();
            var rider = c.Soldiers[0];
            Place(c.Heal, C(0, 1));
            Check(c.Embark(rider, c.Heal) && Try(c, FortKind.Barricade, 2, 1, new[] { rider.Id }) == FortCheck.NoBuilder, "crew built");
        }

        // ---------- Zombi: çevresinden dolaşma ----------
        foreach (int span in new[] { 0, 1, 3 })
        foreach (float offset in new[] { -20f, 0f, 12f })
        {
            var b = Lone();
            Wall(b, Enumerable.Range(-span, 2 * span + 1).Select(y => new Vector2I(3, y)).ToArray());
            var z = AddZombie(b, C(7, 0) + new Vector2(0, offset), Mathf.Pi, 6);
            float hp = b.Soldiers[0].Hp;
            for (int t = 0; t < 1200 && b.Soldiers[0].Hp == hp; t++) { b.Step(); Check(!Inside(b, z.Position), "zombie entered a barricade"); }
            Check(b.Soldiers[0].Hp < hp && b.Barricades.All(x => x.Hp == Barricade.MaxHp), $"zombie did not go around span={span} offset={offset}");
        }

        // ---------- Zombi: kapalı geçit ----------
        int Breach(ZombieKind kind, out int hits)
        {
            var b = Lone();
            Wall(b, Sides);
            var z = AddZombie(b, C(4, 0), Mathf.Pi, 6, kind);
            float hp = b.Soldiers[0].Hp;
            int first = -1, broken = -1;
            hits = 0;
            for (int t = 0; t < 3600 && b.Soldiers[0].Hp == hp; t++)
            {
                b.Step();
                Check(!Inside(b, z.Position), "zombie inside a standing barricade");
                hits += b.Events.Count(e => e.Kind == BattleEventKind.BarricadeHit);
                if (first < 0 && b.Barricades.Any(x => x.Hp < Barricade.MaxHp)) first = t;
                if (broken < 0 && b.Barricades.Count == 3) { broken = t; Check(b.Events.Any(e => e.Kind == BattleEventKind.BarricadeBroken) && b.Soldiers[0].Hp == hp, "breach event"); }
            }
            Check(first >= 0 && broken > first && b.Soldiers[0].Hp < hp && b.Barricades.Count(x => x.Hp < Barricade.MaxHp) == 0, $"{kind} did not breach one barricade");
            return broken - first;
        }
        int normal = Breach(ZombieKind.Normal, out int knocks), brute = Breach(ZombieKind.Tank, out _);
        float Expected(ZombieKind k) => Barricade.MaxHp / (ZombiePopulation.Stats(k).Dps * ZombiePopulation.Stats(k).BarricadeScale) * 60f;
        Check(Math.Abs(normal - Expected(ZombieKind.Normal)) < 30 && Math.Abs(brute - Expected(ZombieKind.Tank)) < 30 && brute * 5 < normal && knocks > 30, $"breach time {normal} {brute}");

        // ---------- Alçak siper: ateş ve görüş ----------
        foreach (var role in new[] { SoldierRole.Rifleman, SoldierRole.Shotgunner, SoldierRole.Sniper })
        {
            (int Shots, float Damage) Fire(bool wall)
            {
                var b = Lone(role);
                b.Soldiers[0].FireCooldown = 0f;
                int away = role == SoldierRole.Shotgunner ? 2 : 3;
                if (wall) Wall(b, Enumerable.Range(1, away - 1).Select(x => new Vector2I(x, 0)).ToArray());
                var z = AddZombie(b, C(away, 0), 0f, 6, ZombieKind.Tank);
                int shots = 0;
                for (int t = 0; t < 120 && z.Alive; t++) { Place(z, C(away, 0)); z.Mind = ZombieMind.Wander; b.Step(); shots += b.Events.Count(e => e.Kind == BattleEventKind.Shot); }
                Check(b.Barricades.All(x => x.Hp == Barricade.MaxHp), "own fire damaged the barricade");
                return (shots, z.MaxHp - z.Hp);
            }
            var open = Fire(false);
            var over = Fire(true);
            Check(over.Shots > 0 && over.Damage > 0f && over == open, $"{role} fire over barricade {over} {open}");
        }
        {
            var b = Lone();
            Wall(b, new Vector2I(2, 0));
            var z = AddZombie(b, C(5, 0), Mathf.Pi, 6);
            Check(b.Sees(z, C(0, 0)), "barricade blocked sight");
        }

        // ---------- Asker: içinden geçemez, dolaşır ----------
        int[] one = { 0 };
        void NoSoldierInside(Battle b, string what) => Check(b.Soldiers.All(s => !Inside(b, s.Position)), "soldier inside a barricade: " + what);
        foreach (int span in new[] { 0, 1, 3 })
        foreach (bool late in new[] { false, true })
        foreach (bool attack in new[] { false, true })
        foreach (var ids in new[] { one, all })
        {
            var b = Game();
            if (ids == one) b.Soldiers.RemoveAll(s => s.Id != 0);
            var cells = Enumerable.Range(-span, 2 * span + 1).Select(y => new Vector2I(3, y)).ToArray();
            if (!late) Wall(b, cells);
            b.Queue(attack ? BattleOrder.AttackMove(ids, C(6, 0)) : BattleOrder.MoveUnits(ids, C(6, 0)));
            float travelled = 0f;
            for (int t = 0; t < 500; t++)
            {
                if (late && t == 30) Wall(b, cells);
                Vector2 was = b.Soldiers[0].Position;
                b.Step();
                travelled += b.Soldiers[0].Position.DistanceTo(was);
                NoSoldierInside(b, $"span={span} late={late}");
            }
            Check(b.Soldiers.All(s => s.Waypoints.Count == 0 && s.Position.DistanceTo(C(6, 0)) < 25f) && travelled > 6 * T + 5f && b.Barricades.All(x => x.Hp == Barricade.MaxHp),
                $"soldiers did not go around span={span} late={late} attack={attack} n={ids.Length} travelled={travelled}");
        }
        // Barikatın üstüne tıklamak yanındaki boş karoya götürür; hedef yanındayken dizilim barikata taşmaz
        foreach (var goal in new[] { C(4, 0), C(5, 0) + new Vector2(-24, 0), C(5, 1) + new Vector2(-24, -24) })
        {
            var b = Game();
            Wall(b, new Vector2I(4, 0));
            b.Queue(BattleOrder.MoveUnits(all, goal));
            for (int t = 0; t < 400; t++) { b.Step(); NoSoldierInside(b, "goal beside"); }
            Check(b.Soldiers.All(s => s.Waypoints.Count == 0 && s.Position.DistanceTo(C(4, 0)) < 2.2f * T), "goal on or beside a barricade");
        }
        // Dört yanı kapalı karodan çıkamaz ve içine giremez; barikatın önünde durur
        foreach (bool inside in new[] { true, false })
        {
            var b = Game();
            foreach (var s in b.Soldiers) Place(s, (inside ? C(0, 0) : C(-6, 0)) + s.SlotOffset);
            Wall(b, Sides);
            b.Queue(BattleOrder.MoveUnits(all, inside ? C(6, 0) : C(0, 0)));
            for (int t = 0; t < 400; t++) { b.Step(); NoSoldierInside(b, "ring"); }
            Check(b.Soldiers.All(s => s.Waypoints.Count == 0 && (inside ? WorldToCell(s.Position) == mid : WorldToCell(s.Position) != mid && s.Position.DistanceTo(C(0, 0)) < 2.6f * T)), $"ring inside={inside}");
        }
        // Biniş dolaşarak olur; inen asker barikata konmaz
        {
            var b = Lone();
            Wall(b, new Vector2I(3, 0), new Vector2I(3, 1), new Vector2I(3, -1), new Vector2I(6, 1), new Vector2I(7, 1), new Vector2I(6, -1));
            Place(b.Heal, C(6, 0));
            b.Queue(BattleOrder.Board(new[] { b.Soldiers[0].Id }, Array.Empty<int>()));
            for (int t = 0; t < 400 && b.Soldiers.Count > 0; t++) { b.Step(); NoSoldierInside(b, "boarding"); }
            Check(b.Heal.Crew.Count == 1, "did not board around the wall");
            b.Queue(BattleOrder.Board(Array.Empty<int>(), new[] { 0 }));
            b.Step();
            Check(b.Soldiers.Count == 1, "unload");
            NoSoldierInside(b, "unload");
        }

        // ---------- Araç ----------
        {
            // Önceden ve yolda kurulan barikatın çevresinden dolaşır
            foreach (bool late in new[] { false, true })
            {
                var b = Game();
                var jeep = b.AddJeep(mid + new Vector2I(-6, 0));
                Check(b.Embark(b.Soldiers[0], jeep), "fort jeep crew");
                foreach (var s in b.Soldiers) Place(s, C(0, 6));
                if (!late) Wall(b, new Vector2I(0, 0), new Vector2I(0, 1), new Vector2I(0, -1));
                b.Queue(BattleOrder.DriveVehicles(new[] { jeep.Index }, C(7, 0)));
                for (int t = 0; t < 600; t++)
                {
                    if (late && t == 45) { Check(jeep.Moving, "jeep idle"); Wall(b, new Vector2I(0, 0), new Vector2I(0, 1), new Vector2I(0, -1)); }
                    b.Step();
                    Check(!Inside(b, jeep.Position), "jeep entered a barricade");
                }
                Check(jeep.Position.DistanceTo(C(7, 0)) < 2f && b.Barricades.Count == 3 && b.Barricades.All(x => x.Hp == Barricade.MaxHp), $"jeep did not go around late={late} {jeep.Position - C(0, 0)}");
            }
            // Kapalı alana giremez, içinden çıkamaz; barikatın önünde durur ve rotası biter
            foreach (bool inside in new[] { false, true })
            {
                var b = Game();
                var jeep = b.AddJeep(mid + (inside ? Vector2I.Zero : new Vector2I(-6, 0)));
                Check(b.Embark(b.Soldiers[0], jeep), "closed jeep crew");
                foreach (var s in b.Soldiers) Place(s, C(0, 6));
                Wall(b, Sides);
                b.Queue(BattleOrder.DriveVehicles(new[] { jeep.Index }, inside ? C(6, 0) : C(0, 0)));
                for (int t = 0; t < 400; t++) { b.Step(); Check(!Inside(b, jeep.Position), "jeep broke in"); }
                Check(jeep.Waypoints.Count == 0 && jeep.CurrentSpeed == 0f && jeep.Position.DistanceTo(C(0, 0)) is var d && (inside ? d < 2f : d > 1.4f * T && d < 2.1f * T), $"closed passage inside={inside}");
            }
        }

        // ---------- Mayın ----------
        {
            var b = Game();
            foreach (var s in b.Soldiers) Place(s, C(-4, 0));
            var layer = b.Soldiers[0];
            b.Queue(BattleOrder.Fortify(FortKind.Mine, new[] { layer.Id }, C(-2, 0)));
            var early = AddZombie(b, C(-2, 0) + new Vector2(5, 0), 0f, 6);
            void Pin() { Place(early, C(-2, 0) + new Vector2(5, 0)); early.Mind = ZombieMind.Wander; early.Goal = early.Position; }
            b.Step();
            for (int t = 1; t < Battle.MineArmTicks; t++) { Pin(); b.Step(); Check(b.Mines.Count == 1 && early.Alive && !b.Armed(b.Mines[0]), "mine exploded before arming"); }
            Pin();
            b.Step();
            Check(b.Mines.Count == 0 && !early.Alive && b.Kills == 1 && b.Events.Any(e => e.Kind == BattleEventKind.MineExploded && e.Strength == 1f), "mine did not explode when armed");

            // Dost asker ve araçlar kurulu mayının üstünden geçer
            b = Game();
            var jeep = b.AddJeep(mid + new Vector2I(-5, 2));
            Check(b.Embark(b.Soldiers[1], jeep) && b.Embark(b.Soldiers[1], b.Heal), "mine crews");
            Place(b.Heal, C(-5, -2));
            foreach (var s in b.Soldiers) Place(s, C(-3, 0));
            foreach (int y in new[] { -2, 0, 2 }) b.AddMine(new Mine(mid + new Vector2I(0, y), 0));
            b.Queue(BattleOrder.MoveUnits(all, C(3, 0)));
            b.Queue(BattleOrder.DriveVehicles(new[] { 1 }, C(4, 2)));
            b.Queue(BattleOrder.DriveVehicles(new[] { 0 }, C(4, -2)));
            bool stepped = false, drove = false;
            for (int t = 0; t < 300; t++)
            {
                b.Step();
                stepped |= b.Soldiers.Any(s => s.Position.DistanceTo(C(0, 0)) < Battle.MineTriggerRadius);
                drove |= jeep.Position.DistanceTo(C(0, 2)) < Battle.MineTriggerRadius;
            }
            Check(stepped && drove && b.Mines.Count == 3 && b.Soldiers.All(s => s.Hp == 1e6f) && jeep.Hp == jeep.MaxHp, "friendly unit triggered a mine");

            // Alan hasarı: normaller kenarda bile ölür, Ağır tetiklerse ölür, uzaktaki Ağır yaralanır, dışarıdaki etkilenmez
            b = Game();
            foreach (var s in b.Soldiers) Place(s, C(-9, 0));
            b.AddMine(new Mine(mid, 0));
            var heavy = AddZombie(b, C(0, 0) + new Vector2(Battle.MineTriggerRadius - 1f, 0), 0f, 6, ZombieKind.Tank);
            var pack = Enumerable.Range(0, 8).Select(k => AddZombie(b, C(0, 0) + Vector2.Right.Rotated(k * Mathf.Tau / 8 + 0.3f) * (Battle.MineRadius - 6f), 0f, 12 + 6 * k)).ToList();
            var second = AddZombie(b, C(0, 0) + new Vector2(0, 1.7f * T), 0f, 90, ZombieKind.Tank);
            var outside = AddZombie(b, C(0, 0) + new Vector2(0, Battle.MineRadius + 25f), Mathf.Pi / 2, 96);
            var far = AddZombie(b, C(11, 0), 0f, 102);
            float hull = b.Heal.Hp;
            b.Step();
            Check(!heavy.Alive && pack.All(z => !z.Alive) && b.Kills == 9 && second.Alive && second.Hp < 0.6f * second.MaxHp && outside.Hp == outside.MaxHp, $"mine area damage {heavy.Hp} {pack.Max(z => z.Hp)} {second.Hp} kills={b.Kills}");
            Check(second.Knockback.Length() > 0f && b.Heal.Hp == hull && b.Noises.Any(n => n.Kind == NoiseKind.Mine && n.Radius == Battle.NoiseGrenade)
                  && far.Mind == ZombieMind.Investigate && far.Goal == C(0, 0), "mine knockback or noise");
            // Patlama yakındaki askere el bombasının dost ateşi kadar hasar verir
            b = Game();
            foreach (var s in b.Soldiers) { s.Hp = s.MaxHp; Place(s, C(-9, 0)); }
            Place(b.Soldiers[0], C(0, 0) + new Vector2(-T, 0));
            b.AddMine(new Mine(mid, 0));
            AddZombie(b, C(0, 0) + new Vector2(20, 0), 0f, 6);
            b.Step();
            float hurt = b.Soldiers[0].MaxHp - b.Soldiers[0].Hp;
            Check(hurt > 15f && hurt <= Battle.GrenadeDamage * Battle.FriendlyFireFactor && b.Soldiers[1].Hp == b.Soldiers[1].MaxHp, $"mine friendly fire {hurt}");
        }

        // ---------- Kalabalık: değişmez kural ve süre ----------
        {
            var random = new Random(20);
            double worst = 0, total = 0;
            int steps = 0, broken = 0;
            for (int round = 0; round < 6; round++)
            {
                var b = Game();
                var jeep = b.AddJeep(mid + new Vector2I(-8, 5));
                Check(b.Embark(b.Soldiers[3], jeep), "crowd crew");
                if (round % 2 == 0) Wall(b, Sides);
                while (b.Barricades.Count < 16)
                {
                    var c = new Vector2I(random.Next(-7, 8), random.Next(-6, 7));
                    if (c != Vector2I.Zero && b.BarricadeAt(mid + c) == null && CellCenter(mid + c).DistanceTo(jeep.Position) > 1.5f * T) Wall(b, c);
                }
                for (int k = 0; k < ZombiePopulation.MaxActive; k++)
                {
                    Vector2 p;
                    do p = C(random.Next(-11, 12), random.Next(-7, 8)) + new Vector2(random.Next(-20, 21), random.Next(-20, 21)); while (Inside(b, p) || p.DistanceTo(C(0, 0)) < 2 * T);
                    AddZombie(b, p, (C(0, 0) - p).Angle(), 6 + k, k % 9 == 0 ? ZombieKind.Tank : k % 4 == 0 ? ZombieKind.Runner : ZombieKind.Normal);
                }
                for (int t = 0; t < 500; t++)
                {
                    if (t % 50 == 0) b.Queue(BattleOrder.MoveUnits(all, C(random.Next(-8, 9), random.Next(-7, 8)) + new Vector2(random.Next(-24, 25), random.Next(-24, 25))));
                    if (round > 2 && t % 7 == 0) b.Queue(new(t % 350 == 343 ? OrderKind.EndDrag : OrderKind.Drag, C(random.Next(-8, 9), random.Next(-7, 8))));
                    if (t % 80 == 0) b.Queue(BattleOrder.DriveVehicles(new[] { jeep.Index }, C(random.Next(-10, 11), random.Next(-7, 8))));
                    var timer = Stopwatch.StartNew();
                    b.Step();
                    double ms = timer.Elapsed.TotalMilliseconds;
                    worst = Math.Max(worst, ms);
                    total += ms;
                    steps++;
                    Check(b.Zombies.All(z => !Inside(b, z.Position)) && b.Soldiers.All(s => !Inside(b, s.Position)) && !Inside(b, jeep.Position), $"unit inside a barricade round={round} tick={t}");
                }
                broken += 16 - b.Barricades.Count;
            }
            Check(broken > 0, "crowd broke nothing");
            GD.Print($"fort crowd: 160 zombies, 16 barricades, step avg={total / steps:F2}ms worst={worst:F1}ms broken={broken}");
        }

        // ---------- Arena ----------
        var arena = new Battle(new WorldMap(), new(11, 12), new(12, 14), 42);
        arena.UseFortifications();
        arena.Queue(BattleOrder.Fortify(FortKind.Barricade, all, arena.Soldiers[0].Position + new Vector2(T, 0)));
        arena.Queue(BattleOrder.Fortify(FortKind.Mine, all, arena.Soldiers[0].Position + new Vector2(T, 0)));
        arena.Step();
        Check(arena.Barricades.Count == 0 && arena.Mines.Count == 0 && new Battle(new WorldMap(), new(11, 12), new(12, 14), 42).MineStock == 0, "arena fortified");
        var wave = new WaveDirector();
        Check(new[] { ZombieKind.Normal, ZombieKind.Runner, ZombieKind.Tank }.All(k => wave.StatsFor(k).BarricadeScale == 1f && wave.StatsFor(k).BlastScale == 1f), "arena stats");
        GD.Print($"PASS fortifications: placement, soldiers blocked, detour, breach (normal {normal / 60f:F1}s, brute {brute / 60f:F1}s), fire over cover, vehicles, mines, crowd, arena");
    }

    private static void FortLoot(County w)
    {
        var map = new WorldMap(w);
        var clear = new[] { CellCenter(w.Start), CellCenter(w.Start + new Vector2I(2, 0)) };
        var loot = LootCaches.Generate(map, w.Seed, clear);
        int fort = loot.CountOf(CacheKind.Fort), mine = loot.CountOf(CacheKind.Mine), old = loot.All.Count - fort - mine;
        GD.Print($"fort supplies fort={fort} mine={mine} total={loot.All.Count}");
        Check(fort is >= 20 and <= 120 && mine is >= 15 and <= 100 && loot.All.Take(old).All(c => c.Kind <= CacheKind.Repair) && loot.All.Select((c, i) => c.Id == i).All(x => x), "fort supply counts or order");
        bool At(LootCache c, Func<House, bool> type) => w.Buildings.Any(b => type(b.Type) && (WorldToCell(c.Position) - b.Door).Abs() is var d && d.X <= 3 && d.Y <= 3);
        bool Armed(House h) => h is House.Police or House.Barracks or House.Gate or House.Watch;
        var added = loot.All.Skip(old).ToList();
        Check(added.Count(c => At(c, h => Armed(h) || h is House.Mill or House.Depot)) > 0.75f * added.Count && added.Where(c => c.Kind == CacheKind.Mine).Count(c => At(c, Armed)) * 2 > mine, "fort supply places");

        var b = new Battle(map, w.Start, w.Start + new Vector2I(2, 0), w.Seed);
        b.UseFortifications();
        b.AttachLoot(loot);
        foreach (var kind in new[] { CacheKind.Fort, CacheKind.Mine })
        {
            var f = kind == CacheKind.Fort ? FortKind.Barricade : FortKind.Mine;
            foreach (int expected in new[] { 5, 7, 8, 8 })
            {
                var c = loot.Open.First(x => x.Kind == kind);
                foreach (var s in b.Soldiers) Place(s, c.Position);
                int before = b.FortStock(f);
                b.Step();
                Check(b.FortStock(f) == expected && c.Taken == (before < Battle.MaxFortStock), $"{kind} pickup {before}->{b.FortStock(f)}");
            }
        }
        GD.Print("PASS fort supplies: seeded, old ids kept, pickup and cap");
    }

    private static void FortSave(County w)
    {
        // Manga en yakın zombilere karşı: hasarlı barikat, kurulmakta olan ve etkin mayın, bekleyen kurma emri
        var a = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
        var pop = a.Population!;
        Vector2 start = CellCenter(w.Start);
        int near = Enumerable.Range(0, pop.Count).OrderBy(id => pop.PositionOf(id).DistanceSquaredTo(start)).First();
        Vector2 zp = pop.PositionOf(near);
        Vector2I post = a.Map.WalkableCellOf(zp + (start - zp).Normalized() * 5f * T);
        foreach (var s in a.Soldiers) { Place(s, CellCenter(post) + s.SlotOffset); s.Stance = FireStance.HoldFire; s.Hp = 60f; }
        int[] ids = { 0, 1, 2, 3 };
        a.BarricadeStock = 6;
        foreach (var o in Sides) a.Queue(BattleOrder.Fortify(FortKind.Barricade, ids, CellCenter(post + o)));
        a.Step();
        int walls = a.Barricades.Count;
        Check(walls >= 3 && a.BarricadeStock == 6 - walls, "save walls");
        for (int t = 0; t < 1500 && a.Barricades.All(x => x.Hp == Barricade.MaxHp); t++)
        {
            if (t % 60 == 0) a.MakeNoise(CellCenter(post), 40 * T, NoiseKind.Rifle);
            a.Step();
        }
        Check(a.Barricades.Any(x => x.Hp < Barricade.MaxHp) && !a.SquadDown, "nobody attacked the wall");
        a.AddMine(new Mine(post + new Vector2I(2, 2), 0));
        a.Queue(BattleOrder.Fortify(FortKind.Mine, ids, CellCenter(post + new Vector2I(1, 1))));
        a.Step();
        a.Queue(BattleOrder.Fortify(FortKind.Mine, ids, CellCenter(post + new Vector2I(-1, 1))));
        string json = a.SaveJson();
        var data = Battle.ParseSave(json);
        Check(data.SchemaVersion == 4 && data.Forts!.Barricades.Length == a.Barricades.Count && data.Forts.Mines.Length == 2 && data.Orders.Length == 1, "fort save fields");
        var b = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
        b.Restore(data);
        Check(b.SaveJson() == json && b.BarricadeStock == a.BarricadeStock && b.MineStock == a.MineStock
              && b.Barricades.Zip(a.Barricades).All(p => p.First.Cell == p.Second.Cell && p.First.Hp == p.Second.Hp && b.BarricadeAt(p.First.Cell) == p.First)
              && b.Mines.Zip(a.Mines).All(p => p.First.Cell == p.Second.Cell && p.First.ArmTick == p.Second.ArmTick) && b.Mines.Select(b.Armed).SequenceEqual(a.Mines.Select(a.Armed)), "fort round trip");
        int blasts = 0, wallsAtSave = a.Barricades.Count;
        for (int t = 0; t < 2400; t++)
        {
            a.Step();
            b.Step();
            Check(a.Events.SequenceEqual(b.Events), $"fort events diverged at {t}");
            blasts += a.Events.Count(e => e.Kind == BattleEventKind.MineExploded);
        }
        Check(a.SaveJson() == b.SaveJson() && (blasts > 0 || a.Barricades.Count < wallsAtSave), $"fort continuation diverged or idle blasts={blasts}");

        // Mangadan uzaktaki seyrek zombi de mayına basar; kalıcı olarak ölür ve kayda geçer
        {
            var c = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
            foreach (var s in c.Soldiers) Place(s, CellCenter(post) + s.SlotOffset);
            for (int t = 0; t < 30; t++) c.Step();
            var walker = c.Population!.Roaming[0];
            int alive = c.Population.Alive, active = c.Population.ActiveCount, kills = c.Kills, count = c.Population.Roaming.Count;
            c.AddMine(new Mine(WorldToCell(walker.Position), 0));
            Place(walker, CellCenter(WorldToCell(walker.Position)));
            c.Step();
            int died = c.Kills - kills;
            Check(c.Mines.Count == 0 && died >= 1 && c.Population.Alive == alive - died && c.Population.ActiveCount == active && c.Population.TierOf(walker.PopulationId) == ZombieTier.Dead
                  && !c.Population.Roaming.Contains(walker) && c.Population.Roaming.Count <= count, "roaming zombie on a mine");
            string saved = c.SaveJson();
            var d = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
            d.Restore(Battle.ParseSave(saved));
            Check(d.SaveJson() == saved, "roaming mine kill save");
        }

        // v0.19 koduyla yazılmış gerçek kayıt: başlangıç stoğuyla sürer, yeniden kaydedilir
        if (w.Seed != 42) return;
        var old = Battle.ParseSave(FileAccess.GetFileAsString("res://tests/fixtures/save_v019.json"));
        Check(old.SchemaVersion == 3 && old.Forts == null, "v0.19 fixture");
        var e1 = Battle.CreateOpenWorld(new WorldMap(w), 42);
        e1.Restore(old);
        Check(e1.BarricadeStock == Battle.StartBarricades && e1.MineStock == Battle.StartMines && e1.Barricades.Count == 0 && !e1.Population!.LegacyKinds
              && e1.Kills == old.Kills && e1.Jeep!.Hp == 200f && e1.Loot!.CountOf(CacheKind.Mine) > 0, "v0.19 save world");
        var e2 = Battle.CreateOpenWorld(new WorldMap(w), 42);
        e2.Restore(Battle.ParseSave(e1.SaveJson()));
        for (int t = 0; t < 600; t++) { e1.Step(); e2.Step(); }
        Check(e1.SaveJson() == e2.SaveJson(), "v0.19 continuation diverged");
        string? reference = OS.GetEnvironment("AOO_V019_REFERENCE");
        if (!string.IsNullOrEmpty(reference))
        {
            // Tek seferlik karşılaştırma: v0.19 kodunun aynı kayıttan ürettiği 600 adımlık sonuç
            var was = Battle.ParseSave(System.IO.File.ReadAllText(reference));
            was.SchemaVersion = 4;
            was.Forts = e1.Capture().Forts;
            var again = Battle.CreateOpenWorld(new WorldMap(w), 42);
            again.Restore(was);
            Check(again.SaveJson() == e1.SaveJson(), "differs from v0.19 code");
            GD.Print("v0.19 reference identical");
        }
        GD.Print($"PASS fort save: {json.Length / 1024f:F1} KB, 2400-step continuation (blasts {blasts}, walls {wallsAtSave}->{a.Barricades.Count}), roaming kill, real v0.19 save");
    }
}
