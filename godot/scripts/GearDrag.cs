using System;
using Godot;

namespace AshesOfOrder;

/// <summary>Sürüklenebilen eşya satırı. Sürüklenecek bir şey yoksa kaynak varsayılan (Nil) döndürür.</summary>
public partial class GearRow : HBoxContainer
{
    public Func<Variant>? Drag;
    public override Variant _GetDragData(Vector2 at) => Drag?.Invoke() ?? default;
}

/// <summary>Eşya bırakılabilen asker kartı. Karttaki → düğmeleri de sürüklemeyi buraya iletir.</summary>
public partial class GearCard : PanelContainer
{
    public Func<Variant, bool>? CanDrop;
    public Action<Variant>? Drop;
    public override bool _CanDropData(Vector2 at, Variant data) => CanDrop?.Invoke(data) ?? false;
    public override void _DropData(Vector2 at, Variant data) => Drop?.Invoke(data);
}

/// <summary>
/// Kartlar arası sürükle-bırak. Taşınan veri (veren asker, eşya) çiftidir; denetim ve aktarım → düğmesiyle aynı yoldan,
/// emir kuyruğundan geçer. Sürükleme sırasında simülasyon sürebilir: vurgu her karede yeniden denetlenir.
/// </summary>
public partial class InventoryPanel
{
    private (int From, ItemKind Kind)? _drag;
    private int _hover = -1;            // sürüklenen eşyanın üzerinde durduğu askerin kimliği
    private bool _dragged;              // bu basışta sürükleme başladı: bırakma tık sayılmaz
    private StyleBoxFlat _acceptBox = null!, _rejectBox = null!;

    private void SetupDrag()
    {
        _acceptBox = Box(new Color("1f3527"), new Color("5fe07f"), 2, 10);
        _rejectBox = Box(new Color("3a2222"), new Color("ff5a4a"), 2, 10);
    }

    private static string Reason(TransferCheck check) => check switch
    {
        TransferCheck.Far => "Yakında değil",
        TransferCheck.WrongAmmo => "Mermi uyumsuz: silahlar farklı",
        TransferCheck.Empty => "Verende yok",
        TransferCheck.Full => "Yer yok",
        _ => "",
    };

    private Variant StartDrag(Card card, int k)
    {
        if (!_canOrder || card.Id < 0 || card.Amounts[k] <= 0) return default;
        ItemKind kind = Kinds[k];
        _drag = (card.Id, kind);
        _hover = -1;
        _dragged = true;
        SetDragPreview(Preview(kind, kind == ItemKind.Ammo ? Math.Min(card.Amounts[k], card.Clip) : 1));
        return new Vector2I(card.Id, (int)kind);
    }

    /// <summary>İmlecin sağ altında eşyanın ikonu ve adı; mermide geçecek miktar da yazar.</summary>
    private Control Preview(ItemKind kind, int amount)
    {
        var box = new PanelContainer { Position = new Vector2(14, 10) };
        box.AddThemeStyleboxOverride("panel", Box(new Color("141b1af0"), Mint, 1, 5));
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 6);
        box.AddChild(line);
        Icon(line).Texture = TextureOf(ItemCatalog.Icon(kind));
        Text(line, 13, Sand).Text = kind == ItemKind.Ammo ? $"{amount} {ItemCatalog.Name(kind)}" : ItemCatalog.Name(kind);
        var root = new Control();   // Godot önizlemenin kökünü imlece taşır; pay çocukta kalır
        root.AddChild(box);
        return root;
    }

    private static bool Read(Variant data, out int from, out ItemKind kind)
    {
        from = -1;
        kind = default;
        if (data.VariantType != Variant.Type.Vector2I) return false;
        Vector2I pair = data.AsVector2I();
        (from, kind) = (pair.X, (ItemKind)pair.Y);
        return true;
    }

    private bool CanDrop(Card card, Variant data)
    {
        if (_drag == null || card.Id < 0 || !Read(data, out int from, out ItemKind kind)) return false;
        _hover = card.Id;
        return _check(from, card.Id, kind) == TransferCheck.Ok;
    }

    private void Drop(Card card, Variant data)
    {
        if (card.Id >= 0 && Read(data, out int from, out ItemKind kind)) _give(from, card.Id, kind);   // koşullar emirden önce yeniden denetlenir
    }

    /// <summary>Üzerinde durulan kartın çerçevesi ve nedeni; veren kartta vurgu yoktur.</summary>
    private void ShowDrop(Card card)
    {
        if (_drag is not { } drag || _hover != card.Id || drag.From == card.Id) return;
        TransferCheck check = _check(drag.From, card.Id, drag.Kind);
        bool ok = check == TransferCheck.Ok;
        card.Root.AddThemeStyleboxOverride("panel", ok ? _acceptBox : _rejectBox);
        card.Note.Text = ok ? "Bırak: aktar" : Reason(check);
        card.Note.AddThemeColorOverride("font_color", ok ? _acceptBox.BorderColor : _rejectBox.BorderColor);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd) { _drag = null; _hover = -1; }
        else if (what == NotificationVisibilityChanged && !Visible && _drag != null) GetViewport().GuiCancelDrag();
    }

    // ---------- Testler ----------

    internal bool Dragging => _drag != null;
    internal Control Row(int id, ItemKind kind) => (Control)GiveButton(id, kind).GetParent();
    /// <summary>1 yeşil, -1 kırmızı, 0 vurgusuz.</summary>
    internal int DropMark(int id) => CardRoot(id).GetThemeStylebox("panel") is var box && box == _acceptBox ? 1 : box == _rejectBox ? -1 : 0;
}
