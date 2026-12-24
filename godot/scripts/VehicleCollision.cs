using System;
using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// Açık dünyada araç-araç çarpışması ve çakışmasız yerleşim. Her araç <see cref="Vehicle.Body"/> yarıçaplı dairedir.
/// Araçlar sırayla hareket eder ve her hareket diğerlerinin güncel konumuna göre düzeltilir. Duran araç rotada geçici
/// engeldir; gövdesi ateş ve görüş hattını da keser.
/// </summary>
public sealed partial class Battle
{
    private const float VehicleSkin = 0.02f;           // büyük koordinatlarda float yuvarlaması için pay
    private const float VehicleSeparationSpeed = 90f;  // önceden üst üste binmiş araçların ayrılma hızı
    private const float BlockedProgress = 0.05f;       // istenen adımın bu oranından azı "tıkandı" sayılır
    private const float ParkedSpeed = 1f;
    private const int YieldTicks = 90;                 // karşılaşmada yol verme süresi (1,5 sn)
    private const int MaxBlockedTicks = 30;            // yeni rotayla da ilerleyemeyen araç durur

    /// <summary>İki aracın merkezleri arasında izin verilen en kısa mesafe.</summary>
    public static float MinVehicleDistance(Vehicle a, Vehicle b) => a.Body + b.Body;

    /// <summary>Aracın bu adımdaki hareketini diğer araçlara göre düzeltir: temasta kayar, önü tıkalıysa çevresinden dolaşır.</summary>
    private void ResolveVehicleMove(Vehicle v, Vector2 before, float dt)
    {
        Vector2 wanted = v.Position;
        Vehicle? contact = null;
        foreach (var o in Vehicles)
        {
            if (o == v) continue;
            float min = MinVehicleDistance(v, o);
            Vector2 delta = v.Position - o.Position;
            float d = delta.Length();
            if (d >= min) continue;
            contact = o;
            Vector2 n = d > 0.001f ? delta / d : Vector2.Right;
            float push = min + VehicleSkin - d;
            // Eski kayıttan gelen çakışma sıçramadan, sınırlı hızla açılır
            if (before.DistanceTo(o.Position) < min) push = Mathf.Min(push, VehicleSeparationSpeed * dt + before.DistanceTo(wanted));
            v.Position += n * push;
        }
        if (contact == null) { v.BlockedTicks = Mathf.Min(v.BlockedTicks, 0); return; }

        if (!Passable(v.Position) || !NoDeeper(v, before)) v.Position = before;
        float moved = v.Position.DistanceTo(before);
        v.CurrentSpeed = moved / dt;
        if (v.Waypoints.Count == 0) return;

        float reach = MinVehicleDistance(v, contact);
        bool blocked = moved < before.DistanceTo(wanted) * BlockedProgress;
        bool waiting = contact.CurrentSpeed > ParkedSpeed;    // hareketli araç yolu kendisi açabilir
        if (v.Waypoints[^1].DistanceTo(contact.Position) < reach)
        {
            // Hedef diğer aracın altında: ulaşılabilen en yakın temas noktasında durur
            while (v.Waypoints.Count > 1 && v.Waypoints[0].DistanceTo(contact.Position) < reach) v.Waypoints.RemoveAt(0);
            if (!waiting && (blocked || v.Waypoints.Count == 1)) Halt(v);
            return;
        }
        if (!blocked && v.Waypoints[0].DistanceTo(contact.Position) >= reach) return;

        // İki araç da yolda: küçük sıra numaralı olan yerinde bekler, diğeri çevresinden dolaşır
        if (blocked && contact.HasDriver && contact.Waypoints.Count > 0 && v.Index < contact.Index)
        {
            v.BlockedTicks = -YieldTicks;
            return;
        }

        // Önü kapalı: duran aracın çevresinden yeni rota; geçit kapalıysa ya da ilerleyemiyorsa durur
        if (waiting) return;
        v.BlockedTicks++;
        if (v.BlockedTicks > MaxBlockedTicks || (v.BlockedTicks % 10 == 1 && !RouteAround(v, v.Waypoints[^1]))) Halt(v);
    }

