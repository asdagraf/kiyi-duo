# v0.9 teknik incelemesi

İncelenen taban `be81672`. [README](../README.md) dosya haritasını ve oynama talimatlarını içerir. Bu inceleme 15 C# dosyasını (2.692 satır), tek sahneyi, proje ayarlarını ve derleme tanımını kapsar.

## Çalışan akış

- [project.godot](../godot/project.godot) 1280×720, Forward+, AshesOfOrder assembly ve [Main.tscn](../godot/scenes/Main.tscn) seçiyor. Açıklamadaki v0.3 etiketi eski. [csproj](../godot/AshesOfOrder.csproj) Godot.NET.Sdk/4.8.0 ve net10.0 kullanıyor. Ek oyun paketi bağımlılığı görülmedi.
- Sahne kökü Main bir Node2D. CameraController hareket ve fare merkezli yakınlaştırmayı yönetir. CanvasLayer altında bilgi, dalga, minimap, duraklatma ve yenilgi arayüzü var. SynthAudio çalışma anında AudioStreamPlayer kurar.
- [Main.cs](../godot/scripts/Main.cs#L98) fiziksel tuşlardan ve fareden doğrudan Battle metotlarına gider. IsoMath, kamera dönüşümünden sonraki kanvas noktasını dünyaya çevirir. R sahneyi ve zaman tabanlı rastgele tohumu yeniler. P/Esc yalnızca Main içindeki simülasyonu durdurur. Kamera ve HUD çalışır.
- [Battle.Update](../godot/scripts/Battle.cs#L385) olayları temizler, aracı ve binmeyi, askerleri, zombi takibini, ayrışmayı, ateşi, bombaları, ölümleri, tedaviyi, dalgayı ve ikmali sırayla işler. Main sonra Effects ve SynthAudio tüketicilerini çağırır. HUD ve minimap doğrudan durum okur.
- [WorldMap](../godot/scripts/WorldMap.cs) 24×24 karoda sekiz engel tanımı, AStarGrid2D ve sekiz dünya birimi aralıklı görüş örneklemesi içerir. Units yol noktalarını izler. SoldierRole silah değerlerini taşır. HealStation sürücüyü aynı asker nesnesiyle saklar. Waves dalga ve tür değerlerini, SupplyCrate ve Grenade nesne durumlarını taşır.
- Main zemini, blokları ve birimleri geometrik şekillerle çizer. Derinlik dünya x+y değerine bağlıdır. Silah yönü, ışık, parıltı, mermi izi, bomba yayı, şok halkası ve zemin izleri var. Yürüme için ayrı animasyon kareleri yok. Minimap dünyadaki tüm düşmanları gösterir, fareyi yok sayar.

## Korunacak temel

Dört kişilik bir manga için basit veri sınıfları, engel çevresinde rota, rol profilleri, sürücü kimliği, stoktan tedavi ve olay tüketicileri iyi ayrılmış. A* ile yakında doğrudan takibi birleştirmek ve iz sayısını sınırlamak mevcut ölçek için makul. Battle kurucusunun tohum kabul etmesi tekrar testi sağlıyor. Simülasyon düğüm gerektirmese de Godot tipleri ve yerel A* nedeniyle bugün en kolay test yolu penceresiz Godot.

## Öncelikli bulgular

| Bulgu | Etki ve öneri |
|---|---|
| [Main._Process](../godot/scripts/Main.cs#L151) değişken delta ile Battle çağırıyor. | Farklı kare sürelerinde çatışma sonucu ayrışıyor. Sabit simülasyon adımı, adım sıralı emirler ve tohumlu tekrar testi ilk iş olmalı. Aynı tohum tek başına yeterli değil. |
| [RepathZombie](../godot/scripts/Battle.cs#L487) başlangıç hücresinin merkezini de ekliyor. Ayrışma her adımda birimleri itiyor. | İki zombi karşı yönlü yol noktalarında takıldı. Yeniden rota ve itme etkileşimi olası neden. İlerleme mesafesini kaydedip ayrı ayrı sınamak gerekir. |
| [ThrowGrenade](../godot/scripts/Battle.cs#L697) girdi sırasında olay ekliyor. Update başı listeyi siliyor. | Atış sesi tetikleyicisi kayboluyor. Patlama ayrı olay. Emirleri temizlemeden sonra işle ve her adımın olaylarını bir kez tüket. |
| [SquadDown](../godot/scripts/Battle.cs#L91) sürücüyü sayıyor, hedef seçimi yalnızca dışarıdaki askerleri tarıyor. | Tek sürücü kaldığında tehdit durmuş gibi görünebiliyor. Araçla hareket ya da iniş hâlâ mümkün. HUD bekleme süresi sıfırken dışarıda atıcı olmasa bile bombayı hazır gösteriyor. |
| [Battle](../godot/scripts/Battle.cs) 859, [Main](../godot/scripts/Main.cs) 736 satır. | Girdi, dalga, görsel sayaçlar ve çatışma arasında bağımlılık var. Önce zaman ve emir sınırını ayır. Sonra ihtiyaç oldukça çizim ve senaryo kurallarını çıkar. |
| Kalıcı kimlik, kayıt, oyuncu dışı ekonomi ve ağ protokolü yok. | Nesne referansları ve ortak rastgele sayı akışı uzun vadeli kaydı zorlaştırır. Önce yerel emir tekrarı ve durum karşılaştırması hedefle. |

## Ölçek büyüdüğünde

| Sıcak nokta | Bugünkü maliyet ve ölçülecek değişiklik |
|---|---|
| [Separate](../godot/scripts/Battle.cs#L499) | Her adım Z(Z−1)/2 zombi çifti. 40 için 780, 1.000 için 499.500 karşılaştırma. İkinci sayı teorik. Yakın hücrelerle sınırlayıp çift sayısını ölç. |
| Takip ve ateş | Zombi başına tüm askerler, hazır silahlar için tüm zombiler taranır. Saçma başına ek tarama ve görüş örneklemesi var. Yakınlık dizini ve rota bütçesini ölç. |
| Rota ve dizilim | Yeniden rota genelde 0,5–0,9 sn aralığında, hedef değişimi veya boş yol erken çağırabilir. Engelli hedef tüm haritayı tarar. Slot ataması dört kişide en çok 24 permütasyon dener. Büyük mangada aynı aramayı genişletme. |
| [Çizim](../godot/scripts/Main.cs#L228) | Duraklatmada bile 576 zemin karosu, engeller, sıralama, minimap ve HUD her kare yenilenir. Geçici diziler oluşur. Önce görünür alanı ve sabit zemini ayırıp kare süresi ve bellek tahsisini karşılaştır. |

Mevcut 40 aktif zombi sınırını büyütmek açık dünya kapasitesini göstermez. Uzak nüfusun toplamını, konumunu ve yönünü koruyan bölgesel bir deneme ancak yerel ölçümlerden sonra anlamlı. [Test sonuçları](../HANDOFF.md) bu sürümün sınırlarını kaydeder.
