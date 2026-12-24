# Tasarım ve teknik kararlar

20 Aralık 2026 · Proje sahibinin güncel yönlendirmesi. Uygulama farkları [mimaride](ARCHITECTURE.md), uzun vadeli ayrıntılar [tasarımda](GAME_DESIGN.md) izlenir.

| Durum | Karar ve sonucu |
|---|---|
| Kesin | Oyun gerçek zamanlı, izometrik bir strateji ve hayatta kalma oyunudur. Space taktiksel duraklatmaya ayrılır. Duraklatmada emir verilebilir. |
| Uygulandı | Tek oyuncuda 1×, 2×, 4×, 8× hızlar. Çok oyunculu zaman yönetimi açık. |
| Kesin | Kalıcı dünya oyuncudan bağımsız işler. Zombiler dünya nüfusundandır. Yoğunluk coğrafya ve çevreden etkilenir. Temizlenen alan göç ya da dönüşüm gibi bir nedenle yeniden tehdit altına girer. |
| Kesin | Sonsuz arena ve numaralı dalgalar ana döngü olmayacak. Dalga bitişi kaynak yenilemeyecek. |
| Vizyon | ABD’de küçük gruptan yüzlerce kişiye büyüme, bireysel ve manga kontrolü, lojistik, yerleşim ve göçebe konvoy, liderler ve bağımsız topluluklar. Ayrıntılı izometrik pixel art hedefleniyor. |
| Teknik | Godot 4.8 .NET, C#, net10.0, macOS ve Windows. Mevcut kullanılabilir sistemler korunur. İleride ağ desteği için emirler ve simülasyon sunumdan ayrılır. |
| İş akışı | Sıralı oturumlar, tek ekip rehberi ve oturum sonu devir kaydı. Eski Duo süreci kapalı. |

## v0.10 uygulama kararları · 20 Aralık 2026

- Proje sahibinin talebiyle başlangıç frekansı 60 Hz. Space taktiksel, Esc menü duraklatmasıdır. Q bomba olarak kalır. P eski menü kısayoludur. 1–4 hız seçer.
- Emir, uygulama adımı ve giriş sırası birlikte saklanır. Dünya dururken yeni emirler ilk çalışacak adımı bekler. Sunum her adımdan sonra olayları okur. Kayıt ve ağ desteği için bu sınır korunacak.
- Teknik seçim olarak karede 32 işlem ve 480 bekleyen adım sınırı kullanıldı. Fazla süre görünür biçimde kayda geçer. Neden ve örnek [mimaride](ARCHITECTURE.md).
- Son sürücünün yenilmez kalmasını önlemek için yalnızca dışarıda yaşayan asker yokken temas hasarı alması seçildi. Bu denge kararı araç dayanıklılığı tasarlanırken yeniden değerlendirilebilir.
- Dalga ve otomatik ikmal yalnızca mevcut test arenasında korunuyor. Bireysel kontrol, yeni harita, ekonomi ve sanat yenilemesi sonraki sürümlere bırakıldı.

## v0.11 · Redwood County

Keşif sahnesi ana giriş oldu. Dalga ve otomatik ikmal regresyon arenasında kaldı. Dünya 1024×1024 karo olarak üretildi. 32×32 parçalar mevcut teknik tercihtir. Kalıcı nüfus öncesinde yol ve çevre iyileştirmeleri planlandı. [Sürüm hedefleri](ROADMAP.md)

## v0.11.1 · 21 Aralık 2026

Kalıcı nüfustan önce ulaşımın ve keşfin okunabilirliği ele alındı. Tahliye ve terk edilmiş araç sahneleri görsel katmanda kaldı. Bu sürüm yağma, iç mekân, ekonomi veya yeni savaş kuralları getirmiyor. [Uygulama](ARCHITECTURE.md)

## v0.18 denge değerleri · 24 Aralık 2026

Proje sahibi ilk denge değerlerini onayladı: Jeep 300 can / 40 L, ambulans 400 can / 60 L, dolu depo yaklaşık 900 karo, yakıt bidonu +20 L, tamir kiti +150 can. Etkilenen sistem: açık dünyada araç yakıtı, gövdesi ve ikmali. Diğer teknik değerler [devir kaydında](../HANDOFF.md) izlenir. [Uygulama](ARCHITECTURE.md)

## Açık konular

Gün süresi, örnek nüfus eğrisi, 100 bin zombi deneyi, tür dağılımları, yer adları, senaryolar, kesin tedavi, zafer koşulları, dil modeli ve ağ senkronizasyonu onay bekleyen örnek veya araştırma konularıdır. Eski sürüm tablosu teslim taahhüdü oluşturmaz. Yeni kararları tarih, gerekçe ve etkilenen sistemle kaydedin.
