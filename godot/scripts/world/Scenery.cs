using System;
using static AshesOfOrder.PixelCanvas;

namespace AshesOfOrder;

internal static class Scenery
{
    public static PixelCanvas Draw(Prop kind, int v, bool flip)
    {
        var c = new PixelCanvas(116, 130, 58, 115, flip);
        var rng = new Random(v + 100 * (int)kind);
        const int ink = 0x293437, metal = 0x555e5c, wood = 0x624935, cream = 0xe1d4ad, red = 0xaf4730;
        bool tree = kind is Prop.Oak or Prop.Pine or Prop.Dead;
        if (kind != Prop.Fence && kind != Prop.Rail && kind != Prop.Wire)
            c.Oval(tree ? 16 * c.Light : 4 * c.Light, -2, tree ? 32 : 12, tree ? 9 : 4, 0x132328, 77);
        void Post(int x, int h, int w = 2) { c.Box(x, -h, w, h, ink); c.Box(x, -h, 1, h, 0x989584); }
        switch (kind)
        {
            case Prop.Pine:
            case Prop.Oak:
            case Prop.Dead:
            case Prop.Shrub:
                int height = tree ? 63 + v * 7 : 16;
                if (tree)
                {
                    c.Box(-3, -height + 6, 7, height - 5, 0x3f3629);
                    c.Box(-2, -height + 7, 2, height - 8, 0x896346);
                    for (int i = 0; i < 15; i++)
                    {
                        int x = rng.Next(10, 24) * (i % 2 == 0 ? 1 : -1), y = -rng.Next(14, height - 16);
                        c.Line(0, y, x, y - 14, wood);
                        c.Line(0, y + 1, x, y - 14, wood);
                        c.Line(x / 2, y - 7, x / 2 + 1, y - 21, wood);
                    }
                }
                if (kind == Prop.Dead) break;
                if (kind == Prop.Pine)
                {
                    int hue = v % 2 == 0 ? 0x395a47 : 0x3e5750;
                    for (int j = 0; j < 7; j++)
                    {
                        int r = 24 - j * 3 + v / 2, y = -height * (j + 2) / 9;
                        for (int x = -r; x <= r; x++)
                        {
                            int depth = (r - Math.Abs(x)) * 4 / 5 + 9, end = y + rng.Next(6) - Math.Abs(x) / 5;
                            for (int k = 0; k < depth; k++)
                            {
                                int shade = k * 42 / depth - 24 - x * c.Light * 15 / r + rng.Next(-10, 9);
                                if (k > depth - 4 && x * c.Light < 1) shade += 20;
                                c.Dot(x, end - k, Tint(hue, shade));
                            }
                        }
                    }
                }
                else
                {
                    int hue = v switch { 0 => 0x876732, 1 => 0x7d813b, 2 => 0x596932, _ => 0x4e683e };
                    for (int j = 0; j < 35; j++)
                    {
                        int a = tree ? 24 : 12, x = rng.Next(-a, a), y = tree ? -height + 18 + rng.Next(-12, 25) : -rng.Next(1, 9);
                        y += Math.Abs(x) / 3 - j * (tree ? 1 : 0) / 2;
                        int r = tree ? rng.Next(8, 16) : rng.Next(3, 6);
                        int shade = j * 2 - 48 - x * c.Light / 2;
                        c.Oval(x, y, r, r * 3 / 4, Tint(hue, shade));
                        for (int k = 0; k < 32; k++)
                        {
                            int dx = rng.Next(-r, r), dy = rng.Next(-r, 2) + Math.Abs(dx) / 2;
                            c.Box(x + dx, y + dy, 2, 2, Tint(hue, shade + rng.Next(1, 32)));
                        }
                    }
                }
                break;
            case Prop.Log:
                c.Block(12, 2, 27, 5, 6, wood, 0x8f6744); c.Oval(14, -2, 3, 4, 0xb2905c); break;
            case Prop.Grass:
            case Prop.Reed:
                for (int i = 0; i < 24; i++)
                {
                    int x = rng.Next(-14, 15), y = rng.Next(-5, 5);
                    c.Line(x, y, x + rng.Next(-3, 4), y - rng.Next(2, kind == Prop.Reed ? 17 : 7), i % 3 == 0 ? 0xb8ad64 : 0x54602c);
                }
                break;
            case Prop.Rock:
                c.Oval(0, -3, 11, 6, 0x585c50); c.Oval(-2, -6, 8, 4, 0x8d8b79); c.Line(-9, -7, -2, -10, 0xb2b09c); break;
            case Prop.Lamp:
            case Prop.Pole:
            case Prop.Signal:
            case Prop.Stop:
                int h = kind == Prop.Stop ? 23 : kind == Prop.Pole ? 66 : 46;
                Post(0, h, 3);
                if (kind == Prop.Stop) { c.Oval(1, -h, 6, 6, cream); c.Oval(1, -h, 5, 5, red); c.Box(-2, -h - 1, 7, 2, cream); }
                if (kind == Prop.Lamp) { c.Line(1, -h, 12, -h - 6, metal); c.Oval(14, -h - 5, 5, 2, ink); c.Box(11, -h - 4, 6, 1, cream); }
                if (kind == Prop.Pole) { c.Box(-12, -h + 3, 26, 3, wood); for (int k = -10; k < 13; k += 7) c.Box(k, -h, 3, 4, metal); }
                if (kind == Prop.Signal)
                {
                    c.Box(-4, -h, 10, 21, 0xd09b43); c.Box(-3, -h + 1, 8, 19, ink);
                    for (int k = 0; k < 3; k++) c.Oval(0, -h + 4 + k * 6, 2, 2, k == 0 ? red : k == 1 ? 0xb38339 : 0x447966);
                }
                break;
            case Prop.Mail: Post(0, 12); c.Block(2, -10, 7, 4, 5, 0x465867, 0x809290); c.Box(1, -19, 3, 5, red); break;
            case Prop.Fence:
            case Prop.Wire:
            case Prop.Rail:
            case Prop.Barricade:
                int high = kind == Prop.Wire ? 22 : 12;
                for (int x = -12; x <= 12; x++)
                {
                    int y = x >> 1;
                    if (kind == Prop.Wire) for (int j = 1; j < high; j++) if ((j + x) % 6 == 0 || (j - x) % 6 == 0) c.Dot(x, y - j, metal);
                    if (x % 12 == 0 || kind == Prop.Fence && x % 4 == 0 && !(v == 0 && x > 0))
                        c.Box(x, y - high, 2, high, kind == Prop.Fence ? 0xb99b72 : ink);
                    c.Box(x, y - high + 2, 1, 3, kind == Prop.Barricade ? (x / 4 % 2 == 0 ? cream : red) : kind == Prop.Fence ? 0x846848 : metal);
                    c.Dot(x, y - high + 1, 0xbdb7a0);
                    c.Dot(x, y - 4, ink);
                }
                break;
            case Prop.Car:
            case Prop.Bus:
            case Prop.Jeep:
            case Prop.Truck:
            case Prop.Tractor:
                int paint = kind switch
                {
                    Prop.Jeep => 0x687254,
                    Prop.Bus => 0xcb8d35,
                    Prop.Tractor => 0x5b8447,
                    _ => v switch { 0 => 0x993f30, 1 => 0x6a8290, 2 => 0xccc6b3, 3 => 0x445355, 4 => 0x896b45, _ => 0x6d4940 }
                };
                int len = kind == Prop.Bus ? 49 : kind == Prop.Truck ? 39 : kind == Prop.Car ? 21 + v : 24;
                int f = len / 2 - 5;
                c.Oval(1, -2, len / 2 + 10, 8, 0x202728, 110);
                c.Block(f, len / 4, len, 13, 9, paint, Tint(paint, 20));
                c.Block(f - 3, len / 4 - 10, len - 10, 11, 6, 0x34454c, Tint(paint, 23));
                for (int k = 5; k < len - 6; k += 6) c.Box(f - k, len / 4 - k / 2 - 14, 1, 5, paint);
                if (kind == Prop.Truck) c.Block(f - 9, len / 4 - 14, len - 10, 13, 13, 0xb9b2a2, 0xd4d0b7);
                for (int k = 3; k < len; k += len - 7)
                {
                    int r = kind == Prop.Tractor && k > 4 ? 7 : 4;
                    c.Oval(f - k, len / 4 - k / 2, r, r, ink);
                    c.Oval(f - k, len / 4 - k / 2, r / 2, r / 2, kind == Prop.Tractor ? 0xdda039 : metal);
                }
                c.Box(f + 2, len / 4 - 8, 3, 2, cream); c.Box(f + 9, len / 4 - 11, 3, 2, cream);
                break;
            case Prop.Container:
                c.Block(5, 5, 29, 14, 18, 0x984e32, 0xbb6f46);
                for (int k = 1; k < 29; k += 3) c.Box(5 - k, -10 - k / 2, 1, 14, 0x753827); break;
            case Prop.Bin: c.Block(2, 1, 13, 10, 12, 0x4f7162, ink); break;
            case Prop.Bench: c.Block(3, 0, 19, 5, 4, wood, 0xb38054); c.Block(8, -7, 19, 2, 5, wood, 0x986343); break;
            case Prop.Hydrant: c.Box(-3, -11, 6, 11, red); c.Box(-5, -7, 10, 3, red); c.Box(-2, -11, 3, 1, cream); break;
            case Prop.Pump:
                Post(1, 21); c.Block(-5, 0, 6, 5, 12, red, cream); c.Block(9, 2, 6, 5, 12, red, cream);
                c.Block(6, -15, 28, 17, 4, red, cream); break;
            case Prop.Billboard:
                Post(-11, 31); Post(9, 31); c.Box(-22, -40, 44, 24, wood);
                c.Box(-21, -39, 42, 22, 0x447371); c.Oval(7, -29, 8, 8, 0xd09849); c.Box(-20, -24, 40, 6, 0x30473b); break;
        }
        return c;
    }
}
