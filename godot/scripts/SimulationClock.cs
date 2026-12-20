using System;

namespace AshesOfOrder;

/// <summary>Gerçek saniyeyi sabit adımlara çevirir. Kamera ve UI bu saati kullanmaz.</summary>
public sealed class SimulationClock
{
    public const int Hz = 60;
    public const float StepSeconds = 1f / Hz;
    public const int MaxStepsPerFrame = 32;
    public const int MaxBacklog = Hz * 8;
    private double _credit;

    public int Speed { get; private set; } = 1;
    public bool TacticalPause { get; private set; }
    public bool MenuOpen { get; private set; }
    public bool Finished { get; private set; }
    public bool Paused => MenuOpen || TacticalPause;
    public bool CanOrder => !MenuOpen && !Finished;
    public long DiscardedTicks { get; private set; }
    public int Backlog => (int)_credit;
    public float Alpha => Finished ? 1f : (float)Math.Min(1, _credit);

    public void SetSpeed(int speed)
    {
        if (speed is not (1 or 2 or 4 or 8)) throw new ArgumentOutOfRangeException(nameof(speed));
        if (CanOrder) Speed = speed;
    }

    public void ToggleTactical()
    {
        if (CanOrder) TacticalPause = !TacticalPause;
    }

    // Menü, alttaki taktiksel duraklatmayı ve seçilen hızı değiştirmez.
    public void ToggleMenu()
    {
        if (!Finished) MenuOpen = !MenuOpen;
    }

    /// <summary>Adım false dönerse oyun biter. Sınır aşımında zaman kırpılır, emir/tick kimliği atlanmaz.</summary>
    public int Advance(double realSeconds, Func<bool> step)
    {
        if (Paused || Finished) return 0;
        if (!double.IsFinite(realSeconds) || realSeconds < 0) throw new ArgumentOutOfRangeException(nameof(realSeconds));
        _credit += realSeconds * Hz * Speed;
        int count = 0;
        while (_credit + 1e-9 >= 1 && count < MaxStepsPerFrame)
        {
            _credit = Math.Max(0, _credit - 1);
            count++;
            if (!step())
            {
                Finished = true;
                _credit = 0;
                break;
            }
        }
        if (_credit >= MaxBacklog + 1)
        {
            long excess = (long)_credit - MaxBacklog;
            DiscardedTicks += excess;
            _credit -= excess;
        }
        return count;
    }
}
