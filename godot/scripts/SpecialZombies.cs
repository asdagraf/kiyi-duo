using System;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>Bir karodaki özel zombi olasılıkları; kalan pay normal zombidir.</summary>
public readonly record struct KindShares(double Runner, double Brute, double Screamer)
{
    public ZombieKind Pick(double roll) =>
        roll < Brute ? ZombieKind.Tank :
        roll < Brute + Runner ? ZombieKind.Runner :
        roll < Brute + Runner + Screamer ? ZombieKind.Screamer : ZombieKind.Normal;
}

/// <summary>
/// v0.19 açık dünya zombi türleri: istatistikler ve bölge tehlikesine göre paylar. Ağır (Brute), arenadaki
/// <see cref="ZombieKind.Tank"/> türünün açık dünya karşılığıdır; arena <see cref="WaveDirector"/> değerlerini kullanmaya devam eder.
/// </summary>
public static class SpecialZombies
{
    private static readonly WaveDirector BaseStats = new();
    /// <summary>v0.18 ve öncesi: Dalga 1 temel değerleri. Eski kayıtların dünyası bunlarla sürer.</summary>
    public static ZombieStats LegacyStats(ZombieKind kind) => BaseStats.StatsFor(kind);

    private static readonly ZombieStats Runner = new(Hp: 30f, Speed: 132f, Dps: 10f, Size: 0.78f);      // yürüyen askerden (120) hızlı
    private static readonly ZombieStats Brute = new(Hp: 420f, Speed: 44f, Dps: 45f, Size: 1.6f) { RifleScale = 0.5f, VehicleScale = 1.5f, BarricadeScale = 2f, BlastScale = 1.6f };
    private static readonly ZombieStats Screamer = new(Hp: 45f, Speed: 66f, Dps: 8f, Size: 0.95f);

    public static ZombieStats Stats(ZombieKind kind) => kind switch
    {
        ZombieKind.Runner => Runner,
        ZombieKind.Tank => Brute,
        ZombieKind.Screamer => Screamer,
        _ => LegacyStats(ZombieKind.Normal),
    };

    public static readonly KindShares LegacyShares = new(Runner: 0.20, Brute: 0.08, Screamer: 0);
    public static readonly KindShares Calm = new(Runner: 0.02, Brute: 0.003, Screamer: 0.002);
    public const int CalmStartCells = 96;               // başlangıcın çevresi bölgeden bağımsız sakindir
    public const int DangerMargin = 8;                  // tehlikeli binanın parselinden bu kadar karo öteye kadar

    private static readonly KindShares Downtown = new(Runner: 0.22, Brute: 0.07, Screamer: 0.04);
    private static readonly KindShares Industry = new(Runner: 0.15, Brute: 0.14, Screamer: 0.03);
    private static readonly KindShares Medical = new(Runner: 0.22, Brute: 0.06, Screamer: 0.06);
    private static readonly KindShares Armed = new(Runner: 0.16, Brute: 0.16, Screamer: 0.04);
    private static readonly KindShares Airport = new(Runner: 0.12, Brute: 0.05, Screamer: 0.02);

    public static KindShares Shares(District d) => d switch
    {
        District.Downtown => Downtown,
        District.Industry => Industry,
        District.Medical => Medical,
        District.Military => Armed,
        District.Airport => Airport,
        _ => Calm,
    };

    private static KindShares? Shares(House h) => h switch
    {
        House.Hospital or House.Clinic or House.Laboratory => Medical,
        House.Police or House.Barracks or House.Gate or House.Watch => Armed,
        _ => null,
    };

    /// <summary>Karo başına paylar: sakin başlangıç, sonra tehlikeli bina çevresi, sonra bölge.</summary>
    public static Func<int, int, KindShares> Map(County w)
    {
        var near = new KindShares?[w.Size * w.Size];
        foreach (var b in w.Buildings)
        {
            if (Shares(b.Type) is not KindShares s) continue;
            Rect2I r = b.Lot.Grow(DangerMargin);
            for (int y = Math.Max(0, r.Position.Y); y < Math.Min(w.Size, r.End.Y); y++)
            for (int x = Math.Max(0, r.Position.X); x < Math.Min(w.Size, r.End.X); x++)
                near[w.Index(x, y)] = s;
        }
        return (x, y) =>
        {
            int dx = x - w.Start.X, dy = y - w.Start.Y;
            if (dx * dx + dy * dy < CalmStartCells * CalmStartCells) return Calm;
            int i = w.Index(x, y);
            return near[i] ?? Shares(w.Zones[i]);
        };
    }
}

public sealed partial class Battle
{
    /// <summary>Çığlık yarıçapı ve bekleme süresi. Çığlıkçı hedefi gördüğü sürece her bekleme sonunda yeniden bağırır.</summary>
    public const float ScreamRadius = 12 * T;
    public const int ScreamCooldownTicks = 600;          // 10 sn

    private void Scream(Zombie z, Vector2 target)
    {
        if (!Herd(z, target, ScreamRadius, ScreamCooldownTicks)) return;
        Noises.Add(new Noise(z.Position, ScreamRadius, NoiseKind.Scream));
        Events.Add(new BattleEvent(BattleEventKind.Scream, z.Position, Vector2.Zero, ScreamRadius));
    }
}
