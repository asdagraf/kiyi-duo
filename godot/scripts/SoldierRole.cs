namespace AshesOfOrder;

public enum SoldierRole { Rifleman, Shotgunner, Sniper }

/// <summary>Ateş kuralı: Serbest Ateş menzildeki zombilere otomatik ateş eder, Ateşi Tut hiç ateş etmez (ses de yok).</summary>
public enum FireStance { FireAtWill, HoldFire }

/// <summary>Bir rolün silah profili. Pellets &gt; 1 ise atış Spread genişliğinde bir koniye saçılır.</summary>
public readonly record struct RoleStats(
    float Range, float Interval, float Damage, int Pellets, float Spread, float TracerLife)
{
    public static RoleStats For(SoldierRole role) => role switch
    {
        // Dengeli: v0.7'deki tek tip asker profili
        SoldierRole.Rifleman => new RoleStats(Range: 230f, Interval: 0.9f, Damage: 25f, Pellets: 1, Spread: 0f, TracerLife: 0.09f),
        // Kısa menzil, yavaş; tek atışta 5 saçma (koni ±0.26 rad ≈ ±15°)
        SoldierRole.Shotgunner => new RoleStats(Range: 135f, Interval: 1.35f, Damage: 15f, Pellets: 5, Spread: 0.52f, TracerLife: 0.07f),
        // Uzun menzil, yavaş, yüksek tekil hasar; belirgin parlak iz
        SoldierRole.Sniper => new RoleStats(Range: 420f, Interval: 2.1f, Damage: 95f, Pellets: 1, Spread: 0f, TracerLife: 0.28f),
        _ => For(SoldierRole.Rifleman),
    };

    /// <summary>Açık dünyada başlangıç mermisi (atış başına 1; pompalının 5 saçması tek atıştır).</summary>
    public static int StartAmmo(SoldierRole role) => role switch
    {
        SoldierRole.Shotgunner => 32,
        SoldierRole.Sniper => 24,
        _ => 90,
    };

    /// <summary>Kişisel mermi taşıma sınırı: tam başlangıç yükü.</summary>
    public static int MaxAmmo(SoldierRole role) => StartAmmo(role);

    public static string Weapon(SoldierRole role) => role switch
    {
        SoldierRole.Shotgunner => "Pompalı Tüfek",
        SoldierRole.Sniper => "Keskin Nişancı Tüfeği",
        _ => "Piyade Tüfeği",
    };

    public static string Short(SoldierRole role) => role switch
    {
        SoldierRole.Shotgunner => "Pm",
        SoldierRole.Sniper => "KN",
        _ => "P",
    };

    public static string Name(SoldierRole role) => role switch
    {
        SoldierRole.Shotgunner => "Pompalı",
        SoldierRole.Sniper => "Keskin Nişancı",
        _ => "Piyade",
    };
}
