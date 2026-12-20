using System;
using System.Linq;
using System.IO;
using Godot;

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
        w.Write(b.Heal.Stock); Point(b.Heal.Position); w.Write(b.Heal.Facing); w.Write(b.Heal.CurrentSpeed);
        w.Write(b.Heal.Waypoints.Count);
        foreach (var p in b.Heal.Waypoints) Point(p);
        w.Write(b.Heal.HasDriver);
        if (b.Heal.Driver is Soldier driver) { Body(driver); w.Write((int)driver.Role); }
        w.Write(b.Soldiers.Count);
        foreach (var s in b.Soldiers)
        {
            Body(s); w.Write((int)s.Role); Point(s.SlotOffset); w.Write(s.FireCooldown); w.Write(s == b.Boarding);
        }
        w.Write(b.Zombies.Count);
        foreach (var z in b.Zombies)
        {
            Body(z); w.Write((int)z.Kind); w.Write(z.RepathTimer); w.Write(z.RamCooldown); Point(z.Knockback);
            w.Write(z.Target == null ? -1 : z.Target == b.Heal.Driver ? -2 : b.Soldiers.IndexOf(z.Target));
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
        var b = NewBattle();
        var mouse = new PointerOrders();
        mouse.Begin(b, MouseButton.Left, new(600, 600), true);
        for (int i = 1; i <= 200; i++) mouse.Motion(b, new(600 + i, 600), true);
        mouse.Release(b, MouseButton.Left, true);
        Check(b.Commands.Count == 1 && !b.SquadPath().Any(), "drag should queue exactly one route");
        b.Step();
        Check(b.SquadPath().Last() == new Vector2(800, 600), "wrong paused target");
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
