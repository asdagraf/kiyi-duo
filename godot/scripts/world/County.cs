using Godot;
using System.Collections.Generic;

namespace AshesOfOrder;

public enum Land : byte { Meadow, Woods, Crops, Wheat, Water, Lawn, Pavement, Parking, Road, Bridge, Gravel, Runway, Bank }
public enum District : byte { Prairie, Forest, Farm, Lake, Downtown, Suburb, Village, Industry, Medical, Military, Airport }
public enum Stripe : byte { None, Runway }
public enum Prop : byte
{
    Pine, Oak, Dead, Log, Shrub, Reed, Rock, Grass, Lamp, Signal, Stop, Pole, Mail, Fence, Wire,
    Car, Truck, Bus, Tractor, Jeep, Container, Bin, Bench, Hydrant, Barricade, Pump, Billboard, Rail, Poplar, Sapling, Stump, Flowers, Leaves, Pebbles, Mud, Weeds, Medic, ArmyTruck, TippedTruck, Patrol, Charred, OpenCar, Luggage, Crates, Tent, Shed, Picnic
}
public enum House : byte
{
    Cottage, Colonial, Villa, Apartments, Trailer, Cabin, Ruin, Burnt, Farmhouse,
    Market, Fuel, Diner, Motel, Pharmacy, Garage, Office, Police, Fire, Church, Hospital, Clinic,
    Mill, Depot, Tank, WaterTower, Barn, Silo, Greenhouse, Barracks, Gate, Watch, Hangar, Terminal, University, Laboratory, Mall, Carport
}
public enum Roof : byte { Gable, Flat, Tin, Round, Tower, Steeple, Glass, Shed }
public enum Facade : byte { Siding, Brick, Concrete, Metal, Timber }
public readonly record struct Plan(string Name, int Width, int Depth, int Floors, Roof Roof, Facade Wall,
    int Color, int Cap, int Bays, string Sign = "", Prop? Accessory = null, int FloorHeight = 18, int Entry = 0);
public static class Catalogue
{
    public static readonly Dictionary<House, Plan> Plans = new()
    {
        [House.Cottage] = new("Müstakil ev", 3, 3, 1, Roof.Gable, Facade.Siding, 0xcdbb92, 0x734f43, 3, "", Prop.Mail),
        [House.Colonial] = new("İki katlı ev", 3, 3, 2, Roof.Gable, Facade.Siding, 0xb0bdbc, 0x485768, 3, "", Prop.Fence),
        [House.Villa] = new("Villa", 4, 3, 2, Roof.Gable, Facade.Brick, 0xc5926e, 0x514d4e, 4, "", Prop.Mail),
        [House.Apartments] = new("Apartman", 4, 4, 4, Roof.Flat, Facade.Brick, 0xa36450, 0x777a72, 5, "", Prop.Bin),
        [House.Trailer] = new("Karavan", 3, 2, 1, Roof.Tin, Facade.Metal, 0xbab6a0, 0x857e70, 3, "", Prop.Bench, 14),
        [House.Cabin] = new("Orman kulübesi", 3, 2, 1, Roof.Gable, Facade.Timber, 0x916444, 0x455956, 2, "", Prop.Log),
        [House.Ruin] = new("Terk edilmiş ev", 3, 3, 1, Roof.Gable, Facade.Timber, 0x97836b, 0x655750, 3, "", Prop.Dead),
        [House.Burnt] = new("Yanmış ev", 3, 3, 2, Roof.Gable, Facade.Brick, 0x67534b, 0x423936, 3, "", Prop.Dead),
        [House.Farmhouse] = new("Çiftlik evi", 4, 3, 2, Roof.Gable, Facade.Siding, 0xe1d8bd, 0x48595a, 4, "", Prop.Mail),
        [House.Market] = new("Market", 4, 3, 1, Roof.Flat, Facade.Brick, 0xb47c56, 0x827d73, 4, "MART", Prop.Bin, 22, 1),
        [House.Fuel] = new("Benzin istasyonu", 4, 2, 1, Roof.Flat, Facade.Siding, 0xd6cbb2, 0x887c6b, 3, "GAS", Prop.Pump),
        [House.Diner] = new("Diner", 4, 2, 1, Roof.Tin, Facade.Metal, 0x89b4ac, 0xb56049, 5, "DINER", Prop.Bench),
        [House.Motel] = new("Motel", 5, 2, 2, Roof.Tin, Facade.Siding, 0xceae86, 0x526765, 5, "MOTEL", Prop.Car),
        [House.Pharmacy] = new("Eczane", 3, 3, 1, Roof.Flat, Facade.Siding, 0xcdd5c6, 0x607568, 3, "RX", Prop.Bench),
        [House.Garage] = new("Tamirhane", 4, 3, 1, Roof.Shed, Facade.Metal, 0x868f92, 0x675c54, 2, "AUTO", Prop.Truck, 23),
        [House.Office] = new("İş merkezi", 4, 4, 6, Roof.Flat, Facade.Concrete, 0x9caaa9, 0x737879, 5, "", Prop.Bench, 16),
        [House.Police] = new("Karakol", 4, 3, 2, Roof.Flat, Facade.Concrete, 0x998e81, 0x4d5458, 4, "POLICE", Prop.Car),
        [House.Fire] = new("İtfaiye", 4, 3, 1, Roof.Flat, Facade.Brick, 0xb45941, 0x655f59, 3, "FIRE", Prop.Hydrant, 25),
        [House.Church] = new("Kilise", 3, 4, 1, Roof.Steeple, Facade.Siding, 0xe0d5b6, 0x535b60, 3, "", Prop.Oak, 26),
        [House.Hospital] = new("Hastane", 7, 5, 4, Roof.Flat, Facade.Concrete, 0xd2d5ca, 0x89918f, 7, "ER", Prop.Bench, 19, 3),
        [House.Clinic] = new("Klinik", 4, 3, 2, Roof.Flat, Facade.Brick, 0xceb594, 0x939684, 4, "+", Prop.Car),
        [House.Mill] = new("Fabrika", 6, 5, 2, Roof.Shed, Facade.Brick, 0x9f5941, 0x646968, 6, "", Prop.Container, 21),
        [House.Depot] = new("Lojistik deposu", 6, 4, 1, Roof.Tin, Facade.Metal, 0x858e94, 0x667278, 4, "", Prop.Truck, 28),
        [House.Tank] = new("Yakıt deposu", 3, 3, 1, Roof.Round, Facade.Metal, 0xc8c4ae, 0x9a9488, 0),
        [House.WaterTower] = new("Su kulesi", 2, 2, 1, Roof.Tower, Facade.Metal, 0xa4654c, 0x666864, 0),
        [House.Barn] = new("Ahır", 5, 4, 1, Roof.Gable, Facade.Timber, 0xb24d3e, 0x484c50, 3, "", Prop.Tractor, 26),
        [House.Silo] = new("Tahıl silosu", 2, 2, 1, Roof.Round, Facade.Metal, 0xa3a5a0, 0x6b7373, 0),
        [House.Greenhouse] = new("Sera", 4, 3, 1, Roof.Glass, Facade.Metal, 0x8ca89e, 0xabcac3, 5, "", Prop.Bin, 12),
        [House.Barracks] = new("Kışla", 5, 3, 1, Roof.Tin, Facade.Metal, 0x858463, 0x525f4f, 4, "", Prop.Jeep),
        [House.Gate] = new("Kontrol noktası", 2, 2, 1, Roof.Flat, Facade.Concrete, 0xada68b, 0x696e58, 2, "", Prop.Barricade, 14),
        [House.Watch] = new("Gözetleme kulesi", 2, 2, 1, Roof.Tower, Facade.Timber, 0x818263, 0x434f42, 0),
        [House.Hangar] = new("Uçak hangarı", 7, 5, 1, Roof.Shed, Facade.Metal, 0x9d9f9a, 0x777f82, 3, "", Prop.Truck, 31),
        [House.University] = new("Üniversite", 7, 4, 3, Roof.Gable, Facade.Brick, 0xa0624d, 0x4c625e, 7, "", Prop.Bench, 19, 3),
        [House.Laboratory] = new("Laboratuvar", 5, 4, 2, Roof.Flat, Facade.Metal, 0xb9c5bf, 0x758486, 5, "LAB", Prop.Bin, 19, 2),
        [House.Mall] = new("Alışveriş merkezi", 7, 5, 2, Roof.Flat, Facade.Concrete, 0xc7aa85, 0x817e74, 7, "MALL", Prop.Car, 22, 3),
        [House.Carport] = new("Müstakil garaj", 2, 2, 1, Roof.Gable, Facade.Siding, 0xb8b5a2, 0x545550, 1, "", null, 16),
        [House.Terminal] = new("Havaalanı", 5, 4, 2, Roof.Glass, Facade.Concrete, 0xbabdb7, 0x6e8888, 5, "AIR", Prop.Bus)
    };
}

