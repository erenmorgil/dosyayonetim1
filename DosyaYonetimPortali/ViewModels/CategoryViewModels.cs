using System.ComponentModel.DataAnnotations;

namespace DosyaYonetimPortali.ViewModels;

public class CategoryListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public int FileCount { get; set; }
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Kategori adı")]
    [Required(ErrorMessage = "Kategori adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Kategori adı en fazla 80 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Açıklama")]
    [StringLength(250, ErrorMessage = "Açıklama en fazla 250 karakter olabilir.")]
    public string? Description { get; set; }
}

/// <summary>Yönetim paneli ana sayfasındaki "kategorilere göre depolama" listesi.</summary>
public class CategoryStatViewModel
{
    public string Name { get; set; } = string.Empty;
    public int FileCount { get; set; }
    public long Bytes { get; set; }

    /// <summary>En büyük kategoriye göre yüzde (çubuk genişliği için).</summary>
    public int Percent { get; set; }
}
