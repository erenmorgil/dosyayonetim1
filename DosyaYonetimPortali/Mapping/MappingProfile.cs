using AutoMapper;
using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.ViewModels;

namespace DosyaYonetimPortali.Mapping;

/// <summary>
/// AutoMapper eşleme kuralları: veritabanı nesnesi (Model) → ekran nesnesi (ViewModel).
/// Adı aynı olan alanlar kendiliğinden kopyalanır; burada yalnızca adı farklı olanlar yazılır.
/// </summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // ---------- Kategori ----------
        CreateMap<FileCategory, CategoryListItemViewModel>()
            .ForMember(d => d.FileCount, o => o.MapFrom(s => s.Files.Count()));

        CreateMap<FileCategory, CategoryFormViewModel>();

        // ---------- Kullanıcı ----------
        // RoleName ← Role.Name kendiliğinden bulunur (düzleştirme / flattening).
        CreateMap<AppUser, UserListItemViewModel>()
            .ForMember(d => d.FileCount, o => o.MapFrom(s => s.Files.Count()))
            .ForMember(d => d.QuotaBytes, o => o.MapFrom(s => s.StorageQuotaBytes))
            .ForMember(d => d.UsedBytes, o => o.Ignore()); // controller ayrı sorguyla doldurur

        CreateMap<AppUser, UserFormViewModel>()
            .ForMember(d => d.QuotaMb, o => o.MapFrom(s => (int)Math.Clamp(s.StorageQuotaBytes / (1024L * 1024L), 1, 1048576)))
            .ForMember(d => d.Password, o => o.Ignore()) // şifre asla forma geri gönderilmez
            .ForMember(d => d.Roles, o => o.Ignore());   // rol listesi controller'da doldurulur
    }
}
