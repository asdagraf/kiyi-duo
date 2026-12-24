using System;
using System.Collections.Generic;
using Godot;

namespace AshesOfOrder;

/// <summary>
/// Harici ses dosyası kullanmayan prosedürel ses: AudioStreamGenerator'a her karede kısa, yumuşak
/// sentetik efektler (ateş, isabet, çarpma, ölüm, asker ısırılması) karıştırılır. Muted ile kapanır.
/// </summary>
public partial class SynthAudio : Node
{
    public enum Sfx { Shot, Hit, Ram, Death, SoldierHit, Shotgun, Sniper, Pickup, Explosion, Throw, Scream }

    private const float MixRate = 22050f;
    private const int MaxVoices = 16;
    private const float MasterGain = 0.55f;

    private struct Voice
    {
        public Sfx Kind;
        public float Time, Duration, Pitch, Gain, Phase, Noise;
    }

    private readonly List<Voice> _voices = new();
    private Random _rng = new(0);
    public void SetSeed(int seed) => _rng = new Random(seed);
    private readonly AudioStreamGenerator _stream = new() { MixRate = MixRate, BufferLength = 0.1f };
    private readonly ulong[] _nextVoice = new ulong[Enum.GetValues<Sfx>().Length];
    private AudioStreamPlayer? _player;
    private bool _closing;
    private AudioStreamGeneratorPlayback? _playback;
    private Vector2[] _buffer = Array.Empty<Vector2>();

    public bool Muted { get; private set; }

    public override void _Ready()
    {
        if (AudioServer.GetDriverName() == "Dummy") return;
        _player = new AudioStreamPlayer
        {
            Stream = _stream,
            VolumeDb = -4f,
        };
        AddChild(_player);
        // İlk CoreAudio açılışının maliyetini ilk çatışmadan önce karşıla.
        _player.Play();
        _playback = (AudioStreamGeneratorPlayback)_player.GetStreamPlayback();
    }

    // Ses sunucusu Stop isteğini miks sırasında işler. Normal pencere kapanışında
    // nesneler serbest bırakılmadan önce bu işlemin tamamlanmasına zaman tanı.
    public void StopPlayback()
    {
        _closing = true;
        _voices.Clear();
        _player?.Stop();
        _playback?.Dispose();
        _playback = null;
    }

    public override void _ExitTree()
    {
        // Sahne yenilemesi sırasında ses sunucusunu ayır, .NET sonlandırıcısını bekleme.
        StopPlayback();
        if (_player != null) _player.Stream = null;
        _stream.Dispose();
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        _voices.Clear();
    }

    private void Play(Sfx kind, float strength = 1f)
    {
        if (Muted || _closing || _player == null) return;
        // Aynı gerçek zaman aralığında çok sayıda tick çalışabilir.
        ulong now = Time.GetTicksMsec();
        if (now < _nextVoice[(int)kind]) return;
        _nextVoice[(int)kind] = now + (kind is Sfx.Hit or Sfx.Death ? 55UL : 30UL);
        if (_voices.Count >= MaxVoices) _voices.RemoveAt(0);
        float pitch = 0.9f + (float)_rng.NextDouble() * 0.2f;
        (float dur, float gain) = kind switch
        {
            Sfx.Shot => (0.08f, 0.20f),
            Sfx.Hit => (0.08f, 0.13f),
            Sfx.Ram => (0.28f, 0.30f + 0.15f * strength),
            Sfx.Death => (0.14f, 0.12f),
            Sfx.Shotgun => (0.16f, 0.24f),
            Sfx.Sniper => (0.22f, 0.22f),
            Sfx.Pickup => (0.30f, 0.11f),
            Sfx.Explosion => (0.75f, 0.42f),
            Sfx.Throw => (0.16f, 0.05f),
            Sfx.Scream => (0.70f, 0.16f),
            _ => (0.10f, 0.09f),
        };
        _voices.Add(new Voice { Kind = kind, Duration = dur, Gain = gain, Pitch = pitch });
    }

    /// <summary>Battle olaylarını sese çevirir (aynı adımdaki tekrarlar seyreltilir).</summary>
    public void Consume(List<BattleEvent> events)
    {
        int shots = 0, hits = 0;
        foreach (BattleEvent e in events)
        {
            switch (e.Kind)
            {
                case BattleEventKind.Shot:
                    if (shots++ >= 3) break;
                    Play((SoldierRole)(int)e.Strength switch
                    {
                        SoldierRole.Shotgunner => Sfx.Shotgun,
                        SoldierRole.Sniper => Sfx.Sniper,
                        _ => Sfx.Shot,
                    });
                    break;
                case BattleEventKind.CratePicked: Play(Sfx.Pickup); break;
                case BattleEventKind.LootPicked or BattleEventKind.MedkitUsed or BattleEventKind.GearGiven: Play(Sfx.Pickup); break;
                case BattleEventKind.GearDropped: Play(Sfx.Throw); break;
                case BattleEventKind.GrenadeThrown: Play(Sfx.Throw); break;
                case BattleEventKind.GrenadeExploded or BattleEventKind.MineExploded: Play(Sfx.Explosion); break;
                case BattleEventKind.FortPlaced: Play(Sfx.Throw); break;
                case BattleEventKind.BarricadeHit: Play(Sfx.Ram, 0.1f); break;
                case BattleEventKind.BarricadeBroken: Play(Sfx.Ram, 1f); break;
                case BattleEventKind.BulletHit: if (hits++ < 2) Play(Sfx.Hit); break;
                case BattleEventKind.Ram: Play(Sfx.Ram, e.Strength); break;
                case BattleEventKind.ZombieDied: Play(Sfx.Death); break;
                case BattleEventKind.SoldierHit: Play(Sfx.SoldierHit); break;
                case BattleEventKind.Scream: Play(Sfx.Scream); break;
                case BattleEventKind.VehicleHit: Play(Sfx.Ram, 0.15f); break;
                case BattleEventKind.VehicleBroken: Play(Sfx.Ram, 1f); break;
            }
        }
    }

