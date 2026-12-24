# v0.13 · Dünya, nüfus, zombi zekâsı, simülasyon ve zaman

Godot 4.8 .NET, C#, net10.0, Forward+, 1280×720. Aktif giriş [County.tscn](../godot/scenes/County.tscn), arena ve ortak sahne [Main.tscn](../godot/scenes/Main.tscn). [README](../README.md) dosya haritası ve çalıştırma komutlarını, [HANDOFF](../HANDOFF.md) son ölçümleri içerir.

## Redwood County

- [CountyGenerator](../godot/scripts/world/CountyGenerator.cs) tohumdan arazi, su, tarla, bölge, yol, parsel, yapı ve çevre ayrıntılarını üretir. Merkezler bir bölgesel şablon çevresinde değişir. İki bağlantı taraması yol ağını doğrular ve erişilemeyen cepleri rota hedeflerinden çıkarır.
- [County](../godot/scripts/world/County.cs) tüm haritayı bellekte tutar. Karo başına beş bayt kullanır (`Tiles`, `Zones`, `Marks`, `Blocked`, `Paths`). 32×32 parçalar yapı indekslerini, yol parçalarını ve dekor kayıtlarını tutar. Planlardan kat, giriş, hasar, yön ve görünüm türetilir. Tekil karo ve dekor düğümleri yoktur.
- [CountyView](../godot/scripts/world/CountyView.cs) görünür alanı ters projeksiyonla seçer. En çok 64 zemin dokusu ve tür, varyasyon, yön başına bir piksel çizimi saklar. Atlas ve mini harita aynı üstten görünümü kullanır. Birimler duvar kenarlarına göre sıralanır, dışarıdaki askerleri ve araçları (`Battle.Vehicles`) örten yapılar ve ağaçlar saydamlaşır (`CountyView.Hides`).
- [CountyPaths](../godot/scripts/world/CountyPaths.cs) komşuları gerektiğinde hesaplar. Ağırlıklı A* yolları tercih eder ve çapraz köşeleri kesmez. En kısa yol garantisi yoktur. İki tamsayı dizisi rota çağrıları arasında paylaşılır. Arama tek iş parçacığında çalışır.
- Battle yalnız arenada AdvanceArena çağırır. Açık dünyada dalga ikmali ve otomatik zombi doğuşu yoktur. Geliştirici ışınlaması oyun akarken doğrudan durum değiştirir ve tekrar kaydının kapsamı dışındadır.

### Kalıcı zombi nüfusu (v0.12)

- [ZombiePopulation](../godot/scripts/ZombiePopulation.cs) tohumdan (`seed * 7919 + 0x5EED` ile ayrı akış) üretilir. Toplam 5.000–10.000 arasında seçilir. Karo ağırlığı bölgeye göre verilir: Downtown ve Medical 6, Suburb 2,5, Village 2,2, Industry ve Military 1,8, Airport 1,2, Farm 0,45, Prairie 0,35, Lake 0,25, Forest 0,2. Yol, otopark ve kaldırım ×1,3. AVM, hastane, klinik, market ve terminal parselinin 8 karo çevresi ×3. Su ve `Blocked` karolar ile başlangıç ve ambulansın 40 karo çevresi sıfırdır. Kümülatif dizide ikili aramayla örneklenir. Tür payları v0.19’dan beri karoya göre değişir (aşağıda). Bu sayılar teknik varsayılandır, tür dağılımı kararlarda açık konudur.
- Kayıtlar kimlik dizinli dizilerdedir (konum, can, tür, yön, katman). 16×16 karoluk kovalar (64×64) kimlik listeleri tutar. Sorgu yalnızca örtüşen kovaları tarar, sonuç kimliğe göre sıralanır.
- Katmanlar canlı askerlere ve sürülen ambulansa en kısa uzaklıkla belirlenir. Active: 20 karoda girer, 26 karoda çıkar, en çok 160, `Battle.Zombies` içinde mevcut çatışma koduyla tam simülasyon. Roaming: 48 karoda girer, 56 karoda çıkar. Gövdesi vardır ama çatışmaya girmez, her adım doğrusal yürür, 12 adımda bir (kimliğe göre kaydırılmış) yön veya bekleme kararı verir ve kovasını günceller. Dormant: yalnızca kayıt. Geçişler 15 adımda bir (0,25 sn) kimlik ve uzaklık sırasıyla yapılır. Battle.Step, PreviousPosition kaydından sonra `Population.Step` çağırır.
- Tam simülasyonda ölen zombi `RemoveDeadZombies` içinde nüfustan silinir. Açık dünyada doğum yoktur. Arena `Population == null` ile eski dalga yolunu kullanır.
- Main yalnızca görünüm alanındaki Active ve Roaming gövdeleri çizer. Mini harita Roaming zombileri soluk gösterir. Geliştirici paneli katman sayılarını ve `Battle.Step` süresini (üstel ortalama ve 2 sn tepe) yazar.
- Ölçek: tam simülasyon üst sınırı ayrışmayı 160²/2 ≈ 12.800 çiftle sınırlar. Uyuyan nüfus adım başına maliyet üretmez. Algı ve ses v0.13’te eklendi. Sürü davranışı açık.

