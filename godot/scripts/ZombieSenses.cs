using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>Açık dünya zombisinin davranış durumu (v0.13). Arena dalga zombileri bunu kullanmaz.</summary>
public enum ZombieMind : byte { Wander, Investigate, Chase }

/// <summary>Ses olayı: kaynak ve duyulma yarıçapı (dünya birimi).</summary>
public readonly record struct Noise(Vector2 Position, float Radius, NoiseKind Kind);
public enum NoiseKind : byte { Rifle, Shotgun, Sniper, Grenade, Engine, Scream, Mine }

/// <summary>
/// v0.13 zombi zekâsı: görüş, ses ve üç durumlu davranış. Yalnızca açık dünyada (Map.County != null) çalışır;
/// arenada <see cref="UpdateZombies"/> eski agresif takibi uygular, böylece arena dengesi ve izleri değişmez.
/// Rastgelelik paylaşılan akıştan değil kimlik ve adım numarasından türetilir: sıra değişse de sonuç aynı kalır.
/// </summary>
public sealed partial class Battle
{
    // Görüş (karo): gündüz açık alan. Runner daha algılı, Tank daha az.
    public const float VisionNormal = 11 * T, VisionRunner = 13 * T, VisionTank = 9 * T, VisionScreamer = 10 * T;
    public const float CloseSense = 1.75f * T;          // arkadan da fark edilen yakınlık
    public const float VisionHalfAngle = 70f;           // derece: 140° görüş konisi
    public const int SenseInterval = 6;                 // algı 10 Hz (kimliğe göre kaydırılmış)
    public const int ChaseMemoryTicks = 60;             // görüşten çıkan hedef 1 sn sonra bırakılır

    // Ses yarıçapları (karo). Tasarım belgesindeki oranlar (araç < tüfek < patlama) korunarak ölçeklendi.
    public const float NoiseRifle = 24 * T, NoiseShotgun = 20 * T, NoiseSniper = 30 * T;
    public const float NoiseGrenade = 48 * T, NoiseEngine = 10 * T;
    public const int EngineNoiseInterval = 30;          // hareketli ambulans 0,5 sn'de bir ses üretir

    // Hareket ve süreler
    public const float WanderSpeedScale = 0.3f, InvestigateSpeedScale = 0.75f;
    public const float WanderRadius = 4 * T;
    public const float InvestigateTimeout = 25f;        // hedefe hiç varamazsa vazgeçme süresi
    public const float SearchTime = 3f;                 // varınca etrafa bakınma süresi
    // Sürü (v0.18): hedefi kendi gören zombi, takibe geçerken çevresindekileri aynı noktaya çeker
    public const float HerdRadius = 5 * T;
    public const int HerdCooldownTicks = 360;           // 6 sn; çekilen zombi de bu süre boyunca yayamaz
    private const float ArriveDistance = 0.7f * T;

    /// <summary>Bu adımda üretilen sesler (sunum ve testler için; her adım temizlenir).</summary>
    public readonly List<Noise> Noises = new();
    private readonly List<int> _heard = new();

    private bool OpenWorld => Map.County != null;

    public static float VisionRange(ZombieKind kind) => kind switch
    {
        ZombieKind.Runner => VisionRunner,
        ZombieKind.Tank => VisionTank,
        ZombieKind.Screamer => VisionScreamer,
        _ => VisionNormal,
    };

    public static float NoiseRadius(SoldierRole role) => role switch
    {
        SoldierRole.Shotgunner => NoiseShotgun,
        SoldierRole.Sniper => NoiseSniper,
        _ => NoiseRifle,
    };

    /// <summary>Durumsuz deterministik [0,1) sayı (kimlik, adım, tuz).</summary>
    private static float Hash(int id, long tick, int salt)
    {
        unchecked
        {
            uint h = (uint)id * 0x9E3779B1u ^ (uint)tick * 0x85EBCA77u ^ (uint)salt * 0xC2B2AE3Du;
            h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
            return (h >> 8) / 16777216f;
        }
    }

    /// <summary>
    /// Zombi bu noktayı görüyor mu: yakınlıkta her yön, uzakta koni ve menzil; binalar ve araçlar görüşü keser.
    /// Menzil gece kısalır, ışığı açık hedefte (lit) gündüzden biraz uzar (bkz. <see cref="VisionScale"/>).
    /// </summary>
    public bool Sees(Zombie z, Vector2 p, bool lit = false)
    {
        Vector2 delta = p - z.Position;
        float d = delta.Length();
        if (d > CloseSense)
        {
            if (d > VisionRange(z.Kind) * VisionScale(lit)) return false;
            Vector2 facing = new(Mathf.Cos(z.Facing), Mathf.Sin(z.Facing));
            if (facing.Dot(delta / d) < Mathf.Cos(Mathf.DegToRad(VisionHalfAngle))) return false;
        }
        return Map.ClearSight(z.Position, p) && !VehicleBlocks(z.Position, p);
    }

