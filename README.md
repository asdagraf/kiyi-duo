# Ashes of Order

**İzometrik taktik zombi hayatta kalma oyunu** · Godot 4.8 (.NET / C#) · Sürüm **v0.21 · Field Medicine & Inventory**

## Proje Özeti

Ashes of Order, merkezi otoritenin çöktüğü bir bölgede küçük bir mangayı yönettiğin izometrik bir hayatta kalma ve gerçek zamanlı strateji oyunu.

**Redwood County** 1024×1024 karoluk bir keşif haritası. Dört asker ve bir ambulansla Westbrook çiftliğinde başlarsın. E ile bir asker sürücü olur, sağ tıkla ambulansı sürersin. Diğer üç asker yürüyerek hareket eder. Haritada tohumdan üretilen 5.000–10.000 kalıcı zombi yaşar. Ölen zombi geri gelmez, dalga yoktur. Dalga çatışması için 24×24 arenayı aç.

- Ok tuşları, WASD (seçim yokken) veya orta tuşla kamerayı gezdir, Shift ile hızlan, tekerlekle yakınlaş. C mangaya döner, V ambulans takibini açar veya kapatır.
- Tab veya F1 geliştirici panelini açar. X ve Z basıldığı anda konumlar arasında ileri / geri gezdirir. İmleci binanın üstüne getirerek türünü incele. H arayüzü gizler. N yeni bir tohumla oyunu sıfırlar.
- Panel açıkken G dünya haritasını açar. Sol tık kamerayı, oyun akarken sağ tık tüm ekibi taşır ve bekleyen emirleri temizler. G veya Esc haritayı kapatır.

[Tasarım](docs/GAME_DESIGN.md) · [Kararlar](docs/DECISIONS.md) · [Mimari](docs/ARCHITECTURE.md) · [Yol haritası](docs/ROADMAP.md) · [Oturum devri](HANDOFF.md)

> Repo kökündeki `index.html` ve `game/`, v0.1–v0.2 tarayıcı (JavaScript) prototipidir; arşiv amaçlı duruyor, aktif geliştirme `godot/` altındadır. Uzun vadeli oyun tasarımı belgesinin önceki tam hâli git geçmişindedir: `git show dd06504:README.md`

## v0.21 ile kişisel envanter ve saha tıbbı (`feat/v0.21-field-medicine-and-inventory`)

Açık dünyada tüketilebilir ekipman ortak havuzda değil, her askerin üzerindedir. Arena değişmedi.

| Eşya | Tuş | Başlangıç | Çantada yer | Kutudan |
| --- | --- | --- | --- | --- |
| İlk yardım kiti | **K** | 1 | 1 | 1 |
| El bombası | **Q** | iki piyadede 1 | 1 | 2 |
| Barikat | **B** | 1 | 2 | 2 |
| Kara mayını | **T** | 1 | 2 | 2 |
| Mermi | otomatik | tam yük | çantada yer kaplamaz; silah cebi 90 / 32 / 24 (piyade / pompalı / keskin nişancı) | bir askerlik tam yük |

- **Ortak çanta:** Her asker toplam **10 birim** taşır. Tür başına sınır yoktur; yer oldukça istenen eşyadan istenen kadar alınır (ör. 6 bomba veya 5 kit). Yer yetmeyen eşya yerde veya kutuda kalır.

- **Envanter paneli (I):** I veya mini haritanın üstündeki düğme açar; I, Esc veya Kapat kapatır. Her yaşayan askerin kartında silahı, mermisi (`60/90`), çanta doluluğu (`Çanta: 6/10` ve çubuk), her eşyanın ikonu, adı, kapladığı yer ve adedi görünür. Eşya listesi sabit yüksekliktedir: dört satır görünür, daha fazlası fare tekerleğiyle kayar, üst bilgiler yerinde kalır. Karta tıklamak askeri seçer ve veren yapar (mavi çerçeve).
- **Aktarım:** Diğer karttaki **→**, verenden o askere 1 eşya veya bir şarjör mermi (piyade 30, pompalı 10, keskin nişancı 8) geçirir. İki asker dışarıda ve en çok 3 karo aralıklı ya da aynı araçta olmalıdır; değilse düğme pasiftir ve kartta “Yakında değil” yazar. Alıcının çantasında o eşyaya yer yoksa da pasiftir (“Yer yok”). Mermi yalnızca aynı silahı taşıyanlar arasında geçer. Duraklatmada verilen aktarım sarı sayıyla görünür, devam edince işlenir.
- **Sürükle-bırak:** Herhangi bir askerin adedi 0’dan büyük eşya veya mermi satırı başka karta sürüklenebilir; imlecin yanında ikonu ve adı görünür. Kart yeşilse bırakınca → ile aynı miktar geçer. Kırmızıysa bırakılamaz, nedeni kartın altında yazar. Sürüklemek vereni ve seçimi değiştirmez.
- **Mermi:** Kutu yalnızca toplayan askeri kendi sınırına kadar doldurur, kalanı kutuda kalır (önceden 3 karodaki herkesi dolduruyordu).
- **Kullanım:** Eşya yalnızca seçili askerlerden harcanır. Birkaç asker seçiliyse bombayı ve tahkimatı, üzerinde o eşya olan ve hedefe en yakın asker kullanır.
- **Toplama:** Kutuyu 1,75 karo içindeki, yeri olan en yakın asker alır. Yalnızca onun envanterine girer; sığmayan kısım kutuda kalır, yeri olan yoksa kutu harcanmaz.
- **Düşen ekipman:** Ölen askerin eşyası sarı kayışlı çanta olarak yerde kalır (araçta öldüyse aracın yanında). Yaklaşan askerler yerleri kadar alır. Ölen askerin mermisi düşmez.
- **İlk yardım (K):** 2 sn’de 50 can verir, kullanan asker 5 sn bekler. Seçili asker yaralıysa kendini, tam canlıysa 1,5 karo içindeki en yaralı arkadaşını iyileştirir. Yaralı yoksa kit harcanmaz. H, geliştirici panelinde HUD tuşu olduğu için K seçildi.
- **Ambulans:** Bozuk değilse içerideki her yaralı, tek başına ve seyirde de, ortak stoktan 15 can/sn iyileşir. Yanında yeterli kişi varsa (dururken 2, seyirde 3 kişi) en yaralı 25 can/sn alır. Stok bitince içeride 2 can/sn sürer. Yanındaki yeşil çemberde, araç dururken 8 can/sn (önceden 25). Bozuk ambulans tedavi etmez.
- **İkmal:** 120 yeni ilk yardım kutusu (seed 42; hastane, klinik, eczane ve konut kapıları). Eski 719 nokta ve kimlikleri aynı, toplam 839.
- **HUD:** Tek asker seçiliyken çanta doluluğu ve adetler, birden fazlasında toplam ve kişi başı döküm. Tedavide ambulans üstünde yeşil artı, can rengine dönen koltuk noktaları ve HUD’da `TEDAVİ` ile yaralının canı görünür.
- **Kayıt:** Envanter, süren tedavi, yerdeki çantalar ve yarım kutular kaydedilir. v0.17–v0.20 kayıtları açılır: ortak stok yaşayan askerlere sırayla dağıtılır; sığmayan kısım silinmez, askerin yanına çanta olarak düşer. Herkese 1 kit verilir.

## v0.20 ile savunma ve tahkimat (`feat/v0.20-fortifications`)

Yalnızca Redwood County’de geçerlidir; arena değişmedi.

- **Yerleştirme:** Dışarıdaki bir askeri seç, **B** (barikat) veya **T** (mayın, tuzak) ile modu aç, 3 karo içindeki bir karoya sol tıkla. Yeşil karo geçerli, çarpılı kırmızı karo geçersizdir. Mod, seçili askerlerin eşyası bitene kadar açık kalır; sağ tık, Esc veya aynı tuş kapatır. M ses kısayolu olarak kaldı. Üzerinde eşya olan seçili askerlerden karoya en yakını hemen kurar.
- **Barikat (400 can):** Bir karoyu kaplar. Asker, zombi ve araçları durdurur; asker çevresinden dolaşır, yol kapalıysa önünde bekler. Zombi çevresinden dolaşır, geçit kapalıysa veya dolanma yaklaşık 20 karodan uzunsa saldırıp kırar. Normal zombi tek başına 28,6 sn’de, Ağır (barikata 2 kat hasar) 4,4 sn’de yıkar. Alçak siperdir: askerler arkasından ateş eder, zombi görüşünü kesmez. Üzerinde asker, zombi veya araç olan karoya kurulmaz. Araçlar dolaşır, yol yoksa önünde durur.
- **Kara mayını:** 1 sn sonra etkinleşir. Yalnızca zombi (0,6 karo) tetikler, dost asker ve araç tetiklemez. 2,2 karo yarıçapta 320 hasar (kenarda %40), Ağır’a 1,6 kat; zombileri fırlatır ve 48 karodan duyulur. Patlama yarıçapındaki askerler el bombasındaki dost ateşi kadar (18–44) hasar alır, araçlar almaz.
- **Stok ve ikmal:** Stok v0.21’de kişisel envantere taşındı. Askerî, polis ve sanayi ağırlıklı yeni kutular +2 verir (seed 42: 39 tahkimat, 20 mayın). Eski 660 nokta ve kimlikleri aynı.
- **HUD:** Kalan barikat ve mayın sayısı, etkin yerleştirme modu; hasarlı barikatta can çubuğu, mayında kurulurken sarı, etkinken kırmızı ışık.
- **Kayıt:** Barikatlar, mayınlar, stok ve ikmaller F5 ile kaydedilir. v0.17–v0.19 kayıtları açılır ve başlangıç stoğuyla sürer.

## v0.19 ile özel zombiler (`feat/v0.19-special-zombies`)

Yalnızca Redwood County’de geçerlidir; arenanın dalgaları ve değerleri değişmedi.

| Tür | Can | Hız | Hasar/sn | Özellik |
|---|---|---|---|---|
| Normal | 60 | 72 | 14 | – |
| **Koşucu** | 30 | 132 | 10 | Yürüyen askerden (120) hızlı. Turuncu bant ve çift ok |
| **Ağır (Brute)** | 420 | 44 | 45 | Zırhı piyade mermisinin yarısını keser; pompalı, keskin nişancı ve bomba tam vurur. Araca 1,5 kat hasar. Gri plakalar ve kırmızı kalkan |
| **Çığlıkçı (Screamer)** | 45 | 66 | 8 | Hedefi görünce çığlık atar. Mor gövde, kalkık kollar ve mor huni |

- **Çığlık:** Çığlıkçı bir askeri veya mürettebatlı aracı kendisi görünce (10 karo) 12 karo çevresindeki zombileri, uyuyanlar dahil, hedefin üstüne çeker (normal sürü 5 karo). Hedefi gördüğü sürece 10 sn’de bir yineler. Mor halkalar ve çığlık sesi çıkar. Ses duymak bağırtmaz. Keskin nişancı menzilindeki Çığlıkçıyı önce vurur; tek mermi yeter.
- **Bölge tehlikesi:** Başlangıcın 96 karo çevresi, banliyö, köy ve kırsal neredeyse tamamen normal zombidir (seed 42’de banliyöde özel pay %2). Şehir merkezi, sanayi, askerî bölge ile hastane, klinik, laboratuvar, polis ve kışla çevresinde pay %27–36’ya çıkar.
- **Seed 42:** 8.993 zombi; 7.135 normal, 1.035 Koşucu, 619 Ağır, 204 Çığlıkçı.
- **Kayıt:** Türler tohumdan gelir. v0.17 ve v0.18 kayıtları açılır; o dünya eski tür dağılımı ve değerleriyle sürer. Özel zombiler için yeni oyun başlat.

## v0.18 ile sürü ve araç hayatta kalması (`feat/v0.18-swarm-and-vehicle-survival`)

Yalnızca Redwood County’de geçerlidir; arena değişmedi.

- **Sürü:** Askeri veya mürettebatlı aracı kendi gözüyle görüp takibe geçen zombi, 5 karo çevresindeki uyuyan ve gezinen zombileri aynı noktaya çeker. Çekilen zombi hedefi kendisi görmeden sürü başlatamaz; çeken de çekilen de 6 sn boyunca yeni sürü çekemez. Ses duymak tek başına sürü başlatmaz.
- **Yakıt:** Jeep 40 L, ambulans 60 L depoyla başlar; dolu depo yaklaşık 900 karo yol gider. Yakıt yalnızca alınan yolla azalır, dururken azalmaz. Biten araç durur ve sürüş emri almaz.
- **Gövde:** Jeep 300, ambulans 400 can. Zombi saldırıları ve çarpılan her zombi gövdeyi yıpratır. Sağlam gövde içindekileri korur. Can 0 olunca araç bozulur, duman çıkarır ve hareket edemez; içeride kalan sürücü hasar almaya başlar. E ile inilebilir.
- **Zombiler artık aracı hedefler:** Görünürde dışarıda asker yoksa mürettebatlı araca saldırırlar (önceden manga dışarıdayken yalnızca izliyorlardı).
- **Yakıt bidonu ve tamir kiti:** Benzin istasyonu, garaj, sanayi ve yol kenarı ağırlıklı kalıcı ikmal (seed 42: 119 bidon, 97 kit). Dışarıdaki asker alınca 10 karo içindeki en muhtaç araca +20 L yakıt veya +150 can verir. Araçlar doluysa (eksik, kutunun dörtte birinden azsa) ya da uzaktaysa kutu yerinde kalır.
- **Göstergeler:** Araç üstünde can (yeşil) ve yakıt (turkuaz) çubuğu; %25 altında kırmızı yanıp söner, düşük canda duman, hareket edemeyen araçta ünlem. HUD’da her aracın can ve yakıt yüzdesi; bozulma ve yakıt bitişinde bildirim.
- **Kayıt:** Can, yakıt, yeni ikmaller ve sürü beklemesi kaydedilir. v0.17 kayıtları açılır, araçlar dolu gelir.

## Araçlar katı engel (`fix/vehicle-collision`)

- **Dolaşma:** Açık dünyada Jeep ve ambulans birbirinin içinden geçmez. Önü duran bir araçla kapanan araç çevresinden dolaşıp hedefine varır. Yalnızca hedef diğer aracın içindeyse ya da geçit tamamen kapalıysa durur. Yolda karşılaşırlarsa ambulans kısa süre bekler, Jeep dolaşır.
- **Siper:** Araç gövdesi bina gibi ateş ve görüş hattını keser. Askerler araç arkasındaki zombiyi vuramaz, zombiler de araç arkasındaki askeri göremez. Açı değişince veya araç çekilince hat açılır. El bombası araç üstünden geçer.

## v0.17 ile kayıt ve yükleme (`feat/v0.17-save-load`)

- **F5 hızlı kayıt, F9 hızlı yükleme** (yalnızca Redwood County). Kayıt `user://saves/quicksave.json` dosyasına önce geçici dosya yazılıp yerine taşınarak atomik yazılır; zaman panelinde `Kaydedildi`, `Yüklendi` ya da `Kayıt yok` görünür. Yükleme sahneyi kayıttaki tohumla yeniden kurar ve durumu uygular.
- **Kompakt delta:** Harita, nüfus ve ikmal tohumdan yeniden üretilir. Dosyada `schemaVersion`, tohum, adım, gün ve saat, öldürülen sayısı; askerlerin konumu, canı, mermisi, ateş kuralı, feneri, yolu ve araç / koltuğu; araçların konumu, yönü, hızı, farı, rotası ve ambulans stoğu; el bombası stoğu ve beklemesi, uçuştaki bombalar; ölü zombi kimlikleri, en az bir kez uyanmış zombilerin kaydı ve aktif / seyrek gövdeleri; toplanan ikmal kimlikleri; bekleyen emirler ve iki rastgele akışın çekilen örnek sayısı bulunur. Hiç uyanmamış zombiler yazılmaz. Başlangıç kaydı ~3 KB, çatışmadan sonra ~7 KB.
- **Deterministik:** Yüklenen oyun, kesintisiz devam eden koşuyla aynı adımları üretir (testte 1200 adım boyunca kayıt metni birebir aynı).
- **Kısayol değişikliği:** 4. kontrol grubu artık F6 ile çağrılır; arenada F5 de 4. grubu çağırmaya devam eder, F9 bir şey yapmaz.

## v0.16 ile gece-gündüz döngüsü (`feat/v0.16-day-night-cycle`)

- **Oyun saati:** Redwood County 07:00’de başlar. Bir gün 1× hızda 12 gerçek dakika sürer (GAME_DESIGN zaman modeli önerisi); saat yalnızca simülasyon adımından hesaplanır, hız çarpanı ve kare hızından bağımsızdır. Evreler: Şafak 05–07, Gündüz 07–18, Alacakaranlık 18–20, Gece 20–05. Zaman panelinde `Gün 1 · 07:30 · Gündüz`.
- **Karanlık:** Alacakaranlık ve şafakta yumuşak geçişle lacivert yarı saydam katman gelir; tam gecede bile siluetler seçilir.
- **Fener ve far:** Dışarıdaki askerlerin baktığı yöne dar fener konisi (4,5 karo), sürücüsü olan Jeep ve ambulansın önüne geniş far konisi (9 karo). Işıklar varsayılan olarak açıktır ve yalnızca karanlıkta etkilidir.
- **L:** Seçili askerlerin fenerini ve seçili aracın farını aç / kapat (seçimde yanan ışık varsa hepsi kapanır, yoksa açılır).
- **Zombi algısı:** Karanlıkta ışıksız hedefin görülme menzili gündüzün %60’ına iner (normal zombi 11 → 6,6 karo), ışığı açık hedef %115’ten (12,65 karo) görülür. Işık yolu aydınlatır ama birimi ele verir. Yakınlık algısı (1,75 karo) ve sesler değişmez.
- Arena sabit gündüzdür; görseller, dalgalar ve testler değişmedi.

## v0.15 ile yağma ve ikmal (`feat/v0.15-loot-and-resupply`)

- **Kalıcı ikmal noktaları:** Redwood County açılırken tohumdan, bina türü ve bölgeye göre kapı önlerine ikmal yerleşir (seed 42: 444 nokta; 229 mermi, 183 sağlık, 32 el bombası). Mermi polis, kışla ve askerî kapılarda, sağlık hastane, klinik ve eczanede, ikisi de şehir merkezi ve banliyöde yoğunlaşır. Su, bina ve lot alanları, başlangıcın 10 karo çevresi ve başlangıçtan ulaşılamayan karolar dışarıda kalır. Noktalar arası en az 4 karo vardır.
- **Toplama:** Dışarıdaki bir asker 1,75 karoya gelince otomatik alır; araç içindeyken alınamaz, inmek gerekir. Mermi kutusu askeri sınıf kapasitesine (90 / 32 / 24) doldurur (v0.21: yalnızca toplayanı), sağlık ambulans stoğuna +100 ekler, bomba kutusu 2 bomba verir (v0.21: toplayan askerin envanterine). İşe yaramayacak kutu (mermiler veya envanter dolu) yerinde kalır. Alınan kutu kalıcı olarak silinir, zamanla yeni ikmal oluşmaz.
- **Görünüm:** Mermi zeytin yeşili sandık ve pirinç fişek (amber halka), sağlık beyaz çanta ve yeşil artı, bomba koyu sandık ve turuncu bant. Bina arkasında kalan kutunun halkası soluk olarak üstte görünür. Mini haritada aynı renklerde noktalar, HUD’da kalan ikmal ve bomba sayısı. Alınca `+80 Mermi`, `+100 Tedavi`, `+2 Bomba` yazısı yükselir.
- Arena dalgaları, düşen sandıklar ve sınırsız bomba değişmedi.

## v0.14 ile taktik manga kontrolleri (`feat/v0.14-tactical-squad-controls`)

- **Ateş kuralı (F):** Seçili askerler Serbest Ateş (varsayılan) ile Ateşi Tut arasında geçer. Ateşi Tut’taki asker zombiyi görse de ateş etmez, silah sesi çıkmaz ve mermi harcanmaz. Can çubuğunun solunda amber çarpılı çember görünür.
- **Sınırlı mermi (açık dünya):** Piyade 90, pompalı 32, keskin nişancı 24 mermiyle başlar. Her atış 1 mermi (pompalının 5 saçması tek atış). Mermisi biten asker ateş etmez ve ses çıkarmaz; yanında kırmızı boş şarjör ve 0 görünür. Seçili askerlerin kalan mermisi hem HUD’da hem askerin yanında okunur. Açık dünyada ikmal yok. Arenada mermi sınırsız.
- **Dur (S):** Seçili askerler yolunu ve biniş yürüyüşünü, seçili araçlar rotasını bırakır.
- **Saldırarak ilerle (A + sol / sağ tık):** Seçili askerler hedefe yürür; Serbest Ateş’te ve mermisi varken ateş edebileceği bir zombi görünce durup çatışır, hedef kalmayınca yürüyüşe devam eder. Seçili araçlar aynı hedefe sürülür. Esc bekleyen A’yı iptal eder.
- **Hızlı seçim:** Askere çift tık dışarıdaki tüm mangayı seçer. Alt + 1–4 seçimi kontrol grubuna yazar, F2–F4 ve F6 grubu çağırır (arenada F5 de 4. grup). Araca binmiş grup üyesinin yerine aracı seçilir.
- **Tuş çakışması:** Seçim varken A ve S emir tuşudur ve kamerayı kaydırmaz; kamera ok tuşları, orta tık ve Ctrl + sol sürüklemeyle kayar. Seçim yokken WASD eskisi gibi çalışır.

## Jeep ve ambulans mekanikleri (`feat/jeep-and-ambulance-mechanics`)

- **Jeep (yalnız açık dünya):** Başlangıçta ambulansın yanında, güvenli alanda zeytin yeşili, açık kasalı 4 kişilik Jeep durur. Hızı 168 (yürüme 120’nin %140’ı), dönüşü 5,5 rad/sn.
- **Biniş:** Açık dünyada E, seçili askerleri (seçim yoksa bir araca 3 karodan yakın olanları) en yakın boş koltuğa bindirir: 3 karo içindeyse anında, uzaktaysa yürüyerek. Seçili mürettebatlı araç varsa E onu boşaltır. Arenada E eski tek sürücü akışını korur.
- **Sürüş:** İçinde en az 1 asker olan araç sol tık veya kutuyla seçilir, sağ tıkla `CommandQueue` üzerinden deterministik sürülür. Birden fazla araç hedef çevresine yayılır. Hareket eden her mürettebatlı araç motor sesi üretir (10 karo).
- **Ambulans:** 4 kişi alır, hızı 155 (%129). Dururken çemberdeki dışarıdaki yaralıları iyileştirmeye devam eder. Ayrıca içerideki en yaralı tek askeri 25 HP/sn ile ortak stoktan iyileştirir: dururken en az 2, hareket halindeyken en az 3 kişi gerekir (açık dünyada v0.21 kuralları geçerlidir). Tedavi sırasında aracın üstünde yeşil artı nabız atar.
- **Görünür mürettebat:** Jeep açık kasalıdır; binen askerler ön sol (sürücü), ön sağ, arka sol ve arka sağ koltukta aracın yönüne göre rol şeritleriyle çizilir. Araçlar son emirlerini seçim değişse veya temizlense de korur.
- **Göstergeler:** Ambulansın üstünde 4 koltuk noktası, HUD’da `Ambulans n/4` ve `Jeep n/4`, mini haritada Jeep karesi.

## v0.13 ile zombi zekâsı

- **Durum makinesi (yalnız açık dünya):** Gezinme (evinin 4 karo çevresinde sakin yürüyüş ve bekleme), Araştırma (duyulan ya da son görülen konuma %75 hızla gider, varınca 3 sn bakınır, kimseyi bulamazsa gezinmeye döner, 25 sn içinde varamazsa vazgeçer), Takip (gördüğü askere tam hızla gider ve saldırır, hedef 1 sn görülmezse son görülen konumu araştırır). Arena dalga zombileri eski agresif takibi korur.
- **Görüş:** Normal 11, Runner 13, Tank 9 karo; 140° koni, 10 Hz algı. 1,75 karo içindeki birim arkadan da fark edilir. Bina ve engeller ızgara DDA ışınıyla görüşü keser, su kesmez. (Dışarıda asker varken sürücünün korunması v0.18’de araç gövdesiyle değişti.)
- **Ses:** Pompalı 20, piyade 24, keskin nişancı 30, el bombası 48, hareket eden ambulans motoru 10 karo (0,5 sn’de bir). Yarıçaptaki aktif ve seyrek zombiler ızgara sorgusuyla bulunur ve kaynağa doğru araştırmaya geçer; uyuyanlar etkilenmez.
- **Geliştirici paneli:** Takip, araştırma ve gezinme sayıları ile son adımdaki ses sayısı.

## v0.12 ile kalıcı zombi nüfusu

- **Coğrafi dağılım:** Nüfus tohumdan üretilir (seed 42: 8.993 zombi). Şehir merkezi ve hastane bölgesi en yoğun, banliyö ve köy orta, tarla, çayır ve orman seyrek. AVM, hastane, klinik, market ve terminal çevresi ek yoğunluk alır. Su ve bina/engel karoları dışlanır. Başlangıç ve ambulans çevresindeki 40 karo boş bırakılır. Tür karışımı %72 Normal, %20 Runner, %8 Tank (teknik varsayılan).
- **Uzaklık katmanları:** Mangaya ve sürülen ambulansa 20 karodan yakın zombiler tam simülasyonda (en çok 160; 26 karoda çıkar). 48 karoya kadar olanlar seyrek gezinir (karar 5 Hz) veya duydukları sese yürür. Daha uzaktakiler uyur, işlem görmez. Konum ve can katmanlar arasında korunur.
- **Mekânsal ızgara:** Kayıtlar 16×16 karoluk kovalarda tutulur. Uyandırma yalnızca çevredeki kovaları tarar. Yalnızca görünüm alanındaki simüle edilen zombiler çizilir.
- **HUD:** Üst bilgide kalan zombi, aktif zombi ve öldürülen sayısı. Tab/F1 paneli katman sayılarını ve adım süresini gösterir.

## v0.11.1 ile Redwood County

Yedi yol sınıfı kendi yüzey, şerit ve kenar işaretlerini kullanır. Kapılar patika veya araç girişiyle yola bağlanır. Farklı konut cepheleri, üniversite, laboratuvar, alışveriş merkezi ve garajlar haritaya dağıtılır. Yeni ağaç silüetleri ve kıyı dokuları bölge geçişlerini yumuşatır. Hastane barikatları, yarım kalan tahliye ve terk edilmiş kamp çevre üzerinden hikâye anlatır.

## v0.10 ile zaman kontrolü

- Simülasyon saniyede 60 sabit adımla çalışır. 1×, 2×, 4× ve 8× hızları sağ üst panelden veya sırasıyla 1, 2, 3 ve 4 tuşlarından seçilir. Kamera, ses ve arayüz gerçek zamanda çalışır.
- Space veya **Duraklat** ile zamanı dondur. Yürüme, ambulansa binme/inme, sürüş ve bomba emirleri verebilirsin. Dünya hedefleri kamera hareketinden etkilenmez. **Devam** ile seçilen hız korunur.
- Bekleyen emirler ilk adımda verildikleri sırayla denenir. E ile binip ardından sağ tıklarsan sürüş için o anda sürücü gerekir. Uzaktan biniş henüz tamamlanmadıysa sürüşü sonradan ver. Birden fazla hareket emrinde son geçerli hedef kullanılır. Tek bir sürükleme duraklatmada tek hedef bırakır.
- Esc veya P menüyü açar. Menüde taktik emirler ve hız değişiklikleri kapalıdır. Menüden önce taktiksel duraklatma açıksa geri döndüğünde açık kalır. R bekleyen emirleri de sıfırlar.
- Render karesi başına en fazla 32 adım işlenir. Kalan süre 480 tam adıma kadar devreder. Daha büyük gecikmede kırpılan süre adım karşılığıyla HUD ve günlükte belirtilir. Ayrıntılar [saat sözleşmesinde](docs/ARCHITECTURE.md).

## Arena ve ortak çatışma özellikleri

- **Dalga sistemi:** Dalga N'de `4 + 3N` zombi; dalgalar arasında 4 sn nefes arası. Her dalgada zombi canı, hızı ve hasarı artar. Aynı anda haritada en fazla 40 zombi.
- **Zombi tipleri:**
  - *Normal:* dengeli (60 can).
  - *Runner:* 2. dalgadan itibaren; küçük, hızlı, az canlı (30 can).
  - *Tank:* 3. dalgadan itibaren; büyük, yavaş, çok canlı ve sert vurur (220 can).
- **4 kişilik manga ve 3 rol:** Her asker 100 can, menzildeki hedefe otomatik ateş eder. A* yol bulma ve 2×2 dizilim.
  - *2× Piyade:* 230 menzil, 25 hasar, 0,9 sn atış aralığı.
  - *1× Pompalı:* 135 menzil, tek atışta koniye 5 saçma (her biri 15 hasar), 1,35 sn.
  - *1× Keskin Nişancı:* 420 menzil, 95 hasar, 2,1 sn; önce Tank'ları, sonra en yüksek canlı hedefi seçer.
- **Ambulans:** Bir asker biner (3 karo içindeyse hemen, uzaksa yürüyerek), A* ile sürülür (155 hız, yumuşak dönüş). Dururken çevresindeki 1,7 karoluk yeşil çemberde askerleri ortak **tedavi stoğundan** iyileştirir (25 HP/sn; stok 250 ile başlar, her dalga +75). 90 hızın üstünde zombileri ezer: 35–55 hasar ve fırlatma. Dışarıda asker varken sürücü korunur. Tek başına kalırsa zombiler aracı takip eder ve gövdeye yaklaşınca sürücüye hasar verir. Sürücü ateş etmez ve bomba hasarı almaz.
- **İkmal sandıkları:** Her dalganın başında mangadan 5–10 karo uzağa bir sandık düşer (en fazla 2 aktif). Asker veya sürücülü ambulans 1,2 karo yaklaşınca toplanır.
  - *Sağlık (beyaz/yeşil):* tedavi stoğuna +100 HP.
  - *Mühimmat (turuncu/altın):* 12 sn **Overdrive** (+%35 ateş hızı).
  - Ekran dışındaki sandıklar için kenarda yön oku gösterilir.
- **El bombası:** İmlece en yakın asker atar (en fazla 320 birim). 0,55 sn yay çizer, yerde patlama alanı önizlemesi görünür. 95 birim yarıçapta 110 hasar verir (kenarda %40'a düşer) ve zombileri dışa fırlatır. **Dost ateşi:** dışarıdaki askerler bu hasarın %40'ını alır. Bekleme süresi 10 sn.
- **Taktik minimap:** Sağ altta 160×160 izometrik karo. Binalar, askerler, ambulans, sandıklar, zombiler (Tank daha büyük), bomba hedefi ve kamera görüş alanı.
- **Çatışma hissi:** 0,1 sn vuruş parlaması, isabet kıvılcımları, çarpma ve patlama şok dalgaları, yerde kalan izler (son 30).
- **Dosyasız sentetik ses:** `AudioStreamGenerator` ile üretilen yumuşak efektler (piyade, pompalı ve keskin nişancı atışları, isabet, çarpma, ölüm, sandık, patlama). Harici ses dosyası yok.
- **Duraklatma ve oyun sonu:** Duraklatma paneli. Manga düşünce ulaşılan dalga, öldürülen zombi ve hayatta kalma süresini gösteren özet kartı.

## Kontroller

| Kontrol | İşlev |
|---|---|
| Sol tık | Askeri veya içinde asker olan aracı (ambulans, Jeep) seç; boş yere tık seçimi temizler (Shift ile ekle / çıkar) |
| Sol tık sürükle | Kutu seçimi: dikdörtgendeki askerler ve mürettebatlı araçlar seçilir |
| Sağ tık | Yalnızca seçili birimleri yönlendir. Tek asker tam noktaya, birden fazla asker hedef çevresinde 2×2 dizilime gider. Seçili araçlar sürülür (basılı tutup sürükleyebilirsin) |
| F | Seçili askerlerde Serbest Ateş / Ateşi Tut |
| S | Seçili askerleri ve araçları durdur |
| A + sol / sağ tık | Saldırarak ilerle (Esc iptal) |
| Askere çift sol tık | Dışarıdaki tüm mangayı seç |
| Alt + 1–4 / F2–F4, F6 | Kontrol grubunu ata / çağır (arenada F5 de 4. grup) |
| F5 / F9 | Açık dünyada hızlı kayıt / hızlı yükleme |
| E | Açık dünya: seçili askerler en yakın boş koltuğa biner, seçili araç boşalır. Arena: ambulansa bin / in |
| Q | İmlecin olduğu yere el bombası at (açık dünyada seçili askerin envanterinden) |
| I | Açık dünya: envanter panelini aç / kapat |
| K | Açık dünya: seçili asker ilk yardım kitiyle kendini veya yanındaki en yaralıyı iyileştirir |
| B / T + sol tık | Açık dünya: seçili askerle barikat / mayın kur (sağ tık, Esc veya aynı tuş bitirir) |
| L | Seçili askerlerin fenerini / aracın farını aç veya kapat |
| Ok tuşları / WASD (seçim yokken) / Orta tık sürükle / Ctrl + sol tık sürükle | Kamerayı kaydır (Ctrl basılıyken kutu seçimi başlamaz; seçim varken A ve S emirdir) |
| Fare tekerleği | Yakınlaştır / uzaklaştır (açık dünya 0,18×–2,6×, arena 0,5×–2×) |
| M | Sesi aç / kapat |
| Space | Taktiksel duraklatma / devam |
| 1 / 2 / 3 / 4 | 1× / 2× / 4× / 8× |
| Esc / P | Menüye gir / geri dön |
| R | Oyunu tamamen yeniden başlat |

## Kurulum ve Çalıştırma

**Gereksinimler** (`godot/AshesOfOrder.csproj` ve `godot/project.godot` ile uyumlu):

- **Godot 4.8 stable, .NET sürümü** (C# destekli "Mono/.NET" indirmesi; standart sürüm C# projesini çalıştıramaz). Proje `Godot.NET.Sdk/4.8.0` kullanır.
- **.NET 10 SDK** (hedef çatı `net10.0`).
- Git.

macOS’ta Godot 4.8 Mono uygulamasını Applications klasörüne taşı, .NET 10 SDK ve Git kur. Komut takma adı yoksa `godot-mono` yerine `/Applications/Godot_mono.app/Contents/MacOS/Godot` kullan. Depo kökünden aşağıdaki komutları kullan. Bu makinede `godot-mono`, `/Applications/Godot_mono.app` uygulamasını çalıştırır.

```sh
godot-mono --version
dotnet build godot/AshesOfOrder.csproj
godot-mono --path godot
```

Windows’ta Git kuruluysa PowerShell ile aşağıdaki paketleri kur. Winget farklı sürüm sunarsa Godot arşivinden 4.8 .NET sürümünü seç.

```powershell
winget install -e --id GodotEngine.GodotEngine.Mono
winget install -e --id Microsoft.DotNet.SDK.10
```

Klonlama varsayılan dalı getirir. Yerel geliştirme sürümünün paylaşım durumunu [devir kaydından](HANDOFF.md) kontrol et.

```powershell
git clone https://github.com/asdagraf/kiyi-duo.git
cd kiyi-duo
dotnet build godot/AshesOfOrder.csproj
```

1. `dotnet build` çıktısında **0 Hata / 0 Uyarı** görmelisin.
2. Godot 4.8 (.NET) editörünü aç → **Import** → `godot/project.godot` dosyasını seç.
3. İlk açılışta Godot varlıkları içe aktarır ve `.godot/` klasörünü oluşturur. Ardından **F5** ile `res://scenes/County.tscn` sahnesini başlat.

> Godot ".NET SDK not found" hatası verirse `dotnet` komutu PATH'te değildir. Kurulumdan sonra terminali veya Godot'yu yeniden başlat; gerekirse `C:\Program Files\dotnet` dizinini PATH'e ekle.

## Tekrar ve testler

Depo kökünden derlemeden sonra çalıştır. Windows’ta `godot-mono` yerine Godot 4.8 .NET konsol çalıştırıcısının yolunu kullan.

```sh
godot-mono --path godot -- --seed=42 --speed=2
godot-mono --path godot res://scenes/Main.tscn
godot-mono --headless --path godot res://tests/WorldTests.tscn
godot-mono --headless --path godot res://tests/SimulationTests.tscn
godot-mono --path godot --disable-vsync --max-fps 120 res://tests/CountyBenchmark.tscn -- --seed=42
godot-mono --path godot --disable-vsync --max-fps 60 res://tests/RenderBenchmark.tscn -- --seed=42
```

İlk iki komut açık dünyayı ve arenayı ayrı ayrı açar. Varsayılan hız 1×, açık dünya tohumu 42. R aynı dünyayı sıfırlar. WorldTests beş tohumla üretimi, sürüşü ve sahne kontrollerini, SimulationTests arena regresyonlarını sınar. Son iki komut sırasıyla açık dünyayı ve arenayı ölçer. Grafik modunda WorldTests çalıştırmak için `--headless` seçeneğini kaldır. Ambulansın 120 yönde çizildiğini ve günlükte hata olmadığını denetle.

Yalnız görüntü kaydı için boş bir klasör oluştur. Aşağıdaki komut 18 saha görünümüyle atlası PNG olarak kaydeder. Ölçümden sonra da görüntü almak için `--gallery` seçeneğini kaldır.

```sh
mkdir -p /tmp/redwood-shots
godot-mono --path godot res://tests/CountyBenchmark.tscn -- --seed=42 --shots=/tmp/redwood-shots --gallery
```

## v0.13 performansı

En yoğun noktada, askerler ölümsüz ve ateş ederken 1.200 adım: adım ortalaması ~0,2 ms, p99 ~0,5 ms, en uzun <1 ms (160 aktif zombi, sürekli silah sesi). 60 Hz bütçesi 16,7 ms. [Ayrıntılar](HANDOFF.md)

## v0.12 performansı

Windows 11, Godot 4.8 .NET: nüfus üretimi 39–45 ms. En yoğun noktada 1.200 adımlık yük testinde (askerler ölümsüz tutuldu, en çok 126 aktif ve ~370 seyrek zombi) adım ortalaması 0,12 ms, p99 0,22 ms, en uzun 0,77 ms. CountyBenchmark’ın beş senaryosu (manga başlangıçta, 1280×720, VSync kapalı) 120 FPS sınırında kaldı. [Ayrıntılar](HANDOFF.md)

## v0.11.1 performansı ve sınırlar

Tohum 42 ile 2.346 bina, 37 yapı tipi ve 227.584 dekor kaydı üretildi. Apple M3, 1280×720, Metal, VSync kapalı, 120 FPS sınırında iki ölçümde dünya üretimi 354–355 ms, başlangıç RSS 360 MiB ve beş senaryonun ortalamaları 119,2–120 FPS oldu. [Karşılaştırma ve kare süreleri](HANDOFF.md)

- Windows ve uzun oturum doğrulaması açık. v0.11’deki tek karelik 795 ms gecikmenin nedeni bilinmiyor.
- Bina çarpışması dikdörtgen ayak izine dayanır. Dekoratif araçlar ve çitler geçişi engellemez. İç mekân ve yağma yoktur.

## Geliştirme yol haritası

v0.12 kalıcı nüfus ve v0.13 görüş/ses/durum makinesi uygulandı. Sürü davranışı açık. v0.14 taktik manga kontrolleri bu dalda uygulanıyor. [Hedefler](docs/ROADMAP.md) · [Değişiklikler](CHANGELOG.md)

## Proje Mimarisi (Dosya Haritası)

Simülasyon düz C# sınıflarındadır. Main oyuncu girdisini ve çizimi yönetir. SimulationClock zamanı, Battle ise dünya durumunu ilerletir.

```
godot/
├── project.godot           Godot proje ayarları (ana sahne, 1280×720, assembly adı)
├── AshesOfOrder.csproj     .NET projesi (Godot.NET.Sdk 4.8.0, net10.0)
├── scenes/County.tscn      Açık dünya giriş sahnesi
├── scenes/Main.tscn        Arena ve ortak oyun sahnesi, kamera, HUD (bilgi, dalga yazısı, minimap, duraklatma, oyun sonu kartı), ses
├── tests/                  WorldTests, SimulationTests, CountyBenchmark ve RenderBenchmark
└── scripts/
    ├── SimulationClock.cs   Sabit zaman, hız, iki duraklatma durumu ve gecikme sınırı
    ├── CommandQueue.cs      Tick ve giriş sırasına göre dünya emirleri
    ├── PointerOrders.cs     Sağ tık ve sürüklemenin seçili birim emirlerine dönüştürülmesi
    ├── UnitSelection.cs     Asker kimliğiyle tık / kutu seçimi (sunum durumu)
    ├── TimeHud.cs           Zaman, durum, hız düğmeleri ve bekleyen emir sayısı
    ├── Main.cs             Girdi, simülasyon döngüsü, derinlik sıralı izometrik çizim, efekt çizimi ve HUD
    ├── Battle.cs           Çatışma simülasyonu: manga emirleri, zombi takibi, ateş, ambulans sürüşü/çarpması, sandıklar, el bombası
    ├── Units.cs            Unit / Soldier / Zombie birimleri ve mermi izi (Tracer)
    ├── SoldierRole.cs      Asker rolleri (Piyade, Pompalı, Keskin Nişancı) ve silah profilleri
    ├── Waves.cs            Dalga yöneticisi, zombi tipleri ve dalgaya göre ölçeklenen istatistikler
    ├── ZombiePopulation.cs  Açık dünya kalıcı nüfusu: tohumlu üretim, mekânsal ızgara, uzaklık katmanları
    ├── ZombieSenses.cs      Zombi görüşü, ses yayılımı ve Gezinme / Araştırma / Takip durum makinesi
    ├── Fortifications.cs   Barikat ve mayın: yerleştirme, geçiş, patlama, kayıt
    ├── FortView.cs         Yerleştirme modu, önizleme, barikat / mayın çizimi
    ├── Inventory.cs        Kişisel envanter, toplama, düşen ekipman, eski stok dağıtımı
    ├── ItemCatalog.cs      Eşya tanımları (ad, çantada yer, kutu, ikon); yeni eşya buraya eklenir
    ├── GearDrag.cs         Panelde sürükle-bırak: satır, kart vurgusu, önizleme
    ├── ItemIcons.cs        Eşya ve silah ikonlarının piksel çizimleri
    ├── GearTransfer.cs     Askerler arası aktarım, kişisel mermi kutusu, taşan yük
    ├── InventoryPanel.cs   Envanter paneli kartları ve aktarım düğmeleri
    ├── FieldMedicine.cs    İlk yardım kiti ve açık dünya tedavisi
    ├── InventoryView.cs    Envanter HUD’u, K / Q emirleri, çanta çizimi
    ├── Vehicle.cs          Araç tabanı (4 koltuk, rota, yumuşak dönüş) ve Jeep
    ├── HealStation.cs      Ambulans: Vehicle + alan tedavisi ve içeride koşullu tedavi
    ├── SupplyCrate.cs      İkmal sandığı ve tipleri (Sağlık, Mühimmat)
    ├── Grenade.cs          Uçuştaki el bombası (parabolik yay, iniş zamanı)
    ├── BattleEvent.cs      Simülasyonun her adımda ürettiği olaylar (efekt ve ses tetikleyicisi)
    ├── Effects.cs          Görsel efekt durumu: kıvılcımlar, halkalar, yer izleri
    ├── SynthAudio.cs       AudioStreamGenerator ile dosyasız sentetik ses ve sessize alma
    ├── Minimap.cs          Sağ alt köşedeki taktik minimap
    ├── world/              County, üretici, katalog, rota, piksel çizimleri ve atlas
    ├── WorldMap.cs         Arena ve açık dünyada geçiş, A* ve görüş sorguları
    ├── IsoMath.cs          İzometrik dönüşümler (dünya ↔ ekran), karo ve derinlik yardımcıları
    └── CameraController.cs Kamera kaydırma, sürükleme ve fare noktasına yumuşak zoom
```

## Ekip Çalışma Notları

Ortak talimatlar [AGENTS.md](AGENTS.md) içindedir. Oturum sonunda [HANDOFF.md](HANDOFF.md) güncellenir.

Yeni işin tabanını seçerken [ekip rehberini](AGENTS.md) ve güncel devir kaydını birlikte kontrol et.
