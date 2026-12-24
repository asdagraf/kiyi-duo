using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace AshesOfOrder;

/// <summary>
/// v0.21 envanter paneli (I): yaşayan her asker için bir kart. Veren asker mavi çerçevelidir; diğer kartlardaki → düğmesi
/// verenden o askere aktarır; herhangi bir satır başka karta sürüklenerek de verilir (<see cref="GearCard"/>). Panel yalnızca okur ve emir gönderir, simülasyon durumunu değiştirmez.
/// </summary>
public partial class InventoryPanel : PanelContainer
{
    // İlk satır silahın mermisi, sonrakiler tanım sırasıyla çantadakiler
    private static readonly ItemKind[] Kinds = [ItemKind.Ammo, .. ItemCatalog.All.Select(d => d.Kind)];
    private static readonly Color Sand = new("e5e5d8"), Dim = new("8d968f"), Mint = new("a9d3b1"), Amber = new("f2c578"), Blue = new("8cd9ff");

    // Liste yüksekliği sabittir: dört satır görünür, fazlası kayar
    private const int RowHeight = 28, RowGap = 3, VisibleRows = 4, ScrollWidth = 8, ColumnGap = 3;
    internal const int ListHeight = VisibleRows * RowHeight + (VisibleRows - 1) * RowGap;
    private readonly Dictionary<string[], ImageTexture> _icons = new();

    private sealed class Card
    {
        public int Id = -1;
        public GearCard Root = null!;
        public Label Name = null!, State = null!, Weapon = null!, Bag = null!, Note = null!;
        public TextureRect WeaponIcon = null!;
        public ProgressBar Fill = null!;
        public ScrollContainer Scroll = null!;
        public VBoxContainer List = null!;
        public readonly Label?[] Units = new Label?[Kinds.Length];
        public readonly Label[] Counts = new Label[Kinds.Length];
        public readonly GearRow[] Rows = new GearRow[Kinds.Length];
        public readonly int[] Amounts = new int[Kinds.Length];
        public int Clip;
        public readonly Button[] Give = new Button[Kinds.Length];
    }

    private readonly Card[] _cards = new Card[4];
    private readonly Label _title = new();
    private StyleBoxFlat _plain = null!, _giverBox = null!, _selectedBox = null!;
    private Action<int> _pick = null!;
    private Action<int, int, ItemKind> _give = null!;
    private Func<int, int, ItemKind, TransferCheck> _check = null!;
    private int _giver = -1;
    private bool _canOrder;

