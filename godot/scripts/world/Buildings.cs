using System;
using static AshesOfOrder.PixelCanvas;

namespace AshesOfOrder;

internal static class Buildings
{
    private const int Trim = 0xe6dcc3, Ink = 0x30383b, Rust = 0xa34734;
    public static PixelCanvas Draw(House type, int variant, bool mirror)
    {
        var plan = Catalogue.Plans[type];
        int a = plan.Width * 24 - 6, b = plan.Depth * 24 - 6, h = plan.Floors * plan.FloorHeight;
        int side = Math.Max(a, b) + 62;
        int up = (a + b) / 2 + h + 104;
        var c = new PixelCanvas(side * 2, up + 15, side, up, mirror);
        int color = Tint(plan.Color, (variant - 2) * 5), roof = Tint(plan.Cap, variant * 4);
        bool home = type is House.Cottage or House.Villa or House.Colonial or House.Farmhouse or House.Cabin;
        bool wing = type == House.Villa || home && variant == 2;
        if (home)
        {
            roof = variant switch { 1 => 0x586464, 2 => 0x76574d, 3 => 0x565359, _ => roof };
            color = variant switch { 1 => 0xb4b8a1, 2 => color, 3 => 0xd1bd9d, _ => color };
            if (wing) { c.ShiftX = 20; c.ShiftY = -10; b -= 20; }
        }
        int dx = c.Light * 8;
        for (int i = -a; i < b; i++)
        {
            int ground = -(Math.Abs(i) / 2);
            for (int j = 0; j < 40; j++) c.Dot(i + dx * j / 40, ground - j / 3, 0x162029, 87);
        }
        if (plan.Roof is Roof.Tower or Roof.Round)
        {
            Tower(c, type, plan, color, roof);
            return c;
        }
        void Wall(int sign, int length, int bays)
        {
            int paint = Tint(color, sign * c.Light > 0 ? -36 : 5);
            for (int d = 0; d < length; d++)
            {
                int x = d * sign, y = -(d >> 1);
                for (int j = 0; j < h; j++)
                {
                    int tone = plan.Wall switch
                    {
                        Facade.Brick => j % 3 == 0 || (d + j / 3 % 2 * 4) % 8 == 0 ? -13 : 0,
                        Facade.Siding or Facade.Timber => j % 3 == 0 ? -16 : 2,
                        Facade.Metal => d % 4 == 0 ? -15 : d % 4 == 1 ? 10 : 0,
                        _ => d % 24 == 0 || j % plan.FloorHeight == 0 ? -20 : 0
                    };
                    if (j < 3) tone = -43;
                    if (j >= h - 3) tone = -40;
                    if (type == House.Burnt) tone -= c.Rng.Next(36);
                    if (d < 2 || d > length - 3) tone = 18;
                    c.Dot(x, y - j, Tint(paint, tone + c.Rng.Next(-5, 6)));
                }
            }
            // Put openings on the sloping elevation, including their lintels and sill.
            void Panel(int d, int bottom, int width, int height, int rgb)
            {
                for (int k = d; k < d + width; k++) c.Box(sign * k, -(k >> 1) - bottom - height, 1, height, rgb);
            }
            for (int f = 0; f < plan.Floors; f++)
                for (int j = 0; j < bays; j++)
                {
                    int pitch = length / bays;
                    int mid = length - (pitch * j + pitch / 2);
                    bool door = f == 0 && sign == -1 && j == plan.Entry;
                    bool bay = sign == -1 && f == 0 && type is House.Fire or House.Depot or House.Garage or House.Hangar or House.Carport or House.Barn or House.Mill;
                    if (type == House.Barn && sign == -1) { door = bay = j == 1; }
                    bool glass = type is House.Mall or House.Laboratory or House.Office or House.Diner or House.Terminal or House.Greenhouse or House.Market;
                    int ww = bay ? pitch - 4 : door ? 10 : glass ? pitch - 3 : Math.Min(12, pitch - 7);
                    int start = mid - ww / 2, bottom = f * plan.FloorHeight + (door || bay ? 0 : 4);
                    int wh = bay ? plan.FloorHeight - 6 : door ? 13 : Math.Min(10, plan.FloorHeight - 7);
                    Panel(start - 2, bottom - 1, ww + 4, wh + 3, Tint(paint, -42));
                    Panel(start - 1, bottom, ww + 2, wh + 2, Trim);
                    Panel(start, bottom, ww, wh + 1, Ink);
                    if (bay)
                    {
                        for (int k = 1; k < wh; k += 2) Panel(start + 1, k, ww - 2, 1, type == House.Fire ? Rust : 0x7d7970);
                        if (type == House.Barn)
                        {
                            for (int k = 0; k < ww; k++)
                            {
                                Panel(start + k, k * wh / ww, 1, 2, Trim);
                                Panel(start + k, wh - k * wh / ww, 1, 2, Trim);
                            }
                        }
                        else Panel(start + 2, wh - 5, ww - 4, 3, 0x29383f);
                        continue;
                    }
                    bool broken = variant == 3 && f == 0 && !door && j % 2 == 1 && type is (House.Market or House.Pharmacy or House.Diner) || type == House.Burnt || type == House.Ruin && (f + j) % 2 == 0;
                    if (!broken)
                    {
                        int tint = c.Rng.Next(12) == 0 ? 0xd9a666 : sign * c.Light > 0 ? 0x415460 : 0x607d87;
                        Panel(start + 1, bottom + 1, ww - 2, wh - 2, door ? 0x754b38 : tint);
                        Panel(start + 1, bottom + wh - 4, ww - 2, 2, 0x374952);
                        Panel(start + 1, bottom + wh - 2, ww - 2, 1, 0x9cafab);
                        Panel(mid, bottom + 1, 1, wh, Ink);
                        if (door) Panel(start + 2, 5, 1, 2, 0xedd19b);
                    }
                    else if (type != House.Burnt)
                    {
                        Panel(start - 2, bottom + 4, ww + 4, 2, 0x977450);
                        for (int k = 0; k < ww + 2; k++) Panel(start - 1 + k, bottom + k * 7 / ww, 1, 2, 0xb19063);
                    }
                    if (type == House.Apartments && f > 0)
                    {
                        Panel(start - 2, bottom - 4, ww + 5, 2, Ink);
                        Panel(start - 2, bottom + 1, ww + 5, 1, Ink);
                        for (int k = start - 2; k <= start + ww + 2; k += 3) Panel(k, bottom - 2, 1, 4, Ink);
                    }
                }
        }
        Wall(1, b, Math.Max(2, b / 19));
        Wall(-1, a, plan.Bays + (home && variant == 1 ? 1 : 0));
        if (plan.Sign.Length > 0)
        {
            int bar = type switch { House.Police => 0x334e70, House.Pharmacy => 0x48816c, House.Diner => 0x2b6768, _ => 0xa44136 };
            int center = -a / 2;
            int y = center / 2 - plan.FloorHeight;
            for (int i = 1; i < a; i++)
            {
                c.Box(-i, -i / 2 - plan.FloorHeight - 1, 1, 7, bar);
                c.Dot(-i, -i / 2 - plan.FloorHeight + 6, Trim);
            }
            c.Word(plan.Sign, center, y, 0xffedc3);
            if (type == House.Hospital)
            {
                c.Block(-a / 2 + 4, -a / 4, 40, 16, 14, 0x999e98, 0xe4e0d2);
                for (int i = 0; i < 40; i++) c.Box(-a / 2 + 4 - i, -a / 4 - i / 2 - 14, 1, 5, Rust);
                c.Word("ER", -a / 2 - 14, -a / 4 - 23, Trim);
            }
        }
        if (plan.Roof is Roof.Gable or Roof.Steeple or Roof.Shed or Roof.Glass)
        {
            int rise = plan.Roof == Roof.Shed ? 9 : plan.Roof == Roof.Glass ? 12 : Math.Min(33, b / (home && variant == 1 ? 4 : 3));
            for (int v = b + 3; v >= -3; v--)
            {
                int ridge = rise * (b - Math.Abs(2 * v - b)) / b;
                int top = -h - v / 2 - ridge;
                if (v >= 0 && v <= b) c.Box(v, top, 1, ridge + 1, Tint(color, -25 * c.Light));
                for (int u = -3; u < a + 4; u++)
                {
                    int shade = v > b / 2 ? -22 : 4;
                    if (v % 4 == 0 || u % 16 == 0 && plan.Roof == Roof.Glass) shade -= 17;
                    if (v == b / 2 || v == -3 || u == -3) shade += 40;
                    if (type == House.Burnt && Math.Sin(u * .15) + Math.Cos(v * .24) > .85) shade = -38;
                    c.Box(v - u, top - u / 2 - 1, 1, 3, Tint(roof, shade + c.Rng.Next(-5, 6)));
                    if (v == -3) c.Dot(v - u, top - u / 2 + 1, Ink);
                }
            }
            if (plan.Roof == Roof.Gable && type != House.Barn)
                c.Block(-a / 2, -h - a / 4 - b / 2 - rise / 2, 7, 7, 22, 0x8b5342, Ink);
            if (type == House.Church)
            {
                int y = -h - b / 4;
                c.Block(2, y, 18, 18, 36, 0xd7cdb1, Ink);
                for (int j = 0; j < 34; j++) c.Box(2 - (34 - j) / 2, y - 43 - j, 35 - j, 1, 0x3d4b4e);
                c.Line(2, y - 86, 2, y - 72, Trim);
                c.Line(-2, y - 82, 6, y - 82, Trim);
            }
        }
        else
        {
            c.Block(0, -h, a + 2, b + 2, 3, 0x3e4342, roof);
            int y = -h - 4;
            for (int k = 0; k < a; k++) c.Dot(-k, y - k / 2, Trim);
            for (int k = 0; k < b; k++) c.Dot(k, y - k / 2, Trim);
            for (int k = 0; k < a * b / 28; k++)
            {
                int u = c.Rng.Next(a), v = c.Rng.Next(b);
                c.Dot(v - u, y - (u + v) / 2, Tint(roof, -13));
            }
            if (plan.Roof == Roof.Flat)
            {
                if (type is House.Office or House.Hospital or House.Apartments && variant != 1)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        int u = a - 13 - k * 14;
                        c.Block(18 - u, y - (18 + u) / 2, 9, 7, 6, 0x525c61, 0x849397);
                    }
                    int mx = b / 2 - 4, my = y - b / 3;
                    c.Block(mx, my, 16, 13, 12, 0x98988b, 0x525a57);
                    c.Line(mx - 7, my - 20, mx - 7, my - 50, Ink);
                    c.Line(mx - 14, my - 47, mx, my - 51, Ink);
                    c.Line(mx - 12, my - 43, mx - 2, my - 46, Ink);
                    c.Box(mx - 8, my - 52, 3, 2, 0xc54831);
                }
                c.Block((b - a) / 3, y - (a + b) / 5, 18, 14, 9, 0xbdb9a8, 0xadb0a9);
                c.Oval((b - a) / 3 - 2, y - (a + b) / 5 - 17, 7, 3, 0x474f50);
                for (int k = -4; k <= 4; k += 2) c.Line((b - a) / 3 - 6, y - (a + b) / 5 - 17 + k / 2, (b - a) / 3 + 2, y - (a + b) / 5 - 17 + k / 2, 0x70797b);
            }
        }
        if (home)
        {
            c.ShiftX = 0; c.ShiftY = 0;
            if (wing) Architecture.Wing(c, -a + 34, (-a + 34) / 2, 34, 25, 18, color, roof, type == House.Villa);
            if (!wing && variant != 3)
                Architecture.Porch(c, -a + 43, (-a + 43) / 2 + 8, 45, roof, plan.Floors > 1);
            if (variant == 1 || variant == 3)
                Architecture.Wing(c, -a / 2, -h - a / 4 - 10, 16, 11, 8, color, roof, false);
        }
        if (type is House.Diner or House.Market or House.Pharmacy)
        {
            for (int k = 1; k < a; k++)
                for (int j = 0; j < 9; j++)
                    c.Box(-k - j, -14 - k / 2 + j / 2, 1, 3, k % 12 < 6 ? Trim : type == House.Pharmacy ? 0x447568 : Rust);
        }
        Architecture.Landmark(c, type, a, b, h, roof);
        if (type == House.Hospital || type == House.Clinic)
        {
            int x = b / 2, y = -h - b / 4;
            c.Box(x - 10, y - 11, 21, 22, Trim);
            c.Box(x - 3, y - 9, 7, 18, 0xc14336);
            c.Box(x - 9, y - 3, 19, 6, 0xc14336);
        }
        if (type == House.Mill)
        {
            for (int j = 0; j < 2; j++)
            {
                int x = 14 + j * 22, y = -h - b / 2 - 14;
                for (int k = 0; k < 74; k++)
                {
                    int r = 9 - k / 27;
                    c.Box(x - r, y - k, 2 * r, 1, k % 25 < 9 ? 0xd8c5aa : 0x944831);
                    c.Box(x - r + 2, y - k, 3, 1, k % 25 < 9 ? 0xede1c2 : 0xba6145);
                    c.Box(x + 2, y - k, r - 2, 1, k % 25 < 9 ? 0x948672 : 0x6e392e);
                }
                c.Oval(x, y - 74, 7, 3, Ink);
                c.Dot(x, y - 78, 0xff6231);
            }
        }
        return c;
    }

    private static void Tower(PixelCanvas c, House type, Plan plan, int color, int roof)
    {
        int r = plan.Width * 14;
        int start = plan.Roof == Roof.Tower ? 49 : 0;
        if (start > 0)
        {
            for (int k = -20; k <= 20; k += 10) c.Box(k, -70 + Math.Abs(k) / 2, 3, 57, Ink);
            for (int j = 0; j < 3; j++)
            {
                c.Line(-20, -10 - j * 15, 20, -25 - j * 15, Ink);
                c.Line(20, -10 - j * 15, -20, -25 - j * 15, Ink);
            }
        }
        if (type == House.Watch)
        {
            c.Block(0, -42, 24, 24, 4, Ink, 0x9b906d);
            c.Block(0, -48, 18, 18, 16, color, roof);
            c.Block(0, -52, 18, 18, 8, 0x354547, 0x536560);
            c.Block(0, -64, 22, 22, 3, Ink, roof);
            c.Box(0, -111, 1, 31, Ink);
            c.Box(-1, -112, 3, 2, Rust);
            return;
        }
        int h = type == House.Silo ? 53 : 32;
        for (int j = 0; j < h; j++)
        {
            int y = -r / 2 - j - start;
            c.Oval(0, y, r, r / 2, Tint(color, j % 9 == 0 ? -21 : 0));
            for (int i = -r; i <= r; i++)
            {
                int v = (int)(Math.Sqrt(r * r - i * i) * .5);
                c.Dot(i, y + v, Tint(color, (j % 9 == 0 ? -22 : 0) - i * 44 * c.Light / r));
            }
        }
        for (int j = r; j > 0; j--) c.Oval(0, -start - h - r / 2 - (r - j) / 2, j, Math.Max(1, j / 2), Tint(roof, j % 3));
        if (type == House.Tank)
        {
            c.Oval(-8, -h - r / 2 - r / 3, 9, 5, 0x64665b);
            c.Oval(-8, -h - r / 2 - r / 3 - 2, 8, 4, 0xa09e8a);
            for (int k = -17; k <= 18; k += 5) c.Box(k, -r / 2 - h + 16, 2, 5, Rust);
        }
        c.Line(4, -start, 4, -start - h, Ink);
        c.Line(10, -start, 10, -start - h - 1, Ink);
        for (int j = 0; j < h; j += 4) c.Line(4, -start - j, 10, -start - j - 1, Ink);
    }
}
