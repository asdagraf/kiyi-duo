using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

// v0.17 kayıt biçimi. Harita, nüfus ve ikmal tohumdan yeniden üretilir; dosya yalnızca değişen durumu taşır.
// Sayılar System.Text.Json ile en kısa geri dönüşlü biçimde yazılır, böylece float değerler bit düzeyinde korunur.

public sealed class SaveData
{
    public const int CurrentSchema = 5;
    /// <summary>
    /// 1 (v0.17) araç canı ve yakıtı içermez: araçlar dolu yüklenir. 1 ve 2 (v0.18) tek tip tür dağılımıyla yazılmıştır:
    /// dünya eski türlerle sürer (<see cref="SaveZombies.LegacyKinds"/>). 1–3 tahkimat içermez. 1–4 ortak stok taşır:
    /// yaşayan askerlere dağıtılır (<see cref="Battle.RestoreInventories"/>).
    /// </summary>
    public static bool Supports(int schema) => schema is >= 1 and <= CurrentSchema;

    public int SchemaVersion;
    public int Seed;
    public long Tick;
    public int Day;
    public string? Clock;                       // okunabilirlik için (Gün 1 · 07:30); yüklemede Tick esas alınır
    public bool DayNight;
    public float StartHour;
    public int Kills;
    public int ZombiesAlive;
    public long Draws;                          // Battle rastgele akışının çekilen örnek sayısı
    public SaveSquad Squad = new();
    public SaveSoldier[] Soldiers = Array.Empty<SaveSoldier>();   // dışarıdakiler liste sırasıyla, sonra mürettebat
    public SaveVehicle[] Vehicles = Array.Empty<SaveVehicle>();
    public SaveGrenade[] Grenades = Array.Empty<SaveGrenade>();
    public SaveZombies Zombies = new();
    public SaveForts? Forts;                    // şema 4 (v0.20)
    public int[] LootTaken = Array.Empty<int>();
    public SaveLootLeft[] LootLeft = Array.Empty<SaveLootLeft>(); // şema 5: bir kısmı alınmış kutular
    public SaveBag[] Bags = Array.Empty<SaveBag>();               // şema 5: yerdeki ekipman
    public SaveOrder[] Orders = Array.Empty<SaveOrder>();
    public long NextSequence;

    internal static float[] V(Vector2 v) => new[] { v.X, v.Y };
    internal static Vector2 V(float[]? a) => a is { Length: 2 } ? new Vector2(a[0], a[1]) : Vector2.Zero;
    internal static float[] Path(List<Vector2> points)
    {
        var a = new float[points.Count * 2];
        for (int i = 0; i < points.Count; i++) { a[2 * i] = points[i].X; a[2 * i + 1] = points[i].Y; }
        return a;
    }
    internal static void Path(float[]? a, List<Vector2> into)
    {
        into.Clear();
        if (a == null) return;
        for (int i = 0; i + 1 < a.Length; i += 2) into.Add(new Vector2(a[i], a[i + 1]));
    }
}

/// <summary>Manga geneli: bomba beklemesi (stok yalnız şema 1–4), overdrive, manga emri iç durumu.</summary>
public sealed class SaveSquad
{
    public int GrenadeStock;
    public float GrenadeCooldown;
    public float Overdrive;
    public float HitSoundCooldown;
    public float[]? Dest;
    public bool Dragging;
    public bool FormationSet;
    public float[]? LastDragTarget;
    public double LastDragTime;
}

public sealed class SaveSoldier
{
    public int Id;
    public int Vehicle;                         // -1 dışarıda
    public int Seat;                            // araçtaki sıra (0 sürücü)
    public float[]? Pos, Prev, Slot;
    public float Hp, Facing, FireCooldown, HitFlash, FlashGap, HealGlow, BoardRepath;
    public int BoardTarget;                     // -1 yok
    public int Ammo;
    public FireStance Stance;
    public bool AttackMove;
    public bool LightOn;
    public float[]? Path;
    public int[]? Items;                        // şema 5: ItemKind sırasıyla adetler
    public float TreatLeft;
    public long MedkitReady;
}

public sealed class SaveBag
{
    public float[]? Pos;
    public int[]? Items;
}

public sealed class SaveLootLeft
{
    public int Id, Amount;
}