### Zombi zekâsı (v0.13)

- [ZombieSenses](../godot/scripts/ZombieSenses.cs) Battle’ın parçalı sınıfıdır. `UpdateZombies` fırlatmadan sonra açık dünyada (`Map.County != null`) `UpdateMind` çağırır. Arenada eski en yakın asker takibi aynen çalışır; ortak yaklaşma ve yakın dövüş `Engage` içindedir. Arena izleri bu yüzden değişmedi.
- Algı 6 adımda bir (10 Hz), kimlik ile kaydırılarak yapılır. `Sees`: 1,75 karo içinde yön bakılmaz; ötesinde türe göre menzil (Normal 11, Runner 13, Tank 9 karo) ve 140° koni. Her iki durumda `WorldMap.ClearSight` gerekir. Bu Amanatides–Woo ızgara DDA’sıdır: geçilen her karo sırayla denetlenir, başlangıç ve bitiş karosu sayılmaz. `BlocksSight` bina ve engelde doğru, suda yanlıştır. Eski örneklemeli `LineOfSight` asker ateşi ve arena için korunur.
- Durumlar: Wander evin (`Home`) 4 karo çevresinde düz görüşlü noktalara %30 hızla yürür, 3–6 sn’de bir yeni nokta seçer. Investigate hedefe (`Goal`) %75 hızla gider (2,5 karo içinde ve görüş açıksa düz, değilse A* ve 1,2–1,8 sn yeniden rota). Vardığında 3 sn döner, sonra Wander. 25 sn’de varamazsa vazgeçer. Chase hedefi `Engage` ile tam hızla izler. Hedef 60 adım (1 sn) görülmezse son görülen konum araştırılır. Dışarıda asker varken görülen sürücülü ambulans araştırma hedefi olur, sürücü yalnız dışarıda asker kalmayınca hedeflenir.
- Ses: `MakeNoise` atış olayında role göre (pompalı 20, piyade 24, keskin nişancı 30 karo), patlamada 48 karo ve sürücülü hareketli ambulansta 30 adımda bir 10 karo yarıçap üretir. Oranlar tasarım belgesindeki araç < tüfek < patlama önerisini izler. Nüfus varsa ızgara sorgusu, yoksa aktif liste taranır. Takipteki zombi sesle hedef değiştirmez. Uyuyan zombi etkilenmez. Seyrek zombi `Mind != Wander` iken hedefe düz yürür, varınca veya süre dolunca gezinmeye döner. Aktife geçerken durumunu korur, seyreğe inen takipçi araştırmaya geçer.
- Rastgelelik kimlik, adım ve tuzdan türetilen durumsuz bir karma ile üretilir. Paylaşılan akış tüketilmez; sıra farkı sonucu değiştirmez. Ses ve durum geçişleri aynı adım sırasında uygulanır, böylece tekrar oynatma aynı kalır.

### Araçlar ve mürettebat