public readonly record struct Building(House Type, Rect2I Lot, byte Variant, bool Mirror)
{
    public Plan Plan => Catalogue.Plans[Type];
    public Vector2I Door => Lot.End - (Mirror ? new Vector2I(0, Lot.Size.Y - Plan.Entry - 1) :
        new Vector2I(Lot.Size.X - Plan.Entry - 1, 0));
    public int Damage => Type == House.Burnt ? 90 : Type == House.Ruin ? 50 : 0;
}
public readonly record struct Detail(Vector2I Cell, Prop Kind, byte Variant, bool Mirror);
public sealed class Chunk
{
    internal readonly List<RoadLine> Roads = new();
    public const int Side = 32;
    public readonly List<Detail> Props = new();
    public readonly List<int> Buildings = new();
}
public sealed class County
{
    public readonly int Seed, Size, Columns;
    public readonly Land[] Tiles;
    public readonly District[] Zones;
    public readonly Stripe[] Marks;
    public readonly byte[] Paths;
    public readonly bool[] Blocked;
    public readonly Chunk[] Chunks;
    public readonly List<Building> Buildings = new();
    public readonly List<(string Name, Vector2I Cell)> Sites = new();
    public Vector2I Start => Sites[0].Cell;
    public int Index(int x, int y) => x + y * Size;
    public bool Has(int x, int y) => (uint)x < Size && (uint)y < Size;
    public Chunk At(int x, int y) => Chunks[x / Chunk.Side + y / Chunk.Side * Columns];
    public static bool IsRoad(Land t) => t is Land.Road or Land.Bridge or Land.Gravel;

    internal County(int seed, int size)
    {
        Seed = seed;
        Size = size;
        Columns = size / Chunk.Side;
        Tiles = new Land[size * size];
        Zones = new District[Tiles.Length];
        Paths = new byte[Tiles.Length];
        Marks = new Stripe[Tiles.Length];
        Blocked = new bool[Tiles.Length];
        Chunks = new Chunk[Columns * Columns];
        for (int i = 0; i < Chunks.Length; i++) Chunks[i] = new();
    }
}
