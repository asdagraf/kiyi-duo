using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// Sürülebilir ambulans / mobil tedavi alanı (en çok 4 kişi). Dururken çemberdeki dışarıdaki yaralıları ortak stoktan
/// iyileştirir. Ayrıca içerideki en yaralı askeri iyileştirir: dururken en az 2, hareket halindeyken en az 3 kişi gerekir
/// (sürücü + tedavi eden + yaralı). Her temizlenen dalgada stoğa takviye eklenir.
/// </summary>
public sealed class HealStation : Vehicle
{
    public const float StartStock = 250f;
    public const float RefillPerWave = 75f;
    public const float HealPerSecond = 25f;
    public const float Radius = 1.7f * T;
    public const float DriveSpeed = 155f;          // yürüme hızının (120) %129'u, Jeep'ten yavaş
    public const float TurnRate = 4.5f;            // radyan / sn
    public const float HealMaxSpeed = MovingSpeed; // bu hızın üstünde dışarıya tedavi yapılmaz
    public const float HalfLength = 23f;
    public const float HalfWidth = 13f;
    public const float BodyRadius = 24f;           // birimler bu mesafeden yakına giremez
    public const float HullHp = 400f, TankLitres = 60f, RangeTiles = 900f;
    public const int ParkedCrewToHeal = 2;         // dururken içeride tedavi için en az kişi
    public const int MovingCrewToHeal = 3;         // hareket halindeyken en az kişi

    public Vector2 Center => Position;
    public float Stock { get; internal set; } = StartStock;
    /// <summary>Bu karede en az bir dışarıdaki asker iyileştiyse true (çizim için).</summary>
    public bool Active { get; private set; }
    /// <summary>Bu karede içerideki bir asker iyileştiyse true; <see cref="Patient"/> o askerdir.</summary>
    public bool CrewHealing { get; private set; }
    public Soldier? Patient { get; private set; }
    public override string Name => "Ambulans";

    public HealStation(Vector2 position) : base(0, position, DriveSpeed, TurnRate, HalfLength, HalfWidth, BodyRadius, HullHp, TankLitres, RangeTiles) { }

    public void Refill() => Stock += RefillPerWave;

    public void AddStock(float amount) => Stock += amount;

    public bool Contains(Vector2 w) => w.DistanceTo(Position) <= Radius;

    /// <summary>İçerideki tedavi için gereken en az mürettebat (hareket durumuna göre).</summary>
    public int CrewNeededToHeal => Moving ? MovingCrewToHeal : ParkedCrewToHeal;

    // v0.21 açık dünya tedavisi (HP/sn)
    public const float InsideHeal = 15f;           // içerideki her yaralı, stoktan
    public const float InsideHealNoStock = 2f;     // stok bitince içeride
    public const float OutsideHeal = 8f;           // park hâlindeyken çemberdeki yaralılar, stoktan

    /// <summary>
    /// Açık dünya: ambulans sağlamken içerideki her yaralı iyileşir, tek başına ve seyirde de. Yanında yeterli kişi varsa
    /// (dururken 2, seyirde 3 kişi) en yaralı eski tam hızla (25) iyileşir. Stok bitince içeride yavaş bakım sürer.
    /// Dışarıdakiler yalnızca araç dururken, daha yavaş ve stoktan iyileşir. Bozuk ambulans tedavi etmez.
    /// </summary>
    internal void UpdateFieldHealing(float dt, List<Soldier> soldiers)
    {
        Active = false;
        CrewHealing = false;
        Patient = null;
        if (Broken) return;
        foreach (var s in Crew)
            if (s.Alive && s.Hp < s.MaxHp && (Patient == null || s.Hp < Patient.Hp || (s.Hp == Patient.Hp && s.Id < Patient.Id))) Patient = s;
        foreach (var s in Crew)
        {
            if (!s.Alive || s.Hp >= s.MaxHp) continue;
            bool attended = s == Patient && Crew.Count >= CrewNeededToHeal;
            if (Stock > 0f) Dose(s, attended ? HealPerSecond : InsideHeal);
            else s.Hp = Mathf.Min(s.MaxHp, s.Hp + InsideHealNoStock * dt);
            s.HealGlow = 0.35f;
            CrewHealing = true;
        }
        if (Moving) return;
        foreach (var s in soldiers)
        {
            if (Stock <= 0f) return;
            if (!s.Alive || s.Hp >= s.MaxHp || !Contains(s.Position)) continue;
            Dose(s, OutsideHeal);
            s.HealGlow = 0.35f;
            Active = true;
        }

        void Dose(Soldier s, float rate)
        {
            float amount = Mathf.Min(rate * dt, Mathf.Min(s.MaxHp - s.Hp, Stock));
            s.Hp = Mathf.Min(s.MaxHp, s.Hp + amount);
            Stock = Mathf.Max(0f, Stock - amount);
        }
    }

    /// <summary>Arena kuralları.</summary>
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

        // İçeride: en yaralı tek asker (eşitlikte küçük kimlik)
        CrewHealing = false;
        Patient = null;
        foreach (var s in Crew) if (s.HealGlow > 0f) s.HealGlow = Mathf.Max(0f, s.HealGlow - dt);
        if (Crew.Count < CrewNeededToHeal || Stock <= 0f) return;
        Soldier? patient = null;
        foreach (var s in Crew)
        {
            if (!s.Alive || s.Hp >= s.MaxHp) continue;
            if (patient == null || s.MaxHp - s.Hp > patient.MaxHp - patient.Hp ||
                (s.MaxHp - s.Hp == patient.MaxHp - patient.Hp && s.Id < patient.Id)) patient = s;
        }
        if (patient == null) return;
        float heal = Mathf.Min(HealPerSecond * dt, Mathf.Min(patient.MaxHp - patient.Hp, Stock));
        patient.Hp += heal;
        Stock = Mathf.Max(0f, Stock - heal);
        patient.HealGlow = 0.35f;
        Patient = patient;
        CrewHealing = true;
    }
}