- [Vehicle](../godot/scripts/Vehicle.cs) ortak tabandır: `Capacity = 4`, `Crew` (ilki sürücü), `Speed`, `Turn`, `Length`, `Width`, `Body` ve rota izleme. `Battle.Vehicles` sırası kararlıdır (0 ambulans, 1 açık dünya Jeep’i). Seçim ve emirler bu kimliği taşır. Mürettebat `Soldiers` listesinden çıkar, `Soldier.Riding` aracını gösterir ve her adım aracın konumunu alır. Biniş için yürüyen asker `BoardTarget` taşır ve manga emirlerine katılmaz.
- Emirler: `ToggleBoard` arenadaki eski tek sürücü akışıdır. `Board(soldiers, vehicles)` önce seçili mürettebatlı araçları boşaltır; yoksa askerleri kimlik sırasıyla en yakın boş koltuğa (yürüyenler de koltuk sayar) bindirir. `Drive`/`Steer` `Vehicles` kimlik listesi taşır, null ise ambulans.
- Hareket, gövde itmesi, çarpma hasarı, sandık alma, motor sesi ve ölü mürettebat temizliği her araç için döngüde çalışır. Zombiler dışarıda asker yokken en yakın mürettebatlı aracın sürücüsünü hedefler. Hızlar: yürüme 120, ambulans 155, Jeep 168.
- Arenada (ve v0.20’ye kadar açık dünyada) ambulans içi tedavi `HealStation.UpdateHealing` içindedir: `Crew.Count >= (Moving ? 3 : 2)` ve stok varsa eksik canı en fazla olan (eşitlikte küçük kimlik) tek mürettebat 25 HP/sn iyileşir. `CrewHealing` ve `Patient` sunuma gider. Dışarıdaki alan tedavisi değişmedi; arena izleri bu yüzden aynı.

### Kişisel envanter ve saha tıbbı (v0.21)

- [ItemCatalog](../godot/scripts/ItemCatalog.cs) çanta eşyalarının tek tanım yeridir: ad, `Size` (birim), ikmal kutusu ve kutudaki adet. Yeni eşya `ItemKind` değeri ve bir satırdır; toplama, aktarım, taşma, kayıt ve panel tabloyu gezer. Eşyanın kullanım emri, kutu görseli ve haritaya dağıtımı ayrıca yazılır. Sıra kaydın parçasıdır, yeni eşya sona eklenir; eski kayıttaki kısa dizi 0 ile tamamlanır.
- `Soldier.Items` ([Inventory](../godot/scripts/Inventory.cs)) tür başına sayaç tutar. Sınır ortaktır: `Capacity` 10 birim, `Used`, `Free` ve `Room(kind)` = boş birim / eşya boyutu. Mermi (`ItemKind.Ammo`) çantada değil, `Soldier.Ammo` içindedir. `GrenadeStock` artık yaşayan askerlerin toplamından hesaplanır, arenada -1 kalır (`_limitedGrenades`).
- `Collect`, noktaya 1,75 karodaki yeri olan en yakın askeri (eşitlikte küçük kimlik) seçer; ikmal kutuları ve `GearBag` aynı işlevi kullanır. `LootCache.Amount` yarım kutuyu tutar. `DropGear` ölüler listelerden silinmeden hemen önce çalışır.
- Bomba, tahkimat ve kit emirleri asker kimliklerini taşır. Kimliksiz bomba emri (arena ve eski kayıtlardaki bekleyen emir) bütün mangayı kullanır. Bekleyen kurma emirleri `CheckFort` içinde `reserved` ile düşülür.
- [GearTransfer](../godot/scripts/GearTransfer.cs) `CheckTransfer` hem panelin hem `Transfer` emrinin denetimidir. `OrderKind.GiveItem` iki kimlik (`Units`) ve `ItemKind` (`Value`) taşır; kuyrukla birlikte kaydedilir, koşullar uygulandığı adımda yeniden denetlenir.
- `CollectAmmo` mermi kutusunu yüzde biriminde (`LootCache.FullLoad` 100 = bir askerin tam yükü) harcar; böylece kalan, sınıftan bağımsız kullanılır. `SpillOverflow` yüklemede çantaya sığmayanı `GearBag` yapar; askerde kalanlar tanım sırasıyla (kit, bomba, barikat, mayın) yerleşir.
- [InventoryPanel](../godot/scripts/InventoryPanel.cs) yalnızca okur. Çantadakiler sabit yükseklikte bir `ScrollContainer` içindedir (tekerlek adımı bir satır); üst bilgi ve mermi dışarıdadır. İkonlar [ItemIcons](../godot/scripts/ItemIcons.cs) içinde 14×14 harf çizimidir, `ItemDef.Icon` ile bağlanır ve panelde bir kez dokuya çevrilir. Veren asker sunum durumudur (`Main._giver`), kaydedilmez. `PendingGifts` kuyruktaki aktarımların net etkisini hesaplar; duraklatmada sayılar ve düğmeler buna göre çizilir.
- [GearDrag](../godot/scripts/GearDrag.cs) `GearRow._GetDragData` (veren, eşya) çiftini taşır, `GearCard._CanDropData` ve `_DropData` hedeftir; → düğmeleri sürüklemeyi karta iletir. Vurgu, düğme ve bırakma aynı `Main.CheckGift` denetimini ve `GiveItem` emrini kullanır; simülasyona yeni kural eklenmez. Karta tıklama fare bırakılınca işlenir, böylece sürükleme seçim sayılmaz.
- [FieldMedicine](../godot/scripts/FieldMedicine.cs) `PlanMedkits` hem emir hem HUD uyarısı içindir: önce yaralılar kendini, sonra tam canlılar en yaralı komşuyu; bir hastaya tek kit. Tedavi `TreatLeft` ile adımlara yayılır.
- Açık dünya `HealStation.UpdateFieldHealing`, arena eski `UpdateHealing` kullanır. Rastgele akış kullanılmaz.
- `CacheKind.Medkit` ayrı akışla (`0x3ED1`) listenin sonuna eklenir. Kayıt `schemaVersion` 5: `items`, `treatLeft`, `medkitReady`, `bags`, `lootLeft`. Şema 1–4 `RestoreInventories` içinde dağıtılır. `tests/fixtures/save_v020.json` v0.20 koduyla yazılmış gerçek kayıttır.

