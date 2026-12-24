using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// Sürülebilir araç tabanı: A* rotasında yumuşak yönelmeyle hareket, en çok <see cref="Capacity"/> kişilik mürettebat.
/// Crew[0] sürücüdür; mürettebat Battle.Soldiers listesinden çıkar ve aracın konumunu taşır. Sürücü yokken araç durur.
/// </summary>
public abstract class Vehicle
{
    public const int Capacity = 4;
    public const float MovingSpeed = 25f;          // bunun üstündeki hız "hareket halinde" sayılır

    /// <summary>Battle.Vehicles içindeki kararlı sıra (0 = ambulans). Seçim ve emirler bu kimliği taşır.</summary>
    public readonly int Index;
    public readonly float Speed, Turn, Length, Width, Body;   // tam hız, dönüş (rad/sn), yarı boy/en, gövde yarıçapı

    public Vector2 Position;
    public Vector2 PreviousPosition;
    public float Facing;                           // dünya açısı (radyan)
    public float CurrentSpeed { get; internal set; }
    public readonly List<Vector2> Waypoints = new();
    public readonly List<Soldier> Crew = new();
    /// <summary>Farlar (yalnızca karanlıkta ve sürücü varken etkili).</summary>
    public bool LightsOn = true;
    /// <summary>Gövde canı ve yakıt (litre). Yalnızca açık dünyada azalır (bkz. VehicleSurvival).</summary>
    public readonly float MaxHp, MaxFuel, FuelPerUnit;
    public float Hp { get; internal set; }
    public float Fuel { get; internal set; }
    public bool Broken => Hp <= 0f;
    public bool CanMove => !Broken && Fuel > 0f;
    public const float LowShare = 0.25f;           // HUD ve araç üstü uyarı eşiği
    public bool LowHp => Hp < MaxHp * LowShare;
    public bool LowFuel => Fuel < MaxFuel * LowShare;
    public Soldier? Driver => Crew.Count > 0 ? Crew[0] : null;
    public bool HasDriver => Crew.Count > 0;
    public bool Full => Crew.Count >= Capacity;
    public bool Moving => CurrentSpeed > MovingSpeed;
    public abstract string Name { get; }

    internal Vector2 LastDriveTarget = new(-9999, -9999);
    internal double LastDriveTime = -1;
    /// <summary>Başka bir araca dayanıp ilerleyemediği adım sayısı; temas bitince sıfırlanır. Negatifse yol verme beklemesi.</summary>
    internal int BlockedTicks;

    protected Vehicle(int index, Vector2 position, float speed, float turn, float length, float width, float body,
        float maxHp, float maxFuel, float rangeTiles)
    {
        Index = index;
        PreviousPosition = Position = position;
        Speed = speed;
        Turn = turn;
        Length = length;
        Width = width;
        Body = body;
        Hp = MaxHp = maxHp;
        Fuel = MaxFuel = maxFuel;
        FuelPerUnit = maxFuel / (rangeTiles * T);
    }

    public void Stop() => Waypoints.Clear();

    public void UpdateMovement(float dt)
    {
        Vector2 before = Position;
        if (HasDriver)
        {
            while (Waypoints.Count > 0 && Position.DistanceTo(Waypoints[0]) < 0.5f) Waypoints.RemoveAt(0);
            if (Waypoints.Count > 0)
            {
                Vector2 delta = Waypoints[0] - Position;
                float d = delta.Length();
                // Yumuşak yönelme: burun hedefe sınırlı hızla döner, keskin dönüşte araç yavaşlar
                float desired = Mathf.Atan2(delta.Y, delta.X);
                float diff = Mathf.Min(Mathf.Abs(Mathf.AngleDifference(Facing, desired)), Mathf.Pi / 2f);
                Facing = Mathf.RotateToward(Facing, desired, Turn * dt);
                float step = Mathf.Min(Speed * Mathf.Max(0.25f, Mathf.Cos(diff)) * dt, d);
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
}

/// <summary>Açık dünyadaki 4 kişilik Jeep: ambulanstan hızlı ve çevik, tedavi stoğu yok.</summary>
public sealed class Jeep : Vehicle
{
    public const float DriveSpeed = 168f;          // yürüme hızının (120) %140'ı
    public const float TurnRate = 5.5f;
    public const float HalfLength = 19f;
    public const float HalfWidth = 12f;
    public const float BodyRadius = 21f;
    public const float HullHp = 300f, TankLitres = 40f, RangeTiles = 900f;   // dolu depoyla alınan yol (karo)

    public Jeep(int index, Vector2 position) : base(index, position, DriveSpeed, TurnRate, HalfLength, HalfWidth, BodyRadius, HullHp, TankLitres, RangeTiles) { }
    public override string Name => "Jeep";
}
