using System.Collections.Generic;
using System.Linq;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>v0.21 kişisel envanter ve saha tıbbı sunumu: HUD satırları, K ve Q emirleri, yerdeki ekipman çantası.</summary>
public partial class Main
{
    private static readonly Color LootMedkit = new(0.96f, 0.97f, 1f), MedkitRed = new(0.90f, 0.22f, 0.22f);
    private static readonly Color BagCloth = new(0.42f, 0.36f, 0.26f), BagMark = new(1f, 0.86f, 0.42f);

    private Label? _squadInfo;
    private int[]? _throwers;      // bekleyen bomba emrinin askerleri (önizleme seçim değişse de doğru kalır)
    /// <summary>Envanter satırları (testler okur).</summary>
    internal string InventoryText => $"{_fortInfo?.Text}\n{_squadInfo?.Text}";
    internal string AmbulanceText => AmbulanceStatus();

    private InventoryPanel? _panel;
    private Button? _panelButton;
    private int _giver = -1;
    internal InventoryPanel? Panel => _panel;
    internal Button? PanelButton => _panelButton;
    private bool PanelOpen => _panel is { Visible: true };

    private void SetupInventoryPanel()
    {
        var hud = GetNode<CanvasLayer>("HUD");
        _panelButton = new Button { Text = "Envanter (I)", TooltipText = "I  ·  Envanter ve eşya aktarımı" };
        InventoryPanel.StyleButton(_panelButton, 13);
        hud.AddChild(_panelButton);
        _panelButton.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
        _panelButton.OffsetLeft = -176f;
        _panelButton.OffsetRight = -16f;
        _panelButton.OffsetTop = -210f;
        _panelButton.OffsetBottom = -182f;
        _panelButton.Pressed += TogglePanel;
        _panel = new InventoryPanel();
        hud.AddChild(_panel);
        _panel.Setup(PickGiver, Give, CheckGift, TogglePanel);
    }

    /// <summary>Aynı yerde aynı anda çıkan yazılar (çanta, ardışık aktarım) alt alta okunur.</summary>
    private void AddStacked(Vector2 at, string text, Color color)
    {
        int stacked = 0;
        foreach (var p in _popups) if (p.Age < 0.3f && p.Position.DistanceTo(at) < 2f * T) stacked++;
        _popups.Add((at - new Vector2(16f, 16f) * stacked, text, color, 0f));
    }

    private void TogglePanel()
    {
        if (_panel == null || !PanelOpen && !_time.CanOrder) return;
        _panel.Visible = !_panel.Visible;
        if (PanelOpen) RefreshPanel();
    }

    /// <summary>Karta tıklama: asker veren olur ve seçilir (araçtaysa aracı seçilir).</summary>
    private void PickGiver(int id)
    {
        if (!_time.CanOrder) return;
        _giver = id;
        _selection.SelectOnly(_battle, id);
        RefreshPanel();
    }

    /// <summary>Bekleyen emirler de sayılarak bu aktarım şu an verilebilir mi (düğme, sürükleme vurgusu ve emir için ortak).</summary>
    private TransferCheck CheckGift(int from, int to, ItemKind kind)
    {
        if (!_time.CanOrder) return TransferCheck.NoSoldier;
        var pending = PendingGifts();
        return _battle.CheckTransfer(from, to, kind, out _, pending.GetValueOrDefault((from, kind)), LoadDelta(pending, to, kind));
    }

    private void Give(int from, int to, ItemKind kind)
    {
        if (CheckGift(from, to, kind) != TransferCheck.Ok) return;
        _battle.Queue(BattleOrder.Give(from, to, kind));
        RefreshPanel();
    }

    /// <summary>Bekleyen aktarımların bir askerin doluluğuna etkisi: mermide adet, çanta eşyasında bütün türlerin birim toplamı.</summary>
    internal static int LoadDelta(Dictionary<(int Id, ItemKind Kind), int> pending, int id, ItemKind kind)
    {
        if (kind == ItemKind.Ammo) return pending.GetValueOrDefault((id, kind));
        int units = 0;
        foreach (var d in ItemCatalog.All) units += pending.GetValueOrDefault((id, d.Kind)) * d.Size;
        return units;
    }

    /// <summary>Kuyruktaki aktarımların net etkisi: duraklatmada verilen emirler panelde hemen görünür.</summary>
    private Dictionary<(int Id, ItemKind Kind), int> PendingGifts()
    {
        var net = new Dictionary<(int, ItemKind), int>();
        if (_battle.Commands.Count == 0) return net;
        foreach (var (order, _, _) in _battle.Commands.Export().Pending)
        {
            if (order.Kind != OrderKind.GiveItem || order.Units is not { Length: 2 } pair) continue;
            var kind = (ItemKind)order.Value;
            (int, ItemKind) from = (pair[0], kind), to = (pair[1], kind);
            if (_battle.CheckTransfer(pair[0], pair[1], kind, out int n, net.GetValueOrDefault(from), LoadDelta(net, pair[1], kind)) != TransferCheck.Ok) continue;
            net[from] = net.GetValueOrDefault(from) - n;
            net[to] = net.GetValueOrDefault(to) + n;
        }
        return net;
    }

