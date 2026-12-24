# Sürüm geçmişi

## v0.21 · Field Medicine & Inventory (`feat/v0.21-field-medicine-and-inventory`, yayımlanmadı)

- Açık dünyada bomba, barikat, mayın ve ilk yardım kiti her askerin kendi çantasında: ortak 10 birim, tür sınırı yok (kit 1, bomba 1, barikat 2, mayın 2 birim). Mermi ayrı cepte. Yalnızca seçili askerden harcanır, yalnızca toplayana girer; sığmayan kısım kutuda kalır.
- Envanter paneli (I): her askerin silahı, mermisi ve eşyası. → düğmesi 3 karo içindeki veya aynı araçtaki askere eşya ya da uyumlu mermi (bir şarjör) aktarır; menzil dışında ve dolu alıcıda pasiftir.
- Kartlar arası sürükle-bırak: ikonlu önizleme, geçerli hedefte yeşil, geçersizde kırmızı kart.
- Panelde eşya, mermi ve silah ikonları; eşya listesi sabit yükseklikte kayar, tekerlek panel üstünde haritayı yakınlaştırmaz.
- Mermi kişisel: kutu yalnızca toplayanı doldurur, kalanı kutuda kalır.
- Ölen askerin ekipmanı yere düşer, yakına gelenler toplar.
- İlk yardım kiti (K): 2 sn’de 50 can, 5 sn bekleme; kendini veya 1,5 karodaki en yaralı arkadaşı. Tam canda harcanmaz.
- Ambulans içinde her yaralı 15 can/sn (yanında yeterli kişi varsa en yaralı 25), stok bitince 2. Yanında 8 can/sn (önceden 25). Bozuk ambulans tedavi etmez.
- 120 ilk yardım kutusu (seed 42); eski 719 noktanın kimliği ve yeri aynı.
- Kayıt `schemaVersion` 5. Sürüm 1–4’ün ortak stoğu yaşayan askerlere dağıtılır, kapasiteyi aşan kısım yere çanta olarak iner.
- Testler: toplama, ortak kapasite, tek türden çoklu taşıma, dolu çanta, yarım kutu, harcama, aktarım (menzil, dolu alıcı, araç, uyumlu mermi, bekleyen emirle kayıt), panel, düşen ekipman, kit, ambulans hızları, 900 adım kayıt devamı, v0.20 koduyla yazılmış gerçek kayıt, arena, gerçek tuş olayları.

## v0.20 · Fortifications (`feat/v0.20-fortifications`, yayımlanmadı)

- Açık dünyada portatif barikat (B, 400 can) ve kara mayını (T, 320 hasar, 2,2 karo, 1 sn kurulma). Karo önizlemesi, 3 karo erişim, başlangıçta 3’er, en çok 8’er.
- Barikat askeri, zombiyi ve aracı durdurur, ateş ve görüş hattını kesmez. Asker çevresinden dolaşır, yol kapalıysa önünde bekler; asker bulunan karoya barikat kurulmaz. Zombi dolaşır veya kapalı geçitte kırar; Ağır 2 kat hasar verir.
- Mayını yalnızca zombi tetikler; seyrek katmandaki zombi de basar ve kalıcı ölür. Ağır 1,6 kat hasar alır.
- Tahkimat ve mayın ikmali (seed 42: 39 / 20); eski 660 noktanın kimliği ve yeri aynı.
- Kayıt `schemaVersion` 4. Sürüm 1–3 başlangıç stoğuyla yüklenir.
- Testler: yerleştirme, asker ve zombinin dolaşması, kırma süresi, barikat üstünden ateş, araç, mayın, 160 zombili kalabalık, ikmal, 2400 adım kayıt devamı, v0.19 koduyla yazılmış gerçek kayıt, arena, gerçek tuş ve fare olayları.

## Jeep arkasında bina saydamlığı (`fix/jeep-building-transparency`)

- Jeep’i örten bina ve ağaçlar da ambulans ve yaya askerdeki gibi saydamlaşır. Önceden yalnızca ambulans ve dışarıdaki askerler denetleniyordu.
- Test: 59 binanın çevresinde asker, ambulans ve Jeep aynı konumda aynı sonucu verir.

## v0.19 · Special Zombies (`feat/v0.19-special-zombies`, yayımlanmadı)