    /// <summary>Ses yayar: yarıçaptaki aktif ve seyrek zombiler kaynağa doğru araştırmaya geçer.</summary>
    internal void MakeNoise(Vector2 at, float radius, NoiseKind kind)
    {
        if (!OpenWorld) return;
        Noises.Add(new Noise(at, radius, kind));
        if (Population != null)
        {
            Population.Query(at, radius, _heard);
            foreach (int id in _heard)
                if (Population.BodyOf(id) is Zombie z) Alert(z, at);
            return;
        }
        float rr = radius * radius;
        foreach (var z in Zombies)
            if (z.Alive && z.Position.DistanceSquaredTo(at) <= rr) Alert(z, at);
    }

    private static void Alert(Zombie z, Vector2 at, bool force = false)
    {
        if (z.Mind == ZombieMind.Chase && !force) return;
        if (z.Mind != ZombieMind.Investigate || z.Goal != at) z.Waypoints.Clear();
        z.Mind = ZombieMind.Investigate;
        z.Goal = at;
        z.MindTimer = InvestigateTimeout;
        z.Searching = false;
        z.RepathTimer = 0f;
    }

    /// <summary>
    /// Sürü tetiklemesi. Yalnızca hedefi doğrudan gören zombiden çağrılır. Çekilenler araştırmaya geçer, takibe değil:
    /// hedefi kendileri görmeden yeni sürü başlatamazlar ve bekleme süreleri dolana kadar görseler de yaymazlar.
    /// </summary>
    private bool Herd(Zombie leader, Vector2 goal, float radius = HerdRadius, int cooldown = HerdCooldownTicks)
    {
        if (Tick < leader.HerdReadyTick) return false;
        leader.HerdReadyTick = Tick + cooldown;
        if (Population != null)
        {
            Population.Query(leader.Position, radius, _heard);
            foreach (int id in _heard) Pull(Population.Wake(id));
            return true;
        }
        foreach (var z in Zombies)
            if (z.Position.DistanceTo(leader.Position) <= radius) Pull(z);
        return true;

        void Pull(Zombie? z)
        {
            if (z == null || z == leader || !z.Alive || z.Mind == ZombieMind.Chase) return;
            Alert(z, goal);
            // Çığlıkçı yalnızca kendi çığlığının beklemesine uyar: çekilse de hedefi görünce hemen bağırır
            if (z.Kind != ZombieKind.Screamer) z.HerdReadyTick = Tick + HerdCooldownTicks;
        }
    }

    /// <summary>Görülen en yakın dışarıdaki asker; yoksa görülen en yakın mürettebatlı aracın sürücüsü.</summary>
    private Soldier? Perceive(Zombie z)
    {
        Soldier? best = null;
        float bestD = float.MaxValue;
        foreach (var s in Soldiers)
        {
            if (!s.Alive) continue;
            float d = z.Position.DistanceSquaredTo(s.Position);
            if (d < bestD && Sees(z, s.Position, LightActive(s))) { bestD = d; best = s; }
        }
        if (best != null) return best;
        // Dışarıda görünen asker yoksa mürettebatlı araç hedeftir: gövde hasar alır (bkz. VehicleSurvival)
        Vehicle? van = null;
        float vanD = float.MaxValue;
        foreach (var v in Vehicles)
        {
            if (v.Driver is not { Alive: true }) continue;
            float d = z.Position.DistanceSquaredTo(v.Position);
            if (d < vanD && Sees(z, v.Position, LightActive(v))) { vanD = d; van = v; }
        }
        return van?.Driver;
    }

