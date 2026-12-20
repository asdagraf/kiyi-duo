using System;
using static AshesOfOrder.PixelCanvas;

namespace AshesOfOrder;

internal static class Scenery
{
    private static void Tractor(PixelCanvas c)
    {
        const int tire = 0x202526, rim = 0xdca441, green = 0x507638;
        void Wheel(int x, int ground, int r, bool near)
        {
            int y = ground - r;
            c.Oval(x, ground, r, 2, 0x182022, 115);
            c.Oval(x + 2, y - 1, r - 1, r, 0x393e3b);
            c.Oval(x, y, r - 1, r, tire);
            if (!near) return;
            for (int i = -r + 2; i < r; i += 3)
            {
                int top = (int)Math.Sqrt(r * r - i * i);
                c.Line(x + i, y - top, x + i + 2, y - top - 1, 0x50564e);
            }
            c.Oval(x, y, r / 2, r / 2 + 1, 0x754e28);
            c.Oval(x, y, r / 2, r / 2, rim);
            c.Oval(x, y, 1, 1, 0x98612b);
            c.Dot(x - 1, y - 1, 0xffdf81);
        }

        c.Oval(1, 0, 20, 6, 0x202728, 110);
        Wheel(2, -8, 8, false);
        Wheel(20, 1, 5, false);
        c.Block(9, 4, 25, 11, 4, 0x343c32, 0x414933);
        c.Block(10, 1, 16, 11, 7, green, 0x819749);
        c.Line(-4, -10, 9, -4, 0xd9b650);
        for (int i = 2; i < 10; i += 2) c.Box(10 + i, -5 - i / 2, 1, 5, 0x263830);
        c.Box(11, -6, 2, 2, 0xead694);
        c.Box(18, -10, 2, 2, 0xead694);
        c.Box(8, -21, 2, 12, tire);
        c.Box(8, -22, 3, 2, 0x485149);
        c.Block(-5, -7, 12, 12, 12, 0x385053, 0x63834c);
        for (int i = -11; i <= 11; i++)
        {
            int baseY = -7 - Math.Abs(i) / 2;
            if (i % 6 == 0) c.Box(-5 + i, baseY - 12, 1, 12, 0x273831);
            else c.Box(-5 + i, baseY - 11, 1, 3, i < 0 ? 0x799394 : 0x526d72);
        }
        c.Block(-5, -19, 14, 14, 2, green, 0x91a85f);
        c.Block(-4, -13, 15, 3, 2, green, 0x7a944b);
        Wheel(-12, -1, 8, true);
        Wheel(6, 8, 5, true);
    }

