using System;
using System.Collections.Generic;
using Godot;

namespace AshesOfOrder;

/// <summary>
/// Görsel efekt durumu (çizim içermez): darbe kıvılcımları, çarpma toz halkaları ve yerde kalan
/// zombi izleri. Konumlar dünya koordinatında; kıvılcımlar ayrıca yerden yükseklik (Z) taşır.
/// </summary>
public sealed class Effects
{
    public const int MaxDecals = 30;
    private const int MaxSparks = 256;
    private const int MaxRings = 32;
    public const float DecalFadeIn = 0.4f;

    public struct Spark
    {
        public Vector2 Position;
        public Vector2 Velocity;     // zemin düzleminde
        public float Z, Vz;          // yükseklik ve dikey hız (ekran pikseli)
        public float Age, Life;
        public Color Color;
        public float Size;
    }

    public struct Ring
    {
        public Vector2 Position;
        public float Age, Life, Radius;
        public Color Color;
        public bool Hollow;   // yalnızca çizgi: geniş halkalar ekranı boyamasın
    }

    public struct Decal
    {
        public Vector2 Position;
        public float Radius;
        public float Age;
        public float Stretch;        // hafif düzensizlik
        public float Angle;          // dünya açısı (lekelerin dağılım yönü)
    }

    public readonly List<Spark> Sparks = new();
    public readonly List<Ring> Rings = new();
    public readonly List<Decal> Decals = new();

    private static readonly Color SparkHot = new(1f, 0.92f, 0.62f);
    private static readonly Color SparkBlood = new(0.42f, 0.30f, 0.22f);
    private static readonly Color Dust = new(0.78f, 0.74f, 0.62f);

    private readonly Random _rng;

    public Effects(int seed) => _rng = new Random(seed);

    private float R(float min, float max) => min + (float)_rng.NextDouble() * (max - min);

    /// <summary>Battle olaylarını görsel efektlere çevirir.</summary>
    public void Consume(List<BattleEvent> events)
    {
        foreach (BattleEvent e in events)
        {
            switch (e.Kind)
            {
                case BattleEventKind.BulletHit:
                    if (Sparks.Count < MaxSparks - 32) BulletImpact(e.Position, e.Direction);
                    break;
                case BattleEventKind.Ram: RamImpact(e.Position, e.Direction, e.Strength); break;
                case BattleEventKind.ZombieDied: AddDecal(e.Position, e.Direction, e.Strength); break;
                case BattleEventKind.CratePicked: PickupSparkle(e.Position, (CrateKind)(int)e.Strength); break;
                case BattleEventKind.LootPicked:
                    PickupSparkle(e.Position, (CacheKind)(int)e.Strength is CacheKind.Medical or CacheKind.Medkit ? CrateKind.Medical : CrateKind.Ammo);
                    break;
                case BattleEventKind.MedkitUsed: PickupSparkle(e.Position, CrateKind.Medical); break;
                case BattleEventKind.Scream: ScreamWave(e.Position, e.Strength); break;
                case BattleEventKind.VehicleHit: BulletImpact(e.Position, e.Direction); break;
                case BattleEventKind.VehicleBroken: RamImpact(e.Position, Vector2.Up, 1f); break;
                case BattleEventKind.GrenadeExploded: Explosion(e.Position, Battle.GrenadeRadius); break;
                case BattleEventKind.MineExploded: Explosion(e.Position, Battle.MineRadius); break;
                case BattleEventKind.BarricadeHit: BulletImpact(e.Position, -e.Direction); break;
                case BattleEventKind.BarricadeBroken: RamImpact(e.Position, Vector2.Up, 1f); break;
                case BattleEventKind.FortPlaced: Rings.Add(new Ring { Position = e.Position, Life = 0.35f, Radius = 26f, Color = Dust }); break;
            }
        }
        if (Rings.Count > MaxRings) Rings.RemoveRange(0, Rings.Count - MaxRings);
    }

    public void BulletImpact(Vector2 at, Vector2 dir)
    {
        for (int i = 0; i < 5; i++)
        {
            Vector2 v = dir.Rotated(R(-0.9f, 0.9f)) * R(40f, 110f);
            Sparks.Add(new Spark
            {
                Position = at, Velocity = v, Z = R(14f, 22f), Vz = R(20f, 70f),
                Life = R(0.12f, 0.22f), Color = i < 3 ? SparkHot : SparkBlood, Size = R(1.2f, 2f)
            });
        }
    }

    /// <summary>Çığlık: ağızdan çekim yarıçapına açılan üç mor halka.</summary>
    private void ScreamWave(Vector2 at, float radius)
    {
        for (int i = 0; i < 3; i++)
            Rings.Add(new Ring { Position = at, Life = 0.6f + 0.25f * i, Radius = radius * (1f - 0.3f * i), Color = Main.ScreamerMark, Hollow = true });
    }