### Savunma ve tahkimat (v0.20)

- [Fortifications](../godot/scripts/Fortifications.cs) barikat ve mayınları `Battle` içinde tutar; haritaya (`County.Blocked`) yazmaz. Bu yüzden `LineOfSight` ve `ClearSight` barikatı görmez: alçak siper buradan gelir. Hareket ve rota barikatı ayrıca denetler.
- Asker, zombi ve araç merkezi `Passable` ile, itme ve fırlatma `Fits` ile barikat karosuna giremez. `CountyPaths.Find` barikat karosunu ek maliyetle geçilebilir sayar (zombi 240, asker ve araç 2000) ve köşesinden çapraz geçirmez. Sonlu maliyet hem “dolaş ya da kır” kararını verir hem kapalı geçitte bütün haritanın taranmasını önler.
- `HoldAtBarricade` barikata giren zombiyi geri alır; rotası o karodan geçiyorsa `Dps × BarricadeScale` hasar yazar, yalnızca itildiyse rotayı yeniler. Asker ve araç rotası (`UnitPath`) ilk barikatın önünde kesilir; yoldayken kurulan barikatta yeniden hesaplanır, saldırarak ilerleme korunur. Barikata tıklanırsa `OffBarricade` hedefi yakındaki boş karoya alır; dizilim, biniş ve iniş noktaları barikata düşmez. Yol kapalıysa biniş iptal olur.
- `UpdateMines` bombalardan sonra çalışır. Tetik `Battle.Zombies` ve seyrek katmandır; patlama uyuyanları uyandırıp hasar verir, seyrek ölüler `Population.Kill` ile hemen düşer. Paylaşılan rastgele akış kullanılmaz.
- `CheckFort` önizleme ve emir için ortaktır. `PlaceBarricade` / `PlaceMine` emirleri seçili asker kimliklerini taşır. [FortView](../godot/scripts/FortView.cs) modu, önizlemeyi ve çizimi tutar; mod simülasyona girmez.
- `CacheKind.Fort` ve `Mine` ayrı rastgele akışla listenin sonuna eklenir. Kayıt `schemaVersion` 4: `SaveForts` (şema 4’te ortak stok, barikat canı, mayının etkinleşme adımı). `tests/fixtures/save_v019.json` v0.19 koduyla yazılmış gerçek kayıttır.

### Özel zombiler (v0.19)

- [SpecialZombies](../godot/scripts/SpecialZombies.cs) açık dünya istatistiklerini ve payları tutar. Ağır, `ZombieKind.Tank` türünün açık dünya karşılığıdır; `Screamer` arenada hiç seçilmez. Arena `WaveDirector` değerlerini kullanır.
- `ZombieStats.RifleScale` (piyade hasarının geçen payı) ve `VehicleScale` (gövde ısırığı çarpanı) varsayılan 1’dir; yalnızca Ağır 0,5 ve 1,5 kullanır.
- Pay sırası: başlangıcın 96 karosu sakin → tehlikeli bina parselinin 8 karo çevresi → bölge. Tür, önceki sürümün çektiği aynı rastgele sayıdan seçilir; bu yüzden nüfus sayısı, konumlar ve kimlikler v0.18 ile aynıdır.
- `Battle.Scream`, `Herd`’i 12 karo ve 600 adım bekleme ile çağırır, `NoiseKind.Scream` kaydı ve `Scream` olayı üretir. Çığlıkçı yalnızca kendi beklemesine uyar: başka sürüye çekilse de hedefi görünce hemen bağırır. Yayılma, bağırmak için hedefi 10 karodan görme şartıyla sınırlıdır.
- Kayıt `schemaVersion` 3. Türler yazılmaz, tohumdan gelir. Sürüm 1–2 kaydı `LegacyKinds` ile yüklenir: eski türler (%20 / %8) ve dalga 1 istatistikleri; yeniden kaydedilince bayrak korunur. `tests/fixtures/save_v018.json` v0.18 koduyla yazılmış gerçek kayıttır.

