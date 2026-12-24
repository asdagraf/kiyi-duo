using System;
using System.Collections.Generic;

namespace AshesOfOrder;

/// <summary>
/// Taşınabilir eşya. Çantadakilerin sırası kayıt biçiminin parçasıdır: yeni eşya sona (Ammo'dan önce) eklenir.
/// Ammo çantada değil, silahın kendi mühimmat cebindedir; yalnızca aktarımda ve panelde eşya gibi geçer.
/// </summary>
public enum ItemKind : byte { Medkit, Grenade, Barricade, Mine, Ammo = 255 }

/// <summary>Bir eşyanın tanımı. Size: çantada kapladığı birim. Cache / BoxAmount: hangi ikmal kutusundan kaç adet çıktığı.
/// Icon: paneldeki piksel çizimi (<see cref="ItemIcons"/>).</summary>
public sealed record ItemDef(ItemKind Kind, string Name, int Size, CacheKind Cache, int BoxAmount, string[] Icon);

/// <summary>
/// Çantaya giren eşyaların tek tanım yeri. Yeni eşya için <see cref="ItemKind"/> değeri ve buraya bir satır eklemek; kapasite,
/// toplama, aktarım, düşen çanta, kayıt ve panel için yeterlidir.
/// </summary>
public static class ItemCatalog
{
    public static readonly IReadOnlyList<ItemDef> All = new ItemDef[]
    {
        new(ItemKind.Medkit, "İlk Yardım Kiti", 1, CacheKind.Medkit, 1, ItemIcons.Medkit),
        new(ItemKind.Grenade, "El Bombası", 1, CacheKind.Grenade, 2, ItemIcons.Grenade),
        new(ItemKind.Barricade, "Portatif Barikat", 2, CacheKind.Fort, 2, ItemIcons.Barricade),
        new(ItemKind.Mine, "Kara Mayını", 2, CacheKind.Mine, 2, ItemIcons.Mine),
    };

    static ItemCatalog()
    {
        for (int i = 0; i < All.Count; i++)
            if ((int)All[i].Kind != i || All[i].Size < 1) throw new InvalidOperationException($"Eşya tanımı sırası veya boyutu hatalı: {All[i].Name}");
    }

    public static bool Has(ItemKind kind) => (int)kind < All.Count;
    public static ItemDef Of(ItemKind kind) => All[(int)kind];
    public static string Name(ItemKind kind) => kind == ItemKind.Ammo ? "Mermi" : Of(kind).Name;

    public static string[] Icon(ItemKind kind) => kind == ItemKind.Ammo ? ItemIcons.Ammo : Of(kind).Icon;

    /// <summary>İkmal kutusundan çıkan çanta eşyası; mermi, sağlık, yakıt ve tamir kutusunda null.</summary>
    public static ItemDef? From(CacheKind cache)
    {
        foreach (var d in All) if (d.Cache == cache) return d;
        return null;
    }
}
