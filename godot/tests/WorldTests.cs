using Godot;
using System;
using System.Collections.Generic;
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
            Population(baseline);
            ZombieAI(baseline);
            Loot(baseline);
            SaveLoad(baseline);
            VehicleCollision(baseline);
            VehicleCover(baseline);
            Herding(baseline);
            VehicleSurvival(baseline);
            SurvivalSave(baseline);
            SpecialKinds(baseline);
            SpecialSave(baseline);
            BuildingFade(baseline);
            Fortifications(baseline);
            FortLoot(baseline);
            FortSave(baseline);
            PersonalGear(baseline);
            GearTransfer(baseline);
            FieldMedicine(baseline);
            GearSave(baseline);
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

    /// <summary>Binayı örtülen birim saydamlaştırır: Jeep, ambulans ve yaya asker aynı konumda aynı sonucu verir.</summary>
    private static void BuildingFade(County w)
    {
        var b = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
        var jeep = b.Jeep!;
        Check(b.Embark(b.Soldiers[0], b.Heal) && b.Embark(b.Soldiers[0], jeep), "fade crew");
        int hidden = 0, open = 0;
        foreach (var building in w.Buildings.Where((_, i) => i % 40 == 0))
        {
            Vector2 away = (Vector2)building.Lot.End * T + new Vector2(20 * T, 20 * T);   // binanın önü: örtülmez
            void Clear() { foreach (var v in b.Vehicles) v.Position = away; foreach (var s in b.Soldiers) s.Position = away; }
            Clear();
            Check(!CountyView.Hides(b, building), $"{building.Type} faded by units in front");
            for (int y = -4; y <= building.Lot.Size.Y + 2; y++)
                for (int x = -4; x <= building.Lot.Size.X + 2; x++)
                {
                    Vector2 at = CellCenter(building.Lot.Position + new Vector2I(x, y));
                    bool Fades(Action place) { Clear(); place(); return CountyView.Hides(b, building); }
                    bool foot = Fades(() => b.Soldiers[0].Position = at), van = Fades(() => b.Heal.Position = at), car = Fades(() => jeep.Position = at);
                    Check(foot == van && van == car, $"{building.Type} fade at {x},{y}: soldier={foot} ambulance={van} jeep={car}");
                    if (car) hidden++; else open++;
                }
            Clear();
            jeep.Position = CellCenter(building.Lot.Position - Vector2I.One);
            Check(CountyView.Hides(b, building), $"{building.Type} hides jeep without fading");
        }
        Check(hidden > 500 && open > 500, $"fade samples {hidden}/{open}");
        GD.Print($"PASS building fade: soldier, ambulance and jeep agree ({hidden} hidden, {open} open positions)");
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
        // Z, X gibi basıldığı anda önceki konuma gider (bırakma beklemez)
        Press(Key.Z);
        Check(WorldToCell(CanvasToWorld(game.Camera.Position)) == world.Sites[0].Cell, "Z visit on press");
        Press(Key.X);
        // Ctrl + sol sürükleme kamerayı kaydırır, kutu seçimi başlatmaz ve seçimi değiştirmez
        {
            int[] selected = [.. game.Selection.SelectedSoldierIds];
            Vector2 before = game.Camera.Position;
            using (var down = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left, Position = new Vector2(640, 360), CtrlPressed = true })
                tree.Root.PushInput(down, true);
            for (int k = 1; k <= 4; k++)
            {
                using var drag = new InputEventMouseMotion { Position = new Vector2(640 - 30 * k, 360 - 20 * k), Relative = new Vector2(-30, -20), CtrlPressed = true, ButtonMask = MouseButtonMask.Left };
                tree.Root.PushInput(drag, true);
            }
            using (var up = new InputEventMouseButton { Pressed = false, ButtonIndex = MouseButton.Left, Position = new Vector2(520, 280), CtrlPressed = true })
                tree.Root.PushInput(up, true);
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Check(game.Camera.Position.DistanceTo(before) > 50f && game.Selection.SelectedSoldierIds.SequenceEqual(selected), "ctrl drag pan");
            // Ctrl olmadan aynı sürükleme kamerayı oynatmaz
            Vector2 still = game.Camera.Position;
            using (var down = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left, Position = new Vector2(640, 360) })
                tree.Root.PushInput(down, true);
            using (var drag = new InputEventMouseMotion { Position = new Vector2(540, 300), Relative = new Vector2(-100, -60), ButtonMask = MouseButtonMask.Left })
                tree.Root.PushInput(drag, true);
            using (var up = new InputEventMouseButton { Pressed = false, ButtonIndex = MouseButton.Left, Position = new Vector2(540, 300) })
                tree.Root.PushInput(up, true);
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Check(game.Camera.Position.DistanceTo(still) < 1f, "plain drag panned");
            game.Selection.SelectAll(battle);
        }
        Chart(MouseButton.Left);
        Check(WorldToCell(CanvasToWorld(game.Camera.Position)) == bridge && WorldToCell(battle.SquadCenter()) == world.Start, "camera teleport");
        Press(Key.Space);
        Chart(MouseButton.Right);
        Check(game.Clock.TacticalPause && WorldToCell(battle.SquadCenter()) == world.Start, "paused teleport");
        Press(Key.Space);
        // Açık dünyada E: seçili dört asker en yakın boş koltuğa (ambulans 3 karo içinde) biner
        Check(battle.Jeep is Jeep startJeep && battle.Map.Walkable(startJeep.Position) && startJeep.Position.DistanceTo(battle.Heal.Position) > 1.5f * T
            && startJeep.Position.DistanceTo(CellCenter(world.Start)) < ZombiePopulation.SpawnClearanceCells * T, "jeep at start");
        Press(Key.E);
        battle.Step();
        Check(battle.Heal.Crew.Count == 4 && battle.Soldiers.Count == 0 && battle.SoldierCount == 4, "E did not board the squad");
        Chart(MouseButton.Right);
        Check(battle.Heal.HasDriver && battle.Map.Walkable(battle.Heal.Position) && battle.Heal.Crew.All(c => c.Position == battle.Heal.Position)
            && battle.Heal.Position.DistanceTo(CellCenter(bridge)) <= 2 * T && battle.Jeep!.Position.DistanceTo(CellCenter(bridge)) <= 3 * T
            && battle.Commands.Count == 0, "team teleport");
        Press(Key.N);
        for (int k = 0; k < 10 && (tree.CurrentScene == game || tree.CurrentScene == null); k++)
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        Check(tree.CurrentScene is Main fresh && fresh.CurrentBattle.Seed != battle.Seed && fresh.CurrentBattle.SoldierCount == 4, "regenerate");

        // Gerçek fare olaylarıyla: Jeep'e sağ tıkla emir, sonra boşluğa sol tık ve başka asker seçimi; Jeep durmaz
        {
            var game2 = (Main)tree.CurrentScene!;
            var b2 = game2.CurrentBattle;
            var jeep = b2.Jeep!;
            Check(b2.Embark(b2.Soldiers[0], jeep) && b2.Embark(b2.Soldiers[0], jeep), "jeep crew");
            game2.Camera.Position = IsoMath.Iso(jeep.Position);
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            async System.Threading.Tasks.Task Mouse(MouseButton button, Vector2 at)
            {
                Vector2 screen = game2.GetCanvasTransform() * IsoMath.Iso(at);
                foreach (bool down in new[] { true, false })
                {
                    using var ev = new InputEventMouseButton { Pressed = down, ButtonIndex = button, Position = screen };
                    tree.Root.PushInput(ev, true);
                    await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }
            }
            await Mouse(MouseButton.Left, jeep.Position);
            Check(game2.Selection.IsSelected(jeep), "jeep click selection");
            Vector2 goal = jeep.Position + new Vector2(0, 8 * T);
            await Mouse(MouseButton.Right, goal);
            for (int k = 0; k < 6; k++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            int route = jeep.Waypoints.Count;
            Vector2 last = route > 0 ? jeep.Waypoints[^1] : jeep.Position;
            await Mouse(MouseButton.Left, jeep.Position + new Vector2(-6 * T, -6 * T));
            using (var move = new InputEventMouseMotion { Position = new Vector2(40, 400) })   // sağ tuş basılı değil
                tree.Root.PushInput(move, true);
            await Mouse(MouseButton.Left, b2.Soldiers[0].Position);
            for (int k = 0; k < 10; k++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Check(route > 0 && !game2.Selection.IsSelected(jeep) && game2.Selection.SelectedSoldierIds.Count == 1
                  && jeep.Waypoints.Count > 0 && jeep.Waypoints[^1] == last && jeep.CurrentSpeed > 100f, "jeep kept its order after selection change");
        }

        // v0.14 gerçek tuş olaylarıyla: açık dünya mermisi, F ateş kuralı, S dur, A + sağ tık, Alt+1 / F2, çift tık
        {
            var g = (Main)tree.CurrentScene!;
            var b3 = g.CurrentBattle;
            var everyone = b3.Soldiers.Concat(b3.Vehicles.SelectMany(v => v.Crew)).OrderBy(x => x.Id).ToList();
            Check(everyone.Select(x => x.Ammo).SequenceEqual(new[] { 90, 90, 32, 24 }), "open world ammo");
            async System.Threading.Tasks.Task KeyTap(Key key, bool alt = false)
            {
                // Input üzerinden: tuş birkaç kare basılı kalır, kamera yoklaması da görür
                Input.ParseInputEvent(new InputEventKey { Pressed = true, PhysicalKeycode = key, Keycode = key, AltPressed = alt });
                for (int k = 0; k < 3; k++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                Input.ParseInputEvent(new InputEventKey { Pressed = false, PhysicalKeycode = key, Keycode = key, AltPressed = alt });
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            async System.Threading.Tasks.Task Tap(MouseButton button, Vector2 at, bool doubleClick = false, bool release = true)
            {
                Vector2 screen = g.GetCanvasTransform() * IsoMath.Iso(at);
                using (var down = new InputEventMouseButton { Pressed = true, ButtonIndex = button, Position = screen, DoubleClick = doubleClick })
                    tree.Root.PushInput(down, true);
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                if (!release) return;
                using (var up = new InputEventMouseButton { Pressed = false, ButtonIndex = button, Position = screen })
                    tree.Root.PushInput(up, true);
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            var outside = b3.Soldiers.Where(x => x.Alive).ToList();
            Check(outside.Count >= 2, "outside soldiers");
            g.Camera.Position = IsoMath.Iso(outside[0].Position);
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await Tap(MouseButton.Left, outside[0].Position);
            await Tap(MouseButton.Left, outside[0].Position, doubleClick: true, release: false);
            Check(g.Selection.SelectedSoldierIds.Count == outside.Count, "double click selects squad");
            Vector2 cam = g.Camera.Position;
            await KeyTap(Godot.Key.F);
            Check(outside.All(x => x.Stance == FireStance.HoldFire), "F hold fire");
            await KeyTap(Godot.Key.Key1, alt: true);
            await Tap(MouseButton.Left, outside[0].Position + new Vector2(2.5f * T, -2.5f * T));
            Check(!g.Selection.Any, "selection cleared");
            await KeyTap(Godot.Key.F2);
            Check(g.Selection.SelectedSoldierIds.Count == outside.Count && g.Clock.Speed == 1, "F2 recalls group without changing speed");
            Vector2 goal = outside[0].Position + new Vector2(0, 6 * T);
            await KeyTap(Godot.Key.A);
            await Tap(MouseButton.Right, goal);
            for (int k = 0; k < 4; k++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Check(outside.All(x => x.AttackMove && x.Waypoints.Count > 0), "A + right click attack-move");
            await KeyTap(Godot.Key.S);
            for (int k = 0; k < 3; k++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Check(outside.All(x => x.Waypoints.Count == 0 && !x.AttackMove) && g.Camera.Position.DistanceTo(cam) < 1f, "S stop without camera pan");
            await KeyTap(Godot.Key.F);
            Check(outside.All(x => x.Stance == FireStance.FireAtWill), "F fire at will");

            // v0.20 gerçek tuşlarla: B barikat, T mayın, geçersiz karo, Esc ve sağ tık; M hâlâ sesi kapatır
            {
                await Tap(MouseButton.Left, outside[0].Position + new Vector2(2.5f * T, -2.5f * T));
                await KeyTap(Godot.Key.B);
                Check(g.Placing == null && b3.Barricades.Count == 0, "placing without a soldier");
                await KeyTap(Godot.Key.F2);
                await KeyTap(Godot.Key.B);
                Check(g.Placing == FortKind.Barricade && g.InventoryText.Contains("BARİKAT") && g.InventoryText.Contains($"Barikat {outside.Count} "), "B placement mode " + g.InventoryText);
                Vector2 self = outside[0].Position;
                Vector2 free = CellCenter(WorldToCell(self)) + new[] { new Vector2(2, 0), new Vector2(-2, 0), new Vector2(0, 2), new Vector2(0, -2), new Vector2(2, 1), new Vector2(-2, -1) }
                    .Select(o => o * T).First(o => b3.CheckFort(FortKind.Barricade, new[] { outside[0].Id }, CellCenter(WorldToCell(self)) + o, out _, out _) == FortCheck.Ok);
                await Tap(MouseButton.Left, CellCenter(WorldToCell(self)));
                Check(b3.Barricades.Count == 0 && g.Placing != null, "invalid cell accepted");
                await Tap(MouseButton.Left, free);
                for (int k = 0; k < 3; k++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                Check(b3.Barricades.Count == 1 && g.Placing == FortKind.Barricade && g.Selection.SelectedSoldierIds.Count == outside.Count && g.InventoryText.Contains($"Barikat {outside.Count - 1} "), "B click");
                await KeyTap(Godot.Key.Escape);
                Check(g.Placing == null && !g.Clock.MenuOpen, "Esc left placement mode");
                await KeyTap(Godot.Key.T);
                Check(g.Placing == FortKind.Mine && g.InventoryText.Contains("MAYIN"), "T placement mode");
                int[] routes = outside.Select(x => x.Waypoints.Count).ToArray();
                await Tap(MouseButton.Right, free + new Vector2(0, 2 * T));
                Check(g.Placing == null && b3.Mines.Count == 0 && outside.Select(x => x.Waypoints.Count).SequenceEqual(routes), "right click cancels without a move order");
                // Duraklatmada verilen emir tek sayılır, devam edince işlenir
                await KeyTap(Godot.Key.Space);
                await KeyTap(Godot.Key.T);
                Vector2 spot = CellCenter(WorldToCell(outside[0].Position));
                await Tap(MouseButton.Left, spot);
                await Tap(MouseButton.Left, spot);
                Check(b3.Mines.Count == 0 && b3.Commands.Count == 1 && g.InventoryText.Contains($"Mayın {outside.Count - 1} "), "paused mine order " + g.InventoryText);
                await KeyTap(Godot.Key.A);
                Check(g.Placing == null, "A left placement mode");
                await KeyTap(Godot.Key.Escape);
                await KeyTap(Godot.Key.Space);
                for (int k = 0; k < 3; k++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                Check(b3.Mines.Count == 1 && b3.TotalOf(ItemKind.Mine) == 3, "mine placed after pause");
            }

            // v0.21 gerçek tuşlarla: K seçili askerin kitini, Q yalnızca seçili askerin bombasını harcar; HUD onun envanterini gösterir
            {
                async System.Threading.Tasks.Task Frames(int n) { for (int k = 0; k < n; k++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame); }
                Soldier one = outside[0], other = outside[1];
                await KeyTap(Godot.Key.K);
                await Frames(3);
                Check(outside.All(x => x.Items[ItemKind.Medkit] == 1) && g.TimeNotice.Contains("yaralı yok"), "K wasted a kit " + g.TimeNotice);
                await Tap(MouseButton.Left, one.Position);
                one.Items[ItemKind.Grenade] = 0;
                other.Items[ItemKind.Grenade] = 1;
                Check(g.Selection.SelectedSoldierIds.Count == 1, "single selection");
                await KeyTap(Godot.Key.Q);
                await Frames(3);
                Check(other.Items[ItemKind.Grenade] == 1 && g.TimeNotice.Contains("bomba yok"), "Q used another soldier's grenade");
                one.Items[ItemKind.Grenade] = 2;
                one.Hp = 40f;
                await KeyTap(Godot.Key.K);
                await KeyTap(Godot.Key.Q);
                await Frames(3);
                Check(one.Items[ItemKind.Medkit] == 0 && one.TreatLeft > 0f && one.Items[ItemKind.Grenade] == 1 && other.Items[ItemKind.Grenade] == 1, "K and Q on the selected soldier");
                Check(g.InventoryText.Contains("İlk yardım 0 (K)") && g.InventoryText.Contains("Bomba 1 (Q)") && g.InventoryText.Contains($"Çanta {one.Items.Used}/10"), "personal HUD " + g.InventoryText);
                one.Hp = 100f;
                await KeyTap(Godot.Key.F2);
                Check(g.InventoryText.Contains("Kişi başı"), "squad HUD " + g.InventoryText);

                // Panel: I ve HUD düğmesi açar, Esc yalnızca paneli kapatır; → gerçek fare tıkıyla aktarır
                async System.Threading.Tasks.Task ClickOn(Control c)
                {
                    Vector2 at = c.GetGlobalRect().Position + c.GetGlobalRect().Size / 2f;
                    foreach (bool down in new[] { true, false })
                    {
                        using var press = new InputEventMouseButton { Pressed = down, ButtonIndex = MouseButton.Left, Position = at, GlobalPosition = at };
                        tree.Root.PushInput(press, true);
                        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                    }
                }
                var panel = g.Panel!;
                Check(!panel.Visible, "panel starts open");
                await KeyTap(Godot.Key.I);
                Check(panel.Visible, "I opens the panel");
                await KeyTap(Godot.Key.Escape);
                Check(!panel.Visible && !g.Clock.MenuOpen, "Esc closes only the panel");
                await ClickOn(g.PanelButton!);
                Check(panel.Visible, "HUD button opens the panel");
                one.Position = one.PreviousPosition = other.Position + new Vector2(T, 0);
                one.Waypoints.Clear(); other.Waypoints.Clear();
                one.Items.Load(new[] { 0, 3, 1, 1 }); other.Items.Load(new[] { 1, 1, 2, 1 });   // 7/10 ve 8/10
                await Frames(3);
                await ClickOn(panel.CardRoot(one.Id));
                await Frames(3);
                Check(g.Selection.SelectedSoldierIds.SequenceEqual(new[] { one.Id }) && panel.NoteText(one.Id) == "Veren" && panel.NoteText(other.Id) == "Yakında"
                      && panel.CountText(one.Id, ItemKind.Grenade) == "3" && panel.BagText(one.Id) == "Çanta: 7/10" && panel.BagText(other.Id) == "Çanta: 8/10" && panel.CountText(one.Id, ItemKind.Ammo).EndsWith("/" + RoleStats.MaxAmmo(one.Role))
                      && panel.WeaponText(one.Id).Contains(RoleStats.Weapon(one.Role)), "giver card");
                // Duraklatmada iki tık: panel bekleyeni gösterir, dolan alıcıya fazlası gitmez, devam edince işlenir
                await KeyTap(Godot.Key.Space);
                for (int k = 0; k < 3; k++) await ClickOn(panel.GiveButton(other.Id, ItemKind.Grenade));
                Check(b3.Commands.Count == 2 && other.Items[ItemKind.Grenade] == 1 && panel.CountText(other.Id, ItemKind.Grenade) == "3" && panel.CountText(one.Id, ItemKind.Grenade) == "1"
                      && panel.BagText(other.Id) == "Çanta: 10/10" && panel.BagText(one.Id) == "Çanta: 5/10", "paused transfer");
                await KeyTap(Godot.Key.Space);
                await Frames(3);
                Check(one.Items[ItemKind.Grenade] == 1 && other.Items[ItemKind.Grenade] == 3 && panel.NoteText(other.Id).Contains("yer yok")
                      && ItemCatalog.All.Where(d => one.Items[d.Kind] > 0).All(d => panel.GiveButton(other.Id, d.Kind) is { Disabled: true, TooltipText: "Yer yok" }), "panel transfer");
                Vector2 back = one.Position;
                one.Items[ItemKind.Mine] = 1; other.Items[ItemKind.Mine] = 0;
                await Frames(3);
                Check(!panel.GiveButton(other.Id, ItemKind.Mine).Disabled, "room for a mine");
                one.Position = one.PreviousPosition = other.Position + new Vector2(5 * T, 0);
                await Frames(3);
                Check(panel.NoteText(other.Id) == "Yakında değil" && panel.GiveButton(other.Id, ItemKind.Mine).Disabled && panel.GiveButton(other.Id, ItemKind.Mine).TooltipText == "Yakında değil", "far note");
                await ClickOn(panel.GiveButton(other.Id, ItemKind.Mine));
                await Frames(3);
                Check(one.Items[ItemKind.Mine] == 1 && other.Items[ItemKind.Mine] == 0, "far click transferred");
                one.Position = one.PreviousPosition = back;

                // İkonlar ayrı, doğru boyutta; uzun listede yalnızca eşyalar kayar, kart büyümez, harita yakınlaşmaz
                var icons = ItemCatalog.All.Select(d => d.Icon).Append(ItemIcons.Ammo).ToArray();
                Check(icons.Select(a => string.Concat(a)).Distinct().Count() == icons.Length && icons.All(a => a.Length == ItemIcons.Pixels && a.All(l => l.Length == ItemIcons.Pixels))
                      && icons.All(a => ItemIcons.Build(a).GetSize() == new Vector2(28, 28)), "item icons");
                await Frames(2);
                var scroll = panel.ListScroll(other.Id);
                var list = panel.ItemList(other.Id);
                Check(ItemCatalog.All.All(d => panel.InList(other.Id, panel.GiveButton(other.Id, d.Kind))) && panel.FixedParts(other.Id).All(c => !panel.InList(other.Id, c))
                      && scroll.Size.Y == InventoryPanel.ListHeight, "only items scroll");
                Vector2 size = panel.Size;
                var extra = Enumerable.Range(0, 20).Select(_ => new Control { CustomMinimumSize = new Vector2(0, 28), MouseFilter = Control.MouseFilterEnum.Ignore }).ToArray();
                foreach (var c in extra) list.AddChild(c);
                await Frames(3);
                Vector2 zoom = g.Camera.Zoom, header = panel.FixedParts(other.Id)[0].GlobalPosition;
                float top = list.GlobalPosition.Y;
                async System.Threading.Tasks.Task Wheel(MouseButton button, Vector2 at)
                {
                    foreach (bool down in new[] { true, false })
                    {
                        using var turn = new InputEventMouseButton { Pressed = down, ButtonIndex = button, Position = at, GlobalPosition = at };
                        tree.Root.PushInput(turn, true);
                    }
                    await Frames(2);
                }
                Vector2 overButton = panel.GiveButton(other.Id, ItemKind.Medkit).GetGlobalRect().GetCenter();
                await Wheel(MouseButton.WheelDown, overButton);
                await Wheel(MouseButton.WheelDown, scroll.GetGlobalRect().GetCenter());
                Check(scroll.ScrollVertical == 62 && list.GlobalPosition.Y == top - 62 && panel.Size == size && panel.FixedParts(other.Id)[0].GlobalPosition == header
                      && panel.ListScroll(one.Id).ScrollVertical == 0, $"wheel scrolls the list {scroll.ScrollVertical}");
                for (int k = 0; k < 4; k++) await Wheel(MouseButton.WheelUp, scroll.GetGlobalRect().GetCenter());
                await Wheel(MouseButton.WheelUp, header);
                await Frames(5);
                Check(scroll.ScrollVertical == 0 && g.Camera.Zoom == zoom, "wheel over the panel zoomed the map");
                foreach (var c in extra) c.QueueFree();
                await Frames(2);

                // Sürükle-bırak, gerçek fare olaylarıyla: yeşil / kırmızı kart, geçerli bırakış aktarır, geçersizi hiçbir şey yapmaz
                void Push(InputEvent e) { using (e) tree.Root.PushInput(e, true); }
                async System.Threading.Tasks.Task Move(Vector2 from, Vector2 to)
                {
                    for (int k = 1; k <= 4; k++)
                    {
                        Vector2 at = from.Lerp(to, k / 4f);
                        Push(new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = (to - from) / 4f, ButtonMask = MouseButtonMask.Left });
                        await Frames(1);
                    }
                    await Frames(2);
                }
                async System.Threading.Tasks.Task<int> DragTo(int from, ItemKind kind, Control target, int to, bool drop = true)
                {
                    Vector2 a = panel.Row(from, kind).GetGlobalRect().Position + new Vector2(60, 14), z = target.GetGlobalRect().GetCenter();
                    Push(new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left, ButtonMask = MouseButtonMask.Left, Position = a, GlobalPosition = a });
                    await Frames(1);
                    await Move(a, z);
                    int mark = panel.Dragging ? panel.DropMark(to) : 0;
                    Check(!panel.Dragging || panel.DropMark(from) == 0, "source card marked");
                    if (!drop) return mark;
                    Push(new InputEventMouseButton { Pressed = false, ButtonIndex = MouseButton.Left, Position = z, GlobalPosition = z });
                    await Frames(3);
                    Check(!panel.Dragging && panel.DropMark(to) == 0, "drag did not end");
                    return mark;
                }
                one.Items.Load(new[] { 1, 2, 0, 1 }); other.Items.Load(new[] { 0, 8, 0, 0 });
                await ClickOn(panel.CardRoot(other.Id));   // veren karşı taraf: sürükleme vereni değiştirmez
                await Frames(3);
                Check(await DragTo(one.Id, ItemKind.Grenade, panel.CardRoot(other.Id), other.Id) == 1 && one.Items[ItemKind.Grenade] == 1 && other.Items[ItemKind.Grenade] == 9
                      && panel.NoteText(other.Id) == "Veren" && g.Selection.SelectedSoldierIds.SequenceEqual(new[] { other.Id }), "drag a grenade");
                Check(await DragTo(one.Id, ItemKind.Mine, panel.CardRoot(other.Id), other.Id) == -1 && one.Items[ItemKind.Mine] == 1 && other.Items[ItemKind.Mine] == 0, "drag without room");
                Check(await DragTo(one.Id, ItemKind.Barricade, panel.CardRoot(other.Id), other.Id) == 0 && other.Items[ItemKind.Barricade] == 0, "dragged an empty row");
                // Pasif → düğmesinin üstüne bırakmak da karta bırakmaktır
                Check(await DragTo(other.Id, ItemKind.Grenade, panel.GiveButton(one.Id, ItemKind.Mine), one.Id) == 1 && one.Items[ItemKind.Grenade] == 2 && other.Items[ItemKind.Grenade] == 8, "drop on a button");
                // Mermi: aynı araçtaki iki piyade arasında bir şarjör; farklı silaha ve araç dışına geçmez
                var riders = b3.Jeep!.Crew.ToArray();
                Check(riders.Length == 2 && riders.All(x => x.Role == SoldierRole.Rifleman) && one.Role != other.Role, "drag cast");
                riders[0].Ammo = 90; riders[1].Ammo = 20; other.Ammo = 0;
                int oneAmmo = one.Ammo = 5;
                await Frames(3);
                Check(await DragTo(riders[0].Id, ItemKind.Ammo, panel.CardRoot(riders[1].Id), riders[1].Id) == 1 && riders[0].Ammo == 60 && riders[1].Ammo == 50, "drag ammo");
                Check(await DragTo(one.Id, ItemKind.Ammo, panel.CardRoot(other.Id), other.Id) == -1 && one.Ammo == oneAmmo && other.Ammo == 0, "drag wrong ammo");
                Check(await DragTo(one.Id, ItemKind.Grenade, panel.CardRoot(riders[0].Id), riders[0].Id) == -1 && one.Items[ItemKind.Grenade] == 2, "drag too far");
                // Kendi kartına ve panel dışına bırakmak bir şey yapmaz
                Check(await DragTo(one.Id, ItemKind.Grenade, panel.CardRoot(one.Id), one.Id) == 0 && one.Items[ItemKind.Grenade] == 2, "drag onto itself");
                await DragTo(one.Id, ItemKind.Grenade, g.PanelButton!, one.Id);
                Check(one.Items[ItemKind.Grenade] == 2 && other.Items[ItemKind.Grenade] == 8 && b3.Commands.Count == 0, "drag outside");
                // Sürüklerken panel kapanırsa sürükleme iptal olur
                Check(await DragTo(one.Id, ItemKind.Grenade, panel.CardRoot(other.Id), other.Id, drop: false) == 1, "drag before closing");
                await KeyTap(Godot.Key.I);
                Check(!panel.Visible && !panel.Dragging && !tree.Root.GuiIsDragging(), "closing cancels the drag");
                Vector2 end = panel.CardRoot(other.Id).GetGlobalRect().GetCenter();
                Push(new InputEventMouseButton { Pressed = false, ButtonIndex = MouseButton.Left, Position = end, GlobalPosition = end });
                await Frames(3);
                Check(one.Items[ItemKind.Grenade] == 2 && other.Items[ItemKind.Grenade] == 8, "cancelled drag transferred");
                one.Ammo = RoleStats.MaxAmmo(one.Role); other.Ammo = RoleStats.MaxAmmo(other.Role);
                await KeyTap(Godot.Key.I);
                await KeyTap(Godot.Key.I);
                Check(!panel.Visible, "I closes the panel");
                await KeyTap(Godot.Key.F2);
            }

            // v0.17 gerçek tuşlarla F9 (kayıt yok), F5 kaydet, durumu boz, F9 yükle (ayrı test dosyası)
            Main.SavePath = "user://saves/test_scene.json";
            string file = ProjectSettings.GlobalizePath(Main.SavePath);
            if (System.IO.File.Exists(file)) System.IO.File.Delete(file);
            await KeyTap(Godot.Key.F9);
            Check(tree.CurrentScene == g && g.TimeNotice.Contains("Kayıt yok"), "F9 without save");
            var keep = outside[0];
            keep.Ammo = 7;
            keep.LightOn = false;
            await KeyTap(Godot.Key.F5);
            Check(g.TimeNotice.Contains("Kaydedildi") && System.IO.File.Exists(file), "F5 quick save");
            long savedTick = Battle.ParseSave(System.IO.File.ReadAllText(file)).Tick;
            keep.Ammo = 90;
            keep.LightOn = true;
            await KeyTap(Godot.Key.F9);
            for (int k = 0; k < 600 && (tree.CurrentScene == g || tree.CurrentScene is not Main { CurrentBattle: not null }); k++)
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            for (int k = 0; k < 3; k++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var loaded = (Main)tree.CurrentScene!;
            var restored = loaded.CurrentBattle.SoldierById(keep.Id);
            Check(loaded != g && loaded.TimeNotice.Contains("Yüklendi") && loaded.CurrentBattle.Tick >= savedTick
                  && loaded.CurrentBattle.Tick < savedTick + 120 && restored is { Ammo: 7, LightOn: false }, "F9 quick load");
            System.IO.File.Delete(file);
            Main.SavePath = Battle.QuickSavePath;
        }
        GD.Print("PASS County scene, atlas, pause, teleport, seed reload");
    }

    // v0.12 kalıcı nüfus: üretim determinizmi, güvenli başlangıç, yerleşim, ızgara sorgusu, katman geçişleri.
    private static void Population(County w)
    {
        var map = new WorldMap(w);
        Vector2 start = CellCenter(w.Start), heal = CellCenter(w.Start + new Vector2I(2, 0));
        var clear = new[] { start, heal };
        var timer = Stopwatch.StartNew();
        var pop = ZombiePopulation.Generate(map, w.Seed, clear);
        timer.Stop();
        GD.Print($"population seed={w.Seed} count={pop.Count} generation={timer.ElapsedMilliseconds}ms");
        Check(pop.Count is >= ZombiePopulation.MinCount and <= ZombiePopulation.MaxCount && pop.Alive == pop.Count, "population size");

        // Determinizm
        var copy = ZombiePopulation.Generate(map, w.Seed, clear);
        Check(copy.Count == pop.Count && Enumerable.Range(0, pop.Count).All(i =>
            copy.PositionOf(i) == pop.PositionOf(i) && copy.KindOf(i) == pop.KindOf(i) && copy.HpOf(i) == pop.HpOf(i)), "population replay");
        var other = ZombiePopulation.Generate(map, w.Seed + 1, clear);
        Check(other.Count != pop.Count || Enumerable.Range(0, pop.Count).Any(i => other.PositionOf(i) != pop.PositionOf(i)), "population seed ignored");

        // Yerleşim: su ve engel dışı, başlangıç çevresi boş, tür karışımı var
        var perDistrict = new Dictionary<District, int>();
        var kinds = new int[4];
        float clearance = ZombiePopulation.SpawnClearanceCells * T;
        for (int i = 0; i < pop.Count; i++)
        {
            Vector2 p = pop.PositionOf(i);
            Vector2I c = WorldToCell(p);
            Check(w.Has(c.X, c.Y), "outside map");
            int k = w.Index(c.X, c.Y);
            Check(!w.Blocked[k] && w.Tiles[k] != Land.Water && map.Walkable(p), $"zombie {i} on water or blocked tile {c}");
            Check(p.DistanceTo(start) >= clearance - T && p.DistanceTo(heal) >= clearance - T, "spawn clearance");
            perDistrict[w.Zones[k]] = perDistrict.GetValueOrDefault(w.Zones[k]) + 1;
            kinds[(int)pop.KindOf(i)]++;
        }
        Check(kinds.All(n => n > 0) && kinds[0] > kinds[1] && kinds[1] > kinds[2] && kinds[2] > kinds[3], "kind mix");
        var cells = w.Zones.GroupBy(z => z).ToDictionary(g => g.Key, g => g.Count());
        double Density(District d) => cells.TryGetValue(d, out int n) && n > 0 ? perDistrict.GetValueOrDefault(d) / (double)n : 0;
        GD.Print("density per 1000 tiles: " + string.Join(" ", cells.Keys.OrderBy(d => d).Select(d => $"{d}={1000 * Density(d):F1}")));
        Check(Density(District.Downtown) > Density(District.Suburb) && Density(District.Suburb) > Density(District.Forest)
            && Density(District.Suburb) > Density(District.Farm), "district density order");

        // Mekânsal sorgu = kaba tarama
        var rng = new Random(5);
        List<int> grid = new(), brute = new();
        for (int q = 0; q < 200; q++)
        {
            var center = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()) * w.Size * T;
            float radius = (float)(rng.NextDouble() * 80 + 1) * T;
            pop.Query(center, radius, grid);
            pop.QueryBruteForce(center, radius, brute);
            Check(grid.SequenceEqual(brute), "grid query mismatch");
        }

        // Katmanlar: başlangıçta tam simülasyonda kimse yok
        var game = new Battle(map, w.Start, w.Start + new Vector2I(2, 0), w.Seed);
        game.AttachPopulation(pop);
        Check(pop.ActiveCount == 0 && game.Zombies.Count == 0, "zombie active inside spawn clearance");
        TierInvariant(game, pop);

        // En kalabalık noktaya ışınla: yakınlar tam simülasyona, uzaklar uykuda kalır
        int hub = Enumerable.Range(0, pop.Count).OrderByDescending(i => { pop.Query(pop.PositionOf(i), 6 * T, grid); return grid.Count; }).ThenBy(i => i).First();
        Vector2 dense = pop.PositionOf(hub);
        Teleport(game, dense);
        pop.Refresh(game);
        TierInvariant(game, pop);
        Check(pop.ActiveCount > 0 && pop.TierOf(hub) == ZombieTier.Active, "nearby zombie not activated");

        // Uzaklaşan zombinin konumu ve canı uykuda korunur; ölü zombi geri gelmez
        Zombie dead = game.Zombies.First(z => z.PopulationId >= 0);
        int deadId = dead.PopulationId;
        dead.Hp = 0f;
        int alive = pop.Alive, kills = game.Kills;
        game.Step();
        // Askerler aynı adımda başka zombileri de vurabilir: her öldürme nüfustan tam bir kayıt düşer
        Check(game.Kills > kills && pop.Alive == alive - (game.Kills - kills) && pop.TierOf(deadId) == ZombieTier.Dead
            && game.ZombiesRemaining == pop.Alive, "kill not persisted");
        Zombie hurt = game.Zombies.First(z => z.PopulationId >= 0 && z.Alive);
        int hurtId = hurt.PopulationId;
        hurt.Hp = 7f;
        Vector2 hurtAt = hurt.Position;
        Teleport(game, start);
        pop.Refresh(game);
        TierInvariant(game, pop);
        Check(pop.TierOf(hurtId) == ZombieTier.Dormant && pop.HpOf(hurtId) == 7f && pop.PositionOf(hurtId) == hurtAt, "dormant state lost");
        Teleport(game, dense);
        pop.Refresh(game);
        Check(pop.TierOf(deadId) == ZombieTier.Dead && game.Zombies.All(z => z.PopulationId != deadId)
            && game.Zombies.Concat(pop.Roaming).Single(z => z.PopulationId == hurtId).Hp == 7f, "reactivation");

        // Tekrar oynatma: aynı tohum ve emirler aynı nüfus durumunu verir; yoğun bölgede adım süresi
        string summary = "";
        string Trace(out double meanMs, out double maxMs)
        {
            var p = ZombiePopulation.Generate(map, w.Seed, clear);
            var b = new Battle(map, w.Start, w.Start + new Vector2I(2, 0), w.Seed);
            b.AttachPopulation(p);
            Teleport(b, dense);
            p.Refresh(b);
            var hash = new System.Text.StringBuilder();
            double total = 0; maxMs = 0;
            int peak = 0;
            for (int t = 0; t < 1200 && !b.SquadDown; t++)
            {
                if (t == 300) b.Queue(new(OrderKind.Move, dense + new Vector2(6 * T, 0)));
                long begin = Stopwatch.GetTimestamp();
                b.Step();
                peak = Math.Max(peak, p.ActiveCount);
                double ms = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
                total += ms;
                maxMs = Math.Max(maxMs, ms);
                if (t % 60 == 0)
                {
                    hash.Append($"{b.Tick}:{p.Alive}:{p.ActiveCount}:{p.Roaming.Count}:{b.Kills};");
                    foreach (var z in b.Zombies) hash.Append($"{z.PopulationId}{z.Mind}@{z.Position.X:R},{z.Position.Y:R};");
                    foreach (var z in p.Roaming) hash.Append($"{z.PopulationId}@{z.Position.X:R},{z.Position.Y:R};");
                }
            }
            meanMs = total / Math.Max(1, b.Tick);
            summary = $"ticks={b.Tick} active={p.ActiveCount} peakActive={peak} roaming={p.Roaming.Count} kills={b.Kills} squad={b.SoldierCount}";
            return hash.ToString();
        }
        string first = Trace(out double mean, out double max);
        string second = Trace(out _, out _);
        Check(first == second, "population simulation not deterministic");
        GD.Print($"population step dense hub: mean={mean:F3}ms max={max:F2}ms {summary}");

        // Yük ölçümü: en yoğun noktada 20 sn, askerler ölmesin diye canları her adımda doldurulur
        {
            var p = ZombiePopulation.Generate(map, w.Seed, clear);
            var b = new Battle(map, w.Start, w.Start + new Vector2I(2, 0), w.Seed);
            b.AttachPopulation(p);
            Teleport(b, dense);
            var samples = new List<double>();
            int peak = 0;
            for (int t = 0; t < 1200; t++)
            {
                foreach (var s in b.Soldiers) s.Hp = s.MaxHp;
                long begin = Stopwatch.GetTimestamp();
                b.Step();
                samples.Add(Stopwatch.GetElapsedTime(begin).TotalMilliseconds);
                peak = Math.Max(peak, p.ActiveCount);
            }
            samples.Sort();
            GD.Print($"population stress 1200 ticks: mean={samples.Average():F3}ms p99={samples[(int)(samples.Count * .99)]:F2}ms max={samples[^1]:F2}ms " +
                     $"peakActive={peak} roaming={p.Roaming.Count} dormant={p.DormantCount} kills={b.Kills} " +
                     $"chase={b.Zombies.Count(z => z.Mind == ZombieMind.Chase)} investigate={b.Zombies.Count(z => z.Mind == ZombieMind.Investigate)} wander={b.Zombies.Count(z => z.Mind == ZombieMind.Wander)}");
        }
        GD.Print("PASS persistent population, spatial grid, tiers");
    }

    // v0.13 zombi zekâsı: görüş ve bina engeli, sesle uyarılma, hedeften vazgeçme.
    // Araç-araç çarpışması: iç içe geçme yok, temasta durma / kayma, titreme yok, tekrar aynı, yerleşim ayrık
    private static void VehicleCollision(County w)
    {
        var map = new WorldMap(w);
        const int half = 9;
        Vector2I center = default;
        bool found = false;
        for (int y = half; y < w.Size - half && !found; y += 3)
        for (int x = half; x < w.Size - half && !found; x += 3)
        {
            found = true;
            for (int j = -half; j <= half && found; j++)
            for (int i = -half; i <= half && found; i++) found = map.Walkable(new Vector2I(x + i, y + j));
            if (found) center = new Vector2I(x, y);
        }
        Check(found, "no open vehicle yard");
        Vector2 At(float x, float y) => CellCenter(center) + new Vector2(x, y) * T;

        // Ambulans ve Jeep verilen konumlarda, ikisinde de birer sürücü
        (Battle B, Vehicle Van, Vehicle Jeep) Yard(Vector2 van, Vector2 jeep)
        {
            var b = new Battle(map, center + new Vector2I(0, 8), center, w.Seed);
            var j = b.AddJeep(center + new Vector2I(4, 0));
            Check(b.Embark(b.Soldiers[0], b.Heal) && b.Embark(b.Soldiers[0], j), "yard crew");
            b.Heal.Position = b.Heal.PreviousPosition = van;
            j.Position = j.PreviousPosition = jeep;
            return (b, b.Heal, j);
        }
        void Drive(Battle b, Vehicle v, Vector2 to) => b.Queue(BattleOrder.DriveVehicles(new[] { v.Index }, to));
        float Run(Battle b, int steps)
        {
            float min = float.MaxValue;
            for (int t = 0; t < steps; t++)
            {
                b.Step();
                min = Mathf.Min(min, b.Vehicles[0].Position.DistanceTo(b.Vehicles[1].Position));
                foreach (var v in b.Vehicles) Check(map.Walkable(v.Position), "vehicle pushed into obstacle");
            }
            return min;
        }

        float closest = float.MaxValue;
        foreach (bool jeepMoves in new[] { true, false })
        {
            string name = jeepMoves ? "jeep into ambulance" : "ambulance into jeep";
            foreach (Vector2 from in new[] { At(-6, 0), At(6, 0), At(0, -6), At(0, 6), At(-5, -5) })
            {
                // Hedef diğer aracın tam içi: temasta durur
                Vector2 mid = At(0, 0);
                var (b, van, jeep) = jeepMoves ? Yard(mid, from) : Yard(from, mid);
                var (mover, parked) = jeepMoves ? (jeep, van) : (van, jeep);
                float limit = Battle.MinVehicleDistance(mover, parked);
                Drive(b, mover, mid);
                float min = Run(b, 420);
                closest = Mathf.Min(closest, min);
                Check(min >= limit && min < limit + 1f, $"{name} from {from} min={min}");
                Check(parked.Position == mid, name + " moved the parked vehicle");
                Check(mover.CurrentSpeed == 0f && mover.Waypoints.Count == 0, name + " did not stop");
                Vector2 rest = mover.Position;
                float facing = mover.Facing;
                Run(b, 60);
                Check(mover.Position == rest && mover.Facing == facing, name + " jitters");

                // Temastan sonra tam arkadaki noktaya dolaşarak varır; iki koşu birebir aynı
                List<Vector2> Detour(bool touching)
                {
                    var (g, gv, gj) = jeepMoves ? Yard(mid, touching ? rest : from) : Yard(touching ? rest : from, mid);
                    var (m, p) = jeepMoves ? (gj, gv) : (gv, gj);
                    Vector2 goal = mid + (mid - from);
                    var trace = new List<Vector2>();
                    Drive(g, m, goal);
                    int stalled = 0;
                    for (int t = 0; t < 480 && m.Position.DistanceTo(goal) >= 1f; t++)
                    {
                        Vector2 last = m.Position;
                        float near = Run(g, 1);
                        closest = Mathf.Min(closest, near);
                        Check(near >= limit, $"{name} detour min={near}");
                        if (t > 0 && m.Position.DistanceTo(last) < 0.05f) stalled++;
                        trace.Add(m.Position);
                    }
                    Check(m.Position.DistanceTo(goal) < 1f && stalled == 0 && p.Position == mid, $"{name} detour from {(from - mid) / T} touching={touching} at={(m.Position - mid) / T} stalled={stalled}");
                    return trace;
                }
                foreach (bool touching in new[] { false, true })
                    Check(Detour(touching).SequenceEqual(Detour(touching)), name + " detour replay");
            }

            // Kenardan sürten araç kayarak geçer ve hedefe varır
            {
                var (b, van, jeep) = jeepMoves ? Yard(At(0, 0.5f), At(-6, 0)) : Yard(At(-6, 0), At(0, 0.5f));
                var mover = jeepMoves ? jeep : van;
                Drive(b, mover, At(6, 0));
                float min = Run(b, 480);
                Check(min >= Battle.MinVehicleDistance(van, jeep) && mover.Position.DistanceTo(At(6, 0)) < 1f, $"{name} slide min={min} at={mover.Position}");
            }
        }

        // Karşılıklı gelen araçlar (düz, çapraz, dikey): ikisi de hedefine varır
        foreach (Vector2 dir in new[] { new Vector2(6, 0), new Vector2(0, 6), new Vector2(5, 5), new Vector2(-6, 0), new Vector2(6, 1) })
        {
            Vector2 p = At(-dir.X, -dir.Y), q = At(dir.X, dir.Y);
            var (b, van, jeep) = Yard(p, q);
            Drive(b, van, q);
            Drive(b, jeep, p);
            float min = Run(b, 900);
            Check(min >= Battle.MinVehicleDistance(van, jeep) && van.Position.DistanceTo(q) < 1f && jeep.Position.DistanceTo(p) < 1f,
                $"head-on {dir} min={min} van={(van.Position - At(0, 0)) / T} jeep={(jeep.Position - At(0, 0)) / T}");
        }

        // Yola sonradan park eden araç: rota hareket halindeyken yenilenir
        {
            var (b, van, jeep) = Yard(At(-6, 0), At(0, 4));
            Drive(b, van, At(6, 0));
            Run(b, 10);
            jeep.Position = jeep.PreviousPosition = At(0, 0);
            float min = Run(b, 480);
            Check(min >= Battle.MinVehicleDistance(van, jeep) && van.Position.DistanceTo(At(6, 0)) < 1f, $"late obstacle min={min}");
        }

        // Tek geçidi araçla kapalı avlu: durur, rotası biter; geçit açılınca çıkar
        {
            var walls = new List<int>();
            for (int k = -4; k <= 4; k++)
                foreach (var c in new[] { new Vector2I(k, -4), new Vector2I(k, 4), new Vector2I(-4, k), new Vector2I(4, k) })
                    if (c != new Vector2I(4, 0)) walls.Add(w.Index(center.X + c.X, center.Y + c.Y));
            walls = walls.Distinct().Where(k => !w.Blocked[k]).ToList();
            foreach (int k in walls) w.Blocked[k] = true;
            try
            {
                var (b, van, jeep) = Yard(At(4, 0), At(-2, 0));
                Drive(b, jeep, At(7, 0));
                float min = Run(b, 480);
                Check(min >= Battle.MinVehicleDistance(van, jeep) && jeep.Waypoints.Count == 0 && jeep.CurrentSpeed == 0f && jeep.Position.X < van.Position.X, "sealed gate");
                Drive(b, van, At(7, 3));
                Run(b, 240);
                Drive(b, jeep, At(7, 0));
                Check(Run(b, 360) >= Battle.MinVehicleDistance(van, jeep) && jeep.Position.DistanceTo(At(7, 0)) < 1f, "opened gate");
            }
            finally { foreach (int k in walls) w.Blocked[k] = false; }
        }

        // Dolaşma sürerken kaydedip yüklemek sonucu değiştirmez
        {
            var a = Battle.CreateOpenWorld(map, w.Seed);
            Check(a.Embark(a.Soldiers[0], a.Heal) && a.Embark(a.Soldiers[0], a.Jeep!), "detour save crew");
            a.Heal.Position = a.Heal.PreviousPosition = At(0, 0);
            a.Jeep!.Position = a.Jeep.PreviousPosition = At(-3, 0);
            Drive(a, a.Jeep, At(4, 0));
            for (int t = 0; t < 50; t++) a.Step();
            Check(a.Jeep.Moving, "detour save while moving");
            var c = Battle.CreateOpenWorld(map, w.Seed);
            c.Restore(Battle.ParseSave(a.SaveJson()));
            for (int t = 0; t < 240; t++) { a.Step(); c.Step(); }
            Check(a.Jeep.Position.DistanceTo(At(4, 0)) < 1f && a.SaveJson() == c.SaveJson(), "detour save continuation");
        }

        // Önceden üst üste binmiş araçlar (eski kayıt) sıçramadan ayrılır
        {
            var (b, van, jeep) = Yard(At(0, 0), At(0.2f, 0));
            for (int t = 0; t < 120; t++)
            {
                Vector2 v0 = van.Position, j0 = jeep.Position;
                b.Step();
                Check(van.Position.DistanceTo(v0) < 5f && jeep.Position.DistanceTo(j0) < 5f, "overlap snap");
            }
            Check(van.Position.DistanceTo(jeep.Position) >= Battle.MinVehicleDistance(van, jeep), "old overlap not separated");
        }

        // Rastgele çapraz emirler: hiç çakışma yok ve iki koşu bit düzeyinde aynı
        List<Vector2> Soak()
        {
            var (b, van, jeep) = Yard(At(-3, 0), At(3, 0));
            var rng = new Random(7);
            var trace = new List<Vector2>();
            for (int k = 0; k < 120; k++)
            {
                foreach (var v in b.Vehicles) Drive(b, v, At(rng.Next(-5, 6), rng.Next(-5, 6)));
                Check(Run(b, 45) >= Battle.MinVehicleDistance(van, jeep), "soak overlap");
                trace.Add(van.Position);
                trace.Add(jeep.Position);
            }
            return trace;
        }
        Check(Soak().SequenceEqual(Soak()), "collision replay");

        // Başlangıç ve ışınlama: haritanın her yanında araçlar ayrık ve yürünebilir karoda
        var world = Battle.CreateOpenWorld(map, w.Seed);
        bool Apart() => world.Heal.Position.DistanceTo(world.Jeep!.Position) >= Battle.MinVehicleDistance(world.Heal, world.Jeep)
                        && map.Walkable(world.Heal.Position) && map.Walkable(world.Jeep.Position);
        Check(Apart(), "start overlap");
        int teleports = 0;
        for (int y = 4; y < w.Size; y += 23)
        for (int x = 4; x < w.Size; x += 23)
        {
            Vector2I target = map.WalkableCellOf(CellCenter(new Vector2I(x, y)));
            if (world.TeleportTo(target)) teleports++;
            Check(Apart(), $"teleport overlap {target}");
            Vector2I heal = map.WalkableCellOf(CellCenter(target + new Vector2I(2, 0)));
            if (heal != target && map.FindPath(heal, target).Count > 6)
                Check(CellCenter(Battle.JeepCell(map, target, heal)).DistanceTo(CellCenter(heal)) >= HealStation.BodyRadius + Jeep.BodyRadius, "jeep start overlap");
        }
        // Jeep'in eski yerine ışınlanan ambulans da onun üstüne binmez
        Vector2I old = WorldToCell(world.Jeep!.Position);
        foreach (var o in new[] { Vector2I.Left * 2, Vector2I.Up * 2, Vector2I.Zero })
            if (map.Walkable(old + o)) { world.TeleportTo(old + o); Check(Apart(), "teleport onto jeep"); }
        Check(teleports > 100, "teleport count");
        GD.Print($"PASS vehicle collision: closest={closest:F2} limit={HealStation.BodyRadius + Jeep.BodyRadius}, head-on, slide, separation, replay, {teleports} teleports");
    }

    // Araçlar ateş ve görüş hattını bina gibi keser; yandaki birimler ve bomba etkilenmez
    private static void VehicleCover(County w)
    {
        var map = new WorldMap(w);
        const int half = 7;
        Vector2I center = default;
        bool found = false;
        for (int y = half; y < w.Size - half && !found; y += 3)
        for (int x = half; x < w.Size - half && !found; x += 3)
        {
            found = true;
            for (int j = -half; j <= half && found; j++)
            for (int i = -half; i <= half && found; i++) found = map.Walkable(new Vector2I(x + i, y + j));
            if (found) center = new Vector2I(x, y);
        }
        Check(found, "no open cover yard");
        Vector2 At(float x, float y) => CellCenter(center) + new Vector2(x, y) * T;

        // Bir araç ortada, diğeri uzakta; yalnızca seçilen asker ateş eder
        (Battle B, Vehicle Cover, Soldier Shooter) Field(bool jeepCover, float facing, int shooter)
        {
            var b = new Battle(map, center, center, w.Seed);
            b.AddJeep(center);
            var cover = b.Vehicles[jeepCover ? 1 : 0];
            var other = b.Vehicles[jeepCover ? 0 : 1];
            cover.Position = cover.PreviousPosition = At(0, 0);
            cover.Facing = facing;
            other.Position = other.PreviousPosition = At(-6, 6);
            foreach (var s in b.Soldiers)
            {
                s.Position = s.PreviousPosition = At(-6 + s.Id, -6);
                s.Stance = FireStance.HoldFire;
            }
            var me = b.Soldiers.First(s => s.Id == shooter);
            me.Stance = FireStance.FireAtWill;
            me.Position = me.PreviousPosition = At(-1.5f, 0);
            return (b, cover, me);
        }
        Zombie Add(Battle b, Vector2 p, int id)
        {
            var z = new Zombie(p, ZombieKind.Tank, ZombiePopulation.Stats(ZombieKind.Tank), 0) { PopulationId = id, Home = p, Goal = p, MindTimer = 99f };
            b.Zombies.Add(z);
            return z;
        }
        // Birimler yerinde tutulur: yalnızca hat sınanır
        int Shots(Battle b, Soldier s, Vector2 at, (Zombie Z, Vector2 P)[] pinned, int steps = 200)
        {
            int shots = 0;
            for (int t = 0; t < steps; t++)
            {
                s.Position = s.PreviousPosition = at;
                foreach (var (z, p) in pinned) { z.Position = z.PreviousPosition = p; z.Waypoints.Clear(); z.Knockback = Vector2.Zero; }
                b.Step();
                shots += b.Events.Count(e => e.Kind == BattleEventKind.Shot);
            }
            return shots;
        }

        foreach (bool jeepCover in new[] { false, true })
        foreach (float facing in new[] { 0f, Mathf.Pi / 2f, 0.7f })
        foreach (int id in new[] { 0, 2, 3 })   // piyade, pompalı, keskin nişancı
        {
            string name = $"{(jeepCover ? "jeep" : "ambulance")} facing={facing:F1} soldier={id}";
            var (b, cover, me) = Field(jeepCover, facing, id);
            var z = Add(b, At(1, 0), 1);
            float hp = z.Hp;
            var pin = new[] { (z, At(1, 0)) };
            Check(Shots(b, me, At(-1, 0), pin) == 0 && z.Hp == hp, name + " shot through vehicle");
            // Açı değişince vurur
            Check(Shots(b, me, At(1, -1.8f), pin, 120) > 0 && z.Hp < hp, name + " cannot shoot after flanking");
            // Araç çekilince de vurur
            var (b2, cover2, me2) = Field(jeepCover, facing, id);
            var z2 = Add(b2, At(1, 0), 1);
            cover2.Position = cover2.PreviousPosition = At(0, 6);
            Check(Shots(b2, me2, At(-1, 0), new[] { (z2, At(1, 0)) }, 120) > 0 && z2.Hp < hp, name + " cannot shoot after vehicle left");
        }

        // Pompalının açık hedefe attığı saçma, araç arkasındaki ikinci zombiye geçmez
        float Stray(bool vehicle)
        {
            // Açık hedef 18° yanda: saçmanın iç kenarı (~3°) arkadaki zombiye gider, araç yalnızca onu örter
            Vector2 from = At(-1.2f, 0), seen = from + Vector2.Right.Rotated(Mathf.DegToRad(18f)) * 110f, behind = At(1, 0);
            var (b, cover, me) = Field(false, 0f, 2);
            if (!vehicle) cover.Position = cover.PreviousPosition = At(0, 6);
            var open = Add(b, seen, 1);
            var hidden = Add(b, behind, 2);
            float hp = hidden.Hp;
            int shots = 0;
            for (int k = 0; k < 10; k++)
            {
                open.Hp = 1e5f;
                shots += Shots(b, me, from, new[] { (open, seen), (hidden, behind) }, 60);
            }
            Check(shots >= 5, "pellet setup");
            return hp - hidden.Hp;
        }
        Check(Stray(true) == 0f, "pellet passed through vehicle");
        Check(Stray(false) > 0f, "pellet control never hits");

        // Görüş: araç keser, çekilince veya yana çıkınca görülür; aracın kendisi görünür
        foreach (bool jeepCover in new[] { false, true })
        {
            var (b, cover, me) = Field(jeepCover, 0.3f, 0);
            me.Stance = FireStance.HoldFire;
            var z = Add(b, At(-3, 0), 1);
            z.Facing = 0f;
            Check(!b.Sees(z, At(3, 0)) && !b.Sees(z, At(1, 0)) && b.Sees(z, At(3, 3)) && b.Sees(z, cover.Position), "vehicle sight");
            Check(!b.Sees(z, At(3, 0), lit: true), "light seen through vehicle");
            for (int t = 0; t < 3 * Battle.SenseInterval; t++)
            {
                z.Position = At(-3, 0);
                z.Facing = 0f;
                me.Position = At(3, 0);
                b.Step();
                Check(z.Mind != ZombieMind.Chase, "hidden soldier chased");
            }
            cover.Position = cover.PreviousPosition = At(0, 6);
            Check(b.Sees(z, At(3, 0)), "sight after vehicle left");
            z.Position = At(-3, 0);
            z.Facing = 0f;
            for (int t = 0; t < 2 * Battle.SenseInterval; t++) b.Step();
            Check(z.Mind == ZombieMind.Chase, "exposed soldier not chased");
        }

        // Kenar: gövdeye yaslanan asker dışarı doğru engellenmez, gövdenin öte yanına bakamaz
        foreach (bool jeepCover in new[] { false, true })
        {
            var (b, cover, me) = Field(jeepCover, 0.4f, 0);
            for (int k = 0; k < 32; k++)
            {
                Vector2 n = Vector2.Right.Rotated(k * Mathf.Tau / 32f);
                Vector2 near = cover.Position + n * cover.Body;
                Check(!b.VehicleBlocks(near, near + n * 4 * T) && !b.VehicleBlocks(near + n * 4 * T, near), "adjacent soldier blocked outward");
                Check(b.VehicleBlocks(near, cover.Position - n * 2 * T), "adjacent soldier sees through");
            }
            // İnen asker hemen dışarıdaki zombiye ateş edebilir
            Check(b.Embark(me, cover), "cover crew");
            var z = Add(b, At(3, 0), 3);
            b.Queue(BattleOrder.Board(Array.Empty<int>(), new[] { cover.Index }));
            b.Step();
            Vector2 outside = me.Position;
            Check(me.Riding == null && Shots(b, me, outside, new[] { (z, outside + (outside - cover.Position).Normalized() * 2 * T) }, 90) > 0, "unloaded soldier cannot fire");
        }

        // Bomba üstten geçer
        {
            var (b, cover, me) = Field(false, Mathf.Pi / 2f, 0);
            var z = Add(b, At(1.5f, 0), 1);
            float hp = z.Hp;
            b.Queue(new(OrderKind.Grenade, At(1.5f, 0)));
            Shots(b, me, At(-1.5f, 0), new[] { (z, At(1.5f, 0)) }, 60);
            Check(z.Hp < hp, "grenade blocked by vehicle");
        }

        // Arena: araç hattı kesmez
        var arena = new Battle(new WorldMap(), new(11, 12), new(12, 14), 42);
        Check(!arena.VehicleBlocks(arena.Heal.Position + new Vector2(-2 * T, 0), arena.Heal.Position + new Vector2(2 * T, 0)), "arena vehicle cover");
        GD.Print("PASS vehicle cover: fire line, pellets, flanking, sight, adjacent and unloading soldiers, grenade, arena");
    }

    private static void SaveLoad(County w)
    {
        var map = new WorldMap(w);
        var a = Battle.CreateOpenWorld(map, w.Seed);
        a.UseDayNight(19.5f);                       // alacakaranlık kayıt sırasında da sürsün
        var pop = a.Population!;
        void Put(Soldier s, Vector2 p) { s.Position = s.PreviousPosition = p; s.Waypoints.Clear(); }

        // Manga en yakın zombinin 3,5 karo önüne (silah menzili 4,6); bir asker Jeep'i sürer
        Vector2 start = CellCenter(w.Start);
        int near = Enumerable.Range(0, pop.Count).OrderBy(id => pop.PositionOf(id).DistanceSquaredTo(start)).First();
        Vector2 zp = pop.PositionOf(near);
        Vector2 spot = CellCenter(map.WalkableCellOf(zp + (start - zp).Normalized() * 3.5f * T));
        var jeep = a.Jeep!;
        Check(a.Embark(a.Soldiers[1], jeep), "save embark");
        foreach (var s in a.Soldiers) Put(s, spot + s.SlotOffset);
        var cache = a.Loot!.Open.OrderBy(c => c.Position.DistanceSquaredTo(spot)).First(c => c.Kind == CacheKind.Ammo);
        a.Soldiers[0].Ammo = 0;   // tam yük: kutu tükenir
        Put(a.Soldiers[0], cache.Position);
        a.Step();
        Check(cache.Taken, "save loot pickup");
        Put(a.Soldiers[0], spot + a.Soldiers[0].SlotOffset);
        a.Queue(BattleOrder.SetStance(new[] { 3 }, FireStance.HoldFire));
        a.Queue(BattleOrder.Lights(new[] { 2 }, Array.Empty<int>(), false));
        a.Queue(BattleOrder.DriveVehicles(new[] { jeep.Index }, jeep.Position + new Vector2(6 * T, 0)));
        bool thrown = false;
        for (int t = 0; t < 900 && !a.SquadDown; t++)
        {
            if (!thrown && t >= 60 && a.GrenadeReady)
            {
                a.Queue(new(OrderKind.Grenade, a.Zombies.Count > 0 ? a.Zombies[0].Position : zp));
                thrown = true;
            }
            a.Step();
        }
        Check(!a.SquadDown && a.Kills > 0 && thrown, $"save setup kills={a.Kills} thrown={thrown}");
        // Kayıt anında kuyrukta bekleyen emir de saklanmalı
        a.Queue(BattleOrder.MoveUnits(a.Soldiers.Select(s => s.Id), spot + new Vector2(0, 3 * T)));

        var timer = Stopwatch.StartNew();
        string json = a.SaveJson();
        timer.Stop();
        var data = Battle.ParseSave(json);
        Check(data.SchemaVersion == SaveData.CurrentSchema && data.Seed == w.Seed && data.Tick == a.Tick && data.Orders.Length == 1, "save header");
        int[] dead = data.Zombies.Dead!;
        Check(dead.Length == a.Kills && dead.All(id => pop.TierOf(id) == ZombieTier.Dead), "save dead list");
        Check(data.LootTaken.SequenceEqual(new[] { cache.Id }), "save loot delta");
        int touched = pop.TouchedCount;
        Check(data.Zombies.Records!.Length / 6 + dead.Length == touched && touched < pop.Count / 4, $"save zombie delta {touched}");

        // Atomik yazma ve geri okuma (oyuncunun hızlı kaydına dokunmaz)
        const string path = "user://saves/test_roundtrip.json";
        Battle.WriteAtomic(path, json);
        Check(Battle.ReadSave(path) == json && !System.IO.File.Exists(ProjectSettings.GlobalizePath(path) + ".tmp"), "atomic save file");
        Battle.WriteAtomic(path, json + " ");
        Check(Battle.ReadSave(path) == json + " ", "atomic overwrite");
        System.IO.File.Delete(ProjectSettings.GlobalizePath(path));

        // Yükleme: aynı tohumdan yeni dünya + delta
        timer.Restart();
        var b = Battle.CreateOpenWorld(new WorldMap(w), w.Seed);
        b.Restore(Battle.ParseSave(json));
        timer.Stop();
        GD.Print($"save size={json.Length / 1024f:F1}KB touched={touched} dead={dead.Length} bodies={data.Zombies.Bodies!.Length} load={timer.ElapsedMilliseconds}ms");
        Check(b.SaveJson() == json, "save round trip");
        Check(b.Soldiers.Count == a.Soldiers.Count && b.Soldiers.Zip(a.Soldiers).All(p => p.First.Id == p.Second.Id && p.First.Position == p.Second.Position
              && p.First.Hp == p.Second.Hp && p.First.Ammo == p.Second.Ammo && p.First.LightOn == p.Second.LightOn && p.First.Stance == p.Second.Stance), "save soldiers");
        Check(b.SoldierById(3)?.Stance == FireStance.HoldFire && b.SoldierById(2)?.LightOn == false && b.Jeep!.Driver?.Id == 1 && b.Jeep.Driver.Riding == b.Jeep, "save stance, light, seat");
        Check(b.Vehicles.Zip(a.Vehicles).All(p => p.First.Position == p.Second.Position && p.First.Facing == p.Second.Facing && p.First.LightsOn == p.Second.LightsOn)
              && b.Heal.Stock == a.Heal.Stock && b.GrenadeStock == a.GrenadeStock && b.GrenadeStock < Battle.StartGrenades, "save vehicles and stocks");
        Check(dead.All(id => b.Population!.TierOf(id) == ZombieTier.Dead && b.Population.BodyOf(id) == null) && b.Population!.Alive == pop.Alive, "dead zombies returned");
        Check(b.Loot!.All[cache.Id].Taken && !b.Loot.Open.Contains(b.Loot.All[cache.Id]) && b.Loot.Remaining == a.Loot.Remaining, "taken loot returned");
        Check(b.Hour == a.Hour && b.Phase == a.Phase && b.Kills == a.Kills && b.Zombies.Select(z => z.PopulationId).SequenceEqual(a.Zombies.Select(z => z.PopulationId)), "save clock and actives");

        // Kesintisiz koşuyla birebir devam: aynı emirler, 1200 adım
        int killsAtSave = a.Kills;
        for (int t = 0; t < 1200; t++)
        {
            if (t == 200)
                foreach (var g in new[] { a, b }) g.Queue(BattleOrder.MoveUnits(g.Soldiers.Select(s => s.Id), spot));
            if (t == 400)
                foreach (var g in new[] { a, b }) g.Queue(BattleOrder.Board(Array.Empty<int>(), new[] { jeep.Index }));
            a.Step();
            b.Step();
        }
        Check(a.SaveJson() == b.SaveJson() && a.Kills == b.Kills && a.Tick == b.Tick, "save continuation diverged");
        Check(a.Kills > killsAtSave || a.Zombies.Count > 0, "save continuation idle");

        // Hatalı kayıtlar reddedilir, arena kaydetmez
        var stale = Battle.ParseSave(json);
        stale.SchemaVersion = 99;
        Check(Throws(() => Battle.CreateOpenWorld(new WorldMap(w), w.Seed).Restore(stale)), "schema check");
        Check(Throws(() => a.Restore(Battle.ParseSave(json))), "restore into running battle");
        var arena = new Battle(new WorldMap(), new(11, 12), new(12, 14), 42);
        Check(!arena.CanSave && Throws(() => arena.Capture()), "arena save");
        GD.Print($"PASS save/load: {json.Length / 1024f:F1} KB, round trip, dead zombies, loot, 1200-step continuation (kills {killsAtSave}->{a.Kills})");
    }

    private static bool Throws(Action action)
    {
        try { action(); return false; }
        catch (Exception) { return true; }
    }

    private static void Loot(County w)
    {
        var map = new WorldMap(w);
        Vector2 start = CellCenter(w.Start), heal = CellCenter(w.Start + new Vector2I(2, 0));
        var clear = new[] { start, heal };
        var timer = Stopwatch.StartNew();
        var loot = LootCaches.Generate(map, w.Seed, clear);
        timer.Stop();
        int ammo = loot.CountOf(CacheKind.Ammo), med = loot.CountOf(CacheKind.Medical), nade = loot.CountOf(CacheKind.Grenade);
        GD.Print($"loot seed={w.Seed} count={loot.All.Count} ammo={ammo} medical={med} grenade={nade} generation={timer.ElapsedMilliseconds}ms");
        Check(loot.All.Count is >= 200 and <= 900 && ammo > 0 && med > 0 && nade > 0 && nade < med && nade < ammo, "loot counts");

        // v0.18: yakıt ve tamir sonda, eskilerin kimliği korunur; istasyon, garaj, sanayi ve yol kenarında
        int fuel = loot.CountOf(CacheKind.Fuel), repair = loot.CountOf(CacheKind.Repair), old = ammo + med + nade;
        GD.Print($"vehicle supplies fuel={fuel} repair={repair}");
        Check(fuel is >= 30 and <= 200 && repair is >= 20 and <= 200 && loot.All.Take(old).All(c => c.Kind <= CacheKind.Grenade), "vehicle supply counts");
        Check(w.Seed != 42 || (ammo, med, nade) == (229, 183, 32), "v0.15 caches moved");
        bool AtDoor(LootCache c, Func<House, bool> type) => w.Buildings.Any(b => type(b.Type) && (WorldToCell(c.Position) - b.Door).Abs() is var d && d.X <= 3 && d.Y <= 3);
        bool AtRoad(LootCache c) => Enumerable.Range(0, 49).Any(k => { var n = WorldToCell(c.Position) + new Vector2I(k % 7 - 3, k / 7 - 3); return w.Has(n.X, n.Y) && County.IsRoad(w.Tiles[w.Index(n.X, n.Y)]); });
        var serviced = loot.All.Skip(old).Where(c => c.Kind is CacheKind.Fuel or CacheKind.Repair).ToList();
        Check(serviced.Count(c => AtDoor(c, h => h is House.Fuel or House.Garage or House.Mill or House.Depot or House.Tank) || AtRoad(c)) > serviced.Count * 0.8f
              && serviced.Count(c => c.Kind == CacheKind.Fuel && AtDoor(c, h => h == House.Fuel)) >= 10, "vehicle supply places");

        // Tohum determinizmi
        var again = LootCaches.Generate(map, w.Seed, clear);
        Check(again.All.Select(c => (c.Position, c.Kind)).SequenceEqual(loot.All.Select(c => (c.Position, c.Kind))), "loot seed replay");
        var other = LootCaches.Generate(map, w.Seed + 1, clear);
        Check(!other.All.Select(c => (c.Position, c.Kind)).SequenceEqual(loot.All.Select(c => (c.Position, c.Kind))), "loot seed ignored");

        // Su, bina ve lot dışı, başlangıçtan uzak, ulaşılabilir
        foreach (var c in loot.All)
        {
            Vector2I cell = WorldToCell(c.Position);
            int i = w.Index(cell.X, cell.Y);
            Check(map.Walkable(cell) && !w.Blocked[i] && w.Tiles[i] != Land.Water, "loot on blocked or water cell");
            Check(!w.Buildings.Any(b => b.Lot.HasPoint(cell)), "loot inside a building lot");
            Check(c.Position.DistanceTo(start) >= (LootCaches.StartClearanceCells - 1) * T, "loot in start clearance");
        }
        foreach (var c in loot.All.Where((_, k) => k % 20 == 0))
            Check(map.FindPath(map.WalkableCellOf(start), WorldToCell(c.Position)).Count > 0, "unreachable loot");

        // Bölge ağırlığı: askerî/polis kapılarının yakınında mermi, sağlık binalarının yakınında sağlık baskın
        int Near(CacheKind kind, Func<House, bool> type) => loot.All.Count(c => c.Kind == kind &&
            w.Buildings.Any(b => type(b.Type) && (WorldToCell(c.Position) - b.Door).Abs() is var d && d.X <= 3 && d.Y <= 3));
        bool Armed(House h) => h is House.Police or House.Barracks or House.Gate or House.Watch;
        bool Care(House h) => h is House.Hospital or House.Clinic or House.Pharmacy or House.Laboratory;
        Check(Near(CacheKind.Ammo, Armed) > Near(CacheKind.Medical, Armed) && Near(CacheKind.Medical, Care) > Near(CacheKind.Ammo, Care)
              && Near(CacheKind.Grenade, Armed) * 2 > nade, "loot ignores building types");

        // Toplama
        var b = new Battle(map, w.Start, w.Start + new Vector2I(2, 0), w.Seed);
        b.UseLimitedAmmo();
        b.UseLimitedGrenades();
        b.AttachLoot(loot);
        void Put(Soldier s, Vector2 p) { s.Position = s.PreviousPosition = p; s.Waypoints.Clear(); }
        LootCache Pick(CacheKind kind, int skip = 0) => loot.Open.Where(c => c.Kind == kind).Skip(skip).First();
        int total = loot.Remaining;
        b.Step();
        Check(loot.Remaining == total, "loot picked at start");

        Soldier s0 = b.Soldiers[0], s1 = b.Soldiers[1];
        s0.Ammo = 10; s1.Ammo = 5;
        var box = Pick(CacheKind.Ammo);
        Put(s0, box.Position + new Vector2(T, 0));
        b.Step();
        Check(!box.Taken && box.Amount == 11 && s0.Ammo == 90 && s1.Ammo == 5
              && b.Events.Any(e => e.Kind == BattleEventKind.LootPicked && (int)e.Direction.X == 80), "ammo pickup");
        s0.Ammo = 50;
        b.Step();
        Check(box.Taken && !loot.Open.Contains(box) && s0.Ammo == 59 && loot.Remaining == total - 1, "rest of the ammo box");
        s0.Ammo = 90;
        for (int t = 0; t < 120; t++) b.Step();
        Check(box.Taken && !loot.Open.Contains(box) && loot.Remaining == total - 1, "loot respawned");
        var full = Pick(CacheKind.Ammo);
        Put(s0, full.Position);
        b.Step();
        Check(!full.Taken && loot.Open.Contains(full), "full ammo consumed a box");
        // Mermi kişiseldir: kutu yalnızca en yakın eksik askeri doldurur, yanındaki almaz
        s0.Ammo = 0; s1.Ammo = 2;
        Put(s1, full.Position + new Vector2(0, 1.5f * T));
        b.Step();
        Check(full.Taken && s0.Ammo == 90 && s1.Ammo == 2, "ammo is personal");

        float stock = b.Heal.Stock;
        var kit = Pick(CacheKind.Medical);
        Put(s0, kit.Position);
        b.Step();
        Check(kit.Taken && Math.Abs(b.Heal.Stock - stock - LootCaches.MedicalStock) < 0.01f, "medical pickup");

        Check(b.GrenadeStock == Battle.StartGrenades, "start grenades");
        var crate = Pick(CacheKind.Grenade);
        Put(s0, crate.Position);
        b.Step();
        Check(crate.Taken && s0.Items[ItemKind.Grenade] == 3 && b.GrenadeStock == 4, "grenade pickup");
        var spare = Pick(CacheKind.Grenade);
        Put(s0, spare.Position);
        b.Step();
        Check(spare.Taken && s0.Items[ItemKind.Grenade] == 5, "no per-item limit");
        s0.Items[ItemKind.Grenade] = Inventory.Capacity;
        spare = Pick(CacheKind.Grenade);
        Put(s0, spare.Position);
        b.Step();
        Check(!spare.Taken && spare.Amount == 2 && s0.Items.Used == Inventory.Capacity, "full bag");
        s0.Items[ItemKind.Grenade] = 0;

        // Araç içindeyken toplanamaz; inince toplanır
        var jeep = b.AddJeep(w.Start + new Vector2I(0, 3));
        foreach (var s in b.Soldiers.ToArray()) Check(b.Embark(s, jeep), "embark");
        var aid = Pick(CacheKind.Medical);
        jeep.Position = jeep.PreviousPosition = aid.Position;
        stock = b.Heal.Stock;
        for (int t = 0; t < 30; t++) b.Step();
        Check(!aid.Taken && b.Heal.Stock == stock && b.Soldiers.Count == 0, "loot picked from inside a vehicle");
        b.Queue(BattleOrder.Board(Array.Empty<int>(), new[] { jeep.Index }));
        b.Step();
        b.Step();
        Check(aid.Taken && b.Soldiers.Count == 4, "loot not picked after unloading");

        // v0.16: farlar yalnızca sürücü varken ve karanlıkta etkili; L araç farını kapatır
        b.UseDayNight(21f);
        Check(!b.LightActive(jeep) && b.Soldiers.All(s => b.LightActive(s)), "lights at night");
        Check(b.Embark(b.Soldiers[0], jeep) && b.LightActive(jeep) && !b.LightActive(jeep.Driver!), "headlights need a driver");
        b.Queue(BattleOrder.Lights(Array.Empty<int>(), new[] { jeep.Index }, false));
        b.Step();
        Check(!jeep.LightsOn && !b.LightActive(jeep), "vehicle lights toggle");

        // Grenade stoğu: atış 1 azaltır, 0'da atılamaz; arena sınırsız
        var arena = new Battle(new WorldMap(), new(11, 12), new(12, 14), 42);
        Check(arena.GrenadeStock == -1 && arena.Loot == null, "arena supplies changed");
        GD.Print($"PASS loot: {loot.All.Count} caches, ammo/medical/grenade pickup, persistence, vehicles");
    }

    private static void ZombieAI(County w)
    {
        var map = new WorldMap(w);
        // Açık, düz bir sıra: 40 karo boyunca yürünebilir ve görüşü kesmeyen karolar
        Vector2I row = Vector2I.Zero;
        bool found = false;
        for (int y = 40; y < w.Size - 40 && !found; y += 3)
        for (int x = 40; x < w.Size - 60 && !found; x += 3)
        {
            found = true;
            for (int k = -3; k <= 42 && found; k++)
            for (int j = -2; j <= 2 && found; j++)
                found = map.Walkable(new Vector2I(x + k, y + j)) && !map.BlocksSight(x + k, y + j);
            if (found) row = new Vector2I(x, y);
        }
        Check(found, "no open test row");
        Vector2 At(float dx) => CellCenter(row) + new Vector2(dx * T, 0);
        Battle NewGame()
        {
            var b = new Battle(map, row, row + new Vector2I(0, 2), w.Seed);
            foreach (var s in b.Soldiers) s.FireCooldown = 1e6f;
            return b;
        }
        Zombie Add(Battle b, Vector2 p, ZombieKind kind, float facing, int id)
        {
            var z = new Zombie(p, kind, ZombiePopulation.Stats(kind), 0) { PopulationId = id, Facing = facing, Home = p, Goal = p, MindTimer = 99f };
            b.Zombies.Add(z);
            return z;
        }

        // Görüş: koni, menzil, yakınlık ve tür farkı
        var g = NewGame();
        var eye = Add(g, At(0), ZombieKind.Normal, 0f, 1);
        Check(g.Sees(eye, At(6)) && !g.Sees(eye, At(-6)) && g.Sees(eye, At(-1.5f)), "cone or close sense");
        Check(!g.Sees(eye, At(12)) && g.Sees(eye, At(10.5f)), "normal vision range");
        var runner = Add(g, At(0), ZombieKind.Runner, 0f, 2);
        Check(g.Sees(runner, At(12.5f)) && !g.Sees(runner, At(13.5f)), "runner vision range");
        var tank = Add(g, At(0), ZombieKind.Tank, 0f, 3);
        Check(!g.Sees(tank, At(10)), "tank vision range");

        // v0.16 gece: ışıksız hedef ~%60 menzilde görülür, ışığı açık hedef gündüzden biraz uzakta
        var night = NewGame();
        night.UseDayNight(22f);
        var owl = Add(night, At(0), ZombieKind.Normal, 0f, 4);
        Check(night.Phase == DayPhase.Night && night.Darkness == 1f, "night phase");
        Check(night.Sees(owl, At(6)) && !night.Sees(owl, At(7.5f)) && !night.Sees(owl, At(10.5f)), "night vision range");
        Check(night.Sees(owl, At(12.4f), lit: true) && !night.Sees(owl, At(13.2f), lit: true), "lit night vision range");
        Check(!night.Sees(owl, At(-6), lit: true), "light ignores the vision cone");
        var dawn = NewGame();
        dawn.UseDayNight(6f);
        Check(dawn.Phase == DayPhase.Dawn && dawn.Darkness is > 0f and < 1f && dawn.VisionScale(false) is > Battle.NightVisionScale and < 1f, "dawn twilight");

        // Gece algısı: 9 karodaki ışıksız asker görülmez, feneri açınca kovalanır (L emri kuyruktan)
        Battle Sneak(bool lit)
        {
            var b = NewGame();
            b.UseDayNight(23f);
            for (int k = 0; k < b.Soldiers.Count; k++) { var s = b.Soldiers[k]; s.Position = s.PreviousPosition = At(k == 0 ? 9 : -20 - k); s.Waypoints.Clear(); }
            b.Queue(BattleOrder.Lights(b.Soldiers.Select(s => s.Id), Array.Empty<int>(), false));
            if (lit) b.Queue(BattleOrder.Lights(new[] { b.Soldiers[0].Id }, Array.Empty<int>(), true));
            Add(b, At(0), ZombieKind.Normal, 0f, 7);
            for (int t = 0; t < Battle.SenseInterval * 2; t++) b.Step();
            return b;
        }
        var dark = Sneak(false);
        Check(dark.Soldiers.All(s => !s.LightOn) && dark.Zombies[0].Mind != ZombieMind.Chase, "unlit soldier seen at night");
        var torch = Sneak(true);
        Check(torch.Soldiers[0].LightOn && torch.Zombies[0].Mind == ZombieMind.Chase, "lit soldier not seen at night");
        var noon = NewGame();
        Check(!noon.DayNight && noon.Darkness == 0f && noon.Sees(Add(noon, At(0), ZombieKind.Normal, 0f, 8), At(10.5f)), "day vision changed");

        // Bina ayak izi görüşü keser
        int blocked = 0;
        foreach (var b in w.Buildings)
        {
            if (b.Lot.Size.X > 6 || b.Lot.Size.X < 2 || b.Lot.Size.Y < 2) continue;
            int y = b.Lot.Position.Y + b.Lot.Size.Y / 2;
            var left = new Vector2I(b.Lot.Position.X - 1, y);
            var right = new Vector2I(b.Lot.End.X, y);
            if (!map.Walkable(left) || !map.Walkable(right) || map.BlocksSight(left.X, left.Y) || map.BlocksSight(right.X, right.Y)) continue;
            if (!Enumerable.Range(b.Lot.Position.X, b.Lot.Size.X).Any(x => map.BlocksSight(x, y))) continue;
            var watcher = new Zombie(CellCenter(left), ZombieKind.Runner, ZombiePopulation.Stats(ZombieKind.Runner), 0) { Facing = 0f };
            Check(!map.ClearSight(CellCenter(left), CellCenter(right)) && !g.Sees(watcher, CellCenter(right)), "seen through building " + b.Type);
            if (++blocked >= 25) break;
        }
        Check(blocked >= 10 && map.ClearSight(At(0), At(30)), "building sight fixtures");

        // Görünce takip, görüşten çıkınca son görülen konumu araştırma, bulamayınca gezinme
        var chase = NewGame();
        var hunter = Add(chase, At(6), ZombieKind.Tank, Mathf.Pi, 7);
        for (int t = 0; t < SenseIntervalTicks + 1; t++) chase.Step();
        Check(hunter.Mind == ZombieMind.Chase && hunter.Target != null, "visible soldier not chased");
        Vector2 lastSeen = hunter.Target!.Position;
        foreach (var s in chase.Soldiers) s.Position = s.PreviousPosition = At(42) + s.SlotOffset;
        bool investigated = false, wandered = false;
        for (int t = 0; t < 60 * 20 && !wandered; t++)
        {
            chase.Step();
            if (hunter.Mind == ZombieMind.Investigate && !investigated)
            {
                investigated = true;
                Check(hunter.Goal.DistanceTo(lastSeen) < 1f, "investigate goal is not the last seen position");
            }
            Check(hunter.Mind != ZombieMind.Chase || chase.Tick < 60 * 2, "kept chasing an unseen target");
            wandered = investigated && hunter.Mind == ZombieMind.Wander;
        }
        Check(wandered && hunter.Position.DistanceTo(lastSeen) < 1.5f * T, "did not give up and wander");

        // Ses: silah türüne göre yarıçap; uzaktaki zombiyi yalnızca bomba uyarır
        var loud = NewGame();
        foreach (var s in loud.Soldiers) s.FireCooldown = 0f;
        Add(loud, At(3.5f), ZombieKind.Tank, 0f, 10);           // hedef (arkası dönük)
        var near = Add(loud, At(-15), ZombieKind.Normal, Mathf.Pi, 11);
        var far = Add(loud, At(-37), ZombieKind.Normal, Mathf.Pi, 12);
        var seenKinds = new System.Collections.Generic.HashSet<NoiseKind>();
        for (int t = 0; t < 180; t++)
        {
            loud.Step();
            foreach (var n in loud.Noises)
            {
                seenKinds.Add(n.Kind);
                float expected = n.Kind switch
                {
                    NoiseKind.Rifle => Battle.NoiseRifle, NoiseKind.Shotgun => Battle.NoiseShotgun,
                    NoiseKind.Sniper => Battle.NoiseSniper, NoiseKind.Grenade => Battle.NoiseGrenade, _ => Battle.NoiseEngine,
                };
                Check(n.Radius == expected, "noise radius");
            }
        }
        Check(seenKinds.IsSupersetOf(new[] { NoiseKind.Rifle, NoiseKind.Shotgun, NoiseKind.Sniper }), "gun noise missing: " + string.Join(",", seenKinds));
        Check(near.Mind == ZombieMind.Investigate && near.Goal.DistanceTo(At(0)) < 3 * T, "gunfire not heard");
        Check(far.Mind == ZombieMind.Wander, "gunfire heard beyond its radius");
        loud.Queue(new(OrderKind.Grenade, At(4)));
        bool exploded = false;
        for (int t = 0; t < 120 && !exploded; t++)
        {
            loud.Step();
            exploded = loud.Noises.Any(n => n.Kind == NoiseKind.Grenade);
        }
        Check(exploded && far.Mind == ZombieMind.Investigate && far.Goal.DistanceTo(At(4)) < Battle.GrenadeRange, "grenade not heard");

        // Motor sesi: hareket eden sürücülü ambulans çevresini uyarır, duran araç uyarmaz
        var van = NewGame();
        var listener = Add(van, CellCenter(row + new Vector2I(0, 2)) + new Vector2(-8 * T, 0), ZombieKind.Normal, Mathf.Pi, 20);
        van.Queue(new(OrderKind.ToggleBoard));
        for (int t = 0; t < 90; t++) van.Step();
        Check(van.Heal.HasDriver && !van.Noises.Any() && listener.Mind == ZombieMind.Wander, "idle engine made noise");
        van.Queue(new(OrderKind.Drive, At(30)));
        bool engine = false;
        for (int t = 0; t < 240 && !engine; t++)
        {
            van.Step();
            engine = van.Noises.Any(n => n.Kind == NoiseKind.Engine);
        }
        Check(engine && listener.Mind is ZombieMind.Investigate or ZombieMind.Chase, "engine not heard");

        // Jeep motoru da ses üretir
        var jeepGame = NewGame();
        var jeep = jeepGame.AddJeep(row + new Vector2I(2, -2));
        var jeepEar = Add(jeepGame, jeep.Position + new Vector2(-8 * T, 0), ZombieKind.Normal, Mathf.Pi, 21);
        Check(jeepGame.Embark(jeepGame.Soldiers[0], jeep), "jeep boarding");
        jeepGame.Queue(BattleOrder.DriveVehicles(new[] { jeep.Index }, At(30)));
        bool jeepNoise = false;
        for (int t = 0; t < 240 && !jeepNoise; t++)
        {
            jeepGame.Step();
            jeepNoise = jeepGame.Noises.Any(n => n.Kind == NoiseKind.Engine && n.Position == jeep.Position);
        }
        Check(jeepNoise && jeep.Moving && jeepEar.Mind is ZombieMind.Investigate or ZombieMind.Chase, "jeep engine not heard");

        // Kalıcı nüfusta sesi duyan seyrek zombi kaynağa yürür
        var pop = ZombiePopulation.Generate(map, w.Seed, new[] { CellCenter(w.Start) });
        var world = new Battle(map, row, row + new Vector2I(0, 2), w.Seed);
        world.AttachPopulation(pop);
        int hub = Enumerable.Range(0, pop.Count).First(i => pop.TierOf(i) == ZombieTier.Dormant && pop.PositionOf(i).DistanceTo(CellCenter(w.Start)) > 200 * T);
        foreach (var s in world.Soldiers) { s.Position = s.PreviousPosition = pop.PositionOf(hub) + new Vector2(30 * T, 0) + s.SlotOffset; s.FireCooldown = 1e6f; }
        pop.Refresh(world);
        var roamers = pop.Roaming.Where(z => z.Position.DistanceTo(world.Soldiers[0].Position) < Battle.NoiseGrenade - T).ToList();
        world.MakeNoise(world.Soldiers[0].Position, Battle.NoiseGrenade, NoiseKind.Grenade);
        Check(roamers.Count > 0 && roamers.All(z => z.Mind == ZombieMind.Investigate), "roaming zombies ignored noise");
        float before = roamers.Average(z => z.Position.DistanceTo(world.Soldiers[0].Position));
        for (int t = 0; t < 120; t++) world.Step();
        float after = roamers.Where(z => z.Alive).Average(z => z.Position.DistanceTo(world.Soldiers[0].Position));
        Check(after < before - 2 * T, "roaming zombies did not approach the noise");
        GD.Print($"PASS zombie behaviour: sight, buildings ({blocked}), chase/investigate/wander, gun/grenade/ambulance/jeep noise, roaming {roamers.Count}");
    }

    private const int SenseIntervalTicks = Battle.SenseInterval;

    private static void Teleport(Battle b, Vector2 near)
    {
        var cell = b.Map.WalkableCellOf(near);
        foreach (var s in b.Soldiers)
        {
            s.Waypoints.Clear();
            s.Position = s.PreviousPosition = CellCenter(cell) + s.SlotOffset;
        }
    }

    private static void TierInvariant(Battle b, ZombiePopulation pop)
    {
        var anchors = b.Soldiers.Select(s => s.Position).ToList();
        if (b.Heal.HasDriver) anchors.Add(b.Heal.Position);
        float Near(Vector2 p) => anchors.Min(a => a.DistanceTo(p));
        int active = 0, roaming = 0, dormant = 0;
        for (int i = 0; i < pop.Count; i++)
        {
            float d = Near(pop.PositionOf(i));
            switch (pop.TierOf(i))
            {
                case ZombieTier.Active: active++; Check(d <= ZombiePopulation.ActiveExit + 1, "far zombie active"); break;
                case ZombieTier.Roaming: roaming++; Check(d <= ZombiePopulation.RoamExit + 1, "far zombie roaming"); break;
                case ZombieTier.Dormant: dormant++; Check(d > ZombiePopulation.RoamEnter, "near zombie asleep"); break;
            }
        }
        Check(active == pop.ActiveCount && active == b.Zombies.Count(z => z.PopulationId >= 0) && active <= ZombiePopulation.MaxActive
            && roaming == pop.Roaming.Count && dormant == pop.DormantCount, "tier bookkeeping");
        if (active < ZombiePopulation.MaxActive)
            Check(pop.Roaming.All(z => Near(z.Position) > ZombiePopulation.ActiveEnter), "near zombie not active under cap");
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