    public static PixelCanvas Draw(Prop kind, int v, bool flip)
    {
        var c = new PixelCanvas(116, 130, 58, 115, flip);
        var rng = new Random(v + 100 * (int)kind);
        const int ink = 0x293437, metal = 0x555e5c, wood = 0x624935, cream = 0xe1d4ad, red = 0xaf4730;
        bool tree = kind is Prop.Oak or Prop.Pine or Prop.Dead or Prop.Poplar or Prop.Sapling;
        if (kind is not (Prop.Fence or Prop.Rail or Prop.Wire or Prop.Flowers or Prop.Grass or Prop.Leaves or Prop.Pebbles or Prop.Mud or Prop.Weeds))
            c.Oval(tree ? 16 * c.Light : 4 * c.Light, -2, tree ? 32 : 12, tree ? 9 : 4, 0x132328, 77);
        void Post(int x, int h, int w = 2) { c.Box(x, -h, w, h, ink); c.Box(x, -h, 1, h, 0x989584); }
        switch (kind)
        {
            case Prop.Pine:
            case Prop.Oak:
            case Prop.Dead:
            case Prop.Shrub:
            case Prop.Sapling:
            case Prop.Poplar:
                Vegetation.Draw(c, rng, kind, v);
                break;
            case Prop.Stump:
                c.Oval(0, 0, 9, 4, wood); c.Box(-6, -9, 13, 9, wood);
                c.Oval(0, -9, 7, 4, 0xc18e52); c.Oval(0, -9, 4, 2, 0x9a663b);
                c.Box(-5, -7, 2, 7, 0x8c6342); break;
            case Prop.Mud:
            case Prop.Pebbles:
            case Prop.Leaves:
                for (int k = 0; k < 35; k++)
                {
                    int x = rng.Next(-19, 20), y = rng.Next(-7, 7);
                    if (kind == Prop.Mud) c.Oval(x, y, rng.Next(3, 9), 2, 0x624933, 74);
                    else c.Box(x, y, rng.Next(1, 4), 2, Tint(kind == Prop.Leaves ? 0x9b653c : 0x858277, rng.Next(-24, 22)));
                }
                break;
            case Prop.Flowers:
            case Prop.Weeds:
                for (int k = 0; k < 25; k++)
                {
                    int x = rng.Next(-17, 18), y = rng.Next(-4, 6), d = rng.Next(2, 9);
                    c.Line(x, y, x + 1, y - d, kind == Prop.Weeds ? 0xa59951 : 0x505f33);
                    if (k % 3 == 0) c.Box(x, y - d, 2, 2, kind == Prop.Weeds ? 0xd9b875 : v % 2 == 0 ? 0xefe6bb : 0xdb9544);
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
            case Prop.Medic:
            case Prop.ArmyTruck:
                bool rescue = kind == Prop.Medic;
                int livery = rescue ? 0xd2cfc2 : 0x606749;
                c.Block(10, 7, 34, 15, 11, livery, metal);
                c.Block(10, -3, 10, 15, 8, 0x3a5057, livery);
                c.Block(-1, 0, 23, 15, 18, livery, Tint(livery, 21));
                if (rescue)
                {
                    for (int k = 0; k < 34; k++) c.Box(10 - k, -k / 2, 1, 3, red);
                    c.Box(-14, -21, 4, 11, red); c.Box(-17, -18, 10, 4, red);
                    c.Block(11, -13, 4, 10, 2, red, 0xd54836);
                }
                else for (int k = 0; k < 23; k += 6) c.Box(-1 - k, -19 - k / 2, 2, 16, 0x414b37);
                for (int j = -18; j <= 7; j += 12)
                {
                    c.Oval(j, j / 2 + 1, 4, 5, ink); c.Oval(j, j / 2 + 1, 2, 2, metal);
                }
                break;
            case Prop.TippedTruck:
                c.Oval(4, 1, 32, 10, 0x212428, 140);
                c.Block(14, 9, 43, 16, 15, ink, 0x957259);
                c.Block(14, 8, 11, 15, 12, 0x9a4632, 0xb76446);
                for (int k = 0; k < 3; k++)
                {
                    int tx = k == 0 ? 9 : -16 - (k - 1) * 9;
                    c.Oval(tx, tx / 2 - 6, 5, 5, ink); c.Oval(tx, tx / 2 - 6, 3, 3, metal);
                }
                c.Line(-27, -19, 2, -4, 0xb88c62); break;
            case Prop.Crates:
            case Prop.Luggage:
                for (int k = 0; k < 4; k++)
                {
                    int x = rng.Next(-13, 10), y = rng.Next(-5, 7);
                    int color = k switch { 0 => 0xbb693f, 1 => 0x747e64, 2 => 0x836447, _ => 0x454f58 };
                    int d = kind == Prop.Crates ? 10 : 6;
                    c.Block(x, y, d, 5, d - 2, color, Tint(color, 28));
                    c.Box(x - 3, y - d, 1, d - 2, ink);
                }
                c.Box(9, 3, 4, 2, cream); c.Box(-8, 7, 3, 2, cream); break;
            case Prop.Tent:
                for (int i = -16; i <= 16; i++)
                    for (int j = 0; j < 23; j++)
                    {
                        int level = 16 - Math.Abs(i);
                        c.Box(i - j + 10, i / 2 - j / 2 - level, 1, 3, Tint(i < 0 ? 0x937340 : 0x555637, j % 11 == 0 ? 27 : 0));
                        if (j == 0) c.Box(i + 10, i / 2 - level + 2, 1, level, Math.Abs(i) < 7 ? ink : 0x787443);
                    }
                break;
            case Prop.Shed:
                c.Block(0, 4, 18, 16, 17, 0x866649, 0x465354);
                c.Block(0, -13, 20, 18, 3, 0x423c37, 0x576564);
                for (int j = 0; j < 9; j++) c.Box(-5 - j, -11 - j / 2, 1, 13, wood); break;
            case Prop.Picnic:
                c.Block(2, 2, 19, 4, 4, wood, 0xa78662); c.Block(6, 1, 20, 8, 8, wood, 0xb58b57);
                c.Block(12, -3, 19, 4, 4, wood, 0xa78662); break;
            case Prop.Tractor: Tractor(c); break;
            case Prop.Patrol:
            case Prop.Charred:
            case Prop.OpenCar:
            case Prop.Car:
            case Prop.Bus:
            case Prop.Jeep:
            case Prop.Truck:
                int paint = kind switch
                {
                    Prop.Patrol => 0xd2d0c2,
                    Prop.Charred => 0x433a36,
                    Prop.OpenCar => 0x926849,
                    Prop.Jeep => 0x687254,
                    Prop.Bus => 0xcb8d35,
                    _ => v switch { 0 => 0x993f30, 1 => 0x6a8290, 2 => 0xccc6b3, 3 => 0x445355, 4 => 0x896b45, _ => 0x6d4940 }
                };
                int len = kind == Prop.Bus ? 49 : kind == Prop.Truck ? 39 : kind is Prop.Car or Prop.OpenCar or Prop.Charred or Prop.Patrol ? 21 + v : 24;
                int f = len / 2 - 5;
                c.Oval(1, -2, len / 2 + 10, 8, 0x202728, 110);
                c.Block(f, len / 4, len, 13, 9, paint, Tint(paint, 20));
                c.Block(f - 3, len / 4 - 10, len - 10, 11, 6, 0x34454c, Tint(paint, 23));
                for (int k = 5; k < len - 6; k += 6) c.Box(f - k, len / 4 - k / 2 - 14, 1, 5, paint);
                if (kind == Prop.Truck) c.Block(f - 9, len / 4 - 14, len - 10, 13, 13, 0xb9b2a2, 0xd4d0b7);
                for (int k = 3; k < len; k += len - 7)
                {
                    const int r = 4;
                    c.Oval(f - k, len / 4 - k / 2, r, r, ink);
                    c.Oval(f - k, len / 4 - k / 2, r / 2, r / 2, metal);
                }
                if (kind == Prop.Patrol)
                {
                    c.Block(4, -12, 4, 8, 3, ink, red); c.Box(6, -18, 5, 2, 0x4a7299);
                    for (int j = 1; j < len; j++) c.Box(f - j, len / 4 - j / 2 - 8, 1, 3, ink);
                }
                if (kind == Prop.OpenCar)
                {
                    c.Block(0, -1, 3, 10, 11, paint, metal); c.Box(-2, -10, 3, 4, ink);
                }
                if (kind == Prop.Charred)
                {
                    for (int j = 0; j < 45; j++)
                    {
                        int cx = rng.Next(-12, 12);
                        c.Box(cx, cx / 2 - rng.Next(1, 17), 3, 2, j % 4 == 0 ? 0x77412a : 0x282526);
                    }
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
                c.Block(6, -15, 31, 20, 5, red, cream); c.Line(-24, -29, 6, -14, 0xf29b48); break;
            case Prop.Billboard:
                Post(-11, 31); Post(9, 31); c.Box(-22, -40, 44, 24, wood);
                c.Box(-21, -39, 42, 22, 0x447371); c.Oval(7, -29, 8, 8, 0xd09849); c.Box(-20, -24, 40, 6, 0x30473b); break;
        }
        return c;
    }
}
