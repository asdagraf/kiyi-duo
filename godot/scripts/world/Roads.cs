using System;
using System.Collections.Generic;
using Godot;
using static AshesOfOrder.PixelCanvas;

namespace AshesOfOrder;

internal enum RoadKind : byte { Track, Dirt, Country, Local, Street, Avenue, Highway }

// All distances are measured from tile centres in world space, including across chunks.
internal readonly record struct RoadLine(Vector2 Start, Vector2 Axis, float Length, float Radius, RoadKind Kind)
{
    internal static void Add(County w, Vector2I a, Vector2I b, int radius, RoadKind kind)
    {
        Vector2 delta = b - a;
        if (delta == Vector2.Zero) return;
        var road = new RoadLine(a, delta.Normalized(), delta.Length(), radius + .5f, kind);
        int pad = radius + 3;
        int x0 = Math.Max(0, Math.Min(a.X, b.X) - pad), x1 = Math.Min(w.Size - 1, Math.Max(a.X, b.X) + pad);
        int y0 = Math.Max(0, Math.Min(a.Y, b.Y) - pad), y1 = Math.Min(w.Size - 1, Math.Max(a.Y, b.Y) + pad);
        for (int y = y0 / Chunk.Side; y <= y1 / Chunk.Side; y++)
            for (int x = x0 / Chunk.Side; x <= x1 / Chunk.Side; x++)
            {
                var center = new Vector2(x + .5f, y + .5f) * Chunk.Side;
                if (road.Distance(center) <= Chunk.Side * .71f + pad) w.At(x * Chunk.Side, y * Chunk.Side).Roads.Add(road);
            }
        int steps = Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
        for (int k = 0; k <= steps; k++)
        {
            Vector2I p = a + (Vector2I)(delta * k / steps).Round();
            for (int y = p.Y - radius - 1; y <= p.Y + radius + 1; y++)
                for (int x = p.X - radius - 1; x <= p.X + radius + 1; x++)
                {
                    if (!w.Has(x, y) || road.Distance(new Vector2(x, y)) > road.Radius + .001f) continue;
                    int i = w.Index(x, y);
                    bool dirt = kind <= RoadKind.Dirt;
                    if (dirt && County.IsRoad(w.Tiles[i])) continue;
                    w.Tiles[i] = w.Tiles[i] is Land.Water or Land.Bridge ? Land.Bridge : dirt ? Land.Gravel : Land.Road;
                    w.Blocked[i] = false;
                }
        }
    }

    internal float Distance(Vector2 p)
    {
        var d = p - Start;
        return (d - Axis * Math.Clamp(d.Dot(Axis), 0, Length)).Length();
    }
}

// Evaluate once per ground texture, never per frame. One scratch list per view.
internal sealed class RoadPaint
{
    private readonly List<RoadLine> nearby = new();
    private bool urban, bridge, baseRoad;
    internal bool Select(County w, int x, int y)
    {
        nearby.Clear();
        int i = w.Index(x, y);
        urban = w.Zones[i] is District.Downtown or District.Medical or District.Suburb or District.Industry;
        bridge = w.Tiles[i] == Land.Bridge;
        baseRoad = County.IsRoad(w.Tiles[i]);
        bool surface = false;
        foreach (var road in w.At(x, y).Roads)
        {
            float d = road.Distance(new Vector2(x, y)) - road.Radius;
            if (d > 1.62f) continue;
            if (d <= (road.Axis.X == 0 || road.Axis.Y == 0 ? .499f : .71f)) surface = true;
            nearby.Add(road);
        }
        return surface;
    }

