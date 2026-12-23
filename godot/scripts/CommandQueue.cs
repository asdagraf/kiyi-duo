using System;
using System.Collections.Generic;
using Godot;

namespace AshesOfOrder;

public enum OrderKind { Move, Drag, EndDrag, ToggleBoard, Drive, Steer, Grenade, MoveUnits, Board }

// Hedef komut verildiği anda dünya koordinatına çevrilir. Kamera daha sonra kayabilir.
// MoveUnits, emir anındaki seçili asker kimliklerinin kopyasını taşır: tekrar oynatmada seçim durumuna bağlı kalmaz.
// Vehicles: Drive/Steer/Board için araç kimlikleri (Battle.Vehicles sırası); Drive/Steer'de null ise ambulans.
public readonly record struct BattleOrder(OrderKind Kind, Vector2 Target = default, int[]? Units = null, int[]? Vehicles = null)
{
    public static BattleOrder MoveUnits(IEnumerable<int> ids, Vector2 target) =>
        new(OrderKind.MoveUnits, target, [.. ids]);
    public static BattleOrder DriveVehicles(IEnumerable<int> vehicles, Vector2 target, bool steer = false) =>
        new(steer ? OrderKind.Steer : OrderKind.Drive, target, null, [.. vehicles]);
    /// <summary>E (açık dünya): seçili mürettebatlı araçlar boşalır; yoksa seçili (veya yakındaki) askerler en yakın boş koltuğa biner.</summary>
    public static BattleOrder Board(IEnumerable<int> soldiers, IEnumerable<int> vehicles) =>
        new(OrderKind.Board, default, [.. soldiers], [.. vehicles]);
}

/// <summary>Aynı tick içindeki sıra dahil olmak üzere emir sırası korunur.</summary>
public sealed class CommandQueue
{
    private readonly PriorityQueue<BattleOrder, (long Tick, long Sequence)> _orders = new();
    private long _nextSequence;
    public int Count => _orders.Count;

    internal void Enqueue(long tick, BattleOrder order) =>
        _orders.Enqueue(order, (tick, _nextSequence++));

    internal void Apply(long tick, Battle battle)
    {
        while (_orders.TryPeek(out var order, out var key) && key.Tick == tick)
        {
            _orders.Dequeue();
            switch (order.Kind)
            {
                case OrderKind.Move: battle.CommandMove(order.Target); break;
                case OrderKind.Drag: battle.DragTo(order.Target); break;
                case OrderKind.EndDrag: battle.EndDrag(order.Target); break;
                case OrderKind.ToggleBoard: battle.ToggleBoard(); break;
                case OrderKind.Drive: battle.DriveVehicles(order.Vehicles, order.Target, true); break;
                case OrderKind.Steer: battle.DriveVehicles(order.Vehicles, order.Target, false); break;
                case OrderKind.Board: battle.BoardUnits(order.Units ?? [], order.Vehicles ?? []); break;
                case OrderKind.Grenade: battle.ThrowGrenade(order.Target); break;
                case OrderKind.MoveUnits: battle.CommandUnits(order.Units ?? [], order.Target); break;
                default: throw new ArgumentOutOfRangeException(nameof(order));
            }
        }
    }

    internal void Clear() => _orders.Clear();
}
