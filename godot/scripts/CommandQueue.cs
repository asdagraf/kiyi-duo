using System;
using System.Collections.Generic;
using Godot;

namespace AshesOfOrder;

public enum OrderKind { Move, Drag, EndDrag, ToggleBoard, Drive, Steer, Grenade, MoveUnits, Board, Stop, AttackMove, SetStance, Lights, PlaceBarricade, PlaceMine, UseMedkit, GiveItem }

// Hedef komut verildiği anda dünya koordinatına çevrilir. Kamera daha sonra kayabilir.
// MoveUnits, emir anındaki seçili asker kimliklerinin kopyasını taşır: tekrar oynatmada seçim durumuna bağlı kalmaz.
// Vehicles: Drive/Steer/Board için araç kimlikleri (Battle.Vehicles sırası); Drive/Steer'de null ise ambulans.
// Value: SetStance için FireStance, GiveItem için ItemKind değeri.
public readonly record struct BattleOrder(OrderKind Kind, Vector2 Target = default, int[]? Units = null, int[]? Vehicles = null, int Value = 0)
{
    /// <summary>S: seçili askerler ve araçlar mevcut hareketini bırakıp yerinde durur.</summary>
    public static BattleOrder Stop(IEnumerable<int> soldiers, IEnumerable<int> vehicles) =>
        new(OrderKind.Stop, default, [.. soldiers], [.. vehicles]);
    /// <summary>A + tık: seçili askerler hedefe yürür, ateş edebilecekleri hedef varken durup çatışır.</summary>
    public static BattleOrder AttackMove(IEnumerable<int> soldiers, Vector2 target) =>
        new(OrderKind.AttackMove, target, [.. soldiers]);
    /// <summary>L: seçili askerlerin feneri ve araçların farı (Value 1 açık, 0 kapalı).</summary>
    public static BattleOrder Lights(IEnumerable<int> soldiers, IEnumerable<int> vehicles, bool on) =>
        new(OrderKind.Lights, default, [.. soldiers], [.. vehicles], on ? 1 : 0);
    /// <summary>B / T + tık: verilen askerlerden en yakını hedef karoya barikat veya mayın kurar.</summary>
    public static BattleOrder Fortify(FortKind kind, IEnumerable<int> soldiers, Vector2 target) =>
        new(kind == FortKind.Barricade ? OrderKind.PlaceBarricade : OrderKind.PlaceMine, target, [.. soldiers]);
    /// <summary>Q (açık dünya): verilen askerlerden bombası olan ve hedefe en yakın olanı atar. Units null ise herkes (arena).</summary>
    public static BattleOrder Throw(IEnumerable<int> soldiers, Vector2 target) =>
        new(OrderKind.Grenade, target, [.. soldiers]);
    /// <summary>K: verilen askerler kendi ilk yardım kitini kullanır.</summary>
    public static BattleOrder Medkit(IEnumerable<int> soldiers) =>
        new(OrderKind.UseMedkit, default, [.. soldiers]);
    /// <summary>Envanter paneli: from askeri to askerine bir tıklık eşya (veya bir şarjör mermi) verir.</summary>
    public static BattleOrder Give(int from, int to, ItemKind kind) =>
        new(OrderKind.GiveItem, default, [from, to], null, (int)kind);
    public static BattleOrder SetStance(IEnumerable<int> soldiers, FireStance stance) =>
        new(OrderKind.SetStance, default, [.. soldiers], null, (int)stance);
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
                case OrderKind.Grenade: battle.ThrowGrenade(order.Target, order.Units); break;
                case OrderKind.MoveUnits: battle.CommandUnits(order.Units ?? [], order.Target); break;
                case OrderKind.Stop: battle.StopUnits(order.Units ?? [], order.Vehicles ?? []); break;
                case OrderKind.AttackMove: battle.CommandUnits(order.Units ?? [], order.Target, attack: true); break;
                case OrderKind.Lights: battle.SetLights(order.Units ?? [], order.Vehicles ?? [], order.Value != 0); break;
                case OrderKind.PlaceBarricade: battle.PlaceFort(FortKind.Barricade, order.Units ?? [], order.Target); break;
                case OrderKind.PlaceMine: battle.PlaceFort(FortKind.Mine, order.Units ?? [], order.Target); break;
                case OrderKind.UseMedkit: battle.UseMedkit(order.Units ?? []); break;
                case OrderKind.GiveItem: if (order.Units is { Length: 2 } pair) battle.Transfer(pair[0], pair[1], (ItemKind)order.Value); break;
                case OrderKind.SetStance: battle.SetStance(order.Units ?? [], (FireStance)order.Value); break;
                default: throw new ArgumentOutOfRangeException(nameof(order));
            }
        }
    }

    internal void Clear() => _orders.Clear();

    /// <summary>Bekleyen emirler (adım, sıra numarası) ve sonraki sıra numarası: kayıtta aynen saklanır.</summary>
    internal (List<(BattleOrder Order, long Tick, long Sequence)> Pending, long NextSequence) Export()
    {
        var list = new List<(BattleOrder, long, long)>();
        foreach (var (order, key) in _orders.UnorderedItems) list.Add((order, key.Tick, key.Sequence));
        list.Sort((a, b) => a.Item2 != b.Item2 ? a.Item2.CompareTo(b.Item2) : a.Item3.CompareTo(b.Item3));
        return (list, _nextSequence);
    }

    internal void Import(IEnumerable<(BattleOrder Order, long Tick, long Sequence)> pending, long nextSequence)
    {
        _orders.Clear();
        foreach (var (order, tick, sequence) in pending) _orders.Enqueue(order, (tick, sequence));
        _nextSequence = nextSequence;
    }
}
