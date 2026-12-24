using Godot;

namespace AshesOfOrder;

public enum BattleEventKind
{
    Shot,          // asker ateş etti (Position = namlu, Direction = atış yönü)
    BulletHit,     // mermi zombiye isabet etti (Position = zombi)
    Ram,           // ambulans zombiye çarptı (Strength = 0..1 çarpma şiddeti)
    ZombieDied,    // zombi öldü (Strength = zombi boyutu)
    SoldierHit,    // asker ısırıldı (karede en fazla bir kez, kısıtlı aralıkla)
    CrateDropped,  // ikmal sandığı düştü (Strength = (float)CrateKind)
    CratePicked,   // ikmal sandığı toplandı (Strength = (float)CrateKind)
    GrenadeThrown, // el bombası atıldı (Position = atan asker, Direction = hedef yönü)
    GrenadeExploded, // el bombası patladı (Position = patlama merkezi, Strength = vurulan zombi sayısı)
    LootPicked,    // kalıcı ikmal alındı (Strength = (float)CacheKind, Direction.X = eklenen miktar)
    VehicleHit,    // zombi araca vurdu (Position = araç, kısıtlı aralıkla)
    VehicleBroken, // araç bozuldu (Strength = araç sırası)
    Scream,        // Çığlıkçı bağırdı (Strength = çekim yarıçapı)
    VehicleEmpty,  // yakıt bitti (Strength = araç sırası)
    FortPlaced,    // barikat veya mayın kuruldu (Strength = (float)FortKind)
    BarricadeHit,  // zombi barikata vurdu (kısıtlı aralıkla, Strength = zombi boyutu)
    BarricadeBroken, // barikat yıkıldı
    MineExploded,  // mayın patladı (Strength = vurulan zombi sayısı)
    MedkitUsed,    // ilk yardım başladı (Position = yaralı, Strength = yaralının kimliği)
    GearGiven,     // askerler arası aktarım (Position = alan, Direction.X = miktar, Strength = ItemKind)
    GearDropped,   // ölen askerin ekipmanı yere düştü (Strength = askerin kimliği)
}

/// <summary>Simülasyonun bir karede ürettiği olay; çizim ve ses katmanı tarafından tüketilir.</summary>
public readonly record struct BattleEvent(BattleEventKind Kind, Vector2 Position, Vector2 Direction, float Strength);