- Açık dünyada Koşucu (30 can, 132 hız), Ağır (420 can, piyade zırhı, araca 1,5 kat hasar) ve yeni Çığlıkçı (45 can). Arena değerleri ayrı ve aynı kaldı.
- Çığlık: hedefi doğrudan gören Çığlıkçı 12 karo çevresini çeker, 10 sn soğuma; olay, ses, mor halka.
- Tür payları karo tehlikesine göre: sakin başlangıç ve banliyö, yüksek şehir merkezi / sanayi / sağlık / polis-askerî. Zombi sayısı ve konumları v0.18 ile aynı.
- Türe özgü gövde ayrıntısı ve baş üstü işaretler; mini haritada mor Çığlıkçı. Keskin nişancı önceliği: Çığlıkçı, Ağır, sonra en yüksek can.
- Kayıt `schemaVersion` 3. Sürüm 1 ve 2 kayıtları eski türlerle sürer (`legacyKinds`).
- Testler: dağılım, hız, zırh, araç hasarı, nişancı önceliği, çığlık yarıçapı ve soğuması, kayıt sonrası 900 adım devam, v0.18 koduyla yazılmış gerçek kayıt, arena değerleri.

## v0.18 · Swarm & Vehicle Survival (`feat/v0.18-swarm-and-vehicle-survival`, yayımlanmadı)

- Sürü tetiklemesi: hedefi doğrudan görüp takibe geçen zombi 5 karo çevresini uyandırır; 6 sn bekleme, zincirleme yayılma yok.
- Açık dünyada zombiler, görünürde asker yoksa mürettebatlı aracı hedefler; hasarı sürücü yerine gövde alır. Bozuk araçta sürücü korunmaz.
- Araç yakıtı (yalnızca yolla azalır) ve gövde canı (ısırık ve çarpma); yakıtsız veya bozuk araç hareket etmez, mürettebat inebilir.
- Yakıt bidonu ve tamir kiti ikmali (seed 42: 119 / 97). v0.15’in 444 noktası ve kimlikleri aynı kaldı.
- Araç üstü çubuklar, duman ve arıza işareti, HUD araç satırı, bildirimler, mini harita renkleri.
- Kayıt `schemaVersion` 2: araç canı ve yakıtı, sürü beklemesi. Sürüm 1 kayıtları araçlar dolu olarak yüklenir.
- Testler: sürü halkası, bekleme, sesin ve boş aracın sürü çekmemesi, kalabalık nüfus; yakıt tüketimi ve bitişi, çarpma, ısırık, bozulma, inme; ikmal yerleşimi ve kullanımı; arena; kayıt eşitliği, 600 adım devam, v0.17 kaydı.

## Araçlar katı engel (`fix/vehicle-collision`, yayımlanmadı)

- Açık dünyada Jeep ve ambulans birbirinin içinden geçmez (en az 45 birim) ve önünü kapatan aracın çevresinden dolaşıp hedefe varır. Hedef diğer aracın içindeyse ya da geçit kapalıysa durur. Karşılaşan iki araçtan ambulans yol verir.
- Araç gövdesi ateş hattını, saçmaları ve zombi görüşünü bina gibi keser. El bombası üstten geçer.
- Başlangıçta ve geliştirici ışınlamasında araçlar ayrı yerleşir; uygun yer yoksa ışınlama yapılmaz.
- Testler: iki yönde beş açıdan temas ve dolaşma, karşılaşma, sonradan kapanan yol, kapalı geçit, dolaşırken kayıt / yükleme, birebir tekrar, ışınlama; üç silahla araç arkasına ateş, açı değiştirme, saçma, görüş, inen asker, bomba, arena.

## v0.17 · Save & Load (`feat/v0.17-save-load`, yayımlanmadı)

- Açık dünyada F5 hızlı kayıt ve F9 hızlı yükleme; `user://saves/quicksave.json`, geçici dosya + taşıma ile atomik, `schemaVersion` 1.
- Tohum + delta biçimi: askerler, araçlar, stoklar, ölü ve uyanmış zombiler, toplanan ikmal, bekleyen emirler, rastgele akış konumu.
- `SimRandom`: `System.Random` ile aynı değerler, çekilen örnek sayısıyla geri yüklenebilir akış (Battle ve nüfus).
- `Battle.CreateOpenWorld` ortak açık dünya kurulumu (Main ve testler).
- 4. kontrol grubu F6’ya taşındı (arenada F5 de çalışır).
- Testler: kayıt başlığı, ölü listesi, ikmal deltası, atomik yazma, gidiş-dönüş eşitliği, asker / araç / stok alanları, ölü zombi ve ikmalin geri gelmemesi, 1200 adım birebir devam, sürüm ve hatalı yükleme reddi, arena kaydetmez, gerçek tuşlarla F9 / F5 / F9.

## v0.16 · Day-Night Cycle (`feat/v0.16-day-night-cycle`, yayımlanmadı)

