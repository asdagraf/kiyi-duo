# Duo • Kıyı Konseyi

Mac'te index.html dosyasını açarak hemen oyna. İlk deneme için küçük bir oyun seçtik. Başka bir oyun motoruna bağlamak için duo.py içindeki FILES, bağlam ve promptları uyarlamak gerekir.

## Yağız
Homebrew (https://brew.sh) kurulu olmalı. ZIP'i aç ve Terminal'de Duo klasörüne gir.
```
bash setup.sh codex
```
GitHub ve ChatGPT hesabınla giriş yap. Kurucu eksik araçları kurar, GitHub için gh kimlik yardımcısını ayarlar, yerel Git yazarını ayarlar ve hesabında kiyi-duo adlı özel repo oluşturup başlangıç dosyalarını gönderir. Ad kullanımda ise setup.sh içindeki kiyi-duo adını değiştir. Settings → Collaborators üzerinden arkadaşını ekle. Ona terminalin yazdığı kullanıcı/kiyi-duo adını ver.

## Arkadaşın
Daveti kabul et. Homebrew kurulu bir Terminal'de aşağıdaki kullanıcı adını değiştir.
```
brew install gh
gh auth login -h github.com -p https -w
gh auth setup-git
gh repo clone KULLANICI/kiyi-duo
cd kiyi-duo
bash setup.sh claude
```
Claude Pro hesabınla giriş yap. İkiniz de API anahtarı yerine abonelik oturumunu seçin. Ücretli ek kullanım ve otomatik kredi yükleme kapalı olsun. Araçlar hesap veya yerel yapılandırmadaki harcama ayarlarını doğrulamaz.

## İlk ortak tur
Her biriniz kendi klasöründe kendi komutunu çalıştırır.
```
python3 duo.py codex
```
```
python3 duo.py claude
```
Her iki terminal açık kalsın. Git üzerinden 10 saniyede bir kontrol yapılır. Beklerken model çağrılmaz. Codex planı yazar. İki model kendi JS dosyasını üretir, diğerinin ilk sürümünü inceler ve gerekirse bir kez düzeltir. Tur başına Codex en fazla 4, Claude 3 çağrı yapar. Tekrar başlatmalar ek kota tüketebilir. Yanıtların tümü geçerli JSON olmalı. Ctrl+C ile durdurabilir, temiz çalışma ağacında aynı komutla kayıtlı aşamadan devam edebilirsiniz. Aynı rolü iki kez eş zamanlı çalıştırmayın.

GitHub'da duo/ilk-tur/preview dalında memory klasörü kararları ve mesajları tutar. Son 15 eski kayıt dosya adına göre bağlama alınır. Yalnızca güvendiğiniz kişiye yazma izni verin. Proje dosyaları ve notlar iki model sağlayıcısına iletilir. Gizli bilgi eklemeyin. Modelin ürettiği JS otomatik çalıştırılmaz. Yağız önce git diff origin/main ile değişiklikleri inceleyip sonra open index.html ile oyunu dener. 3. ve 6. tur hasat tahminini, gerçek erzak farkını ve yeniden başlatmayı kontrol edin. Düzeltmeler ikinci bir otomatik incelemeden geçmez. Terminaldeki gh pr create komutuyla PR açın ve uygun bulursanız GitHub'dan birleştirin.

## Sonraki tur
İkiniz de git switch main ve git pull --ff-only çalıştırın. Yağız GOAL.md içindeki hedefi değiştirip arayüz tanımını korur. git add GOAL.md, git commit -m hedef ve git push ile paylaşır. İkiniz de önceki komutunuza aynı yeni tur adını ekleyin. Örneğin python3 duo.py codex liman-02 ve python3 duo.py claude liman-02. Eski tur adlarını kullanmayın.

## Çevrimdışı doğrulama
bash test.sh iki geçici Git kopyası ve yapay model yanıtlarıyla koordinasyonu sınar. GitHub erişimi ve AI kotası gerekmez. Gerçek CLI bağlantısını ve yeni üretilen oyun kodunu sınamaz.