    // Axis-aligned streets repeat every two tiles. Caps and bends use the full sampler.
    internal long Pattern(int x, int y)
    {
        if (nearby.Count > 2 || !baseRoad) return 0;
        long key = 4 + (urban ? 2 : 0) + (bridge ? 1 : 0);
        foreach (var r in nearby)
        {
            bool horizontal = r.Axis.X == 1;
            if (!horizontal && r.Axis.Y != 1) return 0;
            int u = (int)(horizontal ? x - r.Start.X : y - r.Start.Y);
            if (u < 1 || u >= r.Length) return 0;
            int v = (int)(horizontal ? y - r.Start.Y : x - r.Start.X);
            key = (key << 12) | (uint)((int)r.Kind * 256 + (r.Radius > 2 ? 128 : 0) + (horizontal ? 64 : 0) + (u % 2) * 32 + v + 12);
        }
        return key;
    }
    internal const int Yellow = 0xd5a948, White = 0xd5d0b6;
    internal int Sample(float x, float y, int noise, int under)
    {
        float best = 100, next = 100, across = 0, along = 0;
        RoadLine primary = default, other = default;
        for (int i = 0; i < nearby.Count; i++)
        {
            var road = nearby[i];
            float dx = x - road.Start.X, dy = y - road.Start.Y;
            float u = dx * road.Axis.X + dy * road.Axis.Y;
            float v = dx * road.Axis.Y - dy * road.Axis.X;
            float extra = Math.Max(0, Math.Max(-u, u - road.Length));
            float edge = (extra == 0 ? Math.Abs(v) : MathF.Sqrt(v * v + extra * extra)) - road.Radius;
            if (edge < best || edge == best && road.Kind > primary.Kind)
            {
                next = best; other = primary;
                primary = road; best = edge; across = v; along = u;
            }
            else if (edge < next) { next = edge; other = road; }
        }
        bool pavement = urban && !bridge && primary.Kind >= RoadKind.Local;
        if (best > 0) return baseRoad ? Tint(urban ? 0x878960 : 0x948056, noise % 19 - 9) : under;
        float gap = Math.Abs(primary.Axis.Dot(other.Axis)) < .75f ? next : 100;
        bool atEnd = along < .15f || along > primary.Length - .15f;
        float side = Math.Abs(across);
        int rough = noise % 13 - 6;
        if (primary.Kind <= RoadKind.Dirt && !bridge)
        {
            bool woods = primary.Kind == RoadKind.Track;
            if (best > -.18f && noise % 7 < 3) return under;
            int soil = woods ? 0x867353 : 0xb79870;
            return Tint(soil, rough * 2 + (Math.Abs(side - .42f) < .11f ? -18 : side < .19f ? -6 : 0));
        }
        float curb = pavement ? .32f : .07f;
        if (best > -curb)
        {
            if (!pavement) return Tint(bridge ? 0x948d79 : 0x787267, rough);
            if (best < -curb + .055f) return 0xc4bda6;
            if (best < -curb + .12f) return 0x706d60;
            return Tint(0x9c9988, rough + ((int)(along * 16) % 8 == 0 ? -23 : 0));
        }
        bool major = primary.Kind >= RoadKind.Avenue || primary.Kind == RoadKind.Country;
        int asphalt = bridge ? 0x53585a : primary.Kind switch
        {
            RoadKind.Highway => 0x44494b,
            RoadKind.Avenue => 0x505457,
            RoadKind.Local => 0x66645c,
            RoadKind.Country => 0x5e5c53,
            _ => 0x575857
        };
        int wear = rough + (best < -curb - .08f ? 0 : -25);
        if (gap < .6f)
        {
            int weight = (int)(Math.Clamp(.6f - gap, 0f, 1f) * 16);
            int blend = primary.Kind switch { RoadKind.Local => -16, RoadKind.Highway => 13, RoadKind.Avenue => 3, RoadKind.Country => -7, _ => -2 };
            wear += blend * weight / 16;
        }
        if (noise % 17 == 0 && Math.Abs(side - .6f) < .09f) wear -= 10;
        if (noise == 55) wear -= 24;
        int surface = Tint(asphalt, wear);
        if (gap < .08f || atEnd && next > 0) return surface;
        if (pavement && primary.Kind >= RoadKind.Street && gap < .87f)
        {
            if (gap < .62f && side < primary.Radius - .47f && (int)(side * 16) % 5 < 3) return Tint(White, rough - 12);
            if (gap > .73f && gap < .82f && across > 0) return White;
            return surface;
        }
        if (gap < .4f) return surface;
        if (major && Math.Abs(best + curb + .14f) < .042f) return White;
        if (primary.Kind == RoadKind.Highway && Math.Abs(side - 1.18f) < .045f && along % 2 < 1.08f) return White;
        if (major && Math.Abs(side - .094f) < .04f) return Yellow;
        if (primary.Kind == RoadKind.Street && side < .063f && along % 2f < .94f) return Yellow;
        if (primary.Kind == RoadKind.Local && side < .046f && along % 2 < .78f) return 0xc4b48c;
        if (noise % 11 == 0 && best > -.55f) return Tint(asphalt, rough - 13);
        return surface;
    }
}
