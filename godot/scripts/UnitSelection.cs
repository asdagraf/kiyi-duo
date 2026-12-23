using System;
using System.Collections.Generic;
using Godot;

namespace AshesOfOrder;

/// <summary>
/// Oyuncunun seçimi (sunum durumu; simülasyona girmez). Askerler kararlı <see cref="Soldier.Id"/> ile, sürücülü
/// ambulans ayrı bayrakla tutulur. Emirler verildikleri anda bu kimliklerin kopyasını taşır.
/// Konumlar kanvas (izometrik çizim) koordinatındadır; çağıran birimin çizim konumunu verir.
/// </summary>
public sealed class UnitSelection
{
    public const float BoxThreshold = 6f;          // ekran pikseli: bundan kısa sürükleme tık sayılır
    private const float SoldierBodyHeight = 32f;   // ayak noktasından yukarı gövde boyu (kanvas)
    private const float SoldierPickRadius = 12f;
    private const float VehicleLift = 12f;         // ambulans gövde merkezinin yerden yüksekliği
    private const float VehiclePickX = 40f, VehiclePickY = 28f;

    private readonly SortedSet<int> _ids = new();
    public IReadOnlyCollection<int> SelectedSoldierIds => _ids;
    public bool VehicleSelected { get; private set; }
    public bool Any => _ids.Count > 0 || VehicleSelected;
    public bool IsSelected(Soldier s) => _ids.Contains(s.Id);

    public void Clear()
    {
        _ids.Clear();
        VehicleSelected = false;
    }

    /// <summary>Dışarıdaki tüm askerleri seçer (oyun başı).</summary>
    public void SelectAll(Battle battle)
    {
        Clear();
        foreach (var s in battle.Soldiers) if (s.Alive) _ids.Add(s.Id);
    }

    /// <summary>Ölen ya da ambulansa binen askeri ve sürücüsüz kalan ambulansı seçimden çıkarır.</summary>
    public void Prune(Battle battle)
    {
        _ids.RemoveWhere(id => battle.SoldierById(id) is not { Alive: true });
        if (!battle.Heal.HasDriver) VehicleSelected = false;
    }

    /// <summary>
    /// Tek tık: asker (öncelikli) ya da sürücülü ambulans seçilir; boş yere tık seçimi temizler.
    /// additive (Shift) ise tıklanan birim seçime eklenir / çıkarılır.
    /// </summary>
    public void Click(Battle battle, Vector2 point, Func<Soldier, Vector2> soldierFeet, Vector2 vehicleFeet, bool additive = false)
    {
        Soldier? hit = PickSoldier(battle, point, soldierFeet);
        bool vehicleHit = hit == null && battle.Heal.HasDriver && HitsVehicle(point, vehicleFeet);
        if (!additive) Clear();
        if (hit != null)
        {
            if (additive && !_ids.Add(hit.Id)) _ids.Remove(hit.Id);
            else _ids.Add(hit.Id);
        }
        else if (vehicleHit) VehicleSelected = !additive || !VehicleSelected;
    }

    /// <summary>Kutu seçimi: dikdörtgenin içinde kalan dışarıdaki askerler ve sürücülü ambulans seçilir.</summary>
    public void Box(Battle battle, Rect2 box, Func<Soldier, Vector2> soldierFeet, Vector2 vehicleFeet, bool additive = false)
    {
        box = box.Abs();
        if (!additive) Clear();
        foreach (var s in battle.Soldiers)
        {
            if (!s.Alive) continue;
            Vector2 feet = soldierFeet(s);
            if (box.HasPoint(feet) || box.HasPoint(feet - new Vector2(0, SoldierBodyHeight / 2f))) _ids.Add(s.Id);
        }
        if (battle.Heal.HasDriver && (box.HasPoint(vehicleFeet) || box.HasPoint(vehicleFeet - new Vector2(0, VehicleLift))))
            VehicleSelected = true;
    }

    private static Soldier? PickSoldier(Battle battle, Vector2 point, Func<Soldier, Vector2> soldierFeet)
    {
        Soldier? best = null;
        float bestD = SoldierPickRadius;
        foreach (var s in battle.Soldiers)
        {
            if (!s.Alive) continue;
            Vector2 feet = soldierFeet(s);
            // Ayak noktasından başa uzanan dikey parçaya uzaklık
            float y = Mathf.Clamp(point.Y, feet.Y - SoldierBodyHeight, feet.Y);
            float d = point.DistanceTo(new Vector2(feet.X, y));
            if (d < bestD) { bestD = d; best = s; }
        }
        return best;
    }

    private static bool HitsVehicle(Vector2 point, Vector2 vehicleFeet)
    {
        Vector2 d = point - (vehicleFeet - new Vector2(0, VehicleLift));
        return (d.X * d.X) / (VehiclePickX * VehiclePickX) + (d.Y * d.Y) / (VehiclePickY * VehiclePickY) <= 1f;
    }
}
