# Oturum devri · 20 Aralık 2026 · macOS

**Kapsam** İlk teknik inceleme. Başlangıçta çalışma ağacı temizdi. Yerel main ve GitHub main `be81672` idi. Yerel dal `codex/v09-inceleme`. Push yapılmadı. Aktif oyun, proje ayarları, README ve arşiv JS değişmedi.

## Teslim

- [Tasarım](docs/GAME_DESIGN.md) dd06504 kaynağından döndü. Bölüm 2–10 kaynakla birebir karşılaştırıldı. Eski Duo talimatları geçmişte kaldı.
- [Ekip rehberi](AGENTS.md) tek kaynak. CLAUDE.md onu içe aktarır. [Mimari](docs/ARCHITECTURE.md), [kararlar](docs/DECISIONS.md) ve [önerilen sıra](docs/ROADMAP.md) eklendi.
- Güncel README v0.9 çatışma kesitini anlatıyor. Tarihsel v0.9 AI topluluğu hedefi uygulanmadı. JS arşivinde duraklatmada emir, ateş izni, mühimmat, ses araştırma ve tahliye örnekleri var.

## Derleme ve oynanış

- Kullanıcının güncel kurulumu `godot-mono` → `/Applications/Godot_mono.app/Contents/MacOS/Godot` → `4.8.stable.mono.official.6b1d9928d`. İlk test için alınan aynı sürümün ayrı kopyası kullanıcı uygulamaları dizininden geçici klasöre geri taşındı.
- SDK 10.0.405 ile temiz derleme ve varsayılan 11.0.101 ile derleme 0 hata, 0 uyarı. net10.0 hedefi korunuyor. SDK 10 seçimi depo dışı geçici global.json ile yapıldı. İlk SDK açılışında workload doğrulama bildirimi görüldü. İlk oyun HUD’unda çalışma zamanı 11.0.1 göründü.
- Yeni kurulumda `godot-mono --headless --path godot --verbose --quit-after 600` başarılı. `godot-mono --path godot --print-fps --verbose --quit-after 1800` Metal Forward+ üzerinde 119–120 FPS, çıkış 0. Bu kısa başlangıç ölçümü kalabalık testi sayılmaz.
- Grafik çıkışında AudioStreamGenerator ve AudioStreamGeneratorPlayback nesneleri için ObjectDB uyarısı var. Önceki 180 karelik penceresiz testte de görüldü. İlk grafik oturumundaki shader önbellek yazma hataları yeni çalıştırmada tekrarlanmadı. Kalıcı bellek artışı ölçülmedi.
- Computer Use ile ilk 4.8 Mono kopyasında R, P, kamera kaydırma, M göstergesi, E ile binme, Space ile bomba yayı ve alan göstergesi, minimap, ilk dalgadan ikinciye geçiş ve 250 → 325 HP görüldü. Duraklatma paneli mangayı örttü. Duraklatmada E işlemedi. Varsayılan 0,75× görünümde rol şeritleri küçük, binalar birimleri örtebiliyor. Üç satırlık HUD zemine karışıyor.
- Pencere erişimi ve ekran yakalama hataları nedeniyle fareyle rota, sürükleme, yakınlaştırma ve sağ tık sürüşü görsel olarak güvenilir doğrulanamadı. Yeni kurulumda editörün Main.tscn penceresi doğrulandı. Ses kalitesi, yenilgi kartı ve Windows denenmedi.

## Geçici simülasyon testi

Yeni godot-mono ile be81672 kopyasında ayrı bir test sahnesi çalıştı. Depoya test kodu eklenmedi. 12 kontrolden 11’i geçti. Duvar çevresinde (11,12) → (11,18) hareket, boş araca emir reddi, sürücüyle hedefe varış ve aynı askerin inmesi, dost ateşi, bekleme, iki sandık ve stoktan tedavi doğrulandı.

**Başarısız kontrol** ThrowGrenade sonrası GrenadeThrown mevcut. Bir Battle.Update sonrası olay listesinde yok. Main ses tüketicisini o noktada çağırıyor. Test çıkışı 1. Patlama hasarı çalışıyor.

**Tekrar deneyi** WorldMap, Battle başlangıç (11,12), ambulans (12,14), seed 42, emir yok. Her döngüde Update(1f/hz), manga düşünce veya 180 saniyede dur. Buradaki Hz simülasyon çağrı sıklığıdır.

| Hz | Süre | Dalga | Öldürülen | Hayatta |
|---|---:|---:|---:|---:|
| 30 | 161,7 sn | 6 | 78 | 0 |
| 60 (iki tekrar) | 111,2 sn | 5 | 61 | 0 |
| 120 | 180 sn | 4 | 44 | 4 |

120 Hz denemesi 200 saniyeye uzatıldığında iki zombi yaklaşık (92,908) ve (80,920) noktalarında kaldı. Sonraki hedefler (75,925) ve (125,875). Yeniden rota ile ayrışmanın etkileşimini araştır. Başka bir yapay senaryoda tek sürücü bırakılınca 20 saniyede 7 zombi hedefsiz kaldı. GrenadeReady false iken HUD yalnızca sayaca bakıyor.

## Sonraki oturum

Önce dal ve tabanı doğrula. Testleri kalıcılaştırmayı, sabit adımı ve duraklatmada emirleri [ilk aşama](docs/ROADMAP.md) olarak öneriyoruz. Ses nesnelerinin ömrünü tekrarlı R ve çıkışla ölç. Windows’ta aynı senaryoyu çalıştır. Yeni sonuçlar ve açık risklerle bu dosyayı güncelle.
