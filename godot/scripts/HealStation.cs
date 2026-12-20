using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// Sürülebilir ambulans / mobil tedavi alanı. Yalnızca içinde sürücü varken A* rotasında yumuşak yönelmeyle
/// hareket eder. Dururken (veya yavaşken) çemberdeki yaralı askerleri ortak tedavi stoğundan iyileştirir;
/// her temizlenen dalgada stoğa takviye eklenir.
/// </summary>
public sealed class HealStation
{
    public const float StartStock = 250f;
    public const float RefillPerWave = 75f;
    public const float HealPerSecond = 25f;
    public const float Radius = 1.7f * T;
    public const float DriveSpeed = 155f;          // dünya birimi / sn (askerlerden hızlı)
    public const float TurnRate = 4.5f;            // radyan / sn
    public const float HealMaxSpeed = 25f;         // bu hızın üstünde tedavi yapılmaz
    public const float HalfLength = 23f;
    public const float HalfWidth = 13f;
    public const float BodyRadius = 24f;           // birimler bu mesafeden yakına giremez

    public Vector2 Position;
    public Vector2 PreviousPosition;
    public float Facing;                           // dünya açısı (radyan)
    public float CurrentSpeed { get; private set; }
    public readonly List<Vector2> Waypoints = new();
    public Soldier? Driver;
    public bool HasDriver => Driver != null;

    public Vector2 Center => Position;
    public float Stock { get; private set; } = StartStock;
    /// <summary>Bu karede en az bir asker iyileştiyse true (çizim için).</summary>
    public bool Active { get; private set; }
    public bool Moving => CurrentSpeed > HealMaxSpeed;

    public HealStation(Vector2 position)
    {
        PreviousPosition = Position = position;
    }

    public void Refill() => Stock += RefillPerWave;

    public void AddStock(float amount) => Stock += amount;

    public bool Contains(Vector2 w) => w.DistanceTo(Position) <= Radius;

    public void Stop() => Waypoints.Clear();

    public void UpdateMovement(float dt)
    {
        Vector2 before = Position;
        if (Driver != null)
        {
            while (Waypoints.Count > 0 && Position.DistanceTo(Waypoints[0]) < 0.5f) Waypoints.RemoveAt(0);
            if (Waypoints.Count > 0)
            {
                Vector2 delta = Waypoints[0] - Position;
                float d = delta.Length();
                // Yumuşak yönelme: burun hedefe sınırlı hızla döner, keskin dönüşte araç yavaşlar
                float desired = Mathf.Atan2(delta.Y, delta.X);
                float diff = Mathf.Min(Mathf.Abs(Mathf.AngleDifference(Facing, desired)), Mathf.Pi / 2f);
                Facing = Mathf.RotateToward(Facing, desired, TurnRate * dt);
                float step = Mathf.Min(DriveSpeed * Mathf.Max(0.25f, Mathf.Cos(diff)) * dt, d);
                Position += delta / d * step;
                if (step >= d - 0.001f) Waypoints.RemoveAt(0);
            }
        }
        else
        {
            Waypoints.Clear();
        }
        CurrentSpeed = dt > 0f ? Position.DistanceTo(before) / dt : 0f;
    }

    public void UpdateHealing(float dt, List<Soldier> soldiers)
    {
        Active = false;
        foreach (var s in soldiers)
        {
            if (s.HealGlow > 0f) s.HealGlow = Mathf.Max(0f, s.HealGlow - dt);
            if (Moving || Stock <= 0f || !s.Alive || s.Hp >= s.MaxHp || !Contains(s.Position)) continue;
            float amount = Mathf.Min(HealPerSecond * dt, Mathf.Min(s.MaxHp - s.Hp, Stock));
            s.Hp += amount;
            Stock = Mathf.Max(0f, Stock - amount);
            s.HealGlow = 0.35f;
            Active = true;
        }
    }
}
