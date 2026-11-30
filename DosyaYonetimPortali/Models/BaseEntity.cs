namespace DosyaYonetimPortali.Models;

/// <summary>Tüm tabloların ortak alanları. Generic repository bu sınıfa göre çalışır.</summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
