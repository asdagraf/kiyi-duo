# v0.11.1 · Dünya, simülasyon ve zaman

Godot 4.8 .NET, C#, net10.0, Forward+, 1280×720. Aktif giriş [County.tscn](../godot/scenes/County.tscn), arena ve ortak sahne [Main.tscn](../godot/scenes/Main.tscn). [README](../README.md) dosya haritası ve çalıştırma komutlarını, [HANDOFF](../HANDOFF.md) son ölçümleri içerir.

## Redwood County

- [CountyGenerator](../godot/scripts/world/CountyGenerator.cs) tohumdan arazi, su, tarla, bölge, yol, parsel, yapı ve çevre ayrıntılarını üretir. Merkezler bir bölgesel şablon çevresinde değişir. İki bağlantı taraması yol ağını doğrular ve erişilemeyen cepleri rota hedeflerinden çıkarır.
- [County](../godot/scripts/world/County.cs) tüm haritayı bellekte tutar. Karo başına beş bayt kullanır (`Tiles`, `Zones`, `Marks`, `Blocked`, `Paths`). 32×32 parçalar yapı indekslerini, yol parçalarını ve dekor kayıtlarını tutar. Planlardan kat, giriş, hasar, yön ve görünüm türetilir. Tekil karo ve dekor düğümleri yoktur.
- [CountyView](../godot/scripts/world/CountyView.cs) görünür alanı ters projeksiyonla seçer. En çok 64 zemin dokusu ve tür, varyasyon, yön başına bir piksel çizimi saklar. Atlas ve mini harita aynı üstten görünümü kullanır. Birimler duvar kenarlarına göre sıralanır, örten yapılar ve ağaçlar saydamlaşır.
- [CountyPaths](../godot/scripts/world/CountyPaths.cs) komşuları gerektiğinde hesaplar. Ağırlıklı A* yolları tercih eder ve çapraz köşeleri kesmez. En kısa yol garantisi yoktur. İki tamsayı dizisi rota çağrıları arasında paylaşılır. Arama tek iş parçacığında çalışır.
- Battle yalnız arenada AdvanceArena çağırır. Açık dünyada dalga ikmali ve otomatik zombi doğuşu yoktur. Geliştirici ışınlaması oyun akarken doğrudan durum değiştirir ve tekrar kaydının kapsamı dışındadır.

### Yollar, parseller ve çizim

- [RoadLine](../godot/scripts/world/Roads.cs) yol eksenini, uzunluğunu, genişliğini ve sınıfını kesişen parçalarla paylaşır. Karolar geçişi tanımlar. `Stripe` yalnız pist içindir. `RoadPaint` zemin dokusu hazırlanırken dünya koordinatını eksene izdüşürür. Böylece parça değişince merkez ve çizgi aralıkları sıfırlanmaz. Birleşimlerde komşu yolların genişliği kavşak içindeki boyayı sınırlar.
- `CountyView` düz ve tekrar eden yol desenlerinden en fazla 1.024 tanesini saklar. Viraj ve kavşak örnekleri yerel geometriye göre çizilir. Su ve bitki geçişleri de zemin dokusuna işlenir.
- [LotAccess](../godot/scripts/world/LotAccess.cs) kapıdan başlayarak 24 karo yarıçaplı kare içinde yola genişlik öncelikli arama yapar. Bağlanamayan yapıyı üretici reddeder. `Paths` yön bitlerini ve araç girişi bilgisini saklar. Sonraki bina ve dekorlar girişleri boş bırakır.
- [Architecture](../godot/scripts/world/Architecture.cs), [Vegetation](../godot/scripts/world/Vegetation.cs) ve [Scenery](../godot/scripts/world/Scenery.cs) görsel varyasyonları üretir. Çıkmalar ve kanatlar dikdörtgen yapı ayak izi içinde çizilir. Enkaz ve tahliye sahneleri dekor kaydıdır. Araç ve sandık yüzleri büyük koordinatlarda hassasiyet kaybını azaltmak için göreli alan denetiminden sonra doğrudan dörtgen olarak çizilir.

## Bir görüntü karesi

