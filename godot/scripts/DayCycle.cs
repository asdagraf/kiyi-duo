using Godot;

namespace AshesOfOrder;

public enum DayPhase : byte { Dawn, Day, Dusk, Night }

/// <summary>
/// v0.16 açık dünya gece-gündüz döngüsü. Saat yalnızca simülasyon adımından türetilir (Tick), böylece kare hızı ve
/// zaman çarpanından bağımsız, tekrar oynatmada aynıdır. Arenada döngü kapalıdır: her zaman gündüz, karanlık 0.
/// </summary>
public sealed partial class Battle
{
    /// <summary>1× hızda bir oyun günü (gerçek saniye). GAME_DESIGN zaman modelindeki 12 dakika önerisi.</summary>
    public const double DayLengthSeconds = 720.0;
    public const float DefaultStartHour = 7f;
    public const float DawnStart = 5f, DayStart = 7f, DuskStart = 18f, NightStart = 20f;

    /// <summary>Karanlıkta ışıksız hedefin görülme mesafesi çarpanı; ışığı açık hedefte çarpan.</summary>
    public const float NightVisionScale = 0.6f, LitVisionScale = 1.15f;

    public bool DayNight { get; private set; }
    private float _startHour = DefaultStartHour;

    /// <summary>Açık dünyada döngüyü açar. Testler başlangıç saatini değiştirebilir.</summary>
    public void UseDayNight(float startHour = DefaultStartHour)
    {
        DayNight = true;
        _startHour = startHour;
    }

    /// <summary>Gün başından beri oyun saniyesi (başlangıç saati dahil).</summary>
    public double GameSeconds => _startHour * 3600.0 + Tick * (double)SimulationClock.StepSeconds * (86400.0 / DayLengthSeconds);
    public int Day => DayNight ? 1 + (int)(GameSeconds / 86400.0) : 1;
    /// <summary>Günün saati [0, 24).</summary>
    public float Hour => DayNight ? (float)(GameSeconds % 86400.0 / 3600.0) : 12f;

    public DayPhase Phase
    {
        get
        {
            if (!DayNight) return DayPhase.Day;
            float h = Hour;
            return h < DawnStart ? DayPhase.Night : h < DayStart ? DayPhase.Dawn : h < DuskStart ? DayPhase.Day : h < NightStart ? DayPhase.Dusk : DayPhase.Night;
        }
    }

    /// <summary>0 tam gündüz, 1 tam gece; şafak ve alacakaranlıkta yumuşak geçiş.</summary>
    public float Darkness
    {
        get
        {
            if (!DayNight) return 0f;
            float h = Hour;
            return Phase switch
            {
                DayPhase.Day => 0f,
                DayPhase.Night => 1f,
                DayPhase.Dawn => 1f - Mathf.SmoothStep(0f, 1f, (h - DawnStart) / (DayStart - DawnStart)),
                _ => Mathf.SmoothStep(0f, 1f, (h - DuskStart) / (NightStart - DuskStart)),
            };
        }
    }

    /// <summary>Zombinin görüş menzili çarpanı: gündüz 1; gece ışıksız hedefte 0,6, ışığı açık hedefte 1,15.</summary>
    public float VisionScale(bool lit)
    {
        float d = Darkness;
        return lit ? Mathf.Max(Mathf.Lerp(1f, NightVisionScale, d), Mathf.Lerp(1f, LitVisionScale, d)) : Mathf.Lerp(1f, NightVisionScale, d);
    }

    /// <summary>Işık karanlıkta yanıyor mu (gündüz ışığın etkisi ve çizimi yok).</summary>
    public bool LightActive(Soldier s) => Darkness > 0f && s.LightOn && s.Riding == null && s.Alive;
    public bool LightActive(Vehicle v) => Darkness > 0f && v.LightsOn && v.HasDriver;

    /// <summary>L: seçili askerlerin feneri ve seçili araçların farı açılır / kapanır.</summary>
    public void SetLights(System.Collections.Generic.IReadOnlyCollection<int> soldierIds, System.Collections.Generic.IReadOnlyCollection<int> vehicleIds, bool on)
    {
        foreach (var s in Soldiers) if (Contains(soldierIds, s.Id)) s.LightOn = on;
        foreach (int id in vehicleIds)
            if (id >= 0 && id < Vehicles.Count) Vehicles[id].LightsOn = on;
    }

    public static string PhaseName(DayPhase phase) => phase switch
    {
        DayPhase.Dawn => "Şafak",
        DayPhase.Dusk => "Alacakaranlık",
        DayPhase.Night => "Gece",
        _ => "Gündüz",
    };
}
