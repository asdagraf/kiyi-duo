# Ashes of Order

**İzometrik hayatta kalma ve gerçek zamanlı strateji oyunu**  
Çalışma adı · Ashes of Order  |  Alternatif · No Man’s Province  |  Prototip · v0.1 Son İkmal

> İlk gün aynı çiftlikte konserve aradığın insan, 120. gün komşu yerleşimle sınır anlaşması imzalarken yanında oturan komutan olabilir.

ABD’de merkezi otoritenin çöktüğü bir bölgede küçük bir grubun sorumluluğunu alırsın. Askerlerini sahada anlık yönetir, kimleri kurtaracağına karar verir, komşularınla ticaret yapar ve gerektiğinde savaşırsın. Bir kasabanın ışıklarını yeniden yakabilir ya da insanlarını karavanlara bindirip yola devam edebilirsin. Sen başka bir işle uğraşırken komşu topluluklar da büyür, anlaşır, bölünür veya yok olur.

**Bu belge nasıl okunur?** İlk bölüm çalışan kodu anlatır. Oyun tasarımı bölümleri ekipçe seçilen yönü tarif eder. “Örnek”, “aday” ve “denge hedefi” olarak işaretlenen değerler oynanış testleriyle değişebilir. Son bölüm geliştirme sırasını ve iki bilgisayarlı Duo iş akışını açıklar.

