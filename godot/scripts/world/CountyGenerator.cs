using Godot;
using System;
using System.Collections.Generic;

namespace AshesOfOrder;

public sealed class CountyGenerator
{
    private readonly County w;
    private readonly LotAccess access = new();
    private readonly Random rng;
    private readonly bool[] used;
    private readonly List<(Vector2I Center, int Radius, District Zone)> towns = new();
    private readonly int n;
    private int phase;
    private CountyGenerator(int seed, int size)
    {
        n = size;
        w = new(seed, size);
        rng = new(seed);
        used = new bool[n * n];
    }

    public static County Generate(int seed, int size = 1024)
    {
        if (size < 1024 || size % Chunk.Side != 0) throw new ArgumentOutOfRangeException(nameof(size));
        var g = new CountyGenerator(seed, size);
        g.Landscape();
        g.Settlements();
        g.Roads();
        g.Parcels();
        g.SetPieces();
        g.Decorate();
        g.Validate();
        return g.w;
    }

    public static uint Hash(int x, int y, int seed)
    {
        uint h = unchecked((uint)x * 0x7feb352d ^ (uint)y * 0x846ca68b ^ (uint)seed);
        h ^= h >> 16;
        h *= 0x7feb352d;
        h ^= h >> 15;
        h *= 0x846ca68b;
        return h ^ (h >> 16);
    }
    private float Noise(int x, int y, int step, int salt)
    {
        float V(int i, int j) => (Hash(i, j, w.Seed + salt) & 65535) / 65535f;
        int a = x / step, b = y / step;
        float u = x % step / (float)step, v = y % step / (float)step;
        u *= u * (3 - 2 * u);
        v *= v * (3 - 2 * v);
        return Mathf.Lerp(Mathf.Lerp(V(a, b), V(a + 1, b), u), Mathf.Lerp(V(a, b + 1), V(a + 1, b + 1), u), v);
    }
    private int Scale(int x) => x * n / 1024;
    private int River(int y) => Scale(381) + (int)(22 * Math.Sin(y / 57d + phase) + 6 * Math.Sin(y / 15d));
    private void Landscape()
    {
        phase = rng.Next(100);
        for (int y = 0; y < n; y++)
        {
            int river = River(y);
            for (int x = 0; x < n; x++)
            {
                int i = w.Index(x, y);
                float height = Noise(x, y, 109, 17), wet = Noise(x, y, 54, 23), detail = Noise(x, y, 13, 81);
                float dx = (x - Scale(371)) / 76f, dy = (y - Scale(198)) / 95f;
                bool lake = dx * dx + dy * dy < .82f + detail * .3f;
                bool stream = x < river && Math.Abs(y - Scale(417) - 29 * Math.Sin(x / 61d + phase) - 9 * Math.Sin(x / 14d)) < 3;
                if (lake || stream || Math.Abs(x - river) < 7 + detail * 3)
                {
                    w.Tiles[i] = Land.Water;
                    w.Zones[i] = District.Lake;
                    w.Blocked[i] = true;
                }
                else if (y > Scale(240) && (x < Scale(338) || y > Scale(642) || x > Scale(828))
                    && Hash(x / 39, y / 32, w.Seed + 73) % 100 < 54 && height < .84f)
                {
                    w.Tiles[i] = (Hash(x / 39, y / 32, w.Seed + 99) & 1) == 0 ? Land.Wheat : Land.Crops;
                    w.Zones[i] = District.Farm;
                }
                else if (height * .36f + wet * .46f + detail * .18f > .47f)
                {
                    w.Tiles[i] = Land.Woods;
                    w.Zones[i] = District.Forest;
                }
            }
        }
    }
    private void Settlements()
    {
        void Town(int x, int y, int r, District zone) =>
            towns.Add((new Vector2I(Scale(x) + rng.Next(-10, 11), Scale(y) + rng.Next(-10, 11)), r, zone));
        Town(587, 470, 144, District.Downtown);
        Town(193, 292, 72, District.Suburb);
        Town(769, 810, 72, District.Suburb);
        Town(117, 104, 48, District.Village);
        Town(853, 173, 48, District.Village);
        Town(213, 865, 48, District.Village);
        Town(507, 854, 48, District.Village);
        Town(806, 505, 64, District.Industry);
        Town(549, 145, 48, District.Military);
        Town(883, 670, 48, District.Airport);
        Town(135, 637, 0, District.Farm);
        Town(290, 523, 0, District.Farm);
        Town(654, 699, 0, District.Farm);
        Town(924, 330, 0, District.Farm);
        Town(306, 737, 0, District.Farm);
        foreach (var (p, r, z) in towns)
        {
            if (r == 0) continue;
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    int i = w.Index(p.X + x, p.Y + y);
                    if (w.Blocked[i]) continue;
                    int d = Math.Max(Math.Abs(x), Math.Abs(y));
                    bool core = z == District.Downtown ? d < 112 : z == District.Suburb && d < 33;
                    w.Zones[i] = core ? District.Downtown : z == District.Downtown ? District.Suburb : z;
                    w.Tiles[i] = core || z is District.Industry or District.Airport ? Land.Pavement : Land.Lawn;
                }
        }
    }

    private Vector2I P(int id) => towns[id].Center;
    private void Road(Vector2I a, Vector2I b, int radius, bool dirt = false, RoadKind? kind = null)
    {
        var middle = (a + b) / 2;
        var region = w.Zones[w.Index(middle.X, middle.Y)];
        var style = kind ?? (dirt ? region == District.Forest ? RoadKind.Track : RoadKind.Dirt :
            radius == 2 ? RoadKind.Highway : region switch
            {
                District.Suburb or District.Village => RoadKind.Local,
                District.Downtown or District.Military or District.Airport or District.Industry => RoadKind.Street,
                _ => RoadKind.Country
            });
        RoadLine.Add(w, a, b, radius, style);
    }
    private void Roads()
    {
        var start = P(10);
        var city = P(0);
        Road(new(0, city.Y), new(n - 1, city.Y), 2);
        Road(new(city.X, 0), new(city.X, n - 1), 2);
        foreach (var (i, j) in new (int, int)[]{(3,1),(1,11),(11,10),(10,5),(5,6),(6,2),(2,9),(9,7),
            (7,13),(13,4),(4,8),(8,0),(10,14),(14,6),(6,12),(12,2),(0,12),(1,8),(1,0),(7,0)})
        {
            var a = P(i);
            var b = P(j);
            bool dirt = i >= 10 || j >= 10;
            var mid = (a + b) / 2 + new Vector2I(rng.Next(-38, 39), rng.Next(-38, 39));
            // Connect to the perimeter street, leaving centre lots for landmarks.
            Vector2I Approach(int id)
            {
                var direction = mid - P(id);
                int r = towns[id].Radius;
                if (r == 0) return P(id) + new Vector2I(direction.X < 0 ? -16 : 18, 0);
                return P(id) + direction * r / Math.Max(Math.Abs(direction.X), Math.Abs(direction.Y));
            }
            if (i == 1 && j == 8) mid = new Vector2I(Scale(349), Scale(318));
            Road(Approach(i), mid, 1, dirt, dirt ? null : RoadKind.Country);
            Road(mid, Approach(j), 1, dirt, dirt ? null : RoadKind.Country);
        }
        foreach (var (p, r, z) in towns)
        {
            if (r == 0) continue;
            int spacing = z switch { District.Village or District.Military or District.Airport => 24, District.Industry => 16, _ => 12 };
            for (int d = -r; d <= r; d += spacing)
            {
                if (d == 0 && z == District.Downtown) continue; // Already built as county highways.
                const int radius = 1;
                // Local streets bend and terminate in the outer neighbourhoods.
                int core = z == District.Downtown ? 108 : z == District.Suburb ? 36 : z == District.Village ? 0 : r;
                if (Math.Abs(d) > core && Math.Abs(d) < r)
                {
                    int drift = 3 + (int)(Hash(p.X, d, w.Seed) % 4);
                    int end = (d / spacing) % 2 == 0 ? r - spacing : r;
                    var a = new Vector2I(d, -r);
                    var b = new Vector2I(d + drift, -r / 3);
                    var c = new Vector2I(d - drift, r / 3);
                    var e = new Vector2I(d, end);
                    Road(p + a, p + b, 1); Road(p + b, p + c, 1); Road(p + c, p + e, 1);
                    Road(p + new Vector2I(-r, d), p + new Vector2I(r / 2, d + drift), 1);
                    Road(p + new Vector2I(r / 2, d + drift), p + new Vector2I(r, d), 1);
                    continue;
                }
                var style = d == 0 ? RoadKind.Avenue : (RoadKind?)null;
                bool skip = z == District.Airport && d > 0 && d < r;
                if (!skip) Road(p + new Vector2I(d, -r), p + new Vector2I(d, r), radius, kind: style);
                Road(p + new Vector2I(-r, d), p + new Vector2I(z == District.Airport && Math.Abs(d) < r ? 0 : r, d), radius, kind: style);
            }
        }
        // The airfield's east apron is free of through traffic.
        for (int y = -42; y <= 42; y++)
            for (int x = 21; x <= 29; x++)
            {
                int i = w.Index(P(9).X + x, P(9).Y + y);
                if (!County.IsRoad(w.Tiles[i])) w.Tiles[i] = Land.Runway;
                if (w.Tiles[i] == Land.Runway && (x == 25 || x == 21 || x == 29)) w.Marks[i] = Stripe.Runway;
            }
        foreach (int f in new[] { 10, 11, 12, 13, 14 })
        {
            var p = P(f);
            Road(p - new Vector2I(16, 0), p + new Vector2I(18, 0), 1, true);
            for (int y = -17; y <= 17; y++)
                for (int x = -20; x <= 20; x++)
                {
                    int i = w.Index(p.X + x, p.Y + y);
                    if (County.IsRoad(w.Tiles[i]) || w.Blocked[i]) continue;
                    w.Zones[i] = District.Farm;
                    w.Tiles[i] = Math.Abs(y) <= 8 && Math.Abs(x) < 13 ? Land.Lawn : x >= 0 ? Land.Wheat : Land.Crops;
                }
        }
        w.Sites.AddRange(new (string, Vector2I)[]{
            ("Westbrook",start),("Ashford City",city+new Vector2I(12,12)),("Fairview",city+new Vector2I(126,127)),
            ("Redwood Ridge",start+new Vector2I(-19,-8)),("Mercy Hospital",city+new Vector2I(-18,-14)),
            ("Ironhill",P(7)+new Vector2I(8,10)),("Fort Mercer",P(8)+new Vector2I(5,2)),
            ("Redwood River",new Vector2I(River(city.Y)-5,city.Y)),("County Airfield",P(9)+new Vector2I(-6,0)),
            ("Lakewood",P(1)),("Riverside",P(2)),("Northfield",P(3)),("Hawthorn",P(4)),("Mill Creek",P(5)),("Oak Hill",P(6))
        });
    }

    private void Add(Vector2I p, Prop kind, bool mirror = false, bool block = false)
    {
        if (!w.Has(p.X, p.Y)) return;
        int i = w.Index(p.X, p.Y);
        if (used[i] || w.Paths[i] != 0 || w.Blocked[i]) return;
        if (County.IsRoad(w.Tiles[i]) && kind is not (Prop.Rail or Prop.Car or Prop.Bus or Prop.Truck or Prop.Grass or Prop.Barricade or Prop.Jeep or Prop.OpenCar or Prop.Charred or Prop.TippedTruck or Prop.Patrol or Prop.ArmyTruck or Prop.Luggage)) return;
        uint variety = Hash(p.X, p.Y, w.Seed + 84);
        if (kind == Prop.Grass && !County.IsRoad(w.Tiles[i])) kind = (variety % 11) switch
        {
            0 => Prop.Flowers,
            1 => Prop.Pebbles,
            2 or 3 => Prop.Weeds,
            4 => w.Tiles[i] == Land.Woods ? Prop.Leaves : Prop.Mud,
            _ => kind
        };
        if (kind is Prop.Oak or Prop.Pine)
        {
            if (w.Sites.Count > 0 && p.DistanceSquaredTo(w.Start) < 24) return;
            kind = (variety % 13) switch { 0 => Prop.Poplar, 1 => Prop.Sapling, 2 => Prop.Stump, _ => kind };
        }
        used[i] = true;
        if (block && !County.IsRoad(w.Tiles[i])) w.Blocked[i] = true;
        w.At(p.X, p.Y).Props.Add(new(p, kind, (byte)rng.Next(6), mirror));
    }
    private bool Put(Vector2I p, House type, bool mirror = false)
    {
        var plan = Catalogue.Plans[type];
        var size = mirror ? new Vector2I(plan.Depth, plan.Width) : new Vector2I(plan.Width, plan.Depth);
        var lot = new Rect2I(p, size);
        var b = new Building(type, lot, (byte)rng.Next(4), mirror);
        for (int y = p.Y; y < lot.End.Y; y++)
            for (int x = p.X; x < lot.End.X; x++)
            {
                int i = w.Index(x, y);
                if (used[i] || w.Paths[i] != 0 || w.Blocked[i] || County.IsRoad(w.Tiles[i]) || w.Tiles[i] == Land.Runway) return false;
            }
        if (!access.Connect(w, b, used)) return false;
        for (int y = p.Y; y < lot.End.Y; y++)
            for (int x = p.X; x < lot.End.X; x++) w.Blocked[w.Index(x, y)] = true;
        w.At(p.X, p.Y).Buildings.Add(w.Buildings.Count);
        w.Buildings.Add(b);
        if (plan.Accessory is Prop item) Add(b.Door + (mirror ? Vector2I.Down : Vector2I.Right), item, mirror);
        return true;
    }
    private void Yard(Vector2I p, int width, int height, Land tile, District? zone = null)
    {
        for (int y = p.Y; y < p.Y + height; y++)
            for (int x = p.X; x < p.X + width; x++)
            {
                int i = w.Index(x, y);
                if (County.IsRoad(w.Tiles[i]) || w.Blocked[i]) continue;
                w.Tiles[i] = tile;
                if (zone.HasValue) w.Zones[i] = zone.Value;
            }
    }
    private void Parcels()
    {
        var campus = P(0) + new Vector2I(-46, 14);
        var lab = P(0) + new Vector2I(-34, 14);
        var mall = P(0) + new Vector2I(26, 14);
        var fuel = P(0) + new Vector2I(38, 14);
        Yard(campus, 9, 9, Land.Lawn);
        Yard(mall, 9, 9, Land.Parking);
        Yard(fuel, 9, 9, Land.Pavement);
        Put(campus + Vector2I.One, House.University);
        Put(lab + Vector2I.One, House.Laboratory);
        Put(mall + Vector2I.One, House.Mall);
        Put(fuel + new Vector2I(2, 1), House.Fuel);
        w.Sites.Add(("Redwood University", campus + new Vector2I(5, 6)));
        w.Sites.Add(("County Lab", lab + new Vector2I(4, 5)));
        w.Sites.Add(("Galleria", mall + new Vector2I(4, 7)));
        w.Sites.Add(("Route 9 Gas", fuel + new Vector2I(4, 5)));
        var hospital = P(0) + new Vector2I(-22, -22);
        Yard(hospital, 9, 9, Land.Parking, District.Medical);
        Put(hospital + Vector2I.One, House.Hospital);
        Put(hospital + new Vector2I(13, 2), House.Clinic);
        var baseCamp = P(8);
        Put(baseCamp + new Vector2I(3, -5), House.Watch);
        Yard(baseCamp + new Vector2I(2, 2), 16, 7, Land.Pavement);
        for (int j = 0; j < 4; j++) Add(baseCamp + new Vector2I(8 + j * 2, -3), j == 3 ? Prop.Container : Prop.Jeep);
        for (int j = 2; j < 16; j++) Add(baseCamp + new Vector2I(2, j), Prop.Wire, true);
        Put(baseCamp + new Vector2I(3, 3), House.Gate);
        Put(baseCamp + new Vector2I(8, 3), House.Barracks);
        for (int x = 4; x < 23; x++) Add(baseCamp + new Vector2I(x, 2), x == 6 ? Prop.Barricade : Prop.Wire);
        Add(baseCamp + new Vector2I(6, -1), Prop.Jeep);
        Put(P(7) + new Vector2I(4, 3), House.Mill);
        Put(P(7) + new Vector2I(11, 4), House.Tank);
        Put(P(9) + new Vector2I(-10, -6), House.Terminal);
        Put(P(0) + new Vector2I(14, 4), House.Diner);
        Put(P(0) + new Vector2I(15, 16), House.Office);
        Put(P(0) + new Vector2I(123, 123), House.Colonial);
        Put(P(0) + new Vector2I(127, 123), House.Garage);
        Put(P(9) + new Vector2I(-11, 3), House.Hangar);
        for (int f = 10; f < 15; f++)
        {
            var p = P(f);
            Put(p + new Vector2I(-6, -6), House.Barn);
            Put(p + new Vector2I(0, -5), House.Silo);
            Put(p + new Vector2I(4, -6), House.Farmhouse);
            Put(p + new Vector2I(9, -5), House.Carport);
            Put(p + new Vector2I(-11, 4), House.Greenhouse, true);
            for (int j = -9; j < 10; j++) if (Math.Abs(j) > 3) Add(p + new Vector2I(j, 3), Prop.Fence);
            for (int j = 0; j < 92; j++)
            {
                var cell = p + new Vector2I(rng.Next(-29, -18), rng.Next(-16, 6));
                if (!County.IsRoad(w.Tiles[w.Index(cell.X, cell.Y)])) Add(cell, j % 3 == 0 ? Prop.Oak : Prop.Pine, true, true);
            }
        }
        House[] downtown = { House.Apartments, House.Office, House.Apartments, House.Market, House.Diner, House.Office, House.Pharmacy, House.Police, House.Fire };
        House[] homes = { House.Cottage, House.Colonial, House.Villa, House.Cottage, House.Trailer, House.Ruin, House.Burnt };
        House[] rural = { House.Cabin, House.Church, House.Fuel, House.Motel, House.Garage, House.Barn, House.Cottage, House.WaterTower };
        House[] mills = { House.Mill, House.Depot, House.Tank, House.Depot, House.WaterTower };
        House Pick(House[] group) => group[rng.Next(group.Length)];
        foreach (var (p, r, z) in towns)
        {
            int step = z switch { District.Village or District.Military or District.Airport => 24, District.Industry => 16, _ => 12 };
            for (int y = -r; y < r; y += step)
                for (int x = -r; x < r; x += step)
                {
                    if (z == District.Airport && x >= 0) continue;
                    var q = p + new Vector2I(x + 2, y + 2);
                    var zone = w.Zones[w.Index(q.X, q.Y)];
                    if (zone == District.Medical || q == campus || q == mall || q == lab || q == fuel) continue;
                    if (zone is District.Suburb or District.Village or District.Downtown && Math.Abs(x) + Math.Abs(y) > 48
                        && Hash(q.X, q.Y, w.Seed + 17) % 13 == 0)
                    {
                        Yard(q, step - 3, step - 3, Land.Lawn);
                        for (int t = 0; t < step; t++)
                        {
                            var cell = q + new Vector2I(rng.Next(step - 3), rng.Next(step - 3));
                            if (w.Tiles[w.Index(cell.X, cell.Y)] == Land.Lawn) Add(cell, t % 3 == 0 ? Prop.Pine : Prop.Oak);
                        }
                        continue;
                    }
                    bool industrial = z == District.Industry;
                    bool city = zone == District.Downtown;
                    if (industrial || city && rng.Next(5) == 0) Yard(q, step - 3, step - 3, Land.Parking);
                    if (city)
                    {
                        Add(q, Prop.Signal);
                        if (rng.Next(3) == 0) Add(q + new Vector2I(2, 0), Prop.Hydrant);
                    }
                    int stride = industrial ? 7 : step == 24 ? 10 : 5;
                    for (int v = 0; v < 2; v++)
                        for (int u = 0; u < 2; u++)
                        {
                            var pos = q + new Vector2I(u * stride, v * stride);
                            if (!city && rng.Next(5) == 0) { Add(pos + Vector2I.One, Prop.Oak); continue; }
                            var house = zone switch
                            {
                                District.Industry => Pick(mills),
                                District.Downtown => Pick(downtown),
                                District.Military => rng.Next(4) == 0 ? House.Watch : House.Barracks,
                                District.Airport => House.Hangar,
                                District.Village => Pick(rural),
                                _ => Pick(homes)
                            };
                            if (zone == District.Suburb && (house is House.Burnt or House.Ruin) && Hash(pos.X / 21, pos.Y / 21, w.Seed + 547) % 4 != 0)
                                house = (pos.X & 1) == 0 ? House.Cottage : House.Colonial;
                            bool built = Put(pos, house, rng.Next(2) == 0);
                            if (!built && zone == District.Suburb && (Hash(pos.X, pos.Y, w.Seed) % 4) == 0)
                                Put(pos, House.Carport);
                            if (built && zone == District.Suburb)
                            {
                                Add(pos + new Vector2I(4, 1), Prop.Oak);
                                for (int k = 0; k < 3; k++) Add(pos + new Vector2I(k, 4), Prop.Fence);
                            }
                        }
                    Add(q + new Vector2I(step - 4, 0), city ? Prop.Lamp : Prop.Pole);
                    Add(q + new Vector2I(0, step - 4), industrial ? Prop.Container : Prop.Stop);
                }
        }
    }

    // Reserve small scenes before the ambient pass. All pieces still use normal occupancy checks.
    private void SetPieces()
    {
        var exit = P(0) + new Vector2I(-137, 1);
        w.Sites.Add(("County Line", exit));
        for (int j = 0; j < 9; j++)
        {
            Add(exit + new Vector2I(j * 2 - 8, 0), j switch
            {
                0 => Prop.Bus,
                3 => Prop.OpenCar,
                5 => Prop.Truck,
                8 => Prop.Charred,
                _ => Prop.Car
            });
            if (j == 3 || j == 5) Add(exit + new Vector2I(j * 2 - 8, 1), Prop.Luggage);
        }
        Add(exit + new Vector2I(10, -2), Prop.TippedTruck, true);
        Add(exit + new Vector2I(11, -1), Prop.Luggage);
        for (int j = -2; j < 2; j++) Add(exit + new Vector2I(12, j), Prop.Barricade, true);
        Add(exit + new Vector2I(14, -2), Prop.Patrol);

        var camp = P(8);
        Add(camp + new Vector2I(0, -4), Prop.ArmyTruck, true);
        Add(camp + new Vector2I(0, -2), Prop.Jeep, true);
        Add(camp + new Vector2I(0, 2), Prop.ArmyTruck, true);
        Add(camp + new Vector2I(2, 0), Prop.Barricade, true);
        Add(camp + new Vector2I(6, 4), Prop.Crates);

        foreach (var b in w.Buildings)
        {
            int X = b.Lot.Position.X, Y = b.Lot.Position.Y;
            uint district = Hash(X / 21, Y / 21, w.Seed + 547);
            void Front(int along, int row, Prop kind)
            {
                var p = b.Lot.Position + (b.Mirror ? new Vector2I(b.Lot.Size.X + row, along) : new Vector2I(along, b.Lot.Size.Y + row));
                if (!w.Has(p.X, p.Y)) return;
                var land = w.Tiles[w.Index(p.X, p.Y)];
                if (County.IsRoad(land) && kind != Prop.Patrol || land is Land.Runway or Land.Bridge) return;
                Add(p, kind, b.Mirror);
            }
            switch (b.Type)
            {
                case House.Hospital:
                    Front(0, 0, Prop.Medic); Front(2, 1, Prop.Medic); Front(5, 1, Prop.Luggage);
                    for (int k = 0; k < 7; k++) if (k != 3 && k != 4) Front(k, 2, Prop.Barricade);
                    break;
                case House.Fuel:
                    Front(2, 1, Prop.Pump); Front(0, 2, Prop.OpenCar); Front(1, 2, Prop.Luggage);
                    Front(3, 2, Prop.Charred); Front(-1, 2, Prop.Barricade);
                    break;
                case House.Police:
                    Front(2, 0, Prop.Patrol); Front(3, 0, Prop.Barricade);
                    break;
                case House.Mall:
                    Front(0, 0, Prop.OpenCar); Front(0, 1, Prop.Luggage); Front(5, 1, Prop.Bus);
                    break;
                case House.Mill:
                case House.Depot:
                    Front(3, 0, Prop.Crates); Front(4, 1, Prop.Container); break;
                case House.Ruin:
                case House.Burnt:
                    Front(2, 0, Prop.Pebbles); Front(1, 1, Prop.Charred); break;
                case House.Cottage:
                case House.Colonial:
                case House.Villa:
                case House.Farmhouse:
                    Front(-1, 0, Prop.Shrub);
                    Front(2, 0, b.Variant switch { 0 => Prop.Bench, 1 => Prop.Flowers, 2 => Prop.Bin, _ => Prop.Mail });
                    Front(1, -b.Plan.Depth - 1, b.Variant == 2 ? Prop.Shed : Prop.Picnic);
                    if (b.Variant == 1) Front(2, 1, Prop.Car);
                    break;
                case House.Cabin when district % 3 == 0:
                    Front(2, 1, Prop.Tent); Front(1, 1, Prop.Luggage); Front(1, 2, Prop.Log); break;
                case House.Market when district % 4 == 1:
                    Front(2, 0, Prop.Crates); Front(-1, 1, Prop.OpenCar); break;
            }
        }
        var clearing = w.Start + new Vector2I(-18, -6);
        Add(clearing, Prop.Tent);
        Add(clearing + Vector2I.Right, Prop.Luggage);
        Add(clearing + Vector2I.Down, Prop.Log);
    }

    private void Decorate()
    {
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int i = w.Index(x, y);
                if (w.Blocked[i] || w.Paths[i] != 0 || used[i]) continue;
                var p = new Vector2I(x, y);
                int roll = rng.Next(1000);
                bool flip = (roll & 1) == 0;
                Land t = w.Tiles[i];
                if (x > 0 && t == Land.Road && w.Zones[i] is District.Suburb or District.Village && roll < 12 &&
                    !County.IsRoad(w.Tiles[i - 1]))
                    Add(p, Prop.Grass);
                if (t == Land.Bridge)
                {
                    if (y > 0 && w.Tiles[i - n] == Land.Water || y < n - 1 && w.Tiles[i + n] == Land.Water) Add(p, Prop.Rail);
                    else if (x > 0 && w.Tiles[i - 1] == Land.Water || x < n - 1 && w.Tiles[i + 1] == Land.Water) Add(p, Prop.Rail, true);
                }
                else if (County.IsRoad(t))
                {
                    if (p.DistanceSquaredTo(w.Start) < 36 || t == Land.Gravel) continue;
                    if (roll < 6 && w.Zones[i] != District.Military)
                    {
                        Add(p, roll < 2 ? Prop.Bus : roll < 4 ? Prop.Truck : Prop.Car, flip);
                        if (roll == 0) Add(p + Vector2I.Right, Prop.Car, !flip);
                    }
                    else if (roll < 10 && Hash(x / 21, y / 21, w.Seed + 547) % 6 == 0) Add(p, Prop.Barricade, flip);
                }
                else if ((y > 0 && w.Tiles[i - n] == Land.Water) || (y < n - 1 && w.Tiles[i + n] == Land.Water) ||
                         (x > 0 && w.Tiles[i - 1] == Land.Water) || (x < n - 1 && w.Tiles[i + 1] == Land.Water))
                {
                    w.Tiles[i] = Land.Bank;
                    if (roll < 520) Add(p, Prop.Reed);
                }
                else if (t == Land.Woods && roll < 240 + Noise(x, y, 22, 138) * 400)
                    Add(p, roll < 19 ? Prop.Dead : roll < 35 ? Prop.Log : roll % 3 == 0 ? Prop.Oak : Prop.Pine, flip, roll < 185);
                else if (t is Land.Woods or Land.Meadow or Land.Lawn)
                {
                    if (roll < 190) Add(p, roll < 12 ? Prop.Rock : roll < 58 ? Prop.Shrub : Prop.Grass, flip);
                    else if (roll > 965) Add(p, Prop.Oak, flip);
                    else if (roll == 965) Add(p, Prop.Billboard);
                }
                else if (t == Land.Parking && roll < 105) Add(p, roll < 20 ? Prop.Truck : Prop.Car);
                else if (t == Land.Pavement && roll < 18) Add(p, roll < 6 ? Prop.Bin : Prop.Lamp);
            }
    }

    // Verify roads first, then exclude pockets isolated by water or trees from path requests.
    private void Validate()
    {
        int start = w.Index(w.Start.X, w.Start.Y);
        if (!County.IsRoad(w.Tiles[start]) || w.Blocked[start]) throw new InvalidOperationException("Invalid spawn");
        bool[] seen = new bool[n * n];
        var queue = new Queue<int>();
        bool roadsOnly = true;
        void Visit(int i)
        {
            if (seen[i] || w.Blocked[i] || (roadsOnly && !County.IsRoad(w.Tiles[i]))) return;
            seen[i] = true;
            queue.Enqueue(i);
        }
        void Flood()
        {
            Visit(start);
            while (queue.TryDequeue(out int i))
            {
                if (i % n > 0) Visit(i - 1);
                if (i % n < n - 1) Visit(i + 1);
                if (i >= n) Visit(i - n);
                if (i < n * n - n) Visit(i + n);
            }
        }
        Flood();
        for (int i = 0; i < seen.Length; i++)
            if (County.IsRoad(w.Tiles[i]) && !seen[i]) throw new InvalidOperationException($"Disconnected road {i % n},{i / n}");

        roadsOnly = false;
        Array.Clear(seen);
        Flood();
        for (int i = 0; i < seen.Length; i++)
            if (!seen[i]) w.Blocked[i] = true;
    }
}
