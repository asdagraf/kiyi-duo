using System;
using System.Collections.Generic;
using Godot;

namespace AshesOfOrder;

/// <summary>
/// Envanter ikonları: her satır bir piksel sırası, her harf <see cref="Palette"/> içindeki bir renk, nokta saydam. Çizim
/// 14×14 pikseldir ve 2 kat büyütülür (28×28). Yeni eşyanın çizimi buraya, adı <see cref="ItemCatalog"/> satırına yazılır.
/// </summary>
public static class ItemIcons
{
    public const int Scale = 2, Pixels = 14;

    private static readonly Dictionary<char, Color> Palette = new()
    {
        ['k'] = new("0b100f"), ['W'] = new("f2f3ec"), ['l'] = new("b9c0b6"),       // kontur, beyaz, açık gri
        ['m'] = new("8f9a98"), ['M'] = new("5f6b69"),                              // çelik
        ['g'] = new("5f7f3a"), ['G'] = new("86a955"),                              // haki yeşil
        ['y'] = new("f0c24a"), ['Y'] = new("c78f2c"), ['c'] = new("c8693a"),       // pirinç, bakır
        ['b'] = new("b98a52"), ['B'] = new("8c6236"),                              // ahşap
        ['r'] = new("e0403a"), ['R'] = new("ff9a86"),                              // kırmızı, parlama
        ['d'] = new("4d5a4a"), ['D'] = new("6f7f68"),                              // mayın gövdesi
        ['s'] = new("5cb8d6"),                                                     // dürbün camı
    };

    public static readonly string[] Medkit =
    [
        "..............",
        "....kkkkkk....",
        "....kllllk....",
        ".kkkkkkkkkkkk.",
        "kWWWWWWWWWWWWk",
        "kWWWWWrrWWWWWk",
        "kWWWWWrrWWWWWk",
        "kWWWrrrrrrWWWk",
        "kWWWrrrrrrWWWk",
        "kWWWWWrrWWWWWk",
        "kWWWWWrrWWWWWk",
        "kllllllllllllk",
        ".kkkkkkkkkkkk.",
        "..............",
    ];

    public static readonly string[] Grenade =
    [
        ".....kkkk.....",
        "....kyyyykkk..",
        "....kmmmmmmmk.",
        ".....kmmkkkmk.",
        "...kkkmmkk.mk.",
        "..kgGgkkGgkmk.",
        ".kgGGgkgGggkk.",
        ".kkkkkkkkkkkk.",
        ".kGGgkgGgkggk.",
        ".kGggkggkgggk.",
        ".kkkkkkkkkkkk.",
        "..kggkggkggk..",
        "...kggkggkk...",
        "....kkkkk.....",
    ];

    public static readonly string[] Barricade =
    [
        ".kkk......kkk.",
        ".kbk......kbk.",
        "kkkkkkkkkkkkkk",
        "kbbbbbbbbbbbbk",
        "kBmBBBBBBBBmBk",
        "kkkkkkkkkkkkkk",
        ".kbk......kbk.",
        ".kBk......kBk.",
        "kkkkkkkkkkkkkk",
        "kbbbbbbbbbbbbk",
        "kBmBBBBBBBBmBk",
        "kkkkkkkkkkkkkk",
        ".kBk......kBk.",
        ".kkk......kkk.",
    ];

    public static readonly string[] Mine =
    [
        "..............",
        "......kk......",
        ".....kRrk.....",
        ".....krrk.....",
        "...kkkkkkkk...",
        ".kkDDDDDDDDkk.",
        "kDDDyDDDDyDDDk",
        "kDDDDDDDDDDDDk",
        "kddDDDDDDDDddk",
        "kddddddddddddk",
        ".kkMMMMMMMMkk.",
        "...kkkkkkkk...",
        "..............",
        "..............",
    ];

    public static readonly string[] Ammo =
    [
        "..............",
        ".kk...kk...kk.",
        ".cc...cc...cc.",
        "kcck.kcck.kcck",
        "kcck.kcck.kcck",
        "kkkk.kkkk.kkkk",
        "kyYk.kyYk.kyYk",
        "kyYk.kyYk.kyYk",
        "kyYk.kyYk.kyYk",
        "kyYk.kyYk.kyYk",
        "kyYk.kyYk.kyYk",
        "kkkk.kkkk.kkkk",
        "kyYk.kyYk.kyYk",
        "kkkk.kkkk.kkkk",
    ];

    private static readonly string[] Rifle =
    [
        "...........mm.......m.",
        "bbb..mmmmmmmmmmmm...m.",
        "bbbbbmMMMMMMMbbbbmmmmm",
        "bBBBbmMMMMMMMBBBB.....",
        "bb...bb.mm............",
        ".....bb..mm...........",
        ".....b...mm...........",
    ];

    private static readonly string[] Shotgun =
    [
        "......................",
        "bb....mmmmmmmmmmmmmmmm",
        "bbbbbmMMMMmmmmmmmmmmmm",
        "bBBBbmMMMM.bbbbbb.....",
        "bBB..bb.m..BBBBBB.....",
        "b....bb...............",
        "......................",
    ];

    private static readonly string[] Sniper =
    [
        ".....smmmmmmms........",
        ".......m...m..........",
        "bbb..mmmmmmmmmmmmmmmmm",
        "bbbbbmMMMMMMbbbb......",
        "bBBBbbBBBBBBBBB.......",
        "bb...bb.mm...m.m......",
        ".....b..mm..m...m.....",
    ];

    /// <summary>Silahın yandan görünüşü (22×7 piksel, 44×14).</summary>
    public static string[] Weapon(SoldierRole role) => role switch
    {
        SoldierRole.Shotgunner => Shotgun,
        SoldierRole.Sniper => Sniper,
        _ => Rifle,
    };

    /// <summary>Çizimi keskin kenarlı dokuya çevirir. Satırlar eşit uzunlukta, renkler paletten olmalıdır.</summary>
    public static ImageTexture Build(string[] art)
    {
        int w = art[0].Length;
        using var image = Image.CreateEmpty(w * Scale, art.Length * Scale, false, Image.Format.Rgba8);
        for (int y = 0; y < art.Length; y++)
        {
            if (art[y].Length != w) throw new InvalidOperationException($"İkon satırı {y}: {art[y].Length} piksel, {w} olmalı");
            for (int x = 0; x < w; x++)
                if (art[y][x] != '.') image.FillRect(new Rect2I(x * Scale, y * Scale, Scale, Scale), Palette[art[y][x]]);
        }
        return ImageTexture.CreateFromImage(image);
    }
}
