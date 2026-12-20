using System;
using System.Collections.Generic;
using Godot;

namespace AshesOfOrder.Tests;

/// <summary>Gerçek Main sahnesinde bir saniye ısınma, sonra hız başına üç saniye.</summary>
public partial class RenderBenchmark : Node
{
    private Main _game = null!;
    private readonly List<double> _frames = new();
    private int _speed, _peakDebt;
    private long _firstTick;
    private ulong _start, _previous;

    public override void _Ready()
    {
        ProcessPriority = 10; // Önce Main simülasyonu ve HUD'u ilerletir.
        _game = GetNode<Main>("Game");
        _start = _previous = Time.GetTicksUsec();
    }

    public override void _Process(double delta)
    {
        ulong now = Time.GetTicksUsec();
        var battle = _game.CurrentBattle;
        var clock = _game.Clock;
        _frames.Add((now - _previous) / 1000d);
        if (_frames[^1] > 50)
            GD.Print(FormattableString.Invariant($"HITCH tick={battle.Tick} ms={_frames[^1]:F2} kills={battle.Kills}"));
        _previous = now;
        _peakDebt = Math.Max(_peakDebt, clock.Backlog);
        double elapsed = (now - _start) / 1_000_000d;
        if (elapsed < (_speed == 0 ? 1 : 3)) return;

        if (_speed != 0)
        {
            _frames.Sort();
            double p95 = _frames[(int)Math.Ceiling(_frames.Count * 0.95) - 1];
            double tps = (battle.Tick - _firstTick) / elapsed;
            GD.Print(FormattableString.Invariant($"BENCH cap={Engine.MaxFps} speed={_speed} fps={_frames.Count / elapsed:F2} p95ms={p95:F2} maxms={_frames[^1]:F2} tps={tps:F2} peakDebt={_peakDebt} lost={clock.DiscardedTicks} tick={battle.Tick} wave={battle.Waves.Wave}"));
        }

        if (_speed == 8)
        {
            SetProcess(false);
            GetWindow().EmitSignal(Window.SignalName.CloseRequested);
            return;
        }
        _speed = _speed == 0 ? 1 : _speed * 2;
        clock.SetSpeed(_speed);
        _frames.Clear();
        _start = now;
        _firstTick = battle.Tick;
        _peakDebt = 0;
    }
}