- Açık dünyada adımdan türeyen deterministik oyun saati: 07:00 başlangıç, 1× hızda 12 dakikalık gün, Şafak / Gündüz / Alacakaranlık / Gece evreleri, panelde gün ve saat.
- Yumuşak geçişli lacivert karanlık katmanı; asker feneri ve sürücülü araç farı konileri.
- `L` ile seçili askerlerin feneri ve araç farı (`BattleOrder.Lights`).
- Zombi görüşü karanlıkta %60, ışığı açık hedefte %115.
- Arena sabit gündüz.
- Testler: saat tekrarı ve hızı, evreler, gün dönümü, alacakaranlık geçişi, gece ve ışıklı menzil, gece sızma / fenerle fark edilme, L emri, sürücüsüz farın sönmesi, arenanın etkilenmemesi.

## v0.15 · Loot & Resupply (`feat/v0.15-loot-and-resupply`, yayımlanmadı)

- `LootCaches`: Redwood County’de tohumdan, bina türü ve bölge ağırlığıyla kalıcı mermi, sağlık ve el bombası noktaları (seed 42: 444; 229 / 183 / 32). Su, bina, lot, başlangıç çevresi ve ulaşılamayan karolar dışlanır.
- Dışarıdaki asker 1,75 karoda otomatik toplar, araçtakiler toplayamaz. Mermi yakındaki askerleri kapasiteye doldurur, sağlık ambulans stoğuna +100, bomba +2 (açık dünya stoğu 2, en çok 6). Alınan nokta kalıcı silinir.
- Açık dünyada el bombası stoğu (`GrenadeStock`); arena sınırsız.
- Harita ve mini haritada renkli türler, bina arkası için halka ipucu, toplama yazısı ve HUD sayıları.
- Testler: tohum tekrarı, yerleşim kuralları, bina türü ağırlığı, mermi / sağlık / bomba toplama, paylaşım, dolu stokta kutunun kalması, kalıcılık, araç içinden toplanamama, bomba stoğu.

## v0.14 · Tactical Squad Controls (`feat/v0.14-tactical-squad-controls`, yayımlanmadı)

- Ateş kuralı: F ile Serbest Ateş / Ateşi Tut (`OrderKind.SetStance`). Ateşi Tut sessizdir ve mermi harcamaz; asker üstünde amber işaret.
- Açık dünyada sınırlı mermi: piyade 90, pompalı 32, keskin nişancı 24. Atış başına 1, 0’da ateş ve ses yok, kırmızı boş şarjör uyarısı. HUD ve asker yanında kalan mermi. Arena sınırsız.
- S ile Dur (`OrderKind.Stop`, asker ve araç), A + tık ile Saldırarak ilerle (`OrderKind.AttackMove`): ateş edebileceği hedef varken durur, temizlenince devam eder.
- Askere çift tık tüm mangayı seçer; Alt + 1–4 kontrol grubu atar, F2–F5 çağırır. Seçim varken A/S kamerayı kaydırmaz.
- Testler: Ateşi Tut sessizliği, mermi azalması ve 0’da durma, arena mermisinin sınırsız kalması, Dur, Saldırarak ilerle, taktik emir tekrarı, çift tık ve gruplar; WorldTests’te gerçek tuş/fare olaylarıyla aynı akış.

## Jeep ve ambulans mekanikleri (`feat/jeep-and-ambulance-mechanics`, yayımlanmadı)

- Ortak `Vehicle` tabanı: 4 koltuk, mürettebat listesi (ilki sürücü), A* rotasında yumuşak dönüş. Ambulans bu tabana taşındı.
- Açık dünyada ambulansın yanında 4 kişilik Jeep (hız 168, yürümenin %140’ı). Ambulans 155 (%129) olarak kaldı.
- Açık dünyada E seçili askerleri en yakın boş koltuğa bindirir veya seçili aracı boşaltır. Mürettebatlı araçlar tık ve kutuyla seçilip sağ tıkla sürülür. Hareket eden her araç motor sesi çıkarır.
- Ambulans içerideki en yaralı askeri iyileştirir: dururken ≥2, seyirde ≥3 kişi. Yeşil artı geri bildirimi, ambulans üstünde koltuk göstergesi.
- Harita kaydırma Ctrl + sol sürüklemeye taşındı (Z + sol sürükleme kaldırıldı). Geliştirici Z konum gezmesi X gibi basıldığı anda çalışır.
- Jeep’teki askerler dört koltukta dışarıdan görünür. Araçlar seçim değişince son emrini korur; açık kalan sağ sürükleme sol tıkta, sağ tuşsuz fare hareketinde ve odak kaybında kapanır.
- Jeep kapasitesi, hız sırası, ambulans kapasitesi, tedavi koşulları, Jeep seçimi ve sürüş tekrarı ile Jeep motor sesi testleri.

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
