using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

public partial class CountyBenchmark : Node
{
    private Main game = null!;
    private string? folder;
    private int shot, phase = -1;
    private ulong start, previous;
    private readonly List<double> samples = new();
    private Vector2 origin;
    private int baked, crossings;
    private double slowest;
    private static readonly string[] Names = { "farm", "city", "pan", "zoom", "forest" };
    public override void _Ready()
    {
        ProcessPriority = 10;
        game = GetNode<Main>("Game");
        foreach (var arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--shots=")) folder = arg[8..];
        start = previous = Time.GetTicksUsec();
    }
    public override void _Process(double delta)
    {
        ulong now = Time.GetTicksUsec();
        double t = (now - start) / 1e6;
        if (phase < 0)
        {
            if (t < 1) return;
            using var proc = Process.GetCurrentProcess();
            GD.Print($"START rss={proc.WorkingSet64 >> 20} MiB viewport={GetViewport().GetVisibleRect().Size}");
        }
        else if (phase == Names.Length)
        {
            if (folder != null && shot < 10)
            {
                if (t < .24) return;
                using var image = GetViewport().GetTexture().GetImage();
                string path = Path.Combine(folder, $"{shot + 1:00}-{game.CurrentBattle.Map.County!.Sites[shot].Name}.png");
                if (shot == 9) path = Path.Combine(folder, "10-Redwood County.png");
                if (image.SavePng(path) != Error.Ok) GD.PrintErr("Cannot save " + path);
                if (++shot == 9)
                {
                    game.GetNode<CanvasLayer>("HUD").Visible = true;
                    using var debug = new InputEventKey { PhysicalKeycode = Key.Tab, Pressed = true };
                    using var map = new InputEventKey { PhysicalKeycode = Key.G, Pressed = true };
                    game._Input(debug);
                    game._Input(map);
                }
                else game.Visit(shot);
                start = now;
                return;
            }
            SetProcess(false);
            GetWindow().EmitSignal(Window.SignalName.CloseRequested);
            return;
        }
        else
        {
            double dt = (now - previous) / 1000d;
            previous = now;
            if (phase == 2) game.Camera.Position = origin + new Vector2((float)t * 7200, 0);
            if (phase == 3) game.Camera.SetZoom(.18f + 1.82f * Mathf.Pow(Mathf.Cos((float)t * Mathf.Pi / 1.5f), 2));
            if (phase == 2 && t >= .4 && game.BakedChunks > baked)
            {
                crossings++;
                slowest = Math.Max(slowest, dt);
            }
            baked = game.BakedChunks;
            if (t < .4) return;
            samples.Add(dt);
            if (t < 3.4) return;
            samples.Sort();
            GD.Print($"BENCH {Names[phase]} frames={samples.Count} fps={1000 / Mean():F1} p95ms={samples[(int)(samples.Count * .95)]:F2} maxms={samples[^1]:F2} above16={samples.FindAll(ms => ms > 16.67).Count}");
            if (phase == 2) GD.Print($"PAN new-ground frames={crossings} maxms={slowest:F2}");
            samples.Clear();
        }
        phase++;
        game.Visit(phase switch { 1 or 3 => 1, 4 => 3, _ => 0 });
        if (phase == Names.Length) game.GetNode<CanvasLayer>("HUD").Visible = false;
        game.Camera.SetZoom(phase == 2 ? .45f : .75f);
        origin = game.Camera.Position;
        start = previous = now;
    }
    private double Mean()
    {
        double sum = 0;
        foreach (double dt in samples) sum += dt;
        return sum / samples.Count;
    }
}
