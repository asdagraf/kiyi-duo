using Godot;
using System;
using System.Diagnostics;
using System.Linq;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

public partial class WorldTests : Node
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
    public override async void _Ready()
    {
        try
        {
            var origin = new Vector2(-16000, 12000);
            foreach (float width in new[] { 0f, 0.125f, 2f })
            {
                var edge = new Vector2(width, 1.5f);
                var up = new Vector2(0, -2.4f);
                Check(Main.HasVisibleArea(new[] { origin, origin + edge, origin + edge + up, origin + up })
                    == (width == 2f), "ambulance side at large coordinates");
            }
            FacadeOrder();
            RoadFixtures();
            var baseline = Run(42);
            var copy = CountyGenerator.Generate(42);
            Check(baseline.Tiles.SequenceEqual(copy.Tiles) && baseline.Zones.SequenceEqual(copy.Zones)
                && baseline.Paths.SequenceEqual(copy.Paths) && baseline.Marks.SequenceEqual(copy.Marks) && baseline.Blocked.SequenceEqual(copy.Blocked)
                && baseline.Sites.SequenceEqual(copy.Sites) && baseline.Buildings.SequenceEqual(copy.Buildings)
                && baseline.Chunks.Zip(copy.Chunks).All(c => c.First.Props.SequenceEqual(c.Second.Props) && c.First.Roads.SequenceEqual(c.Second.Roads)), "seed replay");
            foreach (int seed in new[] { 0, -17, 12345, int.MaxValue })
                Check(!baseline.Tiles.SequenceEqual(Run(seed).Tiles), "different seed");
            await Scene();
            GD.Print("PASS WorldTests");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr(error);
            GetTree().Quit(1);
        }
    }
    private static void FacadeOrder()
    {
        // The barn and the parked tractor can belong to different chunks.
        foreach (bool mirror in new[] { false, true })
        {
            var size = mirror ? new Vector2I(4, 5) : new Vector2I(5, 4);
            var lot = new Rect2I(new Vector2I(32, 32) - size, size);
            var barn = new Building(House.Barn, lot, 0, mirror);
            var tractor = barn.Door + (mirror ? Vector2I.Down : Vector2I.Right);
            var depths = CountyView.FrontCells(new() { barn });
            float facade = lot.End.X + lot.End.Y - .5f;
            Check(Depth(CellCenter(tractor)) < facade && depths.TryGetValue(tractor, out float d) && d > facade,
                "parked tractor must draw in front of barn");
            Check(!depths.ContainsKey(lot.Position - Vector2I.One) && !depths.ContainsKey(lot.End),
                "rear objects and naturally closer objects keep their depth");
        }
    }

    private static void RoadFixtures()
    {
        var w = new County(42, 96);
        var office = new Building(House.Office, new Rect2I(0, 0, 4, 4), 0, false);
        Check(CountyView.Covers(new Vector2(0, -250), office) &&
            !CountyView.Covers(new Vector2(0, 30), office) && !CountyView.Covers(new Vector2(240, -30), office), "unit visibility");
        var brush = new RoadPaint();
        int Paint(float x, float y)
        {
            Check(brush.Select(w, (int)MathF.Round(x), (int)MathF.Round(y)), "missing segment");
            return brush.Sample(x, y, 90, -1);
        }
        RoadLine.Add(w, new(0, 32), new(95, 32), 2, RoadKind.Highway);
        RoadLine.Add(w, new(32, 0), new(32, 50), 1, RoadKind.Street);
        RoadLine.Add(w, new(64, 32), new(64, 53), 1, RoadKind.Avenue);
        RoadLine.Add(w, new(6, 62), new(51, 75), 1, RoadKind.Country);
        RoadLine.Add(w, new(51, 75), new(90, 64), 1, RoadKind.Country);
        foreach (int node in new[] { 32, 64 })
            for (int j = -8; j <= 8; j++)
                for (int k = -8; k <= 8; k++)
                {
                    int pixel = Paint(node + j / 8f, 32 + k / 8f);
                    Check(pixel != -1 && pixel != RoadPaint.Yellow && pixel != RoadPaint.White, "striped junction");
                }
        Check(Paint(20, 32.09f) == RoadPaint.Yellow && Paint(20, 32) != RoadPaint.Yellow, "double yellow");
        Check(Paint(64.09f, 53.5f) != RoadPaint.Yellow, "dead end");
        for (int k = 0; k < 450; k++)
        {
            float x = 6 + k * .1f, y = 62 + k * 13 / 450f;
            Check(Paint(x, y) != -1 && !w.Blocked[w.Index((int)MathF.Round(x), (int)MathF.Round(y))], "bend gap");
            if (k > 5 && k < 445) Check(Paint(x, y + .1f) == RoadPaint.Yellow, "diagonal stripe");
        }
        for (int k = 0; k < 390; k++) Check(Paint(51 + k * .1f, 75 - k * 11 / 390f) != -1, "bend exit");
        GD.Print("PASS straight, T, crossing, widths, dead end, bend and chunk seams");
    }

    private async System.Threading.Tasks.Task Scene()
    {
        var tree = GetTree();
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        tree.Root.ContentScaleSize = new(1280, 720);
        tree.Root.ContentScaleMode = Window.ContentScaleModeEnum.CanvasItems;
        var game = GD.Load<PackedScene>("res://scenes/County.tscn").Instantiate<Main>();
        tree.Root.AddChild(game);
        tree.CurrentScene = game;
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        var battle = game.CurrentBattle;
        var world = battle.Map.County!;
        if (DisplayServer.GetName() != "headless")
        {
            float initial = battle.Heal.Facing;
            for (int degree = 0; degree < 360; degree += 3)
            {
                battle.Heal.Facing = Mathf.DegToRad(degree);
                game.QueueRedraw();
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            battle.Heal.Facing = initial;
            GD.Print("Rendered 120 vehicle headings");
        }
        var bridge = world.Sites[7].Cell;
        void Press(Key key)
        {
            using var e = new InputEventKey { Pressed = true, PhysicalKeycode = key };
            tree.Root.PushInput(e, true);
        }
        void Chart(MouseButton button)
        {
            Press(Key.G);
            using var click = new InputEventMouseButton
            {
                Pressed = true,
                ButtonIndex = button,
                Position = new Vector2(318, 38) + (new Vector2(.5f, .5f) + bridge) * 644 / world.Size
            };
            tree.Root.PushInput(click, true);
        }
        Press(Key.Tab);
        Press(Key.X);
        Check(WorldToCell(CanvasToWorld(game.Camera.Position)) == world.Sites[1].Cell, "debug visit");
        Chart(MouseButton.Left);
        Check(WorldToCell(CanvasToWorld(game.Camera.Position)) == bridge && WorldToCell(battle.SquadCenter()) == world.Start, "camera teleport");
        Press(Key.Space);
        Chart(MouseButton.Right);
        Check(game.Clock.TacticalPause && WorldToCell(battle.SquadCenter()) == world.Start, "paused teleport");
        Press(Key.Space);
        Press(Key.E);
        battle.Step();
        Chart(MouseButton.Right);
        Check(WorldToCell(battle.SquadCenter()) == bridge && battle.Heal.HasDriver && battle.Map.Walkable(battle.Heal.Position)
            && battle.Heal.Position.DistanceTo(CellCenter(bridge)) <= 2 * T && battle.Commands.Count == 0, "team teleport");
        Press(Key.N);
        for (int k = 0; k < 10 && (tree.CurrentScene == game || tree.CurrentScene == null); k++)
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        Check(tree.CurrentScene is Main fresh && fresh.CurrentBattle.Seed != battle.Seed && fresh.CurrentBattle.SoldierCount == 4, "regenerate");
        GD.Print("PASS County scene, atlas, pause, teleport, seed reload");
    }

    private static County Run(int seed)
    {
        var timer = Stopwatch.StartNew();
        var w = CountyGenerator.Generate(seed);
        timer.Stop();
        int types = w.Buildings.Select(b => b.Type).Distinct().Count();
        GD.Print($"seed={seed} generation={timer.ElapsedMilliseconds}ms buildings={w.Buildings.Count} types={types} details={w.Chunks.Sum(c => c.Props.Count)}");
        if (seed == 42) GD.Print(string.Join(" ", w.Zones.GroupBy(z => z).Select(g => $"{g.Key}={100d * g.Count() / w.Tiles.Length:F1}%")));
        Check(w.Size == 1024 && w.Tiles.Length == 1048576 && w.Chunks.Length == 1024, "size");
        Check(types == Catalogue.Plans.Count, "missing type " + string.Join(",", Catalogue.Plans.Keys.Except(w.Buildings.Select(b => b.Type))));
        var occupied = new bool[w.Tiles.Length];
        foreach (var b in w.Buildings)
            for (int y = b.Lot.Position.Y; y < b.Lot.End.Y; y++)
                for (int x = b.Lot.Position.X; x < b.Lot.End.X; x++)
                {
                    int i = w.Index(x, y);
                    Check(w.Has(x, y) && w.Blocked[i] && !occupied[i] && w.Tiles[i] != Land.Water && !County.IsRoad(w.Tiles[i]), "footprint");
                    occupied[i] = true;
                }
        var reached = new bool[occupied.Length];
        var queue = new System.Collections.Generic.Queue<int>();
        for (int i = 0; i < reached.Length; i++)
        {
            if (!County.IsRoad(w.Tiles[i])) continue;
            reached[i] = true;
            queue.Enqueue(i);
        }
        int[] offsets = { 1, -1, w.Size, -w.Size };
        while (queue.TryDequeue(out int current))
            for (int d = 0; d < 4; d++)
            {
                int i = current + offsets[d];
                if ((uint)i >= reached.Length || reached[i] || (w.Paths[i] & (1 << (d ^ 1))) == 0) continue;
                Check(!w.Blocked[i] && !occupied[i], "blocked entrance path");
                reached[i] = true;
                queue.Enqueue(i);
            }
        foreach (var b in w.Buildings) Check(reached[w.Index(b.Door.X, b.Door.Y)], "isolated door");
        foreach (var chunk in w.Chunks)
            foreach (var d in chunk.Props)
            {
                int i = w.Index(d.Cell.X, d.Cell.Y);
                Check(!occupied[i] && w.Paths[i] == 0 && w.Tiles[i] != Land.Water, "prop overlap");
                if (County.IsRoad(w.Tiles[i])) Check(d.Kind is not (Prop.Pine or Prop.Oak or Prop.Dead or Prop.Poplar or Prop.Sapling or Prop.Stump), "tree on road");
                occupied[i] = true;
            }
        Check(w.Tiles.Contains(Land.Bridge) && w.Tiles.Contains(Land.Runway), "infrastructure");
        var map = new WorldMap(w);
        var paint = new RoadPaint();
        var city = w.Sites[1].Cell - new Vector2I(12, 12);
        Check(paint.Select(w, city.X, city.Y) && paint.Sample(city.X, city.Y + .09f, 90, -1) != RoadPaint.Yellow, "city intersection");
        for (int i = 0; i < w.Tiles.Length; i++)
            if (County.IsRoad(w.Tiles[i])) Check(!w.Blocked[i] && paint.Select(w, i % w.Size, i / w.Size)
                && paint.Sample(i % w.Size, i / w.Size, 90, -1) >= 0, "road or bridge gap");
        var van = w.Start + new Vector2I(2, 0);
        Check(map.Walkable(w.Start) && map.Walkable(van), "spawn");
        foreach (var site in w.Sites)
        {
            var goal = map.WalkableCellOf(CellCenter(site.Cell));
            timer.Restart();
            var path = map.FindPath(van, goal);
            timer.Stop();
            if (site == w.Sites[1]) GD.Print($"city path={path.Count} cells {timer.Elapsed.TotalMilliseconds:F2}ms");
            Check(path.Count > 0 && path[0] == van && path[^1] == goal, site.Name);
            for (int k = 1; k < path.Count; k++)
            {
                var a = path[k - 1];
                var b = path[k];
                Check(map.Walkable(b) && a.DistanceSquaredTo(b) <= 2 && map.Walkable(new Vector2I(a.X, b.Y))
                    && map.Walkable(new Vector2I(b.X, a.Y)), "blocked path");
            }
        }
        var foot = new Battle(map, w.Start, van, seed);
        var target = w.Start + new Vector2I(-3, -8);
        foot.Queue(new(OrderKind.Move, CellCenter(target)));
        for (int k = 0; k < 900; k++)
        {
            foot.Step();
            foreach (var soldier in foot.Soldiers) Check(map.Walkable(soldier.Position), "squad crossed building");
        }
        Check(foot.SquadCenter().DistanceTo(CellCenter(target)) < T, "walk around farm");
        var game = new Battle(map, w.Start, van, seed);
        game.Queue(new(OrderKind.ToggleBoard));
        game.Queue(new(OrderKind.Drive, CellCenter(w.Sites[1].Cell)));
        bool crossed = false;
        for (int tick = 0; tick < 60000; tick++)
        {
            game.Step();
            var cell = WorldToCell(game.Heal.Position);
            Check(map.Walkable(cell), "van stuck");
            crossed |= w.Tiles[w.Index(cell.X, cell.Y)] == Land.Bridge;
            if (game.Heal.Waypoints.Count == 0) break;
        }
        Check(crossed && WorldToCell(game.Heal.Position) == w.Sites[1].Cell && game.Zombies.Count == 0
            && game.SoldierCount == 4 && game.Heal.HasDriver, "drive to town");
        return w;
    }
}
