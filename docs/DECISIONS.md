# Tasarım ve teknik kararlar

20 Aralık 2026 · Proje sahibinin güncel yönlendirmesi. Uygulama farkları [mimaride](ARCHITECTURE.md), uzun vadeli ayrıntılar [tasarımda](GAME_DESIGN.md) izlenir.

| Durum | Karar ve sonucu |
|---|---|
| Kesin | Oyun gerçek zamanlı, izometrik bir strateji ve hayatta kalma oyunudur. Space taktiksel duraklatmaya ayrılır. Duraklatmada emir verilebilir. |
| Hedef | Tek oyuncuda 1×, 2×, 4×, 8× hızlar. Çok oyunculu zaman yönetimi açık. |
| Kesin | Kalıcı dünya oyuncudan bağımsız işler. Zombiler dünya nüfusundandır. Yoğunluk coğrafya ve çevreden etkilenir. Temizlenen alan göç ya da dönüşüm gibi bir nedenle yeniden tehdit altına girer. |
| Kesin | Sonsuz arena ve numaralı dalgalar ana döngü olmayacak. Dalga bitişi kaynak yenilemeyecek. |
| Vizyon | ABD’de küçük gruptan yüzlerce kişiye büyüme, bireysel ve manga kontrolü, lojistik, yerleşim ve göçebe konvoy, liderler ve bağımsız topluluklar. Ayrıntılı izometrik pixel art hedefleniyor. |
| Teknik | Godot 4.8 .NET, C#, net10.0, macOS ve Windows. Mevcut kullanılabilir sistemler korunur. İleride ağ desteği için emirler ve simülasyon sunumdan ayrılır. |
| İş akışı | Sıralı oturumlar, tek ekip rehberi ve oturum sonu devir kaydı. Eski Duo süreci kapalı. |

## Açık konular

Gün süresi, örnek nüfus eğrisi, 100 bin zombi deneyi, tür dağılımları, yer adları, senaryolar, kesin tedavi, zafer koşulları, dil modeli ve ağ senkronizasyonu onay bekleyen örnek veya araştırma konularıdır. Eski sürüm tablosu teslim taahhüdü oluşturmaz. Yeni kararları tarih, gerekçe ve etkilenen sistemle kaydedin.
