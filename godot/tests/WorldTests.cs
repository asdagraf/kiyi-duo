using Godot;
using System;
using System.Diagnostics;
using System.Linq;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

public partial class WorldTests : Node
{
    private static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
    public override void _Ready()
    {
        try
        {
            var baseline = Run(42);
            var copy = CountyGenerator.Generate(42);
            Check(baseline.Tiles.SequenceEqual(copy.Tiles) && baseline.Zones.SequenceEqual(copy.Zones)
                && baseline.Marks.SequenceEqual(copy.Marks) && baseline.Blocked.SequenceEqual(copy.Blocked)
                && baseline.Sites.SequenceEqual(copy.Sites) && baseline.Buildings.SequenceEqual(copy.Buildings)
                && baseline.Chunks.Zip(copy.Chunks).All(c=>c.First.Props.SequenceEqual(c.Second.Props)), "seed replay");
            foreach (int seed in new[]{0, -17, 12345, int.MaxValue})
                Check(!baseline.Tiles.SequenceEqual(Run(seed).Tiles),"different seed");
            GD.Print("PASS WorldTests");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr(error);
            GetTree().Quit(1);
        }
    }
    private static County Run(int seed)
    {
        var timer=Stopwatch.StartNew();
        var w=CountyGenerator.Generate(seed);
        timer.Stop();
        int types=w.Buildings.Select(b=>b.Type).Distinct().Count();
        GD.Print($"seed={seed} generation={timer.ElapsedMilliseconds}ms buildings={w.Buildings.Count} types={types} details={w.Chunks.Sum(c=>c.Props.Count)}");
        if (seed==42) GD.Print(string.Join(" ",w.Zones.GroupBy(z=>z).Select(g=>$"{g.Key}={100d*g.Count()/w.Tiles.Length:F1}%")));
        Check(w.Size==1024 && w.Tiles.Length==1048576 && w.Chunks.Length==1024,"size");
        Check(types==Catalogue.Plans.Count,"missing type "+string.Join(",",Catalogue.Plans.Keys.Except(w.Buildings.Select(b=>b.Type))));
        var occupied=new bool[w.Tiles.Length];
        foreach (var b in w.Buildings)
        for (int y=b.Lot.Position.Y;y<b.Lot.End.Y;y++)
        for (int x=b.Lot.Position.X;x<b.Lot.End.X;x++)
        {
            int i=w.Index(x,y);
            Check(w.Has(x,y) && w.Blocked[i] && !occupied[i] && w.Tiles[i]!=Land.Water && !County.IsRoad(w.Tiles[i]),"footprint");
            occupied[i]=true;
        }
        foreach (var chunk in w.Chunks)
        foreach (var d in chunk.Props) Check(!occupied[w.Index(d.Cell.X,d.Cell.Y)],"prop overlap");
        Check(w.Tiles.Contains(Land.Bridge) && w.Tiles.Contains(Land.Runway),"infrastructure");
        return w;
    }
}
