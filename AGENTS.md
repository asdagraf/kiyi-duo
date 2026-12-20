# Ashes of Order ekip rehberi

Codex ve Claude Code için ortak talimat kaynağı bu dosyadır. Türkçe iletişim kur. Tasarım, yaratıcı kararlar ve ürün öncelikleri proje sahibine aittir. Teknik öneriyi onaylanmış karar olarak yazma.

## Oturuma başlarken

1. `git remote -v`, `git status -sb` ve `git log -5 --oneline` ile asdagraf/kiyi-duo deposunu ve tabanı doğrula. [HANDOFF.md](HANDOFF.md) içindeki son devirle karşılaştır. Yerel commit diğer bilgisayara kendiliğinden ulaşmaz.
2. [README](README.md) çalışan sürümü, [kararlar](docs/DECISIONS.md) onaylanan yönü, [tasarım](docs/GAME_DESIGN.md) geniş vizyonu, [mimari](docs/ARCHITECTURE.md) uygulamayı ve [yol haritası](docs/ROADMAP.md) önerilen sırayı açıklar.
3. macOS ve Windows oturumları sırayla çalışır. Duo koordinasyonu kaldırıldı. Arşivdeki komutları uygulama. Aktif proje `godot/`, tarayıcı prototipi referanstır.

## Değişiklik ve doğrulama

- Mevcut kodu ve kullanıcı değişikliklerini incele, çalışan sistemleri koru. Küçük, test edilebilir değişiklikler yap. Simülasyon, girdi ve sunum sorumluluklarını ayır. Ölçmeden karmaşık altyapı kurma.
- Yeni iş için varsayılan taban main. Henüz birleşmemiş bir sürümü devralırken HANDOFF.md içindeki dalı origin ile doğrula ve o tabandan devam et. v0.11 için County.tscn keşif, Main.tscn arena sahnesidir. Dünya değişikliklerinde WorldTests ve SimulationTests sonuçlarını ayrı kaydet. İlgili dosyaları ve yeni scriptlerin .uid eşlerini dahil et. Üretilen .godot, .mono, bin, obj dizinlerini dışarıda bırak. Geçmişi silme, force push yapma, açık istek olmadan push yapma. Mantıklı yerel commit’ler oluştur. Birleştirme PR üzerinden yapılır.
- Her önemli değişiklikten sonra ve commit öncesinde depo kökünden `dotnet build godot/AshesOfOrder.csproj` çalıştır. Hedef 0 hata ve 0 uyarı. Godot 4.8 .NET ile ana sahneyi çalıştır. Bu Mac’te `godot-mono --path godot`, Windows’ta .NET editöründe project.godot ve F5 kullanılabilir. SDK hedefi .NET 10.
- Hızlı kontrol için `godot-mono --headless --path godot --quit-after 600 --verbose` kullanılabilir. Çıkış kodunun yanında günlükleri incele. Computer Use ile ilgili kontrolleri, animasyonu ve HUD’u gerçek oyunda da dene. Doğrulanmayan platform ve davranışları belirt.
- Her oturum sonunda [HANDOFF.md](HANDOFF.md) dosyasına kapsamı, tabanı ve dalı, test ortamı ve sonuçlarını, hataları, açık soruları ve sıradaki somut işi kaydet. Karar ve mimari değiştiyse ilgili belgeyi de güncelle.
