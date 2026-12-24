using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static AshesOfOrder.IsoMath;
using static AshesOfOrder.PixelCanvas;

namespace AshesOfOrder;

internal sealed class CountyView(County w) : IDisposable
{
    private const int Side = Chunk.Side, Width = Side * 32;
    private const float Scale = 2 * T / 48;
    private readonly Dictionary<long, uint[]> streetTiles = new();
    private readonly RoadPaint roads = new();
    private readonly Dictionary<(Land, Stripe, int), uint[]> tiles = new();
    private readonly byte[] groundBuffer = new byte[Width * Width * 2];
    private readonly Dictionary<int, ImageTexture> terrain = new();
    private readonly Queue<int> age = new();
    private readonly Dictionary<(int, int, bool), Stamp> sprites = new();
    private readonly List<(Stamp Sprite, Rect2 Bounds, bool Fade)> visible = new();
    private readonly List<Building> inFrame = new();
    private readonly Dictionary<Vector2I, float> wallDepths = FrontCells(w.Buildings);

    private static float FacadeDepth(Rect2I lot) => lot.End.X + lot.End.Y - .5f;
    private static float InFront(Rect2I lot) => FacadeDepth(lot) + .05f;

    // Cache only cells in front of a facade but shallower than its nearest corner.
    // World coordinates keep the ordering independent of chunk traversal and culling.
    internal static Dictionary<Vector2I, float> FrontCells(List<Building> buildings)
    {
        var depths = new Dictionary<Vector2I, float>();
        foreach (var building in buildings)
        {
            var lot = building.Lot;
            float front = InFront(lot);
            void Wall(Vector2I along, Vector2I outward, int length)
            {
                for (int row = 0; row * 2 + 2 <= length; row++)
                    for (int back = row + 2; back + row <= length; back++)
                    {
                        var cell = lot.End - along * back + outward * row;
                        depths[cell] = Mathf.Max(front, depths.GetValueOrDefault(cell));
                    }
            }
            Wall(Vector2I.Right, Vector2I.Down, lot.Size.X);
            Wall(Vector2I.Down, Vector2I.Right, lot.Size.Y);
        }
        return depths;
    }
    private readonly Vector2[] shadow = new Vector2[4];
    public string? Inspect(Vector2 mouse)
    {
        Building? hit = null;
        float depth = -1;
        foreach (var b in inFrame)
        {
            var front = (Vector2)b.Lot.End * T;
            var local = mouse - Iso(front);
            float x = local.X / T, y = (local.Y + 12) / T;
            float h = b.Plan.Floors * b.Plan.FloorHeight * Scale / T;
            if (b.Plan.Roof is Roof.Tower or Roof.Round) h = 2.6f;
            if (x < -b.Lot.Size.X || x > b.Lot.Size.Y || y > -Mathf.Abs(x) / 2 ||
                y < -h - Mathf.Min(b.Lot.Size.X + x / 2, b.Lot.Size.Y - x / 2)) continue;
            if (Depth(front) > depth) { hit = b; depth = Depth(front); }
        }
        return hit?.Plan.Name;
    }
    private readonly record struct Stamp(ImageTexture Texture, Vector2 Anchor, Vector2 Size);
    internal int BakedChunks { get; private set; }
    public int ChunkCount { get; private set; }
    public ImageTexture Map { get; } = Overview(w);

    public void Dispose()
    {
        Map.Dispose();
        foreach (var s in sprites.Values) s.Texture.Dispose();
        foreach (var t in terrain.Values) t.Dispose();
    }

    private static uint Rgba(int rgb) => 0xff000000u | (uint)((rgb & 255) << 16 | (rgb & 65280) | rgb >> 16);
    private static ImageTexture Texture(byte[] data, int width, int height)
    {
        using var image = Image.CreateFromData(width, height, false, Image.Format.Rgba8, data);
        return ImageTexture.CreateFromImage(image);
    }
    private static ImageTexture Overview(County w)
    {
        var data = new byte[w.Tiles.Length * 4];
        var pix = MemoryMarshal.Cast<byte, uint>(data.AsSpan());
        for (int i = 0; i < w.Tiles.Length; i++)
            pix[i] = Rgba(w.Tiles[i] switch
            {
                Land.Woods => 0x385645,
                Land.Crops => 0x88864f,
                Land.Wheat => 0xad985c,
                Land.Water => 0x437287,
                Land.Gravel => 0xb89978,
                Land.Road or Land.Bridge => 0xd5c9a3,
                Land.Pavement or Land.Parking => 0x626362,
                Land.Runway => 0x343938,
                Land.Lawn => 0x809169,
                _ => 0x77834e
            });
        foreach (var b in w.Buildings)
            for (int x = b.Lot.Position.X; x < b.Lot.End.X; x++)
                for (int y = b.Lot.Position.Y; y < b.Lot.End.Y; y++) pix[w.Index(x, y)] = Rgba(0x553f37);
        return Texture(data, w.Size, w.Size);
    }

