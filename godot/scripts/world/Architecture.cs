using static AshesOfOrder.PixelCanvas;
using System;

namespace AshesOfOrder;

// Local facade coordinates. The lower corner of each volume is its anchor.
internal static class Architecture
{
    private const int Ivory = 0xe2d6bc, Dark = 0x29383d, Red = 0xac4939;
    internal static void Porch(PixelCanvas c, int x, int y, int span, int color, bool balcony)
    {
        c.Block(x, y, span, 10, 3, 0x6c594a, 0x9e8665);
        for (int j = 1; j < span; j += 9) c.Box(x - j, y - j / 2 - 16, 2, 15, Ivory);
        for (int i = 0; i < span; i++)
        {
            if (i % 3 == 0 && i < span - 13) c.Box(x - i, y - i / 2 - 8, 1, 6, 0xbcb199);
            if (i < span - 13) c.Dot(x - i, y - i / 2 - 8, Ivory);
        }
        c.Block(x, y - 16, span, 12, 2, Dark, color);
        if (!balcony) return;
        for (int i = 0; i < span; i++)
        {
            if (i % 3 == 0) c.Box(x - i, y - i / 2 - 25, 1, 8, Dark);
            c.Box(x - i, y - i / 2 - 26, 1, 2, Ivory);
        }
    }
    internal static void Wing(PixelCanvas c, int x, int y, int span, int depth, int h, int paint, int cap, bool garage)
    {
        c.Block(x, y, span, depth, h, paint, cap);
        for (int i = 0; i < span; i++)
        {
            int bottom = y - i / 2;
            int rise = Math.Min(i, span - i) * 2 / 3;
            c.Box(x - i, bottom - h - rise, 1, rise + 1, Tint(paint, 9));
            for (int j = -2; j < depth + 2; j++)
            {
                int shade = i < span / 2 ? -26 : 5;
                if (i % 5 == 0) shade -= 12;
                c.Box(x - i + j, bottom - h - rise - j / 2 - 1, 1, 3, Tint(cap, shade));
            }
            c.Box(x - i - 1, bottom - h - rise, 1, 2, Ivory);
            if (garage && i > 2 && i < span - 3)
            {
                c.Box(x - i, bottom - 14, 1, 15, Dark);
                if (i > 4 && i < span - 5)
                    for (int k = 1; k < 14; k++) c.Dot(x - i, bottom - k, k % 3 == 0 ? 0x948675 : k > 9 && k < 13 && i % 6 > 0 ? Dark : Ivory);
            }
            if (!garage && i > 5 && i < span - 5)
            {
                c.Box(x - i, bottom - 14, 1, 10, Ivory);
                c.Box(x - i, bottom - 13, 1, 8, i % 6 == 0 ? Dark : 0x58737b);
                c.Box(x - i, bottom - 5, 1, 2, Dark);
                if (i % 3 == 0) c.Box(x - i, bottom - 6, 2, 2, 0x738345);
            }
        }
    }
    internal static void Landmark(PixelCanvas c, House type, int a, int b, int h, int cap)
    {
        int x = -a / 2, y = -a / 4;
        switch (type)
        {
            case House.University:
                c.Block(x + 22, y + 13, 64, 20, 5, 0x928676, 0xb7ac92);
                for (int k = 0; k <= 54; k += 9)
                {
                    c.Box(x + 17 - k, y + 5 - k / 2 - 35, 5, 36, 0xb5ac94);
                    c.Box(x + 17 - k, y + 5 - k / 2 - 35, 3, 36, Ivory);
                    c.Box(x + 16 - k, y + 4 - k / 2 - 36, 7, 4, Ivory);
                }
                Wing(c, x + 22, y - 27, 64, 19, 5, 0xd8c7a7, cap, false);
                c.Block(0, -h - a / 4 - b / 4, 28, 28, 42, 0x955542, cap);
                int top = -h - a / 4 - b / 4 - 40;
                c.Oval(-13, top + 11, 9, 9, Dark);
                c.Oval(-13, top + 11, 7, 7, Ivory);
                c.Line(-13, top + 11, -13, top + 6, Dark);
                c.Line(-13, top + 11, -9, top + 13, Dark);
                c.Block(0, top, 31, 31, 3, Ivory, cap);
                for (int i = 0; i < 30; i++) c.Box(i - 30, top - 18 - i, 61 - i * 2, 1, Tint(cap, i / 2));
                c.Box(0, top - 60, 2, 18, Dark); c.Box(2, top - 59, 13, 7, Red);
                break;
            case House.Laboratory:
                for (int k = 0; k < 3; k++)
                {
                    int u = 10 + 17 * k, v = -h - b / 2 + 6;
                    c.Box(u, v - 26, 13, 25, 0x798994);
                    c.Box(u + 2, v - 26, 5, 25, 0xc8cfca);
                    c.Oval(u + 6, v - 25, 7, 3, Ivory);
                    c.Box(u, v - 16, 13, 3, 0x388489);
                }
                c.Block(-34, -h - 32, 29, 17, 9, Dark, 0x435d6d);
                for (int i = 0; i < 27; i += 6) c.Line(-34 - i, -h - 42 - i / 2, -19 - i, -h - 50 - i / 2, 0x9aafb6);
                break;
            case House.Mall:
                c.Block(x + 22, y + 10, 60, 18, 34, 0x365560, 0x768689);
                for (int k = 0; k < 60; k++)
                {
                    int bx = x + 22 - k, by = y + 10 - k / 2;
                    for (int j = 1; j < 34; j++)
                        c.Dot(bx, by - j, k % 7 == 0 || j % 10 == 0 ? Dark : j > 16 ? 0x64838b : 0x415560);
                    c.Box(bx, by - 28, 1, 9, Red);
                }
                c.Word("MALL", x - 7, y - 31, Ivory);
                c.Block(x + 15, y + 8, 54, 11, 2, Dark, 0xb1a290);
                break;
            case House.Fuel:
                for (int i = 0; i < 3; i++) c.Box(-39 - i * 16, -54 - i * 8, 2, 18, Dark);
                for (int i = 0; i < 45; i++) c.Box(-32 - i, -63 - i / 2, 1, 16, Red);
                c.Word("GAS", -54, -69, Ivory);
                break;
            case House.Mill:
                for (int k = 0; k < 3; k++)
                {
                    int j = 15 + k * 33;
                    c.Block(-j, -h - j / 2 - 13, 23, 13, 7, 0x40525b, 0x838887);
                    for (int n = 1; n < 23; n += 5) c.Box(-j - n, -h - j / 2 - 19 - n / 2, 1, 6, Ivory);
                }
                break;
            case House.Barracks:
                c.Box(-12, -68, 2, 43, Dark);
                c.Box(-10, -67, 15, 10, 0x65734a);
                c.Box(-3, -66, 2, 7, Ivory); c.Box(-6, -64, 8, 2, Ivory);
                break;
            case House.Hospital:
                c.Oval(-42, -h - 60, 29, 14, 0x5c6866);
                c.Oval(-42, -h - 60, 25, 12, 0xd8d4b8);
                c.Oval(-42, -h - 60, 23, 11, 0x586765);
                c.Box(-53, -h - 67, 4, 14, Ivory); c.Box(-35, -h - 67, 4, 14, Ivory); c.Box(-53, -h - 61, 21, 3, Ivory);
                break;
        }
    }
}