### Sürü ve araç hayatta kalması (v0.18)

- `Battle.Herd` yalnızca `UpdateMind` içinde, `Perceive` bir hedef döndürüp durum Chase’e geçerken çağrılır. `Population.Query` ile 5 karodaki kimlikleri sırayla `Alert` eder (Investigate, Chase değil); uyuyan kayıt `ZombiePopulation.Wake` ile gövde alır. `Zombie.HerdReadyTick` hem çeken hem çekilen için 360 adım ileri alınır: bu süre içinde Chase’e geçen zombi yaymaz ve zincir tek halkada kesilir. `MakeNoise` sürü başlatmaz.
- [VehicleSurvival](../godot/scripts/VehicleSurvival.cs) yalnızca `OpenWorld` iken işler. `BurnFuel` çarpışma çözümünden sonra gerçek yer değiştirmeyi `FuelPerUnit` ile çarpar. `Immobile` bozuk veya yakıtsız aracın rotasını temizler, böylece diğer araç onu park etmiş sayıp dolaşır.
- Zombi araçtaki hedefe eriştiğinde `Engage` hasarın %35’ini gövdeye yazar; gövde 0 ise eski kural (sürücüye doğrudan hasar) geçerlidir. Çarpma başına aşınma şiddete göre 2–5 × zombi boyutu.
- `CacheKind.Fuel` ve `Repair`, [Loot](../godot/scripts/Loot.cs) içinde ayrı rastgele akışla ve listenin sonuna eklenir; önceki noktaların kimliği değişmez. `ServiceVehicle` 10 karodaki en düşük oranlı aracı seçer, 0 dönerse kutu kalır.
- Kayıt `schemaVersion` 2: `SaveVehicle.Hp/Fuel`, `SaveZombieBody.HerdReady`. JSON varsayılan değerleri atladığından gerçek 0 ile eksik alan sürüm numarasıyla ayrılır; sürüm 1’de araçlar dolu yüklenir.
- Olaylar: `VehicleHit`, `VehicleBroken`, `VehicleEmpty`. Çubuk, duman ve ünlem `DrawVehicleStatus` içinde, karanlık katmanının üstünde çizilir.

### Araçlar katı engel

- [VehicleCollision](../godot/scripts/VehicleCollision.cs) hareket için araçları `Body` yarıçaplı daire sayar; en kısa merkez mesafesi iki yarıçapın toplamıdır (45). `Battle.Step` her aracı sırayla hareket ettirir, `ResolveVehicleMove` sonucu diğer araçların güncel konumuna göre teğet boyunca kaydırır. Yeni yer yürünemezse veya çakışıyorsa araç önceki konumunda kalır.
- `RouteAround` duran araçları `PathObstacle` olarak `CountyPaths.Find`’a verir: daireye giren adımlar reddedilir, daire içindeki başlangıçtan yalnızca dışarı çıkılır. Emir verilirken ve temasta çağrılır. Hareketli araç engel sayılmaz, yolu kapatırsa temasta rota yenilenir. Hedef örtülüyse ya da yol yoksa düz rota izlenir ve temasta durulur.
- `Vehicle.BlockedTicks` ilerleyemeyen adımları sayar (30’da durur); negatif değer yol verme beklemesidir. İki araç da yoldaysa küçük sıra numaralı olan (ambulans) 90 adıma kadar bekler. Alan kayda yazılır, eski kayıtlarda 0 okunur; `schemaVersion` 1 kaldı. Eski kayıttaki çakışma, araç sürülürken sınırlı hızla açılır.
- `VehicleBlocks(a, b)` parçayı aracın yönlü dikdörtgen gövdesiyle sınar. Gövde `Body` dairesinin içinde kalacak kadar küçültülür, böylece yandaki birim içeride sayılmaz; uç noktayı içeren araç o hattı kesmez. `PickTarget`, `RayHit` (her saçma) ve `Sees` kullanır, bomba kullanmaz.
- `TeleportTo` ve `JeepCell` araçları ayrı karolara koyar. Arenada (`Map.County == null`) bunların hiçbiri çalışmaz.

