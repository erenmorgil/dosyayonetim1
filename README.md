# Dosya Yönetim Portalı

ASP.NET Core MVC (.NET 8), SQL Server (Code-First), **ASP.NET Core Identity** (üyelik ve rol yönetimi), **SignalR** (yönetici panelinde canlı izleme), Repository + Unit of Work, AutoMapper, Bootstrap 5, jQuery AJAX.

İki arayüz vardır:

* **Genel arayüz (üyeler):**
  * Kişiselleştirilmiş kullanıcı özet ekranı (depolama, son dosyalar, son etkinlikler) ve misafir karşılama sayfası
  * ASP.NET Core Identity tabanlı kayıt, giriş (kilitleme korumalı), çıkış, profil yönetimi, şifre değiştirme ve **kişisel etkinlik geçmişi** (`/Account/Activity`)
  * İç içe klasörler, kategori filtresi, sıralama, **liste / kart (grid) görünümü**, sürükle-bırak çoklu dosya yükleme, tarayıcı içi önizleme modalı, **dosya ayrıntı sayfası** (`/MyFiles/Details/{id}`), klasöre taşıma, düzenleme, indirme ve çöp kutusu (geri yükleme / kalıcı silme)
  * **Paylaşım merkezi** (`/SharedWithMe`): "Benimle paylaşılanlar" ve "Paylaştıklarım" sekmeleri (görüntüleme veya indirme yetkisi, bitiş tarihi, AJAX ile paylaşım kaldırma)
* **Yönetim paneli (`/Admin`):**
  * **SignalR ile gerçek zamanlı genel bakış:** anlık KPI güncellemeleri, canlı etkinlik akışı, çevrimiçi yönetici sayacı/listesi, kategorilere göre canlı depolama dağılımı ve yöneticiler arası canlı duyuru
  * **Rol (yetki) yönetimi (`/Admin/Roles`):** Identity rolleri ekleme, düzenleme, silme (AJAX) ve rol üyelerini toplu atama/kaldırma (yerleşik `Admin` ve `User` rolleri korumalıdır)
  * **Kullanıcı yönetimi (`/Admin/Users`):** arama, rol/durum filtresi, çoklu rol atama, kota, aktif/pasif (AJAX)
  * Tüm dosyalar (filtre, ayrıntı, indirme, çöp kutusu, kalıcı silme, kategori değiştirme), kategori yönetimi ve **canlı etkinlik günlüğü**

## Gereksinimler

* Visual Studio 2022 (17.8 veya üstü) ve şu iş yükleri: **ASP.NET ve web geliştirme**, **Veri depolama ve işleme** (LocalDB için)
* İnternet bağlantısı: Bootstrap, jQuery, SignalR istemcisi ve yazı tipi CDN'den yüklenir

> Hedef sürüm .NET 8'dir; ödev ".NET 7.0 ve üzeri" istediği için uygundur ve VS 2022 ile sorunsuz çalışır.
> Daha önce eski (Identity öncesi) şema ile `DosyaYonetimPortaliDb` veritabanını oluşturduysanız, Package Manager Console üzerinden `Drop-Database` ardından `Update-Database` (veya uygulamayı doğrudan çalıştırarak otomatik migration) uygulayabilirsiniz.

## Başlangıç Hesapları

| Hesap | E-posta | Şifre |
| - | - | - |
| Yönetici | `admin@portal.local` | `Admin123!` |
| Örnek üye (yalnızca geliştirme ortamında) | `demo@portal.local` | `Demo1234!` |

Yönetici bilgileri `appsettings.json` içindeki `Seed` bölümünden değiştirilebilir.

Yüklenen dosyalar proje klasöründeki `UploadedFiles/` içinde (`wwwroot` dışında) saklanır; yolu ve dosya başına boyut sınırını (varsayılan 25 MB) `appsettings.json > FileStorage` bölümünden değiştirebilirsiniz.
