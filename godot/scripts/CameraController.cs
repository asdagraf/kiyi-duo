using Godot;

namespace AshesOfOrder;

/// <summary>
/// WASD / ok tuşları, orta fare ve (Main üzerinden) Ctrl + sol tık sürükleme ile kaydırma,
/// tekerlekle fare imlecine sabitlenmiş yumuşak zoom.
/// </summary>
public partial class CameraController : Camera2D
{
    [Export] public float PanSpeed = 750f;      // ekran pikseli / sn
    [Export] public float MinZoom = 0.5f;
    [Export] public float MaxZoom = 2.0f;
    [Export] public float ZoomStep = 1.12f;
    [Export] public float ZoomSmoothing = 12f;  // büyüdükçe hızlı yaklaşır

    /// <summary>Kamera merkezinin kalabileceği alan (kanvas koordinatı).</summary>
    public Rect2 Bounds { get; set; } = new(-10000, -10000, 20000, 20000);

    public float WorldLimit { get; set; }
    internal void SetZoom(float z) { _targetZoom = z; Zoom = Vector2.One * z; }

    /// <summary>Ekran pikseli cinsinden fare hareketiyle kaydırır (Ctrl + sol tık sürükleme).</summary>
    public void PanScreen(Vector2 relative)
    {
        Position -= relative / Zoom.X;
        ClampToBounds();
    }

    /// <summary>True dönerse A ve S emir tuşudur ve kamerayı kaydırmaz (ok tuşları her zaman kaydırır).</summary>
    public System.Func<bool>? CommandKeys { get; set; }

    private float _targetZoom = 1f;
    private bool _dragging;

    public override void _Ready()
    {
        _targetZoom = Mathf.Clamp(Zoom.X, MinZoom, MaxZoom);
        Zoom = new Vector2(_targetZoom, _targetZoom);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }:
                _targetZoom = Mathf.Clamp(_targetZoom * ZoomStep, MinZoom, MaxZoom);
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }:
                _targetZoom = Mathf.Clamp(_targetZoom / ZoomStep, MinZoom, MaxZoom);
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } mb:
                _dragging = mb.Pressed;
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseMotion motion when _dragging:
                Position -= motion.Relative / Zoom.X;
                ClampToBounds();
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        var dir = Vector2.Zero;
        bool commands = CommandKeys?.Invoke() == true;
        if ((!commands && Input.IsKeyPressed(Key.A)) || Input.IsKeyPressed(Key.Left)) dir.X -= 1;
        if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) dir.X += 1;
        if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up)) dir.Y -= 1;
        if ((!commands && Input.IsKeyPressed(Key.S)) || Input.IsKeyPressed(Key.Down)) dir.Y += 1;
        if (dir != Vector2.Zero) Position += dir.Normalized() * PanSpeed * (WorldLimit > 0 && Input.IsKeyPressed(Key.Shift) ? 5 : 1) * dt / Zoom.X;

        float z0 = Zoom.X;
        if (!Mathf.IsEqualApprox(z0, _targetZoom))
        {
            float z1 = Mathf.Lerp(z0, _targetZoom, 1f - Mathf.Exp(-ZoomSmoothing * dt));
            if (Mathf.Abs(z1 - _targetZoom) < 0.001f) z1 = _targetZoom;
            // İmlecin altındaki dünya noktası zoom sırasında yerinde kalsın
            Viewport vp = GetViewport();
            Vector2 fromCenter = vp.GetMousePosition() - vp.GetVisibleRect().Size / 2f;
            Vector2 anchor = Position + fromCenter / z0;
            Zoom = new Vector2(z1, z1);
            Position = anchor - fromCenter / z1;
        }

        ClampToBounds();
    }

    private void ClampToBounds()
    {
        if (WorldLimit > 0)
        {
            var pos = IsoMath.CanvasToWorld(Position).Clamp(Vector2.Zero, Vector2.One * (WorldLimit - .01f));
            Position = IsoMath.Iso(pos);
            return;
        }
        Position = new Vector2(
            Mathf.Clamp(Position.X, Bounds.Position.X, Bounds.End.X),
            Mathf.Clamp(Position.Y, Bounds.Position.Y, Bounds.End.Y));
    }
}
