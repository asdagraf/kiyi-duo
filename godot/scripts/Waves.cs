using System;
using Godot;

namespace AshesOfOrder;

/// <summary>Tank açık dünyada Ağır (Brute) zombidir; Screamer yalnızca açık dünyada bulunur (bkz. SpecialZombies).</summary>
public enum ZombieKind { Normal, Runner, Tank, Screamer }

/// <summary>Bir zombinin dalgaya göre ölçeklenmiş istatistikleri.</summary>
public readonly record struct ZombieStats(float Hp, float Speed, float Dps, float Size)
{
    /// <summary>Saldırı menzili (merkezden merkeze), boyutla büyür.</summary>
    public float Reach => 16f + 8f * Size;
    /// <summary>Zırh: piyade tüfeği hasarının geçen payı.</summary>
    public float RifleScale { get; init; } = 1f;
    /// <summary>Araç gövdesine verilen ısırık hasarının çarpanı.</summary>
    public float VehicleScale { get; init; } = 1f;
    /// <summary>Barikata verilen hasarın çarpanı.</summary>
    public float BarricadeScale { get; init; } = 1f;
    /// <summary>Mayından alınan hasarın çarpanı.</summary>
    public float BlastScale { get; init; } = 1f;
}

/// <summary>
/// Dalga sistemi: Dalga N'de zombi sayısı, hızı ve canı kademeli artar; Runner Dalga 2'den,
/// Tank Dalga 3'ten itibaren karışıma girer. Dalgalar arasında kısa nefes alma süresi vardır.
/// </summary>
public sealed class WaveDirector
{
    public const float BreatherTime = 4f;

    // Temel istatistikler (Dalga 1)
    private static readonly ZombieStats NormalBase = new(Hp: 60f, Speed: 72f, Dps: 14f, Size: 1.0f);
    private static readonly ZombieStats RunnerBase = new(Hp: 30f, Speed: 118f, Dps: 10f, Size: 0.78f);
    private static readonly ZombieStats TankBase = new(Hp: 220f, Speed: 44f, Dps: 32f, Size: 1.45f);

    /// <summary>Aktif ya da (nefes arasında) sıradaki dalga numarası.</summary>
    public int Wave { get; private set; } = 1;
    public float BreatherLeft { get; private set; } = BreatherTime;
    public bool InBreather => BreatherLeft > 0f;
    /// <summary>Bu dalgada henüz doğmamış zombi sayısı.</summary>
    public int ToSpawn { get; private set; }

    private float _spawnTimer;

    // Geçici arena senaryosunun doğum ve ikmal kuralları burada birleşir.
    public void AdvanceArena(float dt, Battle battle)
    {
        bool before = InBreather;
        if (Update(dt, battle.Zombies.Count, battle.TrySpawnZombie)) battle.Heal.Refill();
        if (before && !InBreather) battle.TryDropCrate();
    }

    public static int WaveSize(int wave) => 4 + 3 * wave;
    private static float SpawnInterval(int wave) => Mathf.Max(0.35f, 1.1f - 0.08f * wave);
    private static float SpeedScale(int wave) => Mathf.Min(1.5f, 1f + 0.06f * (wave - 1));
    private static float HpScale(int wave) => 1f + 0.10f * (wave - 1);
    private static float DpsScale(int wave) => 1f + 0.05f * (wave - 1);

    public ZombieKind PickKind(SimRandom rng)
    {
        double r = rng.NextDouble();
        double tank = Wave >= 3 ? Math.Min(0.25, 0.12 + 0.02 * (Wave - 3)) : 0;
        double runner = Wave >= 2 ? Math.Min(0.40, 0.25 + 0.03 * (Wave - 2)) : 0;
        if (r < tank) return ZombieKind.Tank;
        if (r < tank + runner) return ZombieKind.Runner;
        return ZombieKind.Normal;
    }

    public ZombieStats StatsFor(ZombieKind kind)
    {
        ZombieStats b = kind switch
        {
            ZombieKind.Runner => RunnerBase,
            ZombieKind.Tank => TankBase,
            _ => NormalBase,
        };
        return b with { Hp = b.Hp * HpScale(Wave), Speed = b.Speed * SpeedScale(Wave), Dps = b.Dps * DpsScale(Wave) };
    }

    /// <summary>
    /// Dalga akışını ilerletir. 'trySpawn' bir zombi doğurmayı dener (yer yoksa false).
    /// Dalga temizlendiğinde true döner (bir sonraki dalganın nefes süresi başlar).
    /// </summary>
    public bool Update(float dt, int aliveZombies, Func<bool> trySpawn)
    {
        if (InBreather)
        {
            BreatherLeft = Mathf.Max(0f, BreatherLeft - dt);
            if (!InBreather) { ToSpawn = WaveSize(Wave); _spawnTimer = 0f; }
            return false;
        }

        if (ToSpawn > 0)
        {
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = SpawnInterval(Wave);
                int group = Math.Min(ToSpawn, Wave >= 4 ? 2 : 1);
                for (int i = 0; i < group; i++) if (trySpawn()) ToSpawn--;
            }
            return false;
        }

        if (aliveZombies > 0) return false;
        Wave++;
        BreatherLeft = BreatherTime;
        return true;
    }
}