    // 32x16 rhombus, packed scanlines. Top/bottom halves meet on half-pixel centres.
    private uint[] Tile(Land tile, Stripe mark, int v)
    {
        if (tiles.TryGetValue((tile, mark, v), out var result)) return result;
        int color = tile switch
        {
            Land.Woods => 0x617043,
            Land.Lawn => 0x858b56,
            Land.Crops => 0x878442,
            Land.Wheat => 0xba9959,
            Land.Pavement => 0xa69f8c,
            Land.Parking => 0x74746b,
            Land.Road => 0x585954,
            Land.Bridge => 0x696865,
            Land.Gravel => 0xaa8c63,
            Land.Water => 0x47777b,
            Land.Bank => 0x978457,
            Land.Runway => 0x41474a,
            _ => 0x969154
        };
        result = new uint[256];
        int index = 0;
        var rng = new Random(v * 73 + 13);
        for (int y = 0; y < 16; y++)
        {
            int r = 2 * Math.Min(y, 15 - y) + 1;
            for (int x = -r; x < r; x++)
            {
                int a = (2 * y + x + 1) / 2, b = (2 * y - x) / 2;
                int value = Tint(color, rng.Next(-9, 10) + v % 6 - 3);
                if (tile is Land.Woods or Land.Meadow or Land.Lawn or Land.Bank)
                {
                    int patch = (a - (v % 5) * 3) * (a - (v % 5) * 3) + (b - (v / 4) * 4) * (b - (v / 4) * 4);
                    if (patch < 55 + rng.Next(22)) value = Tint(value, (v % 2 == 0 ? 1 : -1) * (75 - patch) / 6);
                    if (v == 2 && patch < 29 + rng.Next(13)) value = Tint(0x978052, rng.Next(-11, 10));
                    if (rng.Next(39) == 0) value = Tint(value, -18);
                }
                switch (tile)
                {
                    case Land.Water:
                        int wave = v % 3 == 0 ? 18 : v % 3 == 1 ? -7 : 9;
                        bool crest = y == 4 + v % 9 && Math.Abs(x - (v - 8) / 2) < 2 + v % 5;
                        value = Tint(color, rng.Next(-5, 5) + (crest ? wave : 0));
                        break;
                    case Land.Crops:
                    case Land.Wheat:
                        value = Tint(value, (b % 4) switch { 0 => -36, 1 => -8, 2 => 17, _ => 6 }); break;
                    case Land.Pavement:
                        if (a % 8 == 0 || b % 8 == 0) value = Tint(value, -21);
                        else if (a % 8 == 1 || b % 8 == 1) value = Tint(value, 10);
                        break;
                    case Land.Parking:
                        if (a == 0 && b < 13) value = 0xc3bda0; break;
                    case Land.Gravel:
                        if (b % 9 < 3) value = Tint(value, -9); break;
                    case Land.Road:
                    case Land.Bridge:
                    case Land.Runway:
                        if (v == 1 && Math.Abs(a - b / 2 - 3 - Math.Sin(b * 1.3)) < .7) value = 0x373936;
                        if (mark == Stripe.Runway && (a == 6 || a == 9)) value = 0xddd7bc;
                        break;
                    default:
                        if (rng.Next(35) == 0) value = Tint(value, 23); break;
                }
                result[index++] = Rgba(value);
            }
        }
        tiles[(tile, mark, v)] = result;
        return result;
    }
    private ImageTexture Ground(int id, int x0, int y0)
    {
        if (terrain.TryGetValue(id, out var texture)) return texture;
        var data = groundBuffer;
        Array.Clear(data);
        var pixels = MemoryMarshal.Cast<byte, uint>(data.AsSpan());
        for (int y = 0; y < Side; y++)
            for (int x = 0; x < Side; x++)
            {
                int i = w.Index(x0 + x, y0 + y);
                var land = w.Tiles[i];
                int variety = (int)(CountyGenerator.Hash(x + x0, y + y0, w.Seed) % 16);
                var t = Tile(land, w.Marks[i], variety);
                int edge = 0;
                if (land is Land.Water or Land.Woods or Land.Wheat or Land.Crops)
                {
                    bool Border(int j) => w.Tiles[j] != land && !County.IsRoad(w.Tiles[j]);
                    if (x + x0 > 0 && Border(i - 1)) edge |= 1;
                    if (x + x0 < w.Size - 1 && Border(i + 1)) edge |= 2;
                    if (y + y0 > 0 && Border(i - w.Size)) edge |= 4;
                    if (y + y0 < w.Size - 1 && Border(i + w.Size)) edge |= 8;
                }
                bool paint = roads.Select(w, x + x0, y + y0);
                long pattern = paint ? roads.Pattern(x + x0, y + y0) : 0;
                uint[]? save = null;
                if (pattern != 0)
                {
                    if (streetTiles.TryGetValue(pattern, out var street)) { t = street; paint = false; }
                    else
                    {
                        // Fix noise per geometry so the first visiting camera cannot change a tile.
                        t = Tile(land, Stripe.None, (int)((pattern * 31 ^ pattern >> 7) & 15));
                        if (streetTiles.Count < 1024) streetTiles[pattern] = save = new uint[256];
                    }
                }
                int j = 0;
                for (int k = 0; k < 16; k++)
                {
                    int r = 2 * Math.Min(k, 15 - k) + 1;
                    int dst = Width / 2 + (x - y) * 16 - r + ((x + y) * 8 + k) * Width;
                    t.AsSpan(j, 2 * r).CopyTo(pixels.Slice(dst, 2 * r));
                    if (edge != 0)
                        for (int u = -r; u < r; u++)
                        {
                            int a = (2 * k + u + 1) / 2, b = (2 * k - u) / 2;
                            int d = Math.Min(Math.Min((edge & 1) != 0 ? a : 16, (edge & 2) != 0 ? 15 - a : 16),
                                Math.Min((edge & 4) != 0 ? b : 16, (edge & 8) != 0 ? 15 - b : 16));
                            int jitter = (int)(pixels[dst + u + r] & 15);
                            if (d > jitter / 4 + 2) continue;
                            int shade = land switch
                            {
                                Land.Water => d < 1 ? 0x95aa92 : d <= 2 ? 0x6f9490 : 0x59847c,
                                Land.Woods => d < 2 ? 0x80814a : 0x707841,
                                _ => d < 2 ? 0x8b7b46 : 0x998244
                            };
                            pixels[dst + u + r] = Rgba(Tint(shade, jitter - 8));
                        }
                    if (w.Paths[i] != 0)
                        for (int u = -r; u < r; u++)
                        {
                            int ink = LotAccess.Paving(w.Paths[i], (2 * k + u + 1) / 2, (2 * k - u) / 2);
                            if (ink >= 0) pixels[dst + u + r] = Rgba(ink);
                        }
                    if (paint)
                        for (int u = -r; u < r; u++)
                        {
                            float ax = x + x0 + (2 * k + u - 14.5f) / 32f, ay = y + y0 + (2 * k - u - 15.5f) / 32f;
                            int idx = dst + u + r;
                            int noise = (int)(pixels[idx] & 255);
                            int ink = roads.Sample(ax, ay, noise, -1);
                            if (ink >= 0) pixels[idx] = Rgba(ink);
                        }
                    if (save != null) pixels.Slice(dst, 2 * r).CopyTo(save.AsSpan(j));
                    j += 2 * r;
                }
            }
        if (age.Count >= 64)
        {
            int old = age.Dequeue();
            terrain[old].Dispose();
            terrain.Remove(old);
        }
        texture = Texture(data, Width, Width / 2);
        terrain[id] = texture;
        BakedChunks++;
        age.Enqueue(id);
        return texture;
    }
    private Stamp Sprite(int kind, int v, bool mirror)
    {
        if (sprites.TryGetValue((kind, v, mirror), out var s)) return s;
        var art = kind < 100 ? Scenery.Draw((Prop)kind, v, mirror) : Buildings.Draw((House)(kind - 100), v, mirror);
        var tex = art.Texture();
        var stamp = new Stamp(tex, art.Offset * Scale, tex.GetSize() * Scale);
        sprites[(kind, v, mirror)] = stamp;
        return stamp;
    }
    internal static bool Covers(Vector2 delta, Building? building)
    {
        if (delta.Y > 0) return false;
        if (building is not Building b) return Mathf.Abs(delta.X) < 72 && delta.Y > -240;
        float height = b.Plan.Roof is Roof.Tower or Roof.Round ? 230 :
            b.Plan.Floors * b.Plan.FloorHeight * Scale + 75;
        float distance = -delta.Y - Mathf.Abs(delta.X) / 2;
        return delta.X >= -b.Lot.Size.X * T && delta.X <= b.Lot.Size.Y * T &&
            distance >= 0 && distance < height + Mathf.Min(b.Lot.Size.X, b.Lot.Size.Y) * T / 2;
    }