### Kayıt ve yükleme (v0.17)

- [SaveGame](../godot/scripts/SaveGame.cs) `Battle.CreateOpenWorld(map, seed)` açık dünya başlangıcını kurar (Main de bunu kullanır). `Capture` → `SaveData`, `Restore(data)` yalnızca tohumdan yeni kurulmuş ve adım atmamış savaşa uygulanır; sonra `Tick` kayıttaki değerden devam eder. JSON `System.Text.Json` ile alanlar üzerinden, camelCase ve varsayılan değerler atlanarak yazılır; float değerler en kısa geri dönüşlü biçimde korunur.
- Belirleyici durum: askerler (dışarıdakiler liste sırasıyla, mürettebat koltuk sırasıyla, tüm zamanlayıcılar ve yol), araçlar (`CurrentSpeed` ve son sürüş hedefi dahil), manga emri iç alanları, bombalar, bekleyen emirler (adım, sıra numarası ve sonraki sıra), `DayNight` başlangıç saati.
- [SimRandom](../godot/scripts/SimRandom.cs) çekilen örnekleri sayar; yükleme akışı tohumdan kurup o kadar ilerletir. Battle ve nüfus bunu kullanır; sunum akışları (efekt, ses) kayda girmez.
- Nüfus: `_touched` uyanan veya ölen zombiyi işaretler. `Export` ölü kimlikleri, dokunulmuş yaşayanların kayıt dizilerini (konum, can, yön, yürüyor), seyrek ve aktif gövdeleri ve `Battle.Zombies` sırasını yazar. `Import` önce ilk katman geçişinin uyandırdıklarını uykuya döndürür, sonra deltayı uygular ve kovaları kayıt konumundan yeniden kurar.
- Dosya: `WriteAtomic` geçici `.tmp` dosyasına yazıp `File.Move(..., overwrite)` ile değiştirir. F9 kaydı okuyup sürümü denetler, sahneyi kayıttaki tohumla yeniden yükler ve `_Ready` içinde uygular; uygulanamazsa temiz başlangıç ve uyarı.
- Kayda girmeyen: arena dalgaları ve düşen sandıklar (arena kaydetmez), mermi izleri ve olaylar (sunum), seçim ve kamera, zaman hızı.

### Gece-gündüz döngüsü (v0.16)

- [DayCycle](../godot/scripts/DayCycle.cs) `Battle` parçasıdır. `UseDayNight(saat)` yalnızca açık dünyada çağrılır. `GameSeconds = başlangıç × 3600 + Tick × adım × (86400 / 720)`; `Hour`, `Day`, `Phase` ve `Darkness` (0–1, şafak ve alacakaranlıkta SmoothStep) bundan türetilir, durum tutulmaz. Arenada `DayNight` false: saat 12, karanlık 0.
- `Soldier.LightOn` ve `Vehicle.LightsOn` varsayılan açıktır. `LightActive` karanlık > 0, dışarıdaki canlı asker veya sürücülü araç şartı arar. `OrderKind.Lights` (L) seçili kimliklerin ışığını ayarlar.
- `Sees(z, p, lit)` menzili `VisionScale(lit)` ile çarpar: ışıksız hedef `Lerp(1, 0,6, karanlık)`, ışığı açık hedef bunun ve `Lerp(1, 1,15, karanlık)` büyüğü. Yakınlık algısı ve koni değişmez. `Perceive` askerlerde ve araçlarda `LightActive` geçirir.
- Sunum: `DrawNight` varlıklardan sonra, mermi izlerinden önce görünümü `NightTint` ile karartır, ardından koni çizer (`DrawBeam`: dünya uzayında tepe ve 7 noktalı yay, izometriğe çevrilip tepeye göre yerel koordinatta köşe renkli `DrawPolygon`). HUD’un zaman etiketi açık dünyada `Gün N · SS:DD · Evre` gösterir.

### Yağma ve ikmal (v0.15)

