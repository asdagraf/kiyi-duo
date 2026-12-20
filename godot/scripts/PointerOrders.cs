using Godot;

namespace AshesOfOrder;

/// <summary>Tek bir basışın taktiksel duraklatmada yüzlerce rota üretmesini önler.</summary>
public sealed class PointerOrders
{
    private sealed class Gesture(OrderKind kind)
    {
        public bool Held;
        private Vector2 _target;
        private bool _dragged;

        public void Begin(Battle battle, Vector2 target, bool paused)
        {
            _target = target;
            Held = true;
            _dragged = false;
            if (!paused) battle.Queue(new(kind, target));
        }

        public void Move(Battle battle, Vector2 target, bool paused)
        {
            if (!Held || _target.IsEqualApprox(target)) return;
            _target = target;
            if (paused) return;
            _dragged = true;
            battle.Queue(new(kind == OrderKind.Move ? OrderKind.Drag : OrderKind.Steer, target));
        }

        public void Finish(Battle battle, bool paused)
        {
            if (!Held) return;
            Held = false;
            if (paused) battle.Queue(new(kind, _target));
            else if (_dragged && kind == OrderKind.Move) battle.Queue(new(OrderKind.EndDrag, _target));
        }
    }

    private readonly Gesture _move = new(OrderKind.Move);
    private readonly Gesture _drive = new(OrderKind.Drive);
    public Vector2? MoveTarget { get; private set; }
    public Vector2? DriveTarget { get; private set; }

    public void Begin(Battle battle, MouseButton button, Vector2 target, bool paused)
    {
        if (button == MouseButton.Left)
        {
            _move.Begin(battle, target, paused);
            MoveTarget = target;
        }
        else if (button == MouseButton.Right)
        {
            _drive.Begin(battle, target, paused);
            DriveTarget = target;
        }
    }

    public void Motion(Battle battle, Vector2 target, bool paused)
    {
        if (_move.Held) MoveTarget = target;
        if (_drive.Held) DriveTarget = target;
        _move.Move(battle, target, paused);
        _drive.Move(battle, target, paused);
    }

    public void Release(Battle battle, MouseButton button, bool paused)
    {
        if (button == MouseButton.Left) _move.Finish(battle, paused);
        if (button == MouseButton.Right) _drive.Finish(battle, paused);
    }

    public void Finish(Battle battle, bool paused)
    {
        _move.Finish(battle, paused);
        _drive.Finish(battle, paused);
    }

    public void ClearMarkers() => MoveTarget = DriveTarget = null;
}
