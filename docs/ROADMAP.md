# Önerilen geliştirme sırası

Bu sıra teknik öneridir. Ürün sahibi öncelikleri belirler. [Kararlar](DECISIONS.md) ve [tarihsel tasarım](GAME_DESIGN.md) kapsamı açıklar.

## 1. v0.10 · Simülasyon ve zaman temeli tamamlandı

- 60 Hz sabit adım, 1×–8× hız, konum enterpolasyonu ve iki duraklatma durumu çalışıyor.
- Tohum ve adım sırasıyla verilen emirler 12 görüntü hızı ve zaman çarpanı birleşiminde karşılaştırıldı.
- Zombi kilitlenmesi, son sürücünün hedeflenmesi ve bomba olayı için kalıcı test var. Otomatik senaryolar ve grafik ölçümü [README’de](../README.md).
- Windows doğrulaması ve motorun zorunlu grafik çıkışındaki ses uyarısı açık. [Sonuçlar](../HANDOFF.md).

## 2. v0.11 · Redwood County

Tohumlu açık dünya, 33 bina tipi ve grafik ölçüm sahnesi hazır. [Sürüm geçmişi](../CHANGELOG.md) ve [ölçümler](../HANDOFF.md).

## v0.11.1 · World Polish

Yedi yol sınıfı, kavşak işaretleri, kapı bağlantıları, 37 yapı tipi, yenilenen bitki örtüsü ve tahliye sahneleri uygulandı. Windows kontrolü ve büyük nüfus öncesi yük ölçümü açık. [Devir](../HANDOFF.md)

## Planlanan sürümler

| Planlanan sürüm | Hedef |
|---|---|
| v0.12 · Persistent Zombie Population | Coğrafyaya göre dağılan 5.000–10.000 kalıcı zombi, mekânsal bölümleme (spatial partitioning), uzaklığa göre simülasyon ve performans optimizasyonu. |
| v0.13 · Zombie Intelligence | Görüş, ses, algılama ve sürü davranışları. |
| v0.14 · RTS Selection & Command System | Bireysel asker ve manga seçimi, kontrolü ve emirler. |
| v0.15 · Loot & Resupply (öneri) | Tohumlu kalıcı ikmal noktaları, toplama ve sınırlı cephane / bomba ekonomisi. |
| v0.16 · Day-Night Cycle (öneri) | Deterministik oyun saati, karanlık, fener / far ve gece zombi algısı. |
| v0.17 · Save & Load (öneri) | Tohum + delta hızlı kayıt / yükleme, birebir deterministik devam. |
| v0.18 · Swarm & Vehicle Survival (öneri) | Görerek tetiklenen sürüler, araç yakıtı ve gövdesi, yakıt bidonu ve tamir kiti. |
| v0.19 · Special Zombies (öneri) | Bölge tehlikesine göre Koşucu, Ağır ve Çığlıkçı. |
| v0.20 · Fortifications (öneri) | Portatif barikat, kara mayını ve tahkimat ikmali. |
| v0.21 · Field Medicine & Inventory (öneri) | Kişisel envanter, ilk yardım kiti ve ambulans tedavisi. |

## Uzun vadeli tasarım denemeleri

### 3. Sahada karar verme

Tek asker ve manga seçimi, ateşi kesme, görünür hedefler ve gürültüyü araştırma davranışı. Tarayıcı prototipindeki ateş izni ve ses kurallarını referans al. Aynı noktadan sessiz ve ateş ederek geçmenin farklı tehdit doğurduğunu göster. Tek sürücünün temas hasarını araç dengesiyle birlikte değerlendir.

### 4. Kalıcı bir ikmal seferi

Küçük bir bölgede sonlu nüfus, iki farklı yoğunluk, sınırlı cephane, ilaç taşıma ve geri dönüş dene. Ana senaryoda saat ilerleyince kendiliğinden stok oluşmamalı. Temizlenen alan kaydet/yükle sonrasında korunmalı. Yeni tehdit göç veya dönüşüm kaydıyla açıklanabilmeli.

### 5. Bölge ve topluluk ölçeği

Yakın ve uzak sürüler arasında nüfus kaybetmeden geçişi ölç. Görünür bölgeleri çiz. Sonra konvoy ve yerleşim stokları, iş gücü, komutan geçmişi, bağımsız komşu kararları ve diplomasiye geç. Ağ modelini seçmeden önce emir ve kayıt sınırlarını sınamış ol.