    /// <summary>Yol veren araç bu adımda bekler. Bekleme, süre dolunca ya da yolda başka araç kalmayınca biter.</summary>
    private bool YieldsNow(Vehicle v)
    {
        if (v.BlockedTicks >= 0) return false;
        bool other = Vehicles.Exists(o => o != v && o.HasDriver && o.Waypoints.Count > 0);
        if (!v.HasDriver || v.Waypoints.Count == 0 || !other) { v.BlockedTicks = 0; return false; }
        v.BlockedTicks++;
        v.CurrentSpeed = 0f;
        return true;
    }

    private static void Halt(Vehicle v)
    {
        v.Stop();
        v.CurrentSpeed = 0f;
        v.BlockedTicks = 0;
    }

    /// <summary>
    /// Duran diğer araçları geçici engel sayarak hedefe rota kurar. Hareketli araçlar yok sayılır: yolu kapatırlarsa
    /// temasta yeniden hesaplanır. Çevreden yol yoksa mevcut rota değişmez ve false döner.
    /// </summary>
    private bool RouteAround(Vehicle v, Vector2 final)
    {
        var avoid = new List<PathObstacle>();
        foreach (var o in Vehicles)
            if (o != v && o.CurrentSpeed <= ParkedSpeed) avoid.Add(new PathObstacle(o.Position, MinVehicleDistance(v, o) + VehicleSkin));
        bool Covered(Vector2 p) => avoid.Exists(o => o.Contains(p));
        bool Clear(Vector2 a, Vector2 b) => !avoid.Exists(o => o.Crosses(a, b));
        if (avoid.Count == 0 || Covered(final)) return false;

        Vector2I from = Map.WalkableCellOf(v.Position), to = WorldToCell(final);
        // Hedef noktası açık ama karosunun merkezi aracın altındaysa komşu karodan yaklaşılır
        var goals = new List<Vector2I>();
        if (!Covered(CellCenter(to))) goals.Add(to);
        else
        {
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var c = to + new Vector2I(dx, dy);
                if (Map.Walkable(c) && !Covered(CellCenter(c)) && Clear(CellCenter(c), final) && Map.LineOfSight(CellCenter(c), final)) goals.Add(c);
            }
            goals.Sort((a, b) =>
            {
                int byDistance = CellCenter(a).DistanceSquaredTo(final).CompareTo(CellCenter(b).DistanceSquaredTo(final));
                return byDistance != 0 ? byDistance : a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X);
            });
        }
        foreach (var goal in goals)
        {
            Vector2 end = final;
            List<Vector2I> path = UnitPath(from, goal, avoid, ref end);
            if (path.Count == 0) continue;
            var route = new List<Vector2>();
            foreach (var c in path) route.Add(CellCenter(c));
            route.Add(end);
            // Kendi karosunun ve hedef karonun merkezine yalnızca kestirme aracın üstünden geçiyorsa uğranır
            if (route.Count > 2 && Clear(route[^3], end) && Map.LineOfSight(route[^3], end) && !BarricadeBetween(route[^3], end)) route.RemoveAt(route.Count - 2);
            if (route.Count > 1 && (Clear(v.Position, route[1]) || !Clear(v.Position, route[0]))) route.RemoveAt(0);
            while (route.Count > 1 && v.Position.DistanceTo(route[0]) < PathSkipDistance && Clear(v.Position, route[1])) route.RemoveAt(0);
            v.Waypoints.Clear();
            v.Waypoints.AddRange(route);
            return true;
        }
        return false;
    }

    // ---------- Siper ----------

    /// <summary>
    /// İki nokta arasında bir aracın gövdesi var mı (açık dünya). Gövde, birimlerin itildiği dairenin içinde kalan yönlü
    /// dikdörtgendir: aracın yanındaki birim gövdenin içinde sayılmaz. Uç noktayı içeren araç (hedef aracın kendisi,
    /// binen veya inen asker) o ışını kesmez. El bombası üstten geçtiği için bunu kullanmaz.
    /// </summary>
    public bool VehicleBlocks(Vector2 a, Vector2 b)
    {
        if (!OpenWorld) return false;
        foreach (var v in Vehicles)
        {
            float fit = Mathf.Min(1f, (v.Body - 1f) / new Vector2(v.Length, v.Width).Length());
            var half = new Vector2(v.Length, v.Width) * fit;
            Vector2 p = (a - v.Position).Rotated(-v.Facing), q = (b - v.Position).Rotated(-v.Facing);
            if (Inside(p, half) || Inside(q, half)) continue;
            if (HitsBox(p, q - p, half)) return true;
        }
        return false;
    }

    private static bool Inside(Vector2 p, Vector2 half) => Mathf.Abs(p.X) < half.X && Mathf.Abs(p.Y) < half.Y;

    /// <summary>p + d·t (0 ≤ t ≤ 1) parçası orijin merkezli kutudan geçiyor mu (dilim yöntemi).</summary>
    private static bool HitsBox(Vector2 p, Vector2 d, Vector2 half)
    {
        float enter = 0f, exit = 1f;
        for (int axis = 0; axis < 2; axis++)
        {
            if (Mathf.Abs(d[axis]) < 1e-6f)
            {
                if (Mathf.Abs(p[axis]) >= half[axis]) return false;
                continue;
            }
            float t0 = (-half[axis] - p[axis]) / d[axis], t1 = (half[axis] - p[axis]) / d[axis];
            enter = Mathf.Max(enter, Mathf.Min(t0, t1));
            exit = Mathf.Min(exit, Mathf.Max(t0, t1));
        }
        return enter < exit;
    }

    /// <summary>Yeni konum hiçbir araçla çakışmıyor ya da var olan çakışmayı derinleştirmiyor.</summary>
    private bool NoDeeper(Vehicle v, Vector2 before)
    {
        foreach (var o in Vehicles)
        {
            if (o == v) continue;
            float d = v.Position.DistanceTo(o.Position);
            if (d < MinVehicleDistance(v, o) && d < before.DistanceTo(o.Position)) return false;
        }
        return true;
    }

    /// <summary>Merkeze en yakın halkada, koşulu sağlayan ve merkezden ulaşılabilen yürünebilir karo.</summary>
    private static Vector2I? FreeCellNear(WorldMap map, Vector2I center, Func<Vector2I, bool> free)
    {
        const int maxRing = 16;
        for (int r = 1; r <= maxRing; r++)
        for (int y = -r; y <= r; y++)
        for (int x = -r; x <= r; x += Math.Abs(y) == r ? 1 : 2 * r)
        {
            var c = center + new Vector2I(x, y);
            if (map.Walkable(c) && free(c) && map.FindPath(center, c).Count > 0) return c;
        }
        return null;
    }

    /// <summary>
    /// Geliştirici ışınlaması: manga hedefe, ambulans ve Jeep çevresine birbirine değmeden yerleşir.
    /// Araçlar için yer yoksa hiçbir şey taşınmaz ve false döner.
    /// </summary>
    public bool TeleportTo(Vector2I target)
    {
        if (!Passable(CellCenter(target))) return false;
        Vector2I[] sides = { Vector2I.Right, Vector2I.Down, Vector2I.Left, Vector2I.Up };
        Vector2I? van = null, car = null;
        bool Open(Vector2I c) => Map.Walkable(c) && BarricadeAt(c) == null;
        foreach (var o in sides) if (van == null && Open(target + o) && Open(target + o * 2)) van = target + o * 2;
        foreach (var o in sides) if (van == null && Open(target + o)) van = target + o;
        if (van is not Vector2I vanCell) return false;
        if (Jeep is Jeep jeep)
        {
            float min = MinVehicleDistance(Heal, jeep);
            bool Free(Vector2I c) => Open(c) && c != target && CellCenter(c).DistanceTo(CellCenter(vanCell)) >= min;
            foreach (var o in new[] { Vector2I.Down, Vector2I.Up, Vector2I.Left, Vector2I.Right })
                if (car == null && Map.Walkable(target + o * 2) && Free(target + o * 2)) car = target + o * 2;
            car ??= FreeCellNear(Map, target, Free);
            if (car == null) return false;
        }

        Commands.Clear();
        PlaceVehicle(Heal, vanCell);
        if (Jeep != null) PlaceVehicle(Jeep, car!.Value);
        foreach (var s in Soldiers)
        {
            s.Waypoints.Clear();
            s.Position = s.PreviousPosition = CellCenter(target) + s.SlotOffset;
        }
        return true;
    }

    private static void PlaceVehicle(Vehicle v, Vector2I cell)
    {
        v.Stop();
        v.CurrentSpeed = 0f;
        v.Position = v.PreviousPosition = CellCenter(cell);
        foreach (var c in v.Crew) c.Position = c.PreviousPosition = v.Position;
    }
}