    /// <summary>
    /// Yapı ya da ağaç, dışarıdaki bir askeri veya bir aracı (ambulans, Jeep) örtüyor mu; örtüyorsa saydam çizilir.
    /// Mürettebat asker listesinde olmadığı için aracın kendisi denetlenir.
    /// </summary>
    internal static bool Hides(Battle game, Vector2 point, float depth, Building? building)
    {
        bool Behind(Vector2 pos) => depth > Depth(pos) && Covers(Iso(pos) - point, building);
        foreach (var v in game.Vehicles) if (Behind(v.Position)) return true;
        foreach (var s in game.Soldiers) if (Behind(s.Position)) return true;
        return false;
    }
    internal static bool Hides(Battle game, Building b) => Hides(game, Anchor(b), FacadeDepth(b.Lot), b);
    private static Vector2 Anchor(Building b) => Iso((Vector2)b.Lot.End * T) - new Vector2(0, 12);

    public void Prepare(CanvasItem canvas, Battle game, Rect2 view, List<(float, int, int)> order)
    {
        visible.Clear();
        inFrame.Clear();
        ChunkCount = 0;
        var center = CanvasToWorld(view.GetCenter()) / T;
        float extent = (view.Size.X * .25f + view.Size.Y * .5f) / T + 15;
        var near = view.Grow(500);
        void Place(Stamp sprite, Vector2 point, float depth, bool solid, Building? building = null)
        {
            var rect = new Rect2(point - sprite.Anchor, sprite.Size);
            if (!rect.Intersects(view)) return;
            bool fade = solid && Hides(game, point, depth, building);
            order.Add((depth, 5, visible.Count));
            visible.Add((sprite, rect, fade));
        }
        for (int cy = Math.Max(0, (int)(center.Y - extent) / Side); cy < w.Columns && cy * Side <= center.Y + extent; cy++)
            for (int cx = Math.Max(0, (int)(center.X - extent) / Side); cx < w.Columns && cx * Side <= center.X + extent; cx++)
            {
                int x = cx * Side, y = cy * Side, id = cy * w.Columns + cx;
                var origin = Iso(x * T, y * T);
                float radius = Side * T;
                var bounds = new Rect2(origin - new Vector2(radius, 0), new Vector2(radius * 2, radius));
                if (!bounds.Intersects(near)) continue;
                Vector2 d = (bounds.GetCenter() - view.GetCenter()).Abs() - view.Size * .5f;
                float separation = Math.Max(0, d.X) + 2 * Math.Max(0, d.Y) - radius;
                if (separation > 1200) continue;
                if (separation <= 2)
                {
                    canvas.DrawTextureRect(Ground(id, x, y), bounds, false);
                    ChunkCount++;
                }
                var chunk = w.Chunks[id];
                foreach (int index in chunk.Buildings)
                {
                    var b = w.Buildings[index];
                    var front = (Vector2)b.Lot.End * T;
                    if (!near.HasPoint(Iso(front))) continue;
                    inFrame.Add(b);
                    Place(Sprite(100 + (int)b.Type, b.Variant, b.Mirror), Anchor(b), FacadeDepth(b.Lot), true, b);
                }
                foreach (var p in chunk.Props)
                {
                    var pos = CellCenter(p.Cell);
                    var screen = Iso(pos);
                    if (screen.X < view.Position.X - 130 || screen.X > view.End.X + 130 || screen.Y < view.Position.Y - 32 || screen.Y > view.End.Y + 245) continue;
                    Place(Sprite((int)p.Kind, p.Variant, p.Mirror), screen, wallDepths.GetValueOrDefault(p.Cell, Depth(pos)), p.Kind is Prop.Pine or Prop.Oak or Prop.Poplar or Prop.Sapling);
                }
            }
        foreach (var b in inFrame)
        {
            var front = Iso((Vector2)b.Lot.End * T) - new Vector2(0, 12);
            var end = front + Iso(0, -b.Lot.Size.Y * T) + new Vector2(-12, 0);
            float length = b.Plan.Floors * b.Plan.FloorHeight * 1.5f + 20;
            var delta = new Vector2(length, -length * .12f);
            shadow[0] = front;
            shadow[1] = end;
            shadow[2] = end + delta;
            shadow[3] = front + delta;
            Main.FillPolygon(canvas, shadow, new Color(.07f, .10f, .13f, .28f));
        }
    }
    // Along a long wall the local front edge is farther back than the nearest corner.
    public float UnitDepth(Vector2 position)
    {
        float depth = Depth(position);
        var pos = position / T;
        foreach (var b in inFrame)
        {
            var offset = pos - (Vector2)b.Lot.End;
            float sx = offset.X - offset.Y;
            if (sx < -b.Lot.Size.X || sx > b.Lot.Size.Y || (offset.X < 0 && offset.Y < 0)) continue;
            depth = Mathf.Max(depth, InFront(b.Lot));
        }
        return depth;
    }

    public void Draw(CanvasItem canvas, int index)
    {
        var s = visible[index];
        canvas.DrawTextureRect(s.Sprite.Texture, s.Bounds, false, s.Fade ? new Color(1, 1, 1, .44f) : Colors.White);
    }
}
