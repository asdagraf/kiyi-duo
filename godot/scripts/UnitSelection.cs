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
    private readonly SortedSet<int> _vehicles = new();
    public IReadOnlyCollection<int> SelectedSoldierIds => _ids;
    /// <summary>Seçili araç kimlikleri (Battle.Vehicles sırası); yalnızca mürettebatlı araç seçilebilir.</summary>
    public IReadOnlyCollection<int> SelectedVehicleIds => _vehicles;
    public bool VehicleSelected => _vehicles.Count > 0;
    public bool Any => _ids.Count > 0 || VehicleSelected;
    public bool IsSelected(Soldier s) => _ids.Contains(s.Id);
    public bool IsSelected(Vehicle v) => _vehicles.Contains(v.Index);

    public void Clear()
    {
        _ids.Clear();
        _vehicles.Clear();
    }

    /// <summary>Dışarıdaki tüm askerleri seçer (oyun başı).</summary>
    public void SelectAll(Battle battle)
    {
        Clear();
        foreach (var s in battle.Soldiers) if (s.Alive) _ids.Add(s.Id);
    }

    /// <summary>Ölen ya da araca binen askeri ve mürettebatsız kalan aracı seçimden çıkarır.</summary>
    public void Prune(Battle battle)
    {
        _ids.RemoveWhere(id => battle.SoldierById(id) is not { Alive: true });
        _vehicles.RemoveWhere(i => i >= battle.Vehicles.Count || !battle.Vehicles[i].HasDriver);
    }

    /// <summary>Eski imza: verilen nokta ambulansın, diğer araçlar kendi konumlarının ayağı.</summary>
    public void Click(Battle battle, Vector2 point, Func<Soldier, Vector2> soldierFeet, Vector2 ambulanceFeet, bool additive = false) =>
        Click(battle, point, soldierFeet, v => v == battle.Heal ? ambulanceFeet : IsoMath.Iso(v.Position), additive);

    public void Box(Battle battle, Rect2 box, Func<Soldier, Vector2> soldierFeet, Vector2 ambulanceFeet, bool additive = false) =>
        Box(battle, box, soldierFeet, v => v == battle.Heal ? ambulanceFeet : IsoMath.Iso(v.Position), additive);

    /// <summary>
    /// Tek tık: asker (öncelikli) ya da mürettebatlı araç seçilir; boş yere tık seçimi temizler.
    /// additive (Shift) ise tıklanan birim seçime eklenir / çıkarılır.
    /// </summary>
    public void Click(Battle battle, Vector2 point, Func<Soldier, Vector2> soldierFeet, Func<Vehicle, Vector2> vehicleFeet, bool additive = false)
    {
        Soldier? hit = PickSoldier(battle, point, soldierFeet);
        Vehicle? vehicleHit = null;
        if (hit == null)
            foreach (var v in battle.Vehicles)
                if (v.HasDriver && HitsVehicle(point, vehicleFeet(v), v)) { vehicleHit = v; break; }
        if (!additive) Clear();
        if (hit != null)
        {
            if (additive && !_ids.Add(hit.Id)) _ids.Remove(hit.Id);
            else _ids.Add(hit.Id);
        }
        else if (vehicleHit != null)
        {
            if (additive && !_vehicles.Add(vehicleHit.Index)) _vehicles.Remove(vehicleHit.Index);
            else _vehicles.Add(vehicleHit.Index);
        }
    }

    /// <summary>Kutu seçimi: dikdörtgenin içinde kalan dışarıdaki askerler ve mürettebatlı araçlar seçilir.</summary>
    public void Box(Battle battle, Rect2 box, Func<Soldier, Vector2> soldierFeet, Func<Vehicle, Vector2> vehicleFeet, bool additive = false)
    {
        box = box.Abs();
        if (!additive) Clear();
        foreach (var s in battle.Soldiers)
        {
            if (!s.Alive) continue;
            Vector2 feet = soldierFeet(s);
            if (box.HasPoint(feet) || box.HasPoint(feet - new Vector2(0, SoldierBodyHeight / 2f))) _ids.Add(s.Id);
        }
        foreach (var v in battle.Vehicles)
        {
            Vector2 feet = vehicleFeet(v);
            if (v.HasDriver && (box.HasPoint(feet) || box.HasPoint(feet - new Vector2(0, VehicleLift)))) _vehicles.Add(v.Index);
        }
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

    private static bool HitsVehicle(Vector2 point, Vector2 vehicleFeet, Vehicle v)
    {
        float k = v.Length / HealStation.HalfLength;   // küçük araçta daha küçük seçim alanı
        Vector2 d = point - (vehicleFeet - new Vector2(0, VehicleLift * k));
        float rx = VehiclePickX * k, ry = VehiclePickY * k;
        return (d.X * d.X) / (rx * rx) + (d.Y * d.Y) / (ry * ry) <= 1f;
    }
}
