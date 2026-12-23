using System;
using System.Collections.Generic;
using Godot;

namespace AshesOfOrder;

public enum OrderKind { Move, Drag, EndDrag, ToggleBoard, Drive, Steer, Grenade, MoveUnits }

// Hedef komut verildiği anda dünya koordinatına çevrilir. Kamera daha sonra kayabilir.
// MoveUnits, emir anındaki seçili asker kimliklerinin kopyasını taşır: tekrar oynatmada seçim durumuna bağlı kalmaz.
public readonly record struct BattleOrder(OrderKind Kind, Vector2 Target = default, int[]? Units = null)
{
    public static BattleOrder MoveUnits(IEnumerable<int> ids, Vector2 target) =>
        new(OrderKind.MoveUnits, target, [.. ids]);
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
                case OrderKind.Drive: battle.DriveAmbulance(order.Target, true); break;
                case OrderKind.Steer: battle.DriveAmbulance(order.Target, false); break;
                case OrderKind.Grenade: battle.ThrowGrenade(order.Target); break;
                case OrderKind.MoveUnits: battle.CommandUnits(order.Units ?? [], order.Target); break;
                default: throw new ArgumentOutOfRangeException(nameof(order));
            }
        }
    }

    internal void Clear() => _orders.Clear();
}
