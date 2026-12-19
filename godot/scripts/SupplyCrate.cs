using Godot;

namespace AshesOfOrder;

public enum CrateKind
{
    Medical,   // ambulansın tedavi stoğuna +100 HP
    Ammo,      // mangaya 12 sn +%35 ateş hızı (Overdrive)
}

/// <summary>Haritaya düşen ikmal sandığı. Asker ya da sürücülü ambulans yaklaşınca toplanır.</summary>
public sealed class SupplyCrate
{
    public readonly Vector2 Position;
    public readonly CrateKind Kind;
    public float Age;                 // düşüş animasyonu ve parıltı için

    public SupplyCrate(Vector2 position, CrateKind kind)
    {
        Position = position;
        Kind = kind;
    }
}
