using Godot;

namespace AshesOfOrder;

/// <summary>Uçuştaki el bombası: From'dan To'ya parabolik uçar, FlightTime sonunda patlar.</summary>
public sealed class Grenade
{
    public const float FlightTime = 0.55f;
    public const float ArcHeight = 70f;          // ekran pikseli, tepe noktası

    public readonly Vector2 From;
    public readonly Vector2 To;
    public float Age;

    public Grenade(Vector2 from, Vector2 to)
    {
        From = from;
        To = to;
    }

    public float Progress => Mathf.Clamp(Age / FlightTime, 0f, 1f);
    public bool Landed => Age >= FlightTime;
    /// <summary>Zemindeki konum (dünya).</summary>
    public Vector2 GroundPosition => From.Lerp(To, Progress);
    /// <summary>Zeminden yükseklik (ekran pikseli).</summary>
    public float Height => 4f * ArcHeight * Progress * (1f - Progress);
}
