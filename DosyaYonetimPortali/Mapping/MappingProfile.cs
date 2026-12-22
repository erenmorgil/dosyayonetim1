using AutoMapper;
using DosyaYonetimPortali.Helpers;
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

        // ---------- Rol (ASP.NET Identity) ----------
        CreateMap<AppRole, RoleListItemViewModel>()
            .ForMember(d => d.Name, o => o.MapFrom(s => s.Name ?? string.Empty))
            .ForMember(d => d.UserCount, o => o.Ignore()); // controller toplu sorguyla doldurur

        CreateMap<AppRole, RoleFormViewModel>()
            .ForMember(d => d.Name, o => o.MapFrom(s => s.Name ?? string.Empty))
            .ForMember(d => d.IsSystemRole, o => o.MapFrom(s => RoleNames.IsSystemRole(s.Name)));

        // ---------- Kullanıcı (ASP.NET Identity) ----------
        CreateMap<AppUser, UserListItemViewModel>()
            .ForMember(d => d.Email, o => o.MapFrom(s => s.Email ?? string.Empty))
            .ForMember(d => d.FileCount, o => o.MapFrom(s => s.Files.Count()))
            .ForMember(d => d.QuotaBytes, o => o.MapFrom(s => s.StorageQuotaBytes))
            .ForMember(d => d.UsedBytes, o => o.Ignore())  // controller ayrı sorguyla doldurur
            .ForMember(d => d.Roles, o => o.Ignore());     // controller Identity rolleriyle doldurur

        CreateMap<AppUser, UserFormViewModel>()
            .ForMember(d => d.Email, o => o.MapFrom(s => s.Email ?? string.Empty))
            .ForMember(d => d.QuotaMb, o => o.MapFrom(s => (int)Math.Clamp(s.StorageQuotaBytes / (1024L * 1024L), 1, 1048576)))
            .ForMember(d => d.Password, o => o.Ignore())        // şifre asla forma geri gönderilmez
            .ForMember(d => d.SelectedRoles, o => o.Ignore())   // Identity rolleri controller'da doldurulur
            .ForMember(d => d.AvailableRoles, o => o.Ignore()); // rol listesi controller'da doldurulur
    }
}
