# Ashes of Order

**İzometrik taktik zombi hayatta kalma oyunu** · Godot 4.8 (.NET / C#) · Sürüm **v0.9**

## Proje Özeti

Ashes of Order, merkezi otoritenin çöktüğü bir bölgede küçük bir mangayı yönettiğin izometrik bir hayatta kalma ve gerçek zamanlı strateji oyunu.

Şu anki **v0.9**, oyunun çatışma çekirdeğini sınayan tek haritalık bir **dikey kesit**. Oyuncu 24×24 karoluk izometrik bir harita üzerinde 4 kişilik mangayı ve sürülebilir bir ambulansı yönetir, giderek zorlaşan zombi dalgalarına karşı hayatta kalmaya çalışır.

**Sonraki hedef:** Bu çatışma çekirdeğini tek arenadan çıkarıp **açık dünya** yapısına taşımak: kesintisiz bölge haritası, keşif ve operasyonlar, yerleşim/konvoy, komşu topluluklar.

> Repo kökündeki `index.html` ve `game/`, v0.1–v0.2 tarayıcı (JavaScript) prototipidir; arşiv amaçlı duruyor, aktif geliştirme `godot/` altındadır. Uzun vadeli oyun tasarımı belgesinin önceki tam hâli git geçmişindedir: `git show dd06504:README.md`

## Mevcut Özellikler

- **Dalga sistemi:** Dalga N'de `4 + 3N` zombi; dalgalar arasında 4 sn nefes arası. Her dalgada zombi canı, hızı ve hasarı artar. Aynı anda haritada en fazla 40 zombi.
- **Zombi tipleri:**
  - *Normal:* dengeli (60 can).
  - *Runner:* 2. dalgadan itibaren; küçük, hızlı, az canlı (30 can).
  - *Tank:* 3. dalgadan itibaren; büyük, yavaş, çok canlı ve sert vurur (220 can).
- **4 kişilik manga ve 3 rol:** Her asker 100 can, menzildeki hedefe otomatik ateş eder. A* yol bulma ve 2×2 dizilim.
  - *2× Piyade:* 230 menzil, 25 hasar, 0,9 sn atış aralığı.
  - *1× Pompalı:* 135 menzil, tek atışta koniye 5 saçma (her biri 15 hasar), 1,35 sn.
  - *1× Keskin Nişancı:* 420 menzil, 95 hasar, 2,1 sn; önce Tank'ları, sonra en yüksek canlı hedefi seçer.
- **Ambulans:** Bir asker biner (3 karo içindeyse hemen, uzaksa yürüyerek), A* ile sürülür (155 hız, yumuşak dönüş). Dururken çevresindeki 1,7 karoluk yeşil çemberde askerleri ortak **tedavi stoğundan** iyileştirir (25 HP/sn; stok 250 ile başlar, her dalga +75). 90 hızın üstünde zombileri ezer: 35–55 hasar ve fırlatma. İçerideki sürücü hedef alınmaz, ateş etmez ve bomba hasarı almaz.
- **İkmal sandıkları:** Her dalganın başında mangadan 5–10 karo uzağa bir sandık düşer (en fazla 2 aktif). Asker veya sürücülü ambulans 1,2 karo yaklaşınca toplanır.
  - *Sağlık (beyaz/yeşil):* tedavi stoğuna +100 HP.
  - *Mühimmat (turuncu/altın):* 12 sn **Overdrive** (+%35 ateş hızı).
  - Ekran dışındaki sandıklar için kenarda yön oku gösterilir.
- **El bombası:** İmlece en yakın asker atar (en fazla 320 birim). 0,55 sn yay çizer, yerde patlama alanı önizlemesi görünür. 95 birim yarıçapta 110 hasar verir (kenarda %40'a düşer) ve zombileri dışa fırlatır. **Dost ateşi:** dışarıdaki askerler bu hasarın %40'ını alır. Bekleme süresi 10 sn.
- **Taktik minimap:** Sağ altta 160×160 izometrik karo. Binalar, askerler, ambulans, sandıklar, zombiler (Tank daha büyük), bomba hedefi ve kamera görüş alanı.
- **Çatışma hissi:** 0,1 sn vuruş parlaması, isabet kıvılcımları, çarpma ve patlama şok dalgaları, yerde kalan izler (son 30).
- **Dosyasız sentetik ses:** `AudioStreamGenerator` ile üretilen yumuşak efektler (piyade, pompalı ve keskin nişancı atışları, isabet, çarpma, ölüm, sandık, patlama). Harici ses dosyası yok.
- **Duraklatma ve oyun sonu:** Duraklatma paneli. Manga düşünce ulaşılan dalga, öldürülen zombi ve hayatta kalma süresini gösteren özet kartı.

## Kontroller

| Kontrol | İşlev |
|---|---|
| Sol tık | Mangayı tıklanan noktaya yürüt (basılı tutup sürükleyerek yönlendir) |
| Sağ tık | Ambulansı sür (yalnızca içinde sürücü varken; basılı tutup sürükleyebilirsin) |
| E | Ambulansa bin / in |
| Q / Space | İmlecin olduğu yere el bombası at |
| WASD / Ok tuşları / Orta tık sürükle | Kamerayı kaydır |
| Fare tekerleği | Yakınlaştır / uzaklaştır (0,5×–2×) |
| M | Sesi aç / kapat |
| Esc / P | Duraklat / devam et |
| R | Oyunu tamamen yeniden başlat |

## Kurulum ve Çalıştırma

**Gereksinimler** (`godot/AshesOfOrder.csproj` ve `godot/project.godot` ile uyumlu):

- **Godot 4.8 stable, .NET sürümü** (C# destekli "Mono/.NET" indirmesi; standart sürüm C# projesini çalıştıramaz). Proje `Godot.NET.Sdk/4.8.0` kullanır.
- **.NET 10 SDK** (hedef çatı `net10.0`).
- Git.

Windows'ta winget ile:

```powershell
winget install -e --id GodotEngine.GodotEngine.Mono
winget install -e --id Microsoft.DotNet.SDK.10
```

**Adımlar:**

```powershell
git clone https://github.com/asdagraf/kiyi-duo.git
cd kiyi-duo/godot
dotnet build AshesOfOrder.csproj
```

1. `dotnet build` çıktısında **0 Hata / 0 Uyarı** görmelisin.
2. Godot 4.8 (.NET) editörünü aç → **Import** → `godot/project.godot` dosyasını seç.
3. İlk açılışta Godot varlıkları içe aktarır ve `.godot/` klasörünü oluşturur. Ardından **F5** (ana sahne: `res://scenes/Main.tscn`).

> Godot ".NET SDK not found" hatası verirse `dotnet` komutu PATH'te değildir. Kurulumdan sonra terminali veya Godot'yu yeniden başlat; gerekirse `C:\Program Files\dotnet` dizinini PATH'e ekle.

## Proje Mimarisi (Dosya Haritası)

Simülasyon düz C# sınıflarındadır (düğüm değil); `Main` girdiyi alır, simülasyonu ilerletir ve her şeyi çizer.

```
godot/
├── project.godot           Godot proje ayarları (ana sahne, 1280×720, assembly adı)
├── AshesOfOrder.csproj     .NET projesi (Godot.NET.Sdk 4.8.0, net10.0)
├── scenes/Main.tscn        Tek sahne: Main, kamera, HUD (bilgi, dalga yazısı, minimap, duraklatma, oyun sonu kartı), ses
└── scripts/
    ├── Main.cs             Girdi, simülasyon döngüsü, derinlik sıralı izometrik çizim, efekt çizimi ve HUD
    ├── Battle.cs           Çatışma simülasyonu: manga emirleri, zombi takibi, ateş, ambulans sürüşü/çarpması, sandıklar, el bombası
    ├── Units.cs            Unit / Soldier / Zombie birimleri ve mermi izi (Tracer)
    ├── SoldierRole.cs      Asker rolleri (Piyade, Pompalı, Keskin Nişancı) ve silah profilleri
    ├── Waves.cs            Dalga yöneticisi, zombi tipleri ve dalgaya göre ölçeklenen istatistikler
    ├── HealStation.cs      Sürülebilir ambulans: hareket, sürücü ve mobil tedavi stoğu
    ├── SupplyCrate.cs      İkmal sandığı ve tipleri (Sağlık, Mühimmat)
    ├── Grenade.cs          Uçuştaki el bombası (parabolik yay, iniş zamanı)
    ├── BattleEvent.cs      Simülasyonun her karede ürettiği olaylar (efekt ve ses tetikleyicisi)
    ├── Effects.cs          Görsel efekt durumu: kıvılcımlar, halkalar, yer izleri
    ├── SynthAudio.cs       AudioStreamGenerator ile dosyasız sentetik ses ve sessize alma
    ├── Minimap.cs          Sağ alt köşedeki taktik minimap
    ├── WorldMap.cs         24×24 karo harita, binalar/duvarlar, A* yol bulma ve görüş hattı
    ├── IsoMath.cs          İzometrik dönüşümler (dünya ↔ ekran), karo ve derinlik yardımcıları
    └── CameraController.cs Kamera kaydırma, sürükleme ve fare noktasına yumuşak zoom
```

## Ekip Çalışma Notları

- **Branch:** Yeni her özellik için `main`'den ayrı bir branch aç (`git switch -c feature/ozellik-adi`); `main`'e doğrudan commit atma, işi pull request ile birleştir.
- **`.uid` dosyaları:** Godot her script için `Dosya.cs.uid` oluşturur. Bunları **her zaman commit'e dahil et**; sahneler script'lere bu kimliklerle bağlanır, eksik kalırsa diğer bilgisayarda referanslar kırılır.
- **Derleme çıktıları:** `.godot/`, `.mono/`, `godot/bin/` ve `godot/obj/` `.gitignore` ile dışarıda tutulur; commit'e eklenmez. Godot ve `dotnet build` bunları her makinede yeniden oluşturur.
- **Commit öncesi:** `dotnet build` çıktısının 0 hata / 0 uyarı olduğunu kontrol et ve oyunu Godot'da bir kez çalıştır.
- **Satır sonları:** Windows'ta Git, LF → CRLF uyarısı verebilir; zararsızdır.
