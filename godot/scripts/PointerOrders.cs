using System.Linq;
using Godot;

namespace AshesOfOrder;

/// <summary>
/// Sağ tık emirleri: yalnızca seçili askerlere (MoveUnits) ve seçili sürücülü ambulansa (Drive/Steer) gider.
/// Basışta tek emir, sürüklemede ambulans hedefi kısıtlı aralıkla izlenir, bırakışta askerler son noktaya yönelir.
/// Taktiksel duraklatmada tek basış yüzlerce rota üretmez: emir bırakışta (son hedefle) bir kez kuyruğa girer.
/// Seçilen kimlikler basış anında kopyalanır; sonradan değişen seçim bu emri etkilemez.
/// </summary>
public sealed class PointerOrders
{
    private bool _held;
    private bool _dragged;
    private Vector2 _target;
    private int[] _ids = [];
    private int[] _vehicles = [];

    public Vector2? MoveTarget { get; private set; }
    public Vector2? DriveTarget { get; private set; }
    public bool Held => _held;

    /// <summary>Sağ tık basıldı. Seçimde emir alabilecek birim yoksa false.</summary>
    public bool Begin(Battle battle, Vector2 target, bool paused, UnitSelection selection)
    {
        _ids = [.. selection.SelectedSoldierIds];
        _vehicles = [.. selection.SelectedVehicleIds.Where(i => i < battle.Vehicles.Count && battle.Vehicles[i].HasDriver)];
        if (_ids.Length == 0 && _vehicles.Length == 0) return false;
        _held = true;
        _dragged = false;
        _target = target;
        UpdateMarkers();
        if (!paused) Issue(battle, target);
        return true;
    }

    public void Motion(Battle battle, Vector2 target, bool paused)
    {
        if (!_held || _target.IsEqualApprox(target)) return;
        _target = target;
        UpdateMarkers();
        if (paused) return;
        _dragged = true;
        if (_vehicles.Length > 0) battle.Queue(BattleOrder.DriveVehicles(_vehicles, target, steer: true));
    }

    public void Release(Battle battle, MouseButton button, bool paused)
    {
        if (button == MouseButton.Right) Finish(battle, paused);
    }

    public void Finish(Battle battle, bool paused)
    {
        if (!_held) return;
        _held = false;
        if (paused || _dragged) Issue(battle, _target);
    }

    private void Issue(Battle battle, Vector2 target)
    {
        if (_ids.Length > 0) battle.Queue(BattleOrder.MoveUnits(_ids, target));
        if (_vehicles.Length > 0) battle.Queue(BattleOrder.DriveVehicles(_vehicles, target));
    }

    private void UpdateMarkers()
    {
        if (_ids.Length > 0) MoveTarget = _target;
        if (_vehicles.Length > 0) DriveTarget = _target;
    }

    public void ClearMarkers() => MoveTarget = DriveTarget = null;
}