public sealed class SaveVehicle
{
    public int Index;
    public string? Name;
    public float[]? Pos, Prev;
    public float Facing, Speed;
    public bool LightsOn;
    public float Hp, Fuel;                      // şema 2 (v0.18)
    public float Stock;                         // yalnız ambulans
    public float[]? Path;
    public float[]? LastDriveTarget;
    public double LastDriveTime;
    public int BlockedTicks;                    // eski kayıtlarda yok: 0
}

public sealed class SaveGrenade
{
    public float[]? From, To;
    public float Age;
}

/// <summary>Tahkimat: ortak stok (yalnız şema 4), kurulu barikatlar ve mayınlar (kuruluş sırasıyla).</summary>
public sealed class SaveForts
{
    public int BarricadeStock, MineStock;
    public SaveBarricade[] Barricades = Array.Empty<SaveBarricade>();
    public SaveMine[] Mines = Array.Empty<SaveMine>();
}

public sealed class SaveBarricade
{
    public int X, Y;
    public float Hp;
    public long HitTick;
}

public sealed class SaveMine
{
    public int X, Y;
    public long ArmTick;                        // bu adımda etkinleşir
}

public sealed class SaveOrder
{
    public long Tick, Sequence;
    public OrderKind Kind;
    public float[]? Target;
    public int[]? Units, Vehicles;
    public int Value;
}

/// <summary>Zombi deltası: ölü kimlikleri, dokunulmuş yaşayanların kaydı (6'lı gruplar), gövdeler ve aktif sıra.</summary>
public sealed class SaveZombies
{
    public int[]? Dead;
    public float[]? Records;
    public SaveZombieBody[]? Bodies;
    public int[]? Active;
    public int ActiveCount;
    public long Draws;
    public bool LegacyKinds;                    // şema 3 (v0.19): v0.18 türleriyle başlamış dünya
}

public sealed class SaveZombieBody
{
    public int Id;
    public float[]? Pos, Prev, Knockback, Goal, Home;
    public float Hp, Facing, Repath, HitFlash, Ram, MindTimer;
    public int Target;                          // asker kimliği, -1 yok
    public ZombieMind Mind;
    public bool Searching;
    public long LastSeen;
    public long HerdReady;
    public float[]? Path;

    internal static SaveZombieBody From(Zombie z, Battle battle) => new()
    {
        Id = z.PopulationId,
        Pos = SaveData.V(z.Position),
        Prev = SaveData.V(z.PreviousPosition),
        Knockback = SaveData.V(z.Knockback),
        Goal = SaveData.V(z.Goal),
        Home = SaveData.V(z.Home),
        Hp = z.Hp,
        Facing = z.Facing,
        Repath = z.RepathTimer,
        HitFlash = z.HitFlash,
        Ram = z.RamCooldown,
        MindTimer = z.MindTimer,
        Target = z.Target is { Alive: true } t ? t.Id : -1,
        Mind = z.Mind,
        Searching = z.Searching,
        LastSeen = z.LastSeenTick,
        HerdReady = z.HerdReadyTick,
        Path = SaveData.Path(z.Waypoints),
    };

    internal void ApplyTo(Zombie z, Func<int, Soldier?> soldier)
    {
        z.Position = SaveData.V(Pos);
        z.PreviousPosition = SaveData.V(Prev);
        z.Knockback = SaveData.V(Knockback);
        z.Goal = SaveData.V(Goal);
        z.Home = SaveData.V(Home);
        z.Hp = Hp;
        z.Facing = Facing;
        z.RepathTimer = Repath;
        z.HitFlash = HitFlash;
        z.RamCooldown = Ram;
        z.MindTimer = MindTimer;
        z.Target = Target >= 0 ? soldier(Target) : null;
        z.Mind = Mind;
        z.Searching = Searching;
        z.LastSeenTick = LastSeen;
        z.HerdReadyTick = HerdReady;
        SaveData.Path(Path, z.Waypoints);
    }
}

/// <summary>
/// Açık dünya kurulumu ve kayıt / yükleme (v0.17). Yükleme tohumdan yeni bir savaş kurar ve deltayı uygular; sonuç,
/// kesintisiz devam eden koşuyla aynı adımları üretir.
/// </summary>
public sealed partial class Battle
{
    public const string QuickSavePath = "user://saves/quicksave.json";