    private static StyleBoxFlat Box(Color fill, Color border, int width, float margin)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetCornerRadiusAll(4);
        box.SetBorderWidthAll(width);
        box.SetContentMarginAll(margin);
        return box;
    }

    private static Label Text(Container parent, int size, Color color, bool expand = false)
    {
        var label = new Label { MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        if (expand) label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        parent.AddChild(label);
        return label;
    }

    internal static void StyleButton(Button b, int size)
    {
        b.FocusMode = FocusModeEnum.None;
        b.ActionMode = BaseButton.ActionModeEnum.Press;
        b.MouseDefaultCursorShape = CursorShape.PointingHand;
        b.AddThemeFontSizeOverride("font_size", size);
        b.AddThemeStyleboxOverride("normal", Box(new Color("35413e"), Mint with { A = 0.5f }, 1, 2));
        b.AddThemeStyleboxOverride("hover", Box(new Color("4c5c55"), Mint, 1, 2));
        b.AddThemeStyleboxOverride("pressed", Box(new Color("5d7168"), Mint, 1, 2));
        b.AddThemeStyleboxOverride("disabled", Box(new Color("222a28"), new Color("2f3836"), 1, 2));
        b.AddThemeColorOverride("font_color", Mint);
        b.AddThemeColorOverride("font_disabled_color", new Color("59625d"));
    }

    /// <summary>pick: karta tıklanan asker veren olur. send: (veren, alan, eşya) aktarımı.
    /// check: aynı aktarım şu an geçerli mi. close: kapatma düğmesi.</summary>
    public void Setup(Action<int> pick, Action<int, int, ItemKind> send, Func<int, int, ItemKind, TransferCheck> check, Action close)
    {
        _pick = pick;
        _give = send;
        _check = check;
        SetupDrag();
        Visible = false;
        SetAnchorsPreset(LayoutPreset.CenterBottom);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Begin;
        OffsetTop = OffsetBottom = -86f;
        OffsetLeft = OffsetRight = -48f;   // mini haritaya pay
        AddThemeStyleboxOverride("panel", Box(new Color("141b1af5"), new Color("35413e"), 1, 12));
        _plain = Box(new Color("1d2624"), new Color("35413e"), 2, 10);
        _selectedBox = Box(new Color("1d2624"), Blue with { A = 0.35f }, 2, 10);
        _giverBox = Box(new Color("22302f"), Blue, 2, 10);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        AddChild(column);
        var head = new HBoxContainer();
        column.AddChild(head);
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _title.AddThemeFontSizeOverride("font_size", 14);
        _title.AddThemeColorOverride("font_color", Sand);
        head.AddChild(_title);
        var shut = new Button { Text = "Kapat (I)", CustomMinimumSize = new Vector2(76, 24) };
        StyleButton(shut, 12);
        shut.Pressed += close;
        head.AddChild(shut);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        column.AddChild(row);

        for (int i = 0; i < _cards.Length; i++)
        {
            var card = _cards[i] = new Card { Root = new GearCard { CustomMinimumSize = new Vector2(240, 0), MouseDefaultCursorShape = CursorShape.PointingHand } };
            card.Root.GuiInput += e =>
            {
                // Seçim bırakınca yapılır: satırı sürüklemek vereni ve seçimi değiştirmez
                if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click) return;
                if (click.Pressed) _dragged = false;
                else if (!_dragged && card.Id >= 0) _pick(card.Id);
                card.Root.AcceptEvent();
            };
            card.Root.CanDrop = data => CanDrop(card, data);
            card.Root.Drop = data => Drop(card, data);
            card.Root.MouseExited += () => { if (_hover == card.Id) _hover = -1; };
            row.AddChild(card.Root);
            var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            lines.AddThemeConstantOverride("separation", 4);
            card.Root.AddChild(lines);
            card.Name = Text(lines, 14, Sand);
            card.State = Text(lines, 12, Dim);
            var gun = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            gun.AddThemeConstantOverride("separation", 6);
            lines.AddChild(gun);
            card.WeaponIcon = Icon(gun);
            card.Weapon = Text(gun, 12, Sand);
            AddRow(card, lines, 0);
            AddBag(card, lines);

            // Yalnızca çantadakiler kayar; üst bilgiler ve durum satırı yerinde kalır
            card.Scroll = new ScrollContainer
            {
                CustomMinimumSize = new Vector2(0, ListHeight), MouseFilter = MouseFilterEnum.Pass, FocusMode = FocusModeEnum.None,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.Reserve
            };
            StyleScroll(card.Scroll.GetVScrollBar());
            card.Scroll.GuiInput += e =>
            {
                if (WheelStep(e) is not int step) return;
                card.Scroll.ScrollVertical += step * (RowHeight + RowGap);   // tekerlek adımı bir satır
                card.Scroll.AcceptEvent();
            };
            lines.AddChild(card.Scroll);
            card.List = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            card.List.AddThemeConstantOverride("separation", RowGap);
            card.Scroll.AddChild(card.List);
            for (int k = 1; k < Kinds.Length; k++) AddRow(card, card.List, k);
            card.Note = Text(lines, 12, Dim);
        }
    }

    /// <summary>Panel üstünde tekerlek haritayı yakınlaştırmaz.</summary>
    public override void _GuiInput(InputEvent e)
    {
        if (WheelStep(e) != null) AcceptEvent();
    }

    private static int? WheelStep(InputEvent e) => e is not InputEventMouseButton { Pressed: true } wheel ? null : wheel.ButtonIndex switch
    {
        MouseButton.WheelUp => -1,
        MouseButton.WheelDown => 1,
        _ => null,
    };

    private static void StyleScroll(VScrollBar bar)
    {
        StyleBoxFlat Track(Color color)
        {
            var box = Box(color, color, 0, 0);
            box.ContentMarginLeft = box.ContentMarginRight = ScrollWidth / 2f;
            return box;
        }
        bar.MouseDefaultCursorShape = CursorShape.Arrow;
        bar.AddThemeStyleboxOverride("scroll", Track(new Color("101614")));
        bar.AddThemeStyleboxOverride("grabber", Track(Mint with { A = 0.65f }));
        bar.AddThemeStyleboxOverride("grabber_highlight", Track(Mint));
        bar.AddThemeStyleboxOverride("grabber_pressed", Track(Mint.Lightened(0.2f)));
    }

    private static TextureRect Icon(Container parent)
    {
        var icon = new TextureRect
        {
            MouseFilter = MouseFilterEnum.Ignore, StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            TextureFilter = TextureFilterEnum.Nearest
        };
        parent.AddChild(icon);
        return icon;
    }

    private ImageTexture TextureOf(string[] art)
    {
        if (!_icons.TryGetValue(art, out var texture)) _icons[art] = texture = ItemIcons.Build(art);
        return texture;
    }

    /// <summary>Satır: ikon, ad, kapladığı yer (mermide yok), adet, → düğmesi. Mermi satırında kaydırma payı elle bırakılır.</summary>
    private void AddRow(Card card, Container parent, int k)
    {
        ItemKind kind = Kinds[k];
        var line = card.Rows[k] = new GearRow { MouseFilter = MouseFilterEnum.Pass, CustomMinimumSize = new Vector2(0, RowHeight) };
        line.Drag = () => StartDrag(card, k);
        line.AddThemeConstantOverride("separation", ColumnGap);
        parent.AddChild(line);
        Icon(line).Texture = TextureOf(ItemCatalog.Icon(kind));
        var name = Text(line, 12, Sand, expand: true);
        name.Text = ItemCatalog.Name(kind);
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;   // uzun ad kartı genişletmez
        name.ClipText = true;
        if (kind != ItemKind.Ammo)
        {
            var units = card.Units[k] = Text(line, 11, Dim);
            units.CustomMinimumSize = new Vector2(28, 0);
            units.HorizontalAlignment = HorizontalAlignment.Right;
        }
        card.Counts[k] = Text(line, 13, Sand);
        card.Counts[k].CustomMinimumSize = new Vector2(16, 0);
        card.Counts[k].HorizontalAlignment = HorizontalAlignment.Right;
        var give = card.Give[k] = new Button { Text = "→", CustomMinimumSize = new Vector2(28, 22), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        StyleButton(give, 13);
        give.Pressed += () => _give(_giver, card.Id, kind);
        give.SetDragForwarding(default, Callable.From((Vector2 _, Variant data) => CanDrop(card, data)), Callable.From((Vector2 _, Variant data) => Drop(card, data)));
        line.AddChild(give);
        if (kind == ItemKind.Ammo) line.AddChild(new Control { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(ScrollWidth - ColumnGap, 0) });
    }

    /// <summary>Ortak çanta doluluğu: yazı ve çubuk.</summary>
    private static void AddBag(Card card, Container lines)
    {
        card.Bag = Text(lines, 13, Mint);
        card.Fill = new ProgressBar
        {
            MaxValue = Inventory.Capacity, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 6), MouseFilter = MouseFilterEnum.Ignore
        };
        card.Fill.AddThemeStyleboxOverride("background", Box(new Color("101614"), new Color("35413e"), 0, 0));
        card.Fill.AddThemeStyleboxOverride("fill", Box(Colors.White, Colors.White, 0, 0));
        lines.AddChild(card.Fill);
    }

    /// <summary>Kartları yaşayan askerlerle doldurur. pending: işlenmemiş aktarım emirlerinin asker ve eşya başına net etkisi.</summary>
    public void Refresh(Battle battle, int giver, IReadOnlyCollection<int> selected, bool canOrder, Dictionary<(int Id, ItemKind Kind), int> pending)
    {
        _giver = giver;
        _canOrder = canOrder;
        Soldier? from = battle.FindSoldier(giver, out _);
        _title.Text = from == null ? "ENVANTER" : $"ENVANTER   ·   Veren: {Main.Tag(from)}   ·   → ile ver veya eşyayı başka karta sürükle; karta tıklayarak vereni değiştir";
        int shown = 0;
        for (int id = 0; id < _cards.Length; id++)
        {
            if (battle.FindSoldier(id, out Vehicle? vehicle) is not Soldier s) continue;
            Card card = _cards[shown++];
            card.Id = id;
            card.Clip = Battle.AmmoClip(s.Role);
            card.Root.Visible = true;
            bool giving = id == giver, near = battle.CanReach(giver, id);
            card.Root.AddThemeStyleboxOverride("panel", giving ? _giverBox : Contains(selected, id) ? _selectedBox : _plain);
            card.Name.Text = $"{RoleStats.Name(s.Role)} {Main.Tag(s)}";
            card.Name.AddThemeColorOverride("font_color", giving ? Blue : Sand);
            card.State.Text = $"Can {Mathf.CeilToInt(s.Hp)}/{s.MaxHp:0}   ·   {(vehicle == null ? "Dışarıda" : vehicle.Name)}";
            card.WeaponIcon.Texture = TextureOf(ItemIcons.Weapon(s.Role));
            card.Weapon.Text = $"Silah: {RoleStats.Weapon(s.Role)}";
            int moved = Main.LoadDelta(pending, id, ItemKind.Medkit), used = s.Items.Used + moved;
            card.Bag.Text = $"Çanta: {used}/{Inventory.Capacity}";
            card.Bag.AddThemeColorOverride("font_color", moved != 0 || used >= Inventory.Capacity ? Amber : Mint);
            card.Fill.Value = used;
            card.Fill.SelfModulate = used >= Inventory.Capacity ? Amber : Mint;
            for (int k = 0; k < Kinds.Length; k++)
            {
                ItemKind kind = Kinds[k];
                int delta = pending.GetValueOrDefault((id, kind)), count = Battle.GearCount(s, kind) + delta;
                card.Amounts[k] = count;
                card.Rows[k].MouseDefaultCursorShape = canOrder && count > 0 ? CursorShape.Drag : CursorShape.PointingHand;
                card.Counts[k].Text = kind == ItemKind.Ammo ? $"{count}/{RoleStats.MaxAmmo(s.Role)}" : count.ToString();
                card.Counts[k].AddThemeColorOverride("font_color", delta != 0 ? Amber : count == 0 ? Dim : Sand);
                if (card.Units[k] is Label units) units.Text = $"{count * ItemCatalog.Of(kind).Size} yer";
                Button give = card.Give[k];
                // Verende düğme görünmez ama yeri kalır: sütunlar bütün kartlarda hizalıdır
                give.Modulate = giving ? Colors.Transparent : Colors.White;
                give.MouseFilter = giving ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
                if (giving) continue;
                TransferCheck check = battle.CheckTransfer(giver, id, kind, out int n, pending.GetValueOrDefault((giver, kind)), Main.LoadDelta(pending, id, kind));
                give.Disabled = !canOrder || check != TransferCheck.Ok;
                give.TooltipText = check == TransferCheck.Ok ? $"{Main.Tag(from!)} → {Main.Tag(s)}: {n} {ItemCatalog.Name(kind)}" : Reason(check);
            }
            card.Note.Text = giving ? "Veren" : !near ? "Yakında değil" : used >= Inventory.Capacity ? "Yakında  ·  Çanta dolu, yer yok" : "Yakında";
            card.Note.AddThemeColorOverride("font_color", giving ? Blue : near ? Mint : Amber);
            ShowDrop(card);
        }
        for (int i = shown; i < _cards.Length; i++)
        {
            _cards[i].Id = -1;
            _cards[i].Root.Visible = false;
        }
        ResetSize();   // kart sayısı azalınca daralır
    }

    private static bool Contains(IReadOnlyCollection<int> ids, int id)
    {
        foreach (int i in ids) if (i == id) return true;
        return false;
    }

    // ---------- Testler ----------

    internal Button GiveButton(int id, ItemKind kind) => CardOf(id).Give[Array.IndexOf(Kinds, kind)];
    internal string CountText(int id, ItemKind kind) => CardOf(id).Counts[Array.IndexOf(Kinds, kind)].Text;
    internal ScrollContainer ListScroll(int id) => CardOf(id).Scroll;
    internal VBoxContainer ItemList(int id) => CardOf(id).List;
    internal bool InList(int id, Control c) => CardOf(id).List.IsAncestorOf(c);
    internal Control[] FixedParts(int id) => CardOf(id) is var c ? [c.Name, c.State, c.Weapon, c.Give[0], c.Bag, c.Fill, c.Note] : [];
    internal string BagText(int id) => CardOf(id).Bag.Text;
    internal string NoteText(int id) => CardOf(id).Note.Text;
    internal string WeaponText(int id) => CardOf(id).Weapon.Text;
    internal Control CardRoot(int id) => CardOf(id).Root;
    private Card CardOf(int id) => Array.Find(_cards, c => c.Id == id) ?? throw new InvalidOperationException($"no card for {id}");
}
