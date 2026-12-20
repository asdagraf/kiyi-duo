using static AshesOfOrder.PixelCanvas;
using System;

namespace AshesOfOrder;

internal static class Vegetation
{
    public static void Draw(PixelCanvas c, Random r, Prop kind, int v)
    {
        const int bark = 0x483a30;
        bool bush = kind == Prop.Shrub, tall = kind == Prop.Poplar, pine = kind == Prop.Pine;
        int h = bush ? 13 : tall ? 82 + v * 4 : pine ? 67 + v * 6 : kind == Prop.Sapling ? 36 + v * 3 : 57 + v * 6;
        int spread = bush ? 13 : tall ? 12 : pine ? 22 : kind == Prop.Sapling ? 14 : 27;
        int lean = r.Next(-6, 7);
        int hue = pine ? (v % 2 == 0 ? 0x34594b : 0x405c50) : tall ? 0x6e823a :
            v switch { 0 => 0x956134, 1 => 0x87813a, 2 => 0x596e41, 3 => 0x456641, 4 => 0x657737, _ => 0x5e743f };
        int Trunk(int level) => level * lean / h;
        if (!bush)
        {
            for (int j = 0; j < h; j++)
            {
                int size = 1 + (h - j) * 3 / h;
                for (int i = -size; i <= size; i++) c.Dot(Trunk(j) + i, -j, Tint(bark, r.Next(-7, 9) - i * c.Light * 9));
            }
            for (int j = 0; j < 6; j++) c.Line(0, -6, r.Next(-8, 8), r.Next(-2, 4), j % 2 == 0 ? bark : 0x705539);
            for (int j = 0; j < 12; j++)
            {
                int start = (int)(h * (.28f + .042f * j));
                int end = Trunk(start) + r.Next(5, spread) * (j % 2 == 0 ? -1 : 1);
                int top = -start - r.Next(8, 21);
                c.Line(Trunk(start), -start, end / 2, top + 7, bark);
                c.Line(Trunk(start), -start + 1, end / 2, top + 8, 0x84674b);
                c.Line(end / 2, top + 7, end, top, bark);
                c.Line(end / 2, top + 7, end / 2 + 2, top - 6, bark);
            }
        }
        if (kind == Prop.Dead) return;
        // Irregular masses of leaves. Smaller clusters break the edge on the lit side.
        void Branch(int x, int y, int radius, int light)
        {
            for (int j = -radius; j <= radius; j++)
            {
                int edge = (int)MathF.Sqrt(radius * radius - j * j) + r.Next(-1, 2);
                for (int i = -edge; i <= edge; i++)
                {
                    if (i * i + j * j > radius * radius * .72f && r.Next(5) == 0) continue;
                    int shade = light - (j * 24 + i * c.Light * 17) / radius + r.Next(-9, 6);
                    if (shade > 16 && r.Next(6) == 0) shade += 19;
                    c.Dot(x + i, y + j, Tint(hue, shade));
                }
            }
            for (int k = 0; k < radius * 2; k++)
            {
                int i = r.Next(-radius, radius + 1), j = r.Next(-radius - 2, 0);
                if (i * i + j * j > (radius + 2) * (radius + 2)) continue;
                c.Box(x + i, y + j, r.Next(1, 4), 2, Tint(hue, light + 18 + r.Next(22) - c.Light * i));
            }
        }
        if (pine)
        {
            for (int band = 0; band < 10; band++)
            {
                int y = h * (band + 3) / 13, reach = spread - band * 2;
                for (int side = -1; side <= 1; side += 2)
                {
                    int end = reach + r.Next(-3, 4);
                    for (int i = end; i >= 0; i -= 3)
                    {
                        int drop = i / 2 + r.Next(-2, 3);
                        Branch(Trunk(y) + i * side, -y + drop, 3 + r.Next(3), -12 - side * c.Light * 12 + band);
                    }
                }
            }
            return;
        }
        int layers = tall ? 8 : bush ? 2 : 4;
        for (int j = 0; j < layers; j++)
        {
            int y = h * (j + layers) / (2 * layers);
            int width = spread - (j == layers - 1 ? spread / 2 : 0);
            for (int k = 0; k < 10; k++)
            {
                int x = r.Next(-width, width + 1);
                int size = bush ? r.Next(3, 7) : tall || kind == Prop.Sapling ? r.Next(4, 8) : r.Next(7, 14);
                int shade = -31 + j * 39 / layers - x * c.Light * 17 / spread + r.Next(-6, 9);
                Branch(Trunk(y) + x, -y + r.Next(-4, 5) + Math.Abs(x) / 4, size, shade);
            }
        }
        if (bush && v % 3 == 0)
            for (int k = 0; k < 12; k++) c.Box(r.Next(-11, 12), -r.Next(6, 15), 2, 1, v == 0 ? 0xc04d38 : 0xf3d694);
    }
}