- [Loot](../godot/scripts/Loot.cs) `LootCaches.Generate(map, seed, clear)` bina listesini sırayla gezer. Her bina türünün (mermi, sağlık, bomba) olasılığı vardır, kapının bölgesi bunu çarpar (şehir merkezi 1,4, banliyö mermi 1,3, askerî 1,4, tarım / orman 0,7). 1’in üstü ikinci deneme demektir. Her deneme rastgele sayı tüketir, böylece sıra tohumla sabit kalır. Yer kapının 3 karo çevresindeki halkalardan seçilir: lot dışı, engel ve su değil, başlangıçtan 4 yönlü taşmayla ulaşılabilir, başlangıç noktalarına 10 karodan uzak, diğer noktalara en az 4 karo. Üretim ~35 ms.
- `Battle.UpdateLoot` her adımda açık noktaları kimlik sırasıyla tarar. Yalnız `Soldiers` (dışarıdaki askerler) toplar; araç mürettebatı bu listede olmadığı için toplayamaz. `ApplyLoot` 0 dönerse (mermiler veya envanter dolu) nokta kalır. Alınan nokta `Taken` olur ve `Open` listesinden çıkar; yeniden üretim yoktur. `LootPicked` olayı (tür, miktar) efekt, ses ve sunumdaki yazıyı besler.
- El bombası açık dünyada sınırlıdır (`UseLimitedGrenades`: toplam 2; v0.21’den beri kişisel envanterde); arena -1 ile sınırsız kalır, yalnızca bekleme süresi işler.
- Sunum: noktalar görünüm alanında derinlik listesine girer (tür 8) ve `FillPolygon` ile çizilir. `DrawLootHints` halkaları en üstte soluk çizer. Mini harita türleri renkli noktalarla gösterir.

### Taktik manga kontrolleri (v0.14)

- `Soldier` üç yeni durum taşır: `Stance` (FireAtWill / HoldFire), `Ammo` (-1 sınırsız) ve `AttackMove`. `CanFire = Stance == FireAtWill && Ammo != 0`. `UpdateFire` ateş edemeyen askeri atlar, bu yüzden Ateşi Tut ve boş şarjör olay, iz ve ses üretmez. Atışta `Ammo > 0` ise 1 azalır; pompalının saçmaları tek atıştır.
- Mermi yalnız açık dünyada açılır: Main `Battle.UseLimitedAmmo()` çağırır ve `RoleStats.StartAmmo` (90 / 32 / 24) atanır. Arena askerleri -1 ile başlar; `AttackMove` false olduğu için ek hedef araması da yapılmaz, arena izleri değişmedi.
- Emirler `CommandQueue` üzerinden gider: `SetStance(units, Value)`, `Stop(units, vehicles)` ve `AttackMove(units, target)`. `AttackMove`, `CommandUnits(..., attack: true)` ile aynı yolu ve slotları kullanır, sonra bayrağı koyar. Her yeni `RouteSoldier` bayrağı temizler. Adımda bayraklı asker `CanFire` ve `PickTarget` sonucu varsa yürümez; yolu bitince bayrak düşer.
- Sunum: F seçili askerlerin hepsi Ateşi Tut’taysa Serbest Ateş’e, değilse Ateşi Tut’a açık değer gönderir. A bir sonraki sol / sağ tıkı saldırı hedefi yapar (Esc iptal). Çift tık `UnitSelection.DoubleClick`, gruplar `AssignGroup` / `RecallGroup` ile seçimde kalır ve simülasyona girmez. `CameraController.CommandKeys` seçim varken A ve S yoklamasını kapatır.

### Yollar, parseller ve çizim

