using Godot;
using System;
using System.Collections.Generic;

namespace AshesOfOrder;

/// <summary>Rota hesabında geçici daire engel (ör. duran araç).</summary>
public readonly record struct PathObstacle(Vector2 Center, float Radius)
{
    public bool Contains(Vector2 p) => p.DistanceTo(Center) < Radius;

    /// <summary>Doğru parçası daireye giriyor mu. İçeride başlayan parça yalnızca dışarı doğruysa serbesttir.</summary>
    public bool Crosses(Vector2 a, Vector2 b)
    {
        Vector2 d = b - a, rel = a - Center;
        if (rel.Length() < Radius) return d.Dot(rel) < 0f;
        float len = d.LengthSquared();
        float t = len > 0f ? Mathf.Clamp(-rel.Dot(d) / len, 0f, 1f) : 0f;
        return (rel + d * t).Length() < Radius;
    }
}

/// <summary>Weighted A* on implicit neighbours. Reuse buffers, reset only visited cells.</summary>
internal sealed class CountyPaths(County world)
{
    private readonly int[] costs = new int[world.Tiles.Length];
    private readonly int[] previous = new int[world.Tiles.Length];
    private readonly List<int> touched = new();
    private readonly PriorityQueue<int, int> open = new();
    /// <param name="avoid">Geçici daire engeller (dünya birimi): hiçbir adım bu dairelere girmez.</param>
    /// <param name="barricades">Ek maliyetle, yalnızca düz adımla girilen karolar; köşelerinden çapraz geçilmez.</param>
    public List<Vector2I> Find(Vector2I start, Vector2I end, IReadOnlyList<PathObstacle>? avoid = null,
        IReadOnlyDictionary<int, Barricade>? barricades = null, int barricadeCost = 0)
    {
        int n = world.Size;
        var path = new List<Vector2I>();
        int src = world.Index(start.X, start.Y), dst = world.Index(end.X, end.Y);
        foreach (int cell in touched) costs[cell] = 0;
        touched.Clear();
        open.Clear();
        touched.Add(src);
        costs[src] = 1;
        open.Enqueue(src, 0);
        while (open.TryDequeue(out int i, out _))
        {
            if (i == dst)
            {
                for (; i != src; i = previous[i]) path.Add(new(i % n, i / n));
                path.Add(start);
                path.Reverse();
                break;
            }
            if (costs[i] < 0) continue;
            int cost = costs[i], x = i % n, y = i / n;
            costs[i] = -1;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int a = x + dx, b = y + dy;
                    if (!world.Has(a, b)) continue;
                    int j = a + b * n;
                    if (costs[j] < 0 || world.Blocked[j]) continue;
                    bool diagonal = dx != 0 && dy != 0;
                    if (diagonal && (world.Blocked[i + dx] || world.Blocked[i + dy * n])) continue;
                    bool wall = barricades != null && barricades.ContainsKey(j);
                    if (diagonal && barricades != null && (wall || barricades.ContainsKey(i + dx) || barricades.ContainsKey(i + dy * n))) continue;
                    if (avoid != null && Crosses(avoid, new Vector2I(x, y), new Vector2I(a, b))) continue;
                    int step = world.Tiles[j] switch
                    {
                        Land.Bridge or Land.Road or Land.Gravel => 10,
                        Land.Woods => 19,
                        Land.Wheat or Land.Crops => 16,
                        _ => 13
                    };
                    int score = cost + (diagonal ? step * 14 / 10 : step) + (wall ? barricadeCost : 0);
                    if (costs[j] != 0 && costs[j] <= score) continue;
                    if (costs[j] == 0) touched.Add(j);
                    costs[j] = score;
                    previous[j] = i;
                    int u = Math.Abs(end.X - a), v = Math.Abs(end.Y - b);
                    open.Enqueue(j, score + 16 * Math.Max(u, v) + 7 * Math.Min(u, v));
                }
        }
        return path;
    }

    private static bool Crosses(IReadOnlyList<PathObstacle> avoid, Vector2I from, Vector2I to)
    {
        Vector2 a = IsoMath.CellCenter(from), b = IsoMath.CellCenter(to);
        foreach (var o in avoid) if (o.Crosses(a, b)) return true;
        return false;
    }
}