    public void RamImpact(Vector2 at, Vector2 dir, float power)
    {
        Rings.Add(new Ring { Position = at, Life = 0.35f, Radius = 22f + 14f * power, Color = Dust });
        int n = 8 + (int)(6 * power);
        for (int i = 0; i < n && Sparks.Count < MaxSparks; i++)
        {
            Vector2 v = dir.Rotated(R(-1.3f, 1.3f)) * R(60f, 160f);
            Sparks.Add(new Spark
            {
                Position = at, Velocity = v, Z = R(6f, 16f), Vz = R(40f, 110f),
                Life = R(0.18f, 0.32f), Color = i % 3 == 0 ? SparkHot : Dust, Size = R(1.4f, 2.6f)
            });
        }
    }

    /// <summary>El bombası ve mayın patlaması: şok dalgası, parlama halkası, kıvılcım/toz ve yanık izi.</summary>
    public void Explosion(Vector2 at, float radius)
    {
        Rings.Add(new Ring { Position = at, Life = 0.5f, Radius = radius, Color = new Color(1f, 0.55f, 0.25f) });
        Rings.Add(new Ring { Position = at, Life = 0.22f, Radius = 42f, Color = new Color(1f, 0.92f, 0.65f) });
        Rings.Add(new Ring { Position = at, Life = 0.7f, Radius = radius * 0.8f, Color = Dust });
        for (int i = 0; i < 28 && Sparks.Count < MaxSparks; i++)
        {
            Vector2 v = Vector2.Right.Rotated(R(0f, Mathf.Tau)) * R(80f, 240f);
            Color c = (i % 3) switch { 0 => SparkHot, 1 => new Color(1f, 0.55f, 0.22f), _ => Dust };
            Sparks.Add(new Spark
            {
                Position = at, Velocity = v, Z = R(4f, 14f), Vz = R(60f, 200f),
                Life = R(0.3f, 0.6f), Color = c, Size = R(1.6f, 3f)
            });
        }
        AddDecal(at, Vector2.Right.Rotated(R(0f, Mathf.Tau)), 3f);
    }

    /// <summary>Sandık toplama parıltısı: renkli halka + yukarı saçılan kıvılcımlar.</summary>
    public void PickupSparkle(Vector2 at, CrateKind kind)
    {
        Color c = kind == CrateKind.Medical ? new Color(0.55f, 0.90f, 0.58f) : new Color(1f, 0.82f, 0.38f);
        Rings.Add(new Ring { Position = at, Life = 0.45f, Radius = 30f, Color = c });
        for (int i = 0; i < 14 && Sparks.Count < MaxSparks; i++)
        {
            Vector2 v = Vector2.Right.Rotated(R(0f, Mathf.Tau)) * R(20f, 60f);
            Sparks.Add(new Spark
            {
                Position = at, Velocity = v, Z = R(8f, 16f), Vz = R(90f, 170f),
                Life = R(0.35f, 0.6f), Color = i % 2 == 0 ? c : new Color(1f, 1f, 0.92f), Size = R(1.3f, 2.2f)
            });
        }
    }

    public void AddDecal(Vector2 at, Vector2 dir, float size)
    {
        if (Decals.Count >= MaxDecals) Decals.RemoveAt(0);   // en eski iz silinir
        Decals.Add(new Decal
        {
            Position = at, Radius = 9f * size, Stretch = R(0.8f, 1.25f),
            Angle = Mathf.Atan2(dir.Y, dir.X) + R(-0.4f, 0.4f)
        });
    }

    public void Update(float dt)
    {
        for (int i = Sparks.Count - 1; i >= 0; i--)
        {
            Spark s = Sparks[i];
            s.Age += dt;
            if (s.Age >= s.Life) { Sparks.RemoveAt(i); continue; }
            s.Position += s.Velocity * dt;
            s.Velocity *= Mathf.Exp(-5f * dt);
            s.Vz -= 320f * dt;
            s.Z = Mathf.Max(0f, s.Z + s.Vz * dt);
            Sparks[i] = s;
        }
        for (int i = Rings.Count - 1; i >= 0; i--)
        {
            Ring r = Rings[i];
            r.Age += dt;
            if (r.Age >= r.Life) Rings.RemoveAt(i);
            else Rings[i] = r;
        }
        for (int i = 0; i < Decals.Count; i++)
        {
            Decal d = Decals[i];
            if (d.Age < DecalFadeIn) { d.Age += dt; Decals[i] = d; }
        }
    }
}
