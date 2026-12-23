# Sürüm geçmişi

## v0.13 · Zombie Intelligence (`feat/v0.13-zombie-ai`, yayımlanmadı)

- Açık dünya zombileri Gezinme, Araştırma ve Takip durumlarıyla davranıyor. Arena dalga zombileri değişmedi.
- Tür bazlı görüş menzili, 140° koni, 1,75 karo yakın algı ve binaları hesaba katan ızgara DDA görüş hattı.
- Silah (role göre), el bombası ve hareket eden ambulans motoru deterministik ses üretiyor; aktif ve seyrek zombiler kaynağı araştırıyor.
- Geliştirici panelinde durum ve ses sayıları. Görüş, bina engeli, ses, vazgeçme ve determinizm testleri.

## v0.12 · Persistent Zombie Population (PR #6 ile birleşti)

- Redwood County’de tohumdan, bölge yoğunluğuna göre 5.000–10.000 kalıcı zombi üretiliyor. Su ve engeller dışlanıyor, başlangıç çevresi boş kalıyor. Ölen zombi kalıcı olarak siliniyor.
- 16×16 karoluk mekânsal ızgara ve üç uzaklık katmanı: tam simülasyon (en çok 160), seyrek gezinme, uyku. Yalnızca görünüm alanındaki simüle edilen zombiler çiziliyor.
- HUD ve geliştirici paneli kalan, aktif, seyrek, uyuyan ve öldürülen zombi sayısını ve adım süresini gösteriyor. Arena dalgaları değişmedi.

## Bireysel asker kontrolleri (PR #5 ile birleşti)

- Askerlerin kararlı kimliği var. Sol tık ve kutu seçimi askerleri ve sürücülü ambulansı seçer, seçim halkasıyla gösterilir.
- Sağ tık yalnızca seçili birimleri yönlendirir. Emirler kimlik listesiyle CommandQueue üzerinden gider. Sol tık artık hareket emri vermez.
- Z + sol sürükleme kamerayı kaydırır. Geliştirici Z konum gezmesi yalnız kısa, sürüklemesiz basışta çalışır.

## v0.11.1 · World Polish & Visual Overhaul · 21 Aralık 2026

- Yedi yol sınıfı için kesintisiz eksenler, kavşak boşlukları, şeritler, geçitler ve bordürler eklendi.
- Kapılar yola bağlandı. Konutlar, bahçeler ve kurum cepheleri çeşitlendi. Üniversite, laboratuvar, alışveriş merkezi ve müstakil garaj eklendi.
- Ağaçlar, tarla sınırları ve kıyılar yenilendi. Tahliye kuyruğu, hastane barikatları ve terk edilmiş kamp gibi sahneler eklendi.
- Ambulans dönüşlerinde çizim hatası giderildi. Dünya testleri genişletildi. Ölçüm sahnesi 19 görüntü kaydedebiliyor.

## v0.11 · Redwood County · 20 Aralık 2026

- Varsayılan sahne tohumla üretilen 1024×1024 açık dünyaya taşındı. 24×24 dalga arenası ayrı sahnede korundu.
- 33 yapı tipi, bölgelere özgü çevre çizimleri, köprüler ve uzun mesafeli yol bulma eklendi.
- Geliştirici atlası, bölge inceleme araçları, dünya testleri ve grafik ölçümleri eklendi.

[Bilinen sorunlar ve ölçümler](HANDOFF.md) · [Planlanan sürümler](docs/ROADMAP.md)

## v0.10 · Simulation & Time Foundation

60 Hz sabit simülasyon, taktiksel duraklatma, sıralı emirler ve dört hız seçeneği eklendi.
