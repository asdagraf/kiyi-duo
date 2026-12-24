using System.Collections.Generic;
using Godot;

namespace AshesOfOrder;

/// <summary>Askerler ve zombiler için ortak birim: konum, can ve yol noktası izleme.</summary>
public abstract class Unit
{
    public Vector2 Position;
    public Vector2 PreviousPosition;
    public float Hp;
    public readonly float MaxHp;
    public float Facing;                         // dünya açısı (radyan)
    public readonly List<Vector2> Waypoints = new();

    protected Unit(Vector2 position, float maxHp)
    {
        PreviousPosition = Position = position;
        MaxHp = maxHp;
        Hp = maxHp;
    }

    public bool Alive => Hp > 0f;

    /// <summary>Yol noktalarını sırayla izler; kalan yol noktası yoksa false.</summary>
    public bool FollowWaypoints(float speed, float dt)
    {
        float remaining = speed * dt;
        while (remaining > 0f && Waypoints.Count > 0)
        {
            Vector2 t = Waypoints[0];
            float d = Position.DistanceTo(t);
            if (d > 0.001f) Facing = Mathf.Atan2(t.Y - Position.Y, t.X - Position.X);
            if (d <= remaining) { Position = t; remaining -= d; Waypoints.RemoveAt(0); }
            else { Position += (t - Position) / d * remaining; remaining = 0f; }
        }
        return Waypoints.Count > 0;
    }

    /// <summary>Hedefe doğrudan yürür, 'stopAt' mesafede durur.</summary>
    public void MoveToward(Vector2 target, float stopAt, float speed, float dt)
    {
        Vector2 delta = target - Position;
        float d = delta.Length();
        if (d <= stopAt || d < 0.001f) return;
        Facing = Mathf.Atan2(delta.Y, delta.X);
        Position += delta / d * Mathf.Min(speed * dt, d - stopAt);
    }
}

public sealed class Soldier : Unit
{
    /// <summary>Kararlı kimlik: seçim ve emirler askerleri liste sırasından bağımsız bu numarayla bulur.</summary>
    public readonly int Id;
    /// <summary>Rol ve silah profili; ambulansa binip inerken aynı nesne taşındığı için korunur.</summary>
    public readonly SoldierRole Role;
    public readonly RoleStats Weapon;
    /// <summary>2×2 dizilimde bu askere atanmış slot ofseti; her yeni hedefte yeniden atanır.</summary>
    public Vector2 SlotOffset;
    public float FireCooldown;
    public float HitFlash;
    public float FlashGap;                       // sürekli ısırılırken parlamayı nabız gibi tekrarlar
    public float HealGlow;                       // tedavi efekti (sn)
    /// <summary>Binmek için yürüdüğü araç (manga emirlerine katılmaz); null ise yürümüyor.</summary>
    public Vehicle? BoardTarget;
    public float BoardRepath;
    /// <summary>İçinde bulunduğu araç; dışarıdaysa null.</summary>
    public Vehicle? Riding;
    public FireStance Stance = FireStance.FireAtWill;
    /// <summary>Kalan mermi; -1 sınırsız (arena). 0 olan asker ateş etmez ve ses çıkarmaz.</summary>
    public int Ammo = -1;
    public bool LimitedAmmo => Ammo >= 0;
    /// <summary>Saldırarak ilerle: yolda ateş edebileceği hedef varsa durup çatışır, temizlenince yürümeye devam eder.</summary>
    public bool AttackMove;
    /// <summary>El feneri (yalnızca karanlıkta etkili): görüşü aydınlatır ama zombilere uzaktan belli eder.</summary>
    public bool LightOn = true;
    /// <summary>Ateş edebilir mi (Serbest Ateş ve mermisi var).</summary>
    public bool CanFire => Stance == FireStance.FireAtWill && Ammo != 0;

    /// <summary>Kişisel ekipman (açık dünya); ölünce yere düşer.</summary>
    public readonly Inventory Items = new();
    /// <summary>Süren ilk yardımdan kalan can; 0 ise tedavi yok.</summary>
    public float TreatLeft;
    /// <summary>Bu adıma kadar yeni kit kullanamaz.</summary>
    public long MedkitReadyTick;

    public Soldier(int id, Vector2 position, Vector2 slotOffset, float maxHp, SoldierRole role) : base(position, maxHp)
    {
        Id = id;
        SlotOffset = slotOffset;
        Role = role;
        Weapon = RoleStats.For(role);
    }
}

public sealed class Zombie : Unit
{
    public readonly ZombieKind Kind;
    public readonly ZombieStats Stats;
    public float RepathTimer;
    public float HitFlash;
    public Soldier? Target;
    public readonly float Lean;                  // görsel çeşitlilik
    public Vector2 Knockback;                    // çarpma sonrası fırlatma hızı (dünya birimi / sn)
    public float RamCooldown;                    // aynı zombiye art arda çarpma hasarını engeller
    /// <summary>Kalıcı nüfustaki kimlik (açık dünya); arena dalga zombilerinde -1.</summary>
    public int PopulationId = -1;
    // v0.13 açık dünya davranışı (arenada kullanılmaz)
    public ZombieMind Mind = ZombieMind.Wander;
    public Vector2 Goal;                         // araştırma / gezinme hedefi, takipte son görülen konum
    public Vector2 Home;                         // gezinme merkezi
    public float MindTimer;
    public bool Searching;                       // araştırma noktasına vardı, etrafa bakınıyor
    public long LastSeenTick = -9999;
    /// <summary>Bu adıma kadar sürü tetikleyemez (v0.18).</summary>
    public long HerdReadyTick;

    public Zombie(Vector2 position, ZombieKind kind, ZombieStats stats, float lean) : base(position, stats.Hp)
    {
        Kind = kind;
        Stats = stats;
        Lean = lean;
    }
}

/// <summary>Kısa ömürlü mermi izi.</summary>
public struct Tracer
{
    public Vector2 From;
    public Vector2 To;
    public float Age;
    public float Life;
    public SoldierRole Role;
}
