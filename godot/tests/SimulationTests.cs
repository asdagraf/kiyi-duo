using System;
using System.Linq;
using Godot;

namespace AshesOfOrder.Tests;

// godot-mono --headless --path godot res://tests/SimulationTests.tscn
public partial class SimulationTests : Node
{
    private int _failed;
    private int _passed;
    private readonly WorldMap _map = new();
    private Battle NewBattle(int seed = 42) => new(_map, new(11, 12), new(12, 14), seed);

    public override void _Ready()
    {
        Run("repath with separation", Repath);
        Run("last driver", LastDriver);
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
}