    private static readonly JsonSerializerOptions Json = new()
    {
        IncludeFields = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
    };

    /// <summary>Redwood County başlangıcı: manga, ambulans, Jeep, sınırlı mermi ve bomba, gece-gündüz, nüfus ve ikmal.</summary>
    public static Battle CreateOpenWorld(WorldMap map, int seed)
    {
        County county = map.County ?? throw new ArgumentException("Açık dünya County haritası ister.");
        Vector2I start = county.Start, heal = start + new Vector2I(2, 0);
        var battle = new Battle(map, start, heal, seed);
        var jeep = battle.AddJeep(JeepCell(map, start, heal));
        battle.UseLimitedAmmo();
        battle.UseLimitedGrenades();
        battle.UseFortifications();
        battle.UseMedkits();
        battle.UseDayNight();
        var clear = new[] { CellCenter(start), CellCenter(heal), jeep.Position };
        battle.AttachPopulation(ZombiePopulation.Generate(map, seed, clear));
        battle.AttachLoot(LootCaches.Generate(map, seed, clear));
        return battle;
    }

    /// <summary>Jeep için ambulansın yanında, ambulans ve manga karosundan ayrı, çevresi açık bir karo.</summary>
    public static Vector2I JeepCell(WorldMap map, Vector2I start, Vector2I heal)
    {
        Vector2I[] offsets = { new(2, 0), new(0, 2), new(0, -2), new(2, 2), new(2, -2), new(-2, 2), new(4, 0), new(0, 3), new(-2, -2) };
        foreach (bool strict in new[] { true, false })
            foreach (var o in offsets)
            {
                Vector2I c = heal + o;
                if (c == start || !map.Walkable(c)) continue;
                if (strict && !(map.Walkable(c + Vector2I.Right) && map.Walkable(c + Vector2I.Left) && map.Walkable(c + Vector2I.Up) && map.Walkable(c + Vector2I.Down))) continue;
                return c;
            }
        const float min = HealStation.BodyRadius + Jeep.BodyRadius;
        return FreeCellNear(map, map.WalkableCellOf(CellCenter(heal)), c => c != start && CellCenter(c).DistanceTo(CellCenter(heal)) >= min)
               ?? throw new InvalidOperationException("Jeep için ambulanstan ayrı yer yok.");
    }

    /// <summary>Kayıt yalnızca açık dünyada (kalıcı nüfus ve ikmal bağlıyken) desteklenir.</summary>
    public bool CanSave => Population != null && Loot != null && Map.County != null;

    public SaveData Capture()
    {
        if (!CanSave) throw new InvalidOperationException("Kayıt yalnızca açık dünyada desteklenir.");
        var data = new SaveData
        {
            SchemaVersion = SaveData.CurrentSchema,
            Seed = Seed,
            Tick = Tick,
            Day = Day,
            Clock = $"Gün {Day} · {(int)Hour:00}:{(int)((Hour - (int)Hour) * 60f):00}",
            DayNight = DayNight,
            StartHour = _startHour,
            Kills = Kills,
            ZombiesAlive = Population!.Alive,
            Draws = _rng.Draws,
            Squad = new SaveSquad
            {
                GrenadeCooldown = GrenadeCooldownLeft,
                Overdrive = OverdriveLeft,
                HitSoundCooldown = _soldierHitSoundCooldown,
                Dest = SaveData.V(_destPoint),
                Dragging = _dragging,
                FormationSet = _formationSet,
                LastDragTarget = SaveData.V(_lastDragTarget),
                LastDragTime = _lastDragTime,
            },
        };

        var soldiers = new List<SaveSoldier>();
        foreach (var s in Soldiers) soldiers.Add(SaveOf(s, -1, 0));
        foreach (var v in Vehicles)
            for (int i = 0; i < v.Crew.Count; i++) soldiers.Add(SaveOf(v.Crew[i], v.Index, i));
        data.Soldiers = soldiers.ToArray();

        var vehicles = new List<SaveVehicle>();
        foreach (var v in Vehicles)
            vehicles.Add(new SaveVehicle
            {
                Index = v.Index,
                Name = v.Name,
                Pos = SaveData.V(v.Position),
                Prev = SaveData.V(v.PreviousPosition),
                Facing = v.Facing,
                Speed = v.CurrentSpeed,
                LightsOn = v.LightsOn,
                Hp = v.Hp,
                Fuel = v.Fuel,
                Stock = v is HealStation h ? h.Stock : 0f,
                Path = SaveData.Path(v.Waypoints),
                LastDriveTarget = SaveData.V(v.LastDriveTarget),
                LastDriveTime = v.LastDriveTime,
                BlockedTicks = v.BlockedTicks,
            });
        data.Vehicles = vehicles.ToArray();

        var grenades = new List<SaveGrenade>();
        foreach (var g in Grenades) grenades.Add(new SaveGrenade { From = SaveData.V(g.From), To = SaveData.V(g.To), Age = g.Age });
        data.Grenades = grenades.ToArray();

        data.Forts = CaptureForts();
        data.Zombies = Population.Export(this);
        var taken = new List<int>();
        foreach (var c in Loot!.All) if (c.Taken) taken.Add(c.Id);
        data.LootTaken = taken.ToArray();
        var left = new List<SaveLootLeft>();
        foreach (var c in Loot.Open) if (c.Amount != LootCache.FullAmount(c.Kind)) left.Add(new SaveLootLeft { Id = c.Id, Amount = c.Amount });
        data.LootLeft = left.ToArray();
        data.Bags = CaptureBags();

        var (pending, next) = Commands.Export();
        var orders = new List<SaveOrder>();
        foreach (var (o, tick, seq) in pending)
            orders.Add(new SaveOrder { Tick = tick, Sequence = seq, Kind = o.Kind, Target = SaveData.V(o.Target), Units = o.Units, Vehicles = o.Vehicles, Value = o.Value });
        data.Orders = orders.ToArray();
        data.NextSequence = next;
        return data;
    }