    public override void _Process(double delta)
    {
        if (_playback == null) return;
        int frames = _playback.GetFramesAvailable();
        if (frames <= 0) return;
        if (_buffer.Length != frames) _buffer = new Vector2[frames];

        const float dt = 1f / MixRate;
        for (int f = 0; f < frames; f++)
        {
            float sample = 0f;
            for (int i = _voices.Count - 1; i >= 0; i--)
            {
                Voice v = _voices[i];
                sample += Sample(ref v) * v.Gain;
                v.Time += dt;
                if (v.Time >= v.Duration) _voices.RemoveAt(i);
                else _voices[i] = v;
            }
            float s = Mathf.Tanh(sample * MasterGain * 1.5f);   // yumuşak sınırlama
            _buffer[f] = new Vector2(s, s);
        }
        _playback.PushBuffer(_buffer);
    }

    private float Sample(ref Voice v)
    {
        float t = v.Time;
        float white = (float)_rng.NextDouble() * 2f - 1f;
        switch (v.Kind)
        {
            case Sfx.Shot:
            {
                // Boğuk patlama: alçak geçirilmiş gürültü + kısa alçak "tok"
                v.Noise += (white - v.Noise) * 0.35f;
                float thump = Osc(ref v, 120f * v.Pitch * (1f - 2.5f * t));
                return v.Noise * Mathf.Exp(-t * 60f) + 0.6f * thump * Mathf.Exp(-t * 45f);
            }
            case Sfx.Hit:
            {
                // Hızla düşen perdeli yumuşak "tık"
                float tone = Osc(ref v, Mathf.Lerp(420f, 170f, t / v.Duration) * v.Pitch);
                return tone * Mathf.Exp(-t * 40f) + 0.25f * white * Mathf.Exp(-t * 90f);
            }
            case Sfx.Ram:
            {
                // Derin gümleme + kalın gürültü
                v.Noise += (white - v.Noise) * 0.12f;
                float boom = Osc(ref v, Mathf.Lerp(85f, 45f, t / v.Duration) * v.Pitch);
                return 1.4f * v.Noise * Mathf.Exp(-t * 13f) + boom * Mathf.Exp(-t * 10f);
            }
            case Sfx.Shotgun:
            {
                // Kalın, kısa gümbürtü
                v.Noise += (white - v.Noise) * 0.22f;
                float thump = Osc(ref v, 95f * v.Pitch * (1f - 2f * t));
                return 1.2f * v.Noise * Mathf.Exp(-t * 28f) + 0.7f * thump * Mathf.Exp(-t * 30f);
            }
            case Sfx.Sniper:
            {
                // Keskin çatırtı + uzun, alçak kuyruk
                v.Noise += (white - v.Noise) * 0.6f;
                float tail = Osc(ref v, 70f * v.Pitch);
                return v.Noise * Mathf.Exp(-t * 80f) + 0.5f * tail * Mathf.Exp(-t * 12f);
            }
            case Sfx.Pickup:
            {
                // Yumuşak iki notalı yükselen çan
                float f = (t < v.Duration * 0.4f ? 660f : 990f) * v.Pitch;
                float env = Mathf.Sin(Mathf.Pi * Mathf.Min(1f, t / v.Duration)) * Mathf.Exp(-t * 4f);
                return Osc(ref v, f) * env;
            }
            case Sfx.Explosion:
            {
                // Tok, yumuşak patlama: alçak gümleme + koyu gürültü, sert tepe yok
                v.Noise += (white - v.Noise) * 0.07f;
                float boom = Osc(ref v, Mathf.Lerp(58f, 30f, t / v.Duration) * v.Pitch);
                float attack = Mathf.Min(1f, t / 0.008f);
                return attack * (1.1f * boom * Mathf.Exp(-t * 5f) + 2.2f * v.Noise * Mathf.Exp(-t * 6.5f));
            }
            case Sfx.Throw:
            {
                v.Noise += (white - v.Noise) * 0.3f;
                return v.Noise * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, t / v.Duration));
            }
            case Sfx.Scream:
            {
                // Yükselip düşen, titreyen boğuk çığlık
                float u = t / v.Duration;
                float f = (520f + 380f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, u * 1.3f)) + 35f * Mathf.Sin(t * 190f)) * v.Pitch;
                v.Noise += (white - v.Noise) * 0.45f;
                return (0.7f * Osc(ref v, f) + 0.5f * v.Noise) * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, u));
            }
            case Sfx.Death:
            {
                float tone = Osc(ref v, Mathf.Lerp(150f, 70f, t / v.Duration) * v.Pitch);
                v.Noise += (white - v.Noise) * 0.2f;
                return tone * Mathf.Exp(-t * 22f) + 0.5f * v.Noise * Mathf.Exp(-t * 30f);
            }
            default:
            {
                float tone = Osc(ref v, Mathf.Lerp(240f, 150f, t / v.Duration) * v.Pitch);
                return tone * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, t / v.Duration));
            }
        }
    }

    private static float Osc(ref Voice v, float freq)
    {
        v.Phase += freq / MixRate;
        if (v.Phase > 1f) v.Phase -= 1f;
        return Mathf.Sin(v.Phase * Mathf.Tau);
    }
}