- [RoadLine](../godot/scripts/world/Roads.cs) yol eksenini, uzunluğunu, genişliğini ve sınıfını kesişen parçalarla paylaşır. Karolar geçişi tanımlar. `Stripe` yalnız pist içindir. `RoadPaint` zemin dokusu hazırlanırken dünya koordinatını eksene izdüşürür. Böylece parça değişince merkez ve çizgi aralıkları sıfırlanmaz. Birleşimlerde komşu yolların genişliği kavşak içindeki boyayı sınırlar.
- `CountyView` düz ve tekrar eden yol desenlerinden en fazla 1.024 tanesini saklar. Viraj ve kavşak örnekleri yerel geometriye göre çizilir. Su ve bitki geçişleri de zemin dokusuna işlenir.
- [LotAccess](../godot/scripts/world/LotAccess.cs) kapıdan başlayarak 24 karo yarıçaplı kare içinde yola genişlik öncelikli arama yapar. Bağlanamayan yapıyı üretici reddeder. `Paths` yön bitlerini ve araç girişi bilgisini saklar. Sonraki bina ve dekorlar girişleri boş bırakır.
- [Architecture](../godot/scripts/world/Architecture.cs), [Vegetation](../godot/scripts/world/Vegetation.cs) ve [Scenery](../godot/scripts/world/Scenery.cs) görsel varyasyonları üretir. Çıkmalar ve kanatlar dikdörtgen yapı ayak izi içinde çizilir. Enkaz ve tahliye sahneleri dekor kaydıdır. Araç ve sandık yüzleri büyük koordinatlarda hassasiyet kaybını azaltmak için göreli alan denetiminden sonra doğrudan dörtgen olarak çizilir.

## Bir görüntü karesi

1. [Main](../godot/scripts/Main.cs) ve [TimeHud](../godot/scripts/TimeHud.cs) tuşları ve düğmeleri işler. Fare hedefi kamera dönüşümünün tersi ve IsoMath ile dünya koordinatına çevrilir. Sol tık ve kutu seçimi [UnitSelection](../godot/scripts/UnitSelection.cs) içinde kararlı Soldier.Id kümesi ve ambulans bayrağı olarak tutulur. Seçim simülasyona girmez. [PointerOrders](../godot/scripts/PointerOrders.cs) sağ tık basış ve sürüklemesini izler, basış anındaki kimliklerin kopyasıyla MoveUnits (ve sürücülü ambulans seçiliyse Drive/Steer) emri kuyruğa koyar. Böylece tekrar oynatma seçim durumuna bağlı kalmaz. Duraklatmada son konum bırakıldığında veya devam edilirken tek emir olur. Ctrl basılıyken sol sürükleme yalnızca kamerayı kaydırır ve kutu seçimi başlatmaz. Geliştirici panelinde X ve Z basıldığı anda sonraki / önceki konuma gider.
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
- Arenada sürücü dışarıda asker varken hedef alınmaz. Dışarıda yaşayan asker kalmazsa zombi ambulansın konumuna ilerler. Gövde yarıçapı artı saldırı menzilinin yarısı içinde sürücüye normal yakın dövüş hasarını verir. Sürücü ölünce araç durur. Açık dünyada hasarı önce araç gövdesi alır (v0.18).
- [WaveDirector.AdvanceArena](../godot/scripts/Waves.cs) dalga geçişi, otomatik tedavi takviyesi ve sandık düşüşünü bir araya getirir. Arena hâlâ Battle içindeki doğum ve HUD içindeki dalga verilerine bağlıdır. Kalıcı dünya geçişinde bu bağlantılar da değişecek.
- Ses akışı ilk atıştan önce hazırlanır. Aynı ses türü gerçek zamanda 30 ms, isabet ve ölüm 55 ms aralıkla sınırlandırılır. Aynı anda en fazla 16 ses, 256 kıvılcım, 32 halka ve 30 iz tutulur. Önemli bomba olayları ayrı ses türleridir. Penceresiz Dummy sürücüsünde oynatıcı açılmaz.
- Normal pencere kapanışında oynatıcı durur ve miksin tamamlanması için 150 ms tanınır. Sahne çıkışında ses referansları bırakılır. Motorun grafik modundaki zorunlu `--quit-after` çıkışı pencere kapanış yolunu atlayabilir. [RenderBenchmark](../godot/tests/RenderBenchmark.cs) normal pencere kapanışını kullanır.

## Ölçek sınırları

Ayrışma her adımda Z(Z−1)/2 çift tarar. 40 zombi için 780, açık dünyadaki 160 aktif zombi üst sınırında 12.720 karşılaştırmadır. Hedef arama, saçma ve görüş sorguları ek tarama gerektirir. Rotalar genellikle 0,5–0,9 saniyede yenilenir. Dört kişilik slot araması en çok 24 permütasyonu dener.

Arenada zemin, binalar, sıralama ve mini harita her kare yenilenir. 576 karo ve 40 aktif zombi sınırıyla ölçülen sonuçları açık dünyaya genellememek gerekir. Bir sonraki ölçek deneyi yakınlık dizinini, rota bütçesini, çizilen bölgeyi ve kare başına bellek tahsisini ayrı ölçmelidir.
