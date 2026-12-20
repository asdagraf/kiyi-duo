# Önerilen geliştirme sırası

Bu sıra teknik öneridir. Ürün sahibi öncelikleri belirler. [Kararlar](DECISIONS.md) ve [tarihsel tasarım](GAME_DESIGN.md) kapsamı açıklar.

## 1. Zaman ve taktik emirler

Hedef, mevcut küçük sahnede aynı emirleri farklı görüntü hızlarında tutarlı biçimde yürütmek.

1. Sabit tohum ve aynı adımlarda verilen emirlerle hareket, tedavi, binme, dost ateşi, olay teslimi ve son iki zombinin takılmasını tekrarlayan testleri kalıcılaştır.
2. Main gerçek zamanı biriktirsin. Battle sabit adımla ilerlesin. Başlangıç için 60 adım/sn bir deneydir. Hız için adım sayısını değiştir. Bir karede birkaç adım çalıştığında hiçbir ses veya efekt kaybolmasın.
3. Girdiyi dünya hedefi taşıyan sıralı emirlere çevir. Space duraklatsın, Q bombada kalsın. Duraklatmada emir hedefi görünür olsun. Simülasyon devam edince emri bir kez uygulasın. Panel merkezdeki birlikleri örtmesin. P/Esc eşlemesi ve emir değiştirme davranışı tasarım incelemesine açık.
4. 1×, 2×, 4×, 8× hızları dene. İşlem yetişmediğinde biriken süreyi ve girdi gecikmesini ölç.

**Kabul testi** Aynı makinede aynı tohum, adım sayısı ve emirlerle 30/60/120 görüntü karesinde konum, can, stok, ölümler ve olay sayıları eşleşmeli. Duraklatmada dünya saati, hasar, tedavi ve bomba sayacı sabit kalmalı. Kamera gezebilmeli. R bekleyen emirleri silmeli. macOS ve Windows sonuçları ayrı kaydedilmeli.

## 2. Sahada karar verme

Tek asker ve manga seçimi, ateşi kesme, görünür hedefler ve gürültüyü araştırma davranışı. Tarayıcı prototipindeki ateş izni ve ses kurallarını referans al. Aynı noktadan sessiz ve ateş ederek geçmenin farklı tehdit doğurduğunu göster. Sürücü tek kalınca tehdit davranışını ürün sahibiyle netleştir.

## 3. Kalıcı bir ikmal seferi

Küçük bir bölgede sonlu nüfus, iki farklı yoğunluk, sınırlı cephane, ilaç taşıma ve geri dönüş dene. Dalga yöneticisini test senaryosu olarak ayırmayı değerlendir. Ana senaryoda saat ilerleyince kendiliğinden stok oluşmamalı. Temizlenen alan kaydet/yükle sonrasında korunmalı. Yeni tehdit göç veya dönüşüm kaydıyla açıklanabilmeli.

## 4. Bölge ve topluluk ölçeği

Yakın ve uzak sürüler arasında nüfus kaybetmeden geçişi ölç. Görünür bölgeleri çiz. Sonra konvoy ve yerleşim stokları, iş gücü, komutan geçmişi, bağımsız komşu kararları ve diplomasiye geç. Ağ modelini seçmeden önce emir ve kayıt sınırlarını sınamış ol.