1. [Main](../godot/scripts/Main.cs) ve [TimeHud](../godot/scripts/TimeHud.cs) tuşları ve düğmeleri işler. Fare hedefi kamera dönüşümünün tersi ve IsoMath ile dünya koordinatına çevrilir. Sol tık ve kutu seçimi [UnitSelection](../godot/scripts/UnitSelection.cs) içinde kararlı Soldier.Id kümesi ve ambulans bayrağı olarak tutulur. Seçim simülasyona girmez. [PointerOrders](../godot/scripts/PointerOrders.cs) sağ tık basış ve sürüklemesini izler, basış anındaki kimliklerin kopyasıyla MoveUnits (ve sürücülü ambulans seçiliyse Drive/Steer) emri kuyruğa koyar. Böylece tekrar oynatma seçim durumuna bağlı kalmaz. Duraklatmada son konum bırakıldığında veya devam edilirken tek emir olur. Z basılıyken sol sürükleme yalnızca kamerayı kaydırır. Geliştirici Z konum gezmesi yalnızca 400 ms altı ve sürüklemesiz basışın bırakılmasında çalışır.
2. Main monoton Godot saatinden geçen gerçek süreyi alır. [SimulationClock](../godot/scripts/SimulationClock.cs) bu süreyi adım biriminde biriktirir. Godot Engine.TimeScale değiştirilmez. Kamera ve arayüz hız çarpanından bağımsızdır.
3. Her tam adım için [Battle.Step](../godot/scripts/Battle.cs) çağrılır. Önce tick numarası artar ve önceki olaylar temizlenir. Sonra [CommandQueue](../godot/scripts/CommandQueue.cs) o numaralı emirleri giriş sırasıyla uygular. Hareketten önce birim ve araç konumları çizim için saklanır.
4. Ambulans, çarpma, binme, askerler, zombi takibi, ayrışma, ateş, bombalar, ölü zombiler, tedavi, arena, sandıklar ve kayıplar işlenir. Main her adımın olaylarını bir sonraki adım başlamadan Effects ve SynthAudio’ya verir. Böylece ilk adımda üretilen GrenadeThrown aynı karedeki diğer adımlarda kaybolmaz.
5. Main HUD ve görsel efektleri günceller. Birim ve araçların önceki ve güncel konumu kalan adım kesriyle çizimde harmanlanır. Simülasyon bu ara konumu okumaz. Mini harita son simülasyon durumunu gösterir. Kamera ve çizim taktiksel duraklatmada çalışır.

## Saat sözleşmesi

| Durum | Davranış |
|---|---|
| Normal | Her dünya adımında dt = 1/60 sn. Oyun süresi Tick / 60. Hızlar 60, 120, 240 ve 480 adım/gerçek saniye hedefler. |
| Kesirli süre | Krediye gerçek saniye × 60 × hız eklenir. Adım kesri hız değişiminde korunur. |
| Uzun kare | Kare başına en fazla 32 adım işlenir. Sonraki kareye en fazla 480 tam adım ve kesir devreder. Yetişene kadar görsel ara değer 1 ile sınırlanır. |
| Sınır aşımı | Fazla gerçek süre tam adım karşılığıyla DiscardedTicks’e eklenir ve HUD ile günlükte gösterilir. Tick numaraları sıçramaz. Emir atlanmaz. Sürekli aşırı yükte oyun gerçek zamandan geri kalır. 8× için kuramsal alt sınır 15 FPS’dir. |
| Taktiksel duraklatma | Birikmiş süre ve kesir donar. Yeni süre eklenmez. Emir kabul edilir. Seçili hız korunur veya oyuncu tarafından değiştirilebilir. |
| Menü | Taktiksel durumu saklar. Dünya emirlerini ve hız değişimini engeller. Menü kapandığında önceki duruma döner. |
| Yenilgi ve R | Son askerin ölümü Step sonucunu false yapar. Aynı karede yeni adım çalışmaz. Gelecek emirler temizlenir. R ana sahneyi, saati ve kuyruğu yeniden kurar. |

Örneğin 8× hızda iki saniyelik gecikme 960 adım eder. İlk karede 32 işlenir, 480 bekler ve 448 adımlık süre kırpılır. Test bunu ve kırpma sonrasında 40. adım emrinin çalıştığını sınar.

## Tekrarlanabilirlik

