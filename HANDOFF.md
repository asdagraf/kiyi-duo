# Oturum devri · 20 Aralık 2026 · v0.11

Dal `codex/v0.11-world-generation`, v0.10 tabanı `a650936`, son kod `f70c9dd`. Devir sırasında PR #2 açık olduğundan v0.11 inceleme tabanı `codex/v0.10-simulation-time`. Windows çalışmasına v0.11 dalından devam et. Önceki devir için `git show a650936:HANDOFF.md`. Battle.cs ve BattleEvent.cs içindeki oturum öncesi girinti farkları yerelde korundu.

## Teslim

- Varsayılan [County.tscn](godot/scenes/County.tscn) dört asker ve ambulansla başlar. 1024×1024 karo, 32×32 parçalar, yedi yerleşim, çiftlikler, sanayi, hastane, üs, havaalanı ve köprüler. Tohum 42 ile 2.375 bina, 33 yapı tipi, 229.979 dekor kaydı. Açık dünyada dalga yok. Çatışma arenası [Main.tscn](godot/scenes/Main.tscn) ile açılır.
- [Kontroller ve komutlar](README.md) · [Veri, rota ve çizim](docs/ARCHITECTURE.md) · [Yol haritası](docs/ROADMAP.md). Tab ardından G haritayı açar. Z ve X ile bölgeleri gez. N yeni dünya üretir.

## Windows · Claude Code ile devir

Git, Godot 4.8 Mono ve .NET 10 SDK kurulumunu [README](README.md) üzerinden doğrula. Mevcut depoda PowerShell aç. Yerel değişiklik varsa üzerine yazma. Yeni kopya için README’deki klonlama adımını kullan.

```powershell
git remote -v
git status -sb
git fetch origin
git switch codex/v0.11-world-generation
git pull --ff-only origin codex/v0.11-world-generation
git log -5 --oneline
dotnet build godot/AshesOfOrder.csproj
$godot = (Read-Host "Godot 4.8 Mono konsol exe dosyasının tam yolu").Trim('"')
& $godot --version
& $godot --headless --path godot --import
& $godot --path godot -- --seed=42
& $godot --headless --path godot res://tests/WorldTests.tscn
& $godot --headless --path godot res://tests/SimulationTests.tscn
```

### İlk görev · v0.11.1 World Polish

1. Bazı yol ve kavşak geometrileri bozuk. Şeritler kavşaklarda yanlış birleşiyor, çizgiler yer yer kesiliyor veya hizadan kayıyor. Bildirilen örnek Westbrook banliyösü, tohum 42, yaklaşık 146/275. Tab ve G ile haritayı aç, sol tıkla kamerayı taşı. WASD ile koordinatı doğrula. Konum adları yaklaşık olduğundan koordinatı esas al.
2. Yol yüzeyi ve işaret üretimini çizimden ayrı incele. [İlgili kod](docs/ARCHITECTURE.md#yol-incelemesi). Önce ve sonra aynı seed, konum ve zoom ile karşılaştır. Geçilebilirlik testinin görsel hataları yakalamadığını unutma.
3. Harita üretim hatalarını, ardından bina ve çevre çeşitliliğini ele al. 60 Hz simülasyonu, seed tekrarlanabilirliğini ve arena testlerini koru. [Sonraki sürümler](docs/ROADMAP.md#planlanan-sürümler).

## Önceki doğrulama

macOS arm64, Apple M3, Godot 4.8.stable.mono.official.6b1d9928d, Metal Forward+, net10.0. Derleme 0 hata ve 0 uyarı. 600 kare penceresiz açılış temiz. Arena 26/26.

[WorldTests](godot/tests/WorldTests.cs) 42, 0, −17, 12345 ve 2147483647 tohumlarında geçti. Aynı tohumla kayıt eşitliği, tüm yol ağının bağlantısı, yapı çakışması ve su kontrolü, 15 hedefe rota, çiftlikte yürüyüş, köprüden şehre sürüş ve dalgasız ilerleme sınandı. Üretim 261–340 ms. Çiftlikten merkeze 458–493 hücrelik rota 0,21–5,04 ms. İlk çağrı en yavaşıydı.

Computer Use ile sekiz bölge, ambulansa binme, Tab, X, G ve N görüldü. Çatı boşlukları, tekrarlı su dokusu, semt yolları, gölgeler ve N sırasında kapanan sahneye erişim düzeltildi. Araç sağ tıklamayı pencereye iletemedi. Haritadan kamera ve ekip taşıma, taktik duraklatmada taşımanın engellenmesi ve yeni tohumla sahne geçişi Godot girdi olaylarıyla doğrulandı. Son görseller CountyBenchmark ile yeniden kaydedildi.

### Grafik ölçümü

1280×720, tohum 42, VSync kapalı, 120 FPS sınırı. [CountyBenchmark](godot/tests/CountyBenchmark.cs) sahne başına 0,4 sn geçişten sonra 3 sn örnekler. Aşağıdaki tekrar `--always-on-top` ile yapıldı.

| Senaryo | FPS | p95 ms | En uzun ms |
|---|---:|---:|---:|
| Çiftlik | 120,0 | 9,20 | 13,17 |
| Şehir | 120,0 | 9,22 | 11,67 |
| Hızlı kamera | 120,0 | 9,28 | 9,69 |
| Zoom | 119,2 | 9,17 | 19,37 |
| Orman kenarı | 120,0 | 9,21 | 10,63 |

İki koşuda başlangıç RSS 259 ve 364 MiB, grafik modunda üretim 287 ve 319 ms. Hızlı geçişte yeni zemin dokusu oluşturulan 27 karede en uzun süre sırasıyla 8,49 ve 9,68 ms. İlk koşuda çiftlikte 795,09 ms tek kare ile ortalama 89 FPS, şehirde 30,28 ms tek kare ile 119,6 FPS görüldü. Büyük sıçrama tekrarlanmadı, nedeni bilinmiyor. Sonuçlar kısa keşif ölçümleri.

## Açık konular

- Windows, M3 Pro ve uzun oturumlar doğrulanmadı. Performans incelemesinde 795 ms süren tek kareyi profille ve hedef nüfus için yakınlık ve rota maliyetini ölç. 5.000–10.000 kalıcı zombi bu sürümde yok. Bireysel kontrol ertelendi.
- Katalog hedef listesinin bir bölümünü kapsıyor. Bazı yapılar cephe ve çatı çizimlerini paylaşır. İç mekân, yağma ve dinamik hasar yok. Dekor araçları ve çitler fiziksel engel değil. Her bina girişi için erişim garantisi verilmedi.
- v0.10'daki zorunlu grafik çıkışında ses uyarısı bu çalışmada yeniden sınanmadı. Normal kapanış ve ölçüm sahnesinde görülmedi.
