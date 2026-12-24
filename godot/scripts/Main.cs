using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>
/// v0.10 · Simülasyon ve zaman: girdi, derinlik sıralı çizim, efektler ve HUD.
/// Oyun mantığı Battle / WaveDirector / HealStation'da, efekt durumu Effects'te, ses SynthAudio'da.
/// </summary>
public partial class Main : Node2D
{
    private static readonly Color Background = new(0.098f, 0.106f, 0.094f);
    private static readonly Color GroundA = new(0.349f, 0.376f, 0.290f);
    private static readonly Color GroundB = new(0.329f, 0.357f, 0.271f);
    private static readonly Color SlabLeft = new(0.231f, 0.247f, 0.192f);
    private static readonly Color SlabRight = new(0.188f, 0.204f, 0.165f);
    private static readonly Color GridLine = new(0.118f, 0.133f, 0.094f, 0.35f);
    private static readonly Color Edge = new(0.10f, 0.10f, 0.09f, 0.55f);
    private static readonly Color WindowColor = new(0.17f, 0.19f, 0.20f);
    private static readonly Color Body = new(0.275f, 0.373f, 0.294f);
    private static readonly Color BodyDark = new(0.184f, 0.259f, 0.204f);
    private static readonly Color BodyEdge = new(0.702f, 0.749f, 0.635f);
    private static readonly Color Skin = new(0.710f, 0.612f, 0.502f);
    // Zombi tipleri: gövde, koyu ton, ten
    private static readonly (Color Body, Color Dark, Color Skin) NormalLook =
        (new(0.44f, 0.42f, 0.36f), new(0.30f, 0.28f, 0.24f), new(0.56f, 0.58f, 0.47f));
    private static readonly (Color Body, Color Dark, Color Skin) RunnerLook =
        (new(0.62f, 0.44f, 0.34f), new(0.42f, 0.29f, 0.22f), new(0.72f, 0.70f, 0.56f));
    private static readonly (Color Body, Color Dark, Color Skin) TankLook =
        (new(0.32f, 0.30f, 0.38f), new(0.20f, 0.19f, 0.25f), new(0.47f, 0.50f, 0.44f));
    private static readonly (Color Body, Color Dark, Color Skin) ScreamerLook =
        (new(0.55f, 0.30f, 0.50f), new(0.36f, 0.19f, 0.34f), new(0.86f, 0.82f, 0.84f));
    internal static readonly Color RunnerMark = new(1f, 0.66f, 0.22f), BruteMark = new(0.88f, 0.26f, 0.22f), ScreamerMark = new(0.90f, 0.45f, 0.95f);
    private static readonly Color BrutePlate = new(0.46f, 0.47f, 0.50f);
    private static readonly Color HealColor = new(0.55f, 0.82f, 0.55f);
    private static readonly Color AmbBody = new(0.80f, 0.78f, 0.72f);
    private static readonly Color AmbRed = new(0.62f, 0.29f, 0.25f);
    private static readonly Color AmbGlass = new(0.22f, 0.25f, 0.28f);
    private static readonly Color JeepBody = new(0.42f, 0.45f, 0.27f);     // zeytin yeşili
    private static readonly Color JeepDark = new(0.25f, 0.27f, 0.16f);
    private static readonly Color JeepSeat = new(0.19f, 0.17f, 0.13f);
    private static readonly Color Tire = new(0.13f, 0.12f, 0.11f);
    private static readonly Color PathColor = new(0.851f, 0.827f, 0.761f, 0.75f);
    private static readonly Color Shadow = new(0f, 0f, 0f, 0.32f);
    private static readonly Color HpGood = new(0.56f, 0.64f, 0.48f);
    private static readonly Color HpLow = new(0.69f, 0.44f, 0.31f);
    private static readonly Color TracerColor = new(0.93f, 0.87f, 0.67f);
    private static readonly Color FlashColor = new(1f, 0.98f, 0.92f);
    private static readonly Color DecalColor = new(0.13f, 0.11f, 0.08f);
    private static readonly Color GunColor = new(0.14f, 0.15f, 0.12f);
    private static readonly Color ShotgunStripe = new(0.86f, 0.52f, 0.24f);   // turuncu miğfer şeridi
    private static readonly Color SniperStripe = new(0.86f, 0.80f, 0.56f);    // kum rengi şerit
    private static readonly Color SniperTracer = new(0.80f, 0.95f, 1f);
    private static readonly Color MedCrate = new(0.88f, 0.90f, 0.86f);
    private static readonly Color MedGreen = new(0.36f, 0.70f, 0.40f);
    private static readonly Color AmmoCrate = new(0.86f, 0.60f, 0.22f);
    private static readonly Color AmmoGold = new(0.98f, 0.82f, 0.36f);

    private static readonly Vector2I StartCell = new(11, 12);
    private static readonly Vector2I HealCell = new(12, 14);   // başlangıca yakın, açık alan

    [Export] public bool OpenWorld { get; set; }
    private WorldMap _map = null!;
    private CountyView? _county;
    private Atlas? _atlas;
    private bool _follow;
    private int _site;
    private static int? _newSeed;
    /// <summary>F9: sahne kayıttaki tohumla yeniden kurulur, ardından bu kayıt uygulanır.</summary>
    private static SaveData? _pendingLoad;
    /// <summary>Hızlı kayıt dosyası; testler oyuncunun kaydına dokunmamak için değiştirir.</summary>
    internal static string SavePath = Battle.QuickSavePath;
    internal string TimeNotice => _timeHud.NoticeText;
    private static readonly Color SaveNote = new(0.55f, 0.92f, 0.70f), SaveWarn = new(0.96f, 0.72f, 0.36f);
    internal CameraController Camera => _camera;
    internal string? HoverBuilding => _county?.Inspect(GetGlobalMousePosition());
    internal int BakedChunks => _county?.BakedChunks ?? 0;
    internal int VisibleChunks => _county?.ChunkCount ?? 0;
    private Battle _battle = null!;
    private readonly List<(float Depth, int Kind, int Index)> _drawList = new();

    private CameraController _camera = null!;
    private Label _info = null!;
    private Label _supplies = null!;
    private Label _keys = null!;
    private TimeHud _timeHud = null!;
    private ulong _lastUsec;
    private readonly PointerOrders _pointer = new();
    private readonly UnitSelection _selection = new();
    internal UnitSelection Selection => _selection;
    // Sol tık: tık = seçim, sürükleme = kutu seçimi. Ctrl basılıyken sol sürükleme kamerayı kaydırır.
    private bool _leftDown;
    private bool _boxActive;
    private Vector2 _boxStartScreen;
    private Vector2 _boxStartCanvas;
    private bool _panning;
    private static readonly Color SelectColor = new(0.55f, 0.85f, 1f);
    private Control _gameOverCard = null!;
    private Label _gameOverStats = null!;
    private Control _pausePanel = null!;
    private Label _waveBanner = null!;
    private SynthAudio _audio = null!;
    private Minimap _minimap = null!;
    private Effects _fx = null!;
    private readonly SimulationClock _time = new();
    internal SimulationClock Clock => _time;
    internal Battle CurrentBattle => _battle;
    private System.Func<bool> _step = null!;
    private Vector2? _grenadeOrder;
    // İkmal alınınca yükselen kısa yazı (sunum durumu; simülasyona girmez)
    private readonly List<(Vector2 Position, string Text, Color Color, float Age)> _popups = new();
    private const float PopupLife = 1.6f;
    private static readonly Color LootAmmo = new(0.93f, 0.70f, 0.28f);
    private static readonly Color LootMedical = new(0.45f, 0.86f, 0.50f);
    private static readonly Color LootGrenade = new(0.96f, 0.47f, 0.22f);
    private static readonly Color LootFuel = new(0.28f, 0.82f, 0.86f);
    private static readonly Color LootRepair = new(0.78f, 0.62f, 0.96f);
    internal static Color LootColor(CacheKind kind) => kind switch
    {
        CacheKind.Ammo => LootAmmo,
        CacheKind.Medical => LootMedical,
        CacheKind.Fuel => LootFuel,
        CacheKind.Repair => LootRepair,
        CacheKind.Fort => LootFort,
        CacheKind.Mine => LootMine,
        CacheKind.Medkit => LootMedkit,
        _ => LootGrenade,
    };
    private static readonly Color HullColor = new(0.55f, 0.85f, 0.50f), WarnColor = new(1f, 0.38f, 0.26f);
    private Label? _vehicleInfo;                 // açık dünyada araç canı ve yakıtı satırı
    private bool _attackArmed;                 // A basıldı: sıradaki sol / sağ tık saldırarak ilerle hedefidir
    private Vector2? _attackMarker;
    private float _attackMarkerLeft;
    private static readonly Color AttackColor = new(0.92f, 0.36f, 0.28f);
    private static readonly Color HoldColor = new(0.96f, 0.78f, 0.30f);
    private bool _restarting;
    private bool _closing;
    private float _clock;

    private float _markerTime = 1f;