`Battle.Queue(order, atTick)` bir sonraki veya ileri tarihli adıma emir koyar. Geçmiş numaralar reddedilir. Aynı adımda önce E sonra sürüş verilirse anında binen sürücü sürüşü yapabilir. Uzağa yürüyen asker henüz süremez. Son geçerli rota öncekinin yerini alır. Hedef işaretleri bir emir isteğidir. Bomba menzili o andaki atıcıya göre gösterilir ve emir uygulanırken tekrar hesaplanır.

`-- --seed=42 --speed=2` ile başlangıç tekrarlanabilir. Varsayılan tohum açılışta üretilir ve günlüğe yazılır. Battle kendi System.Random örneğine sahiptir. Görsel ve işitsel çeşitlilik ayrı tohumlu akışlar kullanır. Görsel seyrelme, ses sürücüsü veya kamera hareketi simülasyon akışını tüketmez.

[SimulationTests](../godot/tests/SimulationTests.cs) 48 saniyelik emir dizisinde her adımın konumlarını, rotalarını, canlarını, hız ve stok değerlerini, dalga ve nesne durumlarını, olay sırası ve alanlarını ikili olarak karşılaştırır. Bu denetim aynı program ve çalışma ortamındaki tekrar içindir. Her işletim sistemi ve motor sürümü arasında aynı kayan nokta sonucunu garanti etmez. Kayıt biçimi, kalıcı birim kimlikleri ve ağ protokolü henüz yok.

## Çatışma ve sunum sınırları

- [WorldMap](../godot/scripts/WorldMap.cs) arenada 24×24 kare, sekiz engel tanımı, Godot AStarGrid2D ve görüş örneklemesi içerir. Zombi yoluna ilk hücrenin merkezi eklenmez. Arka zombi iterken öncünün geri yürüyüp kilitlenmesi böyle önlenir. Duvar köşesini kesmeyen ilk A* komşusu kullanılır.
- Sürücü dışarıda asker varken hedef alınmaz. Dışarıda yaşayan asker kalmazsa zombi ambulansın konumuna ilerler. Gövde yarıçapı artı saldırı menzilinin yarısı içinde sürücüye normal yakın dövüş hasarını verir. Sürücü ölünce araç durur. Araç için ayrı can sistemi eklenmedi.
- [WaveDirector.AdvanceArena](../godot/scripts/Waves.cs) dalga geçişi, otomatik tedavi takviyesi ve sandık düşüşünü bir araya getirir. Arena hâlâ Battle içindeki doğum ve HUD içindeki dalga verilerine bağlıdır. Kalıcı dünya geçişinde bu bağlantılar da değişecek.
- Ses akışı ilk atıştan önce hazırlanır. Aynı ses türü gerçek zamanda 30 ms, isabet ve ölüm 55 ms aralıkla sınırlandırılır. Aynı anda en fazla 16 ses, 256 kıvılcım, 32 halka ve 30 iz tutulur. Önemli bomba olayları ayrı ses türleridir. Penceresiz Dummy sürücüsünde oynatıcı açılmaz.
- Normal pencere kapanışında oynatıcı durur ve miksin tamamlanması için 150 ms tanınır. Sahne çıkışında ses referansları bırakılır. Motorun grafik modundaki zorunlu `--quit-after` çıkışı pencere kapanış yolunu atlayabilir. [RenderBenchmark](../godot/tests/RenderBenchmark.cs) normal pencere kapanışını kullanır.

## Ölçek sınırları

Ayrışma her adımda Z(Z−1)/2 çift tarar. 40 zombi için 780, 1.000 için teorik 499.500 karşılaştırmadır. Hedef arama, saçma ve görüş sorguları ek tarama gerektirir. Rotalar genellikle 0,5–0,9 saniyede yenilenir. Dört kişilik slot araması en çok 24 permütasyonu dener.

Arenada zemin, binalar, sıralama ve mini harita her kare yenilenir. 576 karo ve 40 aktif zombi sınırıyla ölçülen sonuçları açık dünyaya genellememek gerekir. Bir sonraki ölçek deneyi yakınlık dizinini, rota bütçesini, çizilen bölgeyi ve kare başına bellek tahsisini ayrı ölçmelidir.
