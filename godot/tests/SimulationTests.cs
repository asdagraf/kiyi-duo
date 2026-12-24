using System.Collections.Generic;
using System;
using System.Linq;
using System.IO;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder.Tests;

// godot-mono --headless --path godot res://tests/SimulationTests.tscn
public partial class SimulationTests : Node
{
    private int _failed;
    private int _passed;
    private readonly WorldMap _map = new();
    private Battle NewBattle(int seed = 42) => new(_map, new(11, 12), new(12, 14), seed);

    public override async void _Ready()
    {
        byte[] baseline;
        try { baseline = Trace(60, 1, 42); }
        catch (Exception error) { GD.PrintErr(error); GetTree().Quit(1); return; }
        foreach (int fps in new[] { 30, 60, 120 })
        foreach (int speed in new[] { 1, 2, 4, 8 })
            Run($"trace {fps}fps {speed}x", () =>
                Check(baseline.SequenceEqual(Trace(fps, speed, 42)), "diverging tick states or events"));
        Run("different seed", () => Check(!baseline.SequenceEqual(Trace(60, 1, 43)), "seed ignored"));
        Run("pause and ordered resume", PauseOrders);
        Run("paused drag", Pointer);
        Run("selection click and box", Selection);
        Run("individual soldier order", SingleOrder);
        Run("group formation order", GroupOrder);
        Run("vehicle selection orders", VehicleSelection);
        Run("unit order replay", UnitReplay);
        Run("multitick grenade events", Events);
        Run("hitch and backlog", Hitch);
        Run("grenade range preview", GrenadePreview);
        Run("game over", GameOver);
        Run("crates and healing", Supplies);
        Run("arena progression", () =>
        {
            foreach (int seed in new[] { 42, 43, 9, 88, 97, 100, 101, 2026 }) Arena(seed);
        });
        Run("fractional frames and speed changes", MixedFrames);
        Run("soldier path and vehicle crew", Movement);
        Run("repath with separation", Repath);
        Run("last driver", LastDriver);
        Run("jeep four seats and boarding", JeepCrew);
        Run("vehicle speeds", VehicleSpeeds);
        Run("ambulance four seats", AmbulanceSeats);
        Run("ambulance crew healing", CrewHealing);
        Run("jeep selection and drive replay", JeepDrive);
        Run("vehicle orders survive selection changes", VehicleOrderPersists);
        Run("hold fire is silent", HoldFire);
        Run("limited ammo", LimitedAmmo);
        Run("stop order", StopOrder);
        Run("attack move", AttackMove);
        Run("squad command replay", () => Check(TacticalTrace().SequenceEqual(TacticalTrace()), "tactical replay"));
        Run("double click and control groups", SelectionShortcuts);
        Run("grenade stock", GrenadeStock);
        Run("day night clock", DayNightClock);
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await Restart();
            GD.Print("PASS scene restart and HUD");
            _passed++;
        }
        catch (Exception error) { GD.PrintErr($"FAIL scene restart: {error}"); _failed++; }
        GD.Print($"RESULT pass={_passed} fail={_failed}");
        GetTree().Quit(_failed == 0 ? 0 : 1);
    }

    private void Run(string name, Action test)
    {
        try { test(); _passed++; GD.Print($"PASS {name}"); }
        catch (Exception e) { _failed++; GD.PrintErr($"FAIL {name}: {e}"); }
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    private static Zombie AddZombie(Battle b, Vector2 p)
    {
        var z = new Zombie(p, ZombieKind.Normal, b.Waves.StatsFor(ZombieKind.Normal), 0);
        b.Zombies.Add(z);
        return z;
    }

    private void Repath()
    {
        var b = NewBattle();
        // v0.9, seed 42: öncü kendi hücre merkezine geri dönerken takipçi onu ileri itiyor.
        var first = AddZombie(b, new(92.0727f, 907.9277f));
        var second = AddZombie(b, new(80.05173f, 919.9483f));
        for (int i = 0; i < 180; i++)
        {
            b.Step();
            Check(_map.Walkable(first.Position) && _map.Walkable(second.Position), "wall penetration");
        }
        Check(first.Position.DistanceTo(new(92, 908)) > 120 && second.Position.DistanceTo(new(80, 920)) > 120,
            $"stalled at {first.Position}, {second.Position}");
    }

    private void LastDriver()
    {
        var b = NewBattle();
        b.Queue(new(OrderKind.ToggleBoard));
        b.Step();
        var driver = b.Heal.Driver!;
        b.Soldiers.Clear();
        var z = AddZombie(b, b.Heal.Position + new Vector2(120, 0));
        for (int i = 0; i < 150; i++) b.Step();
        Check(z.Target == driver && driver.Hp < 100 && !b.GrenadeReady, "no pressure on last driver");
        for (int i = 0; i < 600 && !b.SquadDown; i++) b.Step();
        Check(b.SquadDown && b.Heal.Driver == null, "driver immortal");
    }

    // Durumun ve olayların ham sayısal değerlerini karşılaştır. Ondalık yuvarlama yok.
    private static void Record(BinaryWriter w, Battle b)
    {
        void Point(Vector2 v) { w.Write(v.X); w.Write(v.Y); }
        void Body(Unit unit)
        {
            Point(unit.Position); w.Write(unit.Hp); w.Write(unit.Facing);
            w.Write(unit.Waypoints.Count);
            foreach (var p in unit.Waypoints) Point(p);
        }
        w.Write(b.Tick); w.Write(b.Kills); w.Write(b.Waves.Wave); w.Write(b.Waves.ToSpawn);
        w.Write(b.Waves.BreatherLeft); w.Write(b.GrenadeCooldownLeft); w.Write(b.OverdriveLeft);
        w.Write(b.Heal.Stock);
        foreach (var v in b.Vehicles)
        {
            Point(v.Position); w.Write(v.Facing); w.Write(v.CurrentSpeed);
            w.Write(v.Waypoints.Count);
            foreach (var p in v.Waypoints) Point(p);
            w.Write(v.Crew.Count);
            foreach (var c in v.Crew) { Body(c); w.Write(c.Id); }
        }
        w.Write(b.Soldiers.Count);
        foreach (var s in b.Soldiers)
        {
            Body(s); w.Write((int)s.Role); Point(s.SlotOffset); w.Write(s.FireCooldown); w.Write(s.BoardTarget?.Index ?? -1);
            w.Write((int)s.Stance); w.Write(s.Ammo); w.Write(s.AttackMove);
        }
        w.Write(b.Zombies.Count);
        foreach (var z in b.Zombies)
        {
            Body(z); w.Write((int)z.Kind); w.Write(z.RepathTimer); w.Write(z.RamCooldown); Point(z.Knockback);
            w.Write(z.Target == null ? -1 : z.Target.Id);
        }
        w.Write(b.Crates.Count);
        foreach (var c in b.Crates) { Point(c.Position); w.Write((int)c.Kind); w.Write(c.Age); }
        w.Write(b.Grenades.Count);
        foreach (var g in b.Grenades) { Point(g.From); Point(g.To); w.Write(g.Age); }
        w.Write(b.Events.Count);
        foreach (var e in b.Events) { w.Write((int)e.Kind); Point(e.Position); Point(e.Direction); w.Write(e.Strength); }
    }

    private static byte[] Snapshot(Battle b)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        Record(writer, b);
        return stream.ToArray();
    }

    private Battle Scripted(int seed)
    {
        Battle b = NewBattle(seed);
        b.Queue(new(OrderKind.Grenade, new(750, 630)), 540);
        b.Queue(new(OrderKind.ToggleBoard), 15);
        b.Queue(new(OrderKind.Drive, new(760, 600)), 15);
        b.Queue(new(OrderKind.Move, new(700, 590)), 40);
        b.Queue(new(OrderKind.ToggleBoard), 200);
        b.Queue(new(OrderKind.Move, new(550, 400)), 720);
        b.Queue(new(OrderKind.Grenade, new(500, 350)), 1250);
        b.Queue(new(OrderKind.Move, new(675, 635)), 1580);
        return b;
    }

    private byte[] Trace(int fps, int speed, int seed)
    {
        var b = Scripted(seed);
        var clock = new SimulationClock();
        clock.SetSpeed(speed);
        using var trace = new MemoryStream();
        using var writer = new BinaryWriter(trace);
        int events = 0;
        bool Tick()
        {
            bool more = b.Step();
            Record(writer, b);
            events += b.Events.Count;
            return more;
        }
        const int duration = 48;
        Func<bool> step = Tick;
        for (int i = 0; i < fps * duration / speed; i++) clock.Advance(1d / fps, step);
        Check(b.Tick == duration * 60 && b.Commands.Count == 0 && clock.DiscardedTicks == 0 && clock.Backlog == 0, "time mismatch");
        Check(events > 20 && b.Kills > 0, "empty scenario");
        GD.Print($"TRACE seed={seed} fps={fps} speed={speed} ticks={b.Tick} wave={b.Waves.Wave} kills={b.Kills} events={events}");
        return trace.ToArray();
    }

    private void PauseOrders()
    {
        var b = NewBattle();
        var clock = new SimulationClock();
        clock.SetSpeed(4);
        clock.Advance(1d / 480, b.Step);
        clock.ToggleTactical();
        var before = Snapshot(b);
        b.Queue(new(OrderKind.ToggleBoard));
        b.Queue(new(OrderKind.Drive, new(800, 650)));
        b.Queue(new(OrderKind.Move, new(750, 590)));
        b.Queue(new(OrderKind.Grenade, new(720, 580)));
        clock.Advance(60, b.Step);
        clock.ToggleMenu();
        clock.SetSpeed(8);
        clock.ToggleTactical();
        Check(clock.TacticalPause && !clock.CanOrder && clock.Speed == 4, "menu bypass");
        clock.Advance(60, b.Step);
        clock.ToggleMenu();
        Check(clock.TacticalPause && clock.CanOrder && clock.Alpha == 0.5f, "lost paused state");
        Check(before.SequenceEqual(Snapshot(b)) && b.Commands.Count == 4, "advanced while paused");
        clock.ToggleTactical();
        clock.Advance(1d / 480, b.Step);
        Check(b.Tick == 1 && b.Heal.HasDriver && b.Heal.Moving && b.Commands.Count == 0, "driver order");
        Check(b.Soldiers.All(s => s.Waypoints.Count > 0) && b.Grenades.Count == 1, "move or grenade lost");
        var inFlight = Snapshot(b);
        clock.ToggleTactical();
        clock.Advance(20, b.Step);
        Check(inFlight.SequenceEqual(Snapshot(b)), "in-flight state changed");
        clock.ToggleTactical();
        clock.Advance(1d / 60, b.Step);
        Check(b.Tick == 5 && b.Heal.HasDriver && b.Grenades.Count == 1, "replayed orders");
    }

    private void Pointer()
    {
        // v0.12: yönlendirme sağ tıkla ve yalnızca seçili askerlere
        var b = NewBattle();
        var selection = new UnitSelection();
        selection.SelectAll(b);
        var mouse = new PointerOrders();
        Check(mouse.Begin(b, new(600, 600), true, selection), "no order for selection");
        for (int i = 1; i <= 200; i++) mouse.Motion(b, new(600 + i, 600), true);
        mouse.Release(b, MouseButton.Right, true);
        Check(b.Commands.Count == 1 && !b.SquadPath().Any(), "drag should queue exactly one route");
        b.Step();
        Check(b.SquadPath().Last() == new Vector2(800, 600), "wrong paused target");
        Check(new PointerOrders().Begin(b, new(500, 500), false, new UnitSelection()) == false && b.Commands.Count == 0,
            "order without selection");
    }

    // ---------- Araçlar: Jeep, hızlar, ambulans koltukları ve içeride tedavi ----------

    private Vector2I NearCell(Vector2I from, int minDist)
    {
        for (int r = minDist; r < 8; r++)
        for (int dy = -r; dy <= r; dy++)
        for (int dx = -r; dx <= r; dx++)
        {
            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
            var c = from + new Vector2I(dx, dy);
            if (_map.Walkable(c) && _map.Walkable(c + Vector2I.Right) && _map.Walkable(c + Vector2I.Down)) return c;
        }
        throw new InvalidOperationException("no free cell");
    }

    private (Battle B, Jeep J) JeepBattle()
    {
        var b = NewBattle();
        b.Heal.Position = b.Heal.PreviousPosition = b.SquadCenter() + new Vector2(0, 9 * T);   // ambulans uzakta
        var jeep = b.AddJeep(NearCell(new Vector2I(11, 12), 1));
        return (b, jeep);
    }

    private void JeepCrew()
    {
        var (b, jeep) = JeepBattle();
        Check(jeep.Index == 1 && b.Vehicles.Count == 2 && Vehicle.Capacity == 4, "jeep registration");
        b.Queue(BattleOrder.Board(new[] { 0, 1, 2, 3 }, Array.Empty<int>()));
        b.Step();
        Check(jeep.Crew.Count == 4 && b.Soldiers.Count == 0 && b.SoldierCount == 4 && !b.SquadDown && !b.Heal.HasDriver
              && jeep.Crew.All(c => c.Riding == jeep && c.Position == jeep.Position) && jeep.Driver!.Id == 0, "four soldiers in jeep");
        var extra = new Soldier(9, jeep.Position, Vector2.Zero, 100, SoldierRole.Rifleman);
        b.Soldiers.Add(extra);
        Check(!b.Embark(extra, jeep) && jeep.Crew.Count == 4, "fifth seat");
        b.Soldiers.Remove(extra);

        b.Queue(BattleOrder.Board(Array.Empty<int>(), new[] { jeep.Index }));
        b.Step();
        Check(!jeep.HasDriver && b.Soldiers.Count == 4 && b.Soldiers.All(s => s.Riding == null && _map.Walkable(s.Position)
              && s.Position.DistanceTo(jeep.Position) >= jeep.Body - 1f), "unload");
        Check(b.Soldiers.Select(s => s.Position).Distinct().Count() == 4, "crew unloaded on top of each other");

        // Uzaktaki askerler yürüyerek biner; seçim yokken E yalnızca yakındakileri bindirir
        jeep.Position = jeep.PreviousPosition = b.SquadCenter() + new Vector2(5 * T, 0);
        if (!_map.Walkable(jeep.Position)) jeep.Position = jeep.PreviousPosition = CellCenter(NearCell(new Vector2I(11, 12), 4));
        b.Queue(BattleOrder.Board(Array.Empty<int>(), Array.Empty<int>()));
        b.Step();
        Check(jeep.Crew.Count == 0 && b.Soldiers.All(s => s.BoardTarget == null), "far soldiers boarded without selection");
        b.Queue(BattleOrder.Board(new[] { 1, 2 }, Array.Empty<int>()));
        for (int t = 0; t < 600 && jeep.Crew.Count < 2; t++) b.Step();
        Check(jeep.Crew.Select(c => c.Id).OrderBy(i => i).SequenceEqual(new[] { 1, 2 }) && b.Soldiers.Count == 2, "walking boarders");
    }

    private void VehicleSpeeds()
    {
        float walk = Battle.SoldierSpeed;
        Check(Jeep.DriveSpeed / walk is >= 1.35f and <= 1.45f && HealStation.DriveSpeed / walk is >= 1.25f and <= 1.30f, "speed ratios");
        float Drive(Vehicle v)
        {
            v.Crew.Add(new Soldier(0, v.Position, Vector2.Zero, 100, SoldierRole.Rifleman));
            v.Waypoints.Add(v.Position + new Vector2(5000, 0));
            Vector2 start = v.Position;
            for (int t = 0; t < 120; t++) v.UpdateMovement(SimulationClock.StepSeconds);
            return v.Position.DistanceTo(start);
        }
        float jeep = Drive(new Jeep(1, Vector2.Zero)), van = Drive(new HealStation(Vector2.Zero));
        var soldier = new Soldier(0, Vector2.Zero, Vector2.Zero, 100, SoldierRole.Rifleman);
        soldier.Waypoints.Add(new Vector2(5000, 0));
        for (int t = 0; t < 120; t++) soldier.FollowWaypoints(walk, SimulationClock.StepSeconds);
        float feet = soldier.Position.Length();
        Check(jeep > van && van > feet && Mathf.IsEqualApprox(jeep, 2 * Jeep.DriveSpeed) && Mathf.IsEqualApprox(feet, 2 * walk),
            $"speed order jeep={jeep} ambulance={van} walk={feet}");
    }

    private void AmbulanceSeats()
    {
        var b = NewBattle();
        b.Queue(BattleOrder.Board(new[] { 0, 1, 2, 3 }, Array.Empty<int>()));
        b.Step();
        Check(b.Heal.Crew.Count == 4 && b.Soldiers.Count == 0 && b.SoldierCount == 4, "four soldiers in ambulance");
        var extra = new Soldier(9, b.Heal.Position, Vector2.Zero, 100, SoldierRole.Rifleman);
        Check(!b.Embark(extra, b.Heal), "fifth ambulance seat");
        // Eski E akışı (arena) tek sürücüyü korur
        var legacy = NewBattle();
        legacy.Queue(new(OrderKind.ToggleBoard));
        legacy.Step();
        Check(legacy.Heal.Crew.Count == 1 && legacy.Soldiers.Count == 3, "legacy toggle board");
    }

    private void CrewHealing()
    {
        // Duruyor: tek kişi iyileşmez, iki kişide en yaralı iyileşir
        var b = NewBattle();
        var s = b.Soldiers.ToArray();
        b.Embark(s[0], b.Heal);
        s[0].Hp = 40f;
        for (int t = 0; t < 30; t++) b.Step();
        Check(s[0].Hp == 40f && !b.Heal.CrewHealing, "single parked crew healed");
        b.Embark(s[1], b.Heal);
        s[1].Hp = 70f;
        float stock = b.Heal.Stock;
        b.Step();
        Check(b.Heal.CrewHealing && b.Heal.Patient == s[0] && s[0].Hp > 40f && s[1].Hp == 70f
              && Math.Abs((stock - b.Heal.Stock) - (s[0].Hp - 40f)) < 1e-3f, "parked pair: most wounded only");
        for (int t = 0; t < 59; t++) b.Step();
        Check(Math.Abs(s[0].Hp - 65f) < 0.01f && s[1].Hp == 70f, "parked healing rate");

        // Hareket halinde: iki kişi yetmez, üç kişide iyileşir
        var target = b.Heal.Position + new Vector2(-6 * T, 0);
        if (!_map.Walkable(target)) target = CellCenter(NearCell(WorldToCell(b.Heal.Position), 5));
        b.Queue(new(OrderKind.Drive, target));
        float before = s[0].Hp;
        int movingTicks = 0;
        for (int t = 0; t < 40; t++)
        {
            b.Step();
            if (!b.Heal.Moving) continue;
            movingTicks++;
            Check(!b.Heal.CrewHealing, "moving pair healed");
        }
        Check(movingTicks > 20 && s[0].Hp == before, "moving pair");
        b.Embark(s[2], b.Heal);
        s[2].Hp = 20f;
        b.Queue(new(OrderKind.Drive, b.Heal.Position + new Vector2(6 * T, 0)));
        bool healedWhileMoving = false;
        for (int t = 0; t < 40; t++)
        {
            b.Step();
            if (b.Heal.Moving && b.Heal.CrewHealing) healedWhileMoving |= b.Heal.Patient == s[2];
        }
        Check(healedWhileMoving && s[2].Hp > 20f && b.Heal.Crew.Count == 3, "moving trio");
    }

    private void JeepDrive()
    {
        byte[] Play()
        {
            var (b, jeep) = JeepBattle();
            var sel = new UnitSelection();
            var mouse = new PointerOrders();
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            Vector2 van = b.Heal.Position;
            b.Queue(BattleOrder.Board(new[] { 0, 1 }, Array.Empty<int>()));
            b.Step();
            Check(jeep.Crew.Count == 2, "two in jeep");
            sel.Click(b, IsoMath.Iso(jeep.Position) - new Vector2(0, 8), Feet, IsoMath.Iso(b.Heal.Position));
            Check(sel.IsSelected(jeep) && sel.SelectedVehicleIds.SequenceEqual(new[] { jeep.Index }) && sel.SelectedSoldierIds.Count == 0, "jeep click");
            Vector2 target = CellCenter(NearCell(new Vector2I(11, 12), 5));
            Check(mouse.Begin(b, target, false, sel), "jeep order");
            mouse.Release(b, MouseButton.Right, false);
            Check(b.Commands.Count == 1, "one drive order");
            for (int t = 0; t < 360; t++) { b.Step(); Record(w, b); }
            Check(jeep.Position.DistanceTo(target) < 1f && b.Heal.Position == van && jeep.Crew.All(c => c.Position == jeep.Position), "jeep drive");
            // Boş Jeep seçilemez
            b.Queue(BattleOrder.Board(Array.Empty<int>(), new[] { jeep.Index }));
            b.Step();
            sel.Prune(b);
            sel.Click(b, IsoMath.Iso(jeep.Position) - new Vector2(0, 8), Feet, IsoMath.Iso(b.Heal.Position));
            Check(!sel.VehicleSelected, "empty jeep selected");
            return stream.ToArray();
        }
        Check(Play().SequenceEqual(Play()), "jeep replay");
    }

    private void VehicleOrderPersists()
    {
        var (b, jeep) = JeepBattle();
        var sel = new UnitSelection();
        var mouse = new PointerOrders();
        b.Queue(BattleOrder.Board(new[] { 0, 1 }, Array.Empty<int>()));
        b.Step();
        Soldier walker = b.Soldiers[0];
        b.Embark(b.Soldiers[1], b.Heal);
        Check(jeep.Crew.Count == 2 && b.Heal.Crew.Count == 1 && b.Soldiers.Count == 1, "crew setup");

        Vector2 jeepGoal = CellCenter(NearCell(new Vector2I(11, 12), 5));
        Vector2 vanGoal = CellCenter(NearCell(WorldToCell(b.Heal.Position), 3));
        sel.Click(b, IsoMath.Iso(jeep.Position) - new Vector2(0, 8), Feet, IsoMath.Iso(b.Heal.Position));
        Check(mouse.Begin(b, jeepGoal, false, sel), "jeep order");
        mouse.Release(b, MouseButton.Right, false);
        sel.Click(b, IsoMath.Iso(b.Heal.Position) - new Vector2(0, 10), Feet, IsoMath.Iso(b.Heal.Position));
        Check(sel.IsSelected(b.Heal) && !sel.IsSelected(jeep), "ambulance selected instead");
        Check(mouse.Begin(b, vanGoal, false, sel), "ambulance order");
        mouse.Release(b, MouseButton.Right, false);
        for (int t = 0; t < 20; t++) b.Step();
        Check(jeep.Moving && jeep.Waypoints.Count > 0 && b.Heal.Waypoints.Count > 0, "both vehicles moving");

        // Boşluğa tık seçimi temizler; araçlar yoluna devam eder
        sel.Click(b, new Vector2(-99999, -99999), Feet, IsoMath.Iso(b.Heal.Position));
        sel.Prune(b);
        Check(!sel.Any, "selection cleared");
        int before = jeep.Waypoints.Count;
        for (int t = 0; t < 20; t++) b.Step();
        Check(jeep.Moving && jeep.Waypoints.Count > 0 && jeep.Waypoints.Count <= before, "jeep stopped after clearing selection");

        // Başka bir birim seçilip yönlendirilince de araçlar etkilenmez
        sel.Click(b, Feet(walker), Feet, IsoMath.Iso(b.Heal.Position));
        Check(sel.SelectedSoldierIds.SequenceEqual(new[] { walker.Id }) && !sel.VehicleSelected, "soldier selected");
        Check(mouse.Begin(b, walker.Position + new Vector2(2 * T, 0), false, sel), "soldier order");
        mouse.Release(b, MouseButton.Right, false);
        for (int t = 0; t < 600 && (jeep.Waypoints.Count > 0 || b.Heal.Waypoints.Count > 0); t++) b.Step();
        Check(jeep.Position.DistanceTo(jeepGoal) < 1f && b.Heal.Position.DistanceTo(vanGoal) < 1f, "vehicles reached their goals");
    }

    // ---------- v0.14: ateş kuralı, mermi, dur, saldırarak ilerle, hızlı seçim ----------

    private static int[] Ids(Battle b) => [.. b.Soldiers.Select(s => s.Id)];

    /// <summary>Yalnızca verilen zombi kalsın (arena dalgası testi bozmasın).</summary>
    private static void Isolate(Battle b, Zombie z) => b.Zombies.RemoveAll(x => x != z);

    private static Soldier? Shooter(Battle b, BattleEvent e) =>
        e.Kind == BattleEventKind.Shot ? b.Soldiers.Find(s => s.Position == e.Position) : null;

    private void HoldFire()
    {
        var b = NewBattle();
        var z = AddZombie(b, b.SquadCenter() + new Vector2(3.5f * T, 0));
        z.Hp = 1e6f;
        b.Queue(BattleOrder.SetStance(Ids(b), FireStance.HoldFire));
        int shots = 0, noise = 0;
        for (int t = 0; t < 120; t++)
        {
            b.Step();
            Isolate(b, z);
            shots += b.Events.Count(e => e.Kind == BattleEventKind.Shot);
            noise += b.Noises.Count(n => n.Kind is NoiseKind.Rifle or NoiseKind.Shotgun or NoiseKind.Sniper);
        }
        Check(b.Soldiers.All(s => s.Stance == FireStance.HoldFire) && shots == 0 && noise == 0 && z.Hp == 1e6f, "hold fire shot");

        b.Queue(BattleOrder.SetStance(new[] { 2 }, FireStance.FireAtWill));
        var shooters = new HashSet<int>();
        for (int t = 0; t < 180; t++)
        {
            b.Step();
            Isolate(b, z);
            foreach (var e in b.Events) if (Shooter(b, e) is Soldier s) shooters.Add(s.Id);
            noise += b.Noises.Count(n => n.Kind is NoiseKind.Rifle or NoiseKind.Sniper);
        }
        Check(shooters.SetEquals(new[] { 2 }) && noise == 0 && z.Hp < 1e6f, "only fire-at-will soldier shoots");
    }

    private void LimitedAmmo()
    {
        var arena = NewBattle();
        Check(arena.Soldiers.All(s => s.Ammo == -1 && s.CanFire), "arena ammo must stay unlimited");

        var b = NewBattle();
        b.UseLimitedAmmo();
        Check(b.Soldiers.Select(s => s.Ammo).SequenceEqual(new[] { 90, 90, 32, 24 }), "start ammo");
        var z = AddZombie(b, b.SquadCenter() + new Vector2(2.5f * T, 0));
        z.Hp = 1e6f;
        b.Queue(BattleOrder.SetStance(new[] { 0, 1, 3 }, FireStance.HoldFire));   // yalnızca pompalı ateş eder
        Soldier gun = b.Soldiers[2];
        gun.Ammo = 3;
        int shots = 0, noisesAfterEmpty = 0;
        for (int t = 0; t < 600; t++)
        {
            bool empty = gun.Ammo == 0;
            b.Step();
            Isolate(b, z);
            int now = b.Events.Count(e => e.Kind == BattleEventKind.Shot);
            shots += now;
            if (empty) noisesAfterEmpty += now + b.Noises.Count(n => n.Kind == NoiseKind.Shotgun);
        }
        Check(shots == 3 && gun.Ammo == 0 && !gun.CanFire && noisesAfterEmpty == 0, $"ammo stop shots={shots} ammo={gun.Ammo}");
        Check(b.Soldiers.Where(s => s != gun).All(s => s.Ammo == RoleStats.StartAmmo(s.Role)), "held soldiers spent ammo");

        // Arena dalgası sınırsız mermiyle aynı akışı izler
        var a = NewBattle();
        for (int t = 0; t < 1800; t++) a.Step();
        Check(a.Soldiers.All(s => s.Ammo == -1) && a.Kills > 0, "arena wave");
    }

    private void StopOrder()
    {
        var b = NewBattle();
        b.Embark(b.Soldiers[3], b.Heal);
        Vector2 far = b.SquadCenter() + new Vector2(-6 * T, 0);
        b.Queue(BattleOrder.MoveUnits(new[] { 0, 1, 2 }, far));
        b.Queue(new(OrderKind.Drive, b.Heal.Position + new Vector2(-6 * T, 2 * T)));
        for (int t = 0; t < 20; t++) b.Step();
        Check(b.Soldiers.All(s => s.Waypoints.Count > 0) && b.Heal.Waypoints.Count > 0, "orders running");
        b.Queue(BattleOrder.Stop(new[] { 0, 1 }, new[] { b.Heal.Index }));
        b.Step();
        Vector2 p0 = b.Soldiers[0].Position, van = b.Heal.Position;
        for (int t = 0; t < 30; t++) b.Step();
        Check(b.Soldiers[0].Waypoints.Count == 0 && b.Soldiers[1].Waypoints.Count == 0 && b.Soldiers[0].Position.DistanceTo(p0) < 8f,
            "stopped soldiers moved");   // yalnızca ayrışma itmesi (30 adım yürüyüş ~60 birim olurdu)
        Check(b.Heal.Waypoints.Count == 0 && b.Heal.Position.DistanceTo(van) < 0.01f && !b.Heal.Moving, "stopped vehicle moved");
        Check(b.Soldiers[2].Waypoints.Count > 0 || b.Soldiers[2].Position.DistanceTo(far) < 2 * T, "unselected soldier stopped");
    }

    private void AttackMove()
    {
        // Düz yürüyüş: zombi menzildeyken de yürür. Saldırarak ilerle: durup çatışır, temizlenince devam eder.
        float Moved(bool attack, FireStance stance, int ammo, out Battle b, out Zombie z)
        {
            b = NewBattle();
            b.UseLimitedAmmo();
            Soldier s = b.Soldiers[0];
            s.Ammo = ammo;
            b.Queue(BattleOrder.SetStance(new[] { 1, 2, 3 }, FireStance.HoldFire));
            b.Queue(BattleOrder.SetStance(new[] { 0 }, stance));
            // Görüşü açık bir zombi yeri ve ters yönde yürünebilir bir hedef
            Vector2 zp = s.Position, goal = s.Position;
            for (int k = 0; k < 16; k++)
            {
                Vector2 dir = Vector2.Right.Rotated(k * Mathf.Tau / 16f);
                Vector2 near = s.Position + dir * 3.5f * T, away = s.Position - dir * 5f * T;
                if (!_map.Walkable(near) || !_map.LineOfSight(s.Position, near) || !_map.Walkable(away) || !_map.LineOfSight(s.Position, away)) continue;
                zp = near; goal = away; break;
            }
            Check(zp != s.Position, "no open test lane");
            z = AddZombie(b, zp);
            z.Hp = 1e6f;
            b.Queue(attack ? BattleOrder.AttackMove(new[] { 0 }, goal) : BattleOrder.MoveUnits(new[] { 0 }, goal));
            b.Step();
            Vector2 start = s.Position;
            for (int t = 0; t < 20; t++) { b.Step(); Isolate(b, z); }
            return s.Position.DistanceTo(start);
        }
        Check(Moved(false, FireStance.FireAtWill, 90, out _, out _) > 20f, "plain move halted");
        Check(Moved(true, FireStance.HoldFire, 90, out _, out _) > 20f, "hold fire attack-move halted");
        Check(Moved(true, FireStance.FireAtWill, 0, out _, out _) > 20f, "empty attack-move halted");
        float held = Moved(true, FireStance.FireAtWill, 90, out var battle, out var zombie);
        Soldier soldier = battle.Soldiers[0];
        Check(held < 1f && soldier.AttackMove && soldier.Waypoints.Count > 0 && soldier.Ammo < 90, $"attack-move did not engage moved={held}");
        battle.Zombies.Clear();
        for (int t = 0; t < 600 && soldier.Waypoints.Count > 0; t++) { battle.Step(); battle.Zombies.Clear(); }
        Check(soldier.Waypoints.Count == 0 && !soldier.AttackMove && soldier.Position.DistanceTo(soldier.PreviousPosition) < 1f, "attack-move did not resume");
    }

    private byte[] TacticalTrace()
    {
        var b = NewBattle(7);
        b.UseLimitedAmmo();
        using var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        var z = AddZombie(b, b.SquadCenter() + new Vector2(0, 4 * T));
        b.Queue(BattleOrder.SetStance(new[] { 1 }, FireStance.HoldFire), 5);
        b.Queue(BattleOrder.AttackMove(new[] { 0, 2 }, b.SquadCenter() + new Vector2(-6 * T, 0)), 10);
        b.Queue(BattleOrder.Stop(new[] { 2 }, Array.Empty<int>()), 90);
        b.Queue(BattleOrder.SetStance(new[] { 1 }, FireStance.FireAtWill), 150);
        for (int t = 0; t < 360; t++) { b.Step(); Record(w, b); }
        return stream.ToArray();
    }

    private void SelectionShortcuts()
    {
        var b = NewBattle();
        var sel = new UnitSelection();
        Check(sel.DoubleClick(b, Feet(b.Soldiers[2]) - new Vector2(0, 10), Feet) && sel.SelectedSoldierIds.Count == 4, "double click squad");
        sel.Clear();
        Check(!sel.DoubleClick(b, new Vector2(-99999, 0), Feet) && !sel.Any, "double click on empty");

        sel.Click(b, Feet(b.Soldiers[0]) - new Vector2(0, 10), Feet, IsoMath.Iso(b.Heal.Position));
        sel.Click(b, Feet(b.Soldiers[3]) - new Vector2(0, 10), Feet, IsoMath.Iso(b.Heal.Position), additive: true);
        sel.AssignGroup(0);
        sel.Click(b, Feet(b.Soldiers[1]) - new Vector2(0, 10), Feet, IsoMath.Iso(b.Heal.Position));
        sel.AssignGroup(1);
        sel.Clear();
        Check(sel.RecallGroup(b, 0) && sel.SelectedSoldierIds.SequenceEqual(new[] { 0, 3 }), "group 1");
        Check(sel.RecallGroup(b, 1) && sel.SelectedSoldierIds.SequenceEqual(new[] { 1 }), "group 2");
        Check(!sel.RecallGroup(b, 2) && sel.SelectedSoldierIds.SequenceEqual(new[] { 1 }), "empty group changed selection");

        // Gruptaki asker araca binince grup aracı seçer; ölen asker düşer
        b.Embark(b.Soldiers.First(s => s.Id == 3), b.Heal);
        Check(sel.RecallGroup(b, 0) && sel.SelectedSoldierIds.SequenceEqual(new[] { 0 }) && sel.IsSelected(b.Heal), "group with rider");
        b.SoldierById(1)!.Hp = 0;
        Check(!sel.RecallGroup(b, 1), "dead group recalled");
    }

    private void DayNightClock()
    {
        // Arena: döngü kapalı, sabit gündüz ve ışık algıyı değiştirmez
        var arena = NewBattle();
        for (int t = 0; t < 600; t++) arena.Step();
        Check(!arena.DayNight && arena.Phase == DayPhase.Day && arena.Darkness == 0f && arena.Hour == 12f && arena.Day == 1, "arena clock");
        Check(arena.VisionScale(false) == 1f && arena.VisionScale(true) == 1f && !arena.LightActive(arena.Soldiers[0]), "arena vision");

        // Saat yalnızca adımdan türer: 1 oyun saati = 720 sn / 24 = 30 gerçek sn = 1800 adım
        var a = NewBattle(); var b = NewBattle();
        a.UseDayNight(); b.UseDayNight();
        Check(a.Hour == Battle.DefaultStartHour && a.Phase == DayPhase.Day && a.Day == 1, "start 07:00");
        int hourTicks = (int)Math.Round(Battle.DayLengthSeconds / 24 * SimulationClock.Hz);
        for (int t = 0; t < hourTicks; t++) { a.Step(); b.Step(); a.Zombies.Clear(); b.Zombies.Clear(); }
        Check(Math.Abs(a.Hour - 8f) < 1e-3f && a.Hour == b.Hour && a.Darkness == b.Darkness, $"clock replay {a.Hour}");

        // Evreler ve gün dönümü (başlangıç saatiyle)
        DayPhase PhaseAt(float h) { var c = NewBattle(); c.UseDayNight(h); return c.Phase; }
        Check(PhaseAt(4.9f) == DayPhase.Night && PhaseAt(5.5f) == DayPhase.Dawn && PhaseAt(12f) == DayPhase.Day
              && PhaseAt(19f) == DayPhase.Dusk && PhaseAt(21f) == DayPhase.Night, "phases");
        var late = NewBattle();
        late.UseDayNight(23.5f);
        float prev = late.Darkness;
        for (int t = 0; t < hourTicks; t++) { late.Step(); late.Zombies.Clear(); }
        Check(late.Day == 2 && Math.Abs(late.Hour - 0.5f) < 1e-3f && late.Darkness == 1f && prev == 1f, "day rollover");
        var dusk = NewBattle();
        dusk.UseDayNight(18f);
        float last = -1f; bool rising = true;
        for (int t = 0; t < hourTicks * 2; t += 30) { for (int k = 0; k < 30; k++) { dusk.Step(); dusk.Zombies.Clear(); } rising &= dusk.Darkness >= last; last = dusk.Darkness; }
        Check(rising && Math.Abs(last - 1f) < 1e-3f, "dusk fades in");

        // L: seçili askerin feneri kapanır, diğerleri açık kalır
        var l = NewBattle();
        l.Queue(BattleOrder.Lights(new[] { l.Soldiers[1].Id }, Array.Empty<int>(), false));
        l.Step();
        Check(!l.Soldiers[1].LightOn && l.Soldiers[0].LightOn && l.Soldiers[2].LightOn, "lights order");
    }

    private void GrenadeStock()
    {
        var arena = NewBattle();
        Check(arena.GrenadeStock == -1 && arena.Loot == null, "arena grenades limited");
        var b = NewBattle();
        b.UseLimitedGrenades();
        Vector2 target = b.SquadCenter() + new Vector2(3 * T, 0);
        int thrown = 0;
        for (int t = 0; t < 3 * 60 * (int)Battle.GrenadeCooldown && thrown < 3; t++)
        {
            if (b.GrenadeReady) b.Queue(new(OrderKind.Grenade, target));
            b.Step();
            b.Zombies.Clear();
            thrown += b.Events.Count(e => e.Kind == BattleEventKind.GrenadeThrown);
        }
        for (int t = 0; t < 60 * (int)Battle.GrenadeCooldown + 60; t++) { b.Step(); b.Zombies.Clear(); }
        Check(thrown == Battle.StartGrenades && b.GrenadeStock == 0 && !b.GrenadeReady && b.GrenadeCooldownLeft <= 0f, $"grenade stock thrown={thrown}");
    }

    private static Vector2 Feet(Soldier s) => IsoMath.Iso(s.Position);

    private void Selection()
    {
        var b = NewBattle();
        var sel = new UnitSelection();
        Vector2 van = IsoMath.Iso(b.Heal.Position);
        sel.SelectAll(b);
        Check(sel.SelectedSoldierIds.SequenceEqual(new[] { 0, 1, 2, 3 }), "select all");
        // Gövdeye (ayaktan 15 px yukarı) tek tık yalnızca o askeri seçer
        sel.Click(b, Feet(b.Soldiers[2]) - new Vector2(0, 15), Feet, van);
        Check(sel.SelectedSoldierIds.SequenceEqual(new[] { 2 }) && !sel.VehicleSelected, "single click");
        sel.Click(b, Feet(b.Soldiers[1]) - new Vector2(0, 10), Feet, van, additive: true);
        Check(sel.SelectedSoldierIds.SequenceEqual(new[] { 1, 2 }), "shift add");
        sel.Click(b, Feet(b.Soldiers[1]) - new Vector2(0, 10), Feet, van, additive: true);
        Check(sel.SelectedSoldierIds.SequenceEqual(new[] { 2 }), "shift toggle");
        // Boş yere tık seçimi temizler
        sel.Click(b, Feet(b.Soldiers[0]) + new Vector2(0, -400), Feet, van);
        Check(!sel.Any, "empty click must clear");
        // Kutu: 2×2 dizilim izometride elmas olur; 1 ve 2 aynı ekran satırında. İnce yatay şerit yalnızca onları alır.
        Vector2 row = Feet(b.SoldierById(1)!);
        Check(Mathf.IsEqualApprox(row.Y, Feet(b.SoldierById(2)!).Y), "unexpected start layout");
        sel.Box(b, new Rect2(row + new Vector2(-60, -4), new Vector2(80, 8)), Feet, van);
        Check(sel.SelectedSoldierIds.SequenceEqual(new[] { 1, 2 }), "box subset");
        // Ters yönde çizilen kutu (sağ alttan sol üste) da çalışır, sürücüsüz ambulans seçilmez
        Vector2 a = b.Soldiers.Aggregate(new Vector2(-1e9f, -1e9f), (m, s) => m.Max(Feet(s))) + new Vector2(30, 30);
        Vector2 lo = b.Soldiers.Aggregate(new Vector2(1e9f, 1e9f), (m, s) => m.Min(Feet(s))) - new Vector2(30, 30);
        sel.Box(b, new Rect2(a, lo - a), Feet, van);
        Check(sel.SelectedSoldierIds.Count == 4 && !sel.VehicleSelected, "reverse box or empty vehicle selected");
        sel.Click(b, van - new Vector2(0, 12), Feet, van);
        Check(!sel.VehicleSelected, "empty ambulance selected");
    }

    private void SingleOrder()
    {
        var b = NewBattle();
        var start = b.Soldiers.Select(s => s.Position).ToArray();
        var target = new Vector2(760, 520);
        b.Queue(BattleOrder.MoveUnits(new[] { 2 }, target));
        b.Step();
        Check(b.SoldierById(2)!.Waypoints.Count > 0 && b.Soldiers.Where(s => s.Id != 2).All(s => s.Waypoints.Count == 0),
            "order reached unselected soldiers");
        for (int i = 0; i < 60 * 8; i++) b.Step();
        Check(b.SoldierById(2)!.Position.DistanceTo(target) < 1f, "single soldier must stop on the clicked point");
        for (int i = 0; i < 4; i++)
            // Seçili asker yanlarından geçerken yalnızca yumuşak ayrışma (çakışma önleyici) birkaç birim itebilir
            if (b.Soldiers[i].Id != 2) Check(b.Soldiers[i].Waypoints.Count == 0 && b.Soldiers[i].Position.DistanceTo(start[i]) < 8f, "unselected soldier moved");
    }

    private void GroupOrder()
    {
        var b = NewBattle();
        var target = new Vector2(760, 520);
        Vector2 stay = b.SoldierById(1)!.Position;
        b.Queue(BattleOrder.MoveUnits(new[] { 0, 2, 3 }, target));
        for (int i = 0; i < 60 * 8; i++) b.Step();
        var group = new[] { 0, 2, 3 }.Select(id => b.SoldierById(id)!).ToArray();
        Check(group.All(s => s.Position.DistanceTo(target) < Battle.FormationGap), "group did not reach target");
        for (int i = 0; i < group.Length; i++)
        for (int j = i + 1; j < group.Length; j++)
            Check(group[i].Position.DistanceTo(group[j].Position) >= Battle.FormationGap - 1f, "soldiers overlap");
        Check(b.SoldierById(1)!.Waypoints.Count == 0 && b.SoldierById(1)!.Position.DistanceTo(stay) < 8f, "unselected soldier moved");
        // Ölü veya bilinmeyen kimlik emri bozmaz
        b.Queue(BattleOrder.MoveUnits(new[] { 42 }, new Vector2(600, 600)));
        b.Step();
        Check(b.Soldiers.All(s => s.Waypoints.Count == 0), "unknown id moved someone");
    }

    private void VehicleSelection()
    {
        var b = NewBattle();
        var sel = new UnitSelection();
        b.Queue(new(OrderKind.ToggleBoard));
        b.Step();
        Soldier driver = b.Heal.Driver!;
        sel.SelectAll(b);
        Check(!sel.SelectedSoldierIds.Contains(driver.Id), "driver selectable as soldier");
        Vector2 van = IsoMath.Iso(b.Heal.Position);
        sel.Click(b, van - new Vector2(0, 12), Feet, van);
        Check(sel.VehicleSelected && sel.SelectedSoldierIds.Count == 0, "vehicle click");
        var mouse = new PointerOrders();
        var target = new Vector2(820, 640);
        Check(mouse.Begin(b, target, false, sel), "vehicle order");
        mouse.Release(b, MouseButton.Right, false);
        b.Step();
        Check(b.Heal.Moving && b.Soldiers.All(s => s.Waypoints.Count == 0), "only the vehicle should move");
        // Kutu ambulans ve askerleri birlikte seçer; sağ tık ikisine de emir verir
        sel.Box(b, new Rect2(new Vector2(-5000, -5000), new Vector2(10000, 10000)), Feet, IsoMath.Iso(b.Heal.Position));
        Check(sel.VehicleSelected && sel.SelectedSoldierIds.Count == 3, "box with vehicle");
        mouse.Begin(b, new Vector2(700, 560), false, sel);
        mouse.Release(b, MouseButton.Right, false);
        Check(b.Commands.Count == 2, "soldiers and vehicle orders");
        b.Step();
        Check(b.Soldiers.All(s => s.Waypoints.Count > 0), "squad order lost");
        // Sürücü inince ambulans seçimden düşer
        b.Heal.Stop();
        b.Queue(new(OrderKind.ToggleBoard));
        b.Step();
        sel.Prune(b);
        Check(!sel.VehicleSelected && !b.Heal.HasDriver, "vehicle still selected without driver");
    }

    private void UnitReplay()
    {
        byte[] Play(bool changeSelection)
        {
            var b = NewBattle(7);
            var sel = new UnitSelection();
            var mouse = new PointerOrders();
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            for (int tick = 0; tick < 60 * 12; tick++)
            {
                if (tick == 10)
                {
                    sel.Click(b, Feet(b.Soldiers[3]) - new Vector2(0, 12), Feet, IsoMath.Iso(b.Heal.Position));
                    mouse.Begin(b, new Vector2(760, 520), false, sel);
                    // Emir basış anındaki seçimi taşır; sonradan değişen seçim etkilemez
                    if (changeSelection) sel.SelectAll(b);
                    mouse.Release(b, MouseButton.Right, false);
                }
                if (tick == 200) b.Queue(BattleOrder.MoveUnits(new[] { 0, 1 }, new Vector2(520, 700)));
                if (tick == 300) b.Queue(new(OrderKind.Grenade, new Vector2(700, 520)));
                b.Step();
                Record(w, b);
            }
            return stream.ToArray();
        }
        byte[] a = Play(false);
        Check(a.SequenceEqual(Play(false)) && a.SequenceEqual(Play(true)), "unit orders not deterministic");
    }

    private void Events()
    {
        var b = NewBattle();
        var clock = new SimulationClock();
        clock.SetSpeed(8);
        b.Queue(new(OrderKind.Grenade, b.SquadCenter()));
        b.Queue(new(OrderKind.Grenade, b.SquadCenter()));
        int throws = 0, explosions = 0;
        bool Step()
        {
            bool more = b.Step();
            throws += b.Events.Count(e => e.Kind == BattleEventKind.GrenadeThrown);
            explosions += b.Events.Count(e => e.Kind == BattleEventKind.GrenadeExploded);
            return more;
        }
        for (int i = 0; i < 4; i++) clock.Advance(1d / 30, Step);
        Check(throws == 1 && explosions == 1 && b.Soldiers.All(s => s.Hp < 100), "event missing/duplicated or no friendly fire");
    }

    private void Hitch()
    {
        var b = NewBattle();
        var clock = new SimulationClock();
        clock.SetSpeed(8);
        b.Queue(new(OrderKind.ToggleBoard), 40);
        int n = clock.Advance(2, b.Step);
        Check(n == 32 && b.Tick == n && !b.Heal.HasDriver && clock.Backlog == 480 && clock.DiscardedTicks == 448, "hitch policy");
        clock.ToggleTactical();
        Check(clock.Advance(5, b.Step) == 0 && clock.Backlog == 480, "paused debt drained");
        clock.ToggleTactical();
        for (int i = 0; i < 15; i++) clock.Advance(0, b.Step);
        Check(b.Tick == 512 && b.Heal.HasDriver && clock.Backlog == 0, "lost pending ticks or order");
    }

    private void GrenadePreview()
    {
        var b = NewBattle();
        var target = new Vector2(1150, 1150);
        var marker = b.PreviewGrenade(target);
        b.Queue(new(OrderKind.Grenade, target));
        b.Step();
        var g = b.Grenades.Single();
        Check(g.To == marker && Mathf.IsEqualApprox(g.To.DistanceTo(g.From), Battle.GrenadeRange), "preview mismatch");
    }

    private void GameOver()
    {
        var b = NewBattle();
        var clock = new SimulationClock();
        foreach (var s in b.Soldiers) s.Hp = 1;
        b.Queue(new(OrderKind.Grenade, b.SquadCenter()));
        b.Queue(new(OrderKind.ToggleBoard), 200);
        clock.Advance(0.5, b.Step);
        clock.Advance(0.5, b.Step);
        Check(clock.Finished && b.SquadDown && b.Tick is >= 33 and <= 34 && !clock.CanOrder, "did not stop at defeat");
        var end = Snapshot(b);
        b.Queue(new(OrderKind.Move, new(500, 500)));
        clock.ToggleTactical();
        clock.Advance(60, b.Step);
        Check(b.Commands.Count == 0 && end.SequenceEqual(Snapshot(b)), "post-defeat mutation");
    }

    private void Supplies()
    {
        Battle b = NewBattle();
        b.Crates.Add(new(b.SquadCenter(), CrateKind.Ammo));
        b.Crates.Add(new(b.SquadCenter(), CrateKind.Medical));
        b.Step();
        Check(b.Crates.Count == 0 && b.OverdriveLeft > 11 && b.Heal.Stock == 350, "crate pickup");
        b.Soldiers[0].Hp = 50;
        b.Soldiers[0].Position = b.Heal.Position + new Vector2(40, 0);
        for (int i = 0; i < 60; i++) b.Step();
        Check(Math.Abs(b.Soldiers[0].Hp - 75) < .01f && Math.Abs(b.Heal.Stock - 325) < .01f, "healing");
    }

    private void Arena(int seed)
    {
        // Tekrar döngüsü için üst sınır koy, grafik kartının hızına bağlı test oluşturma.
        var b = NewBattle(seed);
        // Burada yol bulmayı izole et. Normal bir manga dördüncü dalgada ölebilir.
        foreach (var s in b.Soldiers) s.Hp = 10000;
        long lastProgress = 0;
        int kills = 0;
        for (int i = 0; i < 60 * 240 && b.Waves.Wave < 6 && !b.SquadDown; i++)
        {
            b.Step();
            if (b.Kills != kills) { kills = b.Kills; lastProgress = b.Tick; }
            Check(b.Tick - lastProgress < 60 * 45, $"seed {seed} no progress in wave {b.Waves.Wave} z={string.Join(",", b.Zombies.Select(z => z.Position))}");
        }
        GD.Print($"ARENA seed={seed} tick={b.Tick} wave={b.Waves.Wave} kills={kills} alive={b.SoldierCount}");
        Check(b.Waves.Wave >= 6, "arena did not progress");
    }

    private void MixedFrames()
    {
        var reference = Scripted(42);
        var actual = Scripted(42);
        var clock = new SimulationClock();
        // Döngü başına 1 saniye gerçek zaman, 3,75 saniye oyun zamanı.
        for (int i = 0; i < 12; i++)
        foreach (int speed in new[] { 1, 8, 4, 2 })
        {
            clock.SetSpeed(speed);
            foreach (double dt in new[] { .009, .016, .045, .05, .06, .01, .06 })
                clock.Advance(dt, actual.Step);
        }
        for (int i = 0; i < 2700; i++) reference.Step();
        Check(actual.Tick == 2700 && Snapshot(actual).SequenceEqual(Snapshot(reference)), "fractional time drift");
    }

    private void Movement()
    {
        var b = NewBattle();
        Vector2 dest = IsoMath.CellCenter(new(11, 18));
        b.Queue(new(OrderKind.Move, dest));
        for (int i = 0; i < 600; i++)
        {
            b.Step();
            Check(b.Soldiers.All(s => _map.Walkable(s.Position)), "soldier crossed wall");
        }
        Check(b.Soldiers.Count == 4 && b.Soldiers.All(s => s.Position.DistanceTo(dest) < 20), "formation");
        b = NewBattle();
        var target = new Vector2(775, 675);
        var start = b.Heal.Position;
        b.Queue(new(OrderKind.Drive, target));
        b.Step();
        Check(b.Heal.Position == start, "empty vehicle moved");
        b.Queue(new(OrderKind.ToggleBoard));
        b.Queue(new(OrderKind.Drive, target));
        for (int i = 0; i < 140; i++) b.Step();
        var driver = b.Heal.Driver;
        Check(driver != null && b.Heal.Position.DistanceTo(target) < 1, "vehicle did not arrive");
        b.Queue(new(OrderKind.ToggleBoard));
        b.Step();
        Check(!b.Heal.HasDriver && b.Soldiers.Contains(driver!), "driver identity");
    }

    private async System.Threading.Tasks.Task Restart()
    {
        SceneTree tree = GetTree();
        // Penceresiz sürücüde varsayılan pencere 64×64. HUD oyun alanını kullanmalı.
        tree.Root.ContentScaleSize = new Vector2I(1280, 720);
        tree.Root.ContentScaleMode = Window.ContentScaleModeEnum.CanvasItems;
        var scene = GD.Load<PackedScene>("res://scenes/Main.tscn");
        var game = scene.Instantiate<Main>();
        tree.Root.AddChild(game);
        tree.CurrentScene = game;
        void KeyDown(Key key)
        {
            using var e = new InputEventKey { Pressed = true, PhysicalKeycode = key };
            game._UnhandledInput(e);
        }
        void Click(Button button)
        {
            foreach (bool down in new[] { true, false })
            {
                using var e = new InputEventMouseButton
                {
                    Position = button.GetGlobalRect().GetCenter(), ButtonIndex = MouseButton.Left, Pressed = down
                };
                tree.Root.PushInput(e, true);
            }
        }

        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        KeyDown(Key.Space);
        var hud = game.GetNode<TimeHud>("HUD/Time");
        var buttons = hud.FindChildren("*", "Button", true, false).Cast<Button>().ToArray();
        Click(buttons.Single(b => b.Text == "8×"));
        Check(game.Clock.Speed == 8 && game.Clock.TacticalPause && game.CurrentBattle.Commands.Count == 0,
            "speed button did not select speed or sent a world order");
        KeyDown(Key.E);
        KeyDown(Key.Escape);
        KeyDown(Key.E);
        KeyDown(Key.Q);
        Check(game.Clock.MenuOpen && game.CurrentBattle.Commands.Count == 1, "menu leaked commands");
        KeyDown(Key.Escape);
        Click(buttons[0]);
        Check(!game.Clock.Paused && game.Clock.Speed == 8, "resume button");
        KeyDown(Key.Space);
        KeyDown(Key.Q);
        var old = game.CurrentBattle;
        KeyDown(Key.R);
        for (int i = 0; i < 10 && (tree.CurrentScene == null || tree.CurrentScene == game); i++)
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        if (tree.CurrentScene is not Main fresh || fresh == game) throw new InvalidOperationException("scene not reloaded");
        Check(fresh.CurrentBattle != old && fresh.CurrentBattle.Commands.Count == 0 && !fresh.Clock.Paused &&
            fresh.Clock.Speed == 1 && fresh.CurrentBattle.SoldierCount == 4 && fresh.CurrentBattle.GrenadeReady &&
            fresh.CurrentBattle.Heal.Stock == 250 && !fresh.CurrentBattle.Heal.HasDriver, "stale state after R");
    }
}
