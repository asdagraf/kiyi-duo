using System;

namespace AshesOfOrder;

/// <summary>
/// Simülasyonun tohumlu rastgele akışı (v0.17). <see cref="Random"/> ile aynı değerleri üretir, ayrıca çekilen
/// örnek sayısını tutar: kayıt yalnızca tohum ve <see cref="Draws"/> saklar, yükleme akışı aynı noktaya ilerletir.
/// Her çağrı tam bir iç örnek tüketir (Next(min, max) aralığı int sınırında kaldığı sürece).
/// </summary>
public sealed class SimRandom
{
    private readonly int _seed;
    private Random _random;
    public long Draws { get; private set; }

    public SimRandom(int seed)
    {
        _seed = seed;
        _random = new Random(seed);
    }

    public double NextDouble() { Draws++; return _random.NextDouble(); }
    public int Next(int maxExclusive) { Draws++; return _random.Next(maxExclusive); }
    public int Next(int minInclusive, int maxExclusive) { Draws++; return _random.Next(minInclusive, maxExclusive); }

    /// <summary>Akışı tohumdan yeniden kurar ve verilen örnek sayısı kadar ilerletir.</summary>
    public void Restore(long draws)
    {
        if (draws < 0) throw new ArgumentOutOfRangeException(nameof(draws));
        _random = new Random(_seed);
        for (long i = 0; i < draws; i++) _random.Next();
        Draws = draws;
    }
}