    private static SaveSoldier SaveOf(Soldier s, int vehicle, int seat) => new()
    {
        Id = s.Id,
        Vehicle = vehicle,
        Seat = seat,
        Pos = SaveData.V(s.Position),
        Prev = SaveData.V(s.PreviousPosition),
        Slot = SaveData.V(s.SlotOffset),
        Hp = s.Hp,
        Facing = s.Facing,
        FireCooldown = s.FireCooldown,
        HitFlash = s.HitFlash,
        FlashGap = s.FlashGap,
        HealGlow = s.HealGlow,
        BoardRepath = s.BoardRepath,
        BoardTarget = s.BoardTarget?.Index ?? -1,
        Ammo = s.Ammo,
        Stance = s.Stance,
        AttackMove = s.AttackMove,
        LightOn = s.LightOn,
        Path = SaveData.Path(s.Waypoints),
        Items = s.Items.ToArray(),
        TreatLeft = s.TreatLeft,
        MedkitReady = s.MedkitReadyTick,
    };

    /// <summary>Tohumdan yeni kurulmuş, henüz adım atmamış açık dünya savaşına kaydı uygular.</summary>
    public void Restore(SaveData data)
    {
        if (!CanSave) throw new InvalidOperationException("Yükleme yalnızca açık dünyada desteklenir.");
        if (!SaveData.Supports(data.SchemaVersion)) throw new InvalidDataException($"Desteklenmeyen kayıt sürümü {data.SchemaVersion}.");
        if (data.Seed != Seed) throw new InvalidDataException("Kayıt başka bir dünya tohumuna ait.");
        if (Tick != 0) throw new InvalidOperationException("Kayıt yalnızca yeni kurulmuş savaşa uygulanır.");

        Tick = data.Tick;
        DayNight = data.DayNight;
        _startHour = data.StartHour;
        Kills = data.Kills;
        _rng.Restore(data.Draws);
        GrenadeCooldownLeft = data.Squad.GrenadeCooldown;
        OverdriveLeft = data.Squad.Overdrive;
        _soldierHitSoundCooldown = data.Squad.HitSoundCooldown;
        _destPoint = SaveData.V(data.Squad.Dest);
        _dragging = data.Squad.Dragging;
        _formationSet = data.Squad.FormationSet;
        _lastDragTarget = SaveData.V(data.Squad.LastDragTarget);
        _lastDragTime = data.Squad.LastDragTime;

        // Askerler: kayıtta olmayan ölmüştür
        var byId = new Dictionary<int, Soldier>();
        foreach (var s in Soldiers) byId[s.Id] = s;
        foreach (var v in Vehicles) foreach (var c in v.Crew) byId[c.Id] = c;
        Soldiers.Clear();
        foreach (var v in Vehicles) v.Crew.Clear();
        foreach (var d in data.Vehicles)
        {
            if (d.Index < 0 || d.Index >= Vehicles.Count) throw new InvalidDataException("Kayıttaki araç bu dünyada yok.");
            var v = Vehicles[d.Index];
            v.Position = SaveData.V(d.Pos);
            v.PreviousPosition = SaveData.V(d.Prev);
            v.Facing = d.Facing;
            v.CurrentSpeed = d.Speed;
            v.LightsOn = d.LightsOn;
            v.Hp = data.SchemaVersion >= 2 ? d.Hp : v.MaxHp;
            v.Fuel = data.SchemaVersion >= 2 ? d.Fuel : v.MaxFuel;
            if (v is HealStation h) h.Stock = d.Stock;
            SaveData.Path(d.Path, v.Waypoints);
            v.LastDriveTarget = SaveData.V(d.LastDriveTarget);
            v.LastDriveTime = d.LastDriveTime;
            v.BlockedTicks = d.BlockedTicks;
        }
        foreach (var d in data.Soldiers)
        {
            var s = byId[d.Id];
            s.Position = SaveData.V(d.Pos);
            s.PreviousPosition = SaveData.V(d.Prev);
            s.SlotOffset = SaveData.V(d.Slot);
            s.Hp = d.Hp;
            s.Facing = d.Facing;
            s.FireCooldown = d.FireCooldown;
            s.HitFlash = d.HitFlash;
            s.FlashGap = d.FlashGap;
            s.HealGlow = d.HealGlow;
            s.BoardRepath = d.BoardRepath;
            s.BoardTarget = d.BoardTarget >= 0 ? Vehicles[d.BoardTarget] : null;
            s.Ammo = d.Ammo;
            s.Stance = d.Stance;
            s.AttackMove = d.AttackMove;
            s.LightOn = d.LightOn;
            SaveData.Path(d.Path, s.Waypoints);
            s.TreatLeft = d.TreatLeft;
            s.MedkitReadyTick = d.MedkitReady;
            if (d.Vehicle < 0) { s.Riding = null; Soldiers.Add(s); }
            else { s.Riding = Vehicles[d.Vehicle]; Vehicles[d.Vehicle].Crew.Add(s); }
        }

        Grenades.Clear();
        foreach (var g in data.Grenades) Grenades.Add(new Grenade(SaveData.V(g.From), SaveData.V(g.To)) { Age = g.Age });

        RestoreInventories(data, byId);
        RestoreForts(data.SchemaVersion >= 4 ? data.Forts : null);
        data.Zombies.LegacyKinds |= data.SchemaVersion < 3;
        Population!.Import(this, data.Zombies, id => byId.TryGetValue(id, out var s) && s.Alive ? s : null);
        var taken = new HashSet<int>(data.LootTaken);
        foreach (var c in Loot!.All) if (taken.Contains(c.Id)) Loot.Take(c);

        var pending = new List<(BattleOrder, long, long)>();
        foreach (var o in data.Orders)
            pending.Add((new BattleOrder(o.Kind, SaveData.V(o.Target), o.Units, o.Vehicles, o.Value), o.Tick, o.Sequence));
        Commands.Import(pending, data.NextSequence);
        Events.Clear();
        Tracers.Clear();
    }

    public string SaveJson() => SaveText(Capture());
    internal static string SaveText(SaveData data) => JsonSerializer.Serialize(data, Json);

    public static SaveData ParseSave(string json) =>
        JsonSerializer.Deserialize<SaveData>(json, Json) ?? throw new InvalidDataException("Kayıt okunamadı.");

    /// <summary>Kaydı geçici dosyaya yazıp yerine taşır: yarım kalan yazma eski kaydı bozmaz.</summary>
    public static void WriteAtomic(string path, string json)
    {
        string full = ProjectSettings.GlobalizePath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        string temp = full + ".tmp";
        File.WriteAllText(temp, json);
        File.Move(temp, full, overwrite: true);
    }

    /// <summary>Kayıt metni; dosya yoksa null.</summary>
    public static string? ReadSave(string path)
    {
        string full = ProjectSettings.GlobalizePath(path);
        return File.Exists(full) ? File.ReadAllText(full) : null;
    }
}