    /// <summary>Veren: seçimdeki asker (veya seçili aracın mürettebatı). Seçim boşsa son veren, o da yoksa ilk yaşayan asker.</summary>
    private void RefreshPanel()
    {
        if (!PanelOpen) return;
        var chosen = new List<int>(_selection.SelectedSoldierIds);
        foreach (var v in _battle.Vehicles) if (_selection.IsSelected(v)) foreach (var c in v.Crew) chosen.Add(c.Id);
        if (_battle.FindSoldier(_giver, out _) == null || chosen.Count > 0 && !chosen.Contains(_giver))
            _giver = chosen.Count > 0 ? chosen[0] : FirstLiving();
        _panel!.Refresh(_battle, _giver, chosen, _time.CanOrder, PendingGifts());

        int FirstLiving()
        {
            for (int id = 0; id < 4; id++) if (_battle.FindSoldier(id, out _) != null) return id;
            return -1;
        }
    }

    private List<Soldier> SelectedSoldiers()
    {
        var list = new List<Soldier>();
        foreach (int id in _selection.SelectedSoldierIds) if (_battle.SoldierById(id) is { Alive: true } s) list.Add(s);
        return list;
    }

    internal static string Tag(Soldier s) => $"{RoleStats.Short(s.Role)}{s.Id + 1}";

    /// <summary>Seçili askerlerin üzerindeki toplam; işlenmemiş kurma emirleri düşülür.</summary>
    private int SelectedCount(ItemKind item)
    {
        int n = 0;
        foreach (var s in SelectedSoldiers()) n += s.Items[item];
        foreach (var o in _fortOrders) if (Battle.ItemOf(o.Kind) == item && _selection.SelectedSoldierIds.Contains(o.Builder)) n--;
        return n;
    }

    /// <summary>
    /// Tek asker seçiliyken adetler ve çanta doluluğu, birden fazlasında toplam ve alt satırda kişi başı döküm. Yerleştirme modunda alt
    /// satır modu anlatır.
    /// </summary>
    private void UpdateInventoryInfo()
    {
        if (_fortInfo == null || _squadInfo == null) return;
        var squad = SelectedSoldiers();
        if (Placing is FortKind mode && (squad.Count == 0 || FortLeft(mode) <= 0)) Placing = null;   // seçim değişti, bindi veya bitti
        _fortInfo.Modulate = Placing != null ? FortGood.Lightened(0.3f) : Colors.White;
        _squadInfo.Modulate = _fortInfo.Modulate;
        if (squad.Count == 0)
        {
            _fortInfo.Text = "Envanter: asker seç";
            _squadInfo.Text = "";
            _squadInfo.Visible = false;
            return;
        }
        Soldier? one = squad.Count == 1 ? squad[0] : null;
        string Item(string name, ItemKind item, string key, string extra = "") =>
            $"{name} {SelectedCount(item)} ({key}){extra}";
        string bomb = _battle.GrenadeCooldownLeft > 0f ? $" {Mathf.CeilToInt(_battle.GrenadeCooldownLeft)} sn" : "";
        long wait = one != null ? one.MedkitReadyTick - _battle.Tick : 0;
        string kit = wait > 0 ? $" {Mathf.CeilToInt(wait / (float)SimulationClock.Hz)} sn" : "";
        string who = one != null ? $"{RoleStats.Name(one.Role)} {Tag(one)}  ·  Çanta {one.Items.Used}/{Inventory.Capacity}" : $"{squad.Count} asker";
        _fortInfo.Text = $"{who}:  {Item("İlk yardım", ItemKind.Medkit, "K", kit)}   ·   {Item("Bomba", ItemKind.Grenade, "Q", bomb)}   ·   " +
                         $"{Item("Barikat", ItemKind.Barricade, "B")}   ·   {Item("Mayın", ItemKind.Mine, "T")}";
        if (Placing is FortKind kind)
            _squadInfo.Text = $"YERLEŞTİR: {(kind == FortKind.Barricade ? "BARİKAT" : "MAYIN")}  (sol tık kur, sağ tık / Esc bitir)";
        else if (one == null)
        {
            var parts = new List<string>();
            foreach (var s in squad) parts.Add($"{Tag(s)} {s.Items[ItemKind.Medkit]}·{s.Items[ItemKind.Grenade]}·{s.Items[ItemKind.Barricade]}·{s.Items[ItemKind.Mine]} ({s.Items.Used}/{Inventory.Capacity})");
            _squadInfo.Text = $"Kişi başı kit·bomba·barikat·mayın (çanta):  {string.Join("    ", parts)}";
        }
        else _squadInfo.Text = "";
        _squadInfo.Visible = _squadInfo.Text.Length > 0;
    }