    /// <summary>Açık dünya zombisinin bir adımı (fırlatma sonrası). Arenadaki agresif takip <see cref="Engage"/> ile ortak.</summary>
    private void UpdateMind(Zombie z, float dt)
    {
        if ((z.PopulationId + Tick) % SenseInterval == 0)
        {
            Soldier? seen = Perceive(z);
            if (seen != null)
            {
                Vector2 at = seen.Riding?.Position ?? seen.Position;
                if (z.Kind == ZombieKind.Screamer) Scream(z, at);
                else if (z.Mind != ZombieMind.Chase) Herd(z, at);
                z.Mind = ZombieMind.Chase;
                z.Target = seen;
                z.Goal = at;
                z.LastSeenTick = Tick;
                z.Searching = false;
            }
            else if (z.Mind == ZombieMind.Chase && Tick - z.LastSeenTick > ChaseMemoryTicks)
            {
                z.Target = null;
                Alert(z, z.Goal, force: true);       // son görülen konuma git
            }
        }

        switch (z.Mind)
        {
            case ZombieMind.Chase:
                if (z.Target is not { Alive: true } target || (target.Riding == null && !Soldiers.Contains(target)))
                {
                    z.Target = null;
                    Alert(z, z.Goal, force: true);
                    break;
                }
                float dist = target.Riding is Vehicle riding ? z.Position.DistanceTo(riding.Position) : z.Position.DistanceTo(target.Position);
                Engage(z, target, dist, dt, false);
                break;
            case ZombieMind.Investigate:
                Investigate(z, dt);
                break;
            default:
                Wander(z, dt);
                break;
        }
    }

    private void Investigate(Zombie z, float dt)
    {
        z.MindTimer -= dt;
        if (z.Searching || z.Position.DistanceTo(z.Goal) <= ArriveDistance)
        {
            // Vardı: kimseyi bulamazsa bakınır, sonra gezinmeye döner
            if (!z.Searching) { z.Searching = true; z.MindTimer = SearchTime; z.Waypoints.Clear(); }
            z.Facing += dt * 2.2f * (Hash(z.PopulationId, z.LastSeenTick, 3) < 0.5f ? 1f : -1f);
            if (z.MindTimer <= 0f) StartWander(z);
            return;
        }
        if (z.MindTimer <= 0f) { StartWander(z); return; }
        float speed = z.Stats.Speed * InvestigateSpeedScale;
        Vector2 before = z.Position;
        if (z.Position.DistanceTo(z.Goal) < 2.5f * T && Map.ClearSight(z.Position, z.Goal) && !BarricadeBetween(z.Position, z.Goal))
        {
            z.Waypoints.Clear();
            z.MoveToward(z.Goal, 0f, speed, dt);
        }
        else
        {
            z.RepathTimer -= dt;
            if (z.RepathTimer <= 0f || z.Waypoints.Count == 0)
            {
                z.RepathTimer = 1.2f + 0.6f * Hash(z.PopulationId, Tick, 1);
                PathTo(z, z.Goal);
                if (z.Waypoints.Count == 0) { z.Searching = true; z.MindTimer = SearchTime; return; }
            }
            z.FollowWaypoints(speed, dt);
        }
        HoldAtBarricade(z, before, dt);
        if (!Map.Walkable(z.Position)) z.Position = before;
    }

    private void StartWander(Zombie z)
    {
        z.Mind = ZombieMind.Wander;
        z.Searching = false;
        z.Home = z.Position;
        z.Goal = z.Position;
        z.MindTimer = 1f + 2f * Hash(z.PopulationId, Tick, 4);
        z.Waypoints.Clear();
    }

    /// <summary>Evinin 4 karo çevresinde düz görüşlü bir noktaya sakin yürüyüş, aralarda bekleme.</summary>
    private void Wander(Zombie z, float dt)
    {
        z.MindTimer -= dt;
        if (z.MindTimer <= 0f)
        {
            float angle = Hash(z.PopulationId, Tick, 5) * Mathf.Tau;
            float radius = Hash(z.PopulationId, Tick, 6) * WanderRadius;
            Vector2 goal = z.Home + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            z.Goal = Map.Walkable(goal) && Map.ClearSight(z.Position, goal) && !BarricadeBetween(z.Position, goal) ? goal : z.Position;
            z.MindTimer = 3f + 3f * Hash(z.PopulationId, Tick, 7);
        }
        Vector2 before = z.Position;
        z.MoveToward(z.Goal, 2f, z.Stats.Speed * WanderSpeedScale, dt);
        if (!Passable(z.Position)) { z.Position = before; z.Goal = before; }
    }

    private void PathTo(Zombie z, Vector2 goal)
    {
        List<Vector2I> path = ZombiePath(Map.WalkableCellOf(z.Position), Map.WalkableCellOf(goal));
        z.Waypoints.Clear();
        for (int i = 1; i < path.Count; i++) z.Waypoints.Add(CellCenter(path[i]));
        if (path.Count > 0) z.Waypoints.Add(goal);
    }
}
