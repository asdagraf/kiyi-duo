# Oturum devri · 20 Aralık 2026 · v0.10

Dal `codex/v0.10-simulation-time`, taban `9952bce`. Önceki yerel dokümantasyon commit’leri `8a8bfce` ve `9952bce` korundu. İnceleme hedefi `main`. Birleştirme beklemede. Oyun kodunun son commit’i `6930d86`. Eski v0.9 incelemesi için `git show 9952bce:HANDOFF.md`.

## Teslim

- 60 Hz sabit adım, tohum seçimi, sıralı emirler, görüntü enterpolasyonu, 1×/2×/4×/8×, Space ile taktiksel duraklatma ve Esc/P menüsü. [Kontroller ve komutlar](README.md) · [Mimari ve sınırlar](docs/ARCHITECTURE.md).
- Zombi yeniden rota kilidi, tek sürücünün hedeflenmesi, kaybolan bomba olayı, menzil önizlemesi, yüksek hızdaki efekt ve ses yoğunluğu ele alındı. Mevcut dalga arenası korunuyor.
- Bireysel seçim, yeni harita, ekonomi, kayıt ve ağ katmanı bu oturumda eklenmedi. [Kararlar](docs/DECISIONS.md) · [Önerilen sıra](docs/ROADMAP.md).

## Doğrulama

macOS arm64, Godot 4.8.stable.mono.official.6b1d9928d, Metal Forward+, net10.0. Kullanıcının Homebrew komutu `godot-mono`. .NET 10.0.405 depo dışında geçici SDK seçimiyle, varsayılan 11.0.101 ayrıca denendi. İki derleme 0 hata ve 0 uyarı. Her ikisinde 26/26 test geçti. Git arşivinden önbelleksiz kopyada .NET 10 ile derleme, 26/26 ve 600 kare penceresiz açılış da geçti.

| Kalıcı otomatik kontroller | Başarılı |
|---|---:|
| 30/60/120 FPS × 1/2/4/8 hız, adım adım karşılaştırma | 12/12 |
| Farklı tohum, kesirli süre ve hız geçişleri, uzun kare sınırı | 3/3 |
| Taktiksel duraklatma ve menü, sürükleme, HUD düğmeleri ve gerçek sahne yenileme | 3/3 |
| Bomba olayları ve dost ateşi, menzil önizlemesi, yenilgi, ikmal ve tedavi | 4/4 |
| Duvar rotası ve sürücü, zombi kilidi, arena ilerlemesi, son sürücü | 4/4 |

Tohum 42 ile 48 saniyede 2.880 adım, 3. dalga, 18 öldürme ve 94 olay tüm zamanlamalarda eşleşti. Tohum 43, 17 öldürme ve 85 olay verdi. Bu test sayısal dünya ve olay kaydını karşılaştırır. Gerçek FPS ve oynanış denemeleri ayrıca yapıldı.

### Gerçek grafik ölçümü

[RenderBenchmark](godot/tests/RenderBenchmark.cs) ile FPS başına ayrı başlatma, tohum 42, VSync kapalı, bir saniye ısınma ve art arda her hızda üç saniye. Hücreler ölçülen ortalama FPS / saniyede işlenen adım. Son sütun o satırdaki en yüksek 95. yüzdelik kare süresidir.

| FPS sınırı | 1× | 2× | 4× | 8× | p95 |
|---|---:|---:|---:|---:|---:|
| 30 | 29,98 / 59,96 | 30,02 / 120,09 | 30,00 / 240,00 | 30,01 / 480,10 | 34,72 ms |
| 60 | 59,98 / 59,98 | 60,00 / 120,00 | 60,01 / 240,02 | 60,01 / 480,05 | 18,08 ms |
| 120 | 120,04 / 59,85 | 120,00 / 120,00 | 119,99 / 239,99 | 119,26 / 480,03 | 9,24 ms |

Son ölçümde tüm aralıklarda bekleyen tam adım ve kırpma 0. Kısa pencerelerde tek adım ve ölçüm zamanı farkı ortalamayı etkiler. Her hız farklı çatışma anına denk gelir. Sonuçlar mevcut küçük haritada, uzun süreli yük testi yapılmadı.

### Computer Use ve hata geçmişi

- Editörü etkilemeden oyunu seçebilmek için kurulu uygulamanın imzası doğrulanmış geçici kopyasıyla oynandı. Resmî kurulumun `godot-mono` komutu derleme sonrası doğrulama ve grafik ölçümlerinde kullanıldı.
- İlk testte iki fare emri, E ve Q ile sayaç 21 oldu. Duraklatmada sürükleme tek hedefe indirildi. Tekrarda aynı dört emir dört kayıt oluşturdu. HUD’dan Devam ile 2× hızda araç ve manga ayrı hedeflere gitti. Q atış ve patlama sesleri kayıtta ayrı duyuldu.
- Space, Esc, menüden taktik moda dönüş, kamera, tekerlekle zoom, hız seçimi, M, çatışma, 8× yenilgi kartı (4. dalga, 43 öldürme, 1:32) ve R görüldü. Üç yeniden başlatma sonrası normal çıkışta uyarı yok.
- İki zombi ve son sürücü regresyonları düzeltme öncesi başarısızdı. Arena testi başta normal manga ölünce yanlış alarm verdi. Yol takibini izole etmek için yalnız testte asker canı yükseltildi. Sekiz tohumda 6. dalgaya ulaşıldı. Yenilgi ayrıca test edildi. Penceresiz HUD testi için 64×64 sanal pencerenin içerik boyutu 1280×720 yapıldı.
- İlk ses açılışında 60 FPS sınırında 247,69 ms kare görüldü. Dummy karşılaştırmasında tekrarlanmadı. Ses akışını başlangıca taşıdıktan sonra 60 FPS ölçümündeki en uzun kare 19,25 ms oldu.

## Sonraki geliştirme önceliği

Proje sahibinin belirlediği sıradaki öncelik 1024×1024 açık dünya, prosedürel harita üretimi, farklı bina tipleri, 5.000–10.000 zombilik kalıcı nüfus ve performans optimizasyonu. Bireysel asker kontrolü sonraya ertelendi.

## Açık konular

1. Windows’ta aynı komutları Godot .NET konsol çalıştırıcısıyla tekrarla. Farklı işletim sistemleri arasında birebir sayısal eşitlik doğrulanmadı.
2. Grafik modunda `godot-mono --path godot --verbose --quit-after 360 -- --seed=42 --speed=8` ile motor doğrudan çıktığında AudioStreamGenerator ve AudioStreamGeneratorPlayback için iki ObjectDB uyarısı sürüyor. Normal pencere kapanışı, grafik ölçüm sahnesi ve penceresiz testlerde gözlenmedi. Sürekli bellek artışı gösterilmedi.
3. Canlı oyunda son sürücünün temas hasarını dengele. Zombi çift taraması ve tüm haritanın çizimi hâlâ büyüme sınırları. Sonraki ürün aşaması için [yol haritasına](docs/ROADMAP.md) bak.