    public override void _Ready()
    {
        RenderingServer.SetDefaultClearColor(Background);
        _camera = GetNode<CameraController>("Camera");
        _info = GetNode<Label>("HUD/Status/Lines/Info");
        _supplies = GetNode<Label>("HUD/Status/Lines/Supplies");
        if (OpenWorld)
        {
            _vehicleInfo = (Label)_supplies.Duplicate();
            _supplies.AddSibling(_vehicleInfo);
            _fortInfo = (Label)_supplies.Duplicate();
            _vehicleInfo.AddSibling(_fortInfo);
            _squadInfo = (Label)_supplies.Duplicate();
            _fortInfo.AddSibling(_squadInfo);
            SetupInventoryPanel();
        }
        _keys = GetNode<Label>("HUD/Hints/Keys");
        _timeHud = GetNode<TimeHud>("HUD/Time");
        _timeHud.Setup(_time, ToggleTactical);
        _gameOverCard = GetNode<Control>("HUD/GameOverCard");
        _gameOverStats = GetNode<Label>("HUD/GameOverCard/Box/Stats");
        _pausePanel = GetNode<Control>("HUD/PausePanel");
        _audio = GetNode<SynthAudio>("Audio");
        GetTree().AutoAcceptQuit = false;
        GetWindow().CloseRequested += CloseGame;
        _minimap = GetNode<Minimap>("HUD/Minimap");
        _waveBanner = GetNode<Label>("HUD/WaveBanner");

        // R sahneyi yeniden yükler: harita, dalga, tedavi stoğu ve birimler sıfırdan kurulur
        int seed = OpenWorld ? 42 : (int)Time.GetTicksUsec();
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith("--seed=") && int.TryParse(arg[7..], out int value)) seed = value;
            if (arg.StartsWith("--speed=") && int.TryParse(arg[8..], out int speed) && speed is 1 or 2 or 4 or 8)
                _time.SetSpeed(speed);
        }
        var start = StartCell;
        var heal = HealCell;
        if (OpenWorld)
        {
            seed = _newSeed ?? seed;
            ulong begin = Time.GetTicksUsec();
            var data = CountyGenerator.Generate(seed);
            GD.Print($"Redwood County seed={seed} generation={(Time.GetTicksUsec() - begin) / 1000}ms buildings={data.Buildings.Count}");
            _map = new WorldMap(data);
            _county = new CountyView(data);
            _minimap.CountyMap = _county.Map;
            _atlas = new Atlas();
            GetNode<CanvasLayer>("HUD").AddChild(_atlas);
            _atlas.Setup(data, _county.Map);
            _camera.WorldLimit = data.Size * T;
            _camera.MinZoom = .18f;
            _camera.MaxZoom = 2.6f;
            TextureFilter = TextureFilterEnum.Nearest;
            start = data.Start;
            heal = start + new Vector2I(2, 0);
        }
        else _map = new WorldMap();
        string? loadNote = null;
        if (OpenWorld)
        {
            // Ortak kurulum (Battle.CreateOpenWorld): kayıt / yükleme de aynı başlangıçtan deltayı uygular
            ulong begin = Time.GetTicksUsec();
            _battle = Battle.CreateOpenWorld(_map, seed);
            var population = _battle.Population!;
            var loot = _battle.Loot!;
            GD.Print($"Kalıcı nüfus: {population.Count} zombi (Koşucu {population.CountOf(ZombieKind.Runner)}, Ağır {population.CountOf(ZombieKind.Tank)}, Çığlıkçı {population.CountOf(ZombieKind.Screamer)}), ikmal: {loot.All.Count} nokta (mermi {loot.CountOf(CacheKind.Ammo)}, " +
                     $"sağlık {loot.CountOf(CacheKind.Medical)}, bomba {loot.CountOf(CacheKind.Grenade)}, yakıt {loot.CountOf(CacheKind.Fuel)}, tamir {loot.CountOf(CacheKind.Repair)}, tahkimat {loot.CountOf(CacheKind.Fort)}, mayın {loot.CountOf(CacheKind.Mine)}, ilk yardım {loot.CountOf(CacheKind.Medkit)}), kurulum {(Time.GetTicksUsec() - begin) / 1000}ms");
            if (_pendingLoad is SaveData pending)
            {
                _pendingLoad = null;
                try
                {
                    _battle.Restore(pending);
                    loadNote = "Yüklendi";
                    GD.Print($"Kayıt yüklendi: adım {_battle.Tick}, {pending.Clock}");
                }
                catch (System.Exception ex)
                {
                    GD.PushWarning($"Kayıt uygulanamadı: {ex.Message}");
                    _battle = Battle.CreateOpenWorld(_map, seed);
                    loadNote = "Kayıt okunamadı";
                }
            }
        }
        else _battle = new Battle(_map, start, heal, seed);
        _selection.SelectAll(_battle);
        // Seçim varken A ve S emir tuşudur (saldırarak ilerle / dur); kamera ok tuşlarıyla kayar
        _camera.CommandKeys = () => _selection.Any;
        _fx = new Effects(seed ^ 0x257E);
        _audio.SetSeed(seed ^ 0x53A1);
        _step = Step;
        GD.Print($"Ashes of Order v0.13 | seed={seed} | speed={_time.Speed}x");
        _minimap.Setup(_battle, _map, this);
        _camera.Position = Iso(loadNote == "Yüklendi" ? FocusPoint() : CellCenter(start));
        if (loadNote != null) _timeHud.Flash(loadNote, loadNote == "Yüklendi" ? SaveNote : SaveWarn);
        _camera.Bounds = new Rect2(-MapSize, -150f, 2 * MapSize, MapSize + 300f);
        UpdateHud();
        _lastUsec = Time.GetTicksUsec();
    }

    internal static Vector2I JeepCell(WorldMap map, Vector2I start, Vector2I heal) => Battle.JeepCell(map, start, heal);

    /// <summary>Yüklemeden sonra kamera: ilk dışarıdaki asker, yoksa mürettebatlı araç.</summary>
    private Vector2 FocusPoint()
    {
        if (_battle.Soldiers.Count > 0) return _battle.Soldiers[0].Position;
        foreach (var v in _battle.Vehicles) if (v.HasDriver) return v.Position;
        return _battle.Heal.Position;
    }

    /// <summary>F5: açık dünya durumunu user://saves/quicksave.json dosyasına atomik yazar.</summary>
    private void QuickSave()
    {
        if (_battle.SquadDown || !_battle.CanSave) { _timeHud.Flash("Kaydedilemedi", SaveWarn); return; }
        try
        {
            ulong begin = Time.GetTicksUsec();
            string json = _battle.SaveJson();
            Battle.WriteAtomic(SavePath, json);
            GD.Print($"Kaydedildi: {json.Length / 1024f:F1} KB, adım {_battle.Tick}, {(Time.GetTicksUsec() - begin) / 1000}ms");
            _timeHud.Flash("Kaydedildi", SaveNote);
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Kayıt yazılamadı: {ex.Message}");
            _timeHud.Flash("Kaydedilemedi", SaveWarn);
        }
    }

    /// <summary>F9: kayıt varsa sahne kayıttaki tohumla yeniden kurulur ve durum uygulanır.</summary>
    private void QuickLoad()
    {
        string? json = Battle.ReadSave(SavePath);
        if (json == null) { _timeHud.Flash("Kayıt yok", SaveWarn); return; }
        SaveData data;
        try { data = Battle.ParseSave(json); }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Kayıt okunamadı: {ex.Message}");
            _timeHud.Flash("Kayıt okunamadı", SaveWarn);
            return;
        }
        if (!SaveData.Supports(data.SchemaVersion)) { _timeHud.Flash("Kayıt sürümü uyumsuz", SaveWarn); return; }
        EndPointerOrders();
        _pendingLoad = data;
        _newSeed = data.Seed;
        _restarting = true;
        GetTree().ReloadCurrentScene();
    }

    private void CloseGame()
    {
        if (_closing) return;
        _closing = true;
        _audio.StopPlayback();
        var tree = GetTree();
        tree.CreateTimer(0.15, ignoreTimeScale: true).Timeout += () => tree.Quit();
    }

    public override void _ExitTree()
    {
        _county?.Dispose();
        GetWindow().CloseRequested -= CloseGame;
        GetTree().AutoAcceptQuit = true;
    }

    internal void Visit(int index)
    {
        var world = _map.County!;
        _site = (index + world.Sites.Count) % world.Sites.Count;
        _follow = false;
        _camera.Position = Iso(CellCenter(world.Sites[_site].Cell));
    }

    private bool Explore(InputEvent e)
    {
        if (_atlas == null || _time.MenuOpen) return false;
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            switch (key.PhysicalKeycode)
            {
                case Key.Tab:
                case Key.F1:
                    EndPointerOrders();
                    GetNode<CanvasLayer>("HUD").Visible = true;
                    _atlas.Debug = !_atlas.Debug;
                    _atlas.Expanded = false;
                    return true;
                case Key.G when _atlas.Debug:
                    EndPointerOrders();
                    GetNode<CanvasLayer>("HUD").Visible = true;
                    _atlas.Expanded = !_atlas.Expanded;
                    return true;
                case Key.Escape when _atlas.Expanded: _atlas.Expanded = false; return true;
                case Key.X when _atlas.Debug: Visit(_site + 1); return true;
                case Key.Z when _atlas.Debug: Visit(_site - 1); return true;
                case Key.N when _atlas.Debug:
                    _newSeed = unchecked((int)Time.GetTicksUsec());
                    _restarting = true;
                    GetTree().ReloadCurrentScene();
                    return true;
                case Key.H when _atlas.Debug && !_atlas.Expanded:
                    var hud = GetNode<CanvasLayer>("HUD");
                    hud.Visible = !hud.Visible;
                    return true;
                case Key.C:
                    _follow = false;
                    _camera.Position = Iso(_battle.Soldiers.Count > 0 ? _battle.SquadCenter() : VehiclePosition);
                    return true;
                case Key.V: _follow = !_follow; return true;
            }
        }
        if (!_atlas.Expanded) return false;
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } click && _atlas.Pick(click.Position, out var cell))
        {
            _follow = false;
            _camera.Position = Iso(CellCenter(cell));
            if (click.ButtonIndex == MouseButton.Right && _time.CanOrder && !_time.Paused)
            {
                var target = _map.WalkableCellOf(CellCenter(cell));
                if (_battle.Boarding != null) _battle.ToggleBoard();
                if (!_battle.TeleportTo(target)) return true;
                _pointer.ClearMarkers();
                _grenadeOrder = null;
                _fortOrders.Clear();
            }
            _atlas.Expanded = false;
        }
        return true;
    }

    // ---------- Girdi ----------
    private Vector2 WorldAt(Vector2 screen) =>
        CanvasToWorld(GetCanvasTransform().AffineInverse() * screen);

    public override void _Input(InputEvent e)
    {
        if (_restarting || _closing) return;
        if (_atlas != null)
        {
            // A seed change detaches this scene before Explore returns.
            var viewport = GetViewport();
            if (Explore(e)) { viewport.SetInputAsHandled(); return; }
        }
        // Kamera kaydırma menü ve duraklatmada da çalışır.
        if (_panning)
        {
            if (e is InputEventMouseMotion pan)
            {
                _camera.PanScreen(pan.Relative);
                _follow = false;
                GetViewport().SetInputAsHandled();
                return;
            }
            if (e is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left })
            {
                _panning = false;
                GetViewport().SetInputAsHandled();
                return;
            }
        }
        // Fare HUD üzerinde bırakılsa da sürüklemeyi sonlandır.
        if (e is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left } leftUp && _leftDown)
        {
            FinishSelection(leftUp.Position, leftUp.ShiftPressed);
            return;
        }
        if (!_time.CanOrder) return;
        if (e is InputEventMouseButton { Pressed: false } release)
            _pointer.Release(_battle, release.ButtonIndex, _time.TacticalPause);
        else if (e is InputEventMouseMotion motion)
        {
            if (_leftDown && !_boxActive && motion.Position.DistanceTo(_boxStartScreen) >= UnitSelection.BoxThreshold)
                _boxActive = true;
            // Sağ tuş bırakılmışsa (bırakma olayı kaçtıysa) sürükleme biter: araç son emrini korur, fareyi izlemez
            if (_pointer.Held && (motion.ButtonMask & MouseButtonMask.Right) == 0) _pointer.Finish(_battle, _time.TacticalPause);
            else _pointer.Motion(_battle, _map.ClampToMap(WorldAt(motion.Position)), _time.TacticalPause);
        }
    }

    private Vector2 CanvasAt(Vector2 screen) => GetCanvasTransform().AffineInverse() * screen;
    private Vector2 SoldierFeet(Soldier s) => Iso(RenderPosition(s));
    private Vector2 VehicleFeet(Vehicle v) => Iso(VehicleRender(v));
    private Vector2 VehicleRender(Vehicle v) => v.PreviousPosition.Lerp(v.Position, _time.Alpha);

    private void FinishSelection(Vector2 screen, bool additive)
    {
        bool box = _boxActive;
        _leftDown = false;
        _boxActive = false;
        if (!_time.CanOrder) return;
        if (box) _selection.Box(_battle, new Rect2(_boxStartCanvas, CanvasAt(screen) - _boxStartCanvas), SoldierFeet, VehicleFeet, additive);
        else _selection.Click(_battle, CanvasAt(screen), SoldierFeet, VehicleFeet, additive);
    }

    private void CancelSelectionDrag()
    {
        _leftDown = false;
        _boxActive = false;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_restarting || _closing) return;
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            switch (key.PhysicalKeycode)
            {
                case Key.R:
                    _restarting = true;
                    GetTree().ReloadCurrentScene();
                    return;
                case Key.M: _audio.ToggleMute(); break;
                case Key.Escape when Placing != null: Placing = null; break;
                case Key.Escape when _attackArmed: _attackArmed = false; break;
                case Key.Escape when PanelOpen: TogglePanel(); break;
                case Key.I when OpenWorld: TogglePanel(); break;
                case Key.Escape:
                case Key.P:
                    EndPointerOrders();
                    _time.ToggleMenu();
                    break;
                case Key.Space: ToggleTactical(); break;
                case Key.Key1 or Key.Key2 or Key.Key3 or Key.Key4 when key.AltPressed:
                    _selection.AssignGroup((int)(key.PhysicalKeycode - Key.Key1));
                    break;
                case Key.F2 or Key.F3 or Key.F4:
                    _selection.RecallGroup(_battle, (int)(key.PhysicalKeycode - Key.F2));
                    break;
                // Açık dünyada F5 hızlı kayıt, F9 hızlı yükleme; 4. grup F6 (arenada F5 de 4. grubu çağırır)
                case Key.F5 when OpenWorld: QuickSave(); break;
                case Key.F9 when OpenWorld: QuickLoad(); return;
                case Key.F5 or Key.F6:
                    _selection.RecallGroup(_battle, 3);
                    break;
                case Key.F when _time.CanOrder && _selection.SelectedSoldierIds.Count > 0:
                    _battle.Queue(BattleOrder.SetStance(_selection.SelectedSoldierIds, NextStance()));
                    break;
                case Key.S when _time.CanOrder && _selection.Any:
                    _pointer.Finish(_battle, _time.TacticalPause);
                    _battle.Queue(BattleOrder.Stop(_selection.SelectedSoldierIds, _selection.SelectedVehicleIds));
                    break;
                case Key.A when _time.CanOrder && _selection.Any:
                    _attackArmed = true;
                    Placing = null;
                    break;
                // B barikat, T mayın (tuzak) yerleştirme modu; M ses kısayolu olarak kalır
                case Key.B when OpenWorld && _time.CanOrder: TogglePlacing(FortKind.Barricade); break;
                case Key.T when OpenWorld && _time.CanOrder: TogglePlacing(FortKind.Mine); break;
                // K: ilk yardım kiti (H geliştirici panelinde HUD tuşudur)
                case Key.K when OpenWorld && _time.CanOrder: OrderMedkit(); break;
                // L: seçili askerlerin feneri / araçların farı; seçimde yanan ışık varsa hepsi kapanır, yoksa açılır
                case Key.L when _time.CanOrder && _selection.Any:
                    _battle.Queue(BattleOrder.Lights(_selection.SelectedSoldierIds, _selection.SelectedVehicleIds, !AnySelectedLightOn()));
                    break;
                case Key.Key1: _time.SetSpeed(1); break;
                case Key.Key2: _time.SetSpeed(2); break;
                case Key.Key3: _time.SetSpeed(4); break;
                case Key.Key4: _time.SetSpeed(8); break;
                case Key.Q when _time.CanOrder && _battle.GrenadeCooldownLeft <= 0 && !_grenadeOrder.HasValue:
                    if (OpenWorld) { OrderThrow(); break; }
                    _grenadeOrder = _map.ClampToMap(CanvasToWorld(GetGlobalMousePosition()));
                    _battle.Queue(new(OrderKind.Grenade, _grenadeOrder.Value));
                    break;
                // Açık dünyada seçili (yoksa yakındaki) askerler en yakın boş koltuğa biner, seçili araç boşalır
                case Key.E when _time.CanOrder:
                    _battle.Queue(OpenWorld ? BattleOrder.Board(_selection.SelectedSoldierIds, _selection.SelectedVehicleIds) : new(OrderKind.ToggleBoard));
                    break;
                default: return;
            }
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e is not InputEventMouseButton { Pressed: true } mouse) return;
        if (mouse.ButtonIndex == MouseButton.Left && mouse.CtrlPressed)
        {
            // Ctrl basılı: sol sürükleme yalnızca kamerayı kaydırır, kutu seçimi başlamaz
            _panning = true;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!_time.CanOrder) return;
        if (Placing != null && mouse.ButtonIndex is MouseButton.Left or MouseButton.Right)
        {
            if (mouse.ButtonIndex == MouseButton.Left) PlaceAt(WorldAt(mouse.Position));
            else Placing = null;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_attackArmed && mouse.ButtonIndex is MouseButton.Left or MouseButton.Right)
        {
            _attackArmed = false;
            Vector2 at = WorldAt(mouse.Position);
            if (_map.InsideMap(at)) IssueAttackMove(_map.ClampToMap(at));
            GetViewport().SetInputAsHandled();
            return;
        }
        if (mouse.ButtonIndex == MouseButton.Left && mouse.DoubleClick && _selection.DoubleClick(_battle, CanvasAt(mouse.Position), SoldierFeet))
        {
            // Askere çift tık: dışarıdaki tüm manga seçilir; bırakma yeni bir tık sayılmaz
            _leftDown = false;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (mouse.ButtonIndex == MouseButton.Left)
        {
            // Seçim değişikliği verilmiş emirleri etkilemez; açık kalan sağ sürükleme burada kapanır
            _pointer.Finish(_battle, _time.TacticalPause);
            _leftDown = true;
            _boxActive = false;
            _boxStartScreen = mouse.Position;
            _boxStartCanvas = CanvasAt(mouse.Position);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (mouse.ButtonIndex != MouseButton.Right) return;
        Vector2 w = WorldAt(mouse.Position);
        if (!_map.InsideMap(w)) return;
        if (_pointer.Begin(_battle, _map.ClampToMap(w), _time.TacticalPause, _selection)) _markerTime = 0f;
        GetViewport().SetInputAsHandled();
    }

    private bool AnySelectedLightOn()
    {
        foreach (int id in _selection.SelectedSoldierIds)
            if (_battle.SoldierById(id) is { LightOn: true }) return true;
        foreach (var v in _battle.Vehicles)
            if (_selection.IsSelected(v) && v.LightsOn) return true;
        return false;
    }

    /// <summary>Seçili askerlerin hepsi Ateşi Tut'taysa Serbest Ateş'e, değilse Ateşi Tut'a geçilir.</summary>
    private FireStance NextStance()
    {
        foreach (int id in _selection.SelectedSoldierIds)
            if (_battle.SoldierById(id) is { Stance: FireStance.FireAtWill }) return FireStance.HoldFire;
        return FireStance.FireAtWill;
    }

    /// <summary>A + tık: seçili askerler saldırarak ilerler, seçili araçlar aynı hedefe sürülür.</summary>
    private void IssueAttackMove(Vector2 target)
    {
        _pointer.Finish(_battle, _time.TacticalPause);
        if (_selection.SelectedSoldierIds.Count > 0) _battle.Queue(BattleOrder.AttackMove(_selection.SelectedSoldierIds, target));
        if (_selection.VehicleSelected) _battle.Queue(BattleOrder.DriveVehicles(_selection.SelectedVehicleIds, target));
        _attackMarker = target;
        _attackMarkerLeft = 1f;
    }

    public override void _Notification(int what)
    {
        // Pencere odağı kaybolunca sağ tuş bırakma olayı gelmeyebilir; sürükleme emri son hedefte bitirilir
        if (what == NotificationApplicationFocusOut && IsNodeReady()) EndPointerOrders();
    }

    private void ToggleTactical()
    {
        EndPointerOrders();
        _time.ToggleTactical();
    }

    private void EndPointerOrders()
    {
        _pointer.Finish(_battle, _time.TacticalPause);
        CancelSelectionDrag();
    }

    public override void _Process(double delta)
    {
        if (_restarting || _closing) return;
        long discarded = _time.DiscardedTicks;
        // Motorun uzun karelerde sınırlayabildiği render delta yerine monoton zaman.
        ulong now = Time.GetTicksUsec();
        _time.Advance((now - _lastUsec) / 1_000_000d, _step);
        _lastUsec = now;
        if (_time.DiscardedTicks != discarded)
            GD.PushWarning($"Simülasyon zaman sınırı: {_time.DiscardedTicks} tick karşılığı süre kırpıldı.");
        if (!_time.Paused)
        {
            float dt = (float)delta;
            _fx.Update(dt);
            _clock += dt;
            if (_markerTime < 1f) _markerTime += dt;
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                var pop = _popups[i];
                if ((pop.Age += dt) >= PopupLife) _popups.RemoveAt(i);
                else _popups[i] = pop;
            }
            if (_attackMarkerLeft > 0f && (_attackMarkerLeft -= dt) <= 0f) _attackMarker = null;
        }
        _selection.Prune(_battle);
        if (_follow) _camera.Position = Iso(VehiclePosition);
        _atlas?.Refresh(this, WorldToCell(CanvasToWorld(_camera.Position)), WorldToCell(CanvasToWorld(GetGlobalMousePosition())), _site, delta);
        UpdateHud();
        QueueRedraw();
        _minimap.QueueRedraw();
    }

    /// <summary>Son adımların simülasyon süresi (ms, üstel ortalama) ve en uzunu; geliştirici paneli için.</summary>
    internal double StepMs { get; private set; }
    internal double StepPeakMs { get; private set; }
    private double _peakAge;

    private bool Step()
    {
        _pointer.ClearMarkers();
        _grenadeOrder = null;
        _fortOrders.Clear();
        ulong begin = Time.GetTicksUsec();
        bool running = _battle.Step();
        double ms = (Time.GetTicksUsec() - begin) / 1000d;
        StepMs = StepMs * 0.95 + ms * 0.05;
        _peakAge += 1d / SimulationClock.Hz;
        if (ms > StepPeakMs || _peakAge > 2d) { StepPeakMs = ms; _peakAge = 0d; }
        _fx.Consume(_battle.Events);
        foreach (var e in _battle.Events)
        {
            if (e.Kind is BattleEventKind.VehicleBroken or BattleEventKind.VehicleEmpty)
                _timeHud.Flash($"{_battle.Vehicles[(int)e.Strength].Name}: {(e.Kind == BattleEventKind.VehicleBroken ? "bozuldu" : "yakıt bitti")}", WarnColor, 5f);
            if (e.Kind == BattleEventKind.BarricadeBroken) _popups.Add((e.Position, "Barikat yıkıldı", WarnColor, 0f));
            if (e.Kind == BattleEventKind.MedkitUsed) _popups.Add((e.Position, "İlk yardım", LootMedical, 0f));
            if (e.Kind == BattleEventKind.GearGiven) AddStacked(e.Position, $"+{(int)e.Direction.X} {ItemCatalog.Name((ItemKind)(int)e.Strength)}", SelectColor);
            if (e.Kind == BattleEventKind.GearDropped) _popups.Add((e.Position, "Ekipman yere düştü", BagMark, 0f));
            if (e.Kind != BattleEventKind.LootPicked) continue;
            int n = (int)e.Direction.X;
            var (text, color) = (CacheKind)(int)e.Strength switch
            {
                CacheKind.Ammo => ($"+{n} Mermi", LootAmmo),
                CacheKind.Medical => ($"+{n} Tedavi", LootMedical),
                CacheKind.Fuel => ($"+{n} L Yakıt", LootFuel),
                CacheKind.Repair => ($"+{n} Tamir", LootRepair),
                CacheKind.Fort => ($"+{n} Barikat", LootFort),
                CacheKind.Mine => ($"+{n} Mayın", LootMine),
                CacheKind.Medkit => ($"+{n} İlk yardım", LootMedkit),
                _ => ($"+{n} Bomba", LootGrenade),
            };
            AddStacked(e.Position, text, color);
        }
        _audio.Consume(_battle.Events);
        return running;
    }

    private float LayerDepth(Vector2 position) => _county?.UnitDepth(position) ?? Depth(position);
    private Vector2 RenderPosition(Unit u) => u.PreviousPosition.Lerp(u.Position, _time.Alpha);
    private Vector2 VehiclePosition => _battle.Heal.PreviousPosition.Lerp(_battle.Heal.Position, _time.Alpha);

    private void UpdateHud()
    {
        WaveDirector waves = _battle.Waves;
        string threat = waves.InBreather ? $"{waves.BreatherLeft:0.0} sn sonra" : $"{_battle.ZombiesRemaining} zombi";
        _info.Text = $"DALGA {waves.Wave:00}    {threat}     /     Manga {_battle.SoldierCount}/4     /     Öldürülen {_battle.Kills}";
        _supplies.Text = $"Tedavi {_battle.Heal.Stock:0} HP    ·    {AmbulanceStatus()}    ·    {GrenadeInfo()}{OverdriveInfo()}{SquadOrdersInfo()}";
        _keys.Text = $"Sol tık / sürükle  Seç ({SelectionInfo()})     Sağ tık  Git / Sür     A + tık  Saldırarak ilerle     S  Dur     F  Ateş kuralı     E  Bin / İn     Q  Bomba     Space  Taktik     1–4  Hız     Esc  Menü\n" +
                     $"Ok tuşları / WASD (seçim yokken) / Orta tık / Ctrl + sol sürükle  Kamera     Tekerlek  Zoom {_camera.Zoom.X:0.00}×     M  Ses {(_audio.Muted ? "kapalı" : "açık")}     R  Yeniden başlat";
        if (OpenWorld)
        {
            UpdateVehicleInfo();
            UpdateInventoryInfo();
            RefreshPanel();
            _supplies.Text = $"Tedavi {_battle.Heal.Stock:0} HP    ·    {AmbulanceStatus()}{OverdriveInfo()}{SquadOrdersInfo()}";
            var pop = _battle.Population;
            _info.Text = $"REDWOOD COUNTY     /     Manga {_battle.SoldierCount}/4     /     Zombi {_battle.ZombiesRemaining:N0}     /     " +
                         $"Aktif {pop?.ActiveCount ?? 0}     /     Öldürülen {_battle.Kills}     /     İkmal {_battle.Loot?.Remaining ?? 0}";
            _keys.Text = $"Sol tık  Seç ({SelectionInfo()})   Çift tık  Manga   Sağ tık  Git   A+tık  Saldır   S  Dur   F  Ateş kuralı   L  Işık   B / T + tık  Kur   Q  Bomba   K  Kit   E  Bin / İn   Alt+1–4 / F2–F4, F6  Grup\n" +
                $"Oklar / WASD (seçimsiz) / Ctrl+sürükle  Kamera   Tekerlek  Zoom {_camera.Zoom.X:0.00}×   V  Araç takibi   C  Manga   Space  Taktik   1–4  Hız   F5 / F9  Kaydet / Yükle   Tab  Geliştirici   Esc  Menü";
        }
        _timeHud.Refresh(_time, _battle);
        _pausePanel.Visible = _time.MenuOpen;
        _gameOverCard.Visible = _battle.SquadDown;
        if (_battle.SquadDown)
        {
            int reached = waves.InBreather && waves.Wave > 1 ? waves.Wave - 1 : waves.Wave;
            int t = (int)_battle.SurvivalTime;
            _gameOverStats.Text = $"Ulaşılan Dalga: {reached}\nÖldürülen Zombi: {_battle.Kills}\n" +
                                  $"Hayatta Kalma Süresi: {t / 60}:{t % 60:00}";
        }
        _waveBanner.Visible = !OpenWorld && waves.InBreather && !_battle.SquadDown && !_time.Paused;
        if (_waveBanner.Visible)
        {
            string head = waves.Wave == 1 ? "" : $"Dalga {waves.Wave - 1} temizlendi  ·  +{HealStation.RefillPerWave:0} tedavi stoğu\n";
            _waveBanner.Text = $"{head}Dalga {waves.Wave} geliyor: {Mathf.CeilToInt(waves.BreatherLeft)}";
        }
    }

    private string SelectionInfo()
    {
        int n = _selection.SelectedSoldierIds.Count;
        if (n == 0 && !_selection.VehicleSelected) return "seçim yok";
        string units = n > 0 ? $"{n} asker" : "";
        foreach (var v in _battle.Vehicles)
            if (_selection.IsSelected(v)) units += units.Length > 0 ? $" + {v.Name.ToLowerInvariant()}" : v.Name.ToLowerInvariant();
        return units;
    }

    /// <summary>Seçili askerlerin ateş kuralı ve kalan mermisi (P piyade, Pm pompalı, KN keskin nişancı); A bekliyorsa uyarı.</summary>
    private string SquadOrdersInfo()
    {
        var parts = new List<string>();
        bool hold = false;
        foreach (int id in _selection.SelectedSoldierIds)
        {
            if (_battle.SoldierById(id) is not Soldier s) continue;
            hold |= s.Stance == FireStance.HoldFire;
            if (s.LimitedAmmo) parts.Add($"{RoleStats.Short(s.Role)} {s.Ammo}");
        }
        string text = parts.Count > 0 ? $"  ·  Mermi {string.Join(" ", parts)}" : "";
        if (_selection.SelectedSoldierIds.Count > 0) text += hold ? "  ·  Ateşi Tut" : "  ·  Serbest Ateş";
        if (_attackArmed) text += "  ·  A: hedef seç";
        return text;
    }

    private string GrenadeInfo() =>
        _battle.GrenadeStock == 0 ? "Bomba: Kalmadı" :
        _battle.GrenadeStock > 0 && _battle.Soldiers.Count > 0 && _battle.GrenadeCooldownLeft <= 0f ? $"Bomba {_battle.GrenadeStock}: Hazır (Q)" :
        _battle.GrenadeStock > 0 && _battle.Soldiers.Count > 0 ? $"Bomba {_battle.GrenadeStock}: {Mathf.CeilToInt(_battle.GrenadeCooldownLeft)} sn" :
        _battle.Soldiers.Count == 0 ? "Bomba: Atıcı yok" :
        _battle.GrenadeCooldownLeft > 0f ? $"Bomba: {Mathf.CeilToInt(_battle.GrenadeCooldownLeft)} sn" : "Bomba: Hazır (Q)";

    private string OverdriveInfo() =>
        _battle.OverdriveLeft > 0f ? $"    ·    Ateş +%35  {_battle.OverdriveLeft:0.0} sn" : "";

    private string AmbulanceStatus()
    {
        HealStation h = _battle.Heal;
        string text = h.HasDriver ? $"Ambulans {h.Crew.Count}/{Vehicle.Capacity}{(h.Moving ? " (seyirde)" : "")}{(OpenWorld ? WoundedCrew() : h.CrewHealing ? " · içeride tedavi" : "")}"
            : _battle.Boarding != null ? "Ambulans: asker biniyor" : "Ambulans: boş";
        if (_battle.Jeep is Jeep jeep) text += $"    ·    Jeep {jeep.Crew.Count}/{Vehicle.Capacity}{(jeep.Moving ? " (seyirde)" : "")}";
        return text;
    }

    /// <summary>Açık dünya: her aracın canı ve yakıtı; bozuk, yakıtsız veya düşükse satır uyarı rengine döner.</summary>
    private void UpdateVehicleInfo()
    {
        if (_vehicleInfo == null) return;
        var parts = new List<string>();
        bool warn = false;
        foreach (var v in _battle.Vehicles)
        {
            string hull = v.Broken ? "BOZUK" : $"Can %{Mathf.CeilToInt(100f * v.Hp / v.MaxHp)}{(v.LowHp ? " (!)" : "")}";
            string fuel = v.Fuel <= 0f ? "YAKIT YOK" : $"Yakıt %{Mathf.CeilToInt(100f * v.Fuel / v.MaxFuel)}{(v.LowFuel ? " (!)" : "")}";
            parts.Add($"{v.Name}: {hull}, {fuel}");
            warn |= v.LowHp || v.LowFuel;
        }
        _vehicleInfo.Text = string.Join("    ·    ", parts);
        _vehicleInfo.Modulate = warn ? WarnColor.Lightened(0.25f) : Colors.White;
    }

    // ---------- Çizim ----------
    public override void _Draw()
    {
        float px = 1f / _camera.Zoom.X; // ekranda ~1 piksel

        _drawList.Clear();
        if (_county != null)
        {
            var view = GetCanvasTransform().AffineInverse() * GetViewportRect();
            _county.Prepare(this, _battle, view, _drawList);
        }
        else DrawArenaGround();

        DrawDecals();
        DrawHealArea(px);
        DrawRings(px);
        DrawGrenadeTargets(px);
        DrawMines(px);
        DrawSquadPath(px);
        DrawSelection(px);

        // Derinlik sıralaması: blok = gridX + gridY + 1 (karo merkezi), birim = (x + y) / T

        for (int i = 0; i < _battle.Soldiers.Count; i++) _drawList.Add((LayerDepth(RenderPosition(_battle.Soldiers[i])), 1, i));
        // Yalnızca görünüm alanındaki simüle edilen zombiler çizilir (uyuyan kayıtların gövdesi yoktur).
        var cull = (GetCanvasTransform().AffineInverse() * GetViewportRect()).Grow(48);
        for (int i = 0; i < _battle.Zombies.Count; i++)
        {
            Vector2 zp = RenderPosition(_battle.Zombies[i]);
            if (cull.HasPoint(Iso(zp))) _drawList.Add((LayerDepth(zp), 2, i));
        }
        if (_battle.Population is ZombiePopulation roam)
            for (int i = 0; i < roam.Roaming.Count; i++)
            {
                Vector2 zp = RenderPosition(roam.Roaming[i]);
                if (cull.HasPoint(Iso(zp))) _drawList.Add((LayerDepth(zp), 6, i));
            }
        _drawList.Add((LayerDepth(VehiclePosition), 3, 0));
        if (_battle.Jeep is Jeep jp) _drawList.Add((LayerDepth(VehicleRender(jp)), 7, 0));
        for (int i = 0; i < _battle.Crates.Count; i++) _drawList.Add((Depth(_battle.Crates[i].Position), 4, i));
        if (_battle.Loot is LootCaches caches)
            for (int i = 0; i < caches.Open.Count; i++)
                if (cull.HasPoint(Iso(caches.Open[i].Position))) _drawList.Add((Depth(caches.Open[i].Position), 8, i));
        CollectForts(cull);
        for (int i = 0; i < _battle.Bags.Count; i++)
            if (cull.HasPoint(Iso(_battle.Bags[i].Position))) _drawList.Add((Depth(_battle.Bags[i].Position), 10, i));
        _drawList.Sort((a, b) => a.Depth.CompareTo(b.Depth));
        foreach (var item in _drawList)
        {
            switch (item.Kind)
            {
                case 5: _county!.Draw(this, item.Index); break;
                case 0: DrawBlock(item.Index / N, item.Index % N); break;
                case 1: DrawSoldier(_battle.Soldiers[item.Index]); break;
                case 2: DrawZombie(_battle.Zombies[item.Index]); break;
                case 6: DrawZombie(_battle.Population!.Roaming[item.Index]); break;
                case 3: DrawAmbulance(); DrawCrewPips(_battle.Heal); break;
                case 7: DrawJeep(_battle.Jeep!); break;
                case 4: DrawCrate(_battle.Crates[item.Index], px); break;
                case 8: DrawLoot(_battle.Loot!.Open[item.Index], px); break;
                case 10: DrawBag(_battle.Bags[item.Index], px); break;
                case 9:
                    Barricade wall = _battle.Barricades[item.Index];
                    DrawBarricade(wall.Cell, wall.Hp / Barricade.MaxHp, _battle.Tick - wall.HitTick < 6 ? 1f : 0f);
                    break;
            }
        }

        DrawNight();
        if (!_battle.SquadDown) DrawTracers(px);
        DrawGrenades();
        DrawSparks(px);
        DrawCrateIndicators(px);
        if (_pointer.MoveTarget is Vector2 move) DrawIsoEllipse(Iso(move), 16f, PathColor, false, 2 * px);
        if (_pointer.DriveTarget is Vector2 drive) DrawIsoEllipse(Iso(drive), 22f, AmmoGold, false, 2 * px);
        if (_attackMarker is Vector2 atk)
        {
            Vector2 c = Iso(atk);
            float a = Mathf.Clamp(_attackMarkerLeft, 0f, 1f);
            DrawIsoEllipse(c, 18f, AttackColor with { A = a }, false, 2 * px);
            DrawLine(c + new Vector2(-7, -4), c + new Vector2(7, 4), AttackColor with { A = a }, 2f * px);
            DrawLine(c + new Vector2(-7, 4), c + new Vector2(7, -4), AttackColor with { A = a }, 2f * px);
        }
        if (_grenadeOrder is Vector2 aim && _battle.PreviewGrenade(aim, OpenWorld ? _throwers : null) is Vector2 landing)
            DrawIsoEllipse(Iso(landing), Battle.GrenadeRadius, GrenadeWarn, false, 2 * px);
        DrawVehicleStatus(px);
        DrawFortStatus();
        DrawPlacing(px);
        DrawLootHints(px);
        DrawPopups();
        DrawSelectionBox(px);
    }

    private static readonly Color NightTint = new(0.03f, 0.05f, 0.13f);
    private static readonly Color BeamColor = new(1f, 0.95f, 0.76f);
    private const float NightAlpha = 0.62f;                  // tam gecede karartma (siluetler seçilebilir kalır)
    private const float TorchLength = 4.5f * T, TorchHalfAngle = 0.32f;
    private const float HeadlightLength = 9f * T, HeadlightHalfAngle = 0.5f;

    /// <summary>
    /// Akşam ve gece: görünümü lacivert yarı saydam katmanla karartır, sonra açık fener ve farları sıcak, uca doğru
    /// sönen konilerle çizer. Arenada karanlık 0 olduğu için hiçbir şey çizilmez.
    /// </summary>
    private void DrawNight()
    {
        float dark = _battle.Darkness;
        if (dark <= 0f) return;
        Rect2 view = (GetCanvasTransform().AffineInverse() * GetViewportRect()).Grow(64);
        DrawRect(view, NightTint with { A = NightAlpha * dark });
        foreach (var s in _battle.Soldiers)
            if (_battle.LightActive(s)) DrawBeam(RenderPosition(s), s.Facing, TorchLength, TorchHalfAngle, 0.30f * dark, view);
        foreach (var v in _battle.Vehicles)
        {
            if (!_battle.LightActive(v)) continue;
            Vector2 p = VehicleRender(v);
            Vector2 fwd = new(Mathf.Cos(v.Facing), Mathf.Sin(v.Facing));
            DrawBeam(p + fwd * v.Length, v.Facing, HeadlightLength, HeadlightHalfAngle, 0.36f * dark, view);
        }
    }

    /// <summary>Dünya uzayında koni (tepe + 7 noktalı yay), izometriğe çevrilip tepe parlak, uç saydam çizilir.</summary>
    private void DrawBeam(Vector2 apex, float facing, float length, float halfAngle, float alpha, Rect2 view)
    {
        Vector2 a = Iso(apex);
        if (!view.Grow(length * 1.5f).HasPoint(a)) return;
        const int arc = 7;
        var pts = new Vector2[arc + 1];
        var cols = new Color[arc + 1];
        pts[0] = Vector2.Zero;
        cols[0] = BeamColor with { A = alpha };
        for (int i = 0; i < arc; i++)
        {
            float ang = facing - halfAngle + 2f * halfAngle * i / (arc - 1);
            pts[i + 1] = Iso(apex + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * length) - a;
            cols[i + 1] = BeamColor with { A = 0f };
        }
        // Büyük kanvas koordinatlarında üçgenleme hatası olmasın diye tepeye göre yerel koordinat (FillPolygon ile aynı yaklaşım)
        DrawSetTransform(a, 0f, Vector2.One);
        DrawPolygon(pts, cols);
        DrawCircle(Vector2.Zero, 3.5f, BeamColor with { A = alpha * 1.6f });
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    /// <summary>Bina arkasında kalan ikmal de bulunabilsin: görünümdeki her ikmalin halkası en üstte soluk çizilir.</summary>
    private void DrawLootHints(float px)
    {
        if (_battle.Loot is not LootCaches caches) return;
        var cull = (GetCanvasTransform().AffineInverse() * GetViewportRect()).Grow(32);
        foreach (var c in caches.Open)
        {
            Vector2 g = Iso(c.Position);
            if (!cull.HasPoint(g)) continue;
            Color ring = LootColor(c.Kind);
            DrawIsoEllipse(g, 14f, ring with { A = 0.35f }, false, 1.2f * px);
            DrawCircle(g - new Vector2(0, 20f), 2.2f, ring with { A = 0.55f });
        }
    }

        private void DrawPopups()
    {
        Font font = ThemeDB.FallbackFont;
        foreach (var (pos, text, color, age) in _popups)
        {
            float t = age / PopupLife;
            Vector2 at = Iso(pos) + new Vector2(-24f, -34f - 26f * t);
            float a = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
            DrawString(font, at + new Vector2(1, 1), text, HorizontalAlignment.Left, -1, 14, new Color(0, 0, 0, 0.7f * a));
            DrawString(font, at, text, HorizontalAlignment.Left, -1, 14, color with { A = a });
        }
    }

    /// <summary>
    /// Kalıcı ikmal: mermi zeytin yeşili sandık + pirinç fişek, sağlık beyaz çanta + yeşil haç, bomba koyu sandık +
    /// turuncu bant ve yuvarlak bomba. Yerde renkli halka türü uzaktan da belli eder. Dolgular FillPolygon ile.
    /// </summary>
    private void DrawLoot(LootCache c, float px)
    {
        Color ring = LootColor(c.Kind);
        Color body = c.Kind switch
        {
            CacheKind.Ammo => new Color(0.36f, 0.40f, 0.24f),
            CacheKind.Medical or CacheKind.Medkit => new Color(0.90f, 0.91f, 0.87f),
            CacheKind.Fuel => new Color(0.16f, 0.50f, 0.54f),
            CacheKind.Repair => new Color(0.45f, 0.36f, 0.58f),
            CacheKind.Fort => new Color(0.50f, 0.42f, 0.28f),
            CacheKind.Mine => new Color(0.30f, 0.26f, 0.24f),
            _ => new Color(0.24f, 0.28f, 0.20f),
        };
        Vector2 g = Iso(c.Position);
        float pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 3f + c.Id);
        DrawIsoEllipse(g, 14f, ring with { A = 0.14f + 0.10f * pulse }, true, 1f);
        DrawIsoEllipse(g, 14f, ring with { A = 0.7f }, false, 1.4f * px);
        DrawIsoEllipse(g, 8f, Shadow, true, 1f);

        float hx = c.Kind == CacheKind.Medical ? 6f : 8f, hy = c.Kind == CacheKind.Medical ? 5f : 6f, h = c.Kind == CacheKind.Medical ? 9f : 8f;
        if (c.Kind == CacheKind.Fuel) { hx = 6f; hy = 3.5f; h = 15f; }     // dik bidon
        var up = new Vector2(0, h);
        Vector2 a = Iso(c.Position.X - hx, c.Position.Y - hy), b = Iso(c.Position.X + hx, c.Position.Y - hy);
        Vector2 cc = Iso(c.Position.X + hx, c.Position.Y + hy), d = Iso(c.Position.X - hx, c.Position.Y + hy);
        FillPolygon(this, new[] { d, cc, cc - up, d - up }, body.Darkened(0.14f));
        FillPolygon(this, new[] { b, cc, cc - up, b - up }, body.Darkened(0.32f));
        FillPolygon(this, new[] { a - up, b - up, cc - up, d - up }, body.Lightened(0.05f));
        Vector2 top = Iso(c.Position) - up;
        switch (c.Kind)
        {
            case CacheKind.Ammo:
                // Pirinç fişekler
                for (int k = -1; k <= 1; k++)
                {
                    Vector2 q = top + new Vector2(k * 3.2f, 0f);
                    FillPolygon(this, new[] { q + new Vector2(-1.1f, 2f), q + new Vector2(1.1f, 2f), q + new Vector2(1.1f, -2.5f), q + new Vector2(0f, -4f), q + new Vector2(-1.1f, -2.5f) }, LootAmmo);
                }
                break;
            case CacheKind.Medical:
                FillPolygon(this, new[] { top + new Vector2(-1.4f, -4f), top + new Vector2(1.4f, -4f), top + new Vector2(1.4f, 4f), top + new Vector2(-1.4f, 4f) }, MedGreen);
                FillPolygon(this, new[] { top + new Vector2(-4.5f, -1.2f), top + new Vector2(4.5f, -1.2f), top + new Vector2(4.5f, 1.2f), top + new Vector2(-4.5f, 1.2f) }, MedGreen);
                break;
            case CacheKind.Fuel:
                // Bidon: ağızlık, sap ve yan yüzde çapraz kabartma
                DrawRect(new Rect2(top.X - 5f, top.Y - 4f, 3f, 4f), LootFuel);
                DrawPolyline(new[] { top + new Vector2(0f, 0f), top + new Vector2(0f, -4f), top + new Vector2(5f, -3f), top + new Vector2(5f, 1f) }, LootFuel, 1.4f);
                DrawLine(d - up * 0.2f, cc - up * 0.8f, LootFuel, 1.1f);
                DrawLine(d - up * 0.8f, cc - up * 0.2f, LootFuel, 1.1f);
                break;
            case CacheKind.Repair:
                // Takım çantası üstünde anahtar
                DrawLine(top + new Vector2(-4f, 2.5f), top + new Vector2(3f, -2.5f), Colors.White, 2f);
                DrawArc(top + new Vector2(4.5f, -3.6f), 2.6f, -0.2f, 4.2f, 10, Colors.White, 1.7f);
                break;
            case CacheKind.Medkit:
                DrawMedkitMark(top);
                break;
            case CacheKind.Fort or CacheKind.Mine:
                DrawFortLoot(c, top, d, cc, up);
                break;
            default:
                FillPolygon(this, new[] { d - up * 0.45f, cc - up * 0.45f, cc - up * 0.7f, d - up * 0.7f }, LootGrenade);
                DrawCircle(top + new Vector2(0f, -1.5f), 3.2f, new Color(0.30f, 0.36f, 0.22f));
                DrawRect(new Rect2(top.X - 1f, top.Y - 6.5f, 2f, 2.4f), new Color(0.6f, 0.6f, 0.55f));
                break;
        }
        DrawPolyline(new[] { a - up, b - up, cc - up, d - up, a - up }, Edge, -1f);
    }

    private void DrawArenaGround()
    {
        for (int x = 0; x < N; x++)
            for (int y = 0; y < N; y++)
                if (_map.Height(x, y) > 0) _drawList.Add((x + y + 1f, 0, x * N + y));
        Vector2 right = Iso(MapSize, 0), bottom = Iso(MapSize, MapSize), left = Iso(0, MapSize);
        var slab = new Vector2(0, 18f);
        FillPolygon(this, new[] { left, bottom, bottom + slab, left + slab }, SlabLeft);
        FillPolygon(this, new[] { bottom, right, right + slab, bottom + slab }, SlabRight);

        for (int x = 0; x < N; x++)
            for (int y = 0; y < N; y++)
            {
                FillPolygon(this, new[]
                {
                Iso(x * T, y * T), Iso((x + 1) * T, y * T), Iso((x + 1) * T, (y + 1) * T), Iso(x * T, (y + 1) * T)
            }, ((x + y) & 1) == 0 ? GroundA : GroundB);
            }
        for (int k = 0; k <= N; k++)
        {
            DrawLine(Iso(k * T, 0), Iso(k * T, MapSize), GridLine, -1f);
            DrawLine(Iso(0, k * T), Iso(MapSize, k * T), GridLine, -1f);
        }
    }

    // ---------- El bombası ----------
    private static readonly Color GrenadeWarn = new(0.95f, 0.42f, 0.24f);

    /// <summary>Zeminde patlama alanı önizlemesi: bomba yaklaştıkça dolan kırmızı/turuncu çember.</summary>
    private void DrawGrenadeTargets(float px)
    {
        foreach (Grenade g in _battle.Grenades)
        {
            float t = g.Progress;
            Vector2 c = Iso(g.To);
            float blink = 0.5f + 0.5f * Mathf.Sin(_clock * 30f);
            DrawIsoEllipse(c, Battle.GrenadeRadius, GrenadeWarn with { A = 0.08f + 0.17f * t }, true, 1f);
            DrawIsoEllipse(c, Battle.GrenadeRadius * t, GrenadeWarn with { A = 0.18f }, true, 1f);
            DrawIsoEllipse(c, Battle.GrenadeRadius, GrenadeWarn with { A = 0.55f + 0.35f * blink }, false, 2f * px);
            DrawIsoEllipse(c, 6f, GrenadeWarn with { A = 0.9f }, false, 1.5f * px);
        }
    }

    private void DrawGrenades()
    {
        foreach (Grenade g in _battle.Grenades)
        {
            Vector2 ground = Iso(g.GroundPosition);
            DrawIsoEllipse(ground, 3.5f * (1f - 0.4f * g.Height / Grenade.ArcHeight), Shadow, true, 1f);
            Vector2 p = ground - new Vector2(0, 14f + g.Height);
            DrawCircle(p, 3.6f, new Color(0.22f, 0.26f, 0.18f));
            DrawCircle(p + new Vector2(-1f, -1.2f), 1.2f, new Color(0.55f, 0.6f, 0.45f));
        }
    }

    // ---------- İkmal sandıkları ----------
    private static (Color Body, Color Accent) CrateColors(CrateKind k) =>
        k == CrateKind.Medical ? (MedCrate, MedGreen) : (AmmoCrate, AmmoGold);

    private void DrawCrate(SupplyCrate c, float px)
    {
        var (bodyColor, accent) = CrateColors(c.Kind);
        float land = Mathf.Clamp(c.Age / 0.5f, 0f, 1f);
        float drop = (1f - land * land) * 140f;                       // gökten düşüş
        Vector2 g = Iso(c.Position);
        float pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 4f + c.Position.X);
        DrawIsoEllipse(g, 15f + 3f * pulse, accent with { A = 0.18f + 0.12f * pulse }, true, 1f);
        DrawIsoEllipse(g, 15f + 3f * pulse, accent with { A = 0.6f }, false, 1.5f * px);
        DrawIsoEllipse(g, 9f * (0.4f + 0.6f * land), Shadow, true, 1f);

        float hs = 8f, h = 12f;
        var up = new Vector2(0, h + drop);
        var lift = new Vector2(0, drop);
        Vector2 a = Iso(c.Position.X - hs, c.Position.Y - hs), b = Iso(c.Position.X + hs, c.Position.Y - hs);
        Vector2 cc = Iso(c.Position.X + hs, c.Position.Y + hs), d = Iso(c.Position.X - hs, c.Position.Y + hs);
        DrawFace(new[] { d - lift, cc - lift, cc - up, d - up }, bodyColor.Darkened(0.12f));
        DrawFace(new[] { b - lift, cc - lift, cc - up, b - up }, bodyColor.Darkened(0.30f));
        DrawFace(new[] { a - up, b - up, cc - up, d - up }, bodyColor.Lightened(0.06f));
        // Yan şerit
        DrawFace(FaceQuad(d - lift, cc - lift, 0f, 1f, 4.5f, 7.5f), accent);
        DrawFace(FaceQuad(b - lift, cc - lift, 0f, 1f, 4.5f, 7.5f), accent);
        Vector2 top = Iso(c.Position) - up;
        if (c.Kind == CrateKind.Medical)
        {
            // Üstte yeşil haç
            DrawSetTransform(top, 0f, new Vector2(1f, 0.5f));
            DrawRect(new Rect2(-2.2f, -7f, 4.4f, 14f), accent);
            DrawRect(new Rect2(-7f, -2.2f, 14f, 4.4f), accent);
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }
        else
        {
            // Üstte şimşek
            FillPolygon(this, new[]
            {
                top + new Vector2(1.5f, -5f), top + new Vector2(-3f, 0.5f), top + new Vector2(0f, 0.5f),
                top + new Vector2(-1.5f, 5f), top + new Vector2(3f, -0.5f), top + new Vector2(0f, -0.5f)
            }, new Color(0.35f, 0.22f, 0.08f));
        }
        DrawPolyline(new[] { a - up, b - up, cc - up, d - up, a - up }, Edge, -1f);
    }

    /// <summary>Ekran dışındaki sandıklar için ekran kenarında, sandık yönünü gösteren küçük ok.</summary>
    private void DrawCrateIndicators(float px)
    {
        if (_battle.Crates.Count == 0) return;
        Transform2D toScreen = GetCanvasTransform();
        Transform2D toCanvas = toScreen.AffineInverse();
        Rect2 view = GetViewportRect();
        const float margin = 30f;
        Vector2 center = view.Size / 2f;
        foreach (SupplyCrate c in _battle.Crates)
        {
            Vector2 screen = toScreen * (Iso(c.Position) - new Vector2(0, 8f));
            if (view.Grow(-margin * 0.5f).HasPoint(screen)) continue;
            Vector2 dir = screen - center;
            if (dir.LengthSquared() < 1f) continue;
            float tx = Mathf.Abs(dir.X) > 0.001f ? (center.X - margin) / Mathf.Abs(dir.X) : float.MaxValue;
            float ty = Mathf.Abs(dir.Y) > 0.001f ? (center.Y - margin) / Mathf.Abs(dir.Y) : float.MaxValue;
            Vector2 edge = center + dir * Mathf.Min(tx, ty);
            Vector2 n = dir.Normalized();

            var (bodyColor, accent) = CrateColors(c.Kind);
            float pulse = 0.75f + 0.25f * Mathf.Sin(_clock * 6f);
            Vector2 tip = toCanvas * (edge + n * 12f);
            Vector2 l = toCanvas * (edge - n * 4f + n.Orthogonal() * 8f);
            Vector2 r = toCanvas * (edge - n * 4f - n.Orthogonal() * 8f);
            FillPolygon(this, new[] { tip, l, r }, accent with { A = 0.95f * pulse });
            Vector2 box = toCanvas * (edge - n * 14f);
            float s = 6f * px;
            DrawRect(new Rect2(box.X - s, box.Y - s, 2 * s, 2 * s), bodyColor);
            DrawRect(new Rect2(box.X - s, box.Y - s, 2 * s, 2 * s), new Color(0.08f, 0.08f, 0.07f, 0.8f), false, 1.2f * px);
        }
    }

    // ---------- Efektler ----------
    private void DrawDecals()
    {
        foreach (Effects.Decal d in _fx.Decals)
        {
            float a = 0.42f * Mathf.Min(1f, d.Age / Effects.DecalFadeIn);
            Color c = DecalColor with { A = a };
            var dir = new Vector2(Mathf.Cos(d.Angle), Mathf.Sin(d.Angle));
            DrawIsoEllipse(Iso(d.Position), d.Radius, c, true, 1f);
            DrawIsoEllipse(Iso(d.Position + dir * d.Radius * 0.9f * d.Stretch), d.Radius * 0.5f, c, true, 1f);
            DrawIsoEllipse(Iso(d.Position - dir.Orthogonal() * d.Radius * 0.8f), d.Radius * 0.3f, c, true, 1f);
        }
    }

    private void DrawRings(float px)
    {
        foreach (Effects.Ring r in _fx.Rings)
        {
            float t = r.Age / r.Life;
            float radius = r.Radius * (0.35f + 0.65f * (1f - (1f - t) * (1f - t)));
            if (!r.Hollow) DrawIsoEllipse(Iso(r.Position), radius, r.Color with { A = 0.18f * (1f - t) }, true, 1f);
            DrawIsoEllipse(Iso(r.Position), radius, r.Color with { A = 0.7f * (1f - t) }, false, 2.5f * px);
        }
    }

    private void DrawSparks(float px)
    {
        foreach (Effects.Spark s in _fx.Sparks)
        {
            float a = 1f - s.Age / s.Life;
            Vector2 p = Iso(s.Position) - new Vector2(0, s.Z);
            Vector2 tail = p - Iso(s.Velocity) * 0.03f + new Vector2(0, s.Vz * 0.03f);
            DrawLine(tail, p, s.Color with { A = 0.8f * a }, Mathf.Max(s.Size * 0.8f, px));
            DrawCircle(p, s.Size * (0.6f + 0.4f * a), s.Color with { A = a });
        }
    }

    // Vuruş parlaması: hasar alan birimin renkleri kısa süre beyaza yaklaşır
    private static Color Flash(Color c, float flash) => flash > 0f ? c.Lerp(FlashColor, 0.8f) : c;

    /// <summary>Her askerin kendi kalan yolu (bireysel emirlerde askerler farklı hedeflere gidebilir).</summary>
    private void DrawSquadPath(float px)
    {
        if (_battle.SquadDown) return;
        var view = (GetCanvasTransform().AffineInverse() * GetViewportRect()).Grow(160);
        float k = Mathf.Min(1f, _markerTime / 0.6f);
        foreach (Soldier s in _battle.Soldiers)
        {
            if (s.Waypoints.Count == 0) continue;
            Color c = _selection.IsSelected(s) ? PathColor : PathColor with { A = 0.35f };
            Vector2 prev = Iso(RenderPosition(s));
            foreach (Vector2 wp in s.Waypoints)
            {
                Vector2 cur = Iso(wp);
                if (view.HasPoint(cur) || view.HasPoint(prev)) DrawDashedLine(prev, cur, c, 1.6f * px, 8f * px);
                prev = cur;
            }
            if (view.HasPoint(prev)) DrawIsoEllipse(prev, 7f + 6f * (1f - k), c, false, 1.6f * px);
        }
    }

    /// <summary>Seçili askerlerin ve seçili araçların altında belirgin seçim halkası.</summary>
    private void DrawSelection(float px)
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 5f);
        foreach (Soldier s in _battle.Soldiers)
        {
            if (!_selection.IsSelected(s)) continue;
            Vector2 feet = SoldierFeet(s);
            DrawIsoEllipse(feet, 11f, SelectColor with { A = 0.18f }, true, 1f);
            DrawIsoEllipse(feet, 11f, SelectColor with { A = 0.75f + 0.25f * pulse }, false, 2f * px);
        }
        foreach (var v in _battle.Vehicles)
        {
            if (!_selection.IsSelected(v)) continue;
            Vector2 c = VehicleFeet(v);
            float r = v.Body + 6f;
            DrawIsoEllipse(c, r, SelectColor with { A = 0.14f }, true, 1f);
            DrawIsoEllipse(c, r, SelectColor with { A = 0.75f + 0.25f * pulse }, false, 2.4f * px);
            DrawIsoEllipse(c, r + 4f, SelectColor with { A = 0.35f }, false, 1f * px);
        }
    }

    /// <summary>Sol tık sürüklemesindeki yarı saydam, çerçeveli seçim dikdörtgeni.</summary>
    private void DrawSelectionBox(float px)
    {
        if (!_boxActive) return;
        var box = new Rect2(_boxStartCanvas, GetGlobalMousePosition() - _boxStartCanvas).Abs();
        DrawRect(box, SelectColor with { A = 0.12f });
        DrawRect(box, SelectColor with { A = 0.85f }, false, 1.5f * px);
    }

    /// <summary>
    /// Jeep: alçak, açık kasalı zeytin yeşili gövde, ön kaput, ızgara, dört koltuk, roll bar ve arkada stepne.
    /// Ambulanstan kısa, koyu ve tepe lambasız olduğu için kolay ayırt edilir. Tüm dolgular FillPolygon ile.
    /// </summary>
    private void DrawJeep(Jeep jeep)
    {
        Vector2 ctr = VehicleRender(jeep);
        float l = Jeep.HalfLength, w = Jeep.HalfWidth, h = 13f;
        float ca = Mathf.Cos(jeep.Facing), sa = Mathf.Sin(jeep.Facing);
        Vector2 W(float u, float v) => new(ctr.X + u * ca - v * sa, ctr.Y + u * sa + v * ca);
        Vector2[] wc = { W(l, -w), W(l, w), W(-l, w), W(-l, -w) };
        var up = new Vector2(0, h);
        Vector2 Face(int i, float t, float hz) => Iso(wc[i].Lerp(wc[(i + 1) % 4], t)) - up * hz;
        Vector2[] FaceQ(int i, float t0, float t1, float h0, float h1) =>
            new[] { Face(i, t0, h0), Face(i, t1, h0), Face(i, t1, h1), Face(i, t0, h1) };
        Vector2 Top(float u, float v, float lift = 1f) => Iso(W(u * l, v * w)) - up * lift;

        var shadow = new Vector2[4];
        for (int i = 0; i < 4; i++) shadow[i] = Iso(wc[i] + new Vector2(4f, 5f));
        FillPolygon(this, shadow, new Color(0, 0, 0, 0.22f));

        Vector2[] normals = { new(ca, sa), new(-sa, ca), new(-ca, -sa), new(sa, -ca) };
        for (int i = 0; i < 4; i++)
        {
            if (normals[i].X + normals[i].Y <= 0f) continue;
            float shade = 0.16f - 0.10f * (normals[i].Y - normals[i].X) / 1.414f;
            FillPolygon(this, FaceQ(i, 0f, 1f, 0f, 1f), JeepBody.Darkened(shade));
            if (i == 0)
            {
                FillPolygon(this, FaceQ(0, 0.25f, 0.75f, 0.25f, 0.75f), JeepDark);          // ızgara
                Color lamp = jeep.HasDriver ? new Color(1f, 0.95f, 0.75f) : new Color(0.5f, 0.5f, 0.42f);
                DrawCircle(Face(0, 0.14f, 0.55f), 1.8f, lamp);
                DrawCircle(Face(0, 0.86f, 0.55f), 1.8f, lamp);
            }
            else if (i == 1 || i == 3)
                foreach (float t in new[] { 0.18f, 0.82f }) DrawCircle(Face(i, t, 0f), 4.2f, Tire);
        }
        // Kaput ve açık kasa
        FillPolygon(this, new[] { Top(1, -1), Top(1, 1), Top(0.35f, 1), Top(0.35f, -1) }, JeepBody.Lightened(0.06f));
        FillPolygon(this, new[] { Top(0.35f, -1), Top(0.35f, 1), Top(-1, 1), Top(-1, -1) }, JeepDark);
        // Ön cam çerçevesi ve dört koltuk (ön sol sürücü)
        FillPolygon(this, new[] { Top(0.38f, -0.95f, 1.6f), Top(0.38f, 0.95f, 1.6f), Top(0.30f, 0.95f, 1.6f), Top(0.30f, -0.95f, 1.6f) }, AmbGlass);
        foreach (var seatUv in JeepSeats)
        {
            float u = seatUv.X, v = seatUv.Y;
            FillPolygon(this, new[] { Top(u + 0.18f, v - 0.3f), Top(u + 0.18f, v + 0.3f), Top(u - 0.18f, v + 0.3f), Top(u - 0.18f, v - 0.3f) }, JeepSeat);
        }
        // Roll bar ve stepne
        DrawLine(Top(-0.2f, -1f), Top(-0.2f, -1f, 2.2f), JeepDark, 1.6f);
        DrawLine(Top(-0.2f, 1f), Top(-0.2f, 1f, 2.2f), JeepDark, 1.6f);
        DrawLine(Top(-0.2f, -1f, 2.2f), Top(-0.2f, 1f, 2.2f), JeepDark, 1.6f);
        Vector2 spare = Iso(W(-l - 3f, 0f)) - up * 0.6f;
        DrawSetTransform(spare, 0f, new Vector2(1f, 0.6f));
        DrawCircle(Vector2.Zero, 5.5f, Tire);
        DrawCircle(Vector2.Zero, 2.2f, JeepBody.Darkened(0.2f));
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        DrawPolyline(new[] { Top(1, -1), Top(1, 1), Top(-1, 1), Top(-1, -1), Top(1, -1) }, Edge, -1f);
        // Mürettebat koltuklarında: sürücü ön sol, sonra ön sağ, arka sol, arka sağ. Arkadan öne çizilir.
        var riders = new List<(float Depth, Soldier S, Vector2 P)>();
        for (int i = 0; i < jeep.Crew.Count && i < JeepSeats.Length; i++)
        {
            Vector2 seat = W(JeepSeats[i].X * l, JeepSeats[i].Y * w);
            riders.Add((seat.X + seat.Y, jeep.Crew[i], Top(JeepSeats[i].X, JeepSeats[i].Y)));
        }
        riders.Sort((a, b) => a.Depth.CompareTo(b.Depth));
        foreach (var r in riders) DrawRider(r.S, r.P, jeep.Facing);
    }

    /// <summary>Jeep koltukları (yarı boy / yarı en oranı): ön sol (sürücü), ön sağ, arka sol, arka sağ. Sol = burnun solu (-v).</summary>
    private static readonly Vector2[] JeepSeats = { new(0.12f, -0.5f), new(0.12f, 0.5f), new(-0.52f, -0.5f), new(-0.52f, 0.5f) };

    /// <summary>
    /// Açık kasada oturan asker: gövdenin üst yarısı, rol namlusu, yüz ve rol şeritli miğfer; yaralıysa küçük can çubuğu.
    /// p koltuğun kasa üstündeki kanvas noktası. Dolgular FillPolygon ile yerel koordinatta çizilir.
    /// </summary>
    private void DrawRider(Soldier s, Vector2 p, float facing)
    {
        float fl = s.HitFlash;
        FillPolygon(this, new[] { new Vector2(p.X - 5f, p.Y + 1f), new Vector2(p.X + 5f, p.Y + 1f), new Vector2(p.X + 5f, p.Y - 11f), new Vector2(p.X - 5f, p.Y - 11f) }, Flash(Body, fl));
        DrawPolyline(new[] { new Vector2(p.X - 5f, p.Y + 1f), new Vector2(p.X - 5f, p.Y - 11f), new Vector2(p.X + 5f, p.Y - 11f), new Vector2(p.X + 5f, p.Y + 1f) }, Flash(BodyEdge, fl), 1f);
        Vector2 dir = IsoDir(facing), chest = new(p.X, p.Y - 7f);
        (float barrel, float width) = s.Role switch
        {
            SoldierRole.Shotgunner => (7f, 3f),
            SoldierRole.Sniper => (15f, 1.5f),
            _ => (10f, 2f),
        };
        DrawLine(chest - dir * 2f, chest + dir * barrel, GunColor, width);
        DrawCircle(new Vector2(p.X, p.Y - 15f), 4.3f, Flash(Skin, fl));
        FillPolygon(this, new[]
        {
            new Vector2(p.X - 5.2f, p.Y - 16f), new Vector2(p.X - 3.5f, p.Y - 20.5f),
            new Vector2(p.X + 3.5f, p.Y - 20.5f), new Vector2(p.X + 5.2f, p.Y - 16f)
        }, Flash(BodyDark, fl));
        Color? stripe = s.Role switch { SoldierRole.Shotgunner => ShotgunStripe, SoldierRole.Sniper => SniperStripe, _ => null };
        if (stripe is Color sc)
            FillPolygon(this, new[] { new Vector2(p.X - 4.9f, p.Y - 16.6f), new Vector2(p.X + 4.9f, p.Y - 16.6f), new Vector2(p.X + 4.6f, p.Y - 18.6f), new Vector2(p.X - 4.6f, p.Y - 18.6f) }, Flash(sc, fl));
        if (s.Hp < s.MaxHp)
        {
            float f = Mathf.Clamp(s.Hp / s.MaxHp, 0f, 1f);
            DrawRect(new Rect2(p.X - 7f, p.Y - 26f, 14f, 3f), new Color(0.08f, 0.08f, 0.06f, 0.8f));
            DrawRect(new Rect2(p.X - 6.5f, p.Y - 25.5f, 13f * f, 2f), f > 0.4f ? HpGood : HpLow);
        }
    }

    /// <summary>
    /// Açık dünyada araç üstü durum: can ve yakıt çubuğu (düşükken yanıp söner), hasarda duman, bozuk araçta ünlemli uyarı.
    /// Karanlık katmanının üstünde çizilir, gece de okunur.
    /// </summary>
    private void DrawVehicleStatus(float px)
    {
        if (!OpenWorld) return;
        var cull = (GetCanvasTransform().AffineInverse() * GetViewportRect()).Grow(80);
        foreach (var v in _battle.Vehicles)
        {
            Vector2 feet = VehicleFeet(v);
            if (!cull.HasPoint(feet)) continue;
            Vector2 hood = Iso(VehicleRender(v) + new Vector2(Mathf.Cos(v.Facing), Mathf.Sin(v.Facing)) * v.Length * 0.6f) - new Vector2(0, 14f);
            if (v.LowHp)
                for (int i = 0; i < (v.Broken ? 9 : 4); i++)
                {
                    float t = (_clock * 0.45f + i / (v.Broken ? 9f : 4f)) % 1f;
                    float sway = Mathf.Sin(_clock * 1.3f + i * 2.1f) * 5f * t;
                    Color smoke = v.Broken ? new Color(0.10f, 0.10f, 0.11f) : new Color(0.42f, 0.42f, 0.43f);
                    DrawCircle(hood + new Vector2(sway + 6f * t, -46f * t), 3f + 8f * t, smoke with { A = (v.Broken ? 0.75f : 0.5f) * (1f - t) });
                }

            float blink = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(_clock * 7f));
            Vector2 at = feet - new Vector2(15f, v == _battle.Heal ? 58f : 46f);
            Gauge(at, v.Hp / v.MaxHp, v.LowHp ? WarnColor with { A = blink } : HullColor);
            Gauge(at + new Vector2(0, 5f), v.Fuel / v.MaxFuel, v.LowFuel ? WarnColor with { A = blink } : LootFuel);
            if (v.CanMove) continue;
            Vector2 sign = at + new Vector2(15f, -13f);
            FillPolygon(this, new[] { sign + new Vector2(0, -9f), sign + new Vector2(9.5f, 7f), sign + new Vector2(-9.5f, 7f) }, new Color(0.08f, 0.08f, 0.08f, 0.9f));
            FillPolygon(this, new[] { sign + new Vector2(0, -6.5f), sign + new Vector2(7.2f, 5.6f), sign + new Vector2(-7.2f, 5.6f) }, (v.Broken ? WarnColor : LootAmmo) with { A = blink });
            DrawRect(new Rect2(sign.X - 0.9f, sign.Y - 2.5f, 1.8f, 4.6f), Colors.Black);
            DrawRect(new Rect2(sign.X - 0.9f, sign.Y + 3f, 1.8f, 1.6f), Colors.Black);
        }

        void Gauge(Vector2 at, float share, Color color)
        {
            DrawRect(new Rect2(at - new Vector2(1f, 1f), new Vector2(32f, 5f)), new Color(0.05f, 0.05f, 0.05f, 0.8f));
            if (share > 0f) DrawRect(new Rect2(at, new Vector2(30f * share, 3f)), color);
        }
    }

    /// <summary>Aracın üstünde dört nokta: dolu koltuklar açık renkli. İçeride tedavi varsa yeşil artı nabız atar.</summary>
    private void DrawCrewPips(Vehicle v)
    {
        Vector2 top = VehicleFeet(v) - new Vector2(0, v == _battle.Heal ? 44f : 32f);
        for (int i = 0; i < Vehicle.Capacity; i++)
        {
            Vector2 p = top + new Vector2((i - 1.5f) * 7f, 0);
            bool seat = i < v.Crew.Count;
            DrawCircle(p, 3f, new Color(0, 0, 0, 0.55f));
            // Açık dünyada yaralı koltuğu can rengine döner
            bool hurt = seat && OpenWorld && v.Crew[i].Hp < v.Crew[i].MaxHp;
            DrawCircle(p, 2.1f, hurt ? v.Crew[i].Hp > 0.4f * v.Crew[i].MaxHp ? HoldColor : HpLow : seat ? new Color(0.92f, 0.90f, 0.78f) : new Color(0.35f, 0.35f, 0.32f));
        }
        if (v is HealStation { CrewHealing: true })
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 8f);
            Vector2 c = top - new Vector2(0, 12f + 2f * pulse);
            float s = 4.5f + 1.5f * pulse;
            DrawCircle(c, s + 3f, HealColor with { A = 0.25f + 0.2f * pulse });
            DrawRect(new Rect2(c.X - s, c.Y - 1.6f, 2 * s, 3.2f), MedGreen.Lightened(0.2f));
            DrawRect(new Rect2(c.X - 1.6f, c.Y - s, 3.2f, 2 * s), MedGreen.Lightened(0.2f));
        }
    }

    private void DrawHealArea(float px)
    {
        HealStation heal = _battle.Heal;
        bool stocked = heal.Stock > 0f;
        float pulse = heal.Active ? 0.5f + 0.5f * Mathf.Sin(_clock * 6f) : 0f;
        Color c = stocked ? HealColor : new Color(0.5f, 0.5f, 0.46f);
        Vector2 center = Iso(VehiclePosition);
        DrawIsoEllipse(center, HealStation.Radius, c with { A = 0.10f + 0.08f * pulse }, true, 1f);
        DrawIsoEllipse(center, HealStation.Radius, c with { A = 0.55f + 0.3f * pulse }, false, 2f * px);
        DrawIsoEllipse(center, HealStation.Radius - 6f, c with { A = 0.2f }, false, 1f * px);

        // Ambulans rotası (soluk kırmızı kesikli)
        if (heal.Waypoints.Count > 0)
        {
            Color rc = AmbRed with { A = 0.7f };
            Vector2 prev = center;
            var view = (GetCanvasTransform().AffineInverse() * GetViewportRect()).Grow(160);
            foreach (Vector2 wp in heal.Waypoints)
            {
                Vector2 cur = Iso(wp);
                if (!view.HasPoint(cur)) { prev = cur; continue; }
                DrawDashedLine(prev, cur, rc, 2f * px, 8f * px);
                prev = cur;
            }
            DrawIsoEllipse(prev, 14f, rc, false, 2f * px);
        }
    }

    // Ambulans: gittiği yöne dönen izometrik kutu (yalnızca izleyiciye dönük yüzler çizilir).
    // Yüz 0 = ön, 1 = sağ yan, 2 = arka, 3 = sol yan.
    private const float MinPolygonArea = 1f;   // px² — bunun altındaki poligonlar çizilmez

    // Sandık ve araç yüzleri dışbükey dörtgenlerdir. Genel çokgen üçgenlemesi
    // dünya koordinatlarında dar yüzlerde hassasiyet kaybedebilir.
    private void DrawFace(Vector2[] pts, Color color)
    {
        if (!HasVisibleArea(pts)) return;
        DrawPrimitive(pts, stackalloc Color[] { color, color, color, color }, System.ReadOnlySpan<Vector2>.Empty, null);
    }

    /// <summary>
    /// DrawColoredPolygon yerine kullanılır. Açık dünyada kanvas koordinatları on binlerce piksele çıkar;
    /// motorun üçgenlemesi küçük poligonlarda bu büyüklükte float hassasiyetini kaybedip
    /// "Invalid polygon data" verir. Köşeler ilk noktaya göre yerelleştirilir, tekrar eden (kapanış dahil)
    /// köşeler atılır, alanı olmayan poligon çizilmez.
    /// </summary>
    internal static void FillPolygon(CanvasItem canvas, Vector2[] points, Color color)
    {
        if (points.Length < 3) return;
        Vector2 origin = points[0];
        var local = new List<Vector2>(points.Length);
        foreach (Vector2 point in points)
        {
            Vector2 q = point - origin;
            if (local.Count == 0 || local[^1].DistanceSquaredTo(q) > 1e-6f) local.Add(q);
        }
        while (local.Count > 1 && local[^1].DistanceSquaredTo(local[0]) <= 1e-6f) local.RemoveAt(local.Count - 1);
        if (local.Count < 3) return;
        float twiceArea = 0f;
        for (int i = 2; i < local.Count; i++) twiceArea += (local[i - 1] - local[0]).Cross(local[i] - local[0]);
        if (Mathf.Abs(twiceArea) < 1e-3f) return;
        canvas.DrawSetTransform(origin, 0f, Vector2.One);
        canvas.DrawColoredPolygon(local.ToArray(), color);
        canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    // Büyük dünya koordinatlarında çarpımların yuvarlanması, kenardan görülen
    // araç yüzlerini görünür gösterebilir. Alanı ilk köşeye göre hesapla.
    internal static bool HasVisibleArea(Vector2[] polygon)
    {
        float twiceArea = 0f;
        for (int i = 2; i < polygon.Length; i++)
            twiceArea += (polygon[i - 1] - polygon[0]).Cross(polygon[i] - polygon[0]);
        return Mathf.Abs(twiceArea) >= 2f * MinPolygonArea;
    }

    private void DrawAmbulance()
    {
        HealStation heal = _battle.Heal;
        Vector2 ctr = VehiclePosition;
        float l = HealStation.HalfLength, w = HealStation.HalfWidth, h = 24f;
        float ca = Mathf.Cos(heal.Facing), sa = Mathf.Sin(heal.Facing);
        Vector2 W(float u, float v) => new(ctr.X + u * ca - v * sa, ctr.Y + u * sa + v * ca);
        Vector2[] wc = { W(l, -w), W(l, w), W(-l, w), W(-l, -w) };
        var up = new Vector2(0, h);
        Vector2 Face(int i, float t, float hz) => Iso(wc[i].Lerp(wc[(i + 1) % 4], t)) - up * hz;
        Vector2[] FaceQ(int i, float t0, float t1, float h0, float h1) =>
            new[] { Face(i, t0, h0), Face(i, t1, h0), Face(i, t1, h1), Face(i, t0, h1) };
        Vector2 Top(float u, float v) => Iso(W(u * l, v * w)) - up;

        var shadow = new Vector2[4];
        for (int i = 0; i < 4; i++) shadow[i] = Iso(wc[i] + new Vector2(5f, 6f));
        DrawFace(shadow, new Color(0, 0, 0, 0.22f));

        Vector2[] normals = { new(ca, sa), new(-sa, ca), new(-ca, -sa), new(sa, -ca) };
        for (int i = 0; i < 4; i++)
        {
            if (normals[i].X + normals[i].Y <= 0f) continue;   // arkaya bakan yüz görünmez
            float shade = 0.18f - 0.10f * (normals[i].Y - normals[i].X) / 1.414f;
            DrawFace(FaceQ(i, 0f, 1f, 0f, 1f), AmbBody.Darkened(shade));
            DrawFace(FaceQ(i, 0f, 1f, 0.38f, 0.52f), AmbRed);                    // şerit
            if (i == 0)
            {
                DrawFace(FaceQ(0, 0.12f, 0.88f, 0.58f, 0.88f), AmbGlass);       // ön cam
                Color lamp = heal.HasDriver ? new Color(1f, 0.95f, 0.75f) : new Color(0.55f, 0.53f, 0.46f);
                DrawCircle(Face(0, 0.18f, 0.22f), 2.2f, lamp);                             // farlar
                DrawCircle(Face(0, 0.82f, 0.22f), 2.2f, lamp);
            }
            else if (i == 2)
            {
                DrawLine(Face(2, 0.5f, 0.05f), Face(2, 0.5f, 0.9f), new Color(0.2f, 0.2f, 0.18f, 0.6f), 1f);
            }
            else
            {
                bool frontAtStart = i == 1;   // yüz 1 önden arkaya, yüz 3 arkadan öne gider
                float g0 = frontAtStart ? 0.06f : 0.74f, g1 = frontAtStart ? 0.26f : 0.94f;
                DrawFace(FaceQ(i, g0, g1, 0.58f, 0.88f), AmbGlass);             // kabin camı
                float cc = frontAtStart ? 0.6f : 0.4f;
                DrawFace(FaceQ(i, cc - 0.035f, cc + 0.035f, 0.56f, 0.94f), AmbRed); // yan haç
                DrawFace(FaceQ(i, cc - 0.08f, cc + 0.08f, 0.70f, 0.80f), AmbRed);
                foreach (float t in new[] { 0.2f, 0.8f }) DrawCircle(Face(i, t, 0f), 4.5f, new Color(0.15f, 0.14f, 0.12f));
            }
        }

        DrawFace(new[] { Top(1, -1), Top(1, 1), Top(-1, 1), Top(-1, -1) }, AmbBody.Lightened(0.05f));
        DrawFace(new[] { Top(-0.05f, -0.22f), Top(-0.05f, 0.22f), Top(-0.75f, 0.22f), Top(-0.75f, -0.22f) }, AmbRed);
        DrawFace(new[] { Top(-0.22f, -0.65f), Top(-0.22f, 0.65f), Top(-0.58f, 0.65f), Top(-0.58f, -0.65f) }, AmbRed);

        // Tepe lambası: sürücü varken yanıp söner (kırmızı/mavi), tedavi sırasında daha hızlı
        Color lampColor = new(0.40f, 0.22f, 0.20f);
        if (heal.HasDriver)
        {
            bool phase = Mathf.Sin(_clock * (heal.Active ? 14f : 7f)) > 0f;
            lampColor = phase ? new Color(0.92f, 0.38f, 0.32f) : new Color(0.40f, 0.55f, 0.85f);
        }
        DrawFace(new[] { Top(0.62f, -0.5f), Top(0.62f, 0.5f), Top(0.42f, 0.5f), Top(0.42f, -0.5f) }, lampColor);
        if (heal.HasDriver) DrawCircle(Top(0.52f, 0f), 7f, lampColor with { A = 0.25f });

        Vector2[] topOutline = { Top(1, -1), Top(1, 1), Top(-1, 1), Top(-1, -1), Top(1, -1) };
        DrawPolyline(topOutline, Edge, -1f);
    }

    private void DrawTracers(float px)
    {
        foreach (Tracer t in _battle.Tracers)
        {
            float a = 1f - t.Age / t.Life;
            Vector2 from = Iso(t.From) + new Vector2(0, -24f), to = Iso(t.To) + new Vector2(0, -20f);
            switch (t.Role)
            {
                case SoldierRole.Sniper:
                    DrawLine(from, to, SniperTracer with { A = 0.25f * a }, 6f * px);   // parlak hale
                    DrawLine(from, to, SniperTracer with { A = a }, 2.4f * px);
                    DrawCircle(from, 4f + 4f * a, SniperTracer with { A = a });
                    DrawCircle(to, 3f * a + 1f, SniperTracer with { A = a });
                    break;
                case SoldierRole.Shotgunner:
                    DrawLine(from, to, TracerColor with { A = 0.7f * a }, 1.1f * px);
                    DrawCircle(from, 4f + 3f * a, TracerColor with { A = 0.8f * a });
                    break;
                default:
                    DrawLine(from, to, TracerColor with { A = 0.9f * a }, 1.6f * px);
                    DrawCircle(from, 3f + 3f * a, TracerColor with { A = a });
                    break;
            }
        }
    }

    private void DrawBlock(int x, int y)
    {
        float h = _map.Height(x, y);
        Color c = _map.BlockColor(x, y);
        Vector2 a = Iso(x * T, y * T), b = Iso((x + 1) * T, y * T);
        Vector2 cc = Iso((x + 1) * T, (y + 1) * T), d = Iso(x * T, (y + 1) * T);
        var up = new Vector2(0, h);

        var sh = new Vector2(8f, 6f);
        FillPolygon(this, new[] { d + sh, cc + sh, b + sh, b, cc, d }, new Color(0, 0, 0, 0.18f));
        FillPolygon(this, new[] { d, cc, cc - up, d - up }, c.Darkened(0.12f));   // +y yüzü
        FillPolygon(this, new[] { b, cc, cc - up, b - up }, c.Darkened(0.32f));   // +x yüzü
        FillPolygon(this, new[] { a - up, b - up, cc - up, d - up }, c.Lightened(0.08f));

        bool openY = !_map.Solid(x, y + 1), openX = !_map.Solid(x + 1, y);
        if (_map.HasWindows(x, y) && h >= 50f)
        {
            int floors = (int)(h / 30f);
            for (int f = 0; f < floors; f++)
            {
                float h0 = f * 30f + 10f, h1 = h0 + 12f;
                if (openY) FillPolygon(this, FaceQuad(d, cc, 0.3f, 0.7f, h0, h1), WindowColor);
                if (openX) FillPolygon(this, FaceQuad(b, cc, 0.3f, 0.7f, h0, h1), WindowColor);
            }
        }

        if (openY) DrawLine(d - up, cc - up, Edge, -1f);
        if (openX) DrawLine(b - up, cc - up, Edge, -1f);
        if (!_map.Solid(x, y - 1)) DrawLine(a - up, b - up, Edge, -1f);
        if (!_map.Solid(x - 1, y)) DrawLine(a - up, d - up, Edge, -1f);
        if (openX && openY) DrawLine(cc, cc - up, Edge, -1f);
    }

    private static Vector2[] FaceQuad(Vector2 p0, Vector2 p1, float t0, float t1, float h0, float h1)
    {
        Vector2 q0 = p0.Lerp(p1, t0), q1 = p0.Lerp(p1, t1);
        return new[] { q0 - new Vector2(0, h0), q1 - new Vector2(0, h0), q1 - new Vector2(0, h1), q0 - new Vector2(0, h1) };
    }

    private void DrawSoldier(Soldier s)
    {
        float fl = s.HitFlash;
        Vector2 p = Iso(RenderPosition(s));
        DrawIsoEllipse(p, 8f, Shadow, true, 1f);
        DrawRect(new Rect2(p.X - 4.5f, p.Y - 9f, 3.4f, 9f), Flash(BodyDark, fl));
        DrawRect(new Rect2(p.X + 1.1f, p.Y - 9f, 3.4f, 9f), Flash(BodyDark, fl));
        var body = new Rect2(p.X - 6f, p.Y - 24f, 12f, 16f);
        DrawRect(body, Flash(Body, fl));
        DrawRect(body, Flash(BodyEdge, fl), false, 1.2f);

        // Rol: namlu uzunluğu/kalınlığı (piyade 13, pompalı kısa-kalın, keskin nişancı uzun-ince + dürbün)
        Vector2 dir = IsoDir(s.Facing), chest = new(p.X, p.Y - 19f);
        (float barrel, float width) = s.Role switch
        {
            SoldierRole.Shotgunner => (9f, 3.4f),
            SoldierRole.Sniper => (20f, 1.6f),
            _ => (13f, 2.2f),
        };
        DrawLine(chest - dir * 3f, chest + dir * barrel, GunColor, width);
        if (s.Role == SoldierRole.Sniper) DrawCircle(chest + dir * 5f + new Vector2(0, -1.8f), 1.6f, GunColor);

        DrawCircle(new Vector2(p.X, p.Y - 29f), 5f, Flash(Skin, fl));
        FillPolygon(this, new[]
        {
            new Vector2(p.X - 6f, p.Y - 30f), new Vector2(p.X - 4f, p.Y - 35f),
            new Vector2(p.X + 4f, p.Y - 35f), new Vector2(p.X + 6f, p.Y - 30f)
        }, Flash(BodyDark, fl));
        // Rol şeridi (miğfer bandı)
        Color? stripe = s.Role switch
        {
            SoldierRole.Shotgunner => ShotgunStripe,
            SoldierRole.Sniper => SniperStripe,
            _ => null,
        };
        if (stripe is Color sc) DrawRect(new Rect2(p.X - 5.6f, p.Y - 32.6f, 11.2f, 2.2f), Flash(sc, fl));
        if (s.HealGlow > 0f)
        {
            float g = s.HealGlow / 0.35f;
            float rise = (_clock * 18f + s.SlotOffset.X + 11f) % 12f;
            DrawCircle(new Vector2(p.X, p.Y - 20f), 13f, HealColor with { A = 0.18f * g });
            Vector2 plus = new(p.X + 8f, p.Y - 40f - rise);
            Color pc = HealColor with { A = 0.9f * g * (1f - rise / 12f) };
            DrawRect(new Rect2(plus.X - 1.2f, plus.Y - 4f, 2.4f, 8f), pc);
            DrawRect(new Rect2(plus.X - 4f, plus.Y - 1.2f, 8f, 2.4f), pc);
        }

        float f = s.Hp / s.MaxHp;
        DrawRect(new Rect2(p.X - 11f, p.Y - 44f, 22f, 4f), new Color(0.08f, 0.08f, 0.06f, 0.8f));
        DrawRect(new Rect2(p.X - 10f, p.Y - 43f, 20f * Mathf.Clamp(f, 0f, 1f), 2f), f > 0.4f ? HpGood : HpLow);
        DrawSoldierStatus(s, p);
    }

    /// <summary>
    /// Can çubuğunun solunda Ateşi Tut işareti (amber çember ve çapraz), sağında mermi: seçiliyken kalan sayı,
    /// mermisi bitince her zaman boş şarjör ve kırmızı 0.
    /// </summary>
    private void DrawSoldierStatus(Soldier s, Vector2 p)
    {
        if (s.Stance == FireStance.HoldFire)
        {
            Vector2 c = new(p.X - 17f, p.Y - 42f);
            DrawCircle(c, 5f, new Color(0.08f, 0.08f, 0.06f, 0.85f));
            DrawArc(c, 4.2f, 0f, Mathf.Tau, 16, HoldColor, 1.4f);
            DrawLine(c + new Vector2(-3f, -3f), c + new Vector2(3f, 3f), HoldColor, 1.4f);
        }
        if (!s.LimitedAmmo) return;
        Font font = ThemeDB.FallbackFont;
        if (s.Ammo == 0)
        {
            var mag = new Rect2(p.X + 13f, p.Y - 48f, 5f, 9f);
            DrawRect(mag, new Color(0.08f, 0.08f, 0.06f, 0.85f));
            DrawRect(mag, AttackColor, false, 1.2f);
            DrawString(font, new Vector2(p.X + 20f, p.Y - 39.5f), "0", HorizontalAlignment.Left, -1, 11, AttackColor);
        }
        else if (_selection.IsSelected(s))
            DrawString(font, new Vector2(p.X + 13f, p.Y - 39.5f), s.Ammo.ToString(), HorizontalAlignment.Left, -1, 10,
                s.Ammo <= RoleStats.StartAmmo(s.Role) / 5 ? HoldColor : new Color(0.92f, 0.90f, 0.80f));
    }

    private void DrawZombie(Zombie z)
    {
        var baseLook = z.Kind switch { ZombieKind.Runner => RunnerLook, ZombieKind.Tank => TankLook, ZombieKind.Screamer => ScreamerLook, _ => NormalLook };
        var look = (Body: Flash(baseLook.Body, z.HitFlash), Dark: Flash(baseLook.Dark, z.HitFlash), Skin: Flash(baseLook.Skin, z.HitFlash));
        float k = z.Stats.Size;
        Vector2 p = Iso(RenderPosition(z));
        Vector2 dir = IsoDir(z.Facing);
        float lean = (z.Kind == ZombieKind.Runner ? 5f : 3f) + z.Lean;
        float halfW = (z.Kind == ZombieKind.Tank ? 7.5f : 6f) * k;
        DrawIsoEllipse(p, 8f * k, Shadow, true, 1f);
        DrawRect(new Rect2(p.X - 4.5f * k, p.Y - 8f * k, 3.2f * k, 8f * k), look.Dark);
        DrawRect(new Rect2(p.X + 1.3f * k, p.Y - 8f * k, 3.2f * k, 8f * k), look.Dark);
        Vector2 top = new(p.X + dir.X * lean * k, p.Y - 22f * k + dir.Y * lean * 0.5f * k);
        FillPolygon(this, new[]
        {
            new Vector2(p.X - halfW, p.Y - 8f * k), new Vector2(p.X + halfW, p.Y - 8f * k),
            new Vector2(top.X + halfW - 1f * k, top.Y), new Vector2(top.X - halfW + 1f * k, top.Y)
        }, look.Body);
        float arm = Mathf.Max(1.6f, 2f * k);
        DrawLine(top + new Vector2(-3f, 3f) * k, top + new Vector2(-3f, 4f) * k + dir * 11f * k, look.Skin, arm);
        DrawLine(top + new Vector2(3f, 3f) * k, top + new Vector2(3f, 4f) * k + dir * 11f * k, look.Skin, arm);
        DrawCircle(top + new Vector2(dir.X * 1.5f, -4f) * k, 4.6f * k, look.Skin);
        if (OpenWorld && z.Kind != ZombieKind.Normal) DrawSpecial(z, p, top, dir, k);

        if (z.Hp < z.MaxHp)
        {
            float f = z.Hp / z.MaxHp, w = 18f * Mathf.Max(1f, k);
            float y = p.Y - 36f * k - 2f;
            DrawRect(new Rect2(p.X - w / 2, y, w, 3f), new Color(0.08f, 0.08f, 0.06f, 0.8f));
            DrawRect(new Rect2(p.X - w / 2, y, w * Mathf.Clamp(f, 0f, 1f), 3f), HpLow);
        }
    }

    /// <summary>
    /// Açık dünya özel türleri: gövde ayrıntısı ve baş üstü işaret. Koşucu turuncu çift ok, Ağır zırh plakası ve kırmızı kalkan,
    /// Çığlıkçı kalkık kollar, açık ağız ve mor ses hunisi. İşaret uzak yakınlıkta da seçilsin diye büyür.
    /// </summary>
    private void DrawSpecial(Zombie z, Vector2 p, Vector2 top, Vector2 dir, float k)
    {
        Vector2 head = top + new Vector2(dir.X * 1.5f, -4f) * k;
        float m = Mathf.Clamp(1.1f / _camera.Zoom.X, 1f, 3f);
        Vector2 at = new(p.X, p.Y - 36f * k - 9f - 5f * m);
        Vector2 M(float x, float y) => at + new Vector2(x, y) * m;
        void Mark(Color c, params Vector2[] shape)
        {
            var back = new Vector2[shape.Length];
            Vector2 mid = Vector2.Zero;
            foreach (var v in shape) mid += v / shape.Length;
            for (int i = 0; i < shape.Length; i++) back[i] = mid + (shape[i] - mid) * 1.45f;
            FillPolygon(this, back, new Color(0.06f, 0.05f, 0.05f, 0.85f));
            FillPolygon(this, shape, c);
        }
        switch (z.Kind)
        {
            case ZombieKind.Runner:
                // Eğik turuncu bant ve çift ok
                DrawLine(top + new Vector2(-5f, 9f) * k, top + new Vector2(5f, 3f) * k, RunnerMark, 2.2f * k);
                Mark(RunnerMark, M(-5f, -4f), M(0f, 0f), M(-5f, 4f));
                Mark(RunnerMark, M(1f, -4f), M(6f, 0f), M(1f, 4f));
                break;
            case ZombieKind.Tank:
                // Omuz ve göğüs plakaları, miğfer
                Color plate = Flash(BrutePlate, z.HitFlash);
                foreach (float side in new[] { -1f, 1f })
                    FillPolygon(this, new[] { top + new Vector2(side * 3f, -1f) * k, top + new Vector2(side * 10f, 0.5f) * k, top + new Vector2(side * 9.5f, 6f) * k, top + new Vector2(side * 4f, 4f) * k }, plate);
                FillPolygon(this, new[] { top + new Vector2(-4.5f, 4f) * k, top + new Vector2(4.5f, 4f) * k, top + new Vector2(3.5f, 11f) * k, top + new Vector2(-3.5f, 11f) * k }, plate.Darkened(0.2f));
                FillPolygon(this, new[] { head + new Vector2(-4.8f, -0.5f) * k, head + new Vector2(-3f, -4.6f) * k, head + new Vector2(3f, -4.6f) * k, head + new Vector2(4.8f, -0.5f) * k }, plate.Darkened(0.1f));
                Mark(BruteMark, M(-4.5f, -4.5f), M(4.5f, -4.5f), M(4.5f, 1f), M(0f, 5.5f), M(-4.5f, 1f));
                break;
            case ZombieKind.Screamer:
                // Kalkık kollar, koyu açık ağız; bağırdıktan sonra kısa süre ağız büyür
                float shout = Mathf.Clamp((z.HerdReadyTick - _battle.Tick - Battle.ScreamCooldownTicks + 45) / 45f, 0f, 1f);
                foreach (float side in new[] { -1f, 1f })
                {
                    DrawLine(top + new Vector2(side * 4f, 3f) * k, top + new Vector2(side * 9f, -2f) * k, ScreamerLook.Skin, 2.2f * k);
                    DrawLine(top + new Vector2(side * 9f, -2f) * k, top + new Vector2(side * 7.5f, -10f) * k, ScreamerLook.Skin, 2f * k);
                }
                DrawCircle(head + new Vector2(dir.X * 1.2f, 1f) * k, (1.7f + 1.5f * shout) * k, new Color(0.22f, 0.03f, 0.10f));
                Mark(ScreamerMark, M(-5.5f, -1.6f), M(-2f, -1.6f), M(5f, -5.5f), M(5f, 5.5f), M(-2f, 1.6f), M(-5.5f, 1.6f));
                break;
        }
    }

    // Zemin düzlemindeki çember: yatayda r·√2, dikeyde yarısı (2:1 izometrik)
    private void DrawIsoEllipse(Vector2 center, float r, Color color, bool filled, float width)
    {
        float rr = r * 1.41421356f;
        DrawSetTransform(center, 0f, new Vector2(1f, 0.5f));
        if (filled) DrawCircle(Vector2.Zero, rr, color);
        else DrawArc(Vector2.Zero, rr, 0f, Mathf.Tau, 48, color, width * 2f);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
