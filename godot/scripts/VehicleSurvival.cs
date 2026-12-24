using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// v0.18 açık dünyada araç dayanıklılığı ve yakıtı. Yakıt yalnızca gerçekten alınan yolla azalır. Can, zombi saldırısı ve
/// çarpmayla azalır. Yakıtı biten veya bozulan araç hareket etmez, içindekiler inebilir. Arenada hiçbiri işlemez:
/// araçlar dolu kalır ve sürücü eskisi gibi doğrudan hasar alır.
/// </summary>
public sealed partial class Battle
{
    /// <summary>Zombinin saniyelik hasarının araç gövdesine geçen payı.</summary>
    public const float VehicleBiteFactor = 0.35f;
    /// <summary>Çarpılan zombi başına gövde hasarı (en düşük ve en yüksek çarpma şiddetinde, boyutla çarpılır).</summary>
    public const float RamWearMin = 2f, RamWearMax = 5f;
    public const float FuelCanLitres = 20f;
    public const float RepairKitHp = 150f;
    /// <summary>Yakıt bidonu ve tamir kiti bu mesafedeki araca yarar.</summary>
    public const float VehicleServiceRadius = 10f * T;
    /// <summary>Eksik, kutunun bu oranından azsa kutu harcanmaz.</summary>
    public const float MinServiceShare = 0.25f;

    /// <summary>Bozuk veya yakıtsız aracı yerinde tutar; true ise bu adımda hareket yok.</summary>
    private bool Immobile(Vehicle v)
    {
        if (!OpenWorld || v.CanMove) return false;
        v.Stop();
        v.CurrentSpeed = 0f;
        v.BlockedTicks = 0;
        return true;
    }

    /// <summary>Bu adımda alınan yol kadar yakıt düşer; bitince araç durur.</summary>
    private void BurnFuel(Vehicle v, Vector2 before)
    {
        if (!OpenWorld) return;
        float moved = v.Position.DistanceTo(before);
        if (moved <= 0f || v.Fuel <= 0f) return;
        v.Fuel = Mathf.Max(0f, v.Fuel - moved * v.FuelPerUnit);
        if (v.Fuel > 0f) return;
        v.Stop();
        Events.Add(new BattleEvent(BattleEventKind.VehicleEmpty, v.Position, Vector2.Zero, v.Index));
    }

    internal void DamageVehicle(Vehicle v, float amount)
    {
        if (!OpenWorld || v.Broken || amount <= 0f) return;
        v.Hp = Mathf.Max(0f, v.Hp - amount);
        if (!v.Broken) return;
        v.Stop();
        v.CurrentSpeed = 0f;
        Events.Add(new BattleEvent(BattleEventKind.VehicleBroken, v.Position, Vector2.Zero, v.Index));
    }

    /// <summary>Kutunun menzilindeki, en çok ihtiyacı olan aracı doldurur veya onarır. Eklenen miktar; gerek yoksa 0.</summary>
    private int ServiceVehicle(LootCache c)
    {
        bool fuel = c.Kind == CacheKind.Fuel;
        float amount = fuel ? FuelCanLitres : RepairKitHp;
        Vehicle? best = null;
        float lowest = float.MaxValue;
        foreach (var v in Vehicles)
        {
            float level = fuel ? v.Fuel : v.Hp, max = fuel ? v.MaxFuel : v.MaxHp;
            if (max - level < amount * MinServiceShare || v.Position.DistanceTo(c.Position) > VehicleServiceRadius) continue;
            if (level / max < lowest) { lowest = level / max; best = v; }
        }
        if (best == null) return 0;
        float before = fuel ? best.Fuel : best.Hp;
        float after = Mathf.Min(before + amount, fuel ? best.MaxFuel : best.MaxHp);
        if (fuel) best.Fuel = after; else best.Hp = after;
        return Mathf.Max(1, Mathf.RoundToInt(after - before));
    }
}
