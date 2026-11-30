# Dosya Yönetim Portalı

ASP.NET Core MVC (.NET 8), SQL Server (Code-First), Repository + Unit of Work, cookie tabanlı kimlik doğrulama, Bootstrap 5, jQuery AJAX.

İki arayüz vardır:

* **Genel arayüz (üyeler):** kayıt ve giriş, klasörler, çoklu dosya yükleme, indirme, tarayıcıda önizleme, dosya düzenleme, arama, çöp kutusu (geri yükleme), üyelerle paylaşma (görüntüleme veya indirme yetkisi, bitiş tarihi), "benimle paylaşılanlar", profil ve şifre değiştirme, depolama kotası.
* **Yönetim paneli (`/Admin`):** genel bakış (istatistikler, kategorilere göre depolama, son etkinlikler), kullanıcı yönetimi (arama, filtre, ekleme, düzenleme, rol, kota, aktif/pasif), tüm dosyalar (filtre, ayrıntı, indirme, çöp kutusu, kalıcı silme, kategori değiştirme), kategori yönetimi, etkinlik günlüğü.

## Gereksinimler

* Visual Studio 2022 (17.8 veya üstü) ve şu iş yükleri: **ASP.NET ve web geliştirme**, **Veri depolama ve işleme** (LocalDB için)
* İnternet bağlantısı: Bootstrap, jQuery ve yazı tipi CDN'den yüklenir

> Hedef sürüm .NET 8'dir; ödev ".NET 7.0 ve üzeri" istediği için uygundur ve VS 2022 ile sorunsuz çalışır.
> Microsoft'un .NET 8 desteği 10 Kasım 2026'da sona erdi; ders ödevi için sorun olmaz. Visual Studio 2026'ya geçerseniz
> `.csproj` içinde `net8.0` → `net10.0` ve paket sürümlerini `8.0.\*` → `10.0.\*` yapmanız yeterlidir.



|Hesap|E-posta|Şifre|
|-|-|-|
|Yönetici|`admin@portal.local`|`Admin123!`|
|Örnek üye (yalnızca geliştirme ortamında)|`demo@portal.local`|`Demo1234!`|

Yönetici bilgileri `appsettings.json` içindeki `Seed` bölümünden değiştirilebilir.

Yüklenen dosyalar proje klasöründeki `UploadedFiles/` içinde (wwwroot dışında) saklanır; yolu ve dosya başına boyut sınırını (varsayılan 25 MB) `appsettings.json > FileStorage` bölümünden değiştirebilirsin.

