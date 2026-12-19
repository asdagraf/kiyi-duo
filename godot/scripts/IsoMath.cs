using Godot;

namespace AshesOfOrder;

/// <summary>
/// 2:1 izometrik projeksiyon ve ızgara ölçüleri.
/// Dünya (x, y) -> kanvas: (x - y, (x + y) / 2). Kaydırma ve zoom Camera2D'dedir.
/// </summary>
public static class IsoMath
{
    public const int N = 24;              // karo sayısı (N × N)
    public const float T = 50f;           // karo boyu (dünya birimi)
    public const float MapSize = N * T;

    public static Vector2 Iso(Vector2 w) => new(w.X - w.Y, (w.X + w.Y) * 0.5f);
    public static Vector2 Iso(float x, float y) => new(x - y, (x + y) * 0.5f);

    /// <summary>Kanvas konumu (ör. GetGlobalMousePosition) -> dünya. Iso'nun tam tersi.</summary>
    public static Vector2 CanvasToWorld(Vector2 c) => new(c.X / 2f + c.Y, c.Y - c.X / 2f);

    public static Vector2I WorldToCell(Vector2 w) => new(Mathf.FloorToInt(w.X / T), Mathf.FloorToInt(w.Y / T));
    public static Vector2 CellCenter(Vector2I c) => new((c.X + 0.5f) * T, (c.Y + 0.5f) * T);

    /// <summary>Çizim derinliği (karo cinsinden gridX + gridY).</summary>
    public static float Depth(Vector2 w) => (w.X + w.Y) / T;

    /// <summary>Dünya açısını kanvasta birim yöne çevirir.</summary>
    public static Vector2 IsoDir(float angle)
    {
        Vector2 d = Iso(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
        return d.LengthSquared() > 0 ? d.Normalized() : Vector2.Right;
    }
}