    /// <summary>K: seçili askerler kendi kitini kullanır; kullanılamıyorsa nedeni gösterilir ve kit harcanmaz.</summary>
    private void OrderMedkit()
    {
        MedkitCheck check = _battle.PlanMedkits(_selection.SelectedSoldierIds, new List<(Soldier, Soldier)>());
        if (check == MedkitCheck.Ok) { _battle.Queue(BattleOrder.Medkit(_selection.SelectedSoldierIds)); return; }
        _timeHud.Flash(check switch
        {
            MedkitCheck.NoMedic => "Önce dışarıdaki bir askeri seç",
            MedkitCheck.NoKit => "Seçili askerde ilk yardım kiti yok",
            MedkitCheck.Cooling => "İlk yardım henüz hazır değil",
            _ => "Yakında yaralı yok",
        }, SaveWarn);
    }

    /// <summary>Q (açık dünya): bomba yalnızca seçili askerlerin envanterinden atılır.</summary>
    private void OrderThrow()
    {
        if (_selection.SelectedSoldierIds.Count == 0) { _timeHud.Flash("Önce dışarıdaki bir askeri seç", SaveWarn); return; }
        if (SelectedCount(ItemKind.Grenade) <= 0) { _timeHud.Flash("Seçili askerde bomba yok", SaveWarn); return; }
        _grenadeOrder = _map.ClampToMap(CanvasToWorld(GetGlobalMousePosition()));
        _throwers = _selection.SelectedSoldierIds.ToArray();
        _battle.Queue(BattleOrder.Throw(_throwers, _grenadeOrder.Value));
    }

    /// <summary>Ambulanstaki yaralıların canı; tedavi sürerken etiketlenir.</summary>
    private string WoundedCrew()
    {
        var parts = new List<string>();
        foreach (var s in _battle.Heal.Crew) if (s.Hp < s.MaxHp) parts.Add($"{Tag(s)} {Mathf.FloorToInt(s.Hp)}");
        if (parts.Count == 0) return "";
        return $" · {(_battle.Heal.CrewHealing ? _battle.Heal.Stock > 0f ? "TEDAVİ" : "yavaş tedavi (stok yok)" : "yaralı")} {string.Join(", ", parts)}";
    }

    /// <summary>Düşen askerin çantası: bez rulo, sarı kayış ve halka.</summary>
    private void DrawBag(GearBag bag, float px)
    {
        Vector2 g = Iso(bag.Position);
        float pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 3f);
        DrawIsoEllipse(g, 14f, BagMark with { A = 0.14f + 0.12f * pulse }, true, 1f);
        DrawIsoEllipse(g, 14f, BagMark with { A = 0.75f }, false, 1.4f * px);
        DrawIsoEllipse(g, 9f, Shadow, true, 1f);
        FillPolygon(this, new[] { g + new Vector2(-11f, -2f), g + new Vector2(-8f, 1f), g + new Vector2(8f, 1f), g + new Vector2(11f, -2f), g + new Vector2(11f, -7f), g + new Vector2(7f, -11f), g + new Vector2(-7f, -11f), g + new Vector2(-11f, -7f) }, BagCloth);
        FillPolygon(this, new[] { g + new Vector2(-11f, -7f), g + new Vector2(11f, -7f), g + new Vector2(7f, -11f), g + new Vector2(-7f, -11f) }, BagCloth.Lightened(0.15f));
        foreach (float x in new[] { -4.5f, 4.5f }) DrawLine(g + new Vector2(x, 1f), g + new Vector2(x, -11f), BagMark, 1.8f);
        DrawArc(g + new Vector2(0f, -11f), 3.5f, Mathf.Pi, Mathf.Tau, 8, BagCloth.Darkened(0.3f), 1.6f);
    }

    /// <summary>Beyaz ilk yardım çantasının kırmızı artısı ve sapı.</summary>
    private void DrawMedkitMark(Vector2 top)
    {
        DrawRect(new Rect2(top.X - 1.3f, top.Y - 4f, 2.6f, 8f), MedkitRed);
        DrawRect(new Rect2(top.X - 4.5f, top.Y - 1.2f, 9f, 2.4f), MedkitRed);
        DrawArc(top - new Vector2(0f, 4f), 3f, Mathf.Pi, Mathf.Tau, 8, MedkitRed.Darkened(0.2f), 1.4f);
    }
}
