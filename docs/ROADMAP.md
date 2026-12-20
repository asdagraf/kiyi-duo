# Önerilen geliştirme sırası

Bu sıra teknik öneridir. Ürün sahibi öncelikleri belirler. [Kararlar](DECISIONS.md) ve [tarihsel tasarım](GAME_DESIGN.md) kapsamı açıklar.

## 1. v0.10 · Simülasyon ve zaman temeli tamamlandı

- 60 Hz sabit adım, 1×–8× hız, konum enterpolasyonu ve iki duraklatma durumu çalışıyor.
- Tohum ve adım sırasıyla verilen emirler 12 görüntü hızı ve zaman çarpanı birleşiminde karşılaştırıldı.
- Zombi kilitlenmesi, son sürücünün hedeflenmesi ve bomba olayı için kalıcı test var. Otomatik senaryolar ve grafik ölçümü [README’de](../README.md).
- Windows doğrulaması ve motorun zorunlu grafik çıkışındaki ses uyarısı açık. [Sonuçlar](../HANDOFF.md).

## 2. v0.11 · Redwood County ve sonraki ölçek hedefi

1024×1024 açık dünya, tohumlu üretim, 33 yapı tipi ve grafik ölçüm sahnesi eklendi. Açık hedefler 5.000–10.000 zombilik kalıcı nüfus ve yük altında performans optimizasyonu. v0.11 ölçümleri bu nüfusu içermiyor. Bireysel asker kontrolü sonraya ertelendi.

## 3. Sahada karar verme

Tek asker ve manga seçimi, ateşi kesme, görünür hedefler ve gürültüyü araştırma davranışı. Tarayıcı prototipindeki ateş izni ve ses kurallarını referans al. Aynı noktadan sessiz ve ateş ederek geçmenin farklı tehdit doğurduğunu göster. Tek sürücünün temas hasarını araç dengesiyle birlikte değerlendir.

## 4. Kalıcı bir ikmal seferi

Küçük bir bölgede sonlu nüfus, iki farklı yoğunluk, sınırlı cephane, ilaç taşıma ve geri dönüş dene. Dalga yöneticisini test senaryosu olarak ayırmayı değerlendir. Ana senaryoda saat ilerleyince kendiliğinden stok oluşmamalı. Temizlenen alan kaydet/yükle sonrasında korunmalı. Yeni tehdit göç veya dönüşüm kaydıyla açıklanabilmeli.

## 5. Bölge ve topluluk ölçeği

Yakın ve uzak sürüler arasında nüfus kaybetmeden geçişi ölç. Görünür bölgeleri çiz. Sonra konvoy ve yerleşim stokları, iş gücü, komutan geçmişi, bağımsız komşu kararları ve diplomasiye geç. Ağ modelini seçmeden önce emir ve kayıt sınırlarını sınamış ol.
