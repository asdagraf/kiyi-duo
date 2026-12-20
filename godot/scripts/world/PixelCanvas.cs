using Godot;
using System;

namespace AshesOfOrder;

// Sprites use 48 x 24 logical pixels per tile. Coordinates are relative to the anchor.
internal sealed class PixelCanvas(int width, int height, int ox, int oy, bool mirror = false)
{
    private readonly byte[] pixels = new byte[width * height * 4];
    public readonly Random Rng = new(1);
    public readonly int Light = mirror ? -1 : 1;
    public Vector2 Offset => new(ox, oy);
    public ImageTexture Texture()
    {
        using var image = Image.CreateFromData(width, height, false, Image.Format.Rgba8, pixels);
        return ImageTexture.CreateFromImage(image);
    }
    public static int Tint(int rgb, int v) =>
        Math.Clamp((rgb >> 16) + v, 0, 255) << 16 | Math.Clamp(((rgb >> 8) & 255) + v, 0, 255) << 8 | Math.Clamp((rgb & 255) + v, 0, 255);
    public int ShiftX, ShiftY;
    public void Dot(int x, int y, int rgb, int alpha = 255)
    {
        x = ox + Light * (x + ShiftX);
        y += oy + ShiftY;
        if ((uint)x >= width || (uint)y >= height) return;
        int i = (x + y * width) * 4;
        pixels[i] = (byte)(rgb >> 16);
        pixels[i + 1] = (byte)(rgb >> 8);
        pixels[i + 2] = (byte)rgb;
        pixels[i + 3] = (byte)alpha;
    }
    public void Box(int x, int y, int w, int h, int color)
    {
        for (int v = 0; v < h; v++)
            for (int u = 0; u < w; u++) Dot(x + u, y + v, color);
    }
    public void Line(int x, int y, int a, int b, int color)
    {
        int dx = Math.Abs(a - x), dy = -Math.Abs(b - y), e = dx + dy;
        while (true)
        {
            Dot(x, y, color);
            if (x == a && y == b) break;
            int d = 2 * e;
            if (d >= dy) { e += dy; x += x < a ? 1 : -1; }
            if (d <= dx) { e += dx; y += y < b ? 1 : -1; }
        }
    }
    public void Oval(int x, int y, int rx, int ry, int color, int alpha = 255)
    {
        for (int j = -ry; j <= ry; j++)
        {
            int r = (int)(rx * Math.Sqrt(1 - j * j / (double)(ry * ry)));
            for (int i = -r; i <= r; i++) Dot(x + i, y + j, color, alpha);
        }
    }
    public void Block(int x, int y, int a, int b, int h, int color, int roof)
    {
        for (int k = -a; k <= b; k++)
        {
            int bottom = y - Math.Abs(k) / 2;
            int top = y - h - (a + b - Math.Abs(k + a - b)) / 2;
            int shade = k == 0 ? 18 : k * Light < 0 ? 0 : -35;
            Box(x + k, bottom - h, 1, h, Tint(color, shade));
            Dot(x + k, bottom, 0x383b37);
            Box(x + k, top, 1, bottom - h - top + 1, roof);
            Dot(x + k, bottom - h, Tint(roof, 28));
        }
    }
    private const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ+";
    private static readonly int[] Font ={
        0x5f7a,0x3aeb,0x724f,0x3b6b,0x72cf,0x12cf,0x6b4f,0x5bed,0x7497,0x2b24,0x5aed,0x7249,0x5bfd,
        0x5ffd,0x7b6f,0x13ef,0x7f6f,0x5aef,0x79cf,0x2497,0x7b6d,0x2b6d,0x5fed,0x5aad,0x24ad,0x72a7,0x05d0};
    public void Word(string word, int x, int y, int color)
    {
        int d = 0;
        foreach (char c in word)
        {
            int bits = Font[Letters.IndexOf(c)];
            for (int j = 0; j < 5; j++)
                for (int i = 0; i < 3; i++)
                {
                    int k = (d + i - word.Length * 2) * Light;
                    if ((bits & (1 << (j * 3 + i))) != 0) Dot(x + k, y + j + (k >> 1), color);
                }
            d += 4;
        }
    }
}
