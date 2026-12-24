# Oturum devri · 24 Aralık 2026 · v0.21 Field Medicine & Inventory

- **Taban ve dal:** `origin/main` `43b3460` (PR #17, v0.20 dahil) üzerinden yerel **`feat/v0.21-field-medicine-and-inventory`**. Commit ve push yapılmadı.
- **Kapsam:** [ItemCatalog](godot/scripts/ItemCatalog.cs), [Inventory](godot/scripts/Inventory.cs), [FieldMedicine](godot/scripts/FieldMedicine.cs), [InventoryView](godot/scripts/InventoryView.cs), [GearTransfer](godot/scripts/GearTransfer.cs), [InventoryPanel](godot/scripts/InventoryPanel.cs), [ItemIcons](godot/scripts/ItemIcons.cs), [GearDrag](godot/scripts/GearDrag.cs), `HealStation.UpdateFieldHealing`, ilk yardım ikmali, kayıt sürümü 5. Testler [MedicineTests](godot/tests/MedicineTests.cs) içinde, `WorldTests` çalıştırır.
- **Test ortamı:** Windows 11, Godot 4.8 stable mono. `dotnet build` 0 uyarı / 0 hata. 600 karelik penceresiz ana sahne temiz.
- **SimulationTests:** 45/45.
- **WorldTests:** penceresiz PASS.
- **Tek seferlik karşılaştırmalar:** v0.20 koduyla yazılan kayıt yeni kodda 600 adım sürdürüldü; envanter alanları dışında v0.20 kodunun sonucuyla aynı, eşya toplamları da aynı. Üç tohumlu arena koşusu (19.671 adım) `main` ile aynı özeti verdi.
- **Görüntü:** İki seçim biçiminde HUD, ilk yardım kutusu, düşen çanta, ambulansta tedavi yazısı, ipucu satırı ve envanter paneli (yakın, uzak, araçta, dolu çanta, ikonlar, yeşil ve kırmızı sürükleme hedefi, geçici olarak 16 satıra çıkarılmış kayan liste) karelerde kontrol edildi.
- **Teknik varsayımlar (onay bekliyor):** çanta 10 birim, boyutlar (kit 1, bomba 1, barikat 2, mayın 2), taşmada kalma sırası (kit, bomba, barikat, mayın) ve başlangıç miktarları (toplam 4 barikat, 4 mayın; v0.20’de 3’er), kit değerleri (50 can, 2 sn, 5 sn), ambulans hızları (15 / 25 / 2 / 8), 120 kutu, tıkta bir şarjör mermi (30 / 10 / 8), mermi kutusunun bir askerlik tam yük olması, bomba beklemesinin manga geneli kalması, kit kullanırken yürüyüp ateş edilebilmesi.
- **Sahip isteği:** Tür sınırı yoktur, her asker ortak çanta kapasitesi kullanır; sınır katıdır, eski kayıttan gelen fazlalık yere çanta olarak iner. Yakın askerler (3 karo veya aynı araç) panelden (I) aktarım yapar. Mermi kişiseldir.
- **Davranış değişiklikleri:** Mermi kutusu artık 3 karodaki herkesi değil, yalnızca toplayanı doldurur; kalanı kutuda kalır. Açık dünyada ambulansın yanındaki tedavi 25’ten 8 can/sn’ye indi ve bozuk ambulans artık tedavi etmiyor. Q ve K için dışarıdaki bir askerin seçili olması gerekir. İsteğin H önerisi yerine K kullanıldı (H geliştirici panelinde dolu).
- **Doğrulanmayan:** Pencereli oyunda elle oynanış ve denge, sesler, macOS.
- **Açık soru (proje sahibine):** Ölen askerin mermisi de çantaya düşsün mü? Şimdilik askerle birlikte kaybolur.
- **Sıradaki iş:** gerçek oyunda deneme ve denge, ardından commit ve PR.

# Oturum devri · 24 Aralık 2026 · v0.20 Fortifications

- **Taban ve dal:** `origin/main` `c51a7c4` (PR #16 dahil) üzerinden yerel **`feat/v0.20-fortifications`**. Commit `27bd34c`, PR #17 ile birleşti.
- **Kapsam:** [Fortifications](godot/scripts/Fortifications.cs), [FortView](godot/scripts/FortView.cs), iki yeni ikmal türü, kayıt sürümü 4. Testler [FortificationTests](godot/tests/FortificationTests.cs) içinde, `WorldTests` çalıştırır.
- **Test ortamı:** Windows 11, Godot 4.8 stable mono. `dotnet build` 0 uyarı / 0 hata. 600 karelik penceresiz ana sahne temiz.
- **SimulationTests:** 45/45.
- **WorldTests:** penceresiz PASS. 160 zombi ve 16 barikatta adım ortalaması 0,3 ms, en uzun ~14 ms (bütçe 16,7). Barikat: normal 28,6 sn, Ağır 4,4 sn.
- **Tek seferlik karşılaştırmalar:** v0.19 koduyla yazılan kayıt yeni kodda 600 adım sürdürüldü, v0.19 kodunun sonucuyla birebir aynı. Üç tohumlu arena koşusu (toplam 19.671 adım) `main` ile aynı özeti verdi.
- **Görüntü:** Geçerli ve geçersiz önizleme, hasarlı barikat, mayın, patlama, gece ve HUD karelerde kontrol edildi.
- **Teknik varsayımlar (onay bekliyor):** bütün denge değerleri (400 can, 320 hasar, 3 / 8 stok, 39 / 20 kutu), mayın tuşunun T olması (M ses), anında kurulum ve 3 karo erişim, patlamanın yakındaki askere bomba kadar hasar vermesi, eski kayıtlara başlangıç stoğu, kurulan barikat ve mayının geri toplanamaması.
- **Sahip kararı:** Barikat askerleri de durdurur; asker çevresinden dolaşır ve arkasından ateş eder. Testler tek asker ve mangayla yürüyüş, saldırarak ilerleme, yoldayken kurulan duvar, kapalı çember, biniş / iniş ve kalabalıkta askerin barikata girmediğini denetler.
- **Doğrulanmayan:** Pencereli oyunda elle oynanış ve denge, seslerin kulakla kontrolü, macOS.
- **Sıradaki iş:** gerçek oyunda deneme ve denge, ardından commit ve PR.

# Oturum devri · 24 Aralık 2026 · Jeep arkasında bina saydamlığı

- **Taban ve dal:** `origin/main` `1c6969a` (PR #15, v0.19 dahil) üzerinden **`fix/jeep-building-transparency`**. Commit `f3b1613`, PR #16 ile birleşti.
- **Neden:** `CountyView.Prepare` yalnızca `game.Heal` ve `game.Soldiers` konumlarını denetliyordu; Jeep’e binen asker `Soldiers` listesinden çıktığı için bina opak kalıyordu.
- **Düzeltme:** `CountyView.Hides` bütün `Battle.Vehicles` ve dışarıdaki askerleri denetler. Boş ambulans zaten saydamlaştırıyordu; boş Jeep de aynı davranır.
- **Test ortamı:** Windows 11, Godot 4.8 stable mono. `dotnet build` 0 uyarı / 0 hata. 600 karelik penceresiz ana sahne temiz.
- **SimulationTests:** 45/45.
- **WorldTests:** penceresiz PASS. Yeni `building fade`: asker, ambulans ve Jeep 6.535 konumda aynı sonucu verdi.
- **Görüntü:** Dört kişilik mürettebatla Jeep ve ambulans aynı ahırın arkasında ayrı karelerde kontrol edildi.
- **Doğrulanmayan:** Pencereli oyunda elle sürüş, macOS.
- **Not:** v0.20 keşif sisi denemesi proje sahibinin isteğiyle iptal edildi, dalı silindi.
- **Sıradaki iş:** gerçek oyunda deneme, ardından commit ve PR.

# Oturum devri · 24 Aralık 2026 · v0.19 Special Zombies

- **Taban ve dal:** `origin/main` `905ba6e` (PR #14, v0.18 dahil) üzerinden yerel **`feat/v0.19-special-zombies`**. Commit `c828d34`, PR #15 ile birleşti. Aşağıdaki v0.18 kaydı PR #14 ile birleşti.
- **Kapsam:** [SpecialZombies](godot/scripts/SpecialZombies.cs) (istatistik, bölge payları, çığlık), türe özgü çizim ve işaretler, çığlık halkası ve sesi, kayıt sürümü 3. Testler [SpecialZombieTests](godot/tests/SpecialZombieTests.cs) içinde, `WorldTests` çalıştırır.
- **Test ortamı:** Windows 11, Godot 4.8 stable mono. `dotnet build` 0 uyarı / 0 hata. 600 karelik penceresiz ana sahne temiz.
- **SimulationTests:** 45/45.
- **WorldTests:** penceresiz PASS. Seed 42: 7.135 normal, 1.035 Koşucu, 619 Ağır, 204 Çığlıkçı. En kalabalık noktada aynı anda en çok 108 zombi uyarıldı (v0.18’de 75), 26 karodan uzağa yayılmadı; adım ortalaması 0,32 ms.
- **Eski kayıt:** v0.18 koduyla yazılan kayıt yeni kodda 600 adım sürdürüldü ve v0.18 kodunun kendi sonucuyla birebir aynı çıktı (tek seferlik karşılaştırma). Dosyanın yüklenmesi kalıcı testtedir.
- **Görüntü:** Gündüz yakın ve gece uzak karede türler, işaretler ve halka kontrol edildi.
- **Teknik varsayımlar (onay bekliyor):** tür istatistikleri, Ağır’ın piyade zırhı (%50) ve araç çarpanı (1,5), çığlık 12 karo / 10 sn ve yineleme, görüş 10 karo, bölge payları, 96 karo sakin başlangıç, nişancının önce Çığlıkçıyı vurması, eski kayıtların eski türlerle sürmesi.
- **Doğrulanmayan:** Pencereli oyunda elle oynanış ve denge, çığlık sesinin kulakla kontrolü, macOS.
- **Sıradaki iş:** gerçek oyunda deneme ve denge, ardından commit ve PR.

# Oturum devri · 24 Aralık 2026 · v0.18 Swarm & Vehicle Survival

- **Taban ve dal:** `origin/main` `4c88e0b` (PR #13 dahil) üzerinden yerel **`feat/v0.18-swarm-and-vehicle-survival`**. Commit ve push yapılmadı. Aşağıdaki araç çarpışması kaydı PR #13 ile birleşti.
- **Kapsam:** Sürü tetiklemesi (`Battle.Herd`), [VehicleSurvival](godot/scripts/VehicleSurvival.cs) (yakıt, gövde, bozulma, ikmal), yakıt bidonu ve tamir kiti, araç üstü göstergeler ve HUD satırı, kayıt sürümü 2 (sürüm 1 okunur). Yeni testler [SurvivalTests](godot/tests/SurvivalTests.cs) içinde ve `WorldTests` tarafından çalıştırılır.
- **Test ortamı:** Windows 11, Godot 4.8 stable mono. `dotnet build` 0 uyarı / 0 hata. 600 karelik penceresiz ana sahne temiz.
- **SimulationTests:** 45/45.
- **WorldTests:** penceresiz PASS. En kalabalık bölgede 1200 adım, adım başına ortalama 0,43 ms; aynı anda en çok 75 zombi uyarıldı, 26 karodan uzağa yayılmadı.
- **Görüntü:** Gündüz tek sahne karesinde çubuklar, duman, ünlem, beş ikmal türü ve HUD satırı kontrol edildi.
- **Onaylandı (proje sahibi, 24 Aralık 2026):** Jeep 300 can, 40 L; ambulans 400 can, 60 L; menzil 900 karo; bidon 20 L, kit 150 can. [Karar kaydı](docs/DECISIONS.md)
- **Diğer teknik değerler (ayrıca sorulmadı):** sürü 5 karo / 6 sn; ikmal etkisi 10 karo; gövdeye ısırığın %35’i, çarpma başına 2–5 can; uyarı %25; ikmal sayıları (119 / 97). Kutu seçili araca değil, menzildeki en muhtaç araca gider.
- **Davranış değişikliği:** Açık dünyada manga dışarıdayken de zombiler mürettebatlı araca saldırır; sağlam gövde sürücüyü korur, bozuk araçta sürücü hasar alır. v0.10’daki sürücü koruma kararı yalnızca arenada sürüyor.
- **Doğrulanmayan:** Pencereli oyunda elle oynanış ve denge, göstergelerin gece görünümü, ses, macOS.
- **Açık sorular (proje sahibine):** istek metni belge maddesinde kesildiği için devamında ek istek olup olmadığı.
- **Sıradaki iş:** gerçek oyunda deneme, ardından commit ve PR.

# Oturum devri · 24 Aralık 2026 · Araçlar katı engel

- **Taban ve dal:** `origin/main` `3829753` (PR #12, v0.17 dahil) üzerinden yerel **`fix/vehicle-collision`**. Commit ve push yapılmadı; dal main’e birleşmediği için araç çarpışması ve engel işi aynı dalda. Aşağıdaki v0.17 kaydı PR #12 ile birleşti.
- **Kapsam:** Yeni [VehicleCollision](godot/scripts/VehicleCollision.cs): araç-araç teması, duran aracın çevresinden rota (`RouteAround`), yol verme, ateş / görüş hattı (`VehicleBlocks`), `TeleportTo` (Main’deki ışınlama buraya taşındı). `CountyPaths.Find` geçici daire engel alır. `JeepCell` çakışmasız yedek yer bulur. Kayda isteğe bağlı `blockedTicks` eklendi, sürüm 1 kaldı.
- **Test ortamı:** Windows 11, Godot 4.8 stable mono, .NET 10.0.405. `dotnet build` 0 uyarı / 0 hata.
- **SimulationTests:** 45/45.
- **WorldTests:** penceresiz PASS. `vehicle collision`: iki yönde beş açıdan temas ve tam arkadaki hedefe dolaşma (en kısa mesafe 45,02, duraksama yok, iki koşu birebir aynı), beş yönde karşılaşma, sonradan kapanan yol, kapalı geçit, dolaşırken kayıt / yükleme, rastgele emirler, 2025 ışınlama. `vehicle cover`: piyade, pompalı ve keskin nişancı araç arkasına ateş edemez, açı değişince veya araç çekilince vurur; saçma geçmez; zombi görüşü kesilir; yandaki ve inen asker, bomba, arena.
- **Teknik varsayımlar (onay bekliyor):** karşılaşmada ambulansın yol vermesi (en çok 1,5 sn), sürülen aracın da siper sayılması, araç arkasındaki zombinin saçma dahil tamamen korunması.
- **Doğrulanmayan:** Pencereli oyunda elle sürüş ve ateş, macOS.
- **Açık sorular (proje sahibine):** asker ve zombi rotalarının da araçları engel sayması (şu an gövdeden itilirler), çarpma sesi veya hasarı.
- **Sıradaki iş:** gerçek oyunda deneme, ardından commit ve PR.

# Oturum devri · 24 Aralık 2026 · v0.17 Save & Load

- **Taban ve dal:** `origin/main` `df27142` (PR #11, v0.16 dahil) üzerinden yerel **`feat/v0.17-save-load`**. Commit ve push yapılmadı. Aşağıdaki v0.16 kaydı PR #11 ile birleşti.
- **Kapsam:** Yeni [SaveGame](godot/scripts/SaveGame.cs) (`SaveData`, `CreateOpenWorld`, `Capture`, `Restore`, atomik yazma) ve [SimRandom](godot/scripts/SimRandom.cs). Nüfusa `_touched`, `Export`, `Import`; emir kuyruğuna `Export`, `Import`. Main kurulumu `CreateOpenWorld` kullanır; F5 / F9, zaman panelinde bildirim. `JeepCell` Battle’a taşındı.
- **Biçim:** `schemaVersion` 1, tohum + delta. Başlangıçta ~2,8 KB, test çatışmasından sonra 6,7 KB (18 dokunulmuş zombi, 2 ölü, 16 gövde). Yükleme (County üretimi hariç) ~80 ms; F9 sahneyi yeniden kurduğu için County üretimi de eklenir.
- **Teknik varsayımlar (onay bekliyor):** 4. kontrol grubunun F6’ya taşınması (arenada F5 de çalışır), F9’un sahneyi yeniden yüklemesi, yalnızca tek hızlı kayıt yuvası, kayıtta seçim / kamera / hızın tutulmaması.
- **Test ortamı:** Windows 11, Godot 4.8 stable mono, .NET 10.0.405. `dotnet build` 0 uyarı / 0 hata.
- **SimulationTests:** 45/45 (rastgele akış `SimRandom`’a geçti, arena değerleri aynı).
- **WorldTests:** penceresiz PASS. Yeni `save/load`: 900 adımlık çatışma (bomba, ikmal, Jeep sürücüsü, Ateşi Tut, kapalı fener, alacakaranlık) sonrası kayıt; başlık, ölü listesi, ikmal deltası, dokunulmuş zombi sayısı; atomik yazma ve üzerine yazma; yeni dünyaya yükleyince kayıt metninin birebir aynısı; asker, araç, stok, saat ve aktif sıra; ölü zombi ve ikmalin geri gelmemesi; aynı emirlerle 1200 adım sonra iki koşunun kayıt metni aynı (öldürülen 2 → 10); sürüm ve çalışan savaşa yükleme reddi; arena kaydetmez. Sahne: gerçek tuşlarla F9 → `Kayıt yok`, F5 → `Kaydedildi`, durum bozulup F9 → `Yüklendi` ve değerler geri geldi (ayrı test dosyası, oyuncu kaydına dokunulmaz).
- **Doğrulanmayan:** Pencereli oyunda elle F5 / F9, uzun oturumda kayıt boyutu ve rastgele akışı ilerletme süresi (saatlerce oyunda milyonlarca örnek), macOS.
- **Açık sorular (proje sahibine):** birden fazla kayıt yuvası ve otomatik kayıt, Ironman, kayıt sürüm geçişi, F9 için onay, kamera ve seçimin kaydı, kayıt menüsü.
- **Sıradaki iş:** gerçek oyunda kayıt / yükleme denemesi, uzun oturum ölçümü, macOS kontrolü, ardından commit ve PR.

# Oturum devri · 24 Aralık 2026 · v0.16 Day-Night Cycle

- **Taban ve dal:** `origin/main` `ca4b38d` (PR #10, v0.15 dahil) üzerinden yerel **`feat/v0.16-day-night-cycle`**. Commit ve push yapılmadı. Aşağıdaki v0.15 kaydı PR #10 ile birleşti.
- **Kapsam:** Yeni [DayCycle](godot/scripts/DayCycle.cs) (saat, evre, karanlık, görüş çarpanı, ışık durumu). `Soldier.LightOn`, `Vehicle.LightsOn`, `OrderKind.Lights` ve L tuşu, `Sees` gece çarpanı, Main karanlık katmanı ve fener / far konileri, TimeHud gün ve saat. Main açık dünyada `UseDayNight()` çağırır.
- **Değerler (teknik varsayım, onay bekliyor):** gün 720 sn (GAME_DESIGN’daki 12 dakika önerisi; istekteki 8–10 dakika yerine buna uyuldu), başlangıç 07:00, evre sınırları 05 / 07 / 18 / 20, gece görüşü ×0,60, ışıklı hedef ×1,15, karartma alfası 0,62, fener 4,5 karo, far 9 karo, ışıklar başlangıçta açık.
- **Test ortamı:** Windows 11, Godot 4.8 stable mono, .NET 10.0.405. `dotnet build` 0 uyarı / 0 hata.
- **SimulationTests:** 45/45. Yeni `day night clock`: arena sabit gündüz ve ışık etkisiz, 1800 adım = 1 oyun saati ve iki savaşta aynı sonuç, evre sınırları, gün dönümü, alacakaranlığın tekdüze kararması, L emri.
- **WorldTests:** penceresiz PASS. Yeni: gece ışıksız menzil (6 karo görülür, 7,5 görülmez), ışıklı 12,4 görülür / 13,2 görülmez, koni ışıkla genişlemez, şafak geçişi, 9 karodaki ışıksız asker kovalanmaz ama feneri açılınca kovalanır, gündüz menzili değişmedi, sürücüsüz Jeep farı sönük, L ile far kapanır.
- **Görsel:** 22:30 County karesi: karartma, fener ve far konileri, panelde `Gün 1 · 22:30 · Gece`. L tuşu gerçek girdiyle ve gerçek oyunda elle denenmedi, macOS doğrulanmadı.
- **Açık sorular (proje sahibine):** gün uzunluğu, gece oranları, ışığın varsayılan durumu, binaların / sokak lambalarının ışığı, gece zombi hızı veya yoğunluğu, gecenin ikmal ve ses algısına etkisi, uyku / dinlenme.
- **Sıradaki iş:** gerçek oyunda gece sızma denemesi ve denge, L’nin sahne girdisi testi, macOS kontrolü, ardından commit ve PR.

# Oturum devri · 24 Aralık 2026 · v0.15 Loot & Resupply

- **Taban ve dal:** `origin/main` `95a4f77` (PR #9, v0.14 dahil) üzerinden yerel **`feat/v0.15-loot-and-resupply`**. Commit ve push yapılmadı. Aşağıdaki v0.14 kaydı PR #9 ile birleşti.
- **Kapsam:** Yeni [Loot](godot/scripts/Loot.cs) (`LootCaches`, `LootCache`, `CacheKind`). Battle `AttachLoot`, `UpdateLoot`, `ApplyLoot`, açık dünyada `GrenadeStock`. Main nüfustan sonra ikmali üretip bağlar, noktaları ve halka ipuçlarını çizer, toplama yazısı gösterir; HUD’da kalan ikmal ve bomba sayısı, mini haritada renkli noktalar. ROADMAP’te v0.15 tanımlı değildi; “kalıcı ikmal seferi” ilkesine (zamanla stok oluşmaz) uyuldu.
- **Değerler (teknik varsayım, onay bekliyor):** seed 42’de 444 nokta (229 mermi, 183 sağlık, 32 bomba). Toplama 1,75 karo, mermi paylaşımı 3 karo ve kapasiteye kadar, sağlık +100 ambulans stoğu, bomba +2 (başlangıç 2, en çok 6). Dolu stokta kutu kalır.
- **Test ortamı:** Windows 11, Godot 4.8 stable mono, .NET 10.0.405. `dotnet build` 0 uyarı / 0 hata.
- **SimulationTests:** 44/44. Yeni: arena bombası sınırsız ve `Loot` yok; sınırlı stokta tam 2 bomba atılıp `GrenadeReady` kapanıyor.
- **WorldTests:** penceresiz PASS. Yeni bölüm: sayı aralığı ve tür sırası, aynı tohumda birebir, farklı tohumda farklı, her nokta yürünür / su ve engel dışı / lot dışı / başlangıçtan uzak, 23 örnekte yol bulunması, askerî kapılarda mermi ve sağlık binalarında sağlık baskınlığı, başlangıçta toplama olmaması, mermi toplama (+80) ve 120 adım sonra geri gelmemesi, dolu mermide kutunun kalması, 3 karo içindeki askerin de dolması, sağlık +100, bomba 2→4→6 ve 6’da kutunun kalması, dört asker Jeep’teyken toplanamaması ve inince toplanması.
- **Görsel:** County’de kareler: üç tür, halka ipuçları, toplama yazısı, HUD ve mini harita. Bina arkasında kalan gerçek bir kutu görüldü, ipucu halkası bunun için eklendi. Gerçek oyunda toplama elle denenmedi, macOS doğrulanmadı.
- **Açık sorular (proje sahibine):** nokta sayısı ve tür oranları, mermi kutusunun tam doldurması yerine sınırlı mermi taşıması, sağlığın doğrudan askeri iyileştirmesi, kısa etkileşim (tuş) ile toplama, ikmalin mini haritada baştan görünmesi (keşif / sis), kayıt / yükleme ile kalıcılık.
- **Sıradaki iş:** gerçek oyunda ikmal seferi denemesi ve denge, macOS kontrolü, ardından commit ve PR.

# Oturum devri · 24 Aralık 2026 · v0.14 Tactical Squad Controls

- **Taban ve dal:** `origin/main` `d755eff` (PR #8, Jeep dahil) üzerinden yerel **`feat/v0.14-tactical-squad-controls`**. Commit ve push yapılmadı. Aşağıdaki Jeep kaydı PR #8 ile birleşti.
- **Kapsam:** Ateş kuralı (F, `SetStance`), açık dünyada sınırlı mermi (piyade 90, pompalı 32, keskin nişancı 24; ikmal yok), Dur (S, asker ve araç), Saldırarak ilerle (A + sol/sağ tık), askere çift tıkla manga seçimi, Alt + 1–4 / F2–F5 kontrol grupları. Asker üstünde Ateşi Tut ve boş şarjör işaretleri, seçiliyken kalan mermi; HUD’da seçili askerlerin mermisi, ateş kuralı ve bekleyen A. Ayrıntılar [mimaride](docs/ARCHITECTURE.md).
- **Mermi değeri:** GAME_DESIGN’daki 14 ortak mermi tarayıcı prototipinin görev kuralı; Godot için rol başına değerler istek metnindeki öneriden alındı (teknik varsayım, onay bekliyor).
- **Test ortamı:** Windows 11, Godot 4.8 stable mono, .NET 10.0.405. `dotnet build` 0 uyarı / 0 hata.
- **SimulationTests:** 43/43. Yeni: Ateşi Tut’ta 120 adım atış ve silah sesi yok, yalnızca Serbest Ateş’e alınan asker ateş eder; arena mermisi -1, açık dünya 90/90/32/24, 3 mermili pompalı tam 3 atış yapıp susar, Ateşi Tut askerlerin mermisi değişmez, 1.800 adımlık arena dalgası sınırsız mermiyle işler; Dur askerleri ve ambulansı durdurur, seçilmeyeni etkilemez; düz yürüyüş, Ateşi Tut ve mermisiz Saldırarak ilerle yürümeye devam eder, Serbest Ateş’te durup ateş eder, zombi kalmayınca hedefe varır; taktik emir izi iki koşuda eşit; çift tık, gruplar, araca binen ve ölen grup üyesi. Arena izleri 12 kare hızı / zaman çarpanında eşleşti.
- **WorldTests:** penceresiz PASS. Yeni bölüm gerçek tuş/fare olaylarıyla: açık dünya mermisi, çift tık, F, Alt+1 ve F2 (hız değişmeden), A + sağ tık, S ile durma ve kameranın kaymaması.
- **Görsel:** County ve arenada tek kareler: işaretler, kırmızı saldırı hedefi ve iki satırlık HUD sığıyor. Gerçek klavye/fareyle elle denenmedi, macOS doğrulanmadı.
- **Açık sorular (proje sahibine):** mermi miktarları ve ikmal kaynağı (sandık, araç stoğu), A/S ile WASD çakışmasının çözümü (seçimdeyken emir tuşu oldu), Ateşi Tut’un yakın dövüşü de kapsaması, saldırarak ilerlerken grubun birlikte durması, grup tuşlarının F2–F5 olarak kalması.
- **Sıradaki iş:** gerçek oyunda kısayolları elle deneme, macOS’ta Alt/Ctrl kontrolü, ardından commit ve PR.

# Oturum devri · 24 Aralık 2026 · Jeep ve ambulans mekanikleri

- **Taban ve dal:** `origin/main` `d8a8493` (PR #7, v0.13 dahil) üzerinden yerel **`feat/jeep-and-ambulance-mechanics`**. Commit ve push yapılmadı. Aşağıdaki v0.13 kaydı PR #7 ile birleşti.
- **Kapsam:** Yeni [Vehicle](godot/scripts/Vehicle.cs) tabanı (4 koltuk, `Crew`, rota) ve `Jeep`; [HealStation](godot/scripts/HealStation.cs) bu tabana taşındı. `Battle.Vehicles`, `AddJeep`, `OrderKind.Board`, araç kimlikli `Drive`/`Steer`, `Soldier.Riding` / `BoardTarget`. Seçim araç kimlikleriyle, PointerOrders araç listesiyle çalışıyor. ZombieSenses ve nüfus çapaları tüm mürettebatlı araçları kullanıyor. Main açık dünyada Jeep’i ambulansın yanına koyuyor (`JeepCell`), E’yi `Board` olarak kuyruğa atıyor, Jeep’i FillPolygon ile çiziyor, koltuk noktaları, içeride tedavi artısı, HUD ve mini harita göstergesi ekliyor. Arena E akışı değişmedi.
- **Değerler:** yürüme 120, ambulans 155 (%129), Jeep 168 (%140), Jeep dönüşü 5,5 rad/sn. İçeride tedavi: en yaralı tek asker, 25 HP/sn, ortak stoktan; dururken ≥2, seyirde (hız > 25) ≥3 kişi.
- **Test ortamı:** Windows 11, Godot 4.8 stable mono, .NET 10.0.405. `dotnet build` 0 uyarı / 0 hata. 600 kare penceresiz açılış hatasız.
- **SimulationTests:** 36/36. Yeni: Jeep 4 koltuk, 5. kişinin reddi, boşaltmada ayrı noktalar, seçimsiz E’nin uzaktakileri bindirmemesi, yürüyerek biniş; hız oranları ve 2 sn ölçülen mesafe (Jeep 336 > ambulans > yürüme 240); ambulans 4 koltuk ve arena E’nin tek sürücüsü; tedavi koşulları (dururken 1 kişi yok, 2 kişide yalnız en yaralı ve 25 HP/sn, seyirde 2 kişi yok, 3 kişi var); Jeep tık seçimi, sağ tık sürüş, boş Jeep’in seçilememesi ve iki koşuda iz eşitliği. Arena izleri 12 kare hızı / zaman çarpanı birleşiminde eşleşti (iz biçimi araçları kapsayacak şekilde genişletildi).
- **WorldTests:** penceresiz PASS. Yeni: Jeep başlangıçta yürünebilir ve ambulanstan ayrı, açık dünyada E ile dört askerin binmesi, atlas ışınlamasında Jeep’in de taşınması, hareket eden Jeep motorunun zombiyi uyarması.
- **Görsel:** Geçici bir başlangıç ayarıyla County’de tek kare kaydedildi: Jeep, 2/4 koltuk noktaları, ambulans üstünde yeşil artı ve seçili Jeep halkası doğru çizildi. Gerçek fareyle biniş/sürüş elle denenmedi. macOS doğrulanmadı.
- **Açık sorular (proje sahibine):** dışarıdaki alan tedavisinin kalıp kalmayacağı, arenada da Jeep veya 4 kişilik E akışı isteniyor mu, iki araca aynı anda emir verilince yayılma biçimi, Jeep’in çarpma hasarı ve zombilerin araç içindekilere saldırma kuralı.
- **Düzeltme turu:** Jeep koltuklarında oturan askerler çiziliyor (`Main.DrawRider`, `JeepSeats`; ön sol sürücü), Jeep üstündeki koltuk noktaları kaldırıldı, ambulansta kaldı. Seçim değişince aracı durduran bir simülasyon yolu bulunamadı; gerçek fare olaylı denemede araç yoluna devam etti. Olası kaynak olarak, bırakma olayı kaçarsa açık kalan sağ sürüklemenin aracı fareye yönlendirmesi kapatıldı (sol tık, sağ tuşsuz hareket, odak kaybı). Yeni testler: SimulationTests `vehicle orders survive selection changes` (37/37), WorldTests gerçek fare olaylarıyla Jeep emrinin seçim temizleme ve başka asker seçiminden sonra sürmesi (PASS). Kullanıcının gördüğü durma elle yeniden denenmeli.
- **Kaydırma kısayolu:** Harita kaydırma `Ctrl` + sol sürükleme oldu, `Z` + sol sürükleme ve 400 ms Z bekleme mantığı (`HandleZ`) kaldırıldı. Z geliştirici panelinde X gibi basışta önceki konuma gider. HUD ipuçları güncellendi. WorldTests: Z basış gezmesi, Ctrl sürüklemesinin kamerayı kaydırıp seçimi değiştirmemesi, Ctrl’siz sürüklemenin kaydırmaması. macOS’ta Ctrl (Cmd değil) elle denenmeli.
- **Sıradaki iş:** gerçek oyunda fareyle biniş, seçim, sürüş ve Ctrl kaydırma denemesi, ardından commit ve PR.

# Oturum devri · 24 Aralık 2026 · v0.13 Zombie Intelligence

- **Taban ve dal:** `origin/main` `96ffd2d` (PR #6, v0.12 dahil) üzerinden yerel **`feat/v0.13-zombie-ai`**. Commit ve push yapılmadı. Aşağıdaki v0.12 kaydı PR #6 ile birleşti.
- **Kapsam:** Yeni [ZombieSenses](godot/scripts/ZombieSenses.cs) (Battle parçalı sınıfı): Gezinme / Araştırma / Takip durum makinesi, `Sees` (tür menzili, 140° koni, 1,75 karo yakın algı), `WorldMap.ClearSight` ızgara DDA ve `BlocksSight` (bina evet, su hayır), `MakeNoise` (silah rolüne göre, bomba, motor). Arena takibi `Engage` olarak ayrıldı, davranışı aynı. Seyrek katman sese yürüyor. Tab paneli durum ve ses sayılarını gösteriyor. Ayrıntılı eşikler [mimaride](docs/ARCHITECTURE.md).
- **Test ortamı:** Windows 11, Godot 4.8 stable mono, .NET 10.0.405. `dotnet build` 0 uyarı / 0 hata. 600 kare penceresiz açılış hatasız.
- **SimulationTests:** 31/31. Arena izleri 12 kare hızı / zaman çarpanı birleşiminde değişmeden eşleşti.
- **WorldTests:** penceresiz PASS. Yeni bölüm: koni, yakın algı, Normal/Runner/Tank menzilleri, 25 binada görüşün kesilmesi, görünce takip → görmeyince son görülen konumu araştırma → 3 sn arama → gezinme, silah türü yarıçapları, 37 karodaki zombiyi yalnız bombanın uyarması, duran ambulansın ses yapmaması ve hareket edenin uyarması, kalıcı nüfusta seyrek zombilerin sese yaklaşması. Nüfus izi (durum dahil) iki koşuda eşit.
- **Performans:** En yoğun noktada askerler ölümsüz ve ateş ederken 1.200 adım: ortalama 0,17 ms, p99 0,45 ms, en uzun 0,62 ms (160 aktif: 118 takip, 42 araştırma). CountyBenchmark beş senaryo 120 FPS, p99 8,51–8,73 ms, en uzun 15,31 ms (zoom), RSS 671 MiB. Yoğun bölgede grafik FPS ölçülmedi.
- **Bilinen davranış:** Silah sesi 20–30 karo yayıldığı için ateş açan manga aktif katmanın tamamını çekiyor; yoğun merkezde yine hızla kuşatılıyor. Takipteki zombi yeni sese dönmüyor. Sürü (birbirini izleme, toplanma) yok. Gece/hava görüşü yok.
- **Açık sorular (proje sahibine):** görüş ve ses yarıçapları (tasarım önerisi metre cinsinden, ölçek dönüşümü teknik varsayım), 140° koni, ateşi kesme/sessiz hareket, sürü davranışının kapsamı, uyuyan zombilerin büyük seslerle uyanması.
- **Sıradaki iş:** gerçek oyunda görüş/ses dengesini elle deneme, macOS doğrulaması, commit ve PR. Sonra sürü davranışı veya v0.14 seçim/komuta.

# Oturum devri · 24 Aralık 2026 · v0.12 Persistent Zombie Population

- **Taban ve dal:** `origin/main` `4efd6c9` (PR #5 dahil) üzerinden yerel **`feat/v0.12-persistent-zombies`**. Commit ve push yapılmadı. Aşağıdaki bireysel kontrol kaydı PR #5 ile birleşti.
- **Kapsam:** Yeni [ZombiePopulation](godot/scripts/ZombiePopulation.cs): tohumlu üretim (seed 42: 8.993 zombi), 16×16 karoluk ızgara, Active / Roaming / Dormant katmanları, kalıcı ölüm. Battle `AttachPopulation`, `Population.Step` ve ölümde `Kill` çağırıyor. Main açık dünyada nüfusu üretip bağlıyor, yalnızca görünüm alanındaki simüle edilen zombileri çiziyor, HUD ve Tab paneli sayıları ve adım süresini gösteriyor. Arena değişmedi. Eşik ve ağırlıklar [mimaride](docs/ARCHITECTURE.md).
- **Test ortamı:** Windows 11, Godot 4.8 stable mono, .NET 10.0.405. `dotnet build` 0 uyarı / 0 hata.
- **WorldTests:** penceresiz PASS. Yeni bölüm: boyut aralığı, aynı tohumda birebir tekrar, farklı tohumda farklılık, su/engel dışı yerleşim, 40 karo başlangıç boşluğu, tür karışımı, bölge yoğunluk sırası (Downtown 85,8 > Suburb 19,3 > Farm 3,0 > Forest 1,1 / 1000 karo), 200 rastgele ızgara sorgusunun kaba taramayla eşitliği, katman değişmezleri, ışınlamada uyanma ve uyuma, uykuda can ve konumun korunması, ölü zombinin geri gelmemesi, 1.200 adımlık nüfus izinin iki koşuda eşitliği.
- **SimulationTests:** 31/31 (arena davranışı değişmedi).
- **Performans:** Nüfus üretimi 39–45 ms. En yoğun noktada askerler ölümsüz tutularak 1.200 adım: ortalama 0,12 ms, p99 0,22 ms, en uzun 0,77 ms (en çok 126 Active, ~372 Roaming, 8.491 Dormant). Ölümlü koşuda manga bu noktada ~4,6 sn içinde düşüyor. CountyBenchmark (Windows, 1280×720, VSync kapalı, 120 FPS sınırı, manga başlangıçta): beş senaryo 120 FPS, p99 8,46–8,90 ms, en uzun 14,62 ms, başlangıç RSS 669 MiB. Yoğun bölgede grafik FPS ölçülmedi; tek bir görüntü karesi hatasız çizildi.
- **Bilinen davranış:** Active zombiler mevcut kuralla en yakın askeri izliyor; yoğun merkeze girmek hızla kuşatılmak demek. Empty ambulans katman ölçütü değil. Roaming zombiler çatışmaya girmez ve çarpışmaz.
- **Açık sorular (proje sahibine):** tür payları ve bölge ağırlıkları, toplamın tohumdan rastgele seçilmesi, 20/48 karo eşikleri ve 160 üst sınırı, uyuyan zombilerin hiç çizilmemesi, yoğun bölge zorluğu, temizlenen alanın yeniden tehdit kaynağı (göç/dönüşüm) ve kayıt/yükleme.
- **Sıradaki iş:** gerçek oyunda yoğun bölgede FPS ve oynanış denemesi, macOS doğrulaması, ardından commit ve PR. v0.13 algı ve sürü davranışı Roaming katmanına bağlanabilir.

# Oturum devri · 24 Aralık 2026 · Bireysel asker kontrolleri

Not: Aşağıdaki v0.11.1 kaydı eski. `codex/v0.11.1-world-polish` PR #4 ile main’e birleşti (`4b5a44d`).

- **Taban ve dal:** `main` `4b5a44d` üzerinden yerel **`feat/individual-soldier-controls`**. Commit ve push yapılmadı.
- **Kapsam:** `Soldier.Id`, `UnitSelection` (tık, Shift ile ekle/çıkar, kutu, sürücülü ambulans), `OrderKind.MoveUnits` ve `Battle.CommandUnits`. Tek asker tam noktaya, grup seçili askerler arasında 2×2 slot atamasıyla gider. `PointerOrders` artık yalnız sağ tık. Main’de seçim halkası, kutu, asker başına yol çizgisi, Z + sol sürükleme ile kaydırma, kısa Z basışında konum gezme var. Oyun başında tüm askerler seçili.
- **Test ortamı:** Windows 11, Godot 4.8 stable mono, .NET 10.0.405. `dotnet build` 0 uyarı / 0 hata.
- **SimulationTests:** 31/31 geçti. Yeni testler seçim (tık, kutu, ters kutu, Shift), tek asker emri, grup dizilimi ve çakışmama, ambulans seçimi ve emirleri, seçim değişse de tekrar oynatma eşitliği.
- **WorldTests:** penceresiz PASS (atlas, duraklatma, ışınlama dahil).
- **Görsel:** Arena 40 karelik görüntüsünde seçim halkaları ve HUD ipuçları doğrulandı. Gerçek fareyle tık, kutu, sağ tık ve Z sürükleme elle sınanmadı. Açık dünya grafik kontrolü ve macOS açık.
- **Poligon düzeltmesi:** Açık dünyada uzak kanvas koordinatlarında (on binlerce px) küçük dolgu poligonları üçgenlenemiyor, `Invalid polygon data` veriyordu (miğfer, zombi gövdesi, yapı gölgesi vb.). Tüm `DrawColoredPolygon` çağrıları `Main.FillPolygon` üzerinden ilk köşeye göre yerel koordinatta, tekrarsız köşelerle çiziliyor. Haritanın tamamına dağıtılan geçici 300 karelik denemede eski yol 61, yeni yol 0 hata verdi.
- **Bilinen davranış:** Seçili asker seçilmemiş birinin yanından geçerken yumuşak ayrışma onu birkaç birim itebilir. Bunun dışında seçilmemiş askerler yerinde kalır.
- **Açık sorular (proje sahibine):** oyun başında tümünü seçme varsayılanı, seçim kısayolları (Ctrl+A, numaralı gruplar), atlas sağ tıkının hâlâ tüm ekibi taşıması, sürüm numarası.
- **Sıradaki iş:** gerçek oyunda fareyle elle deneme, ardından commit ve PR.

# Oturum devri · 21 Aralık 2026 · v0.11.1 World Polish

PR #2 ve #3 main ile birleşti. Bu çalışma `origin/main` üzerindeki `a599e92` tabanından açılan **`codex/v0.11.1-world-polish`** dalında. Ana görsel çalışma `e0484fb` ile tamamlandı. Sonraki çiftlik düzeltmesi aynı dalda. Dal yerel, push veya merge yapılmadı. Önceden bulunan `Battle.cs` ve `BattleEvent.cs` girinti farkları commit dışında korundu. Başlangıçta stash yoktu.

## Son düzeltme · Westbrook çiftliği

Seed 42’de ahırın köşesi öndeki traktörün üstüne çiziliyordu. CountyView artık iki cephe önündeki dekorların derinliğini dünya koordinatlarında önceden hesaplıyor. Traktörün ayrı kabin, aks ve tekerlek çizimi var. Harita verisi ve çarpışma değişmedi. macOS M3’te derleme temiz, WorldTests (iki cephe ve parça sınırı dahil) ve SimulationTests 26/26 geçti. Godot görüntüleri ve Computer Use ile farklı yakınlaştırmalarda kontrol edildi. Aşağıdaki performans ölçümleri bu küçük düzeltmeden önceye ait. Windows kontrolü açık.

## Teslim ve inceleme

- v0.11’de tamsayıya kesilen merkez hattı ve karo başına tek işaret, kesişen yolların çizgilerini kaydırıyor veya üzerine yazıyordu. Artık dünya koordinatındaki eksen ve genişlik hem yolun yönünü hem kavşak boşluğunu belirliyor. Yedi yol sınıfı var. [Uygulama](docs/ARCHITECTURE.md)
- Tohum 42 ile 1024×1024 dünyada 2.346 bina, 37 tip ve 227.584 dekor kaydı var. Girişler yola bağlanıyor. Konut kanatları, bahçeler, kamusal yapılar, bitki örtüsü, kıyılar, hastane ve tahliye sahneleri yenilendi. [Değişiklikler](CHANGELOG.md)
- Tohum 42, 0,75× yakınlaştırmada 18 saha görüntüsü ve bir atlas karşılaştırıldı. Bildirilen Westbrook örneği için 11 numaralı görüntüde **146/275** esas alındı. Bu konum Lakewood yakınında. Westbrook başlangıç çiftliği 128/628. Paylaşılan ekranın birebir kadrajı doğrulanamadı. Tab ve G ile atlası aç, sol tıkla kamerayı taşı. [Görüntü üretimi](README.md#tekrar-ve-testler)
- Computer Use ile E, Space, duraklatmada sağ ve sol tık, devam, 2×, kamera ve zoom sınandı. Dönüşte görülen üçgenleme hatası yalnız göreli alan hesabıyla giderilemedi. Araç ve sandık yüzleri doğrudan dörtgen olarak çizildikten sonra grafik testinde tam tur boyunca 120 açı hata vermedi.

## Doğrulama

macOS arm64, Apple M3, Godot 4.8.stable.mono.official.6b1d9928d, .NET 10. Derleme 0 uyarı ve 0 hata. 600 kare penceresiz açılış temiz. SimulationTests 26/26 geçti.

[WorldTests](godot/tests/WorldTests.cs) grafik ve penceresiz modda geçti. Düz yol, T ve dört yön, farklı genişlik, viraj, çıkmaz, parça sınırı, yapı arkasında görünürlük ve araç yüzleri sınandı. 42, 0, −17, 12345 ve 2147483647 tohumlarında yollar, kapı erişimi, yapı ve dekor çakışmaları, köprüden ambulans geçişi ve rotalar kontrol edildi. Tohum 42 tekrar üretiminde veriler eşleşti. Penceresiz testte şehir rotası 0,23–4,88 ms aldı.

### Grafik karşılaştırması

Metal Forward+, 1280×720, tohum 42, VSync kapalı, 120 FPS sınırı, önde pencere. Her hücre FPS / ortalama ms / p95 ms / p99 ms gösterir. [CountyBenchmark](godot/tests/CountyBenchmark.cs) her senaryoda 0,4 saniye geçişten sonra 3 saniye örnekler.

| Senaryo | v0.11 | v0.11.1 ilk | v0.11.1 tekrar |
|---|---|---|---|
| Çiftlik | 120 / 8,33 / 8,73 / 9,16 | 120 / 8,33 / 8,96 / 9,27 | 120 / 8,33 / 8,89 / 9,24 |
| Şehir | 120 / 8,33 / 8,99 / 9,21 | 119,9 / 8,34 / 10,68 / 13,55 | 120 / 8,33 / 8,84 / 9,18 |
| Hızlı kamera | 120 / 8,33 / 8,82 / 9,05 | 120 / 8,33 / 8,93 / 9,18 | 120 / 8,33 / 8,90 / 9,24 |
| Zoom | 119,4 / 8,37 / 9,03 / 11,36 | 120 / 8,33 / 8,85 / 9,10 | 119,2 / 8,39 / 8,96 / 9,55 |
| Orman | 120 / 8,33 / 8,80 / 9,26 | 120 / 8,33 / 8,85 / 9,04 | 120 / 8,34 / 8,94 / 9,22 |

Üretim sırasıyla 271 / 355 / 354 ms, başlangıç RSS 292 / 360 / 360 MiB. Hızlı kamera geçişinde yeni zemin üretilen 27 karenin en uzunu 8,56 / 9,57 / 8,43 ms. En uzun kareler eski sürümde zoom 28,42 ms, yeni sürümde şehir 25,81 ms ve tekrarda zoom 33,11 ms. Önceki v0.11 kayıtlarında RSS 259–364 MiB aralığındaydı. Tek koşudaki farkı doğrudan kalıcı bellek maliyeti sayma.

## Windows ve sıradaki iş

Önce `git status -sb`, `git remote -v`, `git fetch origin` ve `git log -5 --oneline` ile durumu kontrol et. Bu çalışma paylaşılana kadar başka bilgisayarda main v0.11 düzeyinde kalır. Paylaşıldığında `git branch -r --contains e0484fb` ile kodu içeren dalı doğrula. Kullanıcı dosyalarını koru. [Kurulum](README.md) sonrasında depo kökünde PowerShell ile çalıştır.

```powershell
dotnet build godot/AshesOfOrder.csproj
$godot = (Read-Host "Godot 4.8 Mono konsol exe dosyasının tam yolu").Trim('"')
& $godot --version
& $godot --headless --path godot --import
& $godot --path godot -- --seed=42
& $godot --headless --path godot res://tests/WorldTests.tscn
& $godot --headless --path godot res://tests/SimulationTests.tscn
& $godot --path godot res://tests/WorldTests.tscn
& $godot --path godot --always-on-top --disable-vsync --max-fps 120 res://tests/CountyBenchmark.tscn -- --seed=42
```

- Windows ve uzun oturumlar açık. Grafik günlüklerini de incele. Eski 795 ms kare tekrarlanmadı, nedeni belirsiz. Geliştirme sırasında bir zoom denemesinde 156,91 ms görüldü. Son iki koşuda tekrarlanmadı. Zorunlu grafik çıkışındaki eski ses uyarısı ayrıca sınanmadı.
- Dar açılı birleşimleri farklı tohumlarda görsel olarak örnekle. Yapı çarpışması dikdörtgen, enkaz ve çitler dekor. Yağma ve iç mekân yok.
- [Planlanan v0.12](docs/ROADMAP.md) öncesinde üretim, bellek ve zoom maliyetlerini profille. Coğrafi dağılım, mekânsal bölümleme ve uzaklık bazlı güncelleme ile 5.000–10.000 kalıcı zombi hedefi henüz sınanmadı. Açık dünya dalgasız, arena ayrı.
