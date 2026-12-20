# Oturum devri · 20 Aralık 2026 · v0.11

Dal `codex/v0.11-world-generation`, v0.10 tabanı `a650936`, son kod `f70c9dd`. PR #2 bu çalışmadan ayrı. Push ve merge yapılmadı. Önceki devir için `git show a650936:HANDOFF.md`. Battle.cs ve BattleEvent.cs içindeki oturum öncesi girinti farkları yerelde korundu.

## Teslim

- Varsayılan [County.tscn](godot/scenes/County.tscn) dört asker ve ambulansla başlar. 1024×1024 karo, 32×32 parçalar, yedi yerleşim, çiftlikler, sanayi, hastane, üs, havaalanı ve köprüler. Tohum 42 ile 2.375 bina, 33 yapı tipi, 229.979 dekor kaydı. Açık dünyada dalga yok. Çatışma arenası [Main.tscn](godot/scenes/Main.tscn) ile açılır.
- [Kontroller ve komutlar](README.md) · [Veri, rota ve çizim](docs/ARCHITECTURE.md) · [Yol haritası](docs/ROADMAP.md). Tab ardından G haritayı açar. Z ve X ile bölgeleri gez. N yeni dünya üretir.

## Doğrulama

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

- Windows, M3 Pro ve uzun oturumlar doğrulanmadı. İlk iş olarak başlangıç sıçramasını profille, hedef nüfus için yakınlık ve rota maliyetini ölç. 5.000–10.000 kalıcı zombi bu sürümde yok. Bireysel kontrol ertelendi.
- Katalog hedef listesinin bir bölümünü kapsıyor. Bazı yapılar cephe ve çatı çizimlerini paylaşır. İç mekân, yağma ve dinamik hasar yok. Dekor araçları ve çitler fiziksel engel değil. Her bina girişi için erişim garantisi verilmedi.
- v0.10'daki zorunlu grafik çıkışında ses uyarısı bu çalışmada yeniden sınanmadı. Normal kapanış ve ölçüm sahnesinde görülmedi.