[Hızlı başlangıç](#prototip) · [Oyun döngüsü](#dongu) · [Dünya](#dunya) · [Topluluk](#topluluk) · [Komutanlar](#komutanlar) · [Operasyonlar](#operasyonlar) · [Zombiler](#zombiler) · [Ekonomi ve konvoy](#ekonomi) · [Diplomasi](#diplomasi) · [Atmosfer](#atmosfer) · [Geliştirme](#gelistirme) · [Duo](#duo)

<a id="prototip"></a>
## 1. Hızlı başlangıç · v0.1 Son İkmal

**Görev:** Dört kişilik mangayla üç ikmal sandığından en az ikisini al. Hayatta kalan herkesle karavana dön. Tüm manga ölürse görev biter.

1. `Ashes-Duo.zip` arşivini bir klasöre çıkar. `index.html` ile `game/` aynı dizinde kalsın.
2. `index.html` dosyasını tarayıcıda aç. Tek dosyalık dağıtımı kullanıyorsan doğrudan `Ashes-of-Order.html` dosyasını açabilirsin. Sunucu, paket kurulumu veya internet gerekmez.
3. İlk sandığa tıkla. Zaman ilk hareket emriyle başlar. En az bir asker sandığın yakınında toplam iki saniye kaldığında sandık alınır. Uzaklaşırsan ilerleme korunur.
4. İkinci sandığı aldıktan sonra karavana tıkla. Dönüş yolundaki zombiler için mermi ayır.

| Kontrol | İşlev |
|---|---|
| Sol veya sağ tık | Tüm mangaya hareket emri ver. Sandık veya karavana tıklamak hedefi doğrudan seçer. |
| F | Otomatik ateş iznini aç veya kapat. Başlangıçta ateş serbesttir. |
| Boşluk | Duraklat veya devam et. Duraklatılmışken yeni hedef verebilirsin. |
| R | Görevi ilk durumuna döndür. |

### Çalışan kurallar

- Dört asker 100’er canla başlar ve toplam **14 mermi** paylaşır. Her asker menzilindeki en yakın zombiye otomatik ateş eder. Atışlar çevredeki zombileri uyarır.
- Başlangıçta 10 zombi vardır. Hızlılar bir, yavaşlar iki isabetle düşer. Dört saniyede bir harita kenarından bir ila beş zombi gelir. Bu, uzun vadeli sürü göçünün basit bir denemesidir.
- Hareket doğrudan hedefe gider. Çevre çizimleri dekoratiftir. Engellerin çevresinden yol bulma, bağımsız asker seçimi ve bina içleri henüz yoktur.
- Karavan sabit tahliye noktasıdır. Araç sürüşü, ambulans, yerleşim, komutanlar, rakip topluluklar ve kayıt sistemi sonraki aşamalardadır.

**Doğrulama durumu:** Oyun mantığında farklı rotalar, kazanma, kaybetme, duraklatma ve yeniden başlatma sınandı. Çizim çağrıları taklit edilerek yapılan kontroller gerçek tarayıcıdaki görünümü doğrulamaz. macOS ve Windows üzerinde görsel kontrol bekliyor.

<a id="dongu"></a>
## 2. Oyun döngüsü ve ölçek

Oyuncu önce bir ihtiyacı fark eder. Örneğin revirde iki günlük ilaç kalmıştır. İzci, şehir hastanesine giden yolu araştırır. Oyuncu bir komutan, manga, araç ve geri dönüş rotası seçer. Sahada çatışmayı yönetir. İlaçların kaçını taşıyabildiği, kimin geri döndüğü ve hastaneyi başka kimin istediği bir sonraki kararı belirler.

**Tasarım ilkeleri**

- Oyuncu yüzlerce kişiyi iş gücü ve mangalar üzerinden yönetir. Kişisel hikâyeler lider ve komutanlarda yoğunlaşır.
- Nüfus hem ekonomik hem askerî kapasitedir. Bir doktoru cepheye göndermek revirin kapasitesini düşürür.
- Gürültü, mühimmat ve dönüş yolu her operasyonun maliyetine dahildir.
- Coğrafya kalıcıdır. Kaynaklar, insan ilişkileri ve tehditler zamanla değişir.
- Kalıcı yerleşim ve göçebe konvoy, oyunu sürdürmek için iki geçerli tercihtir.

### İlerleme hedefleri

| Dönem | Örnek nüfus | Oyuncunun gündemi |
|---|---:|---|
| 1. gün | 8–12 | İlk güvenli gece, su, yiyecek ve ulaşım |
| 10. gün | 20 | Yakın çevreyi keşfetmek ve ilk uzmanları bulmak |
| 30. gün | 50 | Düzenli ikmal veya üretim, komşularla ilk anlaşmalar |
| 60. gün | 100 | Eğitimli birlikler, ticaret yolları ve büyükşehre ilk seferler |
| 90. gün | 180 | Bölgesel ittifaklar, birden fazla operasyon ve kış hazırlığı |
| 120. gün | 300, çok başarılı oyunda 500+ | Bölgesel düzeni şekillendirmek ve altyapıyı yeniden kurmak |

Bu değerler standart başlangıç için denge hedefleridir. Senaryolar farklı nüfuslarla başlayabilir. Takvim ilerlemeyi zorla açmaz ve 500 kişi kesin üst sınır değildir.

**Zaman modeli:** Tek oyuncuda duraklatma, 1×, 2×, 4× ve 8× hedefleniyor. Bir oyun günü için önerilen 12 gerçek dakikayla 120 gün, 1× hızda 24 saat sürer. Hızlandırmayla tahmini 10–20 saatlik bir kampanya hedeflenir. Bu süreler henüz ölçülmedi.

| Mevsim | Önerilen süre | Etkiler |
|---|---:|---|
| İlkbahar | 30 gün | Yağış, çamur, hastalık ve ekim |
| Yaz | 30 gün | Kuraklık ve su ihtiyacı |
| Sonbahar | 30 gün | Hasat, depolama ve kış hazırlığı |
| Kış | 30 gün | Isınma, gıda kıtlığı, görüş ve ulaşım |

Gece, sis, yağış ve fırtına görüşü ve operasyon planlamasını etkiler. Normal modda serbest kayıt ve yükleme, Ironman modunda kararların geri alınmasını sınırlayan otomatik kayıt planlanır.

<a id="dunya"></a>
## 3. Harita, keşif ve başlangıçlar

ABD’de tek bir il ölçeğinde kurgusal bir bölge. Hedef, **bir büyükşehir ve 5–9 küçük ilçe merkezini** kesintisiz haritada birleştirmek. Coğrafya ve ana yollar elle tasarlanır. Ganimet, toplulukların konumu, komutanlar ve olaylar oyundan oyuna değişir. Prototipteki Oregon etiketi örnektir. Aşağıdaki yer adları taslaktır.

| Örnek bölge | Stratejik neden | Tehlike hedefi |
|---|---|---:|
| Ashford City | Üniversite, araştırma laboratuvarı, büyük hastane | 10/10 |
| Westbrook | Tarım, tohum ve gıda | 3/10 |
| Ironhill | Fabrikalar, makine parçaları ve metal | 7/10 |
| Lakewood | Göl, balıkçılık ve su | 2/10 |
| Northfield | Orman, kereste ve gizlilik | 4/10 |
| Riverside | Ticaret yolları, depolar ve köprüler | 6/10 |
| Fairview | Banliyöler, konutlar ve kurtarılabilecek siviller | 5/10 |
| Blackridge | Madenler, dağ yolları ve geçitler | 5/10 |
| Fort Mercer | Büyükşehirden ayrı askerî üs | 9/10 |

Köyler, tekil çiftlikler, benzin istasyonları, karakollar, hapishane, baraj, elektrik santrali ve su arıtma tesisleri merkezler arasındaki yolculuklara değer katar. Köprülerin kaybı bir konvoyun dönüş rotasını değiştirebilir.

### Büyükşehir neden korkutucu olmalı?

İlk gün bile merkeze girilebilir. Terk edilmiş tahliye kuyrukları, çökmüş kontrol noktaları, yüksek yapıların kestiği görüş ve dar sokaklarda biriken sürüler tehlikeyi oyuncuya gösterir. Bir seferin amacı tek bir laboratuvardaki cihazı çıkarmak kadar sınırlı olabilir.

| Hedef | Ödül veya yeni imkân |
|---|---|
| Üniversite ve biyoloji laboratuvarı | Bilim insanları, teknik bilgi, enfeksiyon araştırması |
| Merkez hastanesi | İlaç, gelişmiş tıbbi cihaz ve uzmanlar |
| Polis ve itfaiye merkezleri | Koruyucu ekipman, silah ve kurtarma araçları |
| Alışveriş merkezi ve darphane | Tüketim malları ve takasta kullanılabilecek değerli metaller |
| Belediye ve telekom merkezi | Altyapı kayıtları, kapsama alanı ve haberleşme |
| Gar ve metro | Yük taşımacılığı ve alternatif geçişler |
| Fort Mercer askerî üssü | Zırhlı araç, mühimmat, telsiz, yakıt, gece görüşü ve askerî uzmanlar |

Fort Mercer bazı oyunlarda zombilerce istila edilmiş, bazılarında eski askerlerin yönettiği bağımsız bir yerleşim olabilir. Önemli binalarda çatı gizlenerek içeride anlık kontrol hedeflenir. Daha fazla yapıya iç mekân eklenmesi sonraki aşamadır.

### Seçilebilir başlangıçlar

Oyuncu bölgeyi ve senaryoyu seçer. Örnek senaryolar aşağıdadır.

| Senaryo | İlk durum |
|---|---|
| The Survivors | Çiftlikte 10 sivil |
| Last Regiment | Az yiyecekle kalan 8 asker |
| The Convoy | 15 insan, 3 araç, kalıcı üs yok |
| The Scientists | Teknik bilgisi yüksek 6 bilim insanı |
| The Refugees | 25 kişi, tükenmek üzere olan stoklar |
| Fallen City | Büyükşehirde kuşatılmış bir grup |
| The Exiles | Başka bir topluluktan sürülen insanlar |

<a id="topluluk"></a>
## 4. Nüfus, iş gücü ve liderlik

Her insan dünyada fiziksel olarak bulunur. İsim, yaş, geçmiş meslek, sağlık, moral, sadakat, dayanıklılık, eğitim ve kişilik için bireysel kayıt tutulması hedeflenir. Oyuncu meslek kontenjanlarını belirler. Sistem en uygun kişileri atar ve oyuncu isterse belirli bir atamayı değiştirir.

Yeni üyeler kurtarma, mülteci kabulü, radyo çağrıları, başka gruplardan göç, esirlerin katılımı ve küçük topluluklarla birleşme yoluyla gelir. Asker yetiştirmek mevcut insanları eğitmeyi gerektirir.

**Örnek 300 kişilik dağılım:** 45 çiftçi, 25 inşaatçı, 80 asker, 15 sağlıkçı, 20 mühendis, 40 üretim işçisi, 25 lojistik çalışanı, 10 araştırmacı ve 40 diğer görevli. Avcı, izci, tamirci, tüccar ve aşçı gibi uzmanlıklar da bulunabilir.

Asker oranını oyuncu seçer. Profesyonel ordu sürekli görev yapar. Milisler gerektiğinde sivil görevlerinden çağrılır. Hasat günü yapılan büyük seferberlik kışın yiyecek sıkıntısına dönüşebilir.

### Lider ve halef

Oyuncu isim, görünüm, yaş, geçmiş meslek ve kişilik seçerek haritada fiziksel olarak bulunan bir lider oluşturur. Asker, doktor, mühendis, politikacı, akademisyen, iş insanı, çiftçi, polis veya eski suç örgütü üyesi gibi geçmişler farklı başlangıç avantajlarına adaydır.

Lider operasyona katılabilir ve kalıcı olarak ölebilir. Topluluk ayakta kaldığı sürece yeni liderle devam edilir. Belirlenen halefin kabul görmesi istikrarlı geçiş sağlar. İtiraz varsa yönetim biçimi, komutanların desteği ve halkın güveni önem kazanır. Seçim, uzlaşma, askerî darbe veya bölünme olası sonuçlardır.

<a id="komutanlar"></a>
## 5. Komutanlar ve ortak geçmiş

300 kişilik bir yerleşimde yaklaşık **8–15 önemli karakter** örnek hedeftir. Önceden yazılmış karakterler ve prosedürel üretilen karakterler birlikte kullanılır. Her birinin kişiliği, güçlü etkileri, zayıflığı ve oyuncuyla paylaştığı bir geçmişi olur.

| Örnek karakter | Güçlü yanları için deneme değerleri | Gerilim |
|---|---|---|
| Marcus Reed, 41, eski yüzbaşı | +%20 isabet, savunmada +%30 moral, karargâhta +%25 eğitim hızı | Asker kayıplarından iki kat moral cezası alır. |
| Elena Foster, 34, mikrobiyolog | +%35 araştırma, −%25 enfeksiyon riski, üniversite bilgisi | Sivillere saldırıldığında güven kaybeder. |
| Viktor Hale, 38, eski kaçakçı | +%30 ganimet, +%20 taşıma kapasitesi, gizli ticaret bağlantıları | Sadakati düşükken çıkarı için taraf değiştirebilir. |

Bir komutanın görevi hangi bonusların devrede olduğunu belirler. Marcus cephedeyse mangası daha etkili savaşır. Karargâhta kalırsa yeni askerleri daha hızlı eğitir. Cephe tercihinde kalıcı ölüm riski vardır.

Diğer görevler başmühendis, bilim sorumlusu, başhekim, lojistik sorumlusu, diplomat, istihbarat sorumlusu, vali ve sefer lideridir. Dostluk, rekabet, aile, romantik ilişki, ideolojik anlaşmazlık ve usta–çırak bağları kararların başka karakterlere de yansımasını sağlar.

**Kariyer kaydı** katılım gününü, seferleri, kurtarılan insanları, kayıpları, öldürülen zombileri, yaralanmaları, madalyaları ve kritik kararları saklar. Örneğin “Kuzey Köprüsü’nde geri çekilmeyi yönetti” kaydı oyuncunun gerçekten yaşadığı bir olaya dayanır. Ölen karakterler için anıt yapılabilmesi düşünülüyor.

<a id="operasyonlar"></a>
## 6. Gerçek zamanlı operasyonlar

Oyuncu hem tek bir askeri hem bir mangayı seçebilir. Ekipman, manga şablonlarıyla dağıtılır. Örnek sekiz kişilik manga bir lider, dört tüfekli, bir keskin nişancı, bir sağlıkçı ve bir makineli tüfekçiden oluşur. Şablonun eksikleri mevcut stoklarla karşılaştırılabilmelidir.

| Emir grubu | Hedeflenen komutlar |
|---|---|
| Hareket | İlerle, pozisyon tut, devriye gez, konvoya eşlik et, geri çekil |
| Çatışma | Saldır, serbest ateş, ateş kes, sadece yakın dövüş, siper al, pusu kur |
| Alan kontrolü | Bölgeyi temizle, binaya gir, binayı savun |
| Destek | Kaynak topla, yaralı tahliye et, ikmal taşı |

Görüş açısı, savaş sisi, yükseklik, siper, gece görüşü, mühimmat, şarjör değiştirme, yorgunluk, moral, baskı ateşi ve dost ateşi aday savaş mekanikleridir. Her birinin amacı oyuncunun konum ve zamanlama kararını değiştirmektir.

### Örnek sefer · Black Dawn

Üniversitedeki bilim insanlarını ve cihazları tahliye etmek için 35 kişi ayrılır. Alpha’nın 12 üyesi binaya girer. Bravo’nun 8 üyesi çevreyi tutar. Charlie’nin 6 üyesi tahliyeyi, Delta’nın 4 üyesi keşfi, kalan 5 kişi sağlık ve lojistiği üstlenir.

Bir Screamer yakın sokakları harekete geçirir. Oyuncu cihazları bırakıp yaralıları çıkarabilir, takviye isteyebilir veya sürüyü farklı bir sokağa çekebilir. Bu sırada geride kalan yerleşim ve diğer topluluklar faaliyetlerine devam eder. Bu örnek, sistemlerin beraber nasıl çalışacağını gösterir.

<a id="zombiler"></a>
## 7. Zombiler, ses ve enfeksiyon

**Dünya kuralı:** Bölgedeki zombi nüfusu sınırlıdır. Temizlenen yerler, başka bir sürü gelene veya içeride dönüşüm yaşanana kadar temiz kalır. Harita dışından göç olabilir. Bir topluluk komşusunun çıkardığı gürültünün sonuçlarıyla karşılaşabilir.

| Aday tür | Örnek pay | Sahada yarattığı sorun |
|---|---:|---|
| Walker | %75 | Yavaş ilerler, sayısıyla yolu kapatır. |
| Runner | %12 | Geri çekilen mangaya yetişir. |
| Crawler | %5 | Alçak silüetiyle gözden kaçar. |
| Dormant | %3 | Bina aranırken harekete geçer. |
| Armored | %2 | Koruyucu ekipmanı yüzünden mühimmat tüketimini artırır. |
| Screamer | %1 | Çevredeki zombileri çağırır. |
| Brute | %1 | Barikatlara ağır hasar verir. |
| Stalker | %0,5 | İzole birimleri sessizce takip eder. |
| Bloater | %0,5 | Öldüğünde çevreyi kirletir. |

Bölgeye göre oranlar değişebilir. Askerî üste daha fazla zırhlı zombi beklenir. Çürüme, mutasyon ve küçük sürülerin birleşmesi zaman içindeki değişim için aday mekaniklerdir.

**Ses için ilk denge önerisi:** Yürüme 3 m, koşma 10 m, inşaat 30 m, jeneratör 50 m, otomobil 100 m, tabanca 150 m, tüfek 250 m, patlama 500 m, siren 800 m. Bunlar oyun içi yarıçap önerileridir. v0.1 farklı bir koordinat ölçeği kullanır. Siren, araç ve uzaktan çalıştırılan ses kaynaklarıyla bir sokağın boşaltılması veya sürünün başka bir bölgeye yönlendirilmesi hedeflenir.

**Enfeksiyon:** Her insan taşıyıcıdır. Beyni sağlam kalan ölüler, ölüm sebebi ne olursa olsun dönüşür. Isırık ölümcül enfeksiyona yol açar. Revir, karantina, salgın yönetimi ve cenazelerin güvenli biçimde ele alınması önem taşır. İlerlemenin yavaşlatılması veya tedavi bulunması araştırma seçenekleridir. Kesin tedavi henüz kararlaştırılmadı.

**Ölçek deneyi:** Büyükşehirde 65 bin, ilçelerde 24 bin, kırsalda 5 bin, askerî bölgede 3 bin ve diğer alanlarda 3 bin olmak üzere 100 bin zombi örnek performans hedefidir. Uzak sürüler toplu, aktif sahadakiler bireysel simüle edilebilir. Bu kapasite test edilmiş değildir.

<a id="ekonomi"></a>
## 8. Yerleşim, göçebe yaşam ve ekonomi

### İki yaşam biçimi

| İhtiyaç | Kalıcı yerleşim | Göçebe konvoy |
|---|---|---|
| Barınma | Mevcut evleri dönüştür, yatakhane kur. | Karavanlarda yaşa ve duraklama noktalarını seç. |
| Sağlık | Revir, hastane ve karantina alanı kur. | Ambulansı mobil hastane olarak kullan. |
| Stok | Depolar ve ikmal hatları kur. | Araçların yük kapasitesine göre eşya seç. |
| Güvenlik | Duvarlar, kuleler, devriyeler ve alarm kullan. | Keşif, refakat ve açık geri çekilme yolları planla. |
| Süreklilik | Tarım, enerji ve bakım için çalışan ayır. | Yakıt, yedek parça ve ticaret rotası bul. |

**Göçebe oynanışın temel koşulu:** Oyuncu kalıcı üs kurmadan yaşamını sürdürebilmeli. Karavan barınma, ambulans tedavi, kamyon yük, diğer araçlar keşif ve askerî destek sağlayabilir. Araçlar yakıt tüketir, bakım ve parça ister. Modifikasyon ve zırhlandırma planlanır. Üs gerektiren araştırma veya üretime göçebelerin nasıl erişeceği açık bir denge sorusudur.

### Yapılar ve altyapı

Mevcut binalar ele geçirilip onarılabilir ve farklı işlevlere dönüştürülebilir. Oyuncu ayrıca hazır yapı tiplerini sıfırdan inşa edebilir. İleride ikinci yerleşimler, üretim noktaları ve karakollar kurulabilir.

| İşlev | Örnek yapılar |
|---|---|
| Savunma | Tahta veya beton duvar, kapı, barikat, tel, kule, projektör, alarm ve tuzak |
| Yaşam | Yatakhane, mutfak, hastane, karantina, depo, sosyal alan ve hapishane |
| Üretim | Tarla, sera, kuyu, arıtma tesisi, marangozhane, demirci, silah, mühimmat ve araç atölyeleri |
| Enerji | Jeneratör, güneş paneli, rüzgâr türbini ve akü istasyonu |
| Yönetim | Karargâh, radyo, istihbarat merkezi, eğitim alanı ve araştırma merkezi |

### Kaynaklar ve fiziksel taşıma

Gıda, temiz su, odun, metal, inşaat malzemesi, yakıt, ilaç, elektronik parçalar, silah ve mühimmat temel stok adaylarıdır. Elektrik üretim, depolama ve tüketim kapasitesiyle yönetilir. Başlangıç ekonomisinde takas düşünülüyor. Bir kaynağın değerini tarafların yerel ihtiyacı ve bolluğu belirler.

Bir hastanede bulunan ilaçların depoya ulaşması için taşınması gerekir. Bir köprünün kapanması teslimatı geciktirebilir. Konvoylar korunabilir, ticaret yolları kesilebilir, depolar yağmalanabilir. Çalışan tek rafineriyi elinde tutan küçük bir topluluk güçlü ordular üzerinde bile pazarlık gücü kazanabilir.

### Teknolojiye erişim

Bilgi, uzman ve ekipman birlikte ilerleme sağlar. Örnek bağımlılıklar şöyledir.

| Kazanım | Aranacak kaynaklar |
|---|---|
| Güneş enerjisi | Elektrik mühendisi ve panel parçaları |
| Mühimmat üretimi | Uzman ve üretim ekipmanı |
| Antibiyotik üretimi | Kimyager ve laboratuvar |
| Zırhlı araç bakımı | Teknik doküman ve atölye |
| Gelişmiş tarım | Ziraat uzmanı ve tohum bankası |
| Radyo ağı | Telekomünikasyon ekipmanı |
| Enfeksiyon araştırması | Üniversite kayıtları, bilim insanları ve cihazlar |

<a id="diplomasi"></a>
## 9. Topluluklar, diplomasi ve iç politika

### Bağımsız topluluklar

Başlangıç hedefi 6–10 bağımsız topluluk ve daha küçük hayatta kalan gruplarıdır. Örnek büyüklükler küçük gruplarda 3–8, normal yerleşimlerde 10–25, gelişmiş yerleşimlerde 30–60 ve bölgesel güçlerde 60–100 kişidir.

Eski askerler, yağmacılar, çiftçiler, araştırmacılar, dinî topluluklar, tüccarlar, demokratik yerleşimler ve diktatörlükler örnek topluluk tipleridir. Saldırganlık, güvenilirlik, açgözlülük, merhamet, risk toleransı, genişleme isteği ve yabancılara yaklaşım liderler arasında farklılaşır.

AI toplulukları da iş gücü, gıda, mühimmat, görüş ve taşıma kısıtlarıyla karşılaşır. Kendi ihtiyaçlarını belirler, ekip yollar, üretir, savunur ve diplomasi yürütür. Oyuncu müdahale etmeden savaş, göç, birleşme veya çöküş yaşanabilir.

### Diplomatik araçlar

- **Güvenlik:** Saldırmazlık, savunma paktı, askerî ittifak, geçiş izni ve ortak operasyon.
- **Ekonomi:** Ticaret, yardım, ambargo, koruma karşılığı ödeme ve haraç.
- **Çatışma:** Ültimatom, savaş ilanı, esir takası ve teslim koşulları.
- **Siyasi bütünleşme:** Bağımlı yerleşim, birleşme veya federasyon.

İlişkilerde genel tutum, güven, korku, saygı, tehdit algısı ve ekonomik bağımlılık ayrı değerlendirilir. Bir lider sözlerine güvenebilir fakat bölgedeki hızlı büyümenden endişe ederek savunma ittifakına katılabilir.

### Klasik AI ve isteğe bağlı dil modeli

Temel oyun çevrimdışı klasik AI ile çalışabilmelidir. Aday yaklaşım, stratejik hedefleri fayda puanlarıyla değerlendirmek ve sahadaki davranışları davranış ağaçlarıyla yürütmektir. Harita dışındaki topluluklarla telsiz iletişimi, ticaret, keşif seferleri ve dış tehditler planlanır.

İleride doğal dilde görüşme eklenirse modele liderin bildiği olaylar, geçmiş sözler, kişilik ve izin verilen pazarlık sınırları verilir. Model konuşma veya anlaşma önerisi üretir. Oyun motoru yetkiyi, mevcut kaynakları ve anlaşma koşullarını doğrular. Bağlantı kesildiğinde klasik diplomasi seçenekleri kullanılabilir. Sağlayıcı, maliyet ve gecikme henüz değerlendirilmedi.

### İç politika ve sonuçlar

Gıda dağıtımı, mülteci kabulü, yönetim biçimi, çalışma saatleri, enfekte kişiler, silah taşıma, zorunlu askerlik ve suçlara uygulanacak yaptırımlar oyuncunun belirleyebileceği politika adaylarıdır. Moral, sadakat, üretim, firar, isyan ve siyasi istikrar bunlardan etkilenebilir.

Örneğin kapıya gelen 40 kişiyi kabul etmek iş gücünü artırır ama mevcut yiyeceğin daha kısa sürede tükenmesine yol açar. Reddedilen grup başka bir yerleşimi güçlendirebilir. Kararın sonucu ilişkilerde, stoklarda ve ileride yaşanan olaylarda görünür. Tek bir iyilik puanı öngörülmüyor.

### Olası oyun sonları

Askerî hâkimiyet, diplomatik federasyon, enfeksiyonun bilimsel olarak kontrolü, bölgesel altyapının yeniden kurulması ve büyükşehrin geri alınması aday zafer yollarıdır. Serbest oyunda zorunlu bitiş olmayabilir. Zafer eşikleri ve göçebe oyuncuların erişebileceği koşullar açık konulardır.

<a id="atmosfer"></a>
## 10. Sanat yönetimi ve atmosfer

Hedef, uzun oturumlarda gözü yormayan **detaylı izometrik pixel art**. Karakter silüetleri, etkileşimli nesneler ve tehditler yoğun dekor içinde de seçilebilmeli. Düşük doygunluklu doğal renkler, ışık kaynakları, gölgeler ve hava durumu bölgenin ruhunu oluşturur.

| Ortam | Görsel dil |
|---|---|
| Şehir ve terk edilmiş yapılar | Beton grisi, kirli mavi, pas, kırık cepheler, terk edilmiş araçlar |
| Orman ve kırsal | Koyu yeşil, toprak ve saman tonları, yapıları saran bitkiler |
| Askerî bölge | Haki, koyu gri ve eski kontrol noktaları |
| Gece ve kış | Soğuk lacivert, sis, gri ve kırık beyaz |
| Yaşayan yerleşimler | Sıcak amber, kamp ateşleri ve aydınlanan pencereler |

Dünya acımasız ve siyasi tercihler ahlaken karmaşık olmalı. Umut, oyuncunun değiştirdiği çevrede görünür. İlk gün terk edilmiş bir ev, 30. gün tarlalar, 60. gün aydınlanan sokaklar, 120. gün işleyen küçük bir kasaba görülebilir. Konvoy için aynı hissi her durakta yeniden kurulan kamp verebilir. İlk hasat, radyodan duyulan bir ses, yeniden açılan okul ve kaybedilen komutanın anıtı bu ilerlemeyi kişiselleştirir.

Tasarım referansları arasında görsel ayrıntı için Project Zomboid, sürü baskısı için They Are Billions, manga kontrolü için Age of Empires, ilişkiler için RimWorld, diplomasi için Europa Universalis IV, zor kararlar için Frostpunk ve topluluk çatışmaları için The Walking Dead bulunur. Dünya, karakterler ve görsel varlıklar özgün tasarlanır.

<a id="gelistirme"></a>
## 11. Teknik yapı ve geliştirme planı

### Mevcut dosyalar

| Dosya | Sorumluluk |
|---|---|
| `index.html` | Sayfa, kontroller, Canvas ve betiklerin yüklenme sırası |
| `game/rules.js` | Başlangıç durumu, zaman, hareket, ateş, hasar, ikmal ve görev sonucu |
| `game/view.js` | Klavye, fare, çizim, arayüz ve animasyon döngüsü |
| `GOAL.md` | Bir sonraki Duo turunun dar kapsamlı görevi ve ortak kod sözleşmesi |
| `TASARIM.md` | Kısa tasarım özeti |
| `KURULUM.md` | Prototipi mevcut Duo projesine taşıma notları |
| `README.md` | Kapsamlı referans, oynama ve geliştirme rehberi |

`duo.py`, `setup.sh` ve `test.sh` mevcut Duo altyapısına aittir. Ashes-Duo oyun paketinde bulunmazlar. Oyun manuel geliştirme ve oynama için bu araçlara bağlı değildir.

**Kod sözleşmesi:** Önce `rules.js`, sonra `view.js` klasik betik olarak yüklenir. `start()` yeni durum oluşturur. `step(s, a)` mevcut durumu yerinde günceller. Hareket için `{type: 'move', x, y}`, zaman için `{type: 'tick', dt}`, ateş ve duraklatma için `fire` ve `pause` türleri kullanılır. `dt` saniye cinsindendir. Görünüm katmanı yeniden başlatırken `start()` çağırır. Eski Kıyı Konseyi demosundaki tur ve hasat kuralları bu prototipe uygulanmaz.

### Motor ve mimari

v0.1, HTML Canvas ve JavaScript kullanır. Kalıcı motor için **Godot + C#** öne çıkan öneridir. Unity de değerlendirilmiştir. Karar henüz verilmedi. Motor denemesinde aynı küçük sahnenin macOS ve Windows üzerinde çalışması, piksel netliği, kalabalık hareketi ve ekip iş akışı karşılaştırılmalıdır.

- Dünya simülasyonu, oyuncu komutları ve görüntüleme ayrı tutulmalı. Çok oyunculu mod ileride planlanıyor. Eşzamanlama ve zaman kontrolünün nasıl çalışacağı açık.
- Parçalar hâlinde yüklenen harita, hiyerarşik yol bulma ve kalabalıklar için akış alanları araştırılacak.
- Uzak sürülerin toplu simülasyondan bireysel simülasyona geçişinde toplam nüfus ve hareket yönü korunmalı.
- Çevre çizimleri için sprite tabanlı üretim, karakterler için önceden çizilmiş veya render edilmiş kareler ile pixel art görünümlü 3D modeller denenebilir.
- Motor değişiminde Duo’nun izlediği dosyalar, bağlama giren dosyalar ve görev tanımları da güncellenmeli.

### Önerilen kilometre taşları

Sıra bir geliştirme önerisidir. Tarih veya yayın taahhüdü içermez.

| Sürüm | Odak | Başarı ölçütü |
|---|---|---|
| v0.1 | Son İkmal | İki sandık alınıp karavana dönülebiliyor. Mantık testi geçti. |
| v0.2 | Mobil hastane | Yaralı manga tek kullanımlık tıbbi stokla tedavi edilebiliyor. |
| v0.3 | Motor denemesi ve seçim | Küçük görev iki işletim sisteminde yeniden oynanabiliyor. |
| v0.4 | İzometrik dünya | Kamera, engeller ve yol bulma birlikte çalışıyor. |
| v0.5 | RTS kontrolü | Tek asker ve manga bağımsız seçilip yönlendirilebiliyor. |
| v0.6 | Sürü ve savaş | Beş asker ve 50 zombilik denemede ses, konum ve geri çekilme anlamlı seçimler yaratıyor. |
| v0.7 | Üretim ve lojistik | Bir ikmal seferinin sonucu üs veya konvoy stoklarına yansıyor. |
| v0.8 | Komutan ve nüfus | Atamalar, görev bonusları ve kalıcı kayıplar takip edilebiliyor. |
| v0.9 | AI toplulukları | Bir komşu kendi ihtiyacına göre üretim, ticaret veya sefer kararı alıyor. |
| 1.0 Alpha | İlk bütünleşik kampanya | Seçilen başlangıçtan bir oyun sonuna kadar oynanabiliyor. |

İlk kapsamlı oynanış denemesi için 30–60 dakikalık bir oturum hedeflenir. Tek harita, yaklaşık 10 başlangıç üyesi, 3 AI topluluğu, 2.000 zombi, 5 kaynak ve 8 yapı ilk kapsam tahminleridir. Keşif, gece-gündüz, temel ticaret, diplomasi, kayıt ve yükleme bu aşamada birlikte denenir. Bunlar v0.1’in özellikleri değildir.

### Sıradaki iş · v0.2 mobil hastane

`GOAL.md` kapsamındaki kabul kontrolleri aşağıdadır.

- [ ] Karavanın yanında ayrı, seçilebilir bir ambulans görünür.
- [ ] Yaralı manga menzilde kesintisiz üç saniye kalırsa bir tıbbi stok kullanılır.
- [ ] Hayattaki üyelerin her biri en fazla 100 cana kadar 40 can kazanır. Ölenler geri gelmez.
- [ ] Tam sağlıklı manga stok tüketmez. Menzilden çıkıldığında sayaç sıfırlanır.
- [ ] Kalan süre, stok ve tedavi durumu haritada okunur. İkinci kullanım yapılamaz.
- [ ] Yeniden başlatma stoğu yeniler. İki sandık ve karavana dönüş koşulu korunur.

<a id="duo"></a>
## 12. Duo ile ortak geliştirme

**Ön koşul:** İki geliştiricinin aynı GitHub deposuna erişimi, yerel Git ve Python kurulumu, kendi rolüne ait CLI oturumu ve mevcut `duo.py` dosyası olmalı. Oyunu sadece oynamak isteyenler bu bölümü atlayabilir.

### Eski demodan geçiş

1. Açık bir Duo turu varsa önce o turun durumunu kontrol edin. `git status` ile yerel değişiklikleri inceleyin ve saklayın. İki bilgisayardan yalnızca biri ilk aktarımı yapsın.
2. Depo kökünde temiz çalışma ağacıyla aşağıdaki komutları çalıştırın.

```bash
git switch main
git pull --ff-only
git switch -c ashes-01
```

3. Arşivdeki oyun dosyalarını aynı göreli yollarla kopyalayın. Bu README’yi depo köküne koyun. Eski demo dosyaları bu dalda değişir. Mevcut `duo.py`, kurulum, test ve Git yapılandırmanızı koruyun.
4. `index.html` dosyasını açıp görevi deneyin. Değişen dosyaları kontrol edin.

```bash
git add README.md GOAL.md TASARIM.md KURULUM.md index.html game/rules.js game/view.js
git diff --cached --stat
git diff --cached
```

5. İnceleme tamamlandığında dalı paylaşın.

```bash
git commit -m "Add Ashes of Order supply run prototype and design guide"
git push -u origin ashes-01
```

GitHub’da `ashes-01` dalını inceleyip `main` ile birleştirin. Duo yeni tur için `origin/main` tabanını kullanır. İki bilgisayarda da güncel `main` dalına geçin.

```bash
git switch main
git pull --ff-only
git status
```

### Mobil hastane turu

İki kişi aynı yeni tur adını kullanır. `ashes-02` önceden kullanıldıysa ikiniz de farklı ve ortak bir ad seçin.

**Yağız · macOS · Codex**

```bash
cd ~/Downloads/Duo
python3 duo.py codex ashes-02
```

**İkinci geliştirici · Windows PowerShell · Claude**  
Terminali kendi Duo depo klasörünüzde açın.

```powershell
py duo.py claude ashes-02
```

Codex planı ve `game/rules.js` değişikliklerini, Claude `game/view.js` değişikliklerini üstlenir. İki terminali açık tutun. Modeller birbirlerinin değişikliklerini inceler. Tur tamamlandığında önizleme dalındaki farkı ve oynanışı insan gözüyle kontrol edin. Düzeltmeler ikinci bir otomatik incelemeden geçmeyebilir.

**Bağlam sınırı:** İncelenen Duo betiği `GOAL.md`, `index.html`, iki JS dosyası ve önceki tur notlarını okur. README ve TASARIM dosyaları otomatik olarak modele aktarılmaz. Bu nedenle her yeni turun hedefini, arayüz sözleşmesini ve kabul koşullarını `GOAL.md` içine taşıyın. Proje bağlamına anahtar, parola ve özel bilgi eklemeyin.

**Kontrol:** `bash test.sh` mevcut Duo kurulumunda iki geçici Git kopyasıyla koordinasyonu sınar. Oynanış, gerçek model bağlantısı veya Windows uyumluluğu için ayrı doğrulama gerekir. Her turda iki işletim sisteminde hareket, ateş, duraklatma, yeniden başlatma, zafer ve yenilgiyi tekrar deneyin.

---

**Belge bakımı:** Çalışan bir özellik doğrulandığında ilk bölüme ekleyin. Denge değerleri değiştiğinde ilgili tabloyu güncelleyin. Bir sonraki küçük işi `GOAL.md` içinde tutun.
